# Tasks: チュートリアル

- [x] T201 [P] [US11] E2E `Assets/Tests/PlayMode/E2E/US11_TutorialTests.cs`（マウスで最後まで: 説明の切り替え、光るカードだけ選べる、入札額の制限、台本どおりの結果、完了画面の 2 ボタン）
- [x] T202 [P] [US11] E2E キーボードだけで最後まで（FR-209）
- [x] T203 [P] [US12] E2E 「やめる」と Esc でタイトルへ
- [x] T204 [P] EditMode `Assets/Tests/EditMode/App/TutorialScriptTests.cs`（台本のデータが盤面と矛盾しない: 指示するカードが盤面上で期待どおりの絵柄）
- [x] T205 `MatchController.CardFilter` / `RequiredBid`、`MatchScreen` の強調と確定可否を実装
- [x] T206 `TutorialPanel`・`TutorialCpu`・`TutorialController`・タイトルの「あそびかた」を実装
- [x] T207 品質ゲート、画面確認（バッチモードで描画）、Windows ビルド更新

## 受け入れシナリオと テストの対応

| シナリオ | テスト |
|---|---|
| US11-1〜6 | `US11_TutorialTests.MouseWalkthrough` |
| FR-209 | `US11_TutorialTests.KeyboardWalkthrough` |
| US12-1〜2 | `US11_TutorialTests.QuitButton` / `EscapeQuits` |
