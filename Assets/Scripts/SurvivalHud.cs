using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public sealed class SurvivalHud : MonoBehaviour
{
    private static readonly Color PanelColor = new Color32(21, 25, 29, 239);
    private static readonly Color SlotColor = new Color32(39, 47, 52, 255);
    private static readonly Color SelectedColor = new Color32(54, 88, 75, 255);
    private static readonly Color TextColor = new Color32(236, 239, 234, 255);
    private static readonly Color MutedColor = new Color32(170, 185, 183, 255);

    private struct ItemSlot
    {
        public RectTransform Rect;
        public Image Icon;
        public Text Label;
    }

    private readonly Image[] fills = new Image[3];
    private readonly Text[] values = new Text[3];
    private readonly Image[] weaponTiles = new Image[3];
    private readonly Text[] weaponKeys = new Text[3];
    private readonly Image[] weaponIcons = new Image[3];
    private Text ammunition;
    private readonly ItemSlot[] slots = new ItemSlot[(int)(Player.Capacity / 0.5f)];
    private Player player;
    private Font font;
    private RectTransform vitals;
    private RectTransform bag;
    private RectTransform equipment;
    private RectTransform redDot;
    private Image targetCursor;
    private Text weight;
    private Text hint;
    private Text mission;
    private Vector2? aimPoint;
    private Camera worldCamera;
    private Button pauseButton;
    private GameMenuPanel pausePanel;
    private Text saveStatus;

    public static SurvivalHud Create(Player player, Sprite fistIcon, Sprite crowbarIcon, Sprite pistolIcon)
    {
        var root = new GameObject("Interface de sobrevivência", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, player.gameObject.scene);
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        root.GetComponent<Canvas>().sortingOrder = 10;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var hud = root.AddComponent<SurvivalHud>();
        SceneCard.EnsureEventSystem(root);
        hud.player = player;
        hud.worldCamera = Camera.main;
        hud.Build(new[] { fistIcon, crowbarIcon, pistolIcon });
        return hud;
    }

    private void Build(Sprite[] icons)
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root = (RectTransform)transform;
        var topLeft = new Vector2(0, 1);
        var topRight = Vector2.one;
        var topCenter = new Vector2(0.5f, 1);
        var bottom = new Vector2(0.5f, 0);

        vitals = Panel(root, "Sinais vitais", topLeft, new Vector2(20, -20), 216, 132);
        AddMeter(0, "Saúde", new Color32(222, 93, 84, 255));
        AddMeter(1, "Fome", new Color32(230, 174, 94, 255));
        AddMeter(2, "Sede", new Color32(95, 177, 222, 255));

        bag = Panel(root, "Mochila", topRight, new Vector2(-20, -20), 320, 274);
        Label(bag, "Mochila", 14, 6, 139, 27, 20, FontStyle.Bold);
        weight = Label(bag, "", 153, 6, 153, 27, 16, alignment: TextAnchor.MiddleRight);
        for (int i = 0; i < slots.Length; i++)
        {
            var rect = Box(bag, "Item", topLeft, topLeft,
                new Vector2(14 + (i % 4) * 74, -39 - (i / 4) * 51), 70, 48);
            Paint(rect, SlotColor);
            var icon = Paint(Box(rect, "Ícone", topLeft, topLeft, new Vector2(21, -4), 28, 22), Color.white);
            icon.preserveAspect = true;
            var label = Label(rect, "", 1, 25, 68, 21, 11, alignment: TextAnchor.MiddleCenter);
            slots[i] = new ItemSlot { Rect = rect, Icon = icon, Label = label };
        }

        Label(bag, "Esquerdo  usar  ·  Direito  soltar", 14, 245, 292, 22, 14).color = MutedColor;

        equipment = Panel(root, "Equipamento", topCenter, new Vector2(0, -20), 408, 66);
        for (int i = 0; i < weaponTiles.Length; i++)
        {
            var rect = Box(equipment, "Arma", topLeft, topLeft, new Vector2(8 + i * 133, -8), 126, 50);
            weaponTiles[i] = Paint(rect, SlotColor);
            weaponKeys[i] = Label(rect, (i + 1).ToString(), 10, 0, 20, 50, 15, FontStyle.Bold);
            var icon = Paint(Box(rect, "Ícone da arma", topLeft, topLeft, new Vector2(37, -6), 52, 38), Color.white);
            icon.sprite = icons[i];
            icon.preserveAspect = true;
            icon.enabled = icon.sprite != null;
            weaponIcons[i] = icon;
            if (i == (int)Player.WeaponType.Pistol)
                ammunition = Label(rect, "", 91, 0, 27, 50, 15, FontStyle.Bold, TextAnchor.MiddleRight);
        }

        var hintBox = Box(root, "Coleta", bottom, bottom, new Vector2(0, 20), 400, 32);
        Paint(hintBox, PanelColor);
        hint = Label(hintBox, "", 0, 0, 400, 32, 17, FontStyle.Bold, TextAnchor.MiddleCenter);

        redDot = Box(root, "Ponto de mira", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, 6, 6);
        Paint(redDot, new Color32(255, 64, 49, 255));
        redDot.gameObject.SetActive(false);
        targetCursor = Paint(Box(root, "Cursor de ataque", Vector2.zero, new Vector2(0.5f, 0.5f),
            Vector2.zero, 38, 38), Color.white);
        targetCursor.preserveAspect = true;
        targetCursor.enabled = false;

        pauseButton = SceneCard.AddButton(root, font, "Pausar [Esc]", Pause, Vector2.zero, Vector2.zero);
        var pauseRect = (RectTransform)pauseButton.transform;
        pauseRect.sizeDelta = new Vector2(158, 36);
        pauseRect.anchoredPosition = new Vector2(99, 38);
    }

    private void AddMeter(int index, string title, Color color)
    {
        float top = 8 + index * 40;
        Label(vitals, title, 14, top, 115, 22, 16, FontStyle.Bold);
        values[index] = Label(vitals, "", 123, top, 79, 22, 14, alignment: TextAnchor.MiddleRight);
        var topLeft = new Vector2(0, 1);
        var track = Box(vitals, title, topLeft, topLeft, new Vector2(14, -top - 25), 188, 7);
        Paint(track, SlotColor);
        fills[index] = Paint(Box(track, "Barra", topLeft, topLeft, Vector2.zero, 188, 7), color);
    }

    public void SetMissionText(string text)
    {
        if (mission == null)
        {
            var panel = Panel((RectTransform)transform, "Missão", new Vector2(0.5f, 1),
                new Vector2(0, -94), 344, 36);
            mission = Label(panel, "", 0, 0, 344, 36, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        mission.text = text;
    }

    public bool HandlePointer(Vector2 pointer, bool leftClick, bool rightClick)
    {
        if (RectTransformUtility.RectangleContainsScreenPoint(bag, pointer))
        {
            for (int i = 0; i < player.Backpack.Count && i < slots.Length; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(slots[i].Rect, pointer))
                    continue;

                if (leftClick)
                    player.UseItem(player.Backpack[i]);
                else if (rightClick)
                    player.DropItem(player.Backpack[i]);

                break;
            }

            return true;
        }

        return RectTransformUtility.RectangleContainsScreenPoint(vitals, pointer)
            || RectTransformUtility.RectangleContainsScreenPoint(equipment, pointer)
            || RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, pointer)
            || (!string.IsNullOrEmpty(hint.text)
                && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)hint.transform, pointer));
    }

    public void SetAim(Vector2? point, Sprite cursorIcon)
    {
        aimPoint = point;
        targetCursor.sprite = cursorIcon;
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true)
            return;

        if (pausePanel == null)
            Pause();
        else
            Resume();
    }

    private void Pause()
    {
        if (!player.IsAlive || pausePanel != null)
            return;

        Time.timeScale = 0f;
        AudioListener.pause = true;
        pauseButton.interactable = false;
        pausePanel = new GameMenuPanel((RectTransform)transform, font, "Jogo pausado");
        pausePanel.Button("Retomar", 0.62f, Resume).Select();
        pausePanel.Button("Salvar jogo", 0.44f, Save);
        pausePanel.Button("Voltar ao menu", 0.26f, ReturnToMenu);
        saveStatus = pausePanel.Label("", 0.07f, 0.21f, 18);
    }

    private void Save()
    {
        try
        {
            GameSave.Write(player);
            saveStatus.text = "Jogo salvo.";
        }
        catch (PlayerPrefsException)
        {
            saveStatus.text = "Não foi possível salvar o jogo.";
        }
    }

    private void Resume()
    {
        pausePanel.Root.SetActive(false);
        Destroy(pausePanel.Root);
        pausePanel = null;
        pauseButton.interactable = true;
        RestoreGameClock();
    }

    private void ReturnToMenu()
    {
        Resume();
        SceneManager.LoadScene("Menu");
    }

    private static void RestoreGameClock()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void LateUpdate()
    {
        UpdateMeter(0, player.Health, player.MaxHealth);
        UpdateMeter(1, player.Food, Player.NeedMaximum);
        UpdateMeter(2, player.Water, Player.NeedMaximum);
        weight.text = $"{player.CarriedWeight:0.0} / {Player.Capacity:0.#} kg";
        hint.text = player.PickupHint;
        hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(hint.text));

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            var item = i < player.Backpack.Count ? player.Backpack[i] : null;
            slot.Icon.enabled = item != null;
            slot.Icon.sprite = item?.Icon;
            slot.Label.text = item == null ? "" : item.Name;
        }

        var crowbar = player.EquippedItem(Player.WeaponType.Crowbar);
        var pistol = player.EquippedItem(Player.WeaponType.Pistol);
        UpdateWeapon(0, true);
        UpdateWeapon(1, crowbar != null);
        UpdateWeapon(2, pistol != null);
        ammunition.text = pistol == null ? "" : pistol.Ammo.ToString();

        bool aiming = pausePanel == null && aimPoint.HasValue && worldCamera != null;
        redDot.gameObject.SetActive(aiming);
        var mouse = Mouse.current;
        bool hasTargetCursor = pausePanel == null && targetCursor.sprite != null && mouse != null;
        targetCursor.enabled = hasTargetCursor;
        Cursor.visible = !aiming && !hasTargetCursor;
        if (hasTargetCursor && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
            mouse.position.ReadValue(), null, out var cursorPosition))
            targetCursor.rectTransform.localPosition = cursorPosition;
        if (aiming && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
            worldCamera.WorldToScreenPoint(aimPoint.Value), null, out var position))
            redDot.localPosition = position;
    }

    private void OnDestroy()
    {
        if (pausePanel != null)
            RestoreGameClock();
        Cursor.visible = true;
    }

    private void UpdateMeter(int index, float value, int maximum)
    {
        fills[index].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 188 * value / maximum);
        values[index].text = $"{Mathf.CeilToInt(value)} / {maximum}";
    }

    private void UpdateWeapon(int index, bool owned)
    {
        weaponKeys[index].color = owned ? TextColor : MutedColor;
        weaponIcons[index].color = owned ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        weaponTiles[index].color = (int)player.currentWeapon == index ? SelectedColor : SlotColor;
    }

    private RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 position,
        float width, float height)
    {
        var rect = Box(parent, name, anchor, anchor, position, width, height);
        Paint(rect, PanelColor);
        return rect;
    }

    private static RectTransform Box(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 position, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text Label(RectTransform parent, string title, float x, float y, float width, float height,
        int size, FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var topLeft = new Vector2(0, 1);
        var rect = Box(parent, "Texto", topLeft, topLeft, new Vector2(x, -y), width, height);
        var text = rect.gameObject.AddComponent<Text>();
        text.text = title;
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = TextColor;
        text.raycastTarget = false;
        return text;
    }
}
