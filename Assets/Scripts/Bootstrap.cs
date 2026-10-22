using UnityEngine;

namespace DroneSim
{
    public static class Bootstrap
    {
        static readonly Vector3 SpawnPoint = new Vector3(0f, 0.15f, 0f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            EnsureLight();
            CreateGround();
            Transform placeholder = CreatePlaceholderDrone();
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
            // Unity's plane primitive is 10x10 units, so scale 100 gives a 1 km x 1 km field.
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            ground.GetComponent<Renderer>().material.color = new Color(0.35f, 0.45f, 0.3f);
        }

        // TODO: replace with the real drone in the physics stage.
        static Transform CreatePlaceholderDrone()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Drone";
            cube.transform.position = SpawnPoint;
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
            cam.transform.position = target.position + new Vector3(0f, 1f, -2.5f);
            cam.transform.LookAt(target);
        }
    }
}
