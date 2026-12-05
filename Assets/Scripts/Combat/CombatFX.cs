using System.Collections;
using UnityEngine;

namespace IronFront.Combat
{
    /// <summary>
    /// Lightweight pooled VFX: muzzle flash, impact dust/sparks, explosions.
    /// Uses simple scaled spheres/particles so no external VFX assets are needed.
    /// </summary>
    public static class ImpactFX
    {
        static GameObject _root;

        public static void Spawn(Vector3 point, Vector3 normal)
        {
            if (_root == null) _root = new GameObject("ImpactFX");
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.transform.SetParent(_root.transform);
            puff.transform.position = point + normal * 0.05f;
            puff.transform.localScale = Vector3.one * 0.12f;
            Object.Destroy(puff.GetComponent<Collider>());
            Object.Destroy(puff, 0.25f);
        }
    }

    public static class MuzzleFlash
    {
        public static void Spawn(Transform muzzle, float scale = 1f)
        {
            if (muzzle == null) return;
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.transform.SetParent(muzzle, false);
            flash.transform.localPosition = Vector3.zero;
            flash.transform.localScale = Vector3.one * 0.15f * scale;
            Object.Destroy(flash.GetComponent<Collider>());
            Object.Destroy(flash, 0.05f);
        }
    }

    public static class ExplosionFX
    {
        public static void Spawn(Vector3 center, float radius)
        {
            GameObject boom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boom.transform.position = center;
            boom.transform.localScale = Vector3.one * radius * 0.6f;
            Object.Destroy(boom.GetComponent<Collider>());
            Object.Destroy(boom, 0.4f);

            GameObject smoke = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            smoke.transform.position = center + Vector3.up * radius * 0.4f;
            smoke.transform.localScale = Vector3.one * radius * 0.8f;
            Object.Destroy(smoke.GetComponent<Collider>());
            Object.Destroy(smoke, 2f);
        }
    }
}
