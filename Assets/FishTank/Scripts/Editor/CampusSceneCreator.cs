using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank.EditorTools
{
    /// <summary>Recreates Scenes/CampusWorld.unity from scratch.</summary>
    public static class CampusSceneCreator
    {
        const string ScenePath = "Assets/FishTank/Scenes/CampusWorld.unity";

        [MenuItem("FishTank/Create Campus Scene")]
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
            OffAxisCamera rig = FishTankRig.CreateRig();
            // Opening view chosen by trying positions in the running scene; R returns to it.
            ((KeyboardEyeProvider)rig.eyeProvider).startEyeMm = new Vector3(0f, 49f, 245f);
            rig.GetComponent<Camera>().backgroundColor = Background;
            rig.transform.parent.GetComponent<FishTankHud>().sceneKeys = ", P butterfly";
            CreateWorld(rig);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static readonly Color Ambient = new Color(0.38f, 0.43f, 0.52f), Background = new Color(0.55f, 0.56f, 0.45f);

        /// <summary>Sun, campus and butterflies below one root object.</summary>
        public static GameObject CreateWorld(OffAxisCamera rig)
        {
            var root = new GameObject("Campus World");
            // Sun: from the viewer's side (-z) down to the ground (+z), slanted so that shadows show the heights.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.05f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;

            var world = new GameObject("CampusWorld").AddComponent<CampusWorldBuilder>();
            world.config = rig.config;
            world.campusJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FishTank/Data/campus.json");
            world.solidMaterial = SceneMaterials.Get("VertexColorLit", "FishTank/VertexColorLit");
            world.solidMaterial.SetFloat("_Mottle", 0.35f);
            EditorUtility.SetDirty(world.solidMaterial);
            AssetDatabase.SaveAssets();
            world.movingMaterial = SceneMaterials.Get("VertexColorMoving", "FishTank/VertexColorLit");
            world.logoMaterial = SceneMaterials.Get("InlaidLogo", "FishTank/InlaidLogo");
            world.logoMaterial.mainTexture = LoadLogo();
            EditorUtility.SetDirty(world.logoMaterial);
            world.signMaterial = SceneMaterials.Get("CampusSigns", "Unlit/Texture");
            world.signMaterial.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FishTank/Textures/campus_signs.png");
            EditorUtility.SetDirty(world.signMaterial);
            world.glassMaterial = SceneMaterials.Get("GreenhouseGlass", "Legacy Shaders/Transparent/Diffuse");
            world.glassMaterial.color = new Color(0.8f, 0.93f, 0.97f, 0.24f);
            EditorUtility.SetDirty(world.glassMaterial);
            const string screens = "Assets/FishTank/Textures/sun_screen.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(screens);
            importer.alphaIsTransparency = importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.5f;
            importer.SaveAndReimport();
            world.screenMaterial = SceneMaterials.Get("SunScreens", "Legacy Shaders/Transparent/Cutout/Diffuse");
            world.screenMaterial.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(screens);
            EditorUtility.SetDirty(world.screenMaterial);
            world.membraneMaterial = SceneMaterials.Get("TentMembrane", "FishTank/Membrane");
            EditorUtility.SetDirty(world.membraneMaterial);
            world.cloudMaterial = SceneMaterials.Get("Cloud", "FishTank/Cloud");
            const string wing = "Assets/FishTank/Textures/butterfly_wing.png";
            var wingImporter = (TextureImporter)AssetImporter.GetAtPath(wing);
            wingImporter.alphaIsTransparency = wingImporter.mipMapsPreserveCoverage = true;
            wingImporter.alphaTestReferenceValue = 0.5f;
            wingImporter.wrapMode = TextureWrapMode.Clamp;
            wingImporter.SaveAndReimport();
            var butterfly = new GameObject("Butterflies").AddComponent<ButterflyFlight>();
            butterfly.window = rig;
            butterfly.bodyMaterial = world.movingMaterial;
            butterfly.wingMaterial = SceneMaterials.Get("ButterflyWing", "FishTank/ButterflyWing");
            butterfly.wingMaterial.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(wing);
            EditorUtility.SetDirty(butterfly.wingMaterial);
            sun.transform.rotation = Quaternion.LookRotation(world.sunDirection);
            foreach (Component c in new Component[] { sun, world, butterfly }) c.transform.SetParent(root.transform, true);
            return root;
        }

        static Texture2D LoadLogo()
        {
            const string path = "Assets/FishTank/Textures/gtu_logo.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 16; // the walls are seen at grazing angles
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
