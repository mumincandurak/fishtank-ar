using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>Fake eye: arrows/WASD = x,y; Q/E = closer/farther; R = reset; T = auto tour.</summary>
    public class KeyboardEyeProvider : MonoBehaviour, IEyeProvider
    {
        public Vector3 startEyeMm = new Vector3(0f, 0f, 450f);
        public float speedMmPerSec = 150f;
        public float minZMm = 80f;
        public float maxZMm = 3000f;
        public float maxLateralMm = 1500f;

        [Header("Auto tour (ellipse)")]
        public bool autoTour;
        public Vector2 tourRadiiMm = new Vector2(350f, 220f);
        public float tourHeightMm = 350f;
        public float tourPeriodSec = 16f;
        [Tooltip("Speed limit, so entering the tour is not a jump.")]
        public float tourCatchUpMmPerSec = 500f;

        Vector3 _eye;
        float _tourPhase;

        /// <summary>Current eye in W (mm). Setting it applies the limits.</summary>
        public Vector3 EyeW { get => _eye; set => _eye = Clamp(value); }

        void Awake() => EyeW = startEyeMm;

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tKey.wasPressedThisFrame) { autoTour = !autoTour; _tourPhase = 0f; }
                if (kb.rKey.wasPressedThisFrame) { autoTour = false; EyeW = startEyeMm; }
            }

            if (autoTour)
            {
                _tourPhase += 2f * Mathf.PI * Time.deltaTime / tourPeriodSec;
                var target = new Vector3(tourRadiiMm.x * Mathf.Cos(_tourPhase),
                                         tourRadiiMm.y * Mathf.Sin(_tourPhase), tourHeightMm);
                EyeW = Vector3.MoveTowards(_eye, target, tourCatchUpMmPerSec * Time.deltaTime);
            }
            else if (kb != null)
            {
                var dir = new Vector3(
                    Axis(kb.dKey.isPressed || kb.rightArrowKey.isPressed, kb.aKey.isPressed || kb.leftArrowKey.isPressed),
                    Axis(kb.wKey.isPressed || kb.upArrowKey.isPressed, kb.sKey.isPressed || kb.downArrowKey.isPressed),
                    Axis(kb.eKey.isPressed, kb.qKey.isPressed));
                EyeW = _eye + dir * (speedMmPerSec * Time.deltaTime);
            }
        }

        public bool TryGetEye(out Vector3 eyeW_mm)
        {
            eyeW_mm = _eye;
            return isActiveAndEnabled;
        }

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        Vector3 Clamp(Vector3 e) => new Vector3(
            Mathf.Clamp(e.x, -maxLateralMm, maxLateralMm),
            Mathf.Clamp(e.y, -maxLateralMm, maxLateralMm),
            Mathf.Clamp(e.z, minZMm, maxZMm));
    }
}
