using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public sealed class CutsceneManage : MonoBehaviour
{
    [SerializeField] private Image illustration;
    [SerializeField] private Text objective;
    [SerializeField] private Sprite message;
    [SerializeField] private Sprite listening;
    [SerializeField] private Sprite scare;
    [SerializeField] private AudioClip office;
    [SerializeField] private AudioClip phone;
    [SerializeField] private AudioClip sirens;
    [SerializeField] private AudioClip screams;
    [SerializeField] private AudioClip windowOpening;
    [SerializeField] private AudioClip horrorTheme;
    [SerializeField] private string nextScene = "Fase1";

    private IEnumerator Start()
    {
        var audioSource = GetComponent<AudioSource>();

        audioSource.PlayOneShot(office, 0.60f);
        yield return new WaitForSecondsRealtime(1.7f);

        audioSource.PlayOneShot(phone, 0.85f);
        yield return new WaitForSecondsRealtime(0.9f);

        Show(message);
        yield return new WaitForSecondsRealtime(10f);

        illustration.enabled = false;
        audioSource.Stop();
        audioSource.PlayOneShot(sirens, 0.55f);
        audioSource.PlayOneShot(screams, 0.60f);
        audioSource.PlayOneShot(horrorTheme, 0.30f);
        yield return new WaitForSecondsRealtime(0.3f);

        Show(listening);
        yield return new WaitForSecondsRealtime(6f);

        audioSource.PlayOneShot(windowOpening, 0.85f);
        yield return new WaitForSecondsRealtime(1.1f);

        Show(scare);
        yield return new WaitForSecondsRealtime(3.6f);

        illustration.enabled = false;
        audioSource.Stop();
        yield return new WaitForSecondsRealtime(0.4f);

        objective.enabled = true;
        yield return new WaitForSecondsRealtime(5f);

        SceneManager.LoadScene(nextScene);
    }

    private void Show(Sprite sprite)
    {
        illustration.sprite = sprite;
        illustration.enabled = true;
    }
}
