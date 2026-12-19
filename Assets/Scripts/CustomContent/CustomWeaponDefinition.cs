using UnityEngine;

namespace SanAndreasUnity.CustomContent
{
    /// <summary>
    /// Dinh nghia mot vu khi custom (khong can model GTA goc):
    /// sat thuong, toc do ban, tam ban, do tan, bang dan va mau lung sung.
    /// Tao asset moi bang menu: SanAndreasUnity > Custom Content > Create Weapon Definition.
    /// </summary>
    [CreateAssetMenu(menuName = "SanAndreasUnity/Custom Content/Weapon Definition", fileName = "NewCustomWeapon")]
    public class CustomWeaponDefinition : ScriptableObject
    {
        [Header("General")]
        public string displayName = "My Custom Weapon";

        [Header("Stats")]
        public float damage = 25f;
        public float shotsPerSecond = 6f;
        public float range = 120f;
        public float spreadDegrees = 1.2f;
        public int magazineSize = 30;
        public float reloadSeconds = 1.6f;
        public bool automatic = true;

        [Header("Appearance")]
        public Color bodyColor = new Color(0.16f, 0.17f, 0.20f);
        public Color accentColor = new Color(0.90f, 0.55f, 0.10f);
        public Color tracerColor = new Color(1f, 0.85f, 0.35f);

        static GameObject AddBox(Transform parent, Vector3 localPos, Vector3 scale, Color color, string goName, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = goName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rotation.HasValue)
            {
                go.transform.localRotation = rotation.Value;
            }
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = color;
            }
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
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
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
            return go;
        }

        /// <summary>
        /// Dung sung tu cac khoi nguyen thuy, gan vao parent (thuong la Camera.main) lam view-model.
        /// Tra ve Transform dau nong (muzzle). Moi collider tren cac khoi deu bi huy de tia ban khong tu ban vao sung.
        /// </summary>
        public GameObject BuildViewModel(Transform parent, out Transform muzzle)
        {
            var root = new GameObject(string.IsNullOrEmpty(displayName) ? "CustomWeapon" : displayName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0.26f, -0.24f, 0.45f);
            root.transform.localRotation = Quaternion.identity;

            AddBox(root.transform, Vector3.zero, new Vector3(0.09f, 0.13f, 0.44f), bodyColor, "Receiver");
            AddBox(root.transform, new Vector3(0f, 0.045f, 0.02f), new Vector3(0.095f, 0.02f, 0.24f), accentColor, "AccentRail");
            AddBox(root.transform, new Vector3(0f, 0.01f, 0.30f), new Vector3(0.07f, 0.09f, 0.22f), bodyColor, "Handguard");
            AddCylinder(root.transform, new Vector3(0f, 0.03f, 0.38f), new Vector3(0.045f, 0.34f, 0.045f),
                Quaternion.Euler(90f, 0f, 0f), new Color(0.10f, 0.10f, 0.12f), "Barrel");
            AddBox(root.transform, new Vector3(0f, -0.13f, 0.06f), new Vector3(0.07f, 0.16f, 0.09f), bodyColor, "Grip",
                Quaternion.Euler(18f, 0f, 0f));
            AddBox(root.transform, new Vector3(0f, -0.15f, 0.24f), new Vector3(0.06f, 0.18f, 0.10f), accentColor, "Magazine",
                Quaternion.Euler(-12f, 0f, 0f));
            AddBox(root.transform, new Vector3(0f, 0.01f, -0.28f), new Vector3(0.07f, 0.10f, 0.18f), bodyColor, "Stock");
            AddBox(root.transform, new Vector3(0f, 0.12f, 0.05f), new Vector3(0.03f, 0.07f, 0.03f), accentColor, "Sight");

            var muzzleObj = new GameObject("Muzzle");
            muzzleObj.transform.SetParent(root.transform, false);
            muzzleObj.transform.localPosition = new Vector3(0f, 0.03f, 0.56f);
            muzzle = muzzleObj.transform;

            var flash = muzzleObj.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.75f, 0.35f);
            flash.range = 7f;
            flash.intensity = 0f;

            return root;
        }
    }
}
