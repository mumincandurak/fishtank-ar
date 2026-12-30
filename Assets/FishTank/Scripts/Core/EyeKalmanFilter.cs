using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Constant-velocity Kalman filter for the eye (state: position and velocity in W, 6 values).
    /// Process and measurement noise are independent per axis, so the 6x6 filter splits into three 2x2 filters.
    /// Model: p' = p + v·dt, v' = v, disturbed by a white acceleration. Its size adapts: a calm value removes the jitter
    /// of a still or steady camera; when the measurement leaves the 3σ range of that prediction, the agile value is used.
    /// </summary>
    public class EyeKalmanFilter
    {
        /// <summary>Acceleration of a steady hand, mm/s²: smaller is calmer.</summary>
        public float calmAccel = 60f;
        /// <summary>Acceleration while the camera starts, stops or turns, mm/s²: larger follows faster.</summary>
        public float agileAccel = 4000f;
        /// <summary>Innovations beyond this many standard deviations are treated as outliers.</summary>
        public float gateSigma = 6f;
        /// <summary>After this many outliers in a row the camera really is somewhere else: restart there.</summary>
        public int maxOutliers = 4;
        /// <summary>No hand is faster, mm/s. Larger steps are errors of the measurement and must not become velocity.</summary>
        public float maxSpeed = 1500f;

        struct Axis { public double p, v, pp, pv, vv; }

        readonly Axis[] _a = new Axis[3];
        double _time;
        int _outliers;

        public bool IsRunning { get; private set; }
        public double LastTime => _time;
        public Vector3 Position => new Vector3((float)_a[0].p, (float)_a[1].p, (float)_a[2].p);
        public Vector3 Velocity => new Vector3((float)_a[0].v, (float)_a[1].v, (float)_a[2].v);

        public void Reset() => IsRunning = false;

        /// <summary>Position at a later time without a measurement.</summary>
        public Vector3 PredictPosition(double time) => Position + Velocity * (float)(time - _time);

        /// <summary>Adds a measurement (mm, standard deviation per axis). Returns false if it was rejected.</summary>
        public bool Update(Vector3 z, Vector3 sigma, double time)
        {
            double dt = time - _time;
            if (!IsRunning || dt > 0.5 || dt < 0) { Start(z, sigma, time); return true; }
            _time = time;
            Vector3 last = Position;

            // Predict: P' = F·P·Fᵀ + Q with Q = σa²·[dt⁴/4 dt³/2; dt³/2 dt²].
            for (int i = 0; i < 3; i++)
            {
                ref Axis a = ref _a[i];
                a.p += a.v * dt;
                a.pp += dt * (2 * a.pv + dt * a.vv);
                a.pv += dt * a.vv;
            }
            double q = (double)calmAccel * calmAccel, worst = Worst(z, sigma, q, dt);
            if (worst > 9)
            {
                q = (double)agileAccel * agileAccel;
                worst = Worst(z, sigma, q, dt);
            }
            for (int i = 0; i < 3; i++)
            {
                ref Axis a = ref _a[i];
                a.pp += q * dt * dt * dt * dt / 4;
                a.pv += q * dt * dt * dt / 2;
                a.vv += q * dt * dt;
            }
            if (worst > gateSigma * gateSigma || Vector3.Distance(z, last) > maxSpeed * (_outliers + 1) * dt + gateSigma * sigma.magnitude)
            {
                // Stay where the eye was; the unknown grows with the time without a measurement.
                for (int i = 0; i < 3; i++) { _a[i].p = last[i]; _a[i].v = 0; }
                if (++_outliers >= maxOutliers) Start(z, sigma, time);
                return false;
            }
            _outliers = 0;

            // Correct: K = P·Hᵀ / (H·P·Hᵀ + σ²), H = [1 0].
            for (int i = 0; i < 3; i++)
            {
                ref Axis a = ref _a[i];
                double s = a.pp + sigma[i] * sigma[i], kp = a.pp / s, kv = a.pv / s, y = z[i] - a.p;
                a.p += kp * y;
                a.v += kv * y;
                a.vv -= kv * a.pv;
                a.pp *= 1 - kp;
                a.pv *= 1 - kp;
            }
            return true;
        }

        /// <summary>Largest squared innovation of the three axes in units of its variance, if the acceleration variance is q.</summary>
        double Worst(Vector3 z, Vector3 sigma, double q, double dt)
        {
            double worst = 0;
            for (int i = 0; i < 3; i++)
            {
                double y = z[i] - _a[i].p;
                worst = System.Math.Max(worst, y * y / (_a[i].pp + q * dt * dt * dt * dt / 4 + sigma[i] * sigma[i]));
            }
            return worst;
        }

        void Start(Vector3 z, Vector3 sigma, double time)
        {
            for (int i = 0; i < 3; i++) _a[i] = new Axis { p = z[i], pp = sigma[i] * sigma[i], vv = 100.0 * 100.0 };
            _time = time;
            _outliers = 0;
            IsRunning = true;
        }
    }
}
