using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>
    /// Collects views of the real setup from different directions and computes marker layout and screen size from them
    /// (LayoutSolver). A view is taken by itself when the camera is held still at a new place. Runs in the background
    /// with the real camera until the layout has been measured; L starts it again.
    /// </summary>
    [DefaultExecutionOrder(190)]
    public class LayoutCalibration : MonoBehaviour
    {
        public ScreenTracker tracker;
        public int viewsNeeded = 20;
        public float minMoveMm = 70f;
        [Tooltip("Largest movement of the marker corners between two frames, px.")]
        public float maxMotionPx = 1.5f;

        [Serializable] class Dump { public List<LayoutSolver.View> views; }

        readonly List<LayoutSolver.View> _views = new List<LayoutSolver.View>();
        Vector2[] _previous;
        int _lastFrame;
        string _stamp;
        bool _done;

        public bool Collecting { get; private set; }
        public string Message { get; private set; } = "";
        bool _startedByKey;

        void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
            {
                Collecting = _startedByKey = !Collecting || !_startedByKey;
                _views.Clear();
                Message = "";
            }
            if (!Collecting && !_done && !tracker.config.measured && tracker.source is WebcamFrameSource) Collecting = true;
            if (!Collecting || tracker.FrameIndex == _lastFrame) return;
            _lastFrame = tracker.FrameIndex;

            string hint = TryAdd();
            Message = _startedByKey ? $"LAYOUT {_views.Count}/{viewsNeeded} views: {hint}   (L cancels)" : $"measuring the layout in the background: {_views.Count}/{viewsNeeded}";
            if (_views.Count >= viewsNeeded) Finish();
        }

        static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Recordings");

        string TryAdd()
        {
            if (tracker.MarkerCorners.Count(m => m.Key < 4) < 4 || !(tracker.Pose is CameraPose pose))
            {
                _previous = null;
                return "all 4 markers must be visible";
            }
            Vector2[] markers = Enumerable.Range(0, 4).SelectMany(id => tracker.MarkerCorners[id]).ToArray();
            Vector2[] before = _previous;
            _previous = markers;
            if (float.IsNaN(tracker.CornerErrorPx)) return "screen edge not found, show a bright picture on the monitor";
            if (_views.Any(v => Vector3.Distance(v.pose.EyeW, pose.EyeW) < minMoveMm)) return "move to another direction";
            if (before == null || before.Zip(markers, Vector2.Distance).Max() > maxMotionPx) return "hold still";
            _views.Add(new LayoutSolver.View { pixels = markers.Concat(tracker.ScreenCornersPx).ToArray(), pose = pose, camera = tracker.Calibration, crop = tracker.Crop });
            if (_views.Count == 1) _stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string pictures = Path.Combine(Folder, "layout_" + _stamp);
            Directory.CreateDirectory(pictures);
            tracker.SavePicture(Path.Combine(pictures, $"{_views.Count:00}.png"));
            return "taken, move on";
        }

        void Finish()
        {
            Collecting = false;
            _done = true;
            LayoutSolver.Result r = LayoutSolver.Solve(_views, tracker.config, tracker.Calibration);
            File.WriteAllText(Path.Combine(Folder, "layout_" + _stamp + ".json"), JsonUtility.ToJson(new Dump { views = _views }));

            string numbers = $"screen {r.width:F1} x {r.height:F1} mm, marker plane {r.markerZ:F1} mm, error markers {r.markerRmsPx:F2} px, screen {r.screenMedianPx:F2} px";
            // The median for the screen: a wrong corner in a few steep views is down-weighted by the solver and does no harm.
            bool good = r.markerRmsPx < 1.5 && r.screenMedianPx < 1.5 && Math.Abs(r.markerZ) < 40 && r.width > 100 && r.height > 50;
            if (good)
            {
                r.ApplyTo(tracker.config);
                tracker.config.measured = true;
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(tracker.config);
                UnityEditor.AssetDatabase.SaveAssetIfDirty(tracker.config);
#endif
            }
            Message = (good ? "LAYOUT SAVED: " : "LAYOUT NOT USED: ") + numbers;
            Debug.Log(Message);
        }
    }
}
