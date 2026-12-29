using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>Facades of the remaining campus buildings, solar car parks, and the square with Güzide café and the BİM shop.</summary>
    public partial class CampusWorldBuilder
    {
        [Tooltip("Atlas with all name boards: two columns of eight strips.")]
        public Material signMaterial;

        static readonly Color Turquoise = Hex(0x14A09B), Taupe = Hex(0xA99A8C), Ochre = Hex(0xC79A5C), CleanWhite = Hex(0xE9E8E3);

        static void Bounds(List<Vector2> ring, out Vector2 min, out Vector2 max) { min = ring.Aggregate(Vector2.Min); max = ring.Aggregate(Vector2.Max); }

        /// <summary>Buildings that are complete after this call (walls and roof).</summary>
        bool AddWholeBuilding(ColorMeshBuilder b, CampusData.Building building)
        {
            switch (building.style)
            {
                case "aerospace": AddAerospace(b, building); return true;
                case "amphi": AddEarthBuilding(b, building); return true;
                case "amphiwing": AddAmphiWing(b, building); return true;
                case "stand": AddGrandstand(b, building); return true;
                case "cafe": case "market": AddShop(b, building); return true;
                case "dormwing": AddDormWing(b, building); return true;
                case "dormsocial": AddDormSocialBlock(b, building); return true;
                case "dormhall": AddDormHall(b, building); return true;
                case "greenhouse": AddGreenhouse(b, building); return true;
                case "dorm": case "sports": AddRoofedHall(b, building); return true;
                default: return AddTechnoparkBuilding(b, building);
            }
        }

        /// <summary>Individual facades; the flat roof is added by the caller.</summary>
        bool AddStyledWalls(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height, m = metersToMm;
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            Vector2 mid = (min + max) / 2f;
            switch (building.style)
            {
                case "electronics": AddElectronicsWalls(b, building); return true;
                case "computer": AddComputerWalls(b, building); return true;
                case "biology":
                    Walls(b, building, CleanWhite, 4f, 5.2f, 2.2f, DarkGlass);
                    FloorLines(b, building, 4f, Hex(0x8A5A4A));
                    AddPortal(b, new Vector2(min.x + 1f, mid.y), Vector2.left, 27f, 3.5f, h, Brick, CleanWhite, DarkGlass, true);
                    // Brick-coloured stair tower and the coloured DNA letters on the lawn.
                    Box(b, max.x - 7f, max.y - 6f, max.x + 1.5f, max.y + 1.5f, 0f, h + 1.6f, Hex(0xA98577));
                    for (int i = 0; i < 3; i++) Box(b, min.x - 6f, max.y - 6f - i * 2.4f, min.x - 5f, max.y - 4.4f - i * 2.4f, 0f, 1.8f, new[] { Hex(0xC8402F), Hex(0xE0B02F), Hex(0x3567A8) }[i]);
                    return true;
                case "chemeng":
                    Walls(b, building, CleanWhite, 3f, 4.4f, 2.7f, DarkGlass);
                    foreach (float z in new[] { 2.7f, 5.7f, 8.4f })
                        b.AddWalls(Grow(Scaled(building), 0.14f * m), ZAt(z + 0.55f), ZAt(z), Brick);
                    // Taller white stair block at the northern end.
                    Box(b, min.x - 0.3f, max.y - 13f, min.x + 13f, max.y + 0.3f, 0f, h + 2.5f, CleanWhite);
                    for (float z = 1.5f; z < h; z += 3f) Box(b, min.x - 0.45f, max.y - 11f, min.x, max.y - 2f, z, z + 0.9f, DarkGlass);
                    return true;
                case "library":
                    foreach (List<Vector2> ring in Rings(building))
                    {
                        b.AddWalls(ring, ZAt(h), groundZMm, Taupe);
                        b.AddWindows(ring, ZAt(h), groundZMm, 10f * m * heightExaggeration, 7f * m, 5.6f * m, 0.12f * m, CleanWhite, DarkGlass);
                        b.AddWalls(Grow(ring, 0.15f * m), ZAt(h), ZAt(h - 0.7f), Brick);
                    }
                    // Cream pylons and the open corner entrance towards the plaza; higher hall under the glass pyramid.
                    foreach (Vector2 p in new[] { new Vector2(max.x - 19f, max.y), new Vector2(max.x, max.y - 19f), new Vector2(min.x, max.y - 2f), new Vector2(max.x - 23f, min.y), new Vector2(max.x - 4f, min.y) })
                        Box(b, p.x - 2f, p.y - 2f, p.x + 2f, p.y + 1.2f, 0f, h + 1.2f, Hex(0xE8DFCB));
                    Box(b, max.x - 12f, max.y - 12f, max.x + 2f, max.y + 2f, 5.5f, h + 1.4f, Taupe);
                    Box(b, max.x - 11f, max.y - 11f, max.x + 2.2f, max.y + 2.2f, 7.2f, 9.4f, DarkGlass);
                    foreach (Vector2 p in new[] { new Vector2(1.4f, 1.4f), new Vector2(1.4f, -4.5f), new Vector2(1.4f, -10.5f), new Vector2(-4.5f, 1.4f), new Vector2(-10.5f, 1.4f) })
                        Box(b, max.x + p.x - 0.5f, max.y + p.y - 0.5f, max.x + p.x + 0.5f, max.y + p.y + 0.5f, 0f, 5.5f, CleanWhite);
                    return true;
                case "survey":
                    AddScreenBuilding(b, building);
                    return true;
                case "earthsci":
                    foreach (List<Vector2> ring in Rings(building)) b.AddWindowWalls(ring, ZAt(h), groundZMm, 4.5f * m * heightExaggeration, Hex(0xC6CDD3), Hex(0x4A5F6E));
                    Box(b, 254f / 263f * mid.x, mid.y - 6f, 254f / 263f * mid.x + 11f, mid.y + 6f, h - 0.5f, h + 2f, Hex(0xD3D8DC));
                    return true;
                case "research":
                    Walls(b, building, CleanWhite, 3f, 6f, 2.2f, DarkGlass);
                    return true;
                case "chemistry":
                    Walls(b, building, Ochre, 4f, 5f, 3.6f, Hex(0x55707E));
                    AddPortal(b, new Vector2(max.x - 0.5f, mid.y), Vector2.right, 24f, 3.5f, h + 1f, Ochre, CleanWhite, Hex(0x55707E), true);
                    foreach (float s in new[] { -4f, 4f }) Box(b, max.x + 3f, mid.y + s - 1.5f, max.x + 15f, mid.y + s + 1.5f, 0f, 0.6f, Hex(0xB79A8C)); // twin ramps
                    return true;
                default: return AddNorthWalls(b, building);
            }
        }

        IEnumerable<List<Vector2>> Rings(CampusData.Building building) => building.holes.Select(Scaled).Prepend(Scaled(building));

        void Walls(ColorMeshBuilder b, CampusData.Building building, Color wall, float floor, float spacing, float width, Color glass)
        {
            foreach (List<Vector2> ring in Rings(building))
            {
                b.AddWalls(ring, ZAt(building.height), groundZMm, wall);
                b.AddWindows(ring, ZAt(building.height), groundZMm, floor * metersToMm * heightExaggeration, spacing * metersToMm, width * metersToMm, 0.12f * metersToMm, White, glass);
            }
        }

        void FloorLines(ColorMeshBuilder b, CampusData.Building building, float floor, Color color)
        {
            List<Vector2> ring = Grow(Scaled(building), 0.15f * metersToMm);
            for (float z = floor; z <= building.height + 0.1f; z += floor) b.AddWalls(ring, ZAt(z), ZAt(z - 0.35f), color);
        }

        /// <summary>Entrance block standing in front of a wall: upper part with a glass strip or a framed window, columns and tall glass below.</summary>
        void AddPortal(ColorMeshBuilder b, Vector2 at, Vector2 outward, float width, float depth, float height, Color body, Color frame, Color glass, bool strip)
        {
            b.Transform = BuildingFrame(at, Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg - 90f); // local y points outwards
            float w = width / 2f, lintel = height * 0.58f;
            Block(b, -w, w, -2f, depth, lintel, height + 0.2f, body);
            Block(b, -w - 0.3f, w + 0.3f, -2f, depth + 0.3f, height, height + 0.5f, frame);
            Block(b, -w - 0.2f, w + 0.2f, -2f, depth + 0.2f, lintel - 0.5f, lintel, frame);
            if (strip) Block(b, -w + 0.8f, w - 0.8f, depth, depth + 0.15f, lintel + height * 0.12f, height * 0.88f, glass);
            else for (float x = -w + 2f; x < w - 1f; x += 3f) Block(b, x, x + 2f, depth, depth + 0.15f, lintel + 1.2f, height - 1f, glass);
            Block(b, -w, w, 0.9f, 1.2f, 0.4f, lintel - 0.5f, glass);
            foreach (float s in new[] { -1f, 1f }) Block(b, s * (w - 2f) - 2f, s * (w - 2f) + 2f, 0f, depth, 0f, lintel - 0.5f, strip ? glass : body);
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(-w + 5.5f, w - 5.5f, i / 3f);
                Block(b, x - 0.45f, x + 0.45f, depth - 1f, depth, 0f, lintel - 0.5f, frame);
            }
            for (int i = 0; i < 3; i++) Block(b, -w + 3f, w - 3f, 0f, depth + 2.4f - i * 0.8f, i * 0.2f, (i + 1) * 0.2f, Shade(Slab, 1f + i * 0.04f));
            b.Transform = Matrix4x4.identity;
        }

        /// <summary>Hipped roof for any outline: the eave line is moved inwards and raised.</summary>
        void AddInsetRoof(ColorMeshBuilder b, List<Vector2> ring, float eave, float inset, float rise, Color color)
        {
            List<Vector2> inner = Grow(ring, -inset * metersToMm);
            for (int i = 0; i < ring.Count; i++)
            {
                int j = (i + 1) % ring.Count;
                Vector3 At(Vector2 p, float h) => new Vector3(p.x, p.y, ZAt(h));
                b.AddQuad(At(inner[i], eave + rise), At(inner[j], eave + rise), At(ring[j], eave), At(ring[i], eave), color);
            }
            b.AddFlat(inner, null, ZAt(eave + rise), color);
        }

        void AddRoofedHall(ColorMeshBuilder b, CampusData.Building building)
        {
            bool dorm = building.style == "dorm";
            Walls(b, building, dorm ? Hex(0xF0EEE8) : CleanWhite, dorm ? 3f : 4f, dorm ? 3.6f : 6f, dorm ? 1.7f : 4.6f, DarkGlass);
            if (!dorm) b.AddWalls(Grow(Scaled(building), 0.15f * metersToMm), ZAt(building.height), ZAt(building.height - 1f), Brick);
            List<Vector2> ring = building.ToList();
            Bounds(ring, out Vector2 min, out Vector2 max);
            float narrow = Mathf.Min(max.x - min.x, max.y - min.y);
            Color roof = dorm ? Hex(0xE4E4E0) : Hex(0xC08672);
            AddInsetRoof(b, Grow(Scaled(building), 0.6f * metersToMm), building.height, dorm ? Mathf.Min(6.5f, narrow * 0.42f) : ring.Count > 4 ? 1.2f : 9f, dorm ? 2.2f : 1.6f, roof);
            if (dorm) return;
            // Dark roof light and vent slots of the sports halls.
            Vector2 c = (min + max) / 2f;
            float top = building.height + 1.6f;
            Box(b, c.x - 4f, c.y - 6f, c.x + 6f, c.y + 4f, top, top + 0.3f, Hex(0x6E655F));
            for (int i = -2; i <= 2; i++) Box(b, c.x + i * 5f - 1.6f, max.y - 13f, c.x + i * 5f + 1.6f, max.y - 12f, top, top + 0.25f, Hex(0x8D5F52));
        }

        /// <summary>Flat-roofed wing along the footpath, glazed towards the plaza.</summary>
        void AddAmphiWing(ColorMeshBuilder b, CampusData.Building building)
        {
            float h = building.height;
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            b.AddWalls(Scaled(building), ZAt(h), groundZMm, Hex(0x9A6B45));
            foreach (List<Vector2> ring in Rings(building)) b.AddWindows(ring, ZAt(h), groundZMm, h * metersToMm * heightExaggeration, 4f * metersToMm, 3.4f * metersToMm, 0.12f * metersToMm, Hex(0xD6D0C4), DarkGlass);
            Box(b, min.x - 1.2f, min.y - 1.2f, max.x + 1.2f, max.y + 1.2f, h, h + 0.6f, Hex(0xDEDBD2));
            for (float x = min.x + 6f; x < max.x - 4f; x += 9f) Box(b, x, min.y + 3.5f, x + 5f, max.y - 3.5f, h + 0.6f, h + 1.1f, Hex(0x6B8792));
        }

        /// <summary>Seat rows facing the pitch (east) below a striped canopy.</summary>
        void AddGrandstand(ColorMeshBuilder b, CampusData.Building building)
        {
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            const int rows = 8;
            float step = (max.x - min.x) / rows;
            for (int i = 0; i < rows; i++)
                Box(b, min.x + i * step, min.y, min.x + (i + 1) * step, max.y, 0f, 0.6f + (rows - 1 - i) * 0.55f, i % 2 == 0 ? Hex(0xB7B3AA) : Hex(0x3D6FA6));
            float w = (max.x - min.x) * 0.62f;
            int n = Mathf.RoundToInt((max.y - min.y) / 3f);
            for (int i = 0; i < n; i++)
            {
                float y = Mathf.Lerp(min.y, max.y, i / (float)n), d = (max.y - min.y) / n;
                Box(b, min.x - 1f, y, min.x + w, y + d, 7.4f, 7.7f, i % 3 == 2 ? Hex(0xB9B3A8) : Hex(0xA0564A));
                if (i % 4 == 0) Box(b, min.x - 0.6f, y, min.x - 0.2f, y + 0.4f, 0f, 7.4f, Metal);
            }
        }

        // ---------------------------------------------------------------- Solar car parks

        /// <summary>Tilted solar panels on steel posts above one row of bays; without a lot outline the whole row is covered.</summary>
        void AddSolarRow(ColorMeshBuilder b, List<Vector2> lot, System.Func<float, float, Vector2> at, float length, float row)
        {
            const float piece = 2.6f, low = 2.9f, high = 3.6f;
            Vector3 P(float along, float across, float h) { Vector2 p = at(along, across); return new Vector3(p.x * metersToMm, p.y * metersToMm, ZAt(h)); }
            int bay = 0;
            for (float d = 1f; d + piece < length; d += piece, bay++)
            {
                // Same test as for the painted bays, so every bay gets a roof.
                Vector2 c = at(d + piece / 2f, row + 2.5f);
                if (InBuilding(c, 3f) || lot != null && (!CampusData.Contains(lot, c) || NearRing(lot, c, 1.6f))) continue;
                float r0 = row + 0.1f, r1 = row + 4.4f;
                float H(float r) => Mathf.Lerp(low, high, (r - r0) / (r1 - r0));
                void Sheet(float a0, float a1, float q0, float q1, float lift, Color color) =>
                    Face(b, Vector3.back, color, P(a0, q0, H(q0) + lift), P(a1, q0, H(q0) + lift), P(a1, q1, H(q1) + lift), P(a0, q1, H(q1) + lift));
                Sheet(d, d + piece, r0, r1, 0f, Hex(0xB9C2C9));
                // 2 x 2 dark modules, each with a fine cell line.
                for (int i = 0; i < 2; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        float a = d + piece * i / 2f + 0.07f, q = Mathf.Lerp(r0, r1, k / 2f) + 0.08f, qe = q + (r1 - r0) / 2f - 0.16f;
                        Sheet(a, a + piece / 2f - 0.14f, q, qe, 0.05f, Shade(Hex(0x1C3558), Range(0.9f, 1.15f)));
                        Sheet(a, a + piece / 2f - 0.14f, (q + qe) / 2f - 0.04f, (q + qe) / 2f + 0.04f, 0.08f, Hex(0x47658C));
                    }
                if (bay % 2 == 1) continue;
                Vector2 foot = at(d + 0.2f, row + 2.4f);
                Box(b, foot.x - 0.15f, foot.y - 0.15f, foot.x + 0.15f, foot.y + 0.15f, 0f, 3.1f, Metal);
            }
        }

        bool InBuilding(Vector2 p, float margin) => _data.buildings.Any(x =>
        {
            List<Vector2> ring = x.ToList();
            return (ring[0] - p).sqrMagnitude < 40000f && (CampusData.Contains(ring, p) || NearRing(ring, p, margin));
        });

        /// <summary>South of the railway all campus car parks have solar roofs except the one beside the station; in the north only the marked ones.</summary>
        bool HasSolarRoof(Vector2 p)
        {
            bool In(string kind) => Details(kind).Any(area => CampusData.Contains(area, p));
            return In("campus") && (p.y < _data.rails[0].points[1] ? !In("nosolar") : In("solar"));
        }

        // ---------------------------------------------------------------- Café and shop square

        /// <summary>One long low hall: the café with its turquoise sign in the north, the shop with its red sign in the south.</summary>
        void AddShop(ColorMeshBuilder b, CampusData.Building building)
        {
            bool cafe = building.style == "cafe";
            float h = building.height;
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            Color wall = cafe ? Hex(0x86665D) : Hex(0xA3A6A5);
            Box(b, min.x, min.y, max.x, max.y, 0f, h, wall);
            Box(b, min.x + 0.5f, min.y, max.x + 0.2f, max.y, h, h + 0.3f, Hex(0xE8E7E2));
            for (float y = min.y + 1f; y < max.y; y += 2f) Box(b, min.x + 0.6f, y, max.x, y + 0.2f, h + 0.3f, h + 0.42f, Hex(0xC9CBCB));
            for (int i = 0; i < 4; i++) Box(b, max.x - 5f, min.y + 3f + i * 3.6f, max.x - 3f, min.y + 5f + i * 3.6f, h + 0.3f, h + 1.5f, Hex(0xB4B9BB));

            // Glass front with dark steel frames, facing the library (west); the café is glazed in the north as well.
            AddPanels(b, new Vector2(min.x, max.y), new Vector2(min.x, min.y), 0.3f, 3.3f, 4.8f, 4.2f, Anthracite, cafe ? Hex(0x9A6A35) : Hex(0xAFC4C9));
            AddLitWindows(b, min, max, cafe);
            if (cafe) AddPanels(b, new Vector2(max.x, max.y), new Vector2(min.x, max.y), 0.3f, 3.3f, 4.8f, 4.2f, Anthracite, Hex(0x6B4B2C));

            // The sign leans back a little, so that it can be read from above.
            float half = Mathf.Min((max.y - min.y) / 2f - 1.5f, cafe ? 8.5f : 6f), mid = (min.y + max.y) / 2f, m = metersToMm;
            Vector3 low = new Vector3((min.x - 1.8f) * m, 0f, ZAt(3.6f)), top = new Vector3((min.x + 0.6f) * m, 0f, ZAt(h + 1.2f));
            // Seen from the west, north is on the left.
            Vector3 n = Vector3.up * (mid + half) * m, s = Vector3.up * (mid - half) * m;
            AddSign(cafe ? Sign.Cafe : Sign.Market, top + n, top + s, low + s, low + n);
            Box(b, min.x + 0.65f, mid - half, min.x + 1.1f, mid + half, h, h + 1.2f, cafe ? Hex(0x0F6E8A) : Hex(0x8E9291));

            if (cafe)
            {
                // Corrugated brown band below the sign.
                Box(b, min.x - 2.1f, min.y, min.x, max.y, 3.2f, 3.6f, Hex(0x86615A));
                for (float y = min.y + 0.3f; y < max.y; y += 0.6f) Box(b, min.x - 2.2f, y, min.x - 2.1f, y + 0.25f, 3.2f, 3.6f, Hex(0x6F4E48));
            }
            else
                // Pennants above the forecourt.
                for (int k = 0; k < 5; k++)
                {
                    Vector3 from = P3(new Vector2(min.x - 1f, min.y + 2f + k * 4f), h), to = P3(new Vector2(min.x - 13f, min.y + 4f + k * 3.4f), 4.6f);
                    Rod(b, from, to, 0.08f * metersToMm, Anthracite);
                    for (int i = 1; i < 11; i++)
                    {
                        Vector3 c = Vector3.Lerp(from, to, i / 11f), d = Vector3.right * (0.35f * metersToMm), low2 = c + Vector3.forward * (0.9f * metersToMm) + Vector3.down * (0.5f * metersToMm);
                        Face(b, Vector3.back, i % 2 == 0 ? Hex(0xB02A35) : Hex(0xC9CBC8), c - d, c + d, low2);
                        Face(b, Vector3.forward, i % 2 == 0 ? Hex(0xB02A35) : Hex(0xC9CBC8), c - d, c + d, low2);
                    }
                }
            if (cafe) BuildCafeTerrace(b, min, max);
            else BuildShopFront(b, min, max);
        }

        void Person(ColorMeshBuilder b, Vector2 p, float facing, bool seated, float size = 2f)
        {
            // Seated people are lowered, so that only the upper body shows above chair and table.
            float lift = seated ? 0.35f * size : 0f;
            b.Transform = Matrix4x4.TRS(new Vector3(p.x * metersToMm, p.y * metersToMm, groundZMm - 1.2f + lift * metersToMm), Quaternion.Euler(0f, 0f, facing), Vector3.one * (metersToMm * size));
            AddPerson(b, ShirtColors[_rng.Next(ShirtColors.Length)]);
            b.Transform = Matrix4x4.identity;
        }

        void CafeTable(ColorMeshBuilder b, Vector2 p, int guests)
        {
            Box(b, p.x - 0.9f, p.y - 0.9f, p.x + 0.9f, p.y + 0.9f, 1f, 1.12f, Hex(0x4A3527));
            Box(b, p.x - 0.12f, p.y - 0.12f, p.x + 0.12f, p.y + 0.12f, 0f, 1f, Anthracite);
            Box(b, p.x - 0.5f, p.y - 0.2f, p.x - 0.2f, p.y + 0.1f, 1.12f, 1.35f, White); // cups
            Box(b, p.x + 0.2f, p.y + 0.2f, p.x + 0.5f, p.y + 0.5f, 1.12f, 1.35f, Turquoise);
            for (int i = 0; i < 4; i++)
            {
                Vector2 q = p + Polar(i / 4f, 1.75f);
                Box(b, q.x - 0.5f, q.y - 0.5f, q.x + 0.5f, q.y + 0.5f, 0.45f, 0.6f, Hex(0xE4DCC6));
                if (i < guests) Person(b, q, i * 90f + 90f, true, 1.7f);
            }
        }

        void Umbrella(ColorMeshBuilder b, Vector2 p, float half, Color? cloth = null)
        {
            Box(b, p.x - 0.12f, p.y - 0.12f, p.x + 0.12f, p.y + 0.12f, 0f, 3.6f, Anthracite);
            Vector3 At(float x, float y, float h) => new Vector3((p.x + x) * metersToMm, (p.y + y) * metersToMm, ZAt(h));
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = Polar(i / 4f + 0.125f, half * 1.414f), c = Polar((i + 1) / 4f + 0.125f, half * 1.414f);
                b.AddTriangle(At(0, 0, 4f), At(c.x, c.y, 2.9f), At(a.x, a.y, 2.9f), Shade(cloth ?? Turquoise, 0.92f + 0.07f * i));
                Vector2 dir = (c - a).normalized * 0.12f;
                b.AddTriangle(At(0, 0, 4.05f), At(a.x + dir.x, a.y + dir.y, 2.96f), At(a.x - dir.x, a.y - dir.y, 2.96f), Hex(0xBFE6E2));
            }
            Box(b, p.x - 0.45f, p.y - 0.45f, p.x + 0.45f, p.y + 0.45f, 3.9f, 4.2f, Hex(0xF2C534)); // sun emblem on top
        }

        void BuildCafeTerrace(ColorMeshBuilder b, Vector2 min, Vector2 max)
        {
            // Umbrellas along the front and round the northern corner, tables under and between them.
            float x0 = min.x - 4.2f, x1 = min.x - 10.6f, yTop = max.y - 1f;
            for (int i = 0; i < 4; i++)
            {
                float y = yTop - i * 5.6f;
                Umbrella(b, new Vector2(x0, y - 1.5f), 2.1f);
                CafeTable(b, new Vector2(x0, y - 1.5f), 4);
                CafeTable(b, new Vector2(x1, y + 0.8f), 1 + i % 3);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = min.x + 2.5f + i * 6.4f;
                Umbrella(b, new Vector2(x, max.y + 4.2f), 2.1f);
                CafeTable(b, new Vector2(x, max.y + 4.2f), 4);
                if (i < 2) CafeTable(b, new Vector2(x + 3.2f, max.y + 6.6f), 2 + i);
            }

            // Festoon lights between posts round the terrace.
            Vector2[] posts = { new Vector2(min.x - 13f, min.y + 1f), new Vector2(min.x - 13f, max.y - 4f), new Vector2(min.x - 13f, max.y + 8f), new Vector2(min.x + 1f, max.y + 8f), new Vector2(max.x + 1f, max.y + 8f) };
            for (int i = 0; i < posts.Length; i++)
            {
                Box(b, posts[i].x - 0.15f, posts[i].y - 0.15f, posts[i].x + 0.15f, posts[i].y + 0.15f, 0f, 4.4f, Anthracite);
                if (i == 0) continue;
                float length = Vector2.Distance(posts[i - 1], posts[i]);
                for (float d = 0.8f; d < length; d += 1.6f)
                {
                    Vector2 p = Vector2.Lerp(posts[i - 1], posts[i], d / length);
                    float h = 4.3f - 1.2f * Mathf.Sin(Mathf.PI * d / length);
                    Box(b, p.x - 0.22f, p.y - 0.22f, p.x + 0.22f, p.y + 0.22f, h - 0.2f, h, Hex(0xFFE3A0));
                }
            }

            // Hedge towards the road with a gap at the crossing.
            for (float y = min.y; y < max.y + 8f; y += 3.2f)
                if (Mathf.Abs(y - (max.y - 6f)) > 3f) Box(b, min.x - 14.4f, y, min.x - 13.4f, y + 2.6f, 0f, 0.9f, Hex(0x4F7A36));

            // Lawn north of the café: beanbags and picnic blankets with groups of friends.
            Color[] bags = { Turquoise, Hex(0xE0A32E), Hex(0xD0573F), Hex(0x6D4C91), Hex(0x3F78B5) };
            for (int g = 0; g < 4; g++)
            {
                var c = new Vector2(min.x - 7f + g * 9f, max.y + 16f + (g % 2) * 7f);
                if (g % 2 == 0) Box(b, c.x - 2.2f, c.y - 1.8f, c.x + 2.2f, c.y + 1.8f, 0f, 0.12f, g == 0 ? Hex(0xC4513F) : Hex(0xE8DDBE));
                int people = 4 + g % 2;
                for (int i = 0; i < people; i++)
                {
                    Vector2 q = c + Polar(i / (float)people, 2.9f);
                    if (g % 2 == 1) b.AddEllipsoid(new Vector3(q.x * metersToMm, q.y * metersToMm, ZAt(0.4f)), new Vector3(1.1f, 1.1f, 0.9f) * metersToMm, 9, 5, bags[(i + g) % bags.Length]);
                    Person(b, q, i * 360f / people + 90f, true);
                }
            }
            // People chatting and queuing at the door.
            for (int i = 0; i < 5; i++) Person(b, new Vector2(min.x - Range(6.5f, 8.5f), Range(min.y + 1f, max.y + 6f)), Range(0f, 360f), false);
        }

        void BuildShopFront(ColorMeshBuilder b, Vector2 min, Vector2 max)
        {
            // Nested trolleys, fruit crates and a delivery van.
            for (int i = 0; i < 6; i++) Box(b, min.x - 2.2f, min.y + 2f + i * 0.7f, min.x - 1.1f, min.y + 2.5f + i * 0.7f, 0.3f, 1.1f, i % 2 == 0 ? Hex(0xC9CED2) : Hex(0xD62026));
            Color[] fruit = { Hex(0xE07B28), Hex(0xC93A2E), Hex(0x6FA03A), Hex(0xE8C53A) };
            for (int i = 0; i < 4; i++) Box(b, min.x - 1.9f, max.y - 3f - i * 1.5f, min.x - 0.8f, max.y - 1.8f - i * 1.5f, 0f, 0.9f, fruit[i]);
            Box(b, min.x - 12f, min.y - 8f, min.x - 9.4f, min.y - 2.4f, 0.4f, 3f, Hex(0xF2F2F0));
            Box(b, min.x - 12f, min.y - 2.4f, min.x - 9.4f, min.y - 0.4f, 0.4f, 2.4f, Hex(0xD62026));
            Box(b, min.x - 11.9f, min.y - 1.4f, min.x - 9.5f, min.y - 0.3f, 1.4f, 2.2f, DarkGlass);
            for (int i = 0; i < 7; i++)
            {
                var p = new Vector2(min.x - Range(1.5f, 8f), Range(min.y + 6f, max.y));
                Person(b, p, Range(0f, 360f), false);
                Box(b, p.x + 0.8f, p.y - 0.3f, p.x + 1.3f, p.y + 0.3f, 0f, 0.8f, i % 2 == 0 ? Hex(0xF4F4F2) : Hex(0xD62026)); // shopping bag
            }
            foreach (float y in new[] { min.y + 3f, max.y })
                b.AddFoliage(new Vector3((min.x - 13f) * metersToMm, y * metersToMm, ZAt(1.2f)), new Vector3(1.3f, 1.3f, 2.4f) * metersToMm, 9, 6, Hex(0x7E8A3A), _rng);
        }

        /// <summary>Students walking between the library, the café and the shop.</summary>
        void BuildSocialWalkers(Mesh[] peopleMeshes)
        {
            CampusData.Building Find(string style) => _data.buildings.First(x => x.style == style);
            Bounds(Find("library").ToList(), out _, out Vector2 lib);
            Bounds(Find("cafe").ToList(), out Vector2 cafeMin, out Vector2 cafeMax);
            Bounds(Find("market").ToList(), out Vector2 shop, out _);
            float front = cafeMin.x - 7.6f, road = (lib.x + cafeMin.x) / 2f - 4f, cross = cafeMax.y - 6f;
            var net = new PathNetwork();
            Vector2 door = new Vector2(lib.x + 4f, lib.y - 6f), square = new Vector2(front, cross), shopDoor = new Vector2(front, shop.y + 12f), corner = new Vector2(front, cafeMax.y + 4f), plaza = new Vector2(lib.x + 8f, lib.y + 14f), kerb = new Vector2(road, cross);
            foreach (var line in new[] { new[] { door, kerb, square }, new[] { square, shopDoor }, new[] { square, corner }, new[] { corner, new Vector2(cafeMax.x + 4f, cafeMax.y + 3f) }, new[] { door, plaza }, new[] { plaza, new Vector2(lib.x - 6f, lib.y + 16f) } })
                net.Add(line.ToList(), false);
            var walkers = new GameObject("CafeWalkers").AddComponent<CampusTraffic>();
            walkers.transform.SetParent(transform, false);
            walkers.Init(net, metersToMm, groundZMm - 1.2f, 0.9f);
            walkers.Spawn(Enumerable.Range(0, 34).Select(i =>
            {
                GameObject student = MeshObject("Student", peopleMeshes[i % peopleMeshes.Length], walkers.transform);
                student.transform.localScale *= 2f / peopleSize; // same size as the guests
                return student;
            }).ToList(), 1.5f * timeLapse, 0.35f, 10f, _rng);
        }

        /// <summary>Blue cycle lane and yellow-white kerb stones along the campus roads.</summary>
        void BuildCycleLanes(ColorMeshBuilder b)
        {
            foreach (CampusData.Road road in _data.roads)
            {
                List<Vector2> line = road.ToList();
                Vector2 c = line[line.Count / 2];
                if (road.width < 6f || road.width > 7f || road.kind == "parking" || Mathf.Abs(c.x) > 360f || c.y < -350f || c.y > 70f) continue;
                b.AddRibbon(Offset(line.Select(p => p * metersToMm).ToList(), (road.width / 2f - 0.8f) * metersToMm), 1.1f * metersToMm, groundZMm - 1.2f, 0f, Hex(0x4577B4));
                foreach (float s in new[] { -1f, 1f })
                    for (int i = 1; i < line.Count; i++)
                    {
                        float length = Vector2.Distance(line[i - 1], line[i]);
                        Vector2 dir = (line[i] - line[i - 1]) / Mathf.Max(length, 0.01f), side = new Vector2(-dir.y, dir.x) * (s * (road.width / 2f + 0.25f));
                        for (float d = 0f; d + 2f < length; d += 4f) Line(b, line[i - 1] + dir * d + side, line[i - 1] + dir * (d + 2f) + side, 0.45f, 1.02f, Hex(0xDDB23C));
                    }
            }
        }

        void BuildRoofBoxes(ColorMeshBuilder b)
        {
            foreach (List<Vector2> box in Details("roofbox"))
            {
                Vector2 c = (box[0] + box[1]) / 2f;
                float roof = _data.buildings.Where(x => CampusData.Contains(x.ToList(), c)).Select(x => x.height).DefaultIfEmpty(0f).Max();
                Box(b, box[0].x, box[0].y, box[1].x, box[1].y, roof, roof + 2.4f, Hex(0xE2E0DA));
                Box(b, box[0].x + 0.6f, box[0].y + 0.6f, box[1].x - 0.6f, box[1].y - 0.6f, roof + 2.4f, roof + 2.45f, Hex(0xA9A69D));
            }
        }
    }
}
