using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGame.App.Presentation
{
    public enum SfxKind { Flip, Reveal, Chip, Pair, Miss, Select }

    /// <summary>効果音の波形をプログラムで生成する（FR-039、research.md R6）。外部の音声素材は使わない。</summary>
    public static class SfxSynth
    {
        public const int SampleRate = 44100;
        private const float Peak = 0.8f;

        public static float[] Generate(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Flip:
                    return Render(0.09f, (t, n) => Noise(n) * 0.6f + Sine(1800f, t) * 0.4f);
                case SfxKind.Reveal:
                    return Render(0.35f, (t, n) => Sine(Sweep(500f, 1200f, t, 0.35f), t));
                case SfxKind.Chip:
                    return Render(0.16f, (t, n) => Sine(2500f, t) * 0.6f + Sine(3700f, t) * 0.4f);
                case SfxKind.Pair:
                    return Render(0.55f, (t, n) => (Sine(523.25f, t) + Sine(659.25f, t) + Sine(783.99f, t)) / 3f);
                case SfxKind.Miss:
                    return Render(0.30f, (t, n) => Sine(Sweep(420f, 200f, t, 0.30f), t));
                default: // Select
                    return Render(0.06f, (t, n) => Sine(1000f, t));
            }
        }

        public static AudioClip CreateClip(SfxKind kind)
        {
            var samples = Generate(kind);
            var clip = AudioClip.Create("Sfx." + kind, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>波形 × エンベロープ（5ms で立ち上がり、二乗で減衰して最後に 0）を正規化する。</summary>
        private static float[] Render(float seconds, Func<float, int, float> wave)
        {
            var count = Mathf.RoundToInt(seconds * SampleRate);
            var samples = new float[count];
            var attack = 0.005f * SampleRate;
            var max = 0f;
            for (var n = 0; n < count; n++)
            {
                var t = n / (float)SampleRate;
                var decay = 1f - n / (float)(count - 1);
                var envelope = Mathf.Min(1f, n / attack) * decay * decay;
                samples[n] = wave(t, n) * envelope;
                max = Mathf.Max(max, Mathf.Abs(samples[n]));
            }
            if (max > 0f)
            {
                var gain = Peak / max;
                for (var n = 0; n < count; n++)
                {
                    samples[n] *= gain;
                }
            }
            return samples;
        }

        private static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);

        /// <summary>周波数を時間で直線的に変える（位相が連続するように積分した形）。</summary>
        private static float Sweep(float from, float to, float t, float duration)
        {
            return from + (to - from) * (t / duration) * 0.5f;
        }

        /// <summary>再現性のある疑似ノイズ（-1..1）。</summary>
        private static float Noise(int n)
        {
            unchecked
            {
                var x = (uint)n * 747796405u + 2891336453u;
                x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
                x = (x >> 22) ^ x;
                return x / (float)uint.MaxValue * 2f - 1f;
            }
        }
    }

    /// <summary>効果音の再生。再生回数を数え、テストから確認できるようにする。</summary>
    public sealed class SfxPlayer
    {
        private readonly AudioSource _source;
        private readonly Dictionary<SfxKind, AudioClip> _clips = new Dictionary<SfxKind, AudioClip>();
        private readonly Dictionary<SfxKind, int> _counts = new Dictionary<SfxKind, int>();

        public SfxPlayer(AudioSource source)
        {
            _source = source;
        }

        public void Play(SfxKind kind)
        {
            _counts[kind] = PlayCount(kind) + 1;
            if (!_clips.TryGetValue(kind, out var clip))
            {
                clip = SfxSynth.CreateClip(kind);
                _clips[kind] = clip;
            }
            if (_source != null)
            {
                _source.PlayOneShot(clip);
            }
        }

        public int PlayCount(SfxKind kind) => _counts.TryGetValue(kind, out var c) ? c : 0;

        public void Dispose()
        {
            foreach (var clip in _clips.Values)
            {
                UnityEngine.Object.Destroy(clip);
            }
            _clips.Clear();
        }
    }
}
