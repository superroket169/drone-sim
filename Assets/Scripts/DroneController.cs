using UnityEngine;

namespace DroneSim
{
    public class DroneController : MonoBehaviour
    {
        const float PhysicsRate = 200f;   // Hz
        const float MaxArmThrottle = 0.05f;
        const int MotorCount = 4;

        // X frame seen from above, +Z forward: front right, front left, rear right, rear left.
        // Each entry is (x, z) of the motor divided by armLength / sqrt(2).
        static readonly Vector2[] MotorDirections =
        {
            new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f)
        };

        // Sign of the drag torque each prop puts on the body around +Y. Diagonal motors spin the same way.
        static readonly float[] MotorSpin = { 1f, -1f, -1f, 1f };

        public bool Armed { get; private set; }

        // Where the drone was placed in the scene. Reset returns here.
        public Vector3 SpawnPoint { get; private set; }

        Quaternion spawnRotation;

        Rigidbody body;
        DroneInput input;

        // Fraction of one motor's max thrust: what the mixer asks for, and what the motor gives after spin-up lag.
        readonly float[] motorTarget = new float[MotorCount];
        readonly float[] motorThrust = new float[MotorCount];

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            input = GetComponent<DroneInput>();
            SpawnPoint = transform.position;
            spawnRotation = transform.rotation;

            Time.fixedDeltaTime = 1f / PhysicsRate;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = 50f; // rad/s, the default of 7 would cap the rates
            body.linearDamping = 0f;       // drag is applied in ApplyDrag
            body.angularDamping = 0f;      // rotation is slowed only by the motors
            body.centerOfMass = Vector3.zero; // the mixer assumes motors are placed around this point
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

            // Set every step so an F5 config reload takes effect. A manual tensor replaces the one Unity derives from the collider.
            body.mass = config.mass;
            body.inertiaTensor = config.inertia;
            body.inertiaTensorRotation = Quaternion.identity;

            ApplyDrag(config);

            if (Armed)
                Mix(config, RateControlTorque(config));
            else
                System.Array.Clear(motorTarget, 0, MotorCount);

