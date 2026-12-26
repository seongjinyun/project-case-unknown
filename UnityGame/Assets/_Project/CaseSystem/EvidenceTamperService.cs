using System;
using System.Collections.Generic;
using System.Linq;

namespace CaseUnknown.CaseSystem
{
    public sealed class TamperAttemptResult
    {
        public bool Succeeded { get; }
        public string FailureReason { get; }
        public EvidenceItem SpawnedResidue { get; }

        public TamperAttemptResult(bool succeeded, string failureReason, EvidenceItem spawnedResidue = null)
        {
            Succeeded = succeeded;
            FailureReason = failureReason ?? string.Empty;
            SpawnedResidue = spawnedResidue;
        }
    }

    /// <summary>
    /// Host-authoritative handler for the culprit's limited evidence tampering.
    /// Enforces:
    /// - Only the assigned culprit can tamper.
    /// - Strict max count cap and cooldown between actions.
    /// - Every tamper leaves a traceable residue clue for investigators.
    /// </summary>
    public sealed class EvidenceTamperService
    {
        private readonly int _maxTampers;
        private readonly TimeSpan _cooldown;
        private int _tampersUsed;
        private DateTime _lastTamperUtc = DateTime.MinValue;

        public int TampersUsed => _tampersUsed;
        public int RemainingTampers => Math.Max(0, _maxTampers - _tampersUsed);

        public EvidenceTamperService(int maxTampers = 2, double cooldownSeconds = 45.0)
        {
            _maxTampers = Math.Max(0, maxTampers);
            _cooldown = TimeSpan.FromSeconds(Math.Max(0.0, cooldownSeconds));
        }

        public TamperAttemptResult TryTamperEvidence(
            CaseTruth truth,
            ulong requesterClientId,
            string evidenceId,
            DateTime nowUtc)
        {
            if (truth == null)
            {
                return new TamperAttemptResult(false, "Active case truth is missing.");
            }

            if (requesterClientId != truth.CulpritClientId)
            {
                return new TamperAttemptResult(false, "Only the culprit can tamper with evidence.");
            }

            if (_tampersUsed >= _maxTampers)
            {
                return new TamperAttemptResult(false, "Maximum tamper limit reached.");
            }

            if (_lastTamperUtc != DateTime.MinValue && (nowUtc - _lastTamperUtc) < _cooldown)
            {
                return new TamperAttemptResult(false, "Tamper action is on cooldown.");
            }

            var target = truth.AllEvidence.FirstOrDefault(e => e.EvidenceId == evidenceId);
            if (target == null)
            {
                return new TamperAttemptResult(false, "Evidence not found.");
            }

            if (!target.IsTamperable)
            {
                return new TamperAttemptResult(false, "This evidence cannot be tampered with.");
            }

            if (target.IsTampered)
            {
                return new TamperAttemptResult(false, "Evidence has already been tampered with.");
            }

            if (!truth.ResidueEvidenceTemplates.TryGetValue(target.ResidueEvidenceId, out var residueTemplate))
            {
                return new TamperAttemptResult(false, "Residue clue template is missing.");
            }

            target.IsTampered = true;
            _tampersUsed++;
            _lastTamperUtc = nowUtc;

            var residueCopy = new EvidenceItem(
                evidenceId: residueTemplate.EvidenceId,
                displayName: residueTemplate.DisplayName,
                description: residueTemplate.Description,
                locationId: residueTemplate.LocationId,
                visibility: EvidenceVisibility.Public,
                isTamperable: false);

            return new TamperAttemptResult(true, string.Empty, residueCopy);
        }
    }
}
