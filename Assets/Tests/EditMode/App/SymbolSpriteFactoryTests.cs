using System.Collections.Generic;
using System.Linq;
using CardGame.App.Presentation;
using CardGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace CardGame.App.Tests
{
    /// <summary>絵柄は銀行にちなんだ図柄（research.md R7）。外部画像を使わずに生成する。</summary>
    public class SymbolSpriteFactoryTests
    {
        private const int Bg = SymbolSpriteFactory.LayerBackground;
        private const int Fill = SymbolSpriteFactory.LayerFill;
        private const int Detail = SymbolSpriteFactory.LayerDetail;

        [Test]
        public void Creates12DistinctSymbolSprites()
        {
            var factory = new SymbolSpriteFactory(64);
            var hashes = new HashSet<string>();
            for (var id = 0; id < 12; id++)
            {
                var sprite = factory.GetSymbol(id);
                Assert.IsNotNull(sprite);
                Assert.AreEqual(64, sprite.texture.width);
                var pixels = sprite.texture.GetPixels32();
                Assert.IsTrue(pixels.Any(p => p.a > 0), "何かが描かれている");
                hashes.Add(string.Join(",", pixels.Select(p => p.r + p.g * 3 + p.b * 7 + p.a * 11)));
            }
            Assert.AreEqual(12, hashes.Count, "12種の絵柄はすべて見た目が異なる");
            factory.Dispose();
        }

        [Test]
        public void SpritesAreCached_AndBackIsAvailable()
        {
            var factory = new SymbolSpriteFactory(32);
            Assert.AreSame(factory.GetSymbol(3), factory.GetSymbol(3));
            Assert.IsNotNull(factory.Back);
            Assert.AreSame(factory.Back, factory.Back);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => factory.GetSymbol(12));
            factory.Dispose();
        }

        [Test]
        public void ColorOfSymbol_DiffersBetweenColorGroups()
        {
            Assert.AreNotEqual(SymbolSpriteFactory.ColorFor(0), SymbolSpriteFactory.ColorFor(6));
            Assert.AreEqual(SymbolSpriteFactory.ColorFor(1), SymbolSpriteFactory.ColorFor(2));
        }

        // ---- 各図柄の特徴（正規化座標 -1..1、上が +y） ----

        [Test]
        public void Coin_IsRoundWithSquareHoleInCenter()
        {
            Assert.AreEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Coin, 0f, 0f), "中央は穴（五円玉風）");
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Coin, 0.45f, 0f));
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Coin, 0f, -0.45f));
            Assert.AreEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Coin, 0.62f, 0.62f), "円の外");
        }

        [Test]
        public void GoldBar_IsTrapezoidWiderAtBottom()
        {
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.GoldBar, -0.68f, -0.3f), "下辺は広い");
            Assert.AreEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.GoldBar, -0.68f, 0.15f), "上辺は狭い");
            Assert.AreEqual(Detail, SymbolSpriteFactory.Classify(SymbolShape.GoldBar, 0f, 0.12f), "上面の光沢");
        }

        [Test]
        public void MoneyBag_HasRoundBodyAndNarrowNeck()
        {
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.MoneyBag, 0f, -0.3f), "胴体");
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.MoneyBag, 0f, 0.36f), "首");
            Assert.AreEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.MoneyBag, 0.35f, 0.36f), "首の横は空く");
            Assert.AreEqual(Detail, SymbolSpriteFactory.Classify(SymbolShape.MoneyBag, 0f, 0.3f), "口を縛るひも");
        }

        [Test]
        public void Safe_IsBoxWithDialRing()
        {
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Safe, 0.55f, -0.55f), "箱の角");
            Assert.AreEqual(Detail, SymbolSpriteFactory.Classify(SymbolShape.Safe, 0.2f, 0f), "ダイヤルの輪");
            Assert.AreEqual(Fill, SymbolSpriteFactory.Classify(SymbolShape.Safe, 0f, 0f), "ダイヤルの中心");
        }

        [Test]
        public void BankBuilding_HasRoofColumnsAndBase()
        {
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.BankBuilding, 0f, 0.55f), "屋根");
            Assert.AreEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.BankBuilding, 0.65f, 0.55f), "屋根の外");
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.BankBuilding, 0f, -0.6f), "土台");
            var columnRow = Enumerable.Range(0, 100).Select(i => SymbolSpriteFactory.Classify(SymbolShape.BankBuilding, -0.7f + i * 0.014f, -0.05f)).ToList();
            var transitions = columnRow.Zip(columnRow.Skip(1), (a, b) => a != b).Count(t => t);
            Assert.GreaterOrEqual(transitions, 6, "柱が並んでいる");
        }

        [Test]
        public void Banknote_IsWideRectangleWithPortraitOval()
        {
            Assert.AreNotEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Banknote, 0.75f, 0f), "横長");
            Assert.AreEqual(Bg, SymbolSpriteFactory.Classify(SymbolShape.Banknote, 0f, 0.6f), "縦は短い");
            Assert.AreEqual(Detail, SymbolSpriteFactory.Classify(SymbolShape.Banknote, 0.3f, 0f), "肖像の楕円");
        }

        [Test]
        public void Back_LooksLikeBanknotePattern_AndDiffersFromFaces()
        {
            var factory = new SymbolSpriteFactory(64);
            var back = factory.Back.texture.GetPixels32();
            var green = back.Count(p => p.g > p.r + 20 && p.g > p.b);
            Assert.Greater(green, back.Length / 2, "お札のような緑の地");
            Assert.AreNotEqual(back[back.Length / 2 + 32], back[0], "中央に紋章がある");
            factory.Dispose();
        }
    }
}
