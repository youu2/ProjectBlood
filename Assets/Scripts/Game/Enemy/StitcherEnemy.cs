using System.Collections.Generic;
using UnityEngine;

namespace ProjectBlood
{
    // 两次采样之间玩家决定走线，锁定后敌我都只能靠走位避开收线。
    public sealed class StitcherEnemy : Enemy
    {
        public enum Phase { Hunting, Tracing, Locked, Snapped, Severed, Stunned }
        public Phase Stage { get; private set; }
        public Vector2 AnchorA { get; private set; }
        public Vector2 AnchorB { get; private set; }

        [Header("落针与反制")]
        [SerializeField, Min(.1f)] private float traceSeconds = .85f;
        [SerializeField, Min(.1f)] private float lockSeconds = .8f;
        [SerializeField, Min(.1f)] private float stunSeconds = 2f;
        [SerializeField, Min(.1f)] private float standingSpan = 2.8f;
        [SerializeField, Min(.05f)] private float hitRadius = .38f;
        [SerializeField, Min(0)] private float friendlyDamage = 60;
        [Header("壳体与丝线")]
        [SerializeField] private SpriteRenderer shell;
        [SerializeField] private Sprite walking, braced, cracked;
        [SerializeField] private StitcherThread thread;
        [SerializeField, Min(.05f)] private float recoilSeconds = .18f;
        [SerializeField] private AudioClip pin, tension, snap, sever;
        [SerializeField, Range(0, 1)] private float volume = .32f;

        private readonly List<Enemy> victims = new();
        private float elapsed, gait;
        private Vector2 previous;
        private bool rollingLastFrame;
        private int invincibleLayer;

        protected override void Start()
        {
            base.Start();
            invincibleLayer = LayerMask.NameToLayer("Invincible");
            currentState = State.Chase;
        }

        protected override void Update()
        {
            if (Global.IsGamePaused || IsDead) return;
            if (!player || Global.currentHP.Value <= 0)
            {
                thread.Hide();
                return;
            }
            base.Update();
        }

        public override void UpdateRotate(Vector3 direction)
        {
            if (Stage != Phase.Hunting || direction.sqrMagnitude < .001f) return;
            gait += Time.deltaTime * 17f;
            float stride = Mathf.Sin(gait);
            shell.transform.up = -direction;
            shell.transform.Rotate(0, 0, stride * 4f);
            shell.transform.localScale = new Vector3(1f + stride * .035f, 1f - stride * .035f, 1);
        }

        protected override bool HasLineOfSightToPlayer() => PerformLineOfSightCheck();

        private void Enter(Phase phase)
        {
            Stage = phase;
            elapsed = 0;
            shell.transform.localScale = Vector3.one;
            shell.sprite = phase switch
            {
                Phase.Hunting => walking,
                Phase.Stunned or Phase.Severed => cracked,
                _ => braced
            };
        }

        protected override void UpdateWander(float distance)
        {
            // 游走结束与丢失视线同帧时，不能先落针再切回追击。
            if (distance > attackRange || !HasLineOfSightToPlayer())
            {
                currentState = State.Chase;
                return;
            }
            if (currentWanderTime >= WanderDuration)
            {
                StartFire();
                return;
            }
            transform.position += wanderDirection * moveSpeed * Time.deltaTime;
            currentWanderTime += Time.deltaTime;
        }

        protected override void StartFire()
        {
            base.StartFire();
            Enter(Phase.Tracing);
            AnchorA = AnchorB = player.transform.position;
            ShowAttackWindup();
            thread.Trace(AnchorA, AnchorB);
            Sound(pin);
        }

        private void Sound(AudioClip clip) => AudioKitManager.Instance.PlayOneShot(clip, volume);

        private void Recover()
        {
            HideAttackWindup();
            thread.Hide();
            Enter(Phase.Hunting);
            currentState = State.Wander;
            StartWander();
        }

        private bool Blocked(Vector2 a, Vector2 b) =>
            Physics2D.Linecast(a, b, sightBlockingMask).collider != null;

        // 原地站立时在脚下横穿一针，两端遇墙即停。
        private Vector2 EndAtWall(Vector2 center, Vector2 offset)
        {
            var hit = Physics2D.Linecast(center, center + offset, sightBlockingMask);
            return hit.collider ? hit.point - offset.normalized * .03f : center + offset;
        }

