using System;
using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// The iPhone turns its picture by 90 or 180 degrees when it thinks it was turned over, which happens easily while it
    /// looks down at a table. No hand turns that far between two pictures, so such a jump of the marker direction is the
    /// phone's doing. Counts the jumps in quarter turns; the camera source then turns the picture back.
    /// </summary>
    public class OrientationLock
    {
        /// <summary>A jump is only recognised if the markers were seen this recently, s.</summary>
        public double maxGapSec = 0.7;
        float _last;
        double _time = double.NegativeInfinity;

        /// <summary>Quarter turns of the delivered picture against the first one, 0-3.</summary>
        public int QuarterTurns { get; private set; }
        public bool Portrait => QuarterTurns % 2 == 1;

        /// <summary>For a start in the wrong orientation: the user turns the picture by 180 degrees.</summary>
        public void TurnOver() => QuarterTurns = (QuarterTurns + 2) % 4;

        /// <summary>Forgets the last direction, not the turns.</summary>
        public void Pause() => _time = double.NegativeInfinity;

        /// <summary>Direction of the markers in the picture as delivered by the phone. True: the picture has just jumped.</summary>
        public bool Update(float angleDeg, double time)
        {
            float jump = Mathf.DeltaAngle(_last, angleDeg);
            bool known = time - _time <= maxGapSec;
            _last = angleDeg;
            _time = time;
            int quarters = (int)Math.Round(jump / 90.0);
            if (!known || quarters == 0) return false;
            QuarterTurns = ((QuarterTurns + quarters) % 4 + 4) % 4;
            return true;
        }

        /// <summary>Adds the top edge of one marker (corners in ArUco order), brought to the direction of an upright marker.</summary>
        public static Vector2 TopEdge(Vector2[] corners, int markerQuarterTurns)
        {
            // Corner i of the marker is corner i + turns of an upright one.
            int first = ((-markerQuarterTurns) % 4 + 4) % 4;
            return (corners[(first + 1) % 4] - corners[first]).normalized;
        }
    }
}
