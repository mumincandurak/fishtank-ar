using System.Collections.Generic;
using UnityEngine;

namespace FishTank
{
    /// <summary>Mean and standard deviation of positions.</summary>
    public class JitterStats
    {
        readonly List<Vector3> _p = new List<Vector3>();
        public int Count => _p.Count;

        /// <summary>Spread of the steps between neighbouring samples: visible trembling without slow drift.</summary>
        public Vector3 StepStd()
        {
            var steps = new JitterStats();
            for (int i = 1; i < _p.Count; i++) steps.Add(_p[i] - _p[i - 1]);
            return steps.Std();
        }

        public void Add(Vector3 p) => _p.Add(p);

        public Vector3 Mean()
        {
            double x = 0, y = 0, z = 0;
            foreach (Vector3 p in _p) { x += p.x; y += p.y; z += p.z; }
            return new Vector3((float)(x / _p.Count), (float)(y / _p.Count), (float)(z / _p.Count));
        }

        public Vector3 Std()
        {
            Vector3 m = Mean(), s = Vector3.zero;
            foreach (Vector3 p in _p) s += Vector3.Scale(p - m, p - m);
            s /= Mathf.Max(1, _p.Count - 1);
            return new Vector3(Mathf.Sqrt(s.x), Mathf.Sqrt(s.y), Mathf.Sqrt(s.z));
        }
    }
}
