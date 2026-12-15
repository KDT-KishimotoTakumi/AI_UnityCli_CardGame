using System;
using System.Collections;
using CardGame.App.Play;
using CardGame.Core;

namespace CardGame.App.Tutorial
{
    /// <summary>
    /// 練習試合の進行（003）。通常の MatchController の上で、手順ごとに説明を出し、
    /// 説明の間は時計を止め（FR-204）、操作の手順では選べるカードと入札額を制限する（FR-205, FR-206）。
    /// </summary>
    public sealed class TutorialController
    {
        private readonly AppRoot _app;
        private readonly TutorialPanel _panel;
        private bool _next;
        private bool _done;

        /// <summary>今の手順（1 始まり）。</summary>
        public int Step { get; private set; }

        /// <summary>プレイヤーの操作（「次へ」かゲームの操作）を待っているか。</summary>
        public bool IsWaitingForPlayer { get; private set; }

        public TutorialController(AppRoot app, TutorialPanel panel)
        {
            _app = app;
            _panel = panel;
        }

        private MatchController Controller => _app.Controller;
        private IMatchView View => _app.Controller.View;

        public void OnNext() => _next = true;

        public void Stop()
        {
            _done = true;
            _panel.Hide();
        }

        public IEnumerator Run()
        {
            // 1 目的と得点
            yield return Until(() => Controller.Awaiting == MatchController.AwaitMode.FirstCard);
            yield return Info(1);
            // 2〜5 あなたの手番
            yield return Card(2, 0, () => View.FirstCard == 0);
            Controller.RequiredBid = TutorialScript.Turns[0].PlayerBid;
            yield return Bid(3, () => Controller.Awaiting == MatchController.AwaitMode.SecondCard && Controller.IsAwaitingHuman);
            yield return Info(4);
            yield return Card(5, 4, () => View.History.Count == 1);
            // 6〜8 先生の手番
            Controller.RequiredBid = TutorialScript.Turns[1].PlayerBid;
            yield return Info(6);
            yield return Bid(7, () => View.History.Count == 2);
            yield return Info(8);
            // 9〜12 高めの入札とペア
            yield return Until(() => Controller.Awaiting == MatchController.AwaitMode.FirstCard);
            yield return Card(9, 3, () => View.FirstCard == 3);
            Controller.RequiredBid = TutorialScript.Turns[2].PlayerBid;
            yield return Bid(10, () => Controller.Awaiting == MatchController.AwaitMode.SecondCard && Controller.IsAwaitingHuman);
            yield return Card(11, 7, () => View.History.Count == 3);
            yield return Info(12, resume: false);
            // 13 完了（試合は止めたまま）
            Show(13, info: true, final: true);
            IsWaitingForPlayer = true;
        }

        /// <summary>説明だけの手順: 試合を止めて「次へ」を待つ。</summary>
        private IEnumerator Info(int step, bool resume = true)
        {
            _app.Clock.Paused = true;
            Show(step, info: true, final: false);
            _next = false;
            IsWaitingForPlayer = true;
            while (!_done && !_next)
            {
                yield return null;
            }
            IsWaitingForPlayer = false;
            if (resume)
            {
                _app.Clock.Paused = false;
            }
        }

        /// <summary>カードをめくる手順: 指示したカードだけを選べるようにして光らせる。</summary>
        private IEnumerator Card(int step, int card, Func<bool> done)
        {
            Show(step, info: false, final: false);
            Controller.CardFilter = i => i == card;
            _app.Screens.Match.SetHighlights(card);
            Controller.RefreshSelectable();
            yield return Until(() => Controller.IsAwaitingHuman
                                     && (Controller.Awaiting == MatchController.AwaitMode.FirstCard || Controller.Awaiting == MatchController.AwaitMode.SecondCard));
            IsWaitingForPlayer = true;
            yield return Until(done);
            IsWaitingForPlayer = false;
            Controller.CardFilter = null;
            _app.Screens.Match.SetHighlights();
        }

        /// <summary>入札の手順: 指示した額のときだけ確定できる（RequiredBid は呼び出し側で設定済み）。</summary>
        private IEnumerator Bid(int step, Func<bool> done)
        {
            Show(step, info: false, final: false);
            yield return Until(() => Controller.IsAwaitingHuman && Controller.Awaiting == MatchController.AwaitMode.Bid);
            IsWaitingForPlayer = true;
            yield return Until(done);
            IsWaitingForPlayer = false;
            Controller.RequiredBid = null;
        }

        private void Show(int step, bool info, bool final)
        {
            Step = step;
            _panel.Show(step, TutorialScript.StepCount, TutorialScript.Messages[step - 1], info, final);
        }

        private IEnumerator Until(Func<bool> condition)
        {
            while (!_done && !condition())
            {
                yield return null;
            }
        }
    }
}
