using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace GorillaMenu.Plugin
{
    internal enum OpenBinding { SecondaryButton, PrimaryButton, GripButton, StickClick }
    internal enum SelectBinding { Trigger, PrimaryButton, SecondaryButton }
    internal enum DayPeriod { Day, Evening, Night }

    internal sealed class PluginConfiguration
    {
        private readonly ConfigFile file;
        private readonly ManualLogSource log;
        private readonly List<ConfigEntryBase> entries = new List<ConfigEntryBase>();
        private bool dirty;
        private bool changed;
        private float saveAfter;

        public PluginConfiguration(ConfigFile file, ManualLogSource log)
        {
            this.file = file;
            this.log = log;
            file.SaveOnConfigSet = false;
            Scale = Range("Interface", "Scale", 1f, 0.75f, 1.30f, "Wrist panel scale multiplier.");
            Height = Range("Interface", "WristHeight", 0.09f, 0.04f, 0.19f, "Vertical lift above the left controller in metres.");
            Reach = Range("Interface", "WristReach", 0.08f, 0.02f, 0.17f, "Forward offset from the controller in metres.");
            Speed = Range("Interface", "AnimationSpeed", 1f, 0.5f, 2f, "Opening and closing speed.");
            Volume = Range("Interface", "Volume", 0.35f, 0f, 1f, "Volume for interface feedback.");
            OpenOnStart = Bind("Interface", "OpenOnStart", false, "Open when tracked XR first becomes available.");
            Binding = Bind("Input", "LeftOpenButton", OpenBinding.SecondaryButton, "Unity XR left-hand input used to toggle the panel.");
            SelectButton = Bind("Input", "RightSelectButton", SelectBinding.Trigger, "Unity XR right-hand input used to select a control.");
            AimPitch = Range("Input", "AimPitch", 0f, -35f, 35f, "Right pointer pitch correction in degrees.");
            FieldOfView = Range("Spectator", "VerticalFov", 70f, 40f, 105f, "Vertical field of view on the desktop-only camera.");
            Period = Bind("Lighting", "Preset", DayPeriod.Day, "Time-of-day preset applied when Local lighting is enabled.");

            if (!File.Exists(file.ConfigFilePath))
            {
                MarkDirty();
                Flush();
            }
        }

        public ConfigEntry<float> Scale { get; }
        public ConfigEntry<float> Height { get; }
        public ConfigEntry<float> Reach { get; }
        public ConfigEntry<float> Speed { get; }
        public ConfigEntry<float> Volume { get; }
        public ConfigEntry<bool> OpenOnStart { get; }
        public ConfigEntry<OpenBinding> Binding { get; }
        public ConfigEntry<SelectBinding> SelectButton { get; }
        public ConfigEntry<float> AimPitch { get; }
        public ConfigEntry<float> FieldOfView { get; }
        public ConfigEntry<DayPeriod> Period { get; }

        public float Read(ConfigEntry<float> entry)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            return float.IsNaN(entry.Value) || float.IsInfinity(entry.Value) ? (float)entry.DefaultValue
                : Math.Min(range.MaxValue, Math.Max(range.MinValue, entry.Value));
        }

        public void Set<T>(ConfigEntry<T> entry, T value)
        {
            if (EqualityComparer<T>.Default.Equals(entry.Value, value))
                return;

            entry.Value = value;
            MarkDirty();
        }

        public void Reset()
        {
            foreach (var entry in entries)
                entry.BoxedValue = entry.DefaultValue;
            MarkDirty();
        }

        public void Tick(float now)
        {
            if (changed)
            {
                saveAfter = now + 0.55f;
                changed = false;
            }

            if (dirty && now >= saveAfter && !Flush())
                saveAfter = now + 8f;
        }

        public bool Flush()
        {
            if (!dirty)
                return true;

            try
            {
                file.Save();
                dirty = changed = false;
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                log.LogWarning($"Could not save Gorilla Menu preferences: {error.Message}");
                return false;
            }
        }

        private ConfigEntry<float> Range(string section, string key, float value, float min, float max, string description) =>
            Bind(section, key, value, description, new AcceptableValueRange<float>(min, max));

        private ConfigEntry<T> Bind<T>(string section, string key, T value, string description, AcceptableValueBase limits = null)
        {
            var entry = file.Bind(section, key, value, new ConfigDescription(description, limits));
            entries.Add(entry);
            if (typeof(T).IsEnum && !Enum.IsDefined(typeof(T), entry.Value))
                Set(entry, value);
            return entry;
        }

        private void MarkDirty() => dirty = changed = true;
    }
}
