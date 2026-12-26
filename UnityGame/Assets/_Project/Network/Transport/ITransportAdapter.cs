using System;

namespace CaseUnknown.Network.Transport
{
    public enum TransportKind
    {
        UnityTransportLocal,
        SteamNetworkingSocketsSdr
    }

    /// <summary>
    /// Unity 6 호환성 검증 후 Steam Networking Sockets(SDR) Transport로 교체할 수 있도록
    /// NGO와 실제 Transport 패키지 사이를 추상화하는 인터페이스.
    /// </summary>
    public interface ITransportAdapter
    {
        TransportKind Kind { get; }
        bool IsInitialized { get; }

        void InitializeForHost(ushort listenPort = 7777);
        void InitializeForClient(string hostIdentifier, ushort port = 7777);
        void Shutdown();

        event Action<string> OnTransportError;
        event Action OnDisconnected;
    }
}
