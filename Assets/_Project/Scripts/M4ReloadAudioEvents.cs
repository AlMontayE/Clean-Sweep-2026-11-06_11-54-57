using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public class M4ReloadAudioEvents : MonoBehaviour
{
    [Header("Audio Source (from WeaponHolder/WeaponAudio)")]
    [SerializeField] private AudioSource weaponAudio;

    [Header("Reload Sound Clips")]
    [SerializeField] private AudioClip magOut;
    [SerializeField] private AudioClip magDraw;
    [SerializeField] private AudioClip magIn;
    [SerializeField] private AudioClip charge;

    [Header("Volume")]
    [Range(0f, 1f)]
    [SerializeField] private float reloadSfxVolume = 0.85f;

    public void SFX_MagOut() => Play(magOut);
    public void SFX_MagDraw() => Play(magDraw);
    public void SFX_MagIn() => Play(magIn);
    public void SFX_Charge() => Play(charge);

    private void Play(AudioClip clip)
    {
        if (weaponAudio != null && clip != null)
            weaponAudio.PlayOneShot(clip, reloadSfxVolume);
    }
}
