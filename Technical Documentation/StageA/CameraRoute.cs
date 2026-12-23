// Isolated editor Play driver for A3b. Copy into Assets/Editor of a disposable clone.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static UnityEngine.Object;

namespace ProjectBlood
{
    [InitializeOnLoad]
    public static class CameraRoute
    {
        private const string Key = "ProjectBlood.CameraRoute";
        private static IEnumerator routine;
        private static int lastFrame = -1;
        private static bool failed;
        private static readonly StringBuilder csv = new StringBuilder();

        static CameraRoute()
        {
            if (SessionState.GetBool(Key + ".active", false)) Listen();
        }

        public static Vector3 MousePosition => SessionState.GetBool(Key + ".aimRight", true)
            ? new Vector3(Screen.width - 2, Screen.height * .5f, 0)
            : new Vector3(1, Screen.height * .5f, 0);

        public static void Run()
        {
            if (!RunSaveManager.IsCombatSmoke) throw new InvalidOperationException("必须使用 -pbCombatSmoke 隔离存档");
            Directory.CreateDirectory("Logs/StageA");
            SessionState.SetString(Key + ".before", Snapshot());
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            SessionState.SetFloat(Key + ".started", (float)EditorApplication.timeSinceStartup);
            SessionState.SetBool(Key + ".active", true);
            SessionState.SetBool(Key + ".done", false);
            SessionState.SetBool(Key + ".error", false);
            Listen();
            EditorApplication.EnterPlaymode();
        }

        private static void Listen()
        {
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetBool(Key + ".error", true);
        }

