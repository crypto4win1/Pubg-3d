using UnityEngine;
using IronFront.Core;
using IronFront.Interaction;

namespace IronFront.Weapons
{
    /// <summary>
    /// Original low-poly buildings built from wall segments (hollow, walk-in),
    /// with hinge-pivoted doors that really open, and loot spawn markers
    /// inside. No external models — everything is composed primitives with
    /// shared cached materials.
    /// </summary>
    public static class BuildingFactory
    {
        public enum BuildingType { House, Warehouse, Barracks, Watchtower, Checkpoint }

        public static GameObject CreateBuilding(BuildingType type, Color wallColor)
        {
            switch (type)
            {
                case BuildingType.Warehouse: return CreateWarehouse(wallColor);
                case BuildingType.Barracks: return CreateBarracks(wallColor);
                case BuildingType.Watchtower: return CreateWatchtower(wallColor);
                case BuildingType.Checkpoint: return CreateCheckpoint(wallColor);
                default: return CreateHouse(wallColor);
            }
        }

        // ---------------------------------------------------------------- House
        static GameObject CreateHouse(Color wall)
        {
            GameObject root = new GameObject("House");
            const float w = 7f, d = 6f, h = 3f;

            Box(root.transform, "Floor", new Vector3(0, 0.1f, 0), new Vector3(w, 0.2f, d), new Color(0.42f, 0.4f, 0.36f));
            // Back + sides solid.
            Box(root.transform, "WallBack", new Vector3(0, h / 2f, d / 2f - 0.1f), new Vector3(w, h, 0.2f), wall);
            Box(root.transform, "WallLeft", new Vector3(-w / 2f + 0.1f, h / 2f, 0), new Vector3(0.2f, h, d), wall);
            Box(root.transform, "WallRight", new Vector3(w / 2f - 0.1f, h / 2f, 0), new Vector3(0.2f, h, d), wall);
            // Front wall with a 1.6 m door gap in the middle.
            float segW = (w - 1.6f) / 2f;
            Box(root.transform, "WallFrontL", new Vector3(-(0.8f + segW / 2f), h / 2f, -d / 2f + 0.1f), new Vector3(segW, h, 0.2f), wall);
            Box(root.transform, "WallFrontR", new Vector3(0.8f + segW / 2f, h / 2f, -d / 2f + 0.1f), new Vector3(segW, h, 0.2f), wall);
            Box(root.transform, "Lintel", new Vector3(0, 2.6f, -d / 2f + 0.1f), new Vector3(1.6f, 0.8f, 0.2f), wall);
            Box(root.transform, "Roof", new Vector3(0, h + 0.25f, 0), new Vector3(w + 0.6f, 0.4f, d + 0.6f), new Color(0.4f, 0.2f, 0.15f));

            AddWindows(root, w, d, h);
            AddDoor(root, new Vector3(-0.7f, 0f, -d / 2f + 0.2f), new Vector3(1.4f, 2.2f, 0.08f));
            AddLootMarker(root, new Vector3(1.8f, 0.35f, 1.4f));
            AddLootMarker(root, new Vector3(-1.8f, 0.35f, 1.8f));
            AddFurniture(root, w, d);
            return root;
        }

        // ------------------------------------------------------------ Warehouse
        static GameObject CreateWarehouse(Color wall)
        {
            GameObject root = new GameObject("Warehouse");
            const float w = 12f, d = 9f, h = 5f;

            Box(root.transform, "Floor", new Vector3(0, 0.1f, 0), new Vector3(w, 0.2f, d), new Color(0.35f, 0.35f, 0.33f));
            Box(root.transform, "WallBack", new Vector3(0, h / 2f, d / 2f - 0.1f), new Vector3(w, h, 0.2f), wall);
            Box(root.transform, "WallLeft", new Vector3(-w / 2f + 0.1f, h / 2f, 0), new Vector3(0.2f, h, d), wall);
            Box(root.transform, "WallRight", new Vector3(w / 2f - 0.1f, h / 2f, 0), new Vector3(0.2f, h, d), wall);
            float segW = (w - 3.2f) / 2f;
            Box(root.transform, "WallFrontL", new Vector3(-(1.6f + segW / 2f), h / 2f, -d / 2f + 0.1f), new Vector3(segW, h, 0.2f), wall);
            Box(root.transform, "WallFrontR", new Vector3(1.6f + segW / 2f, h / 2f, -d / 2f + 0.1f), new Vector3(segW, h, 0.2f), wall);
            Box(root.transform, "Lintel", new Vector3(0, 4.1f, -d / 2f + 0.1f), new Vector3(3.2f, 1.8f, 0.2f), wall);
            Box(root.transform, "Roof", new Vector3(0, h + 0.2f, 0), new Vector3(w + 0.6f, 0.4f, d + 0.6f), new Color(0.3f, 0.3f, 0.32f));

            // Storage crates (cover).
            Crate(root, new Vector3(-3.6f, 0.6f, 2.2f), 1.2f);
            Crate(root, new Vector3(3.6f, 0.6f, 2.2f), 1.2f);
            Crate(root, new Vector3(2.2f, 0.6f, -2.4f), 1.2f);
            Crate(root, new Vector3(-2.0f, 1.5f, 2.2f), 0.9f);

            AddDoor(root, new Vector3(-1.5f, 0f, -d / 2f + 0.2f), new Vector3(2.8f, 4f, 0.1f));
            AddLootMarker(root, new Vector3(0, 0.35f, 2.8f));
            AddLootMarker(root, new Vector3(-3.6f, 0.35f, -1.8f));
            AddLootMarker(root, new Vector3(3.6f, 0.35f, -1.8f));
            AddLootMarker(root, new Vector3(0, 0.35f, -2.6f));
            return root;
        }

