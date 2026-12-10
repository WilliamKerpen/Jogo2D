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

    private bool continueRequested;

    private IEnumerator Start()
    {
        Cursor.visible = true;
        var canvas = illustration.GetComponentInParent<Canvas>().rootCanvas;
        if (!canvas.TryGetComponent<GraphicRaycaster>(out _))
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        SceneCard.AddContinueButton((RectTransform)canvas.transform, font, () => continueRequested = true);
        var audioSource = GetComponent<AudioSource>();

        audioSource.PlayOneShot(office, 0.60f);
        audioSource.PlayOneShot(phone, 0.85f);
        Show(message);
        yield return WaitForContinue();

        audioSource.Stop();
        audioSource.PlayOneShot(sirens, 0.55f);
        audioSource.PlayOneShot(screams, 0.60f);
        audioSource.PlayOneShot(horrorTheme, 0.30f);
        Show(listening);
        yield return WaitForContinue();

        audioSource.PlayOneShot(windowOpening, 0.85f);
        Show(scare);
        yield return WaitForContinue();

        illustration.enabled = false;
        audioSource.Stop();
        objective.enabled = true;
        yield return WaitForContinue();

        SceneManager.LoadScene(nextScene);
    }

    private IEnumerator WaitForContinue()
    {
        continueRequested = false;
        yield return new WaitUntil(() => continueRequested);
    }

    private void Show(Sprite sprite)
    {
        illustration.sprite = sprite;
        illustration.enabled = true;
    }
}
