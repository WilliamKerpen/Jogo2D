using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MenuController : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private AudioClip playSound;
    [SerializeField, Min(0f)] private float revealDelay = 1f;

    private IEnumerator Start()
    {
        playButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(revealDelay);
        playButton.gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    public void Play()
    {
        if (!playButton.interactable)
        {
            return;
        }

        playButton.interactable = false;

        // Let the thunder finish while the intro is already on screen.
        var soundObject = new GameObject("Play Button Sound");
        DontDestroyOnLoad(soundObject);
        var source = soundObject.AddComponent<AudioSource>();
        source.PlayOneShot(playSound);
        Destroy(soundObject, playSound.length);

        SceneManager.LoadScene("IntroCutscene");
    }
}
