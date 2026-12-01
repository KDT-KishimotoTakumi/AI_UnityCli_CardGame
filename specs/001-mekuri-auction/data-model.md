# Data Model: めくりオークション

## Symbol（絵柄）

| フィールド | 型 | 説明 |
|---|---|---|
| Id | int (0..11) | 絵柄の識別子。`Shape = Id % 6`、`Color = Id / 6` |
| Shape | enum {Coin, GoldBar, MoneyBag, Safe, BankBuilding, Banknote} | 銀行にちなんだ図柄（硬貨・金の延べ棒・お金の袋・金庫・銀行の建物・紙幣） |
| Color | enum {Gold, Navy} | 色（金・紺。紺は縞模様） |

検証: Id は 0〜11。試合で使う絵柄は Id 0 から順にペア数ぶん。

## Card（カード）

| フィールド | 型 | 説明 |
|---|---|---|
| Index | int | 盤面上の位置（行優先、0 始まり） |
| Symbol | Symbol | 絵柄 |
| State | enum {FaceDown, FaceUp, Taken} | 状態 |

状態遷移: `FaceDown → FaceUp`（めくる）、`FaceUp → FaceDown`（不一致で戻す）、`FaceUp → Taken`（ペア獲得）。
`Taken` からは戻らない。

## BoardLayout / Board（盤面）

| フィールド | 型 | 説明 |
|---|---|---|
| Rows, Columns | int | 2人 4×4、3人 4×5、4人 4×6 |
| Cards | IReadOnlyList<Card> | Rows×Columns 枚 |
| RemainingCount | int | `Taken` 以外の枚数 |

検証: 枚数 = ペア数×2、各絵柄ちょうど 2 枚。

## SeatConfig（席の設定）

| フィールド | 型 | 説明 |
|---|---|---|
| Seat | int (0..3) | 席番号（席順＝この順） |
| Name | string | 空なら「プレイヤーN」（N = Seat+1） |
| Kind | enum {Human, Cpu} | 種別 |
| Difficulty | enum {Weak, Normal, Strong} | CPU のときだけ有効 |

## MatchConfig（試合設定）

| フィールド | 型 | 説明 |
|---|---|---|
| Seats | IReadOnlyList<SeatConfig> | 2〜4 席 |
| InitialChips | int | 10 |
| PairPoint | int | 10 |

## PlayerState（プレイヤー）

| フィールド | 型 | 説明 |
|---|---|---|
| Seat | int | 席番号 |
| Chips | int | 所持チップ（0 以上） |
| Pairs | int | 獲得ペア数 |
| Score | int | `Pairs × PairPoint + Chips` |

## TurnRecord（ターン）

| フィールド | 型 | 説明 |
|---|---|---|
| TurnPlayer | int | 手番の席 |
| FirstCard | int? | 1枚目の位置 |
| Bids | int?[] | 席ごとの入札額（未入力は null。公開前は外部に見せない） |
| Winner | int? | 落札者 |
| Price | int | 支払い額 |
| PaidTo | int? | 受取人の席（null は銀行） |
| SecondCard | int? | 2枚目の位置 |
| Matched | bool? | ペア成立 |

## Match（試合）と状態遷移

| フィールド | 型 | 説明 |
|---|---|---|
| Config | MatchConfig | 設定 |
| Board | Board | 盤面 |
| Players | IReadOnlyList<PlayerState> | 席順 |
| CurrentPlayer | int | 手番の席 |
| Phase | MatchPhase | 現在のフェーズ |
| CurrentTurn | TurnRecord | 進行中のターン |
| History | IReadOnlyList<TurnRecord> | 終わったターン |
| BankChips | int | 銀行に入ったチップの合計 |

```
SelectingFirst --FlipFirst(i)--> Bidding --SubmitBid(全員)--> SelectingSecond
SelectingSecond --FlipSecond(j)--> TurnResolved
TurnResolved --AdvanceTurn()--> SelectingFirst（カードが残っている）
                             \-> Finished（カードが 0 枚）
```

不変条件:
- すべての `Chips ≥ 0`。`Σ Chips + BankChips = 人数 × InitialChips`。
- `Σ Pairs × 2 + RemainingCount = 総枚数`。
- `Bidding` 中は `FaceUp` のカードがちょうど 1 枚。`TurnResolved` 時点で不一致なら 2 枚とも `FaceDown`。

## BidResolution（入札の解決）

入力: 手番の席 `t`、入札額 `b[0..n-1]`、人数 `n`。
- 最高額 `m = max(b)`。
- 候補 = `b[s] == m` の席。`t, t+1, …, t+n-1 (mod n)` の順で最初の候補が落札者 `w`。
- `m == 0` なら `w = t`、支払い 0。
- `w != t` なら受取人 `t`、`w == t` なら銀行。

## MatchResult（結果）

| フィールド | 型 | 説明 |
|---|---|---|
| Entries | IReadOnlyList<ResultEntry> | 順位順 |
| ResultEntry | {Seat, Name, Pairs, Chips, Score, Rank} | 順位は競技方式（1,1,3） |

並び: Score 降順 → Pairs 降順 → Seat 昇順（表示の安定のため。順位は Score と Pairs が同じなら同じ）。

## CpuMemory（CPU の記憶）

| フィールド | 型 | 説明 |
|---|---|---|
| Known | Dictionary<int, int> | 位置 → 絵柄 Id（記憶できたものだけ） |
| RememberChance | double | 強さごとの記憶確率 |

更新: カードが表になるたびに `RememberChance` の確率で記憶。`Taken` になった位置は削除。
