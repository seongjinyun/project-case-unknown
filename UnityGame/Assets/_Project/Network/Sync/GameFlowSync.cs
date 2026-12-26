using Unity.Netcode;

namespace CaseUnknown.Network.Sync
{
    public enum MatchPhase : byte
    {
        Lobby = 0,
        Briefing = 1,
        Investigation = 2,
        FinalVoting = 3,
        TieBreakVoting = 4,
        ResultReveal = 5,
        SessionEnded = 6
    }

    /// <summary>
    /// Host-authoritative replication of the high-level public match phase.
    /// Does NOT replicate secret case truth or culprit identity until ResultReveal.
    /// </summary>
    public sealed class GameFlowSync : NetworkBehaviour
    {
        public NetworkVariable<MatchPhase> CurrentPhase = new NetworkVariable<MatchPhase>(
            MatchPhase.Lobby,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<int> ConnectedPlayerCount = new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public void SetPhaseServerOnly(MatchPhase nextPhase)
        {
            if (!IsServer)
            {
                return;
            }
            CurrentPhase.Value = nextPhase;
        }

        public void SetConnectedPlayerCountServerOnly(int count)
        {
            if (!IsServer)
            {
                return;
            }
            ConnectedPlayerCount.Value = count;
        }
    }
}
