# 对象池 GC 影响测试方案

> **文档状态（2026-10-31）**：方案 v1.0，**尚未执行**。本文用于替代此前「临时还原池化前代码，GC 只差 2KB 以内，说明对象池不是瓶颈」的旧结论；该结论已在《项目优化和设计记录》§7 与面试口径中撤回。

**测试对象**：子弹对象池 `PlayerBulletPool` + 子弹生命周期 `PlayerBullet`，弹壳池 `ShellPool` 作为第二组单独验证。

**关联文档**：
- `Technical Documentation/项目优化和设计记录.md` §7「性能优化」及「测试严谨性说明」
- `Technical Documentation/面试备战文档.md` §3.1 性能优化
- 代码：`Assets/Scripts/Game/Weapons/Features/PlayerBulletPool.cs`、`Assets/Scripts/Game/Weapons/PlayerBullet.cs`、`Assets/Scripts/Game/Weapons/WeaponBase.cs`、`Assets/Scripts/Game/Weapons/Features/ShellPool.cs`、`Assets/Scripts/Game/Weapons/Features/ShellManager.cs`

---

## 0. 结论先行

1. **旧结论撤回**：此前「对象池对 GC 的影响在 2KB 以内、池不是当时的瓶颈」来自一次肉眼对比——没有固定场景与输入、没有逐帧采样、没有重复试验、也没有先测同一版本自身的波动。方法不成立，数字与结论都不再引用。
2. **本方案要回答三个问题**：
   - **Q1（主问题）**：在相同负载下，池化与非池化两版的每帧 / 每发子弹 GC Alloc 相差多少？差异是否超过运行间噪声底？
   - **Q2（机制问题）**：池化实际省掉的是哪些分配与开销（`Instantiate` / `Destroy` 次数、托管包装、峰值、CPU）？池化路径自身还保留哪些分配（协程状态机、`WaitForSeconds`、池账本）？
   - **Q3（边界问题）**：在什么发射频率 / 战斗强度下，池化的收益才可分辨？池满（超过 `maxSize`）时收益如何变化？
3. **判定纪律**：只有「差值超过 A/A 噪声底 + 配对置信区间不含 0 + 多数配对同方向」才写「可分辨差异」；否则写「在本次负载下未观察到可分辨差异」，两者都带条件与不确定度，不再出现单点「2KB」式结论。
4. **测试完成前对外口径**：只承认「小地图每帧全量重绘是那次 GC 问题的主要分配源」这一条有 Profiler 定位与改后复测支撑；对象池的 GC 收益一律回答「早期方法不严谨，已撤回，目前还没补测；如果要补测，会按受控 A/B 做，补测前不报数」。

---

## 1. 为什么旧测试不成立（复盘）

| 问题 | 旧做法 | 后果 | 本方案的修正 |
| :--- | :--- | :--- | :--- |
| 观察代替采样 | 在 Profiler 里肉眼看复杂场景的常态 / 峰值 GC | 无逐帧数据，读数受窗口、量程、取整与刷新影响 | 每帧记录 GC Alloc，落 CSV，可重算 |
| 负载不固定 | 每次进同一关，敌人 / 弹道 / 命中时机不同 | 运行间波动可能大于待测效应 | 固定场景、固定输入脚本、固定 60 秒窗口、固定随机种子 |
| 无重复与噪声底 | 只跑一次 A/B | 无法区分「池的效应」与「场景抖动」 | 先做 A/A 重复测噪声底，再做配对 A/B |
| 变量不唯一 | 临时还原旧代码，未记录改了哪些调用点 | 不能保证两版只差「池化」一个变量 | 在同一提交上加显式开关，日志打印模式，代码评审 |
| 指标口径不对 | 只看单帧峰值 / 常态 | 峰值受 GC 触发时机影响，不能代表总分配量 | 主指标是窗口累计分配与每发子弹分配；峰值只作分位数参考 |
| 实现不可复现 | 未提交的临时改动 | 无法回放、无法审计、后续文档无法追溯 | 开关入代码库，构建 / 模式 / 种子 / 机器信息随数据记录 |

