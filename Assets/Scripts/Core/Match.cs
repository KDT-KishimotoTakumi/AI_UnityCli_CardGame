using System;
using System.Collections.Generic;
using System.Linq;

namespace CardGame.Core
{
    public enum MatchPhase { SelectingFirst, Bidding, SelectingSecond, TurnResolved, Finished }

    public enum ActionError { None, WrongPhase, InvalidCard, InvalidSeat, InvalidAmount, AlreadySubmitted }

    /// <summary>操作の結果。不正な操作は例外ではなく失敗として返し、状態を変えない。</summary>
    public readonly struct ActionResult
    {
        public bool Ok => Error == ActionError.None;
        public ActionError Error { get; }

        private ActionResult(ActionError error)
        {
            Error = error;
        }

        public static ActionResult Success => new ActionResult(ActionError.None);
        public static ActionResult Fail(ActionError error) => new ActionResult(error);
        public override string ToString() => Ok ? "Ok" : Error.ToString();
    }

    /// <summary>1ターンの記録（data-model.md TurnRecord）。</summary>
    public sealed class TurnRecord
    {
        /// <summary>ターン番号（1 始まり）。</summary>
        public int Number { get; internal set; }
        public int TurnPlayer { get; internal set; }

        /// <summary>このターンに金庫から獲得した枚数（002 FR-102）。</summary>
        public int Jackpot { get; internal set; }

        /// <summary>このターンの後に全員へ配った利息（1 人あたり。002 FR-104）。</summary>
        public int InterestPaid { get; internal set; }
        public int? FirstCard { get; internal set; }
        public int? FirstSymbol { get; internal set; }
        public IReadOnlyList<int> Bids { get; internal set; } = Array.Empty<int>();
        public int? Winner { get; internal set; }
        public int Price { get; internal set; }
        public int? PaidTo { get; internal set; }
        public int? SecondCard { get; internal set; }
        public int? SecondSymbol { get; internal set; }
        public bool? Matched { get; internal set; }
    }

    /// <summary>CPU と UI に渡す読み取り専用ビュー。裏向きカードの絵柄は取得できない（FR-026）。</summary>
    public interface IMatchView
    {
        MatchPhase Phase { get; }
        int PlayerCount { get; }
        int CurrentPlayer { get; }
        int Rows { get; }
        int Columns { get; }
        int CardCount { get; }
        int RemainingCount { get; }
        int InitialChips { get; }
        int PairPoint { get; }

        /// <summary>金庫の残高（手番の人が自分で落札したときの支払いが貯まる）。</summary>
        int BankChips { get; }

        /// <summary>これまでに配った利息の合計（全員分）。</summary>
        int InterestPaidTotal { get; }
        TurnRecord CurrentTurn { get; }
        IReadOnlyList<TurnRecord> History { get; }
        bool IsJackpotSymbol(int symbol);
        int GetSafePairs(int seat);
        int GetLastPairTurn(int seat);
        SeatConfig GetSeat(int seat);
        CardState GetCardState(int index);
        int? GetVisibleSymbol(int index);
        int GetChips(int seat);
        int GetPairs(int seat);
        int? FirstCard { get; }
        int? Winner { get; }
        int Price { get; }
        int? PaidTo { get; }
        bool? LastMatched { get; }
        IReadOnlyList<int> RevealedBids { get; }
        bool HasSubmittedBid(int seat);
    }

    /// <summary>試合の状態機械（data-model.md Match）。</summary>
    public sealed class Match : IMatchView
    {
        private readonly MatchConfig _config;
        private readonly Board _board;
        private readonly int[] _chips;
        private readonly int[] _pairs;
        private readonly int[] _safePairs;
        private readonly int[] _lastPairTurn;
        private readonly int?[] _pendingBids;
        private int _turnNumber;
        private readonly List<TurnRecord> _history = new List<TurnRecord>();

        public event Action<int, int> CardRevealed;
        public event Action<int> CardTaken;

        public MatchPhase Phase { get; private set; }
        public int CurrentPlayer { get; private set; }
        public TurnRecord CurrentTurn { get; private set; }
        public IReadOnlyList<TurnRecord> History => _history;
        public int BankChips { get; private set; }
        public int InterestPaidTotal { get; private set; }

