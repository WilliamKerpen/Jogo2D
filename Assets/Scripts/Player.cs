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

    public void SetMissionText(string text)
    {
        hud.SetMissionText(text);
    }

    private enum ActionState { None, Punch, Crowbar, Shoot, Hit }

    public bool IsAlive => health > 0;
    internal PhaseAudio Audio { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        sprite = anim.GetComponent<SpriteRenderer>();
        worldCamera = Camera.main;
        maxHealth = health;
    }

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

    public void PrepareTransfer()
    {
        var transfer = new GameObject("Transferencia entre fases").AddComponent<PhaseTransfer>();
        transfer.State = GetTransferState();
        DontDestroyOnLoad(transfer.gameObject);
    }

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

    public void RestoreTransfer()
    {
        var handoff = FindAnyObjectByType<PhaseTransfer>();
        if (handoff == null)
            return;

        ApplyTransferState(handoff.State);
        Destroy(handoff.gameObject);
    }

    private void ApplyTransferState(TransferState transfer)
    {
        health = transfer.Health;
        maxHealth = transfer.MaxHealth;
        Food = transfer.Food;
        Water = transfer.Water;
        deprivationTime = transfer.DeprivationTime;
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

    public SurvivalItem EquippedItem(WeaponType weapon)
    {
        return weapon switch
        {
            WeaponType.Crowbar => equippedCrowbar,
            WeaponType.Pistol => equippedPistol,
            _ => null
        };
    }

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
            case ItemType.Medkit when Heal(item.Effect):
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

    private void RemoveItem(SurvivalItem item)
    {
        backpack.Remove(item);
        CarriedWeight -= item.Weight;
    }

    private void UpdateSurvival()
    {
        Food = Mathf.Max(0, Food - Time.deltaTime * 0.35f);
        Water = Mathf.Max(0, Water - Time.deltaTime * 0.55f);
        if (Food > 0 || Water > 0)
        {
            deprivationTime = 0f;
            return;
        }

        deprivationTime += Time.deltaTime;
        if (deprivationTime >= 3f)
        {
            deprivationTime -= 3f;
            ApplyDamage(5);
        }
    }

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
        if (Keyboard.current?.eKey.wasPressedThisFrame != true)
            return;

        backpack.Add(item);
        CarriedWeight += item.Weight;
        Equip(item);
        nearest.Collect();
        PickupHint = string.Empty;
    }

    private void OnDestroy()
    {
        if (hud != null)
            Destroy(hud.gameObject);
    }

    public void SetMovementBounds(Rect bounds)
    {
        movementBounds = bounds;
    }

    public void SetGroundPath(GroundPath path)
    {
        groundPath = path;
    }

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

        anim.SetBool("IsMoving", movement.sqrMagnitude > 0f);
        anim.SetBool("IsPunching", action == ActionState.Punch);
        anim.SetBool("IsCrowbar", action == ActionState.Crowbar);
        anim.SetBool("IsShooting", action == ActionState.Shoot);
        anim.SetBool("IsHit", action == ActionState.Hit);
    }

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

        Face(movement.x);
    }

    private void SelectWeapon()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame)
            currentWeapon = WeaponType.Fist;
        else if (keyboard.digit2Key.wasPressedThisFrame && EquippedItem(WeaponType.Crowbar) != null)
            currentWeapon = WeaponType.Crowbar;
        else if (keyboard.digit3Key.wasPressedThisFrame && EquippedItem(WeaponType.Pistol) != null)
            currentWeapon = WeaponType.Pistol;
    }

    private void UpdateCombat()
    {
        var mouse = Mouse.current;
        Zombie target = null;
        Vector2? reticle = null;
        if (IsAlive && mouse != null && worldCamera != null)
        {
            var cursor = mouse.position.ReadValue();
            bool overUi = hud != null && hud.HandlePointer(cursor, mouse.leftButton.wasPressedThisFrame,
                mouse.rightButton.wasPressedThisFrame);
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
                    bool inFront = direction != Vector2.zero && (sprite.flipX ? direction.x <= 0 : direction.x >= 0);
                    if (inFront)
                    {
                        var impact = AimShot(origin, direction, offset.magnitude, out var aimedZombie);
                        reticle = impact;
                        if (weapon != null && weapon.Ammo > 0)
                        {
                            target = aimedZombie;
                            if (action == ActionState.None && mouse.leftButton.wasPressedThisFrame)
                            {
                                weapon.Ammo--;
                                Audio?.PlayAttack(currentWeapon);
                                movement = Vector2.zero;
                                StartAction(ActionState.Shoot, shootDuration);
                                target?.TakeDamage(60);
                            }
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
                    if (action == ActionState.None && mouse.leftButton.wasPressedThisFrame)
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

    private void Face(float x)
    {
        if (Mathf.Abs(x) > 0.01f)
            sprite.flipX = x < 0f;
    }

    private void StartAction(ActionState next, float duration)
    {
        action = next;
        actionTime = duration;
    }

    private void FixedUpdate()
    {
        var displacement = movement * speed * Time.fixedDeltaTime;
        var next = body.position + displacement;
        if (groundPath != null)
        {
            next = groundPath.Move(body.position, displacement);
        }
        else if (movementBounds is Rect bounds)
        {
            next.x = Mathf.Clamp(next.x, bounds.xMin, bounds.xMax);
            next.y = Mathf.Clamp(next.y, bounds.yMin, bounds.yMax);
        }

        body.MovePosition(next);
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive || action == ActionState.Hit)
            return;

        ApplyDamage(damage);
        movement = Vector2.zero;
        StartAction(ActionState.Hit, hitDuration);
    }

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

    private IEnumerator ShowDeath()
    {
        yield return new WaitForSecondsRealtime(0.7f);
        SceneManager.LoadScene(deathScene);
    }

    public bool Heal(int amount)
    {
        if (!IsAlive || health >= maxHealth)
            return false;

        health = Mathf.Min(health + amount, maxHealth);
        return true;
    }
}
