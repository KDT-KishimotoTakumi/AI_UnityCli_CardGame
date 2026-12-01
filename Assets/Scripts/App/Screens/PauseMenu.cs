using System;
using CardGame.App.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Screens
{
    /// <summary>ポーズメニュー（FR-034）: 再開 / やり直し / タイトルへ。</summary>
    public sealed class PauseMenu
    {
        public GameObject Root { get; }
        public Button Resume { get; }
        public Button Restart { get; }
        public Button ToTitle { get; }
        public bool IsOpen => Root.activeSelf;

        public PauseMenu(Transform canvas, Action onResume, Action onRestart, Action onToTitle)
        {
            Root = UiFactory.FullPanel(UiNames.OverlayPause, canvas, new Color(0f, 0f, 0f, 0.75f)).gameObject;
            UiFactory.Label("Title", Root.transform, "ポーズ", 80, new Vector2(0, 280), new Vector2(800, 120), TextAnchor.MiddleCenter, Palette.Accent);
            Resume = UiFactory.Button(UiNames.ButtonResume, Root.transform, "再開", new Vector2(0, 100), new Vector2(460, 110), onResume, 48);
            Restart = UiFactory.Button(UiNames.ButtonRestart, Root.transform, "やり直し", new Vector2(0, -40), new Vector2(460, 110), onRestart, 48);
            ToTitle = UiFactory.Button(UiNames.ButtonToTitle, Root.transform, "タイトルへ", new Vector2(0, -180), new Vector2(460, 110), onToTitle, 48);
            UiFactory.VerticalOnly(Resume);
            UiFactory.VerticalOnly(Restart);
            UiFactory.VerticalOnly(ToTitle);
            Root.SetActive(false);
        }

        public void Open()
        {
            Root.transform.SetAsLastSibling();
            Root.SetActive(true);
            Select(Resume.gameObject);
        }

        public void Close() => Root.SetActive(false);

        public void FocusToTitle() => Select(ToTitle.gameObject);

        private static void Select(GameObject go)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(go);
            }
        }
    }

    /// <summary>確認ダイアログ（FR-035）。</summary>
    public sealed class ConfirmDialog
    {
        private readonly Text _message;

        public GameObject Root { get; }
        public Button Yes { get; }
        public Button No { get; }
        public bool IsOpen => Root.activeSelf;

        public ConfirmDialog(Transform canvas, Action onYes, Action onNo)
        {
            Root = UiFactory.FullPanel(UiNames.OverlayConfirm, canvas, new Color(0f, 0f, 0f, 0.6f)).gameObject;
            var box = UiFactory.Panel("Box", Root.transform, Vector2.zero, new Vector2(900, 420), Palette.PanelSolid);
            _message = UiFactory.Label("Message", box, "", 44, new Vector2(0, 80), new Vector2(840, 180));
            Yes = UiFactory.Button(UiNames.ButtonYes, box, "はい", new Vector2(-180, -110), new Vector2(300, 100), onYes, 44);
            No = UiFactory.Button(UiNames.ButtonNo, box, "いいえ", new Vector2(180, -110), new Vector2(300, 100), onNo, 44);
            UiFactory.HorizontalOnly(Yes);
            UiFactory.HorizontalOnly(No);
            Root.SetActive(false);
        }

        public void Open(string message)
        {
            _message.text = message;
            Root.transform.SetAsLastSibling();
            Root.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(No.gameObject);
            }
        }

        public void Close() => Root.SetActive(false);
    }
}
