using System;
using UnityEngine;
using UnityEngine.XR;

namespace GorillaMenu.Features
{
    internal sealed class SpectatorView
    {
        private readonly Transform owner;
        private readonly OwnedValue<GameViewRenderMode> mirrorMode = new OwnedValue<GameViewRenderMode>(
            ReadMirror, WriteMirror, (left, right) => left == right);
        private Camera source;
        private Camera desktop;
        private bool running;

        public SpectatorView(Transform owner) => this.owner = owner;

        public bool Active => running && desktop != null && desktop.isActiveAndEnabled;

        public string Toggle(Camera eye, float fov)
        {
            if (running)
            {
                Stop();
                return "Desktop spectator off";
            }

            if (eye == null || !eye.stereoEnabled)
                return "A tracked stereo camera is required";

            try
            {
                if (desktop == null)
                {
                    var cameraObject = new GameObject("Gorilla Menu Desktop Camera");
                    cameraObject.SetActive(false);
                    cameraObject.transform.SetParent(owner, false);
                    desktop = cameraObject.AddComponent<Camera>();
                    desktop.enabled = false;
                    desktop.stereoTargetEye = StereoTargetEyeMask.None;
                    desktop.targetDisplay = 0;
                    desktop.clearFlags = CameraClearFlags.Skybox;
                    desktop.allowHDR = false;
                    desktop.allowMSAA = false;
                    cameraObject.SetActive(true);
                }

                source = eye;
                desktop.depth = eye.depth + 10f;
                desktop.backgroundColor = eye.backgroundColor;
                desktop.nearClipPlane = Mathf.Max(0.025f, eye.nearClipPlane);
                desktop.farClipPlane = Mathf.Max(desktop.nearClipPlane + 1f, eye.farClipPlane);
                Sync(fov);
                mirrorMode.Apply(GameViewRenderMode.None);
                if (!mirrorMode.IsCurrent)
                {
                    Stop();
                    return "Desktop mirror mode is unavailable";
                }

                desktop.enabled = true;
                running = true;
                return "Desktop spectator on";
            }
            catch (Exception error) when (error is UnityException || error is NotSupportedException || error is MissingMethodException)
            {
                Stop();
                return "Desktop spectator unsupported by this XR runtime";
            }
        }

        public bool Tick(Camera eye, float fov)
        {
            if (!running)
                return false;

            if (!Active || source == null || source != eye || !mirrorMode.IsCurrent)
            {
                Stop();
                return true;
            }

            Sync(fov);
            return false;
        }

        public void Stop()
        {
            running = false;
            if (desktop != null)
                desktop.enabled = false;
            source = null;
            try
            {
                mirrorMode.Restore();
            }
            catch (Exception error) when (error is UnityException || error is NotSupportedException || error is MissingMethodException)
            {
                Debug.LogWarning($"Gorilla Menu could not restore the XR desktop mirror: {error.Message}");
            }
        }

        private void Sync(float fov)
        {
            desktop.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            if (desktop.cullingMask != source.cullingMask)
                desktop.cullingMask = source.cullingMask;
            if (!Mathf.Approximately(desktop.fieldOfView, fov))
                desktop.fieldOfView = fov;
        }

        private static GameViewRenderMode ReadMirror() => XRSettings.gameViewRenderMode;
        private static void WriteMirror(GameViewRenderMode mode) => XRSettings.gameViewRenderMode = mode;
    }
}
