using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectBlood
{
    public partial class MapController
    {
        [Header("舱内美术")]
        [SerializeField, Range(0, .25f)] float deckParallax = .095f;
        [SerializeField, Range(0, 1)] float panelLight = .82f;
        public Room ClinicRoom { get; private set; }
        bool FixedClinic => RunSaveManager.ClinicRun && Global.currentDifficulty == 0;
        readonly Dictionary<int, Tile> panelTiles = new Dictionary<int, Tile>();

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

        // 旧图集的 6 行保持原索引，产品图集从 42 起。每款一行七格，配套地面标识包含嵌砖与无框喷漆。
        const int FirstProduct = 42;
        const int ProductCount = 6;
        const int ReactorProductCount = 12;
        const int ReactorSprayCount = 16;

        // 地图的格位、种类、掩体模板均随检查点保存。独立抽签，不推进战斗随机序列。
        static System.Random ChapterPrintRandom(IEnumerable<Room> rooms, int level)
        {
            int seed = level + 1;
            foreach (var room in rooms)
            {
                var pos = room.roomGenerateConfig;
                unchecked
                {
                    seed = seed * 31 + pos.roomPosX;
                    seed = seed * 31 + pos.roomPosY;
                    seed = seed * 31 + (int)room.roomConfig.roomType;
                    foreach (string row in room.roomConfig.roomMap)
                        foreach (char tile in row) seed = seed * 31 + tile;
                }
            }
            return new System.Random(seed);
        }

        // 只用绘图源留空的角落。A、B、C、D 从左上顺时针，整砖替换，无中心缝。
        bool DressProductInlay(Room room, string deck, int[] products, System.Random random, Material material)
        {
            var (corners, pick) = deck switch
            {
                "Intake" => ("AB", 0),
                "Wash" => ("BD", 1),
                "Lock" => ("AC", 1),
                "Dose" => ("AC", 1),
                "Market2" => ("BC", 0),
                "Market3" => ("AD", 0),
                "Supply1" => ("AB", 2),
                "Supply2" => ("BD", 2),
                "Supply3" => ("CD", 2),
                _ => ("", -1)
            };
            if (industrial)
            {
                // 动力舱和反应堆的双格检修牌分别对应当关前三张屏。固定留空的第三排左右两侧。
                pick = room.roomConfig.roomType switch
                {
                    RoomType.InitRoom => 0, RoomType.ChestRoom => 1, RoomType.ShopRoom => 2, _ => -1
                };
                corners = "AB";
            }
            if (pick < 0) return false;
            if (!industrial && products[pick] == 1) return true; // 芝士汉堡只用喷漆。
            char corner = corners[random.Next(corners.Length)];
            float dx = room.roomConfig.Width * .5f - 5;
            float dy = room.roomConfig.Height * .5f - 2.5f;
            var offset = new Vector3(corner == 'A' || corner == 'D' ? -dx : dx,
                corner == 'A' || corner == 'B' ? dy : -dy);
            var panel = ChapterPlate("Product" + products[pick], room.transform.position + offset, -94, room.transform, material);
            panel.name = "ProductInlay";
            return false;
        }

        // 喷漆只保留笔画，按像素放置，可横跨多块地砖。静态房型避开既有印刷与货架。
        static readonly Vector2Int[] WardSprayOffsets =
        {
            new(-147, 159), new(147, 159), new(-151, -145), new(142, -145),
            new(0, 117), new(0, -112), new(0, 159), new(0, -145)
        };

        // 在输送带内侧预留印刷区，避开第 3 排铭牌和两端的机架。掩体伸出半格也算占用。
        static readonly Vector2Int[] IndustrialSprayOffsets =
        {
            new(-126, 137), new(126, 137), new(-126, -137), new(126, -137),
            new(0, 137), new(0, -137), new(0, 94), new(0, -94),
            new(-154, -137), new(154, -137)
        };

        void DressFloorSpray(Room room, string deck, string key, System.Random random, Material material)
        {
            var offset = deck switch
            {
                "Intake" => new Vector2Int(138, 104),
                "Wash" => new Vector2Int(-131, -103),
                "Lock" => new Vector2Int(130, -96),
                "Supply1" => new Vector2Int(-133, 105),
                "Supply2" => new Vector2Int(136, -96),
                "Supply3" => new Vector2Int(-124, 94),
                "Market2" => new Vector2Int(-137, 108),
                "Market3" => new Vector2Int(128, -106),
                "Lift" => new Vector2Int(145, 147),
                "Transit" => new Vector2Int(-142, -122),
                "Isolation" => new Vector2Int(170, 128),
                _ => Vector2Int.zero
            };
            var center = room.transform.position;
            Vector3 Position(Vector2Int p) => center + new Vector3(p.x, p.y) / 32f;
            if (offset == Vector2Int.zero)
            {
                // 144×48 的透明喷漆，检查掩体向上伸出的半格。没有完整空位就跳过。
                bool Clear(Vector2Int p)
                {
                    // 第三章出生房和首领房的北侧固定印有整幅图文，短喷漆从南半区选位。
                    if (reactor && p.y > 0 && (room.roomConfig.roomType == RoomType.InitRoom ||
                        room.roomConfig.roomType == RoomType.BossRoom)) return false;
                    var pos = Position(p);
                    var from = wallTilemap.WorldToCell(pos - new Vector3(2.249f, 1.249f));
                    var to = wallTilemap.WorldToCell(pos + new Vector3(2.249f, .749f));
                    for (int y = from.y; y <= to.y; y++)
                    for (int x = from.x; x <= to.x; x++)
                        if (wallTilemap.HasTile(new Vector3Int(x, y, 0))) return false;
                    return true;
                }
                var offsets = industrial ? IndustrialSprayOffsets : WardSprayOffsets;
                offset = offsets.OrderBy(_ => random.Next()).FirstOrDefault(Clear);
                if (offset == Vector2Int.zero) return;
            }
            var stencil = ChapterPlate(key, Position(offset), -94, room.transform, material);
            stencil.name = "FloorSpray";
            stencil.color = new Color(1, 1, 1, .84f);
        }

        bool industrial, reactor;
        // 读档会在 DressChapter 之前创建宝箱、恢复货架，不能依赖尚未赋值的 industrial。
        internal static bool IsTraxusChapter => Global.currentDifficulty >= 3 && Global.currentDifficulty < 6;
        string DeckPath => reactor ? "Arachne03/" : industrial ? "Traxus02/" : "Clinic01/";

        // 第二章有四至五战，第三章有五至六战。出生房相连的普通房始终用本关首战图。
        static string IndustrialDeck(RoomType type, int stage, int slot) => type switch
        {
            RoomType.InitRoom => "Dock" + stage,
            RoomType.ChestRoom => "Cargo" + stage,
            RoomType.ShopRoom => "Trade" + stage,
            RoomType.BossRoom => "Shaft" + stage,
            _ => "Line" + stage + (slot + 1)
        };

        void DressChapter()
        {
            int level = Global.currentDifficulty;
            if (level < 0 || level > 8) return;
            reactor = level >= 6;
            industrial = level >= 3;
            var rooms = new List<Room>();
            RoomGrid.ForEach((x, y, room) => { if (room) rooms.Add(room); });
            // 固定抽签顺序，读档重建网格时不依赖房间插入顺序。
            rooms = rooms.OrderBy(r => r.roomGenerateConfig.roomPosY).ThenBy(r => r.roomGenerateConfig.roomPosX).ToList();
            // 布局可能绕回出生房旁边。只按实际连通的出口识别首战，不能用直线距离。
            var firstWard = DynamicDoorLayout[0, 0].doorDirections.FirstOrDefault() switch
            {
                Direction.Up => RoomGrid[0, 1],
                Direction.Down => RoomGrid[0, -1],
                Direction.Left => RoomGrid[-1, 0],
                _ => RoomGrid[1, 0]
            };
            var wards = rooms.Where(r => r.roomConfig.roomType == RoomType.NormalRoom)
                .OrderByDescending(r => r == firstWard).ToList();
            if (level == 0) ClinicRoom = firstWard;

            var material = floorTilemap.GetComponent<TilemapRenderer>().sharedMaterial;
            var atlas = Resources.Load<Texture2D>(DeckPath + "Bulkheads");
            var productAtlas = Resources.Load<Texture2D>(DeckPath + (industrial ? "Products" : "ClinicProducts"));
            var random = ChapterPrintRandom(rooms, level);
            // 一张七格灯箱只抽一次。两张图集共用同一条随机序列，不按新旧款分配名额。
            var lineup = new[] { 0, 7, 35 }
                .Concat(Enumerable.Range(0, reactor ? ReactorProductCount : ProductCount).Select(id => FirstProduct + 7 * id))
                .OrderBy(_ => random.Next()).ToArray();
            var posters = new Queue<int>(lineup);
            // 嵌砖优先配对当关抽中的商品，数量不足时继续沿同一排列取不同款。
            var products = lineup.Where(index => index >= FirstProduct)
                .Select(index => (index - FirstProduct) / 7).Take(3).ToArray();
            // 后两章前 3 张在主图集的第 0、1、5 排，余款在第二张图集。
            if (industrial)
                products = lineup.Take(3).Select(index => index switch
                {
                    0 => 0, 7 => 1, 35 => 2, _ => 3 + (index - FirstProduct) / 7
                }).ToArray();
            // 四屏均为产品且汉堡排第四时，给它保留一个地面名额。
            if (!industrial && lineup[3] == FirstProduct + 7 && !products.Contains(1)) products[2] = 1;
            var sprays = new Queue<int>(Enumerable.Range(0, reactor ? ReactorSprayCount : 9).OrderBy(_ => random.Next()));
            var origin = ClinicRoom ? ClinicRoom.transform.position : RoomGrid[0, 0].transform.position;
            var lower = ChapterPlate("LowerDeck", origin, -140, transform,
                industrial ? Resources.Load<Material>(DeckPath + "DeckMotion") : material);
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
            if (reactor)
            {
                // 全关共用一张覆盖地图的四边形。雾取世界坐标，镜片取屏幕坐标，镜头移动不用更新对象。
                var air = ChapterPlate("FrostRim", origin, -30000, transform, Resources.Load<Material>(DeckPath + "VentMist"));
                air.sortingLayerName = "OnPlayer";
                var rim = air.sprite.bounds.size;
                air.transform.localScale = new Vector3((lower.size.x + 48) / rim.x, (lower.size.y + 48) / rim.y, 1);
            }

            foreach (var room in rooms)
            {
                int slot = wards.IndexOf(room);
                string deck = industrial ? IndustrialDeck(room.roomConfig.roomType, level % 3 + 1, slot) : room.roomConfig.roomType switch
                {
                    RoomType.InitRoom => level == 0 ? "Intake" : level == 1 ? "Wash" : "Lock",
                    RoomType.ChestRoom => "Supply" + (level + 1),
                    RoomType.ShopRoom => "Market" + (level + 1),
                    RoomType.BossRoom => level == 0 ? "Lift" : level == 1 ? "Transit" : "Isolation",
                    _ => WardDecks[level * 3 + slot % 3]
                };
                var floor = ChapterPlate(deck, room.transform.position, -95, room.transform, material);
                floor.name = reactor ? "ReactorDeck" : industrial ? "FoundryDeck" : "SterileDeck";
                bool cheese = DressProductInlay(room, deck, products, random, material);
                DressFloorSpray(room, deck, cheese ? "Product1" : "Spray" + sprays.Dequeue(), random, material);
                DressChapterWalls(room, slot, atlas, productAtlas, posters, material);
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
                        ChapterPlate(up ? "LinkV" : "LinkH", (start + end) * .5f, -94, room.transform, material);
                }
            }
        }

        SpriteRenderer ChapterPlate(string key, Vector3 position, int order, Transform parent, Material material)
        {
            var sr = new GameObject(key).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.transform.position = position;
            sr.sharedMaterial = material;
            sr.sortingOrder = order;
            sr.sprite = Resources.Load<Sprite>(DeckPath + key);
            return sr;
        }

        // Bulkheads 的横墙与纵向管线分开排布。17、25 为门牌，不参与普通墙的循环。
        static readonly int[] FoundryBeams = { 16, 33, 19, 14, 18, 20, 34, 15 };
        static readonly int[] FoundryPipes = { 22, 21, 24, 27, 22, 26, 23, 24 };

        void DressChapterWalls(Room room, int slot, Texture2D atlas, Texture2D productAtlas,
            Queue<int> posters, Material material)
        {
            int w = room.roomConfig.Width, h = room.roomConfig.Height;
            var origin = wallTilemap.WorldToCell(room.transform.position) - new Vector3Int(w / 2, h / 2, 0);
            origin.z = 0;
            Vector3Int Cell(int x, int y) => origin + new Vector3Int(x, y, 0);
            var panels = new Dictionary<Vector3Int, int>();
            // 整组检查通过才占用墙格。7 格是灯箱，5 格是冷柜或压力机，二者不重叠。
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
                        int primary = posters.Dequeue();
                        if (!Panel(w / 2 - 3, h - 5, primary) && !Panel(w / 2 - 3, h - 7, primary))
                            Panel(1, h - 1, primary);
                    }
                    if (room == ClinicRoom) Panel(w - 8, 0, posters.Dequeue());
                    if (!Panel(w / 2 - 2, 4, 28, 5)) Panel(w - 7, h - 1, 28, 5);
                    break;
                case RoomType.InitRoom:
                    if (level == 0 || industrial) Panel(1, h - 1, posters.Dequeue());
                    Panel(w - 7, h - 1, 28, 5);
                    break;
                case RoomType.ShopRoom:
                    Panel(1, h - 1, posters.Dequeue());
                    if (!industrial) Panel(w - 8, h - 1, posters.Dequeue());
                    Panel(2, 0, 28, 5);
                    break;
                case RoomType.ChestRoom:
                    Panel(2, h - 1, 28, 5);
                    break;
            }

            // 同一布局重载后仍从同一款起排，错开对面墙的管夹和支撑，不影响设备抽签。
            int offset = level + room.roomGenerateConfig.roomPosX * 3 + room.roomGenerateConfig.roomPosY * 5;
            int IndustrialWall(int x, int y, bool below)
            {
                if (y == 0 || y == h - 1)
                {
                    bool doorway = !wallTilemap.HasTile(Cell(w / 2, y));
                    if (reactor && !doorway && x == w / 2) return 16;
                    if (doorway ? Mathf.Abs(x - w / 2) == 2 : x == w / 2) return 17;
                }
                if (x == 0 || x == w - 1)
                {
                    bool doorway = !wallTilemap.HasTile(Cell(x, h / 2));
                    if (reactor && !doorway && y == h / 2) return 23;
                    if (doorway ? Mathf.Abs(y - h / 2) == 2 : y == h / 2) return 25;
                }
                if (y > 0 && y < h - 1 && below)
                    return FoundryPipes[(offset + y + x * 3) & 7];
                return FoundryBeams[(offset + x + y * 3) & 7];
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
                    if (industrial) index = IndustrialWall(x, y, below);
                    else
                    {
                        index = 14 + (x * 3 + y + level) % 7;
                        if (y > 0 && y < h - 1 && below) index = 21 + y % 4;
                        if ((x == 0 || x == w - 1) && Mathf.Abs(y - h / 2) == 2) index = 25;
                        if ((y == 0 || y == h - 1) && Mathf.Abs(x - w / 2) == 2) index = 17;
                    }
                }
                if (!panelTiles.TryGetValue(index, out var tile))
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.colliderType = Tile.ColliderType.None;
                    tile.flags = TileFlags.LockTransform;
                    var sheet = index >= FirstProduct ? productAtlas : atlas;
                    int local = index >= FirstProduct ? index - FirstProduct : index;
                    tile.sprite = Sprite.Create(sheet, new Rect(local % 7 * 32, sheet.height - (1 + local / 7) * 48, 32, 48),
                        new Vector2(.5f, 0), 32, 0, SpriteMeshType.FullRect);
                    tile.sprite.name = (reactor ? "ReactorPanel" : industrial ? "FoundryPanel" : "ClinicPanel") + index;
                    panelTiles.Add(index, tile);
                }
                wallRows[cell.y].SetTile(cell, tile);
                if (y == 0 || below) continue;
                var point = wallTilemap.CellToWorld(cell) + Vector3.right * .5f;
                ChapterPlate("Contact", point + Vector3.down * .25f, -90, room.transform, material);
                if (index == 1 || index == 5 || index == 30 || index == 17 || index == 38 || index == 10 ||
                    (index >= FirstProduct && index % 7 == 3))
                {
                    var pool = ChapterPlate("LightPool", point + Vector3.down * .8f, -91, pools, material);
                    pool.color = reactor ? new Color(.54f, .8f, 1, panelLight * .48f)
                        : industrial ? new Color(1, .58f, .27f, panelLight * .52f)
                        : new Color(1, .84f, .9f, panelLight * .55f);
                }
            }
        }
    }
}
