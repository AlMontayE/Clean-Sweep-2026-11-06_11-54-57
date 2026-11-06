
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponController : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private float weaponRange = 100f;

    private Camera playerCamera;

    void Start()
    {
        playerCamera = GetComponent<Camera>();
    }

    void Update()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        // Fire when left mouse button is clicked
        if (mouse.leftButton.wasPressedThisFrame)
        {
            Shoot();
        }
    }

    void Shoot()
    {
        // Create a ray through the center of the screen
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        // Check whether the ray hits an object

        if (Physics.Raycast(ray, out RaycastHit hit, weaponRange))
        {
            Debug.Log("Shot hit: " + hit.collider.gameObject.name);

            // Check whether the object is a shooting target
            TargetDummy target = hit.collider.GetComponent<TargetDummy>();

            if (target != null)
            {
                target.TakeHit();
            }
        }

    }
}
