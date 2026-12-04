#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION || DEBUG || ASHBOUND_DEVELOPER
using System.Collections.Generic;
using Ashbound.Combat;
using Ashbound.Dungeon;
using Ashbound.Enemies;
using Ashbound.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashbound.UI
{
    internal sealed class RuntimeHitboxes : MonoBehaviour
    {
        private enum Layer
        {
            PlayerBody, PlayerHurt, PlayerMelee, EnemyBody, EnemyHurt, EnemyMelee,
            HostileProjectile, FriendlyProjectile, Bomb, Explosion, Shockwave, Magic, Persistent,
            Terrain, Walkway, Trigger, Interaction, Spawn, Anticipation
        }

        private static readonly string[] Names =
        {
            "Player body", "Player hurtbox", "Player attack", "Enemy body", "Enemy hurtbox", "Enemy attack",
            "Enemy projectiles", "Player projectiles", "Bombs", "Explosions", "Shockwaves", "Magic and relic areas",
            "Persistent hazards", "Terrain", "One-way platforms", "Triggers", "Interactions", "Spawn markers",
            "Attack anticipation"
        };
        private static readonly Color[] Palette =
        {
            new(.29f, .98f, .30f), Color.cyan, new(.32f, .60f, 1f), Color.red, new(1f, .47f, .65f),
            new(1f, .54f, .2f), Color.yellow, new(1f, .98f, .55f), new(.98f, .74f, .35f),
            new(.96f, .36f, .82f), new(.78f, .44f, 1f), new(.72f, .45f, 1f), new(.84f, .31f, .72f),
            new(.7f, .72f, .74f), new(.18f, .91f, .78f), Color.white, Color.white, new(.95f, .52f, .3f),
            new(.84f, .75f, .28f)
        };
        private static RuntimeHitboxes instance;
        private readonly PhysicsShapeGroup2D geometry = new();
        private readonly List<Vector2> vertices = new(32);
        private readonly List<Query> queries = new(32);
        private struct Query
        {
            internal Vector2 Center, Size;
            internal float Until;
            internal float Tick;
        }

        private Material material;
        private Camera cameraView;
        private int mask;
        private float refreshAt;
        private Collider2D[] colliders;
        private EnemyHazard[] hazards;
        private EnemyProjectile[] enemies;
        private WeaponProjectile[] weapons;
        private MeleeHitbox[] swings;
        private DungeonRun run;
        private static int Bit(Layer layer) => 1 << (int)layer;
        private bool Visible(Layer layer) => (mask & Bit(layer)) != 0;

        private void Awake() => instance = this;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (material != null) Destroy(material);
        }

        internal static void RecordArea(Vector2 center, Vector2 size)
        {
            if (instance == null || !instance.Visible(Layer.Magic)) return;
            var items = instance.queries;
            if (items.Count == 32) items.RemoveAt(0);
            items.Add(new Query { Center = center, Size = size, Until = Time.time + .12f, Tick = Time.fixedTime });
        }

        internal void Hide()
        {
            mask = 0;
            colliders = null;
            hazards = null;
            enemies = null;
            weapons = null;
            swings = null;
            queries.Clear();
            refreshAt = 0f;
        }

        internal void Controls()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Show all")) mask = (1 << Names.Length) - 1;
            if (GUILayout.Button("Hide all")) Hide();
            GUILayout.EndHorizontal();
            for (int i = 0; i < Names.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 2, Names.Length); j++)
                {
                    Color before = GUI.contentColor;
                    GUI.contentColor = Palette[j];
                    int bit = 1 << j;
                    if (GUILayout.Toggle((mask & bit) != 0, Names[j], GUILayout.Width(310))) mask |= bit;
                    else mask &= ~bit;
                    GUI.contentColor = before;
                }
                GUILayout.EndHorizontal();
            }
            if (mask == 0 && colliders != null) Hide();
            GUILayout.Label("Dashed outlines show anticipation or the location of a completed one-tick query.");
        }

        private void OnGUI()
        {
            if (mask == 0 || Event.current.type != EventType.Repaint) return;
            cameraView = Camera.main;
            if (cameraView == null) return;
            if (material == null)
            {
                // Sprites/Default is included by the existing 2D renderer and supports vertex colors.
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                material.SetTexture("_MainTex", Texture2D.whiteTexture);
            }
            if (colliders == null || Time.unscaledTime >= refreshAt)
            {
                colliders = FindObjectsByType<Collider2D>();
                hazards = FindObjectsByType<EnemyHazard>();
                enemies = FindObjectsByType<EnemyProjectile>();
                weapons = FindObjectsByType<WeaponProjectile>();
                swings = FindObjectsByType<MeleeHitbox>();
                run = FindAnyObjectByType<DungeonRun>();
                refreshAt = Time.unscaledTime + .12f;
            }

            if (!material.SetPass(0)) return;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, Screen.width, 0, Screen.height);
            GL.Begin(GL.LINES);
            foreach (var collider in colliders) Draw(collider);
            foreach (var swing in swings)
            {
                if (swing == null || !swing.isActiveAndEnabled || !swing.Active) continue;
                var layer = swing.GetComponent<CombatHealth>().faction == Allegiance.Player ? Layer.PlayerMelee : Layer.EnemyMelee;
                if (Visible(layer)) Box(swing.QueryCenter, swing.QuerySize, swing.QueryAngle, layer);
            }
            foreach (var hazard in hazards) Draw(hazard);
            foreach (var shot in enemies)
            {
                if (shot == null || !shot.isActiveAndEnabled || shot.Attack == null) continue;
                var layer = shot.Attack.kind == EnemyAttackKind.Bomb ? Layer.Bomb : Layer.HostileProjectile;
                if (Visible(layer)) Circle(shot.transform.position, shot.Attack.radius, layer);
            }
            if (Visible(Layer.FriendlyProjectile))
                foreach (var shot in weapons)
                    if (shot != null && shot.isActiveAndEnabled) Circle(shot.transform.position, shot.QueryRadius, Layer.FriendlyProjectile);
            queries.RemoveAll(query => query.Until < Time.time);
            if (Visible(Layer.Magic))
                foreach (var query in queries) Box(query.Center, query.Size, 0f, Layer.Magic, query.Tick < Time.fixedTime);
            if (run != null && run.View != null)
            {
                if (Visible(Layer.Spawn))
                    foreach (var marker in run.Current.Template.reinforcementMarkers)
                        Cross(marker.position, .18f, Layer.Spawn);
                if (Visible(Layer.Interaction))
                {
                    foreach (var door in run.View.Doors)
                        Circle(door.Socket.position, run.interactRadius, Layer.Interaction, true);
                    Circle(run.Current.Template.reward, run.interactRadius, Layer.Interaction, true);
                    Circle(run.View.PickupPosition, run.interactRadius, Layer.Interaction, true);
                    Circle(run.View.RelicPosition, run.interactRadius, Layer.Interaction, true);
                }
            }
            GL.End();
            GL.PopMatrix();
        }

        private void Draw(Collider2D collider)
        {
            if (collider == null || !collider.isActiveAndEnabled ||
                (collider.attachedRigidbody != null && !collider.attachedRigidbody.simulated)) return;

            Layer layer;
            bool body = collider.TryGetComponent<CombatHealth>(out var health);
            bool hurtbox = collider.TryGetComponent<Hurtbox>(out _);
            if (body)
            {
                bool player = health.faction == Allegiance.Player;
                var hurt = player ? Layer.PlayerHurt : Layer.EnemyHurt;
                layer = hurtbox && Visible(hurt) ? hurt : player ? Layer.PlayerBody : Layer.EnemyBody;
            }
            else if (OneWaySurface.IsOneWay(collider)) layer = Layer.Walkway;
            else if (collider.isTrigger) layer = Layer.Trigger;
            else if (collider.gameObject.layer == LayerMask.NameToLayer("AshboundTerrain")) layer = Layer.Terrain;
            else return;
            if (!Visible(layer)) return;

            geometry.Clear();
            int count = collider.GetShapes(geometry);
            var matrix = geometry.localToWorldMatrix;
            GL.Color(Palette[(int)layer]);
            for (int i = 0; i < count; i++)
            {
                var shape = geometry.GetShape(i);
                geometry.GetShapeVertices(i, vertices);
                switch (shape.shapeType)
                {
                    case PhysicsShapeType2D.Circle:
                        Arc(vertices[0], shape.radius, 0f, 360f, matrix, false);
                        break;
                    case PhysicsShapeType2D.Capsule:
                        Capsule(vertices[0], vertices[1], shape.radius, matrix);
                        break;
                    case PhysicsShapeType2D.Edges:
                        for (int j = 1; j < vertices.Count; j++)
                            Capsule(vertices[j - 1], vertices[j], shape.radius, matrix);
                        break;
                    case PhysicsShapeType2D.Polygon:
                        Polygon(shape.radius, matrix);
                        break;
                }
            }
        }

        private void Polygon(float radius, Matrix4x4 matrix)
        {
            float winding = 0f;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2 a = vertices[i], b = vertices[(i + 1) % vertices.Count];
                winding += a.x * b.y - b.x * a.y;
            }
            float flip = winding >= 0f ? -1f : 1f;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2 a = vertices[i], b = vertices[(i + 1) % vertices.Count], c = vertices[(i + 2) % vertices.Count];
                Vector2 n = Vector2.Perpendicular(b - a).normalized * flip;
                Vector2 next = Vector2.Perpendicular(c - b).normalized * flip;
                Segment(matrix.MultiplyPoint3x4(a + n * radius), matrix.MultiplyPoint3x4(b + n * radius));
                if (radius > 0f)
                {
                    float angle = Vector2.SignedAngle(Vector2.right, n);
                    Arc(b, radius, angle, Vector2.SignedAngle(n, next), matrix, false);
                }
            }
        }

        private void Capsule(Vector2 a, Vector2 b, float radius, Matrix4x4 matrix)
        {
            Vector2 normal = Vector2.Perpendicular(b - a).normalized;
            float angle = Vector2.SignedAngle(Vector2.right, normal);
            var offset = normal * radius;
            Segment(matrix.MultiplyPoint3x4(a - offset), matrix.MultiplyPoint3x4(b - offset));
            if (radius <= 0f) return;
            Segment(matrix.MultiplyPoint3x4(a + offset), matrix.MultiplyPoint3x4(b + offset));
            Arc(a, radius, angle, 180f, matrix, false);
            Arc(b, radius, angle + 180f, 180f, matrix, false);
        }

        private void Draw(EnemyHazard hazard)
        {
            if (hazard == null || !hazard.isActiveAndEnabled || hazard.Attack == null) return;
            Layer layer = hazard.Attack.kind switch
            {
                EnemyAttackKind.Bomb => Layer.Explosion,
                EnemyAttackKind.Shockwave => Layer.Shockwave,
                EnemyAttackKind.Rune => Layer.Magic,
                _ => Layer.EnemyMelee
            };
            if (hazard.Lingering) layer = Layer.Persistent;
            if (hazard.Warning) layer = Layer.Anticipation;
            if (!Visible(layer) || (!hazard.Warning && !hazard.Damaging)) return;
            if (hazard.Circular) Circle(hazard.transform.position, hazard.Area.x * .5f, layer, hazard.Warning);
            else Box(hazard.transform.position, hazard.Area, 0f, layer, hazard.Warning);
        }

        private void Box(Vector2 center, Vector2 size, float angle, Layer layer, bool dashed = false)
        {
            GL.Color(Palette[(int)layer]);
            var matrix = Matrix4x4.TRS(center, Quaternion.Euler(0, 0, angle), Vector3.one);
            var a = matrix.MultiplyPoint3x4(new Vector2(-size.x, -size.y) * .5f);
            var b = matrix.MultiplyPoint3x4(new Vector2(size.x, -size.y) * .5f);
            var c = matrix.MultiplyPoint3x4(size * .5f);
            var d = matrix.MultiplyPoint3x4(new Vector2(-size.x, size.y) * .5f);
            Segment(a, b, dashed); Segment(b, c, dashed); Segment(c, d, dashed); Segment(d, a, dashed);
        }

        private void Circle(Vector2 center, float radius, Layer layer, bool dashed = false)
        {
            GL.Color(Palette[(int)layer]);
            Arc(center, radius, 0f, 360f, Matrix4x4.identity, dashed);
        }

        private void Cross(Vector2 at, float r, Layer layer)
        {
            GL.Color(Palette[(int)layer]);
            Segment(at - Vector2.right * r, at + Vector2.right * r);
            Segment(at - Vector2.up * r, at + Vector2.up * r);
        }

        private void Arc(Vector2 center, float radius, float start, float sweep, Matrix4x4 matrix, bool dashed)
        {
            int segments = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(sweep) / 12f));
            Vector3 previous = World(start);
            for (int i = 1; i <= segments; i++)
            {
                Vector3 next = World(start + sweep * i / segments);
                if (!dashed || i % 2 != 0) Segment(previous, next);
                previous = next;
            }

            Vector3 World(float degrees)
            {
                float radians = degrees * Mathf.Deg2Rad;
                return matrix.MultiplyPoint3x4(center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius);
            }
        }

        private void Segment(Vector3 a, Vector3 b, bool dashed = false)
        {
            if (!dashed) { Line(a, b); return; }
            int pieces = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a, b) * 6), 2, 32);
            for (int i = 0; i < pieces; i += 2)
                Line(Vector3.Lerp(a, b, (float)i / pieces), Vector3.Lerp(a, b, (float)(i + 1) / pieces));
        }

        private void Line(Vector3 a, Vector3 b)
        {
            Vector3 x = cameraView.WorldToScreenPoint(a), y = cameraView.WorldToScreenPoint(b);
            if (x.z <= 0f || y.z <= 0f) return;
            GL.Vertex3(x.x, x.y, 0f);
            GL.Vertex3(y.x, y.y, 0f);
        }
    }
}
#endif
