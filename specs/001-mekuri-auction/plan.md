# Implementation Plan: めくりオークション（神経衰弱 × 伏せ入札）

**Branch**: `001-mekuri-auction` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-mekuri-auction/spec.md`

## Summary

2〜4人（人間/CPU を席ごとに選択）で遊ぶ、神経衰弱に「2枚目をめくる権利の伏せ入札」を組み合わせた
Windows 向けカードゲームを Unity で作る。ルール（盤面・入札・支払い・得点・順位）と CPU の判断は
UnityEngine に依存しない純粋 C# のアセンブリに置いて EditMode テストで網羅し、画面はコードで組み立てる
uGUI と Input System で実装して、PlayMode の E2E テストで実際の入力経路（マウス・キーボード）から検証する。

## Technical Context

**Language/Version**: C# 9（Unity 6000.6.4f1 / .NET Standard 2.1 API 互換）

**Primary Dependencies**: Unity 6000.6.4f1、uGUI（com.unity.ugui 2.6.0、レガシー `Text` と OS の日本語フォント）、
Input System 1.20.0（`InputSystemUIInputModule`）、unity-cli bridge（Editor 操作・Play 検証）

**Storage**: なし（設定はアプリ起動中のメモリのみ）

**Testing**: Unity Test Framework 1.8.0（EditMode / PlayMode）、Input System `InputTestFixture`（E2E の入力シミュレーション）、
Code Coverage 1.3.0（`scripts/run-tests.ps1` で 90% 判定）

**Target Platform**: Windows 10/11 x64 スタンドアロン

**Project Type**: デスクトップゲーム（単一の Unity プロジェクト）

**Performance Goals**: 60 fps、入力への反応 0.1 秒以内（演出中を除く）、CPU 4人の1試合のロジック実行 10ms 未満（シミュレーション用）

**Constraints**: 外部の画像・音声・フォント素材を同梱しない（絵柄はテクスチャを生成、効果音は波形を生成、文字は OS フォント）。
`.unity` / `.prefab` / `.asset` を手で編集しない（UI はコードで生成、シーンは unity-cli で作成）。

**Scale/Scope**: 画面 6 種（タイトル・席の設定・対戦・目隠し・ポーズ・結果）、カード最大 24 枚、プレイヤー最大 4 人

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| 原則 | 計画での扱い | 判定 |
|---|---|---|
| I. テスト先行 | tasks.md で各実装タスクの直前にテストタスクを置く。Red を確認してから実装する | PASS |
| II. ルールとプレゼンテーションの分離 | `CardGame.Core` / `CardGame.Ai` は `noEngineReferences: true`。乱数は `IRandom` で注入 | PASS |
| III. カバレッジ 90% 以上 | 計測対象は `CardGame.Core` / `CardGame.Ai` / `CardGame.App`。除外はテストのみ。App は E2E と EditMode で網羅 | PASS |
| IV. E2E テストの網羅 | US1〜US6 の全受け入れシナリオに PlayMode テストを対応させ、対応表を tasks.md に持つ | PASS |
| V. unity-cli による再現と検証 | シーン作成と Play 検証は unity-cli。完了条件にコンパイル 0 エラー・ゲート合格・verification.md | PASS（unity-cli 本体の導入はユーザー操作待ち） |
| VI. シンプルさ | 外部パッケージは ugui と inputsystem のみ追加。DI コンテナ・トゥイーンライブラリは使わない | PASS |

Phase 1 設計後の再確認: 違反なし（Complexity Tracking は空）。

## Project Structure

### Documentation (this feature)

```text
specs/001-mekuri-auction/
├── plan.md              # 本書
├── research.md          # 技術選定の根拠
├── data-model.md        # エンティティと状態遷移
├── quickstart.md        # 検証手順（自動テスト・Play 検証）
├── contracts/
│   ├── core-api.md      # ルールエンジンの公開 API
│   └── ui-contract.md   # 画面・UI 要素の名前と入力の約束（E2E と unity-cli が参照）
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks で作成
```

### Source Code (repository root)

```text
Assets/
├── Scenes/
│   └── Main.unity                       # 空のシーン + AppBootstrap（unity-cli で作成）
├── Scripts/
│   ├── Core/                            # CardGame.Core（純粋 C#）
│   │   ├── CardGame.Core.asmdef
│   │   ├── Symbol.cs / Card.cs / Board.cs / BoardLayout.cs
│   │   ├── PlayerState.cs / SeatConfig.cs / MatchConfig.cs
│   │   ├── IRandom.cs / SeededRandom.cs
│   │   ├── BidResolver.cs / Scoring.cs
│   │   └── Match.cs / MatchPhase.cs / TurnRecord.cs / MatchResult.cs
│   ├── Ai/                              # CardGame.Ai（純粋 C#）
│   │   ├── CardGame.Ai.asmdef
│   │   ├── CpuDifficulty.cs / CpuProfile.cs
│   │   ├── CpuMemory.cs
│   │   └── CpuPlayer.cs                 # 1枚目・入札・2枚目の判断
│   └── App/                             # CardGame.App（Unity）
│       ├── CardGame.App.asmdef
│       ├── AppBootstrap.cs / AppRoot.cs / ScreenRouter.cs / AppSettings.cs
│       ├── Ui/  UiFactory.cs / JapaneseFont.cs / UiNames.cs / ScaledCanvas.cs
│       ├── Screens/ TitleScreen.cs / SetupScreen.cs / MatchScreen.cs
│       │            BlindfoldScreen.cs / PauseMenu.cs / ResultScreen.cs / ConfirmDialog.cs
│       ├── Match/  MatchController.cs / CardView.cs / SeatPanel.cs / BidPanel.cs
│       │           BidRevealPanel.cs / PausableClock.cs
│       ├── Input/  GameInput.cs                    # Esc・↑↓ のアクション（コードで定義）
│       └── Presentation/ SymbolSpriteFactory.cs / SfxSynth.cs / SfxPlayer.cs / Tween.cs
└── Tests/
    ├── EditMode/
    │   ├── Core/  CardGame.Core.Tests.EditMode.asmdef  （盤面・入札・支払い・得点・順位・試合進行）
    │   ├── Ai/    CardGame.Ai.Tests.EditMode.asmdef    （記憶・入札・選択・強さ比較シミュレーション）
    │   └── App/   CardGame.App.Tests.EditMode.asmdef   （絵柄生成・効果音生成・レイアウト計算）
    └── PlayMode/
        └── E2E/   CardGame.App.Tests.PlayMode.asmdef   （US1〜US6 の受け入れシナリオ）
