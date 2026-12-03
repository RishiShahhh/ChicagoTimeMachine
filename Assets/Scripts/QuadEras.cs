using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Placed by ARPhotoPlacement. Loads the 1960s and present-day Quad models in the
// same spot (both models share Blender coordinates, so they line up exactly),
// shrinks them to tabletop size, and builds on-screen buttons to switch eras,
// highlight what changed, and step inside the model at life size.
// Also adds the info markers, mini-map and photo spots.
public class QuadEras : MonoBehaviour
{
    public GameObject model1960s;
    public GameObject modelPresentDay;

    // Width of the model on the table, in meters.
    public float tabletopWidth = 1f;

    // Used when no floor has been detected: how far below the phone the floor is.
    public float phoneHeight = 1.5f;

    // Draws the model's shadows onto the real table or floor.
    public Shader shadowCatcherShader;

    // Archive and present-day photos used by the info cards and photo spots.
    public Texture2D photo1960s;
    public Texture2D photoToday;
    public Texture2D libraryPlaque;

    // Names shown for this place. The defaults are the Quad's; the CDRLC
    // prefab sets its own.
    public string captionPast = "The Great Court";
    public string captionToday = "The UIC Quad";
    public string pastLabel = "1960s";
    public string legendAdded = "Green: added since the 1960s";
    public string legendRemoved = "Red: gone by today";

    // Step Inside puts you in the middle of the parts whose names start with this.
    public string centerPartPrefix = "LectureCenter";

    // Which place this is: picks the info markers, and the photographer's
    // spot is only on the Quad.
    public QuadPointsOfInterest.Site site = QuadPointsOfInterest.Site.UICQuad;
    const float EraChangeSeconds = 0.8f;
    static readonly Color RemovedColor = new Color(1f, 0.25f, 0.2f);
    static readonly Color AddedColor = new Color(0.2f, 0.9f, 0.3f);

    public static QuadEras Instance { get; private set; }

    // True while the model is life-size around the user; ARPhotoPlacement
    // ignores taps and pinches then so the model stays put.
    public static bool IsInside { get; private set; }

    public bool ShowToday => showToday;
    public GameObject ActiveModel => showToday ? instancePresentDay : instance1960s;
    public Transform Content => content;

    // Middle of the court (the center of the ring of Lecture Centers),
    // relative to this object. Step Inside puts the user here.
    public Vector3 CourtCenterLocal => courtCenterLocal;
    private Vector3 courtCenterLocal;

    // Raised when the era, inside/table state or position inside changes.
    public event Action Changed;

    private Transform content;
    private GameObject instance1960s;
    private GameObject instancePresentDay;
    private bool showToday;
    private bool highlighting;
    private bool animating;

    // Content is scaled by this to fit the table; dividing by it gives life size.
    private float tabletopFactor = 1f;
    private Vector3 tablePosition;
    private Vector3 tableScale;
    private bool collidersAdded;
    private GameObject shadowCatcher;
    private ARPlaneManager planeManager;

    // Parts found in only one of the two models, each wrapped in a pivot at its
    // base so it can sink into or rise out of the ground.
    private readonly List<Transform> only1960s = new List<Transform>();
    private readonly List<Transform> onlyToday = new List<Transform>();
    private MaterialPropertyBlock tint;

    // The UI outlives a re-placed model, so keep one shared copy.
    private static Button eraButton;
    private static Button insideButton;
    private static Button changesButton;
    private static Text captionLabel;
    private static Text legendLabel;

