using System.Collections.Generic;
using UnityEngine;
using IronFront.Core;

namespace IronFront.Weapons
{
    /// <summary>
    /// Smart vegetation/rock scatter that respects building, road and tower
    /// exclusion zones. All props share a tiny palette of cached materials so
    /// SRP Batcher / GPU Instancing stay happy on mobile.
    /// </summary>
    public static class NatureScatter
    {
        public struct ExclusionZone { public Vector3 center; public float radius; }

        /// <summary>Layer-less prop marker so ChunkManager can stream vegetation.</summary>
        public class PropMarker : MonoBehaviour { }

        public static void Scatter(Transform parent, Vector2 mapSize, List<ExclusionZone> exclusions,
                                   int treeCount, int rockCount, int bushCount)
        {
            ScatterRegion(parent, Vector2.zero, mapSize, exclusions, treeCount, rockCount, bushCount);
        }

        /// <summary>Scatter inside a region centred on <paramref name="center"/>.</summary>
        public static void ScatterRegion(Transform parent, Vector2 center, Vector2 size,
                                         List<ExclusionZone> exclusions,
                                         int treeCount, int rockCount, int bushCount)
        {
            Material trunkMat = Mats.Cached(new Color(0.35f, 0.22f, 0.12f));
            Material leafMat = Mats.Cached(new Color(0.18f, 0.4f, 0.16f));
            Material rockMat = Mats.Cached(new Color(0.45f, 0.45f, 0.47f));

            // Three shared-material roots -> static batching merges each group
            // into a single draw call (hundreds of props, ~3 draw calls).
            GameObject treeRoot = Group(parent, "Trees");
            GameObject rockRoot = Group(parent, "Rocks");
            GameObject bushRoot = Group(parent, "Bushes");

            for (int i = 0; i < treeCount; i++)
            {
                if (!RandomPoint(center, size, exclusions, out Vector3 pos)) continue;
                GameObject tree = new GameObject("Tree");
                tree.transform.SetParent(treeRoot.transform, false);
                tree.transform.position = pos;
                tree.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
                float s = Random.Range(0.8f, 1.6f);
                tree.transform.localScale = Vector3.one * s;
                Part(tree.transform, "Trunk", new Vector3(0, 1.2f, 0), new Vector3(0.3f, 2.4f, 0.3f), trunkMat);
                Part(tree.transform, "Canopy", new Vector3(0, 3.2f, 0), new Vector3(1.8f, 2f, 1.8f), leafMat);
                // Trunk collider only (cheap): players and bullets collide with it.
                var col = tree.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0, 1.4f, 0);
                col.height = 2.8f;
                col.radius = 0.35f;
                tree.AddComponent<PropMarker>();
            }

            for (int i = 0; i < rockCount; i++)
            {
                if (!RandomPoint(center, size, exclusions, out Vector3 pos)) continue;
                GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "Rock";
                rock.transform.SetParent(rockRoot.transform, false);
                rock.transform.position = pos + Vector3.up * 0.2f;
                rock.transform.localScale = new Vector3(Random.Range(0.8f, 2.5f), Random.Range(0.5f, 1.2f), Random.Range(0.8f, 2.5f));
                rock.GetComponent<Renderer>().sharedMaterial = rockMat;
                rock.AddComponent<PropMarker>();
            }

            for (int i = 0; i < bushCount; i++)
            {
                if (!RandomPoint(center, size, exclusions, out Vector3 pos)) continue;
                GameObject bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bush.name = "Bush";
                bush.transform.SetParent(bushRoot.transform, false);
                bush.transform.position = pos + Vector3.up * 0.2f;
                bush.transform.localScale = new Vector3(1f, 0.6f, 1f) * Random.Range(0.7f, 1.4f);
                bush.GetComponent<Renderer>().sharedMaterial = leafMat;
                Object.Destroy(bush.GetComponent<Collider>()); // bushes are walk-through
                bush.AddComponent<PropMarker>();
            }
        }

        static GameObject Group(Transform parent, string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g;
        }

        static bool RandomPoint(Vector2 center, Vector2 size, List<ExclusionZone> exclusions, out Vector3 point)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 p = new Vector3(
                    center.x + Random.Range(-size.x / 2f, size.x / 2f), 0.3f,
                    center.y + Random.Range(-size.y / 2f, size.y / 2f));
                bool excluded = false;
                if (exclusions != null)
                {
                    foreach (ExclusionZone z in exclusions)
                    {
                        if (Vector3.Distance(p, z.center) < z.radius) { excluded = true; break; }
                    }
                }
                if (!excluded) { point = p; return true; }
            }
            point = Vector3.zero;
            return false;
        }

        static GameObject Part(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(part.GetComponent<Collider>());
            return part;
        }
    }
}
