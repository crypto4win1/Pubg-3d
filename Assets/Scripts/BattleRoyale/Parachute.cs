using UnityEngine;
using UnityEngine.AI;

namespace IronFront.BattleRoyale
{
    /// <summary>
    /// Parachute descent: free-fall, canopy opens at openHeight, player can
    /// steer with the joystick/keyboard, then a safe landing on the ground or
    /// NavMesh. Bots steer toward their roam target automatically.
    /// </summary>
    public class Parachute : MonoBehaviour
    {
        [Header("Descent")]
        public float fallSpeed = 26f;
        public float canopySpeed = 5f;
        public float steerSpeed = 14f;
        public float openHeight = 90f;

        public bool IsFalling { get; private set; }
        bool _canopyOpen;
        GameObject _canopyVisual;

        public void BeginDrop()
        {
            IsFalling = true;
            enabled = true;
            _canopyVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _canopyVisual.transform.SetParent(transform, false);
            _canopyVisual.transform.localPosition = Vector3.up * 2.4f;
            _canopyVisual.transform.localScale = new Vector3(2.6f, 0.7f, 2.6f);
            Destroy(_canopyVisual.GetComponent<Collider>());
            _canopyVisual.SetActive(false);
        }

        void Update()
        {
            if (!IsFalling) return;

            if (transform.position.y < openHeight && !_canopyOpen)
            {
                _canopyOpen = true;
                if (_canopyVisual != null) _canopyVisual.SetActive(true);
            }

            Vector2 steer = Vector2.zero;
            var input = Core.IronFrontInput.Instance;
            if (input != null) steer = input.Move.ReadValue<Vector2>();
            var pc = GetComponent<Player.PlayerController>();
            if (pc != null && pc.ExternalMove.sqrMagnitude > 0.01f) steer = pc.ExternalMove;
            if (steer == Vector2.zero && GetComponent<AI.BotController>() != null)
            {
                // Bots drift toward the zone centre.
                var zone = Core.GameRefs.Zone;
                if (zone != null)
                {
                    Vector3 toCenter = zone.Center - transform.position;
                    toCenter.y = 0;
                    if (toCenter.sqrMagnitude > 1f)
                    {
                        Vector3 local = transform.InverseTransformDirection(toCenter.normalized);
                        steer = new Vector2(local.x, local.z);
                    }
                }
            }

            float s = _canopyOpen ? steerSpeed : steerSpeed * 0.5f;
            Vector3 horizontal = (transform.forward * steer.y + transform.right * steer.x) * s;
            transform.position += horizontal * Time.deltaTime;

            float descent = _canopyOpen ? canopySpeed : fallSpeed;
            transform.position += Vector3.down * descent * Time.deltaTime;

            if (transform.position.y <= 1.2f)
                Land();
        }

        void Land()
        {
            Vector3 pos = transform.position;
            pos.y = 0.1f;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                pos = hit.position + Vector3.up * 0.2f;
            transform.position = pos;

            IsFalling = false;
            enabled = false;
            if (_canopyVisual != null) Destroy(_canopyVisual);

            var bot = GetComponent<AI.BotController>();
            if (bot != null) bot.EnableAgent();
            Debug.Log("[Parachute] " + name + " landed at " + transform.position);
        }
    }
}
