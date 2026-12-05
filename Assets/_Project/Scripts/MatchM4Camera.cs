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
        // Initialize the gameplay camera from the imported M4 camera alignment.
        transform.SetPositionAndRotation(
            packCamera.transform.position,
            packCamera.transform.rotation
        );

        Camera gameplayCamera = GetComponent<Camera>();

        gameplayCamera.fieldOfView = packCamera.fieldOfView;
        gameplayCamera.nearClipPlane =
            packCamera.nearClipPlane;
    }
}
