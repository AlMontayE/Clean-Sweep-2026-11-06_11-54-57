using System;
using UnityEngine;

public static class GunshotNoise
{
    // Event that enemies can listen to
    public static event Action<Vector3, float> OnGunshot;

    // Broadcast the gunshot's position and hearing range
    public static void Emit(Vector3 position, float radius)
    {
        OnGunshot?.Invoke(position, radius);
    }
}
