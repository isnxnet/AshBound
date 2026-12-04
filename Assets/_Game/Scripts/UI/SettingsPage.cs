using System;
using System.Collections.Generic;
using System.Linq;
using Ashbound.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashbound.UI
{
    internal sealed class SettingsPage
    {
        private static readonly string[] Tabs = { "Display", "Graphics", "Audio", "Controls", "Accessibility" };
        private static readonly int[] Limits = { 30, 60, 120, 144, -1 };
        private static readonly FullScreenMode[] Modes = { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed, FullScreenMode.ExclusiveFullScreen };
        private static readonly VisualQualityTier[] Tiers = { VisualQualityTier.Standard, VisualQualityTier.Medium, VisualQualityTier.High, VisualQualityTier.Ultra };
        private static readonly string[] TierNames = { "Low", "Medium", "High", "Ultra" };
        private static readonly GameAction[] Actions = (GameAction[])Enum.GetValues(typeof(GameAction));
        private GamePreferences pending;
        private (int w, int h)[] resolutions;
        private GameAction? capture;
        private int captureAfter;
        private int tab, selected;
        private Vector2 scroll;
        private float displayDeadline;
        private string notice;
        private bool closeRequested;

        public void Open()
        {
            pending = GameSession.Settings.Copy();
            tab = selected = 0;
            displayDeadline = 0;
            notice = null;
            capture = null;
            scroll = default;
            closeRequested = false;
            resolutions = Screen.resolutions.Select(mode => (mode.width, mode.height))
                .Concat(new[] { (960, 540), (1280, 720), (1920, 1080), (2560, 1440), (3840, 2160) })
                .Where(size => size.Item1 >= 640 && size.Item2 >= 360).Distinct().OrderBy(size => size.Item1).ThenBy(size => size.Item2).ToArray();
        }

        public bool Update()
        {
            if (closeRequested) return false;
            if (displayDeadline > 0)
            {
                if (Time.unscaledTime >= displayDeadline || MenuUi.BackPressed) RevertDisplay();
                else if (Keyboard.current?.enterKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true) Apply();
                return true;
            }
            if (capture.HasValue)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true)
                {
                    capture = null;
                    return true;
                }
                if (Time.frameCount <= captureAfter) return true;
                if (Keyboard.current != null)
                    foreach (var key in Keyboard.current.allKeys)
                        if (key.wasPressedThisFrame && key.keyCode is not (Key.Enter or Key.Tab))
                        {
                            Assign("<Keyboard>/" + key.name);
                            return true;
                        }
                var mouse = Mouse.current;
                if (mouse?.leftButton.wasPressedThisFrame == true) Assign("<Mouse>/leftButton");
                else if (mouse?.rightButton.wasPressedThisFrame == true) Assign("<Mouse>/rightButton");
                else if (mouse?.middleButton.wasPressedThisFrame == true) Assign("<Mouse>/middleButton");
                else if (mouse?.forwardButton.wasPressedThisFrame == true) Assign("<Mouse>/forwardButton");
                else if (mouse?.backButton.wasPressedThisFrame == true) Assign("<Mouse>/backButton");
                return true;
            }
            if (MenuUi.BackPressed) return false;
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            int rows = RowCount();
            if (keys?.tabKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true)
                SetTab((tab + 1) % Tabs.Length);
            else if (pad?.leftShoulder.wasPressedThisFrame == true) SetTab((tab + Tabs.Length - 1) % Tabs.Length);
            if (keys?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
                selected = (selected + rows - 1) % rows;
            if (keys?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true)
                selected = (selected + 1) % rows;
            if (tab == 3) scroll.y = Mathf.Clamp(scroll.y, Mathf.Max(0, selected * 33 - 251), selected * 33);
            bool accept = keys?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
            if (keys?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true) Change(selected, -1);
            if (keys?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true) Change(selected, 1);
            if (accept && tab == 3) StartCapture(Actions[selected]);
            if (keys?.f10Key.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true) RequestApply();
            return true;
        }

        public void Draw()
        {
            var bounds = new Rect(274, 108, 732, 506);
            MenuUi.Panel(bounds);
            MenuUi.Heading(new Rect(309, 136, 430, 42), "Settings");
            for (int i = 0; i < Tabs.Length; i++)
            {
                var rect = new Rect(310 + i * 130, 193, 125, 35);
                if (MenuUi.Action(rect, Tabs[i], i != tab)) SetTab(i);
                if (i == tab) AshboundUiChrome.Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), AshboundUiChrome.BrassAccent);
            }
            if (capture.HasValue)
            {
                MenuUi.Body(new Rect(316, 270, 642, 54), $"Assign {GameBindings.Label(capture.Value).ToLowerInvariant()}. Press a key or mouse button.");
                MenuUi.Detail(new Rect(316, 331, 642, 30), "Escape cancels. Existing bindings are swapped if there is a conflict.");
            }
            else if (displayDeadline > 0)
            {
                MenuUi.Body(new Rect(316, 270, 620, 50), $"Keep this display mode? Reverting in {Mathf.CeilToInt(displayDeadline - Time.unscaledTime)} seconds.");
                if (MenuUi.Action(new Rect(317, 334, 145, 36), "Keep changes")) Apply();
                if (MenuUi.Action(new Rect(475, 334, 145, 36), "Revert")) RevertDisplay();
            }
            else
            {
                DrawRows();
                MenuUi.Detail(new Rect(314, 522, 644, 29), notice ?? "Arrow keys adjust values. Tab changes category. F10 applies.");
                if (MenuUi.Action(new Rect(314, 558, 134, 33), "Back")) closeRequested = true;
                if (MenuUi.Action(new Rect(456, 558, 174, 33), "Restore defaults")) pending = new GamePreferences();
                if (MenuUi.Action(new Rect(806, 558, 160, 33), "Apply settings")) RequestApply();
            }
        }

        private void DrawRows()
        {
            if (tab == 3)
            {
                scroll = GUI.BeginScrollView(new Rect(309, 245, 665, 264), scroll, new Rect(0, 0, 642, Actions.Length * 33));
                for (int i = 0; i < Actions.Length; i++)
                {
                    if (i == selected) AshboundUiChrome.Fill(new Rect(1, i * 33, 620, 30), AshboundUiChrome.PanelFill);
                    MenuUi.Body(new Rect(9, i * 33 + 3, 365, 28), GameBindings.Label(Actions[i]));
                    if (MenuUi.Action(new Rect(382, i * 33, 234, 30), GameBindings.Hint(Actions[i], pending.bindings)))
                        StartCapture(Actions[i]);
                }
                GUI.EndScrollView();
                return;
            }

            switch (tab)
            {
                case 0:
                    Row(0, "Resolution", pending.width == 0 ? "Display default" : $"{pending.width} × {pending.height}");
                    Row(1, "Window mode", pending.mode switch
                    {
                        FullScreenMode.Windowed => "Windowed", FullScreenMode.ExclusiveFullScreen => "Exclusive fullscreen",
                        _ => "Borderless fullscreen"
                    });
                    Row(2, "VSync", Toggle(pending.vSync));
                    Row(3, "Frame limit", pending.frameLimit < 0 ? "Unlimited" : pending.frameLimit + " FPS");
                    MenuUi.Detail(new Rect(316, 445, 612, 53),
                        "VSync follows the display’s refresh rate. The frame limit is used when VSync is off.");
                    break;
                case 1:
                    Row(0, "Graphics preset", TierNames[Array.IndexOf(Tiers, pending.graphics)]);
                    MenuUi.Detail(new Rect(316, 300, 596, 136),
                        "Low uses fewer background layers and ambient effects. Medium adds depth with light shadows. " +
                        "High adds more lighting, particles and architectural details. Ultra retains the fullest atmosphere. " +
                        "Enemy warnings remain visible across all presets. Room layouts apply the new preset on entry.");
                    break;
                case 2:
                    pending.master = Slide(0, "Master volume", pending.master, 0, 1);
                    pending.effects = Slide(1, "Sound effects", pending.effects, 0, 1);
                    MenuUi.Detail(new Rect(316, 364, 624, 55), "Music and ambient mixing are reserved for a later audio pass.");
                    break;
                case 4:
                    pending.shake = Slide(0, "Camera shake", pending.shake, 0, 1);
                    pending.parallax = Slide(1, "Background movement", pending.parallax, 0, 1);
                    pending.uiScale = Slide(2, "HUD scale", pending.uiScale, .85f, 1.25f);
                    Row(3, "Reduced flashes", Toggle(pending.reducedFlash));
                    Row(4, "Reduced combat particles", Toggle(pending.reducedParticles));
                    break;
            }
        }

        private void Row(int row, string label, string value)
        {
            int y = 248 + 49 * row;
            if (selected == row) AshboundUiChrome.Fill(new Rect(309, y - 3, 657, 40), AshboundUiChrome.PanelFill);
            MenuUi.Body(new Rect(320, y + 5, 300, 32), label);
            if (MenuUi.Action(new Rect(641, y, 35, 34), "‹")) { selected = row; Change(row, -1); }
            if (MenuUi.Action(new Rect(682, y, 245, 34), value)) { selected = row; Change(row, 1); }
            if (MenuUi.Action(new Rect(933, y, 35, 34), "›")) { selected = row; Change(row, 1); }
        }

        private float Slide(int row, string label, float value, float min, float max)
        {
            int y = 248 + 49 * row;
            if (selected == row) AshboundUiChrome.Fill(new Rect(309, y - 3, 657, 40), AshboundUiChrome.PanelFill);
            MenuUi.Body(new Rect(320, y + 5, 300, 32), label);
            value = MenuUi.Slider(new Rect(647, y + 9, 254, 20), value, min, max);
            MenuUi.Detail(new Rect(916, y + 6, 52, 29), $"{Mathf.RoundToInt(value * 100)}%");
            return value;
        }

        private int RowCount() => tab switch { 0 => 4, 1 => 1, 2 => 2, 3 => Actions.Length, _ => 5 };
        private void SetTab(int value) { tab = value; selected = 0; notice = null; }
        private static string Toggle(bool value) => value ? "On" : "Off";

        private void Change(int row, int step)
        {
            notice = null;
            switch (tab, row)
            {
                case (0, 0):
                    var eligible = pending.mode == FullScreenMode.ExclusiveFullScreen && Screen.resolutions.Length > 0
                        ? Screen.resolutions.Select(size => (size.width, size.height)).Distinct().ToArray() : resolutions;
                    var size = Next(eligible, (pending.width, pending.height), step);
                    pending.width = size.Item1;
                    pending.height = size.Item2;
                    break;
                case (0, 1): pending.mode = Next(Modes, pending.mode, step); break;
                case (0, 2): pending.vSync = !pending.vSync; break;
                case (0, 3): pending.frameLimit = Next(Limits, pending.frameLimit, step); break;
                case (1, 0): pending.graphics = Next(Tiers, pending.graphics, step); break;
                case (2, 0): pending.master = Mathf.Clamp01(pending.master + .05f * step); break;
                case (2, 1): pending.effects = Mathf.Clamp01(pending.effects + .05f * step); break;
                case (4, 0): pending.shake = Mathf.Clamp01(pending.shake + .05f * step); break;
                case (4, 1): pending.parallax = Mathf.Clamp01(pending.parallax + .05f * step); break;
                case (4, 2): pending.uiScale = Mathf.Clamp(pending.uiScale + .05f * step, .85f, 1.25f); break;
                case (4, 3): pending.reducedFlash = !pending.reducedFlash; break;
                case (4, 4): pending.reducedParticles = !pending.reducedParticles; break;
            }
        }

        private static T Next<T>(T[] values, T current, int step)
        {
            int index = Array.IndexOf(values, current);
            return values[(Mathf.Max(0, index) + values.Length + step) % values.Length];
        }

        private void StartCapture(GameAction action)
        {
            capture = action;
            captureAfter = Time.frameCount + 1;
        }

        private void Assign(string path)
        {
            var action = capture.Value;
            capture = null;
            if (GameSession.DeveloperToolsAvailable && path.Equals("<Keyboard>/f6", StringComparison.OrdinalIgnoreCase))
            {
                notice = "F6 is reserved for developer tools.";
                return;
            }
            string previous = GameBindings.PathFor(action, pending.bindings);
            var conflict = Actions.FirstOrDefault(other => other != action && GameBindings.PathFor(other, pending.bindings) == path);
            bool swap = conflict != action && GameBindings.PathFor(conflict, pending.bindings) == path;
            var edits = pending.bindings.Where(item => item.action != action && (!swap || item.action != conflict)).ToList();
            edits.Add(new BindingEdit { action = action, path = path });
            if (swap) edits.Add(new BindingEdit { action = conflict, path = previous });
            pending.bindings = GameBindings.Validate(edits.ToArray());
            notice = swap ? $"Swapped with {GameBindings.Label(conflict).ToLowerInvariant()}." : "Binding updated.";
        }

        private void RequestApply()
        {
            var before = GameSession.Settings;
            if (!Application.isEditor && (pending.width != before.width || pending.height != before.height || pending.mode != before.mode))
            {
                pending.ApplyDisplay();
                displayDeadline = Time.unscaledTime + 12f;
                return;
            }
            Apply();
        }

        private void Apply()
        {
            displayDeadline = 0f;
            if (GameSession.SavePreferences(pending, out string failure)) notice = "Settings saved.";
            else
            {
                GameSession.Settings.ApplyDisplay();
                notice = "Settings could not be saved. " + failure;
            }
        }

        private void RevertDisplay()
        {
            var before = GameSession.Settings;
            before.ApplyDisplay();
            pending.width = before.width;
            pending.height = before.height;
            pending.mode = before.mode;
            displayDeadline = 0;
            notice = "Display mode restored.";
        }
    }
}
