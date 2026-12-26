using System;
using System.Collections.Generic;
using UnityEngine;
using CaseUnknown.Network.Core;
#if STEAMWORKS_NET
using Steamworks;
#endif

namespace CaseUnknown.Network.Lobby
{
    /// <summary>
    /// Manages Steam Lobby creation, public listing with App ID 480 pollution filters,
    /// joining, leaving, friend invites, and random matchmaking foundation.
    /// </summary>
    public sealed class LobbyService : MonoBehaviour
    {
        public ulong CurrentLobbyId { get; private set; }
        public bool IsInLobby => CurrentLobbyId != 0UL;
        public bool IsLobbyPublic { get; private set; } = true;
        public IReadOnlyList<LobbySummary> LastFoundLobbies => _foundLobbies;

        private readonly List<LobbySummary> _foundLobbies = new List<LobbySummary>();

        public event Action<ulong> OnLobbyCreated;
        public event Action<ulong> OnLobbyJoined;
        public event Action OnLobbyLeft;
        public event Action<IReadOnlyList<LobbySummary>> OnLobbyListUpdated;
        public event Action<string> OnLobbyError;

#if STEAMWORKS_NET
        private CallResult<LobbyCreated_t> _lobbyCreatedResult;
        private CallResult<LobbyEnter_t> _lobbyEnteredResult;
        private CallResult<LobbyMatchList_t> _lobbyMatchListResult;
        private Callback<GameLobbyJoinRequested_t> _lobbyJoinRequestedCb;
        private bool _pendingRandomJoin;

        private void OnEnable()
        {
            _lobbyCreatedResult = CallResult<LobbyCreated_t>.Create(HandleLobbyCreated);
            _lobbyEnteredResult = CallResult<LobbyEnter_t>.Create(HandleLobbyEntered);
            _lobbyMatchListResult = CallResult<LobbyMatchList_t>.Create(HandleLobbyMatchList);
            _lobbyJoinRequestedCb = Callback<GameLobbyJoinRequested_t>.Create(HandleJoinRequested);
        }

        private void OnDisable()
        {
            _lobbyJoinRequestedCb?.Dispose();
            _lobbyJoinRequestedCb = null;
        }
#endif

        public void CreateLobby(bool isPublic, int maxMembers = NetworkConfig.MaxPlayersPerLobby)
        {
            int clampedMax = Mathf.Clamp(maxMembers, NetworkConfig.EarlyDevMinPlayers, NetworkConfig.MaxPlayersPerLobby);
            IsLobbyPublic = isPublic;

#if STEAMWORKS_NET
            ELobbyType lobbyType = isPublic ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly;
            var handle = SteamMatchmaking.CreateLobby(lobbyType, clampedMax);
            _lobbyCreatedResult.Set(handle);
#else
            OnLobbyError?.Invoke("STEAMWORKS_NET is not enabled. CreateLobby requires Steamworks.NET.");
#endif
        }

        public void RequestPublicLobbyList(bool joinRandomIfFound = false)
        {
#if STEAMWORKS_NET
            _pendingRandomJoin = joinRandomIfFound;
            // Filter out unrelated App ID 480 (SpaceWar) lobbies.
            SteamMatchmaking.AddRequestLobbyListStringFilter(
                NetworkConfig.LobbyGameKey,
                NetworkConfig.LobbyGameValue,
                ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(
                NetworkConfig.LobbyVersionKey,
                NetworkConfig.LobbyVersionValue,
                ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);

            var handle = SteamMatchmaking.RequestLobbyList();
            _lobbyMatchListResult.Set(handle);
#else
            OnLobbyError?.Invoke("STEAMWORKS_NET is not enabled. RequestPublicLobbyList requires Steamworks.NET.");
#endif
        }

        public void JoinLobby(ulong lobbyId)
        {
            if (lobbyId == 0UL)
            {
                OnLobbyError?.Invoke("Invalid lobby ID.");
                return;
            }

#if STEAMWORKS_NET
            var handle = SteamMatchmaking.JoinLobby(new CSteamID(lobbyId));
            _lobbyEnteredResult.Set(handle);
#else
            OnLobbyError?.Invoke("STEAMWORKS_NET is not enabled. JoinLobby requires Steamworks.NET.");
#endif
        }

        public void LeaveLobby()
        {
            if (!IsInLobby)
            {
                return;
            }

#if STEAMWORKS_NET
            SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));
#endif
            CurrentLobbyId = 0UL;
            OnLobbyLeft?.Invoke();
        }

