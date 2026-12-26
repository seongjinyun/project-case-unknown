using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace CaseUnknown.CaseSystem
{
    /// <summary>
    /// 최종 투표(90초) 및 동점 재투표(30초)를 호스트 권한으로 관리하는 NGO 서비스.
    /// 개별 투표 내용은 판정 전까지 다른 클라이언트에 공개하지 않는다.
    /// </summary>
    public sealed class VotingNetworkService : NetworkBehaviour
    {
        private readonly VotingSystem _serverVoting = new VotingSystem();
        private float _serverRemainingSeconds;
        private bool _serverVoteActive;

        /// <summary>
        /// 공개 동기화: 남은 투표 시간(초)
        /// </summary>
        public NetworkVariable<float> RemainingSeconds = new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        /// <summary>
        /// 공개 동기화: 재투표 진행 여부
        /// </summary>
        public NetworkVariable<bool> IsTieBreakActive = new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        private ulong _cachedCulpritClientId;
        private List<ulong> _cachedPlayerIds = new List<ulong>();

        public event Action<VoteOutcomeType, ulong> OnVoteResolved;
        public event Action<ulong[]> OnTieBreakStarted;

        /// <summary>
        /// 호스트 전용: 최종 투표(90초)를 시작한다.
        /// </summary>
        public void StartFinalVoteServerOnly(IReadOnlyList<ulong> playerIds, ulong culpritClientId)
        {
            if (!IsServer || playerIds == null || playerIds.Count == 0)
            {
                return;
            }

            _cachedPlayerIds = new List<ulong>(playerIds);
            _cachedCulpritClientId = culpritClientId;
            _serverVoting.StartFinalVote(_cachedPlayerIds);
            _serverRemainingSeconds = VotingSystem.FinalVoteDurationSeconds;
            _serverVoteActive = true;

            RemainingSeconds.Value = _serverRemainingSeconds;
            IsTieBreakActive.Value = false;
        }

        /// <summary>
        /// 클라이언트가 지목할 플레이어 ID를 제출한다. 호스트가 자격과 후보 유효성을 검증한다.
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void SubmitVoteServerRpc(ulong targetClientId, ServerRpcParams rpcParams = default)
        {
            if (!_serverVoteActive)
            {
                return;
            }

            ulong voterId = rpcParams.Receive.SenderClientId;
            if (!_serverVoting.SubmitVote(voterId, targetClientId))
            {
                return;
            }

            if (_serverVoting.SubmittedVoteCount >= _cachedPlayerIds.Count)
            {
                ResolveCurrentRoundServerOnly(timedOut: false);
            }
        }

        private void Update()
        {
            if (!IsServer || !_serverVoteActive)
            {
                return;
            }

            _serverRemainingSeconds -= Time.deltaTime;
            RemainingSeconds.Value = Mathf.Max(0f, _serverRemainingSeconds);

            if (_serverRemainingSeconds <= 0f)
            {
                ResolveCurrentRoundServerOnly(timedOut: true);
            }
        }

        private void ResolveCurrentRoundServerOnly(bool timedOut)
        {
            var resolution = _serverVoting.Resolve(_cachedCulpritClientId, timedOut);

            if (resolution.Outcome == VoteOutcomeType.TieBreakRequired)
            {
                var tiedArray = new ulong[resolution.TiedCandidateIds.Count];
                for (int i = 0; i < resolution.TiedCandidateIds.Count; i++)
                {
                    tiedArray[i] = resolution.TiedCandidateIds[i];
                }

                _serverVoting.StartTieBreakVote(_cachedPlayerIds, tiedArray);
                _serverRemainingSeconds = VotingSystem.TieBreakDurationSeconds;
                RemainingSeconds.Value = _serverRemainingSeconds;
                IsTieBreakActive.Value = true;
                NotifyTieBreakClientRpc(tiedArray);
                return;
            }

            _serverVoteActive = false;
            RemainingSeconds.Value = 0f;
            ulong accused = resolution.AccusedClientId ?? 0UL;
            BroadcastVoteResolvedClientRpc(resolution.Outcome, accused);
        }

        [ClientRpc]
        private void NotifyTieBreakClientRpc(ulong[] tiedCandidateIds)
        {
            OnTieBreakStarted?.Invoke(tiedCandidateIds);
        }

        [ClientRpc]
        private void BroadcastVoteResolvedClientRpc(VoteOutcomeType outcome, ulong accusedClientId)
        {
            OnVoteResolved?.Invoke(outcome, accusedClientId);
        }
    }
}
