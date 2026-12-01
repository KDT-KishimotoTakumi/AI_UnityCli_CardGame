# Implementation Plan: 金庫・利息・入札履歴

**Branch**: `002-bank-economy` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

ルールエンジン（Core）に金庫・利息・決着ルールを、CPU（Ai）に金庫の価値と推理を、画面（App）に金庫の残高・利息の告知・
入札履歴を加える。001 の構成（Core / Ai / App、TDD、E2E、`scripts/run-tests.ps1`）をそのまま使う。

## Technical Context

001 と同じ（Unity 6000.6.4f1、uGUI、Input System、Unity Test Framework、Code Coverage）。追加パッケージなし。

## Constitution Check

| 原則 | 扱い | 判定 |
|---|---|---|
| I. テスト先行 | Core・Ai・App ともにテストを先に書き、Red を確認する | PASS |
| II. 分離 | 金庫・利息・決着は Core、CPU の価値計算は Ai、表示は App | PASS |
| III. カバレッジ 90% | 既存ゲートを維持 | PASS |
| IV. E2E | US7〜US9 を PlayMode E2E で検証、US10 は Core の EditMode | PASS |
| V. unity-cli | 画面の確認と再ビルドを unity-cli で行う | PASS |
| VI. シンプルさ | 設定値（利息 1、履歴 5）は MatchConfig と定数で持つだけ | PASS |

## 設計

### Core（data-model の差分）

- `Match.BankChips` を**金庫の残高**として扱う（名前は互換のため維持、表示は「金庫」）。
- `MatchConfig.InterestPerRound`（既定 1）、`MatchConfig.JackpotShape`（既定 `SymbolShape.Safe`）。
- `TurnRecord.Jackpot`（その手で金庫から得た枚数）、`TurnRecord.InterestPaid`（そのターン後に配った利息）、`TurnRecord.Number`（1 始まり）。
- `Match.GetSafePairs(seat)`、`Match.GetLastPairTurn(seat)`（ペアを取った最後のターン番号、なければ 0）。
- 利息: `AdvanceTurn` で、試合が続き、かつ終わったターン数が人数の倍数のとき、全員に `InterestPerRound` を配る。
- 不変条件: `Σ Chips + 金庫 = 人数 × 初期チップ + 配った利息の合計`。
- 決着: `PlayerStanding` に `SafePairs`・`LastPairTurn` を加え、`Scoring.Rank` の並びに追加する。

### Ai

- ペアの価値 = `PairPoint + (1枚目が金庫の図柄なら金庫の残高)`。
- ふつう: 相方を知っているときの入札に `金庫の残高 / 2` を加える。
- つよい: 期待値計算の価値を上記に置き換える。
- 推理: 1 枚目以外の裏向きカードのうち「相方でないと分かっているもの」を除いた候補が 1 枚なら、そこを相方として扱う（ふつう・つよい）。

### App

- 金庫パネル `Panel.Vault`（左下）と残高 `Label.Vault`。チップ移動の演出の「銀行」側の位置をここにする。
- 利息: ターン後に告知（`Label.Phase` に「利息がつきました！ 全員 +1 枚」）と効果音、席パネル更新。
- 金庫の獲得: 演出（金庫から獲得者へチップが動く）、`Label.Phase` に「金庫を開けた！」。
- 履歴パネル `Panel.History` / `Label.History`（右側中段）。入札結果パネルは上に縮める。

## Project Structure

既存ファイルの変更が中心。新規は `Assets/Tests/EditMode/Core/EconomyTests.cs`、`Assets/Tests/EditMode/Ai/BalanceSimulationTests.cs`、
`Assets/Tests/PlayMode/E2E/US7to9_EconomyTests.cs`。

## Complexity Tracking

違反なし。
