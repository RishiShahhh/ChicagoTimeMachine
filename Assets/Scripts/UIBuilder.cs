using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Builds the on-screen UI in code so the features don't need scene edits.
// Everything goes on one shared overlay canvas laid out for a 1080x1920 phone.
//
// Look: white surfaces, black ink, thin black outlines, fully rounded pill
// buttons and one orange accent for whatever is selected.
public static class UIBuilder
{
    // ---------- Colors ----------
    public static readonly Color Ink = Hex(0x111111);
    public static readonly Color Muted = Hex(0x555555);
    public static readonly Color Faint = Hex(0x8A8A85);
    public static readonly Color Line = Hex(0xE2E2DE);
    public static readonly Color Soft = Hex(0xF4F4F2);
    public static readonly Color Paper = Color.white;
    public static readonly Color Accent = Hex(0xF5821F);
    public static readonly Color AccentSoft = Hex(0xFFF4EA);
    public static readonly Color Danger = Hex(0xB42318);
    public static readonly Color Success = Hex(0x2E8B57);

    public const float OutlineWidth = 4f;   // reference pixels
    public const float CardRadius = 36f;

    public enum ButtonStyle
    {
        Secondary,   // white with a black outline
        Primary,     // solid black with white text
        Selected,    // solid orange: the chosen option
    }

