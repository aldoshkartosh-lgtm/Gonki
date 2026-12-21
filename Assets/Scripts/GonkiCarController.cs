using UnityEngine;

namespace Gonki
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GonkiCarController : MonoBehaviour
    {
        [Header("Driving")]
        [SerializeField] private float acceleration = 9500f;
        [SerializeField] private float reverseForce = 4500f;
        [SerializeField] private float steeringSpeed = 95f;
        [SerializeField] private float maxSpeedKmh = 220f;
        [SerializeField] private float brakeForce = 12000f;
        [Header("Stability")]
        [SerializeField] private Transform centerOfMass;
        [SerializeField] private float downforce = 45f;
        private Rigidbody body;
        private float steer;
        private float throttle;
        private bool braking;

        public float SpeedKmh => body == null ? 0f : body.linearVelocity.magnitude * 3.6f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 1350f;
            body.linearDamping = 0.025f;
            body.angularDamping = 1.8f;
            if (centerOfMass != null)
                body.centerOfMass = transform.InverseTransformPoint(centerOfMass.position);
        }

        private void Update()
        {
            // Keyboard fallback for editor testing; mobile UI will feed the same inputs.
            steer = Input.GetAxis("Horizontal");
            throttle = Input.GetAxis("Vertical");
            braking = Input.GetKey(KeyCode.Space);
        }

        public void SetMobileInput(float steering, float gas, bool brake)
        {
            steer = Mathf.Clamp(steering, -1f, 1f);
            throttle = Mathf.Clamp(gas, -1f, 1f);
            braking = brake;
        }

        private void FixedUpdate()
        {
            float speed = body.linearVelocity.magnitude;
            float speedFactor = Mathf.Clamp01(1f - speed / (maxSpeedKmh / 3.6f));
            Vector3 localVelocity = transform.InverseTransformDirection(body.linearVelocity);
            float drive = throttle >= 0f ? throttle * acceleration : throttle * reverseForce;
            body.AddForce(transform.forward * drive * speedFactor, ForceMode.Force);
            body.AddForce(-transform.up * downforce * speed, ForceMode.Force);
            if (braking)
                body.AddForce(-body.linearVelocity.normalized * brakeForce, ForceMode.Force);

            float steeringAuthority = Mathf.Clamp01(speed / 5f);
            float yaw = steer * steeringSpeed * steeringAuthority * Time.fixedDeltaTime;
            if (speed > 0.5f)
                body.MoveRotation(body.rotation * Quaternion.Euler(0f, yaw, 0f));

            // Reduce sideways skating without making the car feel locked to rails.
            Vector3 lateral = transform.right * localVelocity.x;
            body.AddForce(-lateral * Mathf.Lerp(1.5f, 4.5f, Mathf.Clamp01(speed / 25f)), ForceMode.Acceleration);
        }
    }
}
