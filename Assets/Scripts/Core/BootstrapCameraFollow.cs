using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Keeps the bootstrap camera useful until the real player rig exists.
    ///
    /// The bootstrap camera guarantees that *something* renders from frame 1,
    /// which is what prevents the black screen if the match coroutine stalls.
    /// Without this component it would sit at a fixed point and the player
    /// would never be on screen once they spawn.
    ///
    /// Once a Camera tagged MainCamera that is not ours appears, this
    /// component disables its own camera and removes itself.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BootstrapCameraFollow : MonoBehaviour
    {
        public Transform follow;              // set to the player when it spawns
        public Vector3 offset = new Vector3(0f, 4.5f, -7.5f);

        Camera _cam;
        bool _retired;

        void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        void LateUpdate()
        {
            // Hand over to the real player camera as soon as it exists.
            if (!_retired)
            {
                Camera main = Camera.main;
                if (main != null && main != _cam)
                {
                    _retired = true;
                    _cam.enabled = false;
                    Debug.Log("[BootstrapCameraFollow] Handing over to " + main.name);
                    enabled = false;
                    return;
                }
            }

            // Player not spawned yet: keep the island in view.
            if (follow == null)
            {
                var p = GameRefs.Player;
                if (p != null) follow = p.transform;
            }

            if (follow == null) return;

            Vector3 want = follow.position + follow.rotation * offset;
            transform.position = Vector3.Lerp(transform.position, want, Time.deltaTime * 6f);

            Vector3 lookAt = follow.position + Vector3.up * 1.4f;
            Quaternion wantRot = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wantRot, Time.deltaTime * 6f);
        }
    }
}
