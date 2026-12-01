using System;
using System.Collections;
using CardGame.App.Play;
using CardGame.App.Ui;
using CardGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardGame.App.Presentation
{
    /// <summary>
    /// アニメーションと効果音付きの見せ方（FR-038）。時間は PausableClock で進めるので、ポーズ中は止まる。
    /// 再生中は IsAnimating が true になり、MatchController は人間の入力を待たない（FR-036）。
    /// </summary>
    public sealed class AnimatedPresentation : IPresentation
    {
        public const float FlipSeconds = 0.24f;
        public const float TokenSeconds = 0.5f;
        public const float TakeSeconds = 0.35f;

        private readonly SfxPlayer _sfx;
        private readonly PausableClock _clock;
        private readonly AppSettings _settings;

        public bool IsAnimating { get; private set; }

        /// <summary>試合を途中で止めたときに状態を戻す。</summary>
        public void Reset() => IsAnimating = false;

        public AnimatedPresentation(SfxPlayer sfx, PausableClock clock, AppSettings settings)
        {
            _sfx = sfx;
            _clock = clock;
            _settings = settings;
        }

        public IEnumerator Reveal(MatchScreen screen, int cardIndex, int symbol)
        {
            IsAnimating = true;
            _sfx.Play(SfxKind.Flip);
            var rect = screen.Cards[cardIndex].Rect;
            yield return Tween(FlipSeconds / 2f, p => SetScaleX(rect, 1f - p));
            screen.ShowFace(cardIndex, symbol);
            yield return Tween(FlipSeconds / 2f, p => SetScaleX(rect, p));
            IsAnimating = false;
        }

        public IEnumerator Payment(MatchScreen screen, IMatchView view)
        {
            IsAnimating = true;
            _sfx.Play(SfxKind.Reveal);
            if (view.Price > 0)
            {
                _sfx.Play(SfxKind.Chip);
                var from = screen.SeatAnchor(view.Winner.Value);
                var to = view.PaidTo.HasValue ? screen.SeatAnchor(view.PaidTo.Value) : MatchScreen.BankAnchor;
                yield return MoveToken(screen, view.Price, from, to);
            }
            IsAnimating = false;
        }

        public IEnumerator Jackpot(MatchScreen screen, int seat, int amount)
        {
            IsAnimating = true;
            _sfx.Play(SfxKind.Reveal);
            _sfx.Play(SfxKind.Chip);
            yield return MoveToken(screen, amount, MatchScreen.BankAnchor, screen.SeatAnchor(seat));
            IsAnimating = false;
        }

        public IEnumerator Interest(MatchScreen screen, int playerCount)
        {
            IsAnimating = true;
            _sfx.Play(SfxKind.Chip);
            var tokens = new RectTransform[playerCount];
            for (var s = 0; s < playerCount; s++)
            {
                tokens[s] = UiFactory.Panel("InterestToken", screen.Root.transform, screen.SeatAnchor(s) + new Vector2(120, 0), new Vector2(70, 70), Palette.Accent);
                UiFactory.Label("Amount", tokens[s], "+1", 34, Vector2.zero, new Vector2(70, 70), TextAnchor.MiddleCenter, Palette.ButtonText);
            }
            yield return Tween(TokenSeconds, p =>
            {
                foreach (var t in tokens)
                {
                    t.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(p * Mathf.PI));
                }
            });
            foreach (var t in tokens)
            {
                UnityEngine.Object.Destroy(t.gameObject);
            }
            IsAnimating = false;
        }

        private IEnumerator MoveToken(MatchScreen screen, int amount, Vector2 from, Vector2 to)
        {
            var token = UiFactory.Panel("ChipToken", screen.Root.transform, from, new Vector2(110, 110), Palette.Accent);
            UiFactory.Label("Amount", token, amount.ToString(), 52, Vector2.zero, new Vector2(110, 110), TextAnchor.MiddleCenter, Palette.ButtonText);
            yield return Tween(TokenSeconds, p => token.anchoredPosition = Vector2.Lerp(from, to, Smooth(p)));
            UnityEngine.Object.Destroy(token.gameObject);
        }

        public IEnumerator Take(MatchScreen screen, int first, int second)
        {
            IsAnimating = true;
            _sfx.Play(SfxKind.Pair);
            var a = screen.Cards[first].Rect;
            var b = screen.Cards[second].Rect;
            yield return Tween(TakeSeconds, p =>
            {
                var s = p < 0.4f ? 1f + p * 0.5f : 1.2f * (1f - (p - 0.4f) / 0.6f);
                a.localScale = b.localScale = new Vector3(s, s, 1f);
            });
            screen.HideCard(first);
            screen.HideCard(second);
            a.localScale = b.localScale = Vector3.one;
            IsAnimating = false;
        }

        public IEnumerator FlipBack(MatchScreen screen, int first, int second)
        {
            IsAnimating = true;
            _sfx.Play(SfxKind.Miss);
            var a = screen.Cards[first].Rect;
            var b = screen.Cards[second].Rect;
            yield return Tween(FlipSeconds / 2f, p => { SetScaleX(a, 1f - p); SetScaleX(b, 1f - p); });
            screen.ShowBack(first);
            screen.ShowBack(second);
            yield return Tween(FlipSeconds / 2f, p => { SetScaleX(a, p); SetScaleX(b, p); });
            IsAnimating = false;
        }

        /// <summary>進行度 0→1 を apply に渡す。少なくとも1フレームかけ、最後は必ず 1 を渡す。</summary>
        private IEnumerator Tween(float seconds, Action<float> apply)
        {
            var duration = seconds * _settings.TimeScale;
            var start = _clock.Now;
            apply(0f);
            do
            {
                yield return null;
                var p = duration > 0f ? Mathf.Clamp01((_clock.Now - start) / duration) : 1f;
                apply(p);
            }
            while (_clock.Now - start < duration);
            apply(1f);
        }

        private static float Smooth(float p) => p * p * (3f - 2f * p);

        private static void SetScaleX(RectTransform rect, float x) => rect.localScale = new Vector3(x, 1f, 1f);
    }
}
