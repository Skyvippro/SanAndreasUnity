using System.Collections.Generic;
using UnityEngine;

namespace SanAndreasUnity.CustomContent
{
    /// <summary>
    /// Dinh nghia mot xe custom (khong can model GTA goc):
    /// thong so lai xe + kich thuoc + mau sac, dung de dung GameObject xe tu cac khoi nguyen thuy.
    /// Tao asset moi bang menu: SanAndreasUnity > Custom Content > Create Vehicle Definition.
    /// </summary>
    [CreateAssetMenu(menuName = "SanAndreasUnity/Custom Content/Vehicle Definition", fileName = "NewCustomVehicle")]
    public class CustomVehicleDefinition : ScriptableObject
    {
        [Header("General")]
        public string displayName = "My Custom Car";

        [Header("Performance")]
        public float topSpeedKmh = 180f;
        public float acceleration = 14f;      // m/s^2
        public float brakeDeceleration = 24f; // m/s^2
        public float reverseTopSpeedKmh = 40f;
        public float maxSteeringRateDeg = 55f; // do/giay (toc do quay vo-lang)
        public float maxSteeringAngleDeg = 32f; // goc beo banh truoc (hien thi)
        public float mass = 1200f;

        [Header("Dimensions (m)")]
        public float bodyLength = 4.4f; // truc Z (huong tien ve phia truoc)
        public float bodyWidth = 1.9f;
        public float bodyHeight = 0.75f;
        public float wheelRadius = 0.36f;
        public float wheelThickness = 0.24f;

        [Header("Appearance")]
        public Color bodyColor = new Color(0.75f, 0.12f, 0.12f);
        public Color accentColor = Color.black;
        public Color glassColor = new Color(0.10f, 0.16f, 0.24f);
        public bool sportySpoiler = false;

