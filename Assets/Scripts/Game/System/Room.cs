using System;
using System.Collections.Generic;
using System.Linq;
using QFramework;
using UnityEngine;

namespace ProjectBlood
{
    public partial class Room : ViewController
    {
        // 定义事件:每次当玩家进入房间时触发
        public static event Action<Room> OnPlayerEnteredRoom;
        private List<Vector3> enemyPosList = new List<Vector3>();
        readonly List<SlidingGate> gates = new List<SlidingGate>();
        private List<Door> doorList = new List<Door>();
        public RoomConfig roomConfig { get; private set; }
        private HashSet<IDamageable> enemySet = new HashSet<IDamageable>();
        public RoomState roomState = RoomState.Unknown;
        public MapController.RoomGenerateConfig roomGenerateConfig { get; private set; }
        private List<EnemyWaveConfig> enemyWaveConfigList = new List<EnemyWaveConfig>();
        // private EnemyWaveConfig currentEnemyWaveConfig = null;
        public DynaGrid<PathSearchingHelper.TileNode> PathSearchingGrid { get; private set; }
        public int colorIndex = -1;

        public Vector3Int roomSize { get; set; }
        public Vector3Int roomPos { get; set; }
        public Vector3Int LB { get; set; }
        public Vector3Int RT { get; set; }



        public void InitPathSearchingGrid()
        {
            if (roomConfig.roomType == RoomType.NormalRoom || roomConfig.roomType == RoomType.BossRoom)
            {
                PathSearchingGrid = new DynaGrid<PathSearchingHelper.TileNode>();
                for (int x = LB.x; x < RT.x; x++)
                {
                    for (int y = LB.y; y < RT.y; y++)
                    {
                        var walkable = MapController.instance.wallTilemap.GetTile(new Vector3Int(x, y, 0)) == null;
                        PathSearchingGrid[x, y] = new PathSearchingHelper.TileNode(PathSearchingGrid);
                        PathSearchingGrid[x, y].Init(new PathSearchingHelper.TileCoords() { Position = new Vector3Int(x, y, 0) }, walkable);
                    }
                }
                PathSearchingGrid.ForEach(node => node.CacheNeighbors());
            }
        }

        public enum RoomState
        {
            Unknown,    // 玩家探测范围外的房间，不会在小地图显示
            Init,   // 玩家观测到的房间，但是没进入过
            Battle,
            Finished,   // 战斗通关的房间
            Idle,   // 无强制性战斗的房间，可拾取物不会飞向玩家
        }
        public Room WithRoomConfig(RoomConfig roomConfig)
        {
            this.roomConfig = roomConfig;
            return this;
        }
        public Room WithRoomGenerateConfig(MapController.RoomGenerateConfig roomGenerateConfig)
        {
            this.roomGenerateConfig = roomGenerateConfig;
            return this;
        }

        void GenerateEnemy(EnemyWaveConfig waveConfig)
        {
            // 每次根据难度分数随机生成敌人
            var enemyCount = waveConfig.Enemy2GenList.Count;
            // 固定入口选用模板中间左右两个刷怪点。常规遭遇保持远端优先、随机分配。
            bool fixedBay = RunSaveManager.ClinicRun && this == MapController.instance.ClinicRoom;
            var candidates = fixedBay
                ? enemyPosList.OrderBy(pos => Mathf.Abs(pos.y - (transform.position.y - 1))).ThenByDescending(pos => pos.x)
                : enemyPosList.OrderByDescending(pos => (Player.player1.Position2D() - pos.ToVector2()).magnitude);
            var pos2Gen = candidates.Take(enemyCount).ToList();
            int slot = 0;
            foreach (GameObject enemy2Gen in waveConfig.Enemy2GenList)
            {
                enemy2Gen.Show();
                enemy2Gen.transform.position = fixedBay ? pos2Gen[slot++] : pos2Gen.GetAndRemoveRandomItem();
                var enemy = enemy2Gen.GetComponent<IDamageable>();
                enemy.Room = this;
                if (enemy != null)
                {
                    enemySet.Add(enemy);
                }
            }
        }

        private int[][] opening;
        private int nextWave;
        private float waveDelay, intermission;

