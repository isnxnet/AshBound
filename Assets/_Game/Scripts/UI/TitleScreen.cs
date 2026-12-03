using Ashbound.Sanctuary;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashbound.UI
{
    public sealed class TitleScreen : MonoBehaviour
    {
        public ApplicationCatalog catalog;
        public Sprite cavern, arches, masonry, hero, chain, ledge, sconce;
        public Sprite[] flames;
        private enum Page { Home, Settings, Credits, ConfirmNew, ConfirmExit }
        private readonly MenuUi ui = new();
        private readonly SettingsPage settings = new();
        private Page page;
        private bool resumable, loading;
        private string notice;
        private Texture2D shade;

        private void Start()
        {
            GameSession.Open(catalog);
            Time.timeScale = 1f;
            var save = GameSession.ReadCheckpoint();
            resumable = save != null;
            notice = GameSession.LoadIssue;
            if (save != null) notice = $"Suspended at {catalog.world.Code(save.level)}";
            GameOverlay.Install();
            shade = MakeShade();
            ui.ResetFocus(resumable ? 0 : 1);
        }

        private void OnDestroy() { if (shade != null) Destroy(shade); }

        private void Update()
        {
            if (loading) return;
            if (page == Page.Settings)
            {
                if (!settings.Update()) Show(Page.Home);
                return;
            }
            if (page != Page.Home && MenuUi.BackPressed) { Show(Page.Home); return; }
            if (ui.Navigate(page == Page.Home ? 5 : page == Page.Credits ? 1 : 2)) Activate(ui.Index);
        }

        private void OnGUI()
        {
            if (shade == null) return;
            ui.Begin();
            DrawBackdrop(Time.unscaledTime);
            if (page is Page.Home or Page.ConfirmNew or Page.ConfirmExit)
            {
                MenuUi.Wordmark(new Rect(95, 139, 600, 103), "ASHBOUND");
                AshboundUiChrome.Fill(new Rect(102, 236, 279, 2), AshboundUiChrome.BrassDim);
            }
            MenuUi.Detail(new Rect(105, 673, 130, 31), "Version 0.1");

            switch (page)
            {
                case Page.Home: DrawHome(); break;
                case Page.Settings: settings.Draw(); break;
                case Page.Credits: DrawCredits(); break;
                case Page.ConfirmNew: Confirm("Abandon the suspended run?", "New Game opens Sanctuary Hall and replaces the suspended run.", "New Game", StartNew); break;
                case Page.ConfirmExit: Confirm("Exit Ashbound?", "Your current settings and suspended run are kept.", "Exit Game", GameOverlay.Quit); break;
            }
            ui.End();
        }

        private void DrawHome()
        {
            if (loading) { MenuUi.Detail(new Rect(107, 303, 248, 36), "Entering the prison…"); return; }
            if (ui.Choice(new Rect(101, 280, 292, 48), "Continue", 0, resumable)) Activate(0);
            if (ui.Choice(new Rect(101, 334, 292, 48), "New Game", 1)) Activate(1);
            if (ui.Choice(new Rect(101, 388, 292, 48), "Settings", 2)) Activate(2);
            if (ui.Choice(new Rect(101, 442, 292, 48), "Credits", 3)) Activate(3);
            if (ui.Choice(new Rect(101, 496, 292, 48), "Exit Game", 4)) Activate(4);
            if (!string.IsNullOrEmpty(notice)) MenuUi.Detail(new Rect(105, 572, 358, 68), notice);
        }

        private void Activate(int choice)
        {
            if (page != Page.Home)
            {
                if (choice == 0 || page == Page.Credits) Show(Page.Home);
                else if (page == Page.ConfirmNew) StartNew();
                else if (page == Page.ConfirmExit) GameOverlay.Quit();
                return;
            }
            switch (choice)
            {
                case 0 when resumable:
                    if (GameSession.QueueContinue()) Open("DungeonRun");
                    else { resumable = false; notice = GameSession.LoadIssue; }
                    break;
                case 1:
                    if (resumable) Show(Page.ConfirmNew);
                    else StartNew();
                    break;
                case 2:
                    settings.Open();
                    Show(Page.Settings);
                    break;
                case 3: Show(Page.Credits); break;
                case 4: Show(Page.ConfirmExit); break;
            }
        }

        private void DrawCredits()
        {
            MenuUi.Panel(new Rect(376, 219, 760, 375));
            MenuUi.Heading(new Rect(411, 250, 525, 45), "Credits");
            MenuUi.Body(new Rect(411, 312, 660, 197),
                "Creative direction · Ashbound project owner\n" +
                "Development and original pixel art · Ashbound, Codex and Antigravity\n\n" +
                "Built with Unity 6, URP 2D and Unity Input System.\n" +
                "Editable artwork assembled with Aseprite.\n" +
                "Artwork and package attribution are documented with the project.");
            if (ui.Choice(new Rect(409, 522, 158, 38), "Back", 0)) Show(Page.Home);
        }

        private void Confirm(string title, string body, string action, System.Action confirm)
        {
            MenuUi.Panel(new Rect(340, 261, 600, 238));
            MenuUi.Heading(new Rect(372, 287, 537, 45), title);
            MenuUi.Body(new Rect(373, 349, 526, 56), body);
            if (ui.Choice(new Rect(371, 426, 234, 41), "Back", 0)) Show(Page.Home);
            if (ui.Choice(new Rect(622, 426, 275, 41), action, 1)) confirm();
        }

        private void StartNew()
        {
            if ((resumable || GameSession.LoadIssue != null) && !GameSession.CloseCheckpoint(null, out string failure))
            {
                notice = failure;
                Show(Page.Home);
                return;
            }
            Open(SanctuaryHall.SceneName);
        }

        private void Open(string scene)
        {
            if (loading) return;
            loading = true;
            SceneManager.LoadSceneAsync(scene);
        }

        private void Show(Page next)
        {
            page = next;
            ui.ResetFocus(next == Page.Home && !resumable ? 1 : 0);
        }

        private void DrawBackdrop(float time)
        {
            float drift = Mathf.Sin(time * .12f) * 11f * GameSession.Settings.parallax;
            var full = new Rect(0, 0, 1280, 720);
            AshboundUiChrome.Fill(full, new Color(.038f, .041f, .074f));
            Layer(cavern, new Rect(-100 + drift * .5f, -40, 1560, 800), new Color(.56f, .58f, .76f));
            Layer(arches, new Rect(40 + drift, -36, 1390, 756), new Color(.72f, .71f, .84f));
            Layer(masonry, new Rect(490 + drift * 1.2f, 473, 850, 250), new Color(.74f, .70f, .77f));
            Layer(chain, new Rect(758 + drift * .35f, -60, 35, 359), new Color(.46f, .46f, .59f));
            Layer(chain, new Rect(1155 - drift * .25f, -26, 39, 399), new Color(.66f, .62f, .62f));
            for (int x = 595; x < 1280; x += 96)
                Layer(ledge, new Rect(x, 604, 96, 37), new Color(.76f, .72f, .74f));
            Layer(hero, new Rect(774, 321, 290, 290), Color.white);
            if (flames != null && flames.Length > 0)
            {
                Layer(sconce, new Rect(724, 394, 46, 59), new Color(.73f, .68f, .70f));
                Layer(sconce, new Rect(1110, 372, 43, 55), new Color(.62f, .59f, .68f));
                var flame = flames[(int)(time * 6f) % flames.Length];
                Layer(flame, new Rect(719, 358, 57, 66), new Color(1f, .85f, .63f));
                Layer(flames[(int)(time * 5.4f + 2f) % flames.Length], new Rect(1107, 335, 49, 60), new Color(1f, .84f, .62f));
            }
            GUI.DrawTexture(full, shade);
        }

        private static void Layer(Sprite sprite, Rect rect, Color tint)
        {
            if (sprite == null) return;
            Color previous = GUI.color;
            GUI.color = tint;
            var pixels = sprite.textureRect;
            var uv = new Rect(pixels.x / sprite.texture.width, pixels.y / sprite.texture.height,
                pixels.width / sprite.texture.width, pixels.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(rect, sprite.texture, uv, true);
            GUI.color = previous;
        }

        private static Texture2D MakeShade()
        {
            var texture = new Texture2D(48, 24, TextureFormat.RGBA32, false) { name = "Title lighting falloff", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < texture.height; y++)
            for (int x = 0; x < texture.width; x++)
            {
                float u = x / 47f, v = y / 23f;
                float ink = Mathf.Max(.92f * (1 - Mathf.SmoothStep(0f, 1f, (u - .26f) / .5f)),
                    Mathf.Pow(Mathf.Abs(v - .51f) * 1.85f, 3f) * .72f);
                texture.SetPixel(x, y, new Color(.033f, .030f, .057f, ink));
            }
            texture.Apply(false, true);
            return texture;
        }
    }
}
