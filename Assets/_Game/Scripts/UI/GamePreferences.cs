using System;
using System.Linq;
using Ashbound.Visuals;
using UnityEngine;

namespace Ashbound.UI
{
    [Serializable]
    public sealed class GamePreferences
    {
        public int schema = 1;
        public int width, height;
        public FullScreenMode mode = FullScreenMode.FullScreenWindow;
        public bool vSync = true;
        public int frameLimit = 60;
        public VisualQualityTier graphics = VisualQualityTier.High;
        public float master = 1f, effects = 1f, music = 0.8f, ambient = 0.8f;
        public float shake = 1f, parallax = 1f, uiScale = 1f;
        public bool reducedFlash, reducedParticles;
        public BindingEdit[] bindings = Array.Empty<BindingEdit>();

        public GamePreferences Copy() => JsonUtility.FromJson<GamePreferences>(JsonUtility.ToJson(this));

        public GamePreferences Sanitize()
        {
            if (width < 640 || height < 360 || width > 7680 || height > 4320) width = height = 0;
            if (mode is not (FullScreenMode.Windowed or FullScreenMode.FullScreenWindow or FullScreenMode.ExclusiveFullScreen))
                mode = FullScreenMode.FullScreenWindow;
            if (frameLimit is not (-1 or 30 or 60 or 120 or 144)) frameLimit = 60;
            if (!Enum.IsDefined(typeof(VisualQualityTier), graphics)) graphics = VisualQualityTier.High;
            master = Range(master, 0, 1, 1);
            effects = Range(effects, 0, 1, 1);
            music = Range(music, 0, 1, .8f);
            ambient = Range(ambient, 0, 1, .8f);
            shake = Range(shake, 0, 1, 1);
            parallax = Range(parallax, 0, 1, 1);
            uiScale = Range(uiScale, .85f, 1.25f, 1);
            bindings = GameBindings.Validate(bindings);
            return this;
        }

        public void Apply(bool display = true)
        {
            AudioListener.volume = master;
            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Application.targetFrameRate = frameLimit;
            GameBindings.Apply(bindings);
            if (display) ApplyDisplay();
        }

        public void ApplyDisplay()
        {
            if (Application.isEditor) return;
            int w = width > 0 ? width : Screen.currentResolution.width;
            int h = height > 0 ? height : Screen.currentResolution.height;
            if (mode == FullScreenMode.ExclusiveFullScreen &&
                !Screen.resolutions.Any(size => size.width == w && size.height == h))
            {
                w = Screen.currentResolution.width;
                h = Screen.currentResolution.height;
            }
            Screen.SetResolution(w, h, mode);
        }

        private static float Range(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }
}
