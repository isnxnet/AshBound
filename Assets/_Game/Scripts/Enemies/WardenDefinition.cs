using System;
using UnityEngine;

namespace Ashbound.Enemies
{
    public enum WardenMove { Hammer, Rupture, Charge, Leap, Chain, Collapse }
    public enum WardenState { Dormant, Introduction, Positioning, Telegraph, Executing, Recovery, Transition, Defeated, Stopped }

    [Serializable]
    public sealed class WardenAttack
    {
        public WardenMove move;
        public string title;
        public EnemyAttack field;
        [Range(1, 3)] public int phase = 1;
        [Min(0.1f)] public float weight = 1f;
        [Min(0)] public float minDistance, maxDistance, maxHeight = 5f;
        [Min(0)] public float travel, arcHeight;
    }

    [CreateAssetMenu(menuName = "Ashbound/Warden")]
    public sealed class WardenDefinition : ScriptableObject
    {
        public string title = "The Warden, Guardian of the Forgotten Prison";
        public WardenBoss prefab;
        public WardenAttack[] attacks;
        public Vector2 spawn;
        public Sprite chamber, gate, cache, openCache;
        public Sprite idle, stride, brace, awaken, landing, defeated;
        public AudioClip arrival, phaseCue, defeatCue, music;
        [Range(0, 1)] public float secondPhase = 0.65f, thirdPhase = 0.30f;
        [Min(0)] public float intro = 2.65f, repeatIntro = 0.9f, phasePause = 0.85f, defeatPause = 1.2f;
        [Min(0)] public float minPositioning = 0.24f, speed = 3.55f, edgeMargin = 1.6f;
        [Range(0, 1)] public float frostResistance = 0.55f;
        public static string PhaseTitle(int phase) => phase switch
        {
            1 => "The Jailer’s Judgment",
            2 => "Broken Shackles",
            _ => "The Last Execution"
        };
    }
}
