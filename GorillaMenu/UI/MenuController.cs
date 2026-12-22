using GorillaMenu.Features;
using GorillaMenu.Input;
using GorillaMenu.Plugin;
using UnityEngine;

namespace GorillaMenu.UI
{
    internal sealed class MenuController
    {
        private readonly WristMenu wrist;
        private readonly MenuView view;
        private readonly MenuNavigation navigation;
        private readonly MenuAudio audio;
        private readonly PluginConfiguration config;
        private readonly VRInput input = new VRInput();
        private readonly SpectatorView spectator;
        private readonly LocalLighting lighting = new LocalLighting();
        private MenuControl hover;
        private MenuControl captured;
        private bool open;
        private bool startupPending;
        private string notice;
        private float noticeUntil;
        private float nextValueRefresh;
        private float hoverSince;

        public MenuController(WristMenu wrist, MenuStyle style, MenuAudio audio, PluginConfiguration config, Transform owner)
        {
            this.wrist = wrist;
            this.audio = audio;
            this.config = config;
            spectator = new SpectatorView(owner);
            startupPending = config.OpenOnStart.Value;
            view = new MenuView(wrist.Root, style, Scroll, ResetConfig);
            var registry = new FeatureRegistry(config, input, spectator, lighting, ConfirmReset, Notify);
            navigation = new MenuNavigation(registry.Items);
            Render();
        }

        public void Tick(float now, float delta)
        {
            input.Sample(now, config.Binding.Value, config.SelectButton.Value);
            var eye = input.HeadTracked ? input.Camera : null;
            if (spectator.Tick(eye, config.Read(config.FieldOfView)))
                Notify("Desktop spectator stopped");
            if (eye == null && lighting.Active)
            {
                lighting.Stop();
                Notify("Scene lighting restored");
            }
            else if (lighting.Tick())
                Notify("Scene lighting changed. Preset released.");

            if (startupPending && input.LeftTracked)
            {
                startupPending = false;
                SetOpen(true);
            }
            else if (input.Open.Pressed)
                SetOpen(!open);

            if (!input.LeftTracked && open)
                SetOpen(false);

            bool dragging = captured?.Drag != null;
            bool interactive = wrist.Tick(input, open, dragging, delta);
            if (!interactive || !input.RightTracked)
            {
                ClearPointer();
                if (!interactive)
                    input.ResetSelection();
            }
            else
            {
                if (!dragging && input.Scroll != 0)
                    Scroll(input.Scroll);
                Interact(now);
            }

            if (wrist.Visible)
            {
                if (now >= nextValueRefresh)
                {
                    nextValueRefresh = now + 0.25f;
                    view.UpdateValues();
                }

                view.Status(now < noticeUntil ? notice : InputHint());
            }
            config.Tick(now);
        }

        public void Suspend()
        {
            try { StopEffects(); }
            finally
            {
                wrist.Hide();
                input.Reset();
                audio.Stop();
                noticeUntil = 0f;
                SetOpen(false);
            }
        }

        private void Interact(float now)
        {
            bool onPlane = wrist.Project(input.RightPose, out Vector2 local);
            bool inside = onPlane && Mathf.Abs(local.x) <= MenuView.Width * 0.5f && Mathf.Abs(local.y) <= MenuView.Height * 0.5f;
            var target = inside ? view.Hit(local) : null;
            if (target != hover)
            {
                hover?.Paint(false, hover == captured);
                hover = target;
                hoverSince = now;
            }

            if (input.Select.Pressed)
                captured = target;

            if (captured?.Drag != null && onPlane && (input.Select.Held || input.Select.Released))
            {
                var track = captured.DragArea;
                Vector3 onTrack = track.InverseTransformPoint(view.Root.TransformPoint(local));
                captured.Drag(Mathf.InverseLerp(0f, track.rect.width, onTrack.x));
                view.UpdateValues();
            }

            captured?.Paint(captured == hover, true);
            if (hover != captured)
                hover?.Paint(true, false, Mathf.Clamp01((now - hoverSince) * 11f));
            view.PlacePointer(inside, local, hover != null);
            if (!input.Select.Released)
                return;

            var previous = captured;
            captured = null;
            if (previous == null)
                return;

            previous.Paint(previous == hover, false);
            if (previous.Drag != null)
                Render();
            else if (previous == target && previous.Click != null)
            {
                previous.Click();
                audio.Click();
                Render();
            }
        }

        private void Render()
        {
            ClearPointer();
            view.Render(navigation);
        }

        private void Scroll(int delta)
        {
            if (navigation.MovePage(delta))
                Render();
        }

        private void SetOpen(bool value)
        {
            open = value;
            input.ResetSelection();
            ClearPointer();
            if (value)
                Render();
            else
                config.Flush();
        }

        private void ClearPointer()
        {
            captured?.Paint(false, false);
            hover?.Paint(false, false);
            captured = hover = null;
            view.PlacePointer(false, default, false);
        }

        private void ConfirmReset() => navigation.ConfirmReset();

        private void ResetConfig()
        {
            StopEffects();
            config.Reset();
            navigation.Back();
            Notify("Menu defaults restored");
        }

        private void StopEffects()
        {
            try { spectator.Stop(); }
            finally { lighting.Stop(); }
        }

        private string InputHint()
        {
            if (!input.RightTracked)
                return "Right controller tracking unavailable";
            switch (config.SelectButton.Value)
            {
                case SelectBinding.PrimaryButton: return "Right primary selects   /   Right stick turns pages";
                case SelectBinding.SecondaryButton: return "Right secondary selects   /   Right stick turns pages";
                default: return "Right trigger selects   /   Right stick turns pages";
            }
        }

        private void Notify(string message)
        {
            notice = message;
            noticeUntil = Time.realtimeSinceStartup + 3.25f;
        }
    }
}
