using System;
using System.Collections.Generic;
using CaseUnknown.Network.Core;

namespace CaseUnknown.Network.Lobby
{
    public sealed class LobbySummary
    {
        public ulong LobbyId { get; }
        public string Name { get; }
        public int CurrentPlayers { get; }
        public int MaxPlayers { get; }
        public bool IsPublic { get; }
        public string VersionTag { get; }

        public LobbySummary(
            ulong lobbyId,
            string name,
            int currentPlayers,
            int maxPlayers,
            bool isPublic,
            string versionTag)
        {
            LobbyId = lobbyId;
            Name = name ?? string.Empty;
            CurrentPlayers = currentPlayers;
            MaxPlayers = maxPlayers;
            IsPublic = isPublic;
            VersionTag = versionTag ?? string.Empty;
        }
    }

    public sealed class LobbyMemberState
    {
        public ulong ClientId { get; }
        public ulong SteamId { get; }
        public string DisplayName { get; }
        public bool IsHost { get; }
        public bool IsReady { get; set; }

        public LobbyMemberState(ulong clientId, ulong steamId, string displayName, bool isHost, bool isReady = false)
        {
            ClientId = clientId;
            SteamId = steamId;
            DisplayName = displayName ?? string.Empty;
            IsHost = isHost;
            IsReady = isReady;
        }
    }

    /// <summary>
    /// Pure C# lobby validation rules (reusable in unit tests without Unity runtime).
    /// </summary>
    public static class LobbyRules
    {
        public static bool CanJoin(int currentPlayers, int maxPlayers)
        {
            int effectiveMax = Math.Min(maxPlayers, NetworkConfig.MaxPlayersPerLobby);
            return currentPlayers >= 0 && currentPlayers < effectiveMax;
        }

        public static bool CanStartGame(
            IReadOnlyCollection<LobbyMemberState> members,
            bool requesterIsHost,
            bool allowEarlyTwoPlayerTest,
            out string failureReason)
        {
            if (!requesterIsHost)
            {
                failureReason = "Only the host can start the match.";
                return false;
            }

            if (members == null || members.Count == 0)
            {
                failureReason = "Lobby has no connected players.";
                return false;
            }

            if (members.Count > NetworkConfig.MaxPlayersPerLobby)
            {
                failureReason = $"Player count exceeds maximum ({NetworkConfig.MaxPlayersPerLobby}).";
                return false;
            }

            int requiredMin = allowEarlyTwoPlayerTest
                ? NetworkConfig.EarlyDevMinPlayers
                : NetworkConfig.MinPlayersForMatch;

            if (members.Count < requiredMin)
            {
                failureReason = $"At least {requiredMin} players are required to start.";
                return false;
            }

            foreach (var member in members)
            {
                if (!member.IsReady)
                {
                    failureReason = $"Player '{member.DisplayName}' is not ready.";
                    return false;
                }
            }

            failureReason = string.Empty;
            return true;
        }

        public static LobbySummary SelectRandomMatchCandidate(
            IReadOnlyList<LobbySummary> candidates,
            string requiredVersionTag,
            Random rng)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            var eligible = new List<LobbySummary>();
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c != null
                    && c.IsPublic
                    && c.VersionTag == requiredVersionTag
                    && CanJoin(c.CurrentPlayers, c.MaxPlayers))
                {
                    eligible.Add(c);
                }
            }

            if (eligible.Count == 0)
            {
                return null;
            }

            return eligible[(rng ?? new Random()).Next(eligible.Count)];
        }
    }
}
