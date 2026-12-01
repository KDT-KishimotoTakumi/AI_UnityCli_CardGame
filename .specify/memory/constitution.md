<!--
Sync Impact Report
- Version change: (template) → 1.0.0
- Modified principles: 初版のため該当なし
- Added sections: Core Principles I〜VI, 技術制約, 開発フローと品質ゲート, Governance
- Removed sections: なし
- Follow-up TODOs:
  - ゲーム名が決まったら PROJECT 名・名前空間の表記を見直す（現在は CardGame）
  - UI 基盤（uGUI / UI Toolkit）は /speckit-plan で決定し、技術制約に追記する
-->

# AI_UnityCli_CardGame Constitution

## Core Principles

### I. テスト先行（NON-NEGOTIABLE）

- すべてのロジック・挙動の変更は Red → Green → Refactor の順で行う。
  失敗するテストを先に書き、失敗を確認してから実装する。
- バグ修正は、そのバグを再現する失敗テストを先に追加してから直す。
- テストのない本番コードはマージしない。テストを後から書くことは例外として扱い、
  理由を tasks.md に記録する。

理由: 2対2の神経衰弱はターン・得点・記憶の状態遷移が複雑で、手動確認だけでは回帰を防げない。

### II. ルールとプレゼンテーションの分離

- ゲームルール（山札生成、手番、ペア判定、得点、勝敗、AI の判断）は UnityEngine に
  依存しない純粋 C# のアセンブリに置き、EditMode テストで直接検証する。
- MonoBehaviour・UI は入力の受け渡しと表示に限定し、ルールの判断を持たない。
- 乱数は注入可能にし（シード指定）、テストで結果を再現できるようにする。

理由: ルールを Editor・Play なしで高速に検証でき、カバレッジ目標を現実的に達成できる。

### III. カバレッジ 90% 以上（品質ゲート）

- ゲーム本体アセンブリ（`CardGame.*`、テストアセンブリを除く）の行カバレッジは、
  EditMode と PlayMode のテストを合算して **90% 以上** でなければならない。
- 計測は Unity Code Coverage パッケージで行い、判定は `scripts/run-tests.ps1` の結果を正とする。
- 計測から除外してよいのはテストコードと自動生成コードだけ。それ以外を除外する場合は
  plan.md に理由を書き、レビューで承認を得る。
- 90% 未満、テスト失敗、テスト 0 件、未完了のいずれかがあれば不合格とする。

理由: ユーザーが定めた合格条件であり、交渉の対象にしない。

### IV. E2E テストの網羅

- spec.md の各ユーザーストーリーの受け入れシナリオは、すべて PlayMode の E2E テストで
  自動検証する。漏れがあれば tasks.md の完了とみなさない。
- E2E テストは実際の入力経路（Input System の入力シミュレーション、UI のクリック）で操作し、
  状態を直接書き換えて「動いた」としない。結果は画面上の状態とルール側の状態の両方で確認する。
- 自動化できない確認（見た目、演出のテンポ）は quickstart.md に手順を書き、unity-cli で
  Play 検証して verification.md に記録する。
- spec.md の受け入れシナリオと E2E テストの対応表を tasks.md または verification.md に持つ。

理由: ルール単体が正しくても、画面・入力・手番の結合部で壊れるのがゲームで最も多い不具合。

### V. unity-cli による再現と検証

- Unity の操作（シーン・GameObject・コンポーネント・テスト・Play 検証）は unity-cli で行い、
  `.unity` / `.asset` / `.prefab` を直接テキスト編集しない。
- 「C# を書いた」は完了ではない。コンパイルエラー 0、全テスト成功、カバレッジ 90% 以上、
  Play での受け入れ条件の確認がそろって完了とする。
- 確認結果は「確認済み・未成立・未確認」に分けて記録する。
- 1つの Unity Editor を同時に複数の担当で操作しない。

### VI. シンプルさ

- spec.md の範囲外の機能を足さない。外部アセット・パッケージは計画で承認されたものに限る。
- 抽象化は2つ目の具体的な利用者が現れてから行う（YAGNI）。

## 技術制約

- エンジン: Unity 6000.6.4f1（Built-in レンダーパイプライン）。
- 入力: Input System（unity-cli bridge の依存として導入）。旧 `Input.GetKey` 等は使わない。
- テスト: Unity Test Framework 1.8.0（EditMode / PlayMode）、Code Coverage 1.3.0。
- 名前空間とアセンブリ: `CardGame.*`。テストは `CardGame.*.Tests.EditMode` / `CardGame.*.Tests.PlayMode`。
- 配置: スクリプト `Assets/Scripts/`、テスト `Assets/Tests/`、シーン `Assets/Scenes/`。

## 開発フローと品質ゲート

1. 仕様は Spec Kit で管理する: `/speckit-specify` → `/speckit-clarify` → `/speckit-plan` →
   `/speckit-tasks` → `/speckit-analyze` → `/speckit-implement`。曖昧な点はユーザーに確認し、推測で埋めない。
2. tasks.md では、各実装タスクの前に対応するテストタスクを置く（テスト先行）。
3. マージ前のゲート（すべて必須）:
   - `unity-cli raw get_compilation_state` の errorCount = 0
   - `scripts/run-tests.ps1` が exit 0（EditMode・PlayMode 全成功、行カバレッジ 90% 以上）
   - 受け入れシナリオと E2E テストの対応に漏れがない
   - reviewer サブエージェントの判定が approve
4. 役割分担は `.claude/rules/agent-workflow.md` に従う。

## Governance

- この constitution は他の慣習・指示文書（AGENTS.md、スキル）より優先する。矛盾があれば constitution に合わせて直す。
- 改定は理由と影響範囲を書いてユーザーの承認を得てから行い、Sync Impact Report を更新する。
- バージョンはセマンティックバージョニングに従う（原則の削除・再定義 = MAJOR、追加・拡充 = MINOR、文言修正 = PATCH）。
- レビューでは各原則への準拠を確認し、逸脱がある場合は plan.md の Complexity Tracking に理由を残す。

**Version**: 1.0.0 | **Ratified**: 2026-12-01 | **Last Amended**: 2026-12-01
