using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Measures the four sides of a detected marker again and intersects them. The detector sometimes joins the black
    /// marker with the black bezel next to it, which moves the side facing the screen by up to 5 mm. Here every side is
    /// searched from the inside of the marker outwards: its edge is the first dark-to-bright step, the bezel comes later.
    /// </summary>
    public class MarkerEdgeRefiner
    {
        const int Samples = 24, MinPoints = 10;
        const float StepPx = 0.25f, HalfGapPx = 0.75f, MinContrast = 15f;
        byte[] _pixels;
        int _w, _h;

        /// <summary>Grey picture, row by row from the top.</summary>
        public void SetImage(byte[] pixels, int width, int height) { _pixels = pixels; _w = width; _h = height; }

        /// <summary>Corners in the order of the input; false if a side is not clearly visible.</summary>
        public bool TryRefine(Vector2[] detected, out Vector2[] corners)
        {
            // First a wide search, then a narrow one around the corrected sides (in marker cells, 1 cell = side / 6).
            corners = null;
            if (!TryPass(detected, 1f, 0.5f, out Vector2[] first) || !TryPass(first, 0.45f, 0.45f, out Vector2[] second)) return false;
            for (int i = 0; i < 4; i++)
            {
                float before = Vector2.Distance(detected[i], detected[(i + 1) % 4]), after = Vector2.Distance(second[i], second[(i + 1) % 4]);
                if (!(after > 0.7f * before && after < 1.3f * before)) return false;
            }
            corners = second;
            return true;
        }

        bool TryPass(Vector2[] q, float insideCells, float outsideCells, out Vector2[] corners)
        {
            corners = null;
            Vector2 centre = (q[0] + q[1] + q[2] + q[3]) / 4f;
            var normals = new Vector2[4];
            var offsets = new float[4]; // line: n·p = offset, relative to the centre
            for (int s = 0; s < 4; s++)
            {
                Vector2 a = q[s], side = q[(s + 1) % 4] - a;
                float cell = side.magnitude / 6f;
                if (cell < 2f) return false;
                Vector2 n = new Vector2(side.y, -side.x).normalized;
                if (Vector2.Dot(a - centre, n) < 0f) n = -n;
                var points = new List<Vector2>();
                for (int i = 0; i < Samples; i++)
                {
                    Vector2 at = a + side * Mathf.Lerp(0.1f, 0.9f, i / (Samples - 1f));
                    if (TryEdge(at, n, -insideCells * cell, outsideCells * cell, out Vector2 edge)) points.Add(edge - centre);
                }
                if (!TryLine(points, out normals[s], out offsets[s])) return false;
            }
            var result = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                // Corner i lies on side i−1 and side i.
                int j = (i + 3) % 4;
                Vector2 a = normals[j], b = normals[i];
                float det = a.x * b.y - a.y * b.x;
                if (Mathf.Abs(det) < 0.05f) return false;
                result[i] = centre + new Vector2(offsets[j] * b.y - a.y * offsets[i], a.x * offsets[i] - offsets[j] * b.x) / det;
            }
            corners = result;
            return true;
        }

        /// <summary>First strong dark-to-bright step from inside to outside, with sub-pixel peak.</summary>
        bool TryEdge(Vector2 at, Vector2 n, float from, float to, out Vector2 edge)
        {
            edge = default;
            int count = Mathf.FloorToInt((to - from) / StepPx) + 1;
            var g = new float[count];
            for (int i = 0; i < count; i++)
            {
                float d = from + i * StepPx;
                g[i] = Sample(at + n * (d + HalfGapPx)) - Sample(at + n * (d - HalfGapPx));
            }
            float max = g.Max();
            if (max < MinContrast) return false;
            int k = Array.FindIndex(g, v => v > 0.6f * max);
            while (k + 1 < count && g[k + 1] > g[k]) k++;
            if (k == 0 || k == count - 1) return false;
            float l = g[k - 1], r = g[k + 1], bend = l - 2 * g[k] + r;
            float shift = Mathf.Abs(bend) > 1e-3f ? Mathf.Clamp(0.5f * (l - r) / bend, -1f, 1f) : 0f;
            edge = at + n * (from + (k + shift) * StepPx);
            return true;
        }

        float Sample(Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(p.x), 0, _w - 2), y = Mathf.Clamp(Mathf.FloorToInt(p.y), 0, _h - 2);
            float fx = Mathf.Clamp01(p.x - x), fy = Mathf.Clamp01(p.y - y);
            int i = y * _w + x;
            return Mathf.Lerp(Mathf.Lerp(_pixels[i], _pixels[i + 1], fx), Mathf.Lerp(_pixels[i + _w], _pixels[i + _w + 1], fx), fy);
        }

        /// <summary>Total least squares line, three times without outliers.</summary>
        static bool TryLine(List<Vector2> points, out Vector2 normal, out float offset)
        {
            normal = default; offset = 0f;
            for (int pass = 0; pass < 4; pass++)
            {
                if (points.Count < MinPoints) return false;
                float mx = points.Average(p => p.x), my = points.Average(p => p.y), xx = 0, xy = 0, yy = 0;
                foreach (Vector2 p in points) { xx += (p.x - mx) * (p.x - mx); xy += (p.x - mx) * (p.y - my); yy += (p.y - my) * (p.y - my); }
                float angle = 0.5f * Mathf.Atan2(2 * xy, xx - yy);
                Vector2 n = normal = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
                float o = offset = n.x * mx + n.y * my;
                float limit = Mathf.Max(3f * points.Select(p => Mathf.Abs(Vector2.Dot(n, p) - o)).OrderBy(d => d).ElementAt(points.Count / 2), 0.3f);
                points = points.Where(p => Mathf.Abs(Vector2.Dot(n, p) - o) <= limit).ToList();
            }
            return true;
        }
    }
}
