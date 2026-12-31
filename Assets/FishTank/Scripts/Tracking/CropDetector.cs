using System;

namespace FishTank
{
    /// <summary>
    /// The iPhone delivers its picture in different crops and changes between them by itself, usually some time after the
    /// camera started. Two pictures from the same phone position differed by a pure scale of 0.894 about the centre. Every
    /// crop has its own camera matrix. The right one is that with which the markers fit; seen from straight above all fit
    /// equally well, therefore a change needs a clear difference in several pictures.
    /// </summary>
    public class CropDetector
    {
        /// <summary>
        /// Scale against the calibrated picture. 0.77 was measured over 60 s of a recording (90 pictures, 0.74 to 0.80);
        /// 0.66 was only seen in two pictures.
        /// </summary>
        public static readonly float[] Scales = { 1f, 0.894f, 0.77f, 0.66f };
        /// <summary>Below this error the present crop is not questioned, px.</summary>
        public double goodPx = 1.0;
        public double clearlyBetter = 0.6;
        public int picturesNeeded = 4;

        int _candidate = -1, _count;
        public int Current { get; private set; }

        public void Reset() { Current = 0; _candidate = -1; _count = 0; }

        /// <summary>errorPx gives the marker error with a crop. True: another crop is used from now on.</summary>
        public bool Update(Func<int, double> errorPx)
        {
            double now = errorPx(Current), best = double.PositiveInfinity;
            int which = -1;
            if (!(now <= goodPx))
                for (int i = 0; i < Scales.Length; i++)
                {
                    if (i == Current) continue;
                    double e = errorPx(i);
                    if (e < best) { best = e; which = i; }
                }
            if (which < 0 || !(best < clearlyBetter * now)) { _candidate = -1; _count = 0; return false; }
            _count = which == _candidate ? _count + 1 : 1;
            _candidate = which;
            if (_count < picturesNeeded) return false;
            Current = which;
            _candidate = -1;
            _count = 0;
            return true;
        }
    }
}
