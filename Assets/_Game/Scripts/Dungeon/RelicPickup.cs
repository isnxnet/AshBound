using Ashbound.Relics;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed class RelicPickup : MonoBehaviour
    {
        public SpriteRenderer item, halo;
        private RelicDefinition shown;

        public void Show(RelicDefinition relic)
        {
            if (shown != relic)
            {
                shown = relic;
                item.sprite = relic.pickupSprite != null ? relic.pickupSprite : relic.icon;
            }
            gameObject.SetActive(true);
        }

        private void Update()
        {
            float bob = Mathf.Sin(Time.time * 3.8f);
            item.transform.localPosition = Vector3.up * (0.79f + bob * 0.08f);
            Color tint = shown.Accent;
            tint.a = 0.25f + bob * 0.08f;
            halo.color = tint;
        }
    }
}
