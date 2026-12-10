using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SupplyMission : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private SpriteRenderer[] crates;
    [SerializeField] private SpriteRenderer water;
    [SerializeField] private SpriteRenderer food;
    [SerializeField] private string completionScene;
    [SerializeField] private float exitX;

    private int collected;
    private bool completed;
    private bool atExit;
    private ItemPickup waterPickup;
    private ItemPickup foodPickup;

    private void Start()
    {
        player.EnableSurvival();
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
        }

        bool reachedExit = position.x >= exitX;
        if (reachedExit && collected == crates.Length)
        {
            completed = true;
            SceneManager.LoadScene(completionScene);
            return;
        }

        if (collected == previousCount && reachedExit == atExit)
            return;

        atExit = reachedExit;
        UpdateMissionText();
    }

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

    internal void SaveProgress(GameSave.Checkpoint checkpoint)
    {
        checkpoint.Crates = System.Array.ConvertAll(crates, crate => !crate.gameObject.activeSelf);
        checkpoint.WaterCollected = waterPickup == null;
        checkpoint.FoodCollected = foodPickup == null;
    }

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
