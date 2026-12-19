using UnityEngine;

namespace SanAndreasUnity.CustomContent
{
    /// <summary>
    /// Sung custom gan tren camera (view-model tu CustomWeaponDefinition).
    /// Ban hitscan tu tam camera: co giat tam, dan, nap dan va tia dan hien thi.
    /// Sat thuong gui qua SendMessageUpwards("TakeDamage", ...) cho object trung.
    /// </summary>
    public class CustomWeapon : MonoBehaviour
    {
        public CustomWeaponDefinition Definition { get; private set; }
        public bool Equipped { get; private set; }
        public int AmmoInMag { get; private set; }

        Transform muzzle;
        Light muzzleFlash;
        Vector3 baseLocalPos;
        float nextFireTime;
        float reloadEndTime;
        bool reloading;
        float recoilKick;

        public void Setup(CustomWeaponDefinition definition, Transform muzzle, Light muzzleFlash)
        {
            Definition = definition;
            this.muzzle = muzzle;
            this.muzzleFlash = muzzleFlash;
            baseLocalPos = transform.localPosition;
            if (Definition != null)
            {
                AmmoInMag = Definition.magazineSize;
            }
        }

        public void SetEquipped(bool equipped)
        {
            Equipped = equipped;
            gameObject.SetActive(equipped);
            if (equipped && Definition != null)
            {
                AmmoInMag = Definition.magazineSize;
                reloading = false;
            }
        }

        void StartReload()
        {
            if (Definition == null || reloading)
            {
                return;
            }
            reloading = true;
            reloadEndTime = Time.time + Definition.reloadSeconds;
        }

        void Update()
        {
            // Hoi luc giat
            if (recoilKick > 0.0005f)
            {
                recoilKick *= Mathf.Exp(-10f * Time.deltaTime);
                transform.localPosition = baseLocalPos + Vector3.back * recoilKick;
            }
            else if (transform.localPosition != baseLocalPos)
            {
                transform.localPosition = baseLocalPos;
            }

            if (muzzleFlash != null && muzzleFlash.intensity > 0f)
            {
                muzzleFlash.intensity = Mathf.Max(0f, muzzleFlash.intensity - Time.deltaTime * 60f);
            }

            if (!Equipped || Definition == null)
            {
                return;
            }

            if (reloading && Time.time >= reloadEndTime)
            {
                reloading = false;
                AmmoInMag = Definition.magazineSize;
            }

            if (Input.GetKeyDown(KeyCode.R) && !reloading && AmmoInMag < Definition.magazineSize)
            {
                StartReload();
            }

            bool wantFire = Definition.automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
            if (wantFire && !reloading && Time.time >= nextFireTime)
            {
                if (AmmoInMag <= 0)
                {
                    StartReload();
                }
                else
                {
                    Shoot();
                }
            }
        }

        void Shoot()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            AmmoInMag--;
            nextFireTime = Time.time + 1f / Mathf.Max(0.01f, Definition.shotsPerSecond);
            recoilKick = 0.035f;

            float t = Mathf.Tan(Definition.spreadDegrees * Mathf.Deg2Rad);
            Vector3 dir = (cam.transform.forward
                + cam.transform.right * Random.Range(-t, t)
                + cam.transform.up * Random.Range(-t, t)).normalized;

            Vector3 endPoint = cam.transform.position + dir * Definition.range;
            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, dir, out hit, Definition.range))
            {
                endPoint = hit.point;
                if (hit.rigidbody != null)
                {
                    hit.rigidbody.AddForce(dir * (Definition.damage * 2f), ForceMode.Impulse);
                }
                hit.collider.SendMessageUpwards("TakeDamage", Definition.damage, SendMessageOptions.DontRequireReceiver);
                SpawnImpact(endPoint);
            }

            Vector3 start = muzzle != null ? muzzle.position : cam.transform.position + dir * 0.5f;
            SpawnTracer(start, endPoint);

            if (muzzleFlash != null)
            {
                muzzleFlash.intensity = 8f;
            }
        }

        static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        void SpawnTracer(Vector3 from, Vector3 to)
        {
            float len = Vector3.Distance(from, to);
            if (len < 0.05f)
            {
                return;
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Tracer";
            StripCollider(go);
            go.transform.position = (from + to) * 0.5f;
            go.transform.LookAt(to);
            go.transform.localScale = new Vector3(0.025f, 0.025f, len);
            var rend = go.GetComponent<Renderer>();
            if (rend != null && Definition != null)
            {
                rend.material.color = Definition.tracerColor;
            }
            Destroy(go, 0.06f);
        }

        void SpawnImpact(Vector3 point)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Impact";
            StripCollider(go);
            go.transform.position = point;
            go.transform.localScale = Vector3.one * 0.09f;
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(1f, 0.80f, 0.30f);
            }
            Destroy(go, 0.12f);
        }

        void OnGUI()
        {
            if (!Equipped || Definition == null)
            {
                return;
            }
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = 22;
            style.fontStyle = FontStyle.Bold;
            style.alignment = TextAnchor.MiddleRight;
            string text = reloading ? "RELOADING..." : $"{Definition.displayName}   {AmmoInMag} / ∞";
            GUI.Label(new Rect(Screen.width - 260f, Screen.height - 60f, 240f, 34f), text, style);
        }
    }
}
