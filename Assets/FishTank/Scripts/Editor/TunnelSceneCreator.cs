using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank.EditorTools
{
    /// <summary>Recreates Scenes/TunnelTest.unity from scratch.</summary>
    public static class TunnelSceneCreator
    {
        const string ScenePath = "Assets/FishTank/Scenes/TunnelTest.unity";

        [MenuItem("FishTank/Create Tunnel Scene")]
        public static void CreateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Create();
        }

        public static void Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            CreateWorld(FishTankRig.CreateRig());
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static readonly Color Ambient = new Color(0.35f, 0.35f, 0.38f);

        /// <summary>Light and tunnel below one root object.</summary>
        public static GameObject CreateWorld(OffAxisCamera rig)
        {
            var root = new GameObject("Tunnel World");
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
            light.transform.SetParent(root.transform, false);

            var builder = new GameObject("TunnelScene").AddComponent<TunnelSceneBuilder>();
            builder.transform.SetParent(root.transform, false);
            builder.config = rig.config;
            builder.unlitMaterial = SceneMaterials.Get("Unlit", "Unlit/Color");
            builder.litMaterial = SceneMaterials.Get("Lit", "Standard");
            builder.textMaterial = SceneMaterials.Get("Text3D", "FishTank/Text3D");
            return root;
        }
    }

    /// <summary>Base materials saved as assets, so their shaders are also included in builds.</summary>
    public static class SceneMaterials
    {
        const string Folder = "Assets/FishTank/Materials";

        public static Material Get(string name, string shader)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/FishTank", "Materials");
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
