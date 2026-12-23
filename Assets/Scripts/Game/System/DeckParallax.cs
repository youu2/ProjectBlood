using UnityEngine;

namespace ProjectBlood
{
    // Only the distant service deck moves. Quantize its offset to source pixels.
    [DefaultExecutionOrder(200)]
    public sealed class DeckParallax : MonoBehaviour
    {
        Vector3 origin;
        Transform view;
        float factor, ppu;

        public void Initialize(float amount)
        {
            origin = transform.position;
            factor = amount;
            ppu = GetComponent<SpriteRenderer>().sprite.pixelsPerUnit;
        }

        void LateUpdate()
        {
            if (!view)
            {
                var camera = Camera.main;
                if (!camera) return;
                view = camera.transform;
            }
            Vector3 delta = (view.position - origin) * (factor * ppu);
            transform.position = origin + new Vector3(Mathf.Round(delta.x), Mathf.Round(delta.y), 0) / ppu;
        }

        void OnDisable() => transform.position = origin;
    }
}
