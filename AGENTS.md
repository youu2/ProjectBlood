# ProjectBlood — 项目说明（给 agent 看）

## 分支规则（2026-12-20 起）

- 仅在 `Al-autonomous-development`（开头为大写 A、小写 l）修改并提交项目文件，包括代码、资源、文档和配置。禁止切回、修改、合并到或推送到 `main`。
- 每次写入、提交和推送前用 `git branch --show-current` 核对分支。若不符，先安全切换到指定分支，遇到冲突保留现场，不得强制切换或丢弃改动。收尾只提交本次任务的改动。
- 用户已授权主线程在完成本地提交后自主推送，仅限 `youu2/ProjectBlood` 的 `origin/Al-autonomous-development`。核对远程地址和待推送提交后执行 `git push --no-follow-tags --recurse-submodules=no origin refs/heads/Al-autonomous-development:refs/heads/Al-autonomous-development`。禁止强推、删除远程分支、推送其他分支或标签。遇到远端分叉保留本地提交并报告。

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

### Unity 编辑器可维护性

- 新增或重做固定 UI 时，布局与组件保存在 Prefab 或场景中，退出 Play 后仍可预览和编辑。用 Inspector、QFramework Bind 或序列化引用绑定控件。代码负责事件、数据刷新和状态切换，禁止启动时重建固定层级或用硬编码覆盖手调布局。
- 位置、锚点、间距、字体、颜色、动画及特效参数优先使用组件已有字段。局部调参用 `[SerializeField]`，共享数值与内容配置优先复用 ScriptableObject。内部计算与临时状态留在代码中。
- 动态列表、敌人、弹丸与程序化房间优先实例化可编辑模板，按需复用对象池。自适应布局和程序化表现可由代码驱动，明确哪些属性由代码控制，并暴露需要调整的参数。
- 优先复用现有资源和编辑器工具。批量创建、迁移或绑定可用 Unity Editor 脚本，默认只补缺失项，保留手调值、Prefab 覆盖和已有引用。避免反复读取或重写完整场景 YAML。
- 验收时说明资源路径、层级和可调字段，检查编辑模式可见性、保存重开后参数保留、运行时绑定及状态变化。未验证项明确列出。

### 业务架构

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

- 每次游戏更新提交后运行 `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/BuildDemo.ps1`，交付最新 Windows x64 试玩包的 ProjectBlood.exe 链接。成功后只保留最近 5 个正式试玩包，超出时先删最早的。构建失败时保留旧包，诊断包和手工文件不参与清理。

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

## 当前进度（2026-12-21 更新）

- 12-21 加入 3 分敌人缝针，1-3 起与 Compiler 共用评分，默认各半。Assets/Resources/Enemies/Stitcher.prefab 可调展臂、夹角、补射及音效。修复 1-3 隐藏 Boss 血条启动协程报错。隔离 Play 扩展检查通过 104 项（Logs/PB-Combat-20261221-162036.log），含临时跨到 1-3 实测 7 分混编波。混战手感及音量待试听。

- 12-21 主菜单右下和暂停页音量左侧加入操作指南，共用 Assets/Prefab/ControlGuide.prefab。五页实拍、键帽与说明可在 Book 下调整，第五页介绍绿色棱镜、Alt 提示和强化选卡。小字沿用 fusion-pixel SDF (small)。隔离 Play 通过 92 项（Logs/PB-Combat-20261221-154300.log），含两处入口、标签、返回的射线命中与升级页字体检查。Esc、方向键和 Alt 实机待验。
- 战斗 HUD 与 Tab 战报已迁至 Assets/Prefab/CombatHUD.prefab 和 CombatSheet.prefab。直接编辑预制体，动态配色、反馈时长和战报模板在根组件调整。
- 战斗右下角改为武器缩图、弹药、脏血和弹匣状态，移除常驻教学与换弹价格。迁移后已通过编辑态保存重开检查及 57 项 Play 检查（Logs/PB-Combat-20261221-135755.log）。
- 主菜单 Quit Game 已由用户验收。已加入试玩包构建与最近 5 份保留规则。

