using UnityEngine;
using UnityEngine.InputSystem;

namespace Werewolf.Phase01
{
    public sealed class SeatedView : MonoBehaviour
    {
        [SerializeField] private Transform seatAnchor;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private InputActionAsset observationActions;
        [SerializeField, Range(0.01f, 1f)] private float sensitivity = 0.13f;
        [SerializeField] private float minPitch = -60f;
        [SerializeField] private float maxPitch = 58f;

        private InputAction look;
        private InputAction pointer;
        private bool inputCaptured;
        private bool menuOpen;
        private bool focused = true;
        private bool suppressNextLook;
        private bool sceneTargeting;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public Transform SeatAnchor => seatAnchor;
        public bool InputCaptured => inputCaptured;
        public int CaptureFrame { get; private set; } = -1;
        public Transform CameraTransform => cameraTransform;

        public void SetSceneTargeting(bool enabled)
        {
            sceneTargeting = enabled;
            if (!enabled && Pitch > maxPitch)
                suppressNextLook = true; // Keep the current angle until the next deliberate gesture.
        }

        public void Configure(Transform seat, Transform camera, InputActionAsset actions)
        {
            seatAnchor = seat;
            cameraTransform = camera;
            if (actions != null) observationActions = actions;
        }

        private void Awake()
        {
            if (seatAnchor == null) seatAnchor = transform.root;
            if (cameraTransform == null && GetComponentInChildren<Camera>() != null)
                cameraTransform = GetComponentInChildren<Camera>().transform;
            if (observationActions == null) return;
            var map = observationActions.FindActionMap("Observation", true);
            look = map.FindAction("Look", true);
            pointer = map.FindAction("Pointer", true);
        }

        private void OnEnable()
        {
            observationActions?.Enable();
            if (Application.isPlaying) SetInputCaptured(true);
        }

        private void OnDisable()
        {
            observationActions?.Disable();
            SetInputCaptured(false);
        }

        private void Update()
        {
            if (!inputCaptured && pointer != null && pointer.WasPressedThisFrame()) TryRecapturePointer();
            if (inputCaptured && look != null)
            {
                if (suppressNextLook) suppressNextLook = false;
                else ApplyLook(look.ReadValue<Vector2>());
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            this.focused = focused;
            if (!focused) SetInputCaptured(false);
        }

        public void SetMenuOpen(bool value)
        {
            menuOpen = value;
            if (value) SetInputCaptured(false);
        }

        public bool TryRecapturePointer()
        {
            if (menuOpen || !focused) return false;
            SetInputCaptured(true);
            return true;
        }

        public void ApplyLook(Vector2 delta)
        {
            if (!float.IsFinite(delta.x) || !float.IsFinite(delta.y)) return;
            SetOrientation(Yaw + delta.x * sensitivity, Pitch - delta.y * sensitivity);
        }

        public bool SetOrientation(float yaw, float pitch)
        {
            if (!float.IsFinite(yaw) || !float.IsFinite(pitch)) return false;
            Yaw = yaw;
            var ceiling = sceneTargeting ? 75f : Mathf.Max(maxPitch, Pitch);
            Pitch = Mathf.Clamp(pitch, minPitch, ceiling);
            transform.localRotation = Quaternion.Euler(0f, Mathf.Repeat(Yaw, 360f), 0f);
            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
            return true;
        }

        public void SetInputCaptured(bool captured)
        {
            var wasCaptured = inputCaptured;
            inputCaptured = captured && !menuOpen && focused;
            if (inputCaptured && !wasCaptured) { suppressNextLook = true; CaptureFrame = Time.frameCount; }
            Cursor.lockState = inputCaptured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !inputCaptured;
        }
    }
}
