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

        public static RectTransform CreateBorderedCard(Transform parent, string name, Color borderColor, Color fillColor, Vector2 anchorMin, Vector2 anchorMax, float borderPx = 8f)
        {
            // Outer colorful card frame named `name` (e.g. "Card") so existing child paths `Card/NextBtn` remain identical
            RectTransform frame = CreatePanel(parent, name, borderColor, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            RectTransform inner = CreatePanel(frame, "InnerBg", fillColor, Vector2.zero, Vector2.one, new Vector2(borderPx, borderPx), new Vector2(-borderPx, -borderPx));
            inner.GetComponent<Image>().raycastTarget = false;
            return frame;
        }

        public static RectTransform CreateRainbowBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform bar = CreatePanel(parent, name, new Color(0f, 0f, 0f, 0f), anchorMin, anchorMax, offsetMin, offsetMax);
            Image barImg = bar.GetComponent<Image>();
            barImg.raycastTarget = false;

            Color[] stripeColors = JamOut.Core.Constants.RainbowAccentColors;
            float slice = 1f / stripeColors.Length;
            for (int i = 0; i < stripeColors.Length; i++)
            {
                RectTransform seg = CreatePanel(
                    bar, $"Stripe_{i}", stripeColors[i],
                    new Vector2(i * slice, 0f), new Vector2((i + 1) * slice, 1f),
                    Vector2.zero, Vector2.zero);
                seg.GetComponent<Image>().raycastTarget = false;
            }
            return bar;
        }

        public static RectTransform CreateSpriteImage(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool addOutline = true)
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

            if (addOutline)
            {
                Outline ol = go.AddComponent<Outline>();
                ol.effectColor = new Color(0.08f, 0.12f, 0.25f, 0.55f);
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, int fontSize, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Action onClick)
        {
            RectTransform rt = CreatePanel(parent, name, bgColor, anchorMin, anchorMax, offsetMin, offsetMax);
            Outline border = rt.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(1f, 1f, 1f, 0.85f);
            border.effectDistance = new Vector2(3f, -3f);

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
            Outline border = rt.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.45f, 0.85f, 1f, 0.9f);
            border.effectDistance = new Vector2(3f, -3f);

            InputField field = rt.gameObject.AddComponent<InputField>();
            field.characterLimit = characterLimit;

            Text placeholder = CreateText(rt, "Placeholder", placeholderText, fontSize, new Color(textColor.r, textColor.g, textColor.b, 0.55f), TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f), false);
            Text textComp = CreateText(rt, "Text", "", fontSize, textColor, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f), false);
            textComp.supportRichText = false;

            field.placeholder = placeholder;
            field.textComponent = textComp;
            return field;
        }
    }
}
