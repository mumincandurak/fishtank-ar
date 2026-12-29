using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

namespace FishTank
{
    /// <summary>Pinhole camera with OpenCV distortion (k1 k2 p1 p2 k3), read from the calibration XML.</summary>
    public class CameraCalibration
    {
        public int width, height;
        /// <summary>Row-major 3x3 intrinsic matrix, pixels. The centre of the first pixel is (0, 0).</summary>
        public double[] k;
        public double[] dist;
        public double rmsPx;

        public double Fx => k[0];
        public double Fy => k[4];
        public double Cx => k[2];
        public double Cy => k[5];

        public static CameraCalibration Parse(string xml)
        {
            XElement root = XDocument.Parse(xml).Root;
            double[] Numbers(string name) => root.Element(name).Elements("double").Select(e => double.Parse(e.Value, CultureInfo.InvariantCulture)).ToArray();
            return new CameraCalibration
            {
                width = (int)root.Element("ImageWidth"),
                height = (int)root.Element("ImageHeight"),
                k = Numbers("CameraMatrix"),
                dist = Numbers("DistortionCoefficients"),
                rmsPx = (double)root.Element("AvgReprojectionError")
            };
        }

        /// <summary>Normalised image coordinates (x/z, y/z) to a pixel, with distortion.</summary>
        public (double x, double y) ToPixel(double x, double y)
        {
            Distort(x, y, out double xd, out double yd);
            return (Fx * xd + Cx, Fy * yd + Cy);
        }

        /// <summary>Pixel to normalised coordinates without distortion (fixed-point iteration).</summary>
        public (double x, double y) ToNormalized(double px, double py)
        {
            double x0 = (px - Cx) / Fx, y0 = (py - Cy) / Fy, x = x0, y = y0;
            for (int i = 0; i < 12; i++)
            {
                Distort(x, y, out double xd, out double yd);
                x += x0 - xd;
                y += y0 - yd;
            }
            return (x, y);
        }

        void Distort(double x, double y, out double xd, out double yd)
        {
            double r2 = x * x + y * y, radial = 1 + r2 * (dist[0] + r2 * (dist[1] + r2 * dist[4]));
            xd = x * radial + 2 * dist[2] * x * y + dist[3] * (r2 + 2 * x * x);
            yd = y * radial + dist[2] * (r2 + 2 * y * y) + 2 * dist[3] * x * y;
        }

        /// <summary>Hands the camera model to a shader that includes CameraModel.cginc.</summary>
        public void Apply(Material m)
        {
            m.SetVector("_CamF", new Vector4((float)Fx, (float)Fy, (float)Cx, (float)Cy));
            m.SetVector("_CamD", new Vector4((float)dist[0], (float)dist[1], (float)dist[2], (float)dist[3]));
            m.SetVector("_CamS", new Vector4(width, height, (float)dist[4], 0f));
        }
    }
}
