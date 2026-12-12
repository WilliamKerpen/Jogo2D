using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SupplyMission : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private SpriteRenderer[] crates;
    [SerializeField] private AudioClip cratePickupSound;
    [SerializeField] private SpriteRenderer water;
    [SerializeField] private SpriteRenderer food;
    [SerializeField] private string completionScene;
    [SerializeField] private float exitX;

    private int collected;
    private AudioSource pickupAudio;
    private bool completed;
    private bool atExit;
    private ItemPickup waterPickup;
    private ItemPickup foodPickup;

    // Ativa a sobrevivência, prepara o áudio e restaura os itens e as caixas conforme o salvamento.
    private void Start()
    {
        player.EnableSurvival();
        pickupAudio = gameObject.AddComponent<AudioSource>();
        pickupAudio.playOnAwake = false;
        var checkpoint = player.RestoredCheckpoint;
        waterPickup = PlacePickup(water, ItemType.Water, checkpoint?.WaterCollected == true);
        foodPickup = PlacePickup(food, ItemType.Food, checkpoint?.FoodCollected == true);
        if (checkpoint?.Crates != null)
        {
            for (int i = 0; i < Mathf.Min(crates.Length, checkpoint.Crates.Length); i++)
            {
                if (!checkpoint.Crates[i])
                    continue;

                crates[i].gameObject.SetActive(false);
                collected++;
            }
        }
        UpdateMissionText();
    }

    // Registra cada caixa alcançada, toca o som de coleta e libera a transição ao chegar à saída com todas as caixas.
    private void Update()
    {
        if (completed || !player.IsAlive || Time.timeScale == 0f)
            return;

        Vector2 position = player.transform.position;
        int previousCount = collected;
        foreach (var crate in crates)
        {
            if (!crate.gameObject.activeSelf || ((Vector2)crate.bounds.ClosestPoint(position) - position).sqrMagnitude > 0.25f)
                continue;

            crate.gameObject.SetActive(false);
            collected++;
            if (cratePickupSound != null)
                pickupAudio.PlayOneShot(cratePickupSound, 0.75f);
        }

        bool reachedExit = position.x >= exitX;
        if (reachedExit && collected == crates.Length)
        {
            completed = true;
            player.PrepareTransfer();
            SceneManager.LoadScene(completionScene);
            return;
        }

        if (collected == previousCount && reachedExit == atExit)
            return;

        atExit = reachedExit;
        UpdateMissionText();
    }

    // Mostra o total coletado e orienta o jogador conforme a situação da saída.
    private void UpdateMissionText()
    {
        string progress = $"{collected}/{crates.Length}";
        string message = atExit
            ? $"Saída bloqueada · Suprimentos {progress}"
            : collected == crates.Length
                ? $"Suprimentos {progress} · Vá até a saída →"
                : $"Colete os suprimentos {progress}";
        player.SetMissionText(message);
    }

    // Registra quais caixas, alimentos e bebidas já foram coletados.
    internal void SaveProgress(GameSave.Checkpoint checkpoint)
    {
        checkpoint.Crates = System.Array.ConvertAll(crates, crate => !crate.gameObject.activeSelf);
        checkpoint.WaterCollected = waterPickup == null;
        checkpoint.FoodCollected = foodPickup == null;
    }

    // Substitui a imagem do cenário por um item coletável se ele ainda estiver disponível.
    private static ItemPickup PlacePickup(SpriteRenderer source, ItemType type, bool alreadyCollected)
    {
        if (source == null)
            return null;

        var item = new SurvivalItem(type, source.sprite, 35, 0.5f);
        var pickup = alreadyCollected ? null
            : ItemPickup.Spawn(item, source.bounds.center, source.sharedMaterial, source.sortingLayerID);
        source.gameObject.SetActive(false);
        return pickup;
    }
}
