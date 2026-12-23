using UnityEngine;

namespace ProjectBlood
{
    // Presentation only: the existing animator, collision, arm and projectile origin remain authoritative.
    public sealed class ReclaimerPresentation : MonoBehaviour
    {
        private Player player;
        private SpriteRenderer body, visual, gun;
        private SpriteRenderer[] oldBody;
        private Sprite flash, originalFlash;
        private Sprite idle, stepA, stepB, normalGun, enhancedGun, impactSprite;
        private readonly Sprite[] roll = new Sprite[4];
        private readonly SpriteRenderer[] impacts = new SpriteRenderer[4];
        private readonly float[] impactUntil = new float[4];
        private readonly Color[] impactColors = new Color[4];
        private int impactIndex;
        private float rollStarted;
        private bool wasRolling;

        public static void Attach(Player owner)
        {
            if (!owner || owner.GetComponent<ReclaimerPresentation>()) return;
            var presentation = owner.gameObject.AddComponent<ReclaimerPresentation>();
            presentation.Initialize(owner);
        }

        private void Initialize(Player owner)
        {
            player = owner;
            flash = Resources.Load<Sprite>("Reclaimer/pressure_flash");
            if (player.FireFlash) originalFlash = player.FireFlash.sprite;
            idle = Resources.Load<Sprite>("Reclaimer/player_idle");
            stepA = Resources.Load<Sprite>("Reclaimer/player_step_a");
            stepB = Resources.Load<Sprite>("Reclaimer/player_step_b");
            for (int i = 0; i < roll.Length; i++) roll[i] = Resources.Load<Sprite>($"Reclaimer/player_roll_{i}");
            normalGun = Resources.Load<Sprite>("Reclaimer/de_normal");
            enhancedGun = Resources.Load<Sprite>("Reclaimer/de_enhanced");
            impactSprite = Resources.Load<Sprite>("Reclaimer/impact");
            if (!player.PlayerAnimator || !idle || !stepA || !stepB) return;
            var whole = player.PlayerAnimator.transform.Find("WholeBody");
            if (!whole) return;
            oldBody = whole.GetComponentsInChildren<SpriteRenderer>(true);
            var bodyTransform = whole.Find("Body");
            body = bodyTransform ? bodyTransform.GetComponent<SpriteRenderer>() : null;
            if (!body) return;
            var obj = new GameObject("Reclaimer visual");
            obj.transform.SetParent(player.PlayerAnimator.transform, false);
            visual = obj.AddComponent<SpriteRenderer>();
            visual.sharedMaterial = body.sharedMaterial;
            visual.sortingLayerID = body.sortingLayerID;
            visual.sortingOrder = body.sortingOrder;
            visual.sprite = idle;
            var gunTransform = player.DE ? player.DE.transform.Find("Sprite") : null;
            gun = gunTransform ? gunTransform.GetComponent<SpriteRenderer>() : null;
        }

        public void SetMuzzle(bool sidearm)
        {
            if (flash && originalFlash) player.FireFlash.sprite = sidearm ? flash : originalFlash;
        }

        public Sprite SidearmSprite => player && player.DE && player.DE.IsBulletEnhanced ? enhancedGun : normalGun;

        private void LateUpdate()
        {
            if (!visual || !player) return;
            foreach (var renderer in oldBody)
                if (renderer && !renderer.forceRenderingOff) renderer.forceRenderingOff = true;
            visual.enabled = body.enabled && body.gameObject.activeInHierarchy;
            visual.color = body.color;
            bool rolling = player.SelfPlayerState && player.SelfPlayerState.CurrentState == PlayerState.State.Rolling;
            if (rolling && !wasRolling) rollStarted = Time.time;
            wasRolling = rolling;
            if (rolling && roll[0] && roll[1] && roll[2] && roll[3])
            {
                visual.transform.localPosition = new Vector3(0, player.reclaimerRollCentre, 0);
                // 末帧保持到翻滚状态结束，避免长翻滚再次跳回收身帧。
                int frame = Mathf.Clamp(Mathf.FloorToInt((Time.time - rollStarted) * player.reclaimerRollRate), 0, roll.Length - 1);
                visual.sprite = roll[frame];
            }
            else
            {
                visual.transform.localPosition = new Vector3(0, player.reclaimerFootOffset, 0);
                bool moving = player.SelfRigidbody2D && player.SelfRigidbody2D.velocity.sqrMagnitude > .01f;
                visual.sprite = !moving ? idle : (Mathf.FloorToInt(Time.time * player.reclaimerStepRate) % 2 == 0 ? stepA : stepB);
            }
            if (gun && SidearmSprite && gun.sprite != SidearmSprite) gun.sprite = SidearmSprite;
            for (int i = 0; i < impacts.Length; i++)
            {
                if (!impacts[i] || !impacts[i].enabled) continue;
                float t = Mathf.Clamp01((impactUntil[i] - Time.time) / Mathf.Max(.01f, player.reclaimerImpactDuration));
                if (t <= 0) { impacts[i].enabled = false; continue; }
                var color = impactColors[i];
                color.a = t;
                impacts[i].color = color;
                impacts[i].transform.localScale = Vector3.one * (1.15f - .35f * t);
            }
        }

        public void Impact(Vector2 position, bool enhanced)
        {
            if (!impactSprite || !visual) return;
            int index = impactIndex++ % impacts.Length;
            if (!impacts[index])
            {
                var effect = new GameObject("DE impact");
                var renderer = effect.AddComponent<SpriteRenderer>();
                renderer.sprite = impactSprite;
                renderer.sharedMaterial = visual.sharedMaterial;
                renderer.sortingLayerID = visual.sortingLayerID;
                renderer.sortingOrder = visual.sortingOrder + 2;
                impacts[index] = renderer;
            }
            impacts[index].transform.position = position;
            impactColors[index] = enhanced ? new Color(1f, .65f, .68f, 1f) : Color.white;
            impacts[index].color = impactColors[index];
            impacts[index].enabled = true;
            impactUntil[index] = Time.time + Mathf.Max(.01f, player.reclaimerImpactDuration);
        }

        private void OnDisable()
        {
            if (oldBody != null) foreach (var renderer in oldBody) if (renderer) renderer.forceRenderingOff = false;
            if (visual) visual.enabled = false;
            foreach (var effect in impacts) if (effect) effect.enabled = false;
        }

        private void OnDestroy()
        {
            foreach (var effect in impacts) if (effect) Destroy(effect.gameObject);
        }
    }
}