scripts/run-tests.ps1                    # 品質ゲート（EditMode + PlayMode、行カバレッジ 90%）
```

**Structure Decision**: 単一 Unity プロジェクト。ルール（Core）と CPU（Ai）を Unity 非依存のアセンブリに分け、
App は表示と入力の受け渡しに限定する（constitution II）。UI はシーンに置かずコードで生成し、
シーン YAML の手編集を避けつつ E2E から同じ生成経路を通す。

## 実装方針の要点

1. **試合の状態機械**（`Match`）: `SelectingFirst → Bidding → SelectingSecond → TurnResolved → (次の手番) … → Finished`。
   不正な操作（フェーズ違い・範囲外の入札・選べないカード）は例外ではなく `ActionResult` の失敗で返す。
2. **入札**: `Match.SubmitBid(seat, amount)` を全員分受け取ったら自動で `BidResolver` を呼び、公開・支払いまで行う。
3. **CPU**: `CpuPlayer` は `Match` の公開ビュー（`IMatchView`）だけを受け取り、裏向きの絵柄に触れられない（FR-026 を型で保証）。
4. **進行制御**（`MatchController`）: CPU の待ち時間と演出を `PausableClock` で進め、ポーズで止める。
   待ち時間の倍率は `AppSettings.TimeScale`（製品 1.0、E2E テストでは 0.05 などに縮めるが入力経路は変えない）。
5. **入力**: ボタン・カードは uGUI の `Selectable`（自動ナビゲーション）＋ `InputSystemUIInputModule` で、
   マウスと矢印キー/Enter を同じ経路で処理する。Esc と入札額の ↑/↓ は `GameInput` の InputAction で扱う。
6. **表示**: `CanvasScaler`（1920×1080 基準、Match Width Or Height 0.5）で拡大縮小。フルスクリーン切替は F11 / Alt+Enter。
7. **素材**: 絵柄は 6 形状 × 2 色 = 12 種をテクスチャ生成、効果音はサイン波・ノイズの合成で生成。

## Complexity Tracking

違反なし。
