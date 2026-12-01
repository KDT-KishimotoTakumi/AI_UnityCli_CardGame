# Quickstart: めくりオークションの検証手順

## 前提

- Unity 6000.6.4f1
- unity-cli がインストール済みで、`unity-cli system ping` の `versionCheck.status` が `match`
- Active Input Handling が「Input System Package」または「Both」

## 1. 自動テストと品質ゲート（Editor を閉じて実行）

```powershell
pwsh -File scripts/run-tests.ps1
```

期待結果:
- EditMode・PlayMode ともに failed=0、total>0
- 行カバレッジ 90% 以上で「品質ゲート合格。」、exit 0
- 結果: `TestResults/coverage-summary.json`、`TestResults/*-results.xml`

## 2. Editor 上での確認（unity-cli）

```bash
unity-cli --output json raw get_compilation_state --json '{}'       # errorCount = 0
unity-cli --output json raw run_tests --json '{"testMode":"EditMode"}'
unity-cli --output json raw get_test_status --json '{}'             # completed、失敗 0 になるまで確認
unity-cli --output json raw run_tests --json '{"testMode":"PlayMode"}'
unity-cli --output json raw get_test_status --json '{}'
```

## 3. Play 検証（手動シナリオ。結果は verification.md に記録）

| # | 手順 | 期待結果 | 対応 |
|---|---|---|---|
| P1 | `Assets/Scenes/Main.unity` を開いて Play | タイトルに「めくりオークション」「はじめる」「終了」 | US2-1 |
| P2 | はじめる → 2人（人間・CPU ふつう）→ 開始 | 4×4 の裏向きカード、チップ 10/10 | US1-1 |
| P3 | 1枚目をクリック → 入札 3 → 入札する | 全員の入札額が同時に開き、落札者が表示される | US1-2,3 |
| P4 | 試合を最後まで進める | 結果画面にペア・チップ・得点・順位 | US1-11 |
| P5 | 人間 2 人で開始し入札 | 目隠し画面 → 入力 → 目隠し画面… 前の人の額は見えない | US3 |
| P6 | マウスを使わず 1 試合 | キーボードだけで最後まで進む | US5 |
| P7 | 対戦中に Esc → 再開 / やり直し / タイトルへ | それぞれ期待どおり。ポーズ中は CPU が止まる | US5-5〜8 |
| P8 | ウィンドウを 1280×720 と 1920×1080 にする | 欠けずに表示 | SC-007 |
| P9 | めくる・公開・支払い・獲得 | アニメーションと効果音 | US6 |

unity-cli での Play 検証例:

```bash
unity-cli raw play_game --json '{}'
unity-cli raw capture_screenshot --json '{"captureMode":"game","width":1920,"height":1080,"osFallback":false}'
unity-cli raw read_console --json '{"count":50}'
unity-cli raw stop_game --json '{}'
```

確認結果は「確認済み / 未成立 / 未確認」に分けて `specs/001-mekuri-auction/verification.md` に記録する。