        // ------------------------------------------------------------- Barracks
        static GameObject CreateBarracks(Color wall)
        {
            GameObject root = new GameObject("Barracks");
            const float w = 9f, d = 5f, h = 3.2f;

            Box(root.transform, "Floor", new Vector3(0, 0.1f, 0), new Vector3(w, 0.2f, d), new Color(0.38f, 0.38f, 0.34f));
            Box(root.transform, "WallBack", new Vector3(0, h / 2f, d / 2f - 0.1f), new Vector3(w, h, 0.2f), wall);
            Box(root.transform, "WallLeft", new Vector3(-w / 2f + 0.1f, h / 2f, 0), new Vector3(0.2f, h, d), wall);
            Box(root.transform, "WallRight", new Vector3(w / 2f - 0.1f, h / 2f, 0), new Vector3(0.2f, h, d), wall);
            // Two entrances, split front into three segments.
            Box(root.transform, "WallFrontL", new Vector3(-w / 2f + 1.1f, h / 2f, -d / 2f + 0.1f), new Vector3(2.2f, h, 0.2f), wall);
            Box(root.transform, "WallFrontC", new Vector3(0, h / 2f, -d / 2f + 0.1f), new Vector3(2.8f, h, 0.2f), wall);
            Box(root.transform, "WallFrontR", new Vector3(w / 2f - 1.1f, h / 2f, -d / 2f + 0.1f), new Vector3(2.2f, h, 0.2f), wall);
            Box(root.transform, "LintelL", new Vector3(-2.8f, 2.7f, -d / 2f + 0.1f), new Vector3(1.2f, 1f, 0.2f), wall);
            Box(root.transform, "LintelR", new Vector3(2.8f, 2.7f, -d / 2f + 0.1f), new Vector3(1.2f, 1f, 0.2f), wall);
            Box(root.transform, "Roof", new Vector3(0, h + 0.2f, 0), new Vector3(w + 0.6f, 0.4f, d + 0.6f), new Color(0.25f, 0.3f, 0.22f));

            // Bunk beds (cover).
            Box(root.transform, "BunkL", new Vector3(-3f, 0.4f, 1.2f), new Vector3(2f, 0.6f, 0.9f), new Color(0.3f, 0.35f, 0.3f));
            Box(root.transform, "BunkR", new Vector3(3f, 0.4f, 1.2f), new Vector3(2f, 0.6f, 0.9f), new Color(0.3f, 0.35f, 0.3f));

            AddDoor(root, new Vector3(-3.3f, 0f, -d / 2f + 0.2f), new Vector3(1.1f, 2.1f, 0.08f));
            AddDoor(root, new Vector3(2.3f, 0f, -d / 2f + 0.2f), new Vector3(1.1f, 2.1f, 0.08f));
            AddLootMarker(root, new Vector3(0, 0.35f, 0.8f));
            AddLootMarker(root, new Vector3(-3f, 0.35f, -1.2f));
            AddLootMarker(root, new Vector3(3f, 0.35f, -1.2f));
            return root;
        }

