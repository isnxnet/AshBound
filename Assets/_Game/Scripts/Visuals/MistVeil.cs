using UnityEngine;

namespace Ashbound.Visuals
{
    public sealed class MistVeil : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer art;
        [SerializeField] private Color tint;
        [SerializeField] private Vector3 anchor;
        [SerializeField] private float phase;

        public static void Place(Transform parent, PrisonEnvironmentStyle style, Vector2 point,
            Vector2 size, Color color, int seed)
        {
            var root = new GameObject("Recess haze");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = point;
            root.transform.localScale = new Vector3(size.x / style.mistVeil.bounds.size.x, size.y / style.mistVeil.bounds.size.y, 1f);
            var veil = root.AddComponent<MistVeil>();
            veil.art = root.AddComponent<SpriteRenderer>();
            veil.art.sprite = style.mistVeil;
            veil.art.sharedMaterial = style.mistMaterial;
            veil.art.sortingOrder = -17;
            veil.art.color = veil.tint = color;
            veil.anchor = point;
            veil.phase = (seed & 4095) * .092f;
        }

        private void LateUpdate()
        {
            if (art == null) return;
            if (UI.GameSession.Enabled && VisualQualitySettings.CurrentTier == VisualQualityTier.Standard)
            {
                art.enabled = false;
                return;
            }
            art.enabled = true;
            float clock = Time.time * .047f + phase;
            float drift = Mathf.PerlinNoise(clock, 1.7f) - .5f;
            float breathe = Mathf.PerlinNoise(.42f, clock * .75f + 5f) - .5f;
            float motion = UI.GameSession.Settings.parallax;
            transform.localPosition = anchor + new Vector3(drift * 1.15f, breathe * .38f, 0) * motion;
            Color color = tint;
            color.a *= 1f + breathe * .28f;
            art.color = color;
        }
    }
}
