using UnityEngine;
using IronFront.Core;

namespace IronFront.Player
{
    /// <summary>
    /// Smooth third-person camera with independent look, aim zoom (Toggle),
    /// recoil shake and wall-collision pull-in. No external camera package
    /// required, so the project builds anywhere.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        [Header("Target")]
        public Transform target;
        public Vector3 aimOffset = new Vector3(0.4f, 1.6f, 0f);

        [Header("Orbit")]
        public float distance = 4.2f;
        public float aimDistance = 1.6f;
        public float height = 1.8f;
        public float sensitivity = 2.2f;
        public float minPitch = -55f;
        public float maxPitch = 70f;

        [Header("Zoom (Toggle)")]
        public bool zoomed;
        public float zoomFov = 35f;
        public float normalFov = 60f;

        float _yaw;
        float _pitch = 15f;
        float _recoil;
        Camera _cam;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            if (target == null && transform.parent != null && transform.parent.GetComponent<PlayerController>() != null)
                target = transform.parent;
            if (target == null) target = transform;
            // Start behind the player, not inside it.
            _yaw = target.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (target == null) return;
            // While the player drives, the vehicle camera owns the view.
            if (Core.GameRefs.CurrentVehicle != null) return;
            HandleLook();
            HandleZoomToggle();
            UpdateTransform();
        }

        void HandleLook()
        {
            Vector2 look = Vector2.zero;
            var input = IronFrontInput.Instance;
            if (input != null && input.Look != null) look = input.Look.ReadValue<Vector2>();
            // Touch look area writes into the player controller's ExternalLook.
            var pc = target.GetComponent<PlayerController>();
            if (pc != null && pc.ExternalLook.sqrMagnitude > 0.01f)
            {
                look = pc.ExternalLook * 60f;
                pc.ExternalLook = Vector2.zero;
            }
            float sens = sensitivity * SaveSystem.SaveSystem.Data.cameraSensitivity;
            _yaw += look.x * sens * 0.15f;
            _pitch = Mathf.Clamp(_pitch - look.y * sens * 0.15f, minPitch, maxPitch);
        }

        void HandleZoomToggle()
        {
            var input = IronFrontInput.Instance;
            // Toggle: first press ON, second press OFF. Never cancels on release.
            if (input != null && input.Zoom != null && input.Zoom.WasPressedThisFrame()) zoomed = !zoomed;
        }

        public void ToggleZoom() => zoomed = !zoomed;
        public void SetZoom(bool value) => zoomed = value;

        public void AddRecoil(float amount) => _recoil = Mathf.Min(1f, _recoil + amount);

        void UpdateTransform()
        {
            bool aiming = target.GetComponent<PlayerController>()?.IsAiming == true;
            float dist = zoomed || aiming ? aimDistance : distance;
            float fovTarget = zoomed ? zoomFov : normalFov;
            if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, fovTarget, Time.deltaTime * 10f);

            _recoil = Mathf.Lerp(_recoil, 0f, Time.deltaTime * 6f);
            float pitch = _pitch + _recoil * 4f;

            Quaternion rot = Quaternion.Euler(pitch, _yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * height + target.right * aimOffset.x;
            Vector3 desired = pivot - rot * Vector3.forward * dist;

            // Wall pull-in: never let the camera clip through buildings.
            if (Physics.Raycast(pivot, (desired - pivot).normalized, out RaycastHit hit, dist))
                desired = pivot + (desired - pivot).normalized * Mathf.Max(0.3f, hit.distance - 0.2f);

            transform.position = desired;
            transform.rotation = Quaternion.LookRotation(pivot - desired, Vector3.up);
        }
    }
}
