using System;
using System.Collections.Generic;
using System.Linq;
using CardGame.App.Ui;
using CardGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame.App.Screens
{
    /// <summary>
    /// 席の設定画面（FR-018, FR-019）。人数・人間/CPU・強さ・名前を決める。
    /// 設定はアプリ起動中は保持し、次に開いたときの初期値にする。
    /// </summary>
    public sealed class SetupScreen
    {
        private sealed class SeatRow
        {
            public GameObject Root;
            public Button Kind;
            public Button Difficulty;
            public InputField Name;
        }

        private readonly PlayerKind[] _kinds = { PlayerKind.Human, PlayerKind.Cpu, PlayerKind.Cpu, PlayerKind.Cpu };
        private readonly CpuDifficulty[] _difficulties = Enumerable.Repeat(CpuDifficulty.Normal, BoardLayout.MaxPlayers).ToArray();
        private readonly List<SeatRow> _rows = new List<SeatRow>();
        private readonly Dictionary<int, Button> _countButtons = new Dictionary<int, Button>();

        public GameObject Root { get; }
        public Button Begin { get; }
        public Button Back { get; }
        public int PlayerCount { get; private set; } = BoardLayout.MinPlayers;

        public SetupScreen(Transform canvas, Action<MatchConfig> onBegin, Action onBack)
        {
            Root = UiFactory.FullPanel(UiNames.ScreenSetup, canvas, Palette.Background).gameObject;
            UiFactory.Label("Title", Root.transform, "席の設定", 64, new Vector2(0, 460), new Vector2(1000, 100), TextAnchor.MiddleCenter, Palette.Accent);

            UiFactory.Label("CountCaption", Root.transform, "人数", 40, new Vector2(-560, 330), new Vector2(200, 80));
            for (var n = BoardLayout.MinPlayers; n <= BoardLayout.MaxPlayers; n++)
            {
                var count = n;
                _countButtons[n] = UiFactory.Button(UiNames.PlayerCount(n), Root.transform, $"{n}人", new Vector2(-330 + (n - 2) * 230, 330), new Vector2(200, 90), () => SetPlayerCount(count), 40);
            }

            for (var s = 0; s < BoardLayout.MaxPlayers; s++)
            {
                var seat = s;
                var y = 170 - s * 140;
                var root = UiFactory.Panel(UiNames.Seat(s + 1), Root.transform, new Vector2(0, y), new Vector2(1400, 120), Palette.Panel);
                UiFactory.Label("Caption", root, $"席{s + 1}", 40, new Vector2(-600, 0), new Vector2(160, 100));
                var row = new SeatRow
                {
                    Root = root.gameObject,
                    Kind = UiFactory.Button(UiNames.SeatKind(s + 1), root, "", new Vector2(-380, 0), new Vector2(220, 90), () => ToggleKind(seat), 38),
                    Difficulty = UiFactory.Button(UiNames.SeatDifficulty(s + 1), root, "", new Vector2(-130, 0), new Vector2(220, 90), () => CycleDifficulty(seat), 38),
                    Name = UiFactory.InputField(UiNames.SeatName(s + 1), root, SeatConfig.DefaultName(s), new Vector2(330, 0), new Vector2(560, 90)),
                };
                _rows.Add(row);
            }

            Begin = UiFactory.Button(UiNames.ButtonBegin, Root.transform, "開始", new Vector2(220, -420), new Vector2(380, 110), () => onBegin(BuildConfig()), 48);
            Back = UiFactory.Button(UiNames.ButtonBack, Root.transform, "戻る", new Vector2(-220, -420), new Vector2(380, 110), onBack, 44);
            SetPlayerCount(PlayerCount);
            Root.SetActive(false);
        }

        public void OnShown()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(Begin.gameObject);
            }
        }

        public void SetPlayerCount(int count)
        {
            PlayerCount = Mathf.Clamp(count, BoardLayout.MinPlayers, BoardLayout.MaxPlayers);
            foreach (var pair in _countButtons)
            {
                pair.Value.GetComponent<Image>().color = pair.Key == PlayerCount ? Palette.Accent : Palette.Button;
            }
            Refresh();
        }

        public MatchConfig BuildConfig()
        {
            var seats = Enumerable.Range(0, PlayerCount)
                .Select(s => new SeatConfig(s, _rows[s].Name.text, _kinds[s], _difficulties[s]))
                .ToList();
            return new MatchConfig(seats);
        }

        private void ToggleKind(int seat)
        {
            _kinds[seat] = _kinds[seat] == PlayerKind.Human ? PlayerKind.Cpu : PlayerKind.Human;
            Refresh();
        }

        private void CycleDifficulty(int seat)
        {
            _difficulties[seat] = (CpuDifficulty)(((int)_difficulties[seat] + 1) % 3);
            Refresh();
        }

        private void Refresh()
        {
            for (var s = 0; s < _rows.Count; s++)
            {
                var row = _rows[s];
                row.Root.SetActive(s < PlayerCount);
                UiFactory.SetButtonText(row.Kind, _kinds[s] == PlayerKind.Human ? "人間" : "CPU");
                row.Difficulty.gameObject.SetActive(_kinds[s] == PlayerKind.Cpu);
                UiFactory.SetButtonText(row.Difficulty, Labels.Difficulty(_difficulties[s]));
            }
        }
    }
}
