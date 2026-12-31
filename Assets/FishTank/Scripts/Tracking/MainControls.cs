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
        public LatencyMeter latency;

        void Start()
        {
            hud.status = Status;
            hud.shortStatus = ShortStatus;
            if (tracker.source != webcam) webcam.enabled = false;
            if (tracker.source != simulation) simulation.enabled = false;
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.vKey.wasPressedThisFrame) tracker.Use(tracker.source == webcam ? simulation : (FrameSource)webcam);
            if (kb.cKey.wasPressedThisFrame) compositor.blend = compositor.blend > 0f ? 0f : 1f;
            if (kb.oKey.wasPressedThisFrame) tracker.TurnOver();
            if (kb.kKey.wasPressedThisFrame) tracker.filterEye = !tracker.filterEye;
        }

        /// <summary>One line, plus anything that needs attention.</summary>
        string ShortStatus()
        {
            string s = $"{tracker.MarkerCount}/4 markers" + (tracker.Pose == null ? "" : $"   {tracker.RmsPx:F1} px") + "   H: keys";
            if (tracker.Crop != 1f) s = s.Replace("   H: keys", $"   crop {tracker.Crop:0.00}   H: keys");
            if (tracker.source != webcam) s += "   SIMULATION (V: camera)";
            else if (tracker.FrameIndex == 0 || !tracker.source.Status.StartsWith("camera 1")) s += "   " + tracker.source.Status;
            if (tracker.Problem != "") s += "\n" + tracker.Problem;
            if (tracker.MarkerCount == 4 && tracker.RmsPx > 2) s += "\nthe markers do not fit: has a marker or the board moved? (L measures again)";
            if (layout.Message != "") s += "\n" + layout.Message;
            if (latency.Message != "") s += "\n" + latency.Message;
            if (recorder.Summary != "") s += "\n" + FirstLine(recorder.Summary, recorder.Recording ? 0 : 1);
            return s;
        }

        static string FirstLine(string text, int index)
        {
            string[] lines = text.Split('\n');
            return lines[Mathf.Min(index, lines.Length - 1)];
        }

        string Status()
        {
            string s = tracker.source.Status + "   " + tracker.MarkerCount + "/4 markers   " + tracker.ProcessMs.ToString("F1") + " ms";
            if (tracker.Problem != "") s += "\n" + tracker.Problem;
            if (tracker.Pose != null) s += $"\nreprojection {tracker.RmsPx:F2} px   screen corners {tracker.CornerErrorPx:F2} px";
            if (tracker.source.TruePose is CameraPose t && tracker.Pose != null) s += $"   eye error {Vector3.Distance(tracker.FilteredEye, t.EyeW):F2} mm";
            if (!tracker.filterEye) s += "\nKALMAN FILTER OFF";
            if (!tracker.config.measured) s += "\nscreen and marker sizes are not final yet";
            if (layout.Message != "") s += "\n" + layout.Message;
            if (latency.Message != "") s += "\n" + latency.Message;
            if (recorder.Summary != "") s += "\n" + recorder.Summary;
            return s;
        }
    }
}
