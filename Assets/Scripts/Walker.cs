using UnityEngine;
using UnityEngine.InputSystem;

namespace LastDescent
{
    public sealed class Walker : MonoBehaviour
    {
        public Camera View { get; private set; }
        public float MoveScale { get; set; } = 1;
        public float Stamina { get; private set; } = 1;
        CharacterController controller;
        float vertical;
        float pitch;
        float gait;
        bool tired;

        public void Setup(Camera view, Vector3 spawn, float yaw)
        {
            transform.SetPositionAndRotation(spawn,Quaternion.Euler(0,yaw,0));
            gameObject.layer = 2; // Ignore Raycast, so sight rays can begin inside the walker.
            controller = gameObject.AddComponent<CharacterController>();
            controller.center = new Vector3(0,.91f,0);
            controller.height = 1.82f;
            controller.radius = .34f;
            controller.stepOffset = .33f;
            View = view;
            view.transform.SetParent(transform,false);
            view.transform.localPosition = new Vector3(0,1.66f,0);
        }

        public void ReturnTo(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            vertical = 0;
            controller.enabled = true;
        }

        public void AimAt(Vector3 target)
        {
            Vector3 delta = target-View.transform.position;
            Vector3 horizontal = Vector3.ProjectOnPlane(delta,Vector3.up);
            if (horizontal.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(horizontal);
            pitch = -Mathf.Atan2(delta.y,horizontal.magnitude)*Mathf.Rad2Deg;
            View.transform.localRotation = Quaternion.Euler(pitch,0,0);
        }

        public void Walk()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            Vector2 look = (Mouse.current?.delta.ReadValue() ?? Vector2.zero) * (.105f * Expedition.Sensitivity);
            transform.Rotate(Vector3.up,look.x);
            pitch = Mathf.Clamp(pitch + look.y*(Expedition.InvertLook ? 1 : -1),-79,77);
            Vector2 axis = Controls.Move;
            bool grounded = controller.isGrounded;
            if (Stamina >= .25f) tired = false;
            bool running = !tired && keyboard.leftShiftKey.isPressed && axis.y > .1f;
            Stamina = Mathf.Clamp01(Stamina + (running ? -.31f : .21f)*Time.deltaTime);
            if (Stamina <= 0) tired = true;
            if (grounded && vertical < 0) vertical = -2;
            if (grounded && keyboard.spaceKey.wasPressedThisFrame) vertical = 4.4f;
            vertical -= 13f*Time.deltaTime;
            Vector3 horizontal = (transform.right*axis.x + transform.forward*axis.y)*(running ? 7f : 4.5f)*MoveScale;
            controller.Move((horizontal + Vector3.up*vertical)*Time.deltaTime);
            float bob = 0;
            if (grounded && axis.sqrMagnitude > .02f)
            {
                gait += Time.deltaTime*(running ? 14 : 9);
                bob = Mathf.Sin(gait)*.033f;
            }
            View.transform.localPosition = new Vector3(0,1.66f,bob*.2f)+Vector3.up*bob;
            View.transform.localRotation = Quaternion.Euler(pitch,0,bob*-12);
            if (transform.position.y < -3)
            {
                ReturnTo(CrashSite.Spawn);
            }
        }
    }

    public static class Controls
    {
        public static Vector2 Move
        {
            get
            {
                var key = Keyboard.current;
                if (key == null) return Vector2.zero;
                float x = Test(key.dKey.isPressed || key.rightArrowKey.isPressed)
                    - Test(key.aKey.isPressed || key.leftArrowKey.isPressed);
                float y = Test(key.wKey.isPressed || key.upArrowKey.isPressed)
                    - Test(key.sKey.isPressed || key.downArrowKey.isPressed);
                return Vector2.ClampMagnitude(new Vector2(x,y),1);
            }
        }

        static int Test(bool pressed) => pressed ? 1 : 0;
    }
}
