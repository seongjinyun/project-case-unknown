using System;
using System.Collections.Generic;
using CaseUnknown.Network.Core;

namespace CaseUnknown.Roles
{
    public enum PlayerRole : byte
    {
        Unassigned = 0,
        Investigator = 1,
        Culprit = 2
    }

    /// <summary>
    /// 호스트 측 역할 배정 코어(순수 C#).
    /// - 호스트 포함 전체 참가자 중 정확히 1명을 무작위로 범인으로 선정한다.
    /// - 나머지는 모두 조사관으로 배정한다.
    /// - GetRoleForClient는 해당 플레이어 본인의 역할만 반환하며 로그에 비밀 역할을 출력하지 않는다.
    /// </summary>
    public sealed class RoleAssignmentCore
    {
        private readonly Dictionary<ulong, PlayerRole> _assignments = new Dictionary<ulong, PlayerRole>();
        private ulong _culpritClientId;
        private bool _isAssigned;

        public bool IsAssigned => _isAssigned;
        public int AssignedCount => _assignments.Count;

        public void AssignRoles(IReadOnlyList<ulong> connectedClientIds, Random rng, bool allowEarlyTwoPlayerTest = false)
        {
            if (connectedClientIds == null || connectedClientIds.Count == 0)
            {
                throw new ArgumentException("Connected client list cannot be empty.", nameof(connectedClientIds));
            }

            int requiredMin = allowEarlyTwoPlayerTest
                ? NetworkConfig.EarlyDevMinPlayers
                : NetworkConfig.MinPlayersForMatch;

            if (connectedClientIds.Count < requiredMin || connectedClientIds.Count > NetworkConfig.MaxPlayersPerLobby)
            {
                throw new InvalidOperationException(
                    $"Player count {connectedClientIds.Count} is outside allowed range [{requiredMin}, {NetworkConfig.MaxPlayersPerLobby}].");
            }

            var uniqueIds = new HashSet<ulong>();
            for (int i = 0; i < connectedClientIds.Count; i++)
            {
                if (!uniqueIds.Add(connectedClientIds[i]))
                {
                    throw new InvalidOperationException("Duplicate client ID found in role assignment.");
                }
            }

            _assignments.Clear();
            int culpritIndex = (rng ?? new Random()).Next(connectedClientIds.Count);
            _culpritClientId = connectedClientIds[culpritIndex];

            for (int i = 0; i < connectedClientIds.Count; i++)
            {
                ulong id = connectedClientIds[i];
                _assignments[id] = id == _culpritClientId ? PlayerRole.Culprit : PlayerRole.Investigator;
            }

            _isAssigned = true;
        }

        public PlayerRole GetRoleForClient(ulong clientId)
        {
            if (!_isAssigned)
            {
                return PlayerRole.Unassigned;
            }
            return _assignments.TryGetValue(clientId, out var role) ? role : PlayerRole.Unassigned;
        }

        /// <summary>
        /// 서버 내부 판정 전용. 게임 종료 전 클라이언트 UI에 노출하지 않는다.
        /// </summary>
        public bool IsCulpritServerOnly(ulong clientId)
        {
            return _isAssigned && clientId == _culpritClientId;
        }

        public void Reset()
        {
            _assignments.Clear();
            _culpritClientId = 0UL;
            _isAssigned = false;
        }
    }
}
