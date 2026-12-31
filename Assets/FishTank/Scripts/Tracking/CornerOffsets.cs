using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// The marker layout is not perfect, so every corner misses its projection by a constant 1 to 2 px while the camera
    /// stands still. With four markers these errors balance; when one is covered, the eye used to jump by about 10 mm.
    /// The offsets are learned while all four markers are visible and removed from the remaining corners afterwards.
    /// They only hold near the place where they were learned (tested with recorded views: useless from 70 mm on).
    /// </summary>
    public class CornerOffsets
    {
        /// <summary>Full correction up to the first distance of the eye, none from the second on, mm.</summary>
        public float fullMm = 10f, goneMm = 40f;
        readonly Vector2[] _offsets = new Vector2[16];
        /// <summary>A sudden change at the same place (a finger or the watermark at a marker) is only believed after this many pictures.</summary>
        public int changesNeeded = 6;
        const float ChangePx = 1f;
        Vector3 _eye;
        bool _known;
        int _changes;

        public void Forget() => _known = false;

        /// <summary>Measured minus projected position of the 16 corners, seen from this eye.</summary>
        public void Learn(Vector2[] offsets, Vector3 eye)
        {
            bool changed = false;
            for (int i = 0; i < 16; i++) changed |= Vector2.Distance(offsets[i], _offsets[i]) > ChangePx;
            if (changed && Weight(eye) > 0.5f && ++_changes < changesNeeded) return;
            _changes = 0;
            offsets.CopyTo(_offsets, 0);
            _eye = eye;
            _known = true;
        }

        /// <summary>How much of the correction holds for an eye, 0-1.</summary>
        public float Weight(Vector3? eye) => _known && eye is Vector3 e ? Mathf.Clamp01((goneMm - Vector3.Distance(e, _eye)) / (goneMm - fullMm)) : 0f;

        public Vector2 Of(int id, int corner) => _offsets[4 * id + corner];
    }
}
