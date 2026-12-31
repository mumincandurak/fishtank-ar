using OpenCVForUnity.CoreModule;
using UnityEngine;

namespace FishTank
{
    /// <summary>Delivers camera frames as OpenCV image and as texture of exactly the same frame.</summary>
    public abstract class FrameSource : MonoBehaviour
    {
        /// <summary>True when there is a new frame. The outputs stay valid until the next one.</summary>
        public abstract bool TryGetFrame(out Mat rgba, out Texture texture, out double timeSec);
        /// <summary>Real pose, if the source knows it (simulation only).</summary>
        public virtual CameraPose? TruePose => null;
        public abstract string Status { get; }
        /// <summary>Turn the picture by 180 degrees before it is used.</summary>
        public bool TurnedOver { get; set; }
        /// <summary>The device may turn its picture by itself (phone).</summary>
        public virtual bool TurnsByItself => false;
    }
}
