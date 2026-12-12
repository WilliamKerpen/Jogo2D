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
    private RectTransform familyPanel;
    private static bool bagVisible = true;
    private RectTransform bag;
    private RectTransform equipment;
    private RectTransform redDot;
    private Image targetCursor;
    private Text weight;
    private Text hint;
    private Text mission;
    private readonly Text[] familyHealth = new Text[2];
    private readonly Image[] familyFills = new Image[2];
    private Vector2? aimPoint;
    private Camera worldCamera;
    private Button pauseButton;
    private GameMenuPanel pausePanel;
    private Text saveStatus;

    // Cria o Canvas da interface de sobrevivência e o vincula ao jogador.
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
#if UNITY_WEBGL
        if (WebTouchControls.Enabled)
            hud.BuildTouchControls();
#endif
        return hud;
    }

    // Monta as barras de estado, a mochila, os equipamentos, a mira e os controles de pausa.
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
        bag.gameObject.SetActive(bagVisible);
        var bagTitle = Label(bag, "Mochila [Tab]", 14, 6, 139, 27, 20, FontStyle.Bold);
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

        var bagHelp = Label(bag, "Esquerdo  usar  ·  Direito  soltar", 14, 245, 292, 22, 14);
        bagHelp.color = MutedColor;
#if UNITY_WEBGL
        if (WebTouchControls.Enabled)
        {
            bagTitle.text = "Mochila";
            bagHelp.text = "Toque para usar ou segure para soltar";
        }
#endif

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

#if UNITY_WEBGL
    internal WebTouchControls TouchControls { get; private set; }

    // Amplia as áreas de toque e mantém os botões da interface à frente da superfície de jogo.
    private void BuildTouchControls()
    {
        var root = (RectTransform)transform;
        var surface = SceneCard.Place(root, "Toques no cenário", Vector2.zero, Vector2.one);
        surface.SetAsFirstSibling();
        Paint(surface, Color.clear).raycastTarget = true;
        TouchControls = surface.gameObject.AddComponent<WebTouchControls>();
        var center = new Vector2(0.5f, 0.5f);
        // Deixa livre a faixa inferior da rua onde o jogador começa a primeira fase.
        var pad = Box(surface, "Direcional", Vector2.zero, center, new Vector2(148, 278), 232, 232);
        var shade = new Color32(12, 21, 28, 155);
        Paint(Box(pad, "Centro", center, center, Vector2.zero, 86, 86), shade);
        for (int i = 0; i < 4; i++)
        {
            var arm = Box(pad, "Direção", center, new Vector2(0.5f, 0), Vector2.zero, 86, 110);
            arm.localRotation = Quaternion.Euler(0, 0, i * 90);
            Paint(Box(arm, "Base", center, center, new Vector2(0, 21.5f), 86, 67), shade);
            for (int step = 0; step < 3; step++)
                Paint(Box(arm, "Seta", center, center, new Vector2(0, 31 - step * 9), 10 + step * 18, 9),
                    new Color32(232, 247, 237, 195));
        }
        var knob = Box(pad, "Controle", center, center, Vector2.zero, 62, 62);
        Paint(knob, new Color32(162, 216, 195, 175));
        Paint(Box(knob, "Centro", center, center, Vector2.zero, 42, 42), new Color32(31, 57, 57, 150));
        TouchControls.Initialize(this, pad, knob);

        var corner = Vector2.right;
        var pause = (RectTransform)pauseButton.transform;
        pause.anchorMin = pause.anchorMax = pause.pivot = corner;
        pause.sizeDelta = new Vector2(158, 76);
        pause.anchoredPosition = new Vector2(-32, 32);
        pauseButton.GetComponentInChildren<Text>().text = "Pausar";
        var toggle = SceneCard.AddButton(root, font, "Mochila", () =>
        {
            if (pausePanel != null || !player.IsAlive)
                return;
            bagVisible = !bagVisible;
            bag.gameObject.SetActive(bagVisible);
        }, corner, corner);
        var button = (RectTransform)toggle.transform;
        button.pivot = corner;
        button.sizeDelta = pause.sizeDelta;
        button.anchoredPosition = new Vector2(-32, 122);

        bag.localScale = Vector3.one * 1.25f;
        equipment.localScale = Vector3.one * 1.06f;
        var collect = (RectTransform)hint.transform.parent;
        collect.sizeDelta = new Vector2(390, 82);
        collect.anchoredPosition = new Vector2(0, 32);
        hint.rectTransform.sizeDelta = collect.sizeDelta;
        hint.fontSize = 24;
    }

    // Localiza o item sob o dedo sem alterar a mochila até o fim do gesto.
    internal SurvivalItem ItemAt(Vector2 point)
    {
        if (bag.gameObject.activeInHierarchy)
            for (int i = 0; i < player.Backpack.Count && i < slots.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].Rect, point))
                    return player.Backpack[i];
        return null;
    }

    // Trata a coleta e a escolha de equipamento antes de permitir um ataque no cenário.
    internal bool HandleTouch(Vector2 point)
    {
        if (!player.IsAlive || pausePanel != null)
            return true;
        if (hint.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(hint.rectTransform, point))
        {
            TouchControls.CollectRequested = true;
            return true;
        }
        for (int i = 0; i < weaponTiles.Length; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(weaponTiles[i].rectTransform, point))
                continue;
            var weapon = (Player.WeaponType)i;
            if (weapon == Player.WeaponType.Fist || player.EquippedItem(weapon) != null)
                player.currentWeapon = weapon;
            return true;
        }
        return HandlePointer(point, false, false) || (mission != null && mission.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint(mission.rectTransform, point));
    }
