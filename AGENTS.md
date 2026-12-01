# AGENTS.md

## Purpose

「めくりオークション」は、神経衰弱に「2枚目をめくる権利の伏せ入札」を組み合わせた、2〜4人（人間/CPU）用の
Windows 向けカードゲームです。Unity 6000.6.4f1 で作り、AI エージェントが unity-cli 経由で Unity Editor を操作します。

## 前提として読むもの

- `.specify/memory/constitution.md` — プロジェクトの原則（最優先。TDD、行カバレッジ 90% 以上、E2E の網羅）
- `docs/proposal.md` — 企画書
- `specs/001-mekuri-auction/spec.md`・`plan.md`・`tasks.md` — 仕様・計画・作業（tasks.md の順番に進める）
- `specs/001-mekuri-auction/contracts/` — ルールエンジンの API と UI 要素名の約束
- `docs/handoff/HANDOFF-*.md` — 渡された場合は、その作業専用の指示書

## Rules for coding agents

- テストを先に書き、失敗を確認してから実装する（Red → Green → Refactor）。
- ルール（`Assets/Scripts/Core`、`CardGame.Core`）と CPU（`Assets/Scripts/Ai`、`CardGame.Ai`）は UnityEngine に依存させない。
- 画面と入力（`Assets/Scripts/App`、`CardGame.App`）はルールの判断を持たない。UI はコードで生成し、要素名は `contracts/ui-contract.md` に従う。
- E2E テストは Input System の `InputTestFixture` で実際の入力を送る。状態を直接書き換えて「動いた」としない。
- `.unity` / `.asset` / `.prefab` を直接テキスト編集しない。シーン操作は unity-cli で行う。
- 外部の画像・音声・フォント素材やパッケージを追加しない（絵柄・効果音はコードで生成、文字は OS フォント）。
- 関係のないファイルを変更しない。1 作業 = レビュー可能な 1 単位にする。
- 1 つの Unity Editor を同時に複数の担当で操作しない。

## 配置

| 種類 | 場所 | アセンブリ / 名前空間 |
|---|---|---|
| ルール | `Assets/Scripts/Core/` | `CardGame.Core` |
| CPU | `Assets/Scripts/Ai/` | `CardGame.Ai` |
| 画面・入力・演出 | `Assets/Scripts/App/` | `CardGame.App` |
| EditMode テスト | `Assets/Tests/EditMode/{Core,Ai,App}/` | `CardGame.*.Tests.EditMode` |
| PlayMode E2E | `Assets/Tests/PlayMode/E2E/` | `CardGame.App.Tests.PlayMode` |
| シーン | `Assets/Scenes/Main.unity` | — |

## Validation（テストコマンド）

品質ゲート（Unity Editor でこのプロジェクトを開いていないこと）:

```powershell
pwsh -File scripts/run-tests.ps1            # EditMode + PlayMode、行カバレッジ 90% 以上で exit 0
pwsh -File scripts/run-tests.ps1 -Modes EditMode
```

Editor を開いているとき（unity-cli）:

```bash
unity-cli --output json system ping                                   # versionCheck.status = match
unity-cli --output json raw get_compilation_state --json '{}'         # errorCount = 0
unity-cli --output json raw run_tests --json '{"testMode":"EditMode"}'
unity-cli --output json raw get_test_status --json '{}'               # status = completed、失敗 0（exit 8 は失敗あり）
```

Play での確認手順は `specs/001-mekuri-auction/quickstart.md` に従う。開始成功・0件・全スキップ・未完了は合格ではない。

## 完了時の報告

変更したファイル、実行したテストと結果（件数・行カバレッジ）、Play で確認した内容（確認済み／未成立／未確認を区別）、残るリスクを報告する。
