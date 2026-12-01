using System;
using CardGame.App.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Screens
{
    /// <summary>
    /// 目隠し画面（FR-023, FR-024）。不透明な最前面のパネルで、次に入力する人の名前と「準備OK」だけを表示する。
    /// </summary>
    public sealed class BlindfoldScreen
    {
        private static readonly Color Cover = new Color(0.06f, 0.08f, 0.12f, 1f);

        private readonly Text _label;

        public GameObject Root { get; }
        public Button Ready { get; }

        public BlindfoldScreen(Transform canvas, Action onReady)
        {
            Root = UiFactory.FullPanel(UiNames.OverlayBlindfold, canvas, Cover).gameObject;
            _label = UiFactory.Label(UiNames.LabelBlindfold, Root.transform, "", 60, new Vector2(0, 120), new Vector2(1600, 260));
            Ready = UiFactory.Button(UiNames.ButtonReady, Root.transform, "準備OK", new Vector2(0, -160), new Vector2(420, 120), onReady, 52);
            UiFactory.VerticalOnly(Ready);
            Root.SetActive(false);
        }

        public void Show(string playerName)
        {
            _label.text = $"{playerName}さんの入札です。\n他の人は見ないでください。";
            Root.transform.SetAsLastSibling();
            Root.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(Ready.gameObject);
            }
        }

        public void Hide() => Root.SetActive(false);
    }
}
