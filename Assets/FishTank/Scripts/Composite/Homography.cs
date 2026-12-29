using System;
using UnityEngine;

namespace FishTank
{
    /// <summary>Plane-to-plane mapping from four point pairs (direct linear transform with h33 = 1).</summary>
    public static class Homography
    {
        /// <summary>Row-major H with dst ~ H·(src, 1). False if three points are collinear.</summary>
        public static bool TryFromCorners((double x, double y)[] src, (double x, double y)[] dst, out double[] h)
        {
            // Every pair gives two rows: u = (h0 x + h1 y + h2) / (h6 x + h7 y + 1), v likewise.
            var a = new double[8, 9];
            for (int i = 0; i < 4; i++)
            {
                (double x, double y) = src[i];
                (double u, double v) = dst[i];
                double[] r0 = { x, y, 1, 0, 0, 0, -u * x, -u * y, u }, r1 = { 0, 0, 0, x, y, 1, -v * x, -v * y, v };
                for (int c = 0; c < 9; c++) { a[2 * i, c] = r0[c]; a[2 * i + 1, c] = r1[c]; }
            }
            h = new double[9];
            // Gauss-Jordan elimination with partial pivoting.
            for (int c = 0; c < 8; c++)
            {
                int best = c;
                for (int r = c + 1; r < 8; r++) if (Math.Abs(a[r, c]) > Math.Abs(a[best, c])) best = r;
                if (Math.Abs(a[best, c]) < 1e-12) return false;
                for (int k = 0; k < 9; k++) (a[c, k], a[best, k]) = (a[best, k], a[c, k]);
                for (int r = 0; r < 8; r++)
                {
                    if (r == c) continue;
                    double f = a[r, c] / a[c, c];
                    for (int k = c; k < 9; k++) a[r, k] -= f * a[c, k];
                }
            }
            for (int i = 0; i < 8; i++) h[i] = a[i, 8] / a[i, i];
            h[8] = 1;
            return true;
        }

        public static (double x, double y) Map(double[] h, double x, double y)
        {
            double w = h[6] * x + h[7] * y + h[8];
            return ((h[0] * x + h[1] * y + h[2]) / w, (h[3] * x + h[4] * y + h[5]) / w);
        }

        public static Matrix4x4 ToMatrix(double[] h)
        {
            var m = Matrix4x4.identity;
            for (int i = 0; i < 9; i++) m[i / 3, i % 3] = (float)h[i];
            return m;
        }
    }
}
