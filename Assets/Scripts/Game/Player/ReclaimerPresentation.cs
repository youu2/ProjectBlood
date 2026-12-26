using System.Linq;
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
        private Sprite normalGun, enhancedGun, impactSprite;
        private readonly Sprite[,] locomotion = new Sprite[4, 3];
        private readonly Sprite[] roll = new Sprite[10], stab = new Sprite[8], edge = new Sprite[5];
        private readonly Sprite[] north = new Sprite[8], south = new Sprite[8];
        private static readonly int[] EdgeFrames = { 0, 0, 0, 1, 2, 3, 4, 2 };
        private SpriteRenderer blade;
        private Transform whole, leftLeg, rightLeg;
        private SpriteRenderer leftFoot, rightFoot;
        private Sprite boot, heel;
        private float shotAt = -1;
        private int bladeFrame = -1;
        private Vector2 bladeDirection;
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
            var frames = Resources.LoadAll<Sprite>("Reclaimer/Rook").ToDictionary(sprite => sprite.name);
            for (int d = 0; d < 4; d++)
            {
                for (int i = 0; i < 3; i++)
                    locomotion[d, i] = frames[i < 2 ? $"Rook_idle_{d}_{i}" : $"Rook_walk_{d}"];
            }
            void LoadStrip(Sprite[] strip, string prefix)
            {
                for (int i = 0; i < strip.Length; i++) strip[i] = frames[prefix + i];
            }
            LoadStrip(roll, "Rook_roll_");
            LoadStrip(stab, "Rook_blade_");
            LoadStrip(edge, "Rook_edge_");
            LoadStrip(north, "Rook_north_");
            LoadStrip(south, "Rook_south_");
            normalGun = Resources.Load<Sprite>("Reclaimer/de_normal");
            enhancedGun = Resources.Load<Sprite>("Reclaimer/de_enhanced");
            impactSprite = Resources.Load<Sprite>("Reclaimer/impact");
            if (!player.PlayerAnimator || !player.Arm) return;
            whole = player.PlayerAnimator.transform.Find("WholeBody");
            if (!whole) return;
            oldBody = whole.GetComponentsInChildren<SpriteRenderer>(true);
            var bodyTransform = whole.Find("Body");
            body = bodyTransform ? bodyTransform.GetComponent<SpriteRenderer>() : null;
            if (!body) return;
            visual = Layer("Rook visual", player.PlayerAnimator.transform, body, 0);
            visual.sprite = locomotion[1, 0];
            leftLeg = whole.Find("LegLeft");
            rightLeg = whole.Find("LegRight");
            boot = frames["Rook_boot"];
            heel = frames["Rook_heel"];
            leftFoot = Layer("Rook left boot", player.PlayerAnimator.transform, body, 1);
            rightFoot = Layer("Rook right boot", player.PlayerAnimator.transform, body, 1);
            var gunTransform = player.DE ? player.DE.transform.Find("Sprite") : null;
            gun = gunTransform ? gunTransform.GetComponent<SpriteRenderer>() : null;
            blade = Layer("Rook blade", player.PlayerAnimator.transform, body, 3);
            blade.sortingLayerName = "Weapon";
            blade.enabled = false;
        }

        private static SpriteRenderer Layer(string label, Transform parent, SpriteRenderer source, int order)
        {
            var layer = new GameObject(label).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            layer.sharedMaterial = source.sharedMaterial;
            layer.sortingLayerID = source.sortingLayerID;
            layer.sortingOrder = source.sortingOrder + order;
            return layer;
        }

        private void OnEnable() => WeaponBase.OnWeaponFired += Recoil;

        private void Recoil(WeaponBase weapon)
        {
            if (player && player.currentWeapon == weapon) shotAt = Time.time;
        }

        // 时间来自技能自身，暂停、慢动作和中断不另起计时器。
        public void SetBladePose(int frame, Vector2 direction)
        {
            bladeFrame = frame;
            if (direction.sqrMagnitude > .0001f) bladeDirection = direction;
        }

        public void SetMuzzle(bool sidearm)
        {
            if (flash && originalFlash) player.FireFlash.sprite = sidearm ? flash : originalFlash;
        }

        public Sprite SidearmSprite => player && player.DE && player.DE.IsBulletEnhanced ? enhancedGun : normalGun;

        // 与旧骨骼共享 PlayerMove 的反向摆角。鞋尖和鞋跟始终是同一块刚性像素图。
        private void SwingFoot(SpriteRenderer shoe, Transform leg, int side, int facing)
        {
            shoe.sprite = facing >= 2 ? heel : boot;
            shoe.flipX = side > 0 || facing == 1 || facing == 2;
            shoe.color = visual.color;
            shoe.sortingLayerID = visual.sortingLayerID;
            shoe.sortingOrder = visual.sortingOrder;
            shoe.transform.localRotation = leg.localRotation;
            float swing = (leg.localRotation * Vector3.down).x;
            shoe.transform.localPosition = new Vector3((side * 8 + swing * 3) / boot.pixelsPerUnit,
                player.reclaimerFootOffset + 9 / boot.pixelsPerUnit, 0);
        }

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
            Vector2 aim = player.AimDirection;
            bool stabbing = bladeFrame >= 0;
            player.ApplyWeaponHeight();
            bool behind = rolling || aim.y > .52f;
            visual.sortingLayerID = behind ? blade.sortingLayerID : body.sortingLayerID;
            visual.sortingOrder = behind ? blade.sortingOrder - 1 : body.sortingOrder;
            visual.flipX = stabbing && (bladeDirection.x < 0) != (player.transform.localScale.x < 0);
            visual.transform.localPosition = Vector3.up * (rolling ? player.reclaimerRollCentre : player.reclaimerFootOffset);
            blade.color = visual.color;
            blade.enabled = visual.enabled && stabbing && bladeFrame >= 2;
            bool moving = !stabbing && !rolling && player.SelfRigidbody2D && player.SelfRigidbody2D.velocity.sqrMagnitude > .01f;
            leftFoot.enabled = rightFoot.enabled = moving && visual.enabled;
            if (stabbing)
            {
                var strip = bladeDirection.y > .72f ? north : bladeDirection.y < -.72f ? south : stab;
                visual.sprite = strip[bladeFrame];
                blade.sprite = edge[EdgeFrames[bladeFrame]];
                blade.transform.localPosition = Vector3.up * .09f;
                Vector2 local = player.transform.InverseTransformVector(bladeDirection);
                blade.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg);
            }
            else if (rolling)
            {
                // 旧 Inspector 默认 12，按原 0.5 秒滚完一圈。
                float progress = (Time.time - rollStarted) * (player.reclaimerRollRate / 12f) / .5f;
                int frame = Mathf.FloorToInt(progress * roll.Length);
                visual.sprite = roll[Mathf.Clamp(frame, 0, roll.Length - 1)];
            }
            else
            {
                int facing = aim.y > .9f ? 3 : behind ? 2 : aim.y < -.72f ? 0 : 1;
                if (moving)
                {
                    visual.sprite = locomotion[facing, 2];
                    float lift = Mathf.Clamp(whole.localPosition.y - .023f, 0, .105f);
                    visual.transform.localPosition += Vector3.up * (lift * player.rookBounce);
                    SwingFoot(leftFoot, leftLeg, -1, facing);
                    SwingFoot(rightFoot, rightLeg, 1, facing);
                }
                else
                {
                    int frame = Time.time - shotAt < .095f ? 0 : Mathf.FloorToInt(Time.time * 2f) % 2;
                    visual.sprite = locomotion[facing, frame];
                }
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
            WeaponBase.OnWeaponFired -= Recoil;
            if (blade) blade.enabled = false;
            if (leftFoot) leftFoot.enabled = false;
            if (rightFoot) rightFoot.enabled = false;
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
