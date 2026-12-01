using System;
using System.Collections.Generic;
using CardGame.App.Presentation;
using CardGame.App.Ui;
using CardGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Play
{
    /// <summary>カード1枚の表示。表・裏・非表示を切り替える。</summary>
    public sealed class CardView
    {
        public int Index { get; }
        public Button Button { get; }
        public Image Image { get; }
        public RectTransform Rect => (RectTransform)Button.transform;
        public bool ShowingFace { get; private set; }
        public bool Visible => Button.gameObject.activeSelf;

        public CardView(int index, Button button)
        {
            Index = index;
            Button = button;
            Image = button.GetComponent<Image>();
        }

        public void ShowFace(Sprite face)
        {
            Image.sprite = face;
            Image.color = Color.white;
            ShowingFace = true;
            Button.gameObject.SetActive(true);
        }

        public void ShowBack(Sprite back)
        {
            Image.sprite = back;
            Image.color = Color.white;
            ShowingFace = false;
            Button.gameObject.SetActive(true);
        }

        public void Hide()
        {
            ShowingFace = false;
            Button.gameObject.SetActive(false);
        }
    }

    /// <summary>席ごとの名前・チップ・ペア数・手番の表示。</summary>
    public sealed class SeatPanel
    {
        public Text Name { get; }
        public Text Chips { get; }
        public Text Pairs { get; }
        public GameObject TurnMarker { get; }

        public SeatPanel(Transform parent, int seatNumber, Vector2 position)
        {
            var size = new Vector2(330, 170);
            var root = UiFactory.Panel(UiNames.SeatPanel(seatNumber), parent, position, size, Palette.Panel);
            var marker = UiFactory.Panel(UiNames.SeatTurnMarker(seatNumber), root, new Vector2(-155, 0), new Vector2(14, 160), Palette.Accent);
            TurnMarker = marker.gameObject;
            Name = UiFactory.Label(UiNames.SeatPanelName(seatNumber), root, "", 32, new Vector2(10, 45), new Vector2(290, 60), TextAnchor.MiddleLeft);
            Name.resizeTextForBestFit = true; // 「プレイヤー2（CPU・つよい）」も枠に収める
            Name.resizeTextMinSize = 16;
            Name.resizeTextMaxSize = 32;
            UiFactory.Label("ChipsCaption", root, "チップ", 26, new Vector2(-70, -15), new Vector2(120, 40), TextAnchor.MiddleLeft, Palette.Dim);
            Chips = UiFactory.Label(UiNames.SeatChips(seatNumber), root, "0", 40, new Vector2(-70, -55), new Vector2(120, 50), TextAnchor.MiddleLeft);
            UiFactory.Label("PairsCaption", root, "ペア", 26, new Vector2(80, -15), new Vector2(120, 40), TextAnchor.MiddleLeft, Palette.Dim);
            Pairs = UiFactory.Label(UiNames.SeatPairs(seatNumber), root, "0", 40, new Vector2(80, -55), new Vector2(120, 50), TextAnchor.MiddleLeft);
        }
    }

    /// <summary>対戦画面。ルールの判断は持たず、MatchController の指示で表示を変える。</summary>
    public sealed class MatchScreen
    {
        /// <summary>金庫パネルの位置（チップ移動の演出で「金庫」側の始点・終点）。</summary>
        public static readonly Vector2 BankAnchor = new Vector2(-770, -440);
        public static readonly Vector2 BoardCenter = new Vector2(10, -40);
        public static readonly Vector2 BoardArea = new Vector2(1160, 880);

        private readonly SymbolSpriteFactory _sprites;
        private readonly List<CardView> _cards = new List<CardView>();
        private readonly List<SeatPanel> _seats = new List<SeatPanel>();
        private readonly List<Text> _revealBids = new List<Text>();
        private RectTransform _board;
        private Text _bidTitle;
        private Text _bidAmountText;
        private Text _revealWinner;
        private readonly Text _vault;
        private readonly Text _history;

        public const int HistoryLength = 5;

        public GameObject Root { get; }
        public Text PhaseLabel { get; }
        public GameObject BidPanel { get; }
        public Button BidPlus { get; }
        public Button BidMinus { get; }
        public Button BidConfirm { get; }
        public GameObject RevealPanel { get; }
        public int BidAmount { get; private set; }
        public int BidMax { get; private set; }
        public IReadOnlyList<CardView> Cards => _cards;

        public event Action<int> CardClicked;
        public event Action BidConfirmed;

        public MatchScreen(Transform canvas, SymbolSpriteFactory sprites)
        {
            _sprites = sprites;
            Root = UiFactory.FullPanel(UiNames.ScreenMatch, canvas, Palette.Background).gameObject;
            PhaseLabel = UiFactory.Label(UiNames.LabelPhase, Root.transform, "", 40, new Vector2(0, 490), new Vector2(1800, 70));

            // 入札パネル（右下）
            var bid = UiFactory.Panel(UiNames.PanelBid, Root.transform, new Vector2(775, -330), new Vector2(330, 330), Palette.PanelSolid);
            BidPanel = bid.gameObject;
            _bidTitle = UiFactory.Label(UiNames.PanelBidTitle, bid, "", 28, new Vector2(0, 120), new Vector2(310, 70));
            _bidAmountText = UiFactory.Label(UiNames.PanelBidAmount, bid, "0", 72, new Vector2(0, 30), new Vector2(140, 90));
            BidMinus = UiFactory.Button(UiNames.ButtonBidMinus, bid, "－", new Vector2(-110, 30), new Vector2(80, 80), () => AdjustBid(-1), 48);
            BidPlus = UiFactory.Button(UiNames.ButtonBidPlus, bid, "＋", new Vector2(110, 30), new Vector2(80, 80), () => AdjustBid(1), 48);
            BidConfirm = UiFactory.Button(UiNames.ButtonBidConfirm, bid, "入札する", new Vector2(0, -100), new Vector2(280, 90), () => BidConfirmed?.Invoke());
            UiFactory.HorizontalOnly(BidMinus);
            UiFactory.HorizontalOnly(BidPlus);
            UiFactory.HorizontalOnly(BidConfirm);
            BidPanel.SetActive(false);

            // 入札結果（右上）
            var reveal = UiFactory.Panel(UiNames.PanelReveal, Root.transform, new Vector2(775, 290), new Vector2(330, 320), Palette.PanelSolid);
            RevealPanel = reveal.gameObject;
            UiFactory.Label("Title", reveal, "入札結果", 30, new Vector2(0, 130), new Vector2(300, 50), TextAnchor.MiddleCenter, Palette.Accent);
            for (var n = 1; n <= BoardLayout.MaxPlayers; n++)
            {
                _revealBids.Add(UiFactory.Label(UiNames.RevealBid(n), reveal, "", 26, new Vector2(0, 130 - n * 48), new Vector2(300, 46), TextAnchor.MiddleLeft));
            }
            _revealWinner = UiFactory.Label(UiNames.RevealWinner, reveal, "", 26, new Vector2(0, -122), new Vector2(310, 70));
            RevealPanel.SetActive(false);

            // 入札の履歴（右中段）
            var history = UiFactory.Panel(UiNames.PanelHistory, Root.transform, new Vector2(775, -25), new Vector2(330, 270), Palette.Panel);
            UiFactory.Label("Title", history, "入札の履歴", 26, new Vector2(0, 110), new Vector2(300, 40), TextAnchor.MiddleCenter, Palette.Accent);
            _history = UiFactory.Label(UiNames.LabelHistory, history, "まだありません", 20, new Vector2(0, -20), new Vector2(310, 220), TextAnchor.UpperLeft);

            // 金庫（左下）
            var vault = UiFactory.Panel(UiNames.PanelVault, Root.transform, BankAnchor, new Vector2(330, 110), Palette.PanelSolid);
            UiFactory.Label("Caption", vault, "金庫", 30, new Vector2(-95, 0), new Vector2(120, 100), TextAnchor.MiddleCenter, Palette.Accent);
            _vault = UiFactory.Label(UiNames.LabelVault, vault, "0", 52, new Vector2(30, 0), new Vector2(130, 100), TextAnchor.MiddleRight, Palette.Accent);
            UiFactory.Label("Unit", vault, "枚", 30, new Vector2(138, -8), new Vector2(44, 60), TextAnchor.MiddleLeft);
        }

        /// <summary>試合に合わせて盤面と席を作り直す。</summary>
        public void Build(IMatchView view)
        {
            if (_board != null)
            {
                UnityEngine.Object.Destroy(_board.gameObject);
            }
            // 演出の途中で止めた試合のチップの駒を片付ける（reviewer 重大 2）
            for (var i = Root.transform.childCount - 1; i >= 0; i--)
            {
                var child = Root.transform.GetChild(i);
                if (child.name == "ChipToken" || child.name == "InterestToken")
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
            foreach (var seat in _seats)
            {
                UnityEngine.Object.Destroy(seat.Name.transform.parent.gameObject);
            }
            _cards.Clear();
            _seats.Clear();

            _board = UiFactory.Rect("Board", Root.transform, BoardCenter, BoardArea);
            var grid = BoardGrid.Compute(BoardArea, view.Rows, view.Columns);
            for (var i = 0; i < view.CardCount; i++)
            {
                var index = i;
                var button = UiFactory.Button(UiNames.Card(i), _board, "", grid.Positions[i], grid.CardSize, () => CardClicked?.Invoke(index));
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.disabledColor = Color.white; // 選べない間もカードを暗くしない
                colors.highlightedColor = new Color(1f, 0.92f, 0.6f);
                button.colors = colors;
                _cards.Add(new CardView(i, button));
            }
            for (var s = 0; s < view.PlayerCount; s++)
            {
                _seats.Add(new SeatPanel(Root.transform, s + 1, SeatPosition(s)));
            }
            Refresh(view);
            RefreshHistory(view);
        }

        /// <summary>ルール側の状態をそのまま表示に反映する。</summary>
        public void Refresh(IMatchView view)
        {
            for (var i = 0; i < _cards.Count; i++)
            {
                switch (view.GetCardState(i))
                {
                    case CardState.Taken:
                        _cards[i].Hide();
                        break;
                    case CardState.FaceUp:
                        _cards[i].ShowFace(_sprites.GetSymbol(view.GetVisibleSymbol(i).Value));
                        break;
                    default:
                        _cards[i].ShowBack(_sprites.Back);
                        break;
                }
            }
            RefreshSeats(view);
        }

        public void RefreshSeats(IMatchView view)
        {
            for (var s = 0; s < _seats.Count; s++)
            {
                _seats[s].Name.text = view.GetSeat(s).DisplayName + Labels.SeatSuffix(view.GetSeat(s));
                _seats[s].Chips.text = view.GetChips(s).ToString();
                _seats[s].Pairs.text = view.GetPairs(s).ToString();
                _seats[s].TurnMarker.SetActive(s == view.CurrentPlayer);
            }
            _vault.text = view.BankChips.ToString();
        }

        /// <summary>直近 HistoryLength ターンの入札結果を新しい順に表示する（002 FR-106）。</summary>
        public void RefreshHistory(IMatchView view)
        {
            if (view.History.Count == 0)
            {
                _history.text = "まだありません";
                return;
            }
            var lines = new List<string>();
            for (var i = view.History.Count - 1; i >= 0 && lines.Count < HistoryLength; i--)
            {
                var turn = view.History[i];
                var bids = new List<string>();
                for (var s = 0; s < turn.Bids.Count; s++)
                {
                    var mark = s == turn.Winner ? "★" : "";
                    bids.Add($"{mark}{view.GetSeat(s).DisplayName} {turn.Bids[s]}");
                }
                var result = turn.Matched == true ? "成立" : "はずれ";
                var jackpot = turn.Jackpot > 0 ? $"（金庫 +{turn.Jackpot}）" : "";
                lines.Add($"#{turn.Number} {string.Join(" / ", bids)}  {result}{jackpot}");
            }
            _history.text = string.Join("\n", lines);
        }

        /// <summary>席パネルの位置（チップ移動の演出の始点・終点）。</summary>
        public Vector2 SeatAnchor(int seat) => SeatPosition(seat);

        private static Vector2 SeatPosition(int seat) => new Vector2(-770, 330 - seat * 200);

        public void ShowFace(int index, int symbol) => _cards[index].ShowFace(_sprites.GetSymbol(symbol));
        public void ShowBack(int index) => _cards[index].ShowBack(_sprites.Back);
        public void HideCard(int index) => _cards[index].Hide();

        public bool IsShowingFace(int index) => _cards[index].Visible && _cards[index].ShowingFace;
        public bool IsShowingBack(int index) => _cards[index].Visible && !_cards[index].ShowingFace;
        public bool IsCardVisible(int index) => _cards[index].Visible;

        /// <summary>選べるカードだけを interactable にする（選べないカードはキー操作でも飛ばされる）。</summary>
        public void SetSelectable(Func<int, bool> selectable)
        {
            GameObject firstSelectable = null;
            foreach (var card in _cards)
            {
                var on = selectable != null && card.Visible && selectable(card.Index);
                card.Button.interactable = on;
                if (on && firstSelectable == null)
                {
                    firstSelectable = card.Button.gameObject;
                }
            }
            if (firstSelectable != null)
            {
                var current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                var keep = current != null && current.TryGetComponent<Button>(out var b) && b.interactable && _cards.Exists(c => c.Button == b);
                Select(keep ? current : firstSelectable);
            }
        }

        public void SetPhaseText(string text) => PhaseLabel.text = text;

        public void ShowBidPanel(string playerName, int chips)
        {
            BidMax = chips;
            BidAmount = 0;
            _bidTitle.text = $"{playerName}さんの入札\n（所持 {chips} 枚）";
            UpdateBidText();
            BidPanel.SetActive(true);
            Select(BidConfirm.gameObject);
        }

        public void HideBidPanel() => BidPanel.SetActive(false);

        public void AdjustBid(int delta)
        {
            BidAmount = Mathf.Clamp(BidAmount + delta, 0, BidMax);
            UpdateBidText();
        }

        /// <summary>確定できる入札額（チュートリアル用。null なら制限なし）。</summary>
        public int? RequiredBid
        {
            get => _requiredBid;
            set
            {
                _requiredBid = value;
                UpdateBidText();
            }
        }

        private int? _requiredBid;
        private readonly List<GameObject> _highlights = new List<GameObject>();

        private void UpdateBidText()
        {
            _bidAmountText.text = BidAmount.ToString();
            BidMinus.interactable = BidAmount > 0;
            BidPlus.interactable = BidAmount < BidMax;
            BidConfirm.interactable = !_requiredBid.HasValue || BidAmount == _requiredBid.Value;
        }

        /// <summary>指定したカードの後ろに光る枠を出す（チュートリアル用）。空なら消す。</summary>
        public void SetHighlights(params int[] indices)
        {
            foreach (var h in _highlights)
            {
                if (h != null)
                {
                    UnityEngine.Object.Destroy(h);
                }
            }
            _highlights.Clear();
            foreach (var index in indices)
            {
                var card = _cards[index].Rect;
                var frame = UiFactory.Panel(UiNames.TutorialHighlight(index), _board, card.anchoredPosition, card.sizeDelta + new Vector2(24, 24), Palette.Accent);
                frame.GetComponent<Image>().raycastTarget = false;
                frame.SetSiblingIndex(card.GetSiblingIndex());
                _highlights.Add(frame.gameObject);
            }
        }

        public void ShowReveal(IMatchView view)
        {
            for (var n = 0; n < _revealBids.Count; n++)
            {
                var active = n < view.PlayerCount;
                _revealBids[n].gameObject.SetActive(active);
                if (active)
                {
                    var mark = n == view.Winner ? "★ " : "　 ";
                    _revealBids[n].text = $"{mark}{view.GetSeat(n).DisplayName}: {view.RevealedBids[n]} 枚";
                }
            }
            var winner = view.GetSeat(view.Winner.Value).DisplayName;
            var to = view.PaidTo.HasValue ? view.GetSeat(view.PaidTo.Value).DisplayName + "さんへ" : "金庫へ";
            _revealWinner.text = view.Price > 0
                ? $"落札: {winner}\n{view.Price} 枚 → {to}"
                : $"落札: {winner}\n（支払いなし）";
            RevealPanel.SetActive(true);
        }

        public void HideReveal() => RevealPanel.SetActive(false);

        private static void Select(GameObject go)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(go);
            }
        }
    }
}
