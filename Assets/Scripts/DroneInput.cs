using UnityEngine;
using UnityEngine.InputSystem;

namespace DroneSim
{
    public class DroneInput : MonoBehaviour
    {
        public float Throttle { get; private set; } // 0..1
        public float Yaw { get; private set; }      // -1..1
        public float Pitch { get; private set; }    // -1..1
        public float Roll { get; private set; }     // -1..1

        // True only in the frame of the key press, so read these from Update, not FixedUpdate.
        public bool ArmPressed => arm.WasPressedThisFrame();
        public bool ResetPressed => reset.WasPressedThisFrame();
        public bool NextCameraPressed => nextCamera.WasPressedThisFrame();

        InputAction arm;
        InputAction reset;
        InputAction nextCamera;
        InputAction throttleAxis;
        InputAction yawAxis;
        InputAction pitchAxis;
        InputAction rollAxis;
        InputAction reloadConfig;

        void Awake()
        {
            // Mode 2 layout: throttle and yaw on the left, pitch and roll on the right.
            throttleAxis = CreateAxis("Throttle", "<Keyboard>/s", "<Keyboard>/w");
            yawAxis = CreateAxis("Yaw", "<Keyboard>/a", "<Keyboard>/d");
            pitchAxis = CreateAxis("Pitch", "<Keyboard>/downArrow", "<Keyboard>/upArrow");
            rollAxis = CreateAxis("Roll", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow");
            reloadConfig = new InputAction("ReloadConfig", InputActionType.Button, "<Keyboard>/f5");
            arm = new InputAction("Arm", InputActionType.Button, "<Keyboard>/space");
            reset = new InputAction("Reset", InputActionType.Button, "<Keyboard>/r");
            nextCamera = new InputAction("NextCamera", InputActionType.Button, "<Keyboard>/c");
        }

        public void ResetThrottle()
        {
            Throttle = 0f;
        }

        static InputAction CreateAxis(string name, string negative, string positive)
        {
            var action = new InputAction(name, InputActionType.Value);
            action.AddCompositeBinding("1DAxis")
                .With("Negative", negative)
                .With("Positive", positive);
            return action;
        }

        void OnEnable()
        {
            throttleAxis.Enable();
            yawAxis.Enable();
            pitchAxis.Enable();
            rollAxis.Enable();
            reloadConfig.Enable();
            arm.Enable();
            reset.Enable();
            nextCamera.Enable();
        }

        void OnDisable()
        {
            throttleAxis.Disable();
            yawAxis.Disable();
            pitchAxis.Disable();
            rollAxis.Disable();
            reloadConfig.Disable();
            arm.Disable();
            reset.Disable();
            nextCamera.Disable();
        }

        void OnDestroy()
        {
            throttleAxis.Dispose();
            yawAxis.Dispose();
            pitchAxis.Dispose();
            rollAxis.Dispose();
            reloadConfig.Dispose();
            arm.Dispose();
            reset.Dispose();
            nextCamera.Dispose();
        }

        void Update()
        {
            if (reloadConfig.WasPressedThisFrame())
                SimConfig.Reload();

            // W/S move the throttle and it stays put on release, like a non-centering throttle stick.
            float change = throttleAxis.ReadValue<float>() * SimConfig.Current.input.keyboardThrottleRate * Time.deltaTime;
            Throttle = Mathf.Clamp01(Throttle + change);

            Yaw = yawAxis.ReadValue<float>();
            Pitch = pitchAxis.ReadValue<float>();
            Roll = rollAxis.ReadValue<float>();
        }

        // TODO: remove when the UI Toolkit OSD is added.
        void OnGUI()
        {
            GUI.Label(new Rect(10f, 10f, 300f, 100f),
                $"Throttle: {Throttle:F2}\nYaw: {Yaw:F2}\nPitch: {Pitch:F2}\nRoll: {Roll:F2}");
        }
    }
}