        private void PrepareEncounter()
        {
            if (Global.currentDifficulty == 0)
            {
                int cleared = 0;
                MapController.instance.RoomGrid.ForEach((x, y, room) =>
                {
                    if (room && room.roomConfig?.roomType == RoomType.NormalRoom && room.roomState == RoomState.Finished)
                        cleared++;
                });
                opening = RunSaveManager.ClinicRun && this == MapController.instance.ClinicRoom
                    ? new[] { new[] { 2, 1 } }
                    : OpeningEncounter.Plan(Global.currentDifficulty, cleared);
                if (opening != null)
                {
                    // 只在实际开波时实例化，等候期间不会产生隐藏敌人或提前启动 AI。
                    intermission = cleared == 1 ? 2f : 1.1f;
                    waveDelay = .32f;
                    return;
                }
            }

            var difficultyLevel = Global.currentDifficulty; // 通常是0 - 9
            var difficultyScore = UnityEngine.Random.Range(3, 6 + 1) + 2 * difficultyLevel - 1 / (difficultyLevel + 1);

            // 难度等级影响敌人波次，0-2为1-2波，3-5为1-3波，6-8为2-4波，9为3-5波
            var waveCount = UnityEngine.Random.Range(Math.Max(1, difficultyLevel / 3), difficultyLevel / 3 + 2 + 1);

            for (int i = 0; i < waveCount; i++)
            {
                var targetScore = difficultyScore;
                var waveConfig = new EnemyWaveConfig();

                while (targetScore > 0)
                {
                    // 限制可生成敌人的种类
                    var enemyScore2Gen = Math.Min(UnityEngine.Random.Range(1, Mathf.Min(difficultyLevel + 1 + 1, EnemyFactory.Instance.enemyList.Count + 1)), targetScore);
                    targetScore -= enemyScore2Gen;
                    waveConfig.Enemy2GenList.Add(EnemyFactory.EnemyByScore(enemyScore2Gen));
                }
                enemyWaveConfigList.Add(waveConfig);
            }
        }

        private void Update()
        {
            // 暂停/场景加载期间不推进刷下一批与开门（yield/帧计数不受 timeScale 影响，需显式拦截）
            if (Global.IsGamePaused) return;

            if (roomState != RoomState.Battle || enemySet.Count != 0) return;

            if (opening != null)
            {
                if (nextWave < opening.Length)
                {
                    // 计时从上一波清空时开始，暂停和慢动作都遵守游戏时钟。
                    if (nextWave > 0 && waveDelay == 0)
                    {
                        waveDelay = intermission;
                        string threat = opening[nextWave].Contains(2) ? "远程接敌" : "近战接敌";
                        GameUI.Hud?.Message($"下一波  {nextWave + 1} / {opening.Length}    {threat}", HudTone.Neutral);
                    }
                    waveDelay = Mathf.Max(0, waveDelay - Time.deltaTime);
                    if (waveDelay > 0) return;
                    var wave = new EnemyWaveConfig();
                    foreach (int score in opening[nextWave++])
                        wave.Enemy2GenList.Add(EnemyFactory.EnemyByScore(score));
                    GenerateEnemy(wave);
                    return;
                }
                // 死亡同帧还会生成掉落和纯血，留到下一物理步再存档。
                if (waveDelay == 0) { waveDelay = .08f; return; }
                waveDelay -= Time.deltaTime;
                if (waveDelay > 0) return;
            }
            else
            {
                if (Time.frameCount % 30 != 0) return;
                if (enemyWaveConfigList.Count > 0)
                {
                    var wave = enemyWaveConfigList[0];
                    enemyWaveConfigList.RemoveAt(0);
                    GenerateEnemy(wave);
                    return;
                }
            }

            roomState = RoomState.Finished;
            CombatReport.Active?.ClearRoom();
            SetGates(false);
            RunSaveService.SaveNow();
        }

        // 保存一个房间配置中所有的敌人位置
        public void AddEnemy(Vector3 enemyPos)
        {
            enemyPosList.Add(enemyPos);
        }

        public static void FindRoom()
        {
            if (Global.currentRoom == null || Global.currentRoom.roomGenerateConfig == null)
            {
                return;
            }

            MapController.instance.RoomGrid.ForEach((x, y, room) =>
            {
                if (room == null || room.roomGenerateConfig == null)
                {
                    return;
                }

                var playerX = Global.currentRoom.roomGenerateConfig.roomPosX;
                var playerY = Global.currentRoom.roomGenerateConfig.roomPosY;
                // 玩家会发现当前房间的相邻房间
                if (room.roomState == Room.RoomState.Unknown
                && IsAdjacentRoom(Global.currentRoom, x, y, playerX, playerY))
                {
                    room.roomState = Room.RoomState.Init;
                }
            });
        }

        private static bool IsAdjacentRoom(Room room, int x, int y, int playerX, int playerY)
        {
            var gapX = x - playerX;
            var gapY = y - playerY;
            if ((gapX == 1 && gapY == 0 && HasThisDoor(room, MapController.Direction.Right))
            || (gapX == -1 && gapY == 0 && HasThisDoor(room, MapController.Direction.Left))
            || (gapX == 0 && gapY == 1 && HasThisDoor(room, MapController.Direction.Up))
            || (gapX == 0 && gapY == -1 && HasThisDoor(room, MapController.Direction.Down)))
            {
                return true;
            }
            return false;
        }

        private static bool HasThisDoor(Room room, MapController.Direction dir)
        {
            if (room == null || room.doorList == null)
            {
                return false;
            }

            foreach (var door in room.doorList)
            {
                if (door != null && door.direction == dir)
                {
                    return true;
                }
            }
            return false;
        }

