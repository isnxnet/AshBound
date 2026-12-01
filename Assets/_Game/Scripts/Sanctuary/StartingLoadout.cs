using Ashbound.Combat;
using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Sanctuary
{
    public readonly struct StartingLoadout
    {
        public CharacterDefinition Character { get; }
        public WeaponDefinition Weapon { get; }
        public bool Valid => Character != null && Character.movement != null && Weapon != null;
        public static StartingLoadout Selected { get; private set; }
        private static bool arrivingFromHall;

        public StartingLoadout(CharacterDefinition character, WeaponDefinition weapon)
        {
            Character = character;
            Weapon = weapon;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Selected = default;
            arrivingFromHall = false;
        }

        internal void Select() => Selected = this;
        internal static void BeginDungeonEntry() => arrivingFromHall = true;

        public static bool ConsumeDungeonEntry()
        {
            bool entering = arrivingFromHall;
            arrivingFromHall = false;
            return entering;
        }

        public void Apply(CombatHealth player)
        {
            player.InitializeStartingHealth(Character.startingHealth);
            player.GetComponent<PlayerMotor>().UseSettings(Character.movement);
            if (player.TryGetComponent<PlayerEquipment>(out var equipment)) equipment.Initialize(Weapon);
            else player.GetComponent<PlayerSword>().weapon = Weapon;
        }
    }
}
