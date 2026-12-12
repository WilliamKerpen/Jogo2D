using System;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(CapsuleCollider2D))]
public sealed class Zombie : MonoBehaviour
{
    private const float AttackRange = 0.85f;
    private const float AttackInterval = 0.95f;

    private Player target;
    private Rigidbody2D body;
    private SpriteRenderer visual;
    private Sprite idle;
    private Sprite[] walk;
    private float speed;
    private float walkTime;
    private float nextAttack;
    private float nextVoice;
    private int health = 70;
    private BoxCollider2D aimingCollider;
    private SpriteRenderer[] outline;
    private bool targeted;
    private Material outlineMaterial;
    private float staggerUntil;
    private GroundPath groundPath;

    public bool IsAlive => health > 0;
    public Sprite CorpseSprite { get; private set; }
    public bool FacingLeft => visual.flipX;

    // Verifica se o ponteiro está dentro dos limites usados para selecionar o zumbi.
    public bool IsNearCursor(Vector2 pointer)
    {
        var bounds = visual.bounds;
        bounds.Expand(0.4f);
        return bounds.Contains(new Vector3(pointer.x, pointer.y, bounds.center.z));
    }

    public event Action<Zombie> Defeated;

    // Configura o alvo, as imagens, o movimento e os componentes necessários ao zumbi.
    public void Initialize(Player player, Sprite idleFrame, Sprite[] walkFrames, Sprite corpseSprite,
        float moveSpeed, Material outlineMaterial, GroundPath groundPath = null)
    {
        target = player;
        idle = idleFrame;
        walk = walkFrames;
        CorpseSprite = corpseSprite;
        speed = moveSpeed;
        this.outlineMaterial = outlineMaterial;
        this.groundPath = groundPath;
        nextVoice = Time.time + UnityEngine.Random.Range(5f, 10f);

        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        var capsule = GetComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Horizontal;
        capsule.size = new Vector2(0.55f, 0.38f);

        visual = GetComponent<SpriteRenderer>();
        visual.sprite = idle;

        var hitbox = new GameObject("?rea de mira");
        hitbox.transform.SetParent(transform, false);
        aimingCollider = hitbox.AddComponent<BoxCollider2D>();
        aimingCollider.isTrigger = true;
        UpdateAimingCollider();
        target.Audio?.PlayZombieArrival();
    }

    // Ajusta a área de seleção do zumbi à imagem exibida na animação.
    private void UpdateAimingCollider()
    {
        var bounds = visual.sprite.bounds;
        aimingCollider.size = bounds.size;
        aimingCollider.offset = new Vector2(visual.flipX ? -bounds.center.x : bounds.center.x,
            bounds.center.y);
    }

    // Registra se o zumbi está sob a mira e oculta o contorno quando ele deixa de ser alvo.
    public void SetTargeted(bool value)
    {
        targeted = value && IsAlive;
        if (!targeted && outline != null)
            foreach (var edge in outline)
                edge.enabled = false;
    }

    // Cria o contorno quando necessário e o sincroniza com a pose e a direção do zumbi selecionado.
    private void LateUpdate()
    {
        if (!targeted || !IsAlive || outlineMaterial == null)
            return;

        if (outline == null)
        {
            var group = gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID = visual.sortingLayerID;
            group.sortingOrder = visual.sortingOrder;
            outline = new SpriteRenderer[8];
            for (int i = 0; i < outline.Length; i++)
            {
                float angle = i * Mathf.PI / 4f;
                var edge = new GameObject("Contorno");
                edge.transform.SetParent(transform, false);
                edge.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.11f;
                outline[i] = edge.AddComponent<SpriteRenderer>();
                outline[i].sharedMaterial = outlineMaterial;
                outline[i].sortingLayerID = visual.sortingLayerID;
                outline[i].sortingOrder = visual.sortingOrder - 1;
            }
        }

        foreach (var edge in outline)
        {
            edge.sprite = visual.sprite;
            edge.transform.localScale = new Vector3(visual.flipX ? -1f : 1f, 1f, 1f);
            edge.enabled = true;
        }
    }

    // Escolhe o alvo mais próximo entre o jogador e a família e controla a perseguição, os sons e os ataques.
    private void FixedUpdate()
    {
        if (target == null || !target.IsAlive || !IsAlive || Time.time < staggerUntil)
        {
            visual.sprite = idle;
            UpdateAimingCollider();
            return;
        }

        Vector2 targetPosition = target.transform.position;
        var family = target.Family;
        var companion = family?.ClosestTarget(body.position, (targetPosition - body.position).sqrMagnitude);
        if (companion != null)
            targetPosition = companion.Position;

        Vector2 offset = targetPosition - body.position;
        if (Time.time >= nextVoice && offset.sqrMagnitude < 144f)
        {
            target.Audio?.PlayZombieVoice(offset.magnitude);
            nextVoice = Time.time + UnityEngine.Random.Range(5f, 10f);
        }

        if (Mathf.Abs(offset.x) > 0.05f)
            visual.flipX = offset.x < 0f;

        if (offset.sqrMagnitude <= AttackRange * AttackRange)
        {
            visual.sprite = idle;
            UpdateAimingCollider();
            walkTime = 0f;
            if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + AttackInterval;
                if (companion != null)
                    family.Damage(companion, 10);
                else
                    target.TakeDamage(10);
            }
            return;
        }

        float step = speed * Time.fixedDeltaTime;
        var next = Vector2.MoveTowards(body.position, targetPosition, step);
        if (groundPath != null)
        {
            float targetDepth = targetPosition.y - groundPath.CenterAt(targetPosition.x).y;
            float depth = body.position.y - groundPath.CenterAt(body.position.x).y;
            var pathOffset = new Vector2(offset.x, targetDepth - depth);
            next = groundPath.Move(body.position, Vector2.ClampMagnitude(pathOffset, step));
        }
        body.MovePosition(next);
        walkTime += Time.fixedDeltaTime;
        visual.sprite = walk[Mathf.FloorToInt(walkTime * 8f) % walk.Length];
        UpdateAimingCollider();
    }

    // Reduz a vida, aplica a interrupção temporária quando solicitada e comunica a derrota do zumbi.
    public void TakeDamage(int amount, bool stagger = false)
    {
        if (health == 0)
            return;

        health = Mathf.Max(0, health - amount);
        if (IsAlive)
        {
            if (stagger)
            {
                staggerUntil = Time.time + 0.3f;
                nextAttack = Mathf.Max(nextAttack, Time.time + 0.3f);
            }
            return;
        }

        if (target != null)
            target.Audio?.PlayZombieDeath(Vector2.Distance(target.transform.position, transform.position));

        SetTargeted(false);
        aimingCollider.enabled = false;
        GetComponent<Collider2D>().enabled = false;
        Defeated?.Invoke(this);
        Destroy(gameObject);
    }
}
