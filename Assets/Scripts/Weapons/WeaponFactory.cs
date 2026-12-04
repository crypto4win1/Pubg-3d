using UnityEngine;
using IronFront.Core;
using IronFront.Combat;

namespace IronFront.Weapons
{
    /// <summary>
    /// Builds original low-poly weapon view/world models from composed parts:
    /// body, barrel, magazine, stock, sight, muzzle. Each category has a
    /// distinct silhouette (AR / SMG / Sniper / Shotgun / Pistol / LMG).
    /// </summary>
    public static class WeaponFactory
    {
        public static GameObject CreateWeaponModel(WeaponData.WeaponCategory category)
        {
            GameObject root = new GameObject(category + "_Model");
            Material body = MakeMat(new Color(0.12f, 0.12f, 0.13f));
            Material accent = MakeMat(new Color(0.35f, 0.28f, 0.18f));

            float bodyLen = category switch
            {
                WeaponData.WeaponCategory.Sniper => 1.1f,
                WeaponData.WeaponCategory.LMG => 1.0f,
                WeaponData.WeaponCategory.Shotgun => 0.95f,
                WeaponData.WeaponCategory.Pistol => 0.35f,
                WeaponData.WeaponCategory.SMG => 0.7f,
                _ => 0.9f
            };
            float barrelLen = category == WeaponData.WeaponCategory.Sniper ? 0.6f : 0.35f;

            Part(root.transform, "Body", new Vector3(0, 0, 0), new Vector3(0.07f, 0.1f, bodyLen), body);
            Part(root.transform, "Barrel", new Vector3(0, 0.02f, -(bodyLen / 2f + barrelLen / 2f)), new Vector3(0.035f, 0.035f, barrelLen), body);
            Part(root.transform, "Magazine", new Vector3(0, -0.1f, 0.05f), new Vector3(0.05f, 0.18f, 0.08f), body);
            Part(root.transform, "Stock", new Vector3(0, -0.01f, bodyLen / 2f + 0.12f), new Vector3(0.06f, 0.09f, 0.25f), accent);
            Part(root.transform, "Sight", new Vector3(0, 0.09f, -0.1f), new Vector3(0.03f, 0.06f, 0.12f), body);
            Part(root.transform, "Grip", new Vector3(0, -0.09f, 0.18f), new Vector3(0.045f, 0.12f, 0.05f), accent);

            if (category == WeaponData.WeaponCategory.LMG)
                Part(root.transform, "DrumMag", new Vector3(0, -0.12f, 0.05f), new Vector3(0.16f, 0.16f, 0.16f), body);
            if (category == WeaponData.WeaponCategory.Sniper)
                Part(root.transform, "Scope", new Vector3(0, 0.11f, -0.05f), new Vector3(0.05f, 0.05f, 0.3f), body);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0, 0.02f, -(bodyLen / 2f + barrelLen));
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
