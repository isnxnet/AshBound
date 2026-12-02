using System.Collections;
using Ashbound.Combat;
using Ashbound.Player;
using Ashbound.Relics;
using Ashbound.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashbound.Dungeon
{
    public sealed class DungeonRun : MonoBehaviour
    {
        public RoomTemplate[] templates;
        public DungeonRoomView roomPrefab;
        public PrisonGuard guardPrefab;
        public AudioClip doorClose, doorOpen, cacheOpen;
        public CombatHealth player;
        public RelicCatalog relicCatalog;
        public CombatFeedback effects;
        public CourseCamera cameraRig;
        [Min(0)] public float fadeSeconds = 0.12f;
        [Min(0.5f)] public float interactRadius = 1.32f;

        private static int? nextSeed;
        private static int? lastSeed;
        private static bool launched;
        private PlayerMotor motor;
        private PlayerSword sword;
        private PlayerControls controls;
        private Rigidbody2D body;
        private RoomRuntimeState[] states;
        private DungeonRoomView view;
        private bool reloading;
        private float noticeUntil;

        public DungeonGraph Graph { get; private set; }
        public DungeonNode Current => view.Node;
        public DungeonRoomView View => view;
        public RoomRuntimeState State => StateFor(Current);
        public bool Transitioning { get; private set; }
        public bool Completed { get; private set; }
        public int Marks { get; private set; }
        public int EncountersCleared { get; private set; }
        public float Fade { get; private set; }
        public float Elapsed { get; private set; }
        public string Notice { get; private set; }
        public WeaponDefinition EquippedWeapon => sword.weapon;
        public PlayerEquipment Equipment { get; private set; }
        public RelicInventory Relics { get; private set; }
        public RelicDefinition AcquiredRelic { get; private set; }
        public float AcquiredRelicUntil { get; private set; }
        public WeaponDefinition NearbyWeapon => view != null && !Transitioning && !Ended &&
            Vector2.Distance(motor.Position, view.PickupPosition) <= interactRadius ? State.DroppedWeapon : null;
        public RelicDefinition NearbyRelic => view != null && !Transitioning && !Ended &&
            Vector2.Distance(motor.Position, view.RelicPosition) <= interactRadius ? State.AvailableRelic : null;
        public bool Ended => Completed || !player.Alive;
        public RoomRuntimeState StateFor(DungeonNode node) => states[node.Id];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLaunchState()
        {
            nextSeed = lastSeed = null;
            launched = false;
        }

        private void Start()
        {
            motor = player.GetComponent<PlayerMotor>();
            sword = player.GetComponent<PlayerSword>();
            controls = player.GetComponent<PlayerControls>();
            body = player.GetComponent<Rigidbody2D>();
            Equipment = player.GetComponent<PlayerEquipment>();
            Relics = player.GetComponent<RelicInventory>();
            var loadout = StartingLoadout.Selected;
            if (loadout.Valid) loadout.Apply(player);
            else Equipment.Initialize(sword.weapon);
            int? commandSeed = launched ? null : ReadCommandSeed();
            int seed = nextSeed ?? commandSeed ?? NewSeed();
            nextSeed = null;
            lastSeed = seed;
            launched = true;
            Graph = DungeonGenerator.Generate(seed, templates);
            DungeonValidation.Validate(Graph);
            states = RunRewards.Prepare(Graph, Equipment.Current, relicCatalog);
            Relics.BeginRun(seed);
            Load(Graph.Start, null);
            if (StartingLoadout.ConsumeDungeonEntry())
                StartCoroutine(RevealEntry());
        }

        private static int NewSeed()
        {
            int seed;
            do { seed = System.Guid.NewGuid().GetHashCode(); } while (seed == lastSeed);
            return seed;
        }

        private static int? ReadCommandSeed()
        {
            string[] arguments = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
                if (arguments[i] == "--seed" && int.TryParse(arguments[i + 1], out int seed))
                    return seed;
            return null;
        }

        private void Update()
        {
            if (!Ended && !Transitioning) Elapsed += Time.deltaTime;
            if (Notice != null && Time.unscaledTime >= noticeUntil) Notice = null;
            if (Keyboard.current?.rKey.wasPressedThisFrame == true || Gamepad.current?.selectButton.wasPressedThisFrame == true)
                Restart();
            if (InteractionInput.Pressed)
                Interact();
        }

        public bool Discovered(DungeonNode room)
        {
            if (StateFor(room).Visited) return true;
            foreach (var next in room.Neighbors.Values)
                if (StateFor(next).Visited) return true;
            return false;
        }

        public string InteractionPrompt()
        {
            if (Transitioning || Ended || view == null) return null;
            if (RewardInReach())
                return Current.Kind == RoomKind.Final ? "E  ·  Open the descent" : "E  ·  Open supplies";
            if (NearbyRelic != null)
                return Relics.Contains(NearbyRelic) ? "Already bound" : "E  ·  Bind relic";
            var item = NearbyWeapon;
            if (item != null)
                return Equipment.Carries(item) ? $"Already carrying {item.DisplayName}" :
                    Equipment.Full ? $"E  ·  Replace {Equipment.Current.DisplayName}" : "E  ·  Take weapon";
            var door = NearbyDoor();
            if (door == null) return null;
            if (door.Locked && Notice == EncounterNotice) return null;
            if (door.Locked) return "Gate barred while enemies remain";
            string destination = StateFor(door.Destination).Visited
                ? door.Destination.Template.title
                : door.Destination.Kind is RoomKind.Treasure or RoomKind.Rest or RoomKind.Final
                    ? door.Destination.Template.title : "Undiscovered chamber";
            return $"E  ·  {door.Socket.side} to {destination}";
        }

        public bool Interact()
        {
            if (Ended || Transitioning || view == null || reloading || Time.timeScale <= 0f) return false;
            if (RewardInReach())
            {
                if (Current.Kind == RoomKind.Final)
                {
                    Completed = true;
                    Relics.EndRun();
                    FreezePlayer();
                }
                else
                {
                    State.RewardCollected = true;
                    int previous = player.Current;
                    int healingUnits = Current.Template.healing + (State.Bonus.Kind == LootKind.Healing ? State.Bonus.Units : 0);
                    int markUnits = Current.Template.marks + (State.Bonus.Kind == LootKind.Marks ? State.Bonus.Units : 0);
                    player.Heal(healingUnits);
                    Marks += markUnits;
                    if (State.Bonus.Kind == LootKind.Weapon) State.DroppedWeapon = State.Bonus.Weapon;
                    view.ApplyState(State);
                    view.AnimateChest();
                    int healed = player.Current - previous;
                    var relic = State.AvailableRelic;
                    Color rewardColor = relic != null ? relic.Accent :
                        State.DroppedWeapon != null ? new Color(0.53f, 0.9f, 1f) :
                        healed > 0 ? new Color(0.5f, 0.91f, 0.7f) : new Color(1f, 0.76f, 0.43f);
                    effects.RewardBurst(Current.Template.reward + Vector2.up * 0.85f, rewardColor);
                    string marks = markUnits > 0 ? $"+{markUnits} prison marks" : "";
                    string healing = healed > 0 ? $"+{healed} health" : "Health full";
                    Announce(relic != null ? $"Relic discovered   ·   {relic.title}" :
                        State.DroppedWeapon != null ? $"Found {State.DroppedWeapon.DisplayName}" :
                        marks.Length > 0 && healed > 0 ? $"{marks}   ·   {healing}" :
                        marks.Length > 0 ? marks : healed > 0 ? healing : "Supplies opened   ·   Health full");
                    effects.Play(cacheOpen, 1f, 0.56f);
                }
                return true;
            }

            var nearbyRelic = NearbyRelic;
            if (nearbyRelic != null)
            {
                if (!Relics.Acquire(nearbyRelic)) return false;
                State.RelicClaimed = true;
                view.ApplyState(State);
                Notice = null;
                AcquiredRelic = nearbyRelic;
                AcquiredRelicUntil = Time.unscaledTime + 2.7f;
                effects.RewardBurst(view.RelicPosition + Vector2.up * 0.8f, nearbyRelic.Accent);
                bool rare = nearbyRelic.rarity >= WeaponRarity.Rare;
                effects.Play(rare ? relicCatalog.acquireRare : relicCatalog.acquire, 1f, 0.72f);
                return true;
            }

            var item = NearbyWeapon;
            if (item != null)
            {
                if (!Equipment.TryCollect(item, out var dropped)) return false;
                State.DroppedWeapon = dropped;
                view.ApplyState(State);
                Announce(dropped != null ? $"Equipped {item.DisplayName}" : $"Added {item.DisplayName} to slot 2");
                effects.RewardBurst(view.PickupPosition + Vector2.up * 0.82f, new Color(0.61f, 0.90f, 1f));
                effects.Play(effects.lootPickup, 1f, 0.56f);
                return true;
            }

            var door = NearbyDoor();
            if (door == null || !door.Available || !door.Destination.Template.Supports(DoorSides.Opposite(door.Socket.side)))
                return false;
            StartCoroutine(Travel(door.Destination, DoorSides.Opposite(door.Socket.side)));
            return true;
        }

        private bool RewardInReach()
        {
            var template = Current.Template;
            bool ready = Current.Kind == RoomKind.Final || (template.HasChest &&
                !State.RewardCollected && (Current.Kind != RoomKind.Combat || State.Cleared));
            return ready && Vector2.Distance(motor.Position, template.reward) <= interactRadius;
        }

        private DungeonRoomView.Door NearbyDoor()
        {
            DungeonRoomView.Door nearest = null;
            float best = interactRadius;
            foreach (var door in view.Doors)
            {
                if (door.Destination == null) continue;
                float distance = Vector2.Distance(motor.Position, door.Socket.position);
                if (distance > best) continue;
                best = distance;
                nearest = door;
            }
            return nearest;
        }

        private IEnumerator Travel(DungeonNode destination, DoorSide arrival)
        {
            Transitioning = true;
            FreezePlayer();
            // Freeze the outgoing world without touching global time or the guard's timing.
            view.GuardRoot.gameObject.SetActive(false);
            yield return Curtain(1f);
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
            Load(destination, arrival);
            yield return Curtain(0f);
            RestorePlayer();
            view.GuardRoot.gameObject.SetActive(true);
            Transitioning = false;
        }

        private IEnumerator RevealEntry()
        {
            Transitioning = true;
            Fade = 1f;
            FreezePlayer();
            yield return Curtain(0f);
            RestorePlayer();
            Transitioning = false;
        }

        private void RestorePlayer()
        {
            body.simulated = true;
            motor.enabled = controls.enabled = sword.enabled = true;
        }

        private IEnumerator Curtain(float target)
        {
            while (!Mathf.Approximately(Fade, target) && fadeSeconds > 0f)
            {
                Fade = Mathf.MoveTowards(Fade, target, Time.unscaledDeltaTime / fadeSeconds);
                yield return null;
            }
            Fade = target;
        }

        private void FreezePlayer()
        {
            controls.enabled = false;
            sword.CancelForRoomTransition();
            Relics.LeaveRoom();
            effects.ClearRoomEffects();
            sword.enabled = motor.enabled = false;
            body.simulated = false;
        }

        private void Load(DungeonNode node, DoorSide? arrival)
        {
            Notice = null;
            view = Instantiate(roomPrefab);
            view.name = node.Template.title;
            view.Build(node, cameraRig);
            State.Visited = true;
            Vector2 spawn = arrival.HasValue ? node.Template.Entrance(arrival.Value).arrival : node.Template.startingPosition;
            motor.ResetAt(spawn);
            player.GetComponent<MovementVisual>().ResetVisual();
            cameraRig.SetRoomBounds(new Rect(-node.Template.size.x * 0.5f, -2, node.Template.size.x, node.Template.size.y + 2));
            cameraRig.Snap();
            if (node.Kind == RoomKind.Combat && !State.EncounterStarted)
            {
                RoomEncounter.Prepare(view, State, guardPrefab, player, effects, Graph.Seed, () =>
                {
                    EncountersCleared++;
                    view.ApplyState(State);
                    effects.Play(doorOpen, 1f, 0.55f);
                    Announce("Room cleared   ·   Gates open");
                });
                effects.Play(doorClose, 0.82f, 0.65f);
                Announce(EncounterNotice);
            }
            view.ApplyState(State);
        }

        private const string EncounterNotice = "Gates barred   ·   Defeat the enemies";

        private void Announce(string message)
        {
            Notice = message;
            noticeUntil = Time.unscaledTime + 2.0f;
        }

        public void Restart(int? seed = null)
        {
            if (reloading || Transitioning) return;
            reloading = true;
            Relics.EndRun();
            nextSeed = seed;
            SceneManager.LoadSceneAsync(gameObject.scene.name);
        }

        public bool ReturnToHall()
        {
            if (!Ended || reloading || Transitioning ||
                !Application.CanStreamedLevelBeLoaded(SanctuaryHall.SceneName)) return false;
            reloading = true;
            FreezePlayer();
            StartCoroutine(LeaveForHall());
            return true;
        }

        private IEnumerator LeaveForHall()
        {
            yield return Curtain(1f);
            yield return SceneManager.LoadSceneAsync(SanctuaryHall.SceneName);
        }
    }
}
