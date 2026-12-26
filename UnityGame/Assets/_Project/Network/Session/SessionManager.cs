using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using CaseUnknown.Network.Core;
using CaseUnknown.Network.Lobby;

namespace CaseUnknown.Network.Session
{
    public enum SessionConnectionState
    {
        Disconnected,
        Connecting,
        ConnectedAsHost,
        ConnectedAsClient,
        HostDisconnected
    }

    /// <summary>
    /// Host-authoritative session manager handling player join/leave, duplicate connection checks,
    /// ready flags, match start validation, and clean shutdown when the host leaves.
    /// </summary>
    public sealed class SessionManager : MonoBehaviour
    {
        [Header("Early Dev Toggle (2 players for initial network test)")]
        [SerializeField] private bool allowEarlyTwoPlayerTest = true;

        private readonly Dictionary<ulong, LobbyMemberState> _members = new Dictionary<ulong, LobbyMemberState>();
        private readonly HashSet<ulong> _connectedSteamIds = new HashSet<ulong>();

        public SessionConnectionState ConnectionState { get; private set; } = SessionConnectionState.Disconnected;
        public IReadOnlyCollection<LobbyMemberState> Members => _members.Values;

        public event Action<LobbyMemberState> OnMemberJoined;
        public event Action<ulong> OnMemberLeft;
        public event Action<string> OnStartRejected;
        public event Action OnMatchStartApproved;
        public event Action<SessionConnectionState> OnConnectionStateChanged;

        public void InitializeNetworkCallbacks()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            nm.ConnectionApprovalCallback += HandleConnectionApproval;
            nm.OnClientConnectedCallback += HandleClientConnected;
            nm.OnClientDisconnectCallback += HandleClientDisconnected;
        }

        public void UnregisterNetworkCallbacks()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            nm.ConnectionApprovalCallback -= HandleConnectionApproval;
            nm.OnClientConnectedCallback -= HandleClientConnected;
            nm.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        public bool StartHostSession(string hostDisplayName, ulong hostSteamId = 0UL)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.StartHost())
            {
                return false;
            }

            _members.Clear();
            _connectedSteamIds.Clear();

            ulong hostClientId = nm.LocalClientId;
            RegisterMember(hostClientId, hostSteamId, hostDisplayName, isHost: true);
            SetConnectionState(SessionConnectionState.ConnectedAsHost);
            return true;
        }

        public bool StartClientSession()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return false;
            }

            SetConnectionState(SessionConnectionState.Connecting);
            return nm.StartClient();
        }

        public void ShutdownSession()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
            {
                nm.Shutdown();
            }

            _members.Clear();
            _connectedSteamIds.Clear();
            SetConnectionState(SessionConnectionState.Disconnected);
        }

        public void SetPlayerReady(ulong clientId, bool isReady)
        {
            if (_members.TryGetValue(clientId, out var member))
            {
                member.IsReady = isReady;
            }
        }

        public bool TryRequestMatchStart(ulong requesterClientId)
        {
            var nm = NetworkManager.Singleton;
            bool isHost = nm != null && nm.IsHost && requesterClientId == nm.LocalClientId;

            if (!LobbyRules.CanStartGame(_members.Values, isHost, allowEarlyTwoPlayerTest, out string reason))
            {
                OnStartRejected?.Invoke(reason);
                return false;
            }

            OnMatchStartApproved?.Invoke();
            return true;
        }

        private void HandleConnectionApproval(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            if (!LobbyRules.CanJoin(_members.Count, NetworkConfig.MaxPlayersPerLobby))
            {
                response.Approved = false;
                response.Reason = "Lobby is full (max 6 players).";
                return;
            }

            if (request.Payload != null && request.Payload.Length >= sizeof(ulong))
            {
                ulong incomingSteamId = BitConverter.ToUInt64(request.Payload, 0);
                if (incomingSteamId != 0UL && _connectedSteamIds.Contains(incomingSteamId))
                {
                    response.Approved = false;
                    response.Reason = "Duplicate Steam connection detected.";
                    return;
                }
            }

            response.Approved = true;
            response.CreatePlayerObject = true;
        }

        private void HandleClientConnected(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            if (nm.IsHost)
            {
                if (!_members.ContainsKey(clientId))
                {
                    RegisterMember(clientId, 0UL, $"Player_{clientId}", isHost: clientId == nm.LocalClientId);
                }
            }
            else if (clientId == nm.LocalClientId)
            {
                SetConnectionState(SessionConnectionState.ConnectedAsClient);
            }
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            if (!nm.IsHost && clientId == NetworkManager.ServerClientId)
            {
                _members.Clear();
                _connectedSteamIds.Clear();
                SetConnectionState(SessionConnectionState.HostDisconnected);
                return;
            }

            if (_members.TryGetValue(clientId, out var removed))
            {
                if (removed.SteamId != 0UL)
                {
                    _connectedSteamIds.Remove(removed.SteamId);
                }
                _members.Remove(clientId);
                OnMemberLeft?.Invoke(clientId);
            }
        }

        private void RegisterMember(ulong clientId, ulong steamId, string displayName, bool isHost)
        {
            var member = new LobbyMemberState(clientId, steamId, displayName, isHost, isReady: false);
            _members[clientId] = member;
            if (steamId != 0UL)
            {
                _connectedSteamIds.Add(steamId);
            }
            OnMemberJoined?.Invoke(member);
        }

        private void SetConnectionState(SessionConnectionState next)
        {
            if (ConnectionState == next)
            {
                return;
            }
            ConnectionState = next;
            OnConnectionStateChanged?.Invoke(next);
        }

        private void OnDestroy()
        {
            UnregisterNetworkCallbacks();
        }
    }
}
