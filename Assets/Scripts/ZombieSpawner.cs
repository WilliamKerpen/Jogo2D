using System.Collections.Generic;
using UnityEngine;

public sealed class ZombieSpawner : MonoBehaviour
{
    [System.Serializable]
    private struct ZombieAppearance
    {
        public Sprite idle;
        public Sprite[] walk;
    }

    [System.Serializable]
    private struct Drop
    {
        public Sprite sprite;
        public int healing;
    }

    [SerializeField] private Player player;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private SpriteRenderer[] backgrounds;
    [SerializeField] private Rect road = new Rect(-8f, -4.5f, 40f, 3.5f);
    [SerializeField] private ZombieAppearance[] zombies;
    [SerializeField] private Drop[] drops;
    [SerializeField, Range(0f, 1f)] private float dropChance = 0.55f;
    [SerializeField, Min(1)] private int maxZombies = 7;

    private readonly List<Zombie> alive = new List<Zombie>();
    private float nextSpawn;
    private float cameraHeight;
    private Bounds sceneryBounds;

    private void Start()
    {
        cameraHeight = worldCamera.orthographicSize;
        sceneryBounds = backgrounds[0].bounds;
        foreach (var background in backgrounds)
            sceneryBounds.Encapsulate(background.bounds);

        // Keep the configured sidewalk and road heights while extending the street.
        road.xMin = sceneryBounds.min.x + 0.5f;
        road.xMax = sceneryBounds.max.x - 0.5f;
        player.SetMovementBounds(road);
        FollowPlayer();

        SpawnZombie();
        SpawnZombie();
        nextSpawn = Time.time + 4f;
    }

    private void Update()
    {
        if (!player.IsAlive || alive.Count >= maxZombies || Time.time < nextSpawn)
            return;

        SpawnZombie();
        nextSpawn = Time.time + Random.Range(3f, 5f);
    }

    private void LateUpdate()
    {
        FollowPlayer();
    }

    private void FollowPlayer()
    {
        worldCamera.orthographicSize = Mathf.Min(cameraHeight, sceneryBounds.extents.x / worldCamera.aspect);
        float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
        float x = Mathf.Clamp(player.transform.position.x, sceneryBounds.min.x + halfWidth, sceneryBounds.max.x - halfWidth);
        var position = worldCamera.transform.position;
        worldCamera.transform.position = new Vector3(x, position.y, position.z);
    }

    public void SpawnZombie()
    {
        var left = worldCamera.ViewportToWorldPoint(new Vector3(0.03f, 0.5f, 0f)).x;
        var right = worldCamera.ViewportToWorldPoint(new Vector3(0.97f, 0.5f, 0f)).x;
        float minDistance = Mathf.Min(4.5f, (right - left) * 0.4f);

        for (int attempt = 0; attempt < 12; attempt++)
        {
            var position = new Vector2(Random.Range(Mathf.Max(road.xMin, left), Mathf.Min(road.xMax, right)),
                Random.Range(road.yMin, road.yMax));
            if (((Vector2)player.transform.position - position).sqrMagnitude < minDistance * minDistance
                || Physics2D.OverlapCircle(position, 0.65f) != null
                || alive.Exists(zombie => ((Vector2)zombie.transform.position - position).sqrMagnitude < 1f))
                continue;

            var appearance = zombies[Random.Range(0, zombies.Length)];
            var instance = new GameObject("Zombie");
            instance.transform.position = position;
            SetVisual(instance.AddComponent<SpriteRenderer>());
            var enemy = instance.AddComponent<Zombie>();
            enemy.Initialize(player, appearance.idle, appearance.walk, Random.Range(1.55f, 2.25f));
            enemy.Defeated += OnZombieDefeated;
            alive.Add(enemy);
            return;
        }
    }

    private void OnZombieDefeated(Zombie zombie)
    {
        alive.Remove(zombie);
        if (Random.value >= dropChance)
            return;

        var drop = drops[Random.Range(0, drops.Length)];
        var instance = new GameObject(drop.sprite.name);
        instance.transform.position = zombie.transform.position;
        var visual = instance.AddComponent<SpriteRenderer>();
        visual.sprite = drop.sprite;
        SetVisual(visual);
        var size = drop.sprite.bounds.size;
        instance.transform.localScale = Vector3.one * (0.65f / Mathf.Max(size.x, size.y));
        var pickup = instance.AddComponent<HealthPickup>();
        pickup.Initialize(drop.healing, instance.transform.localScale.x);
    }

    private void SetVisual(SpriteRenderer visual)
    {
        visual.sharedMaterial = backgrounds[0].sharedMaterial;
        visual.sortingOrder = 1;
        visual.spriteSortPoint = SpriteSortPoint.Pivot;
    }
}
