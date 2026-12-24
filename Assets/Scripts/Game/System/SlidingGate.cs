using UnityEngine;

namespace ProjectBlood
{
    // 三格门洞共用一对门扇。用图集裁切模拟滑入门框，避免穿出墙角，也不拉伸印花。
    public sealed class SlidingGate : MonoBehaviour
    {
        internal sealed class Art
        {
            public readonly Sprite Frame, Sill;
            public readonly Sprite[] First = new Sprite[49], Second = new Sprite[49];
            public readonly bool Vertical;

            public Art(string chapter, bool vertical)
            {
                Vertical = vertical;
                var texture = Resources.Load<Texture2D>("Dungeons/" + chapter + (vertical ? "GateV" : "GateH"));
                Sprite Cut(int x, int y, int w, int h) =>
                    Sprite.Create(texture, new Rect(x, y, w, h), Vector2.one * .5f, 32, 0, SpriteMeshType.FullRect);

                Frame = vertical ? Cut(64, 0, 32, 112) : Cut(0, 0, 112, 48);
                Sill = vertical ? Cut(32, 8, 32, 96) : Cut(8, 48, 96, 48);
                for (int i = 1; i <= 48; i++)
                {
                    First[i] = vertical ? Cut(0, 56 - i, 32, i) : Cut(56 - i, 96, i, 48);
                    Second[i] = vertical ? Cut(0, 56, 32, i) : Cut(56, 96, i, 48);
                }
            }

            public void Release()
            {
                Destroy(Frame);
                Destroy(Sill);
                for (int i = 1; i <= 48; i++)
                {
                    Destroy(First[i]);
                    Destroy(Second[i]);
                }
            }
        }

        public bool Vertical => art.Vertical;
        public float Closure { get; private set; }
        Door[] blocks;
        Art art;
        SpriteRenderer first, second, frame;
        float duration, target, fadeAlpha;

        internal void Initialize(Door[] cells, Art sprites, Material material, float seconds, float coveredAlpha)
        {
            blocks = cells;
            art = sprites;
            duration = Mathf.Max(.05f, seconds);
            fadeAlpha = coveredAlpha;
            Vector3 center = Vector3.zero;
            foreach (var cell in cells)
            {
                center += cell.transform.position;
                cell.GetComponent<SpriteRenderer>().enabled = false;
            }
            transform.position = center / cells.Length;
            int order = DungeonDepth.Order(transform.position.y - (Vertical ? 1.5f : .5f));
            SpriteRenderer Part(string key, Sprite sprite, int depth)
            {
                var part = new GameObject(key).AddComponent<SpriteRenderer>();
                part.transform.SetParent(transform, false);
                part.sharedMaterial = material;
                part.sprite = sprite;
                part.sortingLayerID = DungeonDepth.Layer;
                part.sortingOrder = depth;
                return part;
            }

            var lift = Vector3.up * (Vertical ? .5f : .25f);
            var sill = Part("Threshold", art.Sill, -89);
            sill.sortingLayerID = SortingLayer.NameToID("Default");
            frame = Part("Frame", art.Frame, order + 2);
            frame.transform.localPosition = lift;
            first = Part("First", null, order + 1);
            second = Part("Second", null, order + 1);
            enabled = false;
        }

        internal void SetClosed(bool closed)
        {
            target = closed ? 1 : 0;
            // 进战当帧封住回撤路径。投影与原门格同生灭，开门完全收回才释放。
            if (closed) foreach (var block in blocks) block.gameObject.SetActive(true);
            enabled = true;
        }

        void LateUpdate()
        {
            if (Closure != target)
            {
                // Boss 出场冻结游戏时间，门锁与一次性音效仍同步。
                // 读档或卡顿后的长帧仍保留可见的滑动过程。
                float elapsed = Time.timeScale == 0 ? Time.unscaledDeltaTime : Time.deltaTime;
                float step = Mathf.Min(.125f, elapsed / duration);
                Closure = Mathf.MoveTowards(Closure, target, step);
                int pixels = Mathf.RoundToInt(Mathf.SmoothStep(0, 48, Closure));
                Vector3 travel = (Vertical ? Vector3.up : Vector3.right) * ((96 - pixels) / 64f);
                Vector3 lift = Vector3.up * (Vertical ? .5f : .25f);
                first.sprite = art.First[pixels];
                second.sprite = art.Second[pixels];
                first.transform.localPosition = lift - travel;
                second.transform.localPosition = lift + travel;
            }
            if (Closure == 0 && target == 0)
            {
                foreach (var block in blocks) block.gameObject.SetActive(false);
                frame.color = Color.white;
                enabled = false;
                return;
            }

            if (Vertical) return;
            bool covered = false;
            foreach (var actor in DungeonDepth.Active)
            {
                Vector3 offset = actor.Feet - transform.position;
                if (offset.y >= .46f && offset.y <= 1 && Mathf.Abs(offset.x) <= 1.5f + actor.HalfWidth)
                {
                    covered = true;
                    break;
                }
            }
            first.color = second.color = frame.color = new Color(1, 1, 1, covered ? fadeAlpha : 1);
        }
    }
}
