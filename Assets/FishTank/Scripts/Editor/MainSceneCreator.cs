using OpenCVForUnity.UnityIntegration.Helper.SourceToMat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FishTank.EditorTools
{
    /// <summary>Recreates Scenes/Main.unity: tracking, compositing and both virtual worlds.</summary>
    public static class MainSceneCreator
    {
        const string ScenePath = "Assets/FishTank/Scenes/Main.unity";

        [MenuItem("FishTank/Create Main Scene")]
        public static void CreateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Create();
        }

        public static void Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;

            OffAxisCamera window = FishTankRig.CreateRig();
            GameObject rig = window.transform.parent.gameObject;
            var keyboard = rig.GetComponent<KeyboardEyeProvider>();
            keyboard.startEyeMm = new Vector3(0f, -400f, 620f);
            keyboard.minZMm = 150f;
            rig.GetComponent<WindowDisplay>().targetDisplay = 1; // true fish-tank mode: the same window on the monitor itself
            var calibration = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/FishTank/Data/camera_parameters1280x720.xml");

            var composite = new GameObject("Compositor").AddComponent<Compositor>();
            composite.window = window;
            composite.compositeMaterial = SceneMaterials.Get("Composite", "FishTank/Composite");

            var simulation = new GameObject("Simulated Camera").AddComponent<SimulatedFrameSource>();
            simulation.eye = keyboard;
            simulation.config = window.config;
            simulation.calibrationXml = calibration;
            simulation.shader = Shader.Find("Hidden/FishTank/SimulatedCamera");

            var phone = new GameObject("Phone Camera");
            phone.AddComponent<MultiSourceToMatHelper>().ApplyHelperKindInEditMode(MultiSourceHelperKind.WebCamTexture);
            var webcam = phone.AddComponent<WebcamFrameSource>();
            webcam.enabled = false; // V switches to it

            var tracker = new GameObject("Tracker").AddComponent<ScreenTracker>();
            tracker.config = window.config;
            tracker.calibrationXml = calibration;
            tracker.source = simulation;
            tracker.compositor = composite;
            window.eyeProvider = tracker;
            var recorder = tracker.gameObject.AddComponent<TrackingRecorder>();
            recorder.tracker = tracker;

            var hud = rig.GetComponent<FishTankHud>();
            hud.sceneKeys = "\nV camera/simulation, M world, C compositing, K filter, J measure, L layout, N latency, O turn picture, P butterfly";
            var controls = tracker.gameObject.AddComponent<MainControls>();
            controls.tracker = tracker;
            controls.compositor = composite;
            controls.recorder = recorder;
            controls.hud = hud;
            controls.webcam = webcam;
            controls.simulation = simulation;
            controls.layout = tracker.gameObject.AddComponent<LayoutCalibration>();
            controls.layout.tracker = tracker;
            controls.latency = tracker.gameObject.AddComponent<LatencyMeter>();
            controls.latency.tracker = tracker;

            var worlds = new GameObject("Worlds").AddComponent<WorldSwitcher>();
            worlds.windowCamera = window.GetComponent<Camera>();
            worlds.worlds = new[]
            {
                new WorldSwitcher.World { name = "Campus", root = CampusSceneCreator.CreateWorld(window), ambient = CampusSceneCreator.Ambient, background = CampusSceneCreator.Background },
                new WorldSwitcher.World { name = "Tunnel", root = TunnelSceneCreator.CreateWorld(window), ambient = TunnelSceneCreator.Ambient, background = window.GetComponent<Camera>().backgroundColor }
            };
            // The phone sees the window from about 70 cm and from the front: nearer ground, smaller scale, campus centre
            // in that direction. (CampusWorld.unity keeps the close-up view.)
            var campus = worlds.GetComponentInChildren<CampusWorldBuilder>(true) ?? worlds.worlds[0].root.GetComponentInChildren<CampusWorldBuilder>(true);
            campus.groundZMm = 420f;
            campus.metersToMm = 1.05f;
            campus.mapShiftMm = new Vector2(0f, 261f);
            // From above the model looks like a flat map: higher buildings and a lower sun with longer shadows.
            campus.heightExaggeration = 3f;
            campus.sunDirection = new Vector3(-0.75f, 0.45f, 1f);
            campus.transform.parent.GetComponentInChildren<Light>(true).transform.rotation = Quaternion.LookRotation(campus.sunDirection);
            foreach (WorldSwitcher.World w in worlds.worlds) w.root.transform.SetParent(worlds.transform, false);
            RenderSettings.ambientLight = CampusSceneCreator.Ambient;
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
