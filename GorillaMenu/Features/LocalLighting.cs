using GorillaMenu.Plugin;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GorillaMenu.Features
{
    internal sealed class LocalLighting
    {
        private Light sun;
        private OwnedValue<Color> color;
        private OwnedValue<float> intensity;

        public bool Active => sun != null;

        public string Toggle(DayPeriod period)
        {
            if (Active)
            {
                Stop();
                return "Scene lighting restored";
            }

            var target = FindDirectionalLight();
            if (target == null)
                return "No enabled scene directional light";

            sun = target;
            color = new OwnedValue<Color>(() => target.color, value => target.color = value, (left, right) => left == right);
            intensity = new OwnedValue<float>(() => target.intensity, value => target.intensity = value, Mathf.Approximately);
            Apply(period, target.color, target.intensity);
            return period + " lighting on";
        }

        public string SetPreset(DayPeriod period)
        {
            if (!Active)
                return period + " lighting selected";
            if (Tick())
                return "Lighting changed in the scene. Enable it again to apply the preset.";

            Apply(period, color.Original, intensity.Original);
            return period + " lighting on";
        }

        public bool Tick()
        {
            if (color == null)
                return false;

            if (sun != null && sun.isActiveAndEnabled && color.IsCurrent && intensity.IsCurrent)
                return false;

            Stop();
            return true;
        }

        public void Stop()
        {
            try
            {
                if (sun != null)
                {
                    try { color?.Restore(); }
                    finally { intensity?.Restore(); }
                }
            }
            finally
            {
                sun = null;
                color = null;
                intensity = null;
            }
        }

        private void Apply(DayPeriod period, Color original, float originalIntensity)
        {
            switch (period)
            {
                case DayPeriod.Evening:
                    color.Apply(original * new Color(1f, 0.72f, 0.47f, 1f));
                    intensity.Apply(originalIntensity * 0.72f);
                    break;
                case DayPeriod.Night:
                    color.Apply(original * new Color(0.52f, 0.66f, 1f, 1f));
                    intensity.Apply(originalIntensity * 0.30f);
                    break;
                default:
                    color.Apply(original * new Color(1f, 0.97f, 0.87f, 1f));
                    intensity.Apply(originalIntensity);
                    break;
            }
        }

        private static Light FindDirectionalLight()
        {
            var assigned = RenderSettings.sun;
            if (Suitable(assigned))
                return assigned;

            Scene active = SceneManager.GetActiveScene();
            Light strongest = null;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (Suitable(light) && light.gameObject.scene == active && (strongest == null || light.intensity > strongest.intensity))
                    strongest = light;

            return strongest;
        }

        private static bool Suitable(Light light) =>
            light != null && light.isActiveAndEnabled && light.type == LightType.Directional && light.intensity > 0f;
    }
}
