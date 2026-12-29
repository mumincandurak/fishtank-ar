using System.Collections.Generic;
using UnityEngine;

namespace FishTank
{
    /// <summary>Grid lookup that answers "is this point on (or too close to) a building or road?".</summary>
    public class ShapeIndex
    {
        const float CellM = 40f;

        struct Item { public List<Vector2> Polygon; public Vector2 A, B; public float Clearance; }

        readonly Dictionary<Vector2Int, List<Item>> _cells = new Dictionary<Vector2Int, List<Item>>();

        public void AddLine(List<Vector2> line, float clearance)
        {
            for (int i = 1; i < line.Count; i++)
                Insert(new Item { A = line[i - 1], B = line[i], Clearance = clearance }, Vector2.Min(line[i - 1], line[i]), Vector2.Max(line[i - 1], line[i]));
        }

        public void AddPolygon(List<Vector2> polygon, float clearance)
        {
            Vector2 min = polygon[0], max = polygon[0];
            foreach (Vector2 p in polygon) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            Insert(new Item { Polygon = polygon, Clearance = clearance }, min, max);
            AddLine(polygon, clearance);
            AddLine(new List<Vector2> { polygon[polygon.Count - 1], polygon[0] }, clearance);
        }

        public bool Hit(Vector2 p)
        {
            if (!_cells.TryGetValue(Cell(p), out List<Item> items)) return false;
            foreach (Item i in items)
                if (i.Polygon != null ? CampusData.Contains(i.Polygon, p) : CampusData.DistanceToSegment(p, i.A, i.B) < i.Clearance) return true;
            return false;
        }

        void Insert(Item item, Vector2 min, Vector2 max)
        {
            Vector2 pad = Vector2.one * item.Clearance;
            Vector2Int a = Cell(min - pad), b = Cell(max + pad);
            for (int x = a.x; x <= b.x; x++)
                for (int y = a.y; y <= b.y; y++)
                {
                    var key = new Vector2Int(x, y);
                    if (!_cells.TryGetValue(key, out List<Item> list)) _cells[key] = list = new List<Item>();
                    list.Add(item);
                }
        }

        static Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / CellM), Mathf.FloorToInt(p.y / CellM));
    }
}
