using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    public enum WeaponType { Fist, Crowbar, Pistol }

    [SerializeField] private float speed = 5f;
    [SerializeField] private int health = 100;
    public WeaponType currentWeapon = WeaponType.Fist;

    [SerializeField] private float punchDuration = 0.4f;
    [SerializeField] private float crowbarDuration = 0.5f;
    [SerializeField] private float shootDuration = 0.3f;
    [SerializeField] private float hitDuration = 0.4f;
    [SerializeField] private Animator anim;
    [SerializeField] private Sprite fistCursor;
    [SerializeField] private Sprite crowbarCursor;
    [SerializeField] private Sprite pistolCursor;
    [SerializeField] private Sprite pistolIcon;
    [SerializeField] private string deathScene = "Morte";

    private const int PunchDamage = 22;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Camera worldCamera;
    private Rect? movementBounds;
    private GroundPath groundPath;
    private Vector2 movement;
    private float actionTime;
    private ActionState action;
    [System.Serializable]
    internal sealed class TransferState
    {
        public int Health;
        public int MaxHealth;
        public float Food;
        public float Water;
        public float DeprivationTime;
        public SurvivalItem[] Backpack;
        public int CrowbarIndex;
        public int PistolIndex;
        public WeaponType Weapon;
        public bool FacingLeft;
    }

    private int maxHealth;
    private SurvivalHud hud;
    private Zombie highlighted;
    private SurvivalItem equippedCrowbar;
    private SurvivalItem equippedPistol;
    private float deprivationTime;
    private readonly List<SurvivalItem> backpack = new List<SurvivalItem>();
    private readonly List<RaycastHit2D> shotHits = new List<RaycastHit2D>();
    private readonly List<Collider2D> meleeHits = new List<Collider2D>();
    private readonly List<Collider2D> pickupHits = new List<Collider2D>();
    private readonly ContactFilter2D aimFilter = new ContactFilter2D { useTriggers = true };

    private const float ShotRange = 9f;
    public const int NeedMaximum = 100;
    public const float Capacity = 8f;
    public int Health => health;
    public int MaxHealth => maxHealth;
    public float Food { get; private set; } = NeedMaximum;
    public float Water { get; private set; } = NeedMaximum;
    public float CarriedWeight { get; private set; }
    public IReadOnlyList<SurvivalItem> Backpack => backpack;
    public string PickupHint { get; private set; }
    internal GameSave.Checkpoint RestoredCheckpoint { get; private set; }
    internal FamilyEscort Family { get; private set; }

    // Vincula ao jogador o grupo de acompanhantes da fase.
    internal void SetFamily(FamilyEscort family) => Family = family;

    // Ajusta a posição informada aos limites da área de movimento da rua.
    internal Vector2 ClampStreetPosition(Vector2 position)
    {
        if (movementBounds is Rect bounds)
        {
            position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax);
            position.y = Mathf.Clamp(position.y, bounds.yMin, bounds.yMax);
        }
        return position;
    }

    // Envia a vida atual e máxima das acompanhantes para as barras da interface.
    internal void SetFamilyHealth(int wife, int wifeMaximum, int daughter, int daughterMaximum)
    {
        hud.SetFamilyHealth(wife, wifeMaximum, daughter, daughterMaximum);
    }

    // Encerra a partida ao aplicar ao jogador o dano equivalente à vida restante.
    internal void FailEscort() => ApplyDamage(health);

    // Atualiza a orientação da missão exibida na tela.
    public void SetMissionText(string text)
    {
        hud.SetMissionText(text);
    }

    private enum ActionState { None, Punch, Crowbar, Shoot, Hit }

    public bool IsAlive => health > 0;
    internal PhaseAudio Audio { get; private set; }

    // Obtém os componentes do personagem e a câmera e registra a vida máxima inicial.
    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        sprite = anim.GetComponent<SpriteRenderer>();
        worldCamera = Camera.main;
        maxHealth = health;
    }

    // Cria a interface de sobrevivência e recupera a posição, os atributos e a mochila de uma partida carregada.
    public void EnableSurvival()
    {
        if (hud != null)
            return;

        Audio = FindAnyObjectByType<PhaseAudio>();
        hud = SurvivalHud.Create(this, fistCursor, crowbarCursor, pistolIcon);
        RestoredCheckpoint = GameSave.TakePending(gameObject.scene.name);
        if (RestoredCheckpoint != null)
        {
            var spawner = FindAnyObjectByType<ZombieSpawner>();
            var state = RestoredCheckpoint.Player;
            state.Backpack = System.Array.ConvertAll(RestoredCheckpoint.Items, item =>
                new SurvivalItem(item.Type, spawner.ItemIcon(item.Type), item.Effect, item.Weight) { Ammo = item.Ammo });
            ApplyTransferState(state);
            body.position = RestoredCheckpoint.Position;
            transform.position = RestoredCheckpoint.Position;
        }
    }

    // Cria um objeto que preserva os dados do jogador durante a troca de cena.
    public void PrepareTransfer()
    {
        var transfer = new GameObject("Transferencia entre fases").AddComponent<PhaseTransfer>();
        transfer.State = GetTransferState();
        DontDestroyOnLoad(transfer.gameObject);
    }

    // Reúne os atributos, os itens, a seleção de equipamento e a direção do personagem para transferência ou salvamento.
    internal TransferState GetTransferState()
    {
        return new TransferState
        {
            Health = health,
            MaxHealth = maxHealth,
            Food = Food,
            Water = Water,
            DeprivationTime = deprivationTime,
            Backpack = backpack.ToArray(),
            CrowbarIndex = backpack.IndexOf(equippedCrowbar),
            PistolIndex = backpack.IndexOf(equippedPistol),
            Weapon = currentWeapon,
            FacingLeft = sprite.flipX
        };
    }

    // Recupera os dados da fase anterior e remove o objeto que os transportou.
    public void RestoreTransfer()
    {
        var handoff = FindAnyObjectByType<PhaseTransfer>();
        if (handoff == null)
            return;

        ApplyTransferState(handoff.State);
        Destroy(handoff.gameObject);
    }

    // Restaura os atributos e a mochila e reconecta os equipamentos aos itens pelos índices salvos.
    private void ApplyTransferState(TransferState transfer)
    {
        health = transfer.Health;
        maxHealth = transfer.MaxHealth;
        Food = transfer.Food;
        Water = transfer.Water;
        // Salvamentos antigos usavam intervalos de três segundos. Preserve só a fração do segundo.
        deprivationTime = transfer.DeprivationTime % 1f;
        backpack.Clear();
        backpack.AddRange(transfer.Backpack);
        CarriedWeight = 0f;
        foreach (var item in backpack)
            CarriedWeight += item.Weight;
        equippedCrowbar = transfer.CrowbarIndex >= 0 ? backpack[transfer.CrowbarIndex] : null;
        equippedPistol = transfer.PistolIndex >= 0 ? backpack[transfer.PistolIndex] : null;
        currentWeapon = transfer.Weapon;
        sprite.flipX = transfer.FacingLeft;
    }

    // Retorna o item equipado do tipo solicitado ou nulo quando não há item associado.
    public SurvivalItem EquippedItem(WeaponType weapon)
    {
        return weapon switch
        {
            WeaponType.Crowbar => equippedCrowbar,
            WeaponType.Pistol => equippedPistol,
            _ => null
        };
    }

    // Equipa o item selecionado ou aplica seu efeito e remove o consumível usado da mochila.
    public void UseItem(SurvivalItem item)
    {
        if (!IsAlive)
            return;

        switch (item.Type)
        {
            case ItemType.Water when Water < NeedMaximum:
                Water = Mathf.Min(NeedMaximum, Water + item.Effect);
                break;
            case ItemType.Food when Food < NeedMaximum:
                Food = Mathf.Min(NeedMaximum, Food + item.Effect);
                break;
            case ItemType.Medkit when Family?.TryHeal(item.Effect, (float)health / maxHealth) == true || Heal(item.Effect):
                break;
            case ItemType.Crowbar:
            case ItemType.Pistol:
                Equip(item);
                return;
            default:
                return;
        }

        RemoveItem(item);
    }

    // Solta o item à frente do personagem e ajusta a seleção se ele estava equipado.
    public void DropItem(SurvivalItem item)
    {
        if (!IsAlive)
            return;

        var facing = sprite.flipX ? Vector2.left : Vector2.right;
        if (ItemPickup.Spawn(item, body.position + facing * 0.65f, sprite.sharedMaterial, sprite.sortingLayerID) == null)
            return;

        RemoveItem(item);
        if (item == equippedCrowbar)
            equippedCrowbar = backpack.Find(entry => entry.Type == ItemType.Crowbar);
        if (item == equippedPistol)
            equippedPistol = backpack.Find(entry => entry.Type == ItemType.Pistol);
        if (currentWeapon != WeaponType.Fist && EquippedItem(currentWeapon) == null)
            currentWeapon = WeaponType.Fist;
    }

    // Associa o item ao tipo de equipamento correspondente e o seleciona para uso.
    private void Equip(SurvivalItem item)
    {
        if (item.Type == ItemType.Crowbar)
        {
            equippedCrowbar = item;
            currentWeapon = WeaponType.Crowbar;
        }
        else if (item.Type == ItemType.Pistol)
        {
            equippedPistol = item;
            currentWeapon = WeaponType.Pistol;
        }
    }

    // Retira o item da mochila e desconta seu peso do total carregado.
    private void RemoveItem(SurvivalItem item)
    {
        backpack.Remove(item);
        CarriedWeight -= item.Weight;
    }

    // O jogador perde um ponto de vida por segundo se qualquer reserva estiver em 10 ou menos.
    private void UpdateSurvival()
    {
        Food = Mathf.Max(0, Food - Time.deltaTime * 0.35f);
        Water = Mathf.Max(0, Water - Time.deltaTime * 0.55f);
        if (Food > 10f && Water > 10f)
        {
            deprivationTime = 0f;
            return;
        }

        deprivationTime += Time.deltaTime;
        if (deprivationTime >= 1f)
        {
            deprivationTime -= 1f;
            ApplyDamage(1);
        }
    }

    // Localiza o item mais próximo, informa se há espaço na mochila e trata a coleta pela tecla E.
    private void UpdatePickup()
    {
        PickupHint = string.Empty;
        Physics2D.OverlapCircle(body.position, 1.15f, aimFilter, pickupHits);
        ItemPickup nearest = null;
        float bestDistance = float.PositiveInfinity;
        foreach (var hit in pickupHits)
        {
            if (!hit.TryGetComponent(out ItemPickup pickup))
                continue;

            float distance = ((Vector2)hit.bounds.center - body.position).sqrMagnitude;
            if (distance >= bestDistance)
                continue;

            nearest = pickup;
            bestDistance = distance;
        }

        if (nearest == null)
            return;

        var item = nearest.Item;
        if (CarriedWeight + item.Weight > Capacity)
        {
            PickupHint = $"{item.Name} ? Mochila cheia";
            return;
        }

        PickupHint = $"[E] Coletar {item.Name}";
#if UNITY_WEBGL
        if (hud.TouchControls != null)
            PickupHint = $"Coletar {item.Name}";
        if (hud.TouchControls?.CollectRequested != true && Keyboard.current?.eKey.wasPressedThisFrame != true)
#else
        if (Keyboard.current?.eKey.wasPressedThisFrame != true)
#endif
            return;

        backpack.Add(item);
        CarriedWeight += item.Weight;
        Equip(item);
        nearest.Collect();
        PickupHint = string.Empty;
    }

    // Remove a interface de sobrevivência criada para este jogador.
    private void OnDestroy()
    {
        if (hud != null)
            Destroy(hud.gameObject);
    }

    // Define a área retangular em que o jogador pode se mover.
    public void SetMovementBounds(Rect bounds)
    {
        movementBounds = bounds;
    }

    // Indica o caminho que orienta o movimento em trechos inclinados.
    public void SetGroundPath(GroundPath path)
    {
        groundPath = path;
    }

    // Controla a duração das ações, processa os comandos e sincroniza as animações enquanto o jogo está ativo.
    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        actionTime -= Time.deltaTime;
        if (actionTime <= 0f)
            action = ActionState.None;

        movement = Vector2.zero;
        if (IsAlive && hud != null)
            UpdateSurvival();

        if (IsAlive)
        {
            if (action == ActionState.None)
                ReadMovement();

            SelectWeapon();
            if (hud != null)
                UpdatePickup();
        }

        UpdateCombat();
