# Contract: 画面と UI 要素（E2E テスト・unity-cli 検証が参照する名前）

UI はコードで生成する。GameObject 名は下表で固定し、E2E テストと unity-cli（`find_ui_elements` /
`get_hierarchy`）はこの名前で要素を特定する。表示文言は日本語。

## 画面

| 画面 | ルート GameObject 名 | 表示条件 |
|---|---|---|
| タイトル | `Screen.Title` | 起動時・「タイトルへ」 |
| 席の設定 | `Screen.Setup` | 「はじめる」 |
| 対戦 | `Screen.Match` | 「開始」「もう一度」「やり直し」 |
| 目隠し | `Overlay.Blindfold` | 人間が2人以上の入札で、各人間の入力前 |
| ポーズ | `Overlay.Pause` | 対戦中に Esc |
| 確認 | `Overlay.Confirm` | ポーズの「タイトルへ」 |
| 結果 | `Screen.Result` | 試合終了 |

同時に表示されるのは画面 1 つ（＋オーバーレイ）。非表示の画面は `SetActive(false)`。

## 主な要素

| 画面 | 要素名 | 種類 | 文言・内容 |
|---|---|---|---|
| タイトル | `Title.Logo` | Text | めくりオークション |
| タイトル | `Button.Start` / `Button.Tutorial` / `Button.Quit` | Button | はじめる / あそびかた（003）/ 終了 |
| 対戦（練習） | `Panel.Tutorial` / `Label.TutorialStep` / `Label.Tutorial` | パネル / Text | 説明パネル（「チュートリアル n / 13」と説明文）（003） |
| 対戦（練習） | `Button.TutorialNext` / `Button.TutorialQuit` / `Button.TutorialToTitle` / `Button.TutorialPlay` | Button | 次へ / やめる / タイトルへ / 対戦をはじめる（003） |
| 対戦（練習） | `Tutorial.Highlight.{index}` | Image | めくるべきカードの後ろの光る枠（003） |
| 席の設定 | `Toggle.PlayerCount.{2,3,4}` | Button | 2人 / 3人 / 4人 |
| 席の設定 | `Seat.{n}`（n=1..4） | パネル | 席 n の設定 |
| 席の設定 | `Seat.{n}.Kind` | Button | 押すたびに 人間 ⇄ CPU |
| 席の設定 | `Seat.{n}.Difficulty` | Button | 押すたびに よわい → ふつう → つよい（CPU のときだけ表示） |
| 席の設定 | `Seat.{n}.Name` | InputField | 名前（初期値「プレイヤーn」） |
| 席の設定 | `Button.Begin` / `Button.Back` | Button | 開始 / 戻る |
| 対戦 | `Card.{index}` | Button | カード。表なら絵柄、裏なら裏面、取得済みは非表示＋非 interactable |
| 対戦 | `SeatPanel.{n}` | パネル | 席パネル |
| 対戦 | `SeatPanel.{n}.Name` / `.Chips` / `.Pairs` | Text | 名前（CPU は「（CPU・強さ）」付き）/ チップ数 / ペア数 |
| 対戦 | `SeatPanel.{n}.Turn` | Image | 手番の強調（手番の席だけ表示） |
| 対戦 | `Label.Phase` | Text | 「○○さんが1枚目を選んでいます」等 |
| 対戦 | `Panel.Bid` | パネル | 人間の入札入力 |
| 対戦 | `Panel.Bid.Title` | Text | 「○○さんの入札（所持 N 枚）」 |
| 対戦 | `Panel.Bid.Amount` | Text | 現在の入札額 |
| 対戦 | `Button.BidPlus` / `Button.BidMinus` / `Button.BidConfirm` | Button | ＋ / － / 入札する |
| 対戦 | `Panel.Reveal` | パネル | 公開後の各席の入札額と落札者 |
| 対戦 | `Panel.Reveal.Bid.{n}` / `Panel.Reveal.Winner` | Text | 席 n の入札額 / 落札者と支払い先 |
| 対戦 | `ChipToken` | パネル | 支払い・金庫の獲得の演出中だけ存在するチップ |
| 対戦 | `Panel.Vault` / `Label.Vault` | パネル / Text | 金庫の残高（数字のみ）（002） |
| 対戦 | `Panel.History` / `Label.History` | パネル / Text | 直近 5 ターンの入札履歴。1 行 = `#番号 ★落札者 額 / 他の席 額  成立|はずれ（金庫 +N）`、新しい順。0 件は「まだありません」（002） |
| 目隠し | `Label.Blindfold` / `Button.Ready` | Text / Button | 「○○さんの入札です。他の人は見ないでください」/ 準備OK |
| ポーズ | `Button.Resume` / `Button.Restart` / `Button.ToTitle` | Button | 再開 / やり直し / タイトルへ |
| 確認 | `Button.Yes` / `Button.No` | Button | はい / いいえ |
| 結果 | `Result.Row.{rank順 0..}` | パネル | 順位・名前・ペア・チップ・得点 |
| 結果 | `Button.Again` / `Button.ResultToTitle` | Button | もう一度 / タイトルへ |

## 入力

| 入力 | 動作 |
|---|---|
| 左クリック | ボタン・カードの決定 |
| ←↑→↓ | `Selectable` 間の移動（自動ナビゲーション。非 interactable は飛ばす） |
| Enter | 決定（Submit） |
| ↑ / ↓（`Panel.Bid` 表示中） | 入札額 +1 / −1（範囲内に制限） |
| Esc | 対戦中のみポーズの開閉 |
| F11 / Alt+Enter | フルスクリーン切替 |

`Panel.Bid` 表示中は、↑↓ を入札額に使い、選択移動には使わない（←→ と Enter は通常どおり）。

## テスト用フック

- `AppRoot.Settings.TimeScale`: CPU 待ち時間と演出時間の倍率（製品 1.0）。
- `AppRoot.Settings.Seed`: null なら時刻シード。E2E では固定値を与えて盤面を再現する。
- `AppRoot.Settings.MatchFactory` / `CpuFactory`: 盤面と CPU の判断を差し替える（E2E で固定盤面・台本どおりの CPU を使う）。
- `MatchController.AwaitSerial` / `IsAwaitingHuman`: 人間の入力待ちの状態（E2E の同期用）。
- `AppRoot.CurrentMatch`（`IMatchView`）: E2E がルール側の状態を読んで検証するための読み取り専用参照。
  E2E はこれを**読むだけ**で、操作は必ず入力デバイス経由で行う（constitution IV）。
