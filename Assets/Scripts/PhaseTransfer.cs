using UnityEngine;

public sealed class PhaseTransfer : MonoBehaviour
{
    [SerializeField] private Player.TransferState state;

    // Permite que a fase de origem guarde os dados do jogador e que a próxima fase os recupere.
    internal Player.TransferState State
    {
        get => state;
        set => state = value;
    }
}
