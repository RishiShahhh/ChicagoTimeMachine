using UnityEngine;
using UnityEngine.UI;

// Builds the on-screen UI in code so the features don't need scene edits.
// Everything goes on one shared overlay canvas laid out for a 1080x1920 phone.
public static class UIBuilder
{
    public static readonly Color PanelColor = new Color(0.1f, 0.1f, 0.1f, 0.8f);

    static Transform canvas;
    static Font font;

    public static Font Font
    {
        get
        {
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

    public static Button CreateButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
    {
        GameObject buttonObject = DefaultControls.CreateButton(new DefaultControls.Resources());
        buttonObject.name = name;
        buttonObject.transform.SetParent(parent, false);
        Place((RectTransform)buttonObject.transform, anchor, position, size);
        buttonObject.GetComponent<Image>().color = PanelColor;

        Text label = buttonObject.GetComponentInChildren<Text>();
        label.font = Font;
        label.fontSize = fontSize;
        label.color = Color.white;
        return buttonObject.GetComponent<Button>();
    }

    public static void SetButtonText(Button button, string text)
    {
        button.GetComponentInChildren<Text>().text = text;
    }

    public static Text CreateText(Transform parent, string name, int fontSize, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject textObject = new GameObject(name, typeof(Text));
        textObject.transform.SetParent(parent, false);
        Place((RectTransform)textObject.transform, anchor, position, size);

        Text label = textObject.GetComponent<Text>();
        label.font = Font;
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        textObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        return label;
    }

    public static Image CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject panelObject = new GameObject(name, typeof(Image));
        panelObject.transform.SetParent(parent, false);
        Place((RectTransform)panelObject.transform, anchor, position, size);
        Image image = panelObject.GetComponent<Image>();
        image.color = color;
        return image;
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

    public static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    public static readonly Vector2 TopRight = new Vector2(1f, 1f);
    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
}
