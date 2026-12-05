using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using IronFront.Weapons;
using IronFront.Optimization;

namespace IronFront.Core
{
    /// <summary>
    /// Builds the full 2400x1600m map at runtime from original low-poly
    /// factories: 5 zones (City / Military Base / Forest / Desert / Bridge),
    /// roads, hollow buildings with working doors, watchtowers, vehicles,
    /// vegetation with exclusion zones, loot/spawn points and a baked NavMesh.
    /// Vegetation is grouped under a handful of shared-material roots so
    /// static batching merges it into very few draw calls on mobile.
    /// </summary>
    public class MapBuilder : MonoBehaviour
    {
        [Header("Map size (meters)")]
        public Vector2 mapSize = new Vector2(900f, 900f);

        [Header("Density (tuned for mid-range phones)")]
        public int cityBuildings = 34;
        public int treeCount = 320;
        public int rockCount = 90;
        public int bushCount = 150;

        [Header("World")]
        public bool bakeNavMesh = true;

        readonly List<NatureScatter.ExclusionZone> _exclusions = new List<NatureScatter.ExclusionZone>();
        readonly List<Transform> _lootPoints = new List<Transform>();
        readonly List<Transform> _spawnPoints = new List<Transform>();

        public IReadOnlyList<Transform> LootPoints => _lootPoints;
        public IReadOnlyList<Transform> SpawnPoints => _spawnPoints;
        public IReadOnlyList<NatureScatter.ExclusionZone> Exclusions => _exclusions;

        void Awake()
        {
            // A lightweight skybox keeps the horizon from being flat black in
            // the built-in pipeline (URP uses the same skybox).
            if (RenderSettings.skybox == null)
            {
                Shader sky = Shader.Find("Skybox/Procedural");
                if (sky == null) sky = Shader.Find("Skybox");
                if (sky != null)
                {
                    var mat = new Material(sky);
                    if (mat.HasProperty("_SunSize")) mat.SetFloat("_SunSize", 0.04f);
                    if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 0.9f);
                    RenderSettings.skybox = mat;
                    DynamicGI.UpdateEnvironment();
                }
            }

            // Guarantee a lit ambient floor: a black skybox would otherwise make
            // every unlit-facing surface pitch black under URP.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.45f, 0.5f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.8f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 250f;
            RenderSettings.fogEndDistance = 900f;

            BuildGround();
            BuildRoads();
            BuildCity();
            BuildMilitaryBase();
            BuildForest();
            BuildDesert();
            BuildBridge();
            BuildVehicles();
            NatureScatter.ScatterRegion(transform, Vector2.zero, new Vector2(mapSize.x * 0.96f, mapSize.y * 0.96f),
                                        _exclusions, treeCount, rockCount, bushCount);
            // Bake the NavMesh on the next frame, not inside Awake: voxelising
            // a 900x900 m island blocks the first frame for seconds on a
            // mid-range phone and makes the app look frozen.
            if (bakeNavMesh) StartCoroutine(BakeNavMeshNextFrame());
            Debug.Log("[MapBuilder] Map built. Loot points: " + _lootPoints.Count +
                      ", spawn points: " + _spawnPoints.Count);
        }

        // ------------------------------------------------------------ ground
        void BuildGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(transform, false);
            ground.transform.localScale = new Vector3(mapSize.x / 10f, 1f, mapSize.y / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = Mats.Cached(new Color(0.32f, 0.45f, 0.22f));

            Patch("Concrete", new Vector3(0, 0.02f, 0), new Vector3(700f, 1f, 520f), new Color(0.36f, 0.36f, 0.37f));
            Patch("Sand", new Vector3(800, 0.03f, -550), new Vector3(620f, 1f, 480f), new Color(0.82f, 0.72f, 0.5f));
            Patch("Gravel", new Vector3(-800, 0.03f, -500), new Vector3(520f, 1f, 420f), new Color(0.42f, 0.42f, 0.36f));
            Patch("Meadow", new Vector3(750, 0.03f, 450), new Vector3(520f, 1f, 480f), new Color(0.24f, 0.4f, 0.18f));

            Boundary(new Vector3(0, 2f, mapSize.y / 2f + 0.5f), new Vector3(mapSize.x + 2f, 4f, 1f));
            Boundary(new Vector3(0, 2f, -mapSize.y / 2f - 0.5f), new Vector3(mapSize.x + 2f, 4f, 1f));
            Boundary(new Vector3(mapSize.x / 2f + 0.5f, 2f, 0), new Vector3(1f, 4f, mapSize.y + 2f));
            Boundary(new Vector3(-mapSize.x / 2f - 0.5f, 2f, 0), new Vector3(1f, 4f, mapSize.y + 2f));
        }

