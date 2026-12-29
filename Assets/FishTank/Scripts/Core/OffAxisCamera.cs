using UnityEngine;

namespace FishTank
{
    /// <summary>
    /// Renders the virtual world through the physical screen rectangle (Kooima off-axis projection).
    /// The camera never rotates; only its position and its asymmetric frustum change.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class OffAxisCamera : MonoBehaviour
    {
        public ScreenConfig config;
        [Tooltip("Any component that implements IEyeProvider.")]
        public MonoBehaviour eyeProvider;

        Camera _cam;
        RenderTexture _rt;

        /// <summary>Output image; its 4 corners are the 4 physical screen corners.</summary>
        public RenderTexture Texture => _rt;
        /// <summary>Eye used for the current frame (W, mm).</summary>
        public Vector3 EyeW { get; private set; }
        /// <summary>False when the provider had no eye this frame (the last view is kept).</summary>
        public bool HasEye { get; private set; }

        /// <summary>W to Unity: flip z, because W is right-handed and Unity is left-handed.</summary>
        public static Vector3 WToUnity(Vector3 pW) => new Vector3(pW.x, pW.y, -pW.z);

        /// <summary>Near-plane extents (x=l, y=r, z=b, w=t) of the frustum from eye e through the screen.</summary>
        public static Vector4 FrustumExtents(Vector3 eyeW, float w, float h, float n)
        {
            float s = n / eyeW.z; // similar triangles: screen distance e_z -> near distance n
            return new Vector4((-w / 2f - eyeW.x) * s, (w / 2f - eyeW.x) * s,
                               (-h / 2f - eyeW.y) * s, (h / 2f - eyeW.y) * s);
        }

        /// <summary>glFrustum matrix built by hand (OpenGL clip space, as Camera.projectionMatrix expects).</summary>
        public static Matrix4x4 BuildOffAxisProjection(Vector3 eyeW, float w, float h, float n, float f)
        {
            Vector4 e = FrustumExtents(eyeW, w, h, n);
            float l = e.x, r = e.y, b = e.z, t = e.w;

            var m = Matrix4x4.zero;
            m[0, 0] = 2f * n / (r - l);
            m[0, 2] = (r + l) / (r - l);
            m[1, 1] = 2f * n / (t - b);
            m[1, 2] = (t + b) / (t - b);
            m[2, 2] = -(f + n) / (f - n);
            m[2, 3] = -2f * f * n / (f - n);
            m[3, 2] = -1f;
            return m;
        }

        /// <summary>Largest distance (RT pixels) between the projected screen corners and the RT corners.</summary>
        public float MaxCornerErrorPx()
        {
            if (_cam == null || _rt == null) return float.NaN;
            Matrix4x4 vp = _cam.projectionMatrix * _cam.worldToCameraMatrix;
            float worst = 0f;
            foreach (Vector3 c in config.CornersW())
            {
                Vector3 ndc = vp.MultiplyPoint(WToUnity(c));
                float dx = (ndc.x - Mathf.Sign(c.x)) * 0.5f * _rt.width;
                float dy = (ndc.y - Mathf.Sign(c.y)) * 0.5f * _rt.height;
                worst = Mathf.Max(worst, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return worst;
        }

        void OnEnable()
        {
            _cam = GetComponent<Camera>();
            if (config == null || !(eyeProvider is IEyeProvider))
            {
                Debug.LogError("OffAxisCamera needs a ScreenConfig and an IEyeProvider component.", this);
                enabled = false;
            }
        }

        void OnDisable() => ReleaseTexture();

        void OnValidate()
        {
            if (eyeProvider != null && !(eyeProvider is IEyeProvider))
            {
                Debug.LogError($"{eyeProvider.GetType().Name} does not implement IEyeProvider.", this);
                eyeProvider = null;
            }
        }

        void LateUpdate()
        {
            EnsureTexture();

            HasEye = eyeProvider is IEyeProvider p && eyeProvider != null
                     && p.TryGetEye(out Vector3 e) && e.z > 1f && Apply(e);
        }

        bool Apply(Vector3 e)
        {
            EyeW = e;
            transform.SetPositionAndRotation(WToUnity(e), Quaternion.identity);
            _cam.nearClipPlane = config.nearMm;
            _cam.farClipPlane = config.farMm;
            _cam.projectionMatrix = BuildOffAxisProjection(
                e, config.screenWidthMm, config.screenHeightMm, config.nearMm, config.farMm);
            return true;
        }

        void EnsureTexture()
        {
            int w = config.rtWidthPx, h = config.RtHeightPx;
            if (_rt != null && _rt.width == w && _rt.height == h) return;
            ReleaseTexture();
            _rt = new RenderTexture(w, h, 24) 
            {
                // Mipmaps: the compositor shows the window much smaller than the texture.
                name = "WindowRT", antiAliasing = 4, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 8
            };
            _cam.targetTexture = _rt;
        }

        void ReleaseTexture()
        {
            if (_rt == null) return;
            if (_cam != null) _cam.targetTexture = null;
            _rt.Release();
            Destroy(_rt);
            _rt = null;
        }
    }
}
