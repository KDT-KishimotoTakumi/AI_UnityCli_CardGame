using System;
using CardGame.App.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Tutorial
{
    /// <summary>説明パネル（003 FR-203）。2 人戦で空いている左側に置く。</summary>
    public sealed class TutorialPanel
    {
        private readonly Text _step;
        private readonly Text _message;

        public GameObject Root { get; }
        public Button Next { get; }
        public Button Quit { get; }
        public Button ToTitle { get; }
        public Button Play { get; }

        public TutorialPanel(Transform parent, Action onNext, Action onQuit, Action onToTitle, Action onPlay)
        {
            var root = UiFactory.Panel(UiNames.PanelTutorial, parent, new Vector2(-770, -170), new Vector2(330, 420), Palette.PanelSolid);
            Root = root.gameObject;
            _step = UiFactory.Label(UiNames.LabelTutorialStep, root, "", 24, new Vector2(0, 182), new Vector2(310, 40), TextAnchor.MiddleCenter, Palette.Accent);
            // 自動縮小は日本語の折り返しで必要以上に小さくなるため、固定サイズで折り返す
            _message = UiFactory.Label(UiNames.LabelTutorial, root, "", 24, new Vector2(0, 15), new Vector2(310, 300), TextAnchor.UpperLeft);
            Next = UiFactory.Button(UiNames.ButtonTutorialNext, root, "次へ", new Vector2(70, -160), new Vector2(170, 70), onNext, 32);
            Quit = UiFactory.Button(UiNames.ButtonTutorialQuit, root, "やめる", new Vector2(-95, -160), new Vector2(130, 70), onQuit, 28);
            ToTitle = UiFactory.Button(UiNames.ButtonTutorialToTitle, root, "タイトルへ", new Vector2(-80, -160), new Vector2(150, 70), onToTitle, 26);
            Play = UiFactory.Button(UiNames.ButtonTutorialPlay, root, "対戦をはじめる", new Vector2(80, -160), new Vector2(150, 70), onPlay, 22);
            foreach (var b in new[] { Next, Quit, ToTitle, Play })
            {
                UiFactory.HorizontalOnly(b);
            }
            Root.SetActive(false);
        }

        /// <summary>手順を表示する。説明だけの手順では「次へ」、最後の手順では完了のボタンを出す。</summary>
        public void Show(int step, int total, string message, bool info, bool final)
        {
            Root.SetActive(true);
            Root.transform.SetAsLastSibling();
            _step.text = $"チュートリアル {step} / {total}";
            _message.text = message;
            Next.gameObject.SetActive(info && !final);
            Quit.gameObject.SetActive(!final);
            ToTitle.gameObject.SetActive(final);
            Play.gameObject.SetActive(final);
            var select = final ? ToTitle.gameObject : info ? Next.gameObject : null;
            if (select != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(select);
            }
        }

        public void Hide() => Root.SetActive(false);
    }
}
