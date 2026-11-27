using UnityEngine;
using UnityEngine.UI;

// "Find the photographer's spot": while standing inside the life-size model,
// a hint leads you to where the Quad photos were taken. Stand there facing
// the same way and the photo for the current era fades in over the model.
// Added at runtime by QuadEras.
public class PhotoSpots : MonoBehaviour
{
    class Spot
    {
        public bool calibrated;     // false = use the middle of the model until someone measures it
        public Vector3 position;    // in the models' own (Blender) coordinates
        public float yaw;           // facing, in degrees, in the same coordinates
    }

    // The 1960s and present-day photos were taken from the same viewpoint.
    // To set it: in the Editor, step inside, stand where the view matches the
    // photo and press P, then paste the logged line here.
    readonly Spot[] spots =
    {
        new Spot { calibrated = false },
    };

    const float NearDistance = 1.5f;   // meters, at life size
    const float FacingAngle = 25f;     // degrees either side
    const float FadeSpeed = 2f;

    QuadEras quad;
    RectTransform layer;
    Text hint;
    RawImage photo;
    AspectRatioFitter photoFitter;
    Text photoCaption;
    CanvasGroup photoGroup;

    void Start()
    {
        quad = GetComponent<QuadEras>();
        CreateUI();
    }

    void OnDestroy()
    {
        if (layer != null) Destroy(layer.gameObject);
    }

    // Spot positions in the world, for the mini-map.
    public Vector3[] WorldPositions()
    {
        Vector3[] positions = new Vector3[spots.Length];
        for (int i = 0; i < spots.Length; i++)
            positions[i] = WorldPosition(spots[i]);
        return positions;
    }

    Vector3 WorldPosition(Spot spot)
    {
        if (spot.calibrated)
            return quad.Content.TransformPoint(spot.position);
        Bounds bounds = QuadEras.WorldBounds(quad.ActiveModel.transform);
        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    Vector3 WorldFacing(Spot spot)
    {
        Vector3 local = Quaternion.Euler(0f, spot.calibrated ? spot.yaw : 0f, 0f) * Vector3.forward;
        Vector3 world = quad.Content.TransformDirection(local);
        world.y = 0f;
        return world.normalized;
    }

    void Update()
    {
        Camera view = Camera.main;
        bool inside = QuadEras.IsInside && view != null && spots.Length > 0;
        hint.gameObject.SetActive(inside);

        float targetAlpha = 0f;
        if (inside)
        {
            Spot spot = Nearest(view.transform.position, out Vector3 spotWorld, out float distance);
            Vector3 lookingAt = Flat(view.transform.forward);
            Vector3 toSpot = Flat(spotWorld - view.transform.position);

            if (distance > NearDistance)
            {
                hint.text = $"Photo spot: {Mathf.RoundToInt(distance)} m {Direction(lookingAt, toSpot)}";
            }
            else
            {
                float off = Vector3.SignedAngle(lookingAt, WorldFacing(spot), Vector3.up);
                if (Mathf.Abs(off) <= FacingAngle)
                {
                    hint.text = "You're where the photographer stood";
                    targetAlpha = 0.85f;
                }
                else
                {
                    hint.text = off > 0f ? "Photo spot: turn right" : "Photo spot: turn left";
                }
            }
        }

        if (targetAlpha > 0f && photoGroup.alpha == 0f)
            ShowPhotoForEra();
        photoGroup.alpha = Mathf.MoveTowards(photoGroup.alpha, targetAlpha, FadeSpeed * Time.deltaTime);
        photo.gameObject.SetActive(photoGroup.alpha > 0f);

#if UNITY_EDITOR
        if (QuadEras.IsInside && Input.GetKeyDown(KeyCode.P))
            LogCurrentSpot();
#endif
    }

    Spot Nearest(Vector3 from, out Vector3 world, out float distance)
    {
        Spot best = spots[0];
        world = WorldPosition(best);
        distance = Flat(world - from).magnitude;
        for (int i = 1; i < spots.Length; i++)
        {
            Vector3 candidate = WorldPosition(spots[i]);
            float d = Flat(candidate - from).magnitude;
            if (d < distance)
            {
                best = spots[i];
                world = candidate;
                distance = d;
            }
        }
        return best;
    }

    static string Direction(Vector3 lookingAt, Vector3 toSpot)
    {
        float angle = Vector3.SignedAngle(lookingAt, toSpot, Vector3.up);
        if (Mathf.Abs(angle) < 30f) return "ahead";
        if (Mathf.Abs(angle) > 150f) return "behind you";
        return angle > 0f ? "to your right" : "to your left";
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    void ShowPhotoForEra()
    {
        Texture2D texture = quad.ShowToday ? quad.photoToday : quad.photo1960s;
        if (texture == null)
            return;
        photo.texture = texture;
        photoFitter.aspectRatio = (float)texture.width / texture.height;
        photoCaption.text = quad.ShowToday ? "Today" : "1960s  -  UIC Archives";
    }

#if UNITY_EDITOR
    // Prints the current standing spot and facing as a line for the spots list.
    void LogCurrentSpot()
    {
        Transform view = Camera.main.transform;
        Vector3 standing = quad.Content.InverseTransformPoint(view.position);
        Vector3 facing = quad.Content.InverseTransformDirection(view.forward);
        float yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
        Debug.Log($"Photo spot: new Spot {{ calibrated = true, position = new Vector3({standing.x:F2}f, {standing.y:F2}f, {standing.z:F2}f), yaw = {yaw:F0}f }},");
    }
#endif

    void CreateUI()
    {
        layer = UIBuilder.CreateLayer("PhotoSpots");
        layer.SetSiblingIndex(1);   // above the info labels, under the buttons

        photo = UIBuilder.CreateRawImage(layer, "SpotPhoto", UIBuilder.Center, Vector2.zero, new Vector2(1080, 1920));
        photo.raycastTarget = false;
        photoFitter = photo.gameObject.AddComponent<AspectRatioFitter>();
        photoFitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
        photoGroup = photo.gameObject.AddComponent<CanvasGroup>();
        photoGroup.alpha = 0f;
        photoGroup.blocksRaycasts = false;
        photoCaption = UIBuilder.CreateText(photo.transform, "Caption", 34, new Vector2(0.5f, 0f), new Vector2(0, -30), new Vector2(1000, 50));
        photo.gameObject.SetActive(false);

        hint = UIBuilder.CreateText(layer, "SpotHint", 40, UIBuilder.TopCenter, new Vector2(-200, -110), new Vector2(600, 70));
        hint.alignment = TextAnchor.MiddleLeft;
        hint.gameObject.SetActive(false);
    }
}
