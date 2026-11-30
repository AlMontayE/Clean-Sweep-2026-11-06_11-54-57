
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class MatchM4Camera : MonoBehaviour
{
    [SerializeField] private Camera packCamera;

    void Start()
    {
        if (packCamera == null)
        {
            Debug.LogError("M4 pack camera not assigned!");
            return;
        }

        // Copy the pack camera's initial position and rotation
        transform.SetPositionAndRotation(
            packCamera.transform.position,
            packCamera.transform.rotation
        );

        // Match its viewing properties
        Camera gameplayCamera = GetComponent<Camera>();

        gameplayCamera.fieldOfView = packCamera.fieldOfView;
        gameplayCamera.nearClipPlane =
            packCamera.nearClipPlane;
    }
}

