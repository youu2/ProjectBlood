using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectBlood
{
    public sealed class AchievementPanel : MonoBehaviour
    {
        [System.Serializable]
        public class Row
        {
            public TMP_Text title, description, progress, reward, state;
            public Image fill, stripe;
            public Button claim;
        }

        public RectTransform board;
        public Button back;
        public TMP_Text balance, completed, receipt;
        public Row[] rows;
        public Color ready, normal, collected, ink, paper;

        private RectTransform canvas;
        private bool previousPause;

        private void Awake()
        {
            back.onClick.AddListener(Close);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].claim.onClick.AddListener(() =>
                {
                    if (!AchievementState.TryClaim(index)) return;
                    receipt.text = $"已领取  +{AchievementState.Goals[index].reward}  传承点";
                    Refresh();
                });
            }
        }

        public void Open()
        {
            if (gameObject.activeSelf) return;
            previousPause = Global.IsGamePaused;
            Global.IsGamePaused = true;
            canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            gameObject.SetActive(true);
            OnRectTransformDimensionsChange();
            EventSystem.current?.SetSelectedGameObject(null);
            receipt.text = "奖励可用于局外成长";
            Refresh();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!canvas || !isActiveAndEnabled) return;
            var size = canvas.rect.size;
            board.localScale = Vector3.one * Mathf.Min(1, size.x / board.rect.width, size.y / board.rect.height);
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            Global.IsGamePaused = previousPause;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void Refresh()
        {
            int count = 0;
            balance.text = LegacyUpgradeState.LegacyPoint.Value.ToString();
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                var goal = AchievementState.Goals[i];
                int progress = AchievementState.Progress(i);
                bool taken = AchievementState.IsClaimed(i);
                bool available = AchievementState.CanClaim(i);
                if (taken || available) count++;
                row.title.text = goal.title;
                row.description.text = goal.description;
                row.reward.text = $"+{goal.reward}";
                row.progress.text = $"{progress} / {goal.target}";
                row.fill.rectTransform.localScale = new Vector3(Mathf.Clamp01((float)progress / goal.target), 1, 1);
                row.claim.interactable = available;
                row.state.text = taken ? "已领取" : available ? "领取" : "未达成";
                row.state.color = available ? ink : paper;
                row.stripe.color = row.claim.image.color = taken ? collected : available ? ready : normal;
            }
            completed.text = $"{count:00} / {rows.Length:00}";
        }
    }
}