        // ----------------------------------------------------------- Watchtower
        static GameObject CreateWatchtower(Color wall)
        {
            GameObject root = new GameObject("Watchtower");
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1.4f : 1.4f);
                float z = (i < 2 ? -1.4f : 1.4f);
                Box(root.transform, "Leg" + i, new Vector3(x, 3f, z), new Vector3(0.35f, 6f, 0.35f), wall);
            }
            Box(root.transform, "Platform", new Vector3(0, 6f, 0), new Vector3(4f, 0.3f, 4f), new Color(0.3f, 0.3f, 0.3f));
            Box(root.transform, "RailF", new Vector3(0, 6.6f, -1.9f), new Vector3(4f, 1f, 0.12f), wall);
            Box(root.transform, "RailB", new Vector3(0, 6.6f, 1.9f), new Vector3(4f, 1f, 0.12f), wall);
            Box(root.transform, "RailL", new Vector3(-1.9f, 6.6f, 0), new Vector3(0.12f, 1f, 4f), wall);
            Box(root.transform, "RailR", new Vector3(1.9f, 6.6f, 0), new Vector3(0.12f, 1f, 4f), wall);
            Box(root.transform, "Roof", new Vector3(0, 7.6f, 0), new Vector3(4.6f, 0.3f, 4.6f), new Color(0.2f, 0.2f, 0.2f));
            // Solid stair block so players can actually reach the platform.
            Box(root.transform, "Stairs", new Vector3(0, 3f, 2.6f), new Vector3(2f, 6f, 1.2f), wall);
            AddLootMarker(root, new Vector3(0, 6.35f, 0));
            return root;
        }

        // ----------------------------------------------------------- Checkpoint
        static GameObject CreateCheckpoint(Color wall)
        {
            GameObject root = new GameObject("Checkpoint");
            Box(root.transform, "WallL", new Vector3(-3f, 1f, 0), new Vector3(0.4f, 2f, 6f), wall);
            Box(root.transform, "WallR", new Vector3(3f, 1f, 0), new Vector3(0.4f, 2f, 6f), wall);
            Box(root.transform, "Booth", new Vector3(1.4f, 1.2f, -2.4f), new Vector3(2.2f, 2.4f, 2.2f), wall);
            Box(root.transform, "Barrier", new Vector3(0, 0.5f, 1f), new Vector3(5f, 1f, 0.3f), new Color(0.8f, 0.6f, 0.1f));
            Box(root.transform, "RoofL", new Vector3(-3f, 2.1f, 0), new Vector3(0.8f, 0.15f, 6.2f), new Color(0.2f, 0.2f, 0.2f));
            AddLootMarker(root, new Vector3(1.4f, 0.35f, -2.4f));
            AddLootMarker(root, new Vector3(-1f, 0.35f, 2f));
            return root;
        }

        // -------------------------------------------------------------- Helpers
        static void AddWindows(GameObject root, float w, float d, float h)
        {
            // Thin glowing panes inset in the side walls (visual only).
            Material glass = Mats.Cached(new Color(0.55f, 0.75f, 0.85f));
            GameObject win = GameObject.CreatePrimitive(PrimitiveType.Cube);
            win.name = "Window";
            win.transform.SetParent(root.transform, false);
            win.transform.localPosition = new Vector3(-w / 2f + 0.22f, h * 0.6f, 0);
            win.transform.localScale = new Vector3(0.05f, 1f, 1.4f);
            win.GetComponent<Renderer>().sharedMaterial = glass;
            Object.Destroy(win.GetComponent<Collider>());

            GameObject win2 = Object.Instantiate(win, root.transform);
            win2.transform.localPosition = new Vector3(w / 2f - 0.22f, h * 0.6f, 0);
        }

        static void AddFurniture(GameObject root, float w, float d)
        {
            Box(root.transform, "Table", new Vector3(1.6f, 0.35f, -1.6f), new Vector3(1.4f, 0.7f, 0.8f), new Color(0.45f, 0.32f, 0.2f));
            Box(root.transform, "Shelf", new Vector3(-2.6f, 0.9f, -2f), new Vector3(0.9f, 1.8f, 0.5f), new Color(0.4f, 0.28f, 0.18f));
        }

        static void Crate(GameObject root, Vector3 pos, float size)
        {
            Box(root.transform, "Crate", pos, Vector3.one * size, new Color(0.5f, 0.38f, 0.2f));
        }

        /// <summary>
        /// Real door: an empty hinge at the door edge, a cube panel parented to
        /// it, and a Door component that rotates the hinge 100 degrees.
        /// </summary>
        static void AddDoor(GameObject root, Vector3 pos, Vector3 size)
        {
            GameObject hinge = new GameObject("Door");
            hinge.transform.SetParent(root.transform, false);
            hinge.transform.localPosition = pos + new Vector3(-size.x / 2f, 0, 0);

            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "DoorPanel";
            panel.transform.SetParent(hinge.transform, false);
            panel.transform.localPosition = new Vector3(size.x / 2f, size.y / 2f, 0);
            panel.transform.localScale = size;
            panel.GetComponent<Renderer>().sharedMaterial = Mats.Cached(new Color(0.35f, 0.22f, 0.12f));

            var door = hinge.AddComponent<Door>();
            door.hinge = hinge.transform;
            door.startOpen = false;
        }

        static void AddLootMarker(GameObject root, Vector3 localPos)
        {
            GameObject marker = new GameObject("LootSpawnPoint");
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = localPos;
        }

        static void Box(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Cached(color);
        }
    }
}
