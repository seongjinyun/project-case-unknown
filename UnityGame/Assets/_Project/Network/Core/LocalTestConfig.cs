using System;
using System.IO;

namespace CaseUnknown.Network.Core
{
    public enum NetworkTestMode
    {
        /// <summary>
        /// Steamworks 초기화 없이 localhost Unity Transport를 사용한다.
        /// 단일 PC에서 Editor(Host) + Build(Client) 테스트할 때 권장된다.
        /// </summary>
        LocalLoopback,

        /// <summary>
        /// Steam Lobby 및 Steamworks(개발 시 App ID 480)를 사용한다.
        /// 동일 Steam 계정으로 두 인스턴스를 실행하면 충돌하거나 인증이 실패할 수 있다.
        /// </summary>
        SteamAppId480
    }

    public enum InstanceLaunchRole
    {
        Auto,
        Host,
        Client
    }

    public sealed class InstanceLaunchOptions
    {
        public NetworkTestMode TestMode { get; set; } = NetworkTestMode.LocalLoopback;
        public InstanceLaunchRole Role { get; set; } = InstanceLaunchRole.Auto;
        public string InstanceId { get; set; } = "default";
        public string HostAddress { get; set; } = "127.0.0.1";
        public ushort Port { get; set; } = 7777;
        public string LogDirectory { get; set; } = "logs/instances";
    }

    /// <summary>
    /// 단일 PC 다중 인스턴스 테스트용 순수 C# 도우미:
    /// LocalLoopback/Steam 모드를 분리하고 CLI 인수를 파싱하며 인스턴스별 로그 경로를 생성한다.
    /// </summary>
    public static class LocalTestConfig
    {
        public const string DefaultLocalBuildDir = "Builds/LocalTest";
        public const string DefaultInstanceLogDir = "logs/instances";
        public const ushort DefaultLocalPort = 7777;

        public static InstanceLaunchOptions ParseArgs(string[] args, bool isEditor)
        {
            var options = new InstanceLaunchOptions
            {
                Role = isEditor ? InstanceLaunchRole.Host : InstanceLaunchRole.Client,
                InstanceId = isEditor ? "editor-host" : "build-client-1"
            };

            if (args == null)
            {
                return options;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg))
                {
                    continue;
                }

                if (TryGetValue(arg, "--test-mode=", out string modeVal))
                {
                    if (string.Equals(modeVal, "steam", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(modeVal, "steam480", StringComparison.OrdinalIgnoreCase))
                    {
                        options.TestMode = NetworkTestMode.SteamAppId480;
                    }
                    else
                    {
                        options.TestMode = NetworkTestMode.LocalLoopback;
                    }
                }
                else if (TryGetValue(arg, "--role=", out string roleVal))
                {
                    if (string.Equals(roleVal, "host", StringComparison.OrdinalIgnoreCase))
                    {
                        options.Role = InstanceLaunchRole.Host;
                    }
                    else if (string.Equals(roleVal, "client", StringComparison.OrdinalIgnoreCase))
                    {
                        options.Role = InstanceLaunchRole.Client;
                    }
                }
                else if (TryGetValue(arg, "--instance-id=", out string idVal) && !string.IsNullOrWhiteSpace(idVal))
                {
                    options.InstanceId = SanitizeFileToken(idVal);
                }
                else if (TryGetValue(arg, "--host=", out string hostVal) && !string.IsNullOrWhiteSpace(hostVal))
                {
                    options.HostAddress = hostVal.Trim();
                }
                else if (TryGetValue(arg, "--port=", out string portVal) && ushort.TryParse(portVal, out ushort parsedPort))
                {
                    options.Port = parsedPort;
                }
                else if (TryGetValue(arg, "--log-dir=", out string logDirVal) && !string.IsNullOrWhiteSpace(logDirVal))
                {
                    options.LogDirectory = logDirVal.Trim();
                }
            }

            return options;
        }

        public static string BuildInstanceLogFilePath(InstanceLaunchOptions options, DateTime timestampUtc)
        {
            string logDir = string.IsNullOrWhiteSpace(options?.LogDirectory)
                ? DefaultInstanceLogDir
                : options.LogDirectory;
            string instanceId = SanitizeFileToken(options?.InstanceId ?? "instance");
            string role = (options?.Role ?? InstanceLaunchRole.Auto).ToString().ToLowerInvariant();
            string stamp = timestampUtc.ToString("yyyyMMdd_HHmmss");
            return Path.Combine(logDir, $"{role}_{instanceId}_{stamp}.log");
        }

        public static string BuildClientPlayerKey(InstanceLaunchOptions options, ulong clientId)
        {
            string instanceId = SanitizeFileToken(options?.InstanceId ?? "instance");
            return $"{instanceId}_c{clientId}";
        }

        public static bool HasSteamAccountCollisionRisk(ulong hostSteamId, ulong clientSteamId, NetworkTestMode mode)
        {
            if (mode != NetworkTestMode.SteamAppId480)
            {
                return false;
            }
            return hostSteamId != 0UL && hostSteamId == clientSteamId;
        }

        private static bool TryGetValue(string arg, string prefix, out string value)
        {
            if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                value = arg.Substring(prefix.Length);
                return true;
            }
            value = null;
            return false;
        }

        private static string SanitizeFileToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "instance";
            }

            var chars = raw.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                bool valid = char.IsLetterOrDigit(c) || c == '-' || c == '_';
                if (!valid)
                {
                    chars[i] = '_';
                }
            }
            return new string(chars);
        }
    }
}
