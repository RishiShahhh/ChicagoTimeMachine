using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Floating labels over key buildings on the Quad model. Tapping one opens an
// info card. Labels are on-screen buttons that follow the 3D model, so they
// stay readable at any size, both on the table and when standing inside.
// Added at runtime by QuadEras.
public class QuadPointsOfInterest : MonoBehaviour
{
    enum Photo { None, QuadForEra, LibraryPlaque }

    class Place
    {
        public string title;
        public string titleToday;   // optional different name in the present day
        public string objectName;   // object in the model to float above; null = middle of the court
        public string text1960s;
        public string textToday;
        public Photo photo;
        public Vector3 local1960s;  // label position relative to the placed model
        public Vector3 localToday;
        public bool in1960s, inToday;
        public Button marker;
    }

    // Card text is a draft: check it against UIC Archives before the exhibition.
    readonly Place[] places =
    {
        new Place
        {
            title = "The Great Court",
            titleToday = "The UIC Quad",
            objectName = null,
            text1960s = "The center of Walter Netsch's design for the Chicago Circle campus, which opened in 1965. Raised concrete walkways carried students between buildings above ground level, all meeting at the court.",
            textToday = "The raised walkways came down in the 1990s, and the court was rebuilt as the open, green Quad that students cross today.",
            photo = Photo.QuadForEra,
        },
        new Place
        {
            title = "Lecture Centers",
            objectName = "LectureCenterAFrame",
            text1960s = "The Lecture Centers ring the court and hold many of the campus's large lecture halls.",
            textToday = "The Lecture Centers still hold some of UIC's biggest classes. Tap Show Changes to see how they changed.",
        },
        new Place
        {
            title = "Student Center East",
            objectName = "Student Center Base Frame",
            text1960s = "The student center: food, student groups and events, a short walk from the court.",
            textToday = "Student Center East is still a hub for food, student groups and events.",
        },
        new Place
        {
            title = "Richard J. Daley Library",
            objectName = "lIBRARY FRANE",
            text1960s = "UIC's main library honors Mayor Richard J. Daley (1902-1976), who pushed to build the campus on the Near West Side. His plaque, dedicated in 1999, quotes him calling the campus his greatest contribution to the city.",
            textToday = "UIC's main library honors Mayor Richard J. Daley (1902-1976), who pushed to build the campus on the Near West Side. His plaque, dedicated in 1999, quotes him calling the campus his greatest contribution to the city.",
            photo = Photo.LibraryPlaque,
        },
    };

    QuadEras quad;
    RectTransform layer;
    GameObject card;
    Text cardTitle;
    Text cardBody;
    Text cardCredit;
    RawImage cardPhoto;
    AspectRatioFitter photoFitter;
    Place openPlace;

    void Start()
    {
        quad = GetComponent<QuadEras>();
        foreach (Place place in places)
        {
            place.in1960s = FindLabelPosition(quad.model1960s.name, place.objectName, out place.local1960s);
            place.inToday = FindLabelPosition(quad.modelPresentDay.name, place.objectName, out place.localToday);
        }
        CreateUI();
        quad.Changed += RefreshCard;
        quad.Changed += RefreshMarkerNames;
        RefreshMarkerNames();
    }

    string Title(Place place)
    {
        return quad.ShowToday && place.titleToday != null ? place.titleToday : place.title;
    }

    void RefreshMarkerNames()
    {
        foreach (Place place in places)
            UIBuilder.SetButtonText(place.marker, "(i) " + Title(place));
    }

    void OnDestroy()
    {
        if (quad != null)
        {
            quad.Changed -= RefreshCard;
            quad.Changed -= RefreshMarkerNames;
        }
        if (layer != null) Destroy(layer.gameObject);
    }

    // Keep each label over its building on screen.
    void LateUpdate()
    {
        Camera view = Camera.main;
        if (view == null)
            return;

        foreach (Place place in places)
        {
            bool exists = quad.ShowToday ? place.inToday : place.in1960s;
            Vector3 world = transform.TransformPoint(quad.ShowToday ? place.localToday : place.local1960s);
            Vector3 screen = view.WorldToScreenPoint(world);

            bool visible = exists && screen.z > 0f;
            place.marker.gameObject.SetActive(visible);
            if (!visible)
                continue;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
            ((RectTransform)place.marker.transform).anchoredPosition = local;
        }
    }

