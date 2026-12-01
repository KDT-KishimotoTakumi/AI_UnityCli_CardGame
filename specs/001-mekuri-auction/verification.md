# Verification: めくりオークション

- 実施日: 2026-12-01
- 環境: Windows 11 / Unity 6000.6.4f1 / unity-cli 0.19.1（bridge 0.19.1、versionCheck = match）
- 記録の区分: **確認済み**（実際に確認した）/ **未成立**（試したが期待どおりにならなかった）/ **未確認**（まだ確認していない）

## 1. 自動テストと品質ゲート（`scripts/run-tests.ps1 -Mirror`）

| 項目 | 結果 | 区分 |
|---|---|---|
| EditMode | 100 件中 100 件成功 | 確認済み |
| PlayMode（E2E） | 26 件中 26 件成功 | 確認済み |
| 行カバレッジ（EditMode + PlayMode 合算） | 98.22%（1324 / 1348 行）、閾値 90% | 確認済み |
| コンパイル（`get_compilation_state`） | errorCount = 0 | 確認済み |

E2E はすべて Input System の仮想マウス・キーボードから操作している（受け入れシナリオとの対応は tasks.md の表）。

## 2. Play 検証（unity-cli、quickstart.md P1〜P9）

| # | 内容 | 結果 | 区分 |
|---|---|---|---|
| P1 | `Main.unity` で Play → タイトル | 「めくりオークション」「はじめる」「終了」が表示された（1920×1080 で撮影） | 確認済み |
| P2 | はじめる → 2人（人間・CPU ふつう）→ 開始 | 席の設定画面を撮影。開始後、4×4 の裏向きカード、チップ 10/10、手番の強調、「（CPU・ふつう）」の表示を撮影で確認 | 確認済み |
| P3 | 入札 3 → 入札する | 「★ プレイヤー1: 3 枚 / プレイヤー2: 0 枚」「落札: プレイヤー1 / 3 枚 → プレイヤー2さんへ」、チップ 7 / 13 を撮影で確認（支払いは手番の人へ） | 確認済み |
| P4 | 試合を最後まで進める（CPU 4 人） | 途中（ペア 0,1,0,2 まで）の進行は確認。Editor が背面に回ると Play の更新が止まるため、最後まで進められなかった | 未成立（結果画面は E2E `US1 Scenario11` / `US2 Scenario8` で確認済み） |
| P5 | 人間 2 人の目隠し入札 | unity-cli では実施していない | 未確認（E2E `US3_BlindfoldTests` で確認済み） |
| P6 | キーボードだけで 1 試合 | unity-cli では実施していない | 未確認（E2E `US5_KeyboardTests` で確認済み） |
| P7 | Esc でポーズ | unity-cli の `input_keyboard`（escape）では bridge が押下を記録したが、ポーズメニューは開かなかった | 未成立（E2E `US5_PauseTests` 5 件では Input System 経由で確認済み。unity-cli のキー送信とゲームの InputAction の組み合わせは原因未調査） |
| P8 | 1280×720 / 1920×1080 | 両方の解像度で対戦画面を撮影し、欠けがないことを確認 | 確認済み（全画面の網羅は E2E `DisplayTests`） |
| P9 | 演出と効果音 | 反転・チップ移動・効果音の再生は E2E `US6_PresentationTests` で確認。実際に耳で聞いた確認はしていない | 未確認（聴感） |

### 撮影について

- 撮影画像は `.unity/capture/` に保存した（git 管理外）。
- 試合の途中から、`capture_screenshot` が Game ビューの古い描画（タイトル画面）を返すようになった。
  ゲームの状態は `get_ui_element_state` / `find_ui_elements` で読み取って確認した。

## 3. Windows ビルド（T068）

| 項目 | 結果 | 区分 |
|---|---|---|
| `build_player`（StandaloneWindows64、`Assets/Scenes/Main.unity`） | succeeded、エラー 0、警告 0、11.2 秒 | 確認済み |
| `Builds/Windows/MekuriAuction.exe` の起動 | 起動し応答あり。Player.log のエラー 0 件。確認後に終了 | 確認済み |
| ウィンドウタイトル | 「CardGame」（Player Settings の productName が初期値のまま） | 要対応（任意） |

## 4. 残るリスク・未対応

- P4・P5・P6・P9 は、人が実際に遊んで確かめる確認がまだ（自動テストでは確認済み）。
- unity-cli から送った Esc キーがゲームに届かない原因は調べていない（製品の Esc 操作は E2E で確認済み）。
- productName を「めくりオークション」にするかは未決定。
- reviewer サブエージェントによる検収（T066）は未実施。
