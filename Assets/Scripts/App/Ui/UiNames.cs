namespace CardGame.App
{
    /// <summary>UI 要素の GameObject 名（contracts/ui-contract.md）。E2E と unity-cli はこの名前で要素を探す。</summary>
    public static class UiNames
    {
        public const string Canvas = "Canvas";
        public const string ScreenTitle = "Screen.Title";
        public const string ScreenSetup = "Screen.Setup";
        public const string ScreenMatch = "Screen.Match";
        public const string ScreenResult = "Screen.Result";
        public const string OverlayBlindfold = "Overlay.Blindfold";
        public const string OverlayPause = "Overlay.Pause";
        public const string OverlayConfirm = "Overlay.Confirm";

        public const string ButtonStart = "Button.Start";
        public const string ButtonQuit = "Button.Quit";
        public const string ButtonBegin = "Button.Begin";
        public const string ButtonBack = "Button.Back";

        public const string LabelPhase = "Label.Phase";
        public const string PanelBid = "Panel.Bid";
        public const string PanelBidAmount = "Panel.Bid.Amount";
        public const string PanelBidTitle = "Panel.Bid.Title";
        public const string ButtonBidPlus = "Button.BidPlus";
        public const string ButtonBidMinus = "Button.BidMinus";
        public const string ButtonBidConfirm = "Button.BidConfirm";
        public const string PanelReveal = "Panel.Reveal";
        public const string RevealWinner = "Panel.Reveal.Winner";
        public const string ButtonTutorial = "Button.Tutorial";
        public const string PanelTutorial = "Panel.Tutorial";
        public const string LabelTutorialStep = "Label.TutorialStep";
        public const string LabelTutorial = "Label.Tutorial";
        public const string ButtonTutorialNext = "Button.TutorialNext";
        public const string ButtonTutorialQuit = "Button.TutorialQuit";
        public const string ButtonTutorialToTitle = "Button.TutorialToTitle";
        public const string ButtonTutorialPlay = "Button.TutorialPlay";
        public static string TutorialHighlight(int index) => $"Tutorial.Highlight.{index}";

        public const string PanelVault = "Panel.Vault";
        public const string LabelVault = "Label.Vault";
        public const string PanelHistory = "Panel.History";
        public const string LabelHistory = "Label.History";

        public const string LabelBlindfold = "Label.Blindfold";
        public const string ButtonReady = "Button.Ready";

        public const string ButtonResume = "Button.Resume";
        public const string ButtonRestart = "Button.Restart";
        public const string ButtonToTitle = "Button.ToTitle";
        public const string ButtonYes = "Button.Yes";
        public const string ButtonNo = "Button.No";

        public const string ButtonAgain = "Button.Again";
        public const string ButtonResultToTitle = "Button.ResultToTitle";

        public static string PlayerCount(int n) => $"Toggle.PlayerCount.{n}";
        public static string Seat(int n) => $"Seat.{n}";
        public static string SeatKind(int n) => $"Seat.{n}.Kind";
        public static string SeatDifficulty(int n) => $"Seat.{n}.Difficulty";
        public static string SeatName(int n) => $"Seat.{n}.Name";

        public static string Card(int index) => $"Card.{index}";
        public static string SeatPanel(int n) => $"SeatPanel.{n}";
        public static string SeatPanelName(int n) => $"SeatPanel.{n}.Name";
        public static string SeatChips(int n) => $"SeatPanel.{n}.Chips";
        public static string SeatPairs(int n) => $"SeatPanel.{n}.Pairs";
        public static string SeatTurnMarker(int n) => $"SeatPanel.{n}.Turn";
        public static string RevealBid(int n) => $"Panel.Reveal.Bid.{n}";
        public static string ResultRow(int rankOrder) => $"Result.Row.{rankOrder}";
    }
}