        private MapController.Direction DirOfRoom()
        {
            return MapController.Direction.Down;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (roomConfig == null || roomGenerateConfig == null)
            {
                return;
            }

            Global.currentRoom = this;  // 非战斗房间也要更新currentRoom

            if (roomState == RoomState.Unknown)
            {
                roomState = RoomState.Init;
            }

            FindRoom(); // 非战斗房间也要更新周围房间

            if (roomConfig.roomType == RoomType.NormalRoom)
            {
                if (roomState == RoomState.Init)
                {
                    roomState = RoomState.Battle;

                    PrepareEncounter();

                    SetGates(true);
                }
            }
            else if (roomConfig.roomType == RoomType.BossRoom)
            {
                if (roomState == RoomState.Init)
                {
                    // 有 Boss 才关门开战（X-3 关卡）；空 BossRoom（X-1/X-2）当作 Idle，不关门
                    if (enemySet.Count > 0)
                    {
                        roomState = RoomState.Battle;
                        GameUI.PlayBossShow();  // 播放 Boss 出场动画并暂停时间

                        SetGates(true);
                    }
                    else
                    {
                        roomState = RoomState.Idle;
                    }
                }
            }
            else
            {
                roomState = RoomState.Idle;
            }

            // 触发玩家进入房间事件（放在房间状态更新之后，保证订阅者拿到最终状态）
            if (roomState == RoomState.Battle) CombatReport.Active?.Enter(this);
            OnPlayerEnteredRoom?.Invoke(this);

            // 存档点：成功进入非战斗房间后自动存档（商店/宝箱等类型房为 Idle；
            // X-1/X-2 无 Boss 的空 Boss 房也为 Idle；重入已完成房为 Finished，快照哈希会自动防重）。
            // 战斗房（NormalRoom/有 Boss 的 BossRoom）首次进入即为 Battle，不存档——
            // 战斗中退出游戏时磁盘上保留的是进入战斗前的快照。
            if (roomState != RoomState.Battle)
            {
                RunSaveService.SaveNow();
            }
        }

        internal void BuildGates(SlidingGate.Art horizontal, SlidingGate.Art vertical, Material material,
            float seconds, float coveredAlpha)
        {
            foreach (var group in doorList.GroupBy(d => d.direction))
            {
                bool side = group.Key == MapController.Direction.Left || group.Key == MapController.Direction.Right;
                var gate = new GameObject("Gate " + group.Key).AddComponent<SlidingGate>();
                gate.transform.SetParent(transform, false);
                gate.Initialize(group.ToArray(), side ? vertical : horizontal, material, seconds, coveredAlpha);
                gates.Add(gate);
            }
        }

        void SetGates(bool closed)
        {
            foreach (var gate in gates) gate.SetClosed(closed);
            AudioKitManager.Instance.PlayOneShot(closed ? "DoorClosingSfx" : "DoorOpeningSfx");
        }

        public void AddDoor(Door door)
        {
            doorList.Add(door);
        }

        // ============================== 存档：房间可交互物状态 ==============================

        public void CollectSaveState(RoomSaveEntry entry)
        {
            var chest = GetComponentInChildren<Chest>();
            entry.chestCollected = chest != null && !chest.CanInteract;

            var shops = GetComponentsInChildren<ShopItem>();
            entry.collectedShopItems.Clear();
            entry.shopGoodsIndices.Clear();
            for (int i = 0; i < shops.Length; i++)
            {
                entry.shopGoodsIndices.Add(shops[i].GetSelectedGoodsIndex());
                if (MapController.IsTraxusChapter ? shops[i].Purchased : !shops[i].CanInteract)
                    entry.collectedShopItems.Add(i);
            }
        }

        public void RestoreSaveState(RoomSaveEntry entry)
        {
            var chest = GetComponentInChildren<Chest>();
            if (chest != null && entry.chestCollected)
            {
                if (MapController.IsTraxusChapter) chest.RestoreOpened();
                else chest.gameObject.SetActive(false);
            }

            var shops = GetComponentsInChildren<ShopItem>();
            for (int i = 0; i < shops.Length; i++)
            {
                if (entry.collectedShopItems.Contains(i))
                {
                    if (!MapController.IsTraxusChapter) shops[i].gameObject.SetActive(false);
                    // 旧档会把未刷新（显式 -1）的台子也记为售罄。缺少索引的旧档仍尊重已购标记。
                    else if (i >= entry.shopGoodsIndices.Count) shops[i].RestorePurchased(-1);
                    else if (entry.shopGoodsIndices[i] != -1) shops[i].RestorePurchased(entry.shopGoodsIndices[i]);
                }
                else if (i < entry.shopGoodsIndices.Count)
                {
                    shops[i].RestoreGoods(entry.shopGoodsIndices[i]);
                }
            }
        }

        public HashSet<IDamageable> GetEnemies()
        {
            return enemySet;
        }
    }
}
