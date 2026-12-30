using System.Linq;
using NUnit.Framework;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using UnityEditor;
using UnityEngine;

namespace FishTank.Tests
{
    public class TrackingTests
    {
        const string Xml = "Assets/FishTank/Data/camera_parameters1280x720.xml";
        static CameraCalibration Calibration() => CameraCalibration.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Xml).text);
        static ScreenConfig Config() => ScriptableObject.CreateInstance<ScreenConfig>();

        [Test]
        public void CalibrationFileIsReadAndDistortionIsInverted()
        {
            CameraCalibration c = Calibration();
            Assert.AreEqual(1638.79, c.Fx, 0.01);
            Assert.AreEqual(338.58, c.Cy, 0.01);
            for (int x = 0; x < 1280; x += 160)
                for (int y = 0; y < 720; y += 120)
                {
                    (double nx, double ny) = c.ToNormalized(x, y);
                    (double px, double py) = c.ToPixel(nx, ny);
                    Assert.AreEqual(x, px, 1e-3);
                    Assert.AreEqual(y, py, 1e-3);
                }
        }

        [Test]
        public void HomographyFromCornersEqualsThePlaneProjection()
        {
            CameraPose pose = CameraPose.LookAt(new Vector3(-250f, -300f, 400f), Vector3.zero, Vector3.up);
            Vector3[] corners = Config().CornersW();
            var image = corners.Select(p => { pose.TryNormalize(p, out double x, out double y); return (x, y); }).ToArray();
            Assert.IsTrue(Homography.TryFromCorners(image, new (double, double)[] { (0, 1), (1, 1), (1, 0), (0, 0) }, out double[] h));
            // Any other point of the screen must also land at its place in the window texture.
            foreach (Vector2 uv in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.8f), new Vector2(0.93f, 0.21f) })
            {
                Vector3 p = new Vector3((uv.x - 0.5f) * 344f, (uv.y - 0.5f) * 194f, 0f);
                pose.TryNormalize(p, out double x, out double y);
                (double u, double v) = Homography.Map(h, x, y);
                Assert.AreEqual(uv.x, u, 1e-5);
                Assert.AreEqual(uv.y, v, 1e-5);
            }
        }

        static readonly Vector3[] Eyes =
        {
            // The lens is narrow (43 degrees): all four markers fit into the picture from about 65 cm on.
            new Vector3(0f, -400f, 620f), new Vector3(0f, 0f, 720f), new Vector3(5f, 3f, 700f), new Vector3(-600f, -150f, 500f),
            new Vector3(520f, 250f, 480f), new Vector3(0f, -750f, 330f), new Vector3(250f, -600f, 900f)
        };

        [Test]
        public void EyeIsRecoveredFromExactCorners([ValueSource(nameof(Eyes))] Vector3 eye, [Values(0f, -6f)] float markerHeight)
        {
            ScreenConfig config = Config();
            config.markerPlaneOffsetMm = markerHeight;
            config.markerQuarterTurns = new[] { 0, 1, 2, 3 };
            CameraCalibration c = Calibration();
            CameraPose truth = CameraPose.LookAt(eye, new Vector3(10f, -5f, 0f), Vector3.up);
            using var solver = new MarkerPoseSolver(c);
            for (int id = 0; id < 4; id++)
                solver.Markers[id] = config.MarkerCornersW(id).Select(p => { truth.TryProject(p, c, out Vector2 px); return px; }).ToArray();
            Assert.IsTrue(solver.TrySolve(config, null, out CameraPose pose));
            Assert.Less(Vector3.Distance(eye, pose.EyeW), 0.1f);
            Assert.Less(CameraPose.AngleDeg(truth, pose), 0.01);
        }

        [Test]
        public void OneDisplacedCornerDoesNotMoveTheEye([ValueSource(nameof(Eyes))] Vector3 eye, [Values(2, 4)] int markers)
        {
            ScreenConfig config = Config();
            CameraCalibration c = Calibration();
            CameraPose truth = CameraPose.LookAt(eye, Vector3.zero, Vector3.up);
            using var solver = new MarkerPoseSolver(c);
            for (int id = 0; id < markers; id++)
                solver.Markers[id] = config.MarkerCornersW(id).Select(p => { truth.TryProject(p, c, out Vector2 px); return px; }).ToArray();
            solver.Markers[1][3] += new Vector2(5f, -4f);
            Assert.IsTrue(solver.TrySolve(config, null, out CameraPose pose));
            Assert.Less(Vector3.Distance(eye, pose.EyeW), 0.5f);
        }

        /// <summary>The whole way: picture through the calibrated camera model, marker detection, pose, eye, screen corners.</summary>
        [Test]
        public void EyeIsRecoveredFromASimulatedPicture([ValueSource(nameof(Eyes))] Vector3 eye)
        {
            ScreenConfig config = Config();
            var go = new GameObject("simulation");
            go.SetActive(false);
            var camera = go.AddComponent<SimulatedFrameSource>();
            camera.config = config;
            camera.calibrationXml = AssetDatabase.LoadAssetAtPath<TextAsset>(Xml);
            camera.shader = Shader.Find("Hidden/FishTank/SimulatedCamera");
            camera.noise = 0.01f;
            camera.Prepare();
            try
            {
                CameraCalibration c = Calibration();
                CameraPose truth = CameraPose.LookAt(eye, Vector3.zero, Vector3.up);
                using var gray = new Mat();
                using var solver = new MarkerPoseSolver(c);
                Imgproc.cvtColor(camera.Render(truth), gray, Imgproc.COLOR_RGBA2GRAY);
                int seen = solver.Detect(gray);
                Assert.GreaterOrEqual(seen, 2, "markers");
                Assert.IsTrue(solver.TrySolve(config, null, out CameraPose pose));
                Assert.IsTrue(new ScreenEdgeDetector().TryDetect(gray, pose, c, config, out Vector2[] corners), "screen corners");
                float worst = 0f;
                for (int i = 0; i < 4; i++)
                {
                    truth.TryProject(config.CornersW()[i], c, out Vector2 p);
                    worst = Mathf.Max(worst, Vector2.Distance(p, corners[i]));
                }
                TestContext.WriteLine($"{seen} markers, rms {solver.RmsPx:F3} px, eye error {Vector3.Distance(eye, pose.EyeW):F2} mm, corner {worst:F2} px");
                Assert.Less(solver.RmsPx, 0.5);
                Assert.Less(Vector3.Distance(eye, pose.EyeW), seen >= 3 ? 2f : 10f); // two markers on one side of the screen: weak geometry
                Assert.Less(worst, 1f);
            }
            finally { camera.Cleanup(); Object.DestroyImmediate(go); }
        }

        [Test]
        public void LayoutIsMeasuredFromSeveralViews()
        {
            CameraCalibration cam = Calibration();
            ScreenConfig real = Config(), guess = Config();
            real.screenWidthMm = 344.2f; real.screenHeightMm = 193.6f; real.markerPlaneOffsetMm = -4f;
            real.markerCentersWMm = new[] { new Vector2(-151f, 125f), new Vector2(154f, 126f), new Vector2(152f, -141f), new Vector2(-152f, -142f) };
            real.markerAnglesDeg = new[] { 0.5f, -0.3f, 2f, -0.6f };
            guess.screenWidthMm = 340f; guess.screenHeightMm = 191f;
            guess.markerCentersWMm = real.markerCentersWMm.Select((c, i) => c + new Vector2(i - 1.5f, 1.5f - i % 3)).ToArray();

            var rng = new System.Random(5);
            var views = new System.Collections.Generic.List<LayoutSolver.View>();
            using var solver = new MarkerPoseSolver(cam);
            for (int i = 0; i < 20; i++)
            {
                float around = i * 2.4f, tilt = Mathf.Lerp(0.1f, 0.85f, i / 19f), distance = 750f + 15f * (i % 7);
                Vector3 eye = distance * new Vector3(Mathf.Sin(tilt) * Mathf.Cos(around), Mathf.Sin(tilt) * Mathf.Sin(around), Mathf.Cos(tilt));
                CameraPose truth = CameraPose.LookAt(eye, Vector3.zero, Vector3.up);
                Vector2 See(Vector3 p) { truth.TryProject(p, cam, out Vector2 px); return px + (Vector2)Noise(rng, 0.3f); }
                for (int id = 0; id < 4; id++) solver.Markers[id] = real.MarkerCornersW(id).Select(See).ToArray();
                Assert.IsTrue(solver.TrySolve(guess, null, out CameraPose pose));
                views.Add(new LayoutSolver.View { pose = pose, pixels = Enumerable.Range(0, 4).SelectMany(id => solver.Markers[id]).Concat(real.CornersW().Select(See)).ToArray() });
            }
            LayoutSolver.Result r = LayoutSolver.Solve(views, guess, cam);
            TestContext.WriteLine($"{r.width:F2} {r.height:F2} z {r.markerZ:F2} rms {r.markerRmsPx:F2} {r.screenRmsPx:F2}");
            Assert.AreEqual(344.2, r.width, 0.5);
            Assert.AreEqual(193.6, r.height, 0.5);
            Assert.AreEqual(-4, r.markerZ, 0.8);
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(real.markerCentersWMm[i].x, r.x[i], 0.5);
                Assert.AreEqual(real.markerCentersWMm[i].y, r.y[i], 0.5);
                Assert.AreEqual(real.markerAnglesDeg[i], r.angleDeg[i], 0.3);
            }
            Assert.Less(r.markerRmsPx, 0.6);
        }

        [Test]
        public void KalmanFilterNeverOvershootsWhenTheMeasurementJumps()
        {
            // As recorded with the real camera: two markers disappear for some frames and the eye jumps by 200 mm.
            var filter = new EyeKalmanFilter();
            Vector3 a = new Vector3(-140f, -88f, 920f), b = new Vector3(-340f, -44f, 908f);
            for (int i = 0; i < 200; i++)
            {
                bool few = i % 40 > 30;
                filter.Update(few ? b : a, new Vector3(1.4f, 1.4f, 0.9f) * (few ? 6f : 1f), i / 24.0);
                Assert.That(filter.Position.x, Is.InRange(-345f, -135f), "frame " + i);
            }
        }

        static Vector3 Noise(System.Random rng, float sigma)
        {
            float G() => sigma * Mathf.Sqrt(-2f * Mathf.Log(1f - (float)rng.NextDouble())) * Mathf.Cos(2f * Mathf.PI * (float)rng.NextDouble());
            return new Vector3(G(), G(), G());
        }

        [Test]
        public void KalmanFilterCalmsAStillEyeAndFollowsAMovingOne()
        {
            var rng = new System.Random(462);
            var filter = new EyeKalmanFilter();
            JitterStats raw = new JitterStats(), calm = new JitterStats();
            for (int i = 0; i < 600; i++)
            {
                Vector3 z = new Vector3(10f, -200f, 400f) + Noise(rng, 0.6f);
                filter.Update(z, Vector3.one * 0.6f, i / 30.0);
                if (i > 60) { raw.Add(z); calm.Add(filter.Position); }
            }
            Assert.Less(calm.Std().magnitude, 0.6f * raw.Std().magnitude);

            var v = new Vector3(300f, -100f, 50f);
            filter.Reset();
            for (int i = 0; i < 90; i++) filter.Update(v * (i / 30f), Vector3.one * 0.6f, i / 30.0);
            Assert.Less(Vector3.Distance(filter.Position, v * (89 / 30f)), 0.05f); // no lag at constant velocity
        }

        [Test]
        public void KalmanFilterIgnoresOneOutlierButAcceptsARealJump()
        {
            var filter = new EyeKalmanFilter();
            Vector3 a = new Vector3(0f, 0f, 400f), b = new Vector3(300f, 0f, 400f);
            int i = 0;
            for (; i < 60; i++) filter.Update(a, Vector3.one * 0.6f, i / 30.0);
            Assert.IsFalse(filter.Update(b, Vector3.one * 0.6f, i++ / 30.0));
            Assert.Less(Vector3.Distance(filter.Position, a), 1f);
            filter.Update(a, Vector3.one * 0.6f, i++ / 30.0);
            for (int k = 0; k < 5; k++) filter.Update(b, Vector3.one * 0.6f, i++ / 30.0);
            Assert.Less(Vector3.Distance(filter.Position, b), 1f);
        }
    }
}