        private static void Tick()
        {
            try
            {
                if (SessionState.GetBool(Key + ".error", false)) throw new Exception("Unity 记录了错误");
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + ".started", 0) > 300)
                    throw new TimeoutException("CameraRoute 超时");
                if (SessionState.GetBool(Key + ".done", false))
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    if (Snapshot() != SessionState.GetString(Key + ".before", ""))
                    {
                        failed = true;
                        Debug.LogError("[PB] 正式主档、备份或局外养成在 A3b 测试中发生变化");
                    }
                    SessionState.SetBool(Key + ".active", false);
                    EditorApplication.update -= Tick;
                    Application.logMessageReceived -= OnLog;
                    Debug.Log(failed ? "[PB] CAMERA ROUTE FAILED" : "[PB] CAMERA ROUTE PASSED");
                    EditorApplication.Exit(failed ? 1 : 0);
                    return;
                }
                if (!EditorApplication.isPlaying || lastFrame == Time.frameCount) return;
                lastFrame = Time.frameCount;
                routine ??= Play();
                if (!routine.MoveNext())
                {
                    File.WriteAllText("Logs/StageA/CameraRoute.csv", csv.ToString(), new UTF8Encoding(false));
                    SessionState.SetBool(Key + ".done", true);
                    EditorApplication.ExitPlaymode();
                }
            }
            catch (Exception e)
            {
                failed = true;
                SessionState.SetBool(Key + ".active", false);
                EditorApplication.update -= Tick;
                Application.logMessageReceived -= OnLog;
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static IEnumerator Play()
        {
            csv.Clear();
            csv.AppendLine("name,location,aim,offset,rotation,room_x,room_y,room_width,room_height,door_directions,player_x,player_y,camera_x,camera_y,camera_angle,player_view_x_px,player_view_y_px,player_visible,weapon_visible,door_visible,wall_visible,player_clip_left_px,player_clip_right_px,player_clip_top_px,player_clip_bottom_px,door_center_distance_px,weapon_angle,weapon_aim_dot,jitter_pos_max,jitter_angle_max,door_x_px,door_y_px");
            UnityEngine.Random.InitState(20261223);
            var menu = FindObjectOfType<UIGameStartPanel>();
            while (!menu || !menu.BtnStartGame || !menu.BtnStartGame.IsInteractable())
            { menu = FindObjectOfType<UIGameStartPanel>(); yield return null; }
            Capture(menu.GetComponentInParent<Canvas>().rootCanvas, "Menu");
            yield return null;
            UnityEngine.Random.InitState(20261223);
            menu.BtnStartGame.onClick.Invoke();
            while (SceneManager.GetActiveScene().name != "InGame" || !Player.player1 || !Global.currentRoom ||
                   Global.IsGamePaused || !Player.player1.currentWeapon || !Camera.main)
                yield return null;

            var player = Player.player1;
            var camera = Camera.main;

            var controller = camera.GetComponent<CameraController>();
            if (!controller) throw new InvalidOperationException("未找到实际 CameraController");
            for(int warm = 0; warm < 8; warm++) yield return null;
            Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "Spawn");
            yield return null;
            camera.aspect = 1280f / 720f;
            Time.captureDeltaTime = 1f / 30;
            var room = FindObjectsOfType<Room>().Where(r => r.roomConfig != null && r.roomConfig.roomType == RoomType.NormalRoom)
                .OrderBy(r => (r.transform.position - player.transform.position).sqrMagnitude).First();
            var spawnRoom = FindObjectsOfType<Room>().First(r => r.roomConfig != null && r.roomConfig.roomType == RoomType.InitRoom);
            var doors = room.GetComponentsInChildren<Door>(true).Where(d => d && room.roomGenerateConfig.doorDirections.Contains(d.direction)).ToArray();
            if (doors.Length == 0) throw new InvalidOperationException("样板房没有按 doorDirections 建立实际门对象");
            var entryDoor = doors.OrderBy(d => (d.transform.position - spawnRoom.transform.position).sqrMagnitude).First();
            player.transform.position = NearDoor(room, entryDoor, 2.1f);
            Physics2D.SyncTransforms();
            while (Global.currentRoom != room || room.roomState != Room.RoomState.Battle || room.GetEnemies().Count == 0)
                yield return null;
            foreach (var enemy in room.GetEnemies().Cast<EnemyBase>()) enemy.enabled = false;

            var corner = DoorNearestCorner(room, doors);
            var points = new[]
            {
                ("entry", NearDoor(room, entryDoor, 2.1f), entryDoor),
                ("center", FindOpenTile(room, room.transform.position), entryDoor),
                ("wall", NearWall(room), entryDoor),
                ("doorCorner", NearDoor(room, corner, .95f), corner)
            };
            Debug.Log($"[PB] ROOM {room.transform.position} size={room.roomConfig.Width}x{room.roomConfig.Height} screen={Screen.width}x{Screen.height} ortho={camera.orthographicSize}");
            foreach (var point in points) Debug.Log($"[PB] ROUTE {point.Item1} {point.Item2} door={point.Item3.transform.position}");
            if (points.Select(p => p.Item2).Distinct().Count() != 4) throw new InvalidOperationException("镜头取点重复");
            var renderers = player.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite).Cast<Renderer>().ToArray();
            var weaponRenderers = player.currentWeapon ? player.currentWeapon.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray() : Array.Empty<Renderer>();
            var wallRenderers = MapController.instance.wallTilemap.GetComponentsInChildren<TilemapRenderer>().Cast<Renderer>().ToArray();
            int index = 0;
            foreach (var point in points)
            foreach (bool aimRight in new[] { false, true })
            foreach (bool offset in new[] { false, true })
            foreach (bool rotate in new[] { false, true })
            {
                player.transform.position = point.Item2;
                Physics2D.SyncTransforms();
                CameraRouteTestInput.Enabled = true;
                CameraRouteTestInput.MousePosition = new Vector3(Screen.width * .5f, Screen.height - 2, 0);
                CameraRouteTestInput.RotationEnabled = rotate;
                for (int transition = 0; transition < 5; transition++) yield return null;
                SessionState.SetBool(Key + ".aimRight", aimRight);
                CameraRouteTestInput.MousePosition = MousePosition;
                CameraRouteTestInput.RotationEnabled = rotate;
                SetControllerField(controller, "enableMouseOffset", offset);
                yield return null;
                for (int settle = 0; settle < 100; settle++) yield return null;
                var samples = new List<(Vector3 p, float a)>();
                for (int n = 0; n < 12; n++)
                {
                    yield return null;
                    samples.Add((camera.transform.position, camera.transform.eulerAngles.z));
                }
                var name = $"A3b_{index++:00}_{point.Item1}_{(aimRight ? "R" : "L")}_o{(offset ? 1 : 0)}_r{(rotate ? 1 : 0)}";
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), name);
                var aim = ((Vector2)(camera.ScreenToWorldPoint(MousePosition) - player.transform.position)).normalized;
                if (Mathf.Abs(camera.aspect - 1280f / 720f) > .0001f) throw new Exception("投影比例变化");
                var view = camera.WorldToViewportPoint(player.transform.position);
                if (Global.currentRoom != room || Vector2.Distance(point.Item2,player.transform.position) > .15f)
                    throw new Exception("取景点发生偏移 " + name);
                var bounds = ViewBounds(camera, renderers);
                var group = doors.Where(d => d.direction == point.Item3.direction).ToArray();
                var doorRenderers = group.SelectMany(d => d.GetComponentsInChildren<Renderer>()).ToArray();
                var center = group.Aggregate(Vector3.zero, (sum, d) => sum + d.transform.position) / group.Length;
                var doorView = camera.WorldToViewportPoint(center);
                var arm = player.Arm;
                if (!arm) throw new InvalidOperationException("Player.Arm 未找到，不能验证实际枪口朝向");
                float weaponAngle = arm.eulerAngles.z;
                var expectedAim = aim;
                float aimDot = Vector2.Dot(Quaternion.Euler(0, 0, weaponAngle) * Vector2.right, expectedAim);
                float jp = samples.Max(s => Vector2.Distance(s.p, samples[0].p));
                float ja = samples.Max(s => Mathf.Abs(Mathf.DeltaAngle(s.a, samples[0].a)));
                csv.AppendLine(string.Join(",", name, point.Item1, aimRight ? "right" : "left", offset ? 1 : 0,
                    rotate ? 1 : 0, room.transform.position.x, room.transform.position.y, room.roomConfig.Width, room.roomConfig.Height,
                    string.Join("|", room.roomGenerateConfig.doorDirections.OrderBy(d => d)), F(player.transform.position.x), F(player.transform.position.y),
                    F(camera.transform.position.x), F(camera.transform.position.y), F(camera.transform.eulerAngles.z),
                    F(view.x * 1280), F(view.y * 720), Visible(camera, renderers) ? 1 : 0, Visible(camera, weaponRenderers) ? 1 : 0,
                    Visible(camera, doorRenderers) ? 1 : 0, Visible(camera, wallRenderers) ? 1 : 0,
                    F(bounds.x), F(bounds.y), F(bounds.z), F(bounds.w), F(Vector2.Distance(new Vector2(view.x * 1280, view.y * 720), new Vector2(doorView.x * 1280, doorView.y * 720))),
                    F(weaponAngle), F(aimDot), F(jp), F(ja), F(doorView.x*1280), F(doorView.y*720)));

                if (aimDot < .999f || Mathf.Abs(view.x * 1280 - (640 + (offset ? (aimRight ? -1 : 1) * 128.57f : 0))) > 1)
                    throw new Exception("镜头或朝向不符 " + name);
                Debug.Log($"[PB] {name} aim={F(aimDot)}");
            }
            CameraRouteTestInput.Enabled = false;
        }

        private static string F(float value) => value.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture);

        private static string Snapshot()
        {
            string FileState(string name)
            {
                string path = Path.Combine(Application.persistentDataPath, name);
                return File.Exists(path) ? Hash128.Compute(File.ReadAllBytes(path)).ToString() : "absent";
            }
            string key = LegacySaveManager.SaveKey;
            string legacy = PlayerPrefs.HasKey(key) ? Hash128.Compute(PlayerPrefs.GetString(key)).ToString() : "absent";
            return $"{FileState(RunSaveManager.FileName)}/{FileState(RunSaveManager.BakName)}/{legacy}";
        }

        private static void SetControllerField(CameraController controller, string field, object value) =>
            typeof(CameraController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, value);

        private static Vector3 FindOpenTile(Room room, Vector3 target)
        {
            return OpenTiles(room).OrderBy(p => (p - target).sqrMagnitude).First();
        }

        private static List<Vector3> OpenTiles(Room room)
        {
            var result = new List<Vector3>();
            var c = room.roomConfig;
            for (int y = 0; y < c.Height; y++)
            for (int x = 0; x < c.Width; x++)
                if (c.roomMap[y][x] == ' ')
                    result.Add(new Vector3(room.LB.x + x + .5f, room.RT.y - y + .5f, 0));
            if (result.Count == 0) throw new InvalidOperationException("房间没有有效空地");
            return result;
        }

        private static Vector3 Inward(Door door) => door.direction switch
        {
            MapController.Direction.Up => Vector3.down,
            MapController.Direction.Down => Vector3.up,
            MapController.Direction.Left => Vector3.right,
            _ => Vector3.left
        };

        private static Vector3 NearDoor(Room room, Door door, float distance) =>
            FindOpenTile(room, door.transform.position + Inward(door) * distance);

        private static Door DoorNearestCorner(Room room, Door[] doors)
        {
            Vector3[] corners = { room.LB, new Vector3(room.LB.x, room.RT.y), new Vector3(room.RT.x, room.LB.y), room.RT };
            return doors.OrderBy(d => corners.Min(c => (d.transform.position - c).sqrMagnitude)).First();
        }

        private static Vector3 NearWall(Room room)
        {
            var candidates = OpenTiles(room).Where(p =>
                MapController.instance.wallTilemap.HasTile(MapController.instance.wallTilemap.WorldToCell(p + Vector3.up)) ||
                MapController.instance.wallTilemap.HasTile(MapController.instance.wallTilemap.WorldToCell(p + Vector3.down)) ||
                MapController.instance.wallTilemap.HasTile(MapController.instance.wallTilemap.WorldToCell(p + Vector3.left)) ||
                MapController.instance.wallTilemap.HasTile(MapController.instance.wallTilemap.WorldToCell(p + Vector3.right))).ToArray();
            if (candidates.Length == 0) throw new InvalidOperationException("房间没有相邻墙边空地");
            return candidates.OrderBy(p => (p - room.transform.position).sqrMagnitude).First();
        }

        private static Vector4 ViewBounds(Camera camera, Renderer[] renderers)
        {
            var points = renderers.Where(r => r && r.enabled && r.gameObject.activeInHierarchy).SelectMany(r =>
            {
                var b = r.bounds;
                return new[] { b.min, b.max, new Vector3(b.min.x, b.max.y, b.min.z), new Vector3(b.max.x, b.min.y, b.max.z) };
            }).Select(camera.WorldToViewportPoint).ToArray();
            if (points.Length == 0) return Vector4.zero;
            float minX = points.Min(p => p.x), maxX = points.Max(p => p.x);
            float minY = points.Min(p => p.y), maxY = points.Max(p => p.y);
            return new Vector4(Mathf.Max(0, -minX * 1280), Mathf.Max(0, (maxX - 1) * 1280),
                Mathf.Max(0, (maxY - 1) * 720), Mathf.Max(0, -minY * 720));
        }

        private static bool Visible(Camera camera, Renderer[] renderers)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            return renderers.Any(r => r && r.enabled && r.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(planes, r.bounds));
        }

        private static void Capture(Canvas canvas, string name)
        {
            var camera = Camera.main;
            var mode = canvas.renderMode;
            var originalCamera = canvas.worldCamera;
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(1280, 720, 24);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.aspect = (float)rt.width / rt.height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes("Logs/StageA/" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                canvas.worldCamera = originalCamera;
                canvas.renderMode = mode;
                camera.targetTexture = old;
                camera.ResetAspect();
                if (name.StartsWith("A3b_")) camera.aspect = 1280f / 720f;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                DestroyImmediate(image);
            }
        }
    }
}
