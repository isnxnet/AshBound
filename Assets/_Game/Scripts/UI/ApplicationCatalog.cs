using System;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Relics;
using Ashbound.Sanctuary;
using UnityEngine;

namespace Ashbound.UI
{
    public sealed class ApplicationCatalog : ScriptableObject
    {
        public WorldDefinition world;
        public RelicCatalog relics;
        public CharacterDefinition[] characters;
        public WeaponDefinition[] starters;

        public CharacterDefinition Character(string id) => Array.Find(characters, item => item.id == id);
        public WeaponDefinition Weapon(string id) => Array.Find(starters, item => item.id == id) ??
            Array.Find(world.merchandise, item => item.id == id);
        public RelicDefinition Relic(string id) => Array.Find(relics.entries, item => item.id == id);
    }
}
