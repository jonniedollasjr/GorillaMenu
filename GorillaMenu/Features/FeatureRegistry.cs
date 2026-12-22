using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using GorillaMenu.Input;
using GorillaMenu.Plugin;
using UnityEngine;

namespace GorillaMenu.Features
{
    internal sealed class FeatureRegistry
    {
        private readonly PluginConfiguration config;
        private readonly List<MenuItem> items = new List<MenuItem>();

        public FeatureRegistry(PluginConfiguration config, VRInput input, SpectatorView spectator, LocalLighting lighting,
            Action confirmReset, Action<string> notify)
        {
            this.config = config;
            const Category move = Category.Movement;
            Locked(move, "Platforms", "Needs a verified locomotion and collision integration.");
            Locked(move, "Fly", "Needs authorized local-player movement.");
            Locked(move, "Speed Boost", "Needs verified maxJumpSpeed and jumpMultiplier access.");
            Locked(move, "Low Gravity", "Needs the verified player Rigidbody and physics path.");
            Locked(move, "No Slip", "Needs the verified hand-slide implementation.");
            Locked(move, "High Jump", "Needs the verified push-off and jump path.");

            const Category utility = Category.Utility;
            Locked(utility, "Long Arms", "Needs verified tracking and rig offsets.");
            Locked(utility, "Checkpoint", "Needs verified position, respawn and session hooks.");
            Add(new MenuItem(utility, "First-Person Camera", "Render the headset pose from a desktop-only camera.", ControlKind.Toggle)
            {
                Run = () => notify(spectator.Toggle(input.HeadTracked ? input.Camera : null, config.Read(config.FieldOfView))),
                Value = () => spectator.Active ? 1f : 0f
            });
            Add(new MenuItem(utility, "Time of Day", "Apply the selected preset to local scene lighting.", ControlKind.Toggle)
            {
                Run = () => notify(lighting.Toggle(config.Period.Value)),
                Value = () => lighting.Active ? 1f : 0f
            });
            Choice(utility, "Lighting Preset", "Choose Day, Evening or Night.", config.Period, chosen: value => notify(lighting.SetPreset(value)));
            Slider(utility, "Spectator FOV", "Adjust desktop vertical FOV.", config.FieldOfView, 1f, "°");

            const Category settings = Category.Settings;
            Choice(settings, "Menu Button", "Select the left-hand opening control.", config.Binding,
                new[] { "Secondary", "Primary", "Grip", "Stick click" });
            Choice(settings, "Select Button", "Select the right-hand interaction control.", config.SelectButton,
                new[] { "Trigger", "Primary", "Secondary" });
            Slider(settings, "Menu Scale", "Resize the wrist plate.", config.Scale, 0.05f, "%");
            Slider(settings, "Wrist Height", "Raise or lower the wrist plate.", config.Height, 0.01f, " cm");
            Slider(settings, "Wrist Reach", "Move the plate forward from the wrist.", config.Reach, 0.01f, " cm");
            Slider(settings, "Pointer Pitch", "Tilt the right-hand pointer.", config.AimPitch, 1f, "°");
            Slider(settings, "Animation Speed", "Adjust the opening and closing speed.", config.Speed, 0.1f, "×");
            Slider(settings, "Sound Volume", "Adjust interface feedback volume.", config.Volume, 0.05f, "%");
            Add(new MenuItem(settings, "Open on Startup", "Show the plate when the left hand is tracked.", ControlKind.Toggle)
            {
                Run = () => config.Set(config.OpenOnStart, !config.OpenOnStart.Value),
                Value = () => config.OpenOnStart.Value ? 1f : 0f
            });
            Add(new MenuItem(settings, "Left Grip / Trigger", "Live input from the left controller.", ControlKind.Information)
            {
                Display = input.Left.Describe
            });
            Add(new MenuItem(settings, "Right Grip / Trigger", "Live input from the right controller.", ControlKind.Information)
            {
                Display = input.Right.Describe
            });
            Add(new MenuItem(settings, "Reset Settings", "Restore defaults and turn off local effects.", ControlKind.Action)
            {
                ActionLabel = "RESET", Run = confirmReset
            });
        }

        public IReadOnlyList<MenuItem> Items => items;

        private void Add(MenuItem item) => items.Add(item);

        private void Locked(Category category, string title, string description) =>
            Add(new MenuItem(category, title, description, ControlKind.Unavailable));

        private void Slider(Category cat, string title, string description, ConfigEntry<float> entry, float step, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            Add(new MenuItem(cat, title, description, ControlKind.Slider)
            {
                Value = () => Mathf.InverseLerp(range.MinValue, range.MaxValue, config.Read(entry)),
                Change = fraction =>
                {
                    float raw = Mathf.Lerp(range.MinValue, range.MaxValue, Mathf.Clamp01(fraction));
                    config.Set(entry, Mathf.Clamp(Mathf.Round(raw / step) * step, range.MinValue, range.MaxValue));
                },
                Display = () =>
                {
                    float value = config.Read(entry);
                    if (unit == "%" || unit == " cm")
                        return Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture) + unit;
                    return value.ToString("0.#", CultureInfo.InvariantCulture) + unit;
                }
            });
        }

        private void Choice<T>(Category cat, string title, string description, ConfigEntry<T> entry,
            string[] labels = null, Action<T> chosen = null) where T : Enum
        {
            var values = (T[])Enum.GetValues(typeof(T));
            Add(new MenuItem(cat, title, description, ControlKind.Choice)
            {
                Options = labels ?? Enum.GetNames(typeof(T)),
                Selection = () => Mathf.Max(0, Array.IndexOf(values, entry.Value)),
                Choose = index =>
                {
                    var value = values[index];
                    config.Set(entry, value);
                    chosen?.Invoke(value);
                }
            });
        }
    }
}
