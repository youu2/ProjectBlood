using UnityEngine;

namespace ProjectBlood
{
    // 两翼先封住斜线，合拢后补射最初的中线。整个攻击只采样一次方向。
    public sealed class StitcherEnemy : Enemy
    {
        [Header("缝针 · 双翼与中线")]
        [SerializeField] private EnemyBullet needle;
        [SerializeField] private Transform fork, upper, lower;
        [SerializeField] private SpriteRenderer flash;
        [SerializeField] private AudioClip openSound, closeSound;
        [SerializeField, Min(.1f)] private float windup = .72f;
        [SerializeField, Min(.1f)] private float closeDelay = .58f;
        [SerializeField, Range(10, 38)] private float innerAngle = 18;
        [SerializeField, Range(40, 70)] private float outerAngle = 41;
        [SerializeField, Min(0)] private float extension = .21f;
        [SerializeField, Min(.01f)] private float flashTime = .09f;

        private Vector3 locked, upperRest, lowerRest;
        private float elapsed, flashLeft;
        private bool closing;

        protected override void Awake()
        {
            base.Awake();
            upperRest = upper.localPosition;
            lowerRest = lower.localPosition;
        }

        protected override void Update()
        {
            if (Global.IsGamePaused || IsDead) return;
            if (flashLeft > 0 && (flashLeft -= Time.deltaTime) <= 0) flash.enabled = false;
            if (currentState != State.Fire && (sightCheckTimer -= Time.deltaTime) <= 0)
            {
                cachedLineOfSight = PerformLineOfSightCheck();
                sightCheckTimer = sightCheckInterval;
            }
            base.Update();
        }

        protected override bool HasLineOfSightToPlayer() => cachedLineOfSight;

        public override void UpdateRotate(Vector3 direction)
        {
            if (currentState == State.Fire) return;
            spriteRenderer.flipX = direction.x < 0;
            if (direction.sqrMagnitude > .001f) fork.right = direction;
        }

        protected override void UpdateWander(float distance)
        {
            if (distance > attackRange || !cachedLineOfSight)
            {
                currentState = State.Chase;
                return;
            }
            if (currentWanderTime >= WanderDuration) StartFire();
            else base.UpdateWander(distance);
        }

        protected override void StartFire()
        {
            base.StartFire();
            locked = fork.right;
            elapsed = 0;
            closing = false;
            ShowAttackWindup();
        }

        private void Spread(float amount)
        {
            Vector3 offset = Vector3.up * (extension * amount);
            upper.localPosition = upperRest + offset;
            lower.localPosition = lowerRest - offset;
        }

        protected override void UpdateFire(float distance)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / (closing ? closeDelay : windup));
            Spread(closing ? 1 - progress : progress);
            if (progress < 1) return;

            if (distance > attackRange || !PerformLineOfSightCheck())
            {
                HideAttackWindup();
                Spread(0);
                cachedLineOfSight = false;
                sightCheckTimer = 0;
                currentState = State.Chase;
                return;
            }

            flash.enabled = true;
            flashLeft = flashTime;
            AudioKitManager.Instance.PlayOneShot(closing ? closeSound : openSound, .13f);
            if (!closing)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    FireScatterBullets(needle, Quaternion.Euler(0, 0, side * innerAngle) * locked, 1, 0);
                    FireScatterBullets(needle, Quaternion.Euler(0, 0, side * outerAngle) * locked, 1, 0);
                }
                elapsed = 0;
                closing = true;
                return;
            }

            FireScatterBullets(needle, locked, 1, 0);
            HideAttackWindup();
            currentState = State.Wander;
            StartWander();
            sightCheckTimer = 0;
        }
    }
}
