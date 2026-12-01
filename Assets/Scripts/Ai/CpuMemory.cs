using System;
using System.Collections.Generic;
using CardGame.Core;

namespace CardGame.Ai
{
    /// <summary>CPU の記憶（data-model.md CpuMemory）。表になったカードを確率で覚える。</summary>
    public sealed class CpuMemory
    {
        private readonly Dictionary<int, int> _known = new Dictionary<int, int>();
        private readonly IRandom _random;

        public double RememberChance { get; }
        public int Count => _known.Count;

        public CpuMemory(double rememberChance, IRandom random)
        {
            if (rememberChance < 0.0 || rememberChance > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(rememberChance));
            }
            _random = random ?? throw new ArgumentNullException(nameof(random));
            RememberChance = rememberChance;
        }

        /// <summary>表になったカードを見る。覚えた（または既に覚えていた）なら true。</summary>
        public bool Observe(int cardIndex, int symbol)
        {
            if (_known.ContainsKey(cardIndex))
            {
                return true;
            }
            if (_random.NextDouble() < RememberChance)
            {
                _known[cardIndex] = symbol;
                return true;
            }
            return false;
        }

        public void Forget(int cardIndex) => _known.Remove(cardIndex);

        public bool Knows(int cardIndex) => _known.ContainsKey(cardIndex);

        public int? Recall(int cardIndex) => _known.TryGetValue(cardIndex, out var s) ? s : (int?)null;

        /// <summary>同じ絵柄の、exclude 以外の位置を返す。知らなければ null。</summary>
        public int? FindPartner(int symbol, int exclude)
        {
            foreach (var pair in _known)
            {
                if (pair.Value == symbol && pair.Key != exclude)
                {
                    return pair.Key;
                }
            }
            return null;
        }
    }
}
