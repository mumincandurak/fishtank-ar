"""Download the GTU campus and its surroundings from OpenStreetMap (Overpass API) into raw_osm*.json."""
import json
import pathlib
import sys
import urllib.error
import urllib.parse
import urllib.request

SERVERS = [
    "https://overpass-api.de/api/interpreter",
    "https://overpass.kumi.systems/api/interpreter",
]
# The campus and its surroundings (south, west, north, east). "out geom" inlines the coordinates.
BBOX = "40.793,29.338,40.822,29.381"
QUERY = f"""
[out:json][timeout:50];
(
  way["building"]({BBOX});
  relation["building"]({BBOX});
  way["highway"]({BBOX});
  way["landuse"]({BBOX});
  way["leisure"]({BBOX});
  way["natural"]({BBOX});
);
out geom;
way["railway"~"^(rail|platform)$"](40.785,29.325,40.830,29.395);
out geom;
"""


# Small things around the campus: streams, car parks, zebra crossings, benches.
EXTRA_BBOX = "40.800,29.350,40.815,29.372"
EXTRA_QUERY = f"""
[out:json][timeout:50];
(
  way["waterway"]({EXTRA_BBOX});
  way["amenity"="parking"]({EXTRA_BBOX});
  node["amenity"~"^(bench|bicycle_rental)$"]({EXTRA_BBOX});
  node["highway"="crossing"]({EXTRA_BBOX});
);
out geom;
"""


# Outline of the campus itself.
CAMPUS_QUERY = f"""
[out:json][timeout:50];
nwr["amenity"="university"]({EXTRA_BBOX});
out geom;
"""


def fetch(query, name):
    out = pathlib.Path(__file__).with_name(name)
    body = urllib.parse.urlencode({"data": query}).encode()
    for url in SERVERS:
        request = urllib.request.Request(url, body, {"User-Agent": "osm-campus-fetch/1.0"})
        try:
            with urllib.request.urlopen(request, timeout=60) as response:
                data = json.load(response)
        except (urllib.error.URLError, TimeoutError, ValueError) as error:
            print(f"{url}: {error}", file=sys.stderr)
            continue
        if data.get("remark"):
            print(f"{url}: {data['remark']}", file=sys.stderr)
            continue
        out.write_text(json.dumps(data, ensure_ascii=False), encoding="utf-8")
        print(f"{len(data['elements'])} elements -> {out}")
        return
    sys.exit("All Overpass servers failed.")


if __name__ == "__main__":
    fetch(QUERY, "raw_osm.json")
    fetch(EXTRA_QUERY, "raw_osm_extra.json")
    fetch(CAMPUS_QUERY, "raw_osm_campus.json")
