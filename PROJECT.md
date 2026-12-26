# ProjectBlood 开发交接

ProjectBlood 是《失落星船：马拉松》（Marathon）的非官方同人游戏。沿用现有俯视角像素风与血库射击玩法。枪械、角色和其余美术统一按[美术规范](Technical%20Documentation/美术规范.md)设计与验收。

收到「继续美术迭代」时先读[美术翻新计划与进度](Technical%20Documentation/美术翻新计划与进度.md)，从当前断点恢复。

首次接手或换账号时读[项目记忆与接续](Technical%20Documentation/项目记忆与接续.md)。执行约定见 [AGENTS.md](AGENTS.md)，普通开发从[待办](BACKLOG.md)和[路线](ROADMAP.md)选题，测试与构建见[自动化开发](Technical%20Documentation/自动化开发.md)。

下方是 12 月 20 日建立 Windows Demo 验证流程时的历史记录。后续血甲、成就、舱室、缝针、暗房预警和美术探索见 [AGENTS.md 的当前进度](AGENTS.md) 和专项记录。复现旧日志前先核对提交与工作树。

## 2026-12-20 第二阶段

- 0bf3490 加入本地单局统计，修复过量伤害重复结算。首次实测新局血库 100/100，DE 可以支付 33 次强化换弹，见 Logs/PB-Combat-20261220-204117.log。
- 8b495d4 将新局储备试设为 6，保留容量加成和首匣强化，修正普通弹匣读档变强化、检查点余弹过期与退出时重建 UIRoot。验证见 Logs/PB-Combat-20261220-204450.log。
- f8267e7 完成换弹预览、命中与纯血反馈、Tab 战报。键位以 InGame 实际配置为准。Logs/PB-Combat-20261220-205031.log 验证了暂停与恢复。射击强度和阅读负担尚待自由试玩。

- baccaec 第一关三房节奏和射手预警，实际从首房检查点重载后完成后两房与跨关。执行 powershell -ExecutionPolicy Bypass -File Tools/CombatSmoke.ps1，Logs/PB-Combat-20261220-205804.log 通过 51 项。截图为 Logs/PB-HUD.png、PB-Report.png、PB-Windup.png。
- Tools/Blood.ps1 Smoke 与 Build 均通过，日志 Logs/PB-20261220-205913-441-baccaec.log 与 Logs/PB-20261220-205941-790-baccaec.log。Build/20261220-205941-790-baccaec/ProjectBlood.exe 与清单、9 个 StreamingAssets 文件与源文件一致。构建基于当前本机工作树，含此前未提交的寻路和包改动。独立 exe 未启动，未发布。
- 人工验收前先保护现有正式主档与备份。新游戏开局 6 点，R 换弹，E 袖剑，滚轮切枪，Tab 查看战报。多局对比首关三房随机阵容、波数和射手压力，比较 2 秒和 1.1 秒间隔。结算或从暂停退回主菜单后，查看本机存档目录的 last-combat.json。下一步按真人测试反馈决定起始值与射手压力。

## 2026-12-20 第一阶段验收

- 895eabe 清除两处失效引用。严格 Check 通过 11 项战斗断言、2 场景、30 预制体及音频资源。主菜单 Smoke 通过。日志为 Logs/PB-20261220-190429-230-bdbe6a5.log 与 Logs/PB-20261220-190555-232-895eabe.log。
- 276af12 隔离测试主档、备份及局外养成。两次首房 Play 通过。最终执行 powershell -ExecutionPolicy Bypass -File Tools/CombatSmoke.ps1，详见 Logs/PB-Combat-20261220-190857.log。21 项检查含受伤转血、切枪中断、DE 强化支付与碰撞击杀、拾取 +1.2、袖剑处决回填 5、恢复时间和碰撞层、退出后真实存档与养成未变。固定了入房位置、敌人 AI 和命中点，未验证走位瞄准。
- powershell -ExecutionPolicy Bypass -File Tools/Blood.ps1 -Task Build 正常生成 Build/20261220-190944-998-276af12，日志 Logs/PB-20261220-190944-998-276af12.log。exe 与清单、9 项 StreamingAssets 与源文件 SHA-256 一致。包使用本机工作树，含此前未提交改动。未启动独立 exe、未发布。下一步建议在独立测试环境验收启动、音频与跨关存档，再开展第一关自由试玩。

## 2026-12-20 早期基线（已由上方验收更新）

- 基线为 main 的 5eb60e1 加本地未提交内容。进入任务先看 git status，避免把已有寻路、测试、包和文档改动混入提交。
- 工具入口为 Tools/Blood.ps1。逻辑测试直接调用现有 Assembly-CSharp，编辑器脚本放在 Assets/Editor，无需移动业务代码或增加 asmdef。
- 严格检查发现两处 Missing Script。诊断构建仅容许这两个对象各缺一个脚本，不作为正式发布依据。未更改原场景和预制体。
- 实测 Unity 2022.3.62f3。Build 的 11 项战斗断言通过，在 2 个场景与 31 个预制体的扫描阶段被上述问题阻断。Diagnostic 生成 Build/20261220-165136-644-5eb60e1-diagnostic/，已核对 exe 清单哈希和包内 StreamingAssets 文件哈希。未启动独立 exe。
- Smoke 进入 GameStart 并检测到面板与三个按钮引用，未进入战斗。ArtCheck 与 ArtImport 使用 50AE 的 32×32 样本通过，导入副本已清理。未测试原创生成或多帧切片。日志位于本机 Logs/PB-20261220-*.log。
- 下一轮优先处理 [待办](BACKLOG.md) 的两处历史引用，再扩展到隔离存档的首房间回归。每轮补充执行命令、实际结果、待验证风险和下一步。