上述问题说明：**结论的强度取决于实验设计，而不是「我改完看了一眼」。** 旧的「2KB」即使现象上接近真实，也不能作为证据使用。

---

## 2. 目标、假设与范围

### 2.1 可证伪的假设

- **H0（零假设）**：在固定负载下，池化版与非池化版的每发子弹 GC Alloc 无差异（差值落在 A/A 噪声底内）。
- **H1（备择假设）**：非池化版每发子弹 GC Alloc 更高，且差值超出噪声底、跨运行稳定。
- **H2（机制假设）**：差异主要来自 `Instantiate` / `Destroy` 的托管对象与引擎侧创建开销，而不是每帧的池账本（`Dictionary` / `HashSet` 查找与增删）。
- **H3（边界假设）**：发射频率越高、单发存活时间越长、池内并发对象越多，池化的收益越明显；当活跃对象数超过 `maxSize`（当前 100）时，池化版会走 `actionOnDestroy`，收益被削弱。

### 2.2 范围

**本轮做**：
- 子弹池：`PlayerBulletPool` 的 `Get` / `Release` / `Preload` / `RecycleAllActive`，以及 `PlayerBullet` 的取出、移动、命中 / 超时回收。
- 弹壳池：`ShellPool` + `ShellManager`（作为第二组，验证同一套方法）。

**本轮不做**：
- 血液、尸体、通用特效池（`FxManager` 涉及粒子与销毁策略，另立测试）。
- 敌人子弹（`EnemyBullet` 当前是 `Instantiate`，不在此次「玩家子弹池」的结论范围）。
- 渲染侧 Batches / Overdraw：本次只作为「场景一致性」控制项，不产出新结论。

### 2.3 测试前必须承认的先验

池化路径本身**不是零分配**。按当前代码：

- 每发子弹 `OnEnable` 里 `StartCoroutine(LifetimeRoutine())`：协程状态机 + `new WaitForSeconds(lifetime)`（`PlayerBullet.cs` L27-L45）。
- 池账本 `Dictionary<int, ObjectPool<GameObject>>` + `HashSet<GameObject>` 的增删主要发生在扩容时，热路径以查找为主（`PlayerBulletPool.cs` L53-L96）。
- 因此「池化 vs 非池化」的差异应体现在**每次发射 / 销毁**，而不是「每帧均匀分配」；测量必须看累计值、每发子弹值和分位数，不能只看单帧峰值。

这也是为什么测试结果完全可能是「在该负载下池化对每帧 GC 影响很小，但省掉了 `Instantiate` / `Destroy` 的次数与 CPU」——本方案允许这个结论，只要数据支持。

---

## 3. 指标定义

### 3.1 主指标（Primary）

- **每发子弹 GC Alloc**：`M_run = Σ(窗口内每帧 GC Alloc) / 窗口内实际发射子弹数`，单位 Byte/bullet。
  - 选它的原因：不同 run 的发射数可能有极小差异；归一化到「每发」可直接解释，也比单帧值稳定。
- **窗口累计 GC Alloc**：`T_run = Σ(窗口内每帧 GC Alloc)`，单位 Byte。用于与 A/A 噪声底直接比较。

### 3.2 次指标（Secondary，必须记录，但不作为唯一判据）

- 每帧 GC Alloc 的 P50 / P95 / P99 / max。
- 托管堆总量 `GC.GetTotalMemory(false)` 的每帧采样，以及窗口内的回收次数（堆总量出现负跳变视作一次收集，仅作近似）。
- `Instantiate` / `Destroy` 调用次数（在子弹与弹壳的生成 / 回收路径加计数器）。
- 活跃子弹数峰值、池的 `CountAll` / `CountActive` / `CountInactive`、池满销毁次数。
- 帧时间：`Time.unscaledDeltaTime` 的 P50 / P95 / max；有条件时用 `FrameTimingManager` 复核。
- 行为一致性：发射数、命中数、击杀数、总伤害、换弹次数（两版必须一致，否则该 run 作废）。

