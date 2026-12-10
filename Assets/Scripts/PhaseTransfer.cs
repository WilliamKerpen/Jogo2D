using UnityEngine;

public sealed class PhaseTransfer : MonoBehaviour
{
    [SerializeField] private Player.TransferState state;

    internal Player.TransferState State
    {
        get => state;
        set => state = value;
    }
}
