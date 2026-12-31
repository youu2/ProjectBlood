# 在 Unity 里编辑 Rook

打开 `Assets/Scenes/InGame.unity` 或 `GameStart.unity`。退出 Play，选中 **Player → PlayerAnimator**，打开 **Window → Animation → Animation**（Ctrl+6），从左上角下拉菜单选片段，开启 Preview 拖时间线。调整前先确认选中的是 PlayerAnimator，枪械子物体 Weapon 有自己的 Animator。

两张场景的角色层级分别保存在场景中，共用 [Rook.controller](../Assets/Art/Animation/Player/Rook/Rook.controller) 和下列四个片段。改片段两边都生效，改场景里的静态位置或绑定只影响当前场景。原 PlayerCharactor.controller 和旧片段留作对照。

| 想修改 | 片段和节点 | 建议起点 |
| --- | --- | --- |
| 待机呼吸 | [RookIdle](../Assets/Art/Animation/Player/Rook/RookIdle.anim) 的 WholeBody/Body 和 Body/Helmet | 1.2 秒循环。身体升起时，头盔稍微错拍 |
| 左右跑步 | [RookMove](../Assets/Art/Animation/Player/Rook/RookMove.anim) 的 WholeBody/LegLeft 与 LegRight | 60 fps 时间线，第 0、5、10、15、20、25 帧切姿势，第 30 帧回到起点。两脚分别调 Position X 和 Y，使用 Constant 切线 |
| 起落和收脚 | 同一片段 Body 与 Body/Helmet 的 Position Y | 每 0.5 秒起落一次。胸甲在第 10 帧到最高点，第 20 帧落地压低，头盔再下压 1 像素。1 原生像素对应 1/46 局部单位 |
| 翻滚 | [RookRoll](../Assets/Art/Animation/Player/Rook/RookRoll.anim) 的 WholeBody、Body/Helmet 和两脚 | 0.5 秒，根节点 Z 从 0 到 −360°，用 Euler 连续角度。中段抬脚、低头，末帧还原。视觉时长需与 Assets/Skills/Roll.asset 对齐 |
| 袖剑 | [RookStab](../Assets/Art/Animation/Player/Rook/RookStab.anim) 的 Body、BladeAim/Hilt 和 Hilt/Edge | 0.7 秒。Hilt 的 Position X 控制前送，Edge 的 Scale X 控制刀长，两个 Renderer 的 Enabled 控制显隐。默认第 24 帧出满刃，第 42 帧结束 |
| 持枪 | 四个片段的 WeaponLift/Arm | Position 调整共用持枪高度和起伏。Weapon 子 Animator 保留枪械自身后坐、射击和换弹。Player 的 Rook Weapon Lift 控制朝上额外抬高 |

## 调整侧身像素

两场景共用 [RookSide.png](../Assets/Art/Animation/Player/Rook/RookSide.png)。从左至右是头盔、胸甲、小鞋。每格 48×48，46 PPU，Point，无压缩，面朝右。从左下角量，支点分别是 (24,23)、(24,18)、(24,13)。左右脚共用同一切片，静止时节点在 (±7,−11)/46。胸甲压住鞋口，露出约 3 行鞋底。翻滚与袖剑沿用这套部件和原来的动作时长。

改像素可以直接编辑 PNG，也可以修改 [Tools/RookSide.cjs](../Tools/RookSide.cjs) 的字符网格后从仓库根目录执行 `node Tools/RookSide.cjs`。后者只覆盖这张 PNG，手改 PNG 后不要直接重跑。保持 .meta 引用。RookStep 和 RookStride 属于旧版，现有动作不使用它们。

## 运行时分工

- Animator 用 isMoving 切换待机与移动，Roll 触发翻滚，Stabbing 进入刺击。袖剑使用技能的真实时间驱动 BladeTime，命中后收刀沿最后一次有效方向。若把出满刃改到第 21 帧且全长仍为 42 帧，将 [HiddenBladeExecutionEffect.asset](../Assets/Skills/Effects/HiddenBladeExecutionEffect.asset) 的 Blade Contact Phase 改为 21/42 即 0.5。Hit Time 才决定伤害发生时刻。
- [ReclaimerPresentation](../Assets/Scripts/Game/Player/ReclaimerPresentation.cs) 根据瞄准左右镜像 WholeBody。近乎垂直时保留上次水平朝向。向后退、向上跑和斜移都共用同一动作。翻滚时跟随 Player 的翻滚朝向，袖剑时跟随刀轴。枪仍可独立旋转，朝上瞄准改变武器前后遮挡。
- 运行时控制 Player 镜像、WholeBody 的 X 缩放符号、WeaponLift 位置、Arm 旋转与镜像、BladeAim 方向及排序层。保持节点名。原 [Rook.png](../Assets/Resources/Reclaimer/Rook.png) 仍提供刀柄和刀刃，头像为独立资源 Assets/Art/Sprites/UI/Amongus.png。
- 保存后重开场景，先预览移动和翻滚，再 Play 横移、转枪、翻滚剪线和反向回刺。关闭编辑器后可运行 Tools/CombatSmoke.ps1，复核两场景编辑态绑定和实战恢复。
