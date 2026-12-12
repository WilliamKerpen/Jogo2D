#if UNITY_WEBGL
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Recebe os toques que não foram consumidos pelos botões do Canvas.
public sealed class WebTouchControls : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private static bool touched;
    internal static bool Enabled => Application.isMobilePlatform || touched;
    internal Vector2 Movement { get; private set; }
    internal Vector2? AttackPoint { get; private set; }
    internal bool CollectRequested { get; set; }

    private SurvivalHud hud;
    private RectTransform pad;
    private RectTransform knob;
    private int? movingFinger;
    private int? itemFinger;
    private SurvivalItem heldItem;
    private float heldSince;

    // Reconhece também tablets que solicitam a versão de computador do site.
    internal static void DetectTouch()
    {
        if (Touchscreen.current?.primaryTouch.press.isPressed == true)
            touched = true;
    }

    // Liga a superfície de toque ao direcional e à interface da fase.
    internal void Initialize(SurvivalHud owner, RectTransform baseRect, RectTransform handle)
    {
        hud = owner;
        pad = baseRect;
        knob = handle;
    }

    // Reserva um dedo para o movimento e deixa os demais livres para interagir com a fase.
    public void OnPointerDown(PointerEventData e)
    {
        if (Time.timeScale == 0f || e.button != PointerEventData.InputButton.Left)
            return;

        if (RectTransformUtility.RectangleContainsScreenPoint(pad, e.position))
        {
            if (!movingFinger.HasValue)
            {
                movingFinger = e.pointerId;
                OnDrag(e);
            }
            return;
        }

        var item = hud.ItemAt(e.position);
        if (item != null && !itemFinger.HasValue)
        {
            heldItem = item;
            itemFinger = e.pointerId;
            heldSince = Time.unscaledTime;
            return;
        }
        if (!hud.HandleTouch(e.position))
            AttackPoint = e.position;
    }

    // Converte a distância ao centro do direcional em movimento limitado ao raio do controle.
    public void OnDrag(PointerEventData e)
    {
        if (movingFinger != e.pointerId || Time.timeScale == 0f)
            return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, e.position, null, out var delta);
        float radius = (pad.rect.width - knob.rect.width) * 0.5f;
        knob.anchoredPosition = Vector2.ClampMagnitude(delta, radius);
        Movement = delta.sqrMagnitude < 64f ? Vector2.zero : knob.anchoredPosition / radius;
    }

    // Um toque curto usa o item. Segurar e soltar sobre o mesmo item o deixa no chão.
    public void OnPointerUp(PointerEventData e)
    {
        if (movingFinger == e.pointerId)
        {
            movingFinger = null;
            Movement = knob.anchoredPosition = Vector2.zero;
        }
        if (itemFinger != e.pointerId)
            return;
        itemFinger = null;
        if (Time.timeScale > 0f && hud.ItemAt(e.position) == heldItem)
        {
            bool drop = Time.unscaledTime - heldSince >= 0.55f;
            hud.HandlePointer(e.position, !drop, drop);
        }
        heldItem = null;
    }

    // Evita repetir ações no quadro seguinte enquanto o dedo continua na tela.
    internal void ClearRequests()
    {
        AttackPoint = null;
        CollectRequested = false;
    }

    // Cancela os gestos pendentes quando o jogo é pausado ou perde o foco.
    internal void CancelTouches()
    {
        ClearRequests();
        movingFinger = itemFinger = null;
        heldItem = null;
        Movement = knob.anchoredPosition = Vector2.zero;
    }

    // Impede que o direcional fique pressionado ao alternar entre aplicativos.
    private void OnApplicationFocus(bool focused)
    {
        if (!focused && knob != null)
            CancelTouches();
    }
}
#endif
