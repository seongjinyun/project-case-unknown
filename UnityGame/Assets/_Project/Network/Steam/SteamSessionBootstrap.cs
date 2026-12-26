using System;
using UnityEngine;
using CaseUnknown.Network.Core;
#if STEAMWORKS_NET
using Steamworks;
#endif

namespace CaseUnknown.Network.Steam
{
    /// <summary>
    /// Steamworks API 초기화, 사용자 정보 조회, 콜백 처리, 연결 끊김 감지 및 종료를 담당한다.
    /// 패키지 설치 전에도 컴파일되도록 STEAMWORKS_NET 심볼로 분리한다.
    /// </summary>
    public sealed class SteamSessionBootstrap : MonoBehaviour
    {
        [Header("Environment (Keep Dev 480 out of Release builds)")]
        [SerializeField] private SteamBuildEnvironment buildEnvironment = SteamBuildEnvironment.DevelopmentSpaceWar480;
        [SerializeField] private uint productionAppId = 0u;

        public bool IsSteamInitialized { get; private set; }
        public ulong LocalSteamId { get; private set; }
        public string LocalPersonaName { get; private set; } = string.Empty;
        public uint ActiveAppId { get; private set; }

        public event Action OnSteamReady;
        public event Action<string> OnSteamError;
        public event Action OnSteamConnectionLost;

#if STEAMWORKS_NET
        private Callback<SteamServersDisconnected_t> _serversDisconnectedCb;
        private Callback<SteamServerConnectFailure_t> _serverConnectFailureCb;
#endif

        public bool InitializeSteam()
        {
            if (IsSteamInitialized)
            {
                return true;
            }

            try
            {
                ActiveAppId = NetworkConfig.ResolveAppId(buildEnvironment, productionAppId);
            }
            catch (Exception ex)
            {
                OnSteamError?.Invoke(ex.Message);
                return false;
            }

#if STEAMWORKS_NET
            if (!Packsize.Test() || !DllCheck.Test())
            {
                OnSteamError?.Invoke("Steamworks.NET Packsize/DllCheck failed.");
                return false;
            }

            if (SteamAPI.RestartAppIfNecessary(new AppId_t(ActiveAppId)))
            {
                OnSteamError?.Invoke("Steam requested application restart through the Steam client.");
                return false;
            }

            if (!SteamAPI.Init())
            {
                OnSteamError?.Invoke("SteamAPI.Init() failed. Ensure Steam client is running and steam_appid.txt exists in Dev.");
                return false;
            }

            LocalSteamId = SteamUser.GetSteamID().m_SteamID;
            LocalPersonaName = SteamFriends.GetPersonaName();

            _serversDisconnectedCb = Callback<SteamServersDisconnected_t>.Create(_ =>
            {
                OnSteamConnectionLost?.Invoke();
            });
            _serverConnectFailureCb = Callback<SteamServerConnectFailure_t>.Create(_ =>
            {
                OnSteamConnectionLost?.Invoke();
            });

            IsSteamInitialized = true;
            OnSteamReady?.Invoke();
            return true;
#else
            OnSteamError?.Invoke("STEAMWORKS_NET scripting define is not enabled. Running without Steam API.");
            return false;
#endif
        }

        private void Update()
        {
#if STEAMWORKS_NET
            if (IsSteamInitialized)
            {
                SteamAPI.RunCallbacks();
            }
#endif
        }

        public void ShutdownSteam()
        {
            if (!IsSteamInitialized)
            {
                return;
            }

#if STEAMWORKS_NET
            _serversDisconnectedCb?.Dispose();
            _serverConnectFailureCb?.Dispose();
            _serversDisconnectedCb = null;
            _serverConnectFailureCb = null;
            SteamAPI.Shutdown();
#endif
            IsSteamInitialized = false;
            LocalSteamId = 0UL;
            LocalPersonaName = string.Empty;
        }

        private void OnApplicationQuit()
        {
            ShutdownSteam();
        }
    }
}
