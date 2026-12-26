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
    /// 공개 게임 진행 단계를 호스트 권한으로 동기화한다.
    /// ResultReveal 전까지 사건 진실이나 범인 ID를 복제하지 않는다.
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
