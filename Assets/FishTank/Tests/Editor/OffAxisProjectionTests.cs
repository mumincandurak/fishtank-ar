using NUnit.Framework;
using UnityEngine;

namespace FishTank.Tests
{
    public class OffAxisProjectionTests
    {
        const float W = 344f, H = 194f, N = 10f, F = 20000f;

        // Head-on, close, far, and grazing viewpoints.
        static readonly Vector3[] Eyes =
        {
            new Vector3(0, 0, 450), new Vector3(-350, 0, 450), new Vector3(350, 220, 350),
            new Vector3(100, -300, 80), new Vector3(-1500, 900, 200), new Vector3(20, 10, 3000)
        };

        static Vector3 Ndc(Vector3 eyeW, Vector3 pointW)
        {
            // Same view transform as Unity's camera: identity rotation, z axis negated (OpenGL).
            Vector3 d = OffAxisCamera.WToUnity(pointW) - OffAxisCamera.WToUnity(eyeW);
            return OffAxisCamera.BuildOffAxisProjection(eyeW, W, H, N, F).MultiplyPoint(new Vector3(d.x, d.y, -d.z));
        }

        [Test]
        public void ScreenCornersMapToImageCorners([ValueSource(nameof(Eyes))] Vector3 eye)
        {
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    Vector3 ndc = Ndc(eye, new Vector3(sx * W / 2, sy * H / 2, 0));
                    Assert.AreEqual(sx, ndc.x, 1e-4f);
                    Assert.AreEqual(sy, ndc.y, 1e-4f);
                }
        }

        [Test]
        public void PointAppearsWhereItsRayCrossesTheScreen([ValueSource(nameof(Eyes))] Vector3 eye)
        {
            // Definition of a window: intersect the line eye-P with the plane z_W = 0.
            foreach (Vector3 p in new[] { new Vector3(30, -40, -100), new Vector3(-90, 60, -500), new Vector3(0, 0, -2000), new Vector3(10, 5, 25) })
            {
                Vector3 hit = eye + (p - eye) * (eye.z / (eye.z - p.z));
                Vector3 ndc = Ndc(eye, p);
                Assert.AreEqual(hit.x / (W / 2), ndc.x, 1e-3f);
                Assert.AreEqual(hit.y / (H / 2), ndc.y, 1e-3f);
            }
        }

        [Test]
        public void NearAndFarPlanesMapToClipLimits()
        {
            var eye = new Vector3(50, 20, 450);
            Assert.AreEqual(-1f, Ndc(eye, new Vector3(50, 20, 450 - N)).z, 1e-3f);
            Assert.AreEqual(1f, Ndc(eye, new Vector3(50, 20, 450 - F)).z, 1e-3f);
        }

        [Test]
        public void EyeMovingLeftShiftsDeepPointsLeftMore()
        {
            var left = new Vector3(-100, 0, 450);
            float near = Ndc(left, new Vector3(0, 0, -100)).x;
            float far = Ndc(left, new Vector3(0, 0, -2000)).x;
            Assert.Less(near, 0f);
            Assert.Less(far, near);
        }
    }
}
