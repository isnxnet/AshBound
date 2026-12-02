using System;
using System.Collections.Generic;
using Ashbound.Combat;
using UnityEngine;

namespace Ashbound.Relics
{
    public sealed class RelicCatalog : ScriptableObject
    {
        public RelicDefinition[] entries = Array.Empty<RelicDefinition>();
        public AudioClip acquire, acquireRare;

        public RelicDefinition Choose(System.Random random, WeaponDefinition starter, HashSet<string> reserved)
        {
            float total = 0f;
            foreach (var item in entries) total += Weight(item, starter, reserved);
            if (total <= 0f) return null;

            double roll = random.NextDouble() * total;
            foreach (var item in entries)
            {
                roll -= Weight(item, starter, reserved);
                if (roll < 0) return item;
            }
            return null;
        }

        private static float Weight(RelicDefinition item, WeaponDefinition starter, HashSet<string> reserved)
        {
            if (item == null || item.effect == null || reserved.Contains(item.id)) return 0f;
            float compatibility = starter != null && starter.style != WeaponStyle.Projectile ? item.meleeStarterWeight : 1f;
            return item.lootWeight * compatibility / (1 + (int)item.rarity);
        }
    }
}
