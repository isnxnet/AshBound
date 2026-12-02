using System;
using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Relics;

namespace Ashbound.Dungeon
{
    public static class RunRewards
    {
        public static RoomRuntimeState[] Prepare(DungeonGraph graph, WeaponDefinition starter, RelicCatalog catalog)
        {
            var states = new RoomRuntimeState[graph.Rooms.Count];
            var reserved = new HashSet<string>(StringComparer.Ordinal);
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
    }
}