### 3.3 指标口径

- 所有分配量单位 **Byte**；报告时换算 KB / MB 保留 1 位小数。
- 窗口内「每帧」以 `Time.frameCount` 计，不用 `Time.time` 差帧，避免暂停 / 卡顿造成误判。
- 主指标按「每 1000 发子弹」同时给出，便于面试口径表达：`X KB / 1000 发`。

---

## 4. 变量控制与变体实现

### 4.1 唯一自变量

**子弹（或弹壳）是否使用对象池。** 其余全部保持一致：同一提交、同一场景、同一预制体、同一武器配置、同一画质与分辨率、同一构建类型、同一输入脚本、同一随机种子。

### 4.2 推荐实现：同一构建的运行时实验开关

优先选择**同一可执行文件 + 运行时开关**，消除两次构建带来的差异；开关只在 Development Build 生效。

在 `Assets/Scripts/Game/Perf/PoolExperiment.cs`（新增）提供。**类本体在所有构建中编译**；发布构建里开关是固定常量（池化），只有 Development Build 且定义 `PERF_HARNESS` 时才允许切到非池化：

```csharp
public static class PoolExperiment
{
#if PERF_HARNESS
    public static bool BulletPoolEnabled = true;   // false = Instantiate/Destroy 路径
    public static bool ShellPoolEnabled  = true;
    public static bool IsActive;                   // 由命令行参数开启才生效
#else
    public const bool BulletPoolEnabled = true;    // 发布构建固定池化
    public const bool ShellPoolEnabled  = true;
    public const bool IsActive = false;
#endif
}
```

需要改动的分派点（每处只加一个判断，默认行为完全不变）：

| 位置 | 现状 | 实验版改法 |
| :--- | :--- | :--- |
| `WeaponBase.Attack` L66-L112 | `PlayerBulletPool.Instance != null` → `Get`，否则 `Instantiate` | 条件改为 `PoolExperiment.BulletPoolEnabled && PlayerBulletPool.Instance != null` |
| `PlayerBullet.Recycle` L78-L92 | `PlayerBulletPool.Instance != null` → `Release`，否则 `Destroy` | 开关关闭时直接 `Destroy(gameObject)`，跳过 `Release` |
| `PlayerBulletPool.OnSceneLoaded` L169-L203 | 首次加载预热全部武器 | 开关关闭时跳过 `Preload`，避免预热分配混入 |
| `WeaponBase.CreateShell` L139-L160 | `ShellPool.instance != null` → 池 | 条件加 `PoolExperiment.ShellPoolEnabled` |
| `ShellManager.ShellAnimation1` L58-L65 | `freePlay \|\| ShellPool.instance == null` → `Destroy` | 开关关闭时 `freePlay = true`，动画结束自毁 |

**自检**（每次启动打印并写入 CSV 元数据）：

- `POOL_MODE bullet=pooled|unpooled shell=pooled|unpooled`。
- 池化模式：`bulletsFired == bulletsRecycled + activeCount`，池 `CountAll >= CountActive`。
- 非池化模式：窗口结束后 `bulletsSpawned == bulletsDestroyed + inFlight`（in-flight 可由发射数 − 回收数得到），不得出现池对象。
- 任一自检失败 → 该 run 作废。

### 4.3 备选实现：编译期开关（交叉验证）

用 Scripting Define `NO_BULLET_POOL` 构建第二个包，代码路径用 `#if` 分支。优点是没有运行时分支；缺点是两次构建可能引入额外差异。建议在运行时开关跑完主实验后，用编译期版本做少量重复（各 3 次）做方向性交叉验证；若两者结论不一致，以差异原因排查为先，不急着下结论。

