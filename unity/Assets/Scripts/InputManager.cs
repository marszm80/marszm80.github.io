using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>输入统一层：键盘 + WebGL 陀螺仪 + 屏幕触控按钮（由 HudUI 写入）。</summary>
    public class InputManager : MonoBehaviour
    {
        public float steer;          // -1..1（陀螺仪可用时来自体感）
        public float throttle;       // 0..1
        public bool brake;
        public bool driftHeld;
        public bool nitroPressed;
        public bool resetPressed;
        public bool gyroActive;
        public bool smallScreen;

        // 触控按钮状态（HudUI 的 OnGUI 按钮写入）
        [System.NonSerialized] public bool btnLeft, btnRight, btnBrake, btnDrift, btnNitro;
        private bool prevNitroBtn;

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void M80_GyroInit();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int M80_GyroAvailable();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern float M80_GyroSteer();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int M80_SmallScreen();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void M80_GyroCalibrate();
#else
        private static void M80_GyroInit() { }
        private static int M80_GyroAvailable() { return 0; }
        private static float M80_GyroSteer() { return 0f; }
        private static int M80_SmallScreen() { return 0; }
        private static void M80_GyroCalibrate() { }
#endif

        private void Start()
        {
            M80_GyroInit();
            smallScreen = M80_SmallScreen() != 0;
        }

        private void Update()
        {
            gyroActive = M80_GyroAvailable() != 0;
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || btnLeft;
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || btnRight;
            float keySteer = (right ? 1f : 0f) - (left ? 1f : 0f);
            steer = (gyroActive && smallScreen) ? Mathf.Clamp(M80_GyroSteer(), -1f, 1f) : keySteer;

            bool keyThrottle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            // 触屏 / 小屏设备默认自动油门（无论是否启用体感），按下刹车时松开
            throttle = (keyThrottle || (smallScreen && !btnBrake)) ? 1f : 0f;
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || btnBrake;
            driftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.X) || btnDrift;

            bool nitroKey = Input.GetKeyDown(KeyCode.Space);
            nitroPressed = nitroKey || (btnNitro && !prevNitroBtn);
            prevNitroBtn = btnNitro;

            resetPressed = Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Backspace);
            if (gyroActive && smallScreen && Input.GetKeyDown(KeyCode.C)) M80_GyroCalibrate();
        }
    }
}
