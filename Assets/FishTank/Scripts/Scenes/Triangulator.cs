using System.Collections.Generic;
using UnityEngine;

namespace FishTank
{
    /// <summary>Ear clipping for simple polygons (outer ring counter-clockwise, holes clockwise).</summary>
    public static class Triangulator
    {
        /// <summary>Returns counter-clockwise triangles as consecutive point triples.</summary>
        public static List<Vector2> Triangulate(List<Vector2> outer, List<List<Vector2>> holes = null)
        {
            var poly = new List<Vector2>(outer);
            if (holes != null)
            {
                foreach (List<Vector2> hole in holes) poly = Bridge(poly, hole);
            }

            var result = new List<Vector2>();
            while (poly.Count > 3)
            {
                int ear = FindEar(poly);
                if (ear < 0) break; // degenerate input
                AddTriangle(result, poly, ear);
                poly.RemoveAt(ear);
            }
            if (poly.Count == 3) AddTriangle(result, poly, 1);
            return result;
        }

        static void AddTriangle(List<Vector2> result, List<Vector2> p, int i)
        {
            result.Add(p[(i + p.Count - 1) % p.Count]);
            result.Add(p[i]);
            result.Add(p[(i + 1) % p.Count]);
        }

        static int FindEar(List<Vector2> p)
        {
            int flat = -1;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[i], c = p[(i + 1) % p.Count];
                float turn = Cross(b - a, c - b);
                if (turn <= 1e-6f)
                {
                    if (turn > -1e-6f) flat = i; // collinear corner: safe to drop when no real ear is left
                    continue;
                }
                bool empty = true;
                foreach (Vector2 q in p)
                {
                    if (q == a || q == b || q == c) continue;
                    if (Cross(b - a, q - a) >= 0 && Cross(c - b, q - b) >= 0 && Cross(a - c, q - c) >= 0) { empty = false; break; }
                }
                if (empty) return i;
            }
            return flat;
        }

        /// <summary>Joins a hole to the outer ring with the shortest edge that crosses nothing.</summary>
        static List<Vector2> Bridge(List<Vector2> outer, List<Vector2> hole)
        {
            int bestO = 0, bestH = 0;
            float best = float.MaxValue;
            for (int o = 0; o < outer.Count; o++)
                for (int h = 0; h < hole.Count; h++)
                {
                    float d = (outer[o] - hole[h]).sqrMagnitude;
                    if (d < best && !Crosses(outer, outer[o], hole[h]) && !Crosses(hole, outer[o], hole[h]))
                    {
                        best = d; bestO = o; bestH = h;
                    }
                }
            var merged = new List<Vector2>(outer.GetRange(0, bestO + 1));
            for (int i = 0; i <= hole.Count; i++) merged.Add(hole[(bestH + i) % hole.Count]);
            merged.AddRange(outer.GetRange(bestO, outer.Count - bestO));
            return merged;
        }

        static bool Crosses(List<Vector2> ring, Vector2 a, Vector2 b)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 c = ring[i], d = ring[(i + 1) % ring.Count];
                if (c == a || c == b || d == a || d == b) continue;
                if (Cross(b - a, c - a) * Cross(b - a, d - a) < 0 && Cross(d - c, a - c) * Cross(d - c, b - c) < 0) return true;
            }
            return false;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