            UpdateMotors(config);
            ApplyMotorForces(config);
        }

        static float MaxMotorThrust(DroneConfig config)
        {
            return config.thrustToWeight * config.mass * Physics.gravity.magnitude / MotorCount;
        }

        // Thrust of a motor running at the given command (0..1), as a fraction of its max thrust.
        static float ThrustFraction(float command, DroneConfig config)
        {
            return Mathf.Pow(Mathf.Clamp01(command), config.thrustExponent);
        }

        void ApplyDrag(DroneConfig config)
        {
            Vector3 velocity = body.linearVelocity;
            body.AddForce(-velocity * (config.linearDrag + config.quadraticDrag * velocity.magnitude));
        }

        // Acro mode: sticks set the rotation speed, not the angle. Returns the body-frame torque (N·m) the motors should make.
        Vector3 RateControlTorque(DroneConfig config)
        {
            SimConfig sim = SimConfig.Current;

            // Unity is left-handed: +X pitches the nose down, +Y yaws right, +Z rolls left.
            Vector3 target = new Vector3(
                BetaflightRate(input.Pitch, sim.pitch),
                BetaflightRate(input.Yaw, sim.yaw),
                -BetaflightRate(input.Roll, sim.roll)) * Mathf.Deg2Rad;

            Vector3 current = Quaternion.Inverse(body.rotation) * body.angularVelocity;
            Vector3 acceleration = Vector3.Scale(target - current, config.rateGain);
            return Vector3.Scale(acceleration, config.inertia);
        }

        // Turns throttle and the wanted torque into motor targets that stay within [idle, full].
        // Roll and pitch come first and may move the throttle (airmode): at zero throttle the motors
        // are raised so the drone can still roll and pitch. Yaw gets what is left.
        void Mix(DroneConfig config, Vector3 torque)
        {
            float motorMax = MaxMotorThrust(config);
            float offset = config.armLength / Mathf.Sqrt(2f); // motor distance from center along x and along z
            float minThrust = ThrustFraction(config.idleThrottle, config);
            float range = 1f - minThrust;

            // Torque of a vertical force at (x, 0, z) is (-z·F, 0, x·F), so each motor
            // adds -z·T to the pitch torque and x·T to the roll torque.
            float rpLow = float.MaxValue, rpHigh = float.MinValue;
            for (int i = 0; i < MotorCount; i++)
            {
                Vector2 dir = MotorDirections[i];
                motorTarget[i] = (-dir.y * torque.x + dir.x * torque.z) / (MotorCount * offset * motorMax);
                rpLow = Mathf.Min(rpLow, motorTarget[i]);
                rpHigh = Mathf.Max(rpHigh, motorTarget[i]);
            }

            float rpRange = rpHigh - rpLow;
            if (rpRange > range)
            {
                float scale = range / rpRange;
                for (int i = 0; i < MotorCount; i++)
                    motorTarget[i] *= scale;
                rpRange = range;
            }

            float collective = Mathf.Clamp(ThrustFraction(input.Throttle, config), minThrust - rpLow, 1f - rpHigh);

            // Prop drag is weak, so yaw saturates easily. It only gets the room left around the collective;
            // letting it push the collective up would make every full yaw stick a hard climb.
            float yaw = torque.y / (MotorCount * config.yawTorquePerThrust * motorMax);
            float yawLimit = Mathf.Max(0f, Mathf.Min(collective + rpLow - minThrust, 1f - collective - rpHigh));
            yaw = Mathf.Clamp(yaw, -yawLimit, yawLimit);

            for (int i = 0; i < MotorCount; i++)
                motorTarget[i] += collective + MotorSpin[i] * yaw;
        }

        void UpdateMotors(DroneConfig config)
        {
            // First-order lag; a time constant of 0 makes the motors instant.
            float blend = config.motorTimeConstant > 0f
                ? 1f - Mathf.Exp(-Time.fixedDeltaTime / config.motorTimeConstant)
                : 1f;

            for (int i = 0; i < MotorCount; i++)
                motorThrust[i] += (motorTarget[i] - motorThrust[i]) * blend;
        }

        void ApplyMotorForces(DroneConfig config)
        {
            float motorMax = MaxMotorThrust(config);
            float offset = config.armLength / Mathf.Sqrt(2f);
            Quaternion rotation = body.rotation;
            Vector3 up = rotation * Vector3.up;
            float yawTorque = 0f;

            for (int i = 0; i < MotorCount; i++)
            {
                Vector2 dir = MotorDirections[i];
                float thrust = motorThrust[i] * motorMax;
                Vector3 position = body.worldCenterOfMass + rotation * new Vector3(dir.x * offset, 0f, dir.y * offset);

                body.AddForceAtPosition(up * thrust, position);
                yawTorque += MotorSpin[i] * config.yawTorquePerThrust * thrust;
            }

            body.AddRelativeTorque(0f, yawTorque, 0f);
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
            System.Array.Clear(motorTarget, 0, MotorCount);
            System.Array.Clear(motorThrust, 0, MotorCount);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;

            // Interpolation keeps its own pose, so teleport the rigidbody as well as the transform.
            body.position = SpawnPoint;
            body.rotation = spawnRotation;
            transform.SetPositionAndRotation(SpawnPoint, spawnRotation);
        }

        // TODO: remove when the UI Toolkit OSD is added.
        void OnGUI()
        {
            float speed = body.linearVelocity.magnitude * 3.6f;
            GUI.Label(new Rect(10f, 80f, 300f, 100f),
                $"{(Armed ? "ARMED" : "DISARMED")}\nSpeed: {speed:F0} km/h\nAltitude: {transform.position.y:F1} m\n" +
                $"Motors FL {motorThrust[1]:F2}  FR {motorThrust[0]:F2}\n" +
                $"Motors RL {motorThrust[3]:F2}  RR {motorThrust[2]:F2}");
        }
    }
}
