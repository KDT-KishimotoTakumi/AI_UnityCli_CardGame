using System;
using CardGame.App.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Screens
{
    /// <summary>タイトル画面: ゲーム名、「はじめる」「終了」。</summary>
    public sealed class TitleScreen
    {
        public const string GameTitle = "めくりオークション";

        public GameObject Root { get; }
        public Button Start { get; }
        public Button Tutorial { get; }
        public Button Quit { get; }

        public TitleScreen(Transform canvas, Action onStart, Action onTutorial, Action onQuit)
        {
            Root = UiFactory.FullPanel(UiNames.ScreenTitle, canvas, Palette.Background).gameObject;
            UiFactory.Label("Title.Logo", Root.transform, GameTitle, 130, new Vector2(0, 260), new Vector2(1600, 200), TextAnchor.MiddleCenter, Palette.Accent);
            UiFactory.Label("Title.Tagline", Root.transform, "覚えている自信を、チップで競り落とせ。", 44, new Vector2(0, 110), new Vector2(1600, 80));
            Start = UiFactory.Button(UiNames.ButtonStart, Root.transform, "はじめる", new Vector2(0, -70), new Vector2(460, 120), onStart, 52);
            Tutorial = UiFactory.Button(UiNames.ButtonTutorial, Root.transform, "あそびかた", new Vector2(0, -215), new Vector2(460, 100), onTutorial, 44);
            Quit = UiFactory.Button(UiNames.ButtonQuit, Root.transform, "終了", new Vector2(0, -345), new Vector2(460, 100), onQuit, 44);
            UiFactory.VerticalOnly(Start);
            UiFactory.VerticalOnly(Tutorial);
            UiFactory.VerticalOnly(Quit);
        }

        public void OnShown()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(Start.gameObject);
            }
        }
    }
}
