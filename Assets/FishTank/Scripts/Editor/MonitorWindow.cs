using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

namespace FishTank.EditorTools
{
    /// <summary>
    /// True fish-tank mode: a window without borders that covers the whole physical monitor with the off-axis picture.
    /// (A second Game view keeps its toolbar, so its picture would not end at the screen edges.)
    /// </summary>
    public class MonitorWindow : EditorWindow
    {
        OffAxisCamera _source;
        Compositor _compositor;

        [MenuItem("FishTank/Window on the Monitor (on, off)")]
        static void Toggle()
        {
            MonitorWindow[] open = Resources.FindObjectsOfTypeAll<MonitorWindow>();
            if (open.Length > 0)
            {
                foreach (MonitorWindow w in open) w.Close();
                return;
            }
            if (!TryFindMonitor(out Rect monitor))
            {
                EditorUtility.DisplayDialog("FishTank", "No second monitor found. Connect it and switch mirroring off.", "OK");
                return;
            }
            HideMenuBar(true); // otherwise macOS keeps the window below it
            // The menu bar needs a moment to give the space free.
            double start = EditorApplication.timeSinceStartup;
            EditorApplication.update += Open;

            void Open()
            {
                if (EditorApplication.timeSinceStartup - start < 1) return;
                EditorApplication.update -= Open;
                var window = CreateInstance<MonitorWindow>();
                window.minSize = window.maxSize = monitor.size;
                window.position = monitor;
                window.ShowPopup();
                window.position = monitor;
            }
        }

        /// <summary>
        /// First monitor that is not the main one, in points from the top left of the main one.
        /// Unity has no such function on macOS, so the system is asked.
        /// </summary>
        static bool TryFindMonitor(out Rect monitor)
        {
            monitor = default;
            const string script = "ObjC.import('AppKit'); $.NSScreen.screens.js.map(s => [s.frame.origin.x, s.frame.origin.y, s.frame.size.width, s.frame.size.height].join(' ')).join(';')";
            var start = new System.Diagnostics.ProcessStartInfo("/usr/bin/osascript", "-l JavaScript -e \"" + script + "\"") { UseShellExecute = false, RedirectStandardOutput = true };
            using (var process = System.Diagnostics.Process.Start(start))
            {
                float[][] screens = process.StandardOutput.ReadToEnd().Trim().Split(';')
                    .Select(line => line.Split(' ').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray()).ToArray();
                if (screens.Length < 2) return false;
                // macOS measures y upwards from the bottom of the main screen, Unity downwards from its top.
                float[] m = screens[1];
                monitor = new Rect(m[0], screens[0][3] - m[1] - m[3], m[2], m[3]);
                return true;
            }
        }

        void OnEnable() => EditorApplication.update += Repaint;

        void OnDisable() => EditorApplication.update -= Repaint;

        void OnDestroy() => HideMenuBar(false);

        [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr objc_getClass(string name);
        [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr sel_registerName(string name);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr target, IntPtr selector);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern void Send(IntPtr target, IntPtr selector, UIntPtr value);

        /// <summary>[NSApp setPresentationOptions:], only for Unity and only while Unity is the active program.</summary>
        static void HideMenuBar(bool hide)
        {
            const uint autoHideDock = 1, autoHideMenuBar = 4;
            IntPtr app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
            Send(app, sel_registerName("setPresentationOptions:"), (UIntPtr)(hide ? autoHideDock | autoHideMenuBar : 0));
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Close();
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            var all = new Rect(0f, 0f, position.width, position.height);
            if (_source == null && Application.isPlaying) _source = FindAnyObjectByType<OffAxisCamera>();
            if (_compositor == null && Application.isPlaying) _compositor = FindAnyObjectByType<Compositor>();
            if (Application.isPlaying && _source != null && _source.Texture != null)
            {
                // With compositing on, the virtual world is drawn into the video; a second one on the monitor would show beside it.
                if (_compositor != null && _compositor.blend > 0f)
                {
                    EditorGUI.DrawRect(all, Color.black);
                    return;
                }
                // Stretched on purpose: the 4 corners of the picture are the 4 corners of the screen.
                EditorGUI.DrawPreviewTexture(all, _source.Texture, null, ScaleMode.StretchToFill);
                return;
            }
            // Test picture: the red border must be visible on all four sides.
            EditorGUI.DrawRect(all, Color.red);
            EditorGUI.DrawRect(new Rect(6f, 6f, all.width - 12f, all.height - 12f), Color.black);
            GUI.Label(new Rect(40f, 40f, 800f, 30f), "Red border on all four sides? Then press Play. (Esc closes)", EditorStyles.whiteLargeLabel);
        }
    }
}
