using UnityEngine;

namespace Ashbound.Player
{
    public sealed class MovementVisual : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private SpriteRenderer view;
        public SpriteRenderer View => view;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite[] run;
        [SerializeField] private Sprite rise;
        [SerializeField] private Sprite fall;
        [SerializeField] private Sprite dash;
        private float runTime;

        private void LateUpdate()
        {
            view.flipX = player.Facing < 0;
            if (player.IsDashing)
                view.sprite = dash;
            else if (!player.IsGrounded)
                view.sprite = player.Velocity.y > 0f ? rise : fall;
            else if (Mathf.Abs(player.Velocity.x) > 0.25f)
            {
                runTime = Mathf.Repeat(runTime + Time.deltaTime * 14f, run.Length);
                view.sprite = run[(int)runTime];
                return;
            }
            else
                view.sprite = idle;

            runTime = 0f;
        }
    }
}
