using System;
using System.Collections.Generic;
using CardGame.App.Ui;
using CardGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Screens
{
    /// <summary>結果画面: 順位表と「もう一度」「タイトルへ」。</summary>
    public sealed class ResultScreen
    {
        private readonly List<Text> _rows = new List<Text>();

        public GameObject Root { get; }
        public Button Again { get; }
        public Button ToTitle { get; }

        public ResultScreen(Transform canvas, Action onAgain, Action onToTitle)
        {
            Root = UiFactory.FullPanel(UiNames.ScreenResult, canvas, Palette.Background).gameObject;
            UiFactory.Label("Title", Root.transform, "結果", 80, new Vector2(0, 400), new Vector2(800, 120), TextAnchor.MiddleCenter, Palette.Accent);
            for (var r = 0; r < BoardLayout.MaxPlayers; r++)
            {
                var row = UiFactory.Panel("RowBg." + r, Root.transform, new Vector2(0, 220 - r * 130), new Vector2(1300, 110), Palette.Panel);
                _rows.Add(UiFactory.Label(UiNames.ResultRow(r), row, "", 44, Vector2.zero, new Vector2(1260, 100)));
            }
            Again = UiFactory.Button(UiNames.ButtonAgain, Root.transform, "もう一度", new Vector2(-220, -400), new Vector2(380, 110), onAgain, 44);
            ToTitle = UiFactory.Button(UiNames.ButtonResultToTitle, Root.transform, "タイトルへ", new Vector2(220, -400), new Vector2(380, 110), onToTitle, 44);
            Root.SetActive(false);
        }

        public void Show(MatchResult result)
        {
            for (var r = 0; r < _rows.Count; r++)
            {
                var active = r < result.Entries.Count;
                _rows[r].transform.parent.gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }
                var e = result.Entries[r];
                var crown = e.Rank == 1 ? "★ " : "";
                _rows[r].color = e.Rank == 1 ? Palette.Accent : Palette.Text;
                _rows[r].text = $"{crown}{e.Rank}位　{e.Name}　ペア {e.Pairs}　チップ {e.Chips}　得点 {e.Score}";
            }
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(Again.gameObject);
            }
        }
    }
}
