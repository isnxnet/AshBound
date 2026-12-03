using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Visuals
{
    /// <summary>
    /// Ground-projected pixel-art contact shadow under dynamic actors (The Exile, enemies, boss).
    /// </summary>
    public sealed class ContactShadow : MonoBehaviour
    {
        [SerializeField] private float baseWidth = 1.05f;
        [SerializeField] private float baseAlpha = 0.52f;
        [SerializeField] private float maxRayDistance = 4.2f;
        [SerializeField] private int sortingOrder = -1;

        private SpriteRenderer shadowRenderer;
        private int terrainMask;
        private CombatHealth health;
        private float cachedGroundY;

        public void Configure(Sprite shadowSprite, Material material, float width = 1.05f, float alpha = 0.52f, int order = -1)
        {
            baseWidth = width;
            baseAlpha = alpha;
            sortingOrder = order;
            EnsureRenderer(shadowSprite, material);
        }

        private void Awake()
        {
            terrainMask = LayerMask.GetMask("AshboundTerrain");
            health = GetComponent<CombatHealth>();
            EnsureRenderer(null, null);
        }

        private void EnsureRenderer(Sprite shadowSprite, Material material)
        {
            if (shadowRenderer == null)
            {
                Transform existing = transform.Find("ContactShadow");
                GameObject go = existing != null ? existing.gameObject : new GameObject("ContactShadow");
                if (existing == null)
                {
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = Vector3.zero;
                }
                shadowRenderer = go.GetComponent<SpriteRenderer>();
                if (shadowRenderer == null)
                    shadowRenderer = go.AddComponent<SpriteRenderer>();
            }

            if (shadowSprite != null) shadowRenderer.sprite = shadowSprite;
            if (material != null)
            {
                shadowRenderer.sharedMaterial = material;
            }
            else if (shadowRenderer.sharedMaterial == null)
            {
                var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (unlit != null) shadowRenderer.sharedMaterial = new Material(unlit);
            }
            shadowRenderer.sortingOrder = sortingOrder;
        }

        private void LateUpdate()
        {
            if (shadowRenderer == null || shadowRenderer.sprite == null)
                return;

            if (!VisualQualitySettings.ActivePreset.enableContactShadows || (health != null && !health.Alive))
            {
                shadowRenderer.enabled = false;
                return;
            }

            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.35f;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, maxRayDistance, terrainMask);
            if (hit.collider == null)
            {
                shadowRenderer.enabled = false;
                return;
            }

            shadowRenderer.enabled = true;
            float dist = Mathf.Max(0f, transform.position.y - hit.point.y);
            float t = Mathf.Clamp01(dist / (maxRayDistance - 0.35f));
            float scale = Mathf.Lerp(baseWidth, baseWidth * 0.45f, t);

            shadowRenderer.transform.position = new Vector3(transform.position.x, hit.point.y + 0.025f, 0f);
            shadowRenderer.transform.rotation = Quaternion.identity;
            shadowRenderer.transform.localScale = new Vector3(scale, Mathf.Lerp(1f, 0.72f, t), 1f);
            Color c = shadowRenderer.color;
            c.a = baseAlpha * (1f - t * 0.85f);
            shadowRenderer.color = c;
        }
    }
}
