using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>Collects axis-aligned boxes into one mesh (one draw call for a whole grid).</summary>
    public class BoxMeshBuilder
    {
        static readonly Vector3[] Normals =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<int> _triangles = new List<int>();

        public void AddBox(Vector3 min, Vector3 max)
        {
            Vector3 c = (min + max) / 2f, half = (max - min) / 2f;
            foreach (Vector3 n in Normals)
            {
                var u = new Vector3(n.y, n.z, n.x);
                Vector3 v = Vector3.Cross(n, u);
                int i = _vertices.Count;
                foreach (Vector3 corner in new[] { n - u - v, n - u + v, n + u + v, n + u - v })
                {
                    _vertices.Add(c + Vector3.Scale(corner, half));
                    _normals.Add(n);
                }
                _triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
