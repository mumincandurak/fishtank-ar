using System;
using System.Collections.Generic;
using System.Linq;
using OpenCVForUnity.CoreModule;
using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Finds the four screen corners in the image itself (bright screen against its dark bezel), without using the
    /// markers' accuracy. Comparing them with the corners projected by the pose gives the geometric error.
    /// </summary>
    public class ScreenEdgeDetector
    {
        const int Samples = 48;
        const float SearchPx = 9f, StepPx = 0.5f, MinContrast = 18f;
        byte[] _pixels = Array.Empty<byte>();
        int _w, _h;

        /// <summary>Detected corners in pixels (TL, TR, BR, BL); searched close to the pose's prediction.</summary>
        public bool TryDetect(Mat gray, CameraPose pose, CameraCalibration cam, ScreenConfig config, out Vector2[] corners)
        {
            corners = null;
            _w = gray.cols(); _h = gray.rows();
            if (_pixels.Length != _w * _h) _pixels = new byte[_w * _h];
            gray.get(0, 0, _pixels);

            Vector3[] c = config.CornersW();
            var lines = new (double a, double b, double c)[4];
            for (int side = 0; side < 4; side++)
            {
                Vector3 p = c[side], q = c[(side + 1) % 4], outward = (p + q).normalized;
                var points = new List<(double x, double y)>();
                for (int i = 0; i < Samples; i++)
                {
                    Vector3 at = Vector3.Lerp(p, q, Mathf.Lerp(0.06f, 0.94f, i / (Samples - 1f)));
                    if (pose.TryProject(at, cam, out Vector2 px) && pose.TryProject(at + outward, cam, out Vector2 outer) &&
                        TryEdge(px, (outer - px).normalized, out Vector2 edge))
                        points.Add(cam.ToNormalized(edge.x, edge.y)); // lines are only straight without distortion
                }
                if (points.Count < Samples / 2 || !TryLine(points, 1.0 / cam.Fx, out lines[side])) return false;
            }
            corners = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                // Corner i lies on side i−1 and side i.
                var l = lines[(i + 3) % 4]; var m = lines[i];
                double det = l.a * m.b - m.a * l.b;
                if (Math.Abs(det) < 1e-9) return false;
                (double u, double v) = cam.ToPixel((l.b * m.c - m.b * l.c) / det, (m.a * l.c - l.a * m.c) / det);
                corners[i] = new Vector2((float)u, (float)v);
            }
            return true;
        }

        /// <summary>Strongest bright-to-dark step along the outward normal, with sub-pixel peak.</summary>
        bool TryEdge(Vector2 at, Vector2 n, out Vector2 edge)
        {
            int count = Mathf.RoundToInt(2 * SearchPx / StepPx) + 1, best = -1;
            var g = new float[count];
            for (int i = 0; i < count; i++)
            {
                float d = -SearchPx + i * StepPx;
                g[i] = Sample(at + n * (d - 1.5f)) - Sample(at + n * (d + 1.5f));
                if (best < 0 || g[i] > g[best]) best = i;
            }
            edge = default;
            if (g[best] < MinContrast || best == 0 || best == count - 1) return false;
            float l = g[best - 1], r = g[best + 1], bend = l - 2 * g[best] + r;
            float shift = Mathf.Abs(bend) > 1e-3f ? Mathf.Clamp(0.5f * (l - r) / bend, -1f, 1f) : 0f;
            edge = at + n * (-SearchPx + (best + shift) * StepPx);
            return true;
        }

        float Sample(Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(p.x), 0, _w - 2), y = Mathf.Clamp(Mathf.FloorToInt(p.y), 0, _h - 2);
            float fx = Mathf.Clamp01(p.x - x), fy = Mathf.Clamp01(p.y - y);
            int i = y * _w + x;
            return Mathf.Lerp(Mathf.Lerp(_pixels[i], _pixels[i + 1], fx), Mathf.Lerp(_pixels[i + _w], _pixels[i + _w + 1], fx), fy);
        }

        /// <summary>Line a·x + b·y + c = 0 by total least squares, twice without outliers.</summary>
        static bool TryLine(List<(double x, double y)> points, double pixel, out (double a, double b, double c) line)
        {
            line = default;
            int needed = points.Count / 2;
            for (int pass = 0; pass < 3; pass++)
            {
                double mx = points.Average(p => p.x), my = points.Average(p => p.y), xx = 0, xy = 0, yy = 0;
                foreach ((double x, double y) in points) { xx += (x - mx) * (x - mx); xy += (x - mx) * (y - my); yy += (y - my) * (y - my); }
                double angle = 0.5 * Math.Atan2(2 * xy, xx - yy), a = -Math.Sin(angle), b = Math.Cos(angle), c = -(a * mx + b * my);
                line = (a, b, c);
                double median = points.Select(p => Math.Abs(a * p.x + b * p.y + c)).OrderBy(d => d).ElementAt(points.Count / 2);
                double limit = Math.Max(3 * median, 0.3 * pixel);
                points = points.Where(p => Math.Abs(a * p.x + b * p.y + c) <= limit).ToList();
                if (points.Count < needed) return false;
            }
            return true;
        }
    }
}
