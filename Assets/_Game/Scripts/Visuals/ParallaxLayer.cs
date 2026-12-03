using Ashbound.Player;
using UnityEngine;

namespace Ashbound.Visuals
{
    /// <summary>
    /// Tracks the active CourseCamera with subtle multi-layer parallax factors.
    /// </summary>
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private CourseCamera cameraRig;
        [SerializeField] private Vector2 parallaxFactor = new(0.15f, 0.08f);
        [SerializeField] private Vector2 anchorPosition;

        public void Configure(CourseCamera rig, Vector2 factor, Vector2 anchor)
        {
            cameraRig = rig;
            parallaxFactor = factor;
            anchorPosition = anchor;
            transform.localPosition = new Vector3(anchor.x, anchor.y, transform.localPosition.z);
        }

        private void LateUpdate()
        {
            if (cameraRig == null) return;
            Vector2 center = cameraRig.Center * UI.GameSession.Settings.parallax;
            transform.localPosition = new Vector3(
                anchorPosition.x + center.x * parallaxFactor.x,
                anchorPosition.y + (center.y - 3.625f) * parallaxFactor.y,
                transform.localPosition.z);
        }
    }
}