#endif

    // Cria a barra e o texto numérico de um atributo do jogador.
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

    // Atualiza o aviso com a orientação atual da missão.
    public void SetMissionText(string text)
    {
        if (mission == null)
        {
            var panel = Panel((RectTransform)transform, "Missão", new Vector2(0.5f, 1),
                new Vector2(0, -94), 344, 36);
            mission = Label(panel, "", 0, 0, 344, 36, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        mission.text = text;
        mission.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    // Cria o painel da família no primeiro uso e atualiza a vida das duas acompanhantes.
    public void SetFamilyHealth(int wife, int wifeMaximum, int daughter, int daughterMaximum)
    {
        if (familyHealth[0] == null)
        {
            var topLeft = new Vector2(0, 1);
            familyPanel = Panel((RectTransform)transform, "Família", topLeft, new Vector2(20, -160), 216, 104);
            AddFamilyMeter(0, "Esposa", 8);
            AddFamilyMeter(1, "Filha", 53);

            // Monta a barra de vida de uma acompanhante dentro do painel da família.
            void AddFamilyMeter(int index, string name, float top)
            {
                Label(familyPanel, name, 14, top, 105, 22, 16, FontStyle.Bold);
                familyHealth[index] = Label(familyPanel, "", 119, top, 83, 22, 14,
                    alignment: TextAnchor.MiddleRight);
                var track = Box(familyPanel, $"Vida de {name}", topLeft, topLeft, new Vector2(14, -top - 25), 188, 7);
                Paint(track, SlotColor);
                familyFills[index] = Paint(Box(track, "Barra", topLeft, topLeft, Vector2.zero, 188, 7),
                    new Color32(222, 93, 84, 255));
            }
        }

        UpdateFamilyMeter(0, wife, wifeMaximum);
        UpdateFamilyMeter(1, daughter, daughterMaximum);
    }

    // Ajusta o preenchimento e o texto da barra de vida da acompanhante.
    private void UpdateFamilyMeter(int index, int health, int maximum)
    {
        familyHealth[index].text = $"{health}/{maximum}";
        familyFills[index].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 188f * health / maximum);
    }

    // Trata o uso e o descarte de itens na mochila aberta e informa se a interface deve consumir o clique.
    public bool HandlePointer(Vector2 pointer, bool leftClick, bool rightClick)
    {
        if (bag.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(bag, pointer))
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
            || (familyPanel != null && RectTransformUtility.RectangleContainsScreenPoint(familyPanel, pointer))
            || RectTransformUtility.RectangleContainsScreenPoint(equipment, pointer)
            || RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, pointer)
            || (!string.IsNullOrEmpty(hint.text)
                && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)hint.transform, pointer));
    }

    // Guarda a posição da mira e o ícone que identifica o alvo sob o cursor.
    public void SetAim(Vector2? point, Sprite cursorIcon)
    {
        aimPoint = point;
        targetCursor.sprite = cursorIcon;
    }

    // Alterna a pausa com Esc e a visibilidade da mochila com Tab durante a partida.
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (pausePanel == null)
                Pause();
            else
                Resume();
        }
        else if (keyboard.tabKey.wasPressedThisFrame && pausePanel == null && player.IsAlive && Time.timeScale > 0f)
        {
            bagVisible = !bagVisible;
            bag.gameObject.SetActive(bagVisible);
        }
    }

    // Suspende o tempo e o áudio e abre o menu com as opções de retomar, salvar e sair.
    private void Pause()
    {
        if (!player.IsAlive || pausePanel != null)
            return;

#if UNITY_WEBGL
        TouchControls?.CancelTouches();
#endif
        Time.timeScale = 0f;
        AudioListener.pause = true;
        pauseButton.interactable = false;
        pausePanel = new GameMenuPanel((RectTransform)transform, font, "Jogo pausado");
        pausePanel.Button("Retomar", 0.62f, Resume).Select();
        pausePanel.Button("Salvar jogo", 0.44f, Save);
        pausePanel.Button("Voltar ao menu", 0.26f, ReturnToMenu);
        saveStatus = pausePanel.Label("", 0.07f, 0.21f, 18);
    }

    // Tenta gravar a partida e mostra o resultado no painel de pausa.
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

    // Fecha o painel de pausa e reativa os controles e o relógio do jogo.
    private void Resume()
    {
        pausePanel.Root.SetActive(false);
        Destroy(pausePanel.Root);
        pausePanel = null;
        pauseButton.interactable = true;
        RestoreGameClock();
    }

    // Restaura o tempo e o áudio antes de carregar o menu principal.
    private void ReturnToMenu()
    {
        Resume();
        SceneManager.LoadScene("Menu");
    }

    // Retoma a passagem do tempo e a reprodução dos sons do jogo.
    private static void RestoreGameClock()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Atualiza os indicadores, os itens, os equipamentos e a posição da mira após as ações do jogador.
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

    // Restaura o cursor e desfaz a pausa se a interface for removida com o menu aberto.
    private void OnDestroy()
    {
        if (pausePanel != null)
            RestoreGameClock();
        Cursor.visible = true;
    }

    // Ajusta a largura da barra e exibe o valor atual do atributo em relação ao máximo.
    private void UpdateMeter(int index, float value, int maximum)
    {
        fills[index].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 188 * value / maximum);
        values[index].text = $"{Mathf.CeilToInt(value)} / {maximum}";
    }

    // Atualiza a aparência do espaço de equipamento conforme a disponibilidade e a seleção.
    private void UpdateWeapon(int index, bool owned)
    {
        weaponKeys[index].color = owned ? TextColor : MutedColor;
        weaponIcons[index].color = owned ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        weaponTiles[index].color = (int)player.currentWeapon == index ? SelectedColor : SlotColor;
    }

    // Cria um painel com fundo na posição e no tamanho indicados.
    private RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 position,
        float width, float height)
    {
        var rect = Box(parent, name, anchor, anchor, position, width, height);
        Paint(rect, PanelColor);
        return rect;
    }

    // Posiciona e dimensiona um elemento da interface em relação ao seu painel de origem.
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

    // Adiciona uma imagem ao elemento e aplica a cor indicada.
    private static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // Cria um texto na posição indicada e configura sua fonte e seu alinhamento.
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
