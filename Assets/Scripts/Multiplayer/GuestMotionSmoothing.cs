// Slides an online guest's copy of a character toward the host's latest position, instead of jumping
// there on every update. Race and Survival players and the Survival monster use it.

using System;
using UnityEngine;

namespace Escape4Now.Multiplayer
{
    [DefaultExecutionOrder(-50)]
    public sealed class GuestMotionSmoothing : MonoBehaviour
    {
        private Vector3 target;
        private float speed;
        private bool hasTarget;
        // Lets the character redraw anything that depends on where it is, like its sorting order.
        private Action moved;

        // Moves a character to the host's position. The first update and long jumps (teleports, respawns)
        // place it straight away. Anything closer slides there over the session's catch-up time.
        public static void MoveTo(Component character, Vector3 position, Action onMoved = null)
        {
            var smoothing = character.GetComponent<GuestMotionSmoothing>();
            if (smoothing == null) smoothing = character.gameObject.AddComponent<GuestMotionSmoothing>();
            smoothing.SetTarget(position, onMoved);
        }

        private void SetTarget(Vector3 position, Action onMoved)
        {
            moved = onMoved;
            var session = LanMultiplayerSession.Instance;
            float catchUp = session != null ? session.GuestCatchUpSeconds : .08f;
            float snapDistance = session != null ? session.GuestSnapDistance : 3f;
            float distance = Vector3.Distance(transform.position, position);
            target = position;
            if (!hasTarget || distance > snapDistance || catchUp <= 0f)
            {
                hasTarget = true;
                speed = 0f;
                Place(position);
                return;
            }
            // Cover the gap in about one catch-up time, so the slide keeps pace with the host's movement.
            speed = distance / catchUp;
        }

        private void LateUpdate()
        {
            if (!hasTarget || transform.position == target) return;
            Place(Vector3.MoveTowards(transform.position, target, speed * Time.unscaledDeltaTime));
        }

        private void Place(Vector3 position)
        {
            transform.position = position;
            moved?.Invoke();
        }

        // A character that stops being a guest copy (back to a local match) gets placed normally again.
        private void OnDisable()
        {
            hasTarget = false;
        }
    }
}
