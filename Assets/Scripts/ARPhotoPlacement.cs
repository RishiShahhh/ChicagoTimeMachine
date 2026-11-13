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

        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began)
            return;

        Debug.Log("SCREEN TAP DETECTED at: " + touch.position);

        if (raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated))
        {
            Debug.Log("PLANE HIT DETECTED");

            Pose hitPose = hits[0].pose;

            Vector3 photoPosition = hitPose.position;
            photoPosition.y += 0.5f;

            Vector3 lookDirection = Camera.main.transform.position - photoPosition;

            lookDirection.y = 0;

            Quaternion photoRotation =
                Quaternion.LookRotation(lookDirection);

            if (placedPhoto == null)
            {
                Debug.Log("CREATING PHOTO PREFAB");
                placedPhoto = Instantiate(photoPrefab, photoPosition, photoRotation);
            }
            else
            {
                Debug.Log("MOVING EXISTING PHOTO");
                placedPhoto.transform.SetPositionAndRotation(photoPosition, photoRotation);
            }
        }
        else
        {
            Debug.Log("TAP DID NOT HIT A DETECTED PLANE");
        }
    }
}