using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FishTank
{
    /// <summary>Eastern campus: the dormitory, the surveying and bioengineering buildings, and the research greenhouse.</summary>
    public partial class CampusWorldBuilder
    {
        [Tooltip("Transparent material of the greenhouse.")]
        public Material glassMaterial;

        static readonly Color PaleYellow = Hex(0xE9DDA0), BandBrown = Hex(0x7A6455), DormRoof = Hex(0xD3D7D8);

        // ---------------------------------------------------------------- Dormitory

        /// <summary>Four-storey bedroom wing: white and pale yellow bays, brown floor lines, wide eaves.</summary>
        void AddDormWing(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height, m = metersToMm, floor = h / 4f;
            List<Vector2> plan = building.ToList(), ring = Scaled(building);
            b.AddWalls(ring, ZAt(h), groundZMm, CleanWhite);
            for (int i = 0; i < plan.Count; i++)
            {
                Vector2 p = plan[i], q = plan[(i + 1) % plan.Count];
                float length = Vector2.Distance(p, q);
                bool gable = length < 26f; // end walls are yellow all over
                int bays = gable ? 1 : Mathf.Max(3, Mathf.RoundToInt(length / 8f)) | 1;
                for (int k = 0; k < bays; k += 2)
                    WallPatch(b, p, q, k / (float)bays, (k + 1f) / bays, floor, h, 0.05f, PaleYellow);
                for (int k = 1; k < bays; k++) WallPatch(b, p, q, k / (float)bays - 0.12f / length, k / (float)bays + 0.12f / length, 0f, h, 0.09f, BandBrown);
            }
            for (int i = 1; i < 4; i++) b.AddWalls(Grow(ring, 0.08f * m), ZAt(i * floor + 0.12f), ZAt(i * floor - 0.12f), BandBrown);
            b.AddWindows(ring, ZAt(h), groundZMm, floor * m * heightExaggeration, 3.4f * m, 1.5f * m, 0.13f * m, Hex(0x4B545C), Hex(0x34495A));
            AddInsetRoof(b, Grow(ring, 1.1f * m), h, 10f, 3f, DormRoof);
            AddRoofVents(b, plan, h + 3f);
        }

        void WallPatch(ColorMeshBuilder b, Vector2 p, Vector2 q, float t0, float t1, float low, float high, float proud, Color color)
        {
            Vector2 dir = (q - p).normalized, n = new Vector2(dir.y, -dir.x) * proud, u = Vector2.Lerp(p, q, t0) + n, v = Vector2.Lerp(p, q, t1) + n;
            Vector3 At(Vector2 c, float h) => new Vector3(c.x * metersToMm, c.y * metersToMm, ZAt(h));
            b.AddQuad(At(u, high), At(v, high), At(v, low), At(u, low), color);
        }

        /// <summary>Chimneys and vents on the ridges.</summary>
        void AddRoofVents(ColorMeshBuilder b, List<Vector2> plan, float ridge)
        {
            Bounds(plan, out Vector2 min, out Vector2 max);
            for (float x = min.x + 10f; x < max.x - 8f; x += 7f)
                for (float y = min.y + 10f; y < max.y - 8f; y += 7f)
                {
                    var c = new Vector2(x, y);
                    if (!CampusData.Contains(plan, c) || NearRing(plan, c, 8.6f)) continue;
                    bool chimney = Range(0f, 1f) < 0.35f;
                    float s = chimney ? 0.9f : 0.5f;
                    Box(b, x - s, y - s, x + s, y + s, ridge - 0.6f, ridge + (chimney ? 1.5f : 0.5f), chimney ? PaleYellow : Metal);
                }
        }

        /// <summary>Two-storey dining and social block with a brown entrance porch towards the road (west).</summary>
        void AddDormSocialBlock(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height, m = metersToMm;
            List<Vector2> plan = building.ToList(), ring = Scaled(building);
            Bounds(plan, out Vector2 min, out Vector2 max);
            b.AddWalls(ring, ZAt(h), groundZMm, CleanWhite);
            b.AddWalls(Grow(ring, 0.05f * m), ZAt(h / 2f), ZAt(0.6f), PaleYellow);
            b.AddWalls(Grow(ring, 0.08f * m), ZAt(h / 2f + 0.15f), ZAt(h / 2f - 0.15f), BandBrown);
            b.AddWindows(ring, ZAt(h), groundZMm, h / 2f * m * heightExaggeration, 3.6f * m, 2f * m, 0.13f * m, Hex(0x4B545C), Hex(0x34495A));
            AddInsetRoof(b, Grow(ring, 1.1f * m), h, 12.5f, 2.6f, DormRoof);
            AddRoofVents(b, plan, h + 2.6f);
            float y = (min.y + max.y) / 2f, x = min.x + 1f;
            Box(b, x - 6f, y - 4.5f, x, y + 4.5f, 3.6f, 4.6f, BandBrown);
            foreach (float s in new[] { -3.9f, 3.9f }) Box(b, x - 5.6f, y + s - 0.5f, x - 4.6f, y + s + 0.5f, 0f, 3.6f, BandBrown);
            for (int i = 0; i < 3; i++) Box(b, x - 6.5f + i * 0.8f, y - 3.4f, x, y + 3.4f, i * 0.25f, (i + 1) * 0.25f, Shade(Slab, 1f + 0.04f * i));
            Box(b, x - 1.6f, y - 3f, x - 1.4f, y + 3f, 0.7f, 3.3f, DarkGlass);
        }

        /// <summary>Hall between the two social blocks, with a barrel roof whose arched end faces the road.</summary>
        void AddDormHall(ColorMeshBuilder b, CampusData.Building building)
        {
            const int steps = 14;
            float h = building.height, m = metersToMm;
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            Box(b, min.x, min.y, max.x, max.y, 0f, h, CleanWhite);
            Vector3 At(float x, int i)
            {
                float t = i / (float)steps;
                return new Vector3(x * m, Mathf.Lerp(min.y - 0.4f, max.y + 0.4f, t) * m, ZAt(h + 3.4f * Mathf.Sin(Mathf.PI * t)));
            }
            for (int i = 0; i < steps; i++)
            {
                float x0 = min.x - 0.6f, x1 = max.x + 0.6f, mid = i + 0.5f;
                Face(b, Vector3.back, Shade(DormRoof, i % 2 == 0 ? 1f : 0.96f), At(x0, i), At(x1, i), At(x1, i + 1), At(x0, i + 1));
                foreach (float x in new[] { min.x - 0.1f, max.x + 0.1f })
                {
                    Vector3 p = At(x, i), q = At(x, i + 1);
                    Face(b, x < mid * 0f + (min.x + max.x) / 2f ? Vector3.left : Vector3.right, Hex(i % 2 == 0 ? 0x8E999F : 0x99A4A9), p, q, new Vector3(q.x, q.y, ZAt(h)), new Vector3(p.x, p.y, ZAt(h)));
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float y = Mathf.Lerp(min.y + 2f, max.y - 2f, (i + 0.5f) / 6f);
                Box(b, min.x - 0.15f, y - 0.9f, min.x, y + 0.9f, 5.2f, 7.2f, Hex(0x34495A));
                Box(b, min.x - 0.15f, y - 1.4f, min.x, y + 1.4f, 0.9f, 3.4f, Hex(0x34495A));
            }
        }

        /// <summary>Fence with stone posts, gate houses, wooden gazebos and residents in the courts.</summary>
        void BuildDormGrounds(ColorMeshBuilder b)
        {
            foreach (List<Vector2> fence in Details("fence"))
                for (int i = 1; i < fence.Count; i++)
                {
                    float length = Vector2.Distance(fence[i - 1], fence[i]);
                    Line(b, fence[i - 1], fence[i], 0.5f, 1.9f, Hex(0xC9C2B4));
                    for (float d = 0f; d <= length; d += 4f)
                    {
                        Vector2 p = Vector2.Lerp(fence[i - 1], fence[i], d / length), q = Vector2.Lerp(fence[i - 1], fence[i], Mathf.Min(1f, (d + 4f) / length));
                        Box(b, p.x - 0.3f, p.y - 0.3f, p.x + 0.3f, p.y + 0.3f, 0f, 1.7f, Hex(0xC9C2B4));
                        Vector2 lo = Vector2.Min(p, q) - Vector2.one * 0.06f, hi = Vector2.Max(p, q) + Vector2.one * 0.06f;
                        foreach (float h in new[] { 0.9f, 1.45f }) Box(b, lo.x, lo.y, hi.x, hi.y, h, h + 0.12f, Anthracite);
                    }
                }
            foreach (List<Vector2> hut in Details("gatehouse"))
            {
                Bounds(hut, out Vector2 min, out Vector2 max);
                Box(b, min.x, min.y, max.x, max.y, 0f, 3f, CleanWhite);
                Box(b, min.x - 0.05f, min.y - 0.05f, max.x + 0.05f, max.y + 0.05f, 1.2f, 2.3f, Hex(0x34495A));
                Box(b, min.x - 0.7f, min.y - 0.7f, max.x + 0.7f, max.y + 0.7f, 3f, 3.4f, DormRoof);
            }
            foreach (Vector2 p in Details("kiosk").SelectMany(d => d)) AddWoodenGazebo(b, p);
        }

        void AddWoodenGazebo(ColorMeshBuilder b, Vector2 p)
        {
            Color wood = Hex(0xA8703F), shingle = Hex(0x6A4238);
            Vector3 At(Vector2 q, float h) => new Vector3(q.x * metersToMm, q.y * metersToMm, ZAt(h));
            Box(b, p.x - 3f, p.y - 3f, p.x + 3f, p.y + 3f, 0f, 0.2f, Hex(0xCFCAC0));
            for (int i = 0; i < 8; i++)
            {
                Vector2 u = Polar(i / 8f, 1f), v = Polar((i + 1) / 8f, 1f), q = p + u * 2.5f;
                Box(b, q.x - 0.15f, q.y - 0.15f, q.x + 0.15f, q.y + 0.15f, 0.2f, 2.7f, wood);
                b.AddQuad(At(p + u * 0.9f, 3.7f), At(p + v * 0.9f, 3.7f), At(p + v * 3.1f, 2.6f), At(p + u * 3.1f, 2.6f), Shade(shingle, 0.92f + 0.04f * (i % 3)));
                b.AddTriangle(At(p, 4.9f), At(p + v * 1.2f, 4.1f), At(p + u * 1.2f, 4.1f), Shade(shingle, 1.05f));
                Vector2 rail = p + (u + v) * 1.2f;
                if (i % 4 != 0) Box(b, rail.x - 0.6f, rail.y - 0.6f, rail.x + 0.6f, rail.y + 0.6f, 0.5f, 0.9f, Shade(wood, 0.85f));
            }
            Box(b, p.x - 0.8f, p.y - 0.8f, p.x + 0.8f, p.y + 0.8f, 3.6f, 4.1f, wood);
            for (int i = 0; i < 3; i++) Person(b, p + Polar(i / 3f + Range(0f, 0.2f), 3.9f), Range(0f, 360f), false, 2f);
        }

        // ---------------------------------------------------------------- Surveying and bioengineering

        void BuildRoofUnits(ColorMeshBuilder b)
        {
            foreach (Vector2 p in Details("hvac").SelectMany(d => d))
            {
                float roof = _data.buildings.Where(x => CampusData.Contains(x.ToList(), p)).Select(x => x.height).DefaultIfEmpty(0f).Max();
                Box(b, p.x - 1.9f, p.y - 1.2f, p.x + 1.9f, p.y + 1.2f, roof + 0.2f, roof + 1.7f, Hex(0xAEB4B6));
                foreach (float s in new[] { -0.95f, 0.95f }) Box(b, p.x + s - 0.7f, p.y - 0.7f, p.x + s + 0.7f, p.y + 0.7f, roof + 1.7f, roof + 1.8f, Hex(0x4C5356));
                Box(b, p.x + 1.9f, p.y - 0.4f, p.x + 4.4f, p.y + 0.4f, roof + 0.3f, roof + 0.9f, Hex(0xC9CDCE));
            }
        }

        // ---------------------------------------------------------------- Greenhouse

        /// <summary>Multi-span greenhouse: white frame, transparent panes, plant rows and a central aisle inside.</summary>
        void AddGreenhouse(ColorMeshBuilder b, CampusData.Building building)
        {
            const int spans = 4;
            float eave = building.height, ridge = eave + 1.5f, m = metersToMm;
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            var glass = new ColorMeshBuilder();
            Vector3 At(float x, float y, float h) => new Vector3(x * m, y * m, ZAt(h));
            float w = (max.y - min.y) / spans, midX = (min.x + max.x) / 2f;
            Box(b, min.x - 0.3f, min.y - 0.3f, max.x + 0.3f, max.y + 0.3f, 0f, 0.35f, Hex(0xC9C5BB));
            Box(b, min.x + 0.2f, min.y + 0.2f, max.x - 0.2f, max.y - 0.2f, 0.35f, 0.4f, Hex(0xA89F8C));

            for (int s = 0; s < spans; s++)
            {
                float y0 = min.y + s * w, y1 = y0 + w, y = y0 + w / 2f;
                Face(glass, Vector3.back, White, At(min.x, y0, eave), At(max.x, y0, eave), At(max.x, y, ridge), At(min.x, y, ridge));
                Face(glass, Vector3.back, White, At(min.x, y, ridge), At(max.x, y, ridge), At(max.x, y1, eave), At(min.x, y1, eave));
                foreach (float x in new[] { min.x, max.x })
                {
                    Vector3 side = x < midX ? Vector3.left : Vector3.right;
                    Face(glass, side, White, At(x, y0, 0.35f), At(x, y1, 0.35f), At(x, y1, eave), At(x, y0, eave));
                    glass.AddTriangle(At(x, y0, eave), At(x, x < midX ? y : y1, x < midX ? ridge : eave), At(x, x < midX ? y1 : y, x < midX ? eave : ridge), White);
                }
                Box(b, min.x, y - 0.09f, max.x, y + 0.09f, ridge, ridge + 0.15f, White);
                Box(b, min.x, y0 - 0.12f, max.x, y0 + 0.12f, eave, eave + 0.2f, White);
                // Sloped glazing bars.
                for (float x = min.x; x <= max.x + 0.01f; x += (max.x - min.x) / 11f)
                {
                    Face(b, Vector3.back, White, At(x - 0.07f, y0, eave + 0.06f), At(x + 0.07f, y0, eave + 0.06f), At(x + 0.07f, y, ridge + 0.06f), At(x - 0.07f, y, ridge + 0.06f));
                    Face(b, Vector3.back, White, At(x - 0.07f, y, ridge + 0.06f), At(x + 0.07f, y, ridge + 0.06f), At(x + 0.07f, y1, eave + 0.06f), At(x - 0.07f, y1, eave + 0.06f));
                    Box(b, x - 0.07f, y0 - 0.07f, x + 0.07f, y0 + 0.07f, 0.35f, eave, White);
                }
                // Two planting tables per span; each half holds another crop.
                foreach (float o in new[] { -0.95f, 0.95f })
                    foreach (float half in new[] { -1f, 1f })
                    {
                        float x0 = half < 0f ? min.x + 1f : midX + 1.2f, x1 = half < 0f ? midX - 1.2f : max.x - 1f;
                        Box(b, x0, y + o - 0.6f, x1, y + o + 0.6f, 0.4f, 1f, Hex(0x6E5236));
                        int crop = (s * 2 + (half > 0f ? 1 : 0)) % 4;
                        Color leaf = Hex(new[] { 0x4F9A34, 0x7DB544, 0x2F7B3A, 0x5FA64A }[crop]), fruit = Hex(new[] { 0xD9402E, 0xE8C53A, 0xE58A2B, 0xC94F8E }[crop]);
                        for (float x = x0 + 0.5f; x < x1; x += 1f)
                        {
                            b.AddEllipsoid(At(x, y + o, 1.4f), new Vector3(0.5f * m, 0.55f * m, Range(0.7f, 1.1f) * m), 6, 4, Shade(leaf, Range(0.88f, 1.12f)));
                            if (Range(0f, 1f) < 0.45f) Box(b, x - 0.13f, y + o - 0.13f, x + 0.13f, y + o + 0.13f, 1.8f, 2.05f, fruit);
                        }
                    }
            }
            Box(b, min.x, max.y - 0.12f, max.x, max.y + 0.12f, eave, eave + 0.2f, White);
            Face(glass, Vector3.down, White, At(min.x, min.y, 0.35f), At(max.x, min.y, 0.35f), At(max.x, min.y, eave), At(min.x, min.y, eave));
            Face(glass, Vector3.up, White, At(min.x, max.y, 0.35f), At(max.x, max.y, 0.35f), At(max.x, max.y, eave), At(min.x, max.y, eave));
            Box(b, midX - 1.4f, max.y - 0.1f, midX + 1.4f, max.y + 0.2f, 0.35f, 3f, Hex(0x8FA6AE)); // door
            Person(b, new Vector2(midX, min.y + w), 0f, false, 1.7f);
            Person(b, new Vector2(midX, max.y - w), 180f, false, 1.7f);
            glass.ToObject("GreenhouseGlass", transform, glassMaterial);
        }

        // ---------------------------------------------------------------- Shop windows

        /// <summary>Lit shop windows: shelves with goods and a sliding door, or warm pendant lamps in the café.</summary>
        void AddLitWindows(ColorMeshBuilder b, Vector2 min, Vector2 max, bool cafe)
        {
            float length = max.y - min.y;
            int panes = Mathf.FloorToInt(length / 4.8f);
            Color[] goods = { Hex(0xD8432F), Hex(0xE9B63A), Hex(0x3E7FC1), Hex(0x58A04A), Hex(0xF0EDE4), Hex(0xD9772B) };
            for (int i = 0; i < panes; i++)
            {
                float y = max.y - length * (i + 0.5f) / panes, x = min.x - 0.34f;
                if (cafe)
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        Box(b, x - 0.05f, y + k * 1.3f - 0.03f, x, y + k * 1.3f + 0.03f, 2.7f, 3.3f, Anthracite);
                        Box(b, x - 0.05f, y + k * 1.3f - 0.3f, x, y + k * 1.3f + 0.3f, 2.3f, 2.7f, Hex(0xFFD27A));
                    }
                    Box(b, x - 0.05f, y - 1.9f, x, y + 1.9f, 0.35f, 0.9f, Hex(0x5E8A3C)); // planters behind the glass
                }
                else if (i == 1)
                {
                    foreach (float s in new[] { -1f, 1f }) Box(b, x - 0.1f, y + s - 0.92f, x, y + s + 0.92f, 0.1f, 2.7f, Hex(0xDCEBEE));
                    foreach (float s in new[] { -2f, 0f, 2f }) Box(b, x - 0.16f, y + s - 0.08f, x, y + s + 0.08f, 0.1f, 2.8f, Anthracite);
                    Box(b, x - 1.4f, y - 2.2f, x, y + 2.2f, 2.8f, 3f, Anthracite);
                    Box(b, x - 1.8f, y - 1.6f, x - 0.2f, y + 1.6f, 0f, 0.06f, Hex(0x55585A)); // door mat
                }
                else
                    foreach (float h in new[] { 0.5f, 1.35f, 2.2f })
                    {
                        Box(b, x - 0.05f, y - 1.9f, x, y + 1.9f, h - 0.1f, h, Hex(0x8B8F92));
                        for (float d = -1.75f; d < 1.6f; d += 0.36f)
                            Box(b, x - 0.05f, y + d, x, y + d + 0.27f, h, h + Range(0.3f, 0.6f), goods[_rng.Next(goods.Length)]);
                    }
            }
        }
    }
}
