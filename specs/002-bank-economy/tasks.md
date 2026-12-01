# Tasks: 金庫・利息・入札履歴

**Input**: `specs/002-bank-economy/` の spec.md・plan.md
**Tests**: constitution I により必須。各実装の前にテストを書き、Red を確認する。

## Phase 1: Core（金庫・利息・決着）

- [x] T101 [P] [US7] 金庫のテスト `Assets/Tests/EditMode/Core/EconomyTests.cs`（手番の自己落札は金庫へ、金庫のペアで総取り、0 のとき、他のペアでは変わらない）
- [x] T102 [P] [US8] 利息のテスト `EconomyTests.cs`（1 周ごとに +1、最後のターン後は配らない、不変条件）
- [x] T103 [P] [US10] 決着のテスト `Assets/Tests/EditMode/Core/ScoringTests.cs`（金庫のペア数 → 最後にペアを取ったターン → 同順位）
- [x] T104 既存テスト（`MatchTests`・`MatchInvariantTests`）を新ルールに合わせて更新
- [x] T105 `MatchConfig`・`TurnRecord`・`Match`・`Scoring` を実装して Green

## Phase 2: Ai（金庫の価値・推理）

- [x] T106 [P] CPU のテスト `Assets/Tests/EditMode/Ai/CpuEconomyTests.cs`（金庫の価値、残り 1 枚の推理、よわいは対象外）
- [x] T107 [P] バランスのテスト `Assets/Tests/EditMode/Ai/BalanceSimulationTests.cs`（SC-101〜SC-104）
- [x] T108 `CpuPlayer` を実装し、必要ならパラメータを調整して Green

## Phase 3: App（表示と演出）

- [x] T109 [P] E2E `Assets/Tests/PlayMode/E2E/US7to9_EconomyTests.cs`（金庫の残高表示と総取り演出、利息の告知、履歴の表示と 5 件上限）
- [x] T110 金庫パネル・利息の告知・金庫の獲得演出・履歴パネルを実装して Green
- [x] T111 `DisplayTests` で新しいパネルも画面内に収まることを確認

## Phase 4: 仕上げ

- [x] T112 品質ゲート（全テスト・カバレッジ 90%）
- [x] T113 改善前後のシミュレーション結果を research（本ファイル末尾）に記録
- [x] T114 画面を確認し（Editor は背面で Play が止まるため、バッチモードで描画して確認）、Windows ビルドを更新

## 受け入れシナリオと テストの対応

| シナリオ | テスト |
|---|---|
| US7-1〜4 | `EconomyTests`（Core）＋ `US7to9_EconomyTests`（E2E） |
| US8-1〜2 | `EconomyTests`（Core）＋ `US7to9_EconomyTests`（E2E） |
| US9-1〜2 | `US7to9_EconomyTests`（E2E） |
| US10-1〜3 | `ScoringTests`（Core） |
| SC-101〜104 | `BalanceSimulationTests`（EditMode） |
| US7-5（FR-110） | `EconomyTests.US7_5_LastPairOpensRemainingVault` |

## 結果（T113）

シミュレーション（CPU、強さを順番に混ぜる）の改善前後。2 人戦 400 試合、3・4 人戦 200 試合。

| 指標 | 2人 改善前 → 後 | 3人 改善前 → 後 | 4人 改善前 → 後 | 目標（2人） |
|---|---|---|---|---|
| 最後のペアの平均落札額 | 1.4 → **5.74** | 2.8 → 7.19 | 3.8 → 7.87 | 3 以上 ✓ |
| 得点に占めるチップ | 3% → **28.9%** | 8% → 31.1% | 11% → 32.7% | 15% 以上 ✓ |
| 折り返し首位がそのまま勝つ | 83% → **72.5%** | 74% → 65.0% | 60% → 51.0% | 75% 以下 ✓ |
| 同点優勝 | 15% → **0%** | 10% → 0% | 10% → 0% | 5% 以下 ✓ |

調整の経緯: 金庫（金庫の図柄のペアで総取り）と利息だけでは 2 人戦の「折り返し首位の勝率」が 79.3% で目標に届かなかった。
2 人戦は金庫のペアが 1 組しかなく山場が少ないため、「金庫が残っていれば最後のペアを取った人が総取り」（FR-110）を加えて 72.5% になった。
