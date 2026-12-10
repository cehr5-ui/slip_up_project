using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlipUp
{
    internal static class UiStyle
    {
        internal static readonly Color Play = new Color(0.16f, 0.74f, 0.52f, 1f);
        internal static readonly Color Skin = new Color(0.35f, 0.48f, 0.82f, 1f);
        internal static readonly Color Again = new Color(0.96f, 0.58f, 0.2f, 1f);
        internal static readonly Color Menu = new Color(0.24f, 0.4f, 0.7f, 1f);
        internal static readonly Color Panel = new Color(0.05f, 0.07f, 0.12f, 1f);
        internal static readonly Color Seed = new Color(0.72f, 0.9f, 1f, 1f);
        internal static readonly Color Lives = new Color(1f, 0.45f, 0.5f, 1f);
        internal static readonly Color Label = new Color(0.95f, 0.97f, 1f, 1f);
        internal static readonly Color Muted = new Color(0.82f, 0.86f, 0.92f, 0.92f);
        internal static readonly Color Field = new Color(0.12f, 0.16f, 0.24f, 0.92f);
        internal static readonly Color Easy = new Color(0.22f, 0.78f, 0.48f, 1f);
        internal static readonly Color Medium = new Color(0.96f, 0.72f, 0.22f, 1f);
        internal static readonly Color Hard = new Color(0.9f, 0.32f, 0.36f, 1f);
        internal static readonly Color Gold = new Color(1f, 0.84f, 0.28f, 1f);
        internal static readonly Color Silver = new Color(0.78f, 0.82f, 0.88f, 1f);
        internal static readonly Color Bronze = new Color(0.9f, 0.58f, 0.32f, 1f);

        private static Texture2D _fillTexture;
        private static Sprite _fillSprite;

        private static Sprite FillSprite
        {
            get
            {
                if (_fillSprite == null)
                {
                    _fillTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    _fillTexture.hideFlags = HideFlags.HideAndDontSave;
                    _fillTexture.wrapMode = TextureWrapMode.Clamp;
                    _fillTexture.filterMode = FilterMode.Point;
                    _fillTexture.SetPixel(0, 0, Color.white);
                    _fillTexture.SetPixel(1, 0, Color.white);
                    _fillTexture.SetPixel(0, 1, Color.white);
                    _fillTexture.SetPixel(1, 1, Color.white);
                    _fillTexture.Apply();
                    _fillSprite = Sprite.Create(
                        _fillTexture,
                        new Rect(0f, 0f, 2f, 2f),
                        new Vector2(0.5f, 0.5f),
                        2f);
                    _fillSprite.hideFlags = HideFlags.HideAndDontSave;
                    _fillSprite.name = "UiFill";
                }

                return _fillSprite;
            }
        }

        internal static void StyleButton(Button button, Color color)
        {
            if (button == null)
            {
                return;
            }

            Image image = button.targetGraphic as Image;

            if (image != null)
            {
                image.color = color;
            }

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.45f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            StyleLabel(label, Color.white, 36f, FontStyles.Bold);
        }

        internal static void StylePanel(Image image)
        {
            if (image == null)
            {
                return;
            }

            ApplyFill(image);
            image.color = Panel;
        }

        internal static void StyleField(Image image)
        {
            if (image == null)
            {
                return;
            }

            ApplyFill(image);
            image.color = Field;
        }

        private static void ApplyFill(Image image)
        {
            image.sprite = FillSprite;
            image.type = Image.Type.Simple;
            image.SetAllDirty();
        }

        internal static void StyleLabel(TextMeshProUGUI label, Color color, float size, FontStyles style, bool wrap = false)
        {
            if (label == null)
            {
                return;
            }

            label.color = color;
            label.fontSize = size;
            label.fontStyle = style;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            AddShadow(label);
        }

        internal static void AddShadow(TextMeshProUGUI label)
        {
            if (label == null)
            {
                return;
            }

            Shadow shadow = label.GetComponent<Shadow>();

            if (shadow == null)
            {
                shadow = label.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }
}
