# ProjectBlood — 项目说明（给 agent 看）

## 分支规则（2026-12-20 起）

- 仅在 `Al-autonomous-development`（开头为大写 A、小写 l）修改并提交项目文件，包括代码、资源、文档和配置。禁止切回、修改、合并到或推送到 `main`。
- 每次写入、提交和推送前用 `git branch --show-current` 核对分支。若不符，先安全切换到指定分支，遇到冲突保留现场，不得强制切换或丢弃改动。每次只提交本次任务中属于该阶段的改动，保留用户和其他任务的未提交内容。
- 主线程自主判断提交时机。每完成一个可独立验收的功能、修复或一组紧密相关的改动，完成对应验证后立即撰写说明改动内容和目的的提交信息，提交并推送。无需用户催促或逐次确认，不等整轮开发结束。
- 每次提交后主动推送，仅限 `youu2/ProjectBlood` 的 `origin/Al-autonomous-development`。核对远程地址和待推送提交后执行 `git push --no-follow-tags --recurse-submodules=no origin refs/heads/Al-autonomous-development:refs/heads/Al-autonomous-development`。禁止强推、删除远程分支、推送其他分支或标签。遇到远端分叉保留本地提交并报告。

> 对 `E:\unity\project\ProjectBlood` 及子目录下的所有会话自动生效。保持精简，每次请求都占 prompt 预算。
> 长期细节放 `Technical Documentation/`；接续开发先读 `PROJECT.md`、`BACKLOG.md`，方向见 `ROADMAP.md`。
> 换账号、新窗口或缺少旧对话时，先读[项目记忆与接续](Technical%20Documentation/项目记忆与接续.md)。长期偏好和决策依据保存在仓库，美术断点仍以专项进度表为准。

## 项目定位

