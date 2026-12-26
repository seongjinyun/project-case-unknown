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
    /// 비점프스케어 심리적 호러 이벤트용 호스트 스케줄러.
    /// 공정성 보장: 호러 이벤트는 증거 진위나 범인 정체를 절대 변경하지 않는다.
    /// QA 검증용 로그에는 비공개 역할 정보를 포함하지 않는다.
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
