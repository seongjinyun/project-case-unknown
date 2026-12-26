using System;
using System.Collections.Generic;
using System.Linq;

namespace CaseUnknown.CaseSystem
{
    /// <summary>
    /// 진실 우선 사건 생성기 및 논리적 일관성 검증기.
    /// 순서: 1) 시나리오 템플릿 → 2) 사건 진실 → 3) 범인 타임라인
    /// → 4) 객관적 공용 증거/잔여 흔적/NPC 목격 진술 → 5) 선택적 개인 단서 → 6) 모순 및 해결 가능성 검증.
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

            // 선택적 개인 단서: 추리 속도를 높이지만 없어도 사건 해결이 가능해야 한다.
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

            // 개인 단서가 없어도 공용 단서만으로 사건을 해결할 수 있어야 한다.
            int publicCount = truth.AllEvidence.Count(e => e.Visibility == EvidenceVisibility.Public);
            if (publicCount < 2)
            {
                result.Errors.Add("At least 2 public objective evidence items are required so private clues are optional.");
            }

            // 조작 가능한 모든 증거에는 역추적용 잔여 흔적 단서가 정의되어야 한다.
            foreach (var ev in truth.AllEvidence.Where(e => e.IsTamperable))
            {
                if (string.IsNullOrWhiteSpace(ev.ResidueEvidenceId)
                    || !truth.ResidueEvidenceTemplates.ContainsKey(ev.ResidueEvidenceId))
                {
                    result.Errors.Add($"Tamperable evidence '{ev.EvidenceId}' is missing a valid residue clue template.");
                }
            }

            // 범행 시간대를 뒷받침하는 NPC 목격 진술이 최소 1개 이상 필요하다.
            if (!truth.NpcStatements.Any(w => w.PointsToCulpritTimeline))
            {
                result.Errors.Add("At least one NPC witness statement must align with the culprit timeline.");
            }

            // 범인 전용 단서가 조사관에게 배정되면 오류로 처리한다.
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
