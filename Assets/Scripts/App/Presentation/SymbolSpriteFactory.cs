using System;
using System.Collections.Generic;
using CardGame.Core;
using UnityEngine;

namespace CardGame.App.Presentation
{
    /// <summary>
    /// 絵柄のスプライトを生成する（research.md R7）。銀行にちなんだ 6 図柄
    /// （硬貨・金の延べ棒・お金の袋・金庫・銀行の建物・紙幣）× 2 色（金・紺）。
    /// 紺は縞模様にして色以外でも区別できるようにし、すべての図柄に濃い輪郭線を付ける。外部画像は使わない。
    /// 裏面はお札のような緑の地紋に、銀行の建物の紋章を入れる。
    /// </summary>
    public sealed class SymbolSpriteFactory : IDisposable
    {
        public const int LayerBackground = 0;
        public const int LayerFill = 1;
        public const int LayerDetail = 2;

        private static readonly Color Gold = new Color(0.80f, 0.58f, 0.12f);
        private static readonly Color Navy = new Color(0.13f, 0.22f, 0.48f);
        private static readonly Color CardFace = new Color(0.98f, 0.97f, 0.93f);
        private static readonly Color NoteGreen = new Color(0.12f, 0.38f, 0.27f);
        private static readonly Color NoteLine = new Color(0.25f, 0.52f, 0.38f);
        private static readonly Color NoteLight = new Color(0.85f, 0.90f, 0.75f);

        private readonly int _size;
        private readonly Dictionary<int, Sprite> _cache = new Dictionary<int, Sprite>();
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private Sprite _back;

        public SymbolSpriteFactory(int size = 128)
        {
            _size = size;
        }

        public static Color ColorFor(int symbolId) => new Symbol(symbolId).Color == SymbolColor.Gold ? Gold : Navy;

        public Sprite Back => _back ?? (_back = Draw(BackPixel));