    // Label position (relative to this object) just above the named part,
    // or above the middle of the court when no name is given.
    bool FindLabelPosition(string modelName, string objectName, out Vector3 local)
    {
        local = Vector3.zero;
        Transform model = quad.Content.Find(modelName + "(Clone)");
        if (model == null)
            return false;

        if (objectName == null)
        {
            local = quad.CourtCenterLocal + Vector3.up * 0.05f;
            return true;
        }

        Transform part = FindDeep(model, objectName);
        if (part == null)
            return false;
        Bounds bounds = QuadEras.WorldBounds(part);
        local = transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)) + Vector3.up * 0.02f;
        return true;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name)
                return child;
        return null;
    }

    // ---------- Info card ----------

    void Open(Place place)
    {
        openPlace = place;
        card.SetActive(true);
        card.transform.SetAsLastSibling();
        RefreshCard();
    }

    void Close()
    {
        openPlace = null;
        card.SetActive(false);
    }

    // Also called when the era changes, so an open card follows along.
    void RefreshCard()
    {
        if (openPlace == null)
            return;

        bool today = quad.ShowToday;
        cardTitle.text = Title(openPlace);
        cardBody.text = today ? openPlace.textToday : openPlace.text1960s;

        Texture2D photo = null;
        if (openPlace.photo == Photo.QuadForEra) photo = today ? quad.photoToday : quad.photo1960s;
        if (openPlace.photo == Photo.LibraryPlaque) photo = quad.libraryPlaque;
        bool hasPhoto = photo != null;
        cardPhoto.transform.parent.gameObject.SetActive(hasPhoto);
        // Only the 1960s archive photo needs a credit line.
        cardCredit.gameObject.SetActive(hasPhoto && openPlace.photo == Photo.QuadForEra && !today);
        if (hasPhoto)
        {
            cardPhoto.texture = photo;
            photoFitter.aspectRatio = (float)photo.width / photo.height;
        }

        // Without a photo the card is just the text, so shrink it.
        RectTransform panel = (RectTransform)card.transform;
        panel.sizeDelta = new Vector2(940, hasPhoto ? 1260 : 640);
    }

    void CreateUI()
    {
        layer = UIBuilder.CreateLayer("PointsOfInterest");
        layer.SetAsFirstSibling();   // labels sit under the buttons

        foreach (Place place in places)
        {
            Place target = place;
            place.marker = UIBuilder.CreateButton(layer, "Marker " + place.title, UIBuilder.Center, Vector2.zero, new Vector2(380, 76), 32);
            place.marker.GetComponent<Image>().color = new Color(0.05f, 0.25f, 0.55f, 0.85f);
            place.marker.onClick.AddListener(() => Open(target));
        }

        // The card is laid out from its top edge down.
        Image panel = UIBuilder.CreatePanel(UIBuilder.Canvas, "InfoCard", UIBuilder.Center, Vector2.zero, new Vector2(940, 1260), new Color(0.08f, 0.08f, 0.08f, 0.92f));
        card = panel.gameObject;
        Vector2 top = UIBuilder.TopCenter;

        Image photoFrame = UIBuilder.CreatePanel(card.transform, "PhotoFrame", top, new Vector2(0, -330), new Vector2(880, 600), Color.black);
        cardPhoto = UIBuilder.CreateRawImage(photoFrame.transform, "Photo", UIBuilder.Center, Vector2.zero, new Vector2(880, 600));
        photoFitter = cardPhoto.gameObject.AddComponent<AspectRatioFitter>();
        photoFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        cardCredit = UIBuilder.CreateText(photoFrame.transform, "Credit", 26, new Vector2(1f, 0f), new Vector2(-150, 24), new Vector2(300, 40));
        cardCredit.alignment = TextAnchor.MiddleRight;
        cardCredit.text = "UIC Archives";

        // Title and text hang from the bottom so they sit under the photo
        // when there is one and fill the card when there isn't.
        Vector2 bottom = UIBuilder.BottomCenter;
        cardTitle = UIBuilder.CreateText(card.transform, "Title", 54, bottom, new Vector2(0, 470), new Vector2(860, 80));
        cardBody = UIBuilder.CreateText(card.transform, "Body", 36, bottom, new Vector2(0, 290), new Vector2(860, 280));
        cardBody.alignment = TextAnchor.UpperLeft;

        Button close = UIBuilder.CreateButton(card.transform, "CloseButton", bottom, new Vector2(0, 85), new Vector2(300, 100), 38);
        UIBuilder.SetButtonText(close, "Close");
        close.onClick.AddListener(Close);

        card.SetActive(false);
    }
}
