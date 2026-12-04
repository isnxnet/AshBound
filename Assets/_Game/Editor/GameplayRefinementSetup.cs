using System.IO;
using System.Linq;
using Ashbound.Dungeon;
using Ashbound.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashbound.Editor
{
    public static class GameplayRefinementSetup
    {
        [MenuItem("Ashbound/Visual Pipeline/Configure Crouch and Low Passages")]
        public static void Configure()
        {
            const string art = "Assets/_Game/Art/Movement";
            foreach (string file in Directory.GetFiles(art, "crouch_*.png"))
            {
                string path = file.Replace('\\', '/');
                if (path.EndsWith("_n.png")) VisualPipelineUtility.ConfigureNormalMap(path);
                if (path.EndsWith("_e.png")) VisualPipelineUtility.ConfigureAuxTexture(path);
            }
            foreach (string file in Directory.GetFiles(art, "crouch_*.png"))
            {
                string path = file.Replace('\\', '/');
                if (!path.EndsWith("_n.png") && !path.EndsWith("_e.png"))
                    VisualPipelineUtility.ConfigureSprite(path);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Game/Data/AshboundPlayer.controller");
            ConfigureCrouch(controller);
            Passage("01 Intake", -7.6f, 1.5f);
            Passage("09 Hearth", -6.55f, 2.25f);
            AssetDatabase.SaveAssets();
        }

        internal static void ConfigureCrouch(AnimatorController controller)
        {
            var machine = controller.layers[0].stateMachine;
            Bind(MovementVisual.VisualState.Lower, 20, false, "crouch_lower_0", "crouch_lower_1");
            Bind(MovementVisual.VisualState.CrouchIdle, 5, true, "crouch_idle_0", "crouch_idle_1", "crouch_idle_0");
            Bind(MovementVisual.VisualState.Sneak, 10, true,
                "crouch_sneak_0", "crouch_sneak_1", "crouch_sneak_2", "crouch_sneak_3", "crouch_sneak_0");
            Bind(MovementVisual.VisualState.Stand, 20, false, "crouch_lower_1", "crouch_lower_0", "idle");
            EditorUtility.SetDirty(controller);

            void Bind(MovementVisual.VisualState phase, int fps, bool loop, params string[] names)
            {
                string name = phase.ToString();
                string path = $"Assets/_Game/Data/Clips/Player_{name}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, path);
                }
                clip.frameRate = fps;
                var keys = names.Select((frame, i) => new ObjectReferenceKeyframe
                {
                    time = (float)i / fps,
                    value = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/Movement/{frame}.png")
                }).ToArray();
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                var state = machine.states.FirstOrDefault(item => item.state.name == name).state;
                if (state == null)
                {
                    state = machine.AddState(name);
                    var enter = machine.AddAnyStateTransition(state);
                    enter.hasExitTime = false;
                    enter.duration = 0f;
                    enter.canTransitionToSelf = false;
                    enter.AddCondition(AnimatorConditionMode.Equals, (int)phase, "State");
                }
                state.motion = clip;
                EditorUtility.SetDirty(clip);
            }
        }

        private static void Passage(string name, float x, float width)
        {
            var room = AssetDatabase.LoadAssetAtPath<RoomTemplate>($"Assets/_Game/Data/Rooms/{name}.asset");
            if (room.masonry.Any(block => Mathf.Approximately(block.center.x, x))) return;
            room.masonry = room.masonry.Append(new RoomTemplate.Platform
            {
                center = new Vector2(x, 1.31f),
                size = new Vector2(width, .44f)
            }).ToArray();
            EditorUtility.SetDirty(room);
        }
    }
}
