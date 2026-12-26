using System;
using Unity.Collections;
using Unity.Netcode;

namespace CaseUnknown.Horror
{
    /// <summary>
    /// 비점프스케어 이상현상 및 플레이어별 개별 환각 이벤트를 동기화하는 NGO 서비스.
    /// 공정성 원칙: 모든 호러 연출은 증거 진위나 범인 정체를 변경하지 않는다.
    /// </summary>
    public sealed class HorrorNetworkService : NetworkBehaviour
    {
        private readonly HorrorEventScheduler _serverScheduler = new HorrorEventScheduler();

        public event Action<HorrorEventKind, string, bool> OnHorrorEventTriggered;

        /// <summary>
        /// 호스트 전용: 모든 플레이어가 함께 목격하는 이상현상을 발생시킨다.
        /// </summary>
        public void TriggerSharedAnomalyServerOnly(HorrorEventKind kind, string locationId)
        {
            if (!IsServer)
            {
                return;
            }

            _serverScheduler.TriggerSharedEvent(kind, locationId, DateTime.UtcNow);
            BroadcastSharedAnomalyClientRpc(kind, new FixedString64Bytes(locationId));
        }

        /// <summary>
        /// 호스트 전용: 특정 플레이어에게만 보이는 개별 환각 이벤트를 발생시킨다.
        /// </summary>
        public void TriggerPlayerHallucinationServerOnly(ulong targetClientId, string locationId)
        {
            if (!IsServer)
            {
                return;
            }

            _serverScheduler.TriggerPlayerSpecificEvent(targetClientId, locationId, DateTime.UtcNow);

            var rpcParams = new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { targetClientId }
                }
            };

            TriggerTargetedHallucinationClientRpc(new FixedString64Bytes(locationId), rpcParams);
        }

        [ClientRpc]
        private void BroadcastSharedAnomalyClientRpc(HorrorEventKind kind, FixedString64Bytes locationId)
        {
            OnHorrorEventTriggered?.Invoke(kind, locationId.ToString(), false);
        }

        [ClientRpc]
        private void TriggerTargetedHallucinationClientRpc(FixedString64Bytes locationId, ClientRpcParams rpcParams = default)
        {
            OnHorrorEventTriggered?.Invoke(HorrorEventKind.PlayerSpecificHallucination, locationId.ToString(), true);
        }
    }
}