        public int PlayerCount => _config.PlayerCount;
        public int Rows => _board.Rows;
        public int Columns => _board.Columns;
        public int CardCount => _board.Count;
        public int RemainingCount => _board.RemainingCount;
        public int InitialChips => _config.InitialChips;
        public int PairPoint => _config.PairPoint;
        public MatchConfig Config => _config;

        public int? FirstCard => CurrentTurn.FirstCard;
        public int? Winner => CurrentTurn.Winner;
        public int Price => CurrentTurn.Price;
        public int? PaidTo => CurrentTurn.PaidTo;
        public bool? LastMatched => CurrentTurn.Matched;
        public IReadOnlyList<int> RevealedBids => CurrentTurn.Bids;

        private Match(MatchConfig config, Board board, int firstPlayer)
        {
            _config = config;
            _board = board;
            _chips = Enumerable.Repeat(config.InitialChips, config.PlayerCount).ToArray();
            _pairs = new int[config.PlayerCount];
            _safePairs = new int[config.PlayerCount];
            _lastPairTurn = new int[config.PlayerCount];
            _pendingBids = new int?[config.PlayerCount];
            BeginTurn(firstPlayer);
        }

        /// <summary>盤面をシャッフルし、最初の手番を一様ランダムに決めて開始する。</summary>
        public static Match Start(MatchConfig config, IRandom random)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            var board = Board.Create(BoardLayout.ForPlayers(config.PlayerCount), random);
            return new Match(config, board, random.Next(config.PlayerCount));
        }

