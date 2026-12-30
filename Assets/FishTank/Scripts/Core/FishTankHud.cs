using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>Small overlay: eye position, fps and screen-corner error. H: full text, short text (if any), nothing.</summary>
    public class FishTankHud : MonoBehaviour
    {
        public OffAxisCamera source;
        public bool visible = true;
        [Tooltip("Extra keys of the scene.")]
        public string sceneKeys = "";

        /// <summary>Optional extra lines.</summary>
        [System.NonSerialized] public System.Func<string> status;
        /// <summary>Optional short text that covers less of the picture; shown first when set.</summary>
        [System.NonSerialized] public System.Func<string> shortStatus;
        bool _full;

        float _smoothedDt = 1f / 60f;
        GUIStyle _style;

        void Update()
        {
            _smoothedDt = Mathf.Lerp(_smoothedDt, Time.unscaledDeltaTime, 0.05f);
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            {
                // short -> full -> hidden -> short; without a short text: full <-> hidden
                if (!visible) { visible = true; _full = false; }
                else if (shortStatus != null && !_full) _full = true;
                else visible = false;
            }
        }

        void OnGUI()
        {
            if (!visible || source == null || Event.current.type != EventType.Repaint) return;
            _style ??= new GUIStyle(GUI.skin.label) { richText = false };
            _style.fontSize = Mathf.Max(11, Screen.height / 45);

            Vector3 e = source.EyeW;
            string text = $"eye W  x {e.x:F0}  y {e.y:F0}  z {e.z:F0} mm{(source.HasEye ? "" : "  (NO EYE)")}\n" +
                          $"{1f / _smoothedDt:F0} fps   corner error {source.MaxCornerErrorPx():F3} px\n" +
                          "arrows/WASD move, Q/E closer/farther, R reset, T tour, H hide" + sceneKeys + (status == null ? "" : "\n" + status());
            if (shortStatus != null && !_full) text = shortStatus();
            Vector2 size = _style.CalcSize(new GUIContent(text));
            var box = new Rect(10, 10, size.x + 16, size.y + 12);
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = old;
            _style.Draw(new Rect(18, 16, size.x, size.y), text, false, false, false, false);
        }
    }
}
