using System.Diagnostics;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Stage B on every camera frame: markers, pose, eye e = −Rᵀt, Kalman filter. Gives the filtered eye to the
    /// off-axis camera and the pose of the same frame to the compositor.
    /// </summary>
    [DefaultExecutionOrder(10)] // before everything that needs the eye
    public class ScreenTracker : MonoBehaviour, IEyeProvider
    {
        public ScreenConfig config;
        public TextAsset calibrationXml;
        public FrameSource source;
        public Compositor compositor;

        [Header("Filter")]
        public bool filterEye = true;
        [Tooltip("Acceleration of a steady / a moving hand, mm/s²: smaller = calmer, larger = faster.")]
        public float calmAccel = 60f, agileAccel = 4000f;
        [Tooltip("Noise of the measured eye at 400 mm distance (x, y, z in mm); grows with the distance.")]
        public Vector3 measurementSigmaMm = new Vector3(0.6f, 0.6f, 0.4f);
        [Tooltip("The last pose is kept this long when the markers are lost.")]
        public float holdSec = 0.15f;
        [Tooltip("Poses with a larger reprojection error are ignored, px.")]
        public float maxRmsPx = 4f;

        readonly EyeKalmanFilter _filter = new EyeKalmanFilter();
        readonly ScreenEdgeDetector _edges = new ScreenEdgeDetector();
        readonly OrientationLock _orientation = new OrientationLock();
        readonly CropDetector _crop = new CropDetector();
        CameraCalibration[] _crops;
        /// <summary>Scale of the picture against the calibration (CropDetector).</summary>
        public float Crop => CropDetector.Scales[_crop.Current];
        MarkerPoseSolver _solver;
        Mat _gray;
        double _lastPose = -10, _lastPoseClock; // time of the source / of the program (sources may use another clock)
        bool _hasEye;

        public CameraCalibration Calibration { get; private set; }
        public CameraPose? Pose { get; private set; }
        public Vector3 RawEye { get; private set; }
        public Vector3 FilteredEye { get; private set; }
        public int MarkerCount { get; private set; }
        /// <summary>The last frame gave a pose of its own (false: lost, or the last pose is only held).</summary>
        public bool PoseSolved { get; private set; }
        public double RmsPx => _solver.RmsPx;
        public float ProcessMs { get; private set; }
        public int FrameIndex { get; private set; }
        public System.Collections.Generic.Dictionary<int, Vector2[]> MarkerCorners => _solver.Markers;
        /// <summary>Screen corners found in the last frame (valid when CornerErrorPx is a number).</summary>
        public Vector2[] ScreenCornersPx { get; private set; }
        /// <summary>Mean distance between projected and detected screen corners in the last frame, px (NaN: not found).</summary>
        public float CornerErrorPx { get; private set; } = float.NaN;
        public bool measureCorners = true;
        public string Problem { get; private set; } = "";

        void Awake()
        {
            Calibration = CameraCalibration.Parse(calibrationXml.text);
            _crops = System.Array.ConvertAll(CropDetector.Scales, s => Calibration.Scaled(s));
            _solver = new MarkerPoseSolver(Calibration);
            _gray = new Mat();
        }

        void OnDestroy()
        {
            _solver?.Dispose();
            _gray?.Dispose();
        }

        /// <summary>Mean grey value of the last camera picture, 0-255.</summary>
        public double MeanBrightness() => _gray.empty() ? 0 : Core.mean(_gray).val[0];

        /// <summary>Stores the last camera picture (grey) for checks outside Unity.</summary>
        public void SavePicture(string path) => OpenCVForUnity.ImgcodecsModule.Imgcodecs.imwrite(path, _gray);

        /// <summary>Changes the camera while running.</summary>
        public void Use(FrameSource next)
        {
            if (source != null) source.enabled = false;
            source = next;
            source.enabled = true;
            _filter.Reset();
            _orientation.Pause();
            _crop.Reset();
            UseCrop();
            _hasEye = false;
            Pose = null;
        }

        void LateUpdate()
        {
            if (source == null || !source.isActiveAndEnabled || !source.TryGetFrame(out Mat rgba, out Texture video, out double time)) return;
            FrameIndex++;
            Problem = rgba.cols() == Calibration.width && rgba.rows() == Calibration.height ? "" :
                $"camera image is {rgba.cols()}x{rgba.rows()}, calibration needs {Calibration.width}x{Calibration.height}";
            if (Problem != "") return;

            var clock = Stopwatch.StartNew();
            Imgproc.cvtColor(rgba, _gray, Imgproc.COLOR_RGBA2GRAY);
            bool usable = Track(time);
            ProcessMs = Mathf.Lerp(ProcessMs, (float)clock.Elapsed.TotalMilliseconds, ProcessMs == 0f ? 1f : 0.1f);

            CornerErrorPx = float.NaN;
            if (measureCorners && Pose is CameraPose pose && _lastPose == time && _edges.TryDetect(_gray, pose, Calibration, config, out Vector2[] seen))
            {
                CornerErrorPx = 0f;
                ScreenCornersPx = seen;
                Vector3[] corners = config.CornersW();
                for (int i = 0; i < 4; i++)
                {
                    pose.TryProject(corners[i], Calibration, out Vector2 p);
                    CornerErrorPx += Vector2.Distance(p, seen[i]) / 4f;
                }
            }
            if (usable) compositor.Show(video, Calibration, Pose); // else the last picture stays for one frame
        }

        /// <summary>For a start with the phone the wrong way round.</summary>
        public void TurnOver()
        {
            _orientation.TurnOver();
            ApplyOrientation();
        }

        void UseCrop()
        {
            Calibration = _crops[_crop.Current];
            _solver.Use(Calibration);
            _filter.Reset();
        }

        void ApplyOrientation()
        {
            source.TurnedOver = source.TurnsByItself && _orientation.TurnedOver;
            _filter.Reset();
            _solver.ForgetOffsets();
        }

        /// <summary>Follows the direction of the markers. False: the phone has just turned its picture, so this one is skipped.</summary>
        bool CheckOrientation(double time)
        {
            if (!source.TurnsByItself) return true;
            Vector2 top = Vector2.zero;
            for (int id = 0; id < 4; id++)
                if (_solver.Markers.TryGetValue(id, out Vector2[] c)) top += OrientationLock.TopEdge(c, config.markerQuarterTurns[id]);
            if (top.magnitude > 0.5f)
            {
                // Direction in the picture as the phone delivered it.
                float angle = Mathf.Atan2(top.y, top.x) * Mathf.Rad2Deg + (source.TurnedOver ? 180f : 0f);
                if (_orientation.Update(angle, time))
                {
                    ApplyOrientation();
                    return false;
                }
            }
            return true;
        }

        /// <summary>The geometry gets much weaker with fewer markers, so such measurements count less.</summary>
        static float FewMarkers(int count) => count >= 4 ? 1f : count == 3 ? 2f : count == 2 ? 6f : 20f;

        bool Track(double time)
        {
            _solver.Detect(_gray);
            MarkerCount = _solver.UsedMarkers;
            PoseSolved = false;
            if (!CheckOrientation(time)) return false;
            if (source.TurnsByItself && MarkerCount >= 3 && _crop.Update(i => _solver.ErrorWith(_crops[i], config))) UseCrop();
            Vector3? previous = _filter.IsRunning && time - _filter.LastTime < 0.5 ? _filter.PredictPosition(time) : (Vector3?)null;
            PoseSolved = _solver.TrySolve(config, previous, out CameraPose pose) && _solver.RmsPx <= maxRmsPx;
            if (PoseSolved)
            {
                Pose = pose;
                RawEye = pose.EyeW;
                _lastPose = time;
                _lastPoseClock = Time.realtimeSinceStartupAsDouble;
                _filter.calmAccel = calmAccel;
                _filter.agileAccel = agileAccel;
                _filter.Update(RawEye, measurementSigmaMm * (Mathf.Max(0.5f, RawEye.magnitude / 400f) * FewMarkers(_solver.UsedMarkers)), time);
                FilteredEye = _filter.Position;
                _hasEye = true;
            }
            else if (time - _lastPose <= holdSec) FilteredEye = _filter.PredictPosition(time);
            else
            {
                Pose = null;
                _hasEye = false;
            }
            return true;
        }

        public bool TryGetEye(out Vector3 eyeW_mm)
        {
            eyeW_mm = filterEye ? FilteredEye : RawEye;
            // Compositing needs the eye of the shown video picture. The monitor itself (compositing off) is drawn more
            // often than the camera delivers pictures, so the eye keeps moving with its estimated velocity in between.
            if (filterEye && _filter.IsRunning && compositor.blend == 0f)
                eyeW_mm = _filter.PredictPosition(_lastPose + System.Math.Min(Time.realtimeSinceStartupAsDouble - _lastPoseClock, holdSec));
            return isActiveAndEnabled && _hasEye;
        }
    }
}
