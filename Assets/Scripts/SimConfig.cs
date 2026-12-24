using System;
using System.IO;
using UnityEngine;

namespace DroneSim
{
    [Serializable]
    public class WorldConfig
    {
        public Vector3 spawnPoint = new Vector3(0f, 0.05f, 0f);
        public float groundSize = 1000f; // meters, square
        public Color groundColor = new Color(0.35f, 0.45f, 0.3f);
    }

    [Serializable]
    public class CameraConfig
    {
        public float chaseDistance = 2.5f;
        public float chaseHeight = 0.8f;
        public Vector3 fpvOffset = new Vector3(0f, 0.05f, 0.13f); // relative to the drone
        public float fpvUptilt = 25f;                             // degrees
        public float fpvHorizontalFov = 120f;                     // degrees
        public Vector3 groundOffset = new Vector3(0f, 1.7f, -5f); // relative to spawn point
    }

    [Serializable]
    public class DroneConfig
    {
        // Vectors are in body axes: x pitch, y yaw, z roll.
        public float mass = 0.65f;                                     // kg
        public Vector3 inertia = new Vector3(0.003f, 0.005f, 0.003f);  // kg·m²
        public float armLength = 0.11f;                                // m, center to each motor (X frame)
        public float thrustToWeight = 5f;                              // all motors at full / weight
        public float thrustExponent = 2f;                              // motor thrust ∝ command^exponent, 1 is linear
        public float idleThrottle = 0.04f;                             // minimum motor command while armed
        public float yawTorquePerThrust = 0.015f;                      // prop drag torque per newton of thrust (N·m/N)
        public float motorTimeConstant = 0.03f;                        // s, motor spin-up lag, 0 is instant
        public float linearDrag = 0.05f;
        public float quadraticDrag = 0.02f;
        public Vector3 rateGain = new Vector3(40f, 20f, 40f);          // 1/s, how fast rotation speed tracks the sticks
    }

    // Betaflight rate parameters
    [Serializable]
    public class AxisRates
    {
        public float rcRate = 1f;
        public float superRate = 0.3f;
        public float expo = 0f;
    }

    [Serializable]
    public class InputConfig
    {
        public float keyboardThrottleRate = 0.4f; // throttle change per second
    }

    [Serializable]
    public class SimConfig
    {
        public WorldConfig world = new WorldConfig();
        public CameraConfig camera = new CameraConfig();
        public InputConfig input = new InputConfig();
        public DroneConfig drone = new DroneConfig();
        public AxisRates roll = new AxisRates();
        public AxisRates pitch = new AxisRates();
        public AxisRates yaw = new AxisRates();

        public static SimConfig Current { get; private set; } = new SimConfig();

        static string FilePath => Path.Combine(Application.streamingAssetsPath, "config.json");

        public static void Reload()
        {
            if (!File.Exists(FilePath))
            {
                Current = new SimConfig();
                Directory.CreateDirectory(Application.streamingAssetsPath);
                File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
                Debug.Log($"[SimConfig] Wrote defaults to {FilePath}");
                return;
            }

            try
            {
                // Fields missing from the file keep their default values.
                Current = JsonUtility.FromJson<SimConfig>(File.ReadAllText(FilePath));
                Debug.Log($"[SimConfig] Loaded {FilePath}");
            }
            catch (Exception e)
            {
                // Keep the broken file as is so the user can fix it; run on defaults meanwhile.
                Current = new SimConfig();
                Debug.LogError($"[SimConfig] Failed to parse {FilePath}, using defaults: {e.Message}");
            }
        }
    }
}
