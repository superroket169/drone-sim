using UnityEngine;

namespace DroneSim
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SimConfig.Reload();
            EnsureLight();
            CreateGround();
            Transform placeholder = CreatePlaceholderDrone();
            placeholder.gameObject.AddComponent<DroneInput>();
            SetupCamera(placeholder);
        }

        static void EnsureLight()
        {
            // SampleScene already ships a directional light; only create one if it is missing.
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional)
                    return;

            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void CreateGround()
        {
            WorldConfig world = SimConfig.Current.world;

            // Unity's plane primitive is 10x10 units, so scale = size / 10.
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            float scale = world.groundSize / 10f;
            ground.transform.localScale = new Vector3(scale, 1f, scale);
            ground.GetComponent<Renderer>().material.color = world.groundColor;
        }

        // TODO: replace with the real drone in the physics stage.
        static Transform CreatePlaceholderDrone()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Drone";
            cube.transform.position = SimConfig.Current.world.spawnPoint;
            cube.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            cube.GetComponent<Renderer>().material.color = new Color(0.9f, 0.3f, 0.2f);
            return cube.transform;
        }

        static void SetupCamera(Transform target)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.nearClipPlane = 0.05f;
            cam.transform.position = target.position + SimConfig.Current.camera.offset;
            cam.transform.LookAt(target);
        }
    }
}
