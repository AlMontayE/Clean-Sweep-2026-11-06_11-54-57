
using UnityEngine;

public class DamageHitbox : MonoBehaviour
{
    public enum HitArea
    {
        Head,
        Chest,
        Stomach,
        Arm,
        Leg
    }

    [SerializeField] private HitArea hitArea;

    public int Damage
    {
        get
        {
            switch (hitArea)
            {
                case HitArea.Head:
                    return 100;

                case HitArea.Chest:
                    return 55;

                case HitArea.Stomach:
                    return 40;

                case HitArea.Arm:
                    return 25;

                case HitArea.Leg:
                    return 20;

                default:
                    return 0;
            }
        }
    }
}
