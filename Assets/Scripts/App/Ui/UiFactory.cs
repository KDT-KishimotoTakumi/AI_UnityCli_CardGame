using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CardGame.App.Ui
{
    /// <summary>配色。</summary>
    public static class Palette
    {
        public static readonly Color Background = new Color(0.08f, 0.27f, 0.20f);
        public static readonly Color Panel = new Color(0f, 0f, 0f, 0.35f);
        public static readonly Color PanelSolid = new Color(0.10f, 0.14f, 0.18f, 0.97f);
        public static readonly Color Button = new Color(0.96f, 0.93f, 0.85f);
        public static readonly Color ButtonText = new Color(0.15f, 0.12f, 0.10f);
        public static readonly Color Text = new Color(0.97f, 0.96f, 0.92f);
        public static readonly Color Accent = new Color(1.00f, 0.80f, 0.25f);
        public static readonly Color Dim = new Color(0.7f, 0.7f, 0.7f);
    }

    /// <summary>OS の日本語フォント（外部フォントを同梱しない）。</summary>
    public static class JapaneseFont
    {
        private static Font _font;

        public static Font Get()
        {
            if (_font == null)
            {
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo", "MS Gothic", "Arial" }, 32);
            }
            return _font;
        }
    }

    /// <summary>uGUI の要素をコードで組み立てる。座標は 1920×1080 基準（中央が原点）。</summary>
    public static class UiFactory
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920, 1080);

        public static Canvas CreateCanvas(Transform parent)
        {
            var go = new GameObject(UiNames.Canvas, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas;
        }

        public static EventSystem CreateEventSystem(Transform parent)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(parent, false);
            return go.GetComponent<EventSystem>();
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>親いっぱいに広がるパネル。</summary>
        public static RectTransform FullPanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return rt;
        }

        public static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var rt = Rect(name, parent, position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return rt;
        }

        public static Text Label(string name, Transform parent, string text, int fontSize, Vector2 position, Vector2 size,
            TextAnchor alignment = TextAnchor.MiddleCenter, Color? color = null)
        {
            var rt = Rect(name, parent, position, size);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = JapaneseFont.Get();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color ?? Palette.Text;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Button Button(string name, Transform parent, string text, Vector2 position, Vector2 size, Action onClick, int fontSize = 36)
        {
            var rt = Panel(name, parent, position, size, Palette.Button);
            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.7f);
            colors.selectedColor = Palette.Accent;
            colors.pressedColor = new Color(0.85f, 0.75f, 0.5f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            Label("Text", rt, text, fontSize, Vector2.zero, size, TextAnchor.MiddleCenter, Palette.ButtonText);
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }
            return button;
        }

        public static void SetButtonText(Button button, string text)
        {
            button.GetComponentInChildren<Text>(true).text = text;
        }

        public static InputField InputField(string name, Transform parent, string initial, Vector2 position, Vector2 size)
        {
            var rt = Panel(name, parent, position, size, Color.white);
            var text = Label("Text", rt, initial, 30, Vector2.zero, size - new Vector2(20, 0), TextAnchor.MiddleLeft, Palette.ButtonText);
            text.supportRichText = false;
            var field = rt.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.characterLimit = 10;
            field.text = initial;
            return field;
        }

        /// <summary>選択の移動を左右だけにする（↑↓を別の用途に使うパネル用）。</summary>
        public static void HorizontalOnly(Selectable selectable)
        {
            selectable.navigation = new Navigation { mode = Navigation.Mode.Horizontal };
        }

        /// <summary>選択の移動を上下だけにする（オーバーレイのメニュー用）。</summary>
        public static void VerticalOnly(Selectable selectable)
        {
            selectable.navigation = new Navigation { mode = Navigation.Mode.Vertical };
        }
    }
}
