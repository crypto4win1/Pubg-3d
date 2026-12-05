using UnityEngine;
using UnityEngine.AI;
using IronFront.Core;
using IronFront.Combat;
using IronFront.Inventory;
using IronFront.Player;
using IronFront.AI;

namespace IronFront.BattleRoyale
{
    /// <summary>
    /// Assembles a complete, playable fighter in code: factory-built soldier
    /// rig + collider + health + inventory + equipment + weapons + animation
    /// (+ CharacterController for the player, NavMeshAgent for bots).
    /// Used by MatchManager instead of fragile prefab GUID wiring.
    /// </summary>
    public static class CharacterAssembler
    {
        public static GameObject CreatePlayer(Vector3 position, Quaternion rotation)
        {
            GameObject go = Weapons.CharacterFactory.CreateSoldier(
                uniform: new Color(0.22f, 0.3f, 0.24f),
                skin: new Color(0.75f, 0.58f, 0.45f),
                helmetColor: new Color(0.16f, 0.2f, 0.17f));
            go.name = "Player";
            go.transform.SetPositionAndRotation(position, rotation);

            // Root kinematic body keeps the controller stable on slopes.
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.35f;

            go.AddComponent<PlayerHealth>();
            go.AddComponent<Inventory.Inventory>();
            go.AddComponent<Equipment>();
            go.AddComponent<PlayerController>();
            go.AddComponent<PlayerInteraction>();
            go.AddComponent<ProceduralAnimator>();

            var weapons = go.AddComponent<WeaponSystem>();
            weapons.primaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.AssaultRifle);
            weapons.secondaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.Pistol);
            weapons.AddGrenades(2);

            // Third-person camera rig, resolved against the player automatically.
            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(go.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 1200f;
            cam.depth = 10;
            // Never let the frame clear to pure black: if the skybox shader is
            // missing on a stripped mobile build, a sky-coloured clear keeps
            // the world readable instead of turning the screen black.
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.70f, 0.86f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            camGo.AddComponent<AudioListener>();
            var playerCam = camGo.AddComponent<PlayerCamera>();
            playerCam.target = go.transform;
            camGo.AddComponent<DayNight.NightVision>(); // green-mode toggle for night matches
            weapons.SwitchWeapon(0); // rebuild the view model now that a camera exists

            // Take over rendering: tag the player camera as MainCamera first,
            // then switch off every other camera (including the bootstrap one
            // created at scene start). Camera.main is resolved *after* tagging,
            // otherwise it can still point at the bootstrap camera.
            cam.tag = "MainCamera";
            var others = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < others.Length; i++)
            {
                var other = others[i];
                if (other != null && other.gameObject != camGo) other.enabled = false;
            }
            return go;
        }

        public static GameObject CreateBot(Vector3 position, Quaternion rotation, int teamId,
                                           Color uniform, Color helmet, AI.BotDifficulty difficulty, string name)
        {
            GameObject go = Weapons.CharacterFactory.CreateSoldier(uniform, new Color(0.7f, 0.55f, 0.42f), helmet);
            go.name = name;
            go.transform.SetPositionAndRotation(position, rotation);

            var col = go.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.center = new Vector3(0, 0.9f, 0);
                col.size = new Vector3(0.62f, 1.8f, 0.5f);
            }

            go.AddComponent<PlayerHealth>();
            go.AddComponent<Inventory.Inventory>();
            go.AddComponent<Equipment>();

            var weapons = go.AddComponent<WeaponSystem>();
            weapons.primaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.AssaultRifle);
            weapons.secondaryWeapon = WeaponCatalog.Create(WeaponData.WeaponCategory.Pistol);

            go.AddComponent<ProceduralAnimator>();

            var agent = go.AddComponent<NavMeshAgent>();
            agent.enabled = false; // enabled by BotController.Start() after the NavMesh bake registers
            agent.radius = 0.38f;
            agent.height = 1.75f;
            agent.speed = 4f;
            agent.angularSpeed = 480f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 1.4f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var bot = go.AddComponent<AI.BotController>();
            bot.AssignTeam(teamId);
            bot.Difficulty = difficulty;
            return go;
        }
    }
}