#if UNITY_WEBGL
        if (hud != null && hud.TouchControls != null)
            hud.TouchControls.ClearRequests();
#endif

        anim.SetBool("IsMoving", movement.sqrMagnitude > 0f);
        anim.SetBool("IsPunching", action == ActionState.Punch);
        anim.SetBool("IsCrowbar", action == ActionState.Crowbar);
        anim.SetBool("IsShooting", action == ActionState.Shoot);
        anim.SetBool("IsHit", action == ActionState.Hit);
    }

    // Lê a direção pelo teclado ou pelo controle e orienta o personagem conforme o movimento horizontal.
    private void ReadMovement()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            movement = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        if (movement == Vector2.zero && Gamepad.current != null)
            movement = Gamepad.current.leftStick.ReadValue();

#if UNITY_WEBGL
        if (hud != null && hud.TouchControls != null && hud.TouchControls.Movement != Vector2.zero)
            movement = hud.TouchControls.Movement;
#endif
        Face(movement.x);
    }

    // Processa as teclas numéricas e a roda do mouse para selecionar um equipamento disponível.
    private void SelectWeapon()
    {
        var keyboard = Keyboard.current;
        if (keyboard?.digit1Key.wasPressedThisFrame == true)
            currentWeapon = WeaponType.Fist;
        else if (keyboard?.digit2Key.wasPressedThisFrame == true && EquippedItem(WeaponType.Crowbar) != null)
            currentWeapon = WeaponType.Crowbar;
        else if (keyboard?.digit3Key.wasPressedThisFrame == true && EquippedItem(WeaponType.Pistol) != null)
            currentWeapon = WeaponType.Pistol;
        else
        {
            float scroll = Mouse.current?.scroll.ReadValue().y ?? 0f;
            if (scroll != 0f)
                CycleWeapon(scroll > 0f ? 1 : -1);
        }
    }

    // Percorre os espaços de equipamento na direção escolhida, pula os vazios e volta ao início ao completar a volta.
    private void CycleWeapon(int direction)
    {
        const int slotCount = (int)WeaponType.Pistol + 1;
        int slot = (int)currentWeapon;
        for (int i = 1; i < slotCount; i++)
        {
            slot = (slot + direction + slotCount) % slotCount;
            var weapon = (WeaponType)slot;
            if (weapon == WeaponType.Fist || EquippedItem(weapon) != null)
            {
                currentWeapon = weapon;
                return;
            }
        }
    }

    // Separa os cliques na interface dos comandos de combate e atualiza o alvo, a mira e a ação do jogador.
    private void UpdateCombat()
    {
        var mouse = Mouse.current;
        Zombie target = null;
        Vector2? reticle = null;
        bool hasPointer = mouse != null;
#if UNITY_WEBGL
        var touch = hud != null ? hud.TouchControls : null;
        hasPointer |= touch != null;
#endif
        if (IsAlive && hasPointer && worldCamera != null)
        {
            Vector2 cursor;
            bool pressed;
            bool overUi;
#if UNITY_WEBGL
            if (touch != null)
            {
                // A interface já filtrou os toques. Ignore o clique de mouse simulado pelo navegador.
                cursor = touch.AttackPoint.GetValueOrDefault();
                pressed = touch.AttackPoint.HasValue;
                overUi = !pressed;
            }
            else
#endif
            {
                cursor = mouse.position.ReadValue();
                pressed = mouse.leftButton.wasPressedThisFrame;
                overUi = hud != null && hud.HandlePointer(cursor, pressed, mouse.rightButton.wasPressedThisFrame);
            }
            if (!overUi)
            {
                var pointer = (Vector2)worldCamera.ScreenToWorldPoint(cursor);
                bool pistol = currentWeapon == WeaponType.Pistol;
                Vector2 origin = body.position + Vector2.up * 0.85f;
                Vector2 offset = pointer - origin;
                Vector2 direction = offset.normalized;
                if (pistol)
                {
                    var weapon = EquippedItem(WeaponType.Pistol);
#if UNITY_WEBGL
                    if (touch != null && action == ActionState.None)
                        Face(direction.x);
#endif
                    bool inFront = direction != Vector2.zero && (sprite.flipX ? direction.x <= 0 : direction.x >= 0);
                    if (inFront)
                    {
                        var impact = AimShot(origin, direction, offset.magnitude, out var aimedZombie);
                        reticle = impact;
                        bool triggerPressed = action == ActionState.None && pressed;
                        if (weapon != null && weapon.Ammo > 0)
                        {
                            target = aimedZombie;
                            if (triggerPressed)
                            {
                                weapon.Ammo--;
                                Audio?.PlayAttack(currentWeapon);
                                movement = Vector2.zero;
                                StartAction(ActionState.Shoot, shootDuration);
                                target?.TakeDamage(60);
                            }
                        }
                        else if (weapon != null && triggerPressed)
                        {
                            Audio?.PlayEmptyPistol();
                        }
                    }
                }
                else
                {
                    if (direction == Vector2.zero)
                        direction = sprite.flipX ? Vector2.left : Vector2.right;

                    bool crowbar = currentWeapon == WeaponType.Crowbar;
                    target = FindMeleeTarget(pointer, crowbar ? 2.35f : 2f, out var vehicleHit);
                    if (vehicleHit != null)
                        target = null;
                    if (action == ActionState.None && pressed)
                    {
                        Face(target != null ? target.transform.position.x - body.position.x : direction.x);
                        movement = Vector2.zero;
                        StartAction(crowbar ? ActionState.Crowbar : ActionState.Punch,
                            crowbar ? crowbarDuration : punchDuration);
                        Audio?.PlayAttack(currentWeapon);
                        target?.TakeDamage(crowbar ? 45 : PunchDamage, stagger: true);
                        if (vehicleHit != null)
                        {
                            Vector2 contact = vehicleHit.ClosestPoint(body.position);
                            Vector2 dropPosition = Vector2.MoveTowards(body.position, contact,
                                Mathf.Min(0.65f, Vector2.Distance(body.position, contact) * 0.5f));
                            vehicleHit.GetComponent<VehicleLoot>().OnMeleeHit(dropPosition);
                        }
                    }
                }
            }
        }
        else
        {
            PickupHint = string.Empty;
        }

        if (target != null && !target.IsAlive)
            target = null;

        if (highlighted != target)
        {
            if (highlighted != null)
                highlighted.SetTargeted(false);
            if (target != null)
                target.SetTargeted(true);
            highlighted = target;
        }

        if (hud != null)
        {
            Sprite cursorIcon = target == null ? null : currentWeapon switch
            {
                WeaponType.Crowbar => crowbarCursor,
                WeaponType.Pistol => pistolCursor,
                _ => fistCursor
            };
            hud.SetAim(reticle, cursorIcon);
        }
    }

    // Calcula o ponto de impacto no cenário e identifica o primeiro zumbi vivo na trajetória até um obstáculo.
    private Vector2 AimShot(Vector2 origin, Vector2 direction, float cursorDistance, out Zombie target)
    {
        target = null;
        Physics2D.Raycast(origin, direction, aimFilter, shotHits, ShotRange);
        foreach (var hit in shotHits)
        {
            if (hit.collider.attachedRigidbody == body)
                continue;

            if (hit.collider.GetComponentInParent<Zombie>() is Zombie zombie && zombie.IsAlive)
            {
                target = zombie;
                return hit.point;
            }

            if (!hit.collider.isTrigger)
                return hit.point;
        }

        return origin + direction * Mathf.Min(ShotRange, cursorDistance);
    }

    // Procura um zumbi ou veículo sob o ponteiro dentro do alcance da ação selecionada.
    private Zombie FindMeleeTarget(Vector2 pointer, float range, out Collider2D vehicleHit)
    {
        vehicleHit = null;
        Zombie nearest = null;
        float bestDistance = float.PositiveInfinity;
        float vehicleDistance = float.PositiveInfinity;
        bool bestUnderPointer = false;
        Physics2D.OverlapCircle(body.position, range, aimFilter, meleeHits);
        foreach (var hit in meleeHits)
        {
            if (hit.TryGetComponent(out VehicleLoot vehicle) && vehicle.IsUnderPointer(pointer))
            {
                float distanceToVehicle = (hit.ClosestPoint(body.position) - body.position).sqrMagnitude;
                if (distanceToVehicle < vehicleDistance)
                {
                    vehicleHit = hit;
                    vehicleDistance = distanceToVehicle;
                }
            }

            if (!hit.TryGetComponent(out Zombie zombie) || !zombie.IsAlive)
                continue;

            float distance = ((Vector2)zombie.transform.position - body.position).sqrMagnitude;
            bool underPointer = zombie.IsNearCursor(pointer);
            if (bestUnderPointer && !underPointer)
                continue;
            if (underPointer == bestUnderPointer && distance >= bestDistance)
                continue;

            nearest = zombie;
            bestDistance = distance;
            bestUnderPointer = underPointer;
        }

        if (bestUnderPointer)
            vehicleHit = null;

        return nearest;
    }

    // Vira o sprite para a esquerda ou para a direita conforme a direção horizontal.
    private void Face(float x)
    {
        if (Mathf.Abs(x) > 0.01f)
            sprite.flipX = x < 0f;
    }

    // Registra a ação do personagem e o tempo que falta para ela terminar.
    private void StartAction(ActionState next, float duration)
    {
        action = next;
        actionTime = duration;
    }

    // Calcula a próxima posição do corpo físico respeitando o trajeto ou os limites da fase.
    private void FixedUpdate()
    {
        var displacement = movement * speed * Time.fixedDeltaTime;
        var next = body.position + displacement;
        if (groundPath != null)
        {
            next = groundPath.Move(body.position, displacement);
        }
        else
        {
            next = ClampStreetPosition(next);
        }

        body.MovePosition(next);
    }

    // Ignora novos golpes durante a reação ao dano e interrompe o movimento ao receber um golpe válido.
    public void TakeDamage(int damage)
    {
        if (!IsAlive || action == ActionState.Hit)
            return;

        ApplyDamage(damage);
        movement = Vector2.zero;
        StartAction(ActionState.Hit, hitDuration);
    }

    // Desconta a vida, reproduz o som de dano e inicia a sequência de morte quando a vida acaba.
    private void ApplyDamage(int damage)
    {
        health = Mathf.Max(0, health - damage);
        Audio?.PlayDamage();
        if (!IsAlive && hud != null)
        {
            GameSave.EndRun();
            StartCoroutine(ShowDeath());
        }
    }

    // Aguarda a reação final do personagem e carrega a tela de morte configurada para a fase.
    private IEnumerator ShowDeath()
    {
        yield return new WaitForSecondsRealtime(0.7f);
        SceneManager.LoadScene(deathScene);
    }

    // Recupera vida até o máximo e informa se foi possível curar o jogador.
    public bool Heal(int amount)
    {
        if (!IsAlive || health >= maxHealth)
            return false;

        health = Mathf.Min(health + amount, maxHealth);
        return true;
    }
}
