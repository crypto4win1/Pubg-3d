using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Tiny runtime registry so UI created before the match spawns can still
    /// reach the player, zone and match manager. Written by MatchManager /
    /// GameSceneBootstrap, read by UI and camera. No scene references needed.
    /// </summary>
    public static class GameRefs
    {
        public static GameObject Player;
        public static BattleRoyale.MatchManager Match;
        public static SafeZone.SafeZone Zone;
        public static MapBuilder Map;
        public static Vehicles.VehicleController CurrentVehicle;

        public static Player.PlayerController PlayerController =>
            Player != null ? Player.GetComponent<Player.PlayerController>() : null;

        public static Player.PlayerHealth PlayerHealth =>
            Player != null ? Player.GetComponent<Player.PlayerHealth>() : null;

        public static Combat.WeaponSystem PlayerWeapons =>
            Player != null ? Player.GetComponent<Combat.WeaponSystem>() : null;

        public static Player.PlayerInteraction PlayerInteraction =>
            Player != null ? Player.GetComponent<Player.PlayerInteraction>() : null;

        public static void Clear()
        {
            Player = null;
            Match = null;
            Zone = null;
            Map = null;
            CurrentVehicle = null;
        }
    }
}
