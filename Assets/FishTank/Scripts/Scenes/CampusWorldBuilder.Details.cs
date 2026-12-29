using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>The small things: plazas, car parks, stream, zebra crossings, street lamps, roof windows, sports fields.</summary>
    public partial class CampusWorldBuilder
    {
        static readonly Color Cream = Hex(0xE6DCC3), Brick = Hex(0x9C4A38), DarkGlass = Hex(0x27333D), White = Hex(0xE9E7E0), Metal = Hex(0x8C8F91);

        IEnumerable<List<Vector2>> Details(string kind) => _data.details.Where(d => d.kind == kind).Select(d => d.ToList());

        /// <summary>Box given in metres; heights above the ground are exaggerated like the buildings.</summary>
        void Box(ColorMeshBuilder b, float x0, float y0, float x1, float y1, float low, float high, Color color) =>
            b.AddBox(new Vector3(x0 * metersToMm, y0 * metersToMm, ZAt(high)), new Vector3(x1 * metersToMm, y1 * metersToMm, ZAt(low)), color);

        void Line(ColorMeshBuilder b, Vector2 p, Vector2 q, float width, float lift, Color color) =>
            b.AddRibbon(new List<Vector2> { p * metersToMm, q * metersToMm }, width * metersToMm, groundZMm - lift, 0f, color);

        void BuildDetails()
        {
            var flat = new ColorMeshBuilder();
            BuildStream(flat);
            BuildPlazas(flat);
            BuildParking(flat);
            BuildCycleLanes(flat);
            BuildCrossings(flat);
            BuildPitches(flat);
            flat.ToObject("GroundDetails", transform, solidMaterial, ShadowCastingMode.Off);

            var solid = new ColorMeshBuilder();
            BuildRoofWindows(solid);
            BuildRoofBoxes(solid);
            BuildRoofUnits(solid);
            BuildDormGrounds(solid);
            BuildTechnopark(solid);
            BuildSportsGround(solid);
            BuildFurniture(solid);
            BuildLamps(solid);
            BuildMosques(solid);
            BuildStreamPortals(solid);
            BuildVisitors(solid);
            solid.ToObject("Details", transform, solidMaterial);
        }

        void BuildStream(ColorMeshBuilder b)
        {
            foreach (string kind in new[] { "ditch", "stream" })
                foreach (List<Vector2> line in Details(kind))
                {
                    float width = kind == "stream" ? 5f : 2.2f;
                    List<Vector2> scaled = line.Select(p => p * metersToMm).ToList();
                    b.AddRibbon(scaled, width * 2.6f * metersToMm, groundZMm - 0.52f, 0f, Natural(0x47582F, 0.35f));
                    b.AddRibbon(scaled, width * 1.25f * metersToMm, groundZMm - 0.56f, 0f, Hex(0x8B877B));
                    b.AddRibbon(scaled, width * metersToMm, groundZMm - 0.6f, 0f, Hex(0x35453F));
                }
        }

        /// <summary>Concrete head walls where the stream enters a culvert.</summary>
        void BuildStreamPortals(ColorMeshBuilder b)
        {
            foreach (List<Vector2> line in Details("stream"))
                foreach ((Vector2 end, Vector2 before) in new[] { (line[0], line[1]), (line[line.Count - 1], line[line.Count - 2]) })
                {
                    Vector2 dir = (end - before).normalized, side = new Vector2(-dir.y, dir.x) * 5.5f;
                    if (IsNear(end)) b.AddRibbon(new List<Vector2> { (end - side) * metersToMm, (end + side) * metersToMm }, 2f * metersToMm, ZAt(0.9f), groundZMm, Hex(0xBDB7AA));
                }
        }

        /// <summary>People standing around on the library plaza.</summary>
        void BuildVisitors(ColorMeshBuilder b)
        {
            foreach (List<Vector2> plaza in Details("plaza"))
            {
                Vector2 min = plaza.Aggregate(Vector2.Min), max = plaza.Aggregate(Vector2.Max);
                for (int i = 0; i < 26; i++)
                {
                    var p = new Vector2(Range(min.x, max.x), Range(min.y, max.y));
                    if (!CampusData.Contains(plaza, p)) continue;
                    b.Transform = Matrix4x4.TRS(new Vector3(p.x * metersToMm, p.y * metersToMm, groundZMm - 0.9f), Quaternion.Euler(0f, 0f, Range(0f, 360f)), Vector3.one * (metersToMm * peopleSize));
                    AddPerson(b, ShirtColors[_rng.Next(ShirtColors.Length)]);
                    b.Transform = Matrix4x4.identity;
                }
            }
        }

        void BuildPlazas(ColorMeshBuilder b)
        {
            foreach ((string kind, Color color) in new[] { ("sand", Natural(0xB0946C, 0.3f)), ("paving", Hex(0xCFC5B2)), ("brick", Hex(0xB49A8B)), ("terrace", Hex(0xC8BDAB)), ("garden", Natural(0x5E7F3C, 0.25f)), ("soil", Natural(0x5C4A34, 0.2f)), ("plaza", Hex(0xB59C8D)) })
                foreach (List<Vector2> outline in Details(kind))
                {
                    b.AddFlat(outline.Select(p => p * metersToMm).ToList(), null, groundZMm - (kind is "garden" or "soil" ? 1.3f : kind == "terrace" ? 1.12f : 0.85f), color);
                    if (kind is "sand" or "terrace" or "garden" or "soil") continue;
                    // Paving pattern: nested light squares in front of the library, simple bands elsewhere.
                    Vector2 min = outline.Aggregate(Vector2.Min), max = outline.Aggregate(Vector2.Max);
                    float step = kind == "plaza" ? 4f : 5f;
                    for (float x = min.x + step / 2f; x < max.x; x += step)
                        for (float y = min.y + step / 2f; y < max.y; y += step)
                        {
                            var c = new Vector2(x, y);
                            if (!CampusData.Contains(outline, c) || NearRing(outline, c, step * 0.45f)) continue;
                            if (kind == "plaza")
                            {
                                Square(b, c, 1.75f, 0.88f, Hex(0xDDD3BF));
                                Square(b, c, 1.15f, 0.91f, color);
                                Square(b, c, 0.6f, 0.94f, Hex(0xDDD3BF));
                            }
                            else Line(b, c - Vector2.right * step / 2f, c + Vector2.right * step / 2f, 0.5f, 0.88f, Shade(color, 1.13f));
                        }
                }
        }

        void Square(ColorMeshBuilder b, Vector2 c, float half, float lift, Color color) =>
            Line(b, c - Vector2.right * half, c + Vector2.right * half, half * 2f, lift, color);

        /// <summary>Rows of 2.6 x 5 m bays along the longer side of each car park, partly filled with cars.</summary>
        void BuildParking(ColorMeshBuilder b)
        {
            var cars = new ColorMeshBuilder();
            foreach (List<Vector2> lot in Details("parking"))
            {
                b.AddFlat(lot.Select(p => p * metersToMm).ToList(), null, groundZMm - 0.86f, Hex(0xB3AEA3));
                Vector2 min = lot.Aggregate(Vector2.Min), max = lot.Aggregate(Vector2.Max);
                bool wide = max.x - min.x >= max.y - min.y, solar = HasSolarRoof((min + max) / 2f);
                float length = wide ? max.x - min.x : max.y - min.y, depth = wide ? max.y - min.y : max.x - min.x;
                Vector2 P(float along, float across) => min + (wide ? new Vector2(along, across) : new Vector2(across, along));
                for (float row = 0.6f; row + 5f <= depth; row += (Mathf.RoundToInt((row - 0.6f) / 5.5f) % 2 == 0) ? 11f : 5.5f)
                {
                    if (solar) AddSolarRow(cars, lot, P, length, row);
                    for (float d = 1f; d + 2.6f < length; d += 2.6f)
                    {
                        Vector2 center = P(d + 1.3f, row + 2.5f);
                        if (!CampusData.Contains(lot, center) || NearRing(lot, center, 1.6f) || InBuilding(center, 3f)) continue;
                        Line(b, P(d, row), P(d, row + 5f), 0.18f, 0.9f, White);
                        if (Range(0f, 1f) > 0.55f) continue;
                        cars.Transform = Matrix4x4.TRS(new Vector3(center.x * metersToMm, center.y * metersToMm, groundZMm - 0.9f),
                            Quaternion.Euler(0f, 0f, (wide ? 0f : 90f) + (Range(0f, 1f) < 0.5f ? 180f : 0f) + Range(-2f, 2f)), Vector3.one * metersToMm);
                        AddCar(cars, CarColors[_rng.Next(CarColors.Length)]);
                        cars.Transform = Matrix4x4.identity;
                    }
                }
            }
            cars.ToObject("ParkedCarsInLots", transform, solidMaterial);
        }

        void BuildCrossings(ColorMeshBuilder b)
        {
            foreach (List<Vector2> crossing in Details("crossing"))
            {
                // The stripes follow the direction of the nearest car road.
                Vector2 p = crossing[0], dir = Vector2.zero;
                float best = 4f, width = 0f;
                foreach (CampusData.Road road in _data.roads)
                {
                    if (road.width < 5f || road.kind is "parking" or "pedestrian") continue;
                    List<Vector2> line = road.ToList();
                    for (int i = 1; i < line.Count; i++)
                    {
                        float d = CampusData.DistanceToSegment(p, line[i - 1], line[i]);
                        if (d >= best) continue;
                        best = d; width = road.width; dir = (line[i] - line[i - 1]).normalized;
                    }
                }
                if (width == 0f) continue;
                var side = new Vector2(-dir.y, dir.x);
                for (float s = -width / 2f + 0.6f; s < width / 2f; s += 1.2f)
                    Line(b, p + side * s - dir * 1.7f, p + side * s + dir * 1.7f, 0.6f, 1.35f, White);
            }
        }

        void BuildPitches(ColorMeshBuilder b)
        {
            foreach (CampusData.Green pitch in _data.green.Where(g => g.kind == "pitch"))
            {
                List<Vector2> ring = pitch.ToList();
                // The sports ground beside the main gate is built separately.
                Vector2 middle = ring.Aggregate((p, q) => p + q) / ring.Count;
                if (middle.x > 310f && middle.x < 420f && middle.y > 325f && middle.y < 492f) continue;
                if (!IsNear(ring[0])) continue;
                // Local axes along the longest edge.
                Vector2 u = Vector2.zero;
                for (int i = 0; i < ring.Count; i++) { Vector2 e = ring[(i + 1) % ring.Count] - ring[i]; if (e.sqrMagnitude > u.sqrMagnitude) u = e; }
                u.Normalize();
                var v = new Vector2(-u.y, u.x);
                float u0 = ring.Min(p => Vector2.Dot(p, u)), u1 = ring.Max(p => Vector2.Dot(p, u)), v0 = ring.Min(p => Vector2.Dot(p, v)), v1 = ring.Max(p => Vector2.Dot(p, v));
                float length = u1 - u0, width = v1 - v0, margin = Mathf.Min(3f, width * 0.08f), mid = (u0 + u1) / 2f, vm = (v0 + v1) / 2f, line = width > 30f ? 0.45f : 0.25f;
                Vector2 P(float a, float c) => u * a + v * c;
                if (width > 30f) // mown stripes
                    for (int i = 0; i < 12; i += 2)
                        Line(b, P(u0 + length * i / 12f, vm), P(u0 + length * (i + 1) / 12f, vm), width - margin * 2f, 0.53f, Hex(0x468450));
                float a0 = u0 + margin, a1 = u1 - margin, c0 = v0 + margin, c1 = v1 - margin;
                Line(b, P(a0, c0), P(a1, c0), line, 0.58f, White); Line(b, P(a0, c1), P(a1, c1), line, 0.58f, White);
                Line(b, P(a0, c0), P(a0, c1), line, 0.58f, White); Line(b, P(a1, c0), P(a1, c1), line, 0.58f, White);
                Line(b, P(mid, c0), P(mid, c1), line, 0.58f, White);
                float r = width * 0.13f, box = width * 0.27f, reach = length * 0.15f;
                for (int i = 0; i < 24; i++)
                    Line(b, P(mid, vm) + Polar(i / 24f, r), P(mid, vm) + Polar((i + 1) / 24f, r), line, 0.58f, White);
                foreach ((float end, float s) in new[] { (a0, 1f), (a1, -1f) })
                {
                    Line(b, P(end + s * reach, vm - box), P(end + s * reach, vm + box), line, 0.58f, White);
                    Line(b, P(end, vm - box), P(end + s * reach, vm - box), line, 0.58f, White);
                    Line(b, P(end, vm + box), P(end + s * reach, vm + box), line, 0.58f, White);
                }
            }
        }

        static Vector2 Polar(float turn, float r) => new Vector2(Mathf.Cos(turn * 2f * Mathf.PI), Mathf.Sin(turn * 2f * Mathf.PI)) * r;

        /// <summary>Glass strips and the library's glass pyramid, standing on the roof below them.</summary>
        void BuildRoofWindows(ColorMeshBuilder b)
        {
            float RoofAt(Vector2 p) => _data.buildings.Where(x => CampusData.Contains(x.ToList(), p)).Select(x => x.height).DefaultIfEmpty(0f).Max();

            foreach (List<Vector2> box in Details("skylight"))
            {
                Vector2 min = box[0], max = box[1];
                float roof = RoofAt((min + max) / 2f);
                AddGlassRoof(b, min, max, roof, roof + 0.9f);
            }
            foreach (List<Vector2> box in Details("pyramid"))
            {
                Vector2 min = box[0], max = box[1], c = (min + max) / 2f;
                float roof = RoofAt(c), top = roof + 4f;
                Box(b, min.x - 0.6f, min.y - 0.6f, max.x + 0.6f, max.y + 0.6f, roof, roof + 0.7f, White);
                Vector2[] corners = { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
                Vector3 At(Vector2 p, float h) => new Vector3(p.x * metersToMm, p.y * metersToMm, ZAt(h));
                for (int i = 0; i < 4; i++)
                {
                    Vector2 p = corners[i], q = corners[(i + 1) % 4];
                    b.AddTriangle(At(c, top), At(q, roof + 0.7f), At(p, roof + 0.7f), Shade(Hex(0x6F8D9A), 0.85f + 0.12f * i));
                    // White glazing bars from the apex to the eaves.
                    for (int k = 0; k <= 4; k++)
                    {
                        Vector2 e = Vector2.Lerp(p, q, k / 4f), w = (q - p).normalized * 0.14f;
                        b.AddTriangle(At(c, top + 0.1f), At(e + w, roof + 0.8f), At(e - w, roof + 0.8f), White);
                    }
                }
            }
        }

        /// <summary>Flat glazing with white bars every 2.5 m.</summary>
        void AddGlassRoof(ColorMeshBuilder b, Vector2 min, Vector2 max, float low, float high)
        {
            Box(b, min.x, min.y, max.x, max.y, low, high, Hex(0x5E7B86));
            bool wide = max.x - min.x > max.y - min.y;
            float length = wide ? max.x - min.x : max.y - min.y;
            int bars = Mathf.Max(2, Mathf.RoundToInt(length / 2.5f));
            for (int i = 0; i <= bars; i++)
            {
                float d = Mathf.Lerp(0f, length - 0.35f, i / (float)bars);
                if (wide) Box(b, min.x + d, min.y, min.x + d + 0.35f, max.y, high, high + 0.25f, White);
                else Box(b, min.x, min.y + d, max.x, min.y + d + 0.35f, high, high + 0.25f, White);
            }
            Vector2 c = (min + max) / 2f;
            if (wide) Box(b, min.x, c.y - 0.2f, max.x, c.y + 0.2f, high, high + 0.3f, White);
            else Box(b, c.x - 0.2f, min.y, c.x + 0.2f, max.y, high, high + 0.3f, White);
        }

        void BuildFurniture(ColorMeshBuilder b)
        {
            Color wood = Hex(0xA9683C), yellow = Hex(0xD9A441);
            foreach (Vector2 p in Details("bench").SelectMany(d => d)) Box(b, p.x - 1f, p.y - 0.3f, p.x + 1f, p.y + 0.3f, 0f, 0.5f, wood);
            foreach (Vector2 p in Details("table").SelectMany(d => d))
            {
                Box(b, p.x - 1f, p.y - 0.45f, p.x + 1f, p.y + 0.45f, 0f, 0.8f, wood);
                foreach (float s in new[] { -0.95f, 0.95f }) Box(b, p.x - 1f, p.y + s - 0.18f, p.x + 1f, p.y + s + 0.18f, 0f, 0.45f, Shade(wood, 0.85f));
            }
            foreach (Vector2 p in Details("gazebo").SelectMany(d => d))
            {
                foreach (float sx in new[] { -1.8f, 1.8f }) foreach (float sy in new[] { -1.8f, 1.8f })
                    Box(b, p.x + sx - 0.15f, p.y + sy - 0.15f, p.x + sx + 0.15f, p.y + sy + 0.15f, 0f, 2.6f, yellow);
                b.AddCone(p * metersToMm, 3.1f * metersToMm, ZAt(4f), ZAt(2.5f), 6, yellow);
            }
            // Blue roofs of the bicycle stands.
            foreach (Vector2 p in Details("canopy").SelectMany(d => d))
            {
                Box(b, p.x - 1.9f, p.y - 9f, p.x + 1.9f, p.y + 9f, 2.4f, 2.7f, Hex(0x3F6FA8));
                for (float y = -9f; y <= 9f; y += 3f) Box(b, p.x - 1.9f, p.y + y - 0.1f, p.x + 1.9f, p.y + y + 0.1f, 2.7f, 2.85f, White);
                foreach (float y in new[] { -8.5f, 0f, 8.5f }) Box(b, p.x - 1.7f, p.y + y - 0.12f, p.x - 1.4f, p.y + y + 0.12f, 0f, 2.4f, Metal);
            }
        }

        /// <summary>Street lamps on alternating sides of the campus roads.</summary>
        void BuildLamps(ColorMeshBuilder b)
        {
            foreach (CampusData.Road road in _data.roads)
            {
                if (road.width < 5f || road.kind == "parking") continue;
                List<Vector2> line = road.ToList();
                float next = 12f, sign = 1f;
                for (int i = 1; i < line.Count; i++)
                {
                    float length = Vector2.Distance(line[i - 1], line[i]);
                    Vector2 dir = (line[i] - line[i - 1]) / Mathf.Max(length, 0.01f), side = new Vector2(-dir.y, dir.x);
                    for (; next < length; next += 28f, sign = -sign)
                    {
                        Vector2 foot = line[i - 1] + dir * next + side * (sign * (road.width / 2f + 2.6f));
                        if (foot.magnitude > 520f || _blocked.Hit(foot)) continue;
                        Vector2 head = foot - side * (sign * 3f);
                        Box(b, foot.x - 0.15f, foot.y - 0.15f, foot.x + 0.15f, foot.y + 0.15f, 0f, 6f, Metal);
                        b.AddRibbon(new List<Vector2> { foot * metersToMm, head * metersToMm }, 0.22f * metersToMm, ZAt(6.1f), ZAt(5.9f), Metal);
                        Box(b, head.x - 0.4f, head.y - 0.4f, head.x + 0.4f, head.y + 0.4f, 5.8f, 6.15f, White);
                    }
                    next -= length;
                }
            }
        }

        /// <summary>Dome and minaret for every building that is named as a mosque.</summary>
        void BuildMosques(ColorMeshBuilder b)
        {
            foreach (CampusData.Building building in _data.buildings)
            {
                if (building.style == "mosque" || building.name.IndexOf("cami", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                List<Vector2> ring = building.ToList();
                Vector2 c = ring.Aggregate((p, q) => p + q) / ring.Count, corner = ring.OrderByDescending(p => p.x + p.y).First();
                float r = ring.Min(p => Vector2.Distance(p, c)) * 0.65f, m = metersToMm;
                Color lead = Hex(0x7E8C93);
                b.AddEllipsoid(new Vector3(c.x * m, c.y * m, ZAt(building.height)), new Vector3(r * m, r * m, r * 0.8f * m * heightExaggeration), 14, 8, lead);
                Box(b, corner.x - 0.9f, corner.y - 0.9f, corner.x + 0.9f, corner.y + 0.9f, 0f, 20f, White);
                Box(b, corner.x - 1.5f, corner.y - 1.5f, corner.x + 1.5f, corner.y + 1.5f, 15f, 15.6f, White);
                b.AddCone(corner * m, 1.2f * m, ZAt(25f), ZAt(20f), 8, lead);
            }
        }

        /// <summary>Lecture halls under a lawn: the roof rises from the ground in the west to full height in the east.</summary>
        void AddEarthBuilding(ColorMeshBuilder b, CampusData.Building building)
        {
            List<Vector2> ring = building.ToList();
            float west = ring.Min(p => p.x), east = ring.Max(p => p.x);
            float Z(Vector2 p) => ZAt(Mathf.Lerp(0.4f, building.height, (p.x / metersToMm - west) / (east - west)));
            List<Vector2> outline = Scaled(building);
            b.AddSloped(outline, Z, groundZMm, Natural(0x68703F, 0.75f), Hex(0xCFC6B6));
            // The slots between the halls are glazed at the bottom and have a pale rim.
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 p = ring[i], q = ring[(i + 1) % ring.Count];
                bool slotEnd = Mathf.Abs(p.x - q.x) < 3f && Mathf.Abs(p.y - q.y) < 10f && Mathf.Max(p.x, q.x) < east - 1f && Mathf.Min(p.x, q.x) > east - 10f;
                if (slotEnd) AddGlassRoof(b, new Vector2(west + 12f, Mathf.Min(p.y, q.y) + 0.4f), new Vector2(Mathf.Min(p.x, q.x), Mathf.Max(p.y, q.y) - 0.4f), 0f, 0.8f);
                if (Mathf.Abs(p.x - q.x) > 20f)
                    b.AddRibbon(new List<Vector2> { p * metersToMm, q * metersToMm }, 0.5f * metersToMm, ZAt(0.6f), groundZMm, Hex(0xCFC6B6));
            }
            // Concrete rim along the straight eastern wall.
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 p = ring[i], q = ring[(i + 1) % ring.Count];
                if (Mathf.Min(p.x, q.x) < east - 6f) continue;
                b.AddRibbon(new List<Vector2> { p * metersToMm, q * metersToMm }, 1.1f * metersToMm, ZAt(building.height + 0.6f), ZAt(building.height - 1f), Hex(0xDAD4C6));
            }
        }

        Mesh BusMesh()
        {
            var b = new ColorMeshBuilder { Transform = Matrix4x4.Scale(Vector3.one * metersToMm * carSize * 0.8f) };
            b.AddBox(new Vector3(-1.25f, -5.8f, -1.5f), new Vector3(1.25f, 5.8f, -0.3f), Hex(0x2C6E9E));
            b.AddBox(new Vector3(-1.22f, -5.75f, -2.5f), new Vector3(1.22f, 5.75f, -1.5f), DarkGlass);
            b.AddBox(new Vector3(-1.25f, -5.8f, -3f), new Vector3(1.25f, 5.8f, -2.5f), White);
            foreach (float y in new[] { -3f, 2f }) b.AddBox(new Vector3(-0.8f, y - 1.1f, -3.3f), new Vector3(0.8f, y + 1.1f, -3f), Metal);
            return b.ToMesh("Bus");
        }
    }
}
