using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FishTank
{
    /// <summary>Buildings modelled individually after photos: Aerospace (two hangars), Electronics/Civil and Computer Engineering.</summary>
    public partial class CampusWorldBuilder
    {
        static readonly Color Anthracite = Hex(0x30353A), RoofMetal = Hex(0x59626A), Panel = Hex(0xF1F1EE), Wood = Hex(0xA9713F), Stone = Hex(0xD6D3CB), Slab = Hex(0xBFBDB5);

        /// <summary>Local frame of a building in metres: x across, y along, z = -height (heights exaggerated).</summary>
        Matrix4x4 BuildingFrame(Vector2 center, float angle) => Matrix4x4.TRS(new Vector3(center.x * metersToMm, center.y * metersToMm, groundZMm),
            Quaternion.Euler(0f, 0f, angle), new Vector3(metersToMm, metersToMm, metersToMm * heightExaggeration));

        static Vector3 V(float x, float y, float h) => new Vector3(x, y, -h);

        static void Block(ColorMeshBuilder b, float x0, float x1, float y0, float y1, float h0, float h1, Color color) =>
            b.AddBox(new Vector3(x0, y0, -h1), new Vector3(x1, y1, -h0), color);

        /// <summary>Convex face, turned so that its front looks towards the given side.</summary>
        static void Face(ColorMeshBuilder b, Vector3 towards, Color color, params Vector3[] p)
        {
            if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), towards) < 0f) p = p.Reverse().ToArray();
            for (int i = 2; i < p.Length; i++) b.AddTriangle(p[0], p[i - 1], p[i], color);
        }

        // ---------------------------------------------------------------- Aerospace

        void AddAerospace(ColorMeshBuilder b, CampusData.Building building)
        {
            List<Vector2> ring = building.ToList();
            Vector2 min = ring.Aggregate(Vector2.Min), max = ring.Aggregate(Vector2.Max), size = max - min, center = (min + max) / 2f;
            bool main = size.y > size.x;
            b.Transform = BuildingFrame(center, main ? 0f : 90f);
            if (main) AddMainHangar(b, size.x / 2f, size.y / 2f);
            else AddSmallHangar(b, size.y / 2f, size.x / 2f);
            b.Transform = Matrix4x4.identity;
            if (!main) return;

            // Trees in the planters of the inner street, seen through the glass ridge.
            for (int i = -2; i <= 2; i++)
                b.AddFoliage(new Vector3(center.x * metersToMm, (center.y + 2f + i * 10f) * metersToMm, ZAt(3.2f)), new Vector3(2f, 2f, 5f) * metersToMm * 0.9f, 8, 5, Hex(0x5F8F3E), _rng);
        }

        /// <summary>"A hangar in a hangar": an outer gable shell over two inner blocks, with a street running through between them.</summary>
        void AddMainHangar(ColorMeshBuilder b, float w, float l)
        {
            const float eave = 10.5f, ridge = 16.5f, street = 5.5f, end = 3.5f;
            // Deck, and the street that continues outside at both ends.
            Block(b, -w, w, -l, l, 0f, 0.5f, Slab);
            Block(b, -street, street, -l - 9f, l + 9f, 0f, 0.6f, Hex(0xD3D0C7));
            for (int i = -2; i <= 2; i++) Block(b, -1.2f, 1.2f, 2f + i * 10f - 1.6f, 2f + i * 10f + 1.6f, 0.6f, 0.9f, Hex(0x5B4B35));
            for (int i = 0; i < 14; i++)
            {
                float x = Range(1.6f, 4.8f) * (i % 2 == 0 ? 1f : -1f), y = Range(-l, l);
                Block(b, x - 0.5f, x + 0.5f, y - 0.4f, y + 0.4f, 0.6f, 2.6f, ShirtColors[_rng.Next(ShirtColors.Length)]);
            }

            foreach (float s in new[] { -1f, 1f })
            {
                // Inner block with white panels and dark steel frames towards the street.
                float inner = s * street, outer = s * (w - 0.8f);
                Block(b, Mathf.Min(inner, outer), Mathf.Max(inner, outer), -l + end, l - end, 0.5f, 10.2f, Panel);
                for (float y = -l + end; y <= l - end + 0.1f; y += 7f) Block(b, inner - 0.25f, inner + 0.25f, y - 0.25f, y + 0.25f, 0.5f, 10.4f, Anthracite);
                foreach (float h in new[] { 3.7f, 7.1f }) Block(b, Mathf.Min(inner, inner - s * 0.9f), Mathf.Max(inner, inner - s * 0.9f), -l + end, l - end, h, h + 0.4f, Anthracite);

                // End faces: white panel beside the street, glass outside, floors marked by dark beams.
                foreach (float e in new[] { -1f, 1f })
                {
                    float y = e * (l - end + 0.15f), mid = s * (street + 5f);
                    float RoofUnder(float x) => Mathf.Lerp(ridge, eave, Mathf.Abs(x) / w) - 0.7f;
                    Vector3 towards = Vector3.up * e;
                    Face(b, towards, Panel, V(inner, y, 0.5f), V(mid, y, 0.5f), V(mid, y, RoofUnder(mid)), V(s * (street + 2.5f), y, RoofUnder(mid)), V(inner, y, 10.4f));
                    Face(b, towards, DarkGlass, V(mid, y, 0.5f), V(outer, y, 0.5f), V(outer, y, RoofUnder(outer)), V(mid, y, RoofUnder(mid)));
                    foreach (float h in new[] { 3.7f, 7.1f })
                        Block(b, Mathf.Min(inner, s * w), Mathf.Max(inner, s * w), Mathf.Min(y, y + e * 0.4f), Mathf.Max(y, y + e * 0.4f), h, h + 0.45f, Anthracite);
                    foreach (float x in new[] { inner, mid, s * (w - 0.3f) })
                        Block(b, x - 0.25f, x + 0.25f, Mathf.Min(y, y + e * 0.4f), Mathf.Max(y, y + e * 0.4f), 0f, RoofUnder(x), Anthracite);
                    for (int k = 1; k < 4; k++)
                    {
                        float x = Mathf.Lerp(mid, outer, k / 4f);
                        Block(b, x - 0.08f, x + 0.08f, Mathf.Min(y, y + e * 0.2f), Mathf.Max(y, y + e * 0.2f), 0.5f, RoofUnder(x), Hex(0x77818A));
                    }
                }
            }

            // Wooden steps with the viewing platform at the southern end, entrance canopy at the northern end.
            for (int i = 0; i < 9; i++) Block(b, -street + 0.4f, street - 0.4f, -l + 3f + i * 1.2f, -l + 4.2f + i * 1.2f, 3.6f, 4f + i * 0.45f, i % 2 == 0 ? Wood : Shade(Wood, 0.85f));
            Block(b, street, w - 1f, l - end, l + 0.5f, 3.6f, 3.9f, Anthracite);

            // East side: metal cladding above a glazed ground floor. West side: three glazed floors with wooden bands.
            Block(b, w - 0.6f, w, -l, l, 3.7f, eave, Anthracite);
            Block(b, w - 0.8f, w - 0.6f, -l + end, l - end, 0.6f, 3.7f, DarkGlass);
            for (float y = -l + 1f; y < l; y += 1.6f) Block(b, w, w + 0.12f, y - 0.14f, y + 0.14f, 3.7f, eave, Hex(0x4B5258));
            Block(b, -w + 0.4f, -w + 0.8f, -l + end, l - end, 0.6f, eave, DarkGlass);
            foreach (float h in new[] { 3.4f, 6.9f }) Block(b, -w - 0.15f, -w + 0.5f, -l + 1f, l - 1f, h, h + 1.2f, Wood);
            for (float y = -l + 0.4f; y <= l; y += 5.6f)
            {
                Block(b, w - 0.6f, w, y - 0.25f, y + 0.25f, 0f, 3.8f, Anthracite);
                Block(b, -w, -w + 0.6f, y - 0.25f, y + 0.25f, 0f, eave, Anthracite);
            }

            AddGableRoof(b, w + 0.6f, l, eave, ridge, 2.6f, -l * 0.52f, l * 0.52f);
        }

        /// <summary>Metal gable roof with standing seams. The ridge is open (glazing bars only) between open0 and open1.</summary>
        void AddGableRoof(ColorMeshBuilder b, float w, float l, float eave, float ridge, float openHalf, float open0, float open1)
        {
            const float thick = 0.55f;
            float H(float x) => Mathf.Lerp(ridge, eave, Mathf.Abs(x) / w);
            foreach (float s in new[] { -1f, 1f })
            {
                void Plate(float x0, float x1, float y0, float y1)
                {
                    Face(b, Vector3.back, RoofMetal, V(s * x0, y0, H(x0)), V(s * x1, y0, H(x1)), V(s * x1, y1, H(x1)), V(s * x0, y1, H(x0)));
                    Face(b, Vector3.forward, Hex(0x3A3F44), V(s * x0, y0, H(x0) - thick), V(s * x1, y0, H(x1) - thick), V(s * x1, y1, H(x1) - thick), V(s * x0, y1, H(x0) - thick));
                }
                Plate(openHalf, w, -l, l);
                Plate(0f, openHalf, -l, open0);
                Plate(0f, openHalf, open1, l);
                // Fascia at the gables and the eaves.
                foreach (float e in new[] { -1f, 1f })
                    Face(b, Vector3.up * e, Anthracite, V(0f, e * l, ridge), V(s * w, e * l, eave), V(s * w, e * l, eave - 0.9f), V(0f, e * l, ridge - 0.9f));
                Face(b, Vector3.right * s, Anthracite, V(s * w, -l, eave), V(s * w, l, eave), V(s * w, l, eave - 0.6f), V(s * w, -l, eave - 0.6f));

                for (float y = -l + 0.8f; y < l; y += 1.6f)
                {
                    float from = y > open0 && y < open1 ? openHalf : 0f;
                    Face(b, Vector3.back, Hex(0x6A747C), V(s * from, y - 0.13f, H(from) + 0.06f), V(s * w, y - 0.13f, eave + 0.06f), V(s * w, y + 0.13f, eave + 0.06f), V(s * from, y + 0.13f, H(from) + 0.06f));
                }
                if (open1 <= open0) continue;
                // Raised kerb, glazing bars and a middle rail of the roof light.
                float x0m = s * openHalf - 0.2f, top = ridge + 0.5f;
                Block(b, x0m, x0m + 0.4f, open0, open1, H(openHalf) - 0.4f, H(openHalf) + 0.8f, Hex(0xAEB6BB));
                for (float y = open0; y <= open1 + 0.1f; y += 2.4f)
                    Face(b, Vector3.back, Hex(0xC9D3D8), V(0f, y - 0.14f, top), V(s * openHalf, y - 0.14f, H(openHalf) + 0.8f), V(s * openHalf, y + 0.14f, H(openHalf) + 0.8f), V(0f, y + 0.14f, top));
            }
            if (open1 > open0) Block(b, -0.18f, 0.18f, open0, open1, ridge + 0.2f, ridge + 0.55f, Hex(0xC9D3D8));
        }

        /// <summary>Block B: one dark gable hall on a raised deck, glazed at both ends.</summary>
        void AddSmallHangar(ColorMeshBuilder b, float w, float l)
        {
            const float eave = 6f, ridge = 9.5f, end = 3f;
            Block(b, -w - 0.5f, w + 0.5f, -l - 3f, l + 3f, 0.3f, 0.8f, Slab);
            foreach (float s in new[] { -1f, 1f })
            {
                Block(b, Mathf.Min(s * w, s * (w - 0.5f)), Mathf.Max(s * w, s * (w - 0.5f)), -l, l, 0.8f, eave, Anthracite);
                for (float y = -l + 1f; y < l; y += 1.6f) Block(b, Mathf.Min(s * w, s * (w + 0.12f)), Mathf.Max(s * w, s * (w + 0.12f)), y - 0.14f, y + 0.14f, 0.8f, eave, Hex(0x4B5258));
                // Strip of windows near the middle of the long sides.
                Block(b, Mathf.Min(s * w, s * (w + 0.2f)), Mathf.Max(s * w, s * (w + 0.2f)), -l * 0.4f, l * 0.35f, 1.3f, 3.6f, DarkGlass);
                foreach (float e in new[] { -1f, 1f })
                {
                    float y = e * (l - end);
                    float H(float x) => Mathf.Lerp(ridge, eave, x / w) - 0.6f;
                    Face(b, Vector3.up * e, DarkGlass, V(0f, y, 0.8f), V(s * w * 0.55f, y, 0.8f), V(s * w * 0.55f, y, H(w * 0.55f)), V(0f, y, H(0f)));
                    Face(b, Vector3.up * e, Panel, V(s * w * 0.55f, y, 0.8f), V(s * w * 0.95f, y, 0.8f), V(s * w * 0.95f, y, H(w * 0.95f)), V(s * w * 0.55f, y, H(w * 0.55f)));
                    Block(b, s * w * 0.55f - 0.25f, s * w * 0.55f + 0.25f, Mathf.Min(y, y + e * 0.4f), Mathf.Max(y, y + e * 0.4f), 0.8f, H(w * 0.55f), Anthracite);
                }
            }
            AddGableRoof(b, w + 0.5f, l, eave, ridge, 0f, 0f, 0f);
        }

        // ---------------------------------------------------------------- Electronics / Civil and Computer Engineering

        /// <summary>Glass panels between two heights along one wall (outline is counter-clockwise, so the outside is on the right).</summary>
        void AddPanels(ColorMeshBuilder b, Vector2 p, Vector2 q, float low, float high, float spacing, float width, Color frame, Color glass)
        {
            float length = Vector2.Distance(p, q);
            int count = Mathf.FloorToInt(length / spacing);
            Vector2 dir = (q - p) / length, n = new Vector2(dir.y, -dir.x);
            Vector3 At(Vector2 c, float h) => new Vector3(c.x * metersToMm, c.y * metersToMm, ZAt(h));
            void Pane(Vector2 c, float half, float h0, float h1, float proud, Color color)
            {
                Vector2 u = c - dir * half + n * proud, v = c + dir * half + n * proud;
                b.AddQuad(At(u, h1), At(v, h1), At(v, h0), At(u, h0), color);
            }
            for (int i = 0; i < count; i++)
            {
                Vector2 c = p + dir * (length * (i + 0.5f) / count);
                Pane(c, width / 2f + 0.3f, low - 0.3f, high + 0.3f, 0.12f, frame);
                Pane(c, width / 2f, low, high, 0.2f, glass);
                // Thin glazing bars.
                for (float x = 1.3f; x < width; x += 1.3f) Pane(c + dir * (x - width / 2f), 0.07f, low, high, 0.26f, Hex(0x7C8890));
                for (float h = low + 1.4f; h < high - 0.4f; h += 1.4f) Pane(c, width / 2f, h - 0.07f, h + 0.07f, 0.26f, Hex(0x7C8890));
            }
        }

        static Vector2 Outward(Vector2 p, Vector2 q) => new Vector2(q.y - p.y, p.x - q.x).normalized;

        /// <summary>Pale stone box: square windows on the top floor, tall glass between pillars below, slender fins on the south side.</summary>
        void AddElectronicsWalls(ColorMeshBuilder b, CampusData.Building building)
        {
            List<Vector2> ring = building.ToList();
            float h = building.height;
            b.AddWalls(Scaled(building), ZAt(h), groundZMm, Stone);
            foreach (CampusData.Shape hole in building.holes)
            {
                b.AddWalls(Scaled(hole), ZAt(h), groundZMm, Stone);
                List<Vector2> r = hole.ToList();
                for (int i = 0; i < r.Count; i++)
                    foreach (float low in new[] { 1.2f, 5.5f, 9.8f }) AddPanels(b, r[i], r[(i + 1) % r.Count], low, low + 2.4f, 4f, 2.6f, White, DarkGlass);
            }
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 p = ring[i], q = ring[(i + 1) % ring.Count], n = Outward(p, q);
                if (Vector2.Distance(p, q) < 6f) continue;
                if (n.y < -0.7f) AddPanels(b, p, q, 1f, h - 2.2f, 3.6f, 2f, Stone, DarkGlass);
                else
                {
                    AddPanels(b, p, q, h - 4.2f, h - 1.4f, 5.2f, 3.5f, White, DarkGlass);
                    AddPanels(b, p, q, 0.8f, h - 5.8f, 10f, 8.4f, Stone, DarkGlass);
                }
            }
            Vector2 min = ring.Aggregate(Vector2.Min), max = ring.Aggregate(Vector2.Max);
            // Brown entrance panel with steps on the east side, slatted canopy on the north side.
            Box(b, max.x, min.y + 15f, max.x + 0.7f, min.y + 21f, 0f, h - 5.6f, Hex(0x8A4B2C));
            for (int i = 0; i < 4; i++) Box(b, max.x, min.y + 23f, max.x + 5f - i, min.y + 35f, i * 0.3f, (i + 1) * 0.3f, Shade(Slab, 1f + i * 0.04f));
            for (float x = min.x + 8f; x < max.x - 6f; x += 1.5f) Box(b, x, max.y, x + 0.6f, max.y + 6f, 4f, 4.4f, Hex(0x7A5A43));
            Box(b, min.x + 7f, max.y + 5.6f, max.x - 5.5f, max.y + 6.4f, 3.8f, 4.5f, Stone);
            foreach (float x in new[] { min.x + 7f, max.x - 6.3f }) Box(b, x, max.y + 5.6f, x + 0.8f, max.y + 6.4f, 0f, 3.8f, Stone);
        }

        /// <summary>Cream building; the entrance is a brick-red block with framed windows above a colonnade with turquoise glass.</summary>
        void AddComputerWalls(ColorMeshBuilder b, CampusData.Building building)
        {
            Color cream = Hex(0xEFE9DA), turquoise = Hex(0x3E858E);
            float h = building.height, m = metersToMm;
            foreach (List<Vector2> r in building.holes.Select(x => x.ToList()).Prepend(building.ToList()))
            {
                List<Vector2> scaled = r.Select(p => p * m).ToList();
                b.AddWalls(scaled, ZAt(h), groundZMm, cream);
                b.AddWindows(scaled, ZAt(h), groundZMm, 3.5f * m * heightExaggeration, 4.4f * m, 2f * m, 0.12f * m, White, Hex(0x3A5A68));
            }
            List<Vector2> ring = building.ToList();
            Vector2 min = ring.Aggregate(Vector2.Min), max = ring.Aggregate(Vector2.Max);
            float y0 = (min.y + max.y) / 2f - 12f, y1 = y0 + 24f, x0 = max.x, x1 = max.x + 3.5f;
            Box(b, x0 - 2f, y0, x1, y1, 8.4f, h - 0.4f, Brick);
            Box(b, x0 - 2f, y0 - 0.3f, x1 + 0.3f, y1 + 0.3f, h - 0.4f, h + 0.3f, cream);
            Box(b, x0 - 2f, y0 - 0.3f, x1 + 0.3f, y1 + 0.3f, 7.7f, 8.4f, cream);
            AddPanels(b, new Vector2(x1, y0), new Vector2(x1, y1), 9.8f, 12f, 4.8f, 2.2f, cream, Hex(0x5C93A8));
            AddPanels(b, new Vector2(x0 + 0.3f, y0), new Vector2(x0 + 0.3f, y1), 0.6f, 7.4f, 4.8f, 4.2f, Brick, turquoise);
            for (int i = 0; i <= 5; i++)
            {
                float y = Mathf.Lerp(y0 + 0.5f, y1 - 0.5f, i / 5f);
                Box(b, x1 - 1f, y - 0.5f, x1, y + 0.5f, 0f, 7.7f, cream);
            }
            for (int i = 0; i < 3; i++) Box(b, x0, y0, x1 + 3f - i, y1, i * 0.25f, (i + 1) * 0.25f, Shade(Slab, 1f + i * 0.05f));
        }
    }
}
