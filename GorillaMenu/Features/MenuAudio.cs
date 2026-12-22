using System;
using GorillaMenu.Plugin;
using UnityEngine;

namespace GorillaMenu.Features
{
    internal sealed class MenuAudio : IDisposable
    {
        private readonly PluginConfiguration config;
        private readonly AudioSource source;
        private readonly AudioClip clip;

        public MenuAudio(GameObject root, PluginConfiguration config)
        {
            this.config = config;
            source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            const int sampleRate = 22050;
            const float duration = 0.055f;
            var samples = new float[Mathf.RoundToInt(duration * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = Mathf.Min(time / 0.008f, 1f) * Mathf.Pow(1f - time / duration, 2f);
                samples[i] = envelope * Mathf.Sin(Mathf.PI * 2f * 580f * time) * 0.38f;
            }

            clip = AudioClip.Create("Gorilla Menu click", samples.Length, 1, sampleRate, false);
            if (!clip.SetData(samples, 0))
            {
                UnityEngine.Object.Destroy(clip);
                throw new InvalidOperationException("Could not write the Gorilla Menu feedback tone.");
            }
        }

        public void Click()
        {
            float volume = config.Read(config.Volume);
            if (volume > 0f)
                source.PlayOneShot(clip, volume * 0.34f);
        }

        public void Stop() => source.Stop();

        public void Dispose()
        {
            if (source != null) source.Stop();
            if (clip != null) UnityEngine.Object.Destroy(clip);
        }
    }
}
