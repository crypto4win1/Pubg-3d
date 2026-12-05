using UnityEngine;

namespace IronFront.Audio
{
    /// <summary>
    /// Procedural sound synthesis: gunshots, explosions, footsteps, doors,
    /// UI clicks and engine hum are generated as AudioClips at runtime,
    /// so the project needs zero external audio files.
    /// </summary>
    public static class AudioSynth
    {
        const int SampleRate = 22050;

        public static AudioClip Gunshot(float pitch = 1f)
        {
            int len = (int)(SampleRate * 0.18f);
            AudioClip clip = AudioClip.Create("shot", len, 1, SampleRate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 28f);
                float noise = Random.Range(-1f, 1f);
                float body = Mathf.Sin(2f * Mathf.PI * 120f * pitch * t) * 0.6f;
                data[i] = (noise * 0.7f + body) * env;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Explosion()
        {
            int len = (int)(SampleRate * 0.9f);
            AudioClip clip = AudioClip.Create("boom", len, 1, SampleRate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 4f);
                float low = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.8f;
                data[i] = (Random.Range(-1f, 1f) * 0.4f + low) * env;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip Footstep()
        {
            int len = (int)(SampleRate * 0.09f);
            AudioClip clip = AudioClip.Create("step", len, 1, SampleRate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Random.Range(-1f, 1f) * Mathf.Exp(-t * 40f) * 0.5f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip DoorCreak(bool opening)
        {
            int len = (int)(SampleRate * 0.4f);
            AudioClip clip = AudioClip.Create("door", len, 1, SampleRate, false);
            float[] data = new float[len];
            float freq = opening ? 180f : 140f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float wobble = 1f + 0.3f * Mathf.Sin(t * 30f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * wobble * t) * Mathf.Exp(-t * 6f) * 0.3f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip UiClick()
        {
            int len = (int)(SampleRate * 0.06f);
            AudioClip clip = AudioClip.Create("click", len, 1, SampleRate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 900f * t) * Mathf.Exp(-t * 60f) * 0.4f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip EngineLoop()
        {
            int len = SampleRate; // 1 second loop
            AudioClip clip = AudioClip.Create("engine", len, 1, SampleRate, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = (Mathf.Sin(2f * Mathf.PI * 70f * t) + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.5f) * 0.25f;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
