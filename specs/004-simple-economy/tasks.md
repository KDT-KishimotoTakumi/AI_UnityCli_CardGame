# Tasks: チップのルールを簡単にする（004）

**Input**: `specs/004-simple-economy/spec.md`
**Tests**: constitution I によりテスト先行。各実装の前にテストを書き、Red を確認する。

## 現在の状態（2026-12-15 作業中断時点）

- **作業は途中で中断した**。コードはコンパイルが通る（errorCount 0、最後の確認はテスト 2 件を直す前）
- **EditMode**: 185 件中 183 件成功・2 件失敗の状態から、失敗 2 件のテストを直した。
  ただし直した後は **再コンパイルせずに実行したため、古いアセンブリの結果しか出ていない**（未確認）
- **PlayMode（E2E）**: 書き換えたが **一度も実行していない**（未確認）
- Unity Editor は Play を止めた状態。`Application.runInBackground` は Play 中にだけ true にしていた（プロジェクト設定は未変更）

### Red の確認（済み）

実装の前に EditMode を実行し、新しいテスト 13 件が期待どおりの理由で失敗することを確認した
（支払いが手番の人に入る・金庫の総取りがある・CPU が金庫の上乗せや 4 割の上限を使う、など）。

### シミュレーションの結果（実装後、`BalanceSimulationTests` の出力）

| 指標 | 2人 | 3人 | 4人 | 002 のときの値（2人） |
|---|---|---|---|---|
| 同点優勝（SC-201: 5% 以下） | 0.0% ✓ | 0.0% | 0.0% | 0% |
| 常に 0 を入札する席の勝率（SC-202: 50% 未満） | 4.5% ✓ | — | — | — |
| 最後のペアの平均落札額（記録のみ） | 1.39 | 1.48 | 1.30 | 5.74 |
| 得点に占めるチップ（記録のみ） | 1.5% | 2.1% | 1.7% | 28.9% |
| 折り返し首位がそのまま勝つ（記録のみ） | 79.3% | 70.0% | 53.0% | 72.5% |

**要相談**: 得点に占めるチップが 1.5% まで下がった。CPU は手持ちを入札で使い切りがちで、
「残ったチップも得点」がほぼ効いていない。T410 で利用者に確認する。

## 完了したタスク

- [x] T401 spec.md を作成（利用者の選択: 支払いは誰が落札しても場へ消える・金庫なし・利息は残す）
- [x] T402 [P] Core テストを書き換え（`EconomyTests`・`MatchTests`・`BidResolverTests`・`MatchInvariantTests`・`ScoringTests`）
- [x] T403 [P] Ai テストを書き換え（`CpuEconomyTests`・`CpuStrengthSimulationTests`・`BalanceSimulationTests`・`CpuPlayerDifficultyTests`）
- [x] T404 Red を確認（EditMode 13 件が期待どおり失敗）
- [x] T405 Core を実装: `Match`（金庫・`PaidTo`・`Jackpot`・金庫のペア数を削除、支払いは場へ）、`BidResolver`（`PaidTo` 削除）、
  `MatchConfig`（`JackpotShape` 削除）、`Scoring`（同点の決着から金庫のペア数を削除）
- [x] T406 Ai を実装: `CpuPlayer`（金庫の上乗せを削除、つよいは手番に関係なく期待値の 5 割）
- [x] T407 [P] E2E テストを書き換え（`US7to9_EconomyTests`・`US7to10_EdgeTests`・`US1_MatchFlowTests`・`US11_TutorialTests`・`ReviewRegressionTests` のコメント）、
  `TutorialScriptTests` も書き換え
- [x] T408 App を実装: 金庫パネル・`Jackpot` 演出・告知を削除、支払いの演出は盤面の中央へ、入札結果の表示は「N 枚 → 場へ」、
  `UiNames.PanelVault`/`LabelVault` を削除、チュートリアルの説明文を新ルールに書き換え（手順の数 13 と台本の 3 ターンは変えていない）

## 次にやる順番（ここから再開する）