    void Awake()
    {
        Instance = this;
        IsInside = false;

        content = new GameObject("Models").transform;
        content.SetParent(transform, false);

        instance1960s = Instantiate(model1960s, content, false);
        instancePresentDay = Instantiate(modelPresentDay, content, false);

        FindChanges();
        FitToTabletop(content);
        FindCourtCenter();
        CreateShadowCatcher();
        planeManager = FindFirstObjectByType<ARPlaneManager>();

        CreateUI();
        eraButton.onClick.AddListener(ToggleEra);
        insideButton.onClick.AddListener(ToggleInside);
        changesButton.onClick.AddListener(ToggleChanges);
        ApplyEra();
        UpdateLabels();

        gameObject.AddComponent<QuadMiniMap>();
        gameObject.AddComponent<QuadPointsOfInterest>();
        if (site == QuadPointsOfInterest.Site.UICQuad)
            gameObject.AddComponent<PhotoSpots>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsInside = false;
        if (eraButton != null) eraButton.onClick.RemoveListener(ToggleEra);
        if (insideButton != null) insideButton.onClick.RemoveListener(ToggleInside);
        if (changesButton != null) changesButton.onClick.RemoveListener(ToggleChanges);
        SetPlanesVisible(true);
    }

    // Plane outlines are only needed to find a surface; hide them once the
    // model is down (new planes keep appearing, so check every frame).
    void Update()
    {
        SetPlanesVisible(false);
    }

