using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace CaseUnknown.Chat
{
    /// <summary>
    /// 전체 채팅 및 1:1 귓속말 전달을 담당한다.
    /// 귓속말은 ClientRpcParams로 송신자와 수신자에게만 전달하며, 호스트 임의 전체 공개 기능은 제공하지 않는다.
    /// 채팅 데이터는 사건 진실 데이터와 엄격히 분리한다.
    /// </summary>
    public sealed class ChatNetworkService : NetworkBehaviour
    {
        private readonly List<ChatMessageRecord> _localHistory = new List<ChatMessageRecord>();
        public IReadOnlyList<ChatMessageRecord> LocalHistory => _localHistory;

        public event Action<ChatMessageRecord> OnMessageReceived;

        [ServerRpc(RequireOwnership = false)]
        public void SendGlobalMessageServerRpc(FixedString512Bytes message, ServerRpcParams rpcParams = default)
        {
            string text = message.ToString();
            if (!ChatRoutingRules.IsValidMessage(text))
            {
                return;
            }

            ulong senderId = rpcParams.Receive.SenderClientId;
            ReceiveGlobalMessageClientRpc(senderId, message, DateTime.UtcNow.Ticks);
        }

        [ClientRpc]
        private void ReceiveGlobalMessageClientRpc(ulong senderClientId, FixedString512Bytes message, long timestampTicks)
        {
            var record = new ChatMessageRecord(ChatChannel.Global, senderClientId, 0UL, message.ToString(), timestampTicks);
            _localHistory.Add(record);
            OnMessageReceived?.Invoke(record);
        }

        [ServerRpc(RequireOwnership = false)]
        public void SendWhisperServerRpc(ulong targetClientId, FixedString512Bytes message, ServerRpcParams rpcParams = default)
        {
            string text = message.ToString();
            if (!ChatRoutingRules.IsValidMessage(text))
            {
                return;
            }

            ulong senderId = rpcParams.Receive.SenderClientId;
            ulong[] recipients = ChatRoutingRules.ResolveWhisperRecipients(senderId, targetClientId);

            var sendParams = new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = recipients
                }
            };

            ReceiveWhisperClientRpc(senderId, targetClientId, message, DateTime.UtcNow.Ticks, sendParams);
        }

        [ClientRpc]
        private void ReceiveWhisperClientRpc(
            ulong senderClientId,
            ulong targetClientId,
            FixedString512Bytes message,
            long timestampTicks,
            ClientRpcParams rpcParams = default)
        {
            var record = new ChatMessageRecord(ChatChannel.Whisper, senderClientId, targetClientId, message.ToString(), timestampTicks);
            _localHistory.Add(record);
            OnMessageReceived?.Invoke(record);
        }
    }
}
