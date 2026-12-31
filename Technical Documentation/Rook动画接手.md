# 在 Unity 里编辑 Rook

打开 `Assets/Scenes/InGame.unity` 或 `GameStart.unity`。退出 Play，选中 **Player → PlayerAnimator**，打开 **Window → Animation → Animation**（Ctrl+6），从左上角下拉菜单选片段，开启 Preview 拖时间线。调整前先确认选中的是 PlayerAnimator，枪械子物体 Weapon 有自己的 Animator。

两张场景的角色层级分别保存在场景中，共用 [Rook.controller](../Assets/Art/Animation/Player/Rook/Rook.controller) 和下列四个片段。改片段两边都生效，改场景里的静态位置或绑定只影响当前场景。原 PlayerCharactor.controller 和旧片段留作对照。

| 想修改 | 片段和节点 | 建议起点 |
| --- | --- | --- |
| 待机呼吸 | [RookIdle](../Assets/Art/Animation/Player/Rook/RookIdle.anim) 的 WholeBody/Body 和 Body/Helmet | 1.2 秒循环。身体升起时，头盔稍微错拍 |
| 左右跑步 | [RookMove](../Assets/Art/Animation/Player/Rook/RookMove.anim) 的 WholeBody/LegLeft 与 LegRight | 24 fps 时间线，0–11 帧逐帧更换两脚的 Sprite。Position X 和 Y 用 Constant 切线。第 6–9 帧 LegLeft 的 Order in Layer 从 2 提到 4，让后脚勾到胸甲前，再回到 2 |
| 起落和收脚 | 同一片段 Body 与 Body/Helmet 的 Position Y | 每 0.5 秒起落一次。头身每两帧换一拍，胸甲在第 4 帧到最高点，第 8 帧落地压低，头盔再下压 1 像素。1 原生像素对应 1/46 局部单位 |
| 翻滚 | [RookRoll](../Assets/Art/Animation/Player/Rook/RookRoll.anim) 的 WholeBody、Body/Helmet 和两脚 | 0.5 秒，根节点 Z 从 0 到 −360°，用 Euler 连续角度。中段抬脚、低头，末帧还原。视觉时长需与 Assets/Skills/Roll.asset 对齐 |
| 袖剑 | [RookStab](../Assets/Art/Animation/Player/Rook/RookStab.anim) 的 Body、BladeAim/Hilt 和 Hilt/Edge | 0.7 秒。Hilt 的 Position X 控制前送，Edge 的 Scale X 控制刀长，两个 Renderer 的 Enabled 控制显隐。默认第 24 帧出满刃，第 42 帧结束 |
| 持枪 | 四个片段的 WeaponLift/Arm | Position 控制握点起伏。Weapon 子 Animator 保留后坐、射击和换弹 |

## 调整人物、脚影和握点

在两个场景中分别修改以下 Transform，保存后重开核对。缩放人物时保留 Player 根节点的碰撞和移动参数。

- Player/PlayerAnimator/WholeBody 的 X、Y 缩放为 1.36。头盔、胸甲、两脚共用，翻滚时也保留此比例。
- Player/Footprint 的 Y 为 −0.30，X、Y 缩放为 0.68。待机鞋底在 Player 局部坐标中约为 −0.294。影子独立于跑步起伏，离地帧会有间隙。
- Player/PlayerAnimator/WeaponLift 的 X、Y 缩放为 0.85。初始位置 X 为 0.125，表示沿枪管前伸的距离，Y 为 0.045，表示胸前握点的基础高度。Player 在 Awake 读取，退出 Play 后再改。Player 的 Rook Weapon Lift 为 0.21，向上瞄准时会逐渐抬高并前送武器。枪口和枪身随同一父节点移动。

## 调整侧身像素

两场景共用 [RookSide.png](../Assets/Art/Animation/Player/Rook/RookSide.png)。从左至右是头盔、胸甲、小鞋。每格 48×48，46 PPU，Point，无压缩，面朝右。从左下角量，支点分别是 (24,23)、(24,18)、(24,13)。待机脚从上到下露出 6、4、2 像素，两脚共用同一切片，静止时节点在 (±7,−11)/46。翻滚与袖剑沿用这套部件和原来的动作时长。

跑步用 [RookFeet.png](../Assets/Art/Animation/Player/Rook/RookFeet.png)。上排 LegLeft、下排 LegRight，从左到右各 12 格，每格 48×48，46 PPU，支点 (24,13)。第 0–3 帧收拢再分开，4–5 帧向外探脚，6–9 帧前脚承重、后脚上勾，10–11 帧回收。场景内 LegRight 已勾选 Flip X，画图工具在写入下排前会做一次镜像。只改脚型请保留切片名称、位置和引用。

改像素可以直接编辑 PNG，也可以修改 [Tools/RookSide.cjs](../Tools/RookSide.cjs) 的字符网格后从仓库根目录执行 `node Tools/RookSide.cjs`。后者会重绘 RookSide.png 和 RookFeet.png，手改 PNG 后不要直接重跑。保持 .meta 引用。RookStep 和 RookStride 属于旧版，现有动作不使用它们。

## 运行时分工

- Animator 用 isMoving 切换待机与移动，Roll 触发翻滚，Stabbing 进入刺击。袖剑使用技能的真实时间驱动 BladeTime，命中后收刀沿最后一次有效方向。若把出满刃改到第 21 帧且全长仍为 42 帧，将 [HiddenBladeExecutionEffect.asset](../Assets/Skills/Effects/HiddenBladeExecutionEffect.asset) 的 Blade Contact Phase 改为 21/42 即 0.5。Hit Time 才决定伤害发生时刻。
- [ReclaimerPresentation](../Assets/Scripts/Game/Player/ReclaimerPresentation.cs) 根据瞄准左右镜像 WholeBody。近乎垂直时保留上次水平朝向。向后退、向上跑和斜移都共用同一动作。翻滚时跟随 Player 的翻滚朝向，袖剑时跟随刀轴。枪仍可独立旋转，朝上瞄准改变武器前后遮挡。
- 运行时控制 Player 镜像、WholeBody 的 X 缩放符号、WeaponLift 位置、Arm 旋转与镜像、BladeAim 方向及排序层。保持节点名。原 [Rook.png](../Assets/Resources/Reclaimer/Rook.png) 仍提供刀柄和刀刃，头像为独立资源 Assets/Art/Sprites/UI/Amongus.png。
- 保存后重开场景，先预览移动和翻滚，再 Play 横移、转枪、翻滚剪线和反向回刺。关闭编辑器后可运行 Tools/CombatSmoke.ps1，复核两场景编辑态绑定和实战恢复。