        public void OpenFriendInviteOverlay()
        {
            if (!IsInLobby)
            {
                OnLobbyError?.Invoke("Join or create a lobby before inviting friends.");
                return;
            }

#if STEAMWORKS_NET
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(CurrentLobbyId));
#else
            OnLobbyError?.Invoke("STEAMWORKS_NET is not enabled. Friend invite overlay requires Steamworks.NET.");
#endif
        }

#if STEAMWORKS_NET
        private void HandleLobbyCreated(LobbyCreated_t data, bool ioFailure)
        {
            if (ioFailure || data.m_eResult != EResult.k_EResultOK)
            {
                OnLobbyError?.Invoke($"CreateLobby failed: ioFailure={ioFailure}, result={data.m_eResult}");
                return;
            }

            CurrentLobbyId = data.m_ulSteamIDLobby;
            var steamLobbyId = new CSteamID(CurrentLobbyId);
            SteamMatchmaking.SetLobbyData(steamLobbyId, NetworkConfig.LobbyGameKey, NetworkConfig.LobbyGameValue);
            SteamMatchmaking.SetLobbyData(steamLobbyId, NetworkConfig.LobbyVersionKey, NetworkConfig.LobbyVersionValue);
            SteamMatchmaking.SetLobbyData(steamLobbyId, NetworkConfig.LobbyPublicKey, IsLobbyPublic ? "1" : "0");
            OnLobbyCreated?.Invoke(CurrentLobbyId);
        }

        private void HandleLobbyEntered(LobbyEnter_t data, bool ioFailure)
        {
            if (ioFailure || data.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                OnLobbyError?.Invoke($"JoinLobby failed: ioFailure={ioFailure}, code={data.m_EChatRoomEnterResponse}");
                return;
            }

            CurrentLobbyId = data.m_ulSteamIDLobby;
            OnLobbyJoined?.Invoke(CurrentLobbyId);
        }

        private void HandleLobbyMatchList(LobbyMatchList_t data, bool ioFailure)
        {
            _foundLobbies.Clear();
            if (ioFailure)
            {
                OnLobbyError?.Invoke("RequestLobbyList failed due to IO error.");
                return;
            }

            for (int i = 0; i < data.m_nLobbiesMatching; i++)
            {
                var id = SteamMatchmaking.GetLobbyByIndex(i);
                int current = SteamMatchmaking.GetNumLobbyMembers(id);
                int max = SteamMatchmaking.GetLobbyMemberLimit(id);
                string ver = SteamMatchmaking.GetLobbyData(id, NetworkConfig.LobbyVersionKey);
                bool isPub = SteamMatchmaking.GetLobbyData(id, NetworkConfig.LobbyPublicKey) == "1";
                string name = SteamMatchmaking.GetLobbyData(id, "name");
                _foundLobbies.Add(new LobbySummary(id.m_SteamID, name, current, max, isPub, ver));
            }

            OnLobbyListUpdated?.Invoke(_foundLobbies);

            if (_pendingRandomJoin)
            {
                _pendingRandomJoin = false;
                var picked = LobbyRules.SelectRandomMatchCandidate(_foundLobbies, NetworkConfig.LobbyVersionValue, new System.Random());
                if (picked != null)
                {
                    JoinLobby(picked.LobbyId);
                }
                else
                {
                    OnLobbyError?.Invoke("No joinable public lobby matched random matchmaking criteria.");
                }
            }
        }

        private void HandleJoinRequested(GameLobbyJoinRequested_t data)
        {
            JoinLobby(data.m_steamIDLobby.m_SteamID);
        }
#endif
    }
}