- 已启用开发分支同名远端自主推送，交接时报告推送结果。
- 12-20 已加入七条开发控制指令，支持限时推进、途中汇报、分级收尾与中断后续接。
- 12-20 主线程可自主确定迭代方向，美术任务可在用户未提供参考图时自行研究、设计和验收原创低像素方案。
- 12-20 开发任务默认按难度与风险分配模型，收尾报告实际调用情况。尚无用量对照数据。
- 12-20 已确定低像素风与图形现实主义结合的美术方向。新增及重制素材按美术规范验收，现有资源未替换。

- 已切换到 `Al-autonomous-development`。切换前已有未提交的寻路、测试、包、文档和自动化工具改动，保留在工作区，具体以 git status 为准。
- 近期提交：10-28 修技能冷却与商店 UI 状态时序、SFX 全部走 AssetBundle 并生成 Windows bundle；10-25 UI 面板加载器统一从 Resources 加载、清理 FMOD 平台库与废弃资源；10-22 血印稳定 ID + 统一 `DamageResolver`；10-18 特殊换弹代价；10-17 遗产点结算/存档删除一致性；10-16 直伤武器系统（霰弹/狙击判定）。
- 11-19 求职站：A* 与另 3 篇算法、A1/A2/A3/B5/B7/B9 板块加了「行业叫法 → 本项目代码」术语对照表，侧边栏新增「术语速查」（`QB.glossary`，43 条）；`JobPrepSite/README.md` 已同步 schema。
- 12-20 第二阶段已提交。新局脏血试设 6，首关按已清普通房数随机分配整房预算（3–4、5–6、7–8 分）、射手权重（10%、35%、65%）和波数（1、1–2、2–3），Tab 暂停战报，战斗场景 E 袖剑。Tools/CombatSmoke.ps1 通过 1,536 次抽样及 Play 检查，含隔离存档、读档续战、三连射、切枪和跨关。见《项目优化和设计记录》。
- 12-20 严格 Windows x64 Build 与主菜单 Smoke 通过。Build/20261220-205941-790-baccaec 的 exe 和 9 个资源文件已核对，版本仍为 0.1-demo。独立包实机手感与音频待验，新游戏会删除正式主档与备份。
- 12-20 已清理 InGame 退役的 AnnihilationCore 和未引用的 Enemy2，严格 Check 通过（2 场景、30 预制体）。旧参数可从 git show 0e7d1b7:Assets/EnemiesPrefab/Enemy2.prefab 恢复。自动化操作见 Technical Documentation/自动化开发.md。

## 开发控制指令

按用户意图识别下列指令和同义表达。引用、讨论或编辑指令不触发执行。运行中用同一对话的 Steer 发送，Queue 排队消息须等到送达才能生效。指令只约束当前工作，不会自动启动后台任务或设置系统强制计时器。

| 指令 | 主线程执行方式 |
| --- | --- |
| 自主开发3小时 | 按指定时长持续推进，可换成其他小时数或分钟数。按下方规则提前收尾，到期停止。 |
| 持续自主开发 | 每完成一个模块接着选下一个，直到收到停止要求、达到明确限制或没有可继续的授权工作。 |
| 汇报进度 | 简报已完成、在做、阻碍、实际分工及剩余时间。保持原工作状态和截止时间，空闲时只汇报。 |
| 停止接单 | 不再启动新模块或分配新任务，通知现有子 agent 收尾。完成当前模块的验证、提交与交接后停止。 |
| 准备验收 | 将范围收缩到当前最小可交付部分，验证并提交，列出试玩入口、验收步骤、预期结果和已知问题，等待用户验收。 |
| 尽快收尾 | 立即停止扩展功能，优先恢复可编译、可运行的状态，只做必要检查，记录未完成项后停止。 |
| 继续开发 | 核对分支、工作区、最近提交、交接与待办。若上次中断，先检查残留进程与未完成改动。未指定时长或持续模式时，推进一个可验收阶段。 |

