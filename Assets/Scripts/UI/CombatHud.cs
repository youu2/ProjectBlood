using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectBlood
{
    // 沿用 GameUI 的画布与像素字体。所有新增元素只构建一次，切场景时随 GameUI 隐藏。
    internal static class CombatLayout
    {
        internal static readonly Color Ink = new Color32(16, 23, 25, 235);
        internal static readonly Color White = new Color32(242, 241, 222, 255);
        internal static readonly Color Muted = new Color32(168, 190, 185, 255);
        internal static readonly Color Lime = new Color32(211, 250, 96, 255);
        internal static readonly Color Red = new Color32(255, 104, 95, 255);

        internal static void Place(RectTransform rect, Transform parent, float x, float y, float w, float h)
        {
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        internal static Image Block(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.gameObject.layer = parent.gameObject.layer;
            Place(image.rectTransform, parent, x, y, w, h);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI Label(Transform parent, string content, float x, float y,
            float w, float h, float size, Color color, TextMeshProUGUI existing = null)
        {
            var text = existing ? existing :
                new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.gameObject.layer = parent.gameObject.layer;
            Place(text.rectTransform, parent, x, y, w, h);
            text.font = GameUI.GUIInstance.ClipText.font;
            text.enableAutoSizing = false;
            text.fontSize = size;
            text.color = color;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.margin = Vector4.zero;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }
    }

    internal sealed class CombatHud
    {
        private readonly RectTransform panel;
        private readonly TextMeshProUGUI ammo, blood, mode, price, feedback, hint, marker, heal;
        private readonly Image rail;
        private WeaponBase weapon;
        private int current = -1, capacity, cost, rounds = -1, magazine;
        private bool enhanced, loading;
        private float messageUntil, markUntil, healUntil, recovered;
        private int floor = -1;
        private Vector3 impact;
        private CombatReport session;
        private int roomCount = -1;

        public CombatHud(GameUI ui)
        {
            panel = CombatLayout.Block(ui.transform, "CombatHUD", 0, 0, 358, 146, CombatLayout.Ink).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.right;
            panel.anchoredPosition = new Vector2(-34, 32);
            panel.SetSiblingIndex(Mathf.Min(ui.ClipText.transform.GetSiblingIndex(), ui.BloodText.transform.GetSiblingIndex()));
            rail = CombatLayout.Block(panel, "Mode", 0, 0, 6, 146, CombatLayout.Lime);
            mode = CombatLayout.Label(panel, "", 22, 8, 190, 42, 27, CombatLayout.Lime);
            ammo = CombatLayout.Label(panel, "", 186, 6, 154, 44, 34, CombatLayout.White, ui.ClipText);
            ammo.alignment = TextAlignmentOptions.MidlineRight;
            CombatLayout.Block(panel, "Line", 22, 55, 316, 2, new Color32(77, 93, 89, 255));
            blood = CombatLayout.Label(panel, "", 22, 61, 200, 36, 24, CombatLayout.White, ui.BloodText);
            price = CombatLayout.Label(panel, "", 202, 61, 138, 36, 23, CombatLayout.Red);
            price.alignment = TextAlignmentOptions.MidlineRight;
            hint = CombatLayout.Label(panel, "", 22, 102, 322, 32, 21, CombatLayout.Muted);
            feedback = CombatLayout.Label(panel, "", -100, -48, 452, 40, 27, CombatLayout.White);
            feedback.alignment = TextAlignmentOptions.MidlineRight;
            heal = CombatLayout.Label(panel, "", -100, -88, 452, 40, 26, CombatLayout.Lime);
            heal.alignment = TextAlignmentOptions.MidlineRight;
            marker = CombatLayout.Label(ui.transform, "", 0, 0, 120, 36, 24, CombatLayout.Lime);
            marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = marker.rectTransform.pivot = Vector2.one * .5f;
            marker.alignment = TextAlignmentOptions.Center;
            Hide();
        }

        public void Hide()
        {
            panel.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
            messageUntil = markUntil = healUntil = 0;
            heal.text = "";
            feedback.text = "";
            roomCount = -1;
            weapon = null;
        }

        public void Message(string text, Color color)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            feedback.text = text;
            feedback.color = color;
            messageUntil = Time.time + 1.35f;
        }

        public void Heal(float amount)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            recovered = (Time.time < healUntil ? recovered : 0) + amount;
            healUntil = Time.time + 1.05f;
            heal.text = $"纯血拾取  生命 +{recovered:0.##}";
        }

        public void Impact(Vector3 world, bool boosted, bool kill)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            impact = world;
            marker.text = kill ? (boosted ? "强化击杀" : "击杀") : boosted ? "++" : "+";
            marker.color = boosted ? CombatLayout.Lime : CombatLayout.White;
            markUntil = Time.time + (kill ? .38f : .13f);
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
            var report = CombatReport.Current;
            if (session != report || roomCount != report.rooms.Count || floor != Global.currentDifficulty)
            {
                floor = Global.currentDifficulty;
                session = report;
                roomCount = report.rooms.Count;
                var skills = player.GetComponent<SkillManager>();
                string blade = skills ? skills.GetKeyHint("袖剑") : "袖剑";
                hint.text = floor != 0 ? "TAB  战报    滚轮  切枪" : roomCount switch
                {
                    0 => "受伤积血   R 强化   TAB 战报",
                    1 => $"拾纯血回血  {blade} 处决回填",
                    2 => $"出现「危」按 {blade} 处决回填",
                    _ => "滚轮切枪中断换弹   TAB 战报"
                };
            }
            if (rounds != clip.currentAmmo || magazine != clip.maxAmmo)
            {
                rounds = clip.currentAmmo;
                magazine = clip.maxAmmo;
                ammo.text = $"{rounds} / {magazine}";
            }
            if (weapon != gun || enhanced != gun.IsBulletEnhanced || current != bank.CurrentBloodAmount ||
                capacity != bank.MaxBloodAmount || cost != gun.ReloadCost || loading != clip.isReloading)
            {
                weapon = gun;
                enhanced = gun.IsBulletEnhanced;
                loading = clip.isReloading;
                current = bank.CurrentBloodAmount;
                capacity = bank.MaxBloodAmount;
                cost = gun.ReloadCost;
                mode.text = $"{gun.WeaponType}  {(loading ? "装填" : enhanced ? "强化" : "普通")}";
                rail.color = mode.color = loading ? CombatLayout.White : enhanced ? CombatLayout.Lime : CombatLayout.Muted;
                blood.text = $"脏血 {current}/{capacity}";
                price.color = current >= cost ? CombatLayout.Lime : CombatLayout.Red;
                price.text = current >= cost ? $"[R] 强化 -{cost}" : $"[R] 普通 缺{cost - current}";
            }

            if (heal.text.Length > 0 && Time.time >= healUntil) heal.text = "";
            if (feedback.text.Length > 0 && Time.time >= messageUntil) feedback.text = "";
            if (!marker.gameObject.activeSelf) return;
            if (Time.time >= markUntil) { marker.gameObject.SetActive(false); return; }
            var camera = Camera.main;
            if (!camera) return;
            var point = camera.WorldToViewportPoint(impact);
            marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(point.x, point.y);
            marker.rectTransform.anchoredPosition = new Vector2(0, -48);
        }
    }
}
