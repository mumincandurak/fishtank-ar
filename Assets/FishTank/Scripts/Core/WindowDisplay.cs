using UnityEngine;
using UnityEngine.UI;

namespace FishTank
{
    /// <summary>
    /// Shows the window texture full screen with the correct aspect (letterboxed).
    /// On the physical monitor this is the "true fish-tank" output.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class WindowDisplay : MonoBehaviour
    {
        public OffAxisCamera source;

        RawImage _image;
        AspectRatioFitter _fitter;

        void Awake()
        {
            // Clears the bars to black and keeps the display alive (the off-axis camera draws to a texture).
            var camGo = new GameObject("DisplayClearCamera");
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.depth = -100;

            var canvasGo = new GameObject("DisplayCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var imageGo = new GameObject("WindowImage");
            imageGo.transform.SetParent(canvasGo.transform, false);
            _image = imageGo.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _fitter = imageGo.AddComponent<AspectRatioFitter>();
            _fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }

        void LateUpdate()
        {
            if (source == null || source.config == null) return;
            _image.texture = source.Texture;
            _fitter.aspectRatio = source.config.Aspect;
        }
    }
}
