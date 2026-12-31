using System.Linq;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.Extensions.SourceToMat;
using OpenCVForUnity.UnityIntegration;
using OpenCVForUnity.UnityIntegration.Helper.SourceToMat;
using UnityEngine;

namespace FishTank
{
    /// <summary>Real camera (iPhone through Continuity Camera). Never mirrored: that would break the geometry.</summary>
    [RequireComponent(typeof(MultiSourceToMatHelper))]
    public class WebcamFrameSource : FrameSource
    {
        public string deviceName = "Mümincan Kamerası";
        public int width = 1280, height = 720;
        public float fps = 30f;

        MultiSourceToMatHelper _helper;
        Texture2D _texture;
        Mat _turned;
        public override bool TurnsByItself => true;
        string _error = "";

        public override string Status => _error != "" ? "camera error: " + _error :
            _helper == null || !_helper.IsInitialized ? "camera starting" : !_helper.IsPlaying ? "camera not playing" : $"camera {_helper.Width}x{_helper.Height}";

        void OnEnable()
        {
            _error = "";
            _helper = GetComponent<MultiSourceToMatHelper>();
            _helper.OutputColorFormat = SourceToMatColorFormat.RGBA;
            _helper.FlipVertical = _helper.Rotate90Degree = false;
            // macOS sometimes reports the phone as a front camera, and the helper then mirrors the picture. A mirrored
            // marker has no valid code and the calibration no longer fits, so the mirroring is undone.
            _helper.FlipHorizontal = WebCamTexture.devices.Any(d => d.name == deviceName && d.isFrontFacing);
            _helper.OnErrorOccurred.AddListener(OnError);
            _helper.OnInitialized.AddListener(OnReady);
            // Initialize copies these settings to the actual camera helper (values set there directly would be lost).
            var camera = _helper.PerKindSettings.WebCamTexture;
            camera.RequestedDeviceName = deviceName;
            camera.RequestedWidth = width;
            camera.RequestedHeight = height;
            camera.RequestedFPS = fps;
            _helper.Initialize();
        }

        void OnDisable()
        {
            _helper.OnErrorOccurred.RemoveListener(OnError);
            _helper.OnInitialized.RemoveListener(OnReady);
            _helper.Release();
        }

        void OnDestroy()
        {
            Destroy(_texture);
            _turned?.Dispose();
        }

        /// <summary>Initialize only prepares the camera; the frames start with Play.</summary>
        void OnReady()
        {
            if (!_helper.IsPlaying) _helper.Play();
        }

        void OnError(SourceToMatErrorCode code, string message) => _error = code + " " + message;

        public override bool TryGetFrame(out Mat rgba, out Texture texture, out double timeSec)
        {
            rgba = null; texture = _texture; timeSec = Time.realtimeSinceStartupAsDouble;
            if (!_helper.IsInitialized || !_helper.IsPlaying || !_helper.DidUpdateThisFrame) return false;
            rgba = _helper.FrameMat;
            if (TurnedOver)
            {
                Core.flip(rgba, _turned ??= new Mat(), -1); // both axes = 180 degrees, not a mirror image
                rgba = _turned;
            }
            if (_texture == null || _texture.width != rgba.cols() || _texture.height != rgba.rows())
            {
                Destroy(_texture);
                _texture = new Texture2D(rgba.cols(), rgba.rows(), TextureFormat.RGBA32, false);
            }
            OpenCVMatUnityUtils.MatToTexture2D(rgba, _texture);
            texture = _texture;
            return true;
        }
    }
}
