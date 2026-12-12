using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public sealed class PhaseExit : MonoBehaviour
{
    [SerializeField] private string titleScene = "TituloFase2";
    [SerializeField] private bool carryPlayerState = true;
    private bool transferring;

    // Verifica se o objeto que entrou na saída pode iniciar a troca de cena.
    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTransfer(other);
    }

    // Repete a verificação enquanto o jogador aguarda a família na saída.
    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.TryGetComponent(out Player player) && player.Family != null)
            TryTransfer(other);
    }

    // Remove o aviso de espera quando o jogador sai da área antes da transição.
    private void OnTriggerExit2D(Collider2D other)
    {
        if (!transferring && other.TryGetComponent(out Player player) && player.Family != null)
            player.SetMissionText("");
    }

    // Confere se o jogador e a família podem sair, transfere o estado quando configurado e abre a próxima cena.
    private void TryTransfer(Collider2D other)
    {
        if (transferring || !other.TryGetComponent(out Player player) || !player.IsAlive)
            return;

        if (player.Family != null && !player.Family.CanLeave())
        {
            player.SetMissionText("Espere sua família para sair");
            return;
        }

        transferring = true;
        if (carryPlayerState)
            player.PrepareTransfer();
        SceneManager.LoadScene(titleScene);
    }
}
