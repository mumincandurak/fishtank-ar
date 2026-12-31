using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>
    /// "Hole in the desk": a miniature of the GTU campus far below the screen, with traffic, Marmaray
    /// trains, clouds and hidden objects beside the hole. The look imitates an aerial photo. Up is Unity -z. Lengths are mm unless named M.
    /// </summary>
    public partial class CampusWorldBuilder : MonoBehaviour
    {
        public ScreenConfig config;
        public TextAsset campusJson;
        public Material solidMaterial;
        public Material cloudMaterial;
        [Tooltip("GTU logo set into the four inner walls of the hole.")]
        public Material logoMaterial;
        [Tooltip("Direction of the sunlight; also places the cloud shadows.")]
        public Vector3 sunDirection = new Vector3(-0.55f, 0.3f, 1f);

        [Tooltip("Same shader without surface noise, for things that move.")]
        public Material movingMaterial;

        [Header("Campus model")]
        public float groundZMm = 700f;
        public float metersToMm = 1.54f;
        public float heightExaggeration = 2f;
        [Tooltip("Moves the map behind the window, so that the campus centre lies in the usual direction of view.")]
        public Vector2 mapShiftMm;
        public float groundSizeMm = 16000f;
        [Tooltip("Windows, roof units and dense woods are only built this close to the centre.")]
        public float detailRadiusM = 900f;

        [Header("Life (size factors keep small things visible)")]
        public int carCount = 110;
        public float carSize = 1.5f;
        public int peopleCount = 320;
        public float peopleSize = 3f;
        [Tooltip("Model time runs this much faster than real time.")]
        public float timeLapse = 1.6f;

        [Header("Hole and sky")]
        public float wallDepthMm = 50f;
        public int cloudCount = 7;
        public float shadowDistanceMm = 3500f;

        const float RailHeightM = 3f;

        // Colours were chosen by eye from satellite photos of the campus.
        static readonly Color ConcreteRoof = Hex(0xB1ACA1), TileRoof = Hex(0xA65D45), Asphalt = Hex(0x6F7072), CampusRoad = Hex(0x96928A), Path = Hex(0xAD978A);
        static readonly Color WindowGlass = Hex(0x56636B);
        static readonly Color[] CarColors = { Hex(0xE9EAEA), Hex(0xF5F5F2), Hex(0x9AA3AB), Hex(0x2B2D31), Hex(0x55595F), Hex(0xA8322D), Hex(0x2F4F82), Hex(0xD9A92B) };
        static readonly Color[] ShirtColors = { Hex(0xC24A32), Hex(0x2E6F9B), Hex(0xE2B04A), Hex(0xF0EFEA), Hex(0x2F7D5E), Hex(0x9C3A5C), Hex(0x30363D) };

        CampusData _data;
        System.Random _rng;
        ShapeIndex _blocked;

        void Start()
        {
            _data = JsonUtility.FromJson<CampusData>(campusJson.text);
            _rng = new System.Random(462); // same world on every run
            // Scene units are mm, so the default shadow distance would end right in front of the eye.
            QualitySettings.shadowDistance = shadowDistanceMm;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;

            BuildGround();
            BuildBuildings();
            BuildTrees();
            BuildDetails();
            BuildParkedCars();
            BuildRailway();
            BuildTraffic();
            foreach (Transform part in transform) part.localPosition += (Vector3)mapShiftMm; // map only, not walls and sky
            BuildHoleWalls();
            BuildWallLogos();
            BuildSky();
            BuildGulls();
        }

        /// <summary>Unity z of a height above the ground, given in real metres and exaggerated.</summary>
        float ZAt(float heightM) => groundZMm - heightM * metersToMm * heightExaggeration;

        List<Vector2> Scaled(CampusData.Shape shape) => shape.ToList().Select(p => p * metersToMm).ToList();

        bool IsNear(Vector2 p) => p.magnitude < detailRadiusM;

        /// <summary>Colour of a natural surface; the shader makes it patchy and dry by the given amount (0-1).</summary>
        static Color Natural(int rgb, float dryness = 1f)
        {
            Color c = Hex(rgb);
            c.a = 1f - dryness;
            return c;
        }

        void BuildGround()
        {
            var b = new ColorMeshBuilder();
            float g = groundSizeMm / 2f;
            b.AddFlat(new List<Vector2> { new Vector2(-g, -g), new Vector2(g, -g), new Vector2(g, g), new Vector2(-g, g) }, null, groundZMm, Natural(0x6A6C46));
            foreach (CampusData.Green area in _data.green)
            {
                // Layers are separated by fractions of a mm so that overlapping areas do not flicker.
                (Color color, float lift) = area.kind switch
                {
                    "residential" => (Natural(0x8D8B74, 0.7f), 0.10f),
                    "industrial" or "commercial" or "retail" or "military" => (Natural(0xA19C8F, 0.35f), 0.15f),
                    "construction" or "brownfield" => (Natural(0xB3A587, 0.5f), 0.20f),
                    "farmland" => (Natural(0x93854F), 0.25f),
                    "forest" or "wood" => (Natural(0x3E5230, 0.35f), 0.40f),
                    "scrub" or "orchard" => (Natural(0x56683A, 0.7f), 0.38f),
                    "park" or "garden" or "cemetery" => (Natural(0x5F7A3E, 0.4f), 0.34f),
                    "pitch" => (Hex(0x3C7546), 0.50f),
                    "reservoir" => (Hex(0xB5AFA2), 0.55f),
                    "water" => (Hex(0x4C6E6B), 0.60f),
                    _ => (Natural(0x5F6B3C), 0.30f)
                };
                b.AddFlat(Scaled(area), null, groundZMm - lift, color);
            }
            foreach (CampusData.Road road in _data.roads)
            {
                List<Vector2> line = Scaled(road);
                if (InCarPark(road)) continue;
                if (road.kind == "parking") b.AddRibbon(line, 15f * metersToMm, groundZMm - 0.9f, 0f, Hex(0x8F8C86));
                else if (road.width < 5f) b.AddRibbon(line, Mathf.Max(road.width, 3f) * metersToMm, groundZMm - 0.8f, 0f, Path);
                else
                {
                    bool major = road.width >= 8f || road.kind.EndsWith("_link");
                    Color color = major ? Asphalt : road.kind == "pedestrian" ? Path : CampusRoad;
                    // Pale kerb, lower than every road surface so that it never crosses a junction.
                    if (IsNear(road.ToList()[0])) b.AddRibbon(line, (road.width + 1f) * metersToMm, groundZMm - 0.95f, 0f, Hex(0xC9C4B8));
                    b.AddRibbon(line, road.width * metersToMm, groundZMm - (major ? 1.1f : 1f), 0f, color);
                    if (major) AddLaneMarks(b, road.ToList());
                }
            }
            b.ToObject("Ground", transform, solidMaterial, ShadowCastingMode.Off);
        }

        /// <summary>Parking aisles inside a mapped car park are drawn together with it.</summary>
        bool InCarPark(CampusData.Road road)
        {
            if (road.kind != "parking") return false;
            List<Vector2> line = road.ToList();
            Vector2 middle = (line[line.Count / 2] + line[line.Count / 2 - 1]) / 2f;
            return Details("parking").Any(lot => CampusData.Contains(lot, middle));
        }

        void AddLaneMarks(ColorMeshBuilder b, List<Vector2> line)
        {
            for (int i = 1; i < line.Count; i++)
            {
                float length = Vector2.Distance(line[i - 1], line[i]);
                Vector2 dir = (line[i] - line[i - 1]) / Mathf.Max(length, 0.01f);
                for (float d = 2f; d + 4f < length; d += 11f)
                    b.AddRibbon(new List<Vector2> { (line[i - 1] + dir * d) * metersToMm, (line[i - 1] + dir * (d + 4f)) * metersToMm }, 0.4f * metersToMm, groundZMm - 1.3f, 0f, Hex(0xE3E1DA));
            }
        }

        void BuildBuildings()
        {
            var b = new ColorMeshBuilder();
            foreach (CampusData.Building building in _data.buildings)
            {
                List<Vector2> outline = Scaled(building);
                List<List<Vector2>> holes = building.holes.Select(Scaled).ToList();
                if (building.station)
                {
                    // The station hall is a bridge over the tracks, so the trains pass below it.
                    b.AddPrism(outline, holes, ZAt(RailHeightM + 9f), ZAt(RailHeightM + 5f), Hex(0xE4E3DE), Hex(0xB9BDBE));
                    continue;
                }

                if (AddWholeBuilding(b, building)) continue;
                if (building.roof == "glass")
                {
                    List<Vector2> r = building.ToList();
                    AddGlassRoof(b, r.Aggregate(Vector2.Min), r.Aggregate(Vector2.Max), 0f, building.height);
                    continue;
                }

                float shade = Range(0.88f, 1.08f), top = ZAt(building.height), m = metersToMm;
                bool near = IsNear(building.ToList()[0]), pitched = outline.Count == 4 && (building.roof is "tile" or "slate" or "shed");
                Color roof = Shade(building.roof switch
                {
                    "tile" => Color.Lerp(TileRoof, Hex(0x8E6A58), Range(0f, 0.7f)),
                    "white" => Hex(0xEDECE8),
                    "shed" => Hex(0xD6C8AB),
                    "cream" => Hex(0xD8CDBB),
                    "bluegrey" => Hex(0xA9B4B8),
                    "congress" => Hex(0x8B6F63),
                    "slate" => Hex(0x5A6A74),
                    "salmon" => Hex(0xBC8371),
                    "metal" => Hex(0xC3C6C8),
                    "dark" => Hex(0x5E5B58),
                    _ => ConcreteRoof
                }, shade);
                bool campus = _data.railY - building.ToList()[0].y is > 0f and < 480f && Mathf.Abs(building.ToList()[0].x) < 480f;
                Color wall = Shade(building.roof == "white" ? Hex(0xF0EEE8) : campus ? Cream : Color.Lerp(Hex(0xDDD0B8), Hex(0xC4B6A2), Range(0f, 1f)), campus ? 1f : shade);

                if (AddStyledWalls(b, building)) { }
                else if (near && building.height >= 6f)
                {
                    foreach (List<Vector2> ring in holes.Prepend(outline))
                    {
                        b.AddWalls(ring, top, groundZMm, wall);
                        b.AddWindows(ring, top, groundZMm, 3.5f * m * heightExaggeration, 3.8f * m, 2.1f * m, 0.12f * m, White, DarkGlass);
                        if (campus && building.roof != "white") AddBrickBands(b, ring, top);
                    }
                }
                else
                {
                    b.AddWalls(outline, top, groundZMm, wall);
                    foreach (List<Vector2> hole in holes) b.AddWalls(hole, top, groundZMm, wall);
                }

                if (pitched)
                {
                    float shortSide = Mathf.Min(Vector2.Distance(outline[0], outline[1]), Vector2.Distance(outline[1], outline[2]));
                    b.AddHipRoof(outline, top, top - Mathf.Min(shortSide * 0.3f, 9f), roof);
                    continue;
                }
                b.AddFlat(outline, holes, top, roof);
                if (!near) continue;
                foreach (List<Vector2> ring in holes.Prepend(outline)) AddParapet(b, ring, top, building.style == "survey" ? FacadeBrick : Shade(roof, 1.12f));
                AddRoofUnits(b, building.ToList(), building.holes.Select(h => h.ToList()).ToList(), building.height, roof);
            }
            b.ToObject("Buildings", transform, solidMaterial);
        }

        /// <summary>The brick-red bands of the campus buildings: below the roof edge and at the foot of the walls.</summary>
        void AddBrickBands(ColorMeshBuilder b, List<Vector2> ring, float top)
        {
            float h = metersToMm * heightExaggeration;
            List<Vector2> outer = Grow(ring, 0.1f * metersToMm);
            b.AddWalls(outer, top, top + 0.75f * h, Brick);
            b.AddWalls(outer, groundZMm - 0.7f * h, groundZMm, Shade(Brick, 0.9f));
        }

        /// <summary>Moves every corner outwards, so that a band stands slightly in front of the wall.</summary>
        static List<Vector2> Grow(List<Vector2> ring, float d)
        {
            var result = new List<Vector2>(ring.Count);
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 u = (ring[i] - ring[(i + ring.Count - 1) % ring.Count]).normalized, v = (ring[(i + 1) % ring.Count] - ring[i]).normalized;
                var n = new Vector2(u.y + v.y, -u.x - v.x);
                result.Add(ring[i] + n * (d / Mathf.Max(1f + Vector2.Dot(u, v), 0.2f)));
            }
            return result;
        }

        void AddParapet(ColorMeshBuilder b, List<Vector2> ring, float top, Color color)
        {
            for (int i = 0; i < ring.Count; i++)
                b.AddRibbon(new List<Vector2> { ring[i], ring[(i + 1) % ring.Count] }, 0.9f * metersToMm, top - 1f * metersToMm, top, color);
        }

        /// <summary>Air conditioners, vents and stair heads, the small clutter that makes roofs look real from above.</summary>
        void AddRoofUnits(ColorMeshBuilder b, List<Vector2> outline, List<List<Vector2>> holes, float height, Color roof)
        {
            Vector2 min = outline.Aggregate(Vector2.Min), max = outline.Aggregate(Vector2.Max), size = max - min;
            float area = size.x * size.y;
            if (area < 250f) return;
            Vector2 axis = (outline[1] - outline[0]).normalized;
            float angle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
            int wanted = Mathf.Min(26, Mathf.RoundToInt(area / 130f));
            for (int i = 0; i < wanted; i++)
            {
                bool stairs = i == 0;
                var half = stairs ? new Vector2(3.2f, 2.6f) : new Vector2(Range(0.7f, 2.2f), Range(0.6f, 1.3f));
                var p = new Vector2(Range(min.x, max.x), Range(min.y, max.y));
                float clear = half.magnitude + 0.8f;
                if (OnSkylight(p, clear) || !CampusData.Contains(outline, p) || NearRing(outline, p, clear) || holes.Any(h => CampusData.Contains(h, p) || NearRing(h, p, clear))) continue;
                float h = stairs ? 3f : Range(0.8f, 1.8f);
                b.Transform = Matrix4x4.TRS(new Vector3(p.x * metersToMm, p.y * metersToMm, ZAt(height)), Quaternion.Euler(0f, 0f, angle), Vector3.one * metersToMm);
                b.AddBox(new Vector3(-half.x, -half.y, -h), new Vector3(half.x, half.y, 0f), stairs ? Shade(roof, 1.08f) : Shade(Hex(0xCDD0D0), Range(0.55f, 1.05f)));
                b.Transform = Matrix4x4.identity;
            }
        }

        bool OnSkylight(Vector2 p, float clear) => _data.details.Any(d => (d.kind is "skylight" or "pyramid" or "roofbox") &&
            p.x > d.points[0] - clear && p.x < d.points[2] + clear && p.y > d.points[1] - clear && p.y < d.points[3] + clear);

        void BuildTrees()
        {
            var blocked = _blocked = new ShapeIndex();
            foreach (CampusData.Detail x in _data.details)
            {
                if (x.kind is "parking" or "plaza" or "paving" or "brick" or "sand" or "terrace" or "garden" or "soil" or "avenue") blocked.AddPolygon(x.ToList(), 2f);
                else if (x.kind is "solarfield") blocked.AddLine(x.ToList(), 4f);
                else if (x.kind is "stream" or "ditch") blocked.AddLine(x.ToList(), x.kind == "stream" ? 4f : 2.5f);
            }
            foreach (CampusData.Building x in _data.buildings) blocked.AddPolygon(x.ToList(), 4f);
            foreach (CampusData.Road x in _data.roads) blocked.AddLine(x.ToList(), x.kind == "parking" ? 9f : x.width / 2f + 2.5f);
            foreach (CampusData.Rail x in _data.rails) blocked.AddLine(x.ToList(), 9f);
            foreach (CampusData.Green x in _data.green) if (x.kind is "pitch" or "water" or "reservoir") blocked.AddPolygon(x.ToList(), 3f);

            var b = new ColorMeshBuilder();
            foreach (CampusData.Green area in _data.green)
            {
                // Woods on the campus are planted in rows; elsewhere trees are scattered.
                (float step, float jitter, float chance) = area.kind switch
                {
                    "forest" or "wood" => (9f, 1.3f, 0.95f),
                    "orchard" => (9f, 0.6f, 0.95f),
                    "scrub" => (11f, 5f, 0.7f),
                    "park" or "garden" or "cemetery" => (15f, 7f, 0.6f),
                    "residential" => (24f, 12f, 0.6f),
                    "grass" or "grassland" => (26f, 13f, 0.28f),
                    _ => (0f, 0f, 0f)
                };
                if (step == 0f) continue;
                List<Vector2> polygon = area.ToList();
                Vector2 min = polygon.Aggregate(Vector2.Min), max = polygon.Aggregate(Vector2.Max);
                for (float x = min.x; x < max.x; x += step)
                    for (float y = min.y; y < max.y; y += step)
                    {
                        var p = new Vector2(x + Range(-jitter, jitter), y + Range(-jitter, jitter));
                        bool near = IsNear(p);
                        if (Range(0f, 1f) > (near ? chance : chance * 0.4f)) continue;
                        if (CampusData.Contains(polygon, p) && !blocked.Hit(p)) AddTree(b, p, near ? 1f : 1.5f);
                    }
            }
            // Rows of trees along the campus roads.
            foreach (CampusData.Road road in _data.roads)
            {
                if (road.width < 5f || road.width > 7f || road.kind == "parking") continue;
                List<Vector2> line = road.ToList();
                for (int i = 1; i < line.Count; i++)
                {
                    float length = Vector2.Distance(line[i - 1], line[i]);
                    Vector2 dir = (line[i] - line[i - 1]) / Mathf.Max(length, 0.01f), side = new Vector2(-dir.y, dir.x) * (road.width / 2f + 4.5f);
                    for (float d = 5f; d < length; d += 13f)
                        foreach (float s in new[] { -1f, 1f })
                        {
                            Vector2 p = line[i - 1] + dir * d + side * s;
                            if (IsNear(p) && Range(0f, 1f) < 0.4f && !blocked.Hit(p)) AddTree(b, p, 0.85f);
                        }
                }
            }
            // Bushes and trees on the banks of the stream.
            foreach (List<Vector2> line in Details("stream"))
                for (int i = 1; i < line.Count; i++)
                {
                    float length = Vector2.Distance(line[i - 1], line[i]);
                    Vector2 dir = (line[i] - line[i - 1]) / Mathf.Max(length, 0.01f), side = new Vector2(-dir.y, dir.x);
                    for (float d = 2f; d < length; d += 4.5f)
                        foreach (float s in new[] { -1f, 1f })
                        {
                            Vector2 p = line[i - 1] + dir * d + side * (s * Range(5.5f, 9f));
                            if (IsNear(p) && Range(0f, 1f) < 0.6f && !blocked.Hit(p)) AddTree(b, p, Range(0.4f, 0.95f));
                        }
                }
            b.ToObject("Trees", transform, solidMaterial);
        }

        void AddTree(ColorMeshBuilder b, Vector2 p, float size)
        {
            float height = Range(6f, 10f) * size, r = Range(3f, 5f) * size * metersToMm;
            Color green = Shade(Color.Lerp(Hex(0x36552C), Hex(0x6B8A42), Range(0f, 1f)), Range(0.85f, 1.15f));
            float half = height * 0.5f * metersToMm * heightExaggeration;
            var center = new Vector3(p.x * metersToMm, p.y * metersToMm, groundZMm - half);
            if (p.magnitude > 480f)
            {
                b.AddFoliage(center, new Vector3(r, r * Range(0.85f, 1.1f), half), 7, 4, green, _rng);
                return;
            }
            // Near trees: one main crown and a few smaller ones around it.
            b.AddFoliage(center, new Vector3(r * 0.8f, r * 0.8f, half), 9, 6, green, _rng);
            float turn = Range(0f, 1f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 o = Polar(turn + i / 4f, r * Range(0.45f, 0.65f));
                float s = Range(0.4f, 0.6f);
                b.AddFoliage(center + new Vector3(o.x, o.y, half * Range(-0.45f, 0.35f)), new Vector3(r * s, r * s, half * s), 7, 4, Shade(green, Range(0.85f, 1.15f)), _rng);
            }
        }

        void BuildParkedCars()
        {
            var b = new ColorMeshBuilder();
            foreach (CampusData.Road road in _data.roads)
            {
                if (road.kind != "parking" || InCarPark(road)) continue;
                List<Vector2> line = road.ToList();
                bool solar = HasSolarRoof(line[line.Count / 2]);
                for (int i = 1; i < line.Count; i++)
                {
                    float length = Vector2.Distance(line[i - 1], line[i]);
                    Vector2 start = line[i - 1], dir = (line[i] - start) / Mathf.Max(length, 0.01f), side = new Vector2(-dir.y, dir.x);
                    b.Transform = Matrix4x4.identity;
                    if (solar) foreach (float row in new[] { 2.7f, -7.7f }) AddSolarRow(b, null, (along, across) => start + dir * along + side * across, length, row);
                    for (float d = 2f; d < length - 1f; d += 2.9f)
                        foreach (float s in new[] { -5.2f, 5.2f })
                        {
                            if (Range(0f, 1f) > 0.7f) continue;
                            Vector2 p = (line[i - 1] + dir * d + side * s) * metersToMm;
                            b.Transform = Matrix4x4.TRS(new Vector3(p.x, p.y, groundZMm - 0.9f), Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg), Vector3.one * metersToMm);
                            AddCar(b, CarColors[_rng.Next(CarColors.Length)]);
                        }
                }
            }
            b.ToObject("ParkedCars", transform, solidMaterial);
        }

        void BuildRailway()
        {
            float top = ZAt(RailHeightM), m = metersToMm;
            var b = new ColorMeshBuilder();
            foreach (CampusData.Rail rail in _data.rails)
            {
                List<Vector2> line = Scaled(rail);
                // Bridge pieces are thin decks, so roads can pass below; the rest is an embankment.
                b.AddRibbon(line, 5f * m, top, rail.bridge ? ZAt(RailHeightM - 0.7f) : groundZMm, rail.bridge ? Hex(0x98938B) : Hex(0x7F7067));
                foreach (float side in new[] { -0.75f, 0.75f }) b.AddRibbon(Offset(line, side * m), 0.35f * m, top - 0.4f, 0f, Hex(0x4B4B50));
            }
            foreach (CampusData.Shape platform in _data.platforms)
                b.AddPrism(Scaled(platform), null, ZAt(RailHeightM + 0.5f), groundZMm, Hex(0xD9D5CC), Hex(0xB5B0A6));
            AddCatenary(b, top);
            b.ToObject("Railway", transform, solidMaterial);

            float stationX = _data.platforms.Length > 0 ? _data.platforms[0].ToList().Average(p => p.x) : 0f;
            for (int i = 0; i < _data.trainTracks.Length; i++)
            {
                // Tracks run west to east. Trains keep right, so the southern track is used eastbound.
                List<Vector2> track = _data.trainTracks[i].ToList();
                bool southern = track[track.Count / 2].y <= _data.trainTracks.Average(t => t.ToList()[t.points.Length / 4].y);
                if (!southern) track.Reverse();
                var train = new GameObject("Marmaray " + (southern ? "eastbound" : "westbound")).AddComponent<MarmarayTrain>();
                train.transform.SetParent(transform, false);
                Mesh mesh = TrainCarMesh();
                var cars = Enumerable.Range(0, 10).Select(_ => MeshObject("Car", mesh, train.transform).transform).ToList();
                train.maxSpeedMps *= timeLapse;
                train.accelerationMps2 *= timeLapse * timeLapse;
                train.Init(track, cars, 22.5f, m, top - 0.5f, stationX, southern ? -250f : 1100f);
            }
        }

        /// <summary>Portal masts of the overhead line, every 55 m.</summary>
        void AddCatenary(ColorMeshBuilder b, float top)
        {
            List<Vector2> track = _data.trainTracks[0].ToList();
            for (int i = 1; i < track.Count; i++)
            {
                float length = Vector2.Distance(track[i - 1], track[i]);
                for (float d = 0f; d < length; d += 55f)
                {
                    Vector2 dir = (track[i] - track[i - 1]) / length, side = new Vector2(-dir.y, dir.x), p = track[i - 1] + dir * d;
                    var beam = new List<Vector2> { (p - side * 11f) * metersToMm, (p + side * 11f) * metersToMm };
                    b.AddRibbon(beam, 0.5f * metersToMm, top - 8f * metersToMm, top - 7.4f * metersToMm, Hex(0x8C8F91));
                    foreach (Vector2 foot in beam)
                        b.AddBox(new Vector3(foot.x - 0.4f, foot.y - 0.4f, top - 8f * metersToMm), new Vector3(foot.x + 0.4f, foot.y + 0.4f, groundZMm), Hex(0x8C8F91));
                }
            }
        }

        /// <summary>One coach, forward = +y, about 21.5 x 3.6 m, white with blue stripes.</summary>
        Mesh TrainCarMesh()
        {
            var b = new ColorMeshBuilder { Transform = Matrix4x4.Scale(Vector3.one * metersToMm) };
            Color white = Hex(0xF7F8FA), blue = Hex(0x1C6FB7), glass = Hex(0x2B3640), grey = Hex(0xB8C0C7);
            const float w = 1.8f, l = 10.75f;
            b.AddBox(new Vector3(-w, -l, -2.2f), new Vector3(w, l, -0.3f), blue);
            b.AddBox(new Vector3(-w, -l, -4.4f), new Vector3(w, l, -2.2f), glass);
            b.AddBox(new Vector3(-w, -l, -6f), new Vector3(w, l, -4.4f), white);
            b.AddBox(new Vector3(-0.35f, -l, -6.15f), new Vector3(0.35f, l, -6f), blue);
            foreach (float y in new[] { -5.5f, 5.5f }) b.AddBox(new Vector3(-1.1f, y - 1.8f, -6.8f), new Vector3(1.1f, y + 1.8f, -6.1f), grey);
            return b.ToMesh("TrainCar");
        }

        void BuildTraffic()
        {
            PathNetwork carNet = new PathNetwork(), footNet = new PathNetwork();
            foreach (CampusData.Road road in _data.roads)
            {
                List<Vector2> line = road.ToList();
                // Traffic stays where the camera can see it.
                if (!line.Any(p => Mathf.Abs(p.x) < 700f && p.y > -450f && p.y < 550f)) continue;
                if (road.cars) carNet.Add(line, road.oneway);
                else if (road.kind != "parking") footNet.Add(line, false);
            }
            Mesh[] carMeshes = CarColors.Select(CarMesh).ToArray();
            Mesh bus = BusMesh();
            Mesh[] peopleMeshes = ShirtColors.Select(PersonMesh).ToArray();

            BuildSocialWalkers(peopleMeshes);

            var cars = new GameObject("Cars").AddComponent<CampusTraffic>();
            cars.transform.SetParent(transform, false);
            cars.Init(carNet, metersToMm, groundZMm - 1.1f, 1.7f);
            cars.Spawn(Enumerable.Range(0, carCount).Select(i => MeshObject("Car", i % 18 == 5 ? bus : carMeshes[i % carMeshes.Length], cars.transform)).ToList(),
                8f * timeLapse, 0.1f, 300f, _rng);

            var people = new GameObject("People").AddComponent<CampusTraffic>();
            people.transform.SetParent(transform, false);
            people.Init(footNet, metersToMm, groundZMm - 0.8f, 0.6f);
            people.Spawn(Enumerable.Range(0, peopleCount).Select(i => MeshObject("Person", peopleMeshes[i % peopleMeshes.Length], people.transform)).ToList(),
                1.5f * timeLapse, 0.3f, 150f, _rng);
        }

        Mesh CarMesh(Color color)
        {
            var b = new ColorMeshBuilder { Transform = Matrix4x4.Scale(Vector3.one * metersToMm * carSize) };
            AddCar(b, color);
            return b.ToMesh("Car");
        }

        /// <summary>Car in metres, forward = +y, standing on z = 0.</summary>
        static void AddCar(ColorMeshBuilder b, Color color)
        {
            Color glass = Hex(0x1F272D);
            b.AddBox(new Vector3(-0.9f, -2.2f, -1f), new Vector3(0.9f, 2.2f, -0.2f), color);
            b.AddBox(new Vector3(-0.78f, -1.7f, -1.4f), new Vector3(0.78f, 0.9f, -1f), glass);
            b.AddBox(new Vector3(-0.72f, -1.2f, -1.5f), new Vector3(0.72f, 0.2f, -1.4f), color);
        }

        Mesh PersonMesh(Color shirt)
        {
            var b = new ColorMeshBuilder { Transform = Matrix4x4.Scale(Vector3.one * metersToMm * peopleSize) };
            AddPerson(b, shirt);
            return b.ToMesh("Person");
        }

        /// <summary>Person in metres, standing on z = 0.</summary>
        static void AddPerson(ColorMeshBuilder b, Color shirt)
        {
            b.AddBox(new Vector3(-0.2f, -0.13f, -0.8f), new Vector3(0.2f, 0.13f, 0f), Hex(0x3B4252));
            b.AddBox(new Vector3(-0.32f, -0.18f, -1.45f), new Vector3(0.32f, 0.18f, -0.8f), shirt);
            b.AddEllipsoid(new Vector3(0f, 0f, -1.65f), Vector3.one * 0.2f, 6, 4, Hex(0x5B3A29));
        }

        void BuildHoleWalls()
        {
            // Inner faces lie exactly on the screen edges, like the cut through a wooden desk.
            float x = config.screenWidthMm / 2f, y = config.screenHeightMm / 2f, t = 12f;
            Color[] wood = { Hex(0x9A6B42), Hex(0xB98A5C), Hex(0xA67A4E), Hex(0xBD9064), Hex(0x8F6239) };
            // Less room light reaches the lower part of the hole.
            Color[] layers = Enumerable.Range(0, 20).Select(i => Shade(wood[i / 4], Mathf.Lerp(1.15f, 0.55f, i / 19f))).ToArray();
            var b = new ColorMeshBuilder();
            for (int i = 0; i < layers.Length; i++)
            {
                float z0 = wallDepthMm * i / layers.Length, z1 = wallDepthMm * (i + 1) / layers.Length;
                b.AddBox(new Vector3(-x - t, y, z0), new Vector3(x + t, y + t, z1), layers[i]);
                b.AddBox(new Vector3(-x - t, -y - t, z0), new Vector3(x + t, -y, z1), layers[i]);
                b.AddBox(new Vector3(-x - t, -y, z0), new Vector3(-x, y, z1), layers[i]);
                b.AddBox(new Vector3(x, -y, z0), new Vector3(x + t, y, z1), layers[i]);
            }
            b.ToObject("HoleWalls", transform, solidMaterial, ShadowCastingMode.Off);
        }

        void BuildWallLogos()
        {
            float x = config.screenWidthMm / 2f - 0.1f, y = config.screenHeightMm / 2f - 0.1f, z = wallDepthMm / 2f;
            float fit = wallDepthMm - 6f, aspect = logoMaterial.GetFloat("_Aspect");
            // Same placement on every wall: the logo runs along the wall and its lower edge points down into the hole.
            AddLogo("Top", new Vector3(0f, y, z), Vector3.right, fit * aspect, fit);
            AddLogo("Bottom", new Vector3(0f, -y, z), Vector3.left, fit * aspect, fit);
            AddLogo("Left", new Vector3(-x, 0f, z), Vector3.up, fit * aspect, fit);
            AddLogo("Right", new Vector3(x, 0f, z), Vector3.down, fit * aspect, fit);
        }

        void AddLogo(string side, Vector3 center, Vector3 right, float width, float height)
        {
            Vector3 up = Vector3.back; // out of the hole, towards the viewer
            Vector3 r = right * (width / 2f), u = up * (height / 2f), normal = Vector3.Cross(up, right);
            var mesh = new Mesh { name = "Logo" };
            mesh.vertices = new[] { center - r + u, center + r + u, center + r - u, center - r - u };
            mesh.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
            mesh.normals = new[] { normal, normal, normal, normal };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            GameObject go = MeshObject("Logo " + side, mesh, transform);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = logoMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        void BuildSky()
        {
            var clouds = new GameObject("Clouds").transform;
            clouds.SetParent(transform, false);
            for (int i = 0; i < cloudCount; i++)
            {
                // Spread evenly along x with a random offset, so there is never a wall of clouds.
                var center = new Vector3(Mathf.Lerp(-650f, 650f, (i + 0.5f) / cloudCount) + Range(-40f, 40f), Range(-230f, 100f), Range(120f, 260f));
                var go = new GameObject("Cloud");
                go.transform.SetParent(clouds, false);
                go.transform.localPosition = center;
                go.AddComponent<MeshFilter>().sharedMesh = CloudMesh(center.z);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = cloudMaterial;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var motion = go.AddComponent<SkyMotion>();
                motion.driftMmPerSec = new Vector3(Range(4f, 8f), 0f, 0f);
                motion.wrapXMm = 650f;
            }
        }

        /// <summary>Soft layers a few mm apart (they shift against each other) plus the shadow on the ground.</summary>
        Mesh CloudMesh(float cloudZ)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var half = new Vector2(Range(42f, 70f), Range(28f, 42f));

            void Layer(Vector3 offset, float scale, Color color)
            {
                int n = vertices.Count;
                foreach (Vector2 uv in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) })
                {
                    vertices.Add(offset + new Vector3(uv.x * half.x, uv.y * half.y, 0f) * scale);
                    uvs.Add(uv);
                    colors.Add(color);
                }
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }

            float seed = Range(0f, 1f);
            // Drawn back to front. The shadow plane lies just above the roofs, shifted along the sun direction.
            float drop = Mathf.Min(groundZMm - 45f, ZAt(26f)) - cloudZ;
            Vector3 sun = sunDirection / sunDirection.z;
            Layer(sun * drop, 1.05f, new Color(seed, 0f, 0f, 0.33f));
            for (int i = 0; i < 5; i++)
                Layer(new Vector3(0f, 0f, 10f - 5f * i), 1f - 0.1f * i, new Color(seed + 0.002f * i, 0.93f + 0.02f * i, 0f, 0.3f));

            var mesh = new Mesh { name = "Cloud" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A few gulls gliding in a circle between the window and the campus.</summary>
        void BuildGulls()
        {
            var b = new ColorMeshBuilder();
            const int count = 6;
            for (int i = 0; i < count; i++)
            {
                float turn = (i + Range(-0.25f, 0.25f)) / count;
                Vector2 at = Polar(turn, Range(42f, 75f));
                // Flying counterclockwise (forward = +y of the bird), banked towards the centre.
                b.Transform = Matrix4x4.TRS(new Vector3(at.x, at.y, Range(-30f, 30f)),
                    Quaternion.Euler(0f, 0f, turn * 360f) * Quaternion.Euler(0f, 18f, 0f), Vector3.one * 1.1f);
                AddGull(b);
            }
            GameObject flock = b.ToObject("Gulls", transform, movingMaterial);
            flock.transform.localPosition = new Vector3(20f, 45f, 200f);
            flock.AddComponent<SkyMotion>().spinDegPerSec = 14f;
        }

        /// <summary>Gull about 14 mm wide, forward = +y.</summary>
        static void AddGull(ColorMeshBuilder b)
        {
            Color white = Hex(0xF7F7F4), grey = Hex(0xC3C9CE), tip = Hex(0x33373B);
            b.AddEllipsoid(Vector3.zero, new Vector3(0.7f, 2.4f, 0.6f), 8, 6, white);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 front = new Vector3(0f, 1.1f, -0.2f), back = new Vector3(0f, -0.7f, -0.2f);
                Vector3 elbowF = new Vector3(3.4f * s, 1.7f, -1.2f), elbowB = new Vector3(3.4f * s, 0.1f, -1.2f);
                Vector3 endF = new Vector3(5.8f * s, 0.8f, -0.9f), endB = new Vector3(5.4f * s, -0.1f, -0.9f), point = new Vector3(7.2f * s, -0.7f, -0.7f);
                TwoSided(b, front, elbowF, elbowB, grey); TwoSided(b, front, elbowB, back, grey);
                TwoSided(b, elbowF, endF, endB, grey); TwoSided(b, elbowF, endB, elbowB, grey);
                TwoSided(b, endF, point, endB, tip);
            }
        }

        static void TwoSided(ColorMeshBuilder b, Vector3 p, Vector3 q, Vector3 r, Color color)
        {
            b.AddTriangle(p, q, r, color);
            b.AddTriangle(p, r, q, color);
        }

        GameObject MeshObject(string name, Mesh mesh, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = movingMaterial;
            return go;
        }

        float Range(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

        static bool NearRing(List<Vector2> ring, Vector2 p, float distance) =>
            NearLine(ring, p, distance) || CampusData.DistanceToSegment(p, ring[0], ring[ring.Count - 1]) < distance;

        static bool NearLine(List<Vector2> line, Vector2 p, float distance)
        {
            for (int i = 1; i < line.Count; i++) if (CampusData.DistanceToSegment(p, line[i - 1], line[i]) < distance) return true;
            return false;
        }

        static List<Vector2> Offset(List<Vector2> line, float d)
        {
            var result = new List<Vector2>(line.Count);
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 dir = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                result.Add(line[i] + new Vector2(-dir.y, dir.x) * d);
            }
            return result;
        }

        static Color Shade(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
