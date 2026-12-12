using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal sealed class GameMenuPanel
{
    private readonly RectTransform panel;
    private readonly Font font;
    internal GameObject Root { get; }

    // Monta o painel de diálogo com fundo e título dentro do elemento indicado.
    internal GameMenuPanel(RectTransform parent, Font font, string title)
    {
        this.font = font;
        var overlay = SceneCard.Place(parent, title, Vector2.zero, Vector2.one);
        Root = overlay.gameObject;
        overlay.gameObject.AddComponent<Image>().color = new Color32(9, 12, 14, 220);
        panel = SceneCard.Place(overlay, "Painel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        panel.sizeDelta = new Vector2(475, 390);
        panel.gameObject.AddComponent<Image>().color = new Color32(24, 29, 33, 255);
        Label(title, 0.83f, 0.97f, 32, FontStyle.Bold);
    }

    // Cria um texto no intervalo vertical indicado do painel.
    internal Text Label(string text, float bottom, float top, int size, FontStyle style = FontStyle.Normal)
    {
        return SceneCard.CreateLabel(panel, font, text, new Vector2(0.06f, bottom),
            new Vector2(0.94f, top), size, style);
    }

    // Cria um botão no painel e associa a ação que o clique executa.
    internal Button Button(string caption, float bottom, UnityAction action)
    {
        return SceneCard.AddButton(panel, font, caption, action,
            new Vector2(0.16f, bottom), new Vector2(0.84f, bottom + 0.12f));
    }
}
