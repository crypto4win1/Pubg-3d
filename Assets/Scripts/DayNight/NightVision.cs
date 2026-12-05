using UnityEngine;

namespace IronFront.DayNight
{
    /// <summary>
    /// Night vision goggles: green tint over the screen, toggled by a HUD
    /// button. Uses a screen-space overlay quad (unlit, additive, no render
    /// pass, no post-processing package) so the cost on Mali-G76 is a single
    /// transparent draw call. Ambient light is NOT written here — DayNightCycle
    /// owns it and reads <see cref="Active"/> as a boost multiplier.
    /// </summary>
    public class NightVision : MonoBehaviour
    {
        public bool IsOn { get; private set; }

        /// <summary>Read by DayNightCycle to brighten ambient while NV is on.</summary>
        public static bool Active { get; private set; }

        Camera _cam;
        GameObject _overlay;
        Color _savedBackground;

        void OnEnable()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            _savedBackground = _cam != null ? _cam.backgroundColor : Color.black;
        }

        public void Toggle() => Set(!IsOn);

        public void Set(bool on)
        {
            if (IsOn == on) return;
            IsOn = on;
            Active = on;

            if (on)
            {
                if (_overlay == null && _cam != null) CreateOverlay();
                if (_overlay != null) _overlay.SetActive(true);
                if (_cam != null) _cam.backgroundColor = new Color(0.03f, 0.12f, 0.05f);
            }
            else
            {
                if (_overlay != null) _overlay.SetActive(false);
                if (_cam != null) _cam.backgroundColor = _savedBackground;
            }
            Debug.Log("[NightVision] " + (on ? "ON" : "OFF"));
        }

        void CreateOverlay()
        {
            _overlay = new GameObject("NVOverlay");
            _overlay.transform.SetParent(_cam.transform, false);
            _overlay.transform.localPosition = new Vector3(0f, 0f, 0.35f);
            _overlay.transform.localScale = new Vector3(0.34f, 0.2f, 1f);

            var mesh = new Mesh { name = "NVQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-1, -1, 0), new Vector3(1, -1, 0),
                new Vector3(1, 1, 0), new Vector3(-1, 1, 0)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            _overlay.AddComponent<MeshFilter>().mesh = mesh;

            var renderer = _overlay.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Core.Mats.Transparent(new Color(0.2f, 1f, 0.3f, 0.16f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (IsOn) Set(false);
            if (_overlay != null) Destroy(_overlay);
        }
    }
}
