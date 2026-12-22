using UnityEngine;

namespace ProjectBlood
{
    // 共用两段可平铺精灵。锁定时白色刻度从两端合拢，剪断时两半从中间弹开。
    public sealed class StitcherThread : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer area, first, second, left, right, meterA, meterB;
        [SerializeField] private Sprite dashed, taut, flash;
        [SerializeField] private Color brokenColor = new Color32(94, 255, 238, 255);
        [SerializeField, Min(.01f)] private float pinScale = 1;

        private SpriteRenderer[] parts;
        private Material[] originals;

        private void OnEnable()
        {
            if (!DarkLevelController.IsDarkLevel) return;
            var glow = Resources.Load<Material>("Enemies/DarkThread");
            if (!glow) return;
            parts ??= new[] { first, second, left, right, meterA, meterB, area };
            originals ??= new Material[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                originals[i] = parts[i].sharedMaterial;
                parts[i].sharedMaterial = glow;
            }
        }

        private void OnDisable()
        {
            if (originals == null) return;
            for (int i = 0; i < parts.Length; i++)
                if (parts[i]) parts[i].sharedMaterial = originals[i];
        }

        public void Hide() => gameObject.SetActive(false);

        private void Layout(Vector2 a, Vector2 b, Sprite pattern, float lengthRatio, float meter, Color tint)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Vector2 delta = b - a;
            float distance = delta.magnitude;
            transform.position = (a + b) * .5f;
            if (distance > .001f) transform.right = delta;
            float half = distance * .5f;
            first.transform.localPosition = Vector3.left * half;
            second.transform.localPosition = Vector3.right * half;
            first.color = second.color = tint;
            second.enabled = distance > .28f;
            Segment(left, pattern, -half, half * lengthRatio, 1, tint);
            Segment(right, pattern, half, half * lengthRatio, -1, tint);
            Segment(meterA, flash, -half, half * meter, 1, tint);
            Segment(meterB, flash, half, half * meter, -1, tint);
        }

        private static void Segment(SpriteRenderer part, Sprite pattern, float x, float length, int sign, Color tint)
        {
            part.enabled = length > .01f;
            if (!part.enabled) return;
            part.sprite = pattern;
            part.size = new Vector2(length, pattern.bounds.size.y);
            part.transform.localPosition = Vector3.right * (x + sign * length * .5f);
            part.color = tint;
        }

        public void Trace(Vector2 a, Vector2 b)
        {
            first.transform.localScale = second.transform.localScale = Vector3.one * pinScale;
            area.enabled = false;
            Layout(a, b, dashed, 1, 0, Color.white);
        }

        public void Lock(Vector2 a, Vector2 b, float radius, float t)
        {
            first.transform.localScale = second.transform.localScale =
                Vector3.one * (pinScale * (1.25f - .25f * t));
            area.enabled = true;
            // 九宫格两端组成半圆，中段随线长拉伸，覆盖范围与线段距离判定一致。
            float width = 2 * radius;
            area.transform.localScale = Vector3.one * width;
            area.size = new Vector2(1 + Vector2.Distance(a, b) / width, 1);
            Layout(a, b, taut, 1, t, Color.white);
        }

        public void Recoil(Vector2 a, Vector2 b, float t, bool severed)
        {
            first.transform.localScale = second.transform.localScale = Vector3.one * (pinScale * (1 - t));
            area.enabled = false;
            Layout(a, b, flash, severed ? (1 - t) * .78f : 1, 0,
                severed ? brokenColor : Color.Lerp(Color.white, Color.clear, t));
        }
    }
}
