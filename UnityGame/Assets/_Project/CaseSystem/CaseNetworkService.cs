using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using CaseUnknown.Roles;

namespace CaseUnknown.CaseSystem
{
    /// <summary>
    /// 클라이언트에 공개/전달해도 안전한 증거 요약 데이터.
    /// 범인 ID나 내부 사건 진실(CaseTruth)은 절대 포함하지 않는다.
    /// </summary>
    public readonly struct PublicEvidenceSnapshot : INetworkSerializable
    {
        public FixedString64Bytes EvidenceId;
        public FixedString128Bytes DisplayName;
        public FixedString512Bytes Description;
        public FixedString64Bytes LocationId;
        public bool IsTampered;

        public PublicEvidenceSnapshot(EvidenceItem item)
        {
            EvidenceId = new FixedString64Bytes(item.EvidenceId);
            DisplayName = new FixedString128Bytes(item.DisplayName);
            Description = new FixedString512Bytes(item.Description);
            LocationId = new FixedString64Bytes(item.LocationId);
            IsTampered = item.IsTampered;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref EvidenceId);
            serializer.SerializeValue(ref DisplayName);
            serializer.SerializeValue(ref Description);
            serializer.SerializeValue(ref LocationId);
            serializer.SerializeValue(ref IsTampered);
        }
    }

    /// <summary>
    /// 사건 생성, 증거 발견, 범인 전용 증거 조작을 호스트 권한으로 중계하는 NGO 서비스.
    /// - CaseTruth는 호스트 메모리에만 유지하며 클라이언트로 복제하지 않는다.
    /// - 개인 단서 및 범인 전용 단서는 대상 ClientId에만 개별 전송한다.
    /// - 개발용 로그에 범인 ID 또는 비공개 사건 정보를 출력하지 않는다.
    /// </summary>
    public sealed class CaseNetworkService : NetworkBehaviour
    {
        private CaseTruth _serverCaseTruth;
        private EvidenceTamperService _serverTamperService;

        private readonly List<PublicEvidenceSnapshot> _publicBoardEvidence = new List<PublicEvidenceSnapshot>();
        private readonly List<PublicEvidenceSnapshot> _localPrivateClues = new List<PublicEvidenceSnapshot>();

        public IReadOnlyList<PublicEvidenceSnapshot> PublicBoardEvidence => _publicBoardEvidence;
        public IReadOnlyList<PublicEvidenceSnapshot> LocalPrivateClues => _localPrivateClues;

        public event Action<PublicEvidenceSnapshot> OnPublicEvidenceDiscovered;
        public event Action<PublicEvidenceSnapshot> OnPrivateClueReceived;
        public event Action<string> OnTamperActionFailed;

        /// <summary>
        /// 호스트 전용: 진실 우선 순서로 사건을 생성하고 검증한 뒤 개인 단서/범인 전용 정보를 개별 전송한다.
        /// </summary>
        public bool InitializeCaseServerOnly(
            string caseId,
            CaseScenarioTemplate template,
            RoleNetworkService roleService,
            IReadOnlyList<ulong> allPlayerIds)
        {
            if (!IsServer || roleService == null || allPlayerIds == null || allPlayerIds.Count == 0)
            {
                return false;
            }

            ulong culpritClientId = 0UL;
            bool foundCulprit = false;
            var investigators = new List<ulong>();

            for (int i = 0; i < allPlayerIds.Count; i++)
            {
                ulong id = allPlayerIds[i];
                if (roleService.ServerVerifyIsCulprit(id))
                {
                    culpritClientId = id;
                    foundCulprit = true;
                }
                else
                {
                    investigators.Add(id);
                }
            }

            if (!foundCulprit)
            {
                return false;
            }

            var truth = CaseGeneratorAndValidator.GenerateCase(caseId, template, culpritClientId, investigators);
            var validation = CaseGeneratorAndValidator.ValidateCase(truth, allPlayerIds);
            if (!validation.IsValid)
            {
                return false;
            }

            _serverCaseTruth = truth;
            _serverTamperService = new EvidenceTamperService(maxTampers: 2, cooldownSeconds: 45.0);
            _publicBoardEvidence.Clear();
            ResetBoardClientRpc();

            // 개인 단서 및 범인 전용 단서는 대상 플레이어에게만 전송
            for (int i = 0; i < _serverCaseTruth.AllEvidence.Count; i++)
            {
                var item = _serverCaseTruth.AllEvidence[i];
                if (item.Visibility == EvidenceVisibility.PrivateClue && item.AssignedClientId.HasValue)
                {
                    SendTargetedClueClientRpc(
                        new PublicEvidenceSnapshot(item),
                        BuildSingleTargetParams(item.AssignedClientId.Value));
                }
                else if (item.Visibility == EvidenceVisibility.CulpritOnly)
                {
                    SendTargetedClueClientRpc(
                        new PublicEvidenceSnapshot(item),
                        BuildSingleTargetParams(_serverCaseTruth.CulpritClientId));
                }
            }

            return true;
        }

        /// <summary>
        /// 클라이언트가 증거 조사를 요청한다. 호스트가 검증 후 공용 사건 보드에 반영한다.
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void DiscoverEvidenceServerRpc(FixedString64Bytes evidenceId, ServerRpcParams rpcParams = default)
        {
            if (_serverCaseTruth == null)
            {
                return;
            }

            string targetId = evidenceId.ToString();
            var item = _serverCaseTruth.AllEvidence.FirstOrDefault(e => e.EvidenceId == targetId);
            if (item == null || item.Visibility != EvidenceVisibility.Public || item.IsDiscovered)
            {
                return;
            }

            item.IsDiscovered = true;
            BroadcastPublicEvidenceClientRpc(new PublicEvidenceSnapshot(item));
        }

        /// <summary>
        /// 범인이 제한적 증거 조작을 요청한다. 호스트가 역할/횟수/쿨다운을 검증하고 잔여 흔적을 공용 보드에 생성한다.
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void RequestTamperEvidenceServerRpc(FixedString64Bytes evidenceId, ServerRpcParams rpcParams = default)
        {
            if (_serverCaseTruth == null || _serverTamperService == null)
            {
                return;
            }

            ulong requesterId = rpcParams.Receive.SenderClientId;
            var result = _serverTamperService.TryTamperEvidence(
                _serverCaseTruth,
                requesterId,
                evidenceId.ToString(),
                DateTime.UtcNow);

            if (!result.Succeeded)
            {
                NotifyTamperFailedClientRpc(
                    new FixedString128Bytes(result.FailureReason),
                    BuildSingleTargetParams(requesterId));
                return;
            }

            if (result.SpawnedResidue != null)
            {
                BroadcastPublicEvidenceClientRpc(new PublicEvidenceSnapshot(result.SpawnedResidue));
            }
        }

        /// <summary>
        /// 서버 판정용: 현재 사건의 범인 ID를 서버 내부에서만 확인한다.
        /// </summary>
        public bool TryGetCulpritIdServerOnly(out ulong culpritClientId)
        {
            if (!IsServer || _serverCaseTruth == null)
            {
                culpritClientId = 0UL;
                return false;
            }
            culpritClientId = _serverCaseTruth.CulpritClientId;
            return true;
        }

        [ClientRpc]
        private void BroadcastPublicEvidenceClientRpc(PublicEvidenceSnapshot snapshot)
        {
            _publicBoardEvidence.Add(snapshot);
            OnPublicEvidenceDiscovered?.Invoke(snapshot);
        }

        [ClientRpc]
        private void SendTargetedClueClientRpc(PublicEvidenceSnapshot snapshot, ClientRpcParams rpcParams = default)
        {
            _localPrivateClues.Add(snapshot);
            OnPrivateClueReceived?.Invoke(snapshot);
        }

        [ClientRpc]
        private void NotifyTamperFailedClientRpc(FixedString128Bytes reason, ClientRpcParams rpcParams = default)
        {
            OnTamperActionFailed?.Invoke(reason.ToString());
        }

        [ClientRpc]
        private void ResetBoardClientRpc()
        {
            _publicBoardEvidence.Clear();
            _localPrivateClues.Clear();
        }

        private static ClientRpcParams BuildSingleTargetParams(ulong targetClientId)
        {
            return new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { targetClientId }
                }
            };
        }
    }
}
