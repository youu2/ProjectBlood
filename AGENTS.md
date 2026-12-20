# ProjectBlood — 项目说明（给 agent 看）

## 分支规则（2026-12-20 起）

- 仅在 `Al-autonomous-development`（开头为大写 A、小写 l）修改并提交项目文件，包括代码、资源、文档和配置。禁止切回、修改、合并到或推送到 `main`。
- 每次写入前和提交前用 `git branch --show-current` 核对分支。若不符，先安全切换到指定分支，遇到冲突保留现场，不得强制切换或丢弃改动。收尾只提交本次任务的改动，未经授权不推送。

> 对 `E:\unity\project\ProjectBlood` 及子目录下的所有会话自动生效。保持精简，每次请求都占 prompt 预算。
> 长期细节放 `Technical Documentation/`；接续开发先读 `PROJECT.md`、`BACKLOG.md`，方向见 `ROADMAP.md`。

## 项目定位

- **2D 像素风俯视角 Roguelike 射击游戏**（类枪牢），Unity / C#，**一人开发**。
- **美术方向**：保持现有低分辨率像素风，主要参考 Bungie《失落星船：马拉松》的图形现实主义（Graphic Realism）。涉及角色、武器、场景、UI 或特效时，主线程与美术助手先读 `Technical Documentation/美术规范.md`。优先保证战斗可读性，沿用现有像素尺度。
- 2025-07 起做；2025-12 玩法方向从「类吸血鬼幸存者」转向「类枪牢」，核心系统近乎重写，仓库里保留少量历史文档（文首已标状态）。
- Demo 已发布：Windows Demo v0.1（GitHub Releases）；仓库 `github.com/youu2/ProjectBlood`。

## 玩法支柱（判断需求是否跑偏用）

- **血库资源循环**：受伤把生命转成「脏血」→ 换弹消耗脏血强化弹丸 → 强化击杀回血；循环断了靠袖剑击杀回填兜底。
- **无前后摇切枪**：切枪重置攻击间隔，用切枪打断单枪射速形成伪多线；半自动只给攻速与弹匣，增伤留给全自动。
- **血印构筑**：触发条件 / 结算效果 / 结束条件 / 门控 四要素组合，被动 + 主动（1–4 键）。
- **袖剑处决**：瞬移穿墙、慢动作、无敌帧、处决奖励。
- **程序化地牢**：BFS + 方向权重随机连通布局，9 关（3 章 × 3 关，每关 3 种布局），含 Chest / Shop / Boss 房与两阶段 Boss。

## 技术栈

- Unity **2022.3.62f3**、**URP 14.0.12**（2D Renderer）、C#（.NET Standard 2.1）。
- **QFramework 1.0.245**：UIKit（UI 栈 + Bind/OtherBind 绑定）、AudioKit、GridKit（动态网格）、CodeGenKit、**ResKit**（资源/AssetBundle）。
- 音频：**FMOD Studio**（分层音乐、参数切换）+ AudioKit（音效）。
- Physics2D、UGUI、TextMeshPro、Sprite Atlas、ShadowCaster2D、2D 光源合批。

## 架构要点

- **数据驱动**：武器、敌人、升级卡、血印、技能都是 ScriptableObject 配置；新增内容优先配配置，尽量零代码。
- **分层继承**：`WeaponBase → AutomaticWeapon / SemiAutomaticWeapon`；`EnemyBase → Enemy → Shooting/Laser/MeleeEnemy`；`BossBase → TitanBoss`。
- **事件驱动**：`BloodSigilState` 靠开火/技能/切枪/受伤/击杀/血量事件分发，禁止每帧全量轮询。
- **对象池 + 集中管理**：子弹、弹壳、血液、尸体特效由对象池 / `FxManager` 统一管，切场景集中清理。
- **共享逻辑**：`SpreadMath`（散射数学）、`BlastAttackExecutor` / `InstantHitResolver`（即时命中）、`DamageResolver`（统一伤害结算）。

## 目录约定

