using UnityEngine;
using IronFront.Core;
using IronFront.Loot;
using IronFront.Interaction;

namespace IronFront.Player
{
    /// <summary>
    /// Proximity interaction: finds the nearest loot / door / vehicle in range
    /// and exposes it to the HUD buttons (Pickup / Heal / Door / Enter).
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        public LootPickup NearestLoot { get; private set; }
        public Door NearestDoor { get; private set; }
        public Vehicles.VehicleController NearestVehicle { get; private set; }
        public BattleRoyale.AirDrop NearestAirDrop { get; private set; }

        [Header("Ranges")]
        public float lootRange = 3f;
        public float doorRange = 3.5f;
        public float vehicleRange = 4f;

        void Update()
        {
            // Inside a vehicle only Exit is relevant.
            if (Core.GameRefs.CurrentVehicle != null) return;
            Scan();
        }

        void Scan()
        {
            NearestLoot = FindNearest<LootPickup>(lootRange);
            NearestDoor = FindNearest<Door>(doorRange);
            NearestVehicle = FindNearest<Vehicles.VehicleController>(vehicleRange);
            NearestAirDrop = FindNearest<BattleRoyale.AirDrop>(4f);
        }

        T FindNearest<T>(float range) where T : Component
        {
            T best = null;
            float bestDist = range;
            Collider[] hits = Physics.OverlapSphere(transform.position, range);
            foreach (Collider c in hits)
            {
                T comp = c.GetComponentInParent<T>();
                if (comp == null) continue;
                float d = Vector3.Distance(transform.position, comp.transform.position);
                if (d < bestDist) { bestDist = d; best = comp; }
            }
            return best;
        }

        // ---- Called by HUD buttons -------------------------------------
        public void InteractPickup()
        {
            if (NearestLoot != null) NearestLoot.TryPickup(gameObject);
        }

        public void InteractHeal()
        {
            LootPickup.UseMedical(gameObject);
        }

        public void InteractDoor()
        {
            if (NearestDoor != null) NearestDoor.Toggle();
        }

        public void InteractVehicle()
        {
            if (Core.GameRefs.CurrentVehicle != null)
            {
                Core.GameRefs.CurrentVehicle.Exit();
                Core.GameRefs.CurrentVehicle = null;
                return;
            }
            if (NearestVehicle != null) NearestVehicle.Enter(gameObject);
            Core.GameRefs.CurrentVehicle = NearestVehicle;
        }

        public void InteractAirDrop()
        {
            if (NearestAirDrop != null) NearestAirDrop.Open(gameObject);
        }
    }
}
