using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectBlood
{
    public partial class MapController
    {
        [Header("医疗舱 01")]
        [SerializeField, Range(0, .25f)] float deckParallax = .095f;
        [SerializeField, Range(0, 1)] float panelLight = .82f;
        public Room ClinicRoom { get; private set; }
        bool FixedClinic => RunSaveManager.ClinicRun && Global.currentDifficulty == 0;
        readonly Dictionary<int, Tile> clinicTiles = new Dictionary<int, Tile>();

        // 独立入口复现 1-1 第三种拓扑。沿用现有房间模板、门、过道、寻路与检查点。
        void GenerateClinicLayout()
        {
            var start = new RoomGenerateConfig
            {
                roomNode = new RoomNode(RoomType.InitRoom),
                doorDirections = new HashSet<Direction>()
            };
            DynamicDoorLayout[0, 0] = start;
            RoomGenerateConfig Link(RoomGenerateConfig from, Direction direction, RoomType type)
            {
                var next = CreateRoomConfig(from, from.roomNode.NextRoom(type), direction);
                from.doorDirections.Add(direction);
                DynamicDoorLayout[next.roomPosX, next.roomPosY] = next;
                return next;
            }
            var clinic = Link(start, Direction.Up, RoomType.NormalRoom);
            Link(clinic, Direction.Left, RoomType.NormalRoom);
            Link(clinic, Direction.Right, RoomType.NormalRoom);
            var chest = Link(clinic, Direction.Up, RoomType.ChestRoom);
            Link(chest, Direction.Up, RoomType.BossRoom);
        }

        // 在逻辑地图全部生成之后装饰与出生室直接相连的普通房。重载也由门向和格位识别。
        void DressClinic()
        {
            if (Global.currentDifficulty != 0) return;
            var start = DynamicDoorLayout[0, 0];
            if (start == null || start.doorDirections.Count != 1) return;
            foreach (var dir in start.doorDirections)
            {
                int x = dir == Direction.Left ? -1 : dir == Direction.Right ? 1 : 0;
                int y = dir == Direction.Down ? -1 : dir == Direction.Up ? 1 : 0;
                var candidate = RoomGrid[x, y];
                if (candidate && candidate.roomConfig.roomType == RoomType.NormalRoom &&
                    candidate.roomConfig.Width == 19 && candidate.roomConfig.Height == 19)
                    ClinicRoom = candidate;
            }
            if (!ClinicRoom) return;
            var center = ClinicRoom.transform.position;
            var material = floorTilemap.GetComponent<TilemapRenderer>().sharedMaterial;
            var atlas = Resources.Load<Texture2D>("Clinic01/Bulkheads");
            var lower = Plate("LowerDeck", center, -140, transform);
            lower.gameObject.AddComponent<DeckParallax>().Initialize(deckParallax);
            Plate("SterileDeck", center, -95, ClinicRoom.transform);
            var pools = new GameObject("LightPools").transform;
            pools.SetParent(ClinicRoom.transform, false);
            void Glow(Vector3 point)
            {
                var pool = Plate("LightPool", point + Vector3.down * .8f, -91, pools);
                pool.color = new Color(1, .84f, .9f, panelLight * .55f);
            }

            SpriteRenderer Plate(string key, Vector3 position, int order, Transform parent)
            {
                var go = new GameObject(key);
                go.transform.SetParent(parent, false);
                go.transform.position = position;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = material;
                sr.sortingOrder = order;
                sr.sprite = Resources.Load<Sprite>("Clinic01/" + key);
                return sr;
            }

            var origin = wallTilemap.WorldToCell(center) - new Vector3Int(9, 9, 0);
            origin.z = 0;
            // 一整行七格才放灯箱，拆成原行的独立格，仍由已有遮挡系统逐格淡化。
            bool continuous = true;
            for (int x = 6; x <= 12; x++)
                continuous &= wallTilemap.HasTile(origin + new Vector3Int(x, 14, 0));
            for (int y = 0; y < 19; y++)
            for (int x = 0; x < 19; x++)
            {
                var cell = origin + new Vector3Int(x, y, 0);
                if (!wallTilemap.HasTile(cell)) continue;
                var point = wallTilemap.CellToWorld(cell) + Vector3.right * .5f;
                int index = 14 + (x * 3 + y) % 7;
                bool side = x == 0 || x == 18;
                // 纵段使用贯通的管槽，下面一行的顶面压住本格正面。端头保留设备面板。
                if (y > 0 && y < 18 && wallTilemap.HasTile(cell + Vector3Int.down))
                    index = 21 + (y % 4);
                if ((y == 7 || y == 11) && side) index = 25;
                if ((x == 7 || x == 11) && (y == 0 || y == 18)) index = 17;
                if (y == 18 && x >= 1 && x <= 7) index = (continuous ? 35 : 0) + x - 1;
                if (y == 18 && x >= 12 && x <= 16) index = 28 + x - 12;
                if (y == 0 && x >= 11 && x <= 17) index = 7 + x - 11;
                if (continuous && y == 14 && x >= 6 && x <= 12) index = x - 6;
                if (y == 4 && x > 6 && x < 12) index = 28 + x - 7;
                if (!clinicTiles.TryGetValue(index, out var tile))
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.colliderType = Tile.ColliderType.None;
                    tile.flags = TileFlags.LockTransform;
                    tile.sprite = Sprite.Create(atlas, new Rect(index % 7 * 32, atlas.height - (1 + index / 7) * 48, 32, 48),
                        new Vector2(.5f, 0), 32, 0, SpriteMeshType.FullRect);
                    tile.sprite.name = "ClinicPanel" + index;
                    clinicTiles.Add(index, tile);
                }
                wallRows[cell.y].SetTile(cell, tile);
                if (y > 0 && !wallTilemap.HasTile(cell + Vector3Int.down))
                {
                    Plate("Contact", point + Vector3.down * .25f, -90, ClinicRoom.transform);
                    if (index == 1 || index == 5 || index == 30 || index == 17 || index == 38) Glow(point);
                }
            }
            // 三块实体门仍分别阻挡角色和光线，门锁图仅随中间门激活。
            foreach (var door in ClinicRoom.GetComponentsInChildren<Door>(true))
            {
                var sr = door.GetComponent<SpriteRenderer>();
                var diff = door.transform.position - center;
                bool vertical = Mathf.Abs(diff.x) > Mathf.Abs(diff.y);
                sr.enabled = false;
                if (Mathf.Abs(vertical ? diff.y : diff.x) > .1f) continue;
                var threshold = Plate("Threshold", door.transform.position, -89, ClinicRoom.transform);
                var seal = Plate("Seal", door.transform.position, -10, door.transform);
                float angle = vertical ? (diff.x > 0 ? -90 : 90) : (diff.y > 0 ? 0 : 180);
                threshold.transform.rotation = Quaternion.Euler(0, 0, angle);
                seal.transform.rotation = threshold.transform.rotation;
                // 出生通道的引导箭头指向首战室，其余通道朝向各自出口。
                if (Vector3.Dot(diff, center - RoomGrid[0, 0].transform.position) < 0)
                    threshold.transform.Rotate(0, 0, 180);
            }
        }
    }
}
