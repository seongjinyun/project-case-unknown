using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CaseUnknown.Network.Sync
{
    public enum PlayerPresenceState : byte
    {
        Lobby = 0,
        Ready = 1,
        Investigating = 2,
        Interrogating = 3,
        Voting = 4,
        Disconnected = 5
    }

    /// <summary>
    /// Replicates ONLY public player info (display name, ready, presence, transform).
    /// NEVER store culprit role or private clues inside NetworkVariables here.
    /// </summary>
    public sealed class PlayerNetworkState : NetworkBehaviour
    {
        public NetworkVariable<FixedString64Bytes> DisplayName = new NetworkVariable<FixedString64Bytes>(
            new FixedString64Bytes("Investigator"),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> IsReady = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<PlayerPresenceState> PresenceState = new NetworkVariable<PlayerPresenceState>(
            PlayerPresenceState.Lobby,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkVariable<Vector3> SyncedPosition = new NetworkVariable<Vector3>(
            Vector3.zero,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        [ServerRpc]
        public void SetReadyServerRpc(bool ready)
        {
            IsReady.Value = ready;
            PresenceState.Value = ready ? PlayerPresenceState.Ready : PlayerPresenceState.Lobby;
        }

        [ServerRpc]
        public void SetDisplayNameServerRpc(FixedString64Bytes newName)
        {
            if (newName.Length == 0)
            {
                return;
            }
            DisplayName.Value = newName;
        }

        private void Update()
        {
            if (!IsSpawned)
            {
                return;
            }

            if (IsOwner)
            {
                SyncedPosition.Value = transform.position;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, SyncedPosition.Value, Time.deltaTime * 12f);
            }
        }
    }
}
