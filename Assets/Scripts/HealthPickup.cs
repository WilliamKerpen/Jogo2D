using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public sealed class HealthPickup : MonoBehaviour
{
    private int healing;

    public void Initialize(int amount, float visualScale)
    {
        healing = amount;
        var trigger = GetComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.45f / visualScale;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.TryGetComponent(out Player player) && player.Heal(healing))
        {
            GetComponent<Collider2D>().enabled = false;
            Destroy(gameObject);
        }
    }
}