    void SetPlanesVisible(bool visible)
    {
        if (planeManager == null)
            return;
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane.gameObject.activeSelf != visible)
                plane.gameObject.SetActive(visible);
        }
    }

    // ---------- Eras ----------

    void ToggleEra()
    {
        if (!animating)
            StartCoroutine(ChangeEra());
    }

    // Parts that are gone in the next era sink into the ground, then the
    // models swap and the new era's parts rise up.
    IEnumerator ChangeEra()
    {
        animating = true;
        List<Transform> leaving = showToday ? onlyToday : only1960s;
        List<Transform> arriving = showToday ? only1960s : onlyToday;

        yield return Grow(leaving, 1f, 0f);
        SetGrowth(leaving, 1f);

        showToday = !showToday;
        SetGrowth(arriving, 0f);
        ApplyEra();

        yield return Grow(arriving, 0f, 1f);
        animating = false;
        Changed?.Invoke();   // so the mini-map redraws with the parts fully grown
    }

    IEnumerator Grow(List<Transform> parts, float from, float to)
    {
        float duration = EraChangeSeconds / 2f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetGrowth(parts, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
            yield return null;
        }
        SetGrowth(parts, to);
    }

    static void SetGrowth(List<Transform> parts, float amount)
    {
        Vector3 scale = new Vector3(1f, Mathf.Max(amount, 0.001f), 1f);
        foreach (Transform pivot in parts)
            pivot.localScale = scale;
    }

    void ApplyEra()
    {
        instance1960s.SetActive(!showToday);
        instancePresentDay.SetActive(showToday);
        UpdateLabels();
        Changed?.Invoke();
    }

    // ---------- What changed ----------

    // CDRLC models that carry their own Highlight_Removed / Highlight_Added
    // objects (the GLB versions) show those and keep their own scale; other
    // models are compared part by part like the Quad.
    bool HandMadeHighlights => site == QuadPointsOfInterest.Site.CDRLC
        && instance1960s != null && instance1960s.transform.Find("Highlight_Removed") != null;

    void ToggleChanges()
    {
        highlighting = !highlighting;

        if (HandMadeHighlights)
        {
            Transform removed = instance1960s.transform.Find("Highlight_Removed");
            Transform added = instancePresentDay.transform.Find("Highlight_Added");

            if (removed != null)
                removed.gameObject.SetActive(highlighting);

            if (added != null)
                added.gameObject.SetActive(highlighting);
        }
        else
        {
            Paint(only1960s, RemovedColor);
            Paint(onlyToday, AddedColor);
        }

        UpdateLabels();
    }

    // Flat red or green while highlighting, the normal materials otherwise.
    void Paint(List<Transform> parts, Color color)
    {
        if (tint == null)
            tint = new MaterialPropertyBlock();
        tint.Clear();
        tint.SetColor("_BaseColor", color);
        tint.SetColor("_Color", color);
        tint.SetTexture("_BaseMap", Texture2D.whiteTexture);
        tint.SetTexture("_MainTex", Texture2D.whiteTexture);

        foreach (Transform pivot in parts)
            foreach (Renderer part in pivot.GetComponentsInChildren<Renderer>(true))
                part.SetPropertyBlock(highlighting ? tint : null);
    }

    // Compare the two models piece by piece. A piece counts as the same in both
    // eras if it has the same vertex count, position and size; everything else
    // was removed (1960s only) or added (today only).
    void FindChanges()
    {

        if (HandMadeHighlights)
            return;

        List<Renderer> old = Parts(instance1960s);
        List<Renderer> now = Parts(instancePresentDay);

        Bounds all = WorldBounds(content);
        float tolerance = Mathf.Max(all.size.x, all.size.z) * 0.005f;

        bool[] matched = new bool[now.Count];
        foreach (Renderer a in old)
        {
            int match = -1;
            for (int i = 0; i < now.Count && match < 0; i++)
                if (!matched[i] && SamePart(a, now[i], tolerance))
                    match = i;

            if (match >= 0) matched[match] = true;
            else only1960s.Add(WrapInPivot(a));
        }
        for (int i = 0; i < now.Count; i++)
            if (!matched[i])
                onlyToday.Add(WrapInPivot(now[i]));

        Debug.Log($"Quad changes: {only1960s.Count} parts only in the 1960s, {onlyToday.Count} only today");
    }

    static List<Renderer> Parts(GameObject model)
    {
        List<Renderer> parts = new List<Renderer>();
        foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
            if (part.GetComponent<MeshFilter>() != null)
                parts.Add(part);
        return parts;
    }

    static bool SamePart(Renderer a, Renderer b, float tolerance)
    {
        Mesh meshA = a.GetComponent<MeshFilter>().sharedMesh;
        Mesh meshB = b.GetComponent<MeshFilter>().sharedMesh;
        if (meshA == null || meshB == null || meshA.vertexCount != meshB.vertexCount)
            return false;
        return Vector3.Distance(a.bounds.center, b.bounds.center) < tolerance
            && Vector3.Distance(a.bounds.size, b.bounds.size) < tolerance;
    }

    // Put the part under an upright pivot at the bottom of its bounds, so
    // scaling the pivot's height grows it up out of the ground.
    static Transform WrapInPivot(Renderer part)
    {
        Bounds bounds = part.bounds;
        Transform pivot = new GameObject(part.name + " (pivot)").transform;
        pivot.SetParent(part.transform.parent, false);
        pivot.SetPositionAndRotation(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), Quaternion.identity);
        part.transform.SetParent(pivot, true);
        return pivot;
    }

    // ---------- Step inside ----------

    // Grow the model to real size with its center under the user's feet,
    // or shrink it back to where it was on the table.
    void ToggleInside()
    {
        if (!IsInside)
        {
            tablePosition = transform.position;
            tableScale = transform.localScale;

            // Grow to life size, then slide the model so the middle of the
            // court is right under the user.
            Vector3 camera = Camera.main.transform.position;
            if (HandMadeHighlights)
            {
                transform.localScale = Vector3.one * (100f / tabletopWidth);
            }
            else
            {
                transform.localScale = Vector3.one / tabletopFactor;
            }
            Vector3 center = transform.TransformPoint(courtCenterLocal);
            transform.position += new Vector3(camera.x - center.x, 0f, camera.z - center.z);
            StandOnGround(camera);
            IsInside = true;
        }
        else
        {
            transform.position = tablePosition;
            transform.localScale = tableScale;
            IsInside = false;
        }
        if (shadowCatcher != null)
            shadowCatcher.SetActive(!IsInside);
        UpdateLabels();
        Changed?.Invoke();
    }

    // Move the life-size model so that a point on it ends up under the user.
    public void TeleportTo(Vector3 worldPoint)
    {
        if (!IsInside)
            return;
        Vector3 camera = Camera.main.transform.position;
        transform.position += new Vector3(camera.x - worldPoint.x, 0f, camera.z - worldPoint.z);
        StandOnGround(camera);
        Changed?.Invoke();
    }

    // Line up the model surface under the phone with the real floor.
    void StandOnGround(Vector3 camera)
    {
        float floor = RealFloorHeight(camera.y);
        float ground = ModelGroundHeight(camera);
        transform.position += Vector3.up * (floor - ground);
    }

    // Lowest detected upward-facing surface below the phone, or a guess
    // based on how high people usually hold a phone.
    float RealFloorHeight(float cameraHeight)
    {
        float floor = cameraHeight - phoneHeight;
        if (planeManager == null)
            return floor;

        bool found = false;
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane.alignment != PlaneAlignment.HorizontalUp)
                continue;
            float y = plane.transform.position.y;
            if (y < cameraHeight - 0.5f && (!found || y < floor))
            {
                floor = y;
                found = true;
            }
        }
        return found ? floor : cameraHeight - phoneHeight;
    }

    // Height of the lowest model surface directly under the phone (the ground,
    // not a walkway overhead). Falls back to the model's base.
    float ModelGroundHeight(Vector3 camera)
    {
        if (!collidersAdded)
            {
                foreach (MeshFilter mesh in content.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mesh.name.StartsWith("Highlight_") ||
                        mesh.name.StartsWith("Green_Part"))
                        continue;

                    if (mesh.sharedMesh != null)
                        mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
                }

                collidersAdded = true;
            }

        Physics.SyncTransforms();

        // Taking the lowest surface under the phone could pick something below
        // the visible ground (a hidden base, a slab underside), which left the
        // user underground looking up at the floor's invisible back. Instead,
        // pick the upward-facing surface under the phone that is closest to
        // the site's main ground level.
        float site = SiteGroundHeight();
        float ground = site;
        bool found = false;
        foreach (RaycastHit hit in Physics.RaycastAll(RayTop(camera), Vector3.down, RayLength))
        {
            if (!hit.transform.IsChildOf(transform) || hit.normal.y < 0.5f)
                continue;
            if (!found || Mathf.Abs(hit.point.y - site) < Mathf.Abs(ground - site))
            {
                ground = hit.point.y;
                found = true;
            }
        }
        return ground;
    }

    Vector3 RayTop(Vector3 point) => new Vector3(point.x, WorldBounds(content).max.y + 10f, point.z);
    float RayLength => WorldBounds(content).size.y + 20f;

    // The height most of the model's open ground sits at: look straight down
    // on a grid across the model and take the most common height of the first
    // upward-facing surface each ray meets.
    float SiteGroundHeight()
    {
        Bounds all = WorldBounds(content);
        var counts = new Dictionary<int, int>();
        var sums = new Dictionary<int, float>();
        const int Grid = 24;
        float bucket = Mathf.Max(0.25f, all.size.y * 0.01f);
        for (int i = 0; i < Grid; i++)
        for (int j = 0; j < Grid; j++)
        {
            Vector3 p = new Vector3(Mathf.Lerp(all.min.x, all.max.x, (i + 0.5f) / Grid), 0f,
                                    Mathf.Lerp(all.min.z, all.max.z, (j + 0.5f) / Grid));
            float best = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(RayTop(p), Vector3.down, RayLength))
                if (hit.transform.IsChildOf(transform) && hit.normal.y >= 0.5f && hit.point.y > best)
                    best = hit.point.y;
            if (float.IsNegativeInfinity(best))
                continue;
            int key = Mathf.RoundToInt(best / bucket);
            counts.TryGetValue(key, out int n);
            counts[key] = n + 1;
            sums.TryGetValue(key, out float s);
            sums[key] = s + best;
        }
        int top = 0, most = 0;
        foreach (var pair in counts)
            if (pair.Value > most) { most = pair.Value; top = pair.Key; }
        return most > 0 ? sums[top] / most : all.min.y;
    }

    // ---------- Setup ----------

    // Scale both models together so the wider side is tabletopWidth,
    // centered on this object with the ground sitting at its origin.
    void FitToTabletop(Transform models)
    {
        Bounds bounds = WorldBounds(models);
        float widest = Mathf.Max(bounds.size.x, bounds.size.z);
        if (widest <= 0f)
            return;

        tabletopFactor = tabletopWidth / widest;
        models.localScale *= tabletopFactor;

        bounds = WorldBounds(models);
        Vector3 offset = transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        models.position += offset;
    }

    // The Lecture Centers ring the court, so the middle of all their parts is
    // the middle of the court (centerPartPrefix picks the parts for other
    // places). Falls back to the middle of the whole model.
    void FindCourtCenter()
    {

        // Only the GLB models place their lookout object where it stands. Every
        // part of an OBJ model has its pivot at the model's origin, so those
        // are found by their bounds below.
        if (HandMadeHighlights)
        {
            Transform lookout = instance1960s.transform.Find("SITE_lookout");

            if (lookout != null)
            {
                courtCenterLocal = transform.InverseTransformPoint(
                    lookout.position);
                return;
            }
        }

        Bounds ring = new Bounds();
        bool found = false;
        foreach (Renderer part in content.GetComponentsInChildren<Renderer>(true))
        {
            if (!part.name.StartsWith(centerPartPrefix))
                continue;
            if (!found) ring = part.bounds;
            else ring.Encapsulate(part.bounds);
            found = true;
        }
        if (!found)
            ring = WorldBounds(content);

        Bounds all = WorldBounds(content);
        courtCenterLocal = transform.InverseTransformPoint(new Vector3(ring.center.x, all.min.y, ring.center.z));
    }

    // A see-through square under the model that only shows shadows.
    void CreateShadowCatcher()
    {
        if (shadowCatcherShader == null)
            return;

        shadowCatcher = GameObject.CreatePrimitive(PrimitiveType.Quad);
        shadowCatcher.name = "ShadowCatcher";
        Destroy(shadowCatcher.GetComponent<Collider>());

        Transform t = shadowCatcher.transform;
        t.SetParent(transform, false);
        t.localPosition = Vector3.up * 0.002f;
        t.localRotation = Quaternion.Euler(90f, 0f, 0f);
        t.localScale = Vector3.one * tabletopWidth * 1.6f;

        MeshRenderer surface = shadowCatcher.GetComponent<MeshRenderer>();
        surface.sharedMaterial = new Material(shadowCatcherShader);
        surface.shadowCastingMode = ShadowCastingMode.Off;
        surface.receiveShadows = true;
    }

    public static Bounds WorldBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(root.position, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (i == 0) bounds = renderers[i].bounds;
            else bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    // ---------- UI ----------

    void UpdateLabels()
    {
        captionLabel.text = showToday ? captionToday : captionPast;
        UIBuilder.SetButtonText(eraButton, showToday ? "Show " + pastLabel : "Show Today");
        UIBuilder.SetButtonText(insideButton, IsInside ? "Back to Table" : "Step Inside");
        UIBuilder.SetButtonText(changesButton, highlighting ? "Hide Changes" : "Show Changes");

        UIBuilder.SetButtonStyle(changesButton, highlighting ? UIBuilder.ButtonStyle.Selected : UIBuilder.ButtonStyle.Secondary);

        UIBuilder.SetTagVisible(legendLabel, highlighting);
        legendLabel.text = showToday ? legendAdded : legendRemoved;
        legendLabel.color = showToday ? UIBuilder.Success : UIBuilder.Danger;
    }

    static void CreateUI()
    {
        if (eraButton != null)
            return;

        // Location name, with three buttons side by side below it.
        RectTransform layer = UIBuilder.CreateLayer("EraControls");
        Vector2 bottom = UIBuilder.BottomCenter;
        Vector2 buttonSize = new Vector2(330, 120);
        legendLabel = UIBuilder.CreateTag(layer, "ChangesLegend", 34, bottom, new Vector2(0, 390), 70);
        captionLabel = UIBuilder.CreateTag(layer, "EraCaption", 46, bottom, new Vector2(0, 290), 96);
        insideButton = UIBuilder.CreateButton(layer, "InsideButton", bottom, new Vector2(-350, 150), buttonSize, 38);
        changesButton = UIBuilder.CreateButton(layer, "ChangesButton", bottom, new Vector2(0, 150), buttonSize, 38);
        eraButton = UIBuilder.CreateButton(layer, "EraButton", bottom, new Vector2(350, 150), buttonSize, 38);
        UIBuilder.SetButtonStyle(eraButton, UIBuilder.ButtonStyle.Primary);
    }
}
