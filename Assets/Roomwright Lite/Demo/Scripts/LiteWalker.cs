using UnityEngine;

namespace Roomwright.Lite.Demo
{
    /// <summary>A first-person walker to look around inside: WASD to move, the mouse to look, Shift to hurry.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class LiteWalker : MonoBehaviour
    {
        public Transform head;
        public float walkSpeed = 2.6f, runSpeed = 5.5f;
        [Tooltip("Degrees per pixel of mouse movement.")]
        public float lookSpeed = 0.1f;

        CharacterController body;
        float yaw, pitch, fall;

        void Awake() => body = GetComponent<CharacterController>();

        /// <summary>Puts the walker at a pose (feet on the ground), looking along it.</summary>
        public void Place(Pose pose)
        {
            if (body == null) body = GetComponent<CharacterController>();
            body.enabled = false;
            yaw = pose.rotation.eulerAngles.y;
            pitch = 0f;
            fall = 0f;
            transform.SetPositionAndRotation(pose.position + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
            if (head != null) head.localRotation = Quaternion.identity;
            body.enabled = true;
        }

        /// <summary>Tilts the view up or down (degrees; for screenshots).</summary>
        public void Look(float newPitch)
        {
            pitch = Mathf.Clamp(newPitch, -85f, 85f);
            if (head != null) head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void OnEnable() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        void Update()
        {
            var d = LiteDemoInput.MouseDelta;
            yaw += d.x * lookSpeed;
            pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -85f, 85f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            var input = new Vector3((LiteDemoInput.Held(LiteDemoKey.D) ? 1 : 0) - (LiteDemoInput.Held(LiteDemoKey.A) ? 1 : 0), 0f, (LiteDemoInput.Held(LiteDemoKey.W) ? 1 : 0) - (LiteDemoInput.Held(LiteDemoKey.S) ? 1 : 0));
            var move = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * (LiteDemoInput.Held(LiteDemoKey.Shift) ? runSpeed : walkSpeed);
            fall = body.isGrounded ? -1f : fall - 9.81f * Time.deltaTime;
            move.y = fall;
            body.Move(move * Time.deltaTime);
        }
    }
}
