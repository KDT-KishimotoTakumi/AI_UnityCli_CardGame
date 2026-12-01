using System;
using System.Linq;
using CardGame.App.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CardGame.App.Tests
{
    /// <summary>US6: 効果音をプログラムで生成する（FR-039、research.md R6）。</summary>
    public class SfxSynthTests
    {
        [Test]
        public void EveryKind_GeneratesShortAudibleSamples()
        {
            foreach (SfxKind kind in Enum.GetValues(typeof(SfxKind)))
            {
                var samples = SfxSynth.Generate(kind);
                var seconds = samples.Length / (float)SfxSynth.SampleRate;
                Assert.That(seconds, Is.InRange(0.05f, 0.6f), kind + " の長さ");
                Assert.IsTrue(samples.All(s => s >= -1f && s <= 1f), kind + " は -1..1 に収まる");
                Assert.Greater(samples.Max(Mathf.Abs), 0.1f, kind + " は聞こえる音量");
                Assert.Less(Mathf.Abs(samples[samples.Length - 1]), 0.05f, kind + " は最後に減衰する");
            }
        }

        [Test]
        public void Kinds_SoundDifferent()
        {
            var signatures = Enum.GetValues(typeof(SfxKind)).Cast<SfxKind>()
                .Select(k => SfxSynth.Generate(k))
                .Select(s => s.Length + ":" + s.Take(2000).Sum(x => Mathf.Round(x * 100f)))
                .ToList();
            Assert.AreEqual(signatures.Count, signatures.Distinct().Count());
        }

        [Test]
        public void CreateClip_UsesGeneratedSamples()
        {
            var clip = SfxSynth.CreateClip(SfxKind.Pair);
            Assert.AreEqual(SfxSynth.SampleRate, clip.frequency);
            Assert.AreEqual(1, clip.channels);
            Assert.AreEqual(SfxSynth.Generate(SfxKind.Pair).Length, clip.samples);
            Assert.AreEqual("Sfx.Pair", clip.name);
            UnityEngine.Object.DestroyImmediate(clip);
        }
    }
}