### 4.4 构建与记录

每个 run 的元数据写入 CSV 头或同名 JSON：

- commit hash（`git rev-parse HEAD`）、Unity 版本、是否 Development Build、是否 IL2CPP、Scripting Define。
- 机器：CPU / GPU / 内存 / OS 版本；电源模式（插电 / 性能模式）。
- 运行参数：`-perfScenario`、`-poolMode`、`-runId`、`-seed`、`-windowSeconds`、`-warmupSeconds`。
- 启动时间、分辨率、画质等级、`Application.targetFrameRate`、`QualitySettings.vSyncCount`、增量 GC 开关。

---

## 5. 场景与输入脚本

### 5.1 通用固定条件

- 同一台机器、同一电源模式、关闭后台程序与录屏、固定分辨率与画质、`vSyncCount = 0`。
- `Application.targetFrameRate = 60`（主实验固定帧率，减少热漂移；帧时间测试另开一组不锁帧，见 §5.4）。
- `Time.timeScale = 1`；物理 `fixedDeltaTime` 保持项目默认；关闭暂停菜单与输入系统干扰。
- 每个 run 独立进程启动 → 跑固定场景 → 写 CSV → `Application.Quit()`。**不要在同一进程里连续跑 A/B**，避免静态状态、堆残留与场景缓存污染。

### 5.2 S1：空场子弹压力（主场景）

- 专用测试房间：无敌人、无掉落、无 interactable；玩家固定在房间一角，向固定方向持续开火，子弹撞墙或寿命到期回收。
- 直接调用 `WeaponBase.Attack(direction)` 固定节奏发射（绕过弹药 / 冷却只是为了固定发射数；`Attack` 本身就是池化分派点，测试的是生成 / 回收路径）。
- 两种武器分别测：
  - **全自动高射速**（如 AK / MP5）：稳态活跃子弹多，池路径使用充分。
  - **霰弹**（一次多弹丸）：瞬时生成密集，观察峰值与池满行为。
- 发射节奏固定（例如每 3 帧一发，60fps 下 20 发/秒），持续到窗口结束；记录实际发射数。
- 检查池 `maxSize = 100` 是否被触顶；若触顶，单独标注「含池满销毁」，不把该 run 与未触顶 run 混在一起算。

### 5.3 S2：固定战斗场景（外部效度）

- 真实房间 + 固定敌人配置（敌人血量调高、关闭掉落、关闭随机升级；玩家无敌或高血量），固定刷新顺序与种子。
- 通过真实输入路径 `KeepAttacking` 驱动，弹夹 / 换弹 / 切枪按固定脚本执行（脚本直接调用武器 API，不依赖人手操作）。
- 用途：验证 S1 的结论在真实战斗负载下是否仍成立；不作为主判据，但与 S1 方向矛盾时必须解释。

### 5.4 可选 S3：不锁帧的 CPU / 帧时间组

- 同样的 S1，`targetFrameRate = -1`，只测帧时间与 `Instantiate` 次数，用于支撑「池化省 CPU」这一独立于 GC 的主张。
- 不与 GC 主实验混在一张表里下结论。

### 5.5 采样窗口

- **预热 10 秒**：场景加载、池预热、首波 GC、JIT / 着色器编译都排除在窗口外。
- **采样 60 秒**：固定 `Time.frameCount` 或固定帧数（60fps 约 3600 帧），两者取先到者，保证不同运行窗口长度一致。
- 窗口内每帧采样，不抽样。

---

## 6. 采样实现与数据格式

### 6.1 每帧采样（Development Build）

在 `Assets/Scripts/Game/Perf/PerfRunRecorder.cs`（新增，`#if UNITY_EDITOR || DEVELOPMENT_BUILD` 包裹）中：

