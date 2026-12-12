using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public sealed class CutsceneManage : MonoBehaviour
{
    [SerializeField] private Image illustration;
    [SerializeField] private Sprite message;
    [SerializeField] private Sprite listening;
    [SerializeField] private Sprite scare;
    [SerializeField] private AudioClip office;
    [SerializeField] private AudioClip phone;
    [SerializeField] private AudioClip sirens;
    [SerializeField] private AudioClip screams;
    [SerializeField] private AudioClip windowOpening;
    [SerializeField] private AudioClip horrorTheme;
    [SerializeField] private string nextScene = "TituloFase1";

    private bool continueRequested;

    // Sincroniza as imagens e os sons da introdução com os cliques em Continuar e abre a próxima cena.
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

        SceneManager.LoadScene(nextScene);
    }

    // Descarta o clique anterior e aguarda um novo pedido para avançar.
    private IEnumerator WaitForContinue()
    {
        continueRequested = false;
        yield return new WaitUntil(() => continueRequested);
    }

    // Troca a ilustração da introdução e a torna visível.
    private void Show(Sprite sprite)
    {
        illustration.sprite = sprite;
        illustration.enabled = true;
    }
}
