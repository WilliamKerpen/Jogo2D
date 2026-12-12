using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class VehicleLoot : MonoBehaviour
{
    [SerializeField] private SurvivalItem[] loot;

    private SpriteRenderer visual;
    private int nextItem;

    // Guarda a referência à imagem do veículo para detectar cliques e exibir os itens.
    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
    }

    // Verifica se o ponteiro está dentro dos limites da imagem do veículo.
    public bool IsUnderPointer(Vector2 pointer)
    {
        var bounds = visual.bounds;
        return bounds.Contains(new Vector3(pointer.x, pointer.y, bounds.center.z));
    }

    // Tenta soltar o próximo item do veículo e só avança na lista se o item aparecer no chão.
    public void OnMeleeHit(Vector2 dropPosition)
    {
        if (nextItem >= loot.Length)
            return;

        var entry = loot[nextItem];
        var item = new SurvivalItem(entry.Type, entry.Icon, entry.Effect, entry.Weight) { Ammo = entry.Ammo };
        if (ItemPickup.Spawn(item, dropPosition, visual.sharedMaterial, visual.sortingLayerID) != null)
            nextItem++;
    }
}
