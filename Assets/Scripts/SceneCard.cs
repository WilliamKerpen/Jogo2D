using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SceneCard : MonoBehaviour
{
    [SerializeField] private string title;
    [SerializeField] private string subtitle;
    [SerializeField] private Sprite objectiveIcon;
    [SerializeField] private string nextScene;
    [SerializeField] private Texture2D firstImage;
    [SerializeField] private Texture2D secondImage;
    [SerializeField] private AudioClip firstMusic;
    [SerializeField] private AudioClip secondMusic;
    [SerializeField] private string continueCaption = "Continuar";

    private static readonly Color Background = new Color32(16, 19, 23, 255);
    private static readonly Color TextColor = new Color32(246, 239, 222, 255);

    private Font font;

    // Monta o painel da cena com os textos, as imagens, a música e os botões configurados.
    private void Start()
    {
        Cursor.visible = true;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(root, gameObject.scene);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var parent = (RectTransform)root.transform;
        Place(parent, "Fundo", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>().color = Background;

        EnsureEventSystem(root);
        AudioSource soundtrack = null;
        if (firstMusic != null || secondMusic != null)
        {
            if (FindAnyObjectByType<AudioListener>() == null)
                root.AddComponent<AudioListener>();

            soundtrack = root.AddComponent<AudioSource>();
            soundtrack.playOnAwake = false;
            soundtrack.loop = true;
            soundtrack.volume = 0.6f;
            PlayMusic(soundtrack, firstMusic);
        }

        if (firstImage != null)
        {
            var frame = Place(parent, "Moldura", new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.86f));
            var illustration = Place(frame, "Imagem", Vector2.zero, Vector2.one);
            var image = illustration.gameObject.AddComponent<RawImage>();
            image.texture = firstImage;
            var aspect = illustration.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = (float)firstImage.width / firstImage.height;

            if (!string.IsNullOrEmpty(title))
                Label(parent, title, new Vector2(0, 0.87f), new Vector2(1, 0.98f), 48, FontStyle.Bold);
            if (!string.IsNullOrEmpty(nextScene))
            {
                bool showingSecond = false;
                AddContinueButton(parent, font, Advance, continueCaption);
                return;

                // Exibe a segunda imagem e troca a música quando disponível ou segue para a próxima cena.
                void Advance()
                {
                    if (showingSecond || secondImage == null)
                    {
                        SceneManager.LoadScene(nextScene);
                        return;
                    }

                    showingSecond = true;
                    image.texture = secondImage;
                    aspect.aspectRatio = (float)secondImage.width / secondImage.height;
                    PlayMusic(soundtrack, secondMusic);
                }
            }

            AddButton(parent, font, "Reiniciar Fase 1", () => SceneManager.LoadScene("TituloFase1"),
                new Vector2(0.29f, 0.05f), new Vector2(0.49f, 0.14f));
            AddButton(parent, font, "Menu", () => SceneManager.LoadScene("Menu"),
                new Vector2(0.51f, 0.05f), new Vector2(0.71f, 0.14f));

            if (secondImage != null)
            {
                var button = AddButton(parent, font, "Continuar", null,
                    new Vector2(0.73f, 0.05f), new Vector2(0.91f, 0.14f));
                button.onClick.AddListener(() =>
                {
                    image.texture = secondImage;
                    aspect.aspectRatio = (float)secondImage.width / secondImage.height;
                    button.gameObject.SetActive(false);
                });
            }
            return;
        }

        if (subtitle?.Contains("\n") == true)
        {
            Label(parent, title, new Vector2(0.08f, 0.73f), new Vector2(0.92f, 0.87f), 56, FontStyle.Bold);
            Label(parent, subtitle, new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.71f), 26, FontStyle.Normal);
        }
        else
        {
            float offset = 0f;
            if (objectiveIcon != null)
            {
                var icon = Place(parent, "Objetivo", new Vector2(0.25f, 0.55f), new Vector2(0.75f, 0.89f))
                    .gameObject.AddComponent<Image>();
                icon.sprite = objectiveIcon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                offset = 0.15f;
            }
            Label(parent, title, new Vector2(0, 0.53f - offset), new Vector2(1, 0.67f - offset), 64, FontStyle.Bold);
            Label(parent, subtitle, new Vector2(0, 0.40f - offset), new Vector2(1, 0.52f - offset), 38, FontStyle.Normal);
        }
        AddContinueButton(parent, font, () => SceneManager.LoadScene(nextScene), continueCaption);
    }

    // Interrompe a faixa atual e inicia a próxima se houver uma faixa configurada.
    private static void PlayMusic(AudioSource source, AudioClip clip)
    {
        if (source == null)
            return;

        source.Stop();
        source.clip = clip;
        if (clip != null)
            source.Play();
    }

    // Cria o botão de avanço e o seleciona para permitir a navegação pelo teclado ou controle.
    public static Button AddContinueButton(RectTransform parent, Font font, UnityAction onClick,
        string caption = "Continuar")
    {
        var button = AddButton(parent, font, caption, onClick,
            new Vector2(0.40f, 0.05f), new Vector2(0.60f, 0.14f));
        button.Select();
        return button;
    }

    // Cria o sistema de eventos da interface se a cena ainda não tiver um.
    internal static void EnsureEventSystem(GameObject owner)
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(events, owner.scene);
    }

    // Monta um botão com texto e associa a função que será chamada ao clicar.
    internal static Button AddButton(RectTransform parent, Font font, string caption, UnityAction onClick,
        Vector2 min, Vector2 max)
    {
        var rect = Place(parent, caption, min, max);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color32(56, 65, 70, 255);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        if (onClick != null)
            button.onClick.AddListener(onClick);
        CreateLabel(rect, font, caption, Vector2.zero, Vector2.one, 22, FontStyle.Bold);
        return button;
    }

    // Cria um elemento de interface dentro do painel e define sua área pelas âncoras indicadas.
    internal static RectTransform Place(RectTransform parent, string label, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    // Insere um texto no painel usando a fonte da cena.
    private void Label(RectTransform parent, string caption, Vector2 min, Vector2 max, int size, FontStyle style)
    {
        CreateLabel(parent, font, caption, min, max, size, style);
    }

    // Cria e configura o componente de texto e devolve a referência para ajustes posteriores.
    internal static Text CreateLabel(RectTransform parent, Font font, string caption, Vector2 min, Vector2 max,
        int size, FontStyle style)
    {
        var text = Place(parent, caption, min, max).gameObject.AddComponent<Text>();
        text.font = font;
        text.text = caption;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = TextColor;
        text.raycastTarget = false;
        return text;
    }
}
