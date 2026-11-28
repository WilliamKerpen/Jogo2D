using UnityEngine;
using UnityEngine.InputSystem;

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

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Camera worldCamera;
    private Rect? movementBounds;
    private Vector2 movement;
    private float actionTime;
    private ActionState action;
    private int maxHealth;

    private enum ActionState { None, Punch, Crowbar, Shoot, Hit }

    public bool IsAlive => health > 0;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        sprite = anim.GetComponent<SpriteRenderer>();
        worldCamera = Camera.main;
        maxHealth = health;
    }

    public void SetMovementBounds(Rect bounds)
    {
        movementBounds = bounds;
    }

    private void Update()
    {
        actionTime -= Time.deltaTime;
        if (actionTime <= 0f)
            action = ActionState.None;

        movement = Vector2.zero;
        if (IsAlive && action == ActionState.None)
        {
            ReadMovement();
            SelectWeapon();
            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                Attack();
        }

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
        else if (keyboard.digit2Key.wasPressedThisFrame)
            currentWeapon = WeaponType.Crowbar;
        else if (keyboard.digit3Key.wasPressedThisFrame)
            currentWeapon = WeaponType.Pistol;
    }

    private void Attack()
    {
        var cursor = Mouse.current.position.ReadValue();
        var pointer = (Vector2)worldCamera.ScreenToWorldPoint(cursor);
        var aim = pointer - (body.position + Vector2.up * 0.75f);
        if (aim.sqrMagnitude < 0.01f)
            aim = sprite.flipX ? Vector2.left : Vector2.right;

        Face(aim.x);
        movement = Vector2.zero;

        switch (currentWeapon)
        {
            case WeaponType.Fist:
                StartAction(ActionState.Punch, punchDuration);
                FindMeleeTarget(aim.normalized, 1.25f)?.TakeDamage(25);
                break;
            case WeaponType.Crowbar:
                StartAction(ActionState.Crowbar, crowbarDuration);
                FindMeleeTarget(aim.normalized, 1.75f)?.TakeDamage(45);
                break;
            case WeaponType.Pistol:
                StartAction(ActionState.Shoot, shootDuration);
                Shoot(aim.normalized);
                break;
        }
    }

    private Zombie FindMeleeTarget(Vector2 direction, float range)
    {
        Zombie nearest = null;
        float bestDistance = range * range;
        foreach (var hit in Physics2D.OverlapCircleAll(body.position, range))
        {
            if (!hit.TryGetComponent(out Zombie zombie))
                continue;

            Vector2 offset = (Vector2)zombie.transform.position - body.position;
            if (offset.sqrMagnitude > bestDistance || Vector2.Dot(offset.normalized, direction) < 0.35f)
                continue;

            nearest = zombie;
            bestDistance = offset.sqrMagnitude;
        }

        return nearest;
    }

    private void Shoot(Vector2 direction)
    {
        foreach (var hit in Physics2D.CircleCastAll(body.position, 0.18f, direction, 9f))
        {
            if (hit.collider.TryGetComponent(out Zombie zombie))
            {
                zombie.TakeDamage(60);
                return;
            }
        }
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
        var next = body.position + movement * speed * Time.fixedDeltaTime;
        if (movementBounds is Rect bounds)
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

        health = Mathf.Max(0, health - damage);
        movement = Vector2.zero;
        StartAction(ActionState.Hit, hitDuration);
    }

    public bool Heal(int amount)
    {
        if (!IsAlive || health >= maxHealth)
            return false;

        health = Mathf.Min(health + amount, maxHealth);
        return true;
    }
}
