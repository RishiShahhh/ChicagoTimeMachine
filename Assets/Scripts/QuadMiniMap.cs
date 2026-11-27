using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Top-down map of the Quad shown in the corner while standing inside the
// life-size model. A dot shows where you are and which way you face;
// tapping the map moves you to that spot. Added at runtime by QuadEras.
public class QuadMiniMap : MonoBehaviour
{
    const float MapSize = 380f;   // on-screen size in reference pixels

    QuadEras quad;
    Camera mapCamera;
    RenderTexture mapTexture;
    RectTransform mapLayer;   // shown only while inside
    RectTransform mapImage;   // the map picture; dots are placed on it
    RectTransform userDot;
    RectTransform[] spotDots = new RectTransform[0];
    int framesToRender;

    void Start()
    {
        quad = GetComponent<QuadEras>();

        mapTexture = new RenderTexture(512, 512, 16);
        mapCamera = new GameObject("MiniMapCamera").AddComponent<Camera>();
        mapCamera.transform.SetParent(transform, false);
        mapCamera.orthographic = true;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        mapCamera.cullingMask = ~(1 << 5);   // everything except UI
        mapCamera.targetTexture = mapTexture;
        mapCamera.enabled = false;

        CreateUI();
        quad.Changed += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (quad != null) quad.Changed -= Refresh;
        if (mapLayer != null) Destroy(mapLayer.gameObject);
        if (mapTexture != null) mapTexture.Release();
    }

    // The map is a still picture: only redraw it after the era changes or
    // the model moves, instead of rendering a second camera every frame.
    void Refresh()
    {
        mapLayer.gameObject.SetActive(QuadEras.IsInside);
        if (!QuadEras.IsInside)
            return;

        // Look straight down at the whole model, lined up with its rotation.
        Bounds bounds = QuadEras.WorldBounds(quad.ActiveModel.transform);
        float height = bounds.size.y + 10f;
        mapCamera.transform.SetPositionAndRotation(
            new Vector3(bounds.center.x, bounds.max.y + 10f, bounds.center.z),
            Quaternion.LookRotation(Vector3.down, transform.forward));
        mapCamera.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.z) * 0.55f;
        mapCamera.nearClipPlane = 0.1f;
        mapCamera.farClipPlane = height + 20f;

        mapCamera.enabled = true;
        framesToRender = 2;
    }

    void LateUpdate()
    {
        if (framesToRender > 0 && --framesToRender == 0)
            mapCamera.enabled = false;

        if (!QuadEras.IsInside || Camera.main == null)
            return;

        // Your position and facing on the map.
        Transform view = Camera.main.transform;
        userDot.anchoredPosition = MapPosition(view.position);
        Vector3 facing = mapCamera.transform.InverseTransformDirection(view.forward);
        userDot.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg);

        // Photo spot markers, if any.
        PhotoSpots spots = GetComponent<PhotoSpots>();
        if (spots == null)
            return;
        Vector3[] worldSpots = spots.WorldPositions();
        if (spotDots.Length != worldSpots.Length)
            CreateSpotDots(worldSpots.Length);
        for (int i = 0; i < worldSpots.Length; i++)
            spotDots[i].anchoredPosition = MapPosition(worldSpots[i]);
    }

    // World point to a position on the map image (centered coordinates).
    Vector2 MapPosition(Vector3 world)
    {
        Vector3 viewport = mapCamera.WorldToViewportPoint(world);
        Vector2 clamped = new Vector2(Mathf.Clamp01(viewport.x), Mathf.Clamp01(viewport.y));
        return (clamped - new Vector2(0.5f, 0.5f)) * MapSize;
    }

    // Tapped point on the map to a point on the ground at the user's height.
    void OnMapTapped(Vector2 screenPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mapImage, screenPosition, null, out Vector2 local);
        Vector2 viewport = local / MapSize + new Vector2(0.5f, 0.5f);
        Ray ray = mapCamera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0f));
        Plane ground = new Plane(Vector3.up, Camera.main.transform.position);
        if (ground.Raycast(ray, out float distance))
            quad.TeleportTo(ray.GetPoint(distance));
    }

    void CreateUI()
    {
        mapLayer = UIBuilder.CreateLayer("MiniMap");
        RectTransform layer = mapLayer;

        Image border = UIBuilder.CreatePanel(layer, "MapBorder", UIBuilder.TopRight, new Vector2(-230, -260), new Vector2(MapSize + 16, MapSize + 70), UIBuilder.PanelColor);
        Text title = UIBuilder.CreateText(border.transform, "MapTitle", 30, UIBuilder.TopCenter, new Vector2(0, -28), new Vector2(MapSize, 44));
        title.text = "Tap the map to jump";

        RawImage map = UIBuilder.CreateRawImage(border.transform, "Map", new Vector2(0.5f, 0f), new Vector2(0, MapSize / 2f + 8f), new Vector2(MapSize, MapSize));
        map.texture = mapTexture;
        map.gameObject.AddComponent<MapTapHandler>().onTap = OnMapTapped;
        mapImage = (RectTransform)map.transform;

        // A small arrow-like marker: a square rotated 45 degrees with a dot on top.
        userDot = UIBuilder.CreatePanel(mapImage, "You", UIBuilder.Center, Vector2.zero, new Vector2(30, 30), new Color(0.2f, 0.6f, 1f)).rectTransform;
        userDot.GetComponent<Image>().raycastTarget = false;
        Image nose = UIBuilder.CreatePanel(userDot, "Facing", UIBuilder.TopCenter, new Vector2(0, 10), new Vector2(12, 22), Color.white);
        nose.raycastTarget = false;

        layer.gameObject.SetActive(false);
    }

    void CreateSpotDots(int count)
    {
        foreach (RectTransform dot in spotDots)
            if (dot != null) Destroy(dot.gameObject);

        spotDots = new RectTransform[count];
        for (int i = 0; i < count; i++)
        {
            Image dot = UIBuilder.CreatePanel(mapImage, "PhotoSpot", UIBuilder.Center, Vector2.zero, new Vector2(24, 24), new Color(1f, 0.6f, 0.1f));
            dot.raycastTarget = false;
            spotDots[i] = dot.rectTransform;
        }
        userDot.SetAsLastSibling();
    }
}

// Reports taps on a UI element with their screen position.
public class MapTapHandler : MonoBehaviour, IPointerClickHandler
{
    public System.Action<Vector2> onTap;
    public void OnPointerClick(PointerEventData eventData) => onTap?.Invoke(eventData.position);
}
