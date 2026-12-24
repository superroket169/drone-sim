using UnityEngine;

namespace DroneSim
{
    public enum CameraMode
    {
        Chase,  // behind the drone
        Fpv,    // inside the drone
        Ground  // standing on the ground, looking at the drone
    }

    public class DroneCamera : MonoBehaviour
    {
        const float ChaseSmoothTime = 0.15f;
        const float DefaultFov = 60f;

        [SerializeField] DroneController droneController;

        Transform drone;
        DroneInput input;
        Camera cam;
        CameraMode mode;
        Vector3 chaseForward = Vector3.forward;
        Vector3 chaseVelocity;

        void Start()
        {
            drone = droneController.transform;
            input = droneController.GetComponent<DroneInput>();
            cam = GetComponent<Camera>();
            SetCameraMode(CameraMode.Chase);
        }

        public void SetCameraMode(CameraMode m)
        {
            mode = m;

            if (mode == CameraMode.Chase)
            {
                chaseVelocity = Vector3.zero;
                transform.position = ChasePosition();
            }
        }

        void Update()
        {
            if (input.NextCameraPressed)
                SetCameraMode((CameraMode)(((int)mode + 1) % 3));
        }

        // LateUpdate runs after the drone's interpolated transform is final for this frame.
        void LateUpdate()
        {
            UpdateCameraPosition();
        }

        void UpdateCameraPosition()
        {
            CameraConfig config = SimConfig.Current.camera;

            switch (mode)
            {
                case CameraMode.Chase:
                    transform.position = Vector3.SmoothDamp(transform.position, ChasePosition(), ref chaseVelocity, ChaseSmoothTime);
                    transform.LookAt(drone);
                    cam.fieldOfView = DefaultFov;
                    break;

                case CameraMode.Fpv:
                    transform.position = drone.TransformPoint(config.fpvOffset);
                    transform.rotation = drone.rotation * Quaternion.Euler(-config.fpvUptilt, 0f, 0f);
                    cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(config.fpvHorizontalFov, cam.aspect);
                    break;

                case CameraMode.Ground:
                    transform.position = droneController.SpawnPoint + config.groundOffset;
                    transform.LookAt(drone);
                    cam.fieldOfView = DefaultFov;
                    break;
            }
        }

        Vector3 ChasePosition()
        {
            CameraConfig config = SimConfig.Current.camera;

            // Keep the last heading while the drone points straight up or down.
            Vector3 flatForward = Vector3.ProjectOnPlane(drone.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.01f)
                chaseForward = flatForward.normalized;

            return drone.position - chaseForward * config.chaseDistance + Vector3.up * config.chaseHeight;
        }
    }
}