```csharp
using Unity.Profiling;
using UnityEngine;

// 初始化
var gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
// 每帧
long gcFrame = gcRecorder.Valid ? gcRecorder.LastValue : -1;
long heap = System.GC.GetTotalMemory(false);
int bullets = BulletStats.ActiveCount;       // 由池 / 生成路径维护的计数器
int instantiate = BulletStats.InstantiateCount;
int destroy = BulletStats.DestroyCount;
```

- 主来源：`ProfilerRecorder`（`Unity.Profiling`，Unity 2022.3 可用）。若该 marker 在目标构建不可用（`Valid == false`），以 `GC.GetTotalMemory(false)` 逐帧差分作为兜底，并在 CSV 中标记 `gcSource=heap-diff`，该 run 只作参考。
- `ProfilerRecorder` 本身有极小开销，但两版相同；不要在同一帧重复创建 recorder。
- 不开启 Deep Profile（会改变性能画像）；不连 Editor Profiler 图形界面（图形界面会改变采样节奏）。
- 需要时用 `Profiler.BeginSample` / `EndSample` 给「发射」「回收」路径打标记，只用于定位，不用于报数。

### 6.2 CSV 字段（每帧一行）

```text
runId,variant,scenario,weapon,frame,timeSec,gcAllocFrame,heapTotal,
activeBullets,bulletsFired,instantiateCount,destroyCount,poolCountAll,
poolCountActive,poolCountInactive,frameMs,enemyCount
```

### 6.3 每 run 汇总（另存 summary.csv）

```text
runId,variant,scenario,weapon,seed,commit,buildType,targetFps,
windowFrames,totalGcAlloc,meanGcAllocPerFrame,gcP50,gcP95,gcP99,gcMax,
bulletsFired,gcPerBullet,instantiateCount,destroyCount,
activeBulletsMax,poolFullDestroyCount,frameMsP50,frameMsP95,
behaviorFired,behaviorHits,behaviorKills,behaviorDamage,valid,invalidReason
```

- `valid=false` 的 run 必须写明原因（帧率偏离 > 5%、模式自检失败、行为计数不一致、CSV 缺帧、窗口内有暂停 / 切出前台）。

### 6.4 输出位置与归档

- 运行时：`Application.persistentDataPath/perf/<runId>.csv`。
- 归档：复制到仓库 `Logs/perf/<date>/`（`Logs/` 不入库），数据与元数据同目录。
- 原始数据永久保留，报告中的每个数字都能回查到 run。

---

## 7. 执行流程

### 7.1 前置准备

- [ ] 实现 §4.2 开关与 §6 采样（只进 Development Build；发布包用 `#if` 确保零残留）。
- [ ] 实现启动参数解析与「跑完自动退出」；用批处理 / PowerShell 脚本循环调用，不手动点。
- [ ] 检查两个变体在玩法层等价：同一段 60 秒脚本，发射数、命中数、击杀数一致；池化模式额外校验池账本。
- [ ] 快速验收：A 与 B 各跑 1 次，肉眼确认 CSV 有数据、模式日志正确、游戏行为正常。
- [ ] 固定随机种子；处理 `UnityEngine.Random` 与 `System.Random`（`ShellManager` L44 使用了未播种的 `System.Random`，需改为播种版本，或在该场景关闭弹壳随机表现，仅保留确定行为）。

### 7.2 A/A 噪声底（必须先做）

- 用**同一个 A 版**连续跑 **5 次**，每次独立进程、同条件。
- 计算 5 个 `M_run`（每发子弹 GC Alloc）与 `T_run`（窗口总分配）的极差、标准差与变异系数。
- 噪声底阈值取 `max(A/A 两两差值绝对值)` 或 A/A 差值的 95 分位；两者都记入报告，取更保守者。
- 若 A/A 变异系数 > 10%，先排查机器 / 场景 / 随机源，不要急着跑 A/B。

### 7.3 A/B 主实验

