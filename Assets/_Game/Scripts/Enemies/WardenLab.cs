using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Relics;
using UnityEngine;
using UnityEngine.InputSystem;


namespace Ashbound.Enemies
{
    public sealed class WardenLab : MonoBehaviour
    {
        public RoomTemplate chamber;
        public DungeonRoomView roomPrefab;
        public CombatHealth player;
        public CombatFeedback effects;
        public WeaponDefinition[] weapons;
        public WardenBoss Boss { get; private set; }

        private DungeonRoomView room;
        private PlayerEquipment equipment;
        private readonly WardenHud hud = new();
        private bool open = true, manual, geometry;

        private void Start()
        {
            if (!Debug.isDebugBuild) return;
            equipment = player.GetComponent<PlayerEquipment>();
            equipment.Initialize(weapons[0]);
            player.GetComponent<RelicInventory>().BeginRun(701);
            room = Instantiate(roomPrefab);
            room.Build(new DungeonNode(0, Vector2Int.zero, RoomKind.Final) { Template = chamber }, effects.tracker);
            room.ApplyState(new RoomRuntimeState());
            effects.tracker.SetRoomBounds(new Rect(-chamber.size.x * 0.5f, -2f, chamber.size.x, chamber.size.y + 2f));
            player.Died += RetryAfterDeath;
            Retry();
        }

        private void RetryAfterDeath() => Invoke(nameof(Retry), 1.5f);

        private void OnDestroy()
        {
            if (player != null) player.Died -= RetryAfterDeath;
        }

        private void Update()
        {
            if (!Debug.isDebugBuild) return;
            if (Keyboard.current?.f5Key.wasPressedThisFrame == true) open = !open;
            if (Keyboard.current?.rKey.wasPressedThisFrame == true) Retry();
        }

        public void Retry()
        {
            if (!Debug.isDebugBuild || room == null) return;
            CancelInvoke(nameof(Retry));
            if (Boss != null)
            {
                Boss.Stop();
                Boss.gameObject.SetActive(false);
                Destroy(Boss.gameObject);
            }

            effects.ClearRoomEffects();
            var relics = player.GetComponent<RelicInventory>();
            relics.ActivateLab();
            relics.LeaveRoom();
            player.InitializeStartingHealth(5 + relics.MaxHealthBonus);
            player.GetComponent<Rigidbody2D>().simulated = true;
            var motor = player.GetComponent<PlayerMotor>();
            motor.enabled = true;
            motor.ResetAt(chamber.startingPosition);
            player.GetComponent<MovementVisual>().ResetVisual();
            player.GetComponent<PlayerControls>().enabled = true;
            var sword = player.GetComponent<PlayerSword>();
            sword.CancelForRoomTransition();
            sword.enabled = true;
            effects.tracker.Snap();

            Boss = WardenBoss.Spawn(chamber.warden, player, effects, chamber.size.x, 701, room.transform);
            Boss.Manual = manual;
            Boss.DebugGeometry = geometry;
            Boss.StartFight();
        }

        private void OnGUI()
        {
            if (!Debug.isDebugBuild || Boss == null) return;
            var previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            hud.Draw(Boss, Screen.width / scale, Screen.height / scale);
            if (open)
            {
                GUI.Box(new Rect(16, 16, 313, 498), "");
                GUILayout.BeginArea(new Rect(28, 24, 289, 482));
                GUILayout.Label($"Warden test arena   ·   F5     Health {player.Current}/{player.maximum}");
                GUILayout.Label($"Phase {Boss.Phase}   ·   {Boss.State}   ·   HP {Boss.Health.Current}");
                bool hold = GUILayout.Toggle(manual, " Hold automatic attack selection");
                if (hold != manual) Boss.Manual = manual = hold;
                bool bounds = GUILayout.Toggle(geometry, " Draw combat bounds (Gizmos)");
                if (bounds != geometry) Boss.DebugGeometry = geometry = bounds;
                GUILayout.BeginHorizontal();
                for (int phase = 1; phase <= 3; phase++)
                    if (GUILayout.Button("Phase " + phase)) Boss.ForcePhase(phase);
                GUILayout.EndHorizontal();
                for (int i = 0; i < Boss.definition.attacks.Length; i++)
                {
                    var attack = Boss.definition.attacks[i];
                    if (GUILayout.Button($"{attack.title}   ·   {Boss.Cooldown(i):0.0}s"))
                    {
                        Boss.Manual = manual = true;
                        Boss.ForceMove(attack.move);
                    }
                }
                GUILayout.Label("Starting weapon                         Second slot");
                foreach (var weapon in weapons)
                {
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button(weapon.DisplayName, GUILayout.Width(168))) equipment.Initialize(weapon);
                    if (GUILayout.Button("+ Slot 2") && !equipment.Carries(weapon))
                    {
                        var starter = equipment.GetSlot(0);
                        equipment.Initialize(starter);
                        equipment.TryCollect(weapon, out _);
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label("F3  Relics     Q  Switch weapons");
                if (GUILayout.Button("Retry encounter   ·   R")) Retry();
                if (GUILayout.Button("Clear build and retry"))
                {
                    equipment.Initialize(weapons[0]);
                    player.GetComponent<RelicInventory>().BeginRun(701);
                    Retry();
                }
                GUILayout.EndArea();
            }
            GUI.matrix = previous;
        }
    }
}
