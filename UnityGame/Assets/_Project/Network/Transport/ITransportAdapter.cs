using System;

namespace CaseUnknown.Network.Transport
{
    public enum TransportKind
    {
        UnityTransportLocal,
        SteamNetworkingSocketsSdr
    }

    /// <summary>
    /// Abstraction layer between NGO and concrete transport packages so
    /// Steam Networking Sockets (SDR) can be swapped in after Unity 6 verification.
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
