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
    /// Host-side role assignment core (pure C#).
    /// Guarantees:
    /// - Exactly 1 Culprit chosen randomly from ALL connected players (including host).
    /// - All other players are Investigators.
    /// - Callers retrieve ONLY a specific player's own role via GetRoleForClient.
    /// - No logging of secret role identities.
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
        /// Server-internal check only. Do not expose to client UI prior to match end.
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
