using System;
using System.Collections;
using Ashbound.Combat;
using Ashbound.Player;
using Ashbound.Relics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashbound.Sanctuary
{
    [DefaultExecutionOrder(-20)]
    public sealed class SanctuaryHall : MonoBehaviour
    {
        public const string SceneName = "SanctuaryHall";
        public const string DungeonScene = "DungeonRun";
        public enum StationPanel { None, Character, Weapon }

        public CombatHealth player;
        public CourseCamera cameraRig;
        public CombatFeedback effects;
        public Transform spawn;
        public Transform stations;
        public TrainingDummy dummy;
        public CharacterDefinition[] characters;
        public WeaponDefinition[] weapons;
        [Min(0)] public float fadeSeconds = 0.18f;
        public Rect roomBounds = new(-13, -2, 26, 13.5f);

        public StartingLoadout Loadout { get; private set; }
        public StationPanel Panel { get; private set; }
        public int Option { get; private set; }
        public float Fade { get; private set; }
        public bool Entering { get; private set; }
        public string Notice { get; private set; }
        public bool Ready { get; private set; }
        public PlayerMotor Motor { get; private set; }
        private PlayerControls controls;
        private PlayerSword sword;
        private Rigidbody2D body;
        private MovementVisual visual;
        private ProximityInteractable[] interactables;
        private bool resumeControl;

        private void Start()
        {
            Motor = player.GetComponent<PlayerMotor>();
            controls = player.GetComponent<PlayerControls>();
            sword = player.GetComponent<PlayerSword>();
            body = player.GetComponent<Rigidbody2D>();
            visual = player.GetComponent<MovementVisual>();
            interactables = stations.GetComponentsInChildren<ProximityInteractable>();

            var previous = StartingLoadout.Selected;
            if (UI.GameSession.Enabled)
                previous = new StartingLoadout(UI.GameSession.Catalog.Character(UI.GameSession.Profile.character),
                    UI.GameSession.Catalog.Weapon(UI.GameSession.Profile.weapon));
            var character = Array.IndexOf(characters, previous.Character) >= 0 ? previous.Character : characters[0];
            var weapon = Array.IndexOf(weapons, previous.Weapon) >= 0 ? previous.Weapon : PreferredWeapon(character);
            SetLoadout(new StartingLoadout(character, weapon));
            Motor.ResetAt(spawn.position);
            Visuals.AshboundAtmosphere.EnsurePlayerVisibilityLight(player.transform);
            cameraRig.SetRoomBounds(roomBounds);
            cameraRig.Snap();
            SuspendPlayer();
            Fade = 1f;
            StartCoroutine(Arrive());
        }

        private void Update()
        {
            if (UI.GamePause.BlockGameplay || !Ready || Entering || resumeControl) return;
            if (Panel == StationPanel.None)
            {
                if (InteractionInput.Pressed) TryInteract();
                return;
            }

            var keys = Keyboard.current;
            var gamepad = Gamepad.current;
            if (UI.GameBindings.Pressed(UI.GameAction.Pause) || gamepad?.buttonEast.wasPressedThisFrame == true)
                ClosePanel();
            else if (keys?.enterKey.wasPressedThisFrame == true || gamepad?.buttonSouth.wasPressedThisFrame == true)
                ConfirmOption();
            else if (keys?.leftArrowKey.wasPressedThisFrame == true || gamepad?.dpad.left.wasPressedThisFrame == true)
                Browse(-1);
            else if (keys?.rightArrowKey.wasPressedThisFrame == true || gamepad?.dpad.right.wasPressedThisFrame == true)
                Browse(1);
        }

        private void LateUpdate()
        {
            // Keep the confirm/cancel input from reaching gameplay in the frame that closed the panel.
            if (!resumeControl || Entering) return;
            resumeControl = false;
            visual.ResetVisual();
            body.simulated = true;
            Motor.enabled = true;
            sword.enabled = true;
            controls.enabled = true;
        }

        public ProximityInteractable Nearby()
        {
            if (!Ready || Panel != StationPanel.None || Entering) return null;
            Vector2 position = Motor.Position;
            ProximityInteractable nearest = null;
            float closest = float.PositiveInfinity;
            foreach (var station in interactables)
            {
                if (!station.CanReach(position)) continue;
                float distance = (position - (Vector2)station.transform.position).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                nearest = station;
            }
            return nearest;
        }

        public bool TryInteract()
        {
            if (resumeControl) return false;
            var station = Nearby();
            if (station == null) return false;
            station.Interact();
            return true;
        }

        public void InspectCharacters() => OpenPanel(StationPanel.Character, Array.IndexOf(characters, Loadout.Character));
        public void InspectWeapons() => OpenPanel(StationPanel.Weapon, Array.IndexOf(weapons, Loadout.Weapon));

        private void OpenPanel(StationPanel kind, int selected)
        {
            if (!Ready || Entering || Panel != StationPanel.None) return;
            Notice = null;
            Panel = kind;
            Option = Mathf.Max(0, selected);
            effects.Play(effects.weaponEquip, 0.8f, 0.25f);
            SuspendPlayer();
        }

        public void Browse(int direction)
        {
            int count = Panel == StationPanel.Character ? characters.Length :
                Panel == StationPanel.Weapon ? weapons.Length : 0;
            if (count <= 1) return;
            Option = (Option + direction + count) % count;
            effects.Play(effects.weaponEquip, 1.15f, 0.22f);
        }

        public void ConfirmOption()
        {
            if (Panel == StationPanel.Character)
                SetLoadout(new StartingLoadout(characters[Option], Loadout.Weapon));
            else if (Panel == StationPanel.Weapon)
                SetLoadout(new StartingLoadout(Loadout.Character, weapons[Option]));
            effects.Play(effects.weaponEquip, 1f, 0.47f);
            ClosePanel();
        }

        public void ClosePanel()
        {
            if (Panel == StationPanel.None) return;
            Panel = StationPanel.None;
            resumeControl = true;
        }

        private WeaponDefinition PreferredWeapon(CharacterDefinition character) =>
            Array.IndexOf(weapons, character.startingWeapon) >= 0 ? character.startingWeapon : weapons[0];

        private void SetLoadout(StartingLoadout loadout)
        {
            if (!loadout.Valid) throw new InvalidOperationException("Sanctuary Hall needs a valid character and sword.");
            Loadout = loadout;
            loadout.Select();
            UI.GameSession.SaveLoadout(loadout.Character.id, loadout.Weapon.id);
            loadout.Apply(player);
            if (player.TryGetComponent<RelicInventory>(out var relics)) player.ChangeMaxHealth(relics.MaxHealthBonus);
        }

        private void SuspendPlayer()
        {
            controls.enabled = false;
            sword.CancelForRoomTransition();
            effects.ClearRoomEffects();
            sword.enabled = false;
            Motor.enabled = false;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            visual.ResetVisual();
        }

        public void EnterDungeon()
        {
            if (!Ready || Entering || resumeControl || Panel != StationPanel.None || !Loadout.Valid) return;
            if (!Application.CanStreamedLevelBeLoaded(DungeonScene))
            {
                Notice = "Dungeon scene is unavailable.";
                return;
            }
            Entering = true;
            SuspendPlayer();
            effects.Play(effects.pogo, 0.83f, 0.55f);
            StartCoroutine(Depart());
        }

        private IEnumerator Depart()
        {
            yield return FadeTo(1f);
            StartingLoadout.BeginDungeonEntry();
            yield return SceneManager.LoadSceneAsync(DungeonScene);
        }

        private IEnumerator Arrive()
        {
            yield return FadeTo(0f);
            resumeControl = true;
            Ready = true;
        }

        private IEnumerator FadeTo(float target)
        {
            while (Fade != target && fadeSeconds > 0f)
            {
                Fade = Mathf.MoveTowards(Fade, target, Time.unscaledDeltaTime / fadeSeconds);
                yield return null;
            }
            Fade = target;
        }
    }
}
