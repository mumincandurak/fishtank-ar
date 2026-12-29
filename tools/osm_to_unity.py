"""Convert raw_osm.json to Assets/FishTank/Data/campus.json (local metres) and draw a preview.

The campus south of the Marmaray line is centred in the window; the rest of the campus and the
neighbourhood fill the view from side angles. The map is rotated so that the railway is parallel to the screen's top edge: x = along the railway (roughly east), y = away from
the campus (roughly north), origin = centre of the region that the window shows head-on.
Polygons are flat arrays [x0, y0, x1, y1, ...], because Unity's JsonUtility has no nested arrays.
"""
import json
import math
import pathlib
import statistics

HERE = pathlib.Path(__file__).parent
OUT = HERE.parent / "Assets/FishTank/Data/campus.json"
EARTH_RADIUS_M = 6371008.8
METERS_PER_LEVEL = 3.5
DEFAULT_HEIGHT_M = 12.0
HEIGHT_BY_TYPE_M = {"apartments": 15.0, "house": 7.0, "industrial": 9.0, "roof": 5.0, "shed": 3.5, "greenhouse": 4.0}
ROAD_WIDTH_M = {"motorway": 12, "trunk": 11, "primary": 9, "secondary": 9, "tertiary": 8, "motorway_link": 6,
                "trunk_link": 6, "primary_link": 6, "secondary_link": 6, "tertiary_link": 6, "residential": 6,
                "unclassified": 7, "service": 6, "pedestrian": 5, "track": 3}
DEFAULT_ROAD_WIDTH_M = 2
HEIGHT_BY_PHOTO_M = {"Merkezi Amfi Binası": 6.0}
FOOT = {"footway", "pedestrian", "path", "steps", "cycleway"}
SKIP_ROADS = {"construction", "proposed", "services", "track"}
AREAS = {"grass", "forest", "farmland", "orchard", "grassland", "heath", "wood", "pitch", "water", "scrub", "meadow",
         "park", "garden", "cemetery", "residential", "industrial", "commercial", "retail", "construction",
         "brownfield", "military"}
REF_LAT, REF_LON = 40.80794, 29.35990   # any point on the campus; only fixes the projection
REGION_CENTER_BELOW_RAIL_M = 125        # window centre, measured from the railway
REGION_CENTER_X_M = -5
KEEP_X_M, KEEP_Y_M = 1700, 1500         # half size of the kept map
RAIL_HALF_LENGTH_M = 2600
TRAIN_HALF_LENGTH_M = 1500              # shorter, so the trains come back sooner
MM_PER_M = 1.54                         # preview only; Unity has its own metersToMm
GREEN = {"grass", "forest", "farmland", "orchard", "grassland", "heath", "wood", "pitch", "water"}


def number(text):
    try:
        return float(str(text).split()[0].replace(",", "."))
    except (ValueError, IndexError):
        return None


def building_height(tags):
    """Return (height in metres, where it came from)."""
    if tags.get("name") in HEIGHT_BY_PHOTO_M:
        return HEIGHT_BY_PHOTO_M[tags["name"]], "photo estimate"
    if (h := number(tags.get("height"))) is not None:
        return h, "height"
    if (levels := number(tags.get("building:levels"))) is not None:
        return max(levels, 1) * METERS_PER_LEVEL, "levels"
    return HEIGHT_BY_TYPE_M.get(tags["building"], DEFAULT_HEIGHT_M), "type default"


def roof_kind(tags, area, x, below_rail):
    """Roof look. OSM has no roof colours here, so these rules were written after looking at satellite photos.

    x and below_rail (metres south of the railway) do not depend on where the window is centred.
    """
    name, kind = tags.get("name", ""), tags["building"]
    if kind == "dormitory":
        return "white"
    if name == "Merkezi Amfi Binası":
        return "earth"  # earth-covered roof that slopes down to the lawn
    if name.startswith("BİM") or name.startswith("Sumer") or name == "Güzide Campus" and abs(x) < 100:
        return "white"
    if 130 < below_rail < 165 and 260 < x < 310:
        return "glass"  # greenhouse
    if name.startswith("Havacılık"):
        return "slate"
    if 445 < below_rail < 585 and abs(x) < 250 and not name and area > 1200:
        return "salmon"  # sports halls
    if kind in ("industrial", "roof", "commercial", "retail"):
        return "metal"
    on_campus_south = -460 < x < 460 and 0 < below_rail < 545
    if on_campus_south:
        return "dark" if x < -400 else "concrete"
    if kind == "university":
        return "tile" if x < -150 and area < 2500 else "concrete"
    return "tile" if area < 420 else "concrete"


