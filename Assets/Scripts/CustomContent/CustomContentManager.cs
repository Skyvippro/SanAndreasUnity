using System.Collections.Generic;
using SanAndreasUnity.Behaviours;
using UnityEngine;

namespace SanAndreasUnity.CustomContent
{
    /// <summary>
    /// Quan ly noi dung custom khi choi thu (development):
    /// - F1: spawn xe custom tiep theo truoc camera va lai luon
    /// - Tab: chuyen sang xe custom ke tiep dang lai
    /// - X: thoat khoi xe dang lai | F4: xoa xe dang lai
    /// - G: trang bi vu khi custom tiep theo | H: cat vu khi
    /// Component tu tao khi vao scene neu chua co (RuntimeInitializeOnLoadMethod).
    /// </summary>
    public class CustomContentManager : MonoBehaviour
    {
        public static CustomContentManager Instance { get; private set; }

        public List<CustomVehicleDefinition> vehicleDefinitions = new List<CustomVehicleDefinition>();
        public List<CustomWeaponDefinition> weaponDefinitions = new List<CustomWeaponDefinition>();

        readonly List<CustomVehicleController> spawnedVehicles = new List<CustomVehicleController>();
        readonly List<Component> disabledCameraBehaviours = new List<Component>();

        CustomVehicleController drivenVehicle;
        CustomWeapon equippedWeapon;
        int nextVehicleIndex;
        int nextWeaponIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindObjectOfType<CustomContentManager>() == null)
            {
                var go = new GameObject("CustomContentManager (dev)");
                go.AddComponent<CustomContentManager>();
            }
        }

        void Awake()
        {
            Instance = this;
            EnsureDefaultDefinitions();
        }

        void EnsureDefaultDefinitions()
        {
            if (vehicleDefinitions == null || vehicleDefinitions.Count == 0)
            {
                var sport = ScriptableObject.CreateInstance<CustomVehicleDefinition>();
                sport.displayName = "Test Sportscar";
                sport.topSpeedKmh = 190f;
                sport.acceleration = 18f;
                sport.bodyColor = new Color(0.75f, 0.12f, 0.12f);
                sport.sportySpoiler = true;
                vehicleDefinitions.Add(sport);

                var pickup = ScriptableObject.CreateInstance<CustomVehicleDefinition>();
                pickup.displayName = "Test Pickup";
                pickup.topSpeedKmh = 140f;
                pickup.acceleration = 12f;
                pickup.bodyLength = 5.2f;
                pickup.bodyWidth = 2.1f;
                pickup.bodyHeight = 0.9f;
                pickup.wheelRadius = 0.42f;
                pickup.mass = 1600f;
                pickup.bodyColor = new Color(0.85f, 0.85f, 0.88f);
                pickup.accentColor = new Color(0.20f, 0.20f, 0.22f);
                vehicleDefinitions.Add(pickup);
            }

            if (weaponDefinitions == null || weaponDefinitions.Count == 0)
            {
                var rifle = ScriptableObject.CreateInstance<CustomWeaponDefinition>();
                rifle.displayName = "Test Rifle";
                rifle.damage = 25f;
                rifle.shotsPerSecond = 6f;
                rifle.magazineSize = 30;
                rifle.automatic = true;
                weaponDefinitions.Add(rifle);

                var mg = ScriptableObject.CreateInstance<CustomWeaponDefinition>();
                mg.displayName = "Test MG";
                mg.damage = 12f;
                mg.shotsPerSecond = 12f;
                mg.spreadDegrees = 2.5f;
                mg.magazineSize = 100;
                mg.accentColor = new Color(0.90f, 0.45f, 0.10f);
                weaponDefinitions.Add(mg);
            }
        }

        public static CustomVehicleController SpawnVehicle(CustomVehicleDefinition definition, Vector3 position, Quaternion rotation)
        {
            if (definition == null)
            {
                return null;
            }
            var go = definition.BuildVehicle(position, rotation);
            return go.GetComponent<CustomVehicleController>();
        }

        public static CustomWeapon EquipWeapon(CustomWeaponDefinition definition, Transform cameraTransform)
        {
            if (definition == null || cameraTransform == null)
            {
                return null;
            }
            Transform muzzle;
            var gunRoot = definition.BuildViewModel(cameraTransform, out muzzle);
            var weapon = gunRoot.AddComponent<CustomWeapon>();
            var flash = muzzle != null ? muzzle.GetComponent<Light>() : null;
            weapon.Setup(definition, muzzle, flash);
            weapon.SetEquipped(true);
            return weapon;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                SpawnNextVehicle();
            }
            else if (Input.GetKeyDown(KeyCode.Tab))
            {
                CycleDrivenVehicle();
            }
            else if (Input.GetKeyDown(KeyCode.X))
            {
                SetDrivenVehicle(null);
            }
            else if (Input.GetKeyDown(KeyCode.F4))
            {
                if (drivenVehicle != null)
                {
                    DespawnVehicle(drivenVehicle);
                }
            }
            else if (Input.GetKeyDown(KeyCode.G))
            {
                EquipNextWeapon();
            }
            else if (Input.GetKeyDown(KeyCode.H))
            {
                HolsterWeapon();
            }
        }

        void SpawnNextVehicle()
        {
            if (vehicleDefinitions == null || vehicleDefinitions.Count == 0)
            {
                return;
            }
            var def = vehicleDefinitions[nextVehicleIndex % vehicleDefinitions.Count];
            nextVehicleIndex++;

            var cam = Camera.main;
            Vector3 pos;
            Quaternion rot;
            if (cam != null)
            {
                Vector3 fwd = cam.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f)
                {
                    fwd = Vector3.forward;
                }
                fwd.Normalize();
                pos = cam.transform.position + fwd * 6f + Vector3.up * 1.2f;
                rot = Quaternion.LookRotation(fwd, Vector3.up);
            }
            else
            {
                pos = transform.position + transform.forward * 6f + Vector3.up * 1.2f;
                rot = transform.rotation;
            }

            var vehicle = SpawnVehicle(def, pos, rot);
            if (vehicle != null)
            {
                spawnedVehicles.Add(vehicle);
                SetDrivenVehicle(vehicle);
                Debug.Log($"[CustomContent] Spawned vehicle '{def.displayName}'. WASD de lai, Tab doi xe, X thoat, F4 xoa xe.");
            }
        }

        void CycleDrivenVehicle()
        {
            spawnedVehicles.RemoveAll(v => v == null);
            if (spawnedVehicles.Count == 0)
            {
                return;
            }
            int idx = drivenVehicle != null ? spawnedVehicles.IndexOf(drivenVehicle) : -1;
            var next = spawnedVehicles[(idx + 1) % spawnedVehicles.Count];
            SetDrivenVehicle(next);
        }

        void DespawnVehicle(CustomVehicleController vehicle)
        {
            if (vehicle == null)
            {
                return;
            }
            spawnedVehicles.Remove(vehicle);
            if (drivenVehicle == vehicle)
            {
                SetDrivenVehicle(null);
            }
            Destroy(vehicle.gameObject);
        }

        void SetDrivenVehicle(CustomVehicleController target)
        {
            if (drivenVehicle != null && drivenVehicle != target)
            {
                drivenVehicle.SetDriven(false);
            }
            drivenVehicle = target;
            RestoreCameraBehaviours();
            if (drivenVehicle != null)
            {
                drivenVehicle.SetDriven(true);
                DisableGameCameraBehaviours();
                TeleportPedToSeat();
            }
        }

        void TeleportPedToSeat()
        {
            if (Ped.Instance == null || drivenVehicle == null)
            {
                return;
            }
            Ped.Instance.transform.position = drivenVehicle.transform.TransformPoint(new Vector3(-0.45f, 0.55f, 0.15f));
            Ped.Instance.transform.rotation = drivenVehicle.transform.rotation;
        }

        void DisableGameCameraBehaviours()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            var behaviours = cam.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                var b = behaviours[i];
                if (b != null && b.enabled && b.GetType().Name.IndexOf("Camera") >= 0)
                {
                    b.enabled = false;
                    disabledCameraBehaviours.Add(b);
                }
            }
        }

        void RestoreCameraBehaviours()
        {
            for (int i = 0; i < disabledCameraBehaviours.Count; i++)
            {
                var b = disabledCameraBehaviours[i];
                if (b != null)
                {
                    b.enabled = true;
                }
            }
            disabledCameraBehaviours.Clear();
        }

        void LateUpdate()
        {
            if (drivenVehicle == null)
            {
                return;
            }

            TeleportPedToSeat();

            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            Vector3 desiredPos = drivenVehicle.transform.TransformPoint(new Vector3(0f, 3.4f, -8f));
            float t = 1f - Mathf.Exp(-6f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desiredPos, t);
            Vector3 lookAt = drivenVehicle.transform.TransformPoint(new Vector3(0f, 1f, 4f));
            cam.transform.LookAt(lookAt);
        }

        void EquipNextWeapon()
        {
            if (weaponDefinitions == null || weaponDefinitions.Count == 0 || Camera.main == null)
            {
                return;
            }
            var def = weaponDefinitions[nextWeaponIndex % weaponDefinitions.Count];
            nextWeaponIndex++;
            HolsterWeapon();
            equippedWeapon = EquipWeapon(def, Camera.main.transform);
            if (equippedWeapon != null)
            {
                Debug.Log($"[CustomContent] Equipped weapon '{def.displayName}'. Chuot trai de ban, R de nap dan, H de cat.");
            }
        }

        void HolsterWeapon()
        {
            if (equippedWeapon != null)
            {
                equippedWeapon.SetEquipped(false);
                Destroy(equippedWeapon.gameObject);
                equippedWeapon = null;
            }
        }

        void OnGUI()
        {
            if (drivenVehicle == null && equippedWeapon == null)
            {
                return;
            }
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = 14;
            string lines = "";
            if (drivenVehicle != null && drivenVehicle.Definition != null)
            {
                lines += $"Xe: {drivenVehicle.Definition.displayName}  (WASD lai, Space phanh tay, Tab doi xe, X thoat, F4 xoa)\n";
            }
            lines += "F1 spawn xe  |  G doi vu khi  |  H cat vu khi";
            GUI.Label(new Rect(12f, 12f, 560f, 44f), lines, style);
        }

        public CustomVehicleController SpawnVehicleAndDrive(CustomVehicleDefinition definition, Vector3 position, Quaternion rotation)
        {
            var vehicle = SpawnVehicle(definition, position, rotation);
            if (vehicle != null)
            {
                spawnedVehicles.Add(vehicle);
                SetDrivenVehicle(vehicle);
            }
            return vehicle;
        }

        public CustomWeapon EquipWeaponByDefinition(CustomWeaponDefinition definition)
        {
            if (definition == null || Camera.main == null)
            {
                return null;
            }
            HolsterWeapon();
            equippedWeapon = EquipWeapon(definition, Camera.main.transform);
            return equippedWeapon;
        }

        public void DespawnAllVehicles()
        {
            while (spawnedVehicles.Count > 0)
            {
                DespawnVehicle(spawnedVehicles[0]);
            }
        }

        void OnDestroy()
        {
            RestoreCameraBehaviours();
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
