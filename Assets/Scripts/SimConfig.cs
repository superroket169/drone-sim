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
        public float mass = 0.65f;          // kg
        public float thrustToWeight = 5f;   // full throttle thrust / weight
        public float idleThrottle = 0.04f;  // minimum throttle while armed
        public float linearDrag = 0.05f;
        public float quadraticDrag = 0.02f;
        public float rateResponse = 40f;    // how fast rotation speed tracks the sticks (1/s)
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
        public float keyboardThrottleRate = 0.8f; // throttle change per second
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
