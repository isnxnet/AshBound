using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ashbound.Visuals
{
    public sealed class VisualBenchmark : MonoBehaviour
    {
        [System.Serializable]
        private struct Look
        {
            public VolumeProfile profile;
            public Color ambientColor;
            [Min(0f)] public float ambientIntensity;
        }

        [Header("Cellblock foundation")]
        [SerializeField] private DungeonRoomView roomPrefab;
        [SerializeField] private RoomTemplate roomTemplate;
        [SerializeField] private LevelDefinition level;
        [SerializeField] private CourseCamera cameraRig;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private Volume volume;
        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private WeaponDefinition sword, staff;
        [SerializeField] private Vector2 playerSpawn = new(-.6f, .055f);
        [SerializeField] private Vector2 cameraFocus = new(0f, 1.625f);

        [Header("Presentation")]
        [SerializeField] private GameObject presentation;
        [SerializeField] private Look[] looks;
        [SerializeField, Min(0)] private int initialLook = 1;
        [SerializeField, Range(0f, 2f)] private float combatVfxIntensity = 1f;
        [SerializeField] private VisualEffectCue impact, arrival, boss;
        [SerializeField] private Transform effectOrigin;

        private Light2D ambient;
        private Color originalAmbient;
        private float originalIntensity;
        private int currentLook;
        private bool enhanced;
        private VolumeProfile baselineProfile;
        private RoomTemplate roomCopy;

        private void Start()
        {
            // The room builder looks for an existing scene-wide global light.
            presentation.SetActive(false);
            roomCopy = Instantiate(roomTemplate);
            var room = Instantiate(roomPrefab);
            var node = new DungeonNode(0, Vector2Int.zero, roomCopy.kind) { Template = roomCopy, Level = level };
            // Reconstruct the entry sockets so the duplicated room includes its authored upper route.
            foreach (var socket in roomCopy.sockets)
                node.Connect(new DungeonNode(node.Neighbors.Count + 1, DoorSides.Offset(socket.side), RoomKind.Start)
                    { Template = roomCopy, Level = level });
            room.Build(node, cameraRig);
            room.ApplyState(new RoomRuntimeState());
            foreach (var light in room.GetComponentsInChildren<Light2D>())
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                ambient = light;
                ambient.targetSortingLayers = new[] { SortingLayer.NameToID("Default") };
                originalAmbient = light.color;
                originalIntensity = light.intensity;
                break;
            }

            baselineProfile = volume.sharedProfile;
            player.ResetAt(playerSpawn);
            AshboundAtmosphere.EnsurePlayerVisibilityLight(player.transform);
            cameraRig.SetRoomBounds(roomCopy.CameraBounds);
            LockCamera(true);
            equipment.Restore(sword, staff, 0);
            SetLook(initialLook);
        }

        private void OnDestroy()
        {
            if (roomCopy != null) Destroy(roomCopy);
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.f2Key.wasPressedThisFrame) SetEnhanced(!enhanced);
            if (keys.f3Key.wasPressedThisFrame) SetLook((currentLook + 1) % looks.Length);
            if (keys.f4Key.wasPressedThisFrame) PlaySample(0);
            if (keys.f5Key.wasPressedThisFrame) PlaySample(1);
            if (keys.f7Key.wasPressedThisFrame) PlaySample(2);
            if (keys.f8Key.wasPressedThisFrame) LockCamera(!cameraRig.Focus.HasValue);
        }

        public void LockCamera(bool locked)
        {
            cameraRig.Focus = locked ? cameraFocus : null;
            cameraRig.Snap();
        }

        public void SetLook(int index)
        {
            currentLook = Mathf.Clamp(index, 0, looks.Length - 1);
            SetEnhanced(true);
        }

        public void SetEnhanced(bool enabled)
        {
            enhanced = enabled;
            presentation.SetActive(enabled);
            var look = looks[currentLook];
            volume.sharedProfile = enabled ? look.profile : baselineProfile;
            if (ambient != null)
            {
                ambient.color = enabled ? look.ambientColor : originalAmbient;
                ambient.intensity = enabled ? look.ambientIntensity : originalIntensity;
            }
        }

        public void PlaySample(int index)
        {
            var cue = index switch { 0 => impact, 1 => arrival, _ => boss };
            cue.Play(effectOrigin.position, index == 0 ? Vector2.right : Vector2.up, combatVfxIntensity);
        }
    }
}
