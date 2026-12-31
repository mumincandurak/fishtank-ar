using System;
using System.Collections.Generic;
using System.Linq;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.GeometryModule;
using OpenCVForUnity.ObjdetectModule;
using UnityEngine;

namespace FishTank
{
    /// <summary>Finds the four ArUco markers around the screen and computes the camera pose in W.</summary>
    public sealed class MarkerPoseSolver : IDisposable
    {
        readonly ArucoDetector _detector;
        readonly Mat _ids = new Mat(), _k = new Mat(3, 3, CvType.CV_64FC1);
        readonly MatOfDouble _dist;
        CameraCalibration _calibration;
        readonly List<Mat> _corners = new List<Mat>();
        readonly float[] _buffer = new float[8];
        readonly MarkerEdgeRefiner _refiner = new MarkerEdgeRefiner();
        readonly CornerOffsets _offsets = new CornerOffsets();
        byte[] _pixels = Array.Empty<byte>();
        /// <summary>Keep the eye in place when a marker is covered (CornerOffsets).</summary>
        public bool useOffsets = true;
        public void ForgetOffsets() => _offsets.Forget();

        /// <summary>Detected corners (pixels) by marker ID.</summary>
        public Dictionary<int, Vector2[]> Markers { get; } = new Dictionary<int, Vector2[]>();
        /// <summary>Number of markers that belong to the layout (ID 0-3).</summary>
        public int UsedMarkers => Markers.Keys.Count(id => id < 4);
        /// <summary>RMS reprojection error of the marker corners, pixels.</summary>
        public double RmsPx { get; private set; }
        /// <summary>Error of the rejected second solution divided by the error of the chosen one.</summary>
        public double Ambiguity { get; private set; }

        public MarkerPoseSolver(CameraCalibration calibration)
        {
            Use(calibration);
            _dist = new MatOfDouble(calibration.dist);
            var p = new DetectorParameters();
            p.set_cornerRefinementMethod(Objdetect.CORNER_REFINE_SUBPIX);
            // Search window: 0.3 marker cells, at most 5 px. With a larger one the corners next to the dark bezel are
            // pulled to it by several pixels (measured on a photo of the real setup).
            p.set_cornerRefinementWinSize(5);
            p.set_relativeCornerRefinmentWinSize(0.3f);
            p.set_cornerRefinementMaxIterations(50);
            p.set_cornerRefinementMinAccuracy(0.01);
            _detector = new ArucoDetector(Objdetect.getPredefinedDictionary(Objdetect.DICT_4X4_50), p);
        }

        /// <summary>Another camera matrix (crop of the picture); the distortion stays.</summary>
        public void Use(CameraCalibration calibration)
        {
            _calibration = calibration;
            _k.put(0, 0, calibration.k);
            _offsets.Forget();
        }

        /// <summary>Marker error with a camera matrix, without changing anything.</summary>
        public double ErrorWith(CameraCalibration calibration, ScreenConfig config)
        {
            CameraCalibration used = _calibration;
            _calibration = calibration;
            _k.put(0, 0, calibration.k);
            var world = new List<Vector3>();
            var image = new List<Vector2>();
            for (int id = 0; id < 4; id++)
                if (Markers.TryGetValue(id, out Vector2[] c)) { world.AddRange(config.MarkerCornersW(id)); image.AddRange(c); }
            bool ok = Solve(world, image, null, out _, out double rms, out _);
            _calibration = used;
            _k.put(0, 0, used.k);
            return ok ? rms : double.PositiveInfinity;
        }

        /// <summary>Fills Markers from a grey image.</summary>
        public int Detect(Mat gray)
        {
            foreach (Mat m in _corners) m.Dispose();
            _corners.Clear();
            Markers.Clear();
            // Copied before the detection: only the untouched picture is measured.
            if (_pixels.Length != gray.cols() * gray.rows()) _pixels = new byte[gray.cols() * gray.rows()];
            gray.get(0, 0, _pixels);
            _refiner.SetImage(_pixels, gray.cols(), gray.rows());
            _detector.detectMarkers(gray, _corners, _ids);
            var ids = new int[_corners.Count];
            if (ids.Length > 0) _ids.get(0, 0, ids);
            for (int i = 0; i < ids.Length; i++)
            {
                _corners[i].get(0, 0, _buffer);
                Vector2[] found = Enumerable.Range(0, 4).Select(c => new Vector2(_buffer[2 * c], _buffer[2 * c + 1])).ToArray();
                // A marker whose sides cannot be measured is left out: three exact markers are better than four with a wrong one.
                if (_refiner.TryRefine(found, out Vector2[] exact)) Markers[ids[i]] = exact;
            }
            return Markers.Count;
        }

