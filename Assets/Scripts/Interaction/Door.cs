using UnityEngine;

namespace IronFront.Interaction
{
    /// <summary>
    /// Openable door: rotates on a hinge, plays a sound hook, and blocks
    /// movement while closed (collider stays on the door mesh).
    /// </summary>
    public class Door : MonoBehaviour
    {
        [Header("Hinge")]
        public Transform hinge;
        public float openAngle = 100f;
        public float openSpeed = 3f;
        public bool startOpen = false;

        public bool IsOpen { get; private set; }

        float _currentAngle;
        Quaternion _closedRotation;

        void Awake()
        {
            if (hinge == null) hinge = transform;
            _closedRotation = hinge.localRotation;
            if (startOpen) { IsOpen = true; _currentAngle = openAngle; }
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            IsOpen = open;
            Audio.AudioManager.Instance?.PlayDoor(open);
            Debug.Log("[Door] " + name + (open ? " opened" : " closed"));
        }

        void Update()
        {
            float target = IsOpen ? openAngle : 0f;
            _currentAngle = Mathf.MoveTowards(_currentAngle, target, openSpeed * 60f * Time.deltaTime);
            hinge.localRotation = _closedRotation * Quaternion.Euler(0, _currentAngle, 0);
        }
    }
}
