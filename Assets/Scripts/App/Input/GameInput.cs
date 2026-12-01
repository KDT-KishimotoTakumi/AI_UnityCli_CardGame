using System;
using UnityEngine.InputSystem;

namespace CardGame.App.Input
{
    /// <summary>
    /// UI のナビゲーション以外に使うキー操作（Esc・入札額の ↑↓・フルスクリーン切替）。
    /// カードやボタンの選択と決定は InputSystemUIInputModule（矢印キー・Enter・マウス）が扱う。
    /// </summary>
    public sealed class GameInput : IDisposable
    {
        public InputAction Pause { get; }
        public InputAction BidUp { get; }
        public InputAction BidDown { get; }
        public InputAction Fullscreen { get; }

        public GameInput()
        {
            Pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            BidUp = new InputAction("BidUp", InputActionType.Button, "<Keyboard>/upArrow");
            BidDown = new InputAction("BidDown", InputActionType.Button, "<Keyboard>/downArrow");
            Fullscreen = new InputAction("Fullscreen", InputActionType.Button, "<Keyboard>/f11");
            Pause.Enable();
            BidUp.Enable();
            BidDown.Enable();
            Fullscreen.Enable();
        }

        public void Dispose()
        {
            foreach (var action in new[] { Pause, BidUp, BidDown, Fullscreen })
            {
                action.Disable();
                action.Dispose();
            }
        }
    }
}