        protected override void UpdateFire(float distance)
        {
            elapsed += Time.deltaTime;
            Vector2 here = player.transform.position;
            switch (Stage)
            {
                case Phase.Tracing:
                    if (distance > attackRange || !PerformLineOfSightCheck() || Blocked(AnchorA, here))
                    {
                        Recover();
                        return;
                    }
                    AnchorB = here;
                    thread.Trace(AnchorA, here);
                    if (elapsed < traceSeconds) return;
                    if ((AnchorB - AnchorA).sqrMagnitude < 1f)
                    {
                        var side = Vector2.Perpendicular((Vector2)directionToPlayer);
                        if (side.sqrMagnitude < .01f) side = Vector2.right;
                        AnchorA = EndAtWall(here, -side * (standingSpan * .5f));
                        AnchorB = EndAtWall(here, side * (standingSpan * .5f));
                    }
                    previous = here;
                    rollingLastFrame = false;
                    Enter(Phase.Locked);
                    Sound(tension);
                    thread.Lock(AnchorA, AnchorB, hitRadius, 0);
                    break;

                case Phase.Locked:
                    if (Blocked(AnchorA, AnchorB)) { Recover(); return; }
                    bool rolling = player.SelfPlayerState.CurrentState == PlayerState.State.Rolling;
                    if ((rolling || rollingLastFrame) && !HiddenBladeSettings.IsExecuting &&
                        Crosses(previous, here))
                    {
                        Cut();
                        return;
                    }
                    rollingLastFrame = rolling;
                    previous = here;
                    thread.Lock(AnchorA, AnchorB, hitRadius, Mathf.Clamp01(elapsed / lockSeconds));
                    if (elapsed >= lockSeconds) Tighten(here);
                    break;

                case Phase.Snapped:
                case Phase.Severed:
                    float progress = Mathf.Clamp01(elapsed / recoilSeconds);
                    thread.Recoil(AnchorA, AnchorB, progress, Stage == Phase.Severed);
                    if (progress < 1) return;
                    thread.Hide();
                    if (Stage == Phase.Severed) Enter(Phase.Stunned);
                    else Recover();
                    break;

                case Phase.Stunned:
                    if (elapsed >= stunSeconds) Recover();
                    break;
            }
        }

        private static float DistanceSquared(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(.00001f, ab.sqrMagnitude));
            return (point - a - t * ab).sqrMagnitude;
        }

        private bool Touches(Vector2 p) =>
            DistanceSquared(p, AnchorA, AnchorB) <= hitRadius * hitRadius;

        // 扫过整帧路径，低帧率下也能剪断，且不会触发无限延长线。
        private bool Crosses(Vector2 from, Vector2 to)
        {
            if (Touches(from) || Touches(to) ||
                DistanceSquared(AnchorA, from, to) <= hitRadius * hitRadius ||
                DistanceSquared(AnchorB, from, to) <= hitRadius * hitRadius) return true;
            var n = Vector2.Perpendicular(AnchorB - AnchorA);
            float d1 = Vector2.Dot(from - AnchorA, n);
            float d2 = Vector2.Dot(to - AnchorA, n);
            return d1 * d2 < 0 && Touches(Vector2.Lerp(from, to, d1 / (d1 - d2)));
        }

        private void Cut()
        {
            Enter(Phase.Severed);
            HideAttackWindup();
            Sound(sever);
            thread.Recoil(AnchorA, AnchorB, 0, true);
            // 反噬只把血量压进处决区，不抢走击杀，也不回复残血。
            float remaining = Mathf.Max(1f, maxHealth * HiddenBladeSettings.ExecutionThresholdPercent - .01f);
            if (currentHealth > remaining) TakeDamage(currentHealth - remaining, -directionToPlayer);
        }

        private void Tighten(Vector2 here)
        {
            Enter(Phase.Snapped);
            HideAttackWindup();
            Sound(snap);
            thread.Recoil(AnchorA, AnchorB, 0, false);
            if (player.gameObject.layer != invincibleLayer && !HiddenBladeSettings.IsExecuting && Touches(here))
                player.TakeDamage(HitDamage, "缝针");
            if (Room == null || friendlyDamage <= 0) return;
            // 先取快照再结算。引线击杀保留击杀血印与掉落，不触发武器吸血和增伤。
            victims.Clear();
            foreach (var member in Room.GetEnemies())
                if (member is Enemy other && other && other != this && !other.IsDead &&
                    Touches(other.transform.position)) victims.Add(other);
            foreach (var other in victims)
                if (other && !other.IsDead) other.TakeDamage(friendlyDamage, (AnchorB - AnchorA).normalized);
            victims.Clear();
        }

        protected override void Death(Vector2 hitDir)
        {
            thread.Hide();
            base.Death(hitDir);
        }
    }
}
