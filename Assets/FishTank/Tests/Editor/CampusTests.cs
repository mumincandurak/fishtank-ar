using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FishTank.Tests
{
    public class CampusTests
    {
        static CampusData Load() => JsonUtility.FromJson<CampusData>(
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FishTank/Data/campus.json").text);

        static float Area(IList<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++) { Vector2 q = p[(i + 1) % p.Count]; a += p[i].x * q.y - q.x * p[i].y; }
            return a / 2f;
        }

        [Test]
        public void EveryPolygonIsFullyTriangulated()
        {
            CampusData data = Load();
            Assert.Greater(data.buildings.Length, 10);
            foreach (CampusData.Building b in data.buildings) Check(b, b.holes, b.name);
            foreach (CampusData.Green g in data.green) Check(g, new CampusData.Shape[0], g.kind);
        }

        static void Check(CampusData.Shape shape, CampusData.Shape[] holes, string name)
        {
            List<List<Vector2>> rings = holes.Select(h => h.ToList()).ToList();
            float expected = Area(shape.ToList()) + rings.Sum(Area); // holes are clockwise: negative area
            List<Vector2> t = Triangulator.Triangulate(shape.ToList(), rings);
            float sum = 0f;
            for (int i = 0; i < t.Count; i += 3)
            {
                float a = Area(new[] { t[i], t[i + 1], t[i + 2] });
                Assert.GreaterOrEqual(a, -0.01f, name);
                sum += a;
            }
            Assert.AreEqual(expected, sum, expected * 0.002f + 0.05f, $"{name} at {shape.ToList()[0]}");
        }

        [Test]
        public void SolidsFaceOutwards()
        {
            var b = new ColorMeshBuilder();
            b.AddBox(-Vector3.one, Vector3.one, Color.white);
            b.AddEllipsoid(Vector3.zero, Vector3.one * 2f, 8, 6, Color.white);
            b.AddCone(Vector2.zero, 1f, -1f, 1f, 6, Color.white);
            Mesh m = b.ToMesh("test");
            Vector3[] v = m.vertices, n = m.normals;
            for (int i = 0; i < v.Length; i += 3) Assert.Greater(Vector3.Dot(n[i], v[i] + v[i + 1] + v[i + 2]), 0f, $"triangle {i / 3}");
        }
    }
}
