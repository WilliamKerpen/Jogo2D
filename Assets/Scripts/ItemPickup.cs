using UnityEngine;

public enum ItemType { Water, Food, Medkit, Crowbar, Pistol }

[System.Serializable]
public sealed class SurvivalItem
{
    [field: SerializeField] public ItemType Type { get; private set; }
    [field: SerializeField] public Sprite Icon { get; private set; }
    [field: SerializeField] public int Effect { get; private set; }
    [field: SerializeField] public int Ammo { get; set; }
    [field: SerializeField] public float Weight { get; private set; }

    public string Name => Type switch
    {
        ItemType.Water => "Água",
        ItemType.Food => "Comida",
        ItemType.Medkit => "Kit médico",
        ItemType.Crowbar => "Pé de cabra",
        ItemType.Pistol => "Pistola",
        _ => Type.ToString()
    };

    // Registra o tipo, o ícone, o efeito e o peso do item.
    public SurvivalItem(ItemType type, Sprite icon, int effect, float weight)
    {
        Type = type;
        Icon = icon;
        Effect = effect;
        Weight = weight;
        Ammo = type == ItemType.Pistol ? 10 : 0;
    }
}

[RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
public sealed class ItemPickup : MonoBehaviour
{
    private const float GroundItemSize = 1.1f;
    private const float GroundCrowbarSize = 1.9f;
    private const float PickupTriggerRadius = 0.3f;

    public SurvivalItem Item { get; private set; }

    // Cria o item no chão, ajusta o tamanho da imagem e configura a área de coleta.
    public static ItemPickup Spawn(SurvivalItem item, Vector2 position, Material material, int sortingLayer)
    {
        var icon = item.Icon;
        if (icon == null)
        {
            Debug.LogWarning($"Sprite ausente para o item {item.Name}.");
            return null;
        }

        var instance = new GameObject(item.Name);
        instance.transform.position = position;
        var visual = instance.AddComponent<SpriteRenderer>();
        visual.sprite = icon;
        visual.sharedMaterial = material;
        visual.sortingLayerID = sortingLayer;
        visual.sortingOrder = 1;
        visual.spriteSortPoint = SpriteSortPoint.Pivot;
        var bounds = icon.bounds;
        var size = bounds.size;
        float groundSize = item.Type == ItemType.Crowbar ? GroundCrowbarSize : GroundItemSize;
        instance.transform.localScale = Vector3.one * (groundSize / Mathf.Max(size.x, size.y));

        var pickup = instance.AddComponent<ItemPickup>();
        pickup.Item = item;
        var trigger = instance.GetComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = bounds.center;
        trigger.radius = PickupTriggerRadius / instance.transform.localScale.x;
        return pickup;
    }

    // Desativa a colisão para evitar outra coleta e remove o objeto da cena.
    public void Collect()
    {
        GetComponent<Collider2D>().enabled = false;
        Destroy(gameObject);
    }
}
