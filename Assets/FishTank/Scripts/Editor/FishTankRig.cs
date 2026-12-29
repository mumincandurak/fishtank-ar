using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FishTank.EditorTools
{
    /// <summary>Creates the shared rig (eye + off-axis camera + display + HUD) used by every scene.</summary>
    public static class FishTankRig
    {
        const string ConfigPath = "Assets/FishTank/ScreenConfig.asset";

        public static ScreenConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<ScreenConfig>(ConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<ScreenConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        [MenuItem("FishTank/Add Rig To Scene")]
        public static OffAxisCamera CreateRig()
        {
            var root = new GameObject("FishTankRig");
            var eye = root.AddComponent<KeyboardEyeProvider>();

            var camGo = new GameObject("OffAxisCamera");
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            var offAxis = camGo.AddComponent<OffAxisCamera>();
            offAxis.config = LoadOrCreateConfig();
            offAxis.eyeProvider = eye;

            root.AddComponent<WindowDisplay>().source = offAxis;
            root.AddComponent<FishTankHud>().source = offAxis;

            Undo.RegisterCreatedObjectUndo(root, "Add FishTank rig");
            EditorSceneManager.MarkSceneDirty(root.scene);
            return offAxis;
        }
    }
}
