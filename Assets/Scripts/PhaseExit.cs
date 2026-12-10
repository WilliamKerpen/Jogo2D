using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public sealed class PhaseExit : MonoBehaviour
{
    [SerializeField] private string titleScene = "TituloFase2";
    private bool transferring;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (transferring || !other.TryGetComponent(out Player player) || !player.IsAlive)
            return;

        transferring = true;
        player.PrepareTransfer();
        SceneManager.LoadScene(titleScene);
    }
}
