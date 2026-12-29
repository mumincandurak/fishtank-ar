using UnityEngine;

namespace FishTank
{
    /// <summary>Simple motion for sky objects: drift with wrap-around or gentle bobbing.</summary>
    public class SkyMotion : MonoBehaviour
    {
        public Vector3 driftMmPerSec;
        public float wrapXMm;
        public float bobMm;

        Vector3 _base;

        void Start() => _base = transform.localPosition;

        void Update()
        {
            _base += driftMmPerSec * Time.deltaTime;
            if (wrapXMm > 0f && _base.x > wrapXMm) _base.x -= 2f * wrapXMm;

            Vector3 p = _base;
            p.z += bobMm * Mathf.Sin(Time.time * 0.8f);
            transform.localPosition = p;
        }
    }
}
