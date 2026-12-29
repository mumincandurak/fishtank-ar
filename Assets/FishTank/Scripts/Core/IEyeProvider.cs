using UnityEngine;

namespace FishTank
{
    /// <summary>Source of the eye position (keyboard now, tracked camera in stage B).</summary>
    public interface IEyeProvider
    {
        /// <summary>Eye in the window frame W, in mm, with e_z > 0. False if there is no valid eye.</summary>
        bool TryGetEye(out Vector3 eyeW_mm);
    }
}