        void Patch(string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            patch.name = name;
            patch.transform.SetParent(transform, false);
            patch.transform.position = pos;
            patch.transform.localScale = scale;
            patch.GetComponent<Renderer>().sharedMaterial = Mats.Cached(color);
            Object.Destroy(patch.GetComponent<Collider>());
        }

        void Boundary(Vector3 pos, Vector3 scale)
        {
            GameObject wall = new GameObject("Boundary");
            wall.transform.SetParent(transform, false);
            wall.transform.position = pos;
            var box = wall.AddComponent<BoxCollider>();
            box.size = scale;
        }

        // ------------------------------------------------------------- roads
        void BuildRoads()
        {
            Color asphalt = new Color(0.18f, 0.18f, 0.2f);
            Road(new Vector3(0, 0.06f, 0), new Vector3(mapSize.x, 0.12f, 14f), asphalt);
            Road(new Vector3(0, 0.06f, 0), new Vector3(14f, 0.12f, mapSize.y), asphalt);
            Road(new Vector3(-600f, 0.06f, 400f), new Vector3(10f, 0.12f, 700f), asphalt);
            Road(new Vector3(600f, 0.06f, -400f), new Vector3(10f, 0.12f, 700f), asphalt);
            Road(new Vector3(0, 0.06f, 700f), new Vector3(1500f, 0.12f, 10f), asphalt);
            Road(new Vector3(-1000f, 0.06f, 0), new Vector3(10f, 0.12f, 1400f), asphalt);
        }

        void Road(Vector3 pos, Vector3 scale, Color mat)
        {
            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road";
            road.transform.SetParent(transform, false);
            road.transform.position = pos;
            road.transform.localScale = scale;
            road.GetComponent<Renderer>().sharedMaterial = Mats.Cached(mat);
            Object.Destroy(road.GetComponent<Collider>());
            _exclusions.Add(new NatureScatter.ExclusionZone { center = pos, radius = Mathf.Max(scale.x, scale.z) * 0.5f + 4f });
        }

        // -------------------------------------------------------------- city
        void BuildCity()
        {
            for (int i = 0; i < cityBuildings; i++)
            {
                float x = Random.Range(-560f, 560f);
                float z = Random.Range(-380f, 380f);
                if (Mathf.Abs(x) < 14f || Mathf.Abs(z) < 14f) continue;
                PlaceBuilding(i % 5 == 0 ? BuildingFactory.BuildingType.Warehouse : BuildingFactory.BuildingType.House,
                              new Vector3(x, 0f, z), RandomColor(0.55f, 0.72f));
            }
            AddSpawnRing(new Vector3(0, 0, 0), 150f, 10);
        }

        // ------------------------------------------------------- military base
        void BuildMilitaryBase()
        {
            Vector3 c = new Vector3(-820f, 0f, -520f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 pos = c + new Vector3(Random.Range(-130f, 130f), 0, Random.Range(-90f, 90f));
                PlaceBuilding(BuildingFactory.BuildingType.Barracks, pos, new Color(0.35f, 0.4f, 0.3f), clearRadius: 9f);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 pos = c + new Vector3(Random.Range(-160f, 160f), 0, Random.Range(-120f, 120f));
                PlaceBuilding(BuildingFactory.BuildingType.Warehouse, pos, new Color(0.4f, 0.42f, 0.38f), clearRadius: 11f);
            }
            PlaceBuilding(BuildingFactory.BuildingType.Checkpoint, c + new Vector3(0, 0, 170f), new Color(0.45f, 0.45f, 0.4f), 0f, clearRadius: 8f);
            PlaceBuilding(BuildingFactory.BuildingType.Watchtower, c + new Vector3(150f, 0, 120f), new Color(0.35f, 0.38f, 0.3f), 0f, 7f);
            PlaceBuilding(BuildingFactory.BuildingType.Watchtower, c + new Vector3(-150f, 0, 120f), new Color(0.35f, 0.38f, 0.3f), 0f, 7f);
            AddSpawnRing(c, 120f, 6);
            AddLootZone(c, 25f);
        }

