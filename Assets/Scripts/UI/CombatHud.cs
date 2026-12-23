using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectBlood
{
    public enum HudTone { Neutral, Reward, Damage }

    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private TextMeshProUGUI ammo, blood, mode, feedback, marker, heal;
        [SerializeField] private Image rail, thumbnail;
        [Header("弹匣状态和反馈配色")]
        [SerializeField] private Color normal = new Color32(168, 190, 185, 255);
        [SerializeField] private Color neutral = new Color32(242, 241, 222, 255);
        [SerializeField] private Color reward = new Color32(211, 250, 96, 255);
        [SerializeField] private Color damage = new Color32(255, 104, 95, 255);
        [Header("反馈时长（秒）")]
        [SerializeField, Min(0)] private float messageDuration = 1.35f, healDuration = 1.05f;
        [SerializeField, Min(0)] private float killDuration = .38f, hitDuration = .13f;
        public TextMeshProUGUI Ammo => ammo;
        public TextMeshProUGUI Blood => blood;
        private WeaponBase weapon;
        private SpriteRenderer weaponBody;
        private ReclaimerPresentation sidearm;
        private int current = -1, capacity, rounds = -1, magazine;
        private bool enhanced, loading;
        private float messageUntil, markUntil, healUntil, recovered;
        private Vector3 impact;

        public void Hide()
        {
            panel.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
            messageUntil = markUntil = healUntil = 0;
            heal.text = "";
            feedback.text = "";
            weapon = null;
            thumbnail.sprite = null;
        }

        public void Message(string text, HudTone tone)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            feedback.text = text;
            feedback.color = tone == HudTone.Damage ? damage : tone == HudTone.Reward ? reward : neutral;
            messageUntil = Time.time + messageDuration;
        }

        public void Heal(float amount)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            recovered = (Time.time < healUntil ? recovered : 0) + amount;
            healUntil = Time.time + healDuration;
            heal.text = $"纯血拾取  血甲 +{recovered:0.##}";
        }

        public void Impact(Vector3 world, bool boosted, bool kill)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            impact = world;
            marker.text = kill ? (boosted ? "强化击杀" : "击杀") : boosted ? "++" : "+";
            marker.color = boosted ? reward : neutral;
            markUntil = Time.time + (kill ? killDuration : hitDuration);
            marker.gameObject.SetActive(true);
        }

        public void Refresh()
        {
            var player = Player.player1;
            if (!player || !player.currentWeapon || !MapController.instance || GameUI.IsLoadingPageActive) return;
            var gun = player.currentWeapon;
            var clip = gun.GetGunClip();
            if (clip == null) return;
            if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
            var bank = BloodBank.Instance;
            bool switched = weapon != gun;
            if (switched)
            {
                weapon = gun;
                // 仅取枪身节点，避免把子弹或激光点作为缩图。
                var body = gun.transform.Find("Sprite");
                weaponBody = body ? body.GetComponent<SpriteRenderer>() : null;
                sidearm = gun == player.DE ? player.GetComponent<ReclaimerPresentation>() : null;
            }
            // 同一把武器也会切换弹匣图像。只在切枪时查找一次节点。
            var icon = sidearm && sidearm.SidearmSprite ? sidearm.SidearmSprite : weaponBody ? weaponBody.sprite : null;
            if (switched || thumbnail.sprite != icon)
            {
                thumbnail.sprite = icon;
                thumbnail.enabled = icon != null;
            }
            if (rounds != clip.currentAmmo || magazine != clip.maxAmmo)
            {
                rounds = clip.currentAmmo;
                magazine = clip.maxAmmo;
                ammo.text = $"{rounds} / {magazine}";
            }
            if (switched || enhanced != gun.IsBulletEnhanced || loading != clip.isReloading)
            {
                enhanced = gun.IsBulletEnhanced;
                loading = clip.isReloading;
                mode.text = loading ? "装填" : enhanced ? "强化" : "普通";
                rail.color = mode.color = loading ? neutral : enhanced ? reward : normal;
            }
            if (current != bank.CurrentBloodAmount || capacity != bank.MaxBloodAmount)
            {
                current = bank.CurrentBloodAmount;
                capacity = bank.MaxBloodAmount;
                blood.text = $"脏血 {current}/{capacity}";
            }

            if (heal.text.Length > 0 && Time.time >= healUntil) heal.text = "";
            if (feedback.text.Length > 0 && Time.time >= messageUntil) feedback.text = "";
            if (!marker.gameObject.activeSelf) return;
            if (Time.time >= markUntil) { marker.gameObject.SetActive(false); return; }
            var camera = Camera.main;
            if (!camera) return;
            var point = camera.WorldToViewportPoint(impact);
            // 只让锚点跟随命中位置，偏移由预制体的 Anchored Position 控制。
            marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(point.x, point.y);
        }
    }
}
