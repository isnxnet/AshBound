using System;
using Ashbound.Enemies;
using UnityEngine;

namespace Ashbound.Dungeon
{
    [CreateAssetMenu(menuName = "Ashbound/Dungeon Level")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string title;
        [Min(1)] public int combatCount = 4;
        [Min(0)] public int optionalFights;
        [Range(0, 4)] public int specialCount = 2;
        [Range(0, 1)] public float extraSpecialChance;
        [Min(1)] public int minBudget = 4, maxBudget = 6;
        [Min(1)] public int minEnemies = 2, maxEnemies = 3;
        [Range(0, 1)] public float loopChance;
        [Min(0)] public int majorEnemies;
        public EnemyKind[] roster = Array.Empty<EnemyKind>();
        public Color atmosphere = Color.white;
        public bool boss;
        public RoomKind Destination => boss ? RoomKind.Final : RoomKind.Exit;

        public int Budget(int depth) => Mathf.Min(maxBudget, minBudget + Mathf.Max(0, depth - 1));
    }
}
