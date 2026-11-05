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
            GameObject drone = CreateDrone();
            SetupCamera(drone);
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

        // TODO: replace the boxes with a low-poly model.
        static GameObject CreateDrone()
        {
            Vector3 bodySize = new Vector3(0.25f, 0.06f, 0.25f);

            var drone = new GameObject("Drone");
            drone.transform.position = SimConfig.Current.world.spawnPoint;
            drone.AddComponent<BoxCollider>().size = bodySize;

            CreateDronePart(drone.transform, "Body", bodySize, Vector3.zero, new Color(0.9f, 0.3f, 0.2f));
            CreateDronePart(drone.transform, "FrontMarker", new Vector3(0.08f, 0.02f, 0.04f), new Vector3(0f, 0.04f, 0.1f), Color.yellow);

            drone.AddComponent<Rigidbody>();
            drone.AddComponent<DroneInput>();
            drone.AddComponent<DroneController>();
            return drone;
        }

        static void CreateDronePart(Transform parent, string name, Vector3 size, Vector3 localPosition, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;

            // Destroy would wait until the end of the frame and the box would join the drone's rigidbody until then.
            Object.DestroyImmediate(part.GetComponent<Collider>());

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().material.color = color;
        }

        static void SetupCamera(GameObject drone)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.nearClipPlane = 0.05f;
            cam.gameObject.AddComponent<DroneCamera>().Init(drone.transform, drone.GetComponent<DroneInput>());
        }
    }
}
