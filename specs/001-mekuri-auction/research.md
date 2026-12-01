# Research: めくりオークション

## R1. UI 基盤

- **Decision**: uGUI（com.unity.ugui 2.6.0）をコードで生成する。文字はレガシー `UnityEngine.UI.Text` と
  `Font.CreateDynamicFontFromOSFont`（"Yu Gothic UI", "Meiryo", "MS Gothic" の順で存在するもの）。
- **Rationale**: `Selectable` の自動ナビゲーションで矢印キー/Enter 操作がマウスと同じ経路になる（FR-032）。
  コード生成ならシーン・Prefab YAML の手編集が不要で、E2E テストも同じ生成コードを通る。
  OS フォントを使えば日本語フォントを同梱せずに済む（外部素材なしの制約）。Windows 限定なので OS フォントの存在は前提にできる。
- **Alternatives considered**:
  - UI Toolkit: UXML/USS 資産が増え、PlayMode でのポインタ入力シミュレーションの実績が uGUI より少ない。
  - TextMeshPro: 日本語のフォントアセット生成に外部フォントの取り込みが必要。

## R2. 入力と E2E の入力シミュレーション

- **Decision**: Input System 1.20.0 と `InputSystemUIInputModule`。E2E は `InputTestFixture`
  （`Unity.InputSystem.TestFramework`、manifest の `testables` に `com.unity.inputsystem` を追加）で
  仮想の Mouse / Keyboard を追加し、`Move`/`Press`/`Release`/`Click` 相当を送る。
- **Rationale**: 実デバイスと同じ処理経路（Input System → UI モジュール → EventSystem → Selectable）を通るので、
  constitution IV の「状態を直接書き換えない」を満たす。
- **Alternatives considered**: `ExecuteEvents.Execute` で直接クリック → 入力モジュールを通らないため E2E として不十分。
- **前提**: Player Settings の Active Input Handling を「Input System Package」または「Both」にする
  （unity-cli の `setup` が Both に設定する。未導入なら Editor ツールで設定）。

## R3. 乱数と再現性

- **Decision**: `IRandom`（`Next(int maxExclusive)`）を注入。製品は時刻シード、テストは固定シード。
  シャッフルは Fisher–Yates。最初の手番もこの乱数で決める。CPU の記憶判定・入札のゆらぎも同じ仕組み。
- **Rationale**: テストで盤面・CPU の行動を完全に再現でき、200 試合の強さ比較（SC-004）も決定的になる。

## R4. CPU の初期パラメータ

| 強さ | 記憶確率 | 1枚目 | 入札 | 2枚目 |
|---|---|---|---|---|
| よわい | 0.40 | ランダム | 0〜min(3, 所持) の一様ランダム | 記憶にあればその位置、なければランダム |
| ふつう | 0.70 | 未記憶のカードを優先 | 相方を記憶: min(所持, 4 + rand(0..2))、未記憶: rand(0..1) | 同上 |
| つよい | 0.95 | 未記憶のカードを優先 | 期待値: `p × 10 − (手番の人以外なら相手に渡る分の補正)` を基に、所持以内で最大の整数。相方を記憶していれば p=1 | 同上 |

- `p`（つよい、未記憶時）= 1 / (1枚目以外の裏向きカードのうち、記憶上ほかの絵柄と分かっているものを除いた枚数)。
- 「つよい」の入札上限: 自分が手番なら `floor(p×10)`（支払いは銀行へ消えるので相手は得をしない）、
  手番でないなら `floor(p×10 / 2)`（支払いが手番の人に渡るので差は2倍開く）。最低 0。
- **Rationale**: 単純な式で強さの差を作り、SC-004（つよい vs よわい 70%、ふつう vs よわい 55%）を
  EditMode のシミュレーションテストで検証して調整する。
- 記憶は「位置 → 絵柄」。ペアが取られた位置は全 CPU の記憶から消す。

### R4 実装と調整の結果（2026-12-01, T048〜T049）

- 「つよい」の入札上限を当初案（手番: V、手番以外: V/2）から **手番: V×0.5、手番以外: V×0.4** に変更した。
  当初案では、相方を覚えているとき手番で全チップ（10）を入札して銀行に捨ててしまい、ペアの価値（10点）と相殺されるため。
- 「つよい」の1枚目は、両方の位置を覚えている組があればその1枚を選ぶ（確実にペアを取りに行く）ようにした。
- 「よわい」は 1枚目を完全にランダム、入札は 0〜3 の一様ランダム（記憶を使わない）。
- SC-004 は固定シード 200 試合のシミュレーション（`CpuStrengthSimulationTests`）で合格。
  SC-005 は CPU 4 人 1,000 試合で停止・違反 0 を確認。

## R5. 進行制御とポーズ

- **Decision**: `MatchController` が `PausableClock`（自前の経過時間。ポーズ中は進めない）で CPU の待ち時間
  （0.5〜1.5 秒 × `TimeScale`）と演出を管理する。`Time.timeScale` は使わない（UI 演出も止めるため自前で統一）。
- **Rationale**: ポーズ中に CPU と演出が確実に止まり（FR-034）、テストでは `TimeScale` だけを縮められる。

## R6. 効果音の生成

- **Decision**: `AudioClip.Create` に PCM を書き込む `SfxSynth`。種類: 反転（短いクリック）、公開（上昇音）、
  チップ（金属的な短音）、ペア獲得（和音）、失敗（下降音）、決定（ピッ）。44.1kHz モノラル、0.05〜0.6 秒。
- **Rationale**: 外部素材なし（FR-039）。EditMode でサンプル長・振幅範囲をテストできる。

## R7. 絵柄の生成

- **Decision**: ユーザーの要望（2026-12-01）により、絵柄は**銀行にちなんだ図柄**にする。
  `SymbolSpriteFactory` が 128×128 のテクスチャに 6 図柄（硬貨〔中央に穴のある五円玉風〕・金の延べ棒・お金の袋・
  金庫・銀行の建物・紙幣）を 2 色（金・紺）で描き、12 種のスプライトを作る。図柄には濃い輪郭線を付ける。
  色覚の違いに配慮し、紺は縞模様にして色以外でも区別できるようにする。
  裏面はお札のような緑の波線の地紋に、銀行の建物の紋章（輪で囲む）を入れる。
- **Rationale**: 外部素材なしで、人数最大の 12 ペアをちょうどまかなえる。

## R8. カバレッジ戦略

- Core/Ai は EditMode で分岐網羅に近い密度でテストする（目標 95% 以上）。
- App は E2E（PlayMode）と、生成系（絵柄・効果音・レイアウト計算）の EditMode テストで網羅する。
- `scripts/run-tests.ps1` の既定フィルタ `+CardGame.*` から `*.Tests*` を除外。それ以外の除外はしない。
