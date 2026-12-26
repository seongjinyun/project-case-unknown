using System;

namespace CaseUnknown.Chat
{
    public enum ChatChannel : byte
    {
        Global = 0,
        Whisper = 1,
        System = 2,
        ClueShare = 3
    }

    public readonly struct ChatMessageRecord
    {
        public readonly ChatChannel Channel;
        public readonly ulong SenderClientId;
        public readonly ulong TargetClientId;
        public readonly string Text;
        public readonly long TimestampUtcTicks;

        public ChatMessageRecord(ChatChannel channel, ulong senderClientId, ulong targetClientId, string text, long timestampUtcTicks)
        {
            Channel = channel;
            SenderClientId = senderClientId;
            TargetClientId = targetClientId;
            Text = text ?? string.Empty;
            TimestampUtcTicks = timestampUtcTicks;
        }
    }

    /// <summary>
    /// Pure C# chat routing validation rules (separate from case truth data).
    /// </summary>
    public static class ChatRoutingRules
    {
        public const int MaxMessageLength = 300;

        public static bool IsValidMessage(string text)
        {
            return !string.IsNullOrWhiteSpace(text) && text.Length <= MaxMessageLength;
        }

        public static ulong[] ResolveWhisperRecipients(ulong senderClientId, ulong targetClientId)
        {
            if (senderClientId == targetClientId)
            {
                return new[] { senderClientId };
            }
            return new[] { senderClientId, targetClientId };
        }
    }
}
