using UnityEngine;

namespace Roomwright.Lite.Demo
{
    /// <summary>
    /// An overview camera that circles a point: drag with the left or right button to turn, scroll to zoom, drag with
    /// the middle button to pan. It turns slowly by itself when left alone.
    /// </summary>
    public class LiteOrbitCamera : MonoBehaviour
    {
        public Vector3 target;
        public float distance = 34f;
        [Range(-180f, 180f)] public float yaw = 35f;
        [Range(5f, 89f)] public float pitch = 24f;
        [Tooltip("Degrees per second when nobody touches the mouse for a few seconds.")]
        public float autoRotate = 3f;
        public float minDistance = 6f, maxDistance = 120f;

        Vector3 goalTarget;
        float goalDistance, goalYaw, goalPitch, idle;
        bool ready;

        /// <summary>When off, the camera ignores the mouse (the demo's panel has it).</summary>
        public bool acceptInput = true;

        void Awake() => Init();

        void Init()
        {
            if (ready) return;
            goalTarget = target; goalDistance = distance; goalYaw = yaw; goalPitch = pitch;
            ready = true;
        }

        /// <summary>Looks at a box from a distance that shows all of it (at once with <paramref name="snap"/>).</summary>
        public void Frame(Bounds b, bool snap)
        {
            Init();
            goalTarget = b.center;
            goalDistance = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 1.15f + 8f, minDistance, maxDistance);
            if (snap) { target = goalTarget; distance = goalDistance; yaw = goalYaw; pitch = goalPitch; Apply(); }
        }

        /// <summary>Puts the camera at a yaw, pitch and distance at once (for screenshots).</summary>
        public void Set(float newYaw, float newPitch, float newDistance)
        {
            Init();
            yaw = goalYaw = newYaw; pitch = goalPitch = newPitch; distance = goalDistance = newDistance; target = goalTarget;
            Apply();
        }

        void LateUpdate()
        {
            var d = acceptInput ? LiteDemoInput.MouseDelta : Vector2.zero;
            bool turning = acceptInput && (LiteDemoInput.MouseHeld(0) || LiteDemoInput.MouseHeld(1)), panning = acceptInput && LiteDemoInput.MouseHeld(2);
            float scroll = acceptInput ? LiteDemoInput.Scroll : 0f;
            if (turning)
            {
                goalYaw += d.x * 0.25f;
                goalPitch = Mathf.Clamp(goalPitch - d.y * 0.2f, 8f, 88f);
            }
            if (panning)
            {
                var right = transform.right; right.y = 0f;
                var fwd = Vector3.Cross(right.normalized, Vector3.up);
                goalTarget -= (right.normalized * d.x - fwd * d.y) * goalDistance * 0.0016f;
            }
            if (Mathf.Abs(scroll) > 0.001f) goalDistance = Mathf.Clamp(goalDistance * Mathf.Pow(0.88f, scroll), minDistance, maxDistance);

            idle = turning || panning || Mathf.Abs(scroll) > 0.001f ? 0f : idle + Time.unscaledDeltaTime;
            if (idle > 4f) goalYaw += autoRotate * Time.unscaledDeltaTime;

            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f);
            target = Vector3.Lerp(target, goalTarget, k);
            distance = Mathf.Lerp(distance, goalDistance, k);
            yaw = Mathf.LerpAngle(yaw, goalYaw, k);
            pitch = Mathf.Lerp(pitch, goalPitch, k);
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target - rot * Vector3.forward * distance, rot);
        }
    }
}
