using System;
using System.Collections;
using JamOut.Core;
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

        public static RectTransform CreatePanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool raycastTarget = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return rt;
        }

        public static RectTransform CreateRoundedPanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool glossy = true,
            bool raycastTarget = false,
            bool addShadow = true)
        {
            RectTransform rt = CreatePanel(parent, name, color, anchorMin, anchorMax, offsetMin, offsetMax, raycastTarget);
            Image img = rt.GetComponent<Image>();
            img.sprite = glossy ? ProceduralUiArt.GetGlossyCardSprite() : ProceduralUiArt.GetRoundedBoxSprite();
            img.type = Image.Type.Sliced;

            if (addShadow)
            {
                Shadow sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.05f, 0.08f, 0.24f, 0.38f);
                sh.effectDistance = new Vector2(0f, -6f);
            }
            return rt;
        }

        public static RectTransform CreateBorderedCard(
            Transform parent,
            string name,
            Color borderColor,
            Color fillColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            float borderPx = 8f)
        {
            RectTransform frame = CreateRoundedPanel(
                parent, name, borderColor,
                anchorMin, anchorMax, Vector2.zero, Vector2.zero,
                glossy: false, raycastTarget: true, addShadow: true);

            RectTransform inner = CreateRoundedPanel(
                frame, "InnerBg", fillColor,
                Vector2.zero, Vector2.one,
                new Vector2(borderPx, borderPx), new Vector2(-borderPx, -borderPx),
                glossy: true, raycastTarget: false, addShadow: false);
            inner.SetAsFirstSibling();
            return frame;
        }

        public static RectTransform CreateGradientBackdrop(
            Transform parent,
            string name,
            Color bottomColor,
            Color topColor,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            RectTransform baseLayer = CreatePanel(parent, name, topColor, anchorMin, anchorMax, Vector2.zero, Vector2.zero, true);
            Image img = baseLayer.GetComponent<Image>();
            img.sprite = ProceduralUiArt.GetVerticalGradientSprite();
            img.type = Image.Type.Simple;

            RectTransform bottomOverlay = CreatePanel(
                baseLayer, "BottomTint", new Color(bottomColor.r, bottomColor.g, bottomColor.b, 0.65f),
                Vector2.zero, new Vector2(1f, 0.62f), Vector2.zero, Vector2.zero, false);
            Image bImg = bottomOverlay.GetComponent<Image>();
            bImg.sprite = ProceduralUiArt.GetSoftGlowSprite();
            bImg.type = Image.Type.Simple;
            return baseLayer;
        }

        public static RectTransform CreateRainbowBar(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            RectTransform bar = CreatePanel(parent, name, new Color(0f, 0f, 0f, 0f), anchorMin, anchorMax, offsetMin, offsetMax, false);
            Color[] stripeColors = Constants.RainbowAccentColors;
            float slice = 1f / stripeColors.Length;
            for (int i = 0; i < stripeColors.Length; i++)
            {
                CreatePanel(
                    bar, $"Stripe_{i}", stripeColors[i],
                    new Vector2(i * slice, 0f), new Vector2((i + 1) * slice, 1f),
                    Vector2.zero, Vector2.zero, false);
            }
            return bar;
        }

        public static RectTransform CreatePillPanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool raycastTarget = false)
        {
            RectTransform rt = CreatePanel(parent, name, color, anchorMin, anchorMax, offsetMin, offsetMax, raycastTarget);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUiArt.GetPill3DSprite();
            img.type = Image.Type.Sliced;

            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.08f, 0.24f, 0.45f);
            sh.effectDistance = new Vector2(0f, -6f);
            return rt;
        }

        public static Button CreateCircleIconButton(
            Transform parent,
            string name,
            Color bgColor,
            Color iconColor,
            UiIconKind iconKind,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Action onClick)
        {
            RectTransform rt = CreatePanel(parent, name, bgColor, anchorMin, anchorMax, Vector2.zero, Vector2.zero, true);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUiArt.GetCircleSprite();
            img.type = Image.Type.Simple;
            img.preserveAspect = true;

            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.08f, 0.24f, 0.50f);
            sh.effectDistance = new Vector2(0f, -7f);

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            rt.gameObject.AddComponent<ButtonBounce>();

            CreateSpriteImage(
                rt, "Icon", ProceduralUiArt.GetIconSprite(iconKind),
                new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f),
                Vector2.zero, Vector2.zero, iconColor);

            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static RectTransform CreateSpriteImage(
            Transform parent,
            string name,
            Sprite sprite,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color? tint = null)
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
            if (tint.HasValue) img.color = tint.Value;
            return rt;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool addOutline = true)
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
                ol.effectColor = new Color(0.06f, 0.08f, 0.22f, 0.65f);
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Action onClick,
            UiIconKind? iconKind = null)
        {
            // Glossy candy pill button with bottom lip depth + soft white rim
            RectTransform rt = CreateRoundedPanel(
                parent, name, bgColor,
                anchorMin, anchorMax, offsetMin, offsetMax,
                glossy: true, raycastTarget: true, addShadow: true);

            Outline rim = rt.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(1f, 1f, 1f, 0.85f);
            rim.effectDistance = new Vector2(2.5f, -2.5f);

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            rt.gameObject.AddComponent<ButtonBounce>();

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.90f, 1f);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.72f, 0.7f);
            btn.colors = colors;

            if (iconKind.HasValue)
            {
                bool hasText = !string.IsNullOrEmpty(label);
                Color iconTint = iconKind.Value == UiIconKind.Coin ? Color.white : textColor;
                if (hasText)
                {
                    CreateSpriteImage(
                        rt, "Icon", ProceduralUiArt.GetIconSprite(iconKind.Value),
                        new Vector2(0.08f, 0.22f), new Vector2(0.28f, 0.78f),
                        Vector2.zero, Vector2.zero, iconTint);

                    Text txt = CreateText(
                        rt, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter,
                        new Vector2(0.28f, 0.04f), new Vector2(0.95f, 0.96f),
                        new Vector2(2f, 2f), new Vector2(-6f, -2f));
                    txt.resizeTextForBestFit = true;
                    txt.resizeTextMinSize = 12;
                    txt.resizeTextMaxSize = fontSize;
                }
                else
                {
                    CreateSpriteImage(
                        rt, "Icon", ProceduralUiArt.GetIconSprite(iconKind.Value),
                        new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f),
                        Vector2.zero, Vector2.zero, iconTint);
                }
            }
            else
            {
                Text txt = CreateText(
                    rt, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 12;
                txt.resizeTextMaxSize = fontSize;
            }

            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }
            return btn;
        }

        public static InputField CreateInputField(
            Transform parent,
            string name,
            string placeholderText,
            int fontSize,
            int characterLimit,
            Color bgColor,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            RectTransform rt = CreateRoundedPanel(
                parent, name, bgColor,
                anchorMin, anchorMax, offsetMin, offsetMax,
                glossy: false, raycastTarget: true, addShadow: false);

            Outline border = rt.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.45f, 0.88f, 1f, 0.95f);
            border.effectDistance = new Vector2(3f, -3f);

            InputField field = rt.gameObject.AddComponent<InputField>();
            field.characterLimit = characterLimit;

            Text placeholder = CreateText(
                rt, "Placeholder", placeholderText, fontSize,
                new Color(textColor.r, textColor.g, textColor.b, 0.55f),
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                new Vector2(18f, 4f), new Vector2(-18f, -4f), false);
            Text textComp = CreateText(
                rt, "Text", "", fontSize, textColor,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                new Vector2(18f, 4f), new Vector2(-18f, -4f), false);
            textComp.supportRichText = false;

            field.placeholder = placeholder;
            field.textComponent = textComp;
            return field;
        }

        public static IEnumerator AnimatePopupIn(RectTransform card, CanvasGroup cg = null)
        {
            if (card == null) yield break;
            float dur = 0.22f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = 1f - Mathf.Pow(1f - u, 3f) + Mathf.Sin(u * Mathf.PI) * 0.06f;
                card.localScale = Vector3.one * ease;
                if (cg != null) cg.alpha = u;
                yield return null;
            }
            card.localScale = Vector3.one;
            if (cg != null) cg.alpha = 1f;
        }
    }
}
