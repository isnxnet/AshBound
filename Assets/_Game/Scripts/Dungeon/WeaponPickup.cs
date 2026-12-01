using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed class WeaponPickup : MonoBehaviour
    {
        public SpriteRenderer view;
        private Vector3 initial;

        private void Awake() => initial = view.transform.localPosition;

        public void Show(WeaponDefinition weapon)
        {
            view.sprite = weapon.worldSprite != null ? weapon.worldSprite : weapon.icon;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            view.transform.localPosition = initial + Vector3.up * (Mathf.Sin(Time.time * 4f) * 0.09f);
        }
    }
}
