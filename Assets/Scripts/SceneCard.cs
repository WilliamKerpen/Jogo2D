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
    [SerializeField] private string nextScene;
    [SerializeField] private Texture2D firstImage;
    [SerializeField] private Texture2D secondImage;

    private static readonly Color Background = new Color32(16, 19, 23, 255);
    private static readonly Color TextColor = new Color32(246, 239, 222, 255);

    private Font font;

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

        if (firstImage != null)
        {
            var frame = Place(parent, "Moldura", new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.86f));
            var illustration = Place(frame, "Imagem", Vector2.zero, Vector2.one);
            var image = illustration.gameObject.AddComponent<RawImage>();
            image.texture = firstImage;
            var aspect = illustration.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = (float)firstImage.width / firstImage.height;

            Label(parent, title, new Vector2(0, 0.87f), new Vector2(1, 0.98f), 48, FontStyle.Bold);
            if (!string.IsNullOrEmpty(nextScene))
            {
                AddContinueButton(parent, font, () => SceneManager.LoadScene(nextScene));
                return;
            }

            AddButton(parent, font, "Reiniciar Fase 1", () => SceneManager.LoadScene("Fase1"),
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

        Label(parent, title, new Vector2(0, 0.53f), new Vector2(1, 0.67f), 64, FontStyle.Bold);
        Label(parent, subtitle, new Vector2(0, 0.40f), new Vector2(1, 0.52f), 38, FontStyle.Normal);
        AddContinueButton(parent, font, () => SceneManager.LoadScene(nextScene));
    }

    public static Button AddContinueButton(RectTransform parent, Font font, UnityAction onClick)
    {
        var button = AddButton(parent, font, "Continuar", onClick,
            new Vector2(0.40f, 0.05f), new Vector2(0.60f, 0.14f));
        button.Select();
        return button;
    }

    internal static void EnsureEventSystem(GameObject owner)
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(events, owner.scene);
    }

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

    internal static RectTransform Place(RectTransform parent, string label, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private void Label(RectTransform parent, string caption, Vector2 min, Vector2 max, int size, FontStyle style)
    {
        CreateLabel(parent, font, caption, min, max, size, style);
    }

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
