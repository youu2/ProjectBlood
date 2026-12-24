using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectBlood
{
    public partial class MapController
    {
        [SerializeField, Range(0f, 1f)] float coveredWallAlpha = .27f;

        [SerializeField, Range(.15f, .8f)] float gateSlideSeconds = .36f;
        SlidingGate.Art horizontalGate, verticalGate;

        readonly Tile[] floors = new Tile[6];
        readonly Tile[] walls = new Tile[6];
        readonly Dictionary<int, Tilemap> wallRows = new Dictionary<int, Tilemap>();
        HashSet<Vector3Int> faded = new HashSet<Vector3Int>();
        HashSet<Vector3Int> covered = new HashSet<Vector3Int>();

        // 一关只加载本章的墙、地板与两套门。读档时必须在恢复难度之后调用。
        void LoadChapterTiles()
        {
            string chapter = Global.currentDifficulty < 3 ? "Clinic" :
                Global.currentDifficulty < 6 ? "Foundry" : "Reactor";
            horizontalGate = new SlidingGate.Art(chapter, false);
            verticalGate = new SlidingGate.Art(chapter, true);
            for (int i = 0; i < floors.Length; i++)
            {
                floors[i] = CreateTile(chapter + "Floor" + i);
                walls[i] = CreateTile(chapter + "Wall" + i);
            }
        }

        static Tile CreateTile(string spriteName)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = spriteName;
            tile.sprite = Resources.Load<Sprite>("Dungeons/" + spriteName);
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.LockTransform;
            return tile;
        }

        void ReleaseChapterTiles()
        {
            horizontalGate?.Release();
            verticalGate?.Release();
            foreach (var tile in clinicTiles.Values)
            {
                Destroy(tile.sprite);
                Destroy(tile);
            }
            foreach (var tile in floors) if (tile) Destroy(tile);
            foreach (var tile in walls) if (tile) Destroy(tile);
        }

        // 保留原 Grid 碰撞、投影与寻路数据。每行共用一个渲染器，墙脚为行底边。
        void DrawWallRows()
        {
            var original = wallTilemap.GetComponent<TilemapRenderer>();
            foreach (var cell in wallTilemap.cellBounds.allPositionsWithin)
            {
                if (!wallTilemap.HasTile(cell)) continue;
                if (!wallRows.TryGetValue(cell.y, out var row))
                {
                    var go = new GameObject("Wall " + cell.y);
                    go.layer = wallTilemap.gameObject.layer;
                    go.transform.SetParent(wallTilemap.transform, false);
                    row = go.AddComponent<Tilemap>();
                    row.tileAnchor = new Vector3(.5f, 0, 0);
                    var renderer = go.AddComponent<TilemapRenderer>();
                    renderer.sharedMaterial = original.sharedMaterial;
                    renderer.sortingLayerID = DungeonDepth.Layer;
                    renderer.sortingOrder = DungeonDepth.Order(row.CellToWorld(cell).y);
                    wallRows.Add(cell.y, row);
                }
                // 位置决定纹样，连续管线/警示带成组，读档不改变墙面，也不消耗战斗随机数。
                int pattern = (cell.x + cell.y * 3) & 7;
                int variant = pattern switch
                {
                    0 => 2, 2 => 4, 3 => 1, 4 => 3, 6 => 5, _ => 0
                };
                row.SetTile(cell, walls[variant]);
            }
            foreach (var row in wallRows.Values) row.CompressBounds();
            DressClinic();
            RoomGrid.ForEach((x, y, room) =>
            {
                if (room) room.BuildGates(horizontalGate, verticalGate, original.sharedMaterial, gateSlideSeconds, coveredWallAlpha);
            });
            original.enabled = false;
        }

        // 先汇总所有角色，再只更新透明度发生变化的格子。共享一块墙时最后离开的角色才恢复它。
        void LateUpdate()
        {
            if (wallRows.Count == 0) return;
            covered.Clear();
            foreach (var actor in DungeonDepth.Active)
            {
                if (actor.gameObject.scene != gameObject.scene) continue;
                Vector3 feet = actor.Feet;
                var above = wallTilemap.WorldToCell(feet + Vector3.up * .04f);
                above.z = 0;
                Vector3Int p = above + Vector3Int.down;
                if (!wallRows.TryGetValue(p.y, out var row)) continue;

                // 48 像素墙只有顶端 16 像素伸入上方通行格。贴边时容许少量物理接触误差。
                Vector3 center = wallTilemap.GetCellCenterWorld(above);
                if (feet.y > center.y) continue;
                int left = wallTilemap.WorldToCell(feet - Vector3.right * actor.HalfWidth).x;
                int right = wallTilemap.WorldToCell(feet + Vector3.right * actor.HalfWidth).x;
                for (p.x = left; p.x <= right; p.x++)
                {
                    if (row.HasTile(p) && !wallTilemap.HasTile(p + Vector3Int.up))
                        covered.Add(p);
                }
            }

            foreach (var p in faded)
                if (!covered.Contains(p)) wallRows[p.y].SetColor(p, Color.white);
            var tint = new Color(1, 1, 1, coveredWallAlpha);
            foreach (var p in covered)
                if (!faded.Contains(p)) wallRows[p.y].SetColor(p, tint);
            (covered, faded) = (faded, covered);
        }
    }
}