1. [ ] **T409 EditMode を再実行して Green を確認**
   - `unity-cli --output json raw refresh_assets --json '{}'` → `get_compilation_state` で `isCompiling:false` かつ errorCount 0 を待ってから
     `run_tests {"testMode":"EditMode"}`（**refresh を忘れると古い結果が出る**）
   - 直したテスト: `CpuEconomyTests.Strong_SameShareOnOwnAndOtherTurns`（`AfterPayments(1)` に変更）、
     `CpuPlayerDifficultyTests.Strong_KnownPartner_AsNonTurnPlayer_BidsHalfValue`（期待値 4 → 5）
2. [ ] **T410 チップの価値について利用者に確認**（上の「要相談」）。必要なら CPU の入札（`CpuPlayer.ChooseBid`）や
   初期チップ・利息を調整し、`BalanceSimulationTests` に目標を足す
3. [ ] **T411 PlayMode（E2E）を実行して Green を確認**。失敗したら原因を調べて直す（テストの期待値の計算は各テストのコメントに書いた）
4. [ ] **T412 契約・設計文書を更新**
   - `specs/001-mekuri-auction/contracts/core-api.md`（`BankChips`・`PaidTo` の行）
   - `specs/001-mekuri-auction/contracts/ui-contract.md`（`Panel.Vault`/`Label.Vault` の行、履歴の「（金庫 +N）」）
   - `specs/001-mekuri-auction/data-model.md`、`specs/002-bank-economy/spec.md` に「004 で置き換え」の注記
5. [ ] **T413 品質ゲート**: Unity Editor を閉じてから `pwsh -File scripts/run-tests.ps1`（全テスト成功・行カバレッジ 90% 以上）
6. [ ] **T414 Play で確認**（unity-cli）: 2 人戦・4 人戦・チュートリアルを通しで遊び、金庫の表示が消えたこと、
   「N 枚 → 場へ」の表示、左下の空いた場所の見た目を撮影して確認
7. [ ] **T415 reviewer で差分を検収**（`/review-diff`）

## 受け入れシナリオとテストの対応

| シナリオ | テスト |
|---|---|
| US13-1 | `EconomyTests.US13_1_SelfWinPaymentDisappears`、`US7to9_EconomyTests.US13_US14_US8_PaymentsVanish_NoVault_Interest` |
| US13-2 | `EconomyTests.US13_2_OtherWinPaymentDisappears_TurnPlayerGetsNothing`、`US7to9_EconomyTests.US13_2_OtherWinner_TurnPlayerReceivesNothing` |
| US13-3 | `US7to9_EconomyTests`（「N 枚 → 場へ」）、`US1_MatchFlowTests.Scenarios2to10_TurnFlow` |
| US14-1 | `US7to9_EconomyTests.US13_US14_US8_PaymentsVanish_NoVault_Interest`（`Panel.Vault` がない） |
| US14-2 | `EconomyTests.US14_2_FormerSafePairIsNormalPair`、`US7to10_EdgeTests.US14_2_FormerSafePair_IsNormalPair` |
| US14-3 | `EconomyTests.US14_3_LastPairIsNormalPair`、`US7to10_EdgeTests.US14_3_LastPairIsNormalPair_And_US8_2_NoInterestAfterFinalTurn` |
| FR-204 | `ScoringTests.FR204_SameScoreAndPairs_MostRecentPairRanksHigher`、`US7to10_EdgeTests.FR204_ResultTieBrokenByMostRecentPair` |
| FR-205 | `CpuEconomyTests`、`CpuPlayerDifficultyTests` |
| FR-206 | `TutorialScriptTests.Steps_AreNumberedAndNonEmpty`、`US11_TutorialTests.MouseWalkthrough` |
| 不変条件 | `EconomyTests.ChipTotal_IsInitialPlusInterestMinusPayments`、`MatchInvariantTests` |
| SC-201・SC-202 | `BalanceSimulationTests` |

## 関連

- プレイテストの記録と、ほかの改善案: `docs/playtest-feedback-20261215.md`
- 同じ日に直した既存の不具合: E2E `US7to10_EdgeTests` の利息の告知の数え方（このコミットに含む）
