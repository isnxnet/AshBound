using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashbound.Combat
{
    public sealed class CombatRoom : MonoBehaviour
    {
        public CombatHealth player;
        public PrisonGuard[] guards;
        public int Remaining { get; private set; }
        public bool Cleared => Remaining == 0 && player.Alive;
        private bool restarting;
        private void Awake()
        {
            Remaining = guards.Length;
            foreach (var guard in guards)
                guard.GetComponent<CombatHealth>().Died += GuardDied;
        }
        private void GuardDied() => Remaining--;
        private void Update()
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame == true ||
                Gamepad.current?.selectButton.wasPressedThisFrame == true) Restart();
        }
        public void Restart()
        {
            if (restarting) return;
            restarting = true;
            SceneManager.LoadSceneAsync(gameObject.scene.name);
        }
    }
}