- **交替顺序**：`A1 B1 A2 B2 … A10 B10`，每次独立进程；每轮之间留 10–20 秒间隔，避免 GPU / CPU 热降频积累。
- 每版 **10 次**，共 20 次；若配对置信区间仍宽（半宽 > 噪声底），追加到每版 15 次。
- 顺序不可随机打乱后集中跑 A、再集中跑 B；必须交替以抵消机器漂移。
- 每次 run 前后记录 CPU / GPU 温度（有工具则记，没有则记录间隔与总时长）。

### 7.4 交叉验证（可选但推荐）

- 换一天 / 换一个时段重复 7.3 的简化版（每版 5 次），检查效应方向是否可复现。
- 用 §4.3 编译期开关构建的版本，跑每版 3 次做方向性复核。

### 7.5 数据作废规则

- 窗口内帧率偏离目标 60fps 超过 5%。
- 模式日志与预期不符、自检失败。
- 两版行为计数（发射 / 命中 / 击杀 / 伤害）差异 > 0.5%。
- CSV 缺帧、窗口时长不足、运行中切出前台 / 打开其他窗口。
- 任一作废 → 重跑该 run，不用「补一个更好的」替换原始数据；所有 run（含作废）都保留。

---

## 8. 统计与判定

### 8.1 基础统计

对每个 run 计算：

```text
gcPerBullet = totalGcAlloc / bulletsFired        // Byte/bullet
gcPer1000   = gcPerBullet * 1000                 // KB/1000 发（换算后展示）
```

同版内报告 `mean / median / min / max / CV`；跨版报告配对差值。

### 8.2 配对比较

- 第 i 对：`d_i = M_A,i - M_B,i`（A=池化，B=非池化；正数表示池化分配更少）。
- 报告 `median(d)`、`mean(d)`、`min(d)`、`max(d)`、方向一致率（`d_i > 0` 的比例）。
- 95% 置信区间用 bootstrap（对配对差值重采样 10000 次，取 2.5% 与 97.5% 分位）。
- 由于每 run 的时间序列内部相关，**不要把每帧当独立样本**做 t 检验；以 run 为统计单位。

### 8.3 判定规则（预注册，避免事后挑指标）

同时满足以下三条，才判定为「可分辨差异」：

1. `|median(d)|` > A/A 噪声底（取 §7.2 的保守阈值）。
2. bootstrap 95% CI 不包含 0。
3. 方向一致率 ≥ 80%（10 对中至少 8 对同方向）。

只满足部分条件 → 写「未观察到可分辨差异」，并报告效应量与 CI，不写「无差异」或「证明没有收益」。

### 8.4 报告模板（示例，数字待填）

> 测试条件：commit `<hash>`，Development Build，S1 空场，AK，20 发/秒，预热 10s + 采样 60s，固定种子，同机、关 VSync、锁定 60fps。
> A/A 噪声底：每发子弹 GC Alloc 的极差 `±X B`（n=5）。
> 池化（A，n=10）中位数 `Y B/发`；非池化（B，n=10）中位数 `Z B/发`。
> 配对差值中位数 `d = ... B/发`，95% CI `[..., ...]`，方向一致率 `...`。
> 结论：在本次负载下（有条件地）写「可分辨 / 未观察到可分辨差异」；`Instantiate` 次数差 `...`，帧时间差 `...`。

### 8.5 结论如何落到文档与面试

- **若可分辨**：把「测试条件 + 中位数 + CI + 方向一致率」写进《项目优化和设计记录》§7 与面试口径；仍不写单一「2KB」式数字。
- **若未观察到可分辨差异**：写明「在该负载下未观察到可分辨差异」，同时保留「池化避免频繁 Instantiate/Destroy、上限可控」这类**设计层**陈述，并标注「收益未通过 GC 指标验证，需 CPU / 峰值指标评估」。
- 无论结果如何，先更新《项目优化和设计记录》与 JobPrepSite 数据，再更新简历 / 话术，避免旧口径继续传播。

---

## 9. 风险与对策

