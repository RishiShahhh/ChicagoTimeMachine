using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARPhotoPlacement : MonoBehaviour
{
    public ARRaycastManager raycastManager;
    public GameObject photoPrefab;

    // Height above the tapped surface (0 = sitting on it).
    public float placementHeight = 0f;

    // Pinch limits, relative to the size the object was placed at.
    public float minScaleMultiplier = 0.2f;
    public float maxScaleMultiplier = 250f;

    // Places to choose from. With more than one, buttons at the top of the
    // screen pick which model to place, or swap the one already on the table.
    [Serializable]
    public class Place
    {
        public string name;
        public GameObject prefab;
    }
    public Place[] places = new Place[0];

    private GameObject placedPhoto;
    private Vector3 placedScale;
    private Button[] placeButtons = new Button[0];
    private RectTransform placeLayer;

    private static List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private static List<RaycastResult> uiHits = new List<RaycastResult>();

    void Start()
    {
        Debug.Log("AR PHOTO PLACEMENT STARTED");
        Debug.Log("Raycast Manager assigned: " + (raycastManager != null));
        Debug.Log("Photo Prefab assigned: " + (photoPrefab != null));
        CreatePlaceButtons();
    }

    void CreatePlaceButtons()
    {
        if (places.Length < 2)
            return;

        placeLayer = UIBuilder.CreateLayer("PlacePicker");
        placeButtons = new Button[places.Length];
        for (int i = 0; i < places.Length; i++)
        {
            Place place = places[i];
            float x = (i - (places.Length - 1) / 2f) * 320f;
            Button button = UIBuilder.CreateButton(placeLayer, "Place " + place.name, UIBuilder.TopCenter, new Vector2(x, -140), new Vector2(300, 90), 36);
            UIBuilder.SetButtonText(button, place.name);
            button.onClick.AddListener(() => ChoosePlace(place));
            placeButtons[i] = button;
        }
        if (photoPrefab == null)
            photoPrefab = places[0].prefab;
        HighlightPlace();
    }

    // Use this place's model from now on, swapping out one already placed.
    void ChoosePlace(Place place)
    {
        if (place.prefab == photoPrefab)
            return;
        photoPrefab = place.prefab;
        HighlightPlace();

        if (placedPhoto == null)
            return;
        Transform old = placedPhoto.transform;
        float size = old.localScale.x / placedScale.x;
        GameObject next = Instantiate(photoPrefab, old.position, old.rotation);
        Destroy(placedPhoto);
        placedPhoto = next;
        placedScale = next.transform.localScale;
        next.transform.localScale = placedScale * size;
    }

    void HighlightPlace()
    {
        for (int i = 0; i < places.Length; i++)
            UIBuilder.SetButtonStyle(placeButtons[i], places[i].prefab == photoPrefab
                ? UIBuilder.ButtonStyle.Selected
                : UIBuilder.ButtonStyle.Secondary);
    }

    void Update()
    {
        // While standing inside the life-size model, keep it where it is.
        if (placeLayer != null)
            placeLayer.gameObject.SetActive(!QuadEras.IsInside);
        if (QuadEras.IsInside)
            return;

#if UNITY_EDITOR
        // Mouse controls for testing in XR Simulation:
        // click to place, drag to move, scroll to resize.
        if (Input.touchCount == 0)
        {
            // Scroll resizes; hold Shift while scrolling to rotate.
            if (placedPhoto != null && Input.mouseScrollDelta.y != 0)
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    RotateBy(Input.mouseScrollDelta.y * 10f);
                else
                    ScaleBy(1f + Input.mouseScrollDelta.y * 0.1f);
            }

            if (Input.GetMouseButton(0) && !IsOverUI(Input.mousePosition))
                PlaceOrMove(Input.mousePosition, Input.GetMouseButtonDown(0));
            return;
        }
#endif
        if (Input.touchCount == 0)
            return;

        // TWO FINGERS = RESIZE (pinch) AND ROTATE (twist)
        if (Input.touchCount == 2 && placedPhoto != null)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            Vector2 touch0Previous =
                touch0.position - touch0.deltaPosition;

            Vector2 touch1Previous =
                touch1.position - touch1.deltaPosition;

            float previousDistance =
                Vector2.Distance(touch0Previous, touch1Previous);

            float currentDistance =
                Vector2.Distance(touch0.position, touch1.position);

            if (previousDistance > 0f)
                ScaleBy(currentDistance / previousDistance);

            // Twisting the fingers clockwise turns the model clockwise.
            float twist = Vector2.SignedAngle(
                touch1Previous - touch0Previous,
                touch1.position - touch0.position);
            RotateBy(-twist);

            return;
        }

        // ONLY ONE FINGER SHOULD MOVE / PLACE
        if (Input.touchCount != 1)
            return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began &&
            touch.phase != TouchPhase.Moved)
            return;

        // Touches on the on-screen slider shouldn't move the model.
        if (IsOverUI(touch.position))
            return;

        PlaceOrMove(touch.position, touch.phase == TouchPhase.Began);
    }

    void PlaceOrMove(Vector2 screenPosition, bool justStarted)
    {
        if (raycastManager.Raycast(
            screenPosition,
            hits,
            TrackableType.PlaneWithinPolygon |
            TrackableType.PlaneEstimated))
        {
            Pose hitPose = hits[0].pose;

            Vector3 photoPosition = hitPose.position;
            photoPosition.y += placementHeight;

            Vector3 lookDirection =
                Camera.main.transform.position - photoPosition;

            lookDirection.y = 0;

            Quaternion photoRotation =
                Quaternion.LookRotation(lookDirection);

            if (placedPhoto == null)
            {
                if (justStarted)
                {
                    Debug.Log("CREATING PHOTO PREFAB");

                    placedPhoto = Instantiate(
                        photoPrefab,
                        photoPosition,
                        photoRotation
                    );
                    placedScale = placedPhoto.transform.localScale;
                }
            }
            else
            {
                // Keep the current rotation so a twist isn't undone by a drag.
                placedPhoto.transform.position = photoPosition;
            }
        }
    }

    // Multiply the current size, kept within the min/max multipliers.
    void ScaleBy(float factor)
    {
        float current = placedPhoto.transform.localScale.x / placedScale.x;
        float next = Mathf.Clamp(current * factor, minScaleMultiplier, maxScaleMultiplier);
        placedPhoto.transform.localScale = placedScale * next;
    }

    // Turn around the vertical axis, in degrees (positive = clockwise from above).
    void RotateBy(float degrees)
    {
        placedPhoto.transform.Rotate(0f, degrees, 0f, Space.World);
    }

    static bool IsOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = screenPosition };
        uiHits.Clear();
        EventSystem.current.RaycastAll(pointer, uiHits);
        return uiHits.Count > 0;
    }
}
