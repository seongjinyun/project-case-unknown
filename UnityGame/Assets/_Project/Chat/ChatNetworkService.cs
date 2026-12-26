using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace CaseUnknown.Chat
{
    /// <summary>
    /// Handles global chat and 1:1 whisper delivery.
    /// Whispers are delivered ONLY to sender and target via ClientRpcParams.
    /// Does NOT provide any host command to broadcast private whispers publicly.
    /// Chat data is kept strictly separate from secret case truth data.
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
