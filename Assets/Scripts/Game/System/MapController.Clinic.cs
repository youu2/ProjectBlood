using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectBlood
{
    public partial class MapController
    {
        [Header("医疗舱 1-X")]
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

        // 每关有三间普通房。先认出生房的出口，再按坐标排序，复用存档中的布局，
        // 不依赖字典遍历顺序、模板引用或战斗随机数。首战仍单独供固定入口识别。
        static readonly string[] WardDecks =
        {
            "SterileDeck", "Dose", "Transfer",
            "Spin", "Filter", "Batch",
            "Triage", "Dialysis", "Return"
        };

        void DressClinic()
        {
            int level = Global.currentDifficulty;
            if (level < 0 || level > 2) return;
            var rooms = new List<Room>();
            RoomGrid.ForEach((x, y, room) => { if (room) rooms.Add(room); });
            // 布局可能绕回出生房旁边。只按实际连通的出口识别首战，不能用直线距离。
            var firstWard = DynamicDoorLayout[0, 0].doorDirections.FirstOrDefault() switch
            {
                Direction.Up => RoomGrid[0, 1],
                Direction.Down => RoomGrid[0, -1],
                Direction.Left => RoomGrid[-1, 0],
                _ => RoomGrid[1, 0]
            };
            var wards = rooms.Where(r => r.roomConfig.roomType == RoomType.NormalRoom)
                .OrderByDescending(r => r == firstWard)
                .ThenBy(r => r.roomGenerateConfig.roomPosY).ThenBy(r => r.roomGenerateConfig.roomPosX).ToList();
            if (level == 0) ClinicRoom = firstWard;

            var material = floorTilemap.GetComponent<TilemapRenderer>().sharedMaterial;
            var atlas = Resources.Load<Texture2D>("Clinic01/Bulkheads");
            var origin = ClinicRoom ? ClinicRoom.transform.position : RoomGrid[0, 0].transform.position;
            var lower = ClinicPlate("LowerDeck", origin, -140, transform, material);
            // 以原图为中央块向两侧平铺，整层只用一套视差，避免房间背景交叠。
            var size = lower.sprite.bounds.size;
            var bounds = wallTilemap.localBounds;
            var anchor = wallTilemap.transform.InverseTransformPoint(origin);
            float spanX = Mathf.Max(Mathf.Abs(bounds.min.x - anchor.x), Mathf.Abs(bounds.max.x - anchor.x));
            float spanY = Mathf.Max(Mathf.Abs(bounds.min.y - anchor.y), Mathf.Abs(bounds.max.y - anchor.y));
            lower.drawMode = SpriteDrawMode.Tiled;
            lower.size = new Vector2(size.x * (1 + 2 * Mathf.Ceil(spanX / size.x)),
                size.y * (1 + 2 * Mathf.Ceil(spanY / size.y)));
            lower.gameObject.AddComponent<DeckParallax>().Initialize(deckParallax);

            foreach (var room in rooms)
            {
                int slot = wards.IndexOf(room);
                string deck = room.roomConfig.roomType switch
                {
                    RoomType.InitRoom => level == 0 ? "Intake" : level == 1 ? "Wash" : "Lock",
                    RoomType.ChestRoom => "Supply" + (level + 1),
                    RoomType.ShopRoom => "Market" + (level + 1),
                    RoomType.BossRoom => level == 0 ? "Lift" : level == 1 ? "Transit" : "Isolation",
                    _ => WardDecks[level * 3 + slot % 3]
                };
                var floor = ClinicPlate(deck, room.transform.position, -95, room.transform, material);
                floor.name = "SterileDeck";
                DressClinicWalls(room, slot, atlas, material);
                var cfg = room.roomGenerateConfig;
                foreach (var dir in cfg.doorDirections)
                {
                    if (dir != Direction.Right && dir != Direction.Up) continue;
                    bool up = dir == Direction.Up;
                    var next = RoomGrid[cfg.roomPosX + (up ? 0 : 1), cfg.roomPosY + (up ? 1 : 0)];
                    var axis = up ? Vector3.up : Vector3.right;
                    var start = room.transform.position + axis * ((up ? room.roomConfig.Height : room.roomConfig.Width) / 2);
                    var end = next.transform.position - axis * ((up ? next.roomConfig.Height : next.roomConfig.Width) / 2);
                    if ((end - start).sqrMagnitude >= 16)
                        ClinicPlate(up ? "LinkV" : "LinkH", (start + end) * .5f, -94, room.transform, material);
                }
            }
        }

        static SpriteRenderer ClinicPlate(string key, Vector3 position, int order, Transform parent, Material material)
        {
            var sr = new GameObject(key).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.transform.position = position;
            sr.sharedMaterial = material;
            sr.sortingOrder = order;
            sr.sprite = Resources.Load<Sprite>("Clinic01/" + key);
            return sr;
        }

        void DressClinicWalls(Room room, int slot, Texture2D atlas, Material material)
        {
            int w = room.roomConfig.Width, h = room.roomConfig.Height;
            var origin = wallTilemap.WorldToCell(room.transform.position) - new Vector3Int(w / 2, h / 2, 0);
            origin.z = 0;
            Vector3Int Cell(int x, int y) => origin + new Vector3Int(x, y, 0);
            var panels = new Dictionary<Vector3Int, int>();
            // 整组检查通过才占用墙格。7 格是灯箱，5 格是独立冷柜，二者不重叠。
            bool Panel(int left, int y, int first, int count = 7)
            {
                if (left < 1 || left + count >= w || y < 0 || y >= h) return false;
                for (int x = left; x < left + count; x++)
                    if (!wallTilemap.HasTile(Cell(x, y)) || panels.ContainsKey(Cell(x, y))) return false;
                for (int i = 0; i < count; i++) panels.Add(Cell(left + i, y), first + i);
                return true;
            }

            int level = Global.currentDifficulty;
            switch (room.roomConfig.roomType)
            {
                case RoomType.NormalRoom:
                    // 首战最多两块，其他普通房最多一块。优先利用掩体上的连续七格。
                    if (slot == 0 || slot == (level == 0 ? 1 : 2))
                    {
                        int poster = room == ClinicRoom ? 0 : 7 * ((level + slot) % 2);
                        if (!Panel(w / 2 - 3, h - 5, poster) && !Panel(w / 2 - 3, h - 7, poster))
                            Panel(1, h - 1, poster);
                    }
                    if (room == ClinicRoom) Panel(w - 8, 0, 7);
                    if (!Panel(w / 2 - 2, 4, 28, 5)) Panel(w - 7, h - 1, 28, 5);
                    break;
                case RoomType.InitRoom:
                    if (level == 0) Panel(1, h - 1, 35);
                    Panel(w - 7, h - 1, 28, 5);
                    break;
                case RoomType.ShopRoom:
                    Panel(1, h - 1, 0);
                    Panel(w - 8, h - 1, 7);
                    Panel(2, 0, 28, 5);
                    break;
                case RoomType.ChestRoom:
                    Panel(2, h - 1, 28, 5);
                    break;
            }

            var pools = new GameObject("LightPools").transform;
            pools.SetParent(room.transform, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var cell = Cell(x, y);
                if (!wallTilemap.HasTile(cell)) continue;
                bool below = wallTilemap.HasTile(cell + Vector3Int.down);
                if (!panels.TryGetValue(cell, out int index))
                {
                    index = 14 + (x * 3 + y + level) % 7;
                    if (y > 0 && y < h - 1 && below) index = 21 + y % 4;
                    if ((x == 0 || x == w - 1) && Mathf.Abs(y - h / 2) == 2) index = 25;
                    if ((y == 0 || y == h - 1) && Mathf.Abs(x - w / 2) == 2) index = 17;
                }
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
                if (y == 0 || below) continue;
                var point = wallTilemap.CellToWorld(cell) + Vector3.right * .5f;
                ClinicPlate("Contact", point + Vector3.down * .25f, -90, room.transform, material);
                if (index == 1 || index == 5 || index == 30 || index == 17 || index == 38 || index == 10)
                {
                    var pool = ClinicPlate("LightPool", point + Vector3.down * .8f, -91, pools, material);
                    pool.color = new Color(1, .84f, .9f, panelLight * .55f);
                }
            }
        }
    }
}
