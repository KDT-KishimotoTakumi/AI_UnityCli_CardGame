# Contract: ルールエンジン（CardGame.Core / CardGame.Ai）

UnityEngine に依存しない公開 API。App とテストはこの API だけを使う。

## CardGame.Core

```csharp
public interface IRandom { int Next(int maxExclusive); }          // 0 <= r < maxExclusive
public sealed class SeededRandom : IRandom { public SeededRandom(int seed); }

public static class BoardLayout
{
    public static (int rows, int columns, int pairs) ForPlayers(int playerCount); // 2→(4,4,8) 3→(4,5,10) 4→(4,6,12)。範囲外は ArgumentOutOfRangeException
}

public enum CardState { FaceDown, FaceUp, Taken }
public enum MatchPhase { SelectingFirst, Bidding, SelectingSecond, TurnResolved, Finished }
public enum PlayerKind { Human, Cpu }
public enum CpuDifficulty { Weak, Normal, Strong }

public sealed class SeatConfig { public SeatConfig(int seat, string name, PlayerKind kind, CpuDifficulty difficulty); public string DisplayName { get; } /* 空なら「プレイヤーN」 */ }
public sealed class MatchConfig { public MatchConfig(IReadOnlyList<SeatConfig> seats, int initialChips = 10, int pairPoint = 10); } // 2〜4席以外は ArgumentException

public readonly struct ActionResult { public bool Ok { get; } public string Error { get; } }

public interface IMatchView                                       // CPU と UI に渡す読み取り専用ビュー
{
    MatchPhase Phase { get; }
    int PlayerCount { get; }
    int CurrentPlayer { get; }
    int Rows { get; } int Columns { get; }
    CardState GetCardState(int index);
    int? GetVisibleSymbol(int index);                             // FaceUp のときだけ値を返す（裏の絵柄は取れない）
    int GetChips(int seat); int GetPairs(int seat);
    int? FirstCard { get; }
    int? Winner { get; }
    IReadOnlyList<int> RevealedBids { get; }                      // 公開後のみ要素あり。公開前は空
    bool HasSubmittedBid(int seat);
}

public sealed class Match : IMatchView
{
    public static Match Start(MatchConfig config, IRandom random); // シャッフル・チップ配布・最初の手番を決める
    public ActionResult FlipFirst(int cardIndex);                  // SelectingFirst のみ。FaceDown のカードのみ
    public ActionResult SubmitBid(int seat, int amount);           // Bidding のみ。0..Chips。二重提出は失敗。全員そろうと解決・支払いを行い SelectingSecond へ
    public ActionResult FlipSecond(int cardIndex);                 // SelectingSecond のみ。FirstCard 以外の FaceDown。結果を確定して TurnResolved へ
    public ActionResult AdvanceTurn();                             // TurnResolved のみ。次の手番へ、または Finished へ
    public TurnRecord CurrentTurn { get; }
    public IReadOnlyList<TurnRecord> History { get; }
    public int BankChips { get; }
    public MatchResult GetResult();                                // Finished のみ（それ以外は InvalidOperationException）
    public event Action<int /*cardIndex*/, int /*symbol*/> CardRevealed; // 表になるたびに通知（CPU の記憶用）
    public event Action<int /*cardIndex*/> CardTaken;
}

public static class BidResolver
{
    public static BidResolution Resolve(int turnPlayer, IReadOnlyList<int> bids); // Winner, Price, PaidTo(null=銀行)
}

public static class Scoring
{
    public static MatchResult Rank(IReadOnlyList<(int seat, string name, int pairs, int chips)> players, int pairPoint);
}
```

## CardGame.Ai

```csharp
public sealed class CpuProfile
{
    public static CpuProfile For(CpuDifficulty difficulty);       // 記憶確率・入札方式
    public double RememberChance { get; }
}

public sealed class CpuPlayer
{
    public CpuPlayer(int seat, CpuProfile profile, IRandom random);
    public void Observe(int cardIndex, int symbol);               // Match.CardRevealed から呼ぶ
    public void Forget(int cardIndex);                            // Match.CardTaken から呼ぶ
    public int ChooseFirst(IMatchView view);                      // FaceDown の位置を返す
    public int ChooseBid(IMatchView view);                        // 0..自分の Chips
    public int ChooseSecond(IMatchView view);                     // FirstCard 以外の FaceDown の位置を返す
}
```

## 保証すること（テストで検証）

- どの操作もフェーズ違い・範囲外は `Ok=false` で状態を変えない。
- `IMatchView` から裏向きカードの絵柄は取得できない。
- 不変条件（data-model.md）は全操作の後で成り立つ。
