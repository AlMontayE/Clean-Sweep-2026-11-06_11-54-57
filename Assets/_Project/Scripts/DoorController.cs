
using UnityEngine;

public class DoorController : MonoBehaviour
{
    [Header("Door Settings")]
    [SerializeField] private float partialOpenAngle = 12f;
    [SerializeField] private float fullOpenAngle = 90f;
    [SerializeField] private float rotationSpeed = 120f;

    [Header("Interaction Colliders")]
    [SerializeField] private Collider handleCollider;
    [SerializeField] private Collider panelCollider;


    [Header("Body Pushing")]
    [SerializeField] private float pushSpeed = 45f;
    [SerializeField] private float minimumPushAngle = 5f;



    private Quaternion closedRotation;
    private float currentAngle = 0f;
    private float targetAngle = 0f;

    void Start()
    {
        // Remember the door's original rotation
        closedRotation = transform.localRotation;
    }

    void Update()
    {
        // Smoothly rotate toward the desired angle
        currentAngle = Mathf.MoveTowards(
            currentAngle,
            targetAngle,
            rotationSpeed * Time.deltaTime
        );

        transform.localRotation =
            closedRotation * Quaternion.Euler(
                0f, currentAngle, 0f
            );
    }


    public void OpenSlightly()
    {
        targetAngle = -partialOpenAngle;
    }


    public void OpenFully()
    {
        targetAngle = -fullOpenAngle;
    }

    public void CloseDoor()
    {
        targetAngle = 0f;
    }

    // Temporary Inspector testing methods
    [ContextMenu("Test: Open Slightly")]
    private void TestPartialOpen()
    {
        if (Application.isPlaying)
            OpenSlightly();
    }

    [ContextMenu("Test: Open Fully")]
    private void TestFullOpen()
    {
        if (Application.isPlaying)
            OpenFully();
    }

    [ContextMenu("Test: Close")]
    private void TestClose()
    {
        if (Application.isPlaying)
            CloseDoor();
    }



    public void Interact(Collider hitCollider)
    {
        if (hitCollider == handleCollider)
        {
            // Handle: crack open or close
            if (Mathf.Abs(targetAngle) < 0.5f)
            {
                OpenSlightly();
            }
            else
            {
                CloseDoor();
            }
        }
        else if (hitCollider == panelCollider)
        {
            // Panel: fully open or close
            if (Mathf.Abs(targetAngle + fullOpenAngle) < 0.5f)
            {
                CloseDoor();
            }
            else
            {
                OpenFully();
            }
        }
    }


    public void PushDoor(Vector3 moveDirection, Collider hitCollider)
    {
        // Only the door panel or handle can be pushed
        if (hitCollider != panelCollider &&
            hitCollider != handleCollider)
            return;

        // Door must be unlatched first
        if (targetAngle > -partialOpenAngle + 0.5f)
            return;

        // Wait until the door has opened enough
        if (currentAngle > -minimumPushAngle)
            return;

        // Ignore vertical movement
        Vector3 pushDirection = moveDirection;
        pushDirection.y = 0f;

        if (pushDirection.sqrMagnitude < 0.001f)
            return;

        pushDirection.Normalize();

        // For this doorway, the door opens toward local +Z.
        // Only pushing in that direction should open it.
        float pushAmount = Vector3.Dot(
            pushDirection,
            transform.forward
        );

        if (pushAmount < 0.35f)
            return;

        // Increase the opening angle gradually
        targetAngle = Mathf.Max(
            -fullOpenAngle,
            targetAngle - pushSpeed * pushAmount * Time.deltaTime
        );
    }



}

