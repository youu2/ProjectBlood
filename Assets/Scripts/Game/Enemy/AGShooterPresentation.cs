using UnityEngine;

namespace ProjectBlood
{
    /// <summary>AG-only presentation layer. It never changes movement, damage, aim or collision.</summary>
    public sealed class AGShooterPresentation : MonoBehaviour
    {
        private ShootingEnemy enemy;
        private SpriteRenderer actor;
        private Sprite idle, step, windup, fire, recover;
        private Sprite corpse, blood, salvage, coin, shield, capsule;
        private bool warning;
        private float shotUntil, hitUntil;
        private SpriteRenderer sparks;

        public void Hit()
        {
            if (!sparks)
            {
                var go = new GameObject("Pressure loss");
                go.transform.SetParent(transform, false);
                sparks = go.AddComponent<SpriteRenderer>();
                sparks.sprite = Resources.Load<Sprite>("MedicShooter/AG_Sparks");
                sparks.sortingLayerName = "OnPlayer";
            }
            sparks.enabled = true;
            hitUntil = Time.time + .13f;
        }
        private float nextStep;
        private bool alternateStep;

        private void Awake()
        {
            enemy = GetComponent<ShootingEnemy>();
            actor = GetComponentInChildren<SpriteRenderer>();
            // 旧场景可能把世界画布保存成整屏尺寸和屏幕坐标。仅修正失联的实例，
            // 正常的预制体锚点、字体、HDR 倍率和“危”提示保持不动。
            var canvas = GetComponentInChildren<Canvas>(true);
            if (canvas && canvas.renderMode == RenderMode.WorldSpace)
            {
                if (canvas.transform.localPosition.sqrMagnitude > 100)
                    canvas.transform.localPosition = Vector3.zero;
                var attack = canvas.transform.Find("AttackText");
                if (attack) attack.localPosition += Vector3.up * enemy.warningLift;
                canvas.sortingLayerName = "OnPlayer";
            }
            step = Resources.Load<Sprite>("MedicShooter/AG_Step");
            idle = Resources.Load<Sprite>("MedicShooter/AG_Idle");
            windup = Resources.Load<Sprite>("MedicShooter/AG_Windup");
            fire = Resources.Load<Sprite>("MedicShooter/AG_Fire");
            recover = Resources.Load<Sprite>("MedicShooter/AG_Recover");
            corpse = Resources.Load<Sprite>("MedicShooter/AG_Corpse");
            blood = Resources.Load<Sprite>("MedicShooter/AG_BloodMark");
            salvage = Resources.Load<Sprite>("MedicShooter/AG_TransfusionSalvage");
            coin = Resources.Load<Sprite>("MedicShooter/AG_Coin");
            shield = Resources.Load<Sprite>("MedicShooter/AG_Shield");
            capsule = Resources.Load<Sprite>("MedicShooter/AG_RecoveryCapsule");
            if (actor != null && idle != null) actor.sprite = idle;
        }

        public void SetWindup(bool active)
        {
            warning = active;
            if (!active) shotUntil = 0f;
            ApplyState();
        }

        public void PlayShot()
        {
            warning = false;
            shotUntil = Time.time + .11f;
            ApplyState();
        }

        private void Update()
        {
            if (sparks && sparks.enabled)
            {
                float left = Mathf.Clamp01((hitUntil - Time.time) / .13f);
                sparks.enabled = left > 0;
                sparks.transform.localScale = Vector3.one * (1.24f - .55f * left);
                sparks.color = new Color(1, 1, 1, left);
            }
            if (actor == null || enemy == null) return;
            if (warning || Time.time < shotUntil) { ApplyState(); return; }
            if (enemy.currentState == Enemy.State.Chase || enemy.currentState == Enemy.State.Wander)
            {
                if (Time.time >= nextStep)
                {
                    nextStep = Time.time + .16f;
                    alternateStep = !alternateStep;
                    actor.sprite = alternateStep && step != null ? step : idle;
                }
            }
            else if (enemy.currentState == Enemy.State.Idle && idle != null) actor.sprite = idle;
            else if (enemy.currentState == Enemy.State.Fire && recover != null) actor.sprite = recover;
        }

        private void ApplyState()
        {
            if (actor == null) return;
            if (warning && windup != null) actor.sprite = windup;
            else if (Time.time < shotUntil && fire != null) actor.sprite = fire;
            else if (recover != null) actor.sprite = recover;
        }

        public void PrepareDeathSprite(SpriteRenderer deathBody)
        {
            if (deathBody != null && corpse != null) deathBody.sprite = corpse;
        }

        public void SpawnDeathPresentation(Vector2 position)
        {
            SpawnStamp("AG Blood Mark", blood, position + new Vector2(0f, -.12f), -4);
        }

        public void ApplyDropAppearance(DropItem drop)
        {
            if (drop == null) return;
            Sprite replacement = drop is Exp ? salvage : drop is Coin ? coin : drop is Shield ? shield : drop is PureBlood ? capsule : null;
            if (replacement == null) return;
            var sr = drop.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sprite = replacement;
        }

        private void SpawnStamp(string objectName, Sprite sprite, Vector2 position, int order)
        {
            if (sprite == null) return;
            var stamp = new GameObject(objectName);
            stamp.transform.position = position;
            var sr = stamp.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = order;
            FxManager.AddEffect(stamp);
        }
    }
}