- **计时**。开始时读取系统时钟，报告带时区的开始、收尾和截止时间。编译、等待、测试与子 agent 并行工作均计入同一段实际时间。每个模块前后、长操作前后和运行中可检查时定期核时。默认提前 15 分钟收尾，短任务最多预留总时长的四分之一。剩余时间不足以完成和验证时不再开新模块。
- **停止优先**。收到收尾指令后立即停止扩展范围，同步子 agent。保留原截止时间，不自行延长。到点不再启动操作，若工具阻塞则在恢复控制后立即报告实际用时、未完成项与仍在运行的工作。用户明确要求立即停止时不等待模块完成，不再写入或提交。
- **交接**。每个独立模块完成后及时验证、更新进度与待办、按分支规则仅提交本轮可交付改动。收尾时核对子任务和工作区，报告提交号、验证证据、未验证部分与下一步。中断时保留现场，不丢弃他人改动，不将半成品标作完成。

## 自主开发与模型分工

- 当用户要求继续开发、自主推进或只给出目标时，主线程兼任游戏设计负责人。依据玩法支柱、当前代码、试玩证据与待办自行选题、排序和调整路线。待办为空时主动发现体验问题并提出新内容。无需用户逐项指定功能、数值或提供参考图。明确的用户目标优先，纯咨询不触发开发。
- 按 `ROADMAP.md` 的流程选定可验证目标，直接完成设计、实现、验证和复盘。可逆细节自行决定，遇到局部阻碍先做其他独立工作。保留分支、存档、资源及发布约束，超出授权的不可逆操作先确认。
- 美术任务没有参考图时按 `Technical Documentation/美术规范.md` 自主取材与设计。可从公开的《失落星船：马拉松》画面提炼图形语言，再以 ProjectBlood 的玩法、视角和像素尺度原创设计。无法联网时依照本地规范与同类精灵继续。
- 所有开发任务默认按下表主动调用子 agent，无需用户重复要求。主线程（GPT-6.3 Astra）先明确目标与验收条件，按依赖、难度和风险拆分，在保证质量的前提下减少总开销，负责集成和最终验证。

| 任务 | 默认执行方式 |
| --- | --- |
| 单个数值、局部小改、简短文档 | 主线程直接完成，避免委派开销 |
| 边界清楚的独立功能、配置或测试 | 优先委派给 `blood_logic`（GPT-6 Luna） |
| 中型功能 | 主线程设计接口与验收条件，Luna 实现独立模块 |
| 大型系统 | 主线程负责架构与核心逻辑，Luna 实现独立模块，`blood_review`（GPT-6.2 Sol）独立审查高风险改动 |
| 复杂重构、存档兼容、战斗结算等高风险任务 | 主线程主导，Sol 只读复核回归风险 |
| 美术 | `blood_art`（GPT-6.1 Terra）分析和验收，需生成图像时调用 ImageGen |

- 只传必要上下文、文件范围和验收条件。仅并行处理相互独立的工作，最多同时运行 3 个子 agent，写入范围不得重叠。子 agent 不再委派。只由主线程协调 Unity 运行、更新进度和提交。
- 若委派成本超过预期收益、指定模型不可用或子任务受阻，由主线程调整分工或接手。避免重复读取和重复实现，保留必要的独立审查。
- 每次开发收尾简报实际调用的角色、模型、任务和结果。未委派或改用其他模型时说明原因。区分配置与实际调用，无法确认的模型或用量标为未知，无可比数据不宣称节省额度。
- 每轮记录已完成内容、验证证据、待人工操作与下一步。未实际运行的 Play 测试标为未验证。按分支规则推送，发布游戏仍需明确授权。

## 给 agent 的要求

- 动手前先看本文件和 git 状态；提交前确认哪些改动属于本次任务，别把别人的未提交改动一起提交。
- 收尾时更新本文件「当前进度」；新踩的坑写进 `项目优化和设计记录.md`。
- 场景、预制体和 Inspector 绑定优先通过 Unity 编辑器工具完成。确需人工操作时先说明具体步骤，如实记录完成情况。
