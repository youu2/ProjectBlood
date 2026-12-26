# 在 Unity 里编辑 Rook

打开 `Assets/Scenes/InGame.unity` 或 `GameStart.unity`。退出 Play，选中 **Player → PlayerAnimator**，打开 **Window → Animation → Animation**（Ctrl+6），从左上角下拉菜单选片段，开启 Preview 拖时间线。调整前先确认选中的是 PlayerAnimator，枪械子物体 Weapon 有自己的 Animator。

两张场景的角色层级分别保存在场景中，共用 [Rook.controller](../Assets/Art/Animation/Player/Rook/Rook.controller) 和下列四个片段。改片段两边都生效，改场景里的静态位置或绑定只影响当前场景。原 PlayerCharactor.controller 和旧片段留作对照。

| 想修改 | 片段和节点 | 建议起点 |
| --- | --- | --- |
| 待机呼吸 | [RookIdle](../Assets/Art/Animation/Player/Rook/RookIdle.anim) 的 WholeBody/Body 和 Body/Helmet | 1.2 秒循环。身体升起时，头盔稍微错拍 |
| 复古摆脚 | [RookMove](../Assets/Art/Animation/Player/Rook/RookMove.anim) 的 WholeBody/LegLeft、LegRight | 60 fps，0、18、36 帧是摆动端点，9、27 帧回正。修改 Rotation Z 控制角度，Position X 控制分开距离。鞋图不拉伸 |
| 弹跳幅度 | 同一片段 Body 的 Position Y | 约 3.4 原生像素的起伏。每像素为 1/46 局部单位。鞋口支点在各自 48×48 切片自左下数 (24,13)。原场景两脚节点接近头高，旧曲线不要直接套到这里 |
| 翻滚 | [RookRoll](../Assets/Art/Animation/Player/Rook/RookRoll.anim) 的 WholeBody、Body/Helmet 和两脚 | 0.5 秒，根节点 Z 从 0 到 −360°，用 Euler 连续角度。中段抬脚、低头，末帧还原。视觉时长需与 Assets/Skills/Roll.asset 对齐 |
| 袖剑 | [RookStab](../Assets/Art/Animation/Player/Rook/RookStab.anim) 的 Body、BladeAim/Hilt 和 Hilt/Edge | 0.7 秒。Hilt 的 Position X 控制前送，Edge 的 Scale X 控制刀长，两个 Renderer 的 Enabled 控制显隐。默认第 24 帧出满刃，第 42 帧结束 |
| 持枪 | 四个片段的 WeaponLift/Arm | Position 调整共用持枪高度和起伏。Weapon 子 Animator 保留枪械自身后坐、射击和换弹。Player 的 Rook Weapon Lift 控制朝上额外抬高 |

## 运行时分工

- Animator 用 isMoving 切换待机与移动，Roll 触发翻滚，Stabbing 进入刺击。袖剑使用技能的真实时间驱动 BladeTime，命中后收刀沿最后一次有效方向。若把出满刃改到第 21 帧且全长仍为 42 帧，将 [HiddenBladeExecutionEffect.asset](../Assets/Skills/Effects/HiddenBladeExecutionEffect.asset) 的 Blade Contact Phase 改为 21/42 即 0.5。Hit Time 才决定伤害发生时刻。
- 瞄准和回刺允许方向相反。运行时负责 Player 镜像、WholeBody 的 X 缩放符号、WeaponLift 位置、Arm 的瞄准旋转与镜像、BladeAim 方向、身体各层方向精灵、鞋子翻面及排序层。要调姿势，请编辑表中动画轨道。不要随意改节点名，控制器绑定和运行时查找都使用相对路径。
- [Rook.png](../Assets/Resources/Reclaimer/Rook.png) 存 12 个部件切片。手改像素可用 Sprite Editor 检查支点。只有按绘图源码重新出图才运行 `node Tools/Rook.cjs`，它会覆盖 PNG，默认保留 .meta，不会重建或覆盖动画。头像为独立资源 Assets/Art/Sprites/UI/Amongus.png。
- 保存后重开场景，先预览移动和翻滚，再 Play 横移、转枪、翻滚剪线和反向回刺。关闭编辑器后可运行 Tools/CombatSmoke.ps1，复核两场景编辑态绑定和实战恢复。
