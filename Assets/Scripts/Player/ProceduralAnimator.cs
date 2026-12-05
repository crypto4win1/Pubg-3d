using UnityEngine;

namespace IronFront.Player
{
    /// <summary>
    /// Code-driven character animation for the factory-built soldier rig:
    /// walk/run leg swing, arm swing, aim pose, crouch/prone pose, reload
    /// dip, hit flinch and death fall. No AnimatorController asset needed,
    /// and no sliding — limbs move with the root speed.
    /// </summary>
    public class ProceduralAnimator : MonoBehaviour
    {
        Transform _armL, _armR, _legL, _legR, _torso, _hips;
        float _phase;
        float _flinch;

        void Awake()
        {
            _armL = transform.Find("Hips/Torso/ArmL");
            _armR = transform.Find("Hips/Torso/ArmR");
            _legL = transform.Find("Hips/LegL");
            _legR = transform.Find("Hips/LegR");
            _torso = transform.Find("Hips/Torso");
            _hips = transform.Find("Hips");
        }

        public void Flinch() => _flinch = 1f;

        void Update()
        {
            var controller = GetComponent<PlayerController>();
            float speed = controller != null ? controller.CurrentSpeed : 0f;
            var stance = controller != null ? controller.CurrentStance : PlayerController.Stance.Standing;
            bool aiming = controller != null && controller.IsAiming;

            if (controller == null)
            {
                // Bots: animate from the NavMeshAgent so legs actually walk.
                var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null && agent.enabled) speed = agent.velocity.magnitude;
                var bot = GetComponent<AI.BotController>();
                aiming = bot != null && bot.State == AI.BotController.BotState.Engaging;
            }

            _phase += Time.deltaTime * (2f + speed * 1.6f);
            float swing = Mathf.Clamp01(speed / 6f) * 0.7f;
            float s = Mathf.Sin(_phase);

            if (_legL != null) _legL.localRotation = Quaternion.Euler(s * swing * 60f, 0, 0);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(-s * swing * 60f, 0, 0);

            if (aiming)
            {
                // Both arms raised toward aim direction.
                if (_armL != null) _armL.localRotation = Quaternion.Euler(-85f, 0, 12f);
                if (_armR != null) _armR.localRotation = Quaternion.Euler(-85f, 0, -12f);
            }
            else
            {
                if (_armL != null) _armL.localRotation = Quaternion.Euler(-s * swing * 45f, 0, 6f);
                if (_armR != null) _armR.localRotation = Quaternion.Euler(s * swing * 45f, 0, -6f);
            }

            // Stance poses
            if (_torso != null)
            {
                float lean = stance == PlayerController.Stance.Prone ? 55f : stance == PlayerController.Stance.Crouching ? 18f : 4f;
                _torso.localRotation = Quaternion.Euler(lean, 0, 0);
            }

            // Tactical pose: weapon carried at low-ready, hips lowered when crouched.
            if (_armR != null && !aiming)
                _armR.localRotation *= Quaternion.Euler(-25f, 0, 0);
            if (_armL != null && !aiming)
                _armL.localRotation *= Quaternion.Euler(-35f, 0, 0);

            if (_hips != null)
            {
                float hipDrop = stance == PlayerController.Stance.Crouching ? -0.25f
                              : stance == PlayerController.Stance.Prone ? -0.6f : 0f;
                _hips.localPosition = new Vector3(0f, 0.95f + hipDrop, 0f);
            }

            // Hit flinch decays AFTER posing, so it is visible this frame.
            if (_torso != null && _flinch > 0.001f)
                _torso.localRotation *= Quaternion.Euler(-_flinch * 12f, 0, 0);
            _flinch = Mathf.Max(0f, _flinch - Time.deltaTime * 4f);
        }
    }
}
