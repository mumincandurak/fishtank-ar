using System.Collections.Generic;
using System.Linq;

namespace FishTank
{
    /// <summary>Finds the delay between switching the screen to white and seeing it in the camera pictures.</summary>
    public static class FlashLatency
    {
        /// <summary>
        /// samples: time and mean brightness of every camera picture; flashes: times of black to white.
        /// The delay ends at the first picture that has passed the middle between the dark and the bright level.
        /// </summary>
        public static List<double> Delays(IReadOnlyList<(double time, double brightness)> samples, IReadOnlyList<double> flashes, double whiteSec)
        {
            var delays = new List<double>();
            foreach (double flash in flashes)
            {
                // The last pictures of the white phase arrive late, so the bright level is the maximum of the whole phase.
                double[] before = samples.Where(s => s.time > flash - 0.15 && s.time <= flash).Select(s => s.brightness).ToArray();
                (double time, double brightness)[] after = samples.Where(s => s.time > flash && s.time < flash + whiteSec).ToArray();
                if (before.Length == 0 || after.Length == 0) continue;
                double dark = before.Average(), bright = after.Max(s => s.brightness);
                if (bright - dark < 15) continue; // the camera does not look at the screen
                delays.Add(after.First(s => s.brightness > (dark + bright) / 2).time - flash);
            }
            return delays;
        }
    }
}
