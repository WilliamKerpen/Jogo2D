using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MenuController : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private AudioClip playSound;
    [SerializeField, Min(0f)] private float revealDelay = 1f;
    private Button commandsButton;
    private Button loadButton;
    private Button returnFocus;
    private GameMenuPanel dialog;
    private Font font;

    private IEnumerator Start()
    {
        playButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(revealDelay);
        playButton.gameObject.SetActive(true);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        commandsButton = CreateOption("Comandos", -101f, ShowCommands);
        loadButton = CreateOption("Carregar jogo", -159f, ShowLoad);
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    private void Update()
    {
        if (dialog != null && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            CloseDialog();
    }

    private Button CreateOption(string caption, float y, UnityEngine.Events.UnityAction action)
    {
        var center = new Vector2(0.5f, 0.5f);
        var button = SceneCard.AddButton((RectTransform)playButton.transform.parent, font, caption, action,
            center, center);
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(280f, 48f);
        return button;
    }

    private void ShowCommands()
    {
        OpenDialog("Comandos", commandsButton);
        dialog.Label("WASD ou setas  ·  Mover\nAnalógico esquerdo  ·  Mover\nMouse  ·  Mirar\nClique esquerdo  ·  Atacar, atirar ou usar item\nClique direito na mochila  ·  Soltar item\nE  ·  Coletar item próximo\n1 / 2 / 3  ·  Punhos / Pé de cabra / Pistola\nEsc  ·  Pausar ou retomar",
            0.22f, 0.81f, 19);
        dialog.Button("Voltar", 0.06f, CloseDialog).Select();
    }

    private void ShowLoad()
    {
        OpenDialog("Carregar jogo", loadButton);
        var checkpoint = GameSave.Read();
        if (checkpoint == null)
        {
            dialog.Label("Nenhum jogo salvo.", 0.36f, 0.76f, 22);
            dialog.Button("Voltar", 0.06f, CloseDialog).Select();
            return;
        }

        string phase = checkpoint.Scene.Replace("Fase", "Fase ");
        dialog.Label($"{phase}\nSalvo em {checkpoint.SavedAt}", 0.40f, 0.76f, 22);
        dialog.Button("Carregar", 0.23f, () => GameSave.Load(checkpoint)).Select();
        dialog.Button("Voltar", 0.06f, CloseDialog);
    }

    private void OpenDialog(string title, Button focus)
    {
        returnFocus = focus;
        SetMainButtons(false);
        dialog = new GameMenuPanel((RectTransform)playButton.transform.parent, font, title);
    }

    private void CloseDialog()
    {
        dialog.Root.SetActive(false);
        Destroy(dialog.Root);
        dialog = null;
        SetMainButtons(true);
        returnFocus.Select();
    }

    private void SetMainButtons(bool interactable)
    {
        playButton.interactable = interactable;
        commandsButton.interactable = interactable;
        loadButton.interactable = interactable;
    }

    public void Play()
    {
        if (!playButton.interactable)
        {
            return;
        }

        SetMainButtons(false);
        GameSave.BeginRun();

        // Let the thunder finish while the intro is already on screen.
        var soundObject = new GameObject("Play Button Sound");
        DontDestroyOnLoad(soundObject);
        var source = soundObject.AddComponent<AudioSource>();
        source.PlayOneShot(playSound);
        Destroy(soundObject, playSound.length);

        SceneManager.LoadScene("IntroCutscene");
    }
}
