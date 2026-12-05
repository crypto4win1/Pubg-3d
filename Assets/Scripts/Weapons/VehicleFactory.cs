using UnityEngine;
using IronFront.Core;
using IronFront.Vehicles;

namespace IronFront.Weapons
{
    /// <summary>Original low-poly drivable vehicles: sedan, military truck, buggy.</summary>
    public static class VehicleFactory
    {
        public enum VehicleType { Sedan, MilitaryTruck, Buggy }

        public static GameObject CreateVehicle(VehicleType type, Color paint)
        {
            GameObject root = new GameObject(type + "_Vehicle");
            var body = root.AddComponent<Rigidbody>();
            body.mass = 1200f;
            root.AddComponent<VehicleController>();

            Material paintMat = MakeMat(paint);
            Material glassMat = MakeMat(new Color(0.15f, 0.25f, 0.35f));
            Material tireMat = MakeMat(new Color(0.08f, 0.08f, 0.08f));

            float length = type == VehicleType.MilitaryTruck ? 6f : type == VehicleType.Buggy ? 3.6f : 4.4f;
            float width = type == VehicleType.MilitaryTruck ? 2.4f : 1.9f;
            float bodyH = type == VehicleType.Buggy ? 0.5f : 0.7f;

            Part(root.transform, "Chassis", new Vector3(0, 0.55f, 0), new Vector3(width, bodyH, length), paintMat);
            Part(root.transform, "Cabin", new Vector3(0, 1.05f, type == VehicleType.MilitaryTruck ? -1.6f : -0.2f),
                 new Vector3(width * 0.85f, 0.6f, length * 0.4f), glassMat);
            if (type == VehicleType.MilitaryTruck)
                Part(root.transform, "CargoBed", new Vector3(0, 0.95f, 1.4f), new Vector3(width * 0.9f, 0.8f, 2.2f), paintMat);

            // Wheels (visual + colliders come from the root Rigidbody).
            float wheelR = type == VehicleType.Buggy ? 0.35f : 0.45f;
            float wz = length * 0.32f;
            Part(root.transform, "WheelFL", new Vector3(-width / 2f, wheelR, -wz), new Vector3(0.3f, wheelR * 2f, 0.3f), tireMat);
            Part(root.transform, "WheelFR", new Vector3(width / 2f, wheelR, -wz), new Vector3(0.3f, wheelR * 2f, 0.3f), tireMat);
            Part(root.transform, "WheelBL", new Vector3(-width / 2f, wheelR, wz), new Vector3(0.3f, wheelR * 2f, 0.3f), tireMat);
            Part(root.transform, "WheelBR", new Vector3(width / 2f, wheelR, wz), new Vector3(0.3f, wheelR * 2f, 0.3f), tireMat);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.6f, 0);
            col.size = new Vector3(width, 1.2f, length);

            // Seat points for the driver + passengers.
            var controller = root.GetComponent<VehicleController>();
            controller.seatPoints = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject seat = new GameObject("Seat_" + i);
                seat.transform.SetParent(root.transform, false);
                seat.transform.localPosition = new Vector3(i % 2 == 0 ? -0.5f : 0.5f, 0.9f, i < 2 ? -0.4f : 1.2f);
                controller.seatPoints[i] = seat.transform;
            }
            controller.maxSeats = 4;

            // Chase camera (disabled until someone drives).
            var camGo = new GameObject("VehicleCamera");
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            cam.depth = 10;
            var chase = camGo.AddComponent<VehicleChaseCamera>();
            chase.vehicle = controller;
            camGo.SetActive(false);
            controller.vehicleCamera = camGo;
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
