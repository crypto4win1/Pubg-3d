using System.Collections;
using UnityEngine;
using IronFront.Core;
using IronFront.Player;

namespace IronFront.SafeZone
{
    /// <summary>
    /// 7-phase shrinking safe zone. Each phase: show target circle, wait,
    /// shrink, damage anyone outside. Visual wall + minimap data included.
    /// </summary>
    public class SafeZone : MonoBehaviour
    {
        public const int PhaseCount = 7;

        [Header("Zone")]
        public float startRadius = 900f;
        public float[] phaseRadii = { 700f, 520f, 380f, 260f, 170f, 100f, 45f };
        public float[] waitTimes = { 45f, 40f, 35f, 30f, 25f, 20f, 15f };
        public float[] shrinkTimes = { 30f, 28f, 25f, 22f, 18f, 15f, 12f };
        public float[] dpsOutside = { 1f, 2f, 3f, 5f, 7f, 10f, 15f };

        public int CurrentPhase { get; private set; }
        public Vector3 Center { get; private set; }
        public float Radius { get; private set; }
        public Vector3 TargetCenter { get; private set; }
        public float TargetRadius { get; private set; }
        public bool IsShrinking { get; private set; }

        [Header("Map bounds (zone never leaves the playable island)")]
        public Vector2 mapSize = new Vector2(2400f, 1600f);

        Mesh _wallMesh;

        void Awake()
        {
            Center = Vector3.zero;
            Radius = startRadius;
            TargetCenter = Center;
            TargetRadius = Radius;
            BuildWallVisual();
        }

        public void Begin()
        {
            StartCoroutine(ZoneRoutine());
        }

        IEnumerator ZoneRoutine()
        {
            for (int phase = 0; phase < PhaseCount; phase++)
            {
                CurrentPhase = phase;
                TargetRadius = phaseRadii[phase];
                Vector2 shift = Random.insideUnitCircle * Mathf.Max(0f, Radius - TargetRadius) * 0.45f;
                TargetCenter = new Vector3(
                    Mathf.Clamp(Center.x + shift.x, -mapSize.x / 2f + TargetRadius + 30f, mapSize.x / 2f - TargetRadius - 30f),
                    0f,
                    Mathf.Clamp(Center.z + shift.y, -mapSize.y / 2f + TargetRadius + 30f, mapSize.y / 2f - TargetRadius - 30f));
                EventBus.Publish(new ZonePhaseEvent { Phase = phase, Radius = TargetRadius, Center = TargetCenter });
                Debug.Log("[SafeZone] Phase " + (phase + 1) + "/" + PhaseCount + " target radius " + TargetRadius);

                yield return new WaitForSeconds(waitTimes[phase]);

                IsShrinking = true;
                Vector3 fromCenter = Center;
                float fromRadius = Radius;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / shrinkTimes[phase];
                    Center = Vector3.Lerp(fromCenter, TargetCenter, t);
                    Radius = Mathf.Lerp(fromRadius, TargetRadius, t);
                    UpdateWallVisual();
                    yield return null;
                }
                IsShrinking = false;
                Radius = TargetRadius;
                Center = TargetCenter;
            }
            Debug.Log("[SafeZone] Final zone reached.");
        }

        void Update()
        {
            ApplyOutsideDamage();
        }

        void ApplyOutsideDamage()
        {
            float dps = dpsOutside[Mathf.Clamp(CurrentPhase, 0, PhaseCount - 1)];
            // Damage every alive fighter outside the circle (checked at 2 Hz).
            if (Time.frameCount % 30 != 0) return;
            var fighters = Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            foreach (PlayerHealth h in fighters)
            {
                if (!h.IsAlive) continue;
                Vector2 flat = new Vector2(h.transform.position.x - Center.x, h.transform.position.z - Center.z);
                if (flat.magnitude > Radius)
                    h.TakeDamage(dps * 0.5f, null, PlayerHealth.HitZone.Body, h.transform.position);
            }
        }

        public bool IsInside(Vector3 pos)
        {
            Vector2 flat = new Vector2(pos.x - Center.x, pos.z - Center.z);
            return flat.magnitude <= Radius;
        }

        void BuildWallVisual()
        {
            GameObject wall = new GameObject("ZoneWall");
            wall.transform.SetParent(transform);
            _wallMesh = new Mesh();
            wall.AddComponent<MeshFilter>().mesh = _wallMesh;
            var renderer = wall.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Core.Mats.Transparent(new Color(0.2f, 0.6f, 1f, 0.18f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            UpdateWallVisual();
        }

        void UpdateWallVisual()
        {
            if (_wallMesh == null) return;
            int segments = 48;
            Vector3[] verts = new Vector3[segments * 2];
            int[] tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float x = Center.x + Mathf.Cos(a) * Radius;
                float z = Center.z + Mathf.Sin(a) * Radius;
                verts[i * 2] = new Vector3(x, 0, z);
                verts[i * 2 + 1] = new Vector3(x, 60f, z);
                int next = (i + 1) % segments;
                tris[i * 6] = i * 2; tris[i * 6 + 1] = next * 2; tris[i * 6 + 2] = i * 2 + 1;
                tris[i * 6 + 3] = i * 2 + 1; tris[i * 6 + 4] = next * 2; tris[i * 6 + 5] = next * 2 + 1;
            }
            _wallMesh.Clear();
            _wallMesh.vertices = verts;
            _wallMesh.triangles = tris;
            _wallMesh.RecalculateNormals();
        }
    }
}
