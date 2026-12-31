using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityIntegration;
using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Stand-in for the phone: draws the desk with monitor and markers through the calibrated camera model
    /// (K and distortion). The keyboard eye moves the camera, so the tracked eye can be compared with the truth.
    /// </summary>
    public class SimulatedFrameSource : FrameSource
    {
        public KeyboardEyeProvider eye;
        public ScreenConfig config;
        public TextAsset calibrationXml;
        public Shader shader;
        public float fps = 30f;
        [Range(0f, 0.05f)] public float noise = 0.01f;
        [Tooltip("Tremor of the hand, mm.")]
        public float shakeMm = 0f;
        [Tooltip("Optional: the monitor shows this window (true fish-tank mode).")]
        public OffAxisCamera shownOnScreen;

        CameraCalibration _calibration;
        Material _material;
        RenderTexture _rt;
        Texture2D _texture, _atlas;
        Mat _mat;
        double _next;
        CameraPose _pose;

        public override CameraPose? TruePose => _pose;
        public override string Status => "SIMULATED camera (keyboard moves it)";

        void OnEnable() => Prepare();

        public void Prepare()
        {
            if (_material != null) return;
            _calibration = CameraCalibration.Parse(calibrationXml.text);
            int w = _calibration.width, h = _calibration.height;
            _material = new Material(shader);
            // sRGB target: the bytes look like those of a real camera.
            _rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _mat = new Mat(h, w, CvType.CV_8UC4);
            _atlas = MarkerAtlas();
            _material.SetTexture("_Markers", _atlas);
        }

        /// <summary>Markers 0-3 side by side, one texel per cell (6x6 with the black border).</summary>
        static Texture2D MarkerAtlas()
        {
            var atlas = new Texture2D(24, 6, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            using Dictionary dictionary = Objdetect.getPredefinedDictionary(Objdetect.DICT_4X4_50);
            using var marker = new Mat();
            for (int id = 0; id < 4; id++)
            {
                Objdetect.generateImageMarker(dictionary, id, 6, marker, 1);
                for (int y = 0; y < 6; y++)
                    for (int x = 0; x < 6; x++)
                        atlas.SetPixel(id * 6 + x, 5 - y, marker.get(y, x)[0] > 127 ? Color.white : Color.black);
            }
            atlas.Apply();
            return atlas;
        }

        public override bool TryGetFrame(out Mat rgba, out Texture texture, out double timeSec)
        {
            timeSec = Time.timeAsDouble;
            rgba = _mat; texture = _texture;
            if (timeSec < _next) return false;
            _next = System.Math.Max(_next + 1.0 / fps, timeSec - 1.0 / fps);
            float t = (float)timeSec;
            Vector3 shake = new Vector3(Mathf.PerlinNoise(t * 3f, 0f), Mathf.PerlinNoise(t * 3f, 5f), Mathf.PerlinNoise(t * 3f, 9f)) - Vector3.one * 0.5f;
            Render(CameraPose.LookAt(eye.EyeW + shake * 2f * shakeMm, Vector3.zero, Vector3.up));
            return true;
        }

        /// <summary>Draws one frame for a pose.</summary>
        public Mat Render(CameraPose pose)
        {
            _pose = pose;
            _calibration.Apply(_material);
            var toW = Matrix4x4.identity;
            for (int i = 0; i < 9; i++) toW[i % 3, i / 3] = (float)pose.r[i]; // transposed: C to W
            _material.SetMatrix("_CameraToW", toW);
            _material.SetVector("_Eye", pose.EyeW);
            bool shown = shownOnScreen != null && shownOnScreen.Texture != null;
            _material.SetVector("_ScreenSize", new Vector4(config.screenWidthMm, config.screenHeightMm, 0f, shown ? 1f : 0f));
            if (shown) _material.SetTexture("_Screen", shownOnScreen.Texture);
            Vector4[] markers = new Vector4[4], turns = new Vector4[4];
            for (int i = 0; i < 4; i++)
            {
                markers[i] = new Vector4(config.markerCentersWMm[i].x, config.markerCentersWMm[i].y, config.markerPlaneOffsetMm + config.markerTilts[i].z, config.markerSizeMm);
                float angle = (config.markerAnglesDeg[i] - 90f * config.markerQuarterTurns[i]) * Mathf.Deg2Rad;
                turns[i] = new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), config.markerTilts[i].x, config.markerTilts[i].y);
            }
            _material.SetVectorArray("_MarkerTurn", turns);
            _material.SetVectorArray("_MarkerAt", markers);
            _material.SetFloat("_Noise", noise);
            _material.SetFloat("_Seed", Random.value * 10f);

            RenderTexture old = RenderTexture.active;
            Graphics.Blit(null, _rt, _material);
            RenderTexture.active = _rt;
            _texture.ReadPixels(new UnityEngine.Rect(0, 0, _rt.width, _rt.height), 0, 0);
            _texture.Apply();
            RenderTexture.active = old;
            OpenCVMatUnityUtils.Texture2DToMat(_texture, _mat);
            return _mat;
        }

        void OnDestroy() => Cleanup();

        public void Cleanup()
        {
            if (_material == null) return;
            if (_rt != null) _rt.Release();
            foreach (Object o in new Object[] { _material, _rt, _texture, _atlas })
                if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
            _mat?.Dispose();
            _material = null;
        }
    }
}
