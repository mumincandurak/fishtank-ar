using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>Keys and status text of the main scene.</summary>
    public class MainControls : MonoBehaviour
    {
        public ScreenTracker tracker;
        public Compositor compositor;
        public TrackingRecorder recorder;
        public FishTankHud hud;
        public WebcamFrameSource webcam;
        public SimulatedFrameSource simulation;
        public LayoutCalibration layout;

        void Start()
        {
            hud.status = Status;
            if (tracker.source != webcam) webcam.enabled = false;
            if (tracker.source != simulation) simulation.enabled = false;
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.vKey.wasPressedThisFrame) tracker.Use(tracker.source == webcam ? simulation : (FrameSource)webcam);
            if (kb.cKey.wasPressedThisFrame) compositor.blend = compositor.blend > 0f ? 0f : 1f;
            if (kb.kKey.wasPressedThisFrame) tracker.filterEye = !tracker.filterEye;
        }

        string Status()
        {
            string s = tracker.source.Status + "   " + tracker.MarkerCount + "/4 markers   " + tracker.ProcessMs.ToString("F1") + " ms";
            if (tracker.Problem != "") s += "\n" + tracker.Problem;
            if (tracker.Pose != null) s += $"\nreprojection {tracker.RmsPx:F2} px   screen corners {tracker.CornerErrorPx:F2} px";
            if (tracker.source.TruePose is CameraPose t && tracker.Pose != null) s += $"   eye error {Vector3.Distance(tracker.FilteredEye, t.EyeW):F2} mm";
            if (!tracker.filterEye) s += "\nKALMAN FILTER OFF";
            if (!tracker.config.measured) s += "\nscreen and marker sizes are estimates: press L to measure them";
            if (layout.Message != "") s += "\n" + layout.Message;
            if (recorder.Summary != "") s += "\n" + recorder.Summary;
            return s;
        }
    }
}
