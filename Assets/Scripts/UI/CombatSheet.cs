using System.Text;
using TMPro;
using UnityEngine;
using static ProjectBlood.CombatLayout;

namespace ProjectBlood
{
    // 从暂停页进入。Tab 与 Esc 共用暂停逻辑，不接管升级、换关或技能期间的时间控制。
    internal sealed class CombatSheet
    {
        private readonly RectTransform root;
        private readonly TextMeshProUGUI summary, resources, actions, guns, rooms;
        public bool Visible => root.gameObject.activeSelf;

        public CombatSheet(Transform parent)
        {
            var backdrop = Block(parent, "CombatSheet", 0, 0, 0, 0, new Color32(4, 10, 13, 249));
            backdrop.raycastTarget = true;
            root = backdrop.rectTransform;
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
            var body = Block(root, "Report", 0, 0, 1080, 670, Ink).rectTransform;
            body.anchorMin = body.anchorMax = body.pivot = Vector2.one * .5f;
            Block(body, "Signal", 0, 0, 1080, 6, Lime);
            Label(body, "行动战报", 40, 22, 300, 64, 45, White);
            summary = Label(body, "", 310, 28, 720, 50, 26, Muted);
            summary.alignment = TextAlignmentOptions.MidlineRight;
            Block(body, "Divider", 40, 98, 1000, 2, Muted);
            Label(body, "01    血库循环", 40, 115, 480, 40, 26, Lime);
            Label(body, "02    战斗动作", 565, 115, 455, 40, 26, Lime);
            resources = Label(body, "", 40, 159, 500, 136, 25, White);
            actions = Label(body, "", 565, 159, 480, 136, 25, White);
            resources.lineSpacing = actions.lineSpacing = 28;
            Block(body, "Divider", 40, 306, 1000, 2, Muted);
            Label(body, "03    武器贡献", 40, 326, 450, 40, 26, Lime);
            Label(body, "04    最近战斗房", 565, 326, 450, 40, 26, Lime);
            Label(body, "武器<pos=138>强化 / 开火<pos=320>伤害<pos=426>击杀", 40, 370, 502, 38, 22, Muted);
            Label(body, "关卡<pos=145>状态<pos=260>用时<pos=390>受伤", 565, 370, 470, 38, 22, Muted);
            guns = Label(body, "", 40, 414, 510, 198, 24, White);
            rooms = Label(body, "", 565, 414, 480, 198, 24, White);
            guns.lineSpacing = rooms.lineSpacing = 20;
            guns.alignment = rooms.alignment = TextAlignmentOptions.TopLeft;
            Label(body, "[TAB]  关闭战报      [ESC]  继续行动", 40, 611, 1000, 42, 22, Muted);
            Hide();
        }

        public void Hide() => root.gameObject.SetActive(false);

        public void Show()
        {
            var canvas = root.GetComponentInParent<Canvas>().rootCanvas;
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            float scale = Mathf.Min(1f, size.x / 1140, size.y / 730);
            root.localScale = Vector3.one * scale;
            root.sizeDelta = size / scale;
            root.gameObject.SetActive(true);
            var r = CombatReport.Current;
            int seconds = (int)Global.RunElapsedSeconds;
            summary.text = $"行动时间    {seconds / 60:00}:{seconds % 60:00}       战斗房    {r.rooms.Count:00}";
            resources.text = $"当前脏血 {BloodBank.Instance.CurrentBloodAmount}<pos=180>入账 +{r.received}<pos=334>支付 -{r.spent}\n" +
                $"溢出 {r.overflow}<pos=180>空库 {r.emptySeconds:0.0} 秒\n" +
                $"生命损失 {r.damageTaken:0.#}<pos=245>实际恢复 {r.healingReceived:0.#}\n" +
                $"纯血生成量  {r.healingGenerated:0.#}";
            actions.text = $"切枪 {r.switches}<pos=150>袖剑击杀 / 施放 {r.executions} / {r.casts}\n" +
                $"强化换弹 {r.reloads - r.dryReloads}<pos=230>普通换弹 {r.dryReloads}\n" +
                $"特殊换弹支付  {r.specialSpent}\n最近受伤来源  {(string.IsNullOrEmpty(r.lastHit) ? "无" : r.lastHit)}";
            var rows = new StringBuilder();
            foreach (var gun in r.guns)
                rows.AppendLine($"{gun.name}<pos=138>{gun.enhanced} / {gun.shots}<pos=320>{gun.damage:0}<pos=426>{gun.kills}");
            guns.text = rows.Length == 0 ? "尚未开火" : rows.ToString().TrimEnd();
            rows.Clear();
            for (int i = r.rooms.Count - 1; i >= Mathf.Max(0, r.rooms.Count - 6); i--)
            {
                var entry = r.rooms[i];
                rows.AppendLine($"{(entry.floor - 1) / 3 + 1} - {(entry.floor - 1) % 3 + 1}<pos=145>{(entry.cleared ? "清场" : "交战")}<pos=260>{entry.seconds:0.0} 秒<pos=390>{entry.damageTaken:0.#}");
            }
            rooms.text = rows.Length == 0 ? "尚未接敌" : rows.ToString().TrimEnd();
        }
    }
}
