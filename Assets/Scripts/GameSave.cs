using System;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class GameSave
{
    private const string Slot = "Survival.Save.v1";
    private static Checkpoint pending;
    private static string runId;

    [Serializable]
    internal sealed class Checkpoint
    {
        public string RunId;
        public string Scene;
        public string SavedAt;
        public Vector2 Position;
        public Player.TransferState Player;
        public SavedItem[] Items;
        public bool[] Crates;
        public bool WaterCollected;
        public bool FoodCollected;
        public int NextEncounter;
        public float StreetStartX;
        public float StreetProgress;
    }

    [Serializable]
    internal struct SavedItem
    {
        public ItemType Type;
        public int Effect;
        public int Ammo;
        public float Weight;
    }

    internal static void BeginRun()
    {
        pending = null;
        runId = Guid.NewGuid().ToString("N");
    }

    internal static void Write(Player player)
    {
        runId ??= Guid.NewGuid().ToString("N");
        var state = player.GetTransferState();
        var items = Array.ConvertAll(state.Backpack, item => new SavedItem
        {
            Type = item.Type, Effect = item.Effect, Ammo = item.Ammo, Weight = item.Weight
        });
        state.Backpack = null;
        var checkpoint = new Checkpoint
        {
            RunId = runId, Scene = player.gameObject.scene.name, SavedAt = DateTime.Now.ToString("g"),
            Position = player.transform.position, Player = state, Items = items
        };
        UnityEngine.Object.FindAnyObjectByType<SupplyMission>()?.SaveProgress(checkpoint);
        UnityEngine.Object.FindAnyObjectByType<ZombieSpawner>()?.SaveProgress(checkpoint);
        PlayerPrefs.SetString(Slot, JsonUtility.ToJson(checkpoint));
        PlayerPrefs.Save();
    }

    internal static Checkpoint Read()
    {
        if (!PlayerPrefs.HasKey(Slot))
            return null;

        try
        {
            var checkpoint = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(Slot));
            return checkpoint?.Player != null && checkpoint.Items != null && checkpoint.Player.Health > 0
                && !string.IsNullOrEmpty(checkpoint.Scene) && Application.CanStreamedLevelBeLoaded(checkpoint.Scene)
                ? checkpoint
                : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    internal static void Load(Checkpoint checkpoint)
    {
        pending = checkpoint;
        runId = checkpoint.RunId;
        SceneManager.LoadScene(checkpoint.Scene);
    }

    internal static Checkpoint TakePending(string scene)
    {
        if (pending == null || pending.Scene != scene)
            return null;

        var checkpoint = pending;
        pending = null;
        return checkpoint;
    }

    internal static void EndRun()
    {
        if (!string.IsNullOrEmpty(runId) && Read()?.RunId == runId)
        {
            PlayerPrefs.DeleteKey(Slot);
            PlayerPrefs.Save();
        }
        BeginRun();
    }
}
