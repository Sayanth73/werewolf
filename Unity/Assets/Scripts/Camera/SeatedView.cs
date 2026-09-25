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
        [SerializeField] private float maxPitch = 80f;

        private InputAction look;
        private InputAction pointer;
        private InputAction escape;
        private bool inputCaptured;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public Transform SeatAnchor => seatAnchor;
        public bool InputCaptured => inputCaptured;

        public void Configure(Transform seat, Transform camera, InputActionAsset actions)
        {
            seatAnchor = seat;
            cameraTransform = camera;
            observationActions = actions;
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
            escape = map.FindAction("Escape", true);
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
            if (escape != null && escape.WasPressedThisFrame()) SetInputCaptured(false);
            else if (!inputCaptured && pointer != null && pointer.WasPressedThisFrame()) SetInputCaptured(true);
            if (inputCaptured && look != null) ApplyLook(look.ReadValue<Vector2>());
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SetInputCaptured(false);
        }

        public void ApplyLook(Vector2 delta)
        {
            Yaw += delta.x * sensitivity;
            Pitch = Mathf.Clamp(Pitch - delta.y * sensitivity, minPitch, maxPitch);
            transform.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
        }

        public void SetInputCaptured(bool captured)
        {
            inputCaptured = captured;
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
