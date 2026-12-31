using UnityEngine;

namespace FishTank
{
    /// <summary>Physical window (monitor) model. All lengths are millimetres.</summary>
    [CreateAssetMenu(menuName = "FishTank/Screen Config", fileName = "ScreenConfig")]
    public class ScreenConfig : ScriptableObject
    {
        [Header("Visible screen area (placeholder: 15.6\" 16:9, measure the real one)")]
        [Min(1f)] public float screenWidthMm = 344f;
        [Min(1f)] public float screenHeightMm = 194f;

        [Header("Virtual camera")]
        [Min(0.1f)] public float nearMm = 10f;
        [Min(1f)] public float farMm = 20000f;

        [Header("Render texture (height follows the screen aspect)")]
        [Min(16)] public int rtWidthPx = 1920;

        [Header("Markers (stage B, not measured yet)")]
        public float markerSizeMm = 40f;
        [Tooltip("Marker centres in W (x, y) for ID 0-3: top-left, top-right, bottom-right, bottom-left.")]
        public Vector2[] markerCentersWMm = { new Vector2(-207f, 112f), new Vector2(207f, 112f), new Vector2(207f, -112f), new Vector2(-207f, -112f) };
        [Tooltip("How each marker was glued: quarter turns clockwise, seen from the front (0 = upright).")]
        public int[] markerQuarterTurns = new int[4];
        [Tooltip("Small remaining rotation of each marker, degrees counter-clockwise seen from the front.")]
        public float[] markerAnglesDeg = new float[4];
        [Tooltip("z_W of the marker plane; negative = below the screen surface.")]
        public float markerPlaneOffsetMm = 0f;
        [Tooltip("The base board is not flat. Per marker: slope of its height along x and y (mm per mm) and height of its centre above the marker plane (mm).")]
        public Vector3[] markerTilts = new Vector3[4];
        [Tooltip("Set this after the real screen and markers were measured.")]
        public bool measured;

        public float Aspect => screenWidthMm / screenHeightMm;
        public int RtHeightPx => Mathf.Max(1, Mathf.RoundToInt(rtWidthPx / Aspect));

        /// <summary>Screen corners in W: top-left, top-right, bottom-right, bottom-left.</summary>
        public Vector3[] CornersW()
        {
            float x = screenWidthMm / 2f, y = screenHeightMm / 2f;
            return new[]
            {
                new Vector3(-x, y, 0f), new Vector3(x, y, 0f),
                new Vector3(x, -y, 0f), new Vector3(-x, -y, 0f)
            };
        }

        /// <summary>Marker corners in W in ArUco order (top-left, top-right, bottom-right, bottom-left of the marker itself).</summary>
        public Vector3[] MarkerCornersW(int id)
        {
            float s = markerSizeMm / 2f;
            Vector2[] upright = { new Vector2(-s, s), new Vector2(s, s), new Vector2(s, -s), new Vector2(-s, -s) };
            var result = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                Vector2 corner = upright[(i + markerQuarterTurns[id] % 4 + 4) % 4];
                // On a slope s the marker keeps its size, so its shadow on the plane is shorter along s by 1/√(1+|s|²).
                Vector2 d = Quaternion.Euler(0f, 0f, markerAnglesDeg[id]) * corner, slope = markerTilts[id];
                float g = slope.sqrMagnitude, along = Vector2.Dot(slope, d), shorter = 1f / Mathf.Sqrt(1f + g);
                if (g > 1e-12f) d += slope * (along * (shorter - 1f) / g);
                Vector2 c = markerCentersWMm[id] + d;
                result[i] = new Vector3(c.x, c.y, markerPlaneOffsetMm + markerTilts[id].z + along * shorter);
            }
            return result;
        }
    }
}
