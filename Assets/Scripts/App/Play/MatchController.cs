using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CardGame.Ai;
using CardGame.Core;

namespace CardGame.App.Play
{
    /// <summary>
    /// 試合の進行役。ルールは Match に任せ、人間の入力待ち・CPU の待ち時間・表示の更新順を管理する。
    /// 待ち時間はすべて PausableClock で測るので、ポーズ中は進行が止まる。
    /// </summary>
    public sealed class MatchController
    {
        public enum AwaitMode { None, FirstCard, SecondCard, Bid, Ready }

        private const float CpuDelayMin = 0.5f;
        private const float CpuDelayRange = 1.0f;
        private const float RevealHold = 1.2f;
        private const float ResultHold = 0.9f;

        private readonly Match _match;
        private readonly MatchScreen _screen;
        private readonly PausableClock _clock;
        private readonly AppSettings _settings;
        private readonly IRandom _random;
        private readonly IPresentation _presentation;
        private readonly Dictionary<int, ICpuBrain> _brains = new Dictionary<int, ICpuBrain>();

        private int? _pendingCard;
        private bool _bidConfirmed;
        private bool _ready;
        private bool _stopped;

        public IMatchView View => _match;
        public AwaitMode Awaiting { get; private set; }
        public int AwaitingSeat { get; private set; } = -1;
        public bool IsAwaitingHuman => Awaiting != AwaitMode.None && !_stopped && !_clock.Paused;
        public bool IsRunning { get; private set; }

        /// <summary>人間の入力待ちが始まるたびに増える番号（同じ待ちが続いているかの判定用）。</summary>
        public int AwaitSerial { get; private set; }

        /// <summary>試合終了時に結果を通知する。</summary>
        public event Action<MatchResult> Finished;

        /// <summary>目隠し画面の表示・非表示（人間が2人以上の入札時）。</summary>
        public event Action<string> BlindfoldRequested;
        public event Action BlindfoldDismissed;

        public MatchController(Match match, MatchScreen screen, PausableClock clock, AppSettings settings, IRandom random,
            IPresentation presentation)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _screen = screen ?? throw new ArgumentNullException(nameof(screen));
            _clock = clock;
            _settings = settings;
            _random = random;
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _screen.RequiredBid = null; // 前の試合（チュートリアル）の制限を持ち越さない（reviewer 重大 1）

            for (var s = 0; s < match.PlayerCount; s++)
            {
                var seat = match.GetSeat(s);
                if (seat.Kind != PlayerKind.Cpu)
                {
                    continue;
                }
                var brain = settings.CpuFactory != null
                    ? settings.CpuFactory(seat, random)
                    : new CpuPlayer(s, CpuProfile.For(seat.Difficulty), random);
                brain.Attach(match);
                _brains[s] = brain;
            }

            _screen.CardClicked += OnCardClicked;
            _screen.BidConfirmed += OnBidConfirmed;
        }

        public IEnumerator Run()
        {
            IsRunning = true;
            _screen.Build(_match);
            _screen.HideBidPanel();
            _screen.HideReveal();
            while (!_stopped && _match.Phase != MatchPhase.Finished)
            {
                yield return PlayTurn();
            }
            IsRunning = false;
            if (!_stopped)
            {
                SetPhase("試合終了！");
                Finished?.Invoke(_match.GetResult());
            }
        }

        /// <summary>進行を止めてイベントを外す（やり直し・タイトルへ戻るとき）。</summary>
        public void Stop()
        {
            _stopped = true;
            Awaiting = AwaitMode.None;
            _screen.CardClicked -= OnCardClicked;
            _screen.BidConfirmed -= OnBidConfirmed;
            foreach (var brain in _brains.Values)
            {
                brain.Detach(_match);
            }
        }

        /// <summary>人間が選べるカードの追加条件（チュートリアル用。null なら制限なし）。</summary>
        public Func<int, bool> CardFilter { get; set; }

