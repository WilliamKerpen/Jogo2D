using UnityEngine;

public sealed class PhaseAudio : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField] private AudioClip ambience;
    [SerializeField] private AudioClip punch;
    [SerializeField] private AudioClip crowbar;
    [SerializeField] private AudioClip pistol;
    [SerializeField] private AudioClip playerDamage;
    [SerializeField] private AudioClip zombieVoice;
    [SerializeField] private AudioClip zombieDeath;

    private AudioSource effects;

    private void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
    }

    private void Start()
    {
        PlayLoop(music, 0.27f);
        PlayLoop(ambience, 0.38f);
    }

    public void PlayAttack(Player.WeaponType weapon)
    {
        switch (weapon)
        {
            case Player.WeaponType.Crowbar:
                Play(crowbar, 0.68f);
                break;
            case Player.WeaponType.Pistol:
                Play(pistol, 0.8f);
                break;
            default:
                Play(punch, 0.65f);
                break;
        }
    }

    public void PlayDamage() => Play(playerDamage, 0.7f);
    public void PlayZombieDeath(float distance) => Play(zombieDeath, 0.72f * Attenuation(distance));
    public void PlayZombieArrival() => Play(zombieVoice, 0.6f);
    public void PlayZombieVoice(float distance) => Play(zombieVoice, 0.43f * Attenuation(distance));

    private static float Attenuation(float distance) => Mathf.Clamp01(1f - (distance - 1f) / 12f);

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null && volume > 0f)
            effects.PlayOneShot(clip, volume);
    }

    private void PlayLoop(AudioClip clip, float volume)
    {
        if (clip == null)
            return;

        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.loop = true;
        source.volume = volume;
        source.Play();
    }
}
