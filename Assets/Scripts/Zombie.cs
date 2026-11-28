using System;
using UnityEngine;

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
    private int health = 70;

    public event Action<Zombie> Defeated;

    public void Initialize(Player player, Sprite idleFrame, Sprite[] walkFrames, float moveSpeed)
    {
        target = player;
        idle = idleFrame;
        walk = walkFrames;
        speed = moveSpeed;

        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        var capsule = GetComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Horizontal;
        capsule.size = new Vector2(0.55f, 0.38f);

        visual = GetComponent<SpriteRenderer>();
        visual.sprite = idle;
    }

    private void FixedUpdate()
    {
        if (target == null || !target.IsAlive || health == 0)
        {
            visual.sprite = idle;
            return;
        }

        Vector2 offset = (Vector2)target.transform.position - body.position;
        if (Mathf.Abs(offset.x) > 0.05f)
            visual.flipX = offset.x < 0f;

        if (offset.sqrMagnitude <= AttackRange * AttackRange)
        {
            visual.sprite = idle;
            walkTime = 0f;
            if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + AttackInterval;
                target.TakeDamage(10);
            }
            return;
        }

        body.MovePosition(Vector2.MoveTowards(body.position, target.transform.position, speed * Time.fixedDeltaTime));
        walkTime += Time.fixedDeltaTime;
        visual.sprite = walk[Mathf.FloorToInt(walkTime * 8f) % walk.Length];
    }

    public void TakeDamage(int amount)
    {
        if (health == 0)
            return;

        health = Mathf.Max(0, health - amount);
        if (health > 0)
            return;

        GetComponent<Collider2D>().enabled = false;
        Defeated?.Invoke(this);
        Destroy(gameObject);
    }
}