        /// <summary>Pose from all visible markers of the layout. previous helps to choose between the two planar solutions.</summary>
        public bool TrySolve(ScreenConfig config, Vector3? previousEye, out CameraPose pose)
        {
            pose = default;
            RmsPx = double.PositiveInfinity;
            var world = new List<Vector3>();
            var image = new List<Vector2>();
            var measured = new List<Vector2>();
            float weight = useOffsets && UsedMarkers < 4 ? _offsets.Weight(previousEye) : 0f;
            for (int id = 0; id < 4; id++)
            {
                if (!Markers.TryGetValue(id, out Vector2[] c)) continue;
                world.AddRange(config.MarkerCornersW(id));
                measured.AddRange(c);
                for (int i = 0; i < 4; i++) image.Add(weight > 0f ? c[i] - weight * _offsets.Of(id, i) : c[i]);
            }
            if (world.Count == 0 || !Solve(world, image, previousEye, out pose, out double rms, out double ambiguity)) return false;

            // A finger or a reflection on a marker can shift one corner by several pixels. If the error is large, leave out
            // each corner in turn; the pose is taken if a single corner explains most of the error.
            bool cornerLeftOut = false;
            if (rms > CornerCheckPx && world.Count >= 8)
            {
                double all = rms;
                for (int i = 0; i < world.Count; i++)
                {
                    var w = new List<Vector3>(world);
                    var im = new List<Vector2>(image);
                    w.RemoveAt(i);
                    im.RemoveAt(i);
                    if (Solve(w, im, previousEye, out CameraPose p, out double r, out double a) && r < rms && r < 0.5 * all)
                        (pose, rms, ambiguity, cornerLeftOut) = (p, r, a, true);
                }
            }
            // A constant error can be learned whatever its size; the limit is the one for usable poses in ScreenTracker.
            if (world.Count == 16 && !cornerLeftOut && rms < LearnBelowPx)
            {
                var offsets = new Vector2[16];
                for (int i = 0; i < 16; i++)
                {
                    pose.TryProject(world[i], _calibration, out Vector2 p);
                    offsets[i] = image[i] - p;
                }
                _offsets.Learn(offsets, pose.EyeW);
            }
            // The reported error is that of the measured corners, not of the corrected ones.
            RmsPx = weight > 0f ? Rms(pose, world, measured) : rms;
            Ambiguity = ambiguity;
            return true;
        }

        const double CornerCheckPx = 0.8, LearnBelowPx = 4;

        bool Solve(List<Vector3> world, List<Vector2> image, Vector3? previousEye, out CameraPose pose, out double rms, out double ambiguity)
        {
            pose = default;
            rms = ambiguity = double.PositiveInfinity;
            // IPPE needs the points in a plane z = 0, so the marker plane is moved there: X_M = X_W − (0, 0, h).
            float h = world.Average(p => p.z);
            using var flat = new MatOfPoint3f(world.Select(p => new Point3(p.x, p.y, 0)).ToArray());
            using var exact = new MatOfPoint3f(world.Select(p => new Point3(p.x, p.y, p.z)).ToArray());
            using var pixels = new MatOfPoint2f(image.Select(p => new Point(p.x, p.y)).ToArray());
            var rvecs = new List<Mat>();
            var tvecs = new List<Mat>();
            try
            {
                int n = Geometry.solvePnPGeneric(flat, pixels, _k, _dist, rvecs, tvecs, false, Geometry.SOLVEPNP_IPPE);
                var found = new List<(CameraPose pose, double rms)>();
                for (int i = 0; i < n; i++)
                {
                    // X_C = R·X_M + t_M = R·X_W + (t_M − R·(0, 0, h))
                    CameraPose p = ToPose(rvecs[i], tvecs[i]);
                    for (int a = 0; a < 3; a++) p.t[a] -= p.r[3 * a + 2] * h;
                    tvecs[i].put(0, 0, p.t);
                    Geometry.solvePnPRefineLM(exact, pixels, _k, _dist, rvecs[i], tvecs[i]);
                    // The refinement can diverge (seen with the real camera); then the closed-form solution is kept.
                    CameraPose refined = ToPose(rvecs[i], tvecs[i]);
                    double before = Rms(p, world, image), after = Rms(refined, world, image);
                    if (after <= before) (p, before) = (refined, after);
                    // The eye must be in front of the screen.
                    if (p.EyeW.z > 1f && !double.IsInfinity(before) && !double.IsNaN(before)) found.Add((p, before));
                }
                if (found.Count == 0) return false;
                found.Sort((a, b) => a.rms.CompareTo(b.rms));
                int pick = 0;
                ambiguity = found.Count > 1 ? found[1].rms / Math.Max(found[0].rms, 1e-6) : double.PositiveInfinity;
                // Nearly equal errors: the image cannot decide, so stay with the solution near the last eye.
                if (previousEye is Vector3 e && ambiguity < 2.0 &&
                    Vector3.Distance(found[1].pose.EyeW, e) < Vector3.Distance(found[0].pose.EyeW, e)) pick = 1;
                pose = found[pick].pose;
                rms = found[pick].rms;
                return !double.IsNaN(rms);
            }
            finally
            {
                foreach (Mat m in rvecs.Concat(tvecs)) m.Dispose();
            }
        }

        double Rms(CameraPose pose, List<Vector3> world, List<Vector2> image)
        {
            double sum = 0;
            for (int i = 0; i < world.Count; i++)
            {
                if (!pose.TryProject(world[i], _calibration, out Vector2 p)) return double.PositiveInfinity;
                sum += (p - image[i]).sqrMagnitude;
            }
            return Math.Sqrt(sum / world.Count);
        }

        static CameraPose ToPose(Mat rvec, Mat tvec)
        {
            using var r = new Mat();
            Geometry.Rodrigues(rvec, r);
            var pose = new CameraPose { r = new double[9], t = new double[3] };
            r.get(0, 0, pose.r);
            tvec.get(0, 0, pose.t);
            return pose;
        }

        public void Dispose()
        {
            foreach (Mat m in _corners) m.Dispose();
            _ids.Dispose();
            _k.Dispose();
            _dist.Dispose();
            _detector.Dispose();
        }
    }
}
