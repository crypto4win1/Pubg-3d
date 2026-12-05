using UnityEngine;
using IronFront.Core;

namespace IronFront.Weapons
{
    /// <summary>
    /// Builds an original low-poly soldier from composed parts (no external
    /// model needed): torso, head, helmet, arms, legs, backpack, vest.
    /// The hierarchy is rig-like so ProceduralAnimator can pose it:
    /// hips -> torso -> head / armL / armR / legL / legR.
    /// </summary>
    public static class CharacterFactory
    {
        public static GameObject CreateSoldier(Color uniform, Color skin, Color helmetColor)
        {
            GameObject root = new GameObject("Soldier");

            Material uniformMat = MakeMat(uniform);
            Material skinMat = MakeMat(skin);
            Material helmetMat = MakeMat(helmetColor);
            Material darkMat = MakeMat(new Color(0.15f, 0.15f, 0.15f));

            // Hips + torso
            GameObject hips = Part(root.transform, "Hips", new Vector3(0, 0.95f, 0), new Vector3(0.42f, 0.25f, 0.24f), uniformMat);
            GameObject torso = Part(hips.transform, "Torso", new Vector3(0, 0.35f, 0), new Vector3(0.46f, 0.55f, 0.26f), uniformMat);
            Part(torso.transform, "Vest", new Vector3(0, 0.05f, -0.02f), new Vector3(0.48f, 0.4f, 0.3f), darkMat);
            Part(torso.transform, "Backpack", new Vector3(0, 0.1f, 0.22f), new Vector3(0.36f, 0.42f, 0.16f), darkMat);

            // Head + helmet
            GameObject head = Part(torso.transform, "Head", new Vector3(0, 0.45f, 0), new Vector3(0.24f, 0.26f, 0.24f), skinMat);
            Part(head.transform, "Helmet", new Vector3(0, 0.1f, 0), new Vector3(0.3f, 0.16f, 0.3f), helmetMat);

            // Arms (pivot at shoulder)
            GameObject armL = Part(torso.transform, "ArmL", new Vector3(-0.32f, 0.22f, 0), new Vector3(0.13f, 0.55f, 0.13f), uniformMat);
            armL.transform.position = torso.transform.position + new Vector3(-0.32f, 0.22f, 0);
            GameObject armR = Part(torso.transform, "ArmR", new Vector3(0.32f, 0.22f, 0), new Vector3(0.13f, 0.55f, 0.13f), uniformMat);
            armR.transform.position = torso.transform.position + new Vector3(0.32f, 0.22f, 0);

            // Legs (pivot at hip)
            GameObject legL = Part(hips.transform, "LegL", new Vector3(-0.13f, -0.15f, 0), new Vector3(0.16f, 0.8f, 0.16f), uniformMat);
            GameObject legR = Part(hips.transform, "LegR", new Vector3(0.13f, -0.15f, 0), new Vector3(0.16f, 0.8f, 0.16f), uniformMat);

            // Collider for hit detection (headshots use hit height).
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.size = new Vector3(0.6f, 1.8f, 0.4f);

            return root;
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

        static Material MakeMat(Color color) => Mats.Cached(color);
    }
}
