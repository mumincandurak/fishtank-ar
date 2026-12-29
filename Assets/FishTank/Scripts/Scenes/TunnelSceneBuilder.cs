using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank
{
    /// <summary>
    /// Geometric consistency scene: a wireframe tunnel that starts exactly at the screen edges,
    /// cubes at known depths and a ground grid. Built at startup from ScreenConfig, in Unity mm.
    /// </summary>
    public class TunnelSceneBuilder : MonoBehaviour
    {
        public ScreenConfig config;
        public Material unlitMaterial;
        public Material litMaterial;
        public Material textMaterial;

        [Header("Tunnel (mm)")]
        public float tunnelDepthMm = 1000f;
        public float ringSpacingMm = 200f;
        public float lineWidthMm = 2f;
        public Color frontColor = new Color(1f, 0.85f, 0.1f);
        public Color tunnelColor = new Color(0.1f, 0.9f, 1f);

        [Header("Ground grid (mm)")]
        public float gridSpacingMm = 50f;
        public float gridDepthMm = 2000f;
        public float gridHalfWidthMm = 600f;
        public float gridLineWidthMm = 1f;
        public Color gridColor = new Color(0.25f, 0.4f, 0.35f);

        Transform _root;

        void Start() => Build();

        [ContextMenu("Rebuild (Play mode)")]
        public void Build()
        {
            if (!Application.isPlaying) return;
            if (_root != null) Destroy(_root.gameObject);
            _root = new GameObject("Tunnel").transform;
            _root.SetParent(transform, false);

            BuildTunnel();
            BuildGrid();
            // Depth = distance from the screen plane to the front face of the cube.
            BuildCube("10 cm", 100f, 40f, -90f, new Color(1f, 0.3f, 0.25f));
            BuildCube("50 cm", 500f, 80f, 100f, new Color(0.35f, 0.9f, 0.35f));
            BuildCube("2 m", 2000f, 250f, -20f, new Color(0.45f, 0.55f, 1f));
        }

        void BuildTunnel()
        {
            float x = config.screenWidthMm / 2f, y = config.screenHeightMm / 2f, w = lineWidthMm;

            // The outer side of every line lies on the tunnel wall, so the front ring touches the screen edge.
            var front = new BoxMeshBuilder();
            AddRing(front, x, y, 0f);
            AddMesh("FrontEdges", front, frontColor);

            var body = new BoxMeshBuilder();
            for (float z = ringSpacingMm; z < tunnelDepthMm - w; z += ringSpacingMm) AddRing(body, x, y, z);
            AddRing(body, x, y, tunnelDepthMm - w);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                {
                    float cx = sx * (x - w / 2f), cy = sy * (y - w / 2f);
                    body.AddBox(new Vector3(cx - w / 2f, cy - w / 2f, w), new Vector3(cx + w / 2f, cy + w / 2f, tunnelDepthMm - w));
                }
            AddMesh("TunnelLines", body, tunnelColor);
        }

        /// <summary>Rectangle outline whose front face is at depth z.</summary>
        void AddRing(BoxMeshBuilder b, float x, float y, float z)
        {
            float w = lineWidthMm, z1 = z + w;
            b.AddBox(new Vector3(-x, y - w, z), new Vector3(x, y, z1));
            b.AddBox(new Vector3(-x, -y, z), new Vector3(x, -y + w, z1));
            b.AddBox(new Vector3(-x, -y + w, z), new Vector3(-x + w, y - w, z1));
            b.AddBox(new Vector3(x - w, -y + w, z), new Vector3(x, y - w, z1));
        }

        void BuildGrid()
        {
            // Lines lie just below the tunnel floor plane y = -h/2.
            float top = -config.screenHeightMm / 2f, bottom = top - gridLineWidthMm, half = gridLineWidthMm / 2f;
            var grid = new BoxMeshBuilder();
            int nx = Mathf.FloorToInt(gridHalfWidthMm / gridSpacingMm);
            for (int i = -nx; i <= nx; i++)
                grid.AddBox(new Vector3(i * gridSpacingMm - half, bottom, 0f), new Vector3(i * gridSpacingMm + half, top, gridDepthMm));
            int nz = Mathf.FloorToInt(gridDepthMm / gridSpacingMm);
            float xMax = nx * gridSpacingMm;
            for (int i = 0; i <= nz; i++)
                grid.AddBox(new Vector3(-xMax, bottom, i * gridSpacingMm), new Vector3(xMax, top, i * gridSpacingMm + gridLineWidthMm));
            AddMesh("GroundGrid", grid, gridColor);
        }

        void BuildCube(string label, float depth, float size, float x, Color color)
        {
            float floor = -config.screenHeightMm / 2f;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.name = "Cube " + label;
            cube.transform.SetParent(_root, false);
            cube.transform.localPosition = new Vector3(x, floor + size / 2f, depth + size / 2f);
            cube.transform.localScale = Vector3.one * size;
            cube.GetComponent<MeshRenderer>().material = Tinted(litMaterial, color);

            var text = new GameObject("Label " + label).AddComponent<TextMesh>();
            text.transform.SetParent(_root, false);
            text.transform.localPosition = new Vector3(x, floor + size * 1.1f, depth);
            text.text = label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 96;
            text.characterSize = 10f * (size * 0.4f) / text.fontSize; // about 0.4 cube sizes tall
            text.anchor = TextAnchor.LowerCenter;
            text.color = Color.white;
            Material m = Tinted(textMaterial, Color.white);
            m.mainTexture = text.font.material.mainTexture;
            text.GetComponent<MeshRenderer>().material = m;
        }

        void AddMesh(string name, BoxMeshBuilder builder, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().mesh = builder.ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.material = Tinted(unlitMaterial, color);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Material Tinted(Material source, Color color) => new Material(source) { color = color };
    }
}
