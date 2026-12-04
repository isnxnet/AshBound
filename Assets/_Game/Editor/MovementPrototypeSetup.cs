using System;
using System.IO;
using System.Linq;
using Ashbound.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashbound.Editor
{
    public static class MovementPrototypeSetup
    {
        private const string Root = "Assets/_Game";
        private const string ScenePath = Root + "/Scenes/MovementCourse.unity";
        private const string Data = Root + "/Data/";
        private const string ClipsDir = Data + "Clips/";
        private const string Art = Root + "/Art/Movement/";
        private const string PlayerPath = Root + "/Prefabs/AshboundPlayer.prefab";
        private const string BuildPath = "Builds/Movement/Ashbound.exe";
        private const int TerrainLayer = 8;

        [MenuItem("Ashbound/Build Windows Movement Prototype")]
        public static void BuildWindows()
            => BuildScene(ScenePath, BuildPath);

        internal static void BuildScene(string scenePath, string buildPath)
            => BuildScenes(new[] { scenePath }, buildPath);

        internal static void BuildScenes(string[] scenePaths, string buildPath,
            BuildOptions flags = BuildOptions.None, string[] defines = null)
        {
            foreach (string scenePath in scenePaths)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                    throw new InvalidOperationException($"Missing scene {scenePath}.");

            Directory.CreateDirectory(Path.GetDirectoryName(buildPath));
            var options = new BuildPlayerOptions
            {
                scenes = scenePaths,
                locationPathName = buildPath,
                target = BuildTarget.StandaloneWindows64,
                options = flags,
                extraScriptingDefines = defines ?? Array.Empty<string>()
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build result: {report.summary.result}");
            Debug.Log($"Ashbound build succeeded: {buildPath} ({report.summary.totalSize} bytes).");
        }

        [MenuItem("Ashbound/Regenerate Movement Course")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            ConfigureTerrainLayer();
            ImportSprites();
            Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(ClipsDir);
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            try
            {
                InputActionAsset bindings = CreateBindings();
                var settings = Asset(Data + "PrisonMovement.asset", ScriptableObject.CreateInstance<MovementSettings>);
                var material = Asset(Data + "PlayerMovement.physicsMaterial2D", () =>
                    new PhysicsMaterial2D("Player Movement") { friction = 0f, bounciness = 0f });
                var spriteMaterial = Asset(Data + "MovementSprites.mat", () =>
                    new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")));
                var hitFlashMaterial = EnsureHitFlashMaterial(spriteMaterial);

                var landscape = new GameObject("Forgotten Prison").transform;
                AddSprite("Prison backdrop", landscape, Spr("prison"), spriteMaterial, new Vector2(15.5f, 4f), -25);
                var terrain = new GameObject("Terrain").transform;
                AddPlatform("Arrival ledge", terrain, material, spriteMaterial, -12f, 0.75f, 0f, 1.5f);
                AddPlatform("First step", terrain, material, spriteMaterial, 1.95f, 6.3f, 1.35f, 0.75f);
                AddPlatform("Broken landing", terrain, material, spriteMaterial, 7.85f, 11.35f, 2.85f, 0.75f);
                AddPlatform("Chain gallery", terrain, material, spriteMaterial, 12.85f, 18.85f, 4.65f, 1.125f);
                AddPlatform("Far gallery", terrain, material, spriteMaterial, 29.35f, 34.15f, 4.65f, 1.125f);
                AddPlatform("Gate landing", terrain, material, spriteMaterial, 35.45f, 43f, 3.6f, 1.5f);
                AddPlatform("Entry wall", terrain, material, spriteMaterial, -12.75f, -12f, 12f, 14f);
                AddPlatform("Gate wall", terrain, material, spriteMaterial, 43f, 43.75f, 12f, 14f);

                var markers = new GameObject("Course markers").transform;
                Transform start = Marker("Start", markers, new Vector2(-7.5f, 0.05f));
                Transform checkpoint = Marker("Checkpoint", markers, new Vector2(16.8f, 4.7f));
                Transform exit = Marker("Exit", markers, new Vector2(39.2f, 3.65f));
                AddSprite("Checkpoint lantern", markers, Spr("checkpoint"), spriteMaterial,
                    (Vector2)checkpoint.position + Vector2.up * 1.2f, -1);
                AddSprite("Gate lantern", markers, Spr("exit"), spriteMaterial,
                    (Vector2)exit.position + Vector2.up * 1.2f, -1);

                AnimatorController controller = BuildPlayerAnimatorController();
                var prefab = CreatePlayerPrefab(settings, material, hitFlashMaterial, bindings, controller);
                var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                player.transform.position = start.position;
                var motor = player.GetComponent<PlayerMotor>();
                CourseCamera camera = CreateCamera(motor);
                var (objective, abilities) = CreateHud();
                var course = new GameObject("Movement course").AddComponent<MovementCourse>();
                SetReferences(course, ("player", motor), ("followCamera", camera), ("start", start),
                    ("checkpoint", checkpoint), ("exit", exit), ("objective", objective), ("abilities", abilities));
                SetReferences(player.GetComponent<PlayerControls>(), ("course", course));

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("Unity could not save the movement course.");
                SanctuarySetup.RegisterScene(ScenePath);
                PlayerSettings.productName = "Ashbound";
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                QualitySettings.antiAliasing = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                AssetDatabase.SaveAssets();
                Debug.Log($"Ashbound generated {ScenePath}.");
            }
            catch
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                    EditorSceneManager.OpenScene(ScenePath);
                throw;
            }
        }

        internal static Material EnsureHitFlashMaterial(Material fallback)
        {
            const string path = Data + "SpriteHitFlash.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader flashShader = Shader.Find("Ashbound/URP/SpriteHitFlash");
            if (existing != null)
            {
                if (flashShader != null && existing.shader != flashShader)
                    existing.shader = flashShader;
                return existing;
            }

            if (flashShader == null)
                return fallback;

            var mat = new Material(flashShader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static AnimatorController BuildPlayerAnimatorController()
        {
            const string controllerPath = Data + "AshboundPlayer.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("State", AnimatorControllerParameterType.Int);
            controller.AddParameter("RunSpeed", AnimatorControllerParameterType.Float);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            void AddClipState(string stateName, MovementVisual.VisualState stateId, float fps, bool loop, params Sprite[] sprites)
            {
                string clipPath = $"{ClipsDir}Player_{stateName}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
                    AssetDatabase.DeleteAsset(clipPath);

                var clip = new AnimationClip { frameRate = fps };
                var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                var keys = new ObjectReferenceKeyframe[sprites.Length];
                for (int i = 0; i < sprites.Length; i++)
                {
                    keys[i] = new ObjectReferenceKeyframe
                    {
                        time = i / fps,
                        value = sprites[i]
                    };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, clipPath);

                AnimatorState state = sm.AddState(stateName);
                state.motion = clip;
                if (stateId == MovementVisual.VisualState.Run)
                {
                    state.speedParameter = "RunSpeed";
                    state.speedParameterActive = true;
                }
                if (stateId == MovementVisual.VisualState.Idle)
                    sm.defaultState = state;

                AnimatorStateTransition trans = sm.AddAnyStateTransition(state);
                trans.hasExitTime = false;
                trans.duration = 0f;
                trans.exitTime = 0f;
                trans.canTransitionToSelf = false;
                trans.AddCondition(AnimatorConditionMode.Equals, (int)stateId, "State");
            }

            Sprite idle0 = Spr("idle");
            Sprite idle1 = Spr("idle_1") ?? idle0;
            Sprite[] runSprites = Enumerable.Range(0, 8)
                .Select(i => Spr($"run_{i}"))
                .Where(s => s != null)
                .ToArray();

            AddClipState("Idle", MovementVisual.VisualState.Idle, 3f, true, idle0, idle1);
            AddClipState("Run", MovementVisual.VisualState.Run, 15f, true, runSprites);
            AddClipState("Rise", MovementVisual.VisualState.Rise, 12f, false, Spr("rise"));
            AddClipState("Fall", MovementVisual.VisualState.Fall, 12f, false, Spr("fall"));
            AddClipState("Land", MovementVisual.VisualState.Land, 12f, false, Spr("land") ?? idle0);
            AddClipState("Dash", MovementVisual.VisualState.Dash, 12f, false, Spr("dash"));
            AddClipState("AttackHoriz1", MovementVisual.VisualState.AttackHoriz1, 12f, false, Spr("attack_horiz_0") ?? idle0);
            AddClipState("AttackHoriz2", MovementVisual.VisualState.AttackHoriz2, 12f, false, Spr("attack_horiz_1") ?? idle0);
            AddClipState("AttackUp", MovementVisual.VisualState.AttackUp, 12f, false, Spr("attack_up") ?? idle0);
            AddClipState("AttackDown", MovementVisual.VisualState.AttackDown, 12f, false, Spr("attack_down") ?? idle0);
            AddClipState("Hurt", MovementVisual.VisualState.Hurt, 12f, false, Spr("hurt") ?? idle0);
            AddClipState("Death", MovementVisual.VisualState.Death, 8f, false, Spr("death_0") ?? idle0, Spr("death_1") ?? idle0);

            if (Spr("crouch_idle_0") != null) GameplayRefinementSetup.ConfigureCrouch(controller);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void ConfigureTerrainLayer()
        {
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = manager.FindProperty("layers");
            SerializedProperty slot = layers.GetArrayElementAtIndex(TerrainLayer);
            if (!string.IsNullOrEmpty(slot.stringValue) && slot.stringValue != "AshboundTerrain")
                throw new InvalidOperationException("Layer 8 is already assigned.");
            slot.stringValue = "AshboundTerrain";
            manager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Asset<T>(string path, Func<T> create = null) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            if (create == null)
                throw new InvalidOperationException($"Missing asset factory for {path}.");
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void ImportSprites()
        {
            foreach (string path in Directory.GetFiles(Art, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                var spriteSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(spriteSettings);
                spriteSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(spriteSettings);
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static InputActionAsset CreateBindings()
        {
            string path = Data + "Movement.inputactions";
            var existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            if (existing != null)
                return existing;

            var actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Movement");
            actions.AddActionMap(map);
            var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Axis");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/dpad/left").With("Positive", "<Gamepad>/dpad/right");
            move.AddBinding("<Gamepad>/leftStick/x").WithProcessor("axisDeadzone");
            var jump = map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");
            var dash = map.AddAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            dash.AddBinding("<Gamepad>/rightShoulder");
            var reset = map.AddAction("Reset", InputActionType.Button, "<Keyboard>/r");
            reset.AddBinding("<Gamepad>/select");
            File.WriteAllText(path, actions.ToJson());
            UnityEngine.Object.DestroyImmediate(actions);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path)
                ?? throw new InvalidOperationException($"Input bindings could not be imported at {path}.");
        }

        private static GameObject CreatePlayerPrefab(
            MovementSettings settings,
            PhysicsMaterial2D material,
            Material spriteMaterial,
            InputActionAsset bindings,
            AnimatorController controller)
        {
            if (settings == null || bindings == null)
                throw new InvalidOperationException("The player prefab requires movement settings and input bindings.");

            var player = new GameObject("Ashbound Player");
            var body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var collider = player.AddComponent<CapsuleCollider2D>();
            collider.offset = new Vector2(0f, 0.74f);
            collider.size = new Vector2(0.75f, 1.48f);
            collider.sharedMaterial = material;

            var motor = player.AddComponent<PlayerMotor>();
            var serialized = new SerializedObject(motor);
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.FindProperty("terrain").intValue = 1 << TerrainLayer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetReferences(player.AddComponent<PlayerControls>(), ("bindings", bindings));

            Sprite idle = Spr("idle");
            var view = AddSprite("Player sprite", player.transform, idle, spriteMaterial, new Vector2(0f, 0.875f), 4);
            var animator = view.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.updateMode = AnimatorUpdateMode.Normal;

            var visual = player.AddComponent<MovementVisual>();
            SetReferences(visual,
                ("player", motor),
                ("view", view),
                ("animator", animator),
                ("idle", idle),
                ("rise", Spr("rise")),
                ("fall", Spr("fall")),
                ("land", Spr("land")),
                ("dash", Spr("dash")),
                ("attackHoriz1", Spr("attack_horiz_0")),
                ("attackHoriz2", Spr("attack_horiz_1")),
                ("attackUp", Spr("attack_up")),
                ("attackDown", Spr("attack_down")),
                ("hurt", Spr("hurt")),
                ("death", Spr("death_1")));

            serialized = new SerializedObject(visual);
            SerializedProperty run = serialized.FindProperty("run");
            run.arraySize = 8;
            for (int frame = 0; frame < run.arraySize; frame++)
                run.GetArrayElementAtIndex(frame).objectReferenceValue = Spr($"run_{frame}");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            UnityEngine.Object.DestroyImmediate(player);
            return prefab;
        }

        private static CourseCamera CreateCamera(PlayerMotor motor)
        {
            var root = new GameObject("Course Camera") { tag = "MainCamera" };
            root.transform.position = new Vector3(-1f, 3f, -10f);
            var camera = root.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(15, 17, 26, 255);
            camera.orthographic = true;
            camera.orthographicSize = 5.625f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.allowDynamicResolution = false;

            var pixel = root.AddComponent<PixelPerfectCamera>();
            pixel.assetsPPU = 32;
            pixel.refResolutionX = 640;
            pixel.refResolutionY = 360;
            pixel.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
            pixel.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;

            root.AddComponent<AudioListener>();
            var tracker = root.AddComponent<CourseCamera>();
            SetReferences(tracker, ("player", motor));
            return tracker;
        }

        private static (Text objective, Text abilities) CreateHud()
        {
            var root = new GameObject("Course HUD", typeof(Canvas), typeof(CanvasScaler));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = root.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280f, 720f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color ink = new Color32(243, 229, 208, 255);
            Color muted = new Color32(194, 186, 201, 255);
            Color amber = new Color32(229, 172, 105, 255);
            RectTransform header = Panel("Course status", root.transform, new Vector2(0, 1),
                new Vector2(20, -20), new Vector2(356, 112));
            Label("Title", header, font, "ASHBOUND", 25, amber, new Vector2(15, -9), FontStyle.Bold);
            var objective = Label("Objective", header, font, "", 17, ink, new Vector2(15, -44));
            var abilities = Label("Abilities", header, font, "", 14, muted, new Vector2(15, -73));

            RectTransform controls = Panel("Controls", root.transform, new Vector2(0, 0),
                new Vector2(20, 66), new Vector2(458, 46));
            Label("Controls", controls, font, "A / D   Move      SPACE   Jump      SHIFT   Dash      R   Restart",
                15, ink, new Vector2(14, -7));
            return (objective, abilities);
        }

        private static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = node.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = node.GetComponent<Image>();
            image.color = new Color32(18, 19, 28, 231);
            image.raycastTarget = false;
            return rect;
        }

        private static Text Label(string name, RectTransform parent, Font font, string content, int size,
            Color color, Vector2 position, FontStyle style = FontStyle.Normal)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = node.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(parent.sizeDelta.x - 25, 31);
            var text = node.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleLeft;
            text.text = content;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        internal static void AddPlatform(string name, Transform parent, PhysicsMaterial2D physicsMaterial, Material material,
            float left, float right, float top, float depth)
        {
            float width = right - left;
            var platform = AddSprite(name, parent, Spr("stone"), material,
                new Vector2(left + width * 0.5f, top - depth * 0.5f), 0);
            platform.gameObject.layer = TerrainLayer;
            platform.drawMode = SpriteDrawMode.Tiled;
            platform.size = new Vector2(width, depth);
            var box = platform.gameObject.AddComponent<BoxCollider2D>();
            box.size = platform.size;
            box.sharedMaterial = physicsMaterial;

            var cap = AddSprite("Stone cap", platform.transform, Spr("ledge"), material,
                new Vector2(0f, depth * 0.5f - 0.125f), 1);
            cap.drawMode = SpriteDrawMode.Tiled;
            cap.size = new Vector2(width, 0.25f);
        }

        private static SpriteRenderer AddSprite(string name, Transform parent, Sprite sprite, Material material,
            Vector2 position, int order)
        {
            var node = Marker(name, parent, position);
            var renderer = node.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Transform Marker(string name, Transform parent, Vector2 position)
        {
            Transform marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
            return marker;
        }

        private static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}{name}.png");

        private static void SetReferences(UnityEngine.Object target, params (string name, UnityEngine.Object value)[] references)
        {
            var serialized = new SerializedObject(target);
            foreach ((string name, UnityEngine.Object value) in references)
                serialized.FindProperty(name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
