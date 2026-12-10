using UnityEngine;

public sealed class PhaseEntry : MonoBehaviour
{
    [SerializeField] private Player playerPrefab;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Rect walkableArea = new Rect(-7f, -4f, 67f, 28f);
    [SerializeField] private GroundPath groundPath;
    [SerializeField] private SpriteRenderer cameraBottomBackground;

    public Player Player { get; private set; }

    private void Awake()
    {
        Vector3 position = transform.position;
        if (groundPath != null)
            position = groundPath.CenterAt(position.x);
        Player = Instantiate(playerPrefab, position, transform.rotation);
        Player.name = playerPrefab.name;
        Player.RestoreTransfer();
    }

    private void Start()
    {
        Player.EnableSurvival();
        if (groundPath != null)
            Player.SetGroundPath(groundPath);
        else
            Player.SetMovementBounds(walkableArea);
        LateUpdate();
    }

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