def lonlat(geometry):
    return [(p["lon"], p["lat"]) for p in geometry]


def join_rings(ways):
    """Join relation member ways into closed rings."""
    ways, rings = [list(w) for w in ways], []
    while ways:
        ring = ways.pop()
        while ring[0] != ring[-1]:
            for i, w in enumerate(ways):
                if w[0] == ring[-1] or w[-1] == ring[-1]:
                    ways.pop(i)
                    ring += (w if w[0] == ring[-1] else w[::-1])[1:]
                    break
            else:
                break
        if ring[0] == ring[-1] and len(ring) >= 4:
            rings.append(ring)
    return rings


def signed_area(p):
    return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) / 2


def inside(pt, poly):
    x, y, hit = *pt, False
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        if (y0 > y) != (y1 > y) and x < (x1 - x0) * (y - y0) / (y1 - y0) + x0:
            hit = not hit
    return hit


def main():
    elements = json.loads((HERE / "raw_osm.json").read_text(encoding="utf-8"))["elements"]
    in_relation = {m["ref"] for e in elements if e["type"] == "relation"
                   for m in e["members"] if m["type"] == "way"}

    raw_buildings, raw_roads, raw_green, raw_rails = [], [], [], []
    for e in elements:
        tags = e.get("tags", {})
        if "railway" in tags:
            raw_rails.append((lonlat(e["geometry"]), tags))
        elif "building" in tags:
            if e["type"] == "relation":
                member = lambda role: join_rings([lonlat(m["geometry"]) for m in e["members"]
                                                  if m.get("role") == role and "geometry" in m])
                holes = member("inner")
                for outer in member("outer"):
                    raw_buildings.append((outer, [h for h in holes if inside(h[0], outer)], tags))
            elif e["id"] not in in_relation:
                raw_buildings.append((lonlat(e["geometry"]), [], tags))
        elif "highway" in tags:
            raw_roads.append((lonlat(e["geometry"]), tags))
        else:
            kind = next((tags[k] for k in ("natural", "leisure", "landuse") if tags.get(k) in AREAS), None)
            if tags.get("man_made") == "reservoir_covered":
                kind = "reservoir"  # concrete lid, no open water
            if kind:
                raw_green.append((lonlat(e["geometry"]), kind))

    k = math.radians(1) * EARTH_RADIUS_M

    def east_north(points):
        return [((lon - REF_LON) * k * math.cos(math.radians(REF_LAT)), (lat - REF_LAT) * k) for lon, lat in points]

    # Fit a line to the Marmaray tracks beside the campus; rotate so that it becomes horizontal.
    marmaray = [p for p, t in raw_rails if t.get("name") == "Marmaray"]
    near = [q for p in marmaray for q in east_north(p) if abs(q[0]) < 500]
    mx, my = (statistics.mean(c) for c in zip(*near))
    slope = sum((x - mx) * (y - my) for x, y in near) / sum((x - mx) ** 2 for x, _ in near)
    angle = -math.atan(slope)
    ca, sa = math.cos(angle), math.sin(angle)
    rail_y = mx * sa + my * ca
    ox, oy = REGION_CENTER_X_M, rail_y - REGION_CENTER_BELOW_RAIL_M

    def local(points):
        return [(x * ca - y * sa - ox, x * sa + y * ca - oy) for x, y in east_north(points)]

    def ring(points, ccw=True):
        p = local(points)
        if p[0] == p[-1]:
            p.pop()
        return p if (signed_area(p) > 0) == ccw else p[::-1]

    def flat(p):
        return [round(c, 2) for xy in p for c in xy]

    rail_line = REGION_CENTER_BELOW_RAIL_M
    buildings, sources = [], {}
    for outer, holes, tags in raw_buildings:
        points = ring(outer)
        is_station = tags["building"] == "train_station"
        cx, cy = (statistics.mean(c) for c in zip(*points))
        is_station = is_station and abs(cy - rail_line) < 40 and abs(cx) < 600
        if abs(cx) > KEEP_X_M or abs(cy) > KEEP_Y_M:
            continue
        height, source = building_height(tags)
        sources[source] = sources.get(source, 0) + 1
        roof = roof_kind(tags, signed_area(points), cx + REGION_CENTER_X_M, rail_line - cy)
        if source == "type default":  # sheds and small houses are not 12 m tall
            height = min(height, 4.0 if roof == "dark" or signed_area(points) < 150 else 7.0 if roof == "tile" else height)
        buildings.append({"name": "Marmaray istasyonu" if is_station else tags.get("name", ""),
                          "height": height, "roof": roof, "style": "",
                          "points": flat(points), "station": is_station,
                          "holes": [{"points": flat(ring(h, ccw=False))} for h in holes]})

    roads = []
    for p, t in raw_roads:
        points, kind = local(p), t["highway"]
        if kind in SKIP_ROADS or t.get("tunnel") == "yes":
            continue
        if t.get("service") == "parking_aisle":
            kind = "parking"
        # Cut the road where it leaves the kept area (a road can be cut into several pieces).
        piece = []
        for q in points + [None]:
            if q is not None and abs(q[0]) < KEEP_X_M and abs(q[1]) < KEEP_Y_M:
                piece.append(q)
                continue
            if len(piece) > 1:
                roads.append({"kind": kind, "width": ROAD_WIDTH_M.get(kind, DEFAULT_ROAD_WIDTH_M),
                              "cars": kind not in FOOT and t.get("service") is None,
                              "oneway": t.get("oneway") == "yes" or kind == "motorway" or t.get("junction") == "roundabout",
                              "points": flat(piece)})
            piece = []
    green = [{"kind": kind, "points": flat(ring(p))} for p, kind in raw_green if p[0] == p[-1]]
    green.sort(key=lambda g: -signed_area(list(zip(g["points"][::2], g["points"][1::2]))))

    def clip_rail(points, half=RAIL_HALF_LENGTH_M):
        return [q for q in points if abs(q[0]) < half]

    rails = [{"bridge": t.get("bridge") == "yes", "points": flat(clip_rail(local(p)))}
             for p, t in raw_rails if t["railway"] == "rail" and len(clip_rail(local(p))) > 1]
    platforms = [{"points": flat(ring(p))} for p, t in raw_rails
                 if t["railway"] == "platform" and abs(statistics.mean(x for x, _ in local(p))) < 600]
    # Continuous Marmaray tracks for the trains: start at each bridge piece and extend both ways, west to east.
    trains = []
    for bridge, _ in [(p, t) for p, t in raw_rails if t.get("name") == "Marmaray" and t.get("bridge") == "yes"]:
        chain, rest = list(bridge), [list(p) for p in marmaray if p != bridge]
        extended = True
        while extended:
            extended = False
            for i, w in enumerate(rest):
                for piece in (w, w[::-1]):
                    if piece[0] == chain[-1]:
                        chain += piece[1:]
                    elif piece[-1] == chain[0]:
                        chain = piece[:-1] + chain
                    else:
                        continue
                    rest.pop(i)
                    extended = True
                    break
                if extended:
                    break
        track = clip_rail(local(chain), TRAIN_HALF_LENGTH_M)
        trains.append({"points": flat(track if track[0][0] < track[-1][0] else track[::-1])})

    # Extra map features and hand-placed details, all in one list.
    details = []
    for e in json.loads((HERE / "raw_osm_extra.json").read_text(encoding="utf-8"))["elements"]:
        tags = e["tags"]
        kind = {"parking": "parking", "bench": "bench", "bicycle_rental": "canopy"}.get(tags.get("amenity"))
        if tags.get("highway") == "crossing":
            kind = "crossing"
        if "waterway" in tags and "tunnel" not in tags:
            kind = "stream" if tags["waterway"] == "river" else "ditch"
        if kind:
            points = lonlat(e["geometry"]) if "geometry" in e else [(e["lon"], e["lat"])]
            details.append({"kind": kind, "points": flat(ring(points) if kind == "parking" else local(points))})
    # Campus outline: only car parks inside it can have solar roofs.
    for e in json.loads((HERE / "raw_osm_campus.json").read_text(encoding="utf-8"))["elements"]:
        details.append({"kind": "campus", "points": flat(ring(lonlat(e["geometry"])))})
    placed = json.loads((HERE / "campus_details.json").read_text(encoding="utf-8"))

    def from_rail(p):
        return [round(v + (rail_line if i % 2 else -REGION_CENTER_X_M), 2) for i, v in enumerate(p)]

    details += [{"kind": d["kind"], "points": from_rail(d["points"])} for d in placed["details"]]
    # Buildings checked one by one against photos: look, height and (where the map is wrong) name.
    for s in placed["styles"]:
        x, y = from_rail(s["at"])
        def distance(b):
            px, py = b["points"][::2], b["points"][1::2]
            return math.hypot((min(px) + max(px)) / 2 - x, (min(py) + max(py)) / 2 - y)
        target = min(buildings, key=distance)
        assert distance(target) < 3, s
        target.update({k: v for k, v in s.items() if k != "at"})
    for extra in placed["buildings"]:
        x0, y0, x1, y1 = from_rail(extra["box"])
        buildings.append({k: v for k, v in extra.items() if k != "box"}
                         | {"points": [x0, y0, x1, y0, x1, y1, x0, y1], "station": False, "holes": []})
    # The solar field stands on a meadow, not on paved commercial ground.
    panel = next(d["points"] for d in details if d["kind"] == "solarfield") if any(d["kind"] == "solarfield" for d in details) else None
    for g in green:
        if panel and g["kind"] == "commercial" and inside(tuple(panel[:2]), list(zip(g["points"][::2], g["points"][1::2]))):
            g["kind"] = "grassland"
    for x0, y0, x1, y1 in map(from_rail, placed["courts"]):
        owner = next(b for b in buildings if inside(((x0 + x1) / 2, (y0 + y1) / 2), list(zip(b["points"][::2], b["points"][1::2]))))
        owner["holes"].append({"points": [x0, y0, x0, y1, x1, y1, x1, y0]})  # clockwise

    campus = {"attribution": "Map data © OpenStreetMap contributors (ODbL)",
              "rotationDeg": math.degrees(angle), "railY": rail_line,
              "buildings": buildings, "roads": roads, "green": green,
              "rails": rails, "platforms": platforms, "trainTracks": trains, "details": details}
    OUT.write_text(json.dumps(campus, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"rotated {math.degrees(angle):.1f} deg; {len(buildings)} buildings (height from {sources}), "
          f"{sum(len(b['holes']) for b in buildings)} courtyards, {len(roads)} roads "
          f"({sum(r['cars'] for r in roads)} for cars), {len(green)} green/water, {len(rails)} rail pieces, "
          f"{len(platforms)} platforms, train tracks {[len(t['points']) // 2 for t in trains]} points, "
          f"x {[(t['points'][0], t['points'][-2]) for t in trains]}")
    preview(campus)


ROOF_PREVIEW = {"congress": "#8b6f63", "concrete": "#a8a399", "tile": "#a85b45", "white": "#f2f2ee", "slate": "#4d5a63", "salmon": "#d98a78",
                "metal": "#c9ccce", "dark": "#5c5a58", "earth": "#7d7a4a", "glass": "#9fb9bd", "cream": "#e0d6c4",
                "shed": "#d9cbae", "bluegrey": "#a9b4b8"}


def preview(campus):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    from matplotlib.patches import Rectangle

    pairs = lambda v: list(zip(v[::2], v[1::2]))
    fig, ax = plt.subplots(figsize=(15, 9))
    ax.set_facecolor("#dfe8cf")
    colors = {"water": "#8ec5e8", "pitch": "#9fd3a8", "forest": "#9cc48a", "wood": "#9cc48a", "farmland": "#e2dcae"}
    for g in campus["green"]:
        ax.fill(*zip(*pairs(g["points"])), fc=colors.get(g["kind"], "#c3dfae"), ec="none")
    for r in campus["roads"]:
        ax.plot(*zip(*pairs(r["points"])), color="#ffffff" if r["width"] >= 5 else "#cbbfae", lw=r["width"] / 3)
    for r in campus["rails"]:
        ax.plot(*zip(*pairs(r["points"])), color="#444", lw=2)
    for r in campus["platforms"]:
        ax.fill(*zip(*pairs(r["points"])), fc="#999")
    for b in campus["buildings"]:
        p = pairs(b["points"])
        ax.fill(*zip(*p), fc=ROOF_PREVIEW[b["roof"]], ec="#40352f", lw=0.3)
        for h in b["holes"]:
            ax.fill(*zip(*pairs(h["points"])), fc="#e3ead6", ec="#5b3323", lw=0.5)
        if b["name"] and abs(p[0][0]) < 620 and -360 < p[0][1] < 330:
            x, y = (statistics.mean(c) for c in zip(*p))
            ax.text(x, y, b["name"][:26], fontsize=5, ha="center", va="center")
    # Ground area seen head-on: eye 450 mm, ground 700 mm deep, 344 x 194 mm screen.
    s = (450 + 700) / 450 / MM_PER_M
    ax.add_patch(Rectangle((-344 * s / 2, -194 * s / 2), 344 * s, 194 * s, fill=False, ec="#1d4ed8", lw=2))
    ax.text(-344 * s / 2, 194 * s / 2 + 8, "seen head-on through the window", color="#1d4ed8", fontsize=9)
    ax.set_xlim(-620, 620)
    ax.set_ylim(-360, 330)
    ax.set_aspect("equal")
    ax.set_title(f"GTU campus from OSM: {len(campus['buildings'])} buildings, metres, Marmaray at the top\n"
                 + campus["attribution"], fontsize=10)
    fig.tight_layout()
    fig.savefig(HERE / "campus_preview.png", dpi=110)


if __name__ == "__main__":
    main()
