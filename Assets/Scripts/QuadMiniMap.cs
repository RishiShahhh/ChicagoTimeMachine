using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Top-down map of the Quad shown in the corner while standing inside the
// life-size model. A dot shows where you are and which way you face;
// tapping the map moves you to that spot. Added at runtime by QuadEras.
public class QuadMiniMap : MonoBehaviour
{
    // The map is sized to the model's shape, up to this box (reference pixels),
    // so the model fills it instead of floating in empty space.
    const float MaxWidth = 420f, MaxHeight = 520f;

    QuadEras quad;
    Camera mapCamera;
    RenderTexture mapTexture;
    RectTransform mapLayer;   // shown only while inside
    RectTransform mapBorder;  // the white card around the map
    RectTransform mapImage;   // the map picture; dots are placed on it
    RectTransform userDot;
    RectTransform[] spotDots = new RectTransform[0];
    int framesToRender;

    void Start()
    {
        quad = GetComponent<QuadEras>();

        mapTexture = new RenderTexture(768, 768, 16);
        mapCamera = new GameObject("MiniMapCamera").AddComponent<Camera>();
        mapCamera.transform.SetParent(transform, false);
        mapCamera.orthographic = true;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = UIBuilder.Soft;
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

        // Measure the model along its own right and forward directions (not
        // the world's), so a turned model doesn't get a bigger, emptier box.
        Vector3 right = transform.right, forward = transform.forward;
        float minR = float.MaxValue, maxR = float.MinValue, minF = float.MaxValue, maxF = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (MeshFilter mesh in quad.ActiveModel.GetComponentsInChildren<MeshFilter>())
        {
            if (mesh.sharedMesh == null) continue;
            Bounds b = mesh.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one);
                Vector3 p = mesh.transform.TransformPoint(corner);
                float r = Vector3.Dot(p, right), f = Vector3.Dot(p, forward);
                minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
                minF = Mathf.Min(minF, f); maxF = Mathf.Max(maxF, f);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
        }
        if (minR > maxR)
            return;
        float width = (maxR - minR) * 1.02f, depth = (maxF - minF) * 1.02f;
        Vector3 center = right * ((minR + maxR) / 2f) + forward * ((minF + maxF) / 2f);

        // Look straight down, lined up with the model's rotation.
        mapCamera.transform.SetPositionAndRotation(
            new Vector3(center.x, maxY + 10f, center.z),
            Quaternion.LookRotation(Vector3.down, forward));
        mapCamera.aspect = width / depth;
        mapCamera.orthographicSize = depth / 2f;
        mapCamera.nearClipPlane = 0.1f;
        mapCamera.farClipPlane = maxY - minY + 30f;

        // Fit the picture to the model's shape and wrap the card around it.
        float scale = Mathf.Min(MaxWidth / width, MaxHeight / depth);
        Vector2 size = new Vector2(width * scale, depth * scale);
        mapImage.sizeDelta = size;
        mapImage.anchoredPosition = new Vector2(0f, size.y / 2f + 24f);
        mapBorder.sizeDelta = size + new Vector2(48f, 96f);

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
        return Vector2.Scale(clamped - new Vector2(0.5f, 0.5f), mapImage.rect.size);
    }

    // Tapped point on the map to a point on the ground at the user's height.
    void OnMapTapped(Vector2 screenPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(mapImage, screenPosition, null, out Vector2 local);
        Vector2 size = mapImage.rect.size;
        Vector2 viewport = new Vector2(local.x / size.x, local.y / size.y) + new Vector2(0.5f, 0.5f);
        Ray ray = mapCamera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0f));
        Plane ground = new Plane(Vector3.up, Camera.main.transform.position);
        if (ground.Raycast(ray, out float distance))
            quad.TeleportTo(ray.GetPoint(distance));
    }

    void CreateUI()
    {
        mapLayer = UIBuilder.CreateLayer("MiniMap");
        RectTransform layer = mapLayer;

        // Pinned by its top-right corner so it grows left and down to fit the map.
        Image border = UIBuilder.CreateCard(layer, "MapBorder", UIBuilder.TopRight, new Vector2(-36, -42), new Vector2(MaxWidth + 48, MaxHeight + 96));
        mapBorder = border.rectTransform;
        mapBorder.pivot = new Vector2(1f, 1f);
        Text title = UIBuilder.CreateText(border.transform, "MapTitle", 28, UIBuilder.TopCenter, new Vector2(0, -38), new Vector2(MaxWidth, 44));
        title.text = "Tap the map to jump";
        title.fontStyle = FontStyle.Bold;

        RawImage map = UIBuilder.CreateRawImage(border.transform, "Map", new Vector2(0.5f, 0f), new Vector2(0, MaxHeight / 2f + 24f), new Vector2(MaxWidth, MaxHeight));
        map.texture = mapTexture;
        map.gameObject.AddComponent<MapTapHandler>().onTap = OnMapTapped;
        mapImage = (RectTransform)map.transform;

        // You: an orange dot with a black tick showing which way you face.
        userDot = UIBuilder.CreateDot(mapImage, "You", 32, UIBuilder.Accent).rectTransform;
        Image nose = UIBuilder.CreatePanel(userDot, "Facing", UIBuilder.TopCenter, new Vector2(0, 8), new Vector2(8, 22), UIBuilder.Ink);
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
            Image dot = UIBuilder.CreateDot(mapImage, "PhotoSpot", 24, UIBuilder.Ink);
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
