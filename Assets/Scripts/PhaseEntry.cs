using UnityEngine;

public sealed class PhaseEntry : MonoBehaviour
{
    [SerializeField] private Player playerPrefab;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Rect walkableArea = new Rect(-7f, -4f, 67f, 28f);
    [SerializeField] private GroundPath groundPath;
    [SerializeField] private SpriteRenderer cameraBottomBackground;

    public Player Player { get; private set; }

    // Cria o jogador na entrada da fase e recupera os dados trazidos da fase anterior.
    private void Awake()
    {
        Vector3 position = transform.position;
        if (groundPath != null)
            position = groundPath.CenterAt(position.x);
        Player = Instantiate(playerPrefab, position, transform.rotation);
        Player.name = playerPrefab.name;
        Player.RestoreTransfer();
    }

    // Ativa a sobrevivência, configura os limites de movimento e posiciona a câmera.
    private void Start()
    {
        Player.EnableSurvival();
        if (groundPath != null)
            Player.SetGroundPath(groundPath);
        else
            Player.SetMovementBounds(walkableArea);
        LateUpdate();
    }

    // Acompanha o jogador com a câmera sem revelar a área abaixo do cenário.
    private void LateUpdate()
    {
        if (Player == null)
            return;

        var position = Player.transform.position;
        float cameraY = position.y + 2.5f;
        if (cameraBottomBackground != null)
            cameraY = Mathf.Max(cameraY, cameraBottomBackground.bounds.min.y + worldCamera.orthographicSize);

        worldCamera.transform.position = new Vector3(position.x, cameraY,
            worldCamera.transform.position.z);
    }
}
