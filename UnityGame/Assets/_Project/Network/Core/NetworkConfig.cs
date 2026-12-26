using System;

namespace CaseUnknown.Network.Core
{
    public enum SteamBuildEnvironment
    {
        DevelopmentSpaceWar480,
        Production
    }

    /// <summary>
    /// 네트워크 상수를 중앙 관리하며 개발용(App ID 480)과 출시용 Steam 설정을 분리한다.
    /// </summary>
    public static class NetworkConfig
    {
        public const uint SpaceWarTestAppId = 480u;
        public const int MinPlayersForMatch = 4;
        public const int MaxPlayersPerLobby = 6;
        public const int EarlyDevMinPlayers = 2;

        // App ID 480 공용 테스트 환경에서 타 게임 로비와 섞이는 것을 방지한다.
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
