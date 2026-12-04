using UnityEngine;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.Vehicles
{
    /// <summary>
    /// Arcade vehicle: enter/exit, seats, steering, acceleration, braking,
    /// reverse, engine audio hook and damage. Distant vehicles sleep their
    /// physics to save mobile CPU (see Optimization/ChunkManager).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        [Header("Seats")]
        public Transform[] seatPoints;
        public int maxSeats = 4;
        public GameObject vehicleCamera;

        [Header("Driving")]
        public float maxSpeed = 22f;
        public float reverseSpeed = 8f;
        public float acceleration = 10f;
        public float brakeForce = 18f;
        public float turnRate = 55f; // degrees/sec at full lock

        [Header("Health")]
        public float maxHealth = 300f;
        public float CurrentHealth { get; private set; }

        public bool IsOccupied { get; private set; }
        public GameObject Driver { get; private set; }
        public bool IsSleeping { get; private set; }

        Rigidbody _body;
        float _throttle;
        float _steer;
        bool _brake;
        Transform _driverSeat;
        PlayerController _driverController;
        PlayerCamera _driverCamera;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.centerOfMass = new Vector3(0, -0.3f, 0);
            CurrentHealth = maxHealth;
            if (seatPoints != null && seatPoints.Length > 0) _driverSeat = seatPoints[0];
        }

        public void Enter(GameObject who)
        {
            if (IsOccupied) return;
            Driver = who;
            IsOccupied = true;
            _driverController = who.GetComponent<PlayerController>();
            _driverCamera = who.GetComponentInChildren<PlayerCamera>(true);
            if (_driverController != null) _driverController.enabled = false;
            if (_driverCamera != null)
            {
                _driverCamera.enabled = false;
                if (_driverCamera.GetComponent<Camera>() != null)
                    _driverCamera.GetComponent<Camera>().enabled = false;
            }
            if (vehicleCamera != null) vehicleCamera.SetActive(true);
            who.transform.SetParent(transform);
            if (_driverSeat != null) who.transform.SetPositionAndRotation(_driverSeat.position, transform.rotation);
            Core.GameRefs.CurrentVehicle = this;
            EventBus.Publish(new VehicleEvent { Entered = true, Vehicle = gameObject });
            Debug.Log("[Vehicle] " + who.name + " entered " + name);
        }

        public void Exit()
        {
            if (!IsOccupied || Driver == null) return;
            Vector3 exitPos = transform.position + transform.right * 2f;
            Driver.transform.SetParent(null);
            Driver.transform.position = exitPos;
            if (_driverController != null) _driverController.enabled = true;
            if (_driverCamera != null)
            {
                _driverCamera.enabled = true;
                if (_driverCamera.GetComponent<Camera>() != null)
                    _driverCamera.GetComponent<Camera>().enabled = true;
            }
            if (vehicleCamera != null) vehicleCamera.SetActive(false);
            Driver = null;
            IsOccupied = false;
            if (Core.GameRefs.CurrentVehicle == this) Core.GameRefs.CurrentVehicle = null;
            EventBus.Publish(new VehicleEvent { Entered = false, Vehicle = gameObject });
        }

        /// <summary>HUD driving input (joystick + pedals write here).</summary>
        public void SetDriveInput(float throttle, float steer, bool brake)
        {
            _throttle = Mathf.Clamp(throttle, -1f, 1f);
            _steer = Mathf.Clamp(steer, -1f, 1f);
            _brake = brake;
        }

        void FixedUpdate()
        {
            if (!IsOccupied || IsSleeping) return;
            // Keyboard fallback for desktop testing.
            var input = IronFrontInput.Instance;
            if (input != null)
            {
                Vector2 mv = input.Move.ReadValue<Vector2>();
                if (mv.sqrMagnitude > 0.01f) { _throttle = mv.y; _steer = mv.x; }
                _brake = input.Jump.IsPressed();
            }
            // Touch joystick writes into the driver controller each frame.
            if (_driverController != null)
            {
                Vector2 touch = _driverController.ExternalMove;
                if (touch.sqrMagnitude > 0.01f) { _throttle = touch.y; _steer = touch.x; }
            }

            float speedFactor = Mathf.Clamp01(_body.linearVelocity.magnitude / maxSpeed);
            transform.Rotate(Vector3.up, _steer * turnRate * (1f - speedFactor * 0.5f) * Time.fixedDeltaTime * Mathf.Sign(_throttle >= 0 ? 1f : -1f));

            Vector3 forward = transform.forward;
            if (_brake)
            {
                _body.linearVelocity = Vector3.Lerp(_body.linearVelocity, Vector3.zero, Time.fixedDeltaTime * brakeForce * 0.2f);
            }
            else
            {
                float target = _throttle >= 0 ? _throttle * maxSpeed : _throttle * reverseSpeed;
                Vector3 desired = forward * target;
                _body.linearVelocity = Vector3.Lerp(_body.linearVelocity, desired, Time.fixedDeltaTime * acceleration * 0.15f);
            }
            _body.linearVelocity = new Vector3(_body.linearVelocity.x, _body.linearVelocity.y, _body.linearVelocity.z);
        }

        public void TakeDamage(float amount)
        {
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            if (CurrentHealth <= 0f)
            {
                Exit();
                Combat.ExplosionFX.Spawn(transform.position, 5f);
                Debug.Log("[Vehicle] " + name + " destroyed.");
                Destroy(gameObject);
            }
        }

        /// <summary>ChunkManager calls this for far-away vehicles.</summary>
        public void SetSleeping(bool sleeping)
        {
            IsSleeping = sleeping;
            _body.isKinematic = sleeping;
        }

        void OnDestroy()
        {
            if (Driver != null) Exit();
        }
    }
}
