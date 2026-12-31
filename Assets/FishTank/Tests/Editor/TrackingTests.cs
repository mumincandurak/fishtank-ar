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
            config.markerTilts[0] = new Vector3(0.02f, 0.15f, 1f);
            config.markerTilts[3] = new Vector3(0f, -0.2f, -1f);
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
                int seen = 0;
                for (int k = 0; k < 100 && seen < 2; k++) // the trial watermark can hide a marker; it moves every 31 pictures
                {
                    Imgproc.cvtColor(camera.Render(truth), gray, Imgproc.COLOR_RGBA2GRAY);
                    seen = solver.Detect(gray);
                }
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
                Assert.Less(solver.RmsPx, 0.7);
                Assert.Less(Vector3.Distance(eye, pose.EyeW), seen >= 3 ? 0.005f * eye.magnitude : 10f); // 0.5 % of the distance; two markers on one side of the screen: weak geometry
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
            real.markerTilts = new[] { new Vector3(0f, 0.15f, 1f), new Vector3(0.03f, 0.05f, 1f), new Vector3(0.02f, -0.1f, -1f), new Vector3(0f, -0.2f, -1f) };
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
                Assert.AreEqual(real.markerAnglesDeg[i], r.angleDeg[i], 0.4);
                Assert.AreEqual(real.markerTilts[i].x, r.tilt[i].x, 0.04);
                Assert.AreEqual(real.markerTilts[i].y, r.tilt[i].y, 0.04);
                Assert.AreEqual(real.markerTilts[i].z, r.tilt[i].z, 0.8);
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

        /// <summary>
        /// Photo of the real setup, reduced to the size of the video. With a large refinement window the corners next to
        /// the dark bezel were wrong by 4 to 6 px; the simulation did not show that. Reference: the 4032 px original.
        /// </summary>
        [Test]
        public void MarkerCornersNextToTheRealBezelStayExact()
        {
            Vector2[][] expected =
            {
                new[] { new Vector2(276.60f, 173.52f), new Vector2(363.51f, 180.60f), new Vector2(362.54f, 262.64f), new Vector2(276.23f, 256.74f) },
                new[] { new Vector2(871.62f, 218.63f), new Vector2(938.51f, 223.29f), new Vector2(940.44f, 293.72f), new Vector2(872.88f, 290.71f) },
                new[] { new Vector2(881.35f, 723.30f), new Vector2(951.88f, 719.58f), new Vector2(959.11f, 797.35f), new Vector2(888.33f, 802.40f) },
                new[] { new Vector2(261.05f, 747.27f), new Vector2(352.03f, 743.63f), new Vector2(348.62f, 833.76f), new Vector2(255.22f, 839.73f) }
            };
            var photo = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            photo.LoadImage(System.IO.File.ReadAllBytes("Assets/FishTank/Tests/Editor/Data/real_setup.png"));
            var rgba = new Texture2D(photo.width, photo.height, TextureFormat.RGBA32, false);
            rgba.SetPixels32(photo.GetPixels32());
            using var mat = new Mat(rgba.height, rgba.width, CvType.CV_8UC4);
            using var gray = new Mat();
            using var solver = new MarkerPoseSolver(Calibration());
            OpenCVForUnity.UnityIntegration.OpenCVMatUnityUtils.Texture2DToMat(rgba, mat);
            Imgproc.cvtColor(mat, gray, Imgproc.COLOR_RGBA2GRAY);
            Assert.GreaterOrEqual(solver.Detect(gray), 3); // the trial watermark may hide one
            // The watermark lands at a random place and may spoil a marker corner; the large window spoiled at least four.
            int wrong = solver.Markers.Sum(m => Enumerable.Range(0, 4).Count(i => Vector2.Distance(expected[m.Key][i], m.Value[i]) > 1f));
            Assert.LessOrEqual(wrong, 2);
            Object.DestroyImmediate(photo);
            Object.DestroyImmediate(rgba);
        }

        /// <summary>The detector sometimes joins a marker with the bezel; its side is then up to 5 mm too far out.</summary>
        [Test]
        public void SideJoinedWithTheBezelIsMovedBackToTheMarker([Values(0f, 4f, 7f)] float shiftPx)
        {
            var photo = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            photo.LoadImage(System.IO.File.ReadAllBytes("Assets/FishTank/Tests/Editor/Data/real_setup.png"));
            Color32[] colors = photo.GetPixels32(); // rows from the bottom
            int w = photo.width, h = photo.height;
            var gray = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c = colors[(h - 1 - y) * w + x];
                    gray[y * w + x] = (byte)(0.299f * c.r + 0.587f * c.g + 0.114f * c.b + 0.5f);
                }
            Object.DestroyImmediate(photo);
            var refiner = new MarkerEdgeRefiner();
            refiner.SetImage(gray, w, h);
            Vector2[] exact = { new Vector2(276.60f, 173.52f), new Vector2(363.51f, 180.60f), new Vector2(362.54f, 262.64f), new Vector2(276.23f, 256.74f) };
            Vector2[] detected = { exact[0], exact[1], exact[2] + new Vector2(0f, shiftPx), exact[3] + new Vector2(0f, 0.5f * shiftPx) };
            Assert.IsTrue(refiner.TryRefine(detected, out Vector2[] corners));
            for (int i = 0; i < 4; i++) Assert.Less(Vector2.Distance(exact[i], corners[i]), 0.8f, "corner " + i);
        }

        [Test]
        public void EyeStaysWhenMarkersAreCovered([Values(2, 3)] int left, [Values(1f, 2.4f)] float layoutError)
        {
            // The real markers lie a little differently from the measured layout, as in the real setup.
            ScreenConfig config = Config(), real = Config();
            real.markerCentersWMm = config.markerCentersWMm.Select((m, i) => m + layoutError * new Vector2(0.6f - 0.4f * i, i % 2 == 0 ? 0.7f : -0.6f)).ToArray();
            real.markerTilts = new[] { new Vector3(0f, 0.03f, 1.5f), new Vector3(0.02f, 0f, -1f), new Vector3(0f, 0f, 1f), new Vector3(0f, -0.03f, -1.5f) };
            CameraCalibration cam = Calibration();
            using var solver = new MarkerPoseSolver(cam);
            void See(Vector3 eye, int markers)
            {
                CameraPose truth = CameraPose.LookAt(eye, Vector3.zero, Vector3.up);
                solver.Markers.Clear();
                for (int id = 0; id < markers; id++)
                    solver.Markers[id] = real.MarkerCornersW(id).Select(p => { truth.TryProject(p, cam, out Vector2 px); return px; }).ToArray();
            }
            Vector3 at = new Vector3(280f, 20f, 760f);
            See(at, 4);
            Assert.IsTrue(solver.TrySolve(config, null, out CameraPose all));

            // One picture with a half covered marker must not spoil what was learned.
            solver.Markers[3] = solver.Markers[3].Select(c => c + new Vector2(3f, 3f)).ToArray();
            Assert.IsTrue(solver.TrySolve(config, all.EyeW, out _));

            See(at, left);
            solver.useOffsets = false;
            Assert.IsTrue(solver.TrySolve(config, all.EyeW, out CameraPose without));
            solver.useOffsets = true;
            Assert.IsTrue(solver.TrySolve(config, all.EyeW, out CameraPose with));
            float jumpWithout = Vector3.Distance(all.EyeW, without.EyeW), jumpWith = Vector3.Distance(all.EyeW, with.EyeW);
            TestContext.WriteLine($"jump {jumpWithout:F2} mm without, {jumpWith:F2} mm with offsets");
            Assert.Greater(jumpWithout, 1f);
            Assert.Less(jumpWith, 0.2f);

            // Far from the place where they were learned the offsets must not be used.
            Vector3 far = at + new Vector3(-100f, 0f, 0f);
            See(far, left);
            Assert.IsTrue(solver.TrySolve(config, far, out CameraPose moved));
            solver.useOffsets = false;
            Assert.IsTrue(solver.TrySolve(config, far, out CameraPose plain));
            Assert.Less(Vector3.Distance(moved.EyeW, plain.EyeW), 1e-3f);
        }

        /// <summary>The phone changes the crop: the camera matrix must follow, in both directions, and not when it is unclear.</summary>
        [Test]
        public void CropOfThePhoneIsRecognised()
        {
            ScreenConfig config = Config();
            CameraCalibration[] crops = CropDetector.Scales.Select(s => Calibration().Scaled(s)).ToArray();
            using var solver = new MarkerPoseSolver(crops[0]);
            var detector = new CropDetector();
            void Show(Vector3 eye, int crop, int pictures)
            {
                CameraPose truth = CameraPose.LookAt(eye, Vector3.zero, Vector3.up);
                for (int id = 0; id < 4; id++)
                    solver.Markers[id] = config.MarkerCornersW(id).Select(p => { truth.TryProject(p, crops[crop], out Vector2 px); return px; }).ToArray();
                for (int i = 0; i < pictures; i++)
                    if (detector.Update(k => solver.ErrorWith(crops[k], config))) solver.Use(crops[detector.Current]);
            }
            Vector3 side = new Vector3(0f, -600f, 620f);
            Show(side, 0, 10); Assert.AreEqual(0, detector.Current);
            Show(side, 1, 2); Assert.AreEqual(0, detector.Current); // two pictures are not enough
            Show(side, 1, 6); Assert.AreEqual(1, detector.Current);
            Assert.IsTrue(solver.TrySolve(config, null, out CameraPose pose));
            Assert.Less(Vector3.Distance(side, pose.EyeW), 0.2f);
            Show(new Vector3(0f, 5f, 900f), 1, 10); Assert.AreEqual(1, detector.Current);
            Show(side, 0, 10); Assert.AreEqual(0, detector.Current);
        }

        [Test]
        public void OnlySuddenTurnsOfThePictureAreUndone()
        {
            var turn = new OrientationLock();
            double t = 0;
            for (int a = 0; a <= 400; a += 8) Assert.IsFalse(turn.Update(a, t += 1 / 24.0)); // a hand, 190 degrees per second
            Assert.IsFalse(turn.TurnedOver);
            Assert.IsTrue(turn.Update(400 + 180 + 5, t += 0.1));
            Assert.IsTrue(turn.TurnedOver);
            Assert.IsFalse(turn.Update(400 + 180 + 8, t += 1 / 24.0));
            Assert.IsFalse(turn.Update(400 + 180 + 80, t += 0.2)); // a fast hand must not change anything
            Assert.IsTrue(turn.TurnedOver);
            Assert.IsTrue(turn.Update(400 + 80, t += 1 / 24.0));
            Assert.IsFalse(turn.TurnedOver);
            Assert.IsFalse(turn.Update(300, t += 5)); // not seen for long: may be the hand
        }

        [Test]
        public void MarkerDirectionDoesNotDependOnHowItWasGlued()
        {
            ScreenConfig config = Config();
            config.markerQuarterTurns = new[] { 0, 1, 2, 3 };
            for (int id = 0; id < 4; id++)
            {
                Vector2 top = OrientationLock.TopEdge(config.MarkerCornersW(id).Select(p => new Vector2(p.x, -p.y)).ToArray(), config.markerQuarterTurns[id]);
                Assert.Less(Vector2.Distance(Vector2.right, top), 1e-4f, "marker " + id);
            }
        }

        [Test]
        public void FlashDelayIsFoundInTheBrightnessCurve()
        {
            const double delay = 0.14;
            var samples = new System.Collections.Generic.List<(double, double)>();
            double[] flashes = { 1.0, 3.4, 5.8 };
            for (int i = 0; i < 180; i++)
            {
                double t = i / 24.0;
                bool white = flashes.Any(f => t >= f + delay && t < f + delay + 1.2);
                samples.Add((t, (white ? 170 : 40) + i % 3));
            }
            var found = FlashLatency.Delays(samples, flashes, 1.2);
            Assert.AreEqual(3, found.Count);
            foreach (double d in found) Assert.That(d, Is.InRange(delay, delay + 1 / 24.0 + 1e-6)); // up to one picture later
            Assert.IsEmpty(FlashLatency.Delays(samples.Select(s => (s.Item1, 40.0)).ToList(), flashes, 1.2));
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
        public void PredictionBetweenCameraPicturesIsSmoother()
        {
            var filter = new EyeKalmanFilter();
            var rng = new System.Random(5);
            Vector3 h1 = default, h2 = default, p1 = default, p2 = default;
            float held = 0f, predicted = 0f;
            for (int i = 0; i < 1200; i++) // drawn at 120 Hz, camera at 24 Hz, hand swinging at 0.4 Hz
            {
                double t = i / 120.0;
                if (i % 5 == 0) filter.Update(new Vector3(120f * Mathf.Sin(2.513f * (float)t), -300f, 800f) + Noise(rng, 0.3f), Vector3.one, t);
                Vector3 h = filter.Position, p = filter.PredictPosition(t);
                if (i > 240) { held += (h - 2f * h1 + h2).sqrMagnitude; predicted += (p - 2f * p1 + p2).sqrMagnitude; }
                h2 = h1; h1 = h; p2 = p1; p1 = p;
            }
            Assert.Less(Mathf.Sqrt(predicted), 0.5f * Mathf.Sqrt(held));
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