        // ------------------------------------------------------------ forest
        void BuildForest()
        {
            Vector3 c = new Vector3(780f, 0f, 480f);
            NatureScatter.ScatterRegion(transform, new Vector2(c.x, c.z), new Vector2(520f, 460f),
                                        _exclusions, 320, 60, 160);
            PlaceBuilding(BuildingFactory.BuildingType.Watchtower, c, new Color(0.4f, 0.32f, 0.2f), 0f, 7f);
            PlaceBuilding(BuildingFactory.BuildingType.House, c + new Vector3(90f, 0, -60f), new Color(0.45f, 0.36f, 0.24f), 0f, 8f);
            AddSpawnRing(c, 90f, 4);
        }

        // ------------------------------------------------------------ desert
        void BuildDesert()
        {
            Vector3 c = new Vector3(820f, 0f, -540f);
            Material sand = Mats.Cached(new Color(0.85f, 0.75f, 0.5f));
            for (int i = 0; i < 14; i++)
            {
                GameObject dune = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dune.name = "Dune";
                dune.transform.SetParent(transform, false);
                dune.transform.position = c + new Vector3(Random.Range(-260f, 260f), -2f, Random.Range(-200f, 200f));
                dune.transform.localScale = new Vector3(Random.Range(40f, 90f), Random.Range(6f, 14f), Random.Range(40f, 90f));
                dune.GetComponent<Renderer>().sharedMaterial = sand;
                Object.Destroy(dune.GetComponent<Collider>());
            }
            PlaceBuilding(BuildingFactory.BuildingType.Watchtower, c, new Color(0.5f, 0.42f, 0.3f), 0f, 7f);
            PlaceBuilding(BuildingFactory.BuildingType.Checkpoint, c + new Vector3(-140f, 0, 90f), new Color(0.5f, 0.45f, 0.35f), 0f, 8f);
            AddSpawnRing(c, 100f, 4);
            AddLootZone(c, 25f);
        }

        // ------------------------------------------------------------ bridge
        void BuildBridge()
        {
            Vector3 bridgePos = new Vector3(1050f, 0f, 0f);
            Color concrete = new Color(0.55f, 0.55f, 0.57f);

            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "River";
            water.transform.SetParent(transform, false);
            water.transform.position = new Vector3(1050f, 0.2f, 0);
            water.transform.localScale = new Vector3(8f, 1f, 30f);
            water.GetComponent<Renderer>().sharedMaterial = Mats.Cached(new Color(0.15f, 0.35f, 0.55f));
            Object.Destroy(water.GetComponent<Collider>());
            _exclusions.Add(new NatureScatter.ExclusionZone { center = new Vector3(1050f, 0, 0), radius = 140f });

            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "BridgeDeck";
            deck.transform.SetParent(transform, false);
            deck.transform.position = bridgePos + Vector3.up * 1.2f;
            deck.transform.localScale = new Vector3(30f, 0.6f, 240f);
            deck.GetComponent<Renderer>().sharedMaterial = Mats.Cached(concrete);

            for (int i = 0; i < 12; i++)
            {
                float z = -110f + i * 20f;
                BoxPart("RailL", new Vector3(bridgePos.x - 14f, 2.2f, z), new Vector3(0.4f, 1.2f, 0.4f), concrete);
                BoxPart("RailR", new Vector3(bridgePos.x + 14f, 2.2f, z), new Vector3(0.4f, 1.2f, 0.4f), concrete);
            }
            BoxPart("RampN", new Vector3(bridgePos.x, 0.6f, 130f), new Vector3(30f, 0.6f, 30f), concrete);
            BoxPart("RampS", new Vector3(bridgePos.x, 0.6f, -130f), new Vector3(30f, 0.6f, 30f), concrete);

            PlaceBuilding(BuildingFactory.BuildingType.Checkpoint, bridgePos + new Vector3(-60f, 0, 120f), new Color(0.45f, 0.45f, 0.4f), 0f, 8f);
            AddSpawnRing(bridgePos, 70f, 4);
            AddLootZone(bridgePos + new Vector3(-60f, 0, 120f), 20f);
        }

