using System;
using System.IO;
using UnityEngine;

namespace DroneSim
{
    [Serializable]
    public class WorldConfig
    {
        public Vector3 spawnPoint = new Vector3(0f, 0.15f, 0f);
        public float groundSize = 1000f; // meters, square
        public Color groundColor = new Color(0.35f, 0.45f, 0.3f);
    }

    [Serializable]
    public class CameraConfig
    {
        public Vector3 offset = new Vector3(0f, 1f, -2.5f); // relative to spawn point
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
