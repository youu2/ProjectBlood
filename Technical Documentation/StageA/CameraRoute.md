# A3b 镜头路线隔离测试

`CameraRoute.cs` 是一次性 Unity Editor Play 驱动器。它不属于游戏程序集。复制到隔离克隆的 `Assets/Editor/CameraRoute.cs`，编译后从 `ProjectBlood.CameraRoute.Run` 启动。正式工作树不需要也不应接入它。

## 隔离克隆补丁

在克隆的 `Assets/Scripts/UI/CameraController.cs` 临时加入下列测试输入类（放在 `CameraController` 类外，仍处于全局命名空间）：

```csharp
public static class CameraRouteTestInput
{
    public static bool Enabled;
    public static Vector3 MousePosition;
    public static bool RotationEnabled = true;
}
```

在 `UpdateMouseOffset` 中，将读取鼠标位置那一行改成：

```csharp
Vector2 mouseScreenOffset = (Vector2)(
    CameraRouteTestInput.Enabled ? CameraRouteTestInput.MousePosition : Input.mousePosition) - screenCenter;
```

在克隆的 `Assets/Scripts/Game/Player/Player.cs` 中，将 `Update` 附近的 `Vector3 mouseScreenPos = Input.mousePosition;` 替换为同一测试坐标：

```csharp
Vector3 mouseScreenPos = CameraRouteTestInput.Enabled ? CameraRouteTestInput.MousePosition : Input.mousePosition;
```

这一步让角色和持枪组件实际按左右瞄准方向更新，不能只改镜头输入。

在计算 `targetAngleZ` 后加：

```csharp
if (CameraRouteTestInput.Enabled && !CameraRouteTestInput.RotationEnabled) targetAngleZ = 0;
```

其余跟随、偏移缓动、房间角度算法保留原样。测试驱动器会将相机组件现有 `enableMouseOffset` 临时切换，左右瞄准取宿主 Screen 两端内缩 1 或 2 像素的中点，截图投影单独固定为 1280×720。`CameraRouteTestInput` 和改动仅存在隔离克隆；它不写正式项目源文件。

## 运行

在隔离克隆根目录启动 Unity 2022.3.62f3，使用有图形设备的 batch mode，参数包含 `-batchmode -screen-width 1280 -screen-height 720 -pbCombatSmoke -executeMethod ProjectBlood.CameraRoute.Run -logFile Logs/StageA/CameraRoute-unity.log`。不要加 `-nographics`，需要真实相机与 Canvas 截图。示例：

```powershell
& 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' `
  -batchmode -screen-width 1280 -screen-height 720 -projectPath 'E:\unity\project\PB-StageA' `
  -pbCombatSmoke -executeMethod ProjectBlood.CameraRoute.Run `
  -logFile 'E:\unity\project\PB-StageA\Logs\StageA\CameraRoute-unity.log'
```

确保隔离克隆中的 `RunSaveManager.IsCombatSmoke` 能识别 `-pbCombatSmoke`，Unity 已导入完成，且 `Logs/StageA` 已存在。驱动器会在点新局前固定随机种子，进入同一普通战斗房并等房态为 Battle、实际敌人已生成后停用敌人 AI。它对每组合用 1/30 秒锁帧，采样前等待 100 帧，取最后 12 帧计算相机位置和角度最大变化。每次左右方向切换前先把鼠标放到上方中点 5 帧，降低武器平滑插值经过 180 度方向时的歧义。

输出为 `Logs/StageA/A3b_*.png` 32 张 1280×720 图和 `CameraRoute.csv`。CSV 记录固定房间坐标/尺寸/门方向、玩家与相机坐标、角度、玩家/武器/实际门/墙是否进入视锥、玩家边界越屏像素数、玩家到门中心的屏幕距离、Arm 世界角、枪朝向与瞄准向量点积，以及最后 12 帧抖动值。截图通过真实 `CameraController` 和 CombatSmoke 同款 Canvas 相机捕获方式保存。测试退出 Play 后会对比正式主档、备份及局外养成 PlayerPrefs 的哈希；变化时进程返回失败。

## 结果边界

入口使用与出生房最近的有效门方向，从门内侧选最近可走格；房心取房间中心最近的真实可走格；墙边取邻接逻辑墙的可走格；门角取靠近房间角点的一扇实际门，并选门内侧近点。运行后仍应目视核实坐标和截图。玩家裁切值是玩家各 Renderer 边界投影后越出画布的像素数；门和墙仍用视锥 AABB 0/1 判断，墙体按 TilemapRenderer 整体边界判断，不度量像素级遮挡。抖动值是稳定后 12 帧最大相机坐标/角度偏差，不能代替长时间主观手感评估。

本机实际使用 E:/unity/2022.3.62f3/Editor/Unity.exe 和 E:/unity/project/PB-StageA-01a2a19c。基于 9f8af0a 的克隆同步了原五处工作区文件，另加上述测试输入，仅作编辑器试验，不能用此副本打包。按脚本在主菜单、出生房预热。取景时的 Screen 是 640×480，固定 16∶9 投影和 1280×720 RenderTexture，鼠标方向按宿主屏幕归一化。CSV 的像素原点在左下。角度以度记录，359° 附近要减 360°。百分比或角度的小量可能四舍五入到零。

同轮内四种开关复用同一普通房。新局前指定 Unity 随机种子 20261223，仍观察到不同次启动的房间有变化，不能用种子独自保证复现。核对本次房心 (9.5,25.5)、四面有门、19×19、下方横墙和上方倒 U 形掩体。入口与门角用不同门。验收应按本轮 CSV 的 name 选图并核对文件时间。Menu 与 Spawn 为预热帧。
