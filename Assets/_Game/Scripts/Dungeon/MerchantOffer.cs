using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Combat;
using Ashbound.Relics;
using UnityEngine;

namespace Ashbound.Dungeon
{
    [Serializable]
    public sealed class MerchantPrices
    {
        [Min(1)] public int weapon = 22, relic = 27, rarityStep = 8;
        [Min(1)] public int lightHeal = 9, strongHeal = 17, fullHeal = 25;
        [Range(0, 1)] public float fourthOfferChance = 0.55f;
    }

    public sealed class MerchantOffer
    {
        public int Id { get; }
        public ChestReward Reward { get; }
        public int Price { get; }
        public bool Sold { get; internal set; }
        public string Title => Reward.Kind switch
        {
            LootKind.Weapon => Reward.Weapon.DisplayName,
            LootKind.Relic => Reward.Relic.title,
            _ => Reward.Units switch { 1 => "Field tonic", 2 => "Strong tonic", _ => "Full draught" }
        };
        public string Description => Reward.Kind switch
        {
            LootKind.Weapon => Reward.Weapon.description,
            LootKind.Relic => Reward.Relic.description,
            _ => Reward.Units == int.MaxValue ? "Restores all missing health." : $"Restores up to {Reward.Units} health."
        };
        public Sprite Icon => Reward.Weapon != null ? Reward.Weapon.icon : Reward.Relic != null ? Reward.Relic.icon : null;

        internal MerchantOffer(int id, ChestReward reward, int price)
        {
            Id = id;
            Reward = reward;
            Price = Mathf.Max(1, price);
        }

        public static MerchantOffer[] Generate(WorldDefinition world, int seed, int roomId, WeaponDefinition starter,
            WeaponDefinition secondary, RelicCatalog relics, HashSet<string> reserved)
        {
            var random = new System.Random(DungeonSeed.Mix(seed, roomId, 403));
            var prices = world.prices;
            var stock = new List<MerchantOffer>(4);
            Add(new ChestReward(LootKind.Healing, 1), prices.lightHeal);
            var weapons = world.merchandise.Where(weapon => weapon.lootAvailable && weapon != starter && weapon != secondary).ToArray();
            if (weapons.Length > 0)
            {
                var weapon = weapons[random.Next(weapons.Length)];
                Add(new ChestReward(LootKind.Weapon, weapon: weapon), prices.weapon + prices.rarityStep * (int)weapon.rarity);
            }
            var relic = relics.Choose(random, starter, reserved);
            if (relic != null)
            {
                reserved.Add(relic.id);
                Add(new ChestReward(LootKind.Relic, relic: relic), prices.relic + prices.rarityStep * (int)relic.rarity);
            }
            if (stock.Count < 3 || random.NextDouble() < prices.fourthOfferChance)
                Add(new ChestReward(LootKind.Healing, 2), prices.strongHeal);
            if (stock.Count < 3)
                Add(new ChestReward(LootKind.Healing, int.MaxValue), prices.fullHeal);
            return stock.ToArray();

            void Add(ChestReward item, int price) => stock.Add(new MerchantOffer(roomId * 8 + stock.Count, item, price));
        }
    }
}