| 风险 | 对策 |
| :--- | :--- |
| 运行间噪声掩盖小效应 | 先做 A/A；用窗口累计与每发子弹值而不是单帧峰值；增加重复次数 |
| 机器热漂移 / 后台干扰 | 交替 A/B、run 间休息、固定电源模式、关闭后台与录屏、记录温度 |
| Development Build 与发布包差异 | 结论只声明「Development Build 下、相对差异」；发布包用方向性复核 |
| ProfilerRecorder 不可用或开销 | 双通道（recorder + `GC.GetTotalMemory`）；两版同样开销；只用差值下结论 |
| 两版行为不一致 | 行为计数器 + 种子固定 + 作废规则；先修一致性再测 |
| 池化路径仍有分配（协程 / `WaitForSeconds`） | 这正是要测的内容之一；若差异很小，另立「缓存 WaitForSeconds / 池化协程」跟进项，不混入本次结论 |
| 池满导致池化版走销毁 | 记录 `poolFullDestroyCount`；S1 分「未触顶 / 触顶」两组，不混合统计 |
| 只测一种武器 / 一种负载 | 至少两种武器 + S2 真实战斗；结论写清适用范围 |
| 测试改动污染发布包 | 采样与命令行解析用 `#if PERF_HARNESS` 包裹；发布构建里开关是固定常量（池化），确认构建日志无实验入口、无「非池化」分支可达 |

---

## 10. 交付物与排期

### 10.1 交付物

1. 实验开关 + 采样器 + 启动参数（进 `Assets/Scripts/Game/Perf/`，Development Build 专用）。
2. 原始数据：`Logs/perf/<date>/raw/*.csv` 与 `metadata.json`（不入库）。
3. 汇总报告：`Logs/perf/<date>/report.md`（第一次执行后产出；含 A/A、A/B、结论与限制）。
4. 文档更新：《项目优化和设计记录》§7「测试严谨性说明」、本文追加「执行结果」、JobPrepSite A2 / B8 对应内容。

### 10.2 参考排期

| 阶段 | 工作 | 预估 |
| :--- | :--- | :--- |
| 0 | 实现开关、采样、启动参数、自检 | 0.5–1 天 |
| 1 | 功能与行为一致性验收（A/B 各 1 次） | 0.5 天 |
| 2 | A/A 5 次 + A/B 各 10 次（每次约 75 秒 + 间隔） | 1–1.5 小时（含准备） |
| 3 | 数据分析、bootstrap、报告 | 0.5 天 |
| 4 | 文档 / 面试口径 / JobPrepSite 更新 | 0.5 天 |

### 10.3 执行验收清单

- [ ] A/A 5 次与 A/B 各 10 次数据齐全，作废 run 有原因。
- [ ] 每次 run 的模式日志、行为计数、CSV 完整。
- [ ] 报告包含：条件、噪声底、中位数、配对差、95% CI、方向一致率、限制。
- [ ] 文档中不再出现未经本方案验证的「2KB」或等价结论。
- [ ] 发布构建确认 `PERF_HARNESS` 未定义、开关为固定池化、无命令行解析入口。

---

## 11. 旧表述撤回记录

以下位置的「对象池 GC 只差 2KB 以内 / 池不是瓶颈」已随本方案撤回并改写：

- `Technical Documentation/项目优化和设计记录.md` §7「GC 分配优化」与新增「测试严谨性说明」
- `Technical Documentation/面试备战文档.md` §3.1 Q3 / Q7 / 避坑
- `JobPrepSite/data/project.js`（A2 口述稿、A2-K2 知识卡）
- `JobPrepSite/data/unity.js`（B1-K2、B6-K2、B8-K4）
- `JobPrepSite/data/questions.js`（A2-Q6、A2-Q8、B8-Q6）

旧结论不是「被证伪」，而是「没有有效证据」；在新测试完成前，任何文档、面试、简历都不再引用该数字或据此说明对象池无收益。
