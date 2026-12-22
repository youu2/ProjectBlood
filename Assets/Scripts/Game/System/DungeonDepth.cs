using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectBlood
{
    // 武器和身体按各自原有层级在组内排序。独立的弹丸和地面预警保持原有表现。
    [RequireComponent(typeof(SortingGroup))]
    public sealed class DungeonDepth : MonoBehaviour
    {
        internal static int Layer => SortingLayer.NameToID("Instances");
        SortingGroup group;
        internal static readonly HashSet<DungeonDepth> Active = new HashSet<DungeonDepth>();
        internal float HalfWidth { get; private set; } = .37f;
        float feetOffset = -.35f;
        internal Vector3 Feet => transform.position + Vector3.up * feetOffset;

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        // 为独立的射击提示保留非负顺序。每格 16 档，远大于现有关卡的纵向范围。
        internal static int Order(float y) => Mathf.Clamp(-16000 - Mathf.RoundToInt(y * 16), -32768, -1);

        void Awake()
        {
            group = GetComponent<SortingGroup>();
            group.sortingLayerID = Layer;
            foreach (var collider in GetComponentsInChildren<Collider2D>())
            {
                if (collider.isTrigger || !collider.enabled) continue;
                var bounds = collider.bounds;
                feetOffset = bounds.min.y - transform.position.y;
                HalfWidth = Mathf.Max(HalfWidth, bounds.extents.x);
                break;
            }
            LateUpdate();
        }

        void LateUpdate()
        {
            group.sortingOrder = Order(Feet.y);
        }
    }
}
