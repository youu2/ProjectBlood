// 玩家血条：数据源 Global.currentHP，双条掉血动画在 HealthBarBase 中
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectBlood
{
    public partial class HealthBar : HealthBarBase
    {
        [SerializeField] private Image armorBar;
        public Color ArmorColor => armorBar.color;
        // 补甲时立即结束红色受伤残影，避免把损失量误读成第三种生命。
        protected override bool ClearDamageTrailOnHeal => true;
        protected override Image InstantBar => armorBar;
        protected override Image DelayedBar => HealthBarRed;
        protected override BindableProperty<float> HpSource => Global.currentHP;
        protected override float GetMaxHp() => Global.INGAME_MAX_HP.Value;

        private void OnEnable()
        {
            Global.HealthPoolsChanged += RefreshPools;
            RefreshPools();
        }

        private void OnDisable() => Global.HealthPoolsChanged -= RefreshPools;

        private void RefreshPools()
        {
            // 青色条显示总量，前景覆盖真实生命，保留原有总伤害延迟条。
            armorBar.fillAmount = CalculateFill(Global.currentHP.Value);
            HealthBarGreen.fillAmount = CalculateFill(Global.RealHP);
        }
    }
}