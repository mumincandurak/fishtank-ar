using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>
    /// N: point the phone at the computer screen; the Game view turns from black to white several times and the delay
    /// until the camera picture arrives in the program is measured (screen + camera + transfer).
    /// </summary>
    public class LatencyMeter : MonoBehaviour
    {
        public ScreenTracker tracker;
        public int flashes = 12;
        const float BlackSec = 1.2f, WhiteSec = 1.2f;

        bool _white;
        public bool Running { get; private set; }
        public string Message { get; private set; } = "";

        void Update()
        {
            if (!Running && Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame) StartCoroutine(Measure());
        }

        IEnumerator Measure()
        {
            Running = true;
            Message = "";
            var samples = new List<(double, double)>();
            var starts = new List<double>();
            int frame = tracker.FrameIndex;
            for (int i = 0; i < flashes; i++)
            {
                foreach (bool white in new[] { false, true })
                {
                    _white = white;
                    yield return new WaitForEndOfFrame();
                    double start = Time.realtimeSinceStartupAsDouble;
                    if (white) starts.Add(start);
                    // A varying black time, so that flashes and camera pictures do not run in step.
                    double length = white ? WhiteSec : BlackSec + 0.013 * (i % 4);
                    while (Time.realtimeSinceStartupAsDouble - start < length)
                    {
                        yield return new WaitForEndOfFrame();
                        if (tracker.FrameIndex == frame) continue;
                        frame = tracker.FrameIndex;
                        samples.Add((Time.realtimeSinceStartupAsDouble, tracker.MeanBrightness()));
                    }
                }
            }
            Running = false;
            List<double> d = FlashLatency.Delays(samples, starts, WhiteSec).Select(s => s * 1000).OrderBy(s => s).ToList();
            Message = d.Count < flashes / 2 ? "LATENCY: flashes not seen, point the phone at the computer screen" :
                string.Format(CultureInfo.InvariantCulture, "LATENCY {0:F0} ms (median, {1:F0}-{2:F0} ms, {3} flashes)", d[d.Count / 2], d[0], d[d.Count - 1], d.Count);
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Recordings");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "latency_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt"), Message + "\n" + string.Join(" ", d.Select(x => x.ToString("F0", CultureInfo.InvariantCulture))) + "\n");
            Debug.Log(Message);
        }

        void OnGUI()
        {
            if (!Running) return;
            GUI.depth = -100;
            Color old = GUI.color;
            GUI.color = _white ? Color.white : Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
