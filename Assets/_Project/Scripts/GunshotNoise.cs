using System;
using UnityEngine;

public static class GunshotNoise
{
    // Publish gunshot position and hearing radius to AI listeners.
    public static event Action<Vector3, float> OnGunshot;

    public static void Emit(Vector3 position, float radius)
    {
        OnGunshot?.Invoke(position, radius);
    }
}
