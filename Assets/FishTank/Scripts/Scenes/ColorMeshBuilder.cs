using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>
    /// Low-poly mesh with one colour per face. "Up" is Unity -z (towards the viewer), so the top of a
    /// solid has the smaller z. Points are seen by the viewer with x right and y up.
    /// </summary>
    public class ColorMeshBuilder
    {
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _triangles = new List<int>();

        /// <summary>Applied to every point that is added (rotation, uniform scale, translation).</summary>
        public Matrix4x4 Transform = Matrix4x4.identity;

        /// <summary>Clockwise as seen from the visible side (Unity front face).</summary>
        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            a = Transform.MultiplyPoint3x4(a); b = Transform.MultiplyPoint3x4(b); c = Transform.MultiplyPoint3x4(c);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Color linear = color.linear;
            foreach (Vector3 v in new[] { a, b, c })
            {
                _triangles.Add(_vertices.Count);
                _vertices.Add(v); _normals.Add(n); _colors.Add(linear);
            }
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            AddTriangle(a, b, c, color);
            AddTriangle(a, c, d, color);
        }

        public void AddFlat(List<Vector2> polygon, List<List<Vector2>> holes, float z, Color color)
        {
            List<Vector2> t = Triangulator.Triangulate(polygon, holes);
            for (int i = 0; i < t.Count; i += 3) AddTriangle(At(t[i], z), At(t[i + 2], z), At(t[i + 1], z), color);
        }

        /// <summary>Extruded polygon: roof at zTop, walls down to zBottom.</summary>
        public void AddPrism(List<Vector2> polygon, List<List<Vector2>> holes, float zTop, float zBottom, Color roof, Color wall)
        {
            AddFlat(polygon, holes, zTop, roof);
            AddWalls(polygon, zTop, zBottom, wall);
            if (holes != null) foreach (List<Vector2> hole in holes) AddWalls(hole, zTop, zBottom, wall);
        }

        public void AddWalls(List<Vector2> ring, float zTop, float zBottom, Color color)
        {
            for (int i = 0; i < ring.Count; i++) AddWall(ring[i], ring[(i + 1) % ring.Count], zTop, zBottom, color);
        }

        /// <summary>Prism whose roof height depends on the position (planar slopes only).</summary>
        public void AddSloped(List<Vector2> polygon, System.Func<Vector2, float> zTop, float zBottom, Color roof, Color wall)
        {
            List<Vector2> t = Triangulator.Triangulate(polygon, null);
            for (int i = 0; i < t.Count; i += 3) AddTriangle(At(t[i], zTop(t[i])), At(t[i + 2], zTop(t[i + 2])), At(t[i + 1], zTop(t[i + 1])), roof);
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                AddQuad(At(a, zTop(a)), At(b, zTop(b)), At(b, zBottom), At(a, zBottom), wall);
            }
        }

        /// <summary>Separate framed windows on every floor, slightly in front of the wall.</summary>
        public void AddWindows(List<Vector2> ring, float zTop, float zBottom, float floorHeight, float spacing, float width, float proud, Color frame, Color glass)
        {
            int floors = Mathf.Max(1, Mathf.RoundToInt((zBottom - zTop) / floorHeight));
            float h = (zBottom - zTop) / floors;
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 a = ring[i], edge = ring[(i + 1) % ring.Count] - a;
                float length = edge.magnitude;
                int count = Mathf.FloorToInt(length / spacing);
                if (count == 0) continue;
                Vector2 dir = edge / length, normal = new Vector2(dir.y, -dir.x) * proud;
                for (int k = 0; k < count; k++)
                {
                    Vector2 c = a + dir * (length * (k + 0.5f) / count);
                    for (int f = 0; f < floors; f++)
                    {
                        float z = zTop + f * h;
                        AddWall(c - dir * width * 0.58f + normal, c + dir * width * 0.58f + normal, z + 0.27f * h, z + 0.77f * h, frame);
                        AddWall(c - dir * width * 0.5f + normal * 2f, c + dir * width * 0.5f + normal * 2f, z + 0.31f * h, z + 0.73f * h, glass);
                    }
                }
            }
        }

        /// <summary>Walls with a dark window strip on every floor.</summary>
        public void AddWindowWalls(List<Vector2> ring, float zTop, float zBottom, float floorHeight, Color wall, Color glass)
        {
            int floors = Mathf.Max(1, Mathf.RoundToInt((zBottom - zTop) / floorHeight));
            float h = (zBottom - zTop) / floors;
            for (int f = 0; f < floors; f++)
            {
                float z = zTop + f * h;
                AddWalls(ring, z, z + 0.3f * h, wall);
                AddWalls(ring, z + 0.3f * h, z + 0.62f * h, glass);
                AddWalls(ring, z + 0.62f * h, z + h, wall);
            }
        }

        /// <summary>Hip roof over a four-sided outline; the ridge follows the longer direction.</summary>
        public void AddHipRoof(List<Vector2> p, float zEave, float zRidge, Color color)
        {
            if ((p[1] - p[0]).sqrMagnitude < (p[2] - p[1]).sqrMagnitude) p = new List<Vector2> { p[1], p[2], p[3], p[0] };
            Vector2 a = (p[3] + p[0]) / 2f, b = (p[1] + p[2]) / 2f, axis = b - a;
            float inset = Mathf.Min(0.4f, 0.35f * (p[2] - p[1]).magnitude / axis.magnitude);
            Vector3 r0 = At(a + axis * inset, zRidge), r1 = At(b - axis * inset, zRidge);
            AddQuad(r0, r1, At(p[1], zEave), At(p[0], zEave), color);
            AddTriangle(r1, At(p[2], zEave), At(p[1], zEave), color);
            AddQuad(r1, r0, At(p[3], zEave), At(p[2], zEave), color);
            AddTriangle(r0, At(p[0], zEave), At(p[3], zEave), color);
        }

        void AddWall(Vector2 a, Vector2 b, float zTop, float zBottom, Color color) =>
            AddQuad(At(a, zTop), At(b, zTop), At(b, zBottom), At(a, zBottom), color);

        public void AddBox(Vector3 min, Vector3 max, Color color)
        {
            var p = new List<Vector2> { new Vector2(min.x, min.y), new Vector2(max.x, min.y), new Vector2(max.x, max.y), new Vector2(min.x, max.y) };
            AddPrism(p, null, min.z, max.z, color, color);
            AddQuad(At(p[0], max.z), At(p[1], max.z), At(p[2], max.z), At(p[3], max.z), color); // underside
        }

        public void AddCone(Vector2 center, float radius, float zTop, float zBottom, int sides, Color color)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector2 a = center + Circle(i, sides) * radius, b = center + Circle(i + 1, sides) * radius;
                AddTriangle(At(center, zTop), At(b, zBottom), At(a, zBottom), color);
            }
        }

        /// <summary>Strip of constant width along a line; gets side walls when zBottom is below z.</summary>
        public void AddRibbon(List<Vector2> line, float width, float z, float zBottom, Color color)
        {
            Vector2 prevL = default, prevR = default;
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 d0 = i > 0 ? (line[i] - line[i - 1]).normalized : (line[1] - line[0]).normalized;
                Vector2 d1 = i < line.Count - 1 ? (line[i + 1] - line[i]).normalized : d0;
                Vector2 dir = (d0 + d1).sqrMagnitude < 0.01f ? d1 : (d0 + d1).normalized;
                var left = new Vector2(-dir.y, dir.x);
                float miter = Mathf.Min(1f / Mathf.Max(Vector2.Dot(dir, d1), 0.01f), 2f);
                Vector2 l = line[i] + left * (width / 2f * miter), r = line[i] - left * (width / 2f * miter);
                if (i > 0)
                {
                    AddQuad(At(prevL, z), At(l, z), At(r, z), At(prevR, z), color);
                    if (zBottom > z)
                    {
                        AddWall(prevR, r, z, zBottom, color);
                        AddWall(l, prevL, z, zBottom, color);
                    }
                }
                prevL = l; prevR = r;
            }
        }

        /// <summary>Faceted ellipsoid; the colour is picked per vertical slice (balloon stripes).</summary>
        public void AddEllipsoid(Vector3 center, Vector3 radii, int slices, int stacks, params Color[] colors)
        {
            Vector3 P(int s, int k)
            {
                float a = Mathf.PI * k / stacks;
                Vector2 c = Circle(s, slices) * Mathf.Sin(a);
                return center + Vector3.Scale(new Vector3(c.x, c.y, -Mathf.Cos(a)), radii);
            }
            for (int s = 0; s < slices; s++)
                for (int k = 0; k < stacks; k++)
                {
                    Color color = colors[s % colors.Length];
                    if (k > 0) AddTriangle(P(s, k), P(s + 1, k), P(s + 1, k + 1), color);
                    if (k < stacks - 1) AddTriangle(P(s, k), P(s + 1, k + 1), P(s, k + 1), color);
                }
        }

        /// <summary>Bumpy, smoothly shaded blob with a colour per vertex; shared vertices keep woods cheap.</summary>
        public void AddFoliage(Vector3 center, Vector3 radii, int slices, int stacks, Color color, System.Random rng)
        {
            int first = _vertices.Count;
            for (int k = 0; k <= stacks; k++)
                for (int s = 0; s < slices; s++)
                {
                    float a = Mathf.PI * k / stacks;
                    Vector2 c = Circle(s, slices) * Mathf.Sin(a);
                    var unit = new Vector3(c.x, c.y, -Mathf.Cos(a));
                    float bump = k == 0 || k == stacks ? 1f : 0.8f + 0.4f * (float)rng.NextDouble();
                    _vertices.Add(center + Vector3.Scale(unit, radii) * bump);
                    _normals.Add(unit);
                    // Outer bumps catch light, dents and the lower side are dark.
                    float light = (0.35f + 0.65f * bump) * (0.78f - 0.27f * unit.z) * (0.85f + 0.3f * (float)rng.NextDouble());
                    Color shaded = color.linear * light;
                    shaded.a = 1f;
                    _colors.Add(shaded);
                }
            for (int k = 0; k < stacks; k++)
                for (int s = 0; s < slices; s++)
                {
                    int a = first + k * slices + s, b = first + k * slices + (s + 1) % slices, c = b + slices, d = a + slices;
                    if (k > 0) _triangles.AddRange(new[] { a, b, c });
                    if (k < stacks - 1) _triangles.AddRange(new[] { a, c, d });
                }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject ToObject(string name, Transform parent, Material material, ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows;
            return go;
        }

        static Vector3 At(Vector2 p, float z) => new Vector3(p.x, p.y, z);

        static Vector2 Circle(int i, int n)
        {
            float a = 2f * Mathf.PI * i / n;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
    }
}
