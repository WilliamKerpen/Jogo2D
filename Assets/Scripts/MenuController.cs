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
    private Button quitButton;
    private Button returnFocus;
    private GameMenuPanel dialog;
    private Font font;

    // Aguarda a apresentação inicial, exibe as opções e seleciona o botão Jogar.
    private IEnumerator Start()
    {
        playButton.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(revealDelay);
        playButton.gameObject.SetActive(true);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        commandsButton = CreateOption("Comandos", Vector2.one, new Vector2(-230f, -24f), 160f, ShowCommands);
        loadButton = CreateOption("Carregar jogo", Vector2.one, new Vector2(-24f, -24f), 190f, ShowLoad);
        quitButton = CreateOption("Sair", Vector2.zero, new Vector2(24f, 24f), 180f, QuitGame);
#if UNITY_WEBGL
        quitButton.gameObject.SetActive(false);
        if (WebTouchControls.Enabled)
            ResizeTouchMenu();
#endif
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    // Fecha o diálogo aberto quando o jogador pressiona Esc.
    private void Update()
    {
#if UNITY_WEBGL
        if (!WebTouchControls.Enabled)
        {
            WebTouchControls.DetectTouch();
            if (WebTouchControls.Enabled && commandsButton != null)
                ResizeTouchMenu();
        }
#endif
        if (dialog != null && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            CloseDialog();
    }

#if UNITY_WEBGL
    // Amplia o menu nos celulares sem mudar a resolução da cena no Windows.
    private void ResizeTouchMenu()
    {
        var scaler = playButton.GetComponentInParent<CanvasScaler>();
        if (scaler == null)
            return;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }
#endif

    // Cria uma opção do menu e define seu tamanho, sua posição e a ação do clique.
    private Button CreateOption(string caption, Vector2 anchor, Vector2 position, float width,
        UnityEngine.Events.UnityAction action)
    {
        var button = SceneCard.AddButton((RectTransform)playButton.transform.parent, font, caption, action,
            anchor, anchor);
        var rect = (RectTransform)button.transform;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, 54f);
        return button;
    }

    // Exibe os controles do jogo e a orientação sobre o uso do kit médico na fase 5.
    private void ShowCommands()
    {
        OpenDialog("Comandos", commandsButton);
#if UNITY_WEBGL
        if (WebTouchControls.Enabled)
        {
            dialog.Label("Jogue com o celular na horizontal.\n\nArraste o direcional para andar.\nToque no cenário para atacar ou atirar.\nToque na barra superior para trocar de arma.\nUse Coletar ao se aproximar de um item.\nNa mochila, toque para usar ou equipar.\nSegure e solte para deixar o item no chão.",
                0.22f, 0.81f, 19);
            dialog.Button("Voltar", 0.06f, CloseDialog).Select();
            return;
        }
#endif
        dialog.Label("WASD, setas ou analógico esquerdo  ·  Mover\nMouse  ·  Mirar / Roda  ·  Trocar arma\nClique esquerdo  ·  Atacar, atirar ou usar item\nClique direito na mochila  ·  Soltar item\nE  ·  Coletar item     Tab  ·  Abrir/fechar mochila\n1 / 2 / 3  ·  Punhos / Pé de cabra / Pistola\nEsc  ·  Pausar ou retomar\nNa fase 5, o kit médico prioriza quem estiver\nmais ferido por perto.",
            0.22f, 0.81f, 19);
        dialog.Button("Voltar", 0.06f, CloseDialog).Select();
    }

    // Mostra a fase e a data da partida salva ou informa que não há salvamento.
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

    // Desativa os botões principais e guarda qual deles deve recuperar o foco ao fechar o diálogo.
    private void OpenDialog(string title, Button focus)
    {
        returnFocus = focus;
        SetMainButtons(false);
        dialog = new GameMenuPanel((RectTransform)playButton.transform.parent, font, title);
    }

    // Remove o diálogo, reativa o menu e devolve o foco ao botão de origem.
    private void CloseDialog()
    {
        dialog.Root.SetActive(false);
        Destroy(dialog.Root);
        dialog = null;
        SetMainButtons(true);
        returnFocus.Select();
    }

    // Habilita ou bloqueia a interação com os botões principais.
    private void SetMainButtons(bool interactable)
    {
        playButton.interactable = interactable;
        commandsButton.interactable = interactable;
        loadButton.interactable = interactable;
        quitButton.interactable = interactable;
    }

    // Encerra o jogo compilado ou interrompe a execução no editor da Unity.
    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Inicia uma partida e abre a introdução sem interromper o som do botão Jogar.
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
