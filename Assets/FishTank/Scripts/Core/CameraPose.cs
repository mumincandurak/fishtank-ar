using System;
using UnityEngine;

namespace FishTank
{
    /// <summary>Pose of the real camera: X_C = R·X_W + t (W: window frame, C: OpenCV camera frame, mm).</summary>
    public struct CameraPose
    {
        /// <summary>Row-major rotation W to C.</summary>
        public double[] r;
        public double[] t;

        /// <summary>Camera centre in W: 0 = R·e + t gives e = −Rᵀ·t.</summary>
        public Vector3 EyeW => new Vector3(
            (float)-(r[0] * t[0] + r[3] * t[1] + r[6] * t[2]),
            (float)-(r[1] * t[0] + r[4] * t[1] + r[7] * t[2]),
            (float)-(r[2] * t[0] + r[5] * t[1] + r[8] * t[2]));

        public (double x, double y, double z) ToCamera(Vector3 p) => (
            r[0] * p.x + r[1] * p.y + r[2] * p.z + t[0],
            r[3] * p.x + r[4] * p.y + r[5] * p.z + t[1],
            r[6] * p.x + r[7] * p.y + r[8] * p.z + t[2]);

        /// <summary>Image of a W point in normalised coordinates; false if it lies behind the camera.</summary>
        public bool TryNormalize(Vector3 pW, out double x, out double y)
        {
            (double cx, double cy, double cz) = ToCamera(pW);
            x = cx / cz; y = cy / cz;
            return cz > 1;
        }

        public bool TryProject(Vector3 pW, CameraCalibration c, out Vector2 pixel)
        {
            bool ok = TryNormalize(pW, out double x, out double y);
            (double u, double v) = c.ToPixel(x, y);
            pixel = new Vector2((float)u, (float)v);
            return ok;
        }

        /// <summary>Pose of a camera at eye that looks at a target (used by the simulated camera and tests).</summary>
        public static CameraPose LookAt(Vector3 eyeW, Vector3 targetW, Vector3 upW)
        {
            // Camera axes in W are the rows of R: x right, y down, z forward. W is right-handed, so x = z × up.
            Vector3 z = (targetW - eyeW).normalized, x = Vector3.Cross(z, upW).normalized, y = Vector3.Cross(z, x);
            double[] r = { x.x, x.y, x.z, y.x, y.y, y.z, z.x, z.y, z.z };
            double Row(int i) => -(r[i] * eyeW.x + r[i + 1] * eyeW.y + r[i + 2] * eyeW.z);
            return new CameraPose { r = r, t = new[] { Row(0), Row(3), Row(6) } };
        }

        /// <summary>Angle between two rotations in degrees.</summary>
        public static double AngleDeg(CameraPose a, CameraPose b)
        {
            // |Ra − Rb| = 2√2·sin(angle / 2); unlike the trace formula this is also exact for tiny angles.
            double sum = 0;
            for (int i = 0; i < 9; i++) sum += (a.r[i] - b.r[i]) * (a.r[i] - b.r[i]);
            return 2 * Math.Asin(Math.Min(1, Math.Sqrt(sum / 8))) * 180 / Math.PI;
        }
    }
}
