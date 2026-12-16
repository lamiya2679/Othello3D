// AudioManager.cs - all sounds are synthesised in code (no audio files needed):
// UI clicks, disc placement, flips, corner chime, win / lose / draw jingles and a soft ambient pad.
using System.Collections.Generic;
using UnityEngine;

namespace OthelloArena
{
    public enum Sfx { Click, Hover, Place, Flip, Corner, Win, Lose, Draw, Select, Think, Error }

    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        AudioSource sfx, music;
        const int Rate = 44100;

        void Awake()
        {
            Instance = this;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            clips[Sfx.Click] = Tone("click", new[] { 880f }, 0.05f, 0.25f, 40f);
            clips[Sfx.Hover] = Tone("hover", new[] { 1320f }, 0.03f, 0.08f, 60f);
            clips[Sfx.Select] = Tone("select", new[] { 660f, 990f }, 0.18f, 0.25f, 12f);
            clips[Sfx.Place] = Knock("place", 140f, 0.12f, 0.6f);
            clips[Sfx.Flip] = Knock("flip", 420f, 0.06f, 0.25f);
            clips[Sfx.Corner] = Arp("corner", new[] { 784f, 988f, 1175f, 1568f }, 0.09f, 0.35f);
            clips[Sfx.Win] = Arp("win", new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.14f, 0.4f);
            clips[Sfx.Lose] = Arp("lose", new[] { 523f, 466f, 392f, 330f }, 0.2f, 0.35f);
            clips[Sfx.Draw] = Arp("draw", new[] { 523f, 659f, 523f, 659f }, 0.15f, 0.3f);
            clips[Sfx.Think] = Tone("think", new[] { 520f }, 0.08f, 0.06f, 20f);
            clips[Sfx.Error] = Tone("error", new[] { 180f }, 0.15f, 0.25f, 10f);
            music.clip = Pad();
            ApplyVolumes();
            music.Play();
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = GameSettings.MasterVolume;
            if (sfx != null) sfx.volume = GameSettings.SfxVolume;
            if (music != null) music.volume = GameSettings.MusicVolume * 0.35f;
        }

        public void Play(Sfx s, float pitch = 1f)
        {
            if (sfx == null || !clips.TryGetValue(s, out var c)) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(c);
        }

        static AudioClip Tone(string name, float[] freqs, float dur, float amp, float decay)
        {
            int n = (int)(Rate * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, env = Mathf.Exp(-t * decay) * Mathf.Min(1f, t * 400f);
                float v = 0;
                foreach (float f in freqs) v += Mathf.Sin(2 * Mathf.PI * f * t);
                d[i] = v / freqs.Length * env * amp;
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip Knock(string name, float freq, float dur, float amp)
        {
            int n = (int)(Rate * dur);
            var d = new float[n];
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, env = Mathf.Exp(-t * 45f);
                float noise = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 160f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * freq * t * (1 - t * 2)) * 0.8f + noise * 0.5f) * env * amp;
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip Arp(string name, float[] notes, float step, float amp)
        {
            float dur = step * notes.Length + 0.6f;
            int n = (int)(Rate * dur);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * step * Rate);
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / Rate, env = Mathf.Exp(-t * 4f) * Mathf.Min(1f, t * 300f);
                    float f = notes[k];
                    d[i] += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * f * t)) * env * amp * 0.5f;
                }
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Slow ambient pad (A minor add9 chord, gentle tremolo), loops seamlessly.</summary>
        static AudioClip Pad()
        {
            const float dur = 8f;
            int n = (int)(Rate * dur);
            var d = new float[n];
            float[] f = { 110f, 164.81f, 220f, 261.63f, 329.63f, 493.88f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, v = 0;
                for (int k = 0; k < f.Length; k++)
                    v += Mathf.Sin(2 * Mathf.PI * f[k] * t) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * t / dur * (k % 3 + 1)));
                d[i] = v / f.Length * 0.25f;
            }
            var c = AudioClip.Create("ambient", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
