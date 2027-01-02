using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static UnityEngine.Object;

namespace ProjectBlood
{
    // 仅由独立批处理启动。SessionState 跨越进入、退出 Play 时的域重载。
    [InitializeOnLoad]
    public static class CombatSmoke
    {
        private const string Key = "ProjectBlood.CombatSmoke";
        private static IEnumerator steps;
        private static int frame = -1;
        private static string phase = "进入 Play";
        private static readonly int[] RookSideLeftX = { -4, -6, -8, -9, -10, -11, -11, -10, -7, -5, -2, -3 };
        private static readonly int[] RookSideRightX = { 3, 4, 5, 6, 7, 9, 8, 7, 5, 4, 3, 2 };
        private static readonly int[] RookSideBodyY = { -5, -3, -2, -5, -7, -6 };

        static CombatSmoke()
        {
            if (SessionState.GetBool(Key, false)) Listen();
        }

        public static void Run()
        {
            if (!RunSaveManager.IsCombatSmoke)
                throw new InvalidOperationException("必须使用 -batchmode -pbCombatSmoke");
            foreach (string scene in new[] { "InGame", "GameStart" })
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
                var root = FindObjectOfType<Player>(true).PlayerAnimator;
                var clips = root.runtimeAnimatorController.animationClips;
                Require(clips.Length == 4 && clips.All(c => AnimationUtility.GetCurveBindings(c)
                    .All(b => AnimationUtility.GetAnimatedObject(root.gameObject, b) != null)),
                    scene + " 四个片段全部绑定可编辑节点");
                var wholeBody = root.transform.Find("WholeBody");
                var weaponLift = root.transform.Find("WeaponLift");
                Require(wholeBody && weaponLift &&
                    Mathf.Abs(wholeBody.localScale.x - 1.36f) <= .08f &&
                    Mathf.Abs(wholeBody.localScale.y - 1.36f) <= .08f &&
                    Mathf.Abs(weaponLift.localScale.x - .85f) <= .08f &&
                    Mathf.Abs(weaponLift.localScale.y - .85f) <= .08f &&
                    Mathf.Abs(weaponLift.localPosition.x - .12f) <= .08f &&
                    Mathf.Abs(weaponLift.localPosition.y - .045f) <= .06f,
                    scene + " Rook 比例与枪械握点参数保存");
                var preview = Instantiate(root.gameObject);
                try
                {
                    var foot = preview.transform.Find("WholeBody/LegLeft");
                    var other = preview.transform.Find("WholeBody/LegRight");
                    var move = clips.Single(c => c.name == "RookMove");
                    var body = preview.transform.Find("WholeBody/Body").GetComponent<SpriteRenderer>();
                    var helmet = preview.transform.Find("WholeBody/Body/Helmet").GetComponent<SpriteRenderer>();
                    clips.Single(c => c.name == "RookIdle").SampleAnimation(preview, 0);
                    Require(body.sprite.name == "RookSide_body" && helmet.sprite.name == "RookSide_helmet" &&
                        foot.GetComponent<SpriteRenderer>().sprite.name == "RookSide_boot" &&
                        other.GetComponent<SpriteRenderer>().sprite.name == "RookSide_boot", scene + " 新侧身待机分层图");
                    Require(Mathf.Approximately(move.length, .5f) && Mathf.Approximately(move.frameRate, 24f) &&
                        move.isLooping, scene + " 移动保持 24fps、12 帧循环");
                    var leftRenderer = foot.GetComponent<SpriteRenderer>();
                    var rightRenderer = other.GetComponent<SpriteRenderer>();
                    for (int sideFrame = 0; sideFrame < 12; sideFrame++)
                    {
                        move.SampleAnimation(preview, (sideFrame + .5f) / 24f);
                        Require(leftRenderer.sprite.name == $"RookFoot_L_{sideFrame}" &&
                            rightRenderer.sprite.name == $"RookFoot_R_{sideFrame}" &&
                            leftRenderer.sprite.pivot == new Vector2(24, 13) &&
                            rightRenderer.sprite.pivot == new Vector2(24, 13) &&
                            leftRenderer.enabled && rightRenderer.enabled &&
                            leftRenderer.sortingOrder == (sideFrame >= 6 && sideFrame <= 9 ? 4 : 2) &&
                            rightRenderer.sortingOrder == 2 &&
                            Mathf.Abs(foot.localPosition.x * 46 - RookSideLeftX[sideFrame]) < .01f &&
                            Mathf.Abs(other.localPosition.x * 46 - RookSideRightX[sideFrame]) < .01f,
                            scene + " 左右脚动画帧 " + sideFrame);
                    }
                    for (int bodyFrame = 0; bodyFrame < 6; bodyFrame++)
                    {
                        move.SampleAnimation(preview, (bodyFrame * 2 + .5f) / 24f);
                        Require(Mathf.Abs(body.transform.localPosition.y * 46 - RookSideBodyY[bodyFrame]) < .01f,
                            scene + " 头身节拍 " + bodyFrame);
                    }
                    var roll = clips.Single(c => c.name == "RookRoll");
                    roll.SampleAnimation(preview, .25f);
                    Require(Quaternion.Angle(foot.parent.localRotation, Quaternion.identity) > 145,
                        scene + " 编辑态可采样翻滚半圈");
                    var stab = clips.Single(c => c.name == "RookStab");
                    var edge = preview.transform.Find("BladeAim/Hilt/Edge");
                    stab.SampleAnimation(preview, .4f);
                    Require(edge.GetComponent<SpriteRenderer>().enabled && edge.localScale.x > .99f &&
                        edge.localScale.y > .99f, scene + " 编辑态命中键出刃");
                }
                finally { DestroyImmediate(preview); }
            }
            SessionState.SetString(Key + ".before", Snapshot());
            SessionState.SetFloat(Key + ".start", (float)EditorApplication.timeSinceStartup);
            SessionState.SetBool(Key, true);
            Listen();
            EditorApplication.EnterPlaymode();
        }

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
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + ".start", 0) > 150)
                    throw new TimeoutException(phase);
                if (SessionState.GetBool(Key + ".done", false))
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    Require(Snapshot() == SessionState.GetString(Key + ".before", ""), "正式主档、备份和局外养成未变");
                    SessionState.EraseBool(Key);
                    EditorApplication.update -= Tick;
                    Debug.Log("[PB] COMBAT PASSED");
                    EditorApplication.Exit(0);
                    return;
                }
                if (!EditorApplication.isPlaying || Time.frameCount < 5 || frame == Time.frameCount) return;
                frame = Time.frameCount;
                steps ??= Play();
                if (steps.MoveNext()) return;
                SessionState.SetBool(Key + ".done", true);
                EditorApplication.ExitPlaymode();
            }
            catch (Exception ex)
            {
                SessionState.EraseBool(Key);
                EditorApplication.update -= Tick;
                Debug.LogError($"[PB] FAIL {phase}: {ex}");
                EditorApplication.Exit(1);
            }
        }

        private static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            Debug.Log("[PB] PASS " + label);
        }

        // 固定分辨率下复核画布，图像只保存在本机 Logs。
        private static void CheckThreatBloom(Player player, bool dark)
        {
            var shooter = EnemyFactory.EnemyByScore(2).GetComponent<ShootingEnemy>();
            shooter.transform.position = player.transform.position + Vector3.right * 5;
            shooter.gameObject.SetActive(true);
            shooter.enabled = false;
            var indicator = shooter.GetComponentInChildren<EnemyStatusIndicator>(true);
            var bullet = Instantiate(shooter.enemyBullet, shooter.transform.position + Vector3.left * 1.5f, Quaternion.identity);
            var sprite = bullet.GetComponent<SpriteRenderer>();
            var original = sprite.sharedMaterial;
            bullet.gameObject.SetActive(true);
            indicator.ShowWindup();
            var mark = indicator.GetComponentInChildren<TMPro.TMP_Text>();
            var face = TMPro.ShaderUtilities.ID_FaceColor;
            Require(mark.text == "！" && (mark.fontSharedMaterial.GetColor(face).r > 1) == dark &&
                mark.font.material.GetColor(face).r == 1, $"前摇独立 HDR，暗房={dark}");
            Require(dark ? sprite.sharedMaterial.shader.name.EndsWith("Sprite-Unlit-Default") &&
                sprite.sharedMaterial.color.r > 1 : sprite.sharedMaterial == original, $"敌弹材质，暗房={dark}");
            var thread = Instantiate(Resources.Load<GameObject>("Enemies/Stitcher")
                .GetComponentInChildren<StitcherThread>(true));
            Vector2 a = player.transform.position + new Vector3(2, -2);
            Vector2 b = a + new Vector2(3, .6f);
            thread.Trace(a, b);
            var line = thread.transform.Find("Left").GetComponent<SpriteRenderer>();
            Require((line.sharedMaterial.name == "DarkThread") == dark, "缝针划线亮度匹配关卡");
            thread.Lock(a, b, .38f, .4f);
            if (Global.currentDifficulty == 0)
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), dark ? "ClinicBattleDark" : "ClinicBattle");
            else if (RunSaveManager.ArachneRun)
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), dark ? "ArachneBattleDark" : "ArachneBattle");
            else if (Global.currentDifficulty == 3)
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), dark ? "FoundryBattleDark" : "FoundryBattle");
            else if (dark)
            {
                var boss = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Enemy/TitanBoss1.prefab"));
                boss.transform.position = player.transform.position + Vector3.left * 4;
                boss.SetActive(true);
                var notice = boss.GetComponentInChildren<EnemyStatusIndicator>(true);
                notice.ShowWindup();
                Require(notice.GetComponentInChildren<TMPro.TMP_Text>().isActiveAndEnabled, "泰坦预警可见");
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "DarkThreat");
                Destroy(boss);
            }
            thread.Recoil(a, b, .3f, true);
            thread.Hide();
            Require(line.sharedMaterial.name != "DarkThread", "缝针收线恢复材质");
            Destroy(thread.gameObject);
            indicator.HideWindup();
            bullet.gameObject.SetActive(false);
            Require(!mark.isActiveAndEnabled && mark.fontSharedMaterial.GetColor(face).r == 1 &&
                sprite.sharedMaterial == original, "攻击结束和停用恢复原亮度");
            Destroy(bullet.gameObject);
            Destroy(shooter.gameObject);
        }

        private static void Capture(Canvas canvas, string name)
        {
            var camera = Camera.main;
            var mode = canvas.renderMode;
            var originalCamera = canvas.worldCamera;
            var oldTarget = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(1280, 720, 24);
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                File.WriteAllBytes("Logs/PB-" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                canvas.worldCamera = originalCamera;
                canvas.renderMode = mode;
                camera.targetTexture = oldTarget;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                DestroyImmediate(image);
            }
        }

        // 房间中心可能是掩体。选择模板内一块可容纳射手与横移路线的连续空地。
        private static Vector3 TestLane(Room room)
        {
            var config = room.roomConfig;
            var candidates = new System.Collections.Generic.List<Vector3>();
            for (int y = 3; y < config.Height - 3; y++)
            for (int x = 2; x < config.Width - 6; x++)
            {
                bool open = true;
                for (int row = y - 3; row <= y + 1 && open; row++)
                for (int col = x - 1; col <= x + 5; col++)
                {
                    char tile = config.roomMap[row][col];
                    if (tile != ' ' && tile != 'e') { open = false; break; }
                }
                if (open) candidates.Add(new Vector3(room.LB.x + x + .5f, room.RT.y - y + .5f, 0));
            }
            return candidates.OrderBy(point => (point - room.transform.position).sqrMagnitude).First();
        }

        private static int WaveScore(EnemyBase[] group)
        {
            int ranged = group.Count(e => e is ShootingEnemy);
            int melee = group.Count(e => e is MeleeEnemy);
            int score = melee + 2 * ranged;
            Require(ranged <= 1 && melee + ranged == group.Length && score >= 2 && score <= 5,
                $"波次构成 近战 {melee} 射手 {ranged} 共 {score} 分");
            return score;
        }

        private static void ClickGuideButton(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();
            var events = UnityEngine.EventSystems.EventSystem.current;
            var raycaster = button.GetComponentInParent<UnityEngine.UI.GraphicRaycaster>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(events)
            {
                position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, button.transform.position)
            };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            events.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == button,
                $"点击 {button.name}，首个命中 {hits.FirstOrDefault().gameObject}，坐标 {pointer.position}，深度 {button.image.depth}");
            UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, pointer,
                UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }

        static void GateShot(Vector3 position, string name)
        {
            var camera = Camera.main;
            var saved = camera.transform.position;
            camera.transform.position = new Vector3(position.x, position.y, saved.z);
            Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "Gate" + name);
            camera.transform.position = saved;
        }

        // 先走正常的返回菜单路径，避免带着冻结的战斗对象直接停止 Play。
        static IEnumerable LeaveChapterPreview()
        {
            phase = "章节试玩返回主菜单";
            CombatReport.Active?.Finish("返回菜单");
            GameUI.ShowLoadingPage("GameStart");
            while (GameUI.IsLoadingPageActive || SceneManager.GetActiveScene().name != "GameStart" ||
                   !FindObjectOfType<UIGameStartPanel>()) yield return null;
            Require(!FindObjectOfType<DeckParallax>() && !FindObjectOfType<TraxusCaseView>() && !GameObject.Find("FrostRim"),
                "返回主菜单后不残留井道、霜雾、甲板或宝箱");
        }

        static string CheckArachneDecks()
        {
            var walls = MapController.instance.wallTilemap;
            var rows = walls.GetComponentsInChildren<Tilemap>().Where(t => t != walls).ToArray();
            Require(rows.Any(row => row.GetTilesBlock(row.cellBounds)
                .Any(tile => tile is Tile t && t.sprite && t.sprite.name.StartsWith("ReactorPanel"))),
                "阿拉克尼墙片出现在可见行");
            var rooms = FindObjectsOfType<Room>().Where(r => r.roomConfig != null).ToArray();
            var deck = MapController.instance.GetComponentInChildren<DeckParallax>().GetComponent<SpriteRenderer>();
            var motion = Resources.Load<Material>("Arachne03/DeckMotion");
            var vents = Resources.Load<Material>("Arachne03/VentMist");
            var mist = Resources.Load<Texture2D>("Arachne03/Vapour");
            Require(deck.sharedMaterial == motion && motion && vents &&
                motion.shader.isSupported && !ShaderUtil.ShaderHasError(motion.shader) &&
                deck.drawMode == SpriteDrawMode.Tiled && deck.sprite.rect.size == new Vector2(768, 768),
                "低温井材质正常编译且保持 768 像素平铺");
            Require(mist && mist.width == 1024 && mist.height == 576 && mist.filterMode == FilterMode.Point &&
                motion.GetTexture("_Mist") == mist && motion.GetFloat("_Stroke") > 0 && motion.GetFloat("_Flow") > 0,
                "低温井保留 48 帧排气图集、冷媒与活塞");
            var air = MapController.instance.transform.Find("FrostRim").GetComponent<SpriteRenderer>();
            var field = vents.GetTexture("_Field");
            Require(air.sharedMaterial == vents && vents.shader.isSupported && !ShaderUtil.ShaderHasError(vents.shader) &&
                air.sortingLayerName == "OnPlayer" && air.sprite.rect.size == new Vector2(640, 360) &&
                air.sprite.texture.filterMode == FilterMode.Point && air.sprite.vertices.Length == 4 &&
                field && field.wrapMode == TextureWrapMode.Repeat && field.filterMode == FilterMode.Bilinear &&
                vents.GetFloat("_Fog") > 0 && vents.GetFloat("_Drift") > 0 && vents.GetFloat("_Frost") > 0,
                "镜片霜花和可平铺的流雾材质正常编译并独立于甲板");
            var sheet = Resources.Load<Texture2D>("Arachne03/Products");
            Require(sheet && sheet.width == 224 && sheet.height == 12 * 48 && sheet.filterMode == FilterMode.Point,
                "第三章十二排扩展屏保留七格宽度和原生像素");
            for (int id = 9; id < 15; id++)
            {
                var plaque = Resources.Load<Sprite>("Arachne03/Product" + id);
                var stencil = Resources.Load<Sprite>("Arachne03/Spray" + (id + 1));
                Require(plaque && plaque.rect.size == new Vector2(64, 32) &&
                    stencil && stencil.rect.size == new Vector2(144, 48), "阿拉克尼新铭牌和喷漆 " + id);
            }
            var seen = new System.Collections.Generic.HashSet<string>();
            var sprays = new System.Collections.Generic.HashSet<string>();
            var prints = new System.Collections.Generic.HashSet<int>();
            var layout = new System.Text.StringBuilder();
            const string prefix = "ReactorPanel";
            foreach (var row in rows.OrderBy(r => r.cellBounds.yMin))
            foreach (var cell in row.cellBounds.allPositionsWithin)
            {
                var panel = row.GetSprite(cell);
                if (!panel || !panel.name.StartsWith(prefix)) continue;
                int index = int.Parse(panel.name.Substring(prefix.Length));
                if (index % 7 != 0 || (index >= 14 && index < 35)) continue;
                int id = index == 35 ? 2 : index >= 42 ? 3 + (index - 42) / 7 : index / 7;
                Require(prints.Add(id) && id < 15, "长屏无放回抽样 " + id);
                for (int part = 0; part < 7; part++)
                {
                    var tile = row.GetSprite(cell + Vector3Int.right * part);
                    if (!tile || tile.name != prefix + (index + part) ||
                        (index >= 42 && (tile.texture != sheet || tile.rect.y != sheet.height - (id - 2) * 48)))
                        throw new InvalidOperationException("阿拉克尼七格长屏断裂或错行");
                }
                layout.Append(cell).Append(id);
            }
            Require(prints.Count == 4, "第三章四款长屏，每屏七格");
            foreach (var room in rooms.OrderBy(r => r.transform.position.x).ThenBy(r => r.transform.position.y))
            {
                var floor = room.transform.Find("ReactorDeck")?.GetComponent<SpriteRenderer>();
                Require(floor && floor.sharedMaterial == MapController.instance.floorTilemap.GetComponent<TilemapRenderer>().sharedMaterial && floor.sprite && seen.Add(floor.sprite.name) &&
                    floor.sprite == Resources.Load<Sprite>("Arachne03/" + floor.sprite.name) &&
                    floor.sprite.rect.size == new Vector2(room.roomConfig.Width, room.roomConfig.Height) * 32, "独立反应堆甲板与房间尺寸");
                Require(room.GetComponentsInChildren<SpriteRenderer>().Where(sr => sr.name == "FloorSpray" ||
                    sr.name == "ProductInlay" || sr.name.StartsWith("Link")).All(sr => sr.sprite),
                    "反应堆喷漆、铭牌和走廊资源完整");
                var margin = (air.bounds.size - floor.bounds.size) * .5f;
                var offset = floor.bounds.center - air.bounds.center;
                Require(margin.x - Mathf.Abs(offset.x) > 14 && margin.y - Mathf.Abs(offset.y) > 8, "霜雾覆盖房间及镜头外沿");
                var spray = room.transform.Find("FloorSpray");
                if (spray)
                {
                    Require(sprays.Add(spray.GetComponent<SpriteRenderer>().sprite.name), "第三章喷漆不重复");
                    if (room.roomConfig.roomType == RoomType.InitRoom || room.roomConfig.roomType == RoomType.BossRoom)
                        Require(spray.localPosition.y < 0, "喷漆避开北侧大幅印刷");
                }
                var plate = room.transform.Find("ProductInlay");
                if (plate)
                    Require(prints.Contains(int.Parse(plate.GetComponent<SpriteRenderer>().sprite.name.Substring(7))),
                        "阿拉克尼双格铭牌对应当关长屏");
                layout.Append(room.transform.position).Append(floor.sprite.name);
                foreach (var sr in room.GetComponentsInChildren<SpriteRenderer>()
                             .Where(sr => sr.name == "FloorSpray" || sr.name == "ProductInlay"))
                    layout.Append(sr.sprite.name).Append(sr.transform.localPosition);
            }
            Require(seen.Count >= 9 && seen.Contains("Line" + (Global.currentDifficulty - 5) + "1"),
                "第三章五至六战与四间特殊房");
            return layout.ToString();
        }

        // -pbCombatSmoke -pbClinic 用固定入口的隔离检查点，四次真实触发同一间房。
        static IEnumerable CheckFourDoors(RunSaveData checkpoint)
        {
            Time.captureDeltaTime = 1f / 60;
            foreach (var direction in new[] { Vector3.down, Vector3.right, Vector3.up, Vector3.left })
            {
                var player = Player.player1;
                var bay = MapController.instance.ClinicRoom;
                var gates = bay.GetComponentsInChildren<SlidingGate>();
                var blocks = bay.GetComponentsInChildren<Door>(true);
                var center = bay.transform.position;
                var entry = center + direction * 9;
                var view = center + direction * 6;
                string side = direction == Vector3.down ? "S" : direction == Vector3.up ? "N" :
                    direction == Vector3.left ? "W" : "E";
                phase = "B8 " + side;
                Require(gates.Length == 4 && gates.Count(g => g.Vertical) == 2 && blocks.Length == 12 &&
                    gates.All(g => g.Closure == 0) && blocks.All(b => !b.isActiveAndEnabled), phase + " 四门初始全开");
                GateShot(view, side + "Open");
                player.transform.position = entry - direction * 1.1f;
                Physics2D.SyncTransforms();
                while (bay.roomState != Room.RoomState.Battle) yield return null;
                var skills = player.GetComponent<SkillManager>();
                skills.SetFacingDirection(direction);
                Require(skills.TryUseSkillByName("翻滚"), phase + " 入战立即向外翻滚");
                while (gates[0].Closure < .45f) yield return null;
                Debug.Log($"[PB] B8 {side} travel={gates[0].Closure} casters={blocks.Count(b => b.transform.Find("DoorShadow"))} active={blocks.Count(b => b.isActiveAndEnabled)}");
                Require(gates.All(g => g.Closure > .4f && g.Closure < .65f &&
                    g.transform.Find("First").GetComponent<SpriteRenderer>().sprite &&
                    g.transform.Find("Second").GetComponent<SpriteRenderer>().sprite) &&
                    blocks.All(b => b.isActiveAndEnabled && b.transform.Find("DoorShadow") &&
                        b.GetComponent<BoxCollider2D>().size == Vector2.one), phase + " 四门半闭、逐格阻挡和投影");
                GateShot(view, side + "Closing");
                while (gates[0].Closure < 1 || bay.GetEnemies().Count == 0 || skills.GetSkillByName("翻滚").IsRunning)
                    yield return null;
                foreach (var enemy in bay.GetEnemies().Cast<EnemyBase>()) enemy.enabled = false;
                Require(gates.All(g => g.Closure == 1) && Vector3.Dot(player.transform.position - center, direction) < 8.5f &&
                    Physics2D.Linecast(entry - direction, entry + direction, LayerMask.GetMask("Wall")).collider,
                    phase + " 翻滚未越过封锁线");
                GateShot(view, side + "Closed");
                if (direction == Vector3.down)
                {
                    player.transform.position = center + Vector3.left * 2;
                    FxManager.SpawnBattleTraces(bay);
                    Global.GeneratePureBlood(center + Vector3.up * 2, 2);
                    foreach (bool dark in new[] { false, true })
                    {
                        DarkLevelController.RestoreFromSave(dark);
                        float until = Time.unscaledTime + .8f;
                        while (Time.unscaledTime < until) yield return null;
                        var cam = Camera.main;
                        var old = cam.transform.position;
                        cam.transform.position = center + new Vector3(0, 1, old.z);
                        CheckThreatBloom(player, dark);
                        cam.transform.position = old;
                        yield return null;
                    }
                    DarkLevelController.RestoreFromSave(false);
                }
                foreach (var enemy in bay.GetEnemies().ToArray()) enemy.TakeDamage(1000, Vector2.up);
                while (gates[0].Closure > .55f) yield return null;
                Require(bay.roomState == Room.RoomState.Finished && gates.All(g => g.Closure > .35f && g.Closure < .6f),
                    phase + " 清房半开");
                GateShot(view, side + "Opening");
                while (gates[0].Closure > 0) yield return null;
                Physics2D.SyncTransforms();
                Require(blocks.All(b => !b.gameObject.activeSelf) &&
                    !Physics2D.Linecast(entry - direction, entry + direction, LayerMask.GetMask("Wall")).collider,
                    phase + " 全开后撤销阻挡与投影");
                GateShot(view, side + "Clear");
                if (direction == Vector3.left) break;
                RunSaveService.PendingRestore = checkpoint;
                GameUI.ShowLoadingPage("InGame");
                while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                    !Global.currentRoom || Global.IsGamePaused) yield return null;
            }
        }

        // 统计真正写入视觉墙行的完整灯箱，而非生成前预定的位置。
        static string CheckClinicDecks(bool capture)
        {
            var map = MapController.instance;
            var walls = map.wallTilemap;
            var rows = walls.GetComponentsInChildren<Tilemap>().Where(t => t != walls)
                .ToDictionary(t => t.cellBounds.yMin);
            var rooms = FindObjectsOfType<Room>().Where(r => r.roomConfig != null)
                .OrderBy(r => r.roomGenerateConfig.roomPosY).ThenBy(r => r.roomGenerateConfig.roomPosX).ToArray();
            var names = new System.Collections.Generic.HashSet<string>();
            var layout = new System.Text.StringBuilder();
            int links = 0, ads = 0, oldAds = 0, productAds = 0;
            var billboardStarts = new System.Collections.Generic.HashSet<int>();
            var billboardProducts = new System.Collections.Generic.HashSet<int>();
            var inlayProducts = new System.Collections.Generic.HashSet<int>();
            var productCells = new System.Collections.Generic.HashSet<Vector3Int>();
            var sprayNames = new System.Collections.Generic.HashSet<string>();
            foreach (var room in rooms)
            {
                int w = room.roomConfig.Width, h = room.roomConfig.Height;
                var center = room.transform.position;
                var origin = walls.WorldToCell(center) - new Vector3Int(w / 2, h / 2, 0);
                origin.z = 0;
                var floor = room.transform.Find("SterileDeck").GetComponent<SpriteRenderer>();
                var art = floor.sprite;
                Require(art && names.Add(art.name) && art.pixelsPerUnit == 32 &&
                    art.rect.size == new Vector2(w * 32, h * 32) && art.texture.filterMode == FilterMode.Point &&
                    floor.transform.position == center && room.transform.Find("LightPools"),
                    $"E2 {room.roomConfig.roomType} {art.name} 原生地面与灯光");
                layout.Append(origin).Append(art.name);
                int count = 0, oldCount = 0, productCount = 0;
                var productBillboardCenters = new System.Collections.Generic.List<Vector3>();
                for (int y = 0; y < h; y++)
                {
                    int next = -1, remaining = 0;
                    for (int x = 0; x < w; x++)
                    {
                        var cell = origin + new Vector3Int(x,y,0);
                        if (!walls.HasTile(cell))
                        {
                            if (remaining > 0) throw new Exception("灯箱跨越门洞");
                            continue;
                        }
                        var sprite = rows[cell.y].GetSprite(cell);
                        if (!sprite.name.StartsWith("ClinicPanel") || sprite.rect.size != new Vector2(32,48))
                            throw new Exception("医疗舱墙片缺失 " + cell);
                        int tile = int.Parse(sprite.name.Substring("ClinicPanel".Length));
                        layout.Append(',').Append(tile);
                        bool oldBillboard = tile == 0 || tile == 7 || tile == 35;
                        bool productBillboard = tile >= 42 && tile <= 77 && (tile - 42) % 7 == 0;
                        if (oldBillboard || productBillboard)
                        {
                            if (remaining > 0) throw new Exception("灯箱相互重叠");
                            count++;
                            Require(billboardStarts.Add(tile), $"E2 本关灯箱不重复 {tile}");
                            if (oldBillboard) oldCount++;
                            if (productBillboard)
                            {
                                int id = (tile - 42) / 7;
                                productCount++;
                                Require(billboardProducts.Add(id), $"零卡产品广告独立款式 {id}");
                                var image = sprite.texture;
                                var expectedRect = new Rect((tile % 7) * 32,
                                    image.height - (id + 1) * 48, 32, 48);
                                Require(image.name == "ClinicProducts" && image.width == 224 && image.height == 288 &&
                                    image.filterMode == FilterMode.Point && sprite.rect == expectedRect,
                                    $"零卡产品广告款式 {id} 使用对应原生画格");
                                productBillboardCenters.Add(walls.GetCellCenterWorld(cell + Vector3Int.right * 3));
                            }
                            next = tile;
                            remaining = 7;
                        }
                        if (remaining > 0)
                        {
                            if (tile != next++) throw new Exception("灯箱选片不连续");
                            remaining--;
                        }
                        else if (tile < 14 || tile >= 35) throw new Exception("灯箱残片");
                    }
                    if (remaining != 0) throw new Exception("灯箱跨墙角");
                }
                ads += count;
                oldAds += oldCount;
                productAds += productCount;
                Require(count <= 2, $"E2 {art.name} 长屏 {count}");

                var roomInlays = room.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(s => s.name == "ProductInlay" && s.transform.parent == room.transform).ToArray();
                Require(roomInlays.Length <= 1, $"E2 {art.name} 每房至多一枚产品地贴");
                if (roomInlays.Length == 1)
                {
                    var inlay = roomInlays[0];
                    var mark = inlay.sprite;
                    int id = -1;
                    var isProduct = mark && mark.name.StartsWith("Product") &&
                        int.TryParse(mark.name.Substring(7), out id) && id >= 0 && id < 6;
                    Require(isProduct && mark.rect.size == new Vector2(64, 32) && mark.pixelsPerUnit == 32 &&
                        mark.texture.filterMode == FilterMode.Point && inlay.enabled && inlay.gameObject.activeInHierarchy &&
                        inlay.sortingOrder == -94 && inlay.transform.localScale == Vector3.one,
                        $"E2 {art.name} 原生零卡产品地贴");
                    Require(inlayProducts.Add(id), $"零卡产品地贴独立款式 {id}");
                    Require(id != 1, "汉堡没有残留在双格嵌砖池");
                    var bounds = inlay.bounds;
                    var epsilon = new Vector3(.001f, .001f, 0);
                    var firstCell = walls.WorldToCell(bounds.min + epsilon);
                    var lastCell = walls.WorldToCell(bounds.max - epsilon);
                    // 只看铺砖平面。精灵的渲染包围盒可能带有 Z 厚度。
                    var tileCenter = walls.GetCellCenterWorld(firstCell) + Vector3.right * .5f;
                    Require(Vector2.Distance(bounds.size, new Vector2(2, 1)) < .001f &&
                        Vector2.Distance(bounds.center, tileCenter) < .001f &&
                        lastCell.x - firstCell.x == 1 &&
                        lastCell.y == firstCell.y &&
                        firstCell.x >= origin.x && lastCell.x < origin.x + w &&
                        firstCell.y >= origin.y && firstCell.y < origin.y + h,
                        $"E2 {art.name} 地贴完整覆盖两块相邻地砖 {bounds} {firstCell} {lastCell}");
                    for (int x = firstCell.x; x <= lastCell.x; x++)
                    {
                        var cell = new Vector3Int(x, firstCell.y, 0);
                        Require(!walls.HasTile(cell) && !walls.HasTile(cell + Vector3Int.down) && productCells.Add(cell),
                            $"E2 {art.name} 地贴不压墙或其他标识");
                        layout.Append('|').Append(cell);
                    }

                    layout.Append(" Product").Append(id).Append('@').Append(inlay.transform.position);
                    Debug.Log($"[PB] Clinic product inlay level={Global.currentDifficulty + 1} room={room.roomGenerateConfig.roomPosX},{room.roomGenerateConfig.roomPosY} id={id} cells={firstCell},{lastCell}");
                    if (capture) GateShot(inlay.transform.position, $"ProductInlay{id}-{art.name}");
                }
                var paint = room.transform.Find("FloorSpray")?.GetComponent<SpriteRenderer>();
                Require(paint && paint.sprite && sprayNames.Add(paint.sprite.name) &&
                    paint.sprite.rect.size == new Vector2(144, 48) && paint.sprite.pixelsPerUnit == 32 &&
                    paint.sprite.texture.filterMode == FilterMode.Point && paint.sortingOrder == -94,
                    $"E2 {art.name} 有独立跨缝喷漆");
                var stencil = paint.sprite.name;
                if (stencil == "Product1") Require(inlayProducts.Add(1) && roomInlays.Length == 0,
                    "DRINK CHEESE BURGER 只出现为无框喷漆");
                layout.Append('|').Append(stencil).Append(paint.transform.position);
                var ink = paint.bounds;
                var low = walls.WorldToCell(ink.min + new Vector3(.001f, -.499f));
                var high = walls.WorldToCell(ink.max - new Vector3(.001f, .001f));
                for (int x = low.x; x <= high.x; x++)
                for (int y = low.y; y <= high.y; y++)
                    if (walls.HasTile(new Vector3Int(x, y, 0)) || productCells.Contains(new Vector3Int(x, y, 0)))
                        throw new Exception($"喷漆与墙体或嵌砖重叠 {art.name} {stencil}");
                if (capture) GateShot(ink.center, "Paint-" + stencil);
                foreach (Transform child in room.transform)
                    if (child.name == "LinkH" || child.name == "LinkV")
                    {
                        links++;
                        if (capture) GateShot(child.position, "Link" + child.name.Last());
                    }
                if (capture) GateShot(center, "Deck" + art.name);
                if (capture)
                    foreach (var posterCenter in productBillboardCenters)
                        GateShot(posterCenter, $"ProductBillboard-{art.name}");
                if (room == map.ClinicRoom) Require(count == 2 && art.name == "SterileDeck", "E2 首战保留两块整屏");
                if (room.roomConfig.roomType == RoomType.BossRoom || room.roomConfig.roomType == RoomType.ChestRoom)
                    Require(count == 0, "E2 宝箱和出口不挂长屏");
            }
            Require(rooms.Length == (Global.currentDifficulty == 0 ? 6 : 7) &&
                links == rooms.Length - 1 && ads <= rooms.Length &&
                map.GetComponentsInChildren<DeckParallax>().Length == 1,
                $"E2 1-{Global.currentDifficulty + 1} 房间 {rooms.Length} 过道 {links} 长屏 {ads}");
            Require(ads == 4 && billboardStarts.Count == ads && oldAds + productAds == ads,
                $"E2 1-{Global.currentDifficulty + 1} 零卡灯箱旧款 {oldAds} 新款 {productAds}");
            Require(inlayProducts.Count == 3 && (!billboardProducts.Contains(1) || sprayNames.Contains("Product1")) &&
                billboardProducts.Intersect(inlayProducts).Count() == Math.Min(productAds, 3),
                $"E2 1-{Global.currentDifficulty + 1} 三款不同地面标识优先配对本关产品");
            return layout.ToString();
        }

        private static IEnumerable CheckRook(Player player)
        {
            var skin = player.GetComponent<ReclaimerPresentation>();
            var sprite = player.PlayerAnimator.transform.Find("WholeBody/Body").GetComponent<SpriteRenderer>();
            var face = FindObjectsOfType<UnityEngine.UI.Image>().First(i => i.name == "Face" && i.transform.parent.name == "FaceFrame");
            Require(face.sprite && face.sprite.rect.size == new Vector2(48, 54), "左上角 Rook 胸像");
            var velocity = player.SelfRigidbody2D.velocity;
            var aim = ((Vector2)player.Arm.TransformVector(Vector3.right)).normalized;
            var animator = player.PlayerAnimator;
            var left = animator.transform.Find("WholeBody/LegLeft").GetComponent<SpriteRenderer>();
            var right = animator.transform.Find("WholeBody/LegRight").GetComponent<SpriteRenderer>();
            var position = player.transform.position;
            player.enabled = false; // 一帧内不让鼠标输入覆盖检查方向
            Require(left.sprite.pivot == new Vector2(24, 13) && left.transform.localPosition.y < 0 &&
                right.transform.localPosition.y < 0 && animator.runtimeAnimatorController.name == "Rook" &&
                sprite.sprite.name == "RookSide_body" &&
                player.PlayerAnimator.transform.Find("WholeBody/Body/Helmet").GetComponent<SpriteRenderer>().sprite.name == "RookSide_helmet",
                "Rook 控制器、侧身头身和脚底支点在场景重开后保留");
            animator.SetBool("isMoving", true);
            var canvas = GameUI.GUIInstance.GetComponent<Canvas>();
            var directions = new[] { Vector2.down, Vector2.right, new Vector2(-1, 1).normalized, Vector2.up };
            for (int i = 0; i < directions.Length; i++)
            {
                animator.Play("Base Layer.PlayerMove", 0, .25f * i);
                animator.Update(0);
                var dir = directions[i];
                player.SelfRigidbody2D.velocity = dir * player.moveSpeed;
                player.SendMessage("UpdateWeaponAim", dir);
                yield return null;
                Require(sprite.sprite.name == "RookSide_body" && left.enabled && right.enabled &&
                    left.sprite.name.StartsWith("RookFoot_L_") && right.sprite.name.StartsWith("RookFoot_R_") &&
                    Vector2.Dot(player.Arm.TransformVector(Vector3.right).normalized, dir) > .99f,
                    $"Rook 双脚移动及独立转枪 {i}");
                Capture(canvas, $"RookWalk{i}");
            }
            for (int sideFrame = 0; sideFrame < 12; sideFrame++)
            {
                player.SelfRigidbody2D.velocity = (Vector2)(Quaternion.Euler(0, 0, sideFrame * 30) * Vector3.right) * player.moveSpeed;
                animator.Play("Base Layer.PlayerMove", 0, (sideFrame + .5f) / 12f);
                animator.Update(0);
                player.SendMessage("UpdateWeaponAim", Vector2.right);
                skin.SendMessage("LateUpdate");
                Require(left.enabled && right.enabled && sprite.transform.TransformVector(Vector3.right).x > 0 &&
                    left.sprite.name == $"RookFoot_L_{sideFrame}" && right.sprite.name == $"RookFoot_R_{sideFrame}" &&
                    left.sprite.pivot == new Vector2(24, 13) && right.sprite.pivot == new Vector2(24, 13) &&
                    left.sortingOrder == (sideFrame >= 6 && sideFrame <= 9 ? 4 : 2) && right.sortingOrder == 2 &&
                    left.transform.position.x < right.transform.position.x &&
                    Mathf.Abs(left.transform.localPosition.x * 46 - RookSideLeftX[sideFrame]) < .05f &&
                    Mathf.Abs(right.transform.localPosition.x * 46 - RookSideRightX[sideFrame]) < .05f,
                    $"左右脚第 {sideFrame} 帧幅度");
                Capture(canvas, $"RookSide{sideFrame}");
                player.SendMessage("UpdateWeaponAim", Vector2.left);
                skin.SendMessage("LateUpdate");
                Require(left.enabled && right.enabled && sprite.transform.TransformVector(Vector3.right).x < 0 &&
                    left.transform.position.x > right.transform.position.x &&
                    left.sortingOrder == (sideFrame >= 6 && sideFrame <= 9 ? 4 : 2) && right.sortingOrder == 2 &&
                    left.sprite.name == $"RookFoot_L_{sideFrame}" && right.sprite.name == $"RookFoot_R_{sideFrame}",
                    $"两脚随瞄准方向镜像，左右独立于移动方向 {sideFrame}");
            }
            player.SendMessage("UpdateWeaponAim", Vector2.up);
            skin.SendMessage("LateUpdate");
            Require(sprite.transform.TransformVector(Vector3.right).x < 0 &&
                left.transform.position.x > right.transform.position.x && sprite.sprite.name == "RookSide_body",
                "垂直瞄准时保留最近的水平朝向");
            animator.SetBool("isMoving", false);
            animator.Play("Base Layer.PlayerIdle", 0, 0);
            animator.Update(0);
            Require(right.enabled && left.sprite.name == "RookSide_boot" && right.sprite.name == "RookSide_boot" &&
                left.sortingOrder == 2 && right.sortingOrder == 2 &&
                Mathf.Abs(left.transform.localPosition.x * 46 + 7) < .05f &&
                Mathf.Abs(right.transform.localPosition.x * 46 - 7) < .05f, "停步恢复侧身双脚");
            var footprint = player.transform.Find("Footprint");
            Vector3 footBaseLeft = player.transform.InverseTransformPoint(
                left.transform.TransformPoint(Vector3.down * (3f / 46f)));
            Vector3 footBaseRight = player.transform.InverseTransformPoint(
                right.transform.TransformPoint(Vector3.down * (3f / 46f)));
            Require(footprint && Mathf.Abs(footprint.localScale.x - .68f) <= .08f &&
                Mathf.Abs(footBaseLeft.y - footprint.localPosition.y) <= .05f &&
                Mathf.Abs(footBaseRight.y - footprint.localPosition.y) <= .05f,
                "静止双脚脚底贴合 0.68 宽软影");
            Capture(canvas, "RookSideIdle");
            var gripDirections = new[]
            {
                Vector2.right, new Vector2(1, 1).normalized, Vector2.up, new Vector2(-1, 1).normalized,
                Vector2.left, new Vector2(-1, -1).normalized, Vector2.down, new Vector2(1, -1).normalized,
                new Vector2(1, 1.73f).normalized, new Vector2(-1, 1.73f).normalized
            };
            for (int grip = 0; grip < gripDirections.Length; grip++)
            {
                if (grip == 8)
                {
                    // 跑步最高帧检验短枪能否越过头盔斜上角。
                    animator.SetBool("isMoving", true);
                    animator.Play("Base Layer.PlayerMove", 0, 4.5f / 12f);
                    animator.Update(0);
                }
                var direction = gripDirections[grip];
                player.SendMessage("UpdateWeaponAim", direction);
                skin.SendMessage("LateUpdate");
                var muzzle = player.DE.BulletSpawnPoint;
                Require(muzzle, $"DE 握点枪口引用 {grip}");
                Vector3 localMuzzle = player.transform.InverseTransformPoint(muzzle.position);
                Vector3 localAim = player.transform.InverseTransformVector(direction).normalized;
                float extension = Vector3.Dot(localMuzzle, localAim);
                Require(Vector2.Dot(muzzle.TransformVector(Vector3.right).normalized, direction) > .96f &&
                    extension > (direction.y > .8f ? .86f : .48f),
                    $"DE 握点与枪口伸出 {grip}");
                Capture(canvas, $"RookGrip{grip}");
            }
            animator.SetBool("isMoving", false);
            animator.Play("Base Layer.PlayerIdle", 0, 0);
            animator.Update(0);
            player.enabled = true;
            player.transform.position = position;
            player.SelfRigidbody2D.velocity = velocity;
            player.SendMessage("UpdateWeaponAim", aim);
            skin.SendMessage("LateUpdate");
        }

        // 第二章的环境图层由房间类型和普通房序共同决定。逐关检查实际拼出的地面、墙片、灯箱和地面标识。
        private static string CheckTraxusDecks(bool capture)
        {
            var map = MapController.instance;
            int level = Global.currentDifficulty - 3;
            Require(level >= 0 && level <= 2, "特莱克斯关卡索引");
            var walls = map.wallTilemap;
            var rows = walls.GetComponentsInChildren<Tilemap>().Where(t => t != walls)
                .ToDictionary(t => t.cellBounds.yMin);
            var rooms = FindObjectsOfType<Room>().Where(r => r.roomConfig != null)
                .OrderBy(r => r.roomGenerateConfig.roomPosY).ThenBy(r => r.roomGenerateConfig.roomPosX).ToArray();
            var firstWard = map.DynamicDoorLayout[0, 0].doorDirections.FirstOrDefault() switch
            {
                MapController.Direction.Up => map.RoomGrid[0, 1],
                MapController.Direction.Down => map.RoomGrid[0, -1],
                MapController.Direction.Left => map.RoomGrid[-1, 0],
                _ => map.RoomGrid[1, 0]
            };
            var wards = rooms.Where(r => r.roomConfig.roomType == RoomType.NormalRoom)
                .OrderByDescending(r => r == firstWard).ToArray();
            int normalCount = rooms.Count(r => r.roomConfig.roomType == RoomType.NormalRoom);
            Require(normalCount == 4 || (level == 0 && normalCount == 5),
                $"特莱克斯 2-{level + 1} 普通房模板数量");
            // 逐格验证只在失败时报告，避免每次重载产生数千条堆栈。
            void CheckCell(bool ok, string label)
            {
                if (!ok) throw new InvalidOperationException(label);
            }
            var layout = new System.Text.StringBuilder();
            var floorNames = new System.Collections.Generic.HashSet<string>();
            var billboards = new System.Collections.Generic.HashSet<int>();
            var sprays = new System.Collections.Generic.HashSet<string>();
            var inlays = new System.Collections.Generic.HashSet<string>();
            var productCells = new System.Collections.Generic.HashSet<Vector3Int>();
            var wallVariants = new System.Collections.Generic.HashSet<int>();
            int ads = 0, links = 0;
            int badges = 0, presses = 0;
            foreach (var room in rooms)
            {
                int w = room.roomConfig.Width, h = room.roomConfig.Height;
                var center = room.transform.position;
                var origin = walls.WorldToCell(center) - new Vector3Int(w / 2, h / 2, 0);
                origin.z = 0;
                var floorTransform = room.transform.Find("FoundryDeck");
                Require(floorTransform, $"2-{level + 1} {room.roomConfig.roomType} 有特莱克斯地面");
                var floor = floorTransform.GetComponent<SpriteRenderer>();
                string expectedFloor = room.roomConfig.roomType switch
                {
                    RoomType.InitRoom => "Dock" + (level + 1),
                    RoomType.ChestRoom => "Cargo" + (level + 1),
                    RoomType.ShopRoom => "Trade" + (level + 1),
                    RoomType.BossRoom => "Shaft" + (level + 1),
                    _ => "Line" + (level + 1) + (Array.IndexOf(wards, room) + 1)
                };
                var art = floor.sprite;
                Require(art && art.name == expectedFloor && floorNames.Add(art.name) && art.pixelsPerUnit == 32 &&
                    art.rect.size == new Vector2(w * 32, h * 32) && art.texture.filterMode == FilterMode.Point &&
                    floor.transform.position == center && room.transform.Find("LightPools"),
                    $"2-{level + 1} {room.roomConfig.roomType} {expectedFloor} 原生地面与灯光");
                layout.Append(origin).Append(art.name);
                int roomAds = 0;
                for (int y = 0; y < h; y++)
                {
                    int next = -1, remaining = 0;
                    for (int x = 0; x < w; x++)
                    {
                        var cell = origin + new Vector3Int(x, y, 0);
                        if (!walls.HasTile(cell))
                        {
                            CheckCell(remaining == 0, "特莱克斯灯箱避开门洞");
                            continue;
                        }
                        var sprite = rows[cell.y].GetSprite(cell);
                        CheckCell(sprite && sprite.name.StartsWith("FoundryPanel") && sprite.rect.size == new Vector2(32, 48) &&
                            sprite.pixelsPerUnit == 32 && sprite.pivot == new Vector2(16, 0), "特莱克斯墙片为 32×48 并贴齐墙脚");
                        int tile = int.Parse(sprite.name.Substring("FoundryPanel".Length));
                        layout.Append(',').Append(tile);
                        bool horizontal = y == 0 || y == h - 1;
                        bool vertical = x == 0 || x == w - 1;
                        bool pipe = !horizontal && walls.HasTile(cell + Vector3Int.down);
                        if (tile == 28) presses++;
                        if (tile == 17 || tile == 25)
                        {
                            badges++;
                            var side = tile == 17 ? (y == 0 ? MapController.Direction.Down : MapController.Direction.Up)
                                : (x == 0 ? MapController.Direction.Left : MapController.Direction.Right);
                            bool opening = room.roomGenerateConfig.doorDirections.Contains(side);
                            int distance = tile == 17 ? Mathf.Abs(x - w / 2) : Mathf.Abs(y - h / 2);
                            CheckCell((tile == 17 ? horizontal : vertical) && distance == (opening ? 2 : 0),
                                "特莱克斯标识限真实门洞两侧或实墙中央");
                        }
                        if (tile == 33 || tile == 34)
                        {
                            CheckCell(!pipe, "特莱克斯斜撑和轮毂只用于横墙或外露端");
                            wallVariants.Add(tile);
                        }
                        if (tile == 26 || tile == 27)
                        {
                            CheckCell(pipe, "特莱克斯套筒和散热罩只用于纵墙");
                            wallVariants.Add(tile);
                        }
                        bool billboard = tile == 0 || tile == 7 || tile == 35 ||
                            (tile >= 42 && tile <= 77 && (tile - 42) % 7 == 0);
                        if (billboard)
                        {
                            Require(remaining == 0 && billboards.Add(tile), "特莱克斯长屏连续且本关无重复");
                            roomAds++;
                            next = tile;
                            remaining = 7;
                        }
                        if (remaining > 0)
                        {
                            Require(tile == next++, "特莱克斯长屏画格连续");
                            remaining--;
                        }
                        else CheckCell((tile >= 14 && tile <= 27) || (tile >= 28 && tile <= 34) ||
                            (tile >= 36 && tile <= 41), "特莱克斯墙片索引在墙板或设备范围内");
                    }
                    CheckCell(remaining == 0, "特莱克斯长屏未截断");
                }
                Require(roomAds <= 2, $"{art.name} 每房最多两块长屏");
                ads += roomAds;

                var inlay = room.transform.Find("ProductInlay")?.GetComponent<SpriteRenderer>();
                var spray = room.transform.Find("FloorSpray")?.GetComponent<SpriteRenderer>();
                Require(spray && spray.sprite && spray.sprite.name.StartsWith("Spray") &&
                    spray.sprite.rect.size == new Vector2(144, 48) && spray.sprite.pixelsPerUnit == 32 &&
                    spray.sprite.texture.filterMode == FilterMode.Point && spray.sortingOrder == -94 &&
                    sprays.Add(spray.sprite.name), $"{art.name} 有独立跨缝喷漆");
                if (inlay)
                {
                    Require(inlay.sprite && inlay.sprite.name.StartsWith("Product") &&
                        inlay.sprite.rect.size == new Vector2(64, 32) && inlay.sprite.pixelsPerUnit == 32 &&
                        inlay.sprite.texture.filterMode == FilterMode.Point && inlay.sortingOrder == -94 &&
                        inlays.Add(inlay.sprite.name), $"{art.name} 双格铭牌唯一且为原生像素尺寸");
                    var bounds = inlay.bounds;
                    var epsilon = new Vector3(.001f, .001f, 0);
                    var first = walls.WorldToCell(bounds.min + epsilon);
                    var last = walls.WorldToCell(bounds.max - epsilon);
                    Require(Vector2.Distance(bounds.size, new Vector2(2, 1)) < .001f &&
                        last.x - first.x == 1 && last.y == first.y && first.x >= origin.x && last.x < origin.x + w &&
                        first.y >= origin.y && first.y < origin.y + h, $"{art.name} 双格铭牌覆盖两块同层地砖");
                    for (int x = first.x; x <= last.x; x++)
                    {
                        var cell = new Vector3Int(x, first.y, 0);
                        Require(!walls.HasTile(cell) && !walls.HasTile(cell + Vector3Int.down) && productCells.Add(cell),
                            $"{art.name} 双格铭牌不压墙或其他标识");
                    }
                    layout.Append('|').Append(inlay.sprite.name).Append('@').Append(first);
                    if (capture) GateShot(bounds.center, "Traxus" + inlay.sprite.name + "-" + art.name);
                }
                if (room.roomConfig.roomType == RoomType.InitRoom || room.roomConfig.roomType == RoomType.ChestRoom ||
                    room.roomConfig.roomType == RoomType.ShopRoom)
                    Require(inlay, $"2-{level + 1} 出生、宝箱与商店各有双格铭牌");
                if (room.roomConfig.roomType == RoomType.BossRoom) Require(!inlay && roomAds == 0, "Boss 出口墙面保持清晰");
                layout.Append(spray.sprite.name).Append(spray.transform.localPosition);
                var ink = spray.bounds;
                var low = walls.WorldToCell(ink.min + new Vector3(.001f, -.499f));
                var high = walls.WorldToCell(ink.max - new Vector3(.001f, .001f));
                for (int x = low.x; x <= high.x; x++)
                for (int y = low.y; y <= high.y; y++)
                    CheckCell(!walls.HasTile(new Vector3Int(x, y, 0)) && !productCells.Contains(new Vector3Int(x, y, 0)),
                        $"{art.name} 喷漆避开墙和铭牌");
                if (capture)
                {
                    GateShot(center, "TraxusDeck-" + art.name);
                    if (room == firstWard || room.roomConfig.roomType == RoomType.InitRoom)
                        GateShot(center + Vector3.up * 6, "TraxusWall-" + art.name);
                    GateShot(ink.center, "TraxusPaint-" + art.name);
                }
                foreach (Transform child in room.transform)
                    if (child.name == "LinkH" || child.name == "LinkV")
                    {
                        links++;
                        if (capture) GateShot(child.position, "TraxusLink" + child.name.Last());
                    }
            }
            void CheckCorridor(Room current, Room next, bool horizontal)
            {
                var from = walls.WorldToCell(current.transform.position);
                var to = walls.WorldToCell(next.transform.position);
                int start, length, across;
                if (horizontal)
                {
                    start = from.x + (current.roomConfig.Width + 1) / 2;
                    length = to.x - (next.roomConfig.Width - 1) / 2 - start;
                    across = from.y;
                }
                else
                {
                    start = from.y + (current.roomConfig.Height - 1) / 2 + 1;
                    length = to.y + (next.roomConfig.Height - 1) / 2 - next.roomConfig.Height - start + 1;
                    across = from.x;
                }
                Require(length > 0, "特莱克斯房间通道长度为正");
                for (int i = 0; i < length; i++)
                {
                    var cell = horizontal ? new Vector3Int(start + i, across, 0) : new Vector3Int(across, start + i, 0);
                    for (int side = -1; side <= 1; side++)
                    {
                        var walk = horizontal ? cell + Vector3Int.up * side : cell + Vector3Int.right * side;
                        CheckCell(map.floorTilemap.HasTile(walk), "特莱克斯整条连接通道无地板断格");
                    }
                    var wallA = horizontal ? cell + Vector3Int.up * 2 : cell + Vector3Int.right * 2;
                    var wallB = horizontal ? cell + Vector3Int.down * 2 : cell + Vector3Int.left * 2;
                    CheckCell(walls.HasTile(wallA) && walls.HasTile(wallB), "特莱克斯连接通道两侧围墙连续");
                }
                if (next.roomConfig.roomType == RoomType.BossRoom || current.roomConfig.roomType == RoomType.BossRoom)
                {
                    Debug.Log($"[PB] Traxus Boss corridor {(horizontal ? "horizontal" : "vertical")} length={length}");
                    if (capture)
                    {
                        var middle = horizontal ? new Vector3(start + length * .5f, across, 0) :
                            new Vector3(across, start + length * .5f, 0);
                        GateShot(walls.CellToWorld(Vector3Int.RoundToInt(middle)), "TraxusBossCorridor" + length);
                    }
                }
            }
            map.DynamicDoorLayout.ForEach((x, y, config) =>
            {
                var current = map.RoomGrid[x, y];
                if (config.doorDirections.Contains(MapController.Direction.Right))
                    CheckCorridor(current, map.RoomGrid[x + 1, y], true);
                if (config.doorDirections.Contains(MapController.Direction.Up))
                    CheckCorridor(current, map.RoomGrid[x, y + 1], false);
            });
            Require(ads == 4 && billboards.Count == 4, $"2-{level + 1} 四块不同长屏");
            Debug.Log($"[PB] 2-{level + 1} 墙面标识共 {badges + presses + ads} 处，墙牌 {badges}，压力机 {presses}，长屏 {ads}");
            Require(wallVariants.SetEquals(new[] { 26, 27, 33, 34 }),
                $"2-{level + 1} 普通墙面包含四种横纵墙片 26、27、33、34");
            Require(inlays.Count == 3 && rooms.Count(r => r.transform.Find("ProductInlay")) == 3,
                $"2-{level + 1} 出生房、宝箱房、商店各一枚双格铭牌");
            Require(inlays.IsSubsetOf(billboards.Select(first => "Product" + (first switch
                { 0 => 0, 7 => 1, 35 => 2, _ => 3 + (first - 42) / 7 }))),
                $"2-{level + 1} 铭牌与本关设备广告对应");
            Require(sprays.Count == rooms.Length, $"2-{level + 1} 每房喷漆款式互不重复");
            Require(links == rooms.Length - 1 && map.GetComponentsInChildren<DeckParallax>().Length == 1,
                $"2-{level + 1} 过道完整且独立下层甲板");
            var deck = map.GetComponentInChildren<DeckParallax>().GetComponent<SpriteRenderer>();
            var motion = deck.sharedMaterial;
            Require(motion && motion == Resources.Load<Material>("Traxus02/DeckMotion") &&
                motion.shader.isSupported && !ShaderUtil.ShaderHasError(motion.shader) &&
                deck.drawMode == SpriteDrawMode.Tiled && deck.sprite.rect.size == new Vector2(768, 768) &&
                deck.sprite.texture.filterMode == FilterMode.Point,
                $"2-{level + 1} 下层甲板使用锁轮材质和原生像素平铺");
            Require(motion.GetFloat("_PulseSeconds") * 8 < motion.GetFloat("_LampPeriod") &&
                motion.GetFloat("_WheelA") != 0 && motion.GetFloat("_WheelB") != 0,
                $"2-{level + 1} 两台锁轮启用，八组灯的亮起时间不重叠");
            return layout.ToString();
        }

        private static IEnumerable CheckChapterShopAndChest(RunSaveData save, bool restored)
        {
            bool cryo = Global.currentDifficulty >= 6;
            string prefix = cryo ? "Arachne" : "Traxus";
            string path = cryo ? "Arachne03/" : "Traxus02/";
            phase = prefix + " 商店与宝箱";
            var rooms = FindObjectsOfType<Room>().Where(r => r.roomConfig != null).ToArray();
            var chestRoom = rooms.Single(r => r.roomConfig.roomType == RoomType.ChestRoom);
            var shopRoom = rooms.Single(r => r.roomConfig.roomType == RoomType.ShopRoom);
            var chest = chestRoom.GetComponentInChildren<Chest>();
            var shops = shopRoom.GetComponentsInChildren<ShopItem>();
            var shop = shops.First();
            var shopSave = save.rooms.Single(r => r.roomType == (int)RoomType.ShopRoom);
            var chestSave = save.rooms.Single(r => r.roomType == (int)RoomType.ChestRoom);
            Require(chest && shop, prefix + " 有宝箱和货架");
            var view = chest.GetComponentInChildren<TraxusCaseView>();
            Require(view && view.GetComponent<SpriteRenderer>(), "CargoCase(Clone) 有 TraxusCaseView 与 SpriteRenderer");
            var caseRenderer = view.GetComponent<SpriteRenderer>();
            var lamp = view.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            var stand = shop.transform.Find("Base").GetComponent<SpriteRenderer>();
            Require(caseRenderer.sprite && caseRenderer.sprite.texture == Resources.Load<Texture2D>(path + "CaseMotion") &&
                stand.sprite == Resources.Load<Sprite>(path + "StandEmpty"), prefix + " 使用本章图集与空台");
            if (restored)
            {
                Require(!chest.CanInteract && caseRenderer.sprite.name == "Case15" && !lamp.enabled,
                    "跨场景读档保留空箱且不重播光效");
                Require(shops.Length == 3 && !shop.CanInteract && !shop.Icon.gameObject.activeSelf &&
                    !shop.PriceText.gameObject.activeSelf && stand.sprite.name == "StandEmpty" &&
                    shops.Skip(1).All(s => s.CanInteract), "跨场景读档保留售罄空台和其余商品");
                shopRoom.CollectSaveState(shopSave);
                chestRoom.CollectSaveState(chestSave);
                Require(chestSave.chestCollected && shopSave.collectedShopItems.SequenceEqual(new[] { 0 }) &&
                    shopSave.shopGoodsIndices.SequenceEqual(new[] { 2, 0, 1 }), "连续保存不丢空箱、不挪货架索引");
                GateShot(shopRoom.transform.position, prefix + "ShopRestored");
                yield break;
            }
            Require(caseRenderer.sprite && caseRenderer.sprite.name == "Case00" && lamp && lamp.enabled,
                "关闭宝箱显示 Case00 并含 Light2D 子级");
            GateShot(chestRoom.transform.position, prefix + "CaseClosed");

            // 未刷新货架保持空置，随后用索引 2 固定上架以覆盖显示和购买路径。
            shopRoom.CollectSaveState(shopSave);
            Require(shopSave.collectedShopItems.Count == 0 && shop.GetSelectedGoodsIndex() == -1 &&
                !shop.CanInteract && stand.sprite.name == "StandEmpty",
                "未刷新货架保持空台，不记为售罄");
            shopSave.collectedShopItems.Add(0);
            shopRoom.RestoreSaveState(shopSave); // 旧档会把未刷新的 -1 也记为售罄。
            shop.RestoreGoods(2);
            shops[1].RestoreGoods(0);
            shops[2].RestoreGoods(1);
            yield return null;
            Require(shop.GetSelectedGoodsIndex() == 2 && shop.CanInteract && shop.Icon.gameObject.activeSelf &&
                shop.PriceText.gameObject.activeSelf && !string.IsNullOrEmpty(shop.PriceText.text) &&
                stand.sprite == Resources.Load<Sprite>(path + "StandReady"),
                "恢复商品后货品和价格同步显示");
            GateShot(shopRoom.transform.position, prefix + "ShopReady");
            int price = int.Parse(shop.PriceText.text);
            int oldCoins = Global.Coin.Value;
            Global.Coin.Value = Mathf.Max(oldCoins, price + 10);
            if (Global.PureBloodCapacity <= 0)
            {
                shop.OnInteract();
                Require(shop.CanInteract && stand.sprite.name == "StandReady", "血甲满时购买失败不熄灭展台");
                Global.ApplyHealthLoss(2);
            }
            shop.OnInteract();
            shop.OnInteract();
            Require(!shop.CanInteract && shop.GetSelectedGoodsIndex() == 2 &&
                !shop.Icon.gameObject.activeSelf && !shop.PriceText.gameObject.activeSelf &&
                stand.sprite.name == "StandEmpty" && Global.Coin.Value == Mathf.Max(oldCoins, price + 10) - price,
                "购买一件后扣款、隐藏图标价格且货架售罄");
            float settle = Time.time + .7f;
            while (Time.time < settle) yield return null;
            GateShot(shopRoom.transform.position, prefix + "ShopSold");
            shopRoom.CollectSaveState(shopSave);
            Require(shopSave.shopGoodsIndices.Contains(2) && shopSave.collectedShopItems.Contains(0),
                "已购货架将商品索引和售罄状态写入房间存档");

            // 恢复测试金币，避免影响后续战斗结算。
            Global.Coin.Value = oldCoins;
            var clock = Time.captureDeltaTime;
            try
            {
                bool record = Environment.GetEnvironmentVariable("PB_CAPTURE_CASE") == "1";
                int rate = record ? 60 : cryo ? 30 : 60;
                Time.captureDeltaTime = 1f / rate;
                int rewards = FindObjectsOfType<WeaponUnlockBase>().Length;
                chest.OnInteract();
                chest.OnInteract();
                Require(!chest.CanInteract, "开箱交互立即锁定，连续触发不会重复开箱");
                var started = Time.frameCount;
                string previous = caseRenderer.sprite.name;
                bool intermediate = false;
                float peak = 0;
                int total = rate * 8 / 5;
                for (int i = 0; i < total; i++)
                {
                    yield return null;
                    peak = Mathf.Max(peak, lamp.intensity);
                    if (i == rate / 3)
                        Require(FindObjectsOfType<WeaponUnlockBase>().Length == rewards, "强光阶段武器尚未生成");
                    string frame = caseRenderer.sprite ? caseRenderer.sprite.name : "";
                    if (frame != previous && frame != "Case00" && frame != "Case15") intermediate = true;
                    previous = frame;
                    if (record && (i + 1) % 3 == 0 && i < 90)
                        GateShot(chestRoom.transform.position, $"{prefix}Case{i + 1:000}");
                }
                Require(intermediate && caseRenderer.sprite && caseRenderer.sprite.name == "Case15",
                    "开箱经过中间帧并停在 Case15");
                Require(peak > .8f && !lamp.enabled && !chest.CanInteract, "箱内点光增亮后熄灭，交互保持锁定");
                Require(FindObjectsOfType<WeaponUnlockBase>().Length == rewards + 1, "重复交互只生成一把武器");
                GateShot(chestRoom.transform.position, prefix + "CaseOpen");
                chestRoom.CollectSaveState(chestSave);
                Require(chestSave.chestCollected, "已开宝箱状态写入房间存档");
                Debug.Log($"[PB] {prefix}Case fps={rate} animationFrames={total} startFrame={started}");
            }
            finally { Time.captureDeltaTime = clock; }
        }

        private static IEnumerable CheckDungeon(Player player, string chapter)
        {
            phase = chapter + " 地牢";
            yield return null;
            var map = MapController.instance;
            var walls = map.wallTilemap;
            var ground = map.floorTilemap;
            var rows = walls.GetComponentsInChildren<Tilemap>().Where(t => t != walls)
                .ToDictionary(t => t.cellBounds.yMin);
            var start = FindObjectsOfType<Room>().First(r => r.roomConfig.roomType == RoomType.InitRoom);
            Vector3Int center = walls.WorldToCell(start.transform.position);
            Vector3Int low = center + new Vector3Int(-6, -9, 0);
            Vector3Int high = low + Vector3Int.up * 18;
            foreach (var room in FindObjectsOfType<Room>().Where(r => r.roomConfig != null))
            {
                var gates = room.GetComponentsInChildren<SlidingGate>();
                Require(gates.Length == room.roomGenerateConfig.doorDirections.Count &&
                    gates.All(g => g.Closure == 0 && g.transform.Find("Frame").GetComponent<SpriteRenderer>().sprite.texture.name ==
                        chapter + (g.Vertical ? "GateV" : "GateH")) &&
                    room.GetComponentsInChildren<Door>(true).All(b => !b.gameObject.activeSelf),
                    $"B8 {chapter} {room.roomConfig.roomType} 门框、朝向与初始通行");
            }
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var cell in ground.cellBounds.allPositionsWithin)
            {
                if (ground.HasTile(cell)) seen.Add(ground.GetSprite(cell).name);
                if (rows.TryGetValue(cell.y, out var row) && row.HasTile(cell)) seen.Add(row.GetSprite(cell).name);
                if (seen.Count >= 12 && Enumerable.Range(0, 6).All(i => seen.Contains(chapter + "Floor" + i) &&
                    seen.Contains(chapter + "Wall" + i))) break;
            }
            Require(Enumerable.Range(0, 6).All(i => seen.Contains(chapter + "Floor" + i) &&
                seen.Contains(chapter + "Wall" + i)), chapter + " 实际铺设六种墙和六种地砖");
            if (chapter == "Clinic" && Global.currentDifficulty == 0)
            {
                var bay = map.ClinicRoom;
                Require(bay && bay.transform.Find("SterileDeck") && map.GetComponentInChildren<DeckParallax>() &&
                    bay.GetComponentsInChildren<SlidingGate>().Length ==
                    bay.roomGenerateConfig.doorDirections.Count, "首战医疗舱每个出口一组门锁与独立下层甲板");
                Require(player.GetComponent<ReclaimerPresentation>() &&
                    player.PlayerAnimator.transform.Find("WholeBody/Body").GetComponent<SpriteRenderer>().sprite.rect.size == new Vector2(48, 48) &&
                    !player.Arm.Find("Weapon/Rook grip") &&
                    player.PlayerAnimator.transform.Find("BladeAim/Hilt").GetComponent<SpriteRenderer>().sprite.name == "Rook_hilt",
                    "Rook 无手臂独立持枪与袖剑绑定");
                foreach (var step in CheckRook(player)) yield return step;
            }
            else if (chapter == "Foundry")
                Require(!map.ClinicRoom && map.GetComponentInChildren<DeckParallax>() &&
                    !start.transform.Find("SterileDeck"), "跨章切换到特莱克斯下层甲板");
            else if (chapter != "Clinic")
                Require(!map.ClinicRoom && map.GetComponentInChildren<DeckParallax>() && start.transform.Find("ReactorDeck"), "跨章切换至阿拉克尼低温井");
            Require(map.GetComponentsInChildren<SpriteRenderer>().Count(sr => sr.name == "FrostRim") ==
                (chapter == "Reactor" ? 1 : 0), chapter + " 仅第三章启用一层霜雾");
            var floor = ground.GetSprite(center);
            Require(floor && floor.name.StartsWith(chapter) && floor.rect.size == new Vector2(32, 32) &&
                floor.pixelsPerUnit == 32, chapter + " 地砖尺寸与章节");
            var sprite = rows[low.y].GetSprite(low);
            Require(sprite && sprite.name.StartsWith(chapter) && sprite.pivot == new Vector2(16, 0) &&
                sprite.rect.size == new Vector2(32, 48) && sprite.pixelsPerUnit == 32 &&
                rows[low.y].tileAnchor == new Vector3(.5f, 0, 0), chapter + " 墙脚锚点与 32×48 精灵");
            Require(!walls.GetComponent<TilemapRenderer>().enabled &&
                walls.GetColliderType(low) == Tile.ColliderType.Grid &&
                !rows.Values.Any(t => t.GetComponent<Collider2D>()), "逻辑墙保留，视觉行无碰撞");
            var group = player.GetComponent<UnityEngine.Rendering.SortingGroup>();
            var lower = rows[low.y].GetComponent<TilemapRenderer>();
            var upper = rows[high.y].GetComponent<TilemapRenderer>();
            var orders = rows.OrderBy(p => p.Key).Select(p => p.Value.GetComponent<TilemapRenderer>().sortingOrder).ToArray();
            Require(group && group.sortingLayerID == lower.sortingLayerID &&
                orders.Zip(orders.Skip(1), (a, b) => a > b).All(descending => descending),
                "墙行从上至下绘制，与玩家同层");
            Vector3 old = player.transform.position;
            Vector3Int corner = low + Vector3Int.left * 3;
            Require(rows[low.y].HasTile(corner) && rows[low.y + 1].HasTile(corner + Vector3Int.up) &&
                rows[low.y].GetCellCenterWorld(corner) + Vector3.up ==
                rows[low.y + 1].GetCellCenterWorld(corner + Vector3Int.up), "连续竖墙的脚点恰好相差一格");
            Vector3 behind = walls.GetCellCenterWorld(low + Vector3Int.up);
            player.transform.position = behind;
            Physics2D.SyncTransforms();
            yield return null;
            var hit = Physics2D.Linecast(behind + Vector3.up * .25f, behind + Vector3.down, LayerMask.GetMask("Wall"));
            Require(hit.collider && Mathf.Abs(hit.point.y - (behind.y - .5f)) < .04f &&
                !Physics2D.Linecast(behind - Vector3.up * .25f, behind + Vector3.right - Vector3.up * .25f, LayerMask.GetMask("Wall")).collider,
                "底部 32 像素保留碰撞，顶面伸出的 16 像素可横穿");
            Require(group.sortingOrder < lower.sortingOrder && rows[low.y].GetColor(low).a < .7f,
                "玩家走到墙后被遮挡，局部墙面变淡");
            void Shot(string side)
            {
                var camera = Camera.main;
                Vector3 saved = camera.transform.position;
                Vector3 target = player.transform.position;
                camera.transform.position = new Vector3(target.x + 3, target.y + (side == "Front" ? -2 : 2), saved.z);
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), chapter + (DarkLevelController.IsDarkLevel ? "Dark" : "") + side);
                camera.transform.position = saved;
            }
            Shot("Behind");

            // 两只真实敌人横跨同一墙格。关闭 AI，冻结物理，单独检查共享遮挡和退出清理。
            float scale = Time.timeScale;
            Time.timeScale = 0;
            GameObject PlaceEnemy(float dx)
            {
                var enemy = EnemyFactory.EnemyByScore(1);
                enemy.GetComponent<Enemy>().enabled = false;
                enemy.transform.position = behind + new Vector3(dx, .12f);
                enemy.SetActive(true);
                Physics2D.SyncTransforms();
                return enemy;
            }
            float alpha = rows[low.y].GetColor(low).a;
            var left = PlaceEnemy(.91f);
            var right = PlaceEnemy(2.09f);
            var shared = low + Vector3Int.right + Vector3Int.right;
            yield return null;
            Require(left.GetComponent<DungeonDepth>() && right.GetComponent<DungeonDepth>() &&
                Mathf.Approximately(rows[low.y].GetColor(shared).a, alpha) &&
                Mathf.Approximately(rows[low.y].GetColor(low + Vector3Int.right).a, alpha),
                "敌人与玩家使用相同透明度");
            Shot("Enemies");
            player.transform.position += Vector3.up;
            right.transform.position += Vector3.left * .55f;
            left.transform.position += Vector3.right * .64f;
            Physics2D.SyncTransforms();
            yield return null;
            Require(rows[low.y].GetColor(low).a == 1 && rows[low.y].GetColor(shared).a < .7f,
                "玩家离开只恢复自己的墙格");
            left.SetActive(false);
            yield return null;
            Require(rows[low.y].GetColor(shared).a < .7f, "一只敌人停用后仍保留另一只的遮挡");
            Destroy(left);
            Destroy(right);
            yield return null;
            yield return null;
            Require(rows[low.y].GetColor(shared).a == 1, "最后一只敌人销毁后恢复墙格");
            Time.timeScale = scale;
            player.transform.position = walls.GetCellCenterWorld(high + Vector3Int.down);
            Physics2D.SyncTransforms();
            yield return null;
            Require(group.sortingOrder > upper.sortingOrder && rows[low.y].GetColor(low).a == 1,
                "玩家站在墙前，先前遮挡格恢复不透明");
            Shot("Front");
            player.transform.position = old;
            Physics2D.SyncTransforms();
            yield return null;
        }

        private static IEnumerable CheckGuide(Component owner, bool paused)
        {
            var entry = owner.transform.Find("BtnControlGuide").GetComponent<UnityEngine.UI.Button>();
            var guide = owner.GetComponentInChildren<ControlGuide>(true);
            float scale = Time.timeScale;
            Require(entry.IsInteractable() && guide && !guide.Visible, "操作指南入口可用，初始关闭");
            ClickGuideButton(entry);
            yield return null;
            var binding = new SerializedObject(guide);
            var chapters = binding.FindProperty("chapters");
            Require(guide.isActiveAndEnabled && Global.IsGamePaused && chapters.arraySize == 5,
                "操作指南打开并锁定玩家输入");
            if (paused)
            {
                ((PausePageController)owner).ToggleReport();
                Require(!owner.GetComponentInChildren<CombatSheet>(true).Visible, "指南拦截战报");
            }
            for (int i = 0; i < chapters.arraySize; i++)
            {
                var chapter = chapters.GetArrayElementAtIndex(i);
                var tab = (UnityEngine.UI.Button)chapter.FindPropertyRelative("tab").objectReferenceValue;
                ClickGuideButton(tab);
                Canvas.ForceUpdateCanvases();
                var page = (GameObject)chapter.FindPropertyRelative("page").objectReferenceValue;
                var pictures = page.GetComponentsInChildren<UnityEngine.UI.RawImage>();
                Require(page.activeInHierarchy && pictures.Length == (i == 4 ? 3 : 1) &&
                    pictures.All(p => p.texture) &&
                    guide.GetComponentsInChildren<UnityEngine.UI.RawImage>().Length == pictures.Length,
                    "指南图文页 " + (i + 1));
                if (i == 2)
                {
                    var armorLabels = page.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                        .Where(t => t.text.Contains("血甲")).ToArray();
                    Require(armorLabels.Length >= 2 && armorLabels.All(t =>
                        t.preferredWidth <= t.rectTransform.rect.width + 1 &&
                        t.preferredHeight <= t.rectTransform.rect.height + 1), "指南血甲规则与示例完整可见");
                }
                if (i == 4)
                {
                    var labels = page.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
                    Require(labels.Any(t => t.text == "Alt") && labels.Any(t => t.text.Contains("绿色棱镜")) &&
                        labels.All(t => t.font && t.font.name == "fusion-pixel SDF (small)" && !t.isTextOverflowing),
                        "升级指南包含棱镜与 Alt，small 字体无溢出");
                }
                if (!paused) Capture(owner.GetComponentInParent<Canvas>().rootCanvas, "Guide" + (i + 1));
            }
            ClickGuideButton((UnityEngine.UI.Button)binding.FindProperty("back").objectReferenceValue);
            Require(!guide.Visible && Global.IsGamePaused == paused && Time.timeScale == scale,
                paused ? "关闭指南保持战斗暂停" : "关闭指南返回主菜单");
        }

        private static IEnumerable CheckBloodArmor()
        {
            var original = new RunSaveData();
            Global.ExportTo(original);
            Global.ResetHealth(100);
            Require(Global.RealHP == 50 && Global.BloodArmor == 50, "生命上限均分");
            Global.ApplyHealthLoss(99);
            Require(Global.RealHP == 1 && Global.BloodArmor == 0, "先破甲再扣生命");
            Require(Global.AbsorbPureBlood(80) == 50 && Global.AbsorbPureBlood(10) == 0 &&
                Global.RealHP == 1 && Global.BloodArmor == 50 && Global.currentHP.Value == 51,
                "纯血最多恢复到 1 生命 + 50 血甲");
            var ui = GameUI.GUIInstance;
            var bar = ui.HealthBar;
            var armor = bar.transform.Find("BloodArmor").GetComponent<UnityEngine.UI.Image>();
            Canvas.ForceUpdateCanvases();
            Require(Mathf.Approximately(bar.HealthBarGreen.fillAmount, .01f) &&
                Mathf.Approximately(armor.fillAmount, .51f) && armor.color != bar.HealthBarGreen.color &&
                ui.HPText.text.Contains("血甲 50/50") && ui.HPText.text.Contains("生命 1/50"),
                "生命槽同槽双色，文本独立显示");
            Require(Mathf.Approximately(bar.HealthBarRed.fillAmount, .51f), "补甲后清除受伤残影");
            yield return null;
            Capture(ui.GetComponent<Canvas>(), "Armor");
            var split = new RunSaveData();
            Global.ExportTo(split);
            split = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(split));
            Global.ImportFrom(new RunSaveData { currentHP = 51, maxHP = 100 });
            Require(Global.RealHP == 50 && Global.BloodArmor == 1, "单池旧档优先保留真实生命");
            Global.ImportFrom(split);
            Require(Global.RealHP == 1 && Global.BloodArmor == 50 &&
                Mathf.Approximately(bar.HealthBarGreen.fillAmount, .01f), "相同总量读档恢复分池与显示");
            Global.ApplyHealthLoss(50);
            Require(Global.RealHP == 1 && Global.BloodArmor == 0, "血甲挡下全部伤害");
            PlayerUpgradeState.ApplyStat(StatType.MaxHP, 21);
            Require(Global.MaxRealHP == 60.5f && Global.MaxArmor == 60.5f &&
                Global.RealHP == 11.5f && Global.BloodArmor == 10.5f, "奇数生命升级同步均分且保留伤势");
            PlayerUpgradeState.ApplyStat(StatType.MaxHP, -21);
            Require(Global.MaxRealHP == 50 && Global.MaxArmor == 50 &&
                Global.RealHP == 1 && Global.BloodArmor == 0, "负强化同步均分且不致死");
            Global.ImportFrom(original);
        }

        private static IEnumerable CheckStitcher(Player player, Room room)
        {
            phase = "缝针同分池与锁线";
            var state = UnityEngine.Random.state;
            UnityEngine.Random.InitState(71);
            StitcherEnemy unit = null;
            int count = 0;
            for (int i = 0; i < 32; i++)
            {
                var candidate = EnemyFactory.EnemyByScore(3);
                if (candidate.TryGetComponent(out StitcherEnemy stitcher))
                {
                    count++;
                    if (!unit) { unit = stitcher; continue; }
                }
                else if (!candidate.GetComponent<ShootingEnemy>()) throw new Exception("未知的三分敌人");
                Destroy(candidate);
            }
            UnityEngine.Random.state = state;
            Require(count > 0 && count < 32 && !unit.gameObject.activeSelf, $"3 分池同时包含 Compiler 和缝针（缝针 {count}/32）");
            var origin = TestLane(room);
            player.transform.position = origin;
            unit.transform.position = origin + Vector3.right * 4;
            unit.Room = room;
            room.GetEnemies().Add(unit);
            unit.gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            var thread = unit.GetComponentInChildren<StitcherThread>(true);
            var shell = unit.transform.Find("Shell").GetComponent<SpriteRenderer>();
            var canvas = GameUI.GUIInstance.GetComponent<Canvas>();
            var start = Time.time;
            while (unit.Stage != StitcherEnemy.Phase.Tracing && Time.time - start < 2) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Tracing && thread.gameObject.activeInHierarchy &&
                !unit.GetComponentInChildren<EnemyBullet>(true), "缝针落针，无旧弹丸模板");
            var shield = new GameObject("缝针测试遮挡") { layer = LayerMask.NameToLayer("Wall") };
            shield.transform.position = origin + Vector3.right * 2;
            shield.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();
            yield return null;
            yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Tracing && thread.gameObject.activeSelf,
                "缝针落针后即使视线被墙阻挡也继续布线");
            Destroy(shield);
            yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Tracing, "撤除掩体不打断本次布线");
            start = Time.time;
            var pose = shell.sprite;
            Global.IsGamePaused = true;
            player.transform.position = origin + Vector3.right * 2.8f;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 6; i++) yield return null;
            Global.IsGamePaused = false;
            Require(unit.AnchorA == unit.AnchorB, "暂停冻结落针");
            while (unit.Stage == StitcherEnemy.Phase.Tracing && Time.time - start < 3)
            {
                player.transform.position = origin + Vector3.right * Mathf.Min(2.8f, (Time.time - start) * 4.5f);
                Physics2D.SyncTransforms();
                yield return null;
            }
            var a = unit.AnchorA;
            var b = unit.AnchorB;
            Require(unit.Stage == StitcherEnemy.Phase.Locked && Vector2.Distance(a, b) > 2.5f,
                "按玩家两次落点锁线");
            var ally = EnemyFactory.EnemyByScore(2).GetComponent<Enemy>();
            ally.enabled = false;
            ally.Room = room;
            ally.transform.position = (a + b) * .5f;
            room.GetEnemies().Add(ally);
            ally.gameObject.SetActive(true);
            float hp = ally.CurrentHealth;
            float before = CombatReport.Current.damageTaken;
            float locked = Time.time;
            while (Time.time - locked < .36f)
            {
                player.transform.position = (Vector3)b + Vector3.up * ((Time.time - locked) * 5);
                Physics2D.SyncTransforms();
                yield return null;
            }
            Capture(canvas, "StitcherLocked");
            Require(unit.AnchorA == a && unit.AnchorB == b, "锁线后移开不会重新瞄准");
            while (unit.Stage == StitcherEnemy.Phase.Locked && Time.time - start < 4) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Snapped && ally.CurrentHealth == hp - 60 &&
                CombatReport.Current.damageTaken == before, "引线穿过同伙，玩家离线避伤");
            yield return null;
            Require(ally.CurrentHealth == hp - 60, "收线只结算一次");
            room.GetEnemies().Remove(ally);
            Destroy(ally.gameObject);
            player.transform.position = origin;
            Physics2D.SyncTransforms();
            while (unit.Stage != StitcherEnemy.Phase.Locked && Time.time - start < 8) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Locked && Vector2.Distance(unit.AnchorA, unit.AnchorB) > 2,
                "原地停留时生成横线");
            var skills = player.GetComponent<SkillManager>();
            skills.SetFacingDirection(Vector2.right);
            Require(skills.TryUseSkillByName("翻滚"), "实际施放翻滚剪线");
            while (unit.Stage != StitcherEnemy.Phase.Stunned && Time.time - start < 9) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Stunned && shell.sprite != pose &&
                !thread.gameObject.activeSelf && CombatReport.Current.damageTaken == before &&
                HiddenBladeSettings.IsInExecutionRange(unit.CurrentHealth, unit.MaxHealth, unit.canBeExecuted),
                "剪断后瘫痪、露核、进入处决区且玩家无伤");
            var rolling = player.PlayerAnimator.transform.Find("WholeBody/Body").GetComponent<SpriteRenderer>();
            var phases = new System.Collections.Generic.HashSet<int>();
            while (skills.GetSkillByName("翻滚").IsRunning)
            {
                if (player.PlayerAnimator.GetCurrentAnimatorStateInfo(0).IsName("roll") &&
                    phases.Add(Mathf.FloorToInt(rolling.transform.parent.localEulerAngles.z / 45)) && phases.Count == 3)
                {
                    Require(rolling.transform.parent.Find("LegLeft").GetComponent<SpriteRenderer>().sprite.name == "RookSide_boot" &&
                        rolling.transform.parent.Find("LegRight").GetComponent<SpriteRenderer>().enabled,
                        "翻滚沿用侧身小脚");
                    Capture(canvas, "RookRoll");
                }
                yield return null;
            }
            yield return null;
            yield return null;
            Require(phases.Count >= 3 && Quaternion.Angle(rolling.transform.parent.localRotation, Quaternion.identity) < 2,
                "翻滚剪线时根节点转动并恢复");
            Capture(canvas, "StitcherStun");
            player.transform.position = unit.transform.position + Vector3.left * 1.5f;
            Require(TargetSelectEffect.TryFindTarget(player.transform.position, HiddenBladeSettings.Range,
                out var marked, out var lethal) && lethal && ReferenceEquals(unit, marked), "剪线后袖剑识别缝针为处决目标");
            player.transform.position = origin;
            unit.transform.position = origin + Vector3.right * 4;
            Physics2D.SyncTransforms();
            while (unit.Stage != StitcherEnemy.Phase.Locked && Time.time - start < 16) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Locked, "瘫痪恢复后重新锁线");
            // 前几间房可能拾取了护盾。固定成一层，验证挡下第一针后下一针正常扣血。
            player.ActivateShield(1, .1f);
            while (unit.Stage == StitcherEnemy.Phase.Locked && Time.time - start < 17) yield return null;
            Require(!player.ShieldSprite.enabled && CombatReport.Current.damageTaken == before,
                "护盾抵消收线并消耗一层");
            unit.transform.position = origin + Vector3.right * 4;
            Physics2D.SyncTransforms();
            while (unit.Stage != StitcherEnemy.Phase.Locked && Time.time - start < 22) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Locked, "破盾后再次落针");
            int stored = BloodBank.Instance.CurrentBloodAmount;
            while (unit.Stage == StitcherEnemy.Phase.Locked && Time.time - start < 23) yield return null;
            Require(CombatReport.Current.damageTaken == before + 3 && CombatReport.Current.lastHit == "缝针" &&
                BloodBank.Instance.CurrentBloodAmount == stored + 3, "留在线内受到三点伤害并转入血库");
            before = CombatReport.Current.damageTaken;
            unit.transform.position = origin + Vector3.right * 4;
            Physics2D.SyncTransforms();
            while (unit.Stage != StitcherEnemy.Phase.Locked && Time.time - start < 28) yield return null;
            Require(unit.Stage == StitcherEnemy.Phase.Locked, "再锁线后进行击杀打断检查");
            var corpse = unit.DeadBody.sprite;
            Global.currentNum.Value++;
            unit.TakeDamage(1000, Vector2.right);
            float died = Time.time;
            while (Time.time - died < 1) yield return null;
            Require(!unit && !thread && room.GetEnemies().Count == 0 && CombatReport.Current.damageTaken == before &&
                FindObjectsOfType<SpriteRenderer>().Any(r => r.sprite == corpse), "锁线中死亡移除威胁并留下碎壳");
        }

        private static IEnumerator Play()
        {
            OpeningEncounterChecks.Run();
            phase = "主菜单";
            Require(RunSaveManager.IsCombatSmoke && !RunSaveManager.HasSave, "测试目录 " + RunSaveManager.SaveDirectory);
            UIGameStartPanel menu;
            while (!(menu = FindObjectOfType<UIGameStartPanel>()) || !menu.BtnStartGame.IsInteractable()) yield return null;
            Capture(menu.GetComponentInParent<Canvas>().rootCanvas, "MenuEntry");
            foreach (var step in CheckGuide(menu, false)) yield return step;
            LegacyUpgradeState.LegacyPoint.Value = 123;
            Require(LegacySaveManager.Load().legacyPoint == 123, "测试养成读写");
            Require(!AchievementState.TryClaim(0), "未达成禁止领奖");
            var firstKill = new CombatReport();
            firstKill.Hit(WeaponType.DE, 1, true);
            AchievementState.Observe(firstKill);
            Require(AchievementState.Progress(0) == 1 && !AchievementState.IsClaimed(0), "首杀成就记录且待领取");
            var achievementPanel = menu.GetComponentInChildren<AchievementPanel>(true);
            var achievementButton = menu.transform.Find("BtnAchievements").GetComponent<UnityEngine.UI.Button>();
            Require(achievementPanel && !achievementPanel.gameObject.activeSelf && achievementButton.IsInteractable(), "成就入口默认可用且面板关闭");
            ClickGuideButton(achievementButton);
            Require(achievementPanel.gameObject.activeInHierarchy, "打开成就面板");
            yield return null;
            Capture(menu.GetComponentInParent<Canvas>().rootCanvas, "Achievements");
            var claimButton = achievementPanel.transform.Find("Board/Row0/Claim").GetComponent<UnityEngine.UI.Button>();
            Require(claimButton.IsInteractable(), "达成首杀可领取");
            ClickGuideButton(claimButton);
            Require(AchievementState.IsClaimed(0) && LegacyUpgradeState.LegacyPoint.Value == 124, "领取奖励增加一点传承点");
            Require(!AchievementState.TryClaim(0) && LegacyUpgradeState.LegacyPoint.Value == 124, "成就奖励不可重复领取");
            Require(!claimButton.IsInteractable() && menu.LegacyHeldText.text.Contains("124") &&
                achievementPanel.rows[0].state.text == "已领取", "领取后更新余额和按钮");
            var tenKills = new CombatReport();
            tenKills.For(WeaponType.DE).kills = 6;
            AchievementState.Observe(tenKills);
            AchievementState.Observe(tenKills);
            Require(AchievementState.Progress(1) == 6, "重复读取同一战报不累加");
            achievementPanel.Close();
            ClickGuideButton(achievementButton);
            yield return null;
            Capture(menu.GetComponentInParent<Canvas>().rootCanvas, "AchievementsClaimed");
            tenKills.For(WeaponType.DE).kills = 10;
            AchievementState.Observe(tenKills);
            AchievementState.Observe(firstKill);
            Require(AchievementState.Progress(1) == 10, "单局击杀进度保留最高值");
            LegacyUpgradeState.Initialize();
            Require(LegacyUpgradeState.LegacyPoint.Value == 124 && AchievementState.IsClaimed(0) && AchievementState.Progress(1) == 10,
                "领取记录和成就进度重启后持久化");
            ClickGuideButton(achievementPanel.transform.Find("Board/Back").GetComponent<UnityEngine.UI.Button>());
            Require(!Global.IsGamePaused, "关闭成就后恢复菜单操作");
            var sample = new CombatReport { executions = 1, spent = 12 };
            sample.rooms.Add(new CombatReport.Encounter { cleared = true, damageTaken = 1 });
            sample.rooms.Add(new CombatReport.Encounter { cleared = true });
            sample.rooms.Add(new CombatReport.Encounter());
            AchievementState.Observe(sample);
            Require(AchievementState.CanClaim(2) && AchievementState.CanClaim(3) &&
                AchievementState.Progress(4) == 2 && AchievementState.Progress(5) == 1, "袖剑、脏血、清房与无伤条件独立");
            sample.rooms[2].cleared = true;
            AchievementState.Observe(sample);
            Require(AchievementState.CanClaim(4) && AchievementState.CanClaim(5), "三房和两次无伤达成");
            LegacySaveManager.Save(JsonUtility.FromJson<LegacySaveData>("{\"version\":1,\"legacyPoint\":0,\"entries\":[]}"));
            LegacyUpgradeState.Initialize();
            Require(AchievementState.Progress(0) == 0 && !AchievementState.IsClaimed(0), "旧养成档补齐成就记录");
            RunSaveManager.Save(new RunSaveData());
            RunSaveManager.Save(new RunSaveData { currentHP = 9 });
            string backup = Path.Combine(RunSaveManager.SaveDirectory, RunSaveManager.BakName);
            Require(File.Exists(backup) && RunSaveManager.TryLoad(out var saved) && saved.currentHP == 9 &&
                Snapshot() == SessionState.GetString(Key + ".before", ""), "测试主档与备份隔离");
            UnityEngine.Random.InitState(20261220);
            BloodBank.Instance.CurrentBloodAmount = 0;
            menu.BtnStartGame.onClick.Invoke();
            Require(BloodBank.Instance.CurrentBloodAmount == 6 && BloodBank.Instance.MaxBloodAmount == 100,
                "新游戏独立起始量 6/100");
            Require(!RunSaveManager.HasSave && !File.Exists(backup), "新游戏删除测试双档");

            phase = "加载第一关";
            while (SceneManager.GetActiveScene().name != "InGame" || !Player.player1 || !Global.currentRoom ||
                   Global.IsGamePaused || !Player.player1.currentWeapon) yield return null;
            var player = Player.player1;
            if (RunSaveManager.ArachneRun)
            {
                phase = "阿拉克尼 3-1 专项入口";
                Require(RunSaveService.TryLoad(out var arachneSave) && arachneSave.difficultyIndex == 6 &&
                    Global.currentDifficulty == 6 && LegacySaveManager.SaveKey == "Arachne03_LegacySaveData_v1",
                    "阿拉克尼独立存档从 3-1 开始");
                Require(Global.currentRoom && Global.currentRoom.transform.Find("ReactorDeck"),
                    "3-1 首房包含 ReactorDeck");
                DarkLevelController.RestoreFromSave(false);
                var dock = Global.currentRoom;
                player.transform.position = dock.transform.position + new Vector3(-3, 5);
                Physics2D.SyncTransforms();
                float ready = Time.unscaledTime + 5f;
                while (Time.unscaledTime < ready) yield return null;
                CheckArachneDecks();
                player.transform.position = dock.transform.position + new Vector3(-4, 2);
                Physics2D.SyncTransforms();
                var atmosphere = MapController.instance.transform.Find("FrostRim").GetComponent<SpriteRenderer>();
                var arrival = dock.transform.position + Vector3.up * 5;
                atmosphere.enabled = false;
                try { GateShot(arrival, "BeforeFrost"); }
                finally { atmosphere.enabled = true; }
                GateShot(arrival, "ArachneArrival");
                GateShot(dock.transform.position + Vector3.up * 9, "ArachneWell");
                if (Environment.GetEnvironmentVariable("PB_CAPTURE_CASE") == "1")
                {
                    // 同一镜头观察井道、活动轴、室内寒气与固定件。每帧推进 1/16 秒。
                    float oldStep = Time.captureDeltaTime, oldScale = Time.timeScale;
                    var point = Environment.GetEnvironmentVariable("PB_CAPTURE_FROST") == "1"
                        ? arrival : dock.transform.position + new Vector3(-4, 10);
                    try
                    {
                        Time.captureDeltaTime = 1f / 16;
                        for (int i = 0; i < 96; i++)
                        {
                            yield return null;
                            GateShot(point, $"CryoRun{i:000}");
                        }
                        Time.timeScale = 0;
                        for (int i = 0; i < 5; i++)
                        {
                            yield return null;
                            GateShot(point, $"CryoPause{i}");
                        }
                    }
                    finally { Time.timeScale = oldScale; Time.captureDeltaTime = oldStep; }
                    DarkLevelController.RestoreFromSave(true);
                    float fade = Time.unscaledTime + .85f;
                    while (Time.unscaledTime < fade) yield return null;
                    GateShot(point, "CryoDark");
                    DarkLevelController.RestoreFromSave(false);
                    fade = Time.unscaledTime + .85f;
                    while (Time.unscaledTime < fade) yield return null;
                }
                foreach (var step in CheckChapterShopAndChest(arachneSave, false)) yield return step;
                RunSaveService.PendingRestore = arachneSave;
                GameUI.ShowLoadingPage("InGame");
                while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                       !Global.currentRoom || Global.IsGamePaused) yield return null;
                player = Player.player1;
                DarkLevelController.RestoreFromSave(false);
                ready = Time.unscaledTime + 4.5f;
                while (Time.unscaledTime < ready) yield return null;
                foreach (var step in CheckChapterShopAndChest(arachneSave, true)) yield return step;
                var bay = FindObjectsOfType<Room>().Single(r =>
                    r.transform.Find("ReactorDeck")?.GetComponent<SpriteRenderer>().sprite.name == "Line11");
                GateShot(bay.transform.position + Vector3.up * 5, "ArachneWall");
                var gates = bay.GetComponentsInChildren<SlidingGate>();
                player.transform.position = TestLane(bay);
                Physics2D.SyncTransforms();
                while (bay.roomState != Room.RoomState.Battle || gates.Any(g => g.Closure < 1) ||
                       bay.GetEnemies().Count == 0) yield return null;
                Require(gates.Length > 0 && bay.GetComponentInChildren<Door>(), "反应堆首战封门");
                foreach (var unit in bay.GetEnemies().Cast<EnemyBase>()) unit.enabled = false;
                GateShot(gates[0].transform.position, "ArachneLocked");
                foreach (bool dark in new[] { false, true })
                {
                    DarkLevelController.RestoreFromSave(dark);
                    float settle = Time.unscaledTime + .85f;
                    while (Time.unscaledTime < settle) yield return null;
                    CheckThreatBloom(player, dark);
                    yield return null;
                }
                foreach (var step in LeaveChapterPreview()) yield return step;
                yield break;
            }
            if (RunSaveManager.TraxusRun)
            {
                phase = "特莱克斯独立入口";
                Require(RunSaveService.TryLoad(out var traxusSave) && traxusSave.difficultyIndex == 3 &&
                    Global.currentDifficulty == 3 && LegacySaveManager.SaveKey == "Traxus02_LegacySaveData_v1",
                    "试玩入口独立养成并从 2-1 开始");
                DarkLevelController.RestoreFromSave(false);
                var dock = Global.currentRoom;
                player.transform.position = dock.transform.position + new Vector3(-3, 5);
                Physics2D.SyncTransforms();
                float ready = Time.unscaledTime + 3.6f;
                while (Time.unscaledTime < ready) yield return null;
                GateShot(dock.transform.position + Vector3.up * 5, "TraxusArrival");
                CheckTraxusDecks(true);
                // 已核对真实随机入口。再将内存中的隔离检查点排为 2-1 的五战分支，
                // 确保 Line15、纵向升降井过道和八种掩体在每次回归中都能跑到。
                var originalRooms = traxusSave.rooms.ToArray();
                traxusSave.rooms.Clear();
                void Place(RoomType kind, int x, int y, params MapController.Direction[] doors)
                {
                    var entry = kind == RoomType.NormalRoom
                        ? new RoomSaveEntry { roomType = (int)kind }
                        : originalRooms.Single(r => r.roomType == (int)kind);
                    entry.gridX = x;
                    entry.gridY = y;
                    entry.doorDirs = doors.Select(d => (int)d).ToList();
                    traxusSave.rooms.Add(entry);
                }
                const MapController.Direction up = MapController.Direction.Up, down = MapController.Direction.Down,
                    left = MapController.Direction.Left, right = MapController.Direction.Right;
                Place(RoomType.InitRoom, 0, 0, up);
                Place(RoomType.NormalRoom, 0, 1, down, up, left);
                Place(RoomType.NormalRoom, -1, 1, right, left);
                Place(RoomType.ChestRoom, -2, 1, right, up);
                Place(RoomType.NormalRoom, -2, 2, down);
                Place(RoomType.NormalRoom, 0, 2, down, up);
                Place(RoomType.ShopRoom, 0, 3, down, up);
                Place(RoomType.NormalRoom, 0, 4, down, up);
                Place(RoomType.BossRoom, 0, 5, down);
                var samples = traxusSave.rooms.Where(r => r.roomType == (int)RoomType.NormalRoom).ToArray();
                var templates = RoomConfig.normalRoomConfigList;
                for (int start = 0; start < templates.Count; start += samples.Length - 1)
                {
                    for (int i = 0; i < samples.Length; i++)
                        samples[i].tileRows = templates[Math.Min(start + i, templates.Count - 1)].roomMap.ToList();
                    RunSaveService.PendingRestore = traxusSave;
                    GameUI.ShowLoadingPage("InGame");
                    while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                           !Global.currentRoom || Global.IsGamePaused) yield return null;
                    player = Player.player1;
                    if (start == 0)
                    {
                        // 隔离检查点可能恢复为暗房。拍全景前恢复照明并等关卡标题淡出。
                        DarkLevelController.RestoreFromSave(false);
                        ready = Time.unscaledTime + 3.6f;
                        while (Time.unscaledTime < ready) yield return null;
                    }
                    CheckTraxusDecks(start == 0);
                    foreach (var step in CheckChapterShopAndChest(traxusSave, start != 0)) yield return step;
                }
                DarkLevelController.RestoreFromSave(false);
                ready = Time.unscaledTime + 3.6f;
                while (Time.unscaledTime < ready) yield return null;
                var bay = FindObjectsOfType<Room>().Single(r =>
                    r.transform.Find("FoundryDeck")?.GetComponent<SpriteRenderer>().sprite.name == "Line11");
                var gates = bay.GetComponentsInChildren<SlidingGate>();
                player.transform.position = TestLane(bay);
                Physics2D.SyncTransforms();
                while (gates.All(g => g.Closure < .25f)) yield return null;
                Require(gates.All(g => g.Closure > 0 && g.Closure < 1), "动力舱门扇从两端滑出");
                GateShot(gates[0].transform.position, "TraxusClosing");
                while (bay.roomState != Room.RoomState.Battle || gates.Any(g => g.Closure < 1) ||
                       bay.GetEnemies().Count == 0) yield return null;
                foreach (var unit in bay.GetEnemies().Cast<EnemyBase>()) unit.enabled = false;
                Require(gates.Length > 0 && bay.GetComponentInChildren<Door>(),
                    "动力舱战斗封门");
                GateShot(gates[0].transform.position, "TraxusLocked");
                FxManager.SpawnBattleTraces(bay);
                Global.GeneratePureBlood(player.transform.position + Vector3.up * 2, 2);
                foreach (bool dark in new[] { false, true })
                {
                    DarkLevelController.RestoreFromSave(dark);
                    float until = Time.unscaledTime + .85f;
                    while (Time.unscaledTime < until) yield return null;
                    var cam = Camera.main;
                    var old = cam.transform.position;
                    cam.transform.position = player.transform.position + new Vector3(2, 1, old.z);
                    CheckThreatBloom(player, dark);
                    cam.transform.position = old;
                    yield return null;
                }
                foreach (var step in LeaveChapterPreview()) yield return step;
                yield break;
            }
            Require(RunSaveService.TryLoad(out var checkpoint) && Global.currentDifficulty == 0 &&
                checkpoint.rooms.Count > 0, "第一关自动存档");
            if (RunSaveManager.ClinicRun)
            {
                CheckClinicDecks(false);
                foreach (var step in CheckFourDoors(checkpoint)) yield return step;
                // 只替换隔离检查点里的普通房格局。八个模板全覆盖，最后一组的两间房使用相同掩体。
                player = Player.player1;
                var samples = checkpoint.rooms.Where(r => r.roomType == (int)RoomType.NormalRoom)
                    .OrderBy(r => r.gridX == 0 ? 0 : 1).ToArray();
                var templates = RoomConfig.normalRoomConfigList;
                for (int start = 0; start < templates.Count; start += samples.Length)
                {
                    for (int i = 0; i < samples.Length; i++)
                        samples[i].tileRows = templates[Math.Min(start + i, templates.Count - 1)].roomMap.ToList();
                    RunSaveService.PendingRestore = checkpoint;
                    GameUI.ShowLoadingPage("InGame");
                    while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                           !Global.currentRoom || Global.IsGamePaused) yield return null;
                    player = Player.player1;
                    CheckClinicDecks(false);
                }
                yield break;
            }
            string initialLayout = CheckClinicDecks(true);
            foreach (var step in CheckBloodArmor()) yield return step;
            foreach (var step in CheckDungeon(player, "Clinic")) yield return step;
            var room = MapController.instance.ClinicRoom;
            phase = "进入战斗房";
            Time.captureDeltaTime = 1f / 60;
            UnityEngine.Random.InitState(42);
            player.transform.position = TestLane(room);
            Physics2D.SyncTransforms();
            while (Global.currentRoom != room || room.roomState != Room.RoomState.Battle ||
                   room.GetEnemies().Count == 0) yield return null;

            // 使用房间真实刷出的敌人，停住 AI，固定目标位置，保留物理、掉落和技能更新。
            var enemies = room.GetEnemies().Cast<EnemyBase>().OrderBy(e => e is ShootingEnemy)
                .ThenBy(e => e.transform.position.x).ToArray();
            int firstScore = WaveScore(enemies);
            Require(firstScore >= 3 && firstScore <= 4 && enemies.Length >= 2, $"首战房预算 {firstScore} 分");
            foreach (var enemy in enemies) enemy.enabled = false;
            var bank = BloodBank.Instance;
            var report = CombatReport.Current;
            Debug.Log($"[PB] Opening balance={bank.CurrentBloodAmount}/{bank.MaxBloodAmount}, DE reloads={bank.CurrentBloodAmount / 3}");
            bank.RemoveBlood(bank.MaxBloodAmount);
            float hp = Global.currentHP.Value;
            int changes = 0, started = 0, aborted = 0, finished = 0, fired = 0, casts = 0;
            var hpListener = Global.currentHP.Register(_ => changes++);
            WeaponBase.OnWeaponReloadStarted += _ => started++;
            WeaponBase.OnWeaponReloadAborted += _ => aborted++;
            WeaponBase.OnWeaponReloadFinished += _ => finished++;
            WeaponBase.OnWeaponFired += _ => fired++;
            SkillManager.OnSkillCasted += name => { if (name == "袖剑") casts++; };

            phase = "受伤与换弹";
            player.TakeDamage(8, "近战");
            Require(player.GetComponent<ArmorImpact>() && player.transform.Find("Absorb").GetComponent<SpriteRenderer>().enabled &&
                !player.transform.Find("Wound").GetComponent<SpriteRenderer>().enabled, "仅扣甲时只显示护板");
            Require(Global.currentHP.Value == hp - 8 && changes == 1 && bank.CurrentBloodAmount == 8, "受伤 8 转脏血 8");
            var gun = player.currentWeapon;
            var clip = gun.GetGunClip();
            Require(gun.WeaponType == WeaponType.DE && WeaponDataSystem.AddWeapon(WeaponConfig.MP5.NewWeapon()), "配置 DE 与 MP5");
            gun.FillClipDirectly(false);
            clip.Shoot();
            gun.Reload();
            Require(clip.isReloading && started == 1, "首次换弹开始");
            player.SwitchToNextWeapon();
            Require(player.currentWeapon.WeaponType == WeaponType.MP5 && aborted == 1 && !clip.isReloading &&
                finished == 0 && bank.CurrentBloodAmount == 8, "切枪中断一次，未扣血");
            var gripCamera = Camera.main.transform;
            var cameraPosition = gripCamera.position;
            var savedAim = ((Vector2)player.Arm.TransformVector(Vector3.right)).normalized;
            try
            {
                gripCamera.position = new Vector3(player.transform.position.x, player.transform.position.y, cameraPosition.z);
                player.SendMessage("UpdateWeaponAim", Vector2.right);
                player.GetComponent<ReclaimerPresentation>().SendMessage("LateUpdate");
                Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "RookGripMP5");
            }
            finally
            {
                gripCamera.position = cameraPosition;
                player.SendMessage("UpdateWeaponAim", savedAim);
                player.GetComponent<ReclaimerPresentation>().SendMessage("LateUpdate");
            }
            player.SwitchToNextWeapon();
            Require(player.currentWeapon == gun && clip.currentAmmo == clip.maxAmmo - 1, "切回保留余弹");
            gun.Reload();
            while (clip.isReloading) yield return null;
            Require(started == 2 && finished == 1 && aborted == 1 && clip.currentAmmo == clip.maxAmmo &&
                gun.IsBulletEnhanced && bank.CurrentBloodAmount == 5, "DE 完成换弹一次，支付 3 并强化");

            phase = "强化击杀";
            var victim = enemies[0];
            victim.transform.position = player.transform.position + Vector3.right * 2;
            Physics2D.SyncTransforms();
            float heal = victim.maxHealth * .01f;
            gun.KeepAttacking(Vector2.right);
            var bullet = FindObjectsOfType<PlayerBullet>().Single(b => b.BulletPrefab == gun.BulletPrefab);
            Require(fired == 1 && bullet.isEnhanced && bullet.lifestealPercent == 1 &&
                clip.currentAmmo == clip.maxAmmo - 1, "强化弹开火一次");
            // 未强化的 DE 只有 70% 伤害，此血量要求实际命中走强化乘区。
            victim.currentHealth = bullet.damage * .9f;
            Require(victim.currentHealth > 0 && victim.currentHealth <= victim.maxHealth, "目标血量处于强化致死区间");
            // 固定命中点，跳过瞄准与飞行误差，交给物理碰撞和正常回池路径结算。
            bullet.transform.position = victim.GetComponentsInChildren<Collider2D>()
                .First(c => c.enabled && !c.isTrigger && c.CompareTag("Enemy")).bounds.center;
            bullet.direction = Vector2.zero;
            Physics2D.SyncTransforms();
            while (room.GetEnemies().Contains(victim)) yield return null;
            Require(!bullet.gameObject.activeSelf && changes == 1, "命中回池，拾取前未回血");
            phase = "纯血拾取";
            while (changes == 1) yield return null;
            Require(changes == 2 && Global.RealHP == Global.MaxRealHP && Mathf.Approximately(Global.currentHP.Value, hp - 8 + heal), $"纯血拾取一次 +{heal}");

            phase = "袖剑";
            var target = enemies[1];
            // 普通刺击伤害为 1，确保必须进入 30% 血量内的处决分支。
            target.currentHealth = target.maxHealth * .2f;
            target.transform.position = player.transform.position + Vector3.up * 1.5f;
            var skills = player.GetComponent<SkillManager>();
            var blade = skills.GetSkillByName("袖剑");
            int layer = player.gameObject.layer;
            var boxes = player.GetComponentsInChildren<Collider2D>().Where(c => c.transform.parent == player.transform)
                .ToDictionary(c => c, c => c.gameObject.layer);
            int invincible = LayerMask.NameToLayer("Invincible");
            Require(target.currentHealth > 1 && TargetSelectEffect.TryFindTarget(player.transform.position,
                HiddenBladeSettings.Range, out var selected, out var execution) && execution && ReferenceEquals(selected, target),
                "袖剑锁定可处决目标");
            Require(skills.TryUseSkillByName("袖剑") && casts == 1 && blade.CurrentCharges == 0 &&
                HiddenBladeSettings.IsExecuting && Time.timeScale < 1 && player.gameObject.layer == invincible &&
                boxes.Count > 0 && boxes.Keys.All(c => c.gameObject.layer == invincible), "袖剑施放一次，慢动作与无敌生效");
            var rook = player.PlayerAnimator.transform.Find("WholeBody/Body").GetComponent<SpriteRenderer>();
            var edge = player.PlayerAnimator.transform.Find("BladeAim/Hilt/Edge").GetComponent<SpriteRenderer>();
            bool thrust = false;
            while (blade.IsRunning)
            {
                if (!thrust && !room.GetEnemies().Contains(target) && edge.enabled &&
                    edge.transform.localScale.x > .99f && rook.sprite.name == "RookSide_body")
                {
                    Require(edge.sprite.name == "Rook_edge" &&
                        Vector3.Dot(edge.transform.TransformVector(Vector3.right).normalized, Vector3.down) > .8f,
                        "袖剑穿过上方目标后向下回刺，命中帧完全出刃");
                    thrust = true;
                    Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "RookStrike");
                }
                yield return null;
            }
            yield return null;
            Require(thrust && !edge.enabled && !player.PlayerAnimator.GetBool("Stabbing"), "收刀后恢复持枪");
            Require(!room.GetEnemies().Contains(target) && bank.CurrentBloodAmount == 10 && blade.CurrentCharges == 1,
                "处决回填 5 并刷新充能");
            Require(!HiddenBladeSettings.IsExecuting && Time.timeScale == 1 && player.gameObject.layer == layer &&
                boxes.All(pair => pair.Key.gameObject.layer == pair.Value), "袖剑结束，恢复时间与碰撞层");
            hpListener.UnRegister();
            var stats = report.For(WeaponType.DE);
            Require(stats.shots == 1 && stats.enhanced == 1 && stats.kills == 1 && stats.damage > 0 &&
                report.switches == 2 && report.casts == 1 && report.executions == 1, "武器、切枪、袖剑归因");
            Require(report.damageTaken == 8 && report.received == 13 && report.spent == 3 &&
                report.reloads == 1 && report.rooms.Count == 1 && report.combatSeconds > 0 &&
                report.healingGenerated >= heal && report.healingReceived >= heal - .001f, "战报核对血库、房间与治疗");
            phase = "战报界面";
            var pause = FindObjectOfType<PausePageController>();
            Require(pause && GameUI.GUIInstance.BloodText.text.Contains("10/100"), "实时血库反馈");
            Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "HUD");
            var hud = GameUI.GUIInstance.GetComponentsInChildren<CombatHud>(true).Single();
            Require(hud.Ammo == GameUI.GUIInstance.ClipText && hud.Blood == GameUI.GUIInstance.BloodText,
                "场景与预制体使用同一组弹药和脏血控件");
            var thumbnail = (UnityEngine.UI.Image)new SerializedObject(hud).FindProperty("thumbnail").objectReferenceValue;
            Require(thumbnail.isActiveAndEnabled && thumbnail.sprite &&
                thumbnail.sprite == player.currentWeapon.transform.Find("Sprite").GetComponent<SpriteRenderer>().sprite,
                "战斗界面显示当前武器缩图");
            var sheet = pause.GetComponentsInChildren<CombatSheet>(true).Single();
            Require(!sheet.Visible, "战报已绑定且初始隐藏");
            var reportBody = (RectTransform)new SerializedObject(sheet).FindProperty("body").objectReferenceValue;
            var resourceText = (TMPro.TMP_Text)new SerializedObject(sheet).FindProperty("resources").objectReferenceValue;
            var preview = resourceText.text;
            var bodySize = reportBody.sizeDelta;
            var bodyScale = reportBody.localScale;
            pause.SendMessage("TryPause");
            Capture(pause.GetComponentInParent<Canvas>().rootCanvas, "PauseEntry");
            foreach (var step in CheckGuide(pause, true)) yield return step;
            pause.SendMessage("Resume");
            pause.ToggleReport();
            yield return null;
            Require(reportBody.sizeDelta == bodySize && reportBody.localScale == bodyScale &&
                resourceText.text != preview && resourceText.text.Contains(bank.CurrentBloodAmount.ToString()),
                "战报刷新数据并保留面板尺寸与缩放");
            Require(sheet && sheet.gameObject.activeInHierarchy && Global.IsGamePaused && Time.timeScale == 0, "战报暂停战斗");
            Capture(pause.GetComponentInParent<Canvas>().rootCanvas, "Report");
            pause.ToggleReport();
            Require(!sheet.gameObject.activeSelf && !Global.IsGamePaused && Time.timeScale == 1, "战报关闭并恢复战斗");
            phase = "血库不足与存档";
            bank.RemoveBlood(8);
            gun.Reload();
            while (clip.isReloading) yield return null;
            Require(bank.CurrentBloodAmount == 2 && !gun.IsBulletEnhanced && clip.currentAmmo == clip.maxAmmo &&
                report.dryReloads == 1 && report.spent == 3, "差一滴仍补满普通弹匣且不扣血");
            clip.Shoot();
            Global.GeneratePureBlood(player.transform.position + Vector3.left * 3, 1, 1.2f);
            foreach (var survivor in room.GetEnemies().ToArray())
                survivor.TakeDamage(1000, Vector2.up);
            // 3 分可能只刷出近战和射手各一名，此时袖剑击杀已经触发清场。
            if (room.roomState == Room.RoomState.Finished) RunSaveService.SaveNow();
            while (room.roomState != Room.RoomState.Finished) yield return null;
            Require(AchievementState.CanClaim(0), "清房后实战枪械击杀进入成就");
            Require(report.rooms[0].cleared, "第一房清场并记录耗时");
            Require(RunSaveService.TryLoad(out var roundTrip) && roundTrip.weapons[0].unenhanced &&
                roundTrip.weapons[0].currentAmmo == clip.maxAmmo - 1 && roundTrip.bloodBankCurrent == 2 &&
                roundTrip.combatReport.dryReloads == 1, "当前余弹、强化状态与统计同步存档");
            Require(roundTrip.drops.Any(d => d.dropType == "PureBlood" && Mathf.Approximately(d.pureBloodHeal, 1.2f)),
                "未拾取纯血保留实际治疗量");
            phase = "从清场检查点继续";
            RunSaveService.PendingRestore = roundTrip;
            GameUI.ShowLoadingPage("InGame");
            while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                   !Global.currentRoom || Global.IsGamePaused) yield return null;
            player = Player.player1;
            report = CombatReport.Current;
            Require(MapController.instance.floorTilemap.GetSprite(MapController.instance.floorTilemap.WorldToCell(player.transform.position)).name.StartsWith("Clinic"), "读档恢复章节地砖");
            Require(CheckClinicDecks(false) == initialLayout, "E2 读档复现地面和全部墙片");
            Require(MapController.instance.ClinicRoom == Global.currentRoom &&
                Global.currentRoom.transform.Find("SterileDeck") &&
                MapController.instance.GetComponentsInChildren<DeckParallax>().Length == 1, "首战检查点只重建一套医疗舱");
            Require(Global.currentRoom.GetComponentsInChildren<SlidingGate>().All(g => g.Closure == 0) &&
                !Global.currentRoom.GetComponentInChildren<Door>(), "B8 已清检查点重返畅通");
            Require(GameUI.GUIInstance.GetComponentsInChildren<CombatHud>(true).Single() == hud,
                "读档重载后复用唯一战斗 HUD");
            Require(report.rooms.Count == 1 && report.rooms[0].cleared && report.spent == 3 &&
                Global.currentRoom.roomState == Room.RoomState.Finished, "实际重载保留战报和已通关房间");
            Require(!player.currentWeapon.IsBulletEnhanced && player.currentWeapon.GetGunClip().currentAmmo == 7,
                "读档不赠送强化或弹药");
            Require(!JsonUtility.FromJson<WeaponSaveEntry>("{\"currentAmmo\":4}").unenhanced, "老存档默认强化兼容");
            var rest = FindObjectsOfType<Room>().Where(r => r.roomConfig?.roomType == RoomType.NormalRoom &&
                r.roomState != Room.RoomState.Finished).OrderBy(r => r.transform.position.x).ToArray();
            Require(rest.Length == 2, "第一关还剩两个普通房");
            bool checkedShooter = false;
            for (int index = 0; index < rest.Length; index++)
            {
                phase = $"第 {index + 2} 战斗房";
                var next = rest[index];
                player.transform.position = TestLane(next);
                Physics2D.SyncTransforms();
                while (Global.currentRoom != next || next.GetEnemies().Count == 0) yield return null;
                int waves = 0, total = 0;
                while (next.roomState == Room.RoomState.Battle)
                {
                    var group = next.GetEnemies().Cast<EnemyBase>().ToArray();
                    if (waves > 0) Require(next.GetComponentsInChildren<SlidingGate>().All(g => g.Closure == 1) && next.GetComponentInChildren<Door>(),
                        "B8 下一波封门未解除");
                    waves++;
                    total += WaveScore(group);
                    foreach (var enemy in group) enemy.enabled = false;
                    var shooter = group.OfType<ShootingEnemy>().SingleOrDefault();
                    // 纯近战也合法。预警检查可借用独立射手，不计入房间分数或清房条件。
                    bool temporary = !checkedShooter && !shooter && index == 1 && waves == 1;
                    if (temporary)
                    {
                        shooter = EnemyFactory.EnemyByScore(2).GetComponent<ShootingEnemy>();
                        ((IDamageable)shooter).Room = next;
                        shooter.gameObject.SetActive(true);
                    }
                    if (!checkedShooter && shooter)
                    {
                        checkedShooter = true;
                        shooter.transform.position = player.transform.position + Vector3.right * 3.5f;
                        Physics2D.SyncTransforms();
                        shooter.enabled = true;
                        float readyAt = Time.time;
                        while (shooter.currentState != Enemy.State.Fire)
                        {
                            if (Time.time - readyAt > 2) throw new Exception($"射手未进入攻击 {shooter.currentState} 位置 {shooter.transform.position}, 玩家 {player.transform.position}");
                            yield return null;
                        }
                        float start = Time.time;
                        while (Time.time - start < .45f) yield return null;
                        var warning = shooter.GetComponentInChildren<EnemyStatusIndicator>(true);
                        Require(warning && warning.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.isActiveAndEnabled)
                            && !FindObjectOfType<EnemyBullet>(), "射手显示预警且未提前射击");
                        var sign = warning.GetComponentsInChildren<TMPro.TMP_Text>().First(t => t.isActiveAndEnabled);
                        Require(shooter.GetComponent<AGShooterPresentation>() &&
                            shooter.GetComponent<SpriteRenderer>().sprite.name == "AG_Windup" &&
                            Vector2.Distance(sign.transform.position, shooter.transform.position) < 2f,
                            "射手肩架展开，预警跟随射手");
                        Capture(GameUI.GUIInstance.GetComponent<Canvas>(), "Windup");
                        while (!FindObjectOfType<EnemyBullet>())
                        {
                            if (Time.time - start > 1.5f) throw new Exception($"预警后未看见首发子弹 {shooter.currentState}");
                            yield return null;
                        }
                        var first = FindObjectOfType<EnemyBullet>();
                        Vector2 aim = first.direction;
                        // 读档后的纯血拾取可能改变 HP，用累计承伤判定是否被命中。
                        float damageBefore = report.damageTaken;
                        player.transform.position += Vector3.up * 2;
                        Physics2D.SyncTransforms();
                        while (FindObjectsOfType<EnemyBullet>().Length < 2)
                        {
                            if (Time.time - start > 1.5f) throw new Exception("未观察到第二发子弹");
                            yield return null;
                        }
                        Require(FindObjectsOfType<EnemyBullet>().All(b => Vector2.Dot(aim, b.direction) > .99f),
                            "横移后同轮弹道不追踪");
                        while (Time.time - start < 1.8f) yield return null;
                        Require(report.damageTaken == damageBefore, $"横移可无伤躲过三连射，累计承伤 {damageBefore} → {report.damageTaken}");
                        if (temporary) UnityEngine.Object.Destroy(shooter.gameObject);
                    }
                    float clearedAt = Time.time;
                    foreach (var enemy in group) enemy.TakeDamage(1000, Vector2.up);
                    while (next.roomState == Room.RoomState.Battle && next.GetEnemies().Count == 0)
                        yield return null;
                    if (next.roomState == Room.RoomState.Finished) break;
                    float delay = Time.time - clearedAt;
                    Require(Mathf.Abs(delay - (index == 0 ? 2 : 1.1f)) < .08f, $"波间休整 {delay:0.00} 秒");
                }
                Require(total >= 5 + index * 2 && total <= 6 + index * 2 &&
                    waves >= 1 + index && waves <= 2 + index, $"{phase} 总分 {total} 波数 {waves}");
            }
            Require(checkedShooter, "已执行射手预警检查");
            Require(report.rooms.Count == 3 && report.rooms.All(r => r.cleared && r.seconds > 0),
                "三个战斗房完成且战报连续");
            foreach (var step in CheckStitcher(player, Global.currentRoom)) yield return step;
            phase = "切枪连射";
            var de = player.currentWeapon;
            int shots = report.For(WeaponType.DE).shots;
            int switches = report.switches;
            de.KeepAttacking(Vector2.right);
            de.KeepAttacking(Vector2.right);
            Require(report.For(WeaponType.DE).shots == shots + 1, "连续开火受单枪攻击间隔限制");
            player.SwitchToNextWeapon();
            player.currentWeapon.KeepAttacking(Vector2.right);
            player.SwitchToNextWeapon();
            de.KeepAttacking(Vector2.right);
            Require(player.currentWeapon == de && report.For(WeaponType.DE).shots == shots + 2 &&
                report.For(WeaponType.DE).enhanced == 1 && report.For(WeaponType.MP5).shots == 1 &&
                report.For(WeaponType.MP5).enhanced == 1 && report.switches == switches + 2,
                "同帧 DE、MP5、DE 切枪连射，强化弹分别归因");
            phase = "跨关保留弹匣";
            int remaining = player.currentWeapon.GetGunClip().currentAmmo;
            MapController.instance.LoadNextLevel();
            while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 || Global.IsGamePaused)
                yield return null;
            player = Player.player1;
            Require(Global.currentDifficulty == 1 && player.currentWeapon.GetGunClip().currentAmmo == remaining &&
                !player.currentWeapon.IsBulletEnhanced && CombatReport.Current == report, "跨关保留余弹、强化状态和本局战报");
            CheckClinicDecks(true);
            foreach (int index in new[] { 2, 3, 4, 5, 6, 7, 8 })
            {
                Global.currentDifficulty = index - 1;
                MapController.instance.LoadNextLevel();
                while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 || Global.IsGamePaused)
                    yield return null;
                player = Player.player1;
                Require(Global.currentDifficulty == index, $"切换至 {index / 3 + 1}-{index % 3 + 1}");
                if (index == 2)
                {
                    CheckClinicDecks(true);
                    continue;
                }
                if (index >= 3 && index <= 5)
                {
                    phase = $"动力舱 2-{index - 2}";
                    DarkLevelController.RestoreFromSave(false);
                    string layout = CheckTraxusDecks(true);
                    Require(RunSaveService.TryLoad(out var deckSave) && deckSave.difficultyIndex == index, phase + " 检查点");
                    RunSaveService.PendingRestore = deckSave;
                    GameUI.ShowLoadingPage("InGame");
                    while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                           !Global.currentRoom || Global.IsGamePaused) yield return null;
                    player = Player.player1;
                    Require(CheckTraxusDecks(false) == layout, phase + " 读档后地面、墙片、喷漆和铭牌一致");
                }
                if (index >= 6)
                {
                    phase = $"阿拉克尼 3-{index - 5}";
                    string layout = CheckArachneDecks();
                    Require(RunSaveService.TryLoad(out var checkpoint3) && checkpoint3.difficultyIndex == index, phase + " 检查点");
                    RunSaveService.PendingRestore = checkpoint3;
                    GameUI.ShowLoadingPage("InGame");
                    while (GameUI.IsLoadingPageActive || !Player.player1 || player == Player.player1 ||
                           !Global.currentRoom || Global.IsGamePaused) yield return null;
                    player = Player.player1;
                    Require(CheckArachneDecks() == layout, phase + " 读档后地面、喷漆和铭牌一致");
                }
                if (index == 8) Require(DarkLevelController.IsDarkLevel, "3-3 强制暗房");
                else DarkLevelController.RestoreFromSave(false);
                float until = Time.unscaledTime + 1.3f;
                while (Time.unscaledTime < until) yield return null;
                foreach (var step in CheckDungeon(player, index <= 5 ? "Foundry" : "Reactor")) yield return step;
                if (index >= 6)
                {
                    CheckThreatBloom(player, index == 8);
                    // 先验证正常暗房，再为图册临时打开工作灯，恢复后继续原有战斗检查。
                    if (index == 8)
                    {
                        DarkLevelController.RestoreFromSave(false);
                        float lit = Time.unscaledTime + .8f;
                        while (Time.unscaledTime < lit) yield return null;
                    }
                    foreach (var printedRoom in FindObjectsOfType<Room>().Where(r => r.roomConfig != null))
                    {
                        var kind = printedRoom.roomConfig.roomType;
                        if (kind != RoomType.InitRoom && kind != RoomType.BossRoom) continue;
                        GateShot(printedRoom.transform.position + Vector3.up * 5, $"Print{index - 5}{kind}");
                    }
                    if (index == 8)
                    {
                        DarkLevelController.RestoreFromSave(true);
                        float dim = Time.unscaledTime + .8f;
                        while (Time.unscaledTime < dim) yield return null;
                    }
                }
                yield return null;
                foreach (var safe in FindObjectsOfType<Room>().Where(r =>
                    r.roomConfig?.roomType == RoomType.ShopRoom || r.roomConfig?.roomType == RoomType.ChestRoom))
                {
                    player.transform.position = safe.transform.position + Vector3.down * 4;
                    Physics2D.SyncTransforms();
                    while (Global.currentRoom != safe) yield return null;
                    Require(safe.roomState == Room.RoomState.Idle && !safe.GetComponentInChildren<Door>(),
                        $"B8 {safe.roomConfig.roomType} 入场畅通");
                }
                var bossRoom = FindObjectsOfType<Room>().Single(r => r.roomConfig?.roomType == RoomType.BossRoom);
                var bossGates = bossRoom.GetComponentsInChildren<SlidingGate>();
                player.transform.position = bossRoom.transform.position + Vector3.down * 6;
                Physics2D.SyncTransforms();
                while (Global.currentRoom != bossRoom) yield return null;
                GateShot(bossGates[0].transform.position, "Chapter" + index);
                if (index % 3 != 2)
                {
                    Require(bossRoom.roomState == Room.RoomState.Idle && !bossRoom.GetComponentInChildren<Door>(),
                        "B8 空 Boss 房不封门");
                }
                else
                {
                    Require(Global.IsGamePaused && Time.timeScale == 0 && bossRoom.roomState == Room.RoomState.Battle,
                        "B8 Boss 登场暂停");
                    while (bossGates.Any(g => g.Closure < 1)) yield return null;
                    Require(Global.IsGamePaused && bossRoom.GetComponentInChildren<Door>(), "B8 暂停期间门扇到位");
                    while (Global.IsGamePaused) yield return null;
                    Require(bossGates.All(g => g.Closure == 1), "B8 恢复战斗保持关闭");
                    var boss = bossRoom.GetEnemies().OfType<BossBase>().Single();
                    boss.TakeDamage(100000, Vector2.up);
                    while (bossRoom.roomState != Room.RoomState.Finished || bossGates.Any(g => g.Closure > 0))
                        yield return null;
                    Require(!bossRoom.GetComponentInChildren<Door>(), "B8 Boss 击杀后开门");
                }
            }
            phase = "过量伤害";
            Global.Level.Value = 3;
            int legacy = LegacyUpgradeState.LegacyPoint.Value;
            // 用精确的两点生命作为战报基线，避免从含小数的两池反推伤害引入舍入误差。
            var finalHit = new RunSaveData();
            Global.ExportTo(finalHit);
            finalHit.currentHP = finalHit.realHP = 2;
            finalHit.bloodArmor = 0;
            Global.ImportFrom(finalHit);
            player.TakeDamage(8, "敌弹");
            player.TakeDamage(8, "激光");
            Require(Global.currentHP.Value == 0 && Global.AbsorbPureBlood(5) == 0 && LegacyUpgradeState.LegacyPoint.Value == legacy + 2,
                "过量伤害只结算一次遗产");
            var last = JsonUtility.FromJson<CombatReport>(File.ReadAllText(Path.Combine(RunSaveManager.SaveDirectory, "last-combat.json")));
            Require(last.result == "阵亡" && last.lastHit == "敌弹" && last.damageTaken == 13 &&
                last.received == 18 && last.balance == 7, $"战报包含致命一击和实际损失 {last.lastHit} {last.damageTaken:R}/{last.received}/{last.balance}");
        }
    }
}
