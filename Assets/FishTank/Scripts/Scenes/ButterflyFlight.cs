using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>
    /// The butterfly of the GTU logo comes to life: it rises from the campus with a small swarm, flies out of the
    /// screen (z_W > 0), circles in front of it and dives back. P sends it out or away.
    /// Positions are world-fixed (W, mm). Only the part in front of the screen depends on the eye: the animals
    /// drift towards the viewer with a delay and stay low enough that the whole animal stays inside the viewing frustum and is never cut off by the screen edge.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the eye provider, before the off-axis camera
    public class ButterflyFlight : MonoBehaviour
    {
        public OffAxisCamera window;
        public Material wingMaterial, bodyMaterial;
        public bool flying = true;
        public float wingLengthMm = 30f;
        public int swarmCount = 16;

        const float PeriodSec = 36f, RiseSec = 7.5f, WingAspect = 964f / 655f;
        /// <summary>Lowest point of a butterfly below its centre, in radii (the wings never hang far down).</summary>
        public const float Below = 0.7f;

        // Closed path: seconds, then position in W (z > 0 is in front of the screen).
        static readonly Vector4[] Path =
        {
            new Vector4(0f, -150f, -60f, -610f), new Vector4(3f, 60f, -90f, -600f), new Vector4(6f, 170f, 40f, -560f),
            new Vector4(8.5f, 60f, 90f, -430f), new Vector4(10.5f, -70f, 40f, -270f), new Vector4(12.3f, -20f, -20f, -110f),
            new Vector4(14f, 45f, 5f, 15f), new Vector4(16f, 60f, 30f, 95f), new Vector4(18.2f, -5f, 42f, 120f),
            new Vector4(20.4f, -70f, 18f, 95f), new Vector4(22.4f, -25f, -12f, 80f), new Vector4(24.6f, 30f, 14f, 130f),
            new Vector4(27f, 0f, 22f, 150f), new Vector4(29f, -45f, 15f, 60f), new Vector4(31f, -95f, 5f, -170f), new Vector4(33.5f, -210f, -20f, -480f)
        };

        class Flyer
        {
            public Transform root, left, right;
            public float delay, size, phase, rate, maxK;
            public Vector3 offset;
        }

        readonly List<Flyer> _flyers = new List<Flyer>();
        float _time = RiseSec;
        Vector2 _lean;
        bool _leanSet;
        Mesh _wing, _body;

        /// <summary>
        /// Largest k = z_top / e_z for an object at base + lean·k, so that its part in front of the screen lies inside
        /// the frustum from eye e. At height z the visible rectangle has the centre e·k and the half-size (1 − k)·(w/2, h/2).
        /// Every screen edge gives a linear limit for the top of the object and one for its lowest point.
        /// </summary>
        public static float MaxDepthRatio(Vector2 at, Vector2 lean, float radius, Vector3 eyeW, float w, float h)
        {
            float k = 0.6f; // never closer to the eye than this share of its distance
            float d = (1f + Below) * radius / eyeW.z;
            foreach (float s in new[] { -1f, 1f })
            {
                k = Limit(k, d, w / 2f, s * at.x, s * lean.x, s * eyeW.x, radius);
                k = Limit(k, d, h / 2f, s * at.y, s * lean.y, s * eyeW.y, radius);
            }
            return k;
        }

        static float Limit(float k, float d, float half, float p, float lean, float e, float radius)
        {
            // Top of the object:  p + lean·k + radius <= e·k + (1 − k)·half   <=>   k·slope <= room
            float slope = half - e + lean, room = Mathf.Max(0f, half - radius - p);
            if (slope > 0f) k = Mathf.Min(k, room / slope);

            // The lowest part in front of the screen has the ratio max(k − d, 0).
            // While the object still crosses the screen (k < d), it must fit into the screen itself: lean·k <= room.
            if (lean * d > room) return Mathf.Min(k, room / lean);
            // Completely in front: k·slope <= room + d·(half − e)
            return slope > 0f ? Mathf.Min(k, (room + d * (half - e)) / slope) : k;
        }

        /// <summary>
        /// Position in W at a time. lean is the sideways shift per depth ratio: it takes the animal towards the viewer,
        /// because the visible space in front of the screen narrows towards the eye. maxK limits how far it comes out.
        /// </summary>
        public static Vector3 PointAt(float t, Vector3 offset, Vector2 lean, float radius, Vector3 eyeW, float w, float h, ref float maxK)
        {
            Vector3 p = PathPoint(t);
            p += offset * Mathf.Lerp(1f, 3f, -p.z / 500f); // the swarm is wider above the campus

            // Near and in front of the screen the object must also fit between the edges.
            float fit = Mathf.InverseLerp(-radius - 60f, -radius, p.z);
            p.x = Mathf.Lerp(p.x, Mathf.Clamp(p.x, radius - w / 2f, w / 2f - radius), fit);
            p.y = Mathf.Lerp(p.y, Mathf.Clamp(p.y, radius - h / 2f, h / 2f - radius), fit);
            maxK = Mathf.Min(maxK, MaxDepthRatio(p, lean, radius, eyeW, w, h));
            float top = SmoothMin(p.z + radius, maxK * eyeW.z, 15f), k = Mathf.Max(0f, top / eyeW.z);
            return new Vector3(p.x + lean.x * k, p.y + lean.y * k, top - radius);
        }

        /// <summary>Minimum with a rounded corner; never above either value.</summary>
        static float SmoothMin(float a, float b, float range)
        {
            float d = Mathf.Max(range - Mathf.Abs(a - b), 0f) / range;
            return Mathf.Min(a, b) - d * d * range * 0.25f;
        }

        static Vector3 PathPoint(float t)
        {
            t = Mathf.Repeat(t, PeriodSec);
            int n = Path.Length, i = n - 1;
            while (Path[i].x > t) i--;
            float Time(int k) => Path[(k % n + n) % n].x + PeriodSec * Mathf.Floor(k / (float)n);
            Vector3 P(int k) { Vector4 v = Path[(k % n + n) % n]; return new Vector3(v.y, v.z, v.w); }
            Vector3 Slope(int k) => (P(k + 1) - P(k - 1)) / (Time(k + 1) - Time(k - 1));
            // Cubic Hermite with the real time step, so that the speed has no jumps.
            float dt = Time(i + 1) - Time(i), u = (t - Time(i)) / dt, u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * P(i) + (u3 - 2f * u2 + u) * dt * Slope(i) + (3f * u2 - 2f * u3) * P(i + 1) + (u3 - u2) * dt * Slope(i + 1);
        }

        void Start()
        {
            _wing = WingMesh();
            var b = new ColorMeshBuilder();
            Color dark = new Color(0.13f, 0.12f, 0.16f);
            b.AddEllipsoid(new Vector3(0f, -0.06f, 0f), new Vector3(0.045f, 0.3f, 0.05f), 10, 8, dark);
            b.AddEllipsoid(new Vector3(0f, 0.27f, -0.01f), new Vector3(0.055f, 0.06f, 0.055f), 10, 6, dark);
            foreach (float s in new[] { -1f, 1f }) // antennae
            {
                Vector3 p = new Vector3(s * 0.02f, 0.31f, -0.03f), q = new Vector3(s * 0.14f, 0.55f, -0.1f), side = new Vector3(0.012f, 0f, 0f);
                b.AddQuad(p - side, q - side, q + side, p + side, dark);
                b.AddQuad(p + side, q + side, q - side, p - side, dark);
            }
            _body = b.ToMesh("Butterfly body");

            var rng = new System.Random(462);
            float R(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());
            for (int i = 0; i <= swarmCount; i++)
            {
                bool leader = i == 0;
                var f = new Flyer
                {
                    size = wingLengthMm * (leader ? 1f : R(0.17f, 0.32f)),
                    delay = leader ? 0f : R(-0.5f, 2.2f),
                    phase = R(0f, 6f),
                    rate = leader ? 1.7f : R(3f, 4.6f),
                    offset = leader ? Vector3.zero : new Vector3(R(-60f, 60f), R(-40f, 40f), R(-35f, 25f))
                };
                f.root = new GameObject(leader ? "GTU Butterfly" : "Small Butterfly").transform;
                f.root.SetParent(transform, false);
                f.root.localScale = Vector3.one * f.size;
                Part("Body", _body, bodyMaterial, f.root);
                f.right = Part("Right wing", _wing, wingMaterial, f.root);
                f.left = Part("Left wing", _wing, wingMaterial, f.root);
                f.left.localScale = new Vector3(-1f, 1f, 1f);
                _flyers.Add(f);
            }
        }

        static Transform Part(string name, Mesh mesh, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        /// <summary>Wing of length 1 along +x, hinged at the body (y axis), slightly curved.</summary>
        static Mesh WingMesh()
        {
            const int n = 6;
            var v = new Vector3[(n + 1) * 2];
            var uv = new Vector2[v.Length];
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float x = i / (float)n;
                for (int j = 0; j < 2; j++)
                {
                    v[i * 2 + j] = new Vector3(x, (j - 0.5f) * WingAspect, 0.12f * x * x);
                    uv[i * 2 + j] = new Vector2(x, j);
                }
                if (i < n) t.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 3, i * 2, i * 2 + 3, i * 2 + 2 });
            }
            var mesh = new Mesh { name = "Butterfly wing", vertices = v, uv = uv, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Half-size of a butterfly in any orientation, for a wing length.</summary>
        public static float Radius(float wingLength) => wingLength * Mathf.Sqrt(1f + WingAspect * WingAspect / 4f);

        void LateUpdate()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame)
            {
                flying = !flying;
                _time = RiseSec;
            }
            _time += Time.deltaTime;

            // Same eye as the camera uses in this frame.
            if (!(window.eyeProvider is IEyeProvider provider && provider.TryGetEye(out Vector3 eye))) eye = window.EyeW;
            Vector2 target = Vector2.ClampMagnitude(new Vector2(eye.x, eye.y) * 0.9f, 450f);
            _lean = _leanSet ? Vector2.Lerp(_lean, target, 1f - Mathf.Exp(-Time.deltaTime / 0.6f)) : target;
            _leanSet = true;
            bool show = flying && eye.z > 1f;
            foreach (Flyer f in _flyers)
            {
                if (f.root.gameObject.activeSelf != show) f.root.gameObject.SetActive(show);
                if (show) Place(f, eye);
            }
        }

        void Place(Flyer f, Vector3 eye)
        {
            float t = _time - f.delay, now = Time.time + f.phase;
            Vector3 wobble = new Vector3(Mathf.Sin(now * 1.3f), Mathf.Cos(now * 1.7f), Mathf.Sin(now * 2.1f)) * (f.delay == 0f ? 2.5f : 9f);
            // Coming down is immediate when the view gets narrow; going up again takes a moment.
            f.maxK += 0.35f * Time.deltaTime;
            Vector3 p = PointAt(t, f.offset + wobble, _lean, Radius(f.size), eye, window.config.screenWidthMm, window.config.screenHeightMm, ref f.maxK);
            f.root.localPosition = OffAxisCamera.WToUnity(p);

            // Heading along the path; steep parts are flattened so that the wings stay visible from above.
            Vector3 v = OffAxisCamera.WToUnity(PathPoint(t + 0.15f) - PathPoint(t - 0.15f)) / 0.3f;
            var flat = new Vector2(v.x, v.y);
            Vector3 forward = new Vector3(v.x, v.y, Mathf.Clamp(v.z, -0.6f * flat.magnitude, 0.6f * flat.magnitude)).normalized;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.back, forward).normalized;
            Vector3 later = OffAxisCamera.WToUnity(PathPoint(t + 0.6f) - PathPoint(t + 0.3f));
            float bank = Mathf.Clamp(Vector2.SignedAngle(flat, new Vector2(later.x, later.y)), -30f, 30f);
            f.root.localRotation = Quaternion.LookRotation(-up, forward) * Quaternion.Euler(0f, bank, 0f);

            // Beat strongly while climbing, glide while sinking.
            float effort = Mathf.InverseLerp(40f, -60f, v.z);
            float beat = Mathf.Sin(now * f.rate * Mathf.Lerp(0.75f, 1.15f, effort) * 2f * Mathf.PI);
            float angle = 14f + Mathf.Lerp(22f, 46f, effort) * beat;
            f.right.localRotation = Quaternion.Euler(0f, angle, 0f);
            f.left.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }

        void OnDestroy()
        {
            Destroy(_wing);
            Destroy(_body);
        }
    }
}
