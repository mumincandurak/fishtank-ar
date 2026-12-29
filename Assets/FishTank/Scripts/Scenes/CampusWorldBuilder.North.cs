using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>Northern campus landmarks, and the two brick buildings with perforated sun screens beside the railway.</summary>
    public partial class CampusWorldBuilder
    {
        [Tooltip("Perforated metal sun screens (cutout texture).")]
        public Material screenMaterial;
        [Tooltip("Translucent membrane of the sports tents.")]
        public Material membraneMaterial;

        enum Sign { Cafe, Market, Technopark, Kelebek, Gate, Languages, Surveying, Bioengineering, Rectorate, Congress, Education, StaffCanteen, Business, Architecture, StudentAffairs, NorthGate }

        static readonly Color TileRed = Hex(0xB0523B), FacadeBrick = Hex(0x96604A), Bronze = Hex(0x9A8066), WindowYellow = Hex(0xE2B53A), PaleCream = Hex(0xEAE0CB);

        // ---------------------------------------------------------------- Helpers

        /// <summary>Textured quads, visible from both sides.</summary>
        class TexturedMesh
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            public void Quad(Vector3 topLeft, Vector3 topRight, Vector3 lowRight, Vector3 lowLeft, Rect uv)
            {
                for (int side = 0; side < 2; side++)
                {
                    int i = _v.Count;
                    _v.AddRange(new[] { topLeft, topRight, lowRight, lowLeft });
                    _uv.AddRange(new[] { new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMin, uv.yMin) });
                    _t.AddRange(side == 0 ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(_v); mesh.SetUVs(0, _uv); mesh.SetTriangles(_t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                return mesh;
            }
        }

        Vector3 P3(Vector2 p, float h) => new Vector3(p.x * metersToMm, p.y * metersToMm, ZAt(h));

        /// <summary>Thin bar between two points in space, visible from all sides.</summary>
        static void Rod(ColorMeshBuilder b, Vector3 p, Vector3 q, float width, Color color)
        {
            Vector3 d = (q - p).normalized, u = Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward).normalized * (width / 2f), v = Vector3.Cross(d, u);
            foreach (Vector3 w in new[] { u, v })
            {
                b.AddQuad(p - w, q - w, q + w, p + w, color);
                b.AddQuad(p + w, q + w, q - w, p - w, color);
            }
        }

        /// <summary>Longest outline edge whose outward normal looks towards the given direction.</summary>
        static void EdgeFacing(List<Vector2> ring, Vector2 towards, out Vector2 p, out Vector2 q)
        {
            int best = Enumerable.Range(0, ring.Count).OrderByDescending(i =>
            {
                Vector2 e = ring[(i + 1) % ring.Count] - ring[i];
                return Vector2.Dot(new Vector2(e.y, -e.x).normalized, towards) > 0.7f ? e.magnitude : 0f;
            }).First();
            p = ring[best]; q = ring[(best + 1) % ring.Count];
        }

        /// <summary>Name board above an outer wall edge, leaning back a little. t is the position along the edge.</summary>
        void EdgeSign(Sign sign, Vector2 p, Vector2 q, float t, float width, float low)
        {
            Vector2 dir = (q - p).normalized, n = new Vector2(dir.y, -dir.x), c = Vector2.Lerp(p, q, t);
            float height = width / 4f / heightExaggeration;
            Vector2 l = c - dir * width / 2f, r = c + dir * width / 2f;
            AddSign(sign, P3(l + n * 0.2f, low + height), P3(r + n * 0.2f, low + height), P3(r + n * 1f, low), P3(l + n * 1f, low));
        }

        void AddSign(Sign sign, Vector3 topLeft, Vector3 topRight, Vector3 lowRight, Vector3 lowLeft)
        {
            // The atlas has two columns of eight strips, counted from the top.
            int i = (int)sign;
            var mesh = new TexturedMesh();
            mesh.Quad(topLeft, topRight, lowRight, lowLeft, new Rect(i / 8 * 0.5f, 1f - (i % 8 + 1) / 8f, 0.5f, 1f / 8f));
            var renderer = MeshObject("Sign " + sign, mesh.Build("Sign"), transform).GetComponent<MeshRenderer>();
            renderer.sharedMaterial = signMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Glass curtain wall with a light grid on part of an outline edge.</summary>
        void CurtainWall(ColorMeshBuilder b, Vector2 p, Vector2 q, float t0, float t1, float low, float high, Color glass, Color grid)
        {
            float length = Vector2.Distance(p, q) * (t1 - t0);
            WallPatch(b, p, q, t0, t1, low, high, 0.1f, grid);
            WallPatch(b, p, q, t0 + 0.2f / length, t1 - 0.2f / length, low + 0.15f, high - 0.15f, 0.16f, glass);
            int n = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f)), rows = Mathf.Max(2, Mathf.RoundToInt((high - low) / 1.3f));
            float bar = 0.09f / Vector2.Distance(p, q);
            for (int i = 1; i < n; i++) { float t = Mathf.Lerp(t0, t1, i / (float)n); WallPatch(b, p, q, t - bar, t + bar, low, high, 0.22f, grid); }
            for (int i = 1; i < rows; i++) { float h = Mathf.Lerp(low, high, i / (float)rows); WallPatch(b, p, q, t0, t1, h - 0.05f, h + 0.05f, 0.22f, grid); }
        }

        bool AddNorthBuilding(ColorMeshBuilder b, CampusData.Building building)
        {
            List<Vector2> plan = building.ToList();
            Vector2 p, q;
            switch (building.style)
            {
                case "rectorate":
                    TileHouse(b, building, FacadeBrick, CleanWhite, 2);
                    EdgeFacing(plan, new Vector2(0.6f, -0.8f), out p, out q);
                    Porch(b, p, q, 0.5f, 9f, White);
                    EdgeSign(Sign.Rectorate, p, q, 0.5f, 13f, 3.9f);
                    return true;
                case "studentaffairs":
                    TileHouse(b, building, Hex(0xE8D9A8), Hex(0xE8D9A8), 1);
                    EdgeFacing(plan, Vector2.right, out p, out q);
                    Porch(b, p, q, 0.5f, 5f, White);
                    EdgeSign(Sign.StudentAffairs, p, q, 0.5f, 12f, 3.9f);
                    return true;
                case "education":
                    TileHouse(b, building, FacadeBrick, PaleCream, 2);
                    EdgeFacing(plan, Vector2.down, out p, out q);
                    EdgeSign(Sign.Education, p, q, 0.5f, 18f, building.height - 0.4f);
                    return true;
                case "tilehouse": TileHouse(b, building, PaleCream, PaleCream, 1); return true;
                case "canteen": AddStaffCanteen(b, building); return true;
                case "languages": AddLanguageSchool(b, building); return true;
                case "kelebek": AddKelebek(b, building); return true;
                case "brickgate": AddNorthGate(b); return true;
                default: return false;
            }
        }

        /// <summary>Facades of northern buildings whose flat roof is added by the caller.</summary>
        bool AddNorthWalls(ColorMeshBuilder b, CampusData.Building building)
        {
            List<Vector2> plan = building.ToList();
            Vector2 p, q;
            float h = building.height;
            switch (building.style)
            {
                case "eighties": BrickBandWalls(b, building, Mathf.Max(1, Mathf.RoundToInt(h / 3.4f))); return true;
                case "architecture":
                    BrickBandWalls(b, building, 3);
                    EdgeFacing(plan, Vector2.down, out p, out q);
                    YellowCanopy(b, p, q, 0.5f);
                    EdgeSign(Sign.Architecture, p, q, 0.5f, 19f, h - 0.3f);
                    return true;
                case "business":
                    BrickBandWalls(b, building, 4);
                    EdgeFacing(plan, Vector2.down, out p, out q);
                    CurtainWall(b, p, q, 0.38f, 0.62f, 0.3f, h - 0.6f, DarkGlass, White);
                    YellowCanopy(b, p, q, 0.5f);
                    EdgeSign(Sign.Business, p, q, 0.5f, 22f, h - 0.2f);
                    // Pergola of concrete fins along the northern side.
                    EdgeFacing(plan, Vector2.up, out p, out q);
                    for (int i = 0; i <= 14; i++)
                    {
                        Vector2 c = Vector2.Lerp(p, q, i / 14f);
                        Box(b, c.x - 0.3f, c.y, c.x + 0.3f, c.y + 3.2f, h - 1f, h, White);
                        Box(b, c.x - 0.3f, c.y + 2.6f, c.x + 0.3f, c.y + 3.2f, 0f, h, White);
                    }
                    return true;
                case "congress": AddCongressCentre(b, building); return true;
                case "gate": AddMainGate(b, building); return true;
                case "mosque": AddCampusMosque(b, building); return true;
                default: return false;
            }
        }

        // ---------------------------------------------------------------- Surveying and bioengineering

        /// <summary>Brick block: glass end wall with a rod-hung canopy, long sides behind perforated bronze screens.</summary>
        void AddScreenBuilding(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height;
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            bool surveying = max.y - min.y > max.x - min.x;
            var plan = new List<Vector2> { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
            b.AddWalls(plan.Select(v => v * metersToMm).ToList(), ZAt(h), groundZMm, FacadeBrick);
            for (float z = 0.7f; z < h; z += 0.7f) b.AddWalls(Grow(plan.Select(v => v * metersToMm).ToList(), 0.03f * metersToMm), ZAt(z + 0.05f), ZAt(z), Shade(FacadeBrick, 0.86f));

            var screens = new TexturedMesh();
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = plan[i], q = plan[(i + 1) % 4], dir = (q - p).normalized, n = new Vector2(dir.y, -dir.x);
                float length = Vector2.Distance(p, q);
                bool entrance = surveying ? n.y > 0.5f : n.x < -0.5f;
                if (length < 40f)
                {
                    CurtainWall(b, p, q, 0.12f, 0.92f, entrance ? 0.9f : 3.2f, h - 1.7f, Hex(0x24313B), Hex(0xAEB4B6));
                    if (entrance) ScreenBuildingEntrance(b, p, q, h, surveying ? Sign.Surveying : Sign.Bioengineering);
                    continue;
                }
                CurtainWall(b, p, q, 0.03f, 0.97f, 0.9f, h - 0.8f, Hex(0x24313B), Hex(0x4B5357));
                foreach (float z in new[] { 1f, h * 0.36f, h * 0.68f, h - 0.6f })
                {
                    Vector2 u = p + dir * 0.5f + n * 0.2f, v = q - dir * 0.5f + n * 1.3f;
                    Vector2 lo = Vector2.Min(u, v), hi = Vector2.Max(u, v);
                    Box(b, lo.x, lo.y, hi.x, hi.y, z, z + 0.12f, Bronze);
                }
                // Neighbouring screens lean in opposite directions.
                int count = Mathf.RoundToInt(length / 5.4f);
                float w = length / count;
                for (int k = 0; k < count; k++)
                {
                    float lean = (k % 2 == 0 ? 1f : -1f) * 0.75f, d = (k + 0.5f) * w, top = h + (k % 3 == 0 ? 0.7f : 0.35f);
                    Vector2 At(float along) => p + dir * along + n * 1.4f;
                    screens.Quad(P3(At(d - w * 0.44f + lean), top), P3(At(d + w * 0.44f - lean * 0.2f), top), P3(At(d + w * 0.44f + lean * 0.2f), 0.3f), P3(At(d - w * 0.44f - lean), 0.3f), new Rect(k * 0.37f, 0f, 1f, 1f));
                }
            }
            GameObject mesh = MeshObject("Sun screens", screens.Build("Screens"), transform);
            mesh.GetComponent<MeshRenderer>().sharedMaterial = screenMaterial;
        }

        void ScreenBuildingEntrance(ColorMeshBuilder b, Vector2 p, Vector2 q, float h, Sign sign)
        {
            Vector2 dir = (q - p).normalized, n = new Vector2(dir.y, -dir.x);
            const float t = 0.42f, half = 7f, depth = 5f, level = 4.1f;
            Vector2 c = Vector2.Lerp(p, q, t), u = c - dir * half, v = c + dir * half;
            Vector2 lo = Vector2.Min(Vector2.Min(u, v), Vector2.Min(u, v) + n * depth), hi = Vector2.Max(Vector2.Max(u, v), Vector2.Max(u, v) + n * depth);
            Box(b, lo.x, lo.y, hi.x, hi.y, level, level + 0.3f, Bronze);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 s = c + dir * (i * 4.6f);
                Rod(b, P3(s + n * (depth - 0.4f), level + 0.3f), P3(s + dir * 1.6f + n * 0.3f, h * 0.8f), 0.3f * metersToMm, Hex(0xD9A441));
                Rod(b, P3(s + n * 1f, level + 0.3f), P3(s + dir * 1.6f + n * 0.3f, h * 0.8f), 0.3f * metersToMm, Anthracite);
            }
            // Broad steps up to the paved platform in front of the doors.
            if (sign == Sign.Surveying)
                for (int i = 0; i < 4; i++) Box(b, q.x + 0.3f, p.y + 0.1f, 246.5f, p.y + 11f - i * 0.9f, i * 0.13f, (i + 1) * 0.13f, i % 2 == 0 ? Hex(0xC9BFAE) : Hex(0xD8D0C1));
            // White doors below, name board on the edge of the canopy.
            for (int i = -1; i <= 1; i++) WallPatch(b, p, q, t + (i * 2.6f - 1f) / Vector2.Distance(p, q), t + (i * 2.6f + 1f) / Vector2.Distance(p, q), 0.9f, 3.1f, 0.3f, i == 0 ? Hex(0xE8E9E6) : Hex(0xCFD4D3));
            Vector2 e = n * (depth + 0.15f);
            AddSign(sign, P3(c - dir * 5.5f + e - n * 0.6f, level + 1.75f), P3(c + dir * 5.5f + e - n * 0.6f, level + 1.75f), P3(c + dir * 5.5f + e, level + 0.35f), P3(c - dir * 5.5f + e, level + 0.35f));
        }

        // ---------------------------------------------------------------- Tiled houses and the older blocks

        /// <summary>House with a red tiled hipped roof; the ground floor may have another colour.</summary>
        void TileHouse(ColorMeshBuilder b, CampusData.Building building, Color lower, Color upper, int floors)
        {
            float h = building.height, m = metersToMm;
            List<Vector2> ring = Scaled(building);
            b.AddWalls(ring, ZAt(h), groundZMm, upper);
            if (floors > 1)
            {
                b.AddWalls(Grow(ring, 0.05f * m), ZAt(h / 2f), groundZMm, lower);
                b.AddWalls(Grow(ring, 0.12f * m), ZAt(h / 2f + 0.2f), ZAt(h / 2f - 0.1f), White);
            }
            b.AddWindows(ring, ZAt(h), groundZMm, h / floors * m * heightExaggeration, 3.6f * m, 1.7f * m, 0.13f * m, White, DarkGlass);
            List<Vector2> eaves = Grow(ring, 1f * m);
            AddInsetRoof(b, eaves, h, 5f, 2.3f, TileRed);
            b.AddWalls(eaves, ZAt(h + 0.05f), ZAt(h - 0.3f), White);
        }

        void Porch(ColorMeshBuilder b, Vector2 p, Vector2 q, float t, float width, Color color)
        {
            Vector2 dir = (q - p).normalized, n = new Vector2(dir.y, -dir.x), c = Vector2.Lerp(p, q, t);
            b.Transform = BuildingFrame(c, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f);
            Block(b, -width / 2f, width / 2f, 0f, 3.4f, 3.3f, 3.9f, color);
            foreach (float x in new[] { -width / 2f + 0.5f, width / 2f - 0.5f }) Block(b, x - 0.3f, x + 0.3f, 2.6f, 3.2f, 0f, 3.3f, color);
            Block(b, -1.6f, 1.6f, 0f, 0.25f, 0f, 2.7f, DarkGlass);
            Block(b, -width / 2f, width / 2f, 0f, 4.2f, 0f, 0.25f, Slab);
            b.Transform = Matrix4x4.identity;
        }

        /// <summary>Older campus blocks: cream pilasters, brick spandrels and yellow window frames.</summary>
        void BrickBandWalls(ColorMeshBuilder b, CampusData.Building building, int floors)
        {
            float h = building.height, m = metersToMm, floor = h / floors;
            foreach (List<Vector2> ring in Rings(building))
            {
                b.AddWalls(ring, ZAt(h), groundZMm, PaleCream);
                for (int f = 0; f < floors; f++) b.AddWalls(Grow(ring, 0.06f * m), ZAt((f + 1) * floor - 0.15f), ZAt((f + 1) * floor - 0.75f), Hex(0x9A4636));
                b.AddWindows(ring, ZAt(h), groundZMm, floor * m * heightExaggeration, 3f * m, 2.3f * m, 0.09f * m, WindowYellow, DarkGlass);
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector2 p = ring[i] / m, q = ring[(i + 1) % ring.Count] / m;
                    float length = Vector2.Distance(p, q);
                    for (float d = 0f; d < length - 1f; d += 6f) WallPatch(b, p, q, d / length, (d + 0.7f) / length, 0f, h, 0.32f, CleanWhite);
                }
            }
        }

        /// <summary>Arched entrance roof on a yellow space frame, with a glazed walkway to both sides.</summary>
        void YellowCanopy(ColorMeshBuilder b, Vector2 p, Vector2 q, float t)
        {
            Vector2 dir = (q - p).normalized, n = new Vector2(dir.y, -dir.x), c = Vector2.Lerp(p, q, t);
            b.Transform = BuildingFrame(c, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f);
            Block(b, -10f, 10f, 0.3f, 2.6f, 3f, 3.2f, Hex(0xA9C0C6));
            Block(b, -3.4f, 3.4f, 0f, 5.5f, 4.3f, 4.6f, Hex(0x8E9CA3));
            foreach (float y in new[] { 0.6f, 5.2f })
                for (int i = 0; i < 6; i++)
                {
                    float x0 = -3.2f + i * 1.07f;
                    Rod(b, V(x0, y, i % 2 == 0 ? 4.3f : 3.2f), V(x0 + 1.07f, y, i % 2 == 0 ? 3.2f : 4.3f), 0.22f, WindowYellow);
                }
            foreach (float x in new[] { -3f, 3f }) Block(b, x - 0.18f, x + 0.18f, 5f, 5.4f, 0f, 4.3f, WindowYellow);
            Block(b, -1.8f, 1.8f, 0f, 0.4f, 0f, 2.8f, DarkGlass);
            b.Transform = Matrix4x4.identity;
        }

        // ---------------------------------------------------------------- Single landmarks

        void AddStaffCanteen(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height;
            List<Vector2> plan = building.ToList(), ring = Scaled(building);
            Walls(b, building, CleanWhite, h, 5f, 4f, DarkGlass);
            AddInsetRoof(b, Grow(ring, 0.8f * metersToMm), h, 5.5f, 1.1f, Hex(0xF1EFE8));
            EdgeFacing(plan, Vector2.down, out Vector2 p, out Vector2 q);
            EdgeSign(Sign.StaffCanteen, p, q, 0.45f, 18f, h - 0.4f);
            // Garden tables in front.
            foreach (Vector2 c in new[] { new Vector2(-478f, 296f), new Vector2(-461f, 299f), new Vector2(-470f, 303f), new Vector2(-488f, 301f) })
            {
                Umbrella(b, c, 2.3f, Hex(0xE8DDC0));
                CafeTable(b, c, 3);
            }
        }

        /// <summary>Two long wings with a red glazed link; the western wing ends in a round glass pavilion.</summary>
        void AddLanguageSchool(ColorMeshBuilder b, CampusData.Building building)
        {
            Color cream = Hex(0xF0DDA6), orange = Hex(0xE08A4A), red = Hex(0xB23A32), grey = Hex(0xDAD8D2);
            float h = building.height;
            b.Transform = BuildingFrame(new Vector2(97f, 526f), -4.5f);
            // Western wing with an orange fin, eastern wing with a pale end wall, link between them.
            Block(b, -14f, -4f, -20f, 27f, 0f, h, cream);
            Block(b, -14.4f, -3.6f, -20.4f, 27.4f, h, h + 0.4f, White);
            Block(b, -4.2f, -3.2f, -21f, 27.4f, 0f, h + 1.8f, orange);
            Block(b, 12f, 21f, -21f, 25f, 0f, h + 0.4f, grey);
            Block(b, 11.6f, 21.4f, -21.4f, 25.4f, h + 0.4f, h + 0.8f, White);
            Block(b, 11.2f, 12.2f, -21f, 25.4f, 0f, h + 2f, orange);
            Block(b, -4f, 12f, -3f, 9f, 0f, h - 0.6f, red);
            Block(b, -4f, 12f, -3f, 9f, h - 0.6f, h - 0.3f, Hex(0xC8C5BC));
            foreach (float y in new[] { -3.2f, 9f }) Block(b, -2.6f, 10.6f, y, y + 0.2f, 0.5f, h - 1.4f, Hex(0x5E7E8C));
            for (int i = 0; i <= 6; i++) Block(b, -2.6f + i * 2.2f - 0.12f, -2.6f + i * 2.2f + 0.12f, -3.4f, -3.1f, 0.5f, h - 1.4f, red);
            // Windows on two floors.
            for (float y = -17f; y < 24f; y += 4f)
                foreach (float z in new[] { 1f, 4.4f })
                    foreach (float x in new[] { -14.15f, 21f })
                    {
                        Block(b, x, x + 0.15f, y, y + 2.6f, z, z + 1.9f, White);
                        Block(b, x - 0.05f, x + 0.2f, y + 0.2f, y + 2.4f, z + 0.2f, z + 1.7f, DarkGlass);
                    }
            // Round pavilion: glass wall behind posts and a wide yellow roof edge.
            const int steps = 18;
            var c0 = new Vector2(-11f, -15f);
            Vector2 Ring(int i, float r) => c0 + Polar(i / (float)steps, r);
            for (int i = 0; i < steps; i++)
            {
                Vector2 u = Ring(i, 11f), v = Ring(i + 1, 11f), a = Ring(i, 12.6f), d = Ring(i + 1, 12.6f);
                Vector3 outward = new Vector3(u.x + v.x - 2f * c0.x, u.y + v.y - 2f * c0.y, 0f);
                Face(b, outward, i % 2 == 0 ? Hex(0x7FA6B2) : Hex(0x6E97A5), V(u.x, u.y, 0f), V(v.x, v.y, 0f), V(v.x, v.y, 3.2f), V(u.x, u.y, 3.2f));
                Face(b, outward, cream, V(a.x, a.y, 3.2f), V(d.x, d.y, 3.2f), V(d.x, d.y, 4.4f), V(a.x, a.y, 4.4f));
                Face(b, Vector3.back, Hex(0xE6E3D8), V(c0.x, c0.y, 4.4f), V(a.x, a.y, 4.4f), V(d.x, d.y, 4.4f));
                Block(b, a.x - 0.25f, a.x + 0.25f, a.y - 0.25f, a.y + 0.25f, 0f, 3.2f, cream);
            }
            b.Transform = Matrix4x4.identity;
            Matrix4x4 frame = BuildingFrame(new Vector2(97f, 526f), -4.5f);
            AddSign(Sign.Languages, frame.MultiplyPoint(V(10.8f, -21.4f, h + 0.9f)), frame.MultiplyPoint(V(22f, -21.4f, h + 0.9f)), frame.MultiplyPoint(V(22f, -22.4f, h - 0.6f)), frame.MultiplyPoint(V(10.8f, -22.4f, h - 0.6f)));
        }

        /// <summary>Glass café below a white canopy, brown upper fascia with the butterfly sign, palms and terrace.</summary>
        void AddKelebek(ColorMeshBuilder b, CampusData.Building building)
        {
            Color brown = Hex(0x8C5337);
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            Vector2 c = (min + max) / 2f;
            float x0 = c.x - 6.5f, x1 = c.x + 6.5f, y0 = min.y, y1 = max.y;
            Box(b, x0, y0, x1, y1, 0f, 3.4f, White);
            AddPanels(b, new Vector2(x0, y0), new Vector2(x1, y0), 0.3f, 3f, 4.3f, 3.9f, Anthracite, Hex(0x3F4B50));
            AddPanels(b, new Vector2(x1, y0), new Vector2(x1, y1), 0.3f, 3f, 4.6f, 4.1f, Anthracite, Hex(0x3F4B50));
            AddPanels(b, new Vector2(x0, y1), new Vector2(x0, y0), 0.3f, 3f, 4.6f, 4.1f, Anthracite, Hex(0x3F4B50));
            Box(b, x0 - 3f, y0 - 3f, x1 + 3f, y1 + 1f, 3.4f, 3.9f, White);
            foreach (float x in new[] { x0 - 2.6f, x1 + 2.2f })
                foreach (float y in new[] { y0 - 2.6f, c.y - 2f, y1 - 1f }) Box(b, x, y, x + 0.5f, y + 0.5f, 0f, 3.4f, White);
            Box(b, x0 + 0.6f, y0 + 0.6f, x1 - 0.6f, y1 - 1f, 3.9f, 5f, White);
            Box(b, x0 + 0.5f, y0 + 0.5f, x1 - 0.5f, y1 - 0.9f, 4.2f, 4.7f, Hex(0x3F4B50));
            Box(b, x0 - 0.6f, y0 - 0.6f, x1 + 0.6f, y1 - 0.5f, 5f, 6.4f, brown);
            Box(b, x0, y0 + 0.8f, x1, y1 - 1f, 6.4f, 6.45f, Hex(0xDAD7CE));
            AddSign(Sign.Kelebek, P3(new Vector2(x0 - 0.6f, y0 - 0.65f), 6.7f), P3(new Vector2(x1 + 0.6f, y0 - 0.65f), 6.7f), P3(new Vector2(x1 + 0.6f, y0 - 1.6f), 4.9f), P3(new Vector2(x0 - 0.6f, y0 - 1.6f), 4.9f));

            for (int i = 0; i < 4; i++) CafeTable(b, new Vector2(x0 + 0.5f + i * 4f, y0 - 6.5f), 2 + i % 3);
            for (int i = 0; i < 3; i++) CafeTable(b, new Vector2(x1 + 6f, y0 + 2f + i * 5.5f), 1 + i);
            foreach (Vector2 p in new[] { new Vector2(x0 - 4f, y0 - 9f), new Vector2(c.x + 1f, y0 - 10.5f), new Vector2(x1 + 5f, y0 - 8.5f), new Vector2(x1 + 11f, y0 + 4f) }) AddPalm(b, p, Range(3.4f, 4.4f));
            for (int i = 0; i < 6; i++) Person(b, new Vector2(Range(x0 - 2f, x1 + 9f), y0 - Range(9f, 13f)), Range(0f, 360f), false);
        }

        void AddPalm(ColorMeshBuilder b, Vector2 p, float height)
        {
            Box(b, p.x - 0.3f, p.y - 0.3f, p.x + 0.3f, p.y + 0.3f, 0f, height, Hex(0x7B5B3D));
            for (int i = 0; i < 11; i++)
            {
                Vector2 dir = Polar(i / 11f, 1f), side = new Vector2(-dir.y, dir.x) * 0.38f;
                Vector2 mid = p + dir * 1.7f, tip = p + dir * 3.2f;
                Color leaf = Shade(Hex(0x6F8F35), Range(0.85f, 1.15f));
                Face(b, Vector3.back, leaf, P3(p, height), P3(mid - side, height + 0.5f), P3(tip, height - 0.5f), P3(mid + side, height + 0.5f));
            }
        }

        /// <summary>Main gate: tall white tower with louvres, low guard building and barriers.</summary>
        void AddMainGate(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height, tower = 18f;
            Walls(b, building, CleanWhite, h, 3.6f, 3f, DarkGlass);
            b.AddWalls(Grow(Scaled(building), 0.9f * metersToMm), ZAt(h - 1.1f), ZAt(h - 1.4f), WindowYellow);
            b.Transform = BuildingFrame(new Vector2(391f, 298f), 8f);
            Block(b, -4.2f, 4.2f, -2.4f, 2.4f, 0f, tower, CleanWhite);
            foreach (float y in new[] { -2.55f, 2.4f }) Block(b, -1.9f, 1.9f, y, y + 0.15f, 3f, tower - 1f, Hex(0x565B5E));
            foreach (float x in new[] { -4.35f, 4.2f }) Block(b, x, x + 0.15f, -1.2f, 1.2f, 3f, tower - 1f, Hex(0x565B5E));
            for (float z = 3.4f; z < tower - 1f; z += 0.8f)
            {
                Block(b, -1.9f, 1.9f, -2.75f, 2.75f, z, z + 0.28f, Hex(0xBDBBB4));
                Block(b, -4.55f, 4.55f, -1.2f, 1.2f, z, z + 0.28f, Hex(0xBDBBB4));
            }
            b.Transform = Matrix4x4.identity;
            EdgeFacing(building.ToList(), Vector2.down, out Vector2 p, out Vector2 q);
            EdgeSign(Sign.Gate, p, q, 0.5f, 13f, h - 0.6f);
            // Barriers across both lanes, a kiosk between them and flags.
            foreach (Vector2 g in new[] { new Vector2(381f, 289.5f), new Vector2(397f, 313.4f) })
            {
                Box(b, g.x - 0.4f, g.y - 0.4f, g.x + 0.4f, g.y + 0.4f, 0f, 1.3f, Hex(0xE0A52C));
                for (int i = 0; i < 6; i++) Box(b, g.x - 0.12f, g.y + i, g.x + 0.12f, g.y + i + 1f, 1.1f, 1.3f, i % 2 == 0 ? Hex(0xD23B2F) : White);
            }
            Color[] flags = { Hex(0xD61F26), White, Hex(0x1F3E7A) };
            for (int i = 0; i < 3; i++)
            {
                var f = new Vector2(409f + i * 2.2f, 303f);
                Box(b, f.x - 0.1f, f.y - 0.1f, f.x + 0.1f, f.y + 0.1f, 0f, 9f, Metal);
                Box(b, f.x + 0.1f, f.y - 0.05f, f.x + 1.9f, f.y + 0.05f, 7f, 8.8f, flags[i]);
            }
        }

        /// <summary>Gate at the motorway: three brick piers with tiled roofs, joined by curved white beams.</summary>
        void AddNorthGate(ColorMeshBuilder b)
        {
            const float h = 8f;
            Color carved = Hex(0xE9E3D6);
            foreach ((Vector2 c, float angle, float w, float d) in new[] { (new Vector2(-150.9f, 1058.7f), -29f, 2.8f, 2.7f), (new Vector2(-147f, 1045.2f), -28f, 3f, 3f), (new Vector2(-133.4f, 1047.2f), 52f, 2.4f, 2.4f) })
            {
                b.Transform = BuildingFrame(c, angle);
                Block(b, -w, w, -d, d, 0f, h, FacadeBrick);
                foreach ((float inset, float proud, float top, Color color) in new[] { (0.7f, 0.12f, 5.6f, carved), (1.4f, 0.2f, 4.9f, DarkGlass) })
                {
                    Block(b, -w + inset, w - inset, -d - proud, d + proud, inset - 0.4f, top, color);
                    Block(b, -w - proud, w + proud, -d + inset, d - inset, inset - 0.4f, top, color);
                }
                Block(b, -w - 1.3f, w + 1.3f, -d - 1.3f, d + 1.3f, h, h + 0.4f, White);
                Vector3 peak = V(0f, 0f, h + 1.9f);
                Vector3[] eave = { V(-w - 1.4f, -d - 1.4f, h + 0.4f), V(w + 1.4f, -d - 1.4f, h + 0.4f), V(w + 1.4f, d + 1.4f, h + 0.4f), V(-w - 1.4f, d + 1.4f, h + 0.4f) };
                for (int i = 0; i < 4; i++) Face(b, Vector3.back, TileRed, eave[i], eave[(i + 1) % 4], peak);
                b.Transform = Matrix4x4.identity;
            }
            foreach (Vector2[] arc in new[] { new[] { new Vector2(-152.1f, 1056f), new Vector2(-152.3f, 1052.6f), new Vector2(-149.6f, 1047.8f) }, new[] { new Vector2(-144.3f, 1043.9f), new Vector2(-140.5f, 1043.2f), new Vector2(-135.4f, 1045.4f) } })
                b.AddRibbon(arc.Select(p => p * metersToMm).ToList(), 1.2f * metersToMm, ZAt(6.4f), ZAt(4f), carved);
            foreach (float side in new[] { 1f, -1f })
            {
                float x = 3.5f * side, y = 1044f + 1.6f * side;
                AddSign(Sign.NorthGate, P3(new Vector2(-140f + x, y), 6.4f), P3(new Vector2(-140f - x, y), 6.4f), P3(new Vector2(-140f - x, y + 0.3f * side), 4f), P3(new Vector2(-140f + x, y + 0.3f * side), 4f));
            }
        }

        /// <summary>Flat stone prayer hall set at an angle, with a lead-blue dome and a slender minaret beside it.</summary>
        void AddCampusMosque(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height, m = metersToMm;
            Color stone = Hex(0xDDD0B8), lead = Hex(0x7F93A3);
            List<Vector2> ring = Scaled(building);
            b.AddWalls(ring, ZAt(h), groundZMm, stone);
            b.AddWindows(ring, ZAt(h), groundZMm, h * m * heightExaggeration, 3.4f * m, 1.3f * m, 0.12f * m, White, Hex(0x3E5B70));
            var c = new Vector2(-446.5f, 171.5f);
            const int sides = 16;
            var drum = Enumerable.Range(0, sides).Select(i => (c + Polar(i / (float)sides, 6.2f)) * m).ToList();
            b.AddWalls(drum, ZAt(h + 1.6f), ZAt(h), stone);
            b.AddWindows(drum, ZAt(h + 1.6f), ZAt(h), 1.6f * m * heightExaggeration, 2.3f * m, 1f * m, 0.1f * m, White, Hex(0x3E5B70));
            b.AddFlat(drum, null, ZAt(h + 1.6f), lead);
            b.AddEllipsoid(P3(c, h + 1.6f), new Vector3(5.8f * m, 5.8f * m, 4f * m * heightExaggeration), 20, 10, lead);
            Box(b, c.x - 0.15f, c.y - 0.15f, c.x + 0.15f, c.y + 0.15f, h + 5.4f, h + 7.2f, Hex(0xE0B84A));
            var t = new Vector2(-446f, 180.5f);
            Tube(b, t, 1.15f, 0f, 17f, stone);
            Tube(b, t, 1.9f, 14.4f, 15.2f, White);
            Tube(b, t, 0.9f, 17f, 19.5f, stone);
            b.AddCone(t * m, 1.2f * m, ZAt(24f), ZAt(19.5f), 12, lead);
        }

        void Tube(ColorMeshBuilder b, Vector2 c, float radius, float low, float high, Color color)
        {
            List<Vector2> ring = Enumerable.Range(0, 12).Select(i => (c + Polar(i / 12f, radius)) * metersToMm).ToList();
            b.AddWalls(ring, ZAt(high), ZAt(low), color);
            b.AddFlat(ring, null, ZAt(high), color);
        }

        /// <summary>White block with corner towers, glazed foyer and the red vault over the main hall.</summary>
        void AddCongressCentre(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height;
            List<Vector2> plan = building.ToList();
            Color panel = Hex(0xE7E2D8);
            b.AddWalls(Scaled(building), ZAt(h), groundZMm, panel);
            for (float z = 2.2f; z < h; z += 2.2f) b.AddWalls(Grow(Scaled(building), 0.04f * metersToMm), ZAt(z + 0.06f), ZAt(z), Hex(0xC2BCB0));
            foreach (Vector2 side in new[] { Vector2.left, Vector2.right })
            {
                EdgeFacing(plan, side, out Vector2 u, out Vector2 v);
                for (int i = 0; i < 8; i++) CurtainWall(b, u, v, (i + 0.25f) / 8f, (i + 0.75f) / 8f, 1f, h - 3f, DarkGlass, White);
            }
            EdgeFacing(plan, Vector2.down, out Vector2 p, out Vector2 q);
            CurtainWall(b, p, q, 0.14f, 0.86f, 0.4f, h - 2f, Hex(0x31434F), White);
            foreach (float x in new[] { p.x + 0.4f, q.x - 6.4f }) Box(b, x, p.y - 1f, x + 6f, p.y + 8f, 0f, h + 2.2f, Hex(0xA8604C));
            Box(b, p.x + 7f, p.y - 6f, q.x - 7f, p.y, 4.4f, 5f, White);
            for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(p.x + 8f, q.x - 8f, i / 6f); Box(b, x - 0.4f, p.y - 5.6f, x + 0.4f, p.y - 4.8f, 0f, 4.4f, White); }
            for (int i = 0; i < 4; i++) Box(b, p.x + 6f, p.y - 9f + i * 0.9f, q.x - 6f, p.y, i * 0.22f, (i + 1) * 0.22f, Shade(Slab, 1f + 0.03f * i));
            EdgeSign(Sign.Congress, p, q, 0.5f, 30f, h - 0.6f);
            EdgeFacing(plan, Vector2.up, out Vector2 r, out Vector2 s);
            for (int i = 0; i <= 16; i++) { Vector2 c = Vector2.Lerp(r, s, i / 16f); Box(b, c.x - 0.4f, c.y, c.x + 0.4f, c.y + 2.6f, 0f, h - 1f, White); }

            const int steps = 12;
            const float x0 = -125f, x1 = -87f, y0 = 722f, y1 = 763f;
            float baseH = h + 1f;
            float Top(int i) => baseH + 1f + 2.8f * Mathf.Sin(Mathf.PI * i / steps);
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(x0, x1, i / (float)steps), d = Mathf.Lerp(x0, x1, (i + 1f) / steps);
                Face(b, Vector3.back, Shade(Hex(0xB9605A), i % 2 == 0 ? 1f : 0.95f), P3(new Vector2(a, y0), Top(i)), P3(new Vector2(d, y0), Top(i + 1)), P3(new Vector2(d, y1), Top(i + 1)), P3(new Vector2(a, y1), Top(i)));
                foreach (float y in new[] { y0, y1 })
                    Face(b, y < 740f ? Vector3.down : Vector3.up, panel, P3(new Vector2(a, y), h), P3(new Vector2(d, y), h), P3(new Vector2(d, y), Top(i + 1)), P3(new Vector2(a, y), Top(i)));
            }
            foreach (float x in new[] { x0, x1 }) Face(b, x < -100f ? Vector3.left : Vector3.right, panel, P3(new Vector2(x, y0), h), P3(new Vector2(x, y1), h), P3(new Vector2(x, y1), Top(0)), P3(new Vector2(x, y0), Top(0)));
        }

        // ---------------------------------------------------------------- Sports ground

        void BuildSportsGround(ColorMeshBuilder b)
        {
            var membrane = new ColorMeshBuilder();
            AddTent(b, membrane, new Vector2(387f, 478f), 87.5f, 12.6f, 21f, 4.2f, 8.6f, false);
            AddTent(b, membrane, new Vector2(385f, 417.5f), 4f, 12f, 41f, 3.6f, 8f, true);
            membrane.ToObject("SportsTents", transform, membraneMaterial);

            // Two clay courts and the blue hard court, all fenced.
            Box(b, 312f, 347.5f, 348f, 388.5f, 0f, 0.42f, Hex(0xC4623A));
            foreach (float x in new[] { 321f, 339f }) TennisCourt(b, Matrix4x4.TRS(new Vector3(x, 368f), Quaternion.identity, Vector3.one), 0.44f);
            Box(b, 312f, 328f, 348f, 346.5f, 0f, 0.42f, Hex(0x4E8064));
            Box(b, 318f, 331.7f, 342f, 342.8f, 0.42f, 0.46f, Hex(0x3568A8));
            TennisCourt(b, Matrix4x4.TRS(new Vector3(330f, 337.2f), Quaternion.Euler(0f, 0f, 90f), Vector3.one), 0.48f);
            foreach (float y in new[] { 327.6f, 347f, 389f })
            {
                for (float x = 311.6f; x <= 348.5f; x += 4.1f) Box(b, x - 0.12f, y - 0.12f, x + 0.12f, y + 0.12f, 0f, 3.2f, Hex(0x2F6B4C));
                foreach (float z in new[] { 1.5f, 3f }) Box(b, 311.6f, y - 0.05f, 348.5f, y + 0.05f, z, z + 0.12f, Hex(0x2F6B4C));
            }
            foreach (float x in new[] { 311.6f, 348.5f })
            {
                for (float y = 327.6f; y <= 389f; y += 4.1f) Box(b, x - 0.12f, y - 0.12f, x + 0.12f, y + 0.12f, 0f, 3.2f, Hex(0x2F6B4C));
                foreach (float z in new[] { 1.5f, 3f }) Box(b, x - 0.05f, 327.6f, x + 0.05f, 389f, z, z + 0.12f, Hex(0x2F6B4C));
            }
        }

        /// <summary>Lines, net and two players; the frame is in campus metres with the court along its y axis.</summary>
        void TennisCourt(ColorMeshBuilder b, Matrix4x4 frame, float level)
        {
            Vector2 At(float x, float y) => frame.MultiplyPoint(new Vector3(x, y, 0f));
            void Stripe(float ax, float ay, float bx, float by) => Rod(b, P3(At(ax, ay), level + 0.05f), P3(At(bx, by), level + 0.05f), 0.22f * metersToMm, White);
            foreach (float x in new[] { -5.5f, -4.1f, 4.1f, 5.5f }) Stripe(x, -11.9f, x, 11.9f);
            foreach (float y in new[] { -11.9f, 11.9f }) Stripe(-5.5f, y, 5.5f, y);
            foreach (float y in new[] { -6.4f, 6.4f }) Stripe(-4.1f, y, 4.1f, y);
            Stripe(0f, -6.4f, 0f, 6.4f);
            Vector2 l = At(-6.4f, 0f), r = At(6.4f, 0f);
            foreach (float s in new[] { 1f, -1f })
                Face(b, new Vector3(-(r - l).y, (r - l).x, 0f) * s, Hex(0xE9ECEA), P3(l, level), P3(r, level), P3(r, level + 0.95f), P3(l, level + 0.95f));
            Person(b, At(Range(-3f, 3f), -10.5f), 0f, false, 1.7f);
            Person(b, At(Range(-3f, 3f), 9.5f), 180f, false, 1.7f);
        }

        /// <summary>Sports hall with a translucent membrane on steel trusses; the pitch below stays visible.</summary>
        void AddTent(ColorMeshBuilder b, ColorMeshBuilder membrane, Vector2 center, float angle, float w, float l, float eave, float ridge, bool tennis)
        {
            Matrix4x4 plan = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
            Vector3 At(float x, float y, float h) => P3(plan.MultiplyPoint(new Vector3(x, y, 0f)), h);
            Vector3 Dir(float x, float y) => plan.MultiplyVector(new Vector3(x, y, 0f));
            Color skin = tennis ? Hex(0xF3E2B8) : Hex(0xF6F7F5), steel = Hex(0x3A3F43);
            Face(b, Vector3.back, tennis ? Hex(0xC4623A) : Hex(0x3E9440), At(-w, -l, 0.42f), At(w, -l, 0.42f), At(w, l, 0.42f), At(-w, l, 0.42f));
            foreach (float s in new[] { -1f, 1f })
            {
                Face(membrane, Vector3.back, skin, At(0f, -l, ridge), At(0f, l, ridge), At(s * w, l, eave), At(s * w, -l, eave));
                Face(membrane, Dir(s, 0f), skin, At(s * w, -l, 0.4f), At(s * w, l, 0.4f), At(s * w, l, eave), At(s * w, -l, eave));
                Face(membrane, Dir(0f, s), skin, At(-w, s * l, 0.4f), At(w, s * l, 0.4f), At(w, s * l, eave), At(0f, s * l, ridge), At(-w, s * l, eave));
            }
            int frames = Mathf.RoundToInt(l * 2f / 5.2f);
            float bar = 0.3f * metersToMm;
            for (int i = 0; i <= frames; i++)
            {
                float y = Mathf.Lerp(-l, l, i / (float)frames);
                foreach (float s in new[] { -1f, 1f })
                {
                    Rod(b, At(s * w, y, 0f), At(s * w, y, eave), bar, steel);
                    Rod(b, At(s * w, y, eave), At(0f, y, ridge), bar, steel);
                }
            }
            Rod(b, At(0f, -l, ridge), At(0f, l, ridge), bar, steel);

            if (tennis)
            {
                foreach (float y in new[] { -27f, 0f, 27f }) TennisCourt(b, plan * Matrix4x4.Translate(new Vector3(0f, y, 0f)), 0.45f);
                return;
            }
            void Stripe(float ax, float ay, float bx, float by) => Rod(b, At(ax, ay, 0.5f), At(bx, by, 0.5f), 0.25f * metersToMm, White);
            float pw = w - 1.2f, pl = l - 1.2f;
            foreach (float s in new[] { -1f, 1f })
            {
                Stripe(s * pw, -pl, s * pw, pl); Stripe(-pw, s * pl, pw, s * pl);
                Stripe(-5f, s * (pl - 5f), 5f, s * (pl - 5f)); Stripe(-5f, s * pl, -5f, s * (pl - 5f)); Stripe(5f, s * pl, 5f, s * (pl - 5f));
                Rod(b, At(-2f, s * pl, 2f), At(2f, s * pl, 2f), bar, White);
                foreach (float x in new[] { -2f, 2f }) Rod(b, At(x, s * pl, 0.4f), At(x, s * pl, 2f), bar, White);
            }
            Stripe(-pw, 0f, pw, 0f);
            for (int i = 0; i < 16; i++) { Vector2 u = Polar(i / 16f, 3f), v = Polar((i + 1) / 16f, 3f); Stripe(u.x, u.y, v.x, v.y); }
            for (int i = 0; i < 12; i++) Person(b, plan.MultiplyPoint(new Vector3(Range(-pw, pw) * 0.85f, Range(-pl, pl) * 0.85f, 0f)), Range(0f, 360f), false, 1.7f);
        }
    }
}
