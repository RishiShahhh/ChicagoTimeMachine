using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class ARCameraDebug : MonoBehaviour
{
    private ARCameraManager cameraManager;

    void Start()
    {
        cameraManager = GetComponent<ARCameraManager>();

        Debug.Log("AR CAMERA DEBUG STARTED");
        Debug.Log("ARCameraManager exists: " + (cameraManager != null));

        if (cameraManager != null)
        {
            Debug.Log("Camera manager enabled: " + cameraManager.enabled);
            Debug.Log("Permission granted: " + cameraManager.permissionGranted);
        }
    }

    void Update()
    {
        if (cameraManager != null && cameraManager.subsystem != null)
        {
            Debug.Log("Camera subsystem running: " + cameraManager.subsystem.running);
            enabled = false;
        }
    }
}