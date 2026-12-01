using System;
using System.Collections.Generic;
using System.Linq;
using CardGame.Core;

namespace CardGame.Ai
{
    /// <summary>
    /// CPU プレイヤー。判断には IMatchView（見えている情報）と自分の記憶だけを使う（FR-026）。
    /// </summary>
    public sealed class CpuPlayer : ICpuBrain
    {
        private readonly IRandom _random;

        public int Seat { get; }
        public CpuProfile Profile { get; }
        public CpuMemory Memory { get; }

        public CpuPlayer(int seat, CpuProfile profile, IRandom random)
        {
            if (seat < 0 || seat >= BoardLayout.MaxPlayers)
            {
                throw new ArgumentOutOfRangeException(nameof(seat));
            }
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Seat = seat;
            Memory = new CpuMemory(profile.RememberChance, random);
        }

        public void Observe(int cardIndex, int symbol) => Memory.Observe(cardIndex, symbol);

        public void Forget(int cardIndex) => Memory.Forget(cardIndex);

        /// <summary>試合のイベントに接続して、表になったカードを観測し、取られたカードを忘れる。</summary>
        public void Attach(Match match)
        {
            match.CardRevealed += Observe;
            match.CardTaken += Forget;
        }

        public void Detach(Match match)
        {
            match.CardRevealed -= Observe;
            match.CardTaken -= Forget;
        }

        /// <summary>
        /// 1枚目。よわい: 任意の裏向きカード。ふつう: 覚えていないカードを優先。
        /// つよい: 両方の位置を覚えている組があればその1枚、なければ覚えていないカード。
        /// </summary>
        public int ChooseFirst(IMatchView view)
        {
            var faceDown = FaceDown(view, -1);
            if (Profile.Difficulty == CpuDifficulty.Weak)
            {
                return Pick(faceDown);
            }
            if (Profile.Difficulty == CpuDifficulty.Strong)
            {
                var knownPairs = faceDown
                    .Where(i => Memory.Knows(i))
                    .Where(i =>
                    {
                        var partner = Memory.FindPartner(Memory.Recall(i).Value, i);
                        return partner.HasValue && faceDown.Contains(partner.Value);
                    })
                    .ToList();
                if (knownPairs.Count > 0)
                {
                    return Pick(knownPairs);
                }
            }
            var unknown = faceDown.Where(i => !Memory.Knows(i)).ToList();
            return Pick(unknown.Count > 0 ? unknown : faceDown);
        }

        /// <summary>入札額（0..所持チップ）。強さごとの方式は research.md R4。</summary>
        public int ChooseBid(IMatchView view)
        {
            int bid;
            switch (Profile.Difficulty)
            {
                case CpuDifficulty.Weak:
                    bid = _random.Next(4);
                    break;
                case CpuDifficulty.Strong:
                    bid = StrongBid(view);
                    break;
                default:
                    bid = KnowsPartner(view) ? 4 + _random.Next(3) + VaultBonus(view) / 2 : _random.Next(2);
                    break;
            }
            return Math.Max(0, Math.Min(view.GetChips(Seat), bid));
        }

        /// <summary>
        /// つよい: 当たる確率 p とペアの価値から期待値 V = p × PairPoint を求め、
        /// 自分が手番なら（支払いは銀行に消える）V の 5 割、手番でなければ（支払いが相手に渡る）4 割まで出す。
        /// </summary>
        private int StrongBid(IMatchView view)
        {
            double p;
            if (KnowsPartner(view))
            {
                p = 1.0;
            }
            else
            {
                var first = view.FirstCard.Value;
                var symbol = view.GetVisibleSymbol(first).Value;
                var candidates = FaceDown(view, first).Count(i => !Memory.Knows(i) || Memory.Recall(i) == symbol);
                p = candidates > 0 ? 1.0 / candidates : 0.0;
            }
            var value = p * (view.PairPoint + VaultBonus(view));
            var share = view.CurrentPlayer == Seat ? 0.5 : 0.4;
            return (int)Math.Floor(value * share + 1e-9);
        }

        /// <summary>1枚目が金庫の図柄、または最後のペアなら、ペアの価値に金庫の中身が加わる（002 FR-108, FR-110）。</summary>
        private static int VaultBonus(IMatchView view)
        {
            var symbol = view.FirstCard.HasValue ? view.GetVisibleSymbol(view.FirstCard.Value) : null;
            var opensVault = symbol.HasValue && (view.IsJackpotSymbol(symbol.Value) || view.RemainingCount == 2);
            return opensVault ? view.BankChips : 0;
        }

        /// <summary>2枚目: 相方を覚えていればその位置。なければ相方でないと分かっているカードを除いて選ぶ。</summary>
        public int ChooseSecond(IMatchView view)
        {
            var first = view.FirstCard.Value;
            var faceDown = FaceDown(view, first);
            var partner = PartnerPosition(view);
            if (partner.HasValue && faceDown.Contains(partner.Value))
            {
                return partner.Value;
            }
            var unknown = faceDown.Where(i => !Memory.Knows(i)).ToList();
            return Pick(unknown.Count > 0 ? unknown : faceDown);
        }

        private bool KnowsPartner(IMatchView view) => PartnerPosition(view).HasValue;

        private int? PartnerPosition(IMatchView view)
        {
            var first = view.FirstCard;
            if (!first.HasValue)
            {
                return null;
            }
            var symbol = view.GetVisibleSymbol(first.Value);
            if (!symbol.HasValue)
            {
                return null;
            }
            var partner = Memory.FindPartner(symbol.Value, first.Value);
            if (partner.HasValue && view.GetCardState(partner.Value) == CardState.FaceDown)
            {
                return partner;
            }
            if (Profile.Difficulty == CpuDifficulty.Weak)
            {
                return null;
            }
            // 推理（002 FR-109）: 相方でないと分かっているカードを除いて候補が 1 枚なら、それが相方
            var candidates = FaceDown(view, first.Value)
                .Where(i => !Memory.Knows(i) || Memory.Recall(i) == symbol.Value)
                .ToList();
            return candidates.Count == 1 ? candidates[0] : (int?)null;
        }

        private static List<int> FaceDown(IMatchView view, int except)
        {
            return Enumerable.Range(0, view.CardCount)
                .Where(i => i != except && view.GetCardState(i) == CardState.FaceDown)
                .ToList();
        }

        private int Pick(IReadOnlyList<int> candidates) => candidates[_random.Next(candidates.Count)];
    }
}
