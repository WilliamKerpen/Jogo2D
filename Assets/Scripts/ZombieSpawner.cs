using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ZombieSpawner : MonoBehaviour
{
    [System.Serializable]
    private struct ZombieAppearance
    {
        public Sprite idle;
        public Sprite corpse;
        public Sprite[] walk;
    }

    [System.Serializable]
    private struct Drop
    {
        public Sprite sprite;
        public ItemType type;
        public int effect;
        [Min(0.5f)] public float weight;
        [Min(1)] public int frequency;

        public bool IsWeapon => type == ItemType.Crowbar || type == ItemType.Pistol;
    }

    [SerializeField] private Player player;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private SpriteRenderer[] backgrounds;
    [SerializeField] private Rect road = new Rect(-8f, -4.5f, 40f, 3.5f);
    [SerializeField] private ZombieAppearance[] zombies;
    [SerializeField] private Drop[] drops;
    [SerializeField, Range(0f, 1f)] private float dropChance = 0.55f;
    [SerializeField, Min(1)] private int maxZombies = 7;
    [SerializeField, Min(1)] private int startingZombieLimit = 1;
    [SerializeField, Min(0.1f)] private float streetSpawnIntervalMultiplier = 1f;
    [SerializeField] private bool restorePlayerTransfer;
    [SerializeField] private bool streetProgressesLeft;
    [SerializeField] private Shader outlineShader;
    [SerializeField] private PhaseEntry phaseEntry;
    [SerializeField] private GroundPath groundPath;
    [SerializeField] private float[] encounterPositions;
    [SerializeField, Min(0f)] private float pathRespawnInterval;
    [SerializeField] private Collider2D pathSpawnBarrier;

    private const float CorpseWidth = 3f;
    private const int WeaponDropInterval = 3;

    private readonly List<Zombie> alive = new List<Zombie>();
    private bool previousKillDroppedNothing;
    private int killsSinceWeapon;
    private ItemType? lastDroppedType;
    private float lastSpawn;
    private float spawnDelayFactor = 1f;
    private bool hasSpawned;
    private float startX;
    private float furthestStreetProgress;
    private Material outlineMaterial;
    private float cameraHeight;
    private Bounds sceneryBounds;
    private int nextEncounter;
    private float nextPathRespawn;

    // Prepara os recursos visuais e configura a geração de zumbis conforme o cenário e o progresso salvo.
    private void Start()
    {
        if (outlineShader != null)
            outlineMaterial = new Material(outlineShader);

        if (groundPath != null)
        {
            player = phaseEntry.Player;
            player.EnableSurvival();
            nextEncounter = player.RestoredCheckpoint?.NextEncounter ?? 0;
            nextPathRespawn = Time.time + pathRespawnInterval;
            return;
        }

        if (restorePlayerTransfer)
            player.RestoreTransfer();
        player.EnableSurvival();
        cameraHeight = worldCamera.orthographicSize;
        sceneryBounds = backgrounds[0].bounds;
        foreach (var background in backgrounds)
            sceneryBounds.Encapsulate(background.bounds);

        // Keep the configured sidewalk and road heights while extending the street.
        road.xMin = sceneryBounds.min.x + 0.5f;
        road.xMax = sceneryBounds.max.x - 0.5f;
        player.SetMovementBounds(road);
        FollowPlayer();

        startX = player.transform.position.x;
        if (player.RestoredCheckpoint != null)
        {
            startX = player.RestoredCheckpoint.StreetStartX;
            furthestStreetProgress = player.RestoredCheckpoint.StreetProgress;
        }
        lastSpawn = Time.time;
    }

    // Decide quando gerar zumbis no caminho ou na rua respeitando os intervalos e o limite de inimigos ativos.
    private void Update()
    {
        if (Time.timeScale == 0f || !player.IsAlive)
            return;

        if (groundPath != null)
        {
            if (alive.Count >= maxZombies)
                return;

            SpawnEncounter();
            if (pathRespawnInterval > 0f && alive.Count < maxZombies && Time.time >= nextPathRespawn)
                RespawnOnPath();
            return;
        }

        float destinationX = streetProgressesLeft ? road.xMin : road.xMax;
        float currentProgress = Mathf.InverseLerp(startX, destinationX, player.transform.position.x);
        furthestStreetProgress = Mathf.Max(furthestStreetProgress, currentProgress);
        float progress = furthestStreetProgress;
        int startingLimit = Mathf.Min(startingZombieLimit, maxZombies);
        int activeLimit = Mathf.RoundToInt(Mathf.Lerp(startingLimit, maxZombies, progress));
        float delay = (hasSpawned ? Mathf.Lerp(14f, 3.5f, progress) : 4f)
            * spawnDelayFactor * streetSpawnIntervalMultiplier;
        if (alive.Count >= activeLimit || Time.time < lastSpawn + delay)
            return;

        if (SpawnZombie())
        {
            hasSpawned = true;
            lastSpawn = Time.time;
            spawnDelayFactor = Random.Range(0.85f, 1.15f);
        }
    }

    // Procura a imagem do tipo de item na lista de recompensas possíveis.
    internal Sprite ItemIcon(ItemType type)
    {
        foreach (var drop in drops)
        {
            if (drop.type == type)
                return drop.sprite;
        }

        return null;
    }

    // Guarda o próximo encontro e o avanço pela rua para retomar a partida.
    internal void SaveProgress(GameSave.Checkpoint checkpoint)
    {
        checkpoint.NextEncounter = nextEncounter;
        checkpoint.StreetStartX = startX;
        checkpoint.StreetProgress = furthestStreetProgress;
    }

    // Libera o material criado para destacar os zumbis selecionados.
    private void OnDestroy()
    {
        if (outlineMaterial != null)
            Destroy(outlineMaterial);
    }

    // Atualiza a câmera após o movimento do jogador nas fases sem caminho definido.
    private void LateUpdate()
    {
        if (groundPath == null)
            FollowPlayer();
    }

    // Cria o próximo zumbi programado quando o ponto do encontro entra na área visível permitida.
    private void SpawnEncounter()
    {
        if (nextEncounter >= encounterPositions.Length)
            return;

        float x = encounterPositions[nextEncounter];
        if (x > PathSpawnEndX)
        {
            nextEncounter++;
            return;
        }

        var position = groundPath.CenterAt(x);
        var viewport = worldCamera.WorldToViewportPoint(position);
        if (viewport.x < 0f || viewport.x > 0.96f || viewport.y < 0f || viewport.y > 0.95f)
            return;

        CreateZombie(position);
        nextEncounter++;
    }

    // Tenta repor um zumbi fora da tela e agenda a próxima tentativa conforme o resultado.
    private void RespawnOnPath()
    {
        float right = worldCamera.ViewportToWorldPoint(new Vector3(1.15f, 0.5f, 0f)).x;
        float left = worldCamera.ViewportToWorldPoint(new Vector3(-0.15f, 0.5f, 0f)).x;
        float endX = PathSpawnEndX;
        if ((right <= endX && TryRespawnAt(right))
            || (left >= groundPath.StartX && left <= endX && TryRespawnAt(left)))
        {
            nextPathRespawn = Time.time + pathRespawnInterval;
            return;
        }

        nextPathRespawn = Time.time + 1f;
    }

    private float PathSpawnEndX => pathSpawnBarrier == null
        ? groundPath.EndX
        : Mathf.Min(groundPath.EndX, pathSpawnBarrier.bounds.min.x - 1f);

    // Cria um zumbi no centro do caminho se houver espaço entre ele e os demais.
    private bool TryRespawnAt(float x)
    {
        var position = groundPath.CenterAt(x);
        if (alive.Exists(zombie => ((Vector2)zombie.transform.position - position).sqrMagnitude < 4f))
            return false;

        CreateZombie(position);
        return true;
    }

    // Acompanha o jogador na horizontal e limita a câmera às bordas do cenário.
    private void FollowPlayer()
    {
        worldCamera.orthographicSize = Mathf.Min(cameraHeight, sceneryBounds.extents.x / worldCamera.aspect);
        float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
        float x = Mathf.Clamp(player.transform.position.x, sceneryBounds.min.x + halfWidth, sceneryBounds.max.x - halfWidth);
        var position = worldCamera.transform.position;
        worldCamera.transform.position = new Vector3(x, position.y, position.z);
    }

    // Sorteia posições livres na parte visível da rua mantendo distância do jogador e de outros zumbis.
    private bool SpawnZombie()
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

            CreateZombie(position);
            return true;
        }

        return false;
    }

    // Cria o inimigo na posição escolhida e registra sua presença e o evento de derrota.
    private void CreateZombie(Vector2 position)
    {
        var appearance = zombies[Random.Range(0, zombies.Length)];
        var instance = new GameObject("Zombie");
        instance.transform.position = position;
        SetVisual(instance.AddComponent<SpriteRenderer>());
        var enemy = instance.AddComponent<Zombie>();
        enemy.Initialize(player, appearance.idle, appearance.walk, appearance.corpse,
            Random.Range(1.55f, 2.25f), outlineMaterial, groundPath);
        enemy.Defeated += OnZombieDefeated;
        alive.Add(enemy);
    }

    // Retira o zumbi da lista de ativos, deixa o corpo no cenário e decide se haverá recompensa.
    private void OnZombieDefeated(Zombie zombie)
    {
        alive.Remove(zombie);
        Vector3 deathPosition = zombie.transform.position;
        LeaveCorpse(zombie, deathPosition);
        killsSinceWeapon++;
        bool weaponDue = killsSinceWeapon >= WeaponDropInterval;
        if (!weaponDue && !previousKillDroppedNothing && Random.value >= dropChance)
        {
            previousKillDroppedNothing = true;
            return;
        }

        bool skipFood = lastDroppedType == ItemType.Food;
        if (!TryDropItem(deathPosition, weaponDue, skipFood))
            previousKillDroppedNothing = !TryDropItem(deathPosition, false, false);
    }

    // Sorteia um item entre os permitidos conforme a frequência de cada um e tenta colocá-lo no chão.
    private bool TryDropItem(Vector2 position, bool weaponsOnly, bool skipFood)
    {
        int total = 0;
        foreach (var drop in drops)
            if (CanDrop(drop, weaponsOnly, skipFood))
                total += drop.frequency;

        if (total <= 0)
            return false;

        int roll = Random.Range(0, total);
        foreach (var drop in drops)
        {
            if (!CanDrop(drop, weaponsOnly, skipFood))
                continue;

            roll -= drop.frequency;
            if (roll >= 0)
                continue;

            var item = new SurvivalItem(drop.type, drop.sprite, drop.effect, drop.weight);
            ItemPickup.Spawn(item, position, backgrounds[0].sharedMaterial,
                backgrounds[0].sortingLayerID);
            previousKillDroppedNothing = false;
            lastDroppedType = drop.type;
            if (drop.IsWeapon)
                killsSinceWeapon = 0;
            return true;
        }

        return false;
    }

    // Verifica se o item atende aos filtros de equipamento e alimento do sorteio atual.
    private static bool CanDrop(Drop drop, bool weaponsOnly, bool skipFood) =>
        drop.sprite != null && drop.frequency > 0 && (!weaponsOnly || drop.IsWeapon)
        && (!skipFood || drop.type != ItemType.Food);

    // Exibe a imagem do zumbi caído na posição e na direção em que ele morreu.
    private void LeaveCorpse(Zombie zombie, Vector3 deathPosition)
    {
        var corpse = zombie.CorpseSprite;
        if (corpse == null)
            return;

        var body = new GameObject("Zumbi ca?do");
        SceneManager.MoveGameObjectToScene(body, gameObject.scene);
        body.transform.position = deathPosition;
        body.transform.localScale = Vector3.one * (CorpseWidth / corpse.bounds.size.x);

        var visual = body.AddComponent<SpriteRenderer>();
        SetVisual(visual);
        visual.sprite = corpse;
        visual.flipX = zombie.FacingLeft;
        visual.sortingOrder = groundPath == null ? 0 : 1;
    }

    // Configura o material, a ordem de desenho e o ponto de referência do sprite.
    private void SetVisual(SpriteRenderer visual)
    {
        visual.sharedMaterial = backgrounds[0].sharedMaterial;
        visual.sortingOrder = 1;
        visual.spriteSortPoint = SpriteSortPoint.Pivot;
    }
}
