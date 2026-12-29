using NUnit.Framework;
using UnityEngine;

namespace FishTank.Tests
{
    public class ButterflyTests
    {
        const float W = 344f, H = 194f;

        /// <summary>Whatever the eye position, the whole flight in front of the screen stays inside the frustum.</summary>
        [TestCase(0f, 49f, 245f)]
        [TestCase(0f, 0f, 450f)]
        [TestCase(-400f, 60f, 200f)]
        [TestCase(350f, -300f, 250f)]
        [TestCase(1500f, 900f, 300f)]
        [TestCase(20f, -10f, 90f)]
        public void ButterflyInFrontOfTheScreenIsNeverCutOff(float ex, float ey, float ez)
        {
            var eye = new Vector3(ex, ey, ez);
            foreach (float follow in new[] { 0f, 0.4f, 0.9f }) // the drift towards the eye lags behind
            foreach (float radius in new[] { ButterflyFlight.Radius(30f), 8f })
                for (float t = 0f; t < 36f; t += 0.05f)
                {
                    Vector3 offset = radius > 10f ? Vector3.zero : new Vector3(55f, -35f, 20f);
                    Vector3 p = At(t, offset, eye * follow, radius, eye);
                    if (p.z < -radius) continue;
                    // Project the corners of the bounding box that lie in front of the screen.
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 c = p + radius * new Vector3((i & 1) * 2 - 1, (i & 2) - 1, i < 4 ? 1f : -ButterflyFlight.Below);
                        if (c.z < -0.01f) continue;
                        Assert.Less(c.z, ez);
                        Vector2 s = eye + (c - eye) * (ez / (ez - c.z));
                        Assert.LessOrEqual(Mathf.Abs(s.x), W / 2f + 0.01f, $"t {t} p {p}");
                        Assert.LessOrEqual(Mathf.Abs(s.y), H / 2f + 0.01f, $"t {t} p {p}");
                    }
                }
        }

        static Vector3 At(float t, Vector3 offset, Vector2 lean, float radius, Vector3 eye)
        {
            float maxK = 1f;
            return ButterflyFlight.PointAt(t, offset, lean, radius, eye, W, H, ref maxK);
        }

        [TestCase(0f, 0f, 450f, 100f)]
        [TestCase(0f, 49f, 245f, 60f)]
        [TestCase(0f, -330f, 330f, 25f)]
        public void ButterflyComesFarOutAndMovesSmoothly(float ex, float ey, float ez, float atLeast)
        {
            var eye = new Vector3(ex, ey, ez);
            float highest = -1000f, radius = ButterflyFlight.Radius(30f);
            Vector3 last = At(0f, Vector3.zero, eye * 0.9f, radius, eye);
            for (float t = 0.02f; t < 72f; t += 0.02f)
            {
                Vector3 p = At(t, Vector3.zero, eye * 0.9f, radius, eye);
                highest = Mathf.Max(highest, p.z);
                Assert.Less(Vector3.Distance(p, last) / 0.02f, 300f, $"jump at {t}");
                last = p;
            }
            Assert.Greater(highest, atLeast);
        }
    }
}
