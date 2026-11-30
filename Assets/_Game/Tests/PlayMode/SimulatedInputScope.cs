using System;
using UnityEngine.InputSystem;

namespace Ashbound.Tests
{
    // Route queued test-device events to the player even when the Test Runner has focus.
    internal sealed class SimulatedInputScope : IDisposable
    {
#if UNITY_EDITOR
        private readonly InputSettings.EditorInputBehaviorInPlayMode previousRouting =
            InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
        private readonly InputSettings.BackgroundBehavior previousBackground = InputSystem.settings.backgroundBehavior;

        public SimulatedInputScope()
        {
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        public void Dispose()
        {
            InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = previousRouting;
#endif
        }
    }
}
