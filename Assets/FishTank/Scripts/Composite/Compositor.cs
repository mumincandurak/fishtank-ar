using UnityEngine;
using UnityEngine.UI;

namespace FishTank
{
    /// <summary>Shows the camera video with the window image warped onto the physical screen.</summary>
    [DefaultExecutionOrder(150)] // after the off-axis camera
    public class Compositor : MonoBehaviour
    {
        public OffAxisCamera window;
        public Material compositeMaterial;
        [Range(0f, 1f)] public float blend = 1f;

        RawImage _image;
        AspectRatioFitter _fitter;
        Material _material;

        /// <summary>Four screen corners in the video of this frame (pixels): TL, TR, BR, BL.</summary>
        public Vector2[] CornersPx { get; } = new Vector2[4];
        public bool HasScreen { get; private set; }
        public Material Material => _material;

        void Awake()
        {
            var camGo = new GameObject("CompositeClearCamera");
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.depth = -90;

            var canvasGo = new GameObject("CompositeCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _image = new GameObject("Video").AddComponent<RawImage>();
            _image.transform.SetParent(canvasGo.transform, false);
            _image.raycastTarget = false;
            _fitter = _image.gameObject.AddComponent<AspectRatioFitter>();
            _fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _image.material = _material = new Material(compositeMaterial);
        }

        void OnDestroy() => Destroy(_material);

        /// <summary>New video frame with the pose that belongs to it (null: screen not found).</summary>
        public void Show(Texture video, CameraCalibration calibration, CameraPose? pose)
        {
            _image.texture = video;
            _fitter.aspectRatio = (float)video.width / video.height;
            calibration.Apply(_material);

            HasScreen = false;
            if (pose is CameraPose p)
            {
                Vector3[] corners = window.config.CornersW();
                var image = new (double, double)[4];
                HasScreen = true;
                for (int i = 0; i < 4; i++)
                {
                    HasScreen &= p.TryNormalize(corners[i], out double x, out double y);
                    image[i] = (x, y);
                    p.TryProject(corners[i], calibration, out CornersPx[i]);
                }
                // Window texture coordinates of the same corners.
                (double, double)[] uv = { (0, 1), (1, 1), (1, 0), (0, 0) };
                if (HasScreen &= Homography.TryFromCorners(image, uv, out double[] h))
                    _material.SetMatrix("_CameraToWindow", Homography.ToMatrix(h));
            }
        }

        void LateUpdate()
        {
            _material.SetTexture("_WindowTex", window.Texture);
            _material.SetFloat("_Blend", HasScreen && window.HasEye ? blend : 0f);
        }
    }
}
