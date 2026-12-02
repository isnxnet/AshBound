using System;
using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Relics
{
    [CreateAssetMenu(menuName = "Ashbound/Relic")]
    public sealed class RelicDefinition : ScriptableObject
    {
        public string id, title, shortDescription, category;
        [TextArea] public string description;
        [TextArea] public string flavor;
        public Sprite icon, pickupSprite, effectSprite;
        public WeaponRarity rarity;
        [Min(0)] public int lootWeight = 10;
        [Range(0.1f, 1f)] public float meleeStarterWeight = 1f;
        public AudioClip activation;
        [SerializeReference] public RelicEffect effect;

        public Color Accent => rarity switch
        {
            WeaponRarity.Common => new Color(0.79f, 0.76f, 0.70f),
            WeaponRarity.Uncommon => new Color(0.55f, 0.85f, 0.71f),
            _ => new Color(0.74f, 0.69f, 1f)
        };
    }

    [Serializable]
    public abstract class RelicEffect
    {
        internal virtual void Equip(RelicInventory inventory, RelicSlot slot, bool acquired) { }
        internal virtual Strike Prepare(RelicInventory inventory, Strike strike) => strike;
        internal virtual void Hit(RelicInventory inventory, RelicSlot slot, DamageReceipt receipt) { }
        internal virtual void Dash(RelicInventory inventory, RelicSlot slot) { }
    }

    public sealed class RelicSlot
    {
        public RelicDefinition Definition { get; }
        public float LastActivation { get; internal set; } = -10f;
        internal float NextProc;

        internal RelicSlot(RelicDefinition definition) => Definition = definition;
    }
}
