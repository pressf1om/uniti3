using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace LastDescent
{
    public sealed class VrHands : MonoBehaviour
    {
        public bool Active { get; private set; }
        public bool Loading { get; private set; } = true;
        public bool UsePressed { get; private set; }
        public bool DropPressed { get; private set; }
        public Transform Hand { get; private set; }
        public Vector3 HeadPosition => viewCamera.transform.position;
        public string Status { get; private set; } = "Запускаем OpenXR…";
        XRManagerSettings manager;
        Camera viewCamera;
        Transform tracking;
        UnityEngine.CharacterController controller;
        bool trigger;
        bool grip;
        bool turning;
        bool ownsLoader;
        bool startedSubsystems;

        public void Begin(Camera view, SetDesign art, Vector3 position)
        {
            viewCamera = view;
            transform.position = position;
            gameObject.layer = 2;
            controller = gameObject.AddComponent<UnityEngine.CharacterController>();
            controller.center = new Vector3(0,.88f,0);
            controller.height = 1.76f;
            controller.radius = .28f;
            tracking = new GameObject("XR Tracking Origin").transform;
            tracking.SetParent(transform,false);
            Hand = new GameObject("Правый XR-контроллер").transform;
            Hand.SetParent(tracking,false);
            art.Box("Рукоятка",new Vector3(0,-.03f,0),new Vector3(.075f,.1f,.17f),art.Orange,Hand);
            art.Box("Указатель",new Vector3(0,0,.69f),new Vector3(.009f,.009f,1.24f),art.Yellow,Hand);
            Hand.gameObject.SetActive(false);
            StartCoroutine(StartLoader());
        }

        IEnumerator StartLoader()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            manager = XRGeneralSettings.Instance?.Manager;
            if (manager != null)
            {
                if (manager.activeLoader == null)
                {
                    yield return manager.InitializeLoader();
                    ownsLoader = manager.activeLoader != null;
                }
                var loader = manager.activeLoader;
                var display = loader?.GetLoadedSubsystem<XRDisplaySubsystem>();
                if (display != null)
                {
                    manager.StartSubsystems();
                    startedSubsystems = true;
                    float deadline = Time.realtimeSinceStartup+4;
                    while (!display.running && Time.realtimeSinceStartup < deadline)
                        yield return null;
                    if (display.running)
                    {
                        var input = loader.GetLoadedSubsystem<XRInputSubsystem>();
                        if (input != null && !input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor) &&
                            input.GetTrackingOriginMode() == TrackingOriginModeFlags.Device)
                            tracking.localPosition = Vector3.up*1.65f;
                        Active = true;
                        Status = "OpenXR · правый курок: взять / установить · хват: отпустить";
                        viewCamera.transform.SetParent(tracking,false);
                        viewCamera.stereoTargetEye = StereoTargetEyeMask.Both;
                        Hand.gameObject.SetActive(true);
                    }
                }
                if (!Active) ReleaseLoader();
            }
#else
            yield return null;
#endif
            if (!Active) Status = "Тренировка без шлема · управление мышью и клавиатурой";
            Loading = false;
        }

        public void Track(bool allowInput)
        {
            if (!Active) return;
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            float originHeight = tracking.localPosition.y;
            ApplyPose(head,viewCamera.transform,new Vector3(0,1.65f-originHeight,0));
            ApplyPose(right,Hand,new Vector3(.28f,1.25f-originHeight,.44f));
            UsePressed = DropPressed = false;
            if (!allowInput) return;
            left.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 move);
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward,Vector3.up).normalized;
            Vector3 rightward = Vector3.Cross(Vector3.up,forward);
            controller.Move((forward*move.y+rightward*move.x)*Time.deltaTime*2.25f + Vector3.down*Time.deltaTime);
            right.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 turn);
            bool wantsTurn = Mathf.Abs(turn.x) > .7f;
            if (wantsTurn && !turning)
                transform.RotateAround(viewCamera.transform.position,Vector3.up,Mathf.Sign(turn.x)*30);
            turning = wantsTurn;
            if (!right.TryGetFeatureValue(CommonUsages.triggerButton,out bool pressed))
                right.TryGetFeatureValue(CommonUsages.primaryButton,out pressed);
            right.TryGetFeatureValue(CommonUsages.gripButton,out bool grabbed);
            UsePressed = pressed && !trigger;
            DropPressed = grabbed && !grip;
            trigger = pressed;
            grip = grabbed;
        }

        static void ApplyPose(InputDevice device, Transform pivot, Vector3 fallback)
        {
            pivot.localPosition = device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 position)
                ? position : fallback;
            pivot.localRotation = device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rotation)
                ? rotation : Quaternion.identity;
        }

        void ReleaseLoader()
        {
            if (manager == null) return;
            if (startedSubsystems) manager.StopSubsystems();
            if (ownsLoader) manager.DeinitializeLoader();
            startedSubsystems = ownsLoader = false;
        }

        void OnDestroy() => ReleaseLoader();
    }
}
