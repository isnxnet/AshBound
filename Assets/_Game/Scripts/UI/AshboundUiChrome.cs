using UnityEngine;

namespace Ashbound.UI
{
    /// <summary>
    /// Shared dark-fantasy panel chrome and hairline metallic borders for OnGUI HUD surfaces.
    /// </summary>
    public static class AshboundUiChrome
    {
        public static readonly Color PanelFill = new(0.062f, 0.058f, 0.088f, 0.96f);
        public static readonly Color IronBorder = new(0.24f, 0.23f, 0.31f, 0.95f);
        public static readonly Color BrassAccent = new(0.91f, 0.68f, 0.38f, 1f);
        public static readonly Color BrassDim = new(0.54f, 0.39f, 0.22f, 0.90f);

        public static void DrawFramedPanel(Rect rect, bool brassLeftBar = false, bool brassTopBar = false)
        {
            Fill(rect, PanelFill);
            // Outer dark ink frame + inner crisp iron bevel
            Fill(new Rect(rect.x, rect.y, rect.width, 1f), IronBorder);
            Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), IronBorder);
            Fill(new Rect(rect.x, rect.y, 1f, rect.height), IronBorder);
            Fill(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), IronBorder);

            if (brassLeftBar)
                Fill(new Rect(rect.x, rect.y, 2f, rect.height), BrassAccent);
            if (brassTopBar)
                Fill(new Rect(rect.x, rect.y, rect.width, 2f), BrassAccent);
        }

        public static void Fill(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
