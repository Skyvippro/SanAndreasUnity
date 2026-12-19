using UnityEngine;

namespace SanAndreasUnity.CustomContent
{
    /// <summary>
    /// Bo dieu khien lai xe arcade cho xe custom (doc ban phim moi khi duoc chon lam xe dang lai).
    /// Chi can Rigidbody + cac pivot banh tu CustomVehicleDefinition.BuildVehicle().
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CustomVehicleController : MonoBehaviour
    {
        public CustomVehicleDefinition Definition { get; private set; }
        public bool IsDriven { get; private set; }

        Rigidbody rb;
        Transform[] spinPivots;
        Transform[] steerPivots;
        float steerVisual;
        float currentSpeed;
        float spinAngle;

        public void Configure(CustomVehicleDefinition definition, Transform[] spinPivots, Transform[] steerPivots)
        {
            Definition = definition;
            this.spinPivots = spinPivots;
            this.steerPivots = steerPivots;
            rb = GetComponent<Rigidbody>();
        }

        public void SetDriven(bool driven)
        {
            IsDriven = driven;
            if (!driven)
            {
                steerVisual = 0f;
            }
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (Definition == null)
            {
                // Xe tao bang tay trong Editor chua co Configure(): dung dinh nghia mac dinh theo ten object.
                Definition = ScriptableObject.CreateInstance<CustomVehicleDefinition>();
            }
        }

        void FixedUpdate()
        {
            if (rb == null || Definition == null || !IsDriven)
            {
                return;
            }

            float throttle = Input.GetAxis("Vertical");
            float steer = Input.GetAxis("Horizontal");

            Vector3 fwd = rb.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f)
            {
                return;
            }
            fwd.Normalize();

            float speed = Vector3.Dot(rb.velocity, fwd);
            currentSpeed = speed;
            float topSpeed = Definition.topSpeedKmh / 3.6f;
            float reverseTop = Definition.reverseTopSpeedKmh / 3.6f;

            if (throttle > 0.01f)
            {
                if (speed < topSpeed)
                {
                    rb.AddForce(fwd * (Definition.acceleration * throttle), ForceMode.Acceleration);
                }
            }
            else if (throttle < -0.01f)
            {
                if (speed > 0.5f)
                {
                    // dang tien thi S = phanh
                    rb.AddForce(fwd * (Definition.brakeDeceleration * throttle), ForceMode.Acceleration);
                }
                else if (speed > -reverseTop)
                {
                    rb.AddForce(fwd * (Definition.acceleration * 0.6f * throttle), ForceMode.Acceleration);
                }
            }
            else
            {
                // troi tu do khi nha ga
                Vector3 v = rb.velocity;
                float damp = Mathf.Max(0f, 1f - 0.7f * Time.fixedDeltaTime);
                v.x *= damp;
                v.z *= damp;
                rb.velocity = v;
            }

            if (Input.GetKey(KeyCode.Space))
            {
                // phanh tay: ham toc ngang manh
                Vector3 v = rb.velocity;
                float damp = Mathf.Max(0f, 1f - 3.5f * Time.fixedDeltaTime);
                v.x *= damp;
                v.z *= damp;
                rb.velocity = v;
            }

            // Gioi han toc do ngang theo huong tieng/lui
            {
                Vector3 vel = rb.velocity;
                Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
                float limit = (throttle < 0f && speed < 0f) ? reverseTop : topSpeed;
                if (horiz.magnitude > limit && horiz.sqrMagnitude > 0.001f)
                {
                    horiz = horiz.normalized * limit;
                    rb.velocity = new Vector3(horiz.x, vel.y, horiz.z);
                    speed = Vector3.Dot(rb.velocity, fwd);
                    currentSpeed = speed;
                }
            }

            // Danh vo-lang: quay yaw theo ti le voi toc do
            if (Mathf.Abs(speed) > 0.15f)
            {
                float factor = Mathf.Clamp01(Mathf.Abs(speed) / 5f) * Mathf.Sign(speed);
                float yawDelta = steer * Definition.maxSteeringRateDeg * factor * Time.fixedDeltaTime;
                Quaternion q = rb.rotation * Quaternion.Euler(0f, yawDelta, 0f);
                Vector3 e = q.eulerAngles;
                rb.MoveRotation(Quaternion.Euler(0f, e.y, 0f));
            }

            steerVisual = steer;
        }

        void Update()
        {
            if (Definition == null)
            {
                return;
            }

            // Banh truoc beo theo vo-lang
            if (steerPivots != null)
            {
                float angle = steerVisual * Definition.maxSteeringAngleDeg;
                for (int i = 0; i < steerPivots.Length; i++)
                {
                    if (steerPivots[i] != null)
                    {
                        steerPivots[i].localRotation = Quaternion.Euler(0f, angle, 0f);
                    }
                }
            }

            // Banh quay theo toc do
            if (spinPivots != null && Definition.wheelRadius > 0.01f)
            {
                spinAngle += (currentSpeed / Definition.wheelRadius) * Mathf.Rad2Deg * Time.deltaTime;
                for (int i = 0; i < spinPivots.Length; i++)
                {
                    if (spinPivots[i] != null)
                    {
                        spinPivots[i].localRotation = Quaternion.Euler(spinAngle % 360f, 0f, 0f);
                    }
                }
            }
        }
    }
}
