using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>
    /// Measurements for the report. J records with a still camera (jitter before and after the filter);
    /// the numbers and a CSV with every frame go to the folder Recordings.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class TrackingRecorder : MonoBehaviour
    {
        public ScreenTracker tracker;
        public float seconds = 10f;

        StringBuilder _csv;
        JitterStats _raw, _filtered;
        readonly List<float> _rms = new List<float>(), _corner = new List<float>(), _ms = new List<float>(), _truth = new List<float>();
        float _start;
        int _lastFrame, _frames, _rendered;
        string _name;

        public bool Recording => _csv != null;
        public string Summary { get; private set; } = "";

        void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame && !Recording) Begin();
            if (!Recording) return;
            _rendered++;
            if (tracker.FrameIndex != _lastFrame) AddFrame();
            if (Time.realtimeSinceStartup - _start >= seconds) End();
        }

        public void Begin()
        {
            _csv = new StringBuilder("time_s,markers,rms_px,corner_px,process_ms,raw_x,raw_y,raw_z,filtered_x,filtered_y,filtered_z,true_x,true_y,true_z,pose\n");
            _raw = new JitterStats(); _filtered = new JitterStats();
            foreach (List<float> l in new[] { _rms, _corner, _ms, _truth }) l.Clear();
            _start = Time.realtimeSinceStartup;
            _lastFrame = tracker.FrameIndex;
            _frames = _rendered = 0;
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Recordings");
            Directory.CreateDirectory(folder);
            _name = Path.Combine(folder, "tracking_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            if (tracker.FrameIndex > 0) tracker.SavePicture(_name + ".png");
            Summary = "recording, keep the camera still";
        }

        void AddFrame()
        {
            _lastFrame = tracker.FrameIndex;
            _frames++;
            bool ok = tracker.TryGetEye(out _);
            Vector3 r = tracker.RawEye, f = tracker.FilteredEye, t = tracker.source.TruePose?.EyeW ?? new Vector3(float.NaN, float.NaN, float.NaN);
            if (ok)
            {
                _raw.Add(r); _filtered.Add(f);
                if (tracker.PoseSolved) _rms.Add((float)tracker.RmsPx);
                _ms.Add(tracker.ProcessMs);
                if (!float.IsNaN(tracker.CornerErrorPx)) _corner.Add(tracker.CornerErrorPx);
                if (!float.IsNaN(t.x)) _truth.Add(Vector3.Distance(f, t));
            }
            _csv.AppendLine(string.Join(",", new[] { Time.realtimeSinceStartup - _start, tracker.MarkerCount, (float)tracker.RmsPx, tracker.CornerErrorPx, tracker.ProcessMs, r.x, r.y, r.z, f.x, f.y, f.z, t.x, t.y, t.z, tracker.PoseSolved ? 1f : ok ? 0.5f : 0f }
                .Select(v => v.ToString("0.####", CultureInfo.InvariantCulture))));
        }

        void End()
        {
            float time = Time.realtimeSinceStartup - _start;
            string F(float v, string format) => v.ToString(format, CultureInfo.InvariantCulture);
            string V(Vector3 v) => $"{F(v.x, "0.000")} {F(v.y, "0.000")} {F(v.z, "0.000")}";
            string Mean(List<float> l, string format) => l.Count == 0 ? "-" : F(l.Average(), format);
            Summary = _raw.Count < 3 ? "no pose during the recording" :
                $"{tracker.source.Status}\npose in {_raw.Count} of {_frames} frames, eye {V(_raw.Mean())} mm\n" +
                $"jitter raw      std x y z = {V(_raw.Std())} mm\njitter filtered std x y z = {V(_filtered.Std())} mm\n" +
                $"frame to frame  std raw {V(_raw.StepStd())}, filtered {V(_filtered.StepStd())} mm\n" +
                $"reprojection rms {Mean(_rms, "0.000")} px, screen corner error {Mean(_corner, "0.000")} px ({_corner.Count} frames)\n" +
                $"tracking {Mean(_ms, "0.0")} ms per frame, camera {F(_frames / time, "0.0")} fps, rendering {F(_rendered / time, "0")} fps" +
                (_truth.Count == 0 ? "" : $"\nmean eye error against the simulation {Mean(_truth, "0.00")} mm");
            File.WriteAllText(_name + ".csv", _csv.ToString());
            File.WriteAllText(_name + ".txt", Summary + "\n");
            Debug.Log(Summary + "\n" + _name);
            _csv = null;
        }
    }
}
