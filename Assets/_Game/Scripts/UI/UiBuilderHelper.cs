using System;
using UnityEngine;
using UnityEngine.UI;

namespace JamOut.UI
{
    public static class UiBuilderHelper
    {
        private static Font _defaultFont;

        public static Font GetDefaultFont()
        {
            if (_defaultFont != null) return _defaultFont;
            _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_defaultFont == null)
            {
                _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return _defaultFont;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Text txt = go.GetComponent<Text>();
            txt.font = GetDefaultFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.fontStyle = FontStyle.Bold;
            txt.raycastTarget = false;
            return txt;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, int fontSize, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Action onClick)
        {
            RectTransform rt = CreatePanel(parent, name, bgColor, anchorMin, anchorMax, offsetMin, offsetMax);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();

            Text txt = CreateText(rt, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = fontSize;

            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }
            return btn;
        }

        public static InputField CreateInputField(Transform parent, string name, string placeholderText, int fontSize, int characterLimit, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = CreatePanel(parent, name, bgColor, anchorMin, anchorMax, offsetMin, offsetMax);
            InputField field = rt.gameObject.AddComponent<InputField>();
            field.characterLimit = characterLimit;

            Text placeholder = CreateText(rt, "Placeholder", placeholderText, fontSize, new Color(textColor.r, textColor.g, textColor.b, 0.45f), TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
            Text textComp = CreateText(rt, "Text", "", fontSize, textColor, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
            textComp.supportRichText = false;

            field.placeholder = placeholder;
            field.textComponent = textComp;
            return field;
        }
    }
}
