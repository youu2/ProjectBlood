using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectBlood
{
    // 只表现状态。奖励、交互锁定与存档由 Chest 负责。
    public sealed class TraxusCaseView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer flare;
        [SerializeField] Light2D lamp;
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(.1f)] float openingSeconds = .7f;
        [SerializeField, Min(.1f)] float pulsePeriod = 2.4f;
        [SerializeField, Min(0)] float idleIntensity = .14f;
        [SerializeField, Min(0)] float burstIntensity = 1.15f;
        [SerializeField] float rewardHeight = 1.75f;

        public float RewardHeight => rewardHeight;
        public float RevealDelay => openingSeconds * .72f;

        float elapsed;
        bool opening;

        public void Open()
        {
            if (!enabled || opening) return;
            opening = true;
            elapsed = 0;
        }

        public void ShowEmpty()
        {
            body.sprite = frames[frames.Length - 1];
            flare.enabled = false;
            lamp.enabled = false;
            enabled = false;
        }

        void Update()
        {
            if (!opening)
            {
                float pulse = .7f + .3f * Mathf.Sin(Time.time * (2 * Mathf.PI / pulsePeriod));
                lamp.intensity = idleIntensity * pulse;
                flare.color = new Color(1, 1, 1, pulse * .72f);
                return;
            }

            elapsed += Time.deltaTime;
            float t = elapsed / openingSeconds;
            if (t >= 1)
            {
                ShowEmpty();
                return;
            }

            body.sprite = frames[(int)(t * frames.Length)];
            float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .46f, t));
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.49f, .92f, t));
            lamp.intensity = Mathf.Lerp(idleIntensity, burstIntensity, rise) * fade;
            flare.color = new Color(1, 1, 1, (.38f + rise * .44f) * fade);
            flare.transform.localPosition = new Vector3(0, Mathf.Lerp(-.03f, .38f, rise), 0);
            flare.transform.localScale = new Vector3(.28f + rise * .72f, .17f + rise * .68f, 1);
        }
    }
}
