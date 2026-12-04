using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Player;
using Ashbound.Relics;
using Ashbound.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashbound.Dungeon
{
    public sealed class DungeonRoomView : MonoBehaviour
    {
        public sealed class Door
        {
            public RoomTemplate.Socket Socket { get; }
            public DungeonNode Destination { get; }
            public bool Discovered { get; internal set; }
            public bool Locked { get; internal set; }
            public bool Available => Destination != null && !Locked;
            internal SpriteRenderer Art;

            internal Door(RoomTemplate.Socket socket, DungeonNode destination)
            {
                Socket = socket;
                Destination = destination;
            }
        }

        public Sprite stone, rim, backdrop, gate, hatch, lantern, chest, openChest, seal, lanternGlow;
        public Material material;
        public PhysicsMaterial2D stonePhysics;
        public WeaponPickup pickupPrefab;
        public RelicPickup relicPrefab;
        public PrisonEnvironmentStyle environmentStyle;
        public Vector2 PickupPosition => Node.Template.reward + Vector2.right * 1.75f;
        public Vector2 RelicPosition => Node.Template.reward + Vector2.left * 1.75f;
        public DungeonNode Node { get; private set; }
        public IReadOnlyList<Door> Doors => doors;
        public Transform GuardRoot { get; private set; }
        private readonly List<Door> doors = new();
        internal readonly List<BoxCollider2D> WalkwayColliders = new();
        internal readonly List<CombatHealth> LivingEnemies = new();
        private SpriteRenderer rewardArt, finalSeal, background, stationArt;
        private readonly List<SpriteRenderer> torchGlows = new();
        private readonly List<ModularTerrainBuilder.BlockRect> terrainBlocks = new();
        private CourseCamera cameraRig;
        private Vector3 rewardRestingPlace;
        private float openedAt = -10f;
        private WeaponPickup pickup;
        private RelicPickup relicPickup;
        private int terrainLayer;

        private void BuildTrader(RoomTemplate template)
        {
            stationArt = Paint("Rear shelves", template.station,
                template.reward + Vector2.up * (template.station.bounds.extents.y - 0.02f), -4);
            if (environmentStyle?.merchantCounter == null || environmentStyle.merchantNpcFrames is not { Length: > 0 }) return;

            var shop = new GameObject("Merchant shop").transform;
            shop.SetParent(transform, false);
            shop.localPosition = stationArt.transform.localPosition;
            var layers = shop.gameObject.AddComponent<SortingGroup>();
            layers.sortingLayerID = stationArt.sortingLayerID;
            layers.sortingOrder = stationArt.sortingOrder;
            stationArt.transform.SetParent(shop, false);
            stationArt.transform.localPosition = Vector3.zero;
            stationArt.sortingOrder = 0;

            // Both exports use the 202 x 144 stall canvas. Seat the cloak at row 135,
            // below the counter lip at row 113, with a fixed 56-pixel pose canvas.
            var anchor = new GameObject("Trader anchor").transform;
            anchor.SetParent(shop, false);
            anchor.localPosition = Vector2.up * ((72f - 135f + 28f) / template.station.pixelsPerUnit);
            var visual = new GameObject("Trader visual").AddComponent<MerchantNpcAnimator>();
            visual.transform.SetParent(anchor, false);
            visual.Configure(environmentStyle.merchantNpcFrames, stationArt.sharedMaterial, Node.CosmeticSeed);
            var counter = Paint("Counter foreground", environmentStyle.merchantCounter, Vector2.zero, 2);
            counter.sharedMaterial = stationArt.sharedMaterial;
            counter.transform.SetParent(shop, false);
        }

        public void Build(DungeonNode node, CourseCamera camera)
        {
            Node = node;
            cameraRig = camera;
            terrainLayer = LayerMask.NameToLayer("AshboundTerrain");
            terrainBlocks.Clear();
            var template = node.Template;
            float edge = template.size.x * 0.5f;
            bool useModular = environmentStyle != null;

            if (!useModular)
            {
                background = Paint("Prison bays", template.warden != null ? template.warden.chamber : backdrop, new Vector2(0, 5.5f), -25);
                background.color = node.Kind switch
                {
                    RoomKind.Treasure => new Color(1f, 0.87f, 0.75f),
                    RoomKind.Rest => new Color(0.83f, 0.99f, 0.94f),
                    RoomKind.Merchant => new Color(1f, 0.83f, 0.68f),
                    RoomKind.Forge => new Color(0.81f, 0.78f, 1f),
                    RoomKind.Exit => new Color(0.76f, 0.85f, 0.97f),
                    RoomKind.Final => new Color(0.79f, 0.72f, 0.85f),
                    _ => Color.white
                };

                if (template.warden == null && node.Level != null) background.color *= node.Level.atmosphere;
            }

            Terrain("Floor", new Vector2(0, -1), new Vector2(template.size.x, 2), true, false);
            Terrain("Left wall", new Vector2(-edge - 0.5f, template.size.y / 2), new Vector2(1, template.size.y), false, true);
            Terrain("Right wall", new Vector2(edge + 0.5f, template.size.y / 2), new Vector2(1, template.size.y), false, true);
            Terrain("Vault", new Vector2(0, template.size.y + 0.5f), new Vector2(template.size.x, 1), false, true);

            foreach (var block in template.masonry)
                Terrain("Room masonry", block.center, block.size, true, false);
            foreach (var platform in template.platforms)
                BuildPlatform(platform);
            if (node.Neighbors.ContainsKey(DoorSide.Up) || template.upperRoute.Length > 2)
                foreach (var platform in template.upperRoute)
                    BuildPlatform(platform);

            if (node.Kind == RoomKind.Merchant && template.station != null)
                BuildTrader(template);

            if (useModular)
            {
                RoomAtmosphereBuilder.BuildRoomVisuals(this, node, cameraRig, environmentStyle, terrainBlocks);
            }
            else
            {
                foreach (var point in template.lanterns)
                {
                    Paint("Iron lantern", lantern, point, -3);
                    if (lanternGlow != null)
                        torchGlows.Add(Paint("Lantern glow", lanternGlow, point + Vector2.up * 0.25f, -4));
                }
            }

            foreach (var socket in template.sockets)
            {
                node.Neighbors.TryGetValue(socket.side, out var destination);
                var door = new Door(socket, destination);
                bool vertical = socket.side is DoorSide.Up or DoorSide.Down;
                if (destination != null || socket.side is DoorSide.Left or DoorSide.Right)
                    door.Art = Paint($"{socket.side} gate", destination?.Template.warden != null ? destination.Template.warden.gate :
                        vertical ? hatch : gate, socket.position + Vector2.up * 1.22f, 1);
                if (destination?.Template.entranceIcon != null)
                    Paint("Destination emblem", destination.Template.entranceIcon, socket.position + Vector2.up * 2.72f, 3);
                doors.Add(door);
            }

            if (node.Kind is RoomKind.Merchant or RoomKind.Forge or RoomKind.Exit || (node.Kind == RoomKind.Rest && node.Level != null))
            {
                if (template.station != null && stationArt == null)
                    stationArt = Paint(template.title, template.station,
                        template.reward + Vector2.up * (template.station.bounds.extents.y - 0.02f), -1);
            }
            else if (template.HasChest || template.warden != null)
            {
                Sprite appearance = template.warden != null ? template.warden.cache :
                    node.Kind == RoomKind.Treasure && template.station != null ? template.station : chest;
                rewardArt = Paint(template.warden != null ? "Warden cache" : "Supply chest", appearance,
                    template.reward + Vector2.up * (appearance.bounds.extents.y - 0.02f), 2);
                rewardRestingPlace = rewardArt.transform.localPosition;
            }
            if (template.warden != null)
            {
                finalSeal = Paint("Descent seal", seal, template.completionSeal + Vector2.up * 1.48f, 2);
                finalSeal.enabled = false;
            }
            GuardRoot = new GameObject("Encounter guards").transform;
            GuardRoot.SetParent(transform, false);
            GuardRoot.gameObject.SetActive(false);
        }

        public void ApplyState(RoomRuntimeState state)
        {
            foreach (var door in doors)
            {
                door.Locked = (state.Locked || Node.Template.warden != null) && door.Destination != null;
                door.Discovered = state.Visited && door.Destination != null;
                if (door.Art == null) continue;
                door.Art.color = door.Destination == null ? new Color(0.27f, 0.26f, 0.33f) :
                    door.Locked ? new Color(1f, 0.47f, 0.46f) : Color.white;
            }
            if (stationArt != null && Node.Template.exhaustedStation != null)
                stationArt.sprite = state.StationUsed ? Node.Template.exhaustedStation : Node.Template.station;
            if (rewardArt != null)
            {
                rewardArt.enabled = Node.Template.warden != null ? state.BossRewardReady : Node.Kind != RoomKind.Combat || state.Cleared;
                if (state.RewardCollected)
                    rewardArt.sprite = Node.Template.warden != null ? Node.Template.warden.openCache : Node.Template.premiumOpen != null ?
                        Node.Template.premiumOpen : openChest != null ? openChest : chest;
            }
            if (state.DroppedWeapon == null)
            {
                if (pickup != null) pickup.gameObject.SetActive(false);
            }
            else
            {
                if (pickup == null)
                    pickup = Instantiate(pickupPrefab, PickupPosition, Quaternion.identity, transform);
                pickup.Show(state.DroppedWeapon);
            }
            if (finalSeal != null) finalSeal.enabled = state.RewardCollected && state.AvailableRelic == null;
            ShowRelic(state.AvailableRelic);
        }

        private void ShowRelic(RelicDefinition item)
        {
            if (item == null)
            {
                if (relicPickup != null) relicPickup.gameObject.SetActive(false);
                return;
            }
            if (relicPickup == null)
                relicPickup = Instantiate(relicPrefab, RelicPosition, Quaternion.identity, transform);
            relicPickup.Show(item);
        }

        public void AnimateChest() => openedAt = Time.time;

        private void LateUpdate()
        {
            if (background == null || cameraRig == null) return;
            Vector2 center = cameraRig.Center;
            background.transform.localPosition = new Vector3(center.x * 0.095f, 5.5f + (center.y - 3.625f) * 0.07f);
            for (int i = 0; i < torchGlows.Count; i++)
            {
                float time = Time.time * (3.4f + i * 0.6f) + Node.Id + i;
                torchGlows[i].color = new Color(1f, 0.88f, 0.75f, 0.76f + Mathf.Sin(time) * 0.16f);
            }
            if (rewardArt == null || openedAt < 0) return;
            float phase = Mathf.Clamp01((Time.time - openedAt) / 0.23f);
            rewardArt.transform.localPosition = rewardRestingPlace + Vector3.up * (Mathf.Sin(phase * Mathf.PI) * 0.16f);
            if (phase >= 1f) openedAt = -10f;
        }

        private void BuildPlatform(RoomTemplate.Platform platform)
        {
            if (!platform.OneWay)
            {
                Terrain("Stone ledge", platform.center, platform.size, true, false);
                return;
            }

            var root = new GameObject($"{platform.kind} walkway");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = platform.center;
            root.layer = terrainLayer;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = platform.size;
            box.sharedMaterial = stonePhysics;
            OneWaySurface.Enable(box);
            WalkwayColliders.Add(box);
            WalkwayArt.Build(this, platform);
        }

        private void Terrain(string title, Vector2 center, Vector2 size, bool trim, bool isBoundaryWall)
        {
            if (environmentStyle != null)
            {
                terrainBlocks.Add(new ModularTerrainBuilder.BlockRect(center, size, trim, isBoundaryWall));
                var colliderNode = new GameObject(title);
                colliderNode.transform.SetParent(transform, false);
                colliderNode.transform.localPosition = center;
                colliderNode.layer = terrainLayer;
                var box = colliderNode.AddComponent<BoxCollider2D>();
                box.size = size;
                box.sharedMaterial = stonePhysics;
                return;
            }

            var tile = Paint(title, stone, center, 0);
            tile.gameObject.layer = terrainLayer;
            tile.drawMode = SpriteDrawMode.Tiled;
            tile.size = size;
            var shape = tile.gameObject.AddComponent<BoxCollider2D>();
            shape.size = size;
            shape.sharedMaterial = stonePhysics;
            if (!trim) return;
            var lip = Paint("Stone edge", rim, center + Vector2.up * (size.y * 0.5f - 0.125f), 1);
            lip.drawMode = SpriteDrawMode.Tiled;
            lip.size = new Vector2(size.x, 0.25f);
        }

        private SpriteRenderer Paint(string title, Sprite sprite, Vector2 point, int order)
        {
            var child = new GameObject(title);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = point;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        #if UNITY_EDITOR
        public bool DebugSurfaces { get; set; }
        #endif

        private void OnDrawGizmosSelected()
        {
            if (Node?.Template == null) return;
            var template = Node.Template;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3(0, template.size.y * 0.5f), template.size);
            foreach (var door in doors)
                if (door.Destination != null)
                    Gizmos.DrawLine(door.Socket.position, door.Socket.arrival);
            Gizmos.color = Color.red;
            foreach (var marker in template.reinforcementMarkers)
            {
                Gizmos.color = marker.role == SpawnRole.Air ? Color.magenta : marker.heavy ? Color.red : Color.yellow;
                Gizmos.DrawWireSphere(marker.position + Vector2.up * 0.55f, 0.36f);
            }
#if UNITY_EDITOR
            if (DebugSurfaces)
            {
                Gizmos.color = Color.green;
                foreach (var point in RoomGeometry.StandingSamples(template, new Vector2(0.75f, 1.48f), 0.65f))
                    Gizmos.DrawLine(point, point + Vector2.up * 0.22f);
                if (cameraRig != null)
                {
                    Gizmos.color = Color.blue;
                    Gizmos.DrawWireCube((cameraRig.MinCenter + cameraRig.MaxCenter) * 0.5f,
                        cameraRig.MaxCenter - cameraRig.MinCenter);
                }
            }
#endif
        }
    }
}
