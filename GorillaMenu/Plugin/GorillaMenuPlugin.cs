using System;
using BepInEx;
using GorillaMenu.Features;
using GorillaMenu.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GorillaMenu.Plugin
{
    [BepInPlugin(Id, "Gorilla Menu", "0.2.0")]
    public sealed class GorillaMenuPlugin : BaseUnityPlugin
    {
        public const string Id = "dev.spectral.gorillamenu";
        private GameObject owner;
        private PluginConfiguration settings;
        private MenuStyle style;
        private MenuAudio audio;
        private MenuController menu;
        private bool focused = true;

        private void OnEnable()
        {
            try
            {
                settings = new PluginConfiguration(Config, Logger);
                owner = new GameObject("Gorilla Menu Local Objects");
                DontDestroyOnLoad(owner);
                style = new MenuStyle();
                audio = new MenuAudio(owner, settings);
                menu = new MenuController(new WristMenu(owner.transform, settings), style, audio, settings, owner.transform);
                SceneManager.activeSceneChanged += SceneChanged;
                Logger.LogInfo($"Gorilla Menu initialized on Unity {Application.unityVersion}. Waiting for tracked Unity XR input.");
            }
            catch (Exception error)
            {
                Logger.LogError($"Gorilla Menu could not initialize: {error}");
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (!focused || menu == null)
                return;

            try
            {
                menu.Tick(Time.realtimeSinceStartup, Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            }
            catch (Exception error)
            {
                Logger.LogError($"Gorilla Menu stopped after a runtime error: {error}");
                enabled = false;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            this.focused = focused;
            if (!focused)
                menu?.Suspend();
        }

        private void SceneChanged(Scene previous, Scene current) => menu?.Suspend();

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            try { menu?.Suspend(); }
            catch (Exception error) { Logger.LogError($"Gorilla Menu could not fully restore local effects: {error}"); }
            menu = null;
            settings?.Flush();
            settings = null;
            audio?.Dispose();
            audio = null;
            style?.Dispose();
            style = null;
            if (owner != null)
            {
                owner.SetActive(false);
                Destroy(owner);
                owner = null;
            }
        }
    }
}