    static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }

    static Transform canvas;
    static Font font;

    // A clean sans-serif from the phone: Helvetica Neue on iPhone,
    // Segoe UI on Windows, Arial if neither is there.
    public static Font Font
    {
        get
        {
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont(new[] { "Helvetica Neue", "Segoe UI", "Arial" }, 32);
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Transform Canvas
    {
        get
        {
            if (canvas != null)
                return canvas;

            GameObject canvasObject = new GameObject("AppCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvas = canvasObject.transform;
            return canvas;
        }
    }

    // An empty full-screen layer, used to keep groups of UI in a set order.
    public static RectTransform CreateLayer(string name)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(Canvas, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    // ---------- Buttons ----------

    public static Button CreateButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject buttonObject = DefaultControls.CreateButton(new DefaultControls.Resources());
        buttonObject.name = name;
        buttonObject.transform.SetParent(parent, false);
        Place((RectTransform)buttonObject.transform, anchor, position, size);

        Text label = buttonObject.GetComponentInChildren<Text>();
        label.font = Font;
        label.fontSize = fontSize;
        // Best fit stays off: it would rather wrap onto two lines than shrink.
        // FitOneLine shrinks the text instead, starting from this size.
        label.resizeTextForBestFit = false;
        label.resizeTextMaxSize = fontSize;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform labelRect = label.rectTransform;
        labelRect.offsetMin = new Vector2(24, 0);
        labelRect.offsetMax = new Vector2(-24, 0);

        Image fill = buttonObject.GetComponent<Image>();
        Rounded(fill, size.y / 2f, false);

        // The outline sits on top of the fill, under the label.
        Image outline = new GameObject("Outline", typeof(Image)).GetComponent<Image>();
        outline.transform.SetParent(buttonObject.transform, false);
        outline.transform.SetAsFirstSibling();
        Stretch(outline.rectTransform);
        outline.raycastTarget = false;
        Rounded(outline, size.y / 2f, true);

        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        button.colors = colors;

        SetButtonStyle(button, ButtonStyle.Secondary);
        return button;
    }

    public static void SetButtonStyle(Button button, ButtonStyle style)
    {
        Image fill = button.GetComponent<Image>();
        Image outline = button.transform.Find("Outline")?.GetComponent<Image>();
        Text label = button.GetComponentInChildren<Text>();

        Color fillColor = style == ButtonStyle.Primary ? Ink : style == ButtonStyle.Selected ? Accent : Paper;
        fill.color = fillColor;
        if (outline != null)
            outline.color = style == ButtonStyle.Secondary ? Ink : fillColor;
        label.color = style == ButtonStyle.Primary ? Color.white : Ink;
        label.fontStyle = style == ButtonStyle.Secondary ? FontStyle.Normal : FontStyle.Bold;
        FitOneLine(label);
    }

    public static void SetButtonText(Button button, string text)
    {
        Text label = button.GetComponentInChildren<Text>();
        label.text = text;
        FitOneLine(label);
    }

    // Keep a button's label on one line, making it smaller if it's too long.
    static void FitOneLine(Text label)
    {
        int size = label.resizeTextMaxSize;
        float width = label.rectTransform.rect.width;
        label.fontSize = size;
        while (label.fontSize > 16 && label.preferredWidth > width)
            label.fontSize--;
    }

    // ---------- Text ----------

    // Plain text, for use on a white card or panel.
    public static Text CreateText(Transform parent, string name, int fontSize, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject textObject = new GameObject(name, typeof(Text));
        textObject.transform.SetParent(parent, false);
        Place((RectTransform)textObject.transform, anchor, position, size);

        Text label = textObject.GetComponent<Text>();
        label.font = Font;
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Ink;
        label.raycastTarget = false;
        return label;
    }

    // Text on a white pill that grows to fit it, for labels floating over the
    // camera view. Show or hide it with SetTagVisible.
    public static Text CreateTag(Transform parent, string name, int fontSize, Vector2 anchor, Vector2 position, float height)
    {
        Image pill = new GameObject(name, typeof(Image)).GetComponent<Image>();
        pill.transform.SetParent(parent, false);
        Place(pill.rectTransform, anchor, position, new Vector2(200, height));
        Rounded(pill, height / 2f, false);
        pill.color = Paper;
        pill.raycastTarget = false;

        Image outline = new GameObject("Outline", typeof(Image)).GetComponent<Image>();
        outline.transform.SetParent(pill.transform, false);
        Stretch(outline.rectTransform);
        Rounded(outline, height / 2f, true);
        outline.color = Ink;
        outline.raycastTarget = false;
        outline.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        HorizontalLayoutGroup layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(Mathf.RoundToInt(height * 0.45f), Mathf.RoundToInt(height * 0.45f), 0, 0);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        ContentSizeFitter fitter = pill.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        Text label = CreateText(pill.transform, "Text", fontSize, Center, Vector2.zero, new Vector2(200, height));
        label.fontStyle = FontStyle.Bold;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return label;
    }

    public static void SetTagVisible(Text tag, bool visible)
    {
        tag.transform.parent.gameObject.SetActive(visible);
    }

    // ---------- Panels ----------

    public static Image CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject panelObject = new GameObject(name, typeof(Image));
        panelObject.transform.SetParent(parent, false);
        Place((RectTransform)panelObject.transform, anchor, position, size);
        Image image = panelObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    // A white card with rounded corners and a thin black outline.
    public static Image CreateCard(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Image card = CreatePanel(parent, name, anchor, position, size, Paper);
        Rounded(card, CardRadius, false);

        Image outline = CreatePanel(card.transform, "Outline", Center, Vector2.zero, Vector2.zero, Ink);
        Stretch(outline.rectTransform);
        Rounded(outline, CardRadius, true);
        outline.raycastTarget = false;
        return card;
    }

    // A filled circle, for map markers.
    public static Image CreateDot(Transform parent, string name, float diameter, Color color)
    {
        Image dot = CreatePanel(parent, name, Center, Vector2.zero, new Vector2(diameter, diameter), color);
        Rounded(dot, diameter / 2f, false);
        dot.raycastTarget = false;
        return dot;
    }

    public static RawImage CreateRawImage(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject imageObject = new GameObject(name, typeof(RawImage));
        imageObject.transform.SetParent(parent, false);
        Place((RectTransform)imageObject.transform, anchor, position, size);
        return imageObject.GetComponent<RawImage>();
    }

    // Anchor is a point on the screen (0,0 = bottom left, 1,1 = top right);
    // position is the offset from it in reference pixels.
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    public static readonly Vector2 TopRight = new Vector2(1f, 1f);
    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // ---------- Rounded shapes ----------

    // Gives an image rounded corners. The shape is drawn once per corner size
    // and stretched (9-sliced) to any width and height.
    public static void Rounded(Image image, float radius, bool outlineOnly)
    {
        image.sprite = RoundedSprite(Mathf.Max(2, Mathf.RoundToInt(radius)), outlineOnly);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
    }

    static readonly Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();

    static Sprite RoundedSprite(int radius, bool outlineOnly)
    {
        int key = radius * 2 + (outlineOnly ? 1 : 0);
        if (spriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        // Corners of the given radius around a 2-pixel straight middle,
        // with soft edges so they don't look jagged.
        int size = radius * 2 + 2;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float distance = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                if (outlineOnly)
                    alpha *= Mathf.Clamp01(distance - (radius - OutlineWidth) + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        spriteCache[key] = sprite;
        return sprite;
    }
}