        // ---------------------------------------------------------- vehicles
        void BuildVehicles()
        {
            var types = new[] { VehicleFactory.VehicleType.Sedan, VehicleFactory.VehicleType.MilitaryTruck, VehicleFactory.VehicleType.Buggy };
            Vector3[] spots =
            {
                new Vector3(0, 0, 40), new Vector3(-60, 0, -30), new Vector3(40, 0, -80),
                new Vector3(-820, 0, -420), new Vector3(1020, 0, 40), new Vector3(760, 0, 380),
                new Vector3(-300, 0, 620), new Vector3(300, 0, -560), new Vector3(-1000, 0, 200),
                new Vector3(150, 0, 700), new Vector3(880, 0, -400), new Vector3(-500, 0, -100)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject v = VehicleFactory.CreateVehicle(types[i % types.Length], RandomColor(0.3f, 0.6f));
                v.transform.SetParent(transform, false);
                v.transform.position = spots[i];
                v.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
                AddExclusion(spots[i], 7f);
            }
        }

        // ----------------------------------------------------------- helpers
        public void PlaceBuilding(BuildingFactory.BuildingType type, Vector3 pos, Color color, float yaw = -1f, float clearRadius = 10f)
        {
            GameObject building = BuildingFactory.CreateBuilding(type, color);
            building.transform.SetParent(transform, false);
            building.transform.position = pos;
            building.transform.rotation = Quaternion.Euler(0, yaw >= 0f ? yaw : Random.Range(0, 360f), 0);
            AddExclusion(pos, clearRadius);

            foreach (Transform child in building.GetComponentsInChildren<Transform>())
            {
                if (child.name == "LootSpawnPoint") _lootPoints.Add(child);
            }
        }

        void AddLootZone(Vector3 center, float radius)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                GameObject marker = new GameObject("LootSpawnPoint");
                marker.transform.SetParent(transform, false);
                marker.transform.position = center + new Vector3(Mathf.Cos(a) * radius * 0.6f, 0.35f, Mathf.Sin(a) * radius * 0.6f);
                _lootPoints.Add(marker.transform);
            }
        }

        public void AddSpawnRing(Vector3 center, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f;
                GameObject marker = new GameObject("SpawnPoint");
                marker.transform.SetParent(transform, false);
                marker.transform.position = center + new Vector3(Mathf.Cos(a) * radius, 1f, Mathf.Sin(a) * radius);
                _spawnPoints.Add(marker.transform);
            }
        }

        void AddExclusion(Vector3 center, float radius)
        {
            _exclusions.Add(new NatureScatter.ExclusionZone { center = center, radius = radius });
        }

        GameObject BoxPart(string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Cached(color);
            return go;
        }

        System.Collections.IEnumerator BakeNavMeshNextFrame()
        {
            yield return null;   // let the first frame render
            Debug.Log("[MapBuilder] Baking NavMesh...");
            BakeNavMesh();
            Debug.Log("[MapBuilder] NavMesh step finished.");
        }

        void BakeNavMesh()
        {
            try
            {
                var bounds = new Bounds(Vector3.zero, new Vector3(mapSize.x, 60f, mapSize.y));
                // Mark every collider under this transform as walkable.
                // NavMeshBuildMarkup has no useGeometry/Navigable members in
                // Unity 6 - area 0 (Not Walkable is 1) + applyToChildren is
                // the supported way to include a whole hierarchy.
                var markups = new List<NavMeshBuildMarkup>
                {
                    new NavMeshBuildMarkup
                    {
                        root = transform,
                        ignoreFromBuild = false,
                        applyToChildren = true,
                        overrideArea = false,
                    }
                };
                var sources = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

                // NavMeshBuildSettings.defaultSettings does not exist; the
                // settings for agent type 0 are the project defaults.
                var settings = NavMesh.GetSettingsByID(0);
                settings.agentRadius = 0.5f;
                settings.agentHeight = 2f;
                settings.agentSlope = 45f;
                settings.agentClimb = 0.4f;
                // NavMeshBuildSettings has no cellSize: the equivalent is
                // voxelSize (world units), and it only takes effect when
                // overrideVoxelSize is set. Same for tileSize.
                settings.overrideVoxelSize = true;
                settings.voxelSize = 0.25f;
                settings.overrideTileSize = true;
                settings.tileSize = 256;

                NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (data != null)
                {
                    NavMesh.AddNavMeshData(data);
                    Debug.Log("[MapBuilder] NavMesh baked from " + sources.Count + " sources.");
                }
                else Debug.LogWarning("[MapBuilder] NavMesh build returned null — bots will roam using fallback movement.");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MapBuilder] NavMesh bake failed (" + e.Message + ") — bots will roam using fallback movement.");
            }
        }

        static Color RandomColor(float min, float max) =>
            new Color(Random.Range(min, max), Random.Range(min, max), Random.Range(min, max));
    }
}
