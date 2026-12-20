# Project Blood

2D 像素风俯视角 Roguelike 射击游戏，Unity / C# 独立开发。

> 个人项目，持续开发中。2025.12 起玩法方向由「类吸血鬼幸存者」转向「类枪牢」，核心系统近乎重写；仓库中保留少量历史文档，已在文首标注状态。

源码：[GitHub](https://github.com/youu2/ProjectBlood) ｜ Demo：[Windows Demo v0.1](https://github.com/youu2/ProjectBlood/releases/tag/v0.1-demo)

## 玩法支柱

- **血库资源循环**：受伤将生命值转化为「脏血」，换弹消耗脏血强化弹丸，强化状态击杀回复生命。资源循环被打破时，袖剑击杀可回填脏血并提供兜底恢复。
- **无前后摇切枪**：切换武器重置攻击间隔，用切枪打断单枪射击间隔形成伪多线输出；半自动武器的成长只投放攻速与弹匣，增伤留给全自动，避免切枪频率把增伤成倍兑现。
- **血印构筑**：以「触发条件 / 结算效果 / 结束条件 / 门控」四要素组合的构筑系统，支持被动与主动（1–4 键开关）两类血印。
- **袖剑处决**：瞬移穿墙、慢动作、无敌帧与处决奖励，兼具爆发、位移与资源补救。
- **程序化地牢**：BFS + 方向权重生成随机连通布局，9 关 3 章，每关 3 种布局；含 Chest / Shop / Boss 房间与两阶段 Boss。

## 内容规模

| 项目 | 数量                                       |
| :- | :--------------------------------------- |
| 关卡 | 9（3 章 × 3 关，每关 3 种布局）                    |
| 武器 | 6（DE / MP5 / ShotGun / AK / AWP / Laser） |
| 技能 | 2（翻滚 / 袖剑）                               |
| 血印 | 10                                       |
| 敌人 | 4基础敌人 + 1Boss                            |
| 脚本 | 约 200 个（不含 QFramework）                   |

## 技术栈

| 类别      | 技术                                                          |
| :------ | :---------------------------------------------------------- |
| 引擎      | Unity 2022.3.62f3，URP 14.0.12，2D Renderer                   |
| 语言      | C#（.NET Standard 2.1）                                       |
| 框架      | QFramework 1.0.245（UIKit / AudioKit / GridKit / CodeGenKit） |
| 音频      | FMOD Studio（分层音乐与参数切换）、QFramework AudioKit（音效）              |
| 物理 / UI | Physics2D、UGUI、TextMeshPro                                  |
| 渲染      | Sprite Atlas、ShadowCaster2D、2D 光源合批                         |

## 架构要点

- **数据驱动**：武器、敌人、升级卡、血印、技能均以 ScriptableObject 配置；新增内容以配置为主，尽量零代码。
- **分层继承**：`WeaponBase → AutomaticWeapon / SemiAutomaticWeapon`；`EnemyBase → Enemy → ShootingEnemy / LaserEnemy / MeleeEnemy`，`BossBase → TitanBoss`。
- **事件驱动**：`BloodSigilState` 通过开火 / 技能 / 切枪 / 受伤 / 击杀 / 血量变化事件分发，无每帧全量轮询。
- **对象池与集中管理**：子弹、弹壳、血液与尸体特效由对象池 / `FxManager` 统一管理，场景切换集中清理。
- **共享逻辑抽取**：散射数学（`SpreadMath`）、即时命中判定（`BlastAttackExecutor` / `InstantHitResolver`）收敛重复实现。

## 关键性能优化

| 指标           | 优化前                 | 优化后                |
| :----------- | :------------------ | :----------------- |
| 每帧 GC        | 峰值 240KB / 常态 200KB | 峰值 10KB / 常态 0.5KB |
| 复杂场景 Batches | 1000+               | 200 以内             |
| 帧率           | 30\~60              | 150\~200           |
| UI Batches   | 约 10                | 3                  |
| 光源合批         | 3                   | 1                  |

主要手段：收敛光源影响范围、合并双光源职责、小地图由每帧重绘改为事件驱动、统一 Sprite Atlas / TMP 字体 / UI 层级。

> **测量口径说明（2026-10-31 补记）**：上表是早期单机 Profiler 快照（同机、关 VSync），未做重复试验与噪声底，应视为方向性结果而非严格统计结论。对象池此前「GC 只差 2KB 以内、池不是瓶颈」的对照已因方法不严谨撤回；目前没有补测；如果要重测，会做受控 A/B：同一场景固定输入，只切换池化开关，两版交替多次、逐帧采 GC Alloc，先测运行间噪声底再比差值。

## 设计验证：轮切 DPS

固定获取顺序，10000 血木桩，近距离、快速切枪，记录击杀时间：

| 配置                 | 击杀时间 | DPS   |
| :----------------- | :--- | :---- |
| 2 把（1 半自动 + 1 全自动） | 83s  | 120.5 |
| 3 把（+1 半自动）        | 45s  | 222.2 |
| 4 把（+1 全自动）        | 42s  | 238.1 |
| 5 把（+1 半自动）        | 24s  | 416.7 |
| 6 把（+1 全自动）        | 22s  | 454.5 |

每加入 1 把半自动 DPS 提升 75\~84%，每加入 1 把全自动仅 7\~9%。单持 DPS 相近的两对武器（ShotGun/AK、AWP/Laser）轮切边际贡献相差 4.7\~6.4 倍，说明收益来自射击间隔而非单发伤害。

## 操作

| 操作             | 按键            |
| :------------- | :------------ |
| 移动             | W / A / S / D |
| 瞄准             | 鼠标            |
| 开火             | 鼠标左键          |
| 切换武器           | 鼠标滚轮          |
| 换弹             | R             |
| 特殊换弹（为所有副武器补弹） | 双击 R，蓄力 3 秒   |
| 翻滚             | Shift         |
| 袖剑             | F             |
| 主动血印开关         | 1 / 2 / 3 / 4 |
| 升级面板           | Alt           |
| 暂停             | Esc           |

## 下载 Demo

Windows 10/11 64-bit：[Project Blood Demo v0.1（GitHub Releases）](https://github.com/youu2/ProjectBlood/releases/tag/v0.1-demo)

> 后续版本会发布在同一 Releases 页面，历史包保留。

## 运行

1. 使用 Unity Hub 安装 **Unity 2022.3.62f3**。
2. 打开本仓库根目录（Unity 会自动导入依赖与 QFramework）。
3. 打开 `Assets/Scenes/GameStart.unity`，点击 Play。
4. 仓库已包含 FMOD bank（`Assets/StreamingAssets/FMODBanks`），FMOD 设置已指向该目录；Windows / macOS / Linux 在编辑器中直接 Play 或打包均可正常播放音频。
5. 如需重新构建 bank：在 FMOD Studio 中 Build 后，把 `Build/Desktop/*.bank` 复制到 `Assets/StreamingAssets/FMODBanks`（仓库不包含 FMOD Studio 工程）。其他平台需要重新导入对应的 FMOD 平台库。

## 目录结构

```
Assets/
  Scripts/
    Game/            # 玩法系统（武器、敌人、血印、技能、地图、掉落、存档、音频）
    UI/              # UGUI 面板与 HUD
    Utility/         # 寻路、关卡生成等工具
  Scenes/            # GameStart / InGame 等场景
  Art/               # 像素美术、动画、音效与音乐
  QFramework/        # 框架源码
Technical Documentation/   # 设计文档与设计决策记录
Docs/                # 存档系统专题文档
```

## 文档

- [项目概览文档](Technical%20Documentation/项目概览文档.md)：项目结构、技术栈、系统分层
- [核心系统设计文档](Technical%20Documentation/核心系统设计文档.md)：敌人与武器系统的详细设计（历史记录，部分已重构）
- [项目优化和设计记录](Technical%20Documentation/项目优化和设计记录.md)：重构过程、踩坑与性能优化
- [游戏设计理念](Technical%20Documentation/游戏设计理念.md)：资源循环、武器数值、Boss 设计与 DPS 测试
- [存档系统文档](Docs/LevelProgressSave_Design.md)：局内存档的设计与实现

## 素材与 AI 使用说明

- **像素美术**：95%以上由作者绘制。
- **音乐**：由 Suno AI 生成，作者进行筛选、剪辑与游戏内编排。
- **音效**：使用 Reaper 剪辑与合成；原型阶段包含仅用于本地验证的临时占位素材，未用于商业用途，公开发布前将替换为授权素材。
- **代码**：部分系统在 AI 辅助下完成（生成、重构与注释），设计决策、调试与验证由作者完成。

## 许可与声明

本项目为个人学习与作品集项目。代码、美术与音频的使用授权见 [LICENSE](LICENSE)；第三方库与素材的版权与授权见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
