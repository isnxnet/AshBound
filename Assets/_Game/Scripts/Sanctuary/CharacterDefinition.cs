using Ashbound.Combat;
using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Sanctuary
{
    [CreateAssetMenu(menuName = "Ashbound/Playable Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public string id = "exile";
        public string displayName;
        [TextArea] public string description;
        public Sprite portrait;
        [Min(1)] public int startingHealth = 5;
        public MovementSettings movement;
        public WeaponDefinition startingWeapon;
    }
}
