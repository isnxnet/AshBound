using Ashbound.UI;
using UnityEngine;

namespace Ashbound.Enemies
{
    internal sealed class WardenHud
    {
        private GUIStyle name, phase;
        private static readonly Color Panel = new(0.06f, 0.055f, 0.08f, 0.94f);
        private static readonly Color Brass = new(0.95f, 0.72f, 0.43f);
        private static readonly Color Paper = new(0.91f, 0.86f, 0.79f);

        internal void Draw(WardenBoss boss, float width, float height)
        {
            if (boss == null || boss.State is WardenState.Dormant or WardenState.Stopped ||
                (boss.State == WardenState.Defeated && boss.RewardReady)) return;
            name ??= Label(17, Brass, FontStyle.Bold);
            phase ??= Label(14, Paper, FontStyle.Normal);
            if (boss.State is WardenState.Introduction or WardenState.Defeated)
            {
                var banner = new Rect(width * 0.5f - 265f, height * 0.30f, 530f, 68f);
                AshboundUiChrome.DrawFramedPanel(banner, false, true);
                GUI.Label(new Rect(banner.x, banner.y + 10f, banner.width, 28f),
                    boss.State == WardenState.Defeated ? "The Warden has fallen" : boss.definition.title, name);
                GUI.Label(new Rect(banner.x, banner.y + 39f, banner.width, 21f),
                    boss.State == WardenState.Defeated ? "Forgotten Prison" : WardenDefinition.PhaseTitle(1), phase);
                return;
            }

            float barWidth = Mathf.Min(440f, width - 810f);
            var box = new Rect(width * 0.5f - barWidth * 0.5f, 20f, barWidth, 65f);
            AshboundUiChrome.DrawFramedPanel(box, false, true);
            GUI.Label(new Rect(box.x, box.y + 3f, box.width, 21f), boss.definition.title, name);
            string label = $"{WardenDefinition.PhaseTitle(boss.Phase)}   ·   {boss.Health.Current} / {boss.Health.maximum}";
            GUI.Label(new Rect(box.x, box.y + 24f, box.width, 19f), label, phase);
            var track = new Rect(box.x + 14f, box.y + 49f, box.width - 28f, 8f);
            Fill(track, new Color(0.25f, 0.16f, 0.23f));
            Fill(new Rect(track.x, track.y, track.width * boss.Health.Current / boss.Health.maximum, track.height),
                boss.Phase == 3 ? new Color(1f, 0.49f, 0.24f) : new Color(0.79f, 0.32f, 0.34f));
            Threshold(boss.definition.secondPhase);
            Threshold(boss.definition.thirdPhase);
            void Threshold(float marker) => Fill(new Rect(track.x + track.width * marker - 1f, track.y - 2f, 2f, 12f), Brass);
        }

        private static GUIStyle Label(int size, Color ink, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = size, fontStyle = weight };
            style.normal.textColor = ink;
            return style;
        }

        private static void Fill(Rect area, Color color)
        {
            var original = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = original;
        }
    }
}
