using Ashbound.Dungeon;
using Ashbound.Player;
using Ashbound.Sanctuary;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashbound.UI
{
    [DefaultExecutionOrder(-650)]
    public sealed class GameOverlay : MonoBehaviour
    {
        private static GameOverlay instance;
        private enum Page { Pause, Settings, Equipment, Controls, Abandon }
        private readonly MenuUi ui = new();
        private readonly SettingsPage settings = new();
        private Page page;
        private DungeonRun run;
        private SanctuaryHall hall;
        private string notice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => instance = null;

        internal static void Install()
        {
            if (instance != null) return;
            instance = new GameObject("Ashbound application menus").AddComponent<GameOverlay>();
            DontDestroyOnLoad(instance.gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.wantsToQuit += BeforeQuit;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.wantsToQuit -= BeforeQuit;
            GamePause.Close();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GamePause.Close();
            run = FindAnyObjectByType<DungeonRun>();
            hall = FindAnyObjectByType<SanctuaryHall>();
        }

        private bool BeforeQuit()
        {
            if (run != null && run.SaveBlockReason == null) run.SaveCheckpoint(out _);
            return true;
        }

        private void Update()
        {
            if (run == null && hall == null) return;
            bool pause = GameBindings.Pressed(GameAction.Pause) || Gamepad.current?.startButton.wasPressedThisFrame == true;
            if (!GamePause.Active)
            {
                if (!pause || GamePause.BlockGameplay || (run != null && (run.Graph == null || run.Ended || run.Transitioning || run.StationOpen ||
                    run.GetComponent<DungeonHud>()?.RelicPanelOpen == true)) ||
                    (hall != null && (!hall.Ready || hall.Panel != SanctuaryHall.StationPanel.None))) return;
                GamePause.Open();
                Show(Page.Pause);
                var player = run != null ? run.player : hall.player;
                player.GetComponent<PlayerMotor>().ClearInput();
                return;
            }
            if (page == Page.Settings)
            {
                if (!settings.Update()) Show(Page.Pause);
                return;
            }
            if (pause || MenuUi.BackPressed)
            {
                if (page == Page.Pause) GamePause.Close();
                else Show(Page.Pause);
                return;
            }
            if (ui.Navigate(page == Page.Pause ? 7 : page == Page.Abandon ? 2 : 1)) Activate(ui.Index);
        }

        private void OnGUI()
        {
            if (!GamePause.Active) return;
            ui.Begin();
            AshboundUiChrome.Fill(new Rect(0, 0, 1280, 720), new Color(.015f, .016f, .033f, .74f));
            if (page == Page.Settings) settings.Draw();
            else if (page == Page.Pause) DrawPause();
            else if (page == Page.Abandon) DrawAbandon();
            else DrawInspection();
            ui.End();
        }

        private void DrawPause()
        {
            string saveBlock = run?.SaveBlockReason;
            MenuUi.Panel(new Rect(381, 118, 518, 482));
            MenuUi.Heading(new Rect(418, 149, 428, 45), "Paused");
            float y = 208;
            if (Choice("Resume", 0)) Activate(0);
            if (Choice("Settings", 1)) Activate(1);
            if (Choice("Inspect equipment and relics", 2)) Activate(2);
            if (Choice("Controls", 3)) Activate(3);
            if (Choice("Save and Quit", 4, run == null || saveBlock == null)) Activate(4);
            if (Choice(run == null ? "Return to Main Menu" : "Suspend to Main Menu", 5, run == null || saveBlock == null)) Activate(5);
            if (Choice("Abandon run", 6, run != null)) Activate(6);
            MenuUi.Detail(new Rect(420, 549, 437, 40), notice ?? saveBlock ?? "");

            bool Choice(string label, int index, bool enabled = true)
            {
                var rect = new Rect(414, y, 449, 43);
                y += 46;
                return ui.Choice(rect, label, index, enabled);
            }
        }

        private void Activate(int choice)
        {
            if (page != Page.Pause)
            {
                if (page == Page.Abandon && choice == 1 && run != null) run.GoToTitle(true, out notice);
                else Show(Page.Pause);
                return;
            }
            switch (choice)
            {
                case 0: GamePause.Close(); break;
                case 1: settings.Open(); Show(Page.Settings); break;
                case 2: Show(Page.Equipment); break;
                case 3: Show(Page.Controls); break;
                case 4:
                    if (run == null || run.SaveCheckpoint(out notice)) Quit();
                    break;
                case 5:
                    if (run == null) { GamePause.Close(); SceneManager.LoadSceneAsync("MainMenu"); }
                    else run.GoToTitle(false, out notice);
                    break;
                case 6 when run != null: Show(Page.Abandon); break;
            }
        }

        private void DrawAbandon()
        {
            MenuUi.Panel(new Rect(347, 255, 586, 217));
            MenuUi.Heading(new Rect(378, 280, 505, 47), "Abandon this run?");
            MenuUi.Body(new Rect(379, 338, 505, 40), notice ?? "The suspended checkpoint for this run will be closed.");
            if (ui.Choice(new Rect(378, 397, 232, 42), "Back", 0)) Show(Page.Pause);
            if (ui.Choice(new Rect(625, 397, 266, 42), "Abandon to title", 1) && run != null) run.GoToTitle(true, out notice);
        }

        private void DrawInspection()
        {
            MenuUi.Panel(new Rect(316, 105, 648, 515));
            MenuUi.Heading(new Rect(352, 131, 560, 49), page == Page.Controls ? "Controls" : "Equipment and relics");
            if (page == Page.Controls)
            {
                var actions = (GameAction[])System.Enum.GetValues(typeof(GameAction));
                for (int i = 0; i < actions.Length; i++)
                    MenuUi.Body(new Rect(353 + (i / 8) * 294, 201 + (i % 8) * 36, 281, 31),
                        $"{GameBindings.Label(actions[i])}  ·  {GameBindings.Hint(actions[i])}");
            }
            else
            {
                var first = run == null ? hall.Loadout.Weapon : run.Equipment.GetSlot(0);
                var second = run?.Equipment.GetSlot(1);
                MenuUi.Body(new Rect(356, 201, 569, 41), $"{first.DisplayName}   /   {second?.DisplayName ?? "Empty slot"}");
                var relics = run?.Relics.Items;
                if (relics == null || relics.Count == 0)
                    MenuUi.Detail(new Rect(356, 260, 574, 32), "No relics bound.");
                else
                    for (int i = 0; i < relics.Count; i++)
                    {
                        var slot = relics[i];
                        SpritePreview.Draw(slot.Definition.icon, new Rect(354, 250 + i * 34, 26, 26));
                        MenuUi.Body(new Rect(394, 249 + i * 34, 508, 30),
                            slot.Definition.title + (slot.IsUpgraded ? "  +" : ""));
                    }
            }
            if (ui.Choice(new Rect(350, 566, 174, 35), "Back", 0)) Show(Page.Pause);
        }

        private void Show(Page value) { page = value; notice = null; ui.ResetFocus(); }

        internal static void Quit()
        {
            GamePause.Close();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
