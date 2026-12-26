using System;
using System.Collections.Generic;
using System.Linq;

namespace CaseUnknown.CaseSystem
{
    public enum VoteOutcomeType : byte
    {
        Pending = 0,
        TieBreakRequired = 1,
        InvestigatorsWin = 2,
        CulpritWinsWrongAccusation = 3,
        CulpritWinsTimeout = 4,
        CulpritWinsTieAfterRevote = 5
    }

    public sealed class VotingResolution
    {
        public VoteOutcomeType Outcome { get; }
        public ulong? AccusedClientId { get; }
        public IReadOnlyList<ulong> TiedCandidateIds { get; }

        public VotingResolution(
            VoteOutcomeType outcome,
            ulong? accusedClientId = null,
            IReadOnlyList<ulong> tiedCandidateIds = null)
        {
            Outcome = outcome;
            AccusedClientId = accusedClientId;
            TiedCandidateIds = tiedCandidateIds ?? Array.Empty<ulong>();
        }
    }

    /// <summary>
    /// Enforces approved voting rules:
    /// - 1 final vote (90s)
    /// - Tie -> 1 tie-break revote (30s) among tied candidates
    /// - Tie again -> Culprit wins
    /// - Timeout / wrong accusation -> Culprit wins
    /// - Correct culprit accusation -> Investigators win
    /// </summary>
    public sealed class VotingSystem
    {
        public const float FinalVoteDurationSeconds = 90f;
        public const float TieBreakDurationSeconds = 30f;

        private readonly Dictionary<ulong, ulong> _votes = new Dictionary<ulong, ulong>();
        private HashSet<ulong> _allowedCandidates;
        private HashSet<ulong> _eligibleVoters;
        private bool _isTieBreakRound;

        public bool IsTieBreakRound => _isTieBreakRound;
        public int SubmittedVoteCount => _votes.Count;

        public void StartFinalVote(IReadOnlyCollection<ulong> playerIds)
        {
            if (playerIds == null || playerIds.Count == 0)
            {
                throw new ArgumentException("Player list cannot be empty.", nameof(playerIds));
            }
            _eligibleVoters = new HashSet<ulong>(playerIds);
            _allowedCandidates = new HashSet<ulong>(playerIds);
            _votes.Clear();
            _isTieBreakRound = false;
        }

        public void StartTieBreakVote(IReadOnlyCollection<ulong> playerIds, IReadOnlyCollection<ulong> tiedCandidates)
        {
            if (tiedCandidates == null || tiedCandidates.Count < 2)
            {
                throw new ArgumentException("Tie-break requires at least 2 candidates.", nameof(tiedCandidates));
            }
            _eligibleVoters = new HashSet<ulong>(playerIds);
            _allowedCandidates = new HashSet<ulong>(tiedCandidates);
            _votes.Clear();
            _isTieBreakRound = true;
        }

        public bool SubmitVote(ulong voterClientId, ulong targetClientId)
        {
            if (_eligibleVoters == null || !_eligibleVoters.Contains(voterClientId))
            {
                return false;
            }
            if (_allowedCandidates == null || !_allowedCandidates.Contains(targetClientId))
            {
                return false;
            }
            _votes[voterClientId] = targetClientId;
            return true;
        }

        public VotingResolution Resolve(ulong culpritClientId, bool timedOut = false)
        {
            if (timedOut)
            {
                return new VotingResolution(VoteOutcomeType.CulpritWinsTimeout);
            }

            if (_votes.Count == 0)
            {
                return new VotingResolution(VoteOutcomeType.CulpritWinsTimeout);
            }

            var tally = _votes.Values
                .GroupBy(id => id)
                .Select(g => new { ClientId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            int topCount = tally[0].Count;
            var leaders = tally.Where(x => x.Count == topCount).Select(x => x.ClientId).OrderBy(id => id).ToList();

            if (leaders.Count > 1)
            {
                if (_isTieBreakRound)
                {
                    return new VotingResolution(VoteOutcomeType.CulpritWinsTieAfterRevote, null, leaders);
                }
                return new VotingResolution(VoteOutcomeType.TieBreakRequired, null, leaders);
            }

            ulong accused = leaders[0];
            if (accused == culpritClientId)
            {
                return new VotingResolution(VoteOutcomeType.InvestigatorsWin, accused);
            }

            return new VotingResolution(VoteOutcomeType.CulpritWinsWrongAccusation, accused);
        }
    }
}