- **《失落星船：马拉松》（Marathon）非官方同人游戏**。保留 ProjectBlood 现有的 2D 像素风、俯视角 Roguelike 射击玩法与血库循环。Unity / C#，一人开发。
- **全套美术对标《马拉松》**。枪械、角色、敌人、场景、道具、界面、动画与特效都从原作的造型、材质和图形设计取材，在现有像素尺度上原创设计。主线程与美术助手先读 `Technical Documentation/美术规范.md`。光照、材质与镜头试验须保留现有像素观感，在正常镜头下验收剪影、操作反馈与战斗可读性。
- **章节场景**。按[章节场景美术执行标准](Technical%20Documentation/美术规范.md#章节场景美术执行标准)制作和验收。2-X、3-X 以 1-X 为完成度样板。图标、字标与标语有原型时先核对 Wiki，缺图补查官方与实机画面，不自造阵营缩写。按章留存参考图、用途和实拍对照，见[第二章特莱克斯图册](Technical%20Documentation/Traxus02/参考图.md)。
- **像素规格**。新增或重绘的玩家、敌人、武器和基础地砖单帧原生画布至少 32×32，允许更高分辨率，正常镜头须保留清晰像素颗粒和阶梯轮廓。小型特效、拼接条与 UI 等详见美术规范。
- **素材创作自由**。音乐、音效、特效、材质、纹理、精灵、动画等均可按需从零制作、引入、改编或复用。素材种类和创作方式不限，无须优先复用库存，也无须先证明已有素材不够用。新敌人要有独立的形象和可辨识的机制，不能仅靠拼接旧素材或改变弹幕形状交付。
- 2025-07 起做；2025-12 玩法方向从「类吸血鬼幸存者」转向「类枪牢」，核心系统近乎重写，仓库里保留少量历史文档（文首已标状态）。
- Demo 已发布：Windows Demo v0.1（GitHub Releases）；仓库 `github.com/youu2/ProjectBlood`。

## 玩法支柱（判断需求是否跑偏用）

- **血库资源循环**：受伤把生命转成「脏血」→ 换弹消耗脏血强化弹丸 → 强化击杀掉落纯血补血甲；循环断了靠袖剑击杀回填兜底。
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
- 批量创建、迁移或绑定时可选用现有编辑器工具或编写 Unity Editor 脚本，默认只补缺失项，保留手调值、Prefab 覆盖和已有引用。避免反复读取或重写完整场景 YAML。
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

- 游戏更新体量很小且无需独立试玩时，可跳过打包并说明原因，仍须完成相应验证。其余游戏更新提交后运行 `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/BuildDemo.ps1`，交付最新 Windows x64 试玩包的 ProjectBlood.exe 链接。成功后只保留最近 5 个正式试玩包，超出时先删最早的。构建失败时保留旧包，诊断包和手工文件不参与清理。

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

## 当前进度（2027-01-02 更新）

- 01-02 第三章室内四处白烟改成贯穿房间和走廊的大片流雾，叠加屏幕边缘冰晶。保留井道机械排气。调 Assets/Resources/Arachne03/VentMist.mat。[录像与对照](Technical%20Documentation/Arachne03/参考图.md#冷雾和镜片结霜)。常规 Play 1658 项，第三章专项 187 项通过。其他宽高比与真人密集弹幕待验。全局下一项 C1a。

- 01-02 第三章恢复人物、蜘蛛、白色负形、眼睛和骷髅，补齐原图文字。3-1 至 3-3 出生与首领房各一幅印刷，新增六组长屏、喷漆与铭牌。[实拍与调整](Technical%20Documentation/Arachne03/参考图.md#第三章图文印刷)。常规 Play 1569 项，第三章专项 176 项通过。真人暗房交火及图 06 小字辨读待核。全局下一项 C1a。

- 01-02 第三章 E4b 已实装。低温井双活塞、流动冷媒和 48 帧错峰寒气。按用户反馈改为阿拉克尼红黑一体翻盖箱，地台售空后压暗。调 Assets/Resources/Arachne03 下 DeckMotion.mat、VentMist.mat、CargoCase.prefab。[录像与调参](Technical%20Documentation/Arachne03/参考图.md#e4b-低温井和交互物)。常规 Play 1404 项、第二章专项 431 项、第三章 30 和 60 FPS 专项各 149 项通过。真人贴近拾取与密集弹幕待验。全局下一项 C1a。

- 01-02 第三章阿拉克尼（Arachne）首轮覆盖 3-1 至 3-3。[图册与取材站点](Technical%20Documentation/Arachne03/参考图.md)含 11 张原图和 5 张实拍。Tools/ArachneDecks.cjs 生成贴图。Arachne03.cmd 独立新局。常规 Play 1404 项、专项 125 项通过。继续第三章先做 E4b 低温井动效，宝箱、地台与真人密集弹幕待验。全局计划仍为 C1a。

- 01-02 已将第二章的标识校准、墙面变化、低干扰动效和交互物状态补入章节标准。特莱克斯图册收录 11 张用户原图与 8 份项目对照。仅更新文档与图册，未跑 Play 或打包。下一项 C1a。

- 01-02 第二章物资箱新增 16 帧机械开盖、指示灯和箱内闪光，地台区分上架和售空。恢复时保留空箱与空台。调 Assets/Resources/Traxus02/CargoCase.prefab。常规 Play 1244 项、专项 428 项通过。Logs/TraxusCase.gif、TraxusStands.png。真人贴近开箱与拾取待验。下一项 C1a。

- 01-01 第二章墙外四爪锁轮慢转，八组机灯低亮错峰，调 Assets/Resources/Traxus02/DeckMotion.mat。常规 Play 1242 项、专项 409 项，暂停和暗房截图通过。见 Logs/TraxusMotion.mp4、TraxusRig.mp4。真人交火注意力待验。下一项 C1a。

- 01-01 按用户七张参考补第二章编号塔、B6 机组、双尺度四爪锁轮，更新三幅长屏和六款喷漆。常规 Play 1233 项，标题留白复调后专项 398 项。Logs/TraxusPlantCompare.png 左旧右新，TraxusB6.png、TraxusPrints.png。真人贴墙交火与移动视差待验。下一项 C1a。

- 01-01 第二章新增四种墙砖，另重绘检修门、双缸和散热片。普通砖不循环印标。2-1 固定五战样本含长屏与压力机共 127→61 处。常规 Play 1229 项、专项 398 项通过，见 Logs/TraxusWalls.png（上旧下新）、TraxusWallsAtlas.png（左旧右新）。真人贴墙交火待验。下一项 C1a。

- 01-01 复调第二章地面。标线露出砖缝，排水孔嵌在边砖内。标志按用户原图适配成 18×7 和 54×21，39 处对照通过，见 Logs/TraxusTrim.png、TraxusMarks.png。常规 Play 1233 项，标志边缘校准后专项 395 项。下一项 C1a。

- 01-01 提前完成 E3a/b，特莱克斯动力舱覆盖 2-1 到 2-3。Tools/TraxusDecks.cjs 生成，Traxus02.cmd 独立存档。常规 1220 项、特莱克斯 400 项、医疗舱 339 项通过，见 Logs/TraxusPlay.png 与美术进度表。真人贴墙交火待验。下一项仍为 C1a。

- 01-01 已将 1-X 场景通用规则整合进美术规范，E3、E4 与 E5 已链接。后两章具体阵营待定。仅更新文档，未跑 Play 或打包。下一项仍为 C1a。

- 12-31 液体芝士汉堡广告与喷漆的双嘴各外移 3 px，接到罐顶两端。逐像素对称与边缘连续检查通过，Logs/SpoutCompare.png 左旧右新。仅局部静态轮廓，未重跑 Play，免包。下一项 C1a。

- 12-31 E2 九款灯箱混抽，每关四款不重复，取消新旧配额。新增十种跨砖喷漆，每房一处。芝士汉堡广告和喷漆改为矮罐双嘴，移除旧双格汉堡砖。常规 Play 599 项、固定入口 339 项通过，见 Logs/ClinicPaintPlay.png。下一项 C1a。

- 12-31 1-X 新增六款零卡产品大屏和双格嵌砖，保留原款。每关两张新广告、两张旧广告、三枚不同产品嵌砖，按存档布局复现。常规 Play 549 项、固定入口 297 项通过，见 Logs/NuCalPlay.png。下一项 C1a。

- 12-31 Rook 头身和双脚放大 36%，枪械缩至 85%，脚底贴影，胸前握点随瞄准转动，斜上举枪避开头盔。保留十二帧动作和碰撞体。两场景与隔离 Play 437 项通过，见 Logs/PB-Combat-20261231-174551.log、Logs/RookScaleCompare.png（左旧右新）、Logs/RookScalePlay.gif、Logs/RookGripAll.png 和 Logs/RookGripLong.png。斜下遮脚、贴墙转枪手感待验。下一项 C1a。

- 12-31 Rook 后脚第 4–9 帧改为蹬出、提踵、贴身收回，最远外伸从 4 像素缩至 2 像素。头身、前脚、半秒周期不变。两场景和隔离 Play 417 项通过，见 Logs/PB-Combat-20261231-172337.log、Logs/RookHookCompare.gif（左旧右新）及 Logs/RookHookPlay.gif。真人手感待验。下一项 C1a。

- 12-31 Rook 后脚最大外摆帧 RookFoot_L_6 上外角删 2 像素。已对比图集与双向 12 帧合成，见 Logs/FeetTrimComparison.png。只改静态像素，无需单独试玩，未重跑 Play 或打包。下一项 C1a。

- 12-31 Rook 待机脚改为深色倒三角，跑步双脚各 12 个轮廓，后脚上勾、前脚承重。两场景与隔离 Play 413 项通过，见 Logs/PB-Combat-20261231-170842.log、Logs/RookFeetBoth.gif 和 Logs/RookFeetPlay.gif。斜下持枪遮脚与真人节奏待验。[动画接手](Technical%20Documentation/Rook动画接手.md)。下一项 C1a。

- 12-31 按用户待机稿与《元气骑士》录像重画 Rook 为大头、短身、小脚轻侧身。左右镜像随瞄准，所有移动共用半秒六拍。两场景与隔离 Play 378 项通过，Logs/PB-Combat-20261231-164557.log、Logs/RookSide.gif。斜下持枪和真人节奏待验。[改像素与动画](Technical%20Documentation/Rook动画接手.md)。下一项 C1a。

- 12-30 参考用户八方向录像调整 Rook 移动。RookStride.png 五排六拍，按移动方向镜像，保留头身、持枪、待机、翻滚、袖剑。两场景和隔离 Play 413 项通过，Logs/PB-Combat-20261230-203206.log，Logs/RookEight.gif。手感与枪身挡脚待验。[改像素和关键帧](Technical%20Documentation/Rook动画接手.md)。下一项 C1a。

- 12-26 Rook 只调整脚部。待机与移动使用 RookStep.png，移动每 3 帧换姿势。头身、枪位、翻滚与袖剑保留。两场景与隔离 Play 357 项通过，Logs/PB-Combat-20261226-175555.log。横移时弹匣短暂遮脚，真人节奏待验。下一项 C1a。

- 12-26 Rook 改为 Unity 分层关键帧。两场景选 Player/PlayerAnimator，Ctrl+6 编辑四个共享片段。鞋口支点和摆角重做，不再套用旧曲线。详见[动画接手](Technical%20Documentation/Rook动画接手.md)。编辑态与隔离 Play 共 348 项通过，Logs/PB-Combat-20261226-163600.log。真人手感待验，下一项 C1a。

- 12-26 初版（动画已由上条替代）玩家与左上头像切换为第三版 Rook。无手臂，沿用 PlayerMove 原曲线反向摆脚，重绘翻滚与袖剑，独立转枪。Player 调 Rook Bounce、Weapon Height / Lift / Bob。隔离 Play 341 项通过，见 Logs/PB-Combat-20261226-154105.log。真人手感待验，下一项 C1a。

- 12-26 确定《失落星船：马拉松》非官方同人定位，全套美术对标原作，保持现有像素风。仅更新文档。下一项 C1a，回收员、DE、AG 纳入 E1 复核。

- 12-25 E2 铭牌按格对齐。2×1、2×2 直接替换原砖，另保留 2×1 横牌在 2×2 格居中的摆法。常规 Play 335 项通过，下一项 C1a。

- 12-25 E2 地板复调。1-X 全部 20 房与走廊共用 6 种小砖，允许对称，分区图案约为简化前首战的七成。Tools/ClinicDecks.cjs 生成。常规 Play 336 项、固定入口 141 项通过。下一项 C1a。

- 12-25 提前完成 E2。1-1 到 1-3 共 20 种地面，直线与切角局部点缀，避免圆润繁复和强制对称。每房 0–2 块长屏。Tools/ClinicDecks.cjs 生成地板，Assets/Resources/Clinic01 保存图片。隔离 Play 常规 332 项、固定入口 141 项通过。下一项仍为 C1a。

- 12-24 三章上下门门槛双菱形整体右移 6 px，左右留白各 21 px。逐像素检查通过，仅静态贴图微调，免包。下一项仍为 C1a。

- 12-24 B8a–B8d 已实装。NU 粉白标识、纵墙与广告正面见 5e52075。三章 GateH/V、Room 双扇，MapController 调 Gate Slide Seconds。隔离 Play 常规 264 项、-Clinic 77 项，见[当前断点](Technical%20Documentation/美术翻新计划与进度.md#当前断点)。门声与真人混战待验。下次 C1a。


- 12-23 美术 B1a 至 B7c 已在 1-1 实装。Clinic01.cmd 独立存档，新游戏向北进入固定四门房。直接启动 exe 保留随机布局。隔离 Play 见 Logs/Clinic5.log，战斗回归 219 项通过。游戏基线为 `c6b42fc`。

- 12-23 已整理跨账号接续入口、用户反馈、验证边界与本地差异。仅更新文档，美术仍停在 B1a 待开始。

- 12-23 A 阶段完成。[试验记录](Technical%20Documentation/StageA/记录.md)含 A1 甲稿、供血压扣与色板、32 与 48 网格试排、隔离 Play 32 组镜头与换弹样片。首试 32，建议保留偏移、关闭旋转。未改正式游戏。下一项 B1a。

- 12-23 美术翻新采用[五阶段计划与断点](Technical%20Documentation/美术翻新计划与进度.md)，从完整游戏画面概念稿开始。按表首断点每次只做一个小项，小改无需试玩时可免打包。

- 12-23 下调暗房敌弹，DarkThread.mat 点亮缝针划线。补齐射手、激光、泰坦预警，缺少提示的泰坦使用 Resources/Enemies/AttackWarning.prefab。隔离 Play 211 项通过（Logs/PB-Combat-20261223-002016.log），Boss 实战节奏待验。

- 12-22 黑夜关敌弹共用 Assets/Resources/Enemies/DarkEnemyBullet.mat，攻击感叹号亮度在 EnemyStatusIndicator 的 Dark Windup Intensity 调节。隔离 Play 通过 208 项（Logs/PB-Combat-20261222-231632.log），普通关与 3-3 材质切换、隐藏恢复和暗处辉光截图已核对，Boss 密集弹幕待试玩。

- 12-22 真实生命、血甲各半，先扣甲，纯血只补甲。PlayerHealthRules.asset 可调比例、倍率及溢出。两场景 HealthBar 同槽双色，操作指南第 3 页说明。隔离 Play 通过 200 项（Logs/PB-Combat-20261222-213413.log），含 1+50、旧档、正负升级与致死战报。连续清房容错待试玩。

- 12-22 主菜单右下成就档案，首批六项单局最佳，手动领取共 16 传承点。Assets/Resources/AchievementCatalog.asset 配置目标和奖励，Assets/Prefab/AchievementPanel.prefab 编辑布局。隔离 Play 通过 188 项（Logs/PB-Combat-20261222-205234.log），含旧档、实战清房、领奖与重复领取。独立包 Esc 与奖励节奏待验。

- 12-22 飞船三章每章 6 套墙、6 种地砖，位于 Assets/Resources/Dungeons。墙顶 32×32，正面 32×16，底部 32×32 碰撞。玩家和敌人共用 InGame 的 MapController 上 Covered Wall Alpha。隔离 Play 通过 170 项（Logs/PB-Combat-20261222-202018.log），含三章铺砖、3-3 暗房、共享遮挡与恢复。大型敌人贴墙手感待验。
- 12-21 视听素材自由创作。更新美术和玩法验收标准，允许光照重构与 HD-2D 试作，尚未切换渲染方案。
- 12-22 缝针重制，保留 1-3 起 3 分池和 Compiler 各半。Assets/Resources/Enemies/Stitcher.prefab 根组件调双落点、锁线时间、伤害、瘫痪及音效。翻滚剪线后可接袖剑，也可引线误伤同伙。隔离 Play 通过 111 项（Logs/PB-Combat-20261222-143537.log）。混编和暗房手感待试玩。

- 12-21 主菜单右下和暂停页音量左侧加入操作指南，共用 Assets/Prefab/ControlGuide.prefab。五页实拍、键帽与说明可在 Book 下调整，第五页介绍绿色棱镜、Alt 提示和强化选卡。小字沿用 fusion-pixel SDF (small)。隔离 Play 通过 92 项（Logs/PB-Combat-20261221-154300.log），含两处入口、标签、返回的射线命中与升级页字体检查。Esc、方向键和 Alt 实机待验。
- 战斗 HUD 与 Tab 战报已迁至 Assets/Prefab/CombatHUD.prefab 和 CombatSheet.prefab。直接编辑预制体，动态配色、反馈时长和战报模板在根组件调整。
- 战斗右下角改为武器缩图、弹药、脏血和弹匣状态，移除常驻教学与换弹价格。迁移后已通过编辑态保存重开检查及 57 项 Play 检查（Logs/PB-Combat-20261221-135755.log）。
- 主菜单 Quit Game 已由用户验收。已加入试玩包构建与最近 5 份保留规则。

- 每个可独立验收的阶段验证后即提交并推送，交接时报告提交号与推送结果。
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
| 继续美术迭代 | 自动读取 `Technical Documentation/美术翻新计划与进度.md` 和美术规范，按表内恢复流程核实现场，优先续完上次断点。无需用户复述。每次只做一个小项。有中断就补完该项，否则实现计划中的下一项。验证、交接并按规则提交推送后立即结束，不启动下一项。 |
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
