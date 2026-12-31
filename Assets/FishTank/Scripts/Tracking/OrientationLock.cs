using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// The iPhone turns its picture by 180 degrees when it thinks it was turned over, which happens easily while it looks
    /// down at a table. No hand turns that far between two pictures, so such a jump of the marker direction is the phone's
    /// doing and the camera source turns the picture back. Smaller jumps are ignored: they come from fast hands.
    /// </summary>
    public class OrientationLock
    {
        /// <summary>A jump is only recognised if the markers were seen this recently, s.</summary>
        public double maxGapSec = 0.25;
        public float minJumpDeg = 150f;
        float _last;
        double _time = double.NegativeInfinity;

        /// <summary>The delivered picture is upside down against the first one.</summary>
        public bool TurnedOver { get; private set; }

        /// <summary>For a start in the wrong orientation: the user turns the picture by 180 degrees.</summary>
        public void TurnOver() => TurnedOver = !TurnedOver;

        /// <summary>Forgets the last direction, not the turn.</summary>
        public void Pause() => _time = double.NegativeInfinity;

        /// <summary>Direction of the markers in the picture as delivered by the phone. True: the picture has just jumped.</summary>
        public bool Update(float angleDeg, double time)
        {
            bool jumped = time - _time <= maxGapSec && Mathf.Abs(Mathf.DeltaAngle(_last, angleDeg)) >= minJumpDeg;
            _last = angleDeg;
            _time = time;
            if (jumped) TurnedOver = !TurnedOver;
            return jumped;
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
