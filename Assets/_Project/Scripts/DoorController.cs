using UnityEngine;

public class DoorController : MonoBehaviour
{
    [Header("Door Settings")]
    [SerializeField] private float partialOpenAngle = 12f;
    [SerializeField] private float fullOpenAngle = 90f;
    [SerializeField] private float rotationSpeed = 120f;

    [Header("Interaction Colliders")]
    [SerializeField] private Collider handleCollider;
    [SerializeField] private Collider backHandleCollider;
    [SerializeField] private Collider panelCollider;

    [Header("Body Pushing")]
    [SerializeField] private float pushSpeed = 45f;
    [SerializeField] private float minimumPushAngle = 5f;

    [Header("Door Audio")]
    [SerializeField] private AudioSource doorAudio;
    [SerializeField] private AudioClip fullyOpenSound;
    [SerializeField] private AudioClip fullyCloseSound;
    [Range(0f, 1f)][SerializeField] private float doorSoundVolume = 0.8f;

    private Quaternion closedRotation;
    private Vector3 closedForward;

    private float currentAngle = 0f;
    private float targetAngle = 0f;
    private float openingSign = -1f;

    public bool IsPassableForAI =>
        Mathf.Abs(currentAngle) >= 80f;

    void Awake()
    {
        closedRotation = transform.localRotation;
        closedForward = transform.forward;
    }

    void Update()
    {
        // Door audio triggers when movement reaches its endpoint, rather than when interaction begins.
        float previousAngle = Mathf.Abs(currentAngle);

        currentAngle = Mathf.MoveTowards(
            currentAngle,
            targetAngle,
            rotationSpeed * Time.deltaTime
        );

        transform.localRotation =
            closedRotation *
            Quaternion.Euler(0f, currentAngle, 0f);

        float angleNow = Mathf.Abs(currentAngle);
        const float arrivalTolerance = 0.05f;

        if (previousAngle < fullOpenAngle - arrivalTolerance &&
            angleNow >= fullOpenAngle - arrivalTolerance)
        {
            PlayDoorSound(fullyOpenSound);
        }

        if (previousAngle > arrivalTolerance &&
            angleNow <= arrivalTolerance &&
            Mathf.Abs(targetAngle) <= arrivalTolerance)
        {
            PlayDoorSound(fullyCloseSound);
        }
    }

    private void PlayDoorSound(AudioClip clip)
    {
        if (doorAudio != null && clip != null)
            doorAudio.PlayOneShot(clip, doorSoundVolume);
    }

    private void ChooseOpeningSide(Vector3 actorPosition)
    {
        Vector3 direction = actorPosition - transform.position;

        float side = Vector3.Dot(direction, closedForward);

        if (Mathf.Abs(side) > 0.05f)
        {
            openingSign = side > 0f ? 1f : -1f;
        }
    }

    public void Interact(Collider hitCollider, Vector3 actorPosition)
    {
        bool isHandle =
            hitCollider == handleCollider ||
            hitCollider == backHandleCollider;

        if (isHandle)
        {
            if (Mathf.Abs(targetAngle) < 0.5f)
            {
                ChooseOpeningSide(actorPosition);
                OpenSlightly();
            }
            else
            {
                CloseDoor();
            }
        }
        else if (hitCollider == panelCollider)
        {
            if (Mathf.Abs(targetAngle) >= fullOpenAngle - 0.5f)
            {
                CloseDoor();
            }
            else
            {

                if (Mathf.Abs(targetAngle) < 0.5f)
                    ChooseOpeningSide(actorPosition);

                OpenFully();
            }
        }
    }

    public void OpenSlightly()
    {
        targetAngle = openingSign * partialOpenAngle;
    }

    public void OpenFully()
    {
        targetAngle = openingSign * fullOpenAngle;
    }

    public void OpenForActor(Vector3 actorPosition)
    {
        if (Mathf.Abs(targetAngle) < 0.5f)
            ChooseOpeningSide(actorPosition);

        OpenFully();
    }

    public void CloseDoor()
    {
        targetAngle = 0f;
    }

    public void PushDoor(Vector3 moveDirection, Collider hitCollider)
    {
        bool isDoorCollider =
            hitCollider == panelCollider ||
            hitCollider == handleCollider ||
            hitCollider == backHandleCollider;

        if (!isDoorCollider)
            return;

        if (Mathf.Abs(targetAngle) < partialOpenAngle - 0.5f)
            return;

        if (Mathf.Abs(currentAngle) < minimumPushAngle)
            return;

        Vector3 pushDirection = moveDirection;
        pushDirection.y = 0f;

        if (pushDirection.sqrMagnitude < 0.001f)
            return;

        pushDirection.Normalize();

        Vector3 openingDirection = -openingSign * closedForward;

        float pushAmount = Vector3.Dot(
            pushDirection,
            openingDirection
        );

        if (pushAmount < 0.15f)
            return;

        float newAngle = Mathf.Min(
            fullOpenAngle,
            Mathf.Abs(targetAngle) +
            pushSpeed * pushAmount * Time.deltaTime
        );

        targetAngle = openingSign * newAngle;
    }
    // Only the panel of a fully closed door accepts a breaching charge.
    public bool CanPlaceBreachCharge(Collider hitCollider)
    {
        return hitCollider == panelCollider &&
               Mathf.Abs(targetAngle) < 0.5f &&
               Mathf.Abs(currentAngle) < 1f;
    }

    public string GetInteractionPrompt(Collider hitCollider)
    {
        if (hitCollider == handleCollider ||
            hitCollider == backHandleCollider)
        {
            return Mathf.Abs(targetAngle) < 0.5f
                ? "[F] PEEK"
                : "[F] CLOSE";
        }

        if (hitCollider == panelCollider)
        {
            return Mathf.Abs(targetAngle) >= fullOpenAngle - 0.5f
                ? "[F] CLOSE"
                : "[F] OPEN";
        }

        return "";
    }

}
