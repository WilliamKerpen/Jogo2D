using UnityEngine;

public sealed class PhaseAudio : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField] private AudioClip ambience;
    [SerializeField] private AudioClip punch;
    [SerializeField] private AudioClip crowbar;
    [SerializeField] private AudioClip pistol;
    [SerializeField] private AudioClip emptyPistol;
    [SerializeField] private AudioClip playerDamage;
    [SerializeField] private AudioClip zombieVoice;
    [SerializeField] private AudioClip zombieDeath;

    private AudioSource effects;

    // Cria a fonte de áudio usada pelos efeitos sonoros da fase.
    private void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
    }

    // Inicia a música e os sons do ambiente em repetição.
    private void Start()
    {
        PlayLoop(music, 0.27f);
        PlayLoop(ambience, 0.38f);
    }

    // Escolhe o efeito sonoro do ataque conforme a arma usada.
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

    // Toca o clique da pistola quando o jogador tenta disparar sem munição.
    public void PlayEmptyPistol() => Play(emptyPistol, 0.8f);

    // Reproduz o som de dano do jogador.
    public void PlayDamage() => Play(playerDamage, 0.7f);
    // Reproduz o som de morte do zumbi com volume ajustado à distância.
    public void PlayZombieDeath(float distance) => Play(zombieDeath, 0.72f * Attenuation(distance));
    // Toca a voz que anuncia a chegada de um zumbi.
    public void PlayZombieArrival() => Play(zombieVoice, 0.6f);
    // Reproduz a voz do zumbi com volume proporcional à proximidade.
    public void PlayZombieVoice(float distance) => Play(zombieVoice, 0.43f * Attenuation(distance));

    // Calcula quanto do volume original deve ser mantido em função da distância.
    private static float Attenuation(float distance) => Mathf.Clamp01(1f - (distance - 1f) / 12f);

    // Toca o efeito uma vez se houver um clipe e o volume for positivo.
    private void Play(AudioClip clip, float volume)
    {
        if (clip != null && volume > 0f)
            effects.PlayOneShot(clip, volume);
    }

    // Cria uma fonte independente para repetir o áudio no volume indicado.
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
