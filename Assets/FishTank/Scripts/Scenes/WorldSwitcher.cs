using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FishTank
{
    /// <summary>Several virtual worlds behind the same window; M shows the next one.</summary>
    public class WorldSwitcher : MonoBehaviour
    {
        [Serializable]
        public class World
        {
            public string name;
            public GameObject root;
            public Color ambient, background;
        }

        public Camera windowCamera;
        public World[] worlds;
        public int current;

        void Awake() => Show(current);

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Show((current + 1) % worlds.Length);
        }

        public void Show(int index)
        {
            current = index;
            for (int i = 0; i < worlds.Length; i++) worlds[i].root.SetActive(i == index);
            RenderSettings.ambientLight = worlds[index].ambient;
            windowCamera.backgroundColor = worlds[index].background;
        }
    }
}
