using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Measures the marker layout and the screen size with the calibrated camera (bundle adjustment).
    /// Unknown: the pose of every view; x, y, angle, height and slope of the four markers (the board bends, so they do not
    /// share a plane); the screen's width and height. Known: the marker side (gives the scale). Minimised: the reprojection error of all
    /// marker and screen corners, with Levenberg-Marquardt and Huber weights.
    /// </summary>
    public static class LayoutSolver
    {
        [Serializable]
        public class View
        {
            /// <summary>16 marker corners (ID 0-3) followed by the screen corners TL, TR, BR, BL, in pixels.</summary>
            public Vector2[] pixels;
            [NonSerialized] public CameraPose pose;
            /// <summary>Camera of this view (crop); null: the common one.</summary>
            [NonSerialized] public CameraCalibration camera;
            public float crop = 1f;
        }

        public class Result
        {
            public double width, height, markerZ, markerRmsPx, screenRmsPx, screenMedianPx;
            public double[] x = new double[4], y = new double[4], angleDeg = new double[4];
            /// <summary>Slope along x and y, and height above markerZ.</summary>
            public Vector3[] tilt = new Vector3[4];

            public void ApplyTo(ScreenConfig c)
            {
                c.screenWidthMm = (float)width;
                c.screenHeightMm = (float)height;
                c.markerPlaneOffsetMm = (float)markerZ;
                for (int i = 0; i < 4; i++)
                {
                    c.markerCentersWMm[i] = new Vector2((float)x[i], (float)y[i]);
                    c.markerAnglesDeg[i] = (float)angleDeg[i];
                    c.markerTilts[i] = tilt[i];
                }
            }
        }

        const int Flat = 15, Shared = Flat + 12, Points = 20;
        const double HuberPx = 1.0, ScreenWeight = 0.5;
        // Weak prior: a flat board. It only decides what the pictures cannot (common height, slopes seen from above).
        const double HeightPrior = 0.03 * 0.03, SlopePrior = 1.0;

        /// <summary>Unknowns from Flat on: slope x, slope y, height of each marker.</summary>
        static bool IsSlope(int column) => column >= Flat && column < Shared && (column - Flat) % 3 < 2;
        static double Prior(int column) => IsSlope(column) ? SlopePrior : HeightPrior;

        public static Result Solve(IList<View> views, ScreenConfig start, CameraCalibration cam)
        {
            int n = Shared + 6 * views.Count;
            var p = new double[n]; // shared: w, h, z, then x, y, angle per marker, then its slope and height; per view: rotation update, t
            p[0] = start.screenWidthMm; p[1] = start.screenHeightMm; p[2] = start.markerPlaneOffsetMm;
            for (int i = 0; i < 4; i++)
            {
                p[3 + 3 * i] = start.markerCentersWMm[i].x;
                p[4 + 3 * i] = start.markerCentersWMm[i].y;
                p[5 + 3 * i] = start.markerAnglesDeg[i] * Math.PI / 180;
                for (int k = 0; k < 3; k++) p[Flat + 3 * i + k] = start.markerTilts[i][k];
            }
            for (int v = 0; v < views.Count; v++) Array.Copy(views[v].pose.t, 0, p, Shared + 6 * v + 3, 3);

            double lambda = 1e-3, cost = Cost(p, views, start, cam);
            for (int iteration = 0; iteration < 100; iteration++)
            {
                var a = new double[n, n];
                var b = new double[n];
                for (int v = 0; v < views.Count; v++) AddView(p, v, views[v], start, cam, a, b);
                for (int k = Flat; k < Shared; k++) { a[k, k] += Prior(k); b[k] -= Prior(k) * p[k]; }
                bool improved = false;
                double before = cost;
                for (int attempt = 0; attempt < 8 && !improved; attempt++)
                {
                    double[] step = SolveDamped(a, b, lambda);
                    double[] q = p.Zip(step, (s, d) => s + d).ToArray();
                    double c = Cost(q, views, start, cam);
                    improved = c < cost;
                    if (improved) { p = q; cost = c; lambda = Math.Max(lambda / 5, 1e-12); }
                    else lambda *= 5;
                }
                if (!improved || before - cost < 1e-9 * before) break;
            }

            double mean = (p[Flat + 2] + p[Flat + 5] + p[Flat + 8] + p[Flat + 11]) / 4;
            var result = new Result { width = p[0], height = p[1], markerZ = p[2] + mean };
            for (int i = 0; i < 4; i++) result.tilt[i] = new Vector3((float)p[Flat + 3 * i], (float)p[Flat + 3 * i + 1], (float)(p[Flat + 3 * i + 2] - mean));
            var screenErrors = new List<double>();
            for (int i = 0; i < 4; i++) { result.x[i] = p[3 + 3 * i]; result.y[i] = p[4 + 3 * i]; result.angleDeg[i] = p[5 + 3 * i] * 180 / Math.PI; }
            double marker = 0, screen = 0;
            var r = new double[2 * Points];
            for (int v = 0; v < views.Count; v++)
            {
                Residuals(p, v, views[v], start, cam, r);
                for (int i = 0; i < 32; i++) marker += r[i] * r[i];
                for (int i = 32; i < 40; i++) screen += r[i] * r[i];
                for (int i = 16; i < 20; i++) screenErrors.Add(Math.Sqrt(r[2 * i] * r[2 * i] + r[2 * i + 1] * r[2 * i + 1]));
            }
            result.markerRmsPx = Math.Sqrt(marker / (16 * views.Count));
            result.screenRmsPx = Math.Sqrt(screen / (4 * views.Count));
            screenErrors.Sort();
            result.screenMedianPx = screenErrors[screenErrors.Count / 2];
            return result;
        }

        static double Weight(double[] r, int point)
        {
            double e = Math.Sqrt(r[2 * point] * r[2 * point] + r[2 * point + 1] * r[2 * point + 1]);
            return (point < 16 ? 1 : ScreenWeight) * (e <= HuberPx ? 1 : HuberPx / e);
        }

        static double Cost(double[] p, IList<View> views, ScreenConfig c, CameraCalibration cam)
        {
            double sum = 0;
            for (int k = Flat; k < Shared; k++) sum += Prior(k) * p[k] * p[k];
            var r = new double[2 * Points];
            for (int v = 0; v < views.Count; v++)
            {
                Residuals(p, v, views[v], c, cam, r);
                for (int i = 0; i < Points; i++)
                {
                    double e = Math.Sqrt(r[2 * i] * r[2 * i] + r[2 * i + 1] * r[2 * i + 1]);
                    sum += (i < 16 ? 1 : ScreenWeight) * (e <= HuberPx ? e * e : HuberPx * (2 * e - HuberPx));
                }
            }
            return sum;
        }

        /// <summary>Projected minus measured pixel coordinates of one view.</summary>
        static void Residuals(double[] p, int v, View view, ScreenConfig c, CameraCalibration cam, double[] r)
        {
            int o = Shared + 6 * v;
            cam = view.camera ?? cam;
            double[] rot = Multiply(Rotation(p[o], p[o + 1], p[o + 2]), view.pose.r);
            for (int i = 0; i < Points; i++)
            {
                double x, y, z = 0;
                if (i < 16)
                {
                    int id = i / 4, k = ((i % 4 + c.markerQuarterTurns[id]) % 4 + 4) % 4;
                    double s = c.markerSizeMm / 2, cx = k == 0 || k == 3 ? -s : s, cy = k < 2 ? s : -s;
                    double cos = Math.Cos(p[5 + 3 * id]), sin = Math.Sin(p[5 + 3 * id]);
                    // Same model as ScreenConfig.MarkerCornersW.
                    double dx = cos * cx - sin * cy, dy = sin * cx + cos * cy, sx = p[Flat + 3 * id], sy = p[Flat + 3 * id + 1];
                    double g = sx * sx + sy * sy, along = sx * dx + sy * dy, shorter = 1 / Math.Sqrt(1 + g), change = g > 1e-12 ? along * (shorter - 1) / g : 0;
                    x = p[3 + 3 * id] + dx + sx * change;
                    y = p[4 + 3 * id] + dy + sy * change;
                    z = p[2] + p[Flat + 3 * id + 2] + along * shorter;
                }
                else
                {
                    x = (i == 17 || i == 18 ? 0.5 : -0.5) * p[0];
                    y = (i < 18 ? 0.5 : -0.5) * p[1];
                }
                double X = rot[0] * x + rot[1] * y + rot[2] * z + p[o + 3], Y = rot[3] * x + rot[4] * y + rot[5] * z + p[o + 4], Z = rot[6] * x + rot[7] * y + rot[8] * z + p[o + 5];
                (double px, double py) = cam.ToPixel(X / Z, Y / Z);
                r[2 * i] = px - view.pixels[i].x;
                r[2 * i + 1] = py - view.pixels[i].y;
            }
        }

        /// <summary>Adds JᵀWJ and −JᵀWr of one view; only the shared unknowns and its own pose are involved.</summary>
        static void AddView(double[] p, int v, View view, ScreenConfig c, CameraCalibration cam, double[,] a, double[] b)
        {
            int[] columns = Enumerable.Range(0, Shared).Concat(Enumerable.Range(Shared + 6 * v, 6)).ToArray();
            var r = new double[2 * Points];
            Residuals(p, v, view, c, cam, r);
            var j = new double[columns.Length][];
            var minus = new double[2 * Points];
            for (int k = 0; k < columns.Length; k++)
            {
                int column = columns[k];
                bool angle = column < Shared ? IsSlope(column) || column > 2 && column < Flat && (column - 3) % 3 == 2 : (column - Shared) % 6 < 3;
                double d = angle ? 1e-6 : 1e-3, old = p[column];
                j[k] = new double[2 * Points];
                p[column] = old + d; Residuals(p, v, view, c, cam, j[k]);
                p[column] = old - d; Residuals(p, v, view, c, cam, minus);
                p[column] = old;
                for (int i = 0; i < 2 * Points; i++) j[k][i] = (j[k][i] - minus[i]) / (2 * d);
            }
            for (int i = 0; i < 2 * Points; i++)
            {
                double w = Weight(r, i / 2);
                for (int k = 0; k < columns.Length; k++)
                {
                    b[columns[k]] -= w * j[k][i] * r[i];
                    for (int l = 0; l < columns.Length; l++) a[columns[k], columns[l]] += w * j[k][i] * j[l][i];
                }
            }
        }

        /// <summary>(A + λ·diag A)·x = b by Cholesky decomposition.</summary>
        static double[] SolveDamped(double[,] a, double[] b, double lambda)
        {
            int n = b.Length;
            var l = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int k = 0; k <= i; k++)
                {
                    double s = a[i, k] * (i == k ? 1 + lambda : 1) + (i == k ? 1e-12 : 0);
                    for (int m = 0; m < k; m++) s -= l[i, m] * l[k, m];
                    l[i, k] = i == k ? Math.Sqrt(Math.Max(s, 1e-12)) : s / l[k, k];
                }
            var x = new double[n];
            for (int i = 0; i < n; i++)
            {
                double s = b[i];
                for (int m = 0; m < i; m++) s -= l[i, m] * x[m];
                x[i] = s / l[i, i];
            }
            for (int i = n - 1; i >= 0; i--)
            {
                double s = x[i];
                for (int m = i + 1; m < n; m++) s -= l[m, i] * x[m];
                x[i] = s / l[i, i];
            }
            return x;
        }

        /// <summary>Rotation vector to matrix (Rodrigues).</summary>
        static double[] Rotation(double x, double y, double z)
        {
            double angle = Math.Sqrt(x * x + y * y + z * z);
            if (angle < 1e-12) return new double[] { 1, -z, y, z, 1, -x, -y, x, 1 };
            x /= angle; y /= angle; z /= angle;
            double c = Math.Cos(angle), s = Math.Sin(angle), k = 1 - c;
            return new[] { c + x * x * k, x * y * k - z * s, x * z * k + y * s, y * x * k + z * s, c + y * y * k, y * z * k - x * s, z * x * k - y * s, z * y * k + x * s, c + z * z * k };
        }

        static double[] Multiply(double[] a, double[] b)
        {
            var m = new double[9];
            for (int i = 0; i < 9; i++) for (int k = 0; k < 3; k++) m[i] += a[i / 3 * 3 + k] * b[k * 3 + i % 3];
            return m;
        }
    }
}
