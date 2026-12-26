using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using CaseUnknown.Network.Session;
using CaseUnknown.Network.Steam;

namespace CaseUnknown.Network.Core
{
    /// <summary>
    /// 단일 PC 멀티플레이 테스트 부트스트래퍼:
    /// - Unity Editor는 기본 Host, 빌드 실행 파일은 기본 Client로 동작한다.
    /// - LocalLoopback 모드에서는 Steam 초기화를 건너뛰어 계정 충돌을 방지한다.
    /// - 비공개 역할/사건 진실은 로그에 기록하지 않는다.
    /// </summary>
    public sealed class LocalTestBootstrapper : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SessionManager sessionManager;
        [SerializeField] private SteamSessionBootstrap steamBootstrap;

        [Header("Default Test Settings")]
        [SerializeField] private NetworkTestMode defaultTestMode = NetworkTestMode.LocalLoopback;
        [SerializeField] private string defaultHostAddress = "127.0.0.1";
        [SerializeField] private ushort defaultPort = LocalTestConfig.DefaultLocalPort;
        [SerializeField] private bool autoStartOnPlay = false;

        public InstanceLaunchOptions ActiveOptions { get; private set; }
        public string ActiveLogPath { get; private set; } = string.Empty;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            ActiveOptions = LocalTestConfig.ParseArgs(args, Application.isEditor);

            // CLI 인수가 없을 경우 인스펙터 기본값을 유지한다.
            if (!HasArgPrefix(args, "--test-mode="))
            {
                ActiveOptions.TestMode = defaultTestMode;
            }
            if (!HasArgPrefix(args, "--host="))
            {
                ActiveOptions.HostAddress = defaultHostAddress;
            }
            if (!HasArgPrefix(args, "--port="))
            {
                ActiveOptions.Port = defaultPort;
            }

            ActiveLogPath = LocalTestConfig.BuildInstanceLogFilePath(ActiveOptions, DateTime.UtcNow);
            WriteInstanceLog($"Initialized. Mode={ActiveOptions.TestMode}, Role={ActiveOptions.Role}, InstanceId={ActiveOptions.InstanceId}");
        }

        private void Start()
        {
            if (autoStartOnPlay)
            {
                StartConfiguredInstance();
            }
        }

        public void StartConfiguredInstance()
        {
            if (ActiveOptions.TestMode == NetworkTestMode.SteamAppId480)
            {
                if (steamBootstrap == null || !steamBootstrap.InitializeSteam())
                {
                    WriteInstanceLog("Steam initialization failed or unavailable. Same-account dual launch may collide.");
                    return;
                }
                WriteInstanceLog($"Steam initialized for AppId={steamBootstrap.ActiveAppId}");
            }
            else
            {
                ConfigureLocalUnityTransport();
            }

            if (sessionManager == null)
            {
                WriteInstanceLog("SessionManager reference is missing.");
                return;
            }

            sessionManager.InitializeNetworkCallbacks();

            if (ActiveOptions.Role == InstanceLaunchRole.Host)
            {
                string displayName = $"Host_{ActiveOptions.InstanceId}";
                ulong steamId = steamBootstrap != null && steamBootstrap.IsSteamInitialized ? steamBootstrap.LocalSteamId : 0UL;
                bool ok = sessionManager.StartHostSession(displayName, steamId);
                WriteInstanceLog($"StartHostSession result={ok}");
            }
            else
            {
                bool ok = sessionManager.StartClientSession();
                WriteInstanceLog($"StartClientSession result={ok}");
            }
        }

        private void ConfigureLocalUnityTransport()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            var utp = nm.GetComponent<UnityTransport>();
            if (utp != null)
            {
                utp.SetConnectionData(ActiveOptions.HostAddress, ActiveOptions.Port);
                WriteInstanceLog($"Configured UnityTransport {ActiveOptions.HostAddress}:{ActiveOptions.Port}");
            }
        }

        public void WriteInstanceLog(string message)
        {
            try
            {
                string dir = Path.GetDirectoryName(ActiveLogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string line = $"[{DateTime.UtcNow:O}] [{ActiveOptions?.InstanceId}] {message}{Environment.NewLine}";
                File.AppendAllText(ActiveLogPath, line);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to write instance log: {ex.Message}");
            }
        }

        private static bool HasArgPrefix(string[] args, string prefix)
        {
            if (args == null)
            {
                return false;
            }
            for (int i = 0; i < args.Length; i++)
            {
                if (!string.IsNullOrEmpty(args[i]) && args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
