using System;
using System.Collections.Generic;
using Unity.Netcode;

namespace CaseUnknown.Roles
{
    /// <summary>
    /// Delivers each player's assigned role privately via targeted ClientRpcParams.
    /// Does NOT replicate roles through public NetworkVariables or write culprit IDs to logs.
    /// </summary>
    public sealed class RoleNetworkService : NetworkBehaviour
    {
        private readonly RoleAssignmentCore _serverRoleCore = new RoleAssignmentCore();

        public PlayerRole LocalPlayerRole { get; private set; } = PlayerRole.Unassigned;
        public event Action<PlayerRole> OnLocalRoleReceived;

        public void AssignAndDistributeServerOnly(
            IReadOnlyList<ulong> connectedClientIds,
            bool allowEarlyTwoPlayerTest = false)
        {
            if (!IsServer)
            {
                return;
            }

            _serverRoleCore.AssignRoles(connectedClientIds, new Random(), allowEarlyTwoPlayerTest);

            for (int i = 0; i < connectedClientIds.Count; i++)
            {
                ulong targetClientId = connectedClientIds[i];
                PlayerRole role = _serverRoleCore.GetRoleForClient(targetClientId);

                var rpcParams = new ClientRpcParams
                {
                    Send = new ClientRpcSendParams
                    {
                        TargetClientIds = new[] { targetClientId }
                    }
                };

                ReceiveOwnRoleClientRpc(role, rpcParams);
            }
        }

        [ClientRpc]
        private void ReceiveOwnRoleClientRpc(PlayerRole assignedRole, ClientRpcParams rpcParams = default)
        {
            LocalPlayerRole = assignedRole;
            OnLocalRoleReceived?.Invoke(assignedRole);
        }

        public bool ServerVerifyIsCulprit(ulong clientId)
        {
            if (!IsServer)
            {
                return false;
            }
            return _serverRoleCore.IsCulpritServerOnly(clientId);
        }

        public void ResetRolesServerOnly()
        {
            if (!IsServer)
            {
                return;
            }
            _serverRoleCore.Reset();
            ClearLocalRoleClientRpc();
        }

        [ClientRpc]
        private void ClearLocalRoleClientRpc()
        {
            LocalPlayerRole = PlayerRole.Unassigned;
            OnLocalRoleReceived?.Invoke(PlayerRole.Unassigned);
        }
    }
}
