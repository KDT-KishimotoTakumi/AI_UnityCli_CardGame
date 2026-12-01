# Implementation Plan: チュートリアル

**Branch**: `003-tutorial` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

通常の試合の仕組み（Match・MatchController・画面）をそのまま使い、固定の盤面と台本どおりの「先生」CPU で練習試合を作る。
`TutorialController` が試合の状態を見ながら説明パネルを切り替え、説明の間は時計を止め、操作の手順では選べるカードと入札額を制限する。

## Constitution Check

| 原則 | 扱い | 判定 |
|---|---|---|
| I. テスト先行 | E2E と EditMode のテストを先に書き、Red を確認する | PASS |
| II. 分離 | ルールは変更しない（Core・Ai はそのまま）。チュートリアルは App のみ | PASS |
| III. カバレッジ | 既存ゲートを維持 | PASS |
| IV. E2E | US11・US12 を PlayMode E2E（マウス・キーボード）で検証 | PASS |
| VI. シンプルさ | 手順は 1 本のコルーチンで順に書く（汎用のスクリプト基盤は作らない） | PASS |

## 設計

- `MatchController` に 2 つの制限を追加: `CardFilter`（選べるカード）、`RequiredBid`（確定できる入札額）。通常の試合では null（制限なし）。
- `MatchScreen` に カードの強調（`Tutorial.Highlight.{index}`）と、入札の確定可否（`RequiredBid`）を追加。
- `TutorialPanel`（`Panel.Tutorial`）: 左側の空き（2 人戦では席 3・4 がない）に配置。`Label.TutorialStep` / `Label.Tutorial` / `Button.TutorialNext` / `Button.TutorialQuit` / `Button.TutorialToTitle` / `Button.TutorialPlay`。
- `TutorialController`: 13 の手順を順に実行。説明の手順は `PausableClock` を止めて「次へ」を待つ。
- `TutorialCpu`（`ICpuBrain`）: 先生の 1 枚目・入札・2 枚目を台本どおりに返す。
- 盤面: 4×4、`{0,1,2,3,0,1,2,3,4,5,6,7,4,5,6,7}`（位置 3 と 7 が金庫）。最初の手番はあなた。
- 台本（期待される結果）:

  | ターン | 手番 | 1 枚目 | 入札（あなた / 先生） | 2 枚目 | 結果 |
  |---|---|---|---|---|---|
  | 1 | あなた | 0 | 3 / 1 | 4 | あなたが落札、3 枚は金庫へ。ペア成立 |
  | 2 | 先生 | 1 | 0 / 2 | 9 | 先生が落札、2 枚は金庫へ（計 5）。はずれ。1 周したので利息 +1 |
  | 3 | あなた | 3（金庫） | 5 / 4 | 7 | あなたが落札、5 枚は金庫へ（計 10）。金庫のペアで 10 枚を総取り |

  最終: あなた 13 枚・2 ペア、先生 9 枚・0 ペア。

- 入口: `TitleScreen` に `Button.Tutorial`（あそびかた）。Esc は練習試合中だけ「タイトルへ」（ポーズを開かない）。