        /// <summary>人間が確定できる入札額（チュートリアル用。null なら制限なし）。</summary>
        public int? RequiredBid
        {
            get => _requiredBid;
            set
            {
                _requiredBid = value;
                _screen.RequiredBid = value;
            }
        }

        private int? _requiredBid;

        /// <summary>席の CPU（人間の席は null）。</summary>
        public ICpuBrain BrainFor(int seat) => _brains.TryGetValue(seat, out var brain) ? brain : null;

        /// <summary>目隠し画面の「準備OK」。</summary>
        public void ConfirmReady()
        {
            if (Awaiting == AwaitMode.Ready && !_clock.Paused)
            {
                _ready = true;
            }
        }

        /// <summary>入札額の増減（↑↓キー）。</summary>
        public void AdjustBid(int delta)
        {
            if (Awaiting == AwaitMode.Bid && !_clock.Paused)
            {
                _screen.AdjustBid(delta);
            }
        }

        private IEnumerator PlayTurn()
        {
            var turnPlayer = _match.CurrentPlayer;
            _screen.RefreshSeats(_match);

            // 1枚目
            SetPhase($"{Name(turnPlayer)}さんが1枚目を選んでいます");
            int first;
            if (IsCpu(turnPlayer))
            {
                yield return CpuThink();
                first = _brains[turnPlayer].ChooseFirst(_match);
            }
            else
            {
                yield return AwaitCard(turnPlayer, AwaitMode.FirstCard);
                if (_stopped) yield break;
                first = _pendingCard.Value;
            }
            if (_stopped) yield break;
            Require(_match.FlipFirst(first));
            yield return _presentation.Reveal(_screen, first, _match.GetVisibleSymbol(first).Value);

            // 入札（手番の人から席順）
            var humans = Enumerable.Range(0, _match.PlayerCount).Count(s => !IsCpu(s));
            for (var k = 0; k < _match.PlayerCount && !_stopped; k++)
            {
                var seat = (turnPlayer + k) % _match.PlayerCount;
                if (IsCpu(seat))
                {
                    Require(_match.SubmitBid(seat, _brains[seat].ChooseBid(_match)));
                    continue;
                }
                if (humans >= 2)
                {
                    yield return AwaitReady(seat);
                    if (_stopped) yield break;
                }
                SetPhase($"{Name(seat)}さん、入札額を決めてください");
                _screen.ShowBidPanel(Name(seat), _match.GetChips(seat));
                yield return AwaitBid(seat);
                if (_stopped) yield break;
                var amount = _screen.BidAmount;
                _screen.HideBidPanel();
                Require(_match.SubmitBid(seat, amount));
            }
            if (_stopped) yield break;

            // 公開と支払い
            SetPhase("入札結果を公開します");
            _screen.ShowReveal(_match);
            yield return _presentation.Payment(_screen, _match);
            _screen.RefreshSeats(_match);
            yield return Wait(RevealHold);

            // 2枚目
            var winner = _match.Winner.Value;
            SetPhase(_match.Price > 0
                ? $"{Name(winner)}さんが {_match.Price} 枚で落札！ 2枚目を選んでいます"
                : $"{Name(winner)}さんが落札！ 2枚目を選んでいます");
            int second;
            if (IsCpu(winner))
            {
                yield return CpuThink();
                second = _brains[winner].ChooseSecond(_match);
            }
            else
            {
                yield return AwaitCard(winner, AwaitMode.SecondCard);
                if (_stopped) yield break;
                second = _pendingCard.Value;
            }
            if (_stopped) yield break;
            Require(_match.FlipSecond(second));
            var turn = _match.CurrentTurn;
            yield return _presentation.Reveal(_screen, second, turn.SecondSymbol.Value);
            yield return Wait(ResultHold);

            // 結果
            if (turn.Matched == true)
            {
                SetPhase($"{Name(winner)}さんがペアを獲得！");
                yield return _presentation.Take(_screen, first, second);
                if (turn.Jackpot > 0)
                {
                    SetPhase($"金庫を開けた！ {Name(winner)}さんが {turn.Jackpot} 枚獲得！");
                    yield return _presentation.Jackpot(_screen, winner, turn.Jackpot);
                    _screen.RefreshSeats(_match);
                    yield return Wait(ResultHold);
                }
            }
            else
            {
                SetPhase("はずれ…");
                yield return _presentation.FlipBack(_screen, first, second);
            }
            _screen.HideReveal();
            Require(_match.AdvanceTurn());
            _screen.Refresh(_match);
            _screen.RefreshHistory(_match);

            // 全員の手番が 1 周したら利息
            if (turn.InterestPaid > 0)
            {
                SetPhase($"利息がつきました！ 全員 +{turn.InterestPaid} 枚");
                yield return _presentation.Interest(_screen, _match.PlayerCount);
                yield return Wait(ResultHold);
            }
        }

