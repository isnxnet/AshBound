using System;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public enum SpawnRole { Floor, Perch, Air }

    [Serializable]
    public struct EnemySpawn
    {
        public EnemyDefinition enemy;
        public Vector2 position;
        public SpawnRole role;
    }

    [CreateAssetMenu(menuName = "Ashbound/Encounter")]
    public sealed class EncounterDefinition : ScriptableObject
    {
        public string title;
        [Min(2)] public int firstFight = 2;
        public EnemySpawn[] spawns = Array.Empty<EnemySpawn>();

        public int Cost
        {
            get
            {
                int cost = 0;
                foreach (var spawn in spawns)
                    if (spawn.enemy != null) cost += spawn.enemy.difficulty;
                return cost;
            }
        }
    }
}
