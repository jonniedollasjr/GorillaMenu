using System;
using UnityEngine;
using UnityEngine.UI;

namespace GorillaMenu.UI
{
    internal sealed class MenuStyle : IDisposable
    {
        public static readonly Color Text = Rgb(0xFFF2FD);
        public static readonly Color Muted = Rgb(0xC4B2CA);
        public static readonly Color Warning = Rgb(0xFFBBCE);
        public static readonly Color Pink = Rgb(0xFD55BE);
        public static readonly Color Cyan = Rgb(0x73F5E8);
        public static readonly Color Purple = Rgb(0xCDA2FF);
        public static readonly Color Plate = Rgb(0x100D17);
        public static readonly Color Inset = Rgb(0x1D1523);
        public static readonly Color Rim = Rgb(0x553050);
        public static readonly Color Steel = Rgb(0x19383B);

        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private Texture2D pointerTexture;
        public Sprite Pointer { get; }

        public MenuStyle()
        {
            try
            {
                const int size = 24;
                pointerTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                pointerTexture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + 0.5f - size * 0.5f;
                        float dy = y + 0.5f - size * 0.5f;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float coverage = Mathf.Clamp01(distance - 7f) * Mathf.Clamp01(11.5f - distance);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * coverage));
                    }
                pointerTexture.SetPixels32(pixels);
                pointerTexture.Apply(false, true);
                Pointer = Sprite.Create(pointerTexture, new Rect(0, 0, size, size), Vector2.one * 0.5f);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            result.SetParent(parent, false);
            Position(result, x, y, width, height);
            return result;
        }

        public Image Block(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        public RectTransform PlateFrame(Transform parent, string name, float x, float y, float w, float h, Color edge)
        {
            const float depth = 14f;
            var frame = Rect(parent, name, x, y, w, h);
            var back = Block(frame, "Backing plate", 0, 0, w, h, Steel);
            var offset = back.transform.localPosition;
            offset.z = depth;
            back.transform.localPosition = offset;
            Block(frame, "Left wall", 0, 0, depth, h, Steel).transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Block(frame, "Right wall", w, 0, depth, h, Steel).transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Block(frame, "Top wall", 0, 0, w, depth, Steel).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Block(frame, "Bottom wall", 0, h, w, depth, Steel).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Block(frame, "Neon edge", 0, 0, w, h, edge);
            Block(frame, "Inset lip", 3, 3, w - 6, h - 6, Steel);
            Block(frame, "Face", 6, 6, w - 12, h - 12, Plate);
            return frame;
        }

        public Text Label(Transform parent, string value, float x, float y, float w, float h, int size,
            Color color, FontStyle weight = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = weight;
            text.alignment = alignment;
            text.color = color;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        public static void Position(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void Dispose()
        {
            if (Pointer != null) UnityEngine.Object.Destroy(Pointer);
            if (pointerTexture != null) UnityEngine.Object.Destroy(pointerTexture);
            pointerTexture = null;
        }
    }

    internal sealed class MenuControl
    {
        private readonly Image outline;
        private readonly Image fill;
        private readonly Color accent;
        public RectTransform Root { get; }
        public RectTransform DragArea { get; set; }
        public Text Label { get; }
        public bool Selected { get; set; }
        public Action Click { get; set; }
        public Action<float> Drag { get; set; }

        public MenuControl(MenuStyle style, Transform parent, string label, float x, float y, float w, float h, int size,
            Color? accent = null)
        {
            this.accent = accent ?? MenuStyle.Pink;
            Root = style.Rect(parent, label, x, y, w, h);
            outline = style.Block(Root, "Outline", 0, 0, w, h, this.accent);
            fill = style.Block(Root, "Surface", 2, 2, w - 4, h - 4, MenuStyle.Inset);
            Label = style.Label(Root, label, 6, 0, w - 12, h, size, MenuStyle.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private bool HasInput => Click != null || Drag != null;
        public bool IsInteractive => Root.gameObject.activeInHierarchy && HasInput;

        public void Paint(bool hovered, bool pressed, float emphasis = 1f)
        {
            float rest = Selected ? 0.18f : 0f;
            float amount = pressed ? 0.46f : hovered ? Mathf.Lerp(rest, 0.30f, emphasis) : rest;
            fill.color = Color.Lerp(MenuStyle.Inset, accent, amount);
            outline.color = !HasInput ? Color.Lerp(MenuStyle.Rim, accent, 0.58f) : accent;
            Label.color = !HasInput ? MenuStyle.Muted : Selected || (hovered && !pressed) ? accent : MenuStyle.Text;
        }

        public bool Contains(Transform canvas, Vector2 point)
        {
            if (!IsInteractive)
                return false;

            var target = Drag != null && DragArea != null ? DragArea : Root;
            return target.rect.Contains(target.InverseTransformPoint(canvas.TransformPoint(point)));
        }
    }
}