        /// <summary>盤面と最初の手番を指定して開始する（テスト・再現用）。</summary>
        public static Match StartWith(MatchConfig config, Board board, int firstPlayer)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }
            var layout = BoardLayout.ForPlayers(config.PlayerCount);
            if (board.Rows != layout.Rows || board.Columns != layout.Columns)
            {
                throw new ArgumentException("盤面の大きさが人数と一致しない", nameof(board));
            }
            if (firstPlayer < 0 || firstPlayer >= config.PlayerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(firstPlayer));
            }
            return new Match(config, board, firstPlayer);
        }

        public SeatConfig GetSeat(int seat) => _config.Seats[seat];
        public CardState GetCardState(int index) => _board.GetState(index);
        public int GetChips(int seat) => _chips[seat];
        public int GetPairs(int seat) => _pairs[seat];
        public int GetSafePairs(int seat) => _safePairs[seat];
        public int GetLastPairTurn(int seat) => _lastPairTurn[seat];
        public bool IsJackpotSymbol(int symbol) => new Symbol(symbol).Shape == _config.JackpotShape;
        public bool HasSubmittedBid(int seat) => _pendingBids[seat].HasValue;

        public int? GetVisibleSymbol(int index)
        {
            if (!_board.IsValidIndex(index) || _board.GetState(index) != CardState.FaceUp)
            {
                return null;
            }
            return _board.GetSymbol(index).Id;
        }

        public ActionResult FlipFirst(int cardIndex)
        {
            if (Phase != MatchPhase.SelectingFirst)
            {
                return ActionResult.Fail(ActionError.WrongPhase);
            }
            if (!IsFaceDown(cardIndex))
            {
                return ActionResult.Fail(ActionError.InvalidCard);
            }
            Reveal(cardIndex);
            CurrentTurn.FirstCard = cardIndex;
            CurrentTurn.FirstSymbol = _board.GetSymbol(cardIndex).Id;
            Phase = MatchPhase.Bidding;
            return ActionResult.Success;
        }

        public ActionResult SubmitBid(int seat, int amount)
        {
            if (Phase != MatchPhase.Bidding)
            {
                return ActionResult.Fail(ActionError.WrongPhase);
            }
            if (seat < 0 || seat >= PlayerCount)
            {
                return ActionResult.Fail(ActionError.InvalidSeat);
            }
            if (_pendingBids[seat].HasValue)
            {
                return ActionResult.Fail(ActionError.AlreadySubmitted);
            }
            if (amount < 0 || amount > _chips[seat])
            {
                return ActionResult.Fail(ActionError.InvalidAmount);
            }
            _pendingBids[seat] = amount;
            if (_pendingBids.All(b => b.HasValue))
            {
                ResolveBids();
            }
            return ActionResult.Success;
        }

        public ActionResult FlipSecond(int cardIndex)
        {
            if (Phase != MatchPhase.SelectingSecond)
            {
                return ActionResult.Fail(ActionError.WrongPhase);
            }
            if (cardIndex == CurrentTurn.FirstCard || !IsFaceDown(cardIndex))
            {
                return ActionResult.Fail(ActionError.InvalidCard);
            }

            Reveal(cardIndex);
            var first = CurrentTurn.FirstCard.Value;
            var matched = _board.GetSymbol(first) == _board.GetSymbol(cardIndex);
            CurrentTurn.SecondCard = cardIndex;
            CurrentTurn.SecondSymbol = _board.GetSymbol(cardIndex).Id;
            CurrentTurn.Matched = matched;

            if (matched)
            {
                _board.SetState(first, CardState.Taken);
                _board.SetState(cardIndex, CardState.Taken);
                var winner = CurrentTurn.Winner.Value;
                _pairs[winner]++;
                _lastPairTurn[winner] = CurrentTurn.Number;
                var isSafePair = IsJackpotSymbol(CurrentTurn.FirstSymbol.Value);
                if (isSafePair)
                {
                    _safePairs[winner]++;
                }
                if (isSafePair || _board.RemainingCount == 0)
                {
                    // 金庫のペア、または最後のペア: 金庫の中身を総取り
                    CurrentTurn.Jackpot = BankChips;
                    _chips[winner] += BankChips;
                    BankChips = 0;
                }
                CardTaken?.Invoke(first);
                CardTaken?.Invoke(cardIndex);
            }
            else
            {
                _board.SetState(first, CardState.FaceDown);
                _board.SetState(cardIndex, CardState.FaceDown);
            }
            Phase = MatchPhase.TurnResolved;
            return ActionResult.Success;
        }

        public ActionResult AdvanceTurn()
        {
            if (Phase != MatchPhase.TurnResolved)
            {
                return ActionResult.Fail(ActionError.WrongPhase);
            }
            _history.Add(CurrentTurn);
            if (_board.RemainingCount == 0)
            {
                Phase = MatchPhase.Finished;
                return ActionResult.Success;
            }
            if (_history.Count % PlayerCount == 0 && _config.InterestPerRound > 0)
            {
                // 全員の手番が 1 周した: 利息
                for (var s = 0; s < PlayerCount; s++)
                {
                    _chips[s] += _config.InterestPerRound;
                }
                CurrentTurn.InterestPaid = _config.InterestPerRound;
                InterestPaidTotal += _config.InterestPerRound * PlayerCount;
            }
            BeginTurn((CurrentPlayer + 1) % PlayerCount);
            return ActionResult.Success;
        }

        public MatchResult GetResult()
        {
            if (Phase != MatchPhase.Finished)
            {
                throw new InvalidOperationException("試合が終わっていない");
            }
            var standings = Enumerable.Range(0, PlayerCount)
                .Select(s => new PlayerStanding(s, GetSeat(s).DisplayName, _pairs[s], _chips[s], _safePairs[s], _lastPairTurn[s]))
                .ToList();
            return Scoring.Rank(standings, PairPoint);
        }

        private void BeginTurn(int player)
        {
            CurrentPlayer = player;
            CurrentTurn = new TurnRecord { TurnPlayer = player, Number = ++_turnNumber };
            for (var i = 0; i < _pendingBids.Length; i++)
            {
                _pendingBids[i] = null;
            }
            Phase = MatchPhase.SelectingFirst;
        }

        private void ResolveBids()
        {
            var bids = _pendingBids.Select(b => b.Value).ToArray();
            var resolution = BidResolver.Resolve(CurrentPlayer, bids);
            _chips[resolution.Winner] -= resolution.Price;
            if (resolution.PaidTo.HasValue)
            {
                _chips[resolution.PaidTo.Value] += resolution.Price;
            }
            else
            {
                BankChips += resolution.Price;
            }
            CurrentTurn.Bids = Array.AsReadOnly(bids);
            CurrentTurn.Winner = resolution.Winner;
            CurrentTurn.Price = resolution.Price;
            CurrentTurn.PaidTo = resolution.PaidTo;
            Phase = MatchPhase.SelectingSecond;
        }

        private bool IsFaceDown(int index) => _board.IsValidIndex(index) && _board.GetState(index) == CardState.FaceDown;

        private void Reveal(int index)
        {
            _board.SetState(index, CardState.FaceUp);
            CardRevealed?.Invoke(index, _board.GetSymbol(index).Id);
        }
    }
}
