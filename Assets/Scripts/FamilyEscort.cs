using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class FamilyEscort : MonoBehaviour
{
    [System.Serializable]
    private struct Appearance
    {
        public Sprite idle;
        public Sprite[] walk;
    }

    internal sealed class Member
    {
        public readonly SpriteRenderer Visual;
        public readonly AudioSource DamageAudio;
        public readonly int MaxHealth;
        public int Health;
        public float WalkTime;
        public Vector2 Position => Visual.transform.position;

        // Associa a imagem e o áudio da acompanhante aos seus valores de vida inicial e máxima.
        public Member(SpriteRenderer visual, int health, AudioSource damageAudio)
        {
            Visual = visual;
            Health = MaxHealth = health;
            DamageAudio = damageAudio;
        }
    }

    [SerializeField] private Player player;
    [SerializeField] private Appearance wife;
    [SerializeField] private Appearance daughter;
    [SerializeField, Min(1f), Tooltip("Quadros por segundo da caminhada da esposa e da filha.")]
    private float quadrosPorSegundo = 6f;
    [SerializeField] private AudioClip wifeDamage;
    [SerializeField] private AudioClip daughterDamage;
    private readonly List<Vector2> trail = new List<Vector2>(24);
    private Member[] members;

    // Cria as acompanhantes, recupera o progresso salvo e inicia o trajeto da família.
    private void Start()
    {
        var renderer = player.GetComponentInChildren<SpriteRenderer>();
        Vector2 start = player.transform.position;
        members = new[]
        {
            CreateMember("Esposa", wife.idle, renderer, start - Vector2.right * 0.9f, 100, wifeDamage),
            CreateMember("Filha", daughter.idle, renderer, start - Vector2.right * 1.8f, 75, daughterDamage)
        };
        var saved = player.RestoredCheckpoint;
        if (saved?.FamilyHealth?.Length == members.Length && saved.FamilyPositions?.Length == members.Length)
        {
            for (int i = 0; i < members.Length; i++)
            {
                members[i].Health = Mathf.Clamp(saved.FamilyHealth[i], 1, members[i].MaxHealth);
                members[i].Visual.transform.position = player.ClampStreetPosition(saved.FamilyPositions[i]);
            }
        }
        trail.Add(members[1].Position);
        trail.Add(members[0].Position);
        trail.Add(start);
        player.SetFamily(this);
        UpdateHud();
    }

    // Posiciona a acompanhante na rua e configura seu desenho e seu som de dano.
    private Member CreateMember(string label, Sprite idle, SpriteRenderer source, Vector2 position, int health,
        AudioClip damageClip)
    {
        // FamilyEscort fica na câmera. Cada personagem precisa se mover no espaço da cena.
        var visual = new GameObject(label).AddComponent<SpriteRenderer>();
        visual.transform.position = player.ClampStreetPosition(position);
        visual.sprite = idle;
        visual.sharedMaterial = source.sharedMaterial;
        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.spriteSortPoint = SpriteSortPoint.Pivot;
        var damageAudio = visual.gameObject.AddComponent<AudioSource>();
        damageAudio.playOnAwake = false;
        damageAudio.clip = damageClip;
        damageAudio.volume = 0.75f;
        return new Member(visual, health, damageAudio);
    }

    // Registra o caminho recente do jogador e move cada acompanhante até seu ponto na fila.
    private void FixedUpdate()
    {
        if (!player.IsAlive)
            return;

        Vector2 position = player.transform.position;
        if ((position - trail[trail.Count - 1]).sqrMagnitude >= 0.09f)
        {
            trail.Add(position);
            if (trail.Count > 24)
                trail.RemoveAt(0);
        }

        Follow(members[0], wife, PointBehind(position, 0.9f));
        Follow(members[1], daughter, PointBehind(position, 1.8f));
    }

    // Percorre o trajeto de trás para frente até encontrar a distância indicada a partir do jogador.
    private Vector2 PointBehind(Vector2 from, float distance)
    {
        for (int i = trail.Count - 1; i >= 0; i--)
        {
            var point = trail[i];
            float span = Vector2.Distance(from, point);
            if (span >= distance)
                return Vector2.Lerp(from, point, distance / span);

            distance -= span;
            from = point;
        }
        return from;
    }

    // Aproxima a acompanhante do destino, orienta o sprite e alterna entre os passos e a pose de repouso.
    private void Follow(Member member, Appearance appearance, Vector2 destination)
    {
        Vector2 offset = destination - member.Position;
        if (offset.sqrMagnitude < 0.000001f)
        {
            member.Visual.sprite = appearance.idle;
            member.WalkTime = 0f;
            return;
        }

        float speed = Mathf.Max(5.2f, offset.magnitude * 2f);
        member.Visual.transform.position = Vector2.MoveTowards(member.Position, destination, speed * Time.fixedDeltaTime);
        if (Mathf.Abs(offset.x) > offset.magnitude * 0.1f)
            member.Visual.flipX = offset.x < 0f;

        member.WalkTime += Time.fixedDeltaTime;
        int frame = Mathf.FloorToInt(member.WalkTime * quadrosPorSegundo) % appearance.walk.Length;
        member.Visual.sprite = appearance.walk[frame];
    }

    // Procura a acompanhante viva mais próxima dentro do limite de distância informado.
    internal Member ClosestTarget(Vector2 origin, float distanceSquared)
    {
        Member closest = null;
        foreach (var member in members)
        {
            float distance = (member.Position - origin).sqrMagnitude;
            if (member.Health > 0 && distance < distanceSquared)
            {
                closest = member;
                distanceSquared = distance;
            }
        }
        return closest;
    }

    // Aplica o dano, toca o som e atualiza a vida na tela. A morte de uma acompanhante encerra a escolta.
    internal void Damage(Member member, int amount)
    {
        member.Health = Mathf.Max(0, member.Health - amount);
        if (member.DamageAudio.clip != null)
            member.DamageAudio.Play();
        UpdateHud();
        if (member.Health == 0)
            player.FailEscort();
    }

    // Usa o kit na acompanhante próxima com menor proporção de vida se ela estiver mais ferida que o jogador.
    internal bool TryHeal(int amount, float playerHealthFraction)
    {
        Member recipient = null;
        float lowestHealth = playerHealthFraction;
        foreach (var member in members)
        {
            float fraction = (float)member.Health / member.MaxHealth;
            if (fraction < lowestHealth && (member.Position - (Vector2)player.transform.position).sqrMagnitude <= 12.25f)
            {
                recipient = member;
                lowestHealth = fraction;
            }
        }
        if (recipient == null)
            return false;

        recipient.Health = Mathf.Min(recipient.MaxHealth, recipient.Health + amount);
        UpdateHud();
        return true;
    }

    // Verifica se as duas acompanhantes estão a até três unidades do jogador.
    internal bool CanLeave()
    {
        foreach (var member in members)
        {
            if ((member.Position - (Vector2)player.transform.position).sqrMagnitude > 9f)
                return false;
        }
        return true;
    }

    // Guarda a vida e a posição de cada acompanhante no ponto de salvamento.
    internal void SaveProgress(GameSave.Checkpoint checkpoint)
    {
        checkpoint.FamilyHealth = System.Array.ConvertAll(members, member => member.Health);
        checkpoint.FamilyPositions = System.Array.ConvertAll(members, member => member.Position);
    }

    // Envia os valores de vida da esposa e da filha para a interface.
    private void UpdateHud()
    {
        player.SetFamilyHealth(members[0].Health, members[0].MaxHealth, members[1].Health, members[1].MaxHealth);
    }
}
