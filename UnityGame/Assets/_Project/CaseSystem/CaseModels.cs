using System;
using System.Collections.Generic;

namespace CaseUnknown.CaseSystem
{
    public enum EvidenceVisibility : byte
    {
        Public = 0,
        PrivateClue = 1,
        CulpritOnly = 2
    }

    public sealed class EvidenceItem
    {
        public string EvidenceId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string LocationId { get; }
        public EvidenceVisibility Visibility { get; }
        public bool IsTamperable { get; }
        public string ResidueEvidenceId { get; }
        public bool IsDiscovered { get; set; }
        public bool IsTampered { get; set; }
        public ulong? AssignedClientId { get; set; }

        public EvidenceItem(
            string evidenceId,
            string displayName,
            string description,
            string locationId,
            EvidenceVisibility visibility,
            bool isTamperable = false,
            string residueEvidenceId = null)
        {
            EvidenceId = evidenceId ?? throw new ArgumentNullException(nameof(evidenceId));
            DisplayName = displayName ?? string.Empty;
            Description = description ?? string.Empty;
            LocationId = locationId ?? string.Empty;
            Visibility = visibility;
            IsTamperable = isTamperable;
            ResidueEvidenceId = residueEvidenceId ?? string.Empty;
        }
    }

    public sealed class WitnessStatement
    {
        public string NpcId { get; }
        public string NpcName { get; }
        public string TimeWindow { get; }
        public string StatementText { get; }
        public string ReferencedLocationId { get; }
        public bool PointsToCulpritTimeline { get; }

        public WitnessStatement(
            string npcId,
            string npcName,
            string timeWindow,
            string statementText,
            string referencedLocationId,
            bool pointsToCulpritTimeline)
        {
            NpcId = npcId ?? string.Empty;
            NpcName = npcName ?? string.Empty;
            TimeWindow = timeWindow ?? string.Empty;
            StatementText = statementText ?? string.Empty;
            ReferencedLocationId = referencedLocationId ?? string.Empty;
            PointsToCulpritTimeline = pointsToCulpritTimeline;
        }
    }

    public sealed class CaseScenarioTemplate
    {
        public string TemplateId { get; }
        public string Title { get; }
        public string LocationName { get; }
        public string CrimeTimeWindow { get; }
        public string CrimeMethod { get; }
        public string MotiveHint { get; }

        public CaseScenarioTemplate(
            string templateId,
            string title,
            string locationName,
            string crimeTimeWindow,
            string crimeMethod,
            string motiveHint)
        {
            TemplateId = templateId;
            Title = title;
            LocationName = locationName;
            CrimeTimeWindow = crimeTimeWindow;
            CrimeMethod = crimeMethod;
            MotiveHint = motiveHint;
        }
    }

    /// <summary>
    /// Host-only secret case truth. NEVER replicate this object directly to clients.
    /// </summary>
    public sealed class CaseTruth
    {
        public string CaseId { get; }
        public CaseScenarioTemplate Template { get; }
        public ulong CulpritClientId { get; }
        public string CulpritTimelineSummary { get; }
        public IReadOnlyList<EvidenceItem> AllEvidence { get; }
        public IReadOnlyList<WitnessStatement> NpcStatements { get; }
        public IReadOnlyDictionary<string, EvidenceItem> ResidueEvidenceTemplates { get; }

        public CaseTruth(
            string caseId,
            CaseScenarioTemplate template,
            ulong culpritClientId,
            string culpritTimelineSummary,
            IReadOnlyList<EvidenceItem> allEvidence,
            IReadOnlyList<WitnessStatement> npcStatements,
            IReadOnlyDictionary<string, EvidenceItem> residueEvidenceTemplates)
        {
            CaseId = caseId;
            Template = template;
            CulpritClientId = culpritClientId;
            CulpritTimelineSummary = culpritTimelineSummary;
            AllEvidence = allEvidence;
            NpcStatements = npcStatements;
            ResidueEvidenceTemplates = residueEvidenceTemplates;
        }
    }

    public sealed class CaseValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new List<string>();
    }
}
