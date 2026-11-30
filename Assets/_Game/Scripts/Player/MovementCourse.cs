using UnityEngine;
using UnityEngine.UI;

namespace Ashbound.Player
{
    public sealed class MovementCourse : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private CourseCamera followCamera;
        [SerializeField] private Transform start;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform exit;
        [SerializeField] private Text objective;
        [SerializeField] private Text abilities;
        [SerializeField] private float fallLimit = -4f;
        private Transform respawn;
        private bool completed;

        private void Awake()
        {
            respawn = start;
            RefreshObjective();
        }

        private void LateUpdate()
        {
            Vector2 position = player.transform.position;
            if (position.y < fallLimit)
            {
                Respawn();
                return;
            }

            if (respawn == start && Reached(position, checkpoint))
            {
                respawn = checkpoint;
                RefreshObjective();
            }

            if (!completed && Reached(position, exit))
            {
                completed = true;
                RefreshObjective();
            }

            string dashStatus = player.CanDash ? "READY" : "SPENT";
            string jumpStatus = player.CanAirJump ? "READY" : "SPENT";
            abilities.text = $"AIR JUMP  {jumpStatus}     DASH  {dashStatus}";
        }

        public void Restart()
        {
            completed = false;
            respawn = start;
            Respawn();
            RefreshObjective();
        }

        private void Respawn()
        {
            player.ResetAt(respawn.position);
            followCamera.Snap();
        }

        private void RefreshObjective()
        {
            if (completed)
                objective.text = "Course complete";
            else if (respawn == checkpoint)
                objective.text = "Cross the breach and reach the gate";
            else
                objective.text = "Climb to the checkpoint";
        }

        private static bool Reached(Vector2 position, Transform marker)
        {
            Vector2 delta = position - (Vector2)marker.position;
            return Mathf.Abs(delta.x) < 0.65f && Mathf.Abs(delta.y) < 0.7f;
        }
    }
}
