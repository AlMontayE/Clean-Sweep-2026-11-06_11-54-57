using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerDoorPush : MonoBehaviour
{
    void OnControllerColliderHit(ControllerColliderHit hit)
    {

        DoorController door =
            hit.collider.GetComponentInParent<DoorController>();

        if (door == null)
            return;

        door.PushDoor(hit.moveDirection, hit.collider);
    }
}
