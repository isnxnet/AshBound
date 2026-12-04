using System;
using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Relics;

namespace Ashbound.Dungeon
{
    public static class RunRewards
    {
        public static RoomRuntimeState[] Prepare(DungeonGraph graph, WeaponDefinition starter, RelicCatalog catalog,
            WorldDefinition world = null, IEnumerable<string> owned = null, WeaponDefinition secondary = null,
            DungeonNode emptyRoom = null)
        {
            if (world != null) return PrepareWorld(graph, starter, catalog, world, owned, secondary, emptyRoom);
            var states = new RoomRuntimeState[graph.Rooms.Count];
            var reserved = owned == null ? new HashSet<string>(StringComparer.Ordinal) : new HashSet<string>(owned, StringComparer.Ordinal);
            foreach (var room in graph.Rooms)
            {
                states[room.Id] = new RoomRuntimeState();
                if (room.Template.bonusLoot?.guaranteesRelic == true)
                    states[room.Id].GeneratedRelic = Reserve(Candidate(room.Id));
            }

            WeaponDefinition previousDrop = null;
            int spineRelics = 0;
            int finalId = graph.Rooms.Count;
            DungeonNode fallback = null, weaponFallback = null;
            foreach (var room in graph.Rooms)
            {
                if (room.Kind == RoomKind.Final) finalId = room.Id;
                var table = room.Template.bonusLoot;
                if (table == null) continue;
                var state = states[room.Id];
                var bonus = table.Roll(graph.Seed, room.Id, starter, Candidate(room.Id));
                if (bonus.Weapon != null && bonus.Weapon == previousDrop)
                {
                    var alternative = table.RollAlternativeWeapon(graph.Seed, room.Id, starter, previousDrop);
                    if (alternative.Weapon != null) bonus = alternative;
                }
                if (bonus.Weapon != null) previousDrop = bonus.Weapon;
                if (bonus.Relic != null && state.GeneratedRelic == null)
                {
                    state.GeneratedRelic = Reserve(bonus.Relic);
                    if (room.Kind == RoomKind.Combat && room.Id < finalId) spineRelics++;
                }
                else if (room.Kind == RoomKind.Combat && room.Id < finalId && room.Id >= 2)
                {
                    if (bonus.Weapon == null) fallback ??= room;
                    else weaponFallback ??= room;
                }
                state.Bonus = bonus;
            }

            // The optional vault stays special, while unlucky straight-line runs still see a relic.
            fallback ??= weaponFallback;
            if (spineRelics == 0 && fallback != null)
            {
                var item = Reserve(Candidate(fallback.Id));
                if (item != null)
                {
                    states[fallback.Id].GeneratedRelic = item;
                    if (states[fallback.Id].Bonus.Weapon == null)
                        states[fallback.Id].Bonus = new ChestReward(LootKind.Relic, relic: item);
                }
            }
            return states;

            RelicDefinition Candidate(int id) => catalog?.Choose(
                new Random(unchecked(graph.Seed * 7919 ^ (id + 1) * 6967 ^ 0x43D3)), starter, reserved);

            RelicDefinition Reserve(RelicDefinition item)
            {
                if (item != null) reserved.Add(item.id);
                return item;
            }
        }
        private static RoomRuntimeState[] PrepareWorld(DungeonGraph graph, WeaponDefinition starter, RelicCatalog catalog,
            WorldDefinition world, IEnumerable<string> owned, WeaponDefinition secondary, DungeonNode emptyRoom)
        {
            var states = new RoomRuntimeState[graph.Rooms.Count];
            var reserved = new HashSet<string>(owned ?? Array.Empty<string>(), StringComparer.Ordinal);
            foreach (var room in graph.Rooms) states[room.Id] = new RoomRuntimeState();
            foreach (var room in graph.Rooms)
                if (room.Kind == RoomKind.Treasure)
                    Save(room, world.treasureLoot.RollSingle(graph.Seed, room.Id, 0, null, null, Candidate(room.Id)));

            WeaponDefinition previous = null;
            foreach (var room in graph.Rooms)
            {
                if (room.Kind != RoomKind.Combat) continue;
                var reward = world.combatLoot.RollSingle(graph.Seed, room.Id, room.Template.marks, starter, previous, Candidate(room.Id));
                Save(room, reward);
                if (reward.Weapon != null) previous = reward.Weapon;
                if (room != emptyRoom) states[room.Id].PlannedSpawns = EncounterPlanner.Plan(room, graph.Seed, world.enemies);
            }

            foreach (var room in graph.Rooms)
                if (room.Kind == RoomKind.Merchant)
                    states[room.Id].Stock = MerchantOffer.Generate(world, graph.Seed, room.Id, starter, secondary, catalog, reserved);
            return states;

            RelicDefinition Candidate(int id) => catalog?.Choose(new Random(DungeonSeed.Mix(graph.Seed, id, 0x43D3)), starter, reserved);

            void Save(DungeonNode room, ChestReward reward)
            {
                var state = states[room.Id];
                state.Bonus = reward;
                state.GeneratedRelic = reward.Relic;
                if (reward.Relic != null) reserved.Add(reward.Relic.id);
            }
        }
    }
}
