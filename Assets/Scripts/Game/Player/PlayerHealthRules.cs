using UnityEngine;

namespace ProjectBlood
{
    [CreateAssetMenu(menuName = "ProjectBlood/Player Health Rules")]
    public sealed class PlayerHealthRules : ScriptableObject
    {
        [Tooltip("总上限中血甲所占的比例，其余为真实生命")]
        [Range(0, 1)] public float armorFraction;
        [Min(0)] public float pureBloodMultiplier;
        [Tooltip("允许溢出的纯血继续修复真实生命")]
        public bool overflowToLife;
    }
}
