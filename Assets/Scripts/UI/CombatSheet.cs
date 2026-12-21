using System.Text;
using TMPro;
using UnityEngine;

namespace ProjectBlood
{
    public sealed class CombatSheet : MonoBehaviour
    {
        [SerializeField] private RectTransform body;
        [SerializeField] private TextMeshProUGUI summary, resources, actions, guns, rooms;
        [SerializeField, Min(1)] private float referenceWidth = 1140, referenceHeight = 730;
        [SerializeField, Min(1)] private int visibleRoomCount = 6;
        [Header("战报文本模板（保留花括号中的数据编号，pos 控制列起点）")]
        [SerializeField] private string summaryFormat = "行动时间    {0:00}:{1:00}       战斗房    {2:00}";
        [SerializeField, TextArea(4, 8)] private string resourcesFormat =
            "当前脏血 {0}<pos=180>入账 +{1}<pos=334>支付 -{2}\n溢出 {3}<pos=180>空库 {4:0.0} 秒\n生命损失 {5:0.#}<pos=245>实际恢复 {6:0.#}\n纯血生成量  {7:0.#}";
        [SerializeField, TextArea(4, 8)] private string actionsFormat =
            "切枪 {0}<pos=150>袖剑击杀 / 施放 {1} / {2}\n强化换弹 {3}<pos=230>普通换弹 {4}\n特殊换弹支付  {5}\n最近受伤来源  {6}";
        [SerializeField] private string weaponRowFormat = "{0}<pos=138>{1} / {2}<pos=320>{3:0}<pos=426>{4}";
        [SerializeField] private string roomRowFormat = "{0} - {1}<pos=145>{2}<pos=260>{3:0.0} 秒<pos=390>{4:0.#}";

        private string Format(string template, params object[] values)
        {
            try { return string.Format(template, values); }
            catch (System.FormatException)
            {
                Debug.LogWarning($"战报模板格式有误，请检查数据编号和花括号：{template}", this);
                return "模板格式有误";
            }
        }

        public bool Visible => gameObject.activeSelf;
        public void Hide() => gameObject.SetActive(false);

        public void Show()
        {
            if (!body || !summary || !resources || !actions || !guns || !rooms) return;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            float scale = Mathf.Min(1f, size.x / referenceWidth, size.y / referenceHeight);
            var rect = (RectTransform)transform;
            // PausePage 本身不是全屏。只适配遮罩，保留 Report 的尺寸、位置与缩放。
            rect.localScale = Vector3.one * scale;
            rect.sizeDelta = size / scale;
            gameObject.SetActive(true);
            var r = CombatReport.Current;
            int seconds = (int)Global.RunElapsedSeconds;
            summary.text = Format(summaryFormat, seconds / 60, seconds % 60, r.rooms.Count);
            resources.text = Format(resourcesFormat, BloodBank.Instance.CurrentBloodAmount, r.received, r.spent,
                r.overflow, r.emptySeconds, r.damageTaken, r.healingReceived, r.healingGenerated);
            actions.text = Format(actionsFormat, r.switches, r.executions, r.casts, r.reloads - r.dryReloads,
                r.dryReloads, r.specialSpent, string.IsNullOrEmpty(r.lastHit) ? "无" : r.lastHit);
            var rows = new StringBuilder();
            foreach (var gun in r.guns) rows.AppendLine(Format(weaponRowFormat, gun.name, gun.enhanced, gun.shots, gun.damage, gun.kills));
            guns.text = rows.Length == 0 ? "尚未开火" : rows.ToString().TrimEnd();
            rows.Clear();
            for (int i = r.rooms.Count - 1; i >= Mathf.Max(0, r.rooms.Count - visibleRoomCount); i--)
            {
                var entry = r.rooms[i];
                rows.AppendLine(Format(roomRowFormat, (entry.floor - 1) / 3 + 1,
                    (entry.floor - 1) % 3 + 1, entry.cleared ? "清场" : "交战", entry.seconds, entry.damageTaken));
            }
            rooms.text = rows.Length == 0 ? "尚未接敌" : rows.ToString().TrimEnd();
        }
    }
}
