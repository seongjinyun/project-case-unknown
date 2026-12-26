using System;
using System.Collections.Generic;
using System.Linq;

namespace CaseUnknown.CaseSystem
{
    /// <summary>
    /// Truth-first case generator and logical consistency validator.
    /// Order:
    /// 1) Scenario template -> 2) Case truth -> 3) Culprit timeline
    /// -> 4) Objective public evidence + residue + NPC witness statements
    /// -> 5) Optional private clues -> 6) Contradiction & solvability validation.
    /// </summary>
    public static class CaseGeneratorAndValidator
    {
        public static CaseScenarioTemplate CreateDefaultManorTemplate()
        {
            return new CaseScenarioTemplate(
                templateId: "manor_01",
                title: "Blackwood Manor Outage",
                locationName: "Blackwood Manor",
                crimeTimeWindow: "22:10 - 22:25",
                crimeMethod: "Fuse box sabotage followed by staged lock-in",
                motiveHint: "Concealing an altered archive ledger");
        }

        public static CaseTruth GenerateCase(
            string caseId,
            CaseScenarioTemplate template,
            ulong culpritClientId,
            IReadOnlyList<ulong> investigatorClientIds)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            if (investigatorClientIds == null || investigatorClientIds.Count == 0)
            {
                throw new ArgumentException("At least one investigator is required.", nameof(investigatorClientIds));
            }
            if (investigatorClientIds.Contains(culpritClientId))
            {
                throw new InvalidOperationException("Culprit cannot also be listed as an investigator.");
            }

            string culpritTimeline = $"During {template.CrimeTimeWindow}, culprit accessed the fuse room and altered the archive seal.";

            var residueTemplates = new Dictionary<string, EvidenceItem>
            {
                ["ev_residue_fuse"] = new EvidenceItem(
                    evidenceId: "ev_residue_fuse",
                    displayName: "Fresh Scratch Marks on Fuse Latch",
                    description: "Indicates the fuse room evidence was recently moved or wiped.",
                    locationId: "fuse_room",
                    visibility: EvidenceVisibility.Public,
                    isTamperable: false)
            };

            var evidence = new List<EvidenceItem>
            {
                new EvidenceItem(
                    evidenceId: "ev_pub_fuse_log",
                    displayName: "Breaker Outage Log",
                    description: $"Power dropped inside {template.CrimeTimeWindow}. Matches the sabotage window.",
                    locationId: "fuse_room",
                    visibility: EvidenceVisibility.Public,
                    isTamperable: true,
                    residueEvidenceId: "ev_residue_fuse"),
                new EvidenceItem(
                    evidenceId: "ev_pub_archive_seal",
                    displayName: "Broken Archive Wax Seal",
                    description: "Tampered seal showing the ledger was opened right after the blackout.",
                    locationId: "study",
                    visibility: EvidenceVisibility.Public,
                    isTamperable: false),
                new EvidenceItem(
                    evidenceId: "ev_culprit_key_copy",
                    displayName: "Stashed Fuse Key Note",
                    description: "Culprit-only reminder of the alternate route used after sabotage.",
                    locationId: "hallway",
                    visibility: EvidenceVisibility.CulpritOnly,
                    isTamperable: false)
            };

            // Optional private clue: speeds up deduction, never strictly required to solve.
            ulong firstInvestigator = investigatorClientIds[0];
            var privateClue = new EvidenceItem(
                evidenceId: "ev_priv_glove_fiber",
                displayName: "Torn Coat Fiber",
                description: "Corroborates someone hurried between the fuse room and study.",
                locationId: "corridor",
                visibility: EvidenceVisibility.PrivateClue,
                isTamperable: false)
            {
                AssignedClientId = firstInvestigator
            };
            evidence.Add(privateClue);

            var witnesses = new List<WitnessStatement>
            {
                new WitnessStatement(
                    npcId: "npc_butler",
                    npcName: "Housekeeper (Witness)",
                    timeWindow: template.CrimeTimeWindow,
                    statementText: "Someone rushed out of the fuse room just before the hall lights died.",
                    referencedLocationId: "fuse_room",
                    pointsToCulpritTimeline: true),
                new WitnessStatement(
                    npcId: "npc_archivist",
                    npcName: "Archivist (Reference)",
                    timeWindow: "22:20 - 22:30",
                    statementText: "The study seal was intact earlier that evening.",
                    referencedLocationId: "study",
                    pointsToCulpritTimeline: false)
            };

            return new CaseTruth(
                caseId: string.IsNullOrWhiteSpace(caseId) ? Guid.NewGuid().ToString("N") : caseId,
                template: template,
                culpritClientId: culpritClientId,
                culpritTimelineSummary: culpritTimeline,
                allEvidence: evidence,
                npcStatements: witnesses,
                residueEvidenceTemplates: residueTemplates);
        }

        public static CaseValidationResult ValidateCase(CaseTruth truth, IReadOnlyList<ulong> allPlayerIds)
        {
            var result = new CaseValidationResult();
            if (truth == null)
            {
                result.Errors.Add("CaseTruth is null.");
                return result;
            }

            if (allPlayerIds == null || !allPlayerIds.Contains(truth.CulpritClientId))
            {
                result.Errors.Add("CulpritClientId must belong to an active player (NPC cannot be culprit).");
            }

            // Public clues alone must be sufficient to solve the case.
            int publicCount = truth.AllEvidence.Count(e => e.Visibility == EvidenceVisibility.Public);
            if (publicCount < 2)
            {
                result.Errors.Add("At least 2 public objective evidence items are required so private clues are optional.");
            }

            // Every tamperable evidence must define a valid residue clue for reverse tracing.
            foreach (var ev in truth.AllEvidence.Where(e => e.IsTamperable))
            {
                if (string.IsNullOrWhiteSpace(ev.ResidueEvidenceId)
                    || !truth.ResidueEvidenceTemplates.ContainsKey(ev.ResidueEvidenceId))
                {
                    result.Errors.Add($"Tamperable evidence '{ev.EvidenceId}' is missing a valid residue clue template.");
                }
            }

            // Must have at least one NPC witness corroborating the crime window.
            if (!truth.NpcStatements.Any(w => w.PointsToCulpritTimeline))
            {
                result.Errors.Add("At least one NPC witness statement must align with the culprit timeline.");
            }

            // CulpritOnly evidence must never be assigned to an investigator.
            foreach (var ev in truth.AllEvidence.Where(e => e.Visibility == EvidenceVisibility.CulpritOnly))
            {
                if (ev.AssignedClientId.HasValue && ev.AssignedClientId.Value != truth.CulpritClientId)
                {
                    result.Errors.Add($"CulpritOnly evidence '{ev.EvidenceId}' was assigned to a non-culprit.");
                }
            }

            return result;
        }
    }
}