        public Sprite GetSymbol(int symbolId)
        {
            var symbol = new Symbol(symbolId);
            if (!_cache.TryGetValue(symbolId, out var sprite))
            {
                sprite = DrawSymbol(symbol);
                _cache[symbolId] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// 正規化座標（-1..1、上が +y）の点が図柄のどこにあるかを返す。
        /// LayerBackground = 図柄の外、LayerFill = 本体、LayerDetail = 光沢・模様などの細部。
        /// </summary>
        public static int Classify(SymbolShape shape, float x, float y)
        {
            switch (shape)
            {
                case SymbolShape.Coin: return Coin(x, y);
                case SymbolShape.GoldBar: return GoldBar(x, y);
                case SymbolShape.MoneyBag: return MoneyBag(x, y);
                case SymbolShape.Safe: return Safe(x, y);
                case SymbolShape.BankBuilding: return BankBuilding(x, y);
                default: return Banknote(x, y);
            }
        }

        // 硬貨: 中央に四角い穴（五円玉風）と内側の飾り輪
        private static int Coin(float x, float y)
        {
            var r = Mathf.Sqrt(x * x + y * y);
            if (r >= 0.62f || (Mathf.Abs(x) < 0.12f && Mathf.Abs(y) < 0.12f))
            {
                return LayerBackground;
            }
            return r > 0.48f && r < 0.53f ? LayerDetail : LayerFill;
        }

        // 金の延べ棒: 下が広い台形と、上面の光沢
        private static int GoldBar(float x, float y)
        {
            if (y < -0.35f || y > 0.2f)
            {
                return LayerBackground;
            }
            var halfWidth = 0.72f - (y + 0.35f) / 0.55f * 0.27f;
            if (Mathf.Abs(x) >= halfWidth)
            {
                return LayerBackground;
            }
            return y > 0.05f && Mathf.Abs(x) < halfWidth - 0.08f ? LayerDetail : LayerFill;
        }

        // お金の袋: 丸い胴体、細い首、口を縛るひも、上に広がる口
        private static int MoneyBag(float x, float y)
        {
            var dy = y + 0.28f;
            if (x * x + dy * dy < 0.5f * 0.5f)
            {
                return LayerFill;
            }
            if (y >= 0.26f && y <= 0.33f && Mathf.Abs(x) < 0.18f)
            {
                return LayerDetail;
            }
            if (y >= 0.2f && y <= 0.42f && Mathf.Abs(x) < 0.14f)
            {
                return LayerFill;
            }
            if (y > 0.42f && y < 0.62f && Mathf.Abs(x) < 0.08f + (y - 0.42f) * 1.2f)
            {
                return LayerFill;
            }
            return LayerBackground;
        }

        // 金庫: 箱、扉の枠、ダイヤル、取っ手、脚
        private static int Safe(float x, float y)
        {
            var ax = Mathf.Abs(x);
            var ay = Mathf.Abs(y);
            if (y < -0.62f && y > -0.72f && ax > 0.35f && ax < 0.55f)
            {
                return LayerFill;
            }
            if (ax >= 0.62f || ay >= 0.62f)
            {
                return LayerBackground;
            }
            var r = Mathf.Sqrt(x * x + y * y);
            if (r < 0.16f)
            {
                return LayerFill;
            }
            if (r < 0.26f)
            {
                return LayerDetail;
            }
            if (x > 0.34f && x < 0.42f && ay < 0.18f)
            {
                return LayerDetail;
            }
            var onFrame = (ax > 0.48f && ax < 0.52f && ay < 0.52f) || (ay > 0.48f && ay < 0.52f && ax < 0.52f);
            return onFrame ? LayerDetail : LayerFill;
        }

        // 銀行の建物: 三角屋根（中央に紋章）、梁、5 本の柱、2 段の土台
        private static int BankBuilding(float x, float y)
        {
            var ax = Mathf.Abs(x);
            if (y >= 0.32f && y <= 0.7f && ax < (0.7f - y) / 0.38f * 0.72f)
            {
                var ey = y - 0.44f;
                return x * x + ey * ey < 0.06f * 0.06f ? LayerDetail : LayerFill;
            }
            if (y >= 0.22f && y < 0.32f && ax < 0.72f)
            {
                return LayerFill;
            }
            if (y >= -0.45f && y < 0.22f)
            {
                foreach (var c in new[] { -0.56f, -0.28f, 0f, 0.28f, 0.56f })
                {
                    if (Mathf.Abs(x - c) < 0.07f)
                    {
                        return LayerFill;
                    }
                }
                return LayerBackground;
            }
            if (y >= -0.62f && y < -0.45f && ax < 0.72f)
            {
                return LayerFill;
            }
            if (y >= -0.72f && y < -0.62f && ax < 0.8f)
            {
                return LayerFill;
            }
            return LayerBackground;
        }

        // 紙幣: 横長の札、内側の枠、右に肖像の楕円、左に額面の丸
        private static int Banknote(float x, float y)
        {
            var ax = Mathf.Abs(x);
            var ay = Mathf.Abs(y);
            if (ax >= 0.85f || ay >= 0.45f)
            {
                return LayerBackground;
            }
            var px = (x - 0.32f) / 0.2f;
            var py = y / 0.27f;
            if (px * px + py * py < 1f)
            {
                return LayerDetail;
            }
            var vx = x + 0.5f;
            if (vx * vx + y * y < 0.12f * 0.12f)
            {
                return LayerDetail;
            }
            var onBorder = (ax > 0.74f && ax < 0.78f && ay < 0.38f) || (ay > 0.34f && ay < 0.38f && ax < 0.78f);
            return onBorder ? LayerDetail : LayerFill;
        }

        private Sprite DrawSymbol(Symbol symbol)
        {
            var baseColor = ColorFor(symbol.Id);
            var striped = symbol.Color == SymbolColor.Navy;
            var outline = Color.Lerp(baseColor, Color.black, 0.55f);
            var detail = Color.Lerp(baseColor, Color.white, striped ? 0.6f : 0.45f);
            var stripe = Color.Lerp(baseColor, Color.white, 0.22f);

            // まず全画素を分類してから、図柄の外で隣に図柄がある画素を輪郭線にする
            var layers = new int[_size * _size];
            for (var py = 0; py < _size; py++)
            {
                for (var px = 0; px < _size; px++)
                {
                    layers[py * _size + px] = Classify(symbol.Shape, ToNormalized(px), ToNormalized(py));
                }
            }
            var radius = Mathf.Max(1, _size / 64);
            return Draw((px, py) =>
            {
                var layer = layers[py * _size + px];
                if (layer == LayerDetail)
                {
                    return detail;
                }
                if (layer == LayerFill)
                {
                    return striped && (py * 8 / _size) % 2 == 1 ? stripe : baseColor;
                }
                return NearShape(layers, px, py, radius) ? outline : CardFace;
            });
        }

        private bool NearShape(int[] layers, int px, int py, int radius)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var nx = px + dx;
                    var ny = py + dy;
                    if (nx >= 0 && ny >= 0 && nx < _size && ny < _size && layers[ny * _size + nx] != LayerBackground)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private Color BackPixel(int px, int py)
        {
            var x = ToNormalized(px);
            var y = ToNormalized(py);
            var ax = Mathf.Abs(x);
            var ay = Mathf.Abs(y);
            // 外枠
            if ((ax > 0.86f && ax < 0.9f && ay < 0.9f) || (ay > 0.86f && ay < 0.9f && ax < 0.9f))
            {
                return NoteLight;
            }
            // 中央の紋章（輪と銀行の建物）
            var r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.36f && r < 0.4f)
            {
                return NoteLight;
            }
            if (r < 0.36f && Classify(SymbolShape.BankBuilding, x / 0.45f, y / 0.45f) != LayerBackground)
            {
                return NoteLight;
            }
            // お札のような波線の地紋
            var wave = Mathf.Sin(y * 14f + Mathf.Sin(x * 6f) * 1.5f);
            return Mathf.Abs(wave) > 0.92f ? NoteLine : NoteGreen;
        }

        private float ToNormalized(int p) => (p + 0.5f) / _size * 2f - 1f;

        private Sprite Draw(Func<int, int, Color> shader)
        {
            var texture = new Texture2D(_size, _size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color[_size * _size];
            for (var py = 0; py < _size; py++)
            {
                for (var px = 0; px < _size; px++)
                {
                    pixels[py * _size + px] = shader(px, py);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            _textures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, _size, _size), new Vector2(0.5f, 0.5f));
        }

        public void Dispose()
        {
            foreach (var t in _textures)
            {
                if (t != null)
                {
                    UnityEngine.Object.DestroyImmediate(t);
                }
            }
            _textures.Clear();
            _cache.Clear();
            _back = null;
        }
    }
}