- `Assets/Scripts/{Game,UI,Utility}` — 业务代码，约 196 个 `.cs`；Game 下按武器/敌人/血印/技能/地图/掉落/存档/音频分。
- `Assets/Scenes/` — `GameStart.unity`（入口）、`InGame.unity`。
- `Assets/Art/`（像素美术、`Art/Sound/SFX`）、`Assets/Prefab/`、`Assets/EnemiesPrefab/`、`Assets/Upgrade/`、`Assets/Talent/`、`Assets/Skills/`、`Assets/Resources/`、`Assets/Settings/`。
- `Assets/StreamingAssets/` — `FMODBanks/`（已含 bank）、`AssetBundles/Windows/`、`sfx` bundle 配置。
- `Assets/QFramework/`、`Assets/Plugins/FMOD/` — **第三方源码，不改**。
- `Assets/Editor/AssignSfxBundle.cs` — 编辑器工具。
- **程序集**：游戏代码在默认 `Assembly-CSharp`（无自定义 asmdef）；QFramework / FMOD 有自己的 asmdef，别乱加。
- 生成物（勿改/勿提交）：`Library/`、`Temp/`、`obj/`、`Build/`、`Logs/`、`UserSettings/`、`.vs/`、根目录 `*.csproj` / `*.sln`。

## 怎么跑 / 怎么验证

1. Unity Hub 安装 **2022.3.62f3**，打开仓库根目录（首次导入会自动下载包与 QFramework）。
2. 打开 `Assets/Scenes/GameStart.unity`，点 Play。
3. FMOD bank 已在 `Assets/StreamingAssets/FMODBanks`；要重建 bank：FMOD Studio Build 后把 `Build/Desktop/*.bank` 复制到该目录（仓库不含 FMOD 工程）。
4. AssetBundle：SFX 走资源级 `sfx` bundle —— 用菜单 **Tools/ProjectBlood/Assign SFX AssetBundle** 重新分配（ResKit 只认资源级分配，文件夹级不生效）；出包走 Unity 内现有流程。
5. 改逻辑后的验证：优先在编辑器 Play 对应场景复现；纯数据/编辑器类改动说明验证步骤。

## 约定与禁区

- 改资源别破坏 `.meta` 引用；大批量移动/重命名前先确认。
- 文档用中文；`README.md` 是对外门面，改动前先问。
- 性能数字有历史包袱：README 里「GC 峰值 240KB→10KB」等是早期单机 Profiler 快照，**未做噪声底与重复试验**；「对象池只差 2KB」的对照已撤回。不要拿它当结论，重测要做受控 A/B（同场景固定输入、只切池化开关、交替多轮）。
- 已知历史文档：`Technical Documentation/项目概览文档.md`、`核心系统设计文档.md` 已标为历史记录，**以 `Assets/Scripts` 代码为准**；最新设计决策见 `游戏设计理念.md`。

## 当前进度（2026-12-20 更新）

- 12-20 已确定低像素风与图形现实主义结合的美术方向。新增及重制素材按美术规范验收，现有资源未替换。

- 已切换到 `Al-autonomous-development`。切换前已有未提交的寻路、测试、包、文档和自动化工具改动，保留在工作区，具体以 git status 为准。
- 近期提交：10-28 修技能冷却与商店 UI 状态时序、SFX 全部走 AssetBundle 并生成 Windows bundle；10-25 UI 面板加载器统一从 Resources 加载、清理 FMOD 平台库与废弃资源；10-22 血印稳定 ID + 统一 `DamageResolver`；10-18 特殊换弹代价；10-17 遗产点结算/存档删除一致性；10-16 直伤武器系统（霰弹/狙击判定）。
- 11-19 求职站：A* 与另 3 篇算法、A1/A2/A3/B5/B7/B9 板块加了「行业叫法 → 本项目代码」术语对照表，侧边栏新增「术语速查」（`QB.glossary`，43 条）；`JobPrepSite/README.md` 已同步 schema。
- 12-20 已配置项目级 Codex 分工和 `Tools/Blood.ps1`。Check 有两处历史 Missing Script，Smoke 主菜单通过，Diagnostic 仅供本地诊断。操作见 `Technical Documentation/自动化开发.md`。

## 自主开发

- 用户要求自主开发或多 agent 协作时，主线程先定一项可试玩目标与验收条件，负责核心玩法、跨系统改动、集成和验证。简单任务直接做。
- 有独立工作时按需调用子 agent。基础实现交给 `blood_logic`，高风险改动交给 `blood_review` 独立复核，原创美术交给 `blood_art`。分配互不重叠的写入范围，只由主线程协调 Unity 运行。
- 每轮记录已完成内容、验证证据、待人工操作与下一步。未实际运行的 Play 测试标为未验证。未经明确授权不发布、不推送。

## 给 agent 的要求

- 动手前先看本文件和 git 状态；提交前确认哪些改动属于本次任务，别把别人的未提交改动一起提交。
- 收尾时更新本文件「当前进度」；新踩的坑写进 `项目优化和设计记录.md`。
- Unity 编辑器内的操作（场景/预制体/Inspector 绑定）先说明需要人做的步骤，不要假装能直接改。
