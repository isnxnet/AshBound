using Ashbound.Combat;
using Ashbound.Player;
using Ashbound.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.Relics
{
    public sealed class RelicDebug : MonoBehaviour
    {
        public RelicCatalog catalog;
        public RelicInventory inventory;
        public SanctuaryHall hall;

        private bool open;
        private static readonly string[] Presets =
        {
            "Fire", "Projectile split", "Burning mage", "Spectral warrior",
            "Skybreaker", "Survival", "Frost", "All eight"
        };
        private static readonly string[][] PresetIds =
        {
            new[] { "ember-heart" }, new[] { "fractured-mirror" },
            new[] { "ember-heart", "fractured-mirror" }, new[] { "phantom-blade" },
            new[] { "gravity-stone", "thunderstep" }, new[] { "iron-soul", "blood-bloom" },
            new[] { "frozen-clock" }, System.Array.Empty<string>()
        };

        private void Update()
        {
            if (Debug.isDebugBuild && Keyboard.current?.f3Key.wasPressedThisFrame == true) open = !open;
        }

        private void OnGUI()
        {
            if (!Debug.isDebugBuild || !open || !inventory.Owner.Alive || (hall != null && (!hall.Ready || hall.Entering))) return;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var area = new Rect(Screen.width / scale - 365, 213, 345, 408);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 12, area.y + 8, area.width - 24, area.height - 16));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Relic testing");
            if (GUILayout.Button("Close  ·  F3", GUILayout.Width(90))) open = false;
            GUILayout.EndHorizontal();

            for (int i = 0; i < catalog.entries.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 2, catalog.entries.Length); j++)
                {
                    var item = catalog.entries[j];
                    bool owned = inventory.Contains(item);
                    bool selected = GUILayout.Toggle(owned, item.title, GUI.skin.button, GUILayout.Width(158));
                    if (selected && !owned) inventory.Acquire(item);
                    if (!selected && owned) inventory.Remove(item);
                }
                GUILayout.EndHorizontal();
            }

            inventory.ForceProcs = GUILayout.Toggle(inventory.ForceProcs, "Force combat proc rolls");
            if (hall != null && GUILayout.Button("Reset practice target and move to practice")) ResetPractice();
            if (GUILayout.Button("Clear all relics")) inventory.Clear();
            if (GUILayout.Button("Upgrade all bound relics"))
                foreach (var slot in inventory.Items) inventory.TryUpgrade(slot.Definition);

            for (int i = 0; i < Presets.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 2; j++)
                    if (GUILayout.Button(Presets[j], GUILayout.Width(158))) ApplyPreset(j);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
            GUI.matrix = previous;
        }

        public void ApplyPreset(int index)
        {
            if (!Debug.isDebugBuild || index < 0 || index >= Presets.Length) return;
            inventory.Clear();
            inventory.ForceProcs = index == 6;
            foreach (var item in catalog.entries)
                if (index == 7 || System.Array.IndexOf(PresetIds[index], item.id) >= 0)
                    inventory.Acquire(item);
            if (hall == null) return;
            if (index is 1 or 2) SelectWeapon(WeaponStyle.Projectile);
            if (index is 3 or 4) SelectWeapon(WeaponStyle.FastMelee);
        }

        private void SelectWeapon(WeaponStyle style)
        {
            if (hall.Panel != SanctuaryHall.StationPanel.None) return;
            hall.InspectWeapons();
            for (int i = 0; i < hall.weapons.Length && hall.weapons[hall.Option].style != style; i++) hall.Browse(1);
            hall.ConfirmOption();
        }

        private void ResetPractice()
        {
            if (hall.dummy.TryGetComponent<EnemyStatus>(out var status)) status.Clear();
            var target = hall.dummy.GetComponent<CombatHealth>();
            target.InitializeStartingHealth(target.maximum);
            inventory.LeaveRoom();
            var attacks = inventory.Owner.GetComponent<PlayerSword>();
            attacks.CancelForRoomTransition();
            attacks.effects.ClearRoomEffects();
            hall.Motor.ResetAt((Vector2)hall.dummy.transform.position - Vector2.right * 2.5f);
            open = false;
        }
    }
}
