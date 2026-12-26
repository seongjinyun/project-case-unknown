using System;

namespace CaseUnknown.Network.Core
{
    public enum SteamBuildEnvironment
    {
        DevelopmentSpaceWar480,
        Production
    }

    /// <summary>
    /// Centralizes network constants and separates development (App ID 480)
    /// from production Steam configuration.
    /// </summary>
    public static class NetworkConfig
    {
        public const uint SpaceWarTestAppId = 480u;
        public const int MinPlayersForMatch = 4;
        public const int MaxPlayersPerLobby = 6;
        public const int EarlyDevMinPlayers = 2;

        // Prevents App ID 480 lobby pollution from other developers.
        public const string LobbyGameKey = "cu_game";
        public const string LobbyGameValue = "project_case_unknown";
        public const string LobbyVersionKey = "cu_ver";
        public const string LobbyVersionValue = "0.2.0";
        public const string LobbyPublicKey = "cu_public";

        public static uint ResolveAppId(SteamBuildEnvironment env, uint productionAppId)
        {
            if (env == SteamBuildEnvironment.DevelopmentSpaceWar480)
            {
                return SpaceWarTestAppId;
            }

            if (productionAppId == 0u || productionAppId == SpaceWarTestAppId)
            {
                throw new InvalidOperationException(
                    "Production builds must configure a real Steam App ID (not 0 or 480).");
            }

            return productionAppId;
        }
    }
}
