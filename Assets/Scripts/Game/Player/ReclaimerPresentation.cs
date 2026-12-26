using System.Linq;
using UnityEngine;

namespace ProjectBlood
{
    // 所有部件、姿势与节奏均来自场景和 AnimationClip。运行时只切方向、层级和技能进度。
    public sealed class ReclaimerPresentation : MonoBehaviour
    {
        private Player player;
        private Transform whole, bladeAim;
        private SpriteRenderer visual, helmet, left, right, gun;
        private readonly Sprite[] helmets = new Sprite[4], shells = new Sprite[4];
        private Sprite boot, heel, flash, originalFlash, normalGun, enhancedGun, impactSprite;
        private bool stabbing;
        private Vector2 bladeDirection;
        private readonly SpriteRenderer[] impacts = new SpriteRenderer[4];
        private readonly float[] impactUntil = new float[4];
        private readonly Color[] impactColors = new Color[4];
        private int impactIndex;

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
            var rig = player.PlayerAnimator.transform;
            whole = rig.Find("WholeBody");
            bladeAim = rig.Find("BladeAim");
            visual = whole.Find("Body").GetComponent<SpriteRenderer>();
            helmet = whole.Find("Body/Helmet").GetComponent<SpriteRenderer>();
            left = whole.Find("LegLeft").GetComponent<SpriteRenderer>();
            right = whole.Find("LegRight").GetComponent<SpriteRenderer>();
            shells[0] = visual.sprite;
            helmets[0] = helmet.sprite;
            boot = frames["Rook_boot"];
            heel = frames["Rook_heel"];
            for (int d = 1; d < 4; d++)
            {
                shells[d] = frames[$"Rook_body_{d}"];
                helmets[d] = frames[$"Rook_helmet_{d}"];
            }
            normalGun = Resources.Load<Sprite>("Reclaimer/de_normal");
            enhancedGun = Resources.Load<Sprite>("Reclaimer/de_enhanced");
            impactSprite = Resources.Load<Sprite>("Reclaimer/impact");
            gun = player.DE ? player.DE.transform.Find("Sprite")?.GetComponent<SpriteRenderer>() : null;
        }

        public void SetBladePose(float progress, Vector2 direction)
        {
            stabbing = progress >= 0;
            player.PlayerAnimator.SetBool("Stabbing", stabbing);
            player.PlayerAnimator.SetFloat("BladeTime", Mathf.Clamp01(progress));
            if (direction.sqrMagnitude > .0001f) bladeDirection = direction.normalized;
        }

        public void SetMuzzle(bool sidearm)
        {
            if (flash && originalFlash) player.FireFlash.sprite = sidearm ? flash : originalFlash;
        }

        public Sprite SidearmSprite => player && player.DE && player.DE.IsBulletEnhanced ? enhancedGun : normalGun;

        private void LateUpdate()
        {
            var rolling = player.SelfPlayerState && player.SelfPlayerState.CurrentState == PlayerState.State.Rolling;
            Vector2 facing = stabbing ? bladeDirection : player.AimDirection;
            int d = rolling ? 1 : facing.y > .9f ? 3 : facing.y > .52f ? 2 : facing.y < -.72f ? 0 : 1;
            helmet.sprite = helmets[d];
            visual.sprite = shells[d];
            // 待机和移动由片段指定小脚，仅给翻滚、袖剑的原鞋切正背面。
            if (left.sprite == boot || left.sprite == heel) left.sprite = d >= 2 ? heel : boot;
            if (right.sprite == boot || right.sprite == heel) right.sprite = d >= 2 ? heel : boot;
            left.flipX = d == 1 || d == 2;

            // 回刺和开枪可以同时朝向相反方向，独立控制身体镜像与刀轴。
            bool reverse = stabbing && (facing.x < 0) != (player.transform.localScale.x < 0);
            var scale = whole.localScale;
            if (reverse != (scale.x < 0))
            {
                scale.x = -scale.x;
                whole.localScale = scale;
            }
            if (stabbing)
            {
                Vector2 local = bladeAim.parent.InverseTransformVector(bladeDirection);
                bladeAim.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg);
            }
            var layer = SortingLayer.NameToID(rolling || player.AimDirection.y > .52f ? "Weapon" : "Player");
            helmet.sortingLayerID = visual.sortingLayerID = left.sortingLayerID = right.sortingLayerID = layer;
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
            foreach (var effect in impacts) if (effect) effect.enabled = false;
        }

        private void OnDestroy()
        {
            foreach (var effect in impacts) if (effect) Destroy(effect.gameObject);
        }
    }
}
