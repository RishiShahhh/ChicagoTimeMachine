using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARPhotoPlacement : MonoBehaviour
{
    public ARRaycastManager raycastManager;
    public GameObject photoPrefab;

    private GameObject placedPhoto;

    private static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Start()
    {
        Debug.Log("AR PHOTO PLACEMENT STARTED");
        Debug.Log("Raycast Manager assigned: " + (raycastManager != null));
        Debug.Log("Photo Prefab assigned: " + (photoPrefab != null));
    }

    void Update()
    {
        if (Input.touchCount == 0)
            return;

        // TWO FINGERS = RESIZE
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

            float difference =
                currentDistance - previousDistance;

            float scaleAmount = difference * 0.0001f;

            Vector3 newScale =
                placedPhoto.transform.localScale +
                Vector3.one * scaleAmount;

            newScale.x = Mathf.Clamp(newScale.x, 0.001f, 0.1f);
            newScale.y = Mathf.Clamp(newScale.y, 0.001f, 0.1f);
            newScale.z = Mathf.Clamp(newScale.z, 0.001f, 0.1f);

            placedPhoto.transform.localScale = newScale;

            return;
        }
        

        // ONLY ONE FINGER SHOULD MOVE / PLACE
        if (Input.touchCount != 1)
            return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began &&
            touch.phase != TouchPhase.Moved)
            return;

        if (raycastManager.Raycast(
            touch.position,
            hits,
            TrackableType.PlaneWithinPolygon |
            TrackableType.PlaneEstimated))
        {
            Pose hitPose = hits[0].pose;

            Vector3 photoPosition = hitPose.position;
            photoPosition.y += 0.5f;

            Vector3 lookDirection =
                Camera.main.transform.position - photoPosition;

            lookDirection.y = 0;

            Quaternion photoRotation =
                Quaternion.LookRotation(lookDirection);

            if (placedPhoto == null)
            {
                if (touch.phase == TouchPhase.Began)
                {
                    Debug.Log("CREATING PHOTO PREFAB");

                    placedPhoto = Instantiate(
                        photoPrefab,
                        photoPosition,
                        photoRotation
                    );
                }
            }
            else
            {
                Debug.Log("MOVING PHOTO");

                placedPhoto.transform.SetPositionAndRotation(
                    photoPosition,
                    photoRotation
                );
            }
        }
    }
}