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
        float feetOffset;

        // 为独立的射击提示保留非负顺序。每格 16 档，远大于现有关卡的纵向范围。
        internal static int Order(float y) => Mathf.Clamp(-16000 - Mathf.RoundToInt(y * 16), -32768, -1);

        void Awake()
        {
            group = GetComponent<SortingGroup>();
            group.sortingLayerID = Layer;
            foreach (var collider in GetComponentsInChildren<Collider2D>())
            {
                if (collider.isTrigger || !collider.enabled) continue;
                feetOffset = collider.bounds.min.y - transform.position.y;
                break;
            }
            LateUpdate();
        }

        void LateUpdate()
        {
            group.sortingOrder = Order(transform.position.y + feetOffset);
        }
    }
}
