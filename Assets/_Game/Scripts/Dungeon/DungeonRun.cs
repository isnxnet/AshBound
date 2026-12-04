using System.Collections;
using System.Linq;
using Ashbound.Enemies;
using Ashbound.Combat;
using Ashbound.Player;
using Ashbound.Relics;
using Ashbound.Sanctuary;
using Ashbound.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun : MonoBehaviour
    {
        public RoomTemplate[] templates;
        public WorldDefinition initialWorld;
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
        private static int nextDebugLevel;
        private static int? lastSeed;
        private static bool launched, seenWarden, nextPractice;
        private PlayerMotor motor;
        private PlayerSword sword;
        private PlayerControls controls;
        private Rigidbody2D body;
        private DungeonLevelState floor;
        private DungeonRoomView view;
        private bool reloading;
        private float noticeUntil;
        private Coroutine presentingEncounter;

        public DungeonGraph Graph => floor?.Graph;
        public WorldDefinition World { get; private set; }
        public int LevelIndex { get; private set; }
        public int RunSeed { get; private set; }
        public string LevelCode => World != null ? World.Code(LevelIndex) : "1-1";
        public float LevelTitleUntil { get; private set; }
        public int LevelsCompleted { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public bool BossDefeated { get; private set; }
        public DungeonNode Current => view.Node;
        public DungeonRoomView View => view;
        public RoomRuntimeState State => StateFor(Current);
        public bool Transitioning { get; private set; }
        public bool Completed { get; private set; }
        public WardenBoss Warden { get; private set; }
        public int RelicsAtVictory { get; private set; }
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
        public RoomRuntimeState StateFor(DungeonNode node) => floor.For(node);
        public DungeonGraph Preview(int runSeed, int level = 0) => initialWorld != null ? initialWorld.Generate(runSeed, level) : DungeonGenerator.Generate(runSeed, templates);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLaunchState()
        {
            nextSeed = lastSeed = null;
            nextDebugLevel = 0;
            launched = seenWarden = nextPractice = false;
        }

        private void Start()
        {
            motor = player.GetComponent<PlayerMotor>();
            sword = player.GetComponent<PlayerSword>();
            controls = player.GetComponent<PlayerControls>();
            body = player.GetComponent<Rigidbody2D>();
            Equipment = player.GetComponent<PlayerEquipment>();
            Relics = player.GetComponent<RelicInventory>();
            player.Died += OnPlayerDied;
            Visuals.AshboundAtmosphere.EnsurePlayerVisibilityLight(player.transform);
            var suspended = GameSession.ConsumeContinue();
            if (suspended != null)
            {
                lastSeed = suspended.seed;
                launched = true;
                RestoreCheckpoint(suspended);
                ShowLevelTitle();
                return;
            }
            checkpointId = System.Guid.NewGuid().ToString("N");
            practice = nextPractice;
            nextPractice = false;
            var loadout = StartingLoadout.Selected;
            if (loadout.Valid) loadout.Apply(player);
            else Equipment.Initialize(sword.weapon);
            int? commandSeed = launched ? null : ReadCommandSeed();
            int seed = nextSeed ?? commandSeed ?? NewSeed();
            nextSeed = null;
            lastSeed = seed;
            launched = true;
            RunSeed = seed;
            Relics.BeginRun(seed);
            int startLevel = Debug.isDebugBuild && initialWorld != null ? Mathf.Clamp(nextDebugLevel, 0, initialWorld.levels.Length - 1) : 0;
            nextDebugLevel = 0;
            SetFloor(initialWorld, startLevel, Preview(seed, startLevel));
            Load(Graph.Start, null);
            ShowLevelTitle();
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
            if (GamePause.BlockGameplay) return;
            ProcessCheckpoint();
            if (!Ended && !Transitioning) Elapsed += Time.deltaTime;
            if (!Ended && Warden != null && Warden.RewardReady && !State.BossRewardReady)
            {
                State.BossRewardReady = true;
                view.ApplyState(State);
                Announce("The Warden has fallen   ·   Claim the cache");
            }
            if (Notice != null && Time.unscaledTime >= noticeUntil) Notice = null;
            if ((!GameSession.Enabled || Ended) && (Keyboard.current?.rKey.wasPressedThisFrame == true ||
                Gamepad.current?.selectButton.wasPressedThisFrame == true)) Restart();
            if (InteractionInput.Pressed && !StationOpen)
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
            if (Transitioning || Ended || view == null || StationOpen) return null;
            if (ExitInReach()) return $"E  ·  Descend to {World.Code(LevelIndex + 1)}   ·   One way";
            if (StationInReach() && NearbyWeapon == null) return StationPrompt();
            if (SealInReach()) return "E  ·  Open the descent";
            if (RewardInReach()) return Current.Kind switch
            {
                RoomKind.Final => "E  ·  Open the Warden’s cache",
                RoomKind.Treasure => "E  ·  Open the lockbox",
                _ => "E  ·  Open supplies"
            };
            if (NearbyRelic != null)
                return Relics.Contains(NearbyRelic) ? "Already bound" : "E  ·  Bind relic";
            var item = NearbyWeapon;
            if (item != null)
                return Equipment.Carries(item) ? $"Already carrying {item.DisplayName}" :
                    Equipment.Full ? $"E  ·  Replace {Equipment.Current.DisplayName}" : "E  ·  Take weapon";
            var door = NearbyDoor();
            if (door == null) return null;
            if (door.Locked && Warden != null) return "The chamber gate is barred";
            if (door.Locked && Notice == EncounterNotice) return null;
            if (door.Locked) return "Gate barred while enemies remain";
            string destination = StateFor(door.Destination).Visited
                ? door.Destination.Template.title
                : door.Destination.Kind.Special() || door.Destination.Kind is RoomKind.Final or RoomKind.Exit
                    ? door.Destination.Template.title : "Undiscovered chamber";
            return door.Destination.Template.warden != null ? "E  ·  Enter the Warden’s Chamber" :
                $"E  ·  {door.Socket.side} to {destination}";
        }

        public bool Interact()
        {
            if (Ended || Transitioning || view == null || reloading || StationOpen || Time.timeScale <= 0f) return false;
            if (ExitInReach()) return Descend(World, LevelIndex + 1);
            if (StationInReach() && NearbyWeapon == null) return UseStation();
            if (SealInReach())
            {
                if (World?.nextWorld != null) return Descend(World.nextWorld, 0);
                LevelsCompleted++;
                Completed = true;
                RelicsAtVictory = Relics.Items.Count;
                FinalizeCheckpoint(true);
                Relics.EndRun();
                FreezePlayer();
                return true;
            }
            if (RewardInReach())
            {
                OpenSupplies();
                return true;
            }

            var nearbyRelic = NearbyRelic;
            if (nearbyRelic != null)
            {
                if (!Relics.Acquire(nearbyRelic)) return false;
                State.RelicClaimed = true;
                ScheduleCheckpoint();
                RelicsAcquired++;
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
                ScheduleCheckpoint();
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

        private void OpenSupplies()
        {
            State.RewardCollected = true;
            ScheduleCheckpoint();
            int previous = player.Current;
            int healingUnits = (World == null ? Current.Template.healing : 0) + (State.Bonus.Kind == LootKind.Healing ? State.Bonus.Units : 0);
            int baseMarks = World == null || Warden != null ? Current.Template.marks : 0;
            int markUnits = baseMarks + (Warden != null && State.GeneratedRelic == null ? 4 : 0) +
                (State.Bonus.Kind == LootKind.Marks ? State.Bonus.Units : 0);
            player.Heal(healingUnits);
            Credit(markUnits);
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

        private bool SealInReach() => Warden != null && State.BossRewardReady && State.RewardCollected && State.AvailableRelic == null &&
            Vector2.Distance(motor.Position, Current.Template.completionSeal) <= interactRadius;

        private bool RewardInReach()
        {
            var template = Current.Template;
            bool ready = Warden != null ? State.BossRewardReady :
                template.HasChest && (Current.Kind != RoomKind.Combat || State.Cleared) &&
                (World == null || Current.Kind is RoomKind.Combat or RoomKind.Treasure);
            return ready && !State.RewardCollected && Vector2.Distance(motor.Position, template.reward) <= interactRadius;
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

        [SerializeField, Min(0f)] private float enemySpawnWarning = .7f;

        private IEnumerator Travel(DungeonNode destination, DoorSide arrival, System.Action prepareFloor = null)
        {
            Transitioning = true;
            FreezePlayer();
            // Freeze the outgoing world without touching global time or the guard's timing.
            if (presentingEncounter != null)
            {
                StopCoroutine(presentingEncounter);
                presentingEncounter = null;
            }
            if (State.DoorsUnlocked && !State.Cleared && Warden == null)
            {
                State.EncounterStarted = false;
                State.PendingSpawns = State.EnemiesRemaining = 0;
                State.Materializing = false;
            }
            view.GuardRoot.gameObject.SetActive(false);
            yield return Curtain(1f);
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
            prepareFloor?.Invoke();
            Load(destination, arrival);
            if (Warden != null)
            {
                cameraRig.Focus = Warden.transform.position;
                cameraRig.Snap();
            }
            yield return Curtain(0f);
            if (Warden != null)
            {
                Warden.Introduce();
                float intro = seenWarden ? Warden.definition.repeatIntro : Warden.definition.intro;
                seenWarden = true;
                yield return new WaitForSecondsRealtime(intro);
                cameraRig.Focus = null;
                cameraRig.Snap();
            }
            RestorePlayer();
            Transitioning = false;
            if (Warden != null) Warden.StartFight();
            else if (State.PendingSpawns > 0) presentingEncounter = StartCoroutine(PresentEncounter(view, State));
        }

        private IEnumerator PresentEncounter(DungeonRoomView room, RoomRuntimeState state)
        {
            yield return EnemyArrival.Materialize(room, room.GuardRoot, room.LivingEnemies.ToArray(), enemySpawnWarning);
            state.Materializing = true;
            state.PendingSpawns = 0;
            yield return null;
            state.Materializing = false;
            presentingEncounter = null;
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
            cameraRig.SetRoomBounds(node.Template.CameraBounds, node.Template.advanced && node.Template.size.y >= 15f);
            cameraRig.Snap();
            if (node.Kind == RoomKind.Combat && !State.EncounterStarted && !State.PreviewEmpty)
            {
                RoomEncounter.Prepare(view, State, guardPrefab, player, effects, Graph.Seed, () =>
                {
                    EncountersCleared++;
                    ScheduleCheckpoint();
                    view.ApplyState(State);
                    effects.Play(doorOpen, 1f, 0.55f);
                    Announce("Room cleared   ·   Gates open");
                }, World != null ? OnEnemyDefeated : null);
                State.PendingSpawns = State.EnemiesRemaining;
                effects.Play(doorClose, 0.82f, 0.65f);
                Announce(EncounterNotice);
            }
            if (node.Template.warden != null && !State.PreviewEmpty)
            {
                State.EncounterStarted = true;
                State.EnemiesRemaining = 1;
                Warden = WardenBoss.Spawn(node.Template.warden, player, effects, node.Template.size.x, Graph.Seed, view.transform);
                Warden.Defeated += OnWardenDefeated;
                effects.Play(doorClose, 0.66f, 0.75f);
            }
            view.ApplyState(State);
            ScheduleCheckpoint();
        }

        private void OnWardenDefeated()
        {
            if (!player.Alive || State.Cleared) return;
            State.EnemiesRemaining = 0;
            BossDefeated = true;
            EnemiesDefeated++;
            EncountersCleared++;
            var owned = Relics.Items.Select(slot => slot.Definition.id).ToHashSet(System.StringComparer.Ordinal);
            State.GeneratedRelic = relicCatalog.Choose(new System.Random(unchecked(Graph.Seed ^ 0x51C35)), EquippedWeapon, owned);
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
            nextPractice |= practice;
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
