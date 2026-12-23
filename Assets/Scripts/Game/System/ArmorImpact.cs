using UnityEngine;

namespace ProjectBlood
{
    // Both layers can be visible on a single hit that penetrates the last point of armor.
    public sealed class ArmorImpact : MonoBehaviour
    {
        SpriteRenderer plates, wound;
        Sprite absorb, broken;
        float elapsed;

        public static void AddFootprint(Transform owner)
        {
            var shadow = Make(owner, "Footprint", "Default", -80);
            shadow.transform.localPosition = new Vector3(0, -.35f);
        }

        static SpriteRenderer Make(Transform owner, string key, string layer, int order)
        {
            var go = new GameObject(key);
            go.transform.SetParent(owner, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            sr.sprite = Resources.Load<Sprite>("Clinic01/" + key);
            return sr;
        }

        void Awake()
        {
            plates = Make(transform, "Absorb", "OnPlayer", 1);
            absorb = plates.sprite;
            broken = Resources.Load<Sprite>("Clinic01/Break");
            wound = Make(transform, "Wound", "OnPlayer", 2);
            plates.enabled = wound.enabled = enabled = false;
        }

        public static void Show(Player player, float armor, float loss)
        {
            if (!player.TryGetComponent<ArmorImpact>(out var fx))
                fx = player.gameObject.AddComponent<ArmorImpact>();
            fx.elapsed = 0;
            fx.plates.sprite = loss >= armor ? fx.broken : fx.absorb;
            fx.plates.enabled = armor > 0;
            fx.wound.enabled = loss > armor;
            fx.enabled = true;
            fx.Draw();
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= .24f)
            {
                plates.enabled = wound.enabled = enabled = false;
                return;
            }
            Draw();
        }

        void Draw()
        {
            float t = Mathf.Clamp01(elapsed / .24f);
            plates.transform.localScale = Vector3.one * (plates.sprite == broken ? .78f + .7f * t : 1.08f - .22f * t);
            wound.transform.localScale = Vector3.one * (.9f + .15f * t);
            plates.color = wound.color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 1.6f));
        }
    }
}
