using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FishTank
{
    /// <summary>GTÜ Teknopark at the western edge: avenue with wooden office cabins, hangar, entrance building, workshops, solar field.</summary>
    public partial class CampusWorldBuilder
    {
        static readonly Color CabinWood = Hex(0x96623C), CabinRoof = Hex(0x4B5654), PavilionRoof = Hex(0x3F6B5A);

        bool AddTechnoparkBuilding(ColorMeshBuilder b, CampusData.Building building)
        {
            Bounds(building.ToList(), out Vector2 min, out Vector2 max);
            float h = building.height;
            switch (building.style)
            {
                case "cabin":
                    GableHouse(b, min, max, true, h, 1.7f, CabinWood, White, CabinRoof);
                    CabinWindows(b, min, max);
                    // Paved path from the door to the footpath along the avenue.
                    Line(b, new Vector2(max.x, (min.y + max.y) / 2f), new Vector2(max.x + 5f, (min.y + max.y) / 2f), 1.6f, 0.95f, Hex(0xBE9385));
                    return true;
                case "pavilion":
                    Box(b, min.x, min.y, max.x, max.y, 0f, h, CabinWood);
                    CabinWindows(b, min, max);
                    AddInsetRoof(b, Grow(Scaled(building), 1f * metersToMm), h, 4.4f, 1.9f, PavilionRoof);
                    return true;
                case "techhall":
                    GableHouse(b, min, max, false, h, 1.6f, CleanWhite, CleanWhite, Hex(0xE4E6E5));
                    BrickBase(b, min, max);
                    // Roller door with a dark company sign facing the avenue.
                    Box(b, min.x + 2.6f, min.y - 0.12f, max.x - 2.6f, min.y, 0f, 3.6f, Hex(0x9BA2A6));
                    for (float z = 0.6f; z < 3.5f; z += 0.6f) Box(b, min.x + 2.6f, min.y - 0.18f, max.x - 2.6f, min.y, z, z + 0.08f, Hex(0x7E868B));
                    Box(b, min.x + 3f, min.y - 0.25f, max.x - 3f, min.y, 3.9f, 4.9f, Hex(0x23272B));
                    for (float y = min.y + 3f; y < max.y - 2f; y += 4f) Box(b, max.x, y, max.x + 0.12f, y + 2f, 1.8f, 3f, DarkGlass);
                    return true;
                case "techtower":
                    AddEntranceBuilding(b, min, max, h);
                    return true;
                case "techrow":
                    GableHouse(b, min, max, max.x - min.x > max.y - min.y, h, 1.3f, CleanWhite, CleanWhite, Hex(0x555C5C));
                    BrickBase(b, min, max);
                    if (max.x - min.x > max.y - min.y) return true;
                    for (float y = min.y + 3f; y < max.y - 2f; y += 5f)
                    {
                        bool door = Mathf.RoundToInt((y - min.y) / 5f) % 3 == 1;
                        foreach (float x in new[] { min.x - 0.14f, max.x })
                        {
                            Box(b, x - 0.03f, y - 1.6f, x + 0.17f, y + 1.6f, door ? 0f : 1.3f, 3f, White);
                            Box(b, x - 0.06f, y - 1.4f, x + 0.2f, y + 1.4f, door ? 0f : 1.5f, 2.8f, Hex(0x4A6070));
                        }
                    }
                    return true;
                default: return AddNorthBuilding(b, building);
            }
        }

        /// <summary>Box with a gable roof; the ridge runs along x or y and the roof overhangs all sides.</summary>
        void GableHouse(ColorMeshBuilder b, Vector2 min, Vector2 max, bool ridgeX, float eave, float rise, Color wall, Color gable, Color roof)
        {
            const float over = 0.7f;
            Box(b, min.x, min.y, max.x, max.y, 0f, eave, wall);
            Vector2 mid = (min + max) / 2f;
            float half = (ridgeX ? max.y - min.y : max.x - min.x) / 2f, length = (ridgeX ? max.x - min.x : max.y - min.y) / 2f;
            // Local axes: s along the ridge, t across it.
            Vector3 At(float s, float t, float h) { Vector2 p = mid + (ridgeX ? new Vector2(s, t) : new Vector2(t, s)); return new Vector3(p.x * metersToMm, p.y * metersToMm, ZAt(h)); }
            float slope = rise / half, low = eave - slope * over;
            foreach (float e in new[] { -1f, 1f })
            {
                Vector3 outward = ridgeX ? Vector3.right * e : Vector3.up * e;
                Face(b, outward, gable, At(e * length, -half, eave), At(e * length, half, eave), At(e * length, 0f, eave + rise));
                float s = e * (length + over);
                // White barge boards.
                foreach (float t in new[] { -1f, 1f })
                    Face(b, outward, White, At(s, 0f, eave + rise + 0.1f), At(s, t * (half + over), low + 0.1f), At(s, t * (half + over), low - 0.25f), At(s, 0f, eave + rise - 0.25f));
                Face(b, Vector3.back, roof, At(-length - over, 0f, eave + rise + 0.1f), At(length + over, 0f, eave + rise + 0.1f), At(length + over, e * (half + over), low + 0.1f), At(-length - over, e * (half + over), low + 0.1f));
                // Tile courses.
                for (float t = 0.9f; t < half + over; t += 1.1f)
                {
                    float h = eave + rise - slope * t + 0.16f;
                    Face(b, Vector3.back, Shade(roof, 0.8f), At(-length - over, e * t, h), At(length + over, e * t, h), At(length + over, e * (t + 0.16f), h - slope * 0.16f), At(-length - over, e * (t + 0.16f), h - slope * 0.16f));
                }
            }
        }

        void BrickBase(ColorMeshBuilder b, Vector2 min, Vector2 max) => Box(b, min.x - 0.06f, min.y - 0.06f, max.x + 0.06f, max.y + 0.06f, 0f, 1.1f, Hex(0x9C5F47));

        /// <summary>Continuous window band with wooden posts, and a door towards the avenue.</summary>
        void CabinWindows(ColorMeshBuilder b, Vector2 min, Vector2 max)
        {
            Box(b, min.x - 0.05f, min.y - 0.05f, max.x + 0.05f, max.y + 0.05f, 1.1f, 2.4f, Hex(0x8FA5AC));
            const int posts = 4;
            for (int i = 0; i <= posts; i++)
            {
                float x = Mathf.Lerp(min.x, max.x, i / (float)posts), y = Mathf.Lerp(min.y, max.y, i / (float)posts);
                foreach (float s in new[] { min.y, max.y }) Box(b, x - 0.14f, s - 0.14f, x + 0.14f, s + 0.14f, 0f, 2.6f, Shade(CabinWood, 0.75f));
                foreach (float s in new[] { min.x, max.x }) Box(b, s - 0.14f, y - 0.14f, s + 0.14f, y + 0.14f, 0f, 2.6f, Shade(CabinWood, 0.75f));
            }
            float c = (min.y + max.y) / 2f;
            Box(b, max.x, c - 0.6f, max.x + 0.16f, c + 0.6f, 0f, 2.4f, Shade(CabinWood, 0.55f));
        }

        /// <summary>White two-storey building at the head of the avenue, with wooden balconies, brick base and a small tower.</summary>
        void AddEntranceBuilding(ColorMeshBuilder b, Vector2 min, Vector2 max, float h)
        {
            float mid = (min.x + max.x) / 2f;
            Box(b, min.x, min.y, max.x, max.y, 0f, h, CleanWhite);
            Box(b, max.x - 4.6f, min.y + 2f, max.x, max.y, h, h + 2.4f, CleanWhite);
            Box(b, min.x - 0.15f, min.y - 0.15f, max.x + 0.15f, max.y + 0.15f, h, h + 0.25f, Hex(0xC9C6BD));
            BrickBase(b, min, max);
            foreach (float z in new[] { 3.4f, 6.2f }) Box(b, mid - 2.4f, min.y - 1.3f, mid + 2.4f, min.y, z, z + 0.4f, CabinWood);
            foreach (float x in new[] { min.x + 1f, mid - 1.2f, max.x - 3f }) Box(b, x, min.y - 0.12f, x + 2.2f, min.y, 4.3f, 5.9f, DarkGlass);
            Box(b, mid - 1.3f, min.y - 0.14f, mid + 1.3f, min.y, 0f, 2.6f, DarkGlass);
            for (float y = min.y + 1.5f; y < max.y - 2f; y += 3.2f)
                foreach (float x in new[] { min.x - 0.12f, max.x }) Box(b, x, y, x + 0.12f, y + 1.8f, 4.3f, 5.9f, DarkGlass);
            // Name board on the parapet, leaning back towards the viewer.
            Vector3 At(float x, float y, float z) => new Vector3(x * metersToMm, y * metersToMm, ZAt(z));
            AddSign(Sign.Technopark, At(min.x - 1f, min.y + 1.6f, h + 1.7f), At(max.x + 1f, min.y + 1.6f, h + 1.7f), At(max.x + 1f, min.y - 0.6f, h + 0.3f), At(min.x - 1f, min.y - 0.6f, h + 0.3f));
        }

        void BuildTechnopark(ColorMeshBuilder b)
        {
            foreach (List<Vector2> strip in Details("avenue"))
            {
                Bounds(strip, out Vector2 min, out Vector2 max);
                float x = (min.x + max.x) / 2f;
                Line(b, new Vector2(x, min.y), new Vector2(x, max.y), max.x - min.x, 1.3f, Hex(0x6A6866));
                for (float y = min.y + 3f; y < max.y - 3f; y += 6f) Line(b, new Vector2(x, y), new Vector2(x, y + 3f), 0.4f, 1.36f, White);
                for (float y = min.y; y < max.y - 2f; y += 2f)
                    foreach (float e in new[] { min.x - 0.2f, max.x + 0.2f })
                        Box(b, e - 0.2f, y, e + 0.2f, y + 2f, 0f, 0.35f, Mathf.RoundToInt((y - min.y) / 2f) % 2 == 0 ? Hex(0xE3B43A) : White);
                // Company flags and employees along the avenue.
                Color[] flags = { White, Hex(0x1F3E7A), Hex(0xD23B2F), Hex(0xE3B43A) };
                for (int i = 0; i < 12; i++)
                {
                    float y = Mathf.Lerp(min.y + 20f, max.y - 25f, i / 11f);
                    Box(b, min.x - 3f, y, min.x - 2.85f, y + 0.15f, 0f, 4.2f, Metal);
                    Box(b, min.x - 2.85f, y, min.x - 1.9f, y + 0.1f, 1.6f, 4.1f, flags[i % 4]);
                }
                for (int i = 0; i < 16; i++) Person(b, new Vector2(min.x - Range(4f, 7f), Range(min.y + 5f, max.y - 5f)), Range(0f, 360f), false, 2.2f);
            }

            // Cars standing next to the service roads: each pair of points is one row.
            foreach (List<Vector2> row in Details("carrow"))
            {
                float length = Vector2.Distance(row[0], row[1]);
                for (float d = 0f; d < length; d += 3.1f)
                {
                    if (Range(0f, 1f) < 0.5f) continue;
                    Vector2 p = Vector2.Lerp(row[0], row[1], d / length);
                    b.Transform = Matrix4x4.TRS(new Vector3(p.x * metersToMm, p.y * metersToMm, groundZMm - 1.1f), Quaternion.Euler(0f, 0f, Range(-3f, 3f)), Vector3.one * metersToMm);
                    AddCar(b, CarColors[_rng.Next(CarColors.Length)]);
                    b.Transform = Matrix4x4.identity;
                }
            }

            foreach (List<Vector2> row in Details("solarfield")) AddFieldRow(b, row[0], row[1]);
        }

        /// <summary>Ground-mounted solar panels, tilted to the south.</summary>
        void AddFieldRow(ColorMeshBuilder b, Vector2 from, Vector2 to)
        {
            const float piece = 4f, half = 1.7f, low = 0.7f, high = 2.1f;
            float length = Vector2.Distance(from, to);
            Vector2 dir = (to - from) / length, north = new Vector2(-dir.y, dir.x);
            Vector3 At(float d, float t) { Vector2 p = from + dir * d + north * (t * half); return new Vector3(p.x * metersToMm, p.y * metersToMm, ZAt(Mathf.Lerp(low, high, (t + 1f) / 2f))); }
            Vector3 lift = Vector3.back * 0.1f;
            for (float d = 0f; d + piece <= length; d += piece)
            {
                Face(b, Vector3.back, Hex(0xAEB8C0), At(d, -1f), At(d + piece, -1f), At(d + piece, 1f), At(d, 1f));
                for (int i = 0; i < 2; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        float d0 = d + i * piece / 2f + 0.08f, d1 = d0 + piece / 2f - 0.16f, t0 = -1f + k + 0.05f, t1 = t0 + 0.9f;
                        Face(b, Vector3.back, Shade(Hex(0x26364F), Range(0.9f, 1.15f)), At(d0, t0) + lift, At(d1, t0) + lift, At(d1, t1) + lift, At(d0, t1) + lift);
                    }
                Vector2 foot = from + dir * (d + 0.3f) + north * 0.8f;
                Box(b, foot.x - 0.12f, foot.y - 0.12f, foot.x + 0.12f, foot.y + 0.12f, 0f, 1.7f, Metal);
            }
        }
    }
}
