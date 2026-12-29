using System;
using System.Collections.Generic;
using UnityEngine;

namespace FishTank
{
    /// <summary>campus.json written by tools/osm_to_unity.py. Metres; x along the railway, y away from the campus.</summary>
    [Serializable]
    public class CampusData
    {
        [Serializable] public class Shape
        {
            public float[] points;
            public List<Vector2> ToList()
            {
                var list = new List<Vector2>(points.Length / 2);
                for (int i = 0; i + 1 < points.Length; i += 2) list.Add(new Vector2(points[i], points[i + 1]));
                return list;
            }
        }
        [Serializable] public class Building : Shape { public string name, roof, style; public float height; public bool station; public Shape[] holes; }
        [Serializable] public class Road : Shape { public string kind; public float width; public bool cars, oneway; }
        [Serializable] public class Green : Shape { public string kind; }
        /// <summary>Extra feature: car park, stream, crossing, plaza, skylight... Boxes are two opposite corners.</summary>
        [Serializable] public class Detail : Shape { public string kind; }
        [Serializable] public class Rail : Shape { public bool bridge; }

        public string attribution;
        public float railY;
        public Building[] buildings;
        public Road[] roads;
        public Green[] green;
        public Rail[] rails;
        public Shape[] platforms;
        public Shape[] trainTracks;
        public Detail[] details;

        public static bool Contains(List<Vector2> polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-9f));
            return (p - a - t * ab).magnitude;
        }
    }
}
