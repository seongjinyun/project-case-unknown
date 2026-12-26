using System;
using System.Collections.Generic;

namespace CaseUnknown.Horror
{
    public enum HorrorEventKind : byte
    {
        LightingFlicker = 0,
        RoomGeometryShift = 1,
        NpcUnusualBehavior = 2,
        AmbientWhisperAudio = 3,
        PlayerSpecificHallucination = 4
    }

    public sealed class HorrorEventRecord
    {
        public string EventId { get; }
        public HorrorEventKind Kind { get; }
        public string LocationId { get; }
        public ulong? TargetClientId { get; }
        public DateTime TimestampUtc { get; }
        public bool AltersEvidenceTruth => false;

        public HorrorEventRecord(
            string eventId,
            HorrorEventKind kind,
            string locationId,
            ulong? targetClientId,
            DateTime timestampUtc)
        {
            EventId = eventId;
            Kind = kind;
            LocationId = locationId ?? string.Empty;
            TargetClientId = targetClientId;
            TimestampUtc = timestampUtc;
        }
    }

    /// <summary>
    /// Host-side scheduler for non-jumpscare psychological horror events.
    /// Fairness guarantee: horror events NEVER alter evidence truth or culprit identity.
    /// Logs event occurrences (without secret role info) for QA verification.
    /// </summary>
    public sealed class HorrorEventScheduler
    {
        private readonly List<HorrorEventRecord> _eventLog = new List<HorrorEventRecord>();
        public IReadOnlyList<HorrorEventRecord> EventLog => _eventLog;

        public HorrorEventRecord TriggerSharedEvent(HorrorEventKind kind, string locationId, DateTime nowUtc)
        {
            if (kind == HorrorEventKind.PlayerSpecificHallucination)
            {
                throw new InvalidOperationException("Use TriggerPlayerSpecificEvent for hallucinations.");
            }
            var record = new HorrorEventRecord(Guid.NewGuid().ToString("N"), kind, locationId, null, nowUtc);
            _eventLog.Add(record);
            return record;
        }

        public HorrorEventRecord TriggerPlayerSpecificEvent(ulong targetClientId, string locationId, DateTime nowUtc)
        {
            var record = new HorrorEventRecord(
                Guid.NewGuid().ToString("N"),
                HorrorEventKind.PlayerSpecificHallucination,
                locationId,
                targetClientId,
                nowUtc);
            _eventLog.Add(record);
            return record;
        }

        public void Reset()
        {
            _eventLog.Clear();
        }
    }
}