        static GameObject AddBox(Transform parent, Vector3 localPos, Vector3 scale, Color color, string goName)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = goName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = color;
            }
            return go;
        }

        static GameObject AddCylinder(Transform parent, Vector3 localPos, Vector3 scale, Quaternion rotation, Color color, string goName)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = goName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation;
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = color;
            }
            return go;
        }

        static GameObject MakePivot(Transform parent, Vector3 localPos, string goName)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        /// <summary>
        /// Dung xe tu cac khoi nguyen thuy theo dinh nghia nay, gan san CustomVehicleController.
        /// </summary>
        public GameObject BuildVehicle(Vector3 position, Quaternion rotation)
        {
            var root = new GameObject(string.IsNullOrEmpty(displayName) ? "CustomVehicle" : displayName);
            root.transform.position = position;
            root.transform.rotation = rotation;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.centerOfMass = new Vector3(0f, 0.45f, 0f);
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            float w = bodyWidth, l = bodyLength, h = bodyHeight;
            float groundY = wheelRadius;
            float bodyY = groundY + h * 0.30f;

            // Than xe + mui nhuoc dat
            AddBox(root.transform, new Vector3(0f, bodyY, 0f), new Vector3(w, h * 0.55f, l), bodyColor, "Body");
            AddBox(root.transform, new Vector3(0f, bodyY + h * 0.42f, -l * 0.06f), new Vector3(w * 0.82f, h * 0.42f, l * 0.46f), glassColor, "Cabin");
            AddBox(root.transform, new Vector3(0f, bodyY + h * 0.10f, l * 0.50f), new Vector3(w, h * 0.28f, 0.10f), accentColor, "FrontBumper");
            AddBox(root.transform, new Vector3(0f, bodyY + h * 0.10f, -l * 0.50f), new Vector3(w, h * 0.28f, 0.10f), accentColor, "RearBumper");
            AddBox(root.transform, new Vector3(0f, bodyY - h * 0.05f, 0f), new Vector3(w * 1.01f, h * 0.12f, l * 0.7f), accentColor, "Skirt");

            // Den truoc / den sau
            AddBox(root.transform, new Vector3(-w * 0.30f, bodyY + h * 0.28f, l * 0.505f), new Vector3(0.30f, 0.12f, 0.05f), new Color(1f, 0.95f, 0.70f), "HeadlightL");
            AddBox(root.transform, new Vector3(w * 0.30f, bodyY + h * 0.28f, l * 0.505f), new Vector3(0.30f, 0.12f, 0.05f), new Color(1f, 0.95f, 0.70f), "HeadlightR");
            AddBox(root.transform, new Vector3(-w * 0.30f, bodyY + h * 0.28f, -l * 0.505f), new Vector3(0.30f, 0.12f, 0.05f), new Color(1f, 0.15f, 0.15f), "TaillightL");
            AddBox(root.transform, new Vector3(w * 0.30f, bodyY + h * 0.28f, -l * 0.505f), new Vector3(0.30f, 0.12f, 0.05f), new Color(1f, 0.15f, 0.15f), "TaillightR");

            if (sportySpoiler)
            {
                AddBox(root.transform, new Vector3(-w * 0.32f, bodyY + h * 0.55f, -l * 0.44f), new Vector3(0.08f, 0.28f, 0.08f), accentColor, "SpoilerPillarL");
                AddBox(root.transform, new Vector3(w * 0.32f, bodyY + h * 0.55f, -l * 0.44f), new Vector3(0.08f, 0.28f, 0.08f), accentColor, "SpoilerPillarR");
                AddBox(root.transform, new Vector3(0f, bodyY + h * 0.72f, -l * 0.44f), new Vector3(w * 0.9f, 0.06f, 0.30f), bodyColor, "SpoilerWing");
            }

            // Ong xa
            AddCylinder(root.transform, new Vector3(w * 0.28f, groundY * 0.7f, -l * 0.52f), new Vector3(0.11f, 0.22f, 0.11f),
                Quaternion.Euler(90f, 0f, 0f), new Color(0.35f, 0.35f, 0.38f), "Exhaust");

            // Banh xe: truoc co steer pivot, tat ca co spin pivot de quay
            var spinPivots = new List<Transform>();
            var steerPivots = new List<Transform>();
            float wheelX = w * 0.5f - wheelThickness * 0.25f;
            float frontZ = l * 0.32f;
            float rearZ = -l * 0.32f;
            AddWheel(root.transform, new Vector3(-wheelX, groundY, frontZ), true, spinPivots, steerPivots);
            AddWheel(root.transform, new Vector3(wheelX, groundY, frontZ), true, spinPivots, steerPivots);
            AddWheel(root.transform, new Vector3(-wheelX, groundY, rearZ), false, spinPivots, steerPivots);
            AddWheel(root.transform, new Vector3(wheelX, groundY, rearZ), false, spinPivots, steerPivots);

            var controller = root.AddComponent<CustomVehicleController>();
            controller.Configure(this, spinPivots.ToArray(), steerPivots.ToArray());
            return root;
        }

        void AddWheel(Transform parent, Vector3 pos, bool steered, List<Transform> spinPivots, List<Transform> steerPivots)
        {
            var steerPivot = MakePivot(parent, pos, steered ? "SteerPivot" : "RearPivot");
            if (steered)
            {
                steerPivots.Add(steerPivot.transform);
            }

            var spinPivot = MakePivot(steerPivot.transform, Vector3.zero, "SpinPivot");
            spinPivots.Add(spinPivot.transform);

            float d = wheelRadius * 2f;
            var wheel = AddCylinder(spinPivot.transform, Vector3.zero, new Vector3(d, wheelThickness, d),
                Quaternion.Euler(0f, 0f, 90f), new Color(0.08f, 0.08f, 0.09f), "Wheel");
            AddCylinder(wheel.transform, Vector3.zero, new Vector3(0.55f, 1.02f, 0.55f),
                Quaternion.identity, new Color(0.65f, 0.67f, 0.70f), "Hub");
        }
    }
}
