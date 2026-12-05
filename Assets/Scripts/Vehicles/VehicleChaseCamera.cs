using UnityEngine;

namespace IronFront.Vehicles
{
    /// <summary>
    /// Simple chase camera for a driven vehicle: follows behind and above,
    /// with look-around from the touch drag area. Disabled while walking.
    /// </summary>
    public class VehicleChaseCamera : MonoBehaviour
    {
        public VehicleController vehicle;
        public float distance = 9f;
        public float height = 4f;
        public float followSpeed = 6f;

        Camera _cam;
        float _yaw;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        void OnEnable() => _yaw = transform.eulerAngles.y;

        void LateUpdate()
        {
            if (vehicle == null) return;

            // Drag look (touch) from the player look area.
            Vector2 look = Vector2.zero;
            var input = Core.IronFrontInput.Instance;
            if (input != null && input.Look != null) look = input.Look.ReadValue<Vector2>();
            var pc = vehicle.Driver != null ? vehicle.Driver.GetComponent<Player.PlayerController>() : null;
            if (pc != null && pc.ExternalLook.sqrMagnitude > 0.01f)
            {
                look = pc.ExternalLook * 40f;
                pc.ExternalLook = Vector2.zero;
            }
            _yaw += look.x * 0.12f;

            Quaternion rot = Quaternion.Euler(18f, _yaw, 0f);
            Vector3 desired = vehicle.transform.position - rot * Vector3.forward * distance + Vector3.up * height;
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * followSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(vehicle.transform.position + Vector3.up * 1.5f - transform.position), Time.deltaTime * followSpeed);
        }
    }
}
