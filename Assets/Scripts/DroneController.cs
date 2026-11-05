using UnityEngine;

namespace DroneSim
{
    public class DroneController : MonoBehaviour
    {
        const float PhysicsRate = 200f;   // Hz
        const float MaxArmThrottle = 0.05f;

        public bool Armed { get; private set; }

        Rigidbody body;
        DroneInput input;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            input = GetComponent<DroneInput>();

            Time.fixedDeltaTime = 1f / PhysicsRate;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = 50f; // rad/s, the default of 7 would cap the rates
            body.linearDamping = 0f;       // drag is applied in ApplyDrag
        }

        void Update()
        {
            if (input.ArmPressed)
            {
                if (Armed)
                    Armed = false;
                else if (input.Throttle < MaxArmThrottle)
                    Armed = true;
            }

            if (input.ResetPressed)
                ResetDrone();
        }

        void FixedUpdate()
        {
            DroneConfig config = SimConfig.Current.drone;
            body.mass = config.mass;

            ApplyDrag(config);

            if (Armed)
            {
                ApplyThrust(config);
                ApplyRateControl(config);
            }
        }

        void ApplyThrust(DroneConfig config)
        {
            float throttle = Mathf.Max(input.Throttle, config.idleThrottle);
            float maxThrust = config.thrustToWeight * config.mass * Physics.gravity.magnitude;
            body.AddForce(transform.up * (throttle * maxThrust));
        }

        void ApplyDrag(DroneConfig config)
        {
            Vector3 velocity = body.linearVelocity;
            body.AddForce(-velocity * (config.linearDrag + config.quadraticDrag * velocity.magnitude));
        }

        // Acro mode: sticks set the rotation speed, not the angle.
        void ApplyRateControl(DroneConfig config)
        {
            SimConfig sim = SimConfig.Current;

            // Unity is left-handed: +X pitches the nose down, +Y yaws right, +Z rolls left.
            Vector3 target = new Vector3(
                BetaflightRate(input.Pitch, sim.pitch),
                BetaflightRate(input.Yaw, sim.yaw),
                -BetaflightRate(input.Roll, sim.roll)) * Mathf.Deg2Rad;

            Vector3 current = transform.InverseTransformDirection(body.angularVelocity);
            body.AddRelativeTorque((target - current) * config.rateResponse, ForceMode.Acceleration);
        }

        // Same formula as Betaflight's applyBetaflightRates. Returns degrees per second.
        static float BetaflightRate(float stick, AxisRates rates)
        {
            float abs = Mathf.Abs(stick);

            if (rates.expo > 0f)
                stick = stick * abs * abs * abs * rates.expo + stick * (1f - rates.expo);

            float rcRate = rates.rcRate;
            if (rcRate > 2f)
                rcRate += 14.54f * (rcRate - 2f);

            float rate = 200f * rcRate * stick;

            if (rates.superRate > 0f)
                rate /= Mathf.Clamp(1f - abs * rates.superRate, 0.01f, 1f);

            return rate;
        }

        void ResetDrone()
        {
            Armed = false;
            input.ResetThrottle();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;

            // Interpolation keeps its own pose, so teleport the rigidbody as well as the transform.
            Vector3 spawnPoint = SimConfig.Current.world.spawnPoint;
            body.position = spawnPoint;
            body.rotation = Quaternion.identity;
            transform.SetPositionAndRotation(spawnPoint, Quaternion.identity);
        }

        // TODO: remove when the UI Toolkit OSD is added.
        void OnGUI()
        {
            float speed = body.linearVelocity.magnitude * 3.6f;
            GUI.Label(new Rect(10f, 80f, 300f, 60f),
                $"{(Armed ? "ARMED" : "DISARMED")}\nSpeed: {speed:F0} km/h\nAltitude: {transform.position.y:F1} m");
        }
    }
}
