using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerDoorPush : MonoBehaviour
{
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Check whether we collided with a door
        DoorController door =
            hit.collider.GetComponentInParent<DoorController>();

        if (door == null)
            return;

        // Tell the door which direction we're moving
        door.PushDoor(hit.moveDirection, hit.collider);
    }
}

