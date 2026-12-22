using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectBlood
{
    public partial class MapController
    {
        [SerializeField, Range(0f, 1f)] float coveredWallAlpha = .27f;

        readonly Tile[] floors = new Tile[4];
        readonly Tile[] walls = new Tile[4];
        readonly Dictionary<int, Tilemap> wallRows = new Dictionary<int, Tilemap>();
        readonly List<Vector3Int> faded = new List<Vector3Int>(2);
        Vector3Int lastFoot = Vector3Int.back;
        int lastEdge;

        // 一关只加载本章的八张图。读档时必须在恢复难度之后调用。
        void LoadChapterTiles()
        {
            string chapter = Global.currentDifficulty < 3 ? "Clinic" :
                Global.currentDifficulty < 6 ? "Foundry" : "Reactor";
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
                int variant = pattern == 0 ? 2 : pattern == 3 ? 1 : pattern == 4 ? 3 : 0;
                row.SetTile(cell, walls[variant]);
            }
            foreach (var row in wallRows.Values) row.CompressBounds();
            original.enabled = false;
        }

        // 只在跨格或接近列边界时修改遮挡格，避开竖墙内部，防止透出上一块墙的正面。
        void LateUpdate()
        {
            if (!Player.player1 || wallRows.Count == 0) return;
            Vector3 position = Player.player1.transform.position;
            Vector3Int cell = wallTilemap.WorldToCell(position);
            cell.z = 0;
            float dx = position.x - wallTilemap.GetCellCenterWorld(cell).x;
            int edge = dx < -.13f ? -1 : dx > .13f ? 1 : 0;
            if (cell == lastFoot && edge == lastEdge) return;
            lastFoot = cell;
            lastEdge = edge;
            foreach (var old in faded) wallRows[old.y].SetColor(old, Color.white);
            faded.Clear();
            for (int x = Mathf.Min(0, edge); x <= Mathf.Max(0, edge); x++)
            {
                Vector3Int p = cell + new Vector3Int(x, -1, 0);
                if (!wallRows.TryGetValue(p.y, out var row) || !row.HasTile(p) ||
                    wallTilemap.HasTile(p + Vector3Int.up)) continue;
                row.SetColor(p, new Color(1, 1, 1, coveredWallAlpha));
                faded.Add(p);
            }
        }
    }
}
