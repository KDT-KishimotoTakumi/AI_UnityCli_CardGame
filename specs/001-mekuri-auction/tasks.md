# Tasks: めくりオークション（神経衰弱 × 伏せ入札）

**Input**: Design documents from `/specs/001-mekuri-auction/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: constitution I（TDD）により必須。各実装タスクの直前に、失敗することを確認するテストタスクを置く。
**Format**: `[ID] [P?] [Story] Description` — [P] は別ファイルで依存のない並行可能タスク。

各フェーズの完了条件: そのフェーズのテストがすべて成功し、`scripts/run-tests.ps1` の行カバレッジが 90% 以上。

---

## Phase 1: Setup（環境）

- [x] T001 unity-cli を導入し `unity-cli --output json setup --launch-editor` で bridge を接続、`system ping` の versionCheck が match であることを確認（ユーザーによる CLI インストールが前提）
- [x] T002 `Packages/manifest.json` に `com.unity.ugui` 2.6.0 と `com.unity.inputsystem` 1.20.0 を追加し、`"testables": ["com.unity.inputsystem"]` を設定
- [x] T003 Active Input Handling を Both 以上に設定（unity-cli setup の結果を確認し、未設定なら `unity-cli` の settings 更新で設定）
- [x] T004 [P] アセンブリ定義を作成: `Assets/Scripts/Core/CardGame.Core.asmdef`（noEngineReferences）、`Assets/Scripts/Ai/CardGame.Ai.asmdef`（noEngineReferences, Core 参照）、`Assets/Scripts/App/CardGame.App.asmdef`（Core, Ai, UnityEngine.UI, Unity.InputSystem 参照）
- [x] T005 [P] テスト用アセンブリ定義を作成: `Assets/Tests/EditMode/Core/CardGame.Core.Tests.EditMode.asmdef`、`Assets/Tests/EditMode/Ai/CardGame.Ai.Tests.EditMode.asmdef`、`Assets/Tests/EditMode/App/CardGame.App.Tests.EditMode.asmdef`、`Assets/Tests/PlayMode/E2E/CardGame.App.Tests.PlayMode.asmdef`（Unity.InputSystem.TestFramework 参照）
- [x] T006 `AGENTS.md` を作成（namespace `CardGame`、配置、テストコマンド、`scripts/run-tests.ps1`）

---

## Phase 2: Foundational（全ストーリーの土台となるルールエンジン）

### テスト（先に書いて失敗を確認）

- [x] T007 [P] 乱数の再現性テスト `Assets/Tests/EditMode/Core/SeededRandomTests.cs`（同シードで同列、範囲 0..max-1）
- [x] T008 [P] 盤面レイアウトのテスト `Assets/Tests/EditMode/Core/BoardLayoutTests.cs`（data-model.md BoardLayout.Rows/Columns: 2→4×4/8、3→4×5/10、4→4×6/12、範囲外は例外）
- [x] T009 [P] 絵柄とカードのテスト `Assets/Tests/EditMode/Core/BoardTests.cs`（data-model.md Symbol.Id 0..11、Card.State 遷移、各絵柄ちょうど 2 枚、シャッフル）
- [x] T010 [P] 入札解決のテスト `Assets/Tests/EditMode/Core/BidResolverTests.cs`（data-model.md BidResolution: 最高額、同額は手番から席順、全員 0 は手番・支払い 0、受取人/銀行）
- [x] T011 [P] 得点と順位のテスト `Assets/Tests/EditMode/Core/ScoringTests.cs`（data-model.md MatchResult: Score=Pairs×10+Chips、同点はペア数、同順位 1,1,3）
- [x] T012 [P] 席設定のテスト `Assets/Tests/EditMode/Core/MatchConfigTests.cs`（data-model.md SeatConfig.Name 空→「プレイヤーN」、MatchConfig.Seats 2〜4）

### 実装

- [x] T013 [P] `IRandom` / `SeededRandom` を `Assets/Scripts/Core/IRandom.cs`・`SeededRandom.cs` に実装
- [x] T014 [P] `BoardLayout` を `Assets/Scripts/Core/BoardLayout.cs` に実装
- [x] T015 [P] `Symbol` / `Card` / `CardState` / `Board`（シャッフル込み）を `Assets/Scripts/Core/` に実装
- [x] T016 [P] `BidResolver` / `BidResolution` を `Assets/Scripts/Core/BidResolver.cs` に実装
- [x] T017 [P] `Scoring` / `MatchResult` を `Assets/Scripts/Core/Scoring.cs` に実装
- [x] T018 [P] `SeatConfig` / `MatchConfig` / 列挙型を `Assets/Scripts/Core/` に実装

### 試合の状態機械

- [x] T019 試合進行のテスト `Assets/Tests/EditMode/Core/MatchTests.cs`（data-model.md Match の状態遷移、各操作のフェーズ違い・範囲外は Ok=false で状態不変、支払い先、ペア成立/不成立、手番は常に次の席、最後の 1 ペアも入札、Finished で GetResult、FR-001〜FR-016）
- [x] T020 不変条件のプロパティテスト `Assets/Tests/EditMode/Core/MatchInvariantTests.cs`（ランダムな合法手で 1,000 試合: Chips≥0、ΣChips+Bank 一定、ΣPairs×2+Remaining 一定、IMatchView から裏の絵柄が取れない）
- [x] T021 `Match` / `MatchPhase` / `TurnRecord` / `ActionResult` / `IMatchView` を `Assets/Scripts/Core/Match.cs` ほかに実装し T019・T020 を Green にする

**Checkpoint**: ルールエンジンが EditMode で完結して動く。

---

## Phase 3: User Story 1 - 入札めくりのルールで1試合を最後まで遊ぶ (P1) 🎯 MVP

**Goal**: 人間 1・CPU「ふつう」1 の 2 人戦を、画面上でクリック操作して最後まで遊べる。
**Independent Test**: 固定シードで対戦画面を起動し、E2E で 1 試合を完了して結果画面を確認する。

### テスト（先に書いて失敗を確認）

- [x] T022 [P] [US1] CPU（ふつう）の基本判断テスト `Assets/Tests/EditMode/Ai/CpuPlayerNormalTests.cs`（記憶した相方を2枚目に選ぶ、入札は 0..Chips、1枚目は FaceDown、FR-026〜FR-029）
- [x] T023 [P] [US1] CPU の記憶テスト `Assets/Tests/EditMode/Ai/CpuMemoryTests.cs`（data-model.md CpuMemory.Known: 確率で記憶、Taken で削除）
- [x] T024 [P] [US1] 絵柄スプライト生成テスト `Assets/Tests/EditMode/App/SymbolSpriteFactoryTests.cs`（12 種が生成され互いに異なる）
- [x] T025 [US1] E2E: 2人戦の1ターンと1試合 `Assets/Tests/PlayMode/E2E/US1_MatchFlowTests.cs`（US1 受け入れ 1〜11 をマウス入力で検証）

### 実装

- [x] T026 [P] [US1] `CpuDifficulty` / `CpuProfile`（ふつう）/ `CpuMemory` / `CpuPlayer` を `Assets/Scripts/Ai/` に実装（よわい/つよいの入札方式は T048）
- [x] T027 [P] [US1] `SymbolSpriteFactory` を `Assets/Scripts/App/Presentation/SymbolSpriteFactory.cs` に実装
- [x] T028 [P] [US1] `UiFactory` / `JapaneseFont` / `UiNames` / `ScaledCanvas` を `Assets/Scripts/App/Ui/` に実装（ui-contract.md の名前）
- [x] T029 [US1] `AppSettings` / `PausableClock` / `MatchController`（CPU の待ち時間、手番の進行）を `Assets/Scripts/App/` に実装
- [x] T030 [US1] `MatchScreen` / `CardView` / `SeatPanel` / `BidPanel` / `BidRevealPanel` を `Assets/Scripts/App/Match/` に実装
- [x] T031 [US1] `ResultScreen` を `Assets/Scripts/App/Screens/ResultScreen.cs` に実装
- [x] T032 [US1] `AppBootstrap` / `AppRoot` / `ScreenRouter`（この時点では 2 人戦の固定設定で対戦→結果）を `Assets/Scripts/App/` に実装
- [x] T033 [US1] unity-cli で `Assets/Scenes/Main.unity` を作成し `AppBootstrap` を配置、Build Settings に登録
- [x] T034 [US1] T025 を Green にし、`scripts/run-tests.ps1` で 90% 以上を確認

**Checkpoint**: MVP（2 人戦が遊べる）。

---

## Phase 4: User Story 2 - 席を設定して2〜4人で遊び、もう一度遊ぶ (P2)

### テスト

- [x] T035 [P] [US2] E2E: 画面遷移と席の設定 `Assets/Tests/PlayMode/E2E/US2_SetupFlowTests.cs`（US2 受け入れ 1〜8。3人で 4×5、4人で 4×6、もう一度、タイトルへ、全員 CPU で自動完走）

### 実装

- [x] T036 [US2] `TitleScreen` を `Assets/Scripts/App/Screens/TitleScreen.cs` に実装
- [x] T037 [US2] `SetupScreen`（人数・人間/CPU・強さ・名前、直前の設定を初期値に）を `Assets/Scripts/App/Screens/SetupScreen.cs` に実装（data-model.md SeatConfig.Name / Kind / Difficulty）
- [x] T038 [US2] `ScreenRouter` をタイトル→設定→対戦→結果→もう一度/タイトルへに拡張
- [x] T039 [US2] T035 を Green にし、ゲートを確認

---

## Phase 5: User Story 3 - 複数の人間が1台の PC で秘密に入札する (P3)

### テスト

- [x] T040 [P] [US3] E2E: 目隠し画面と入力順 `Assets/Tests/PlayMode/E2E/US3_BlindfoldTests.cs`（US3 受け入れ 1〜5、目隠し中に試合情報が非表示、人間 1 人なら目隠しなし）

### 実装

- [x] T041 [US3] `BlindfoldScreen` を `Assets/Scripts/App/Screens/BlindfoldScreen.cs` に実装
- [x] T042 [US3] `MatchController` の入札フェーズを「手番の人から席順に人間ごと入力＋目隠し」に拡張（FR-023〜FR-025）
- [x] T043 [US3] T040 を Green にし、ゲートを確認

---

## Phase 6: User Story 4 - CPU の強さを3段階から選ぶ (P4)

### テスト

- [x] T044 [P] [US4] よわい/つよいの判断テスト `Assets/Tests/EditMode/Ai/CpuPlayerDifficultyTests.cs`（research.md R4 の式、入札範囲、裏の情報を使わない）
- [x] T045 [P] [US4] 強さ比較シミュレーション `Assets/Tests/EditMode/Ai/CpuStrengthSimulationTests.cs`（固定シード 200 試合: つよい vs よわい 70% 以上、ふつう vs よわい 55% 以上、SC-004）
- [x] T046 [P] [US4] 耐久シミュレーション `Assets/Tests/EditMode/Ai/CpuSoakTests.cs`（CPU 4 人 1,000 試合で停止・違反 0、SC-005）
- [x] T047 [P] [US4] E2E: 強さ選択が反映される `Assets/Tests/PlayMode/E2E/US4_DifficultyTests.cs`（設定画面で選んだ強さが試合の CPU に渡る）

### 実装

- [x] T048 [US4] `CpuProfile` によわい/つよいを追加し `CpuPlayer` の入札・1枚目選択を強さ別に実装（research.md R4）
- [x] T049 [US4] SC-004 を満たすようにパラメータを調整し、調整結果を research.md R4 に追記
- [x] T050 [US4] T044〜T047 を Green にし、ゲートを確認

---

## Phase 7: User Story 5 - キーボードだけで操作し、途中で中断できる (P5)

### テスト

- [x] T051 [P] [US5] E2E: キーボードだけで 1 試合 `Assets/Tests/PlayMode/E2E/US5_KeyboardTests.cs`（US5 受け入れ 1〜4・9、矢印でカード移動・取得済みを飛ばす、↑↓で入札額、Enter）
- [x] T052 [P] [US5] E2E: ポーズ `Assets/Tests/PlayMode/E2E/US5_PauseTests.cs`（US5 受け入れ 5〜8、ポーズ中は CPU が止まる、確認ダイアログ）

### 実装

- [x] T053 [US5] `GameInput`（Esc・入札 ↑↓ の InputAction）を `Assets/Scripts/App/Input/GameInput.cs` に実装
- [x] T054 [US5] カードと各画面の初期選択・自動ナビゲーション、`BidPanel` のキー入力を実装
- [x] T055 [US5] `PauseMenu` / `ConfirmDialog` を `Assets/Scripts/App/Screens/` に実装し、`PausableClock` と連動
- [x] T056 [US5] T051・T052 を Green にし、ゲートを確認

---

## Phase 8: User Story 6 - 演出と効果音で状況が分かる (P6)

### テスト

- [x] T057 [P] [US6] 効果音生成テスト `Assets/Tests/EditMode/App/SfxSynthTests.cs`（6 種、長さ・振幅範囲、外部素材なし）
- [x] T058 [P] [US6] E2E: 演出と入力ロック `Assets/Tests/PlayMode/E2E/US6_PresentationTests.cs`（US6 受け入れ 1〜5、演出中の入力を受け付けない、効果音の再生要求）

### 実装

- [x] T059 [P] [US6] `SfxSynth` / `SfxPlayer` を `Assets/Scripts/App/Presentation/` に実装
- [x] T060 [P] [US6] `Tween`（反転・移動・拡大）を `Assets/Scripts/App/Presentation/Tween.cs` に実装
- [x] T061 [US6] 各出来事に演出と効果音を接続し、演出中は入力をロック（FR-036、FR-038）
- [x] T062 [US6] T057・T058 を Green にし、ゲートを確認

---

## Phase 9: Polish & Cross-Cutting

- [x] T063 [P] E2E: 解像度 `Assets/Tests/PlayMode/E2E/DisplayTests.cs`（1280×720 / 1920×1080 で全要素が画面内、SC-007）とフルスクリーン切替（F11 / Alt+Enter）の実装
- [x] T064 [P] E2E: 反応時間 `Assets/Tests/PlayMode/E2E/ResponsivenessTests.cs`（入力から表示更新まで 0.1 秒以内、SC-006）
- [x] T065 受け入れシナリオと E2E テストの対応表を検証し、漏れがあればテストを追加（下の表を更新）
- [ ] T066 reviewer サブエージェントで全差分を検収し、指摘を修正
- [ ] T067 unity-cli で quickstart.md の P1〜P9 を Play 検証し `specs/001-mekuri-auction/verification.md` に記録（P1・P2・P3・P8 は確認済み。P4・P7 は未成立、P5・P6・P9 は未確認。詳細は verification.md）
- [x] T068 Windows スタンドアロンをビルドし起動を確認（unity-cli の Player ビルド）

---

## 受け入れシナリオと E2E テストの対応表

| シナリオ | E2E テスト |
|---|---|
| US1-1〜11 | `US1_MatchFlowTests` |
| US2-1〜8 | `US2_SetupFlowTests` |
| US3-1〜5 | `US3_BlindfoldTests` |
| US4-1〜4 | `CpuPlayerNormalTests` / `CpuPlayerDifficultyTests` / `CpuStrengthSimulationTests`（EditMode）＋ `US4_DifficultyTests` |
| US5-1〜4, 9 | `US5_KeyboardTests` |
| US5-5〜8 | `US5_PauseTests` |
| US6-1〜5 | `US6_PresentationTests`（＋ `SfxSynthTests`） |
| SC-004 / SC-005 | `CpuStrengthSimulationTests`（EditMode） |
| SC-006 / SC-007 | `ResponsivenessTests` / `DisplayTests` |

---

## Dependencies & Execution Order

- Phase 1 → Phase 2 → Phase 3（MVP）→ Phase 4 → Phase 5 → Phase 6 → Phase 7 → Phase 8 → Phase 9
- US2 は US1 の画面基盤（T028〜T032）に依存。US3・US5・US6 は US2 の画面遷移に依存。US4 は Ai のみで US1 後に並行可能。
- 各フェーズ内: テスト → 失敗を確認 → 実装 → Green → ゲート。

### 並行実行の例

- Phase 2 の T007〜T012 は全て別ファイルで並行可能。続く T013〜T018 も並行可能。
- Phase 3 の T022〜T024、T026〜T028 は並行可能。T025 と T029 以降は順番に行う（同じ Editor を使うため）。

## Implementation Strategy

1. Phase 1〜3 で MVP（2 人戦）を完成させ、ゲートと Play 検証を通す。
2. 以降はストーリー単位で追加し、各フェーズの終わりにゲート（全テスト成功・行カバレッジ 90% 以上）を通す。
3. Editor を操作する作業（シーン作成・Play 検証）はメイン会話が 1 人で行う。純粋 C# の実装とテストは implementer-heavy に任せてもよい。