        private IEnumerator AwaitCard(int seat, AwaitMode mode)
        {
            _pendingCard = null;
            Begin(mode, seat);
            _screen.SetSelectable(IsSelectableCard);
            while (!_stopped && _pendingCard == null)
            {
                yield return null;
            }
            _screen.SetSelectable(null);
            End();
        }

        private IEnumerator AwaitBid(int seat)
        {
            _bidConfirmed = false;
            Begin(AwaitMode.Bid, seat);
            while (!_stopped && !_bidConfirmed)
            {
                yield return null;
            }
            End();
        }

        private IEnumerator AwaitReady(int seat)
        {
            _ready = false;
            Begin(AwaitMode.Ready, seat);
            BlindfoldRequested?.Invoke(Name(seat));
            while (!_stopped && !_ready)
            {
                yield return null;
            }
            BlindfoldDismissed?.Invoke();
            End();
        }

        private void Begin(AwaitMode mode, int seat)
        {
            AwaitSerial++;
            Awaiting = mode;
            AwaitingSeat = seat;
        }

        private void End()
        {
            Awaiting = AwaitMode.None;
            AwaitingSeat = -1;
        }

        private bool IsSelectableCard(int index)
            => _match.GetCardState(index) == CardState.FaceDown && index != _match.FirstCard
               && (CardFilter == null || CardFilter(index));

        private void OnCardClicked(int index)
        {
            if ((Awaiting == AwaitMode.FirstCard || Awaiting == AwaitMode.SecondCard) && !_clock.Paused && IsSelectableCard(index))
            {
                _pendingCard = index;
            }
        }

        private void OnBidConfirmed()
        {
            if (Awaiting == AwaitMode.Bid && !_clock.Paused
                && (!_requiredBid.HasValue || _screen.BidAmount == _requiredBid.Value))
            {
                _bidConfirmed = true;
            }
        }

        /// <summary>カードの選択可否を今の条件で引き直す（チュートリアルが条件を変えたとき）。</summary>
        public void RefreshSelectable()
        {
            if (Awaiting == AwaitMode.FirstCard || Awaiting == AwaitMode.SecondCard)
            {
                _screen.SetSelectable(IsSelectableCard);
            }
        }

        private IEnumerator CpuThink() => Wait(CpuDelayMin + (float)_random.NextDouble() * CpuDelayRange);

        private IEnumerator Wait(float seconds)
        {
            var end = _clock.Now + seconds * _settings.TimeScale;
            do
            {
                yield return null;
            }
            while (!_stopped && _clock.Now < end);
        }

        private void SetPhase(string text) => _screen.SetPhaseText(text);

        private bool IsCpu(int seat) => _brains.ContainsKey(seat);

        private string Name(int seat) => _match.GetSeat(seat).DisplayName;

        private static void Require(ActionResult result)
        {
            if (!result.Ok)
            {
                throw new InvalidOperationException("ルール違反の操作: " + result);
            }
        }
    }
}
