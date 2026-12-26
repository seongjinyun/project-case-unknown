# DATABASE & DATA STRUCTURE — PROJECT: CASE UNKNOWN

## 1. 핵심 데이터 모델 (ScriptableObject + Runtime State)

### RoleAssignment (Host 전용)
- `ClientId` (ulong)
- `Role`: `Culprit` (정확히 1명) | `Investigator` (3~5명)
- `PrivateTimelineIds`: 범인 전용 실제 행동/시간대 기록

### CaseTruth (진실 우선 생성, Host 전용)
- `CaseId`, `ScenarioTemplateId`, `LocationId`
- `CulpritClientId`
- `CrimeMethodId`, `MotiveSummary`, `TimelineEvents[]`
- `PrimaryClueIds[]`: 공용/객관적 핵심 단서 (개인 단서 없이도 해결 가능)
- `TamperResidueMap`: 범인이 증거를 조작했을 때 생성되는 잔여 흔적 단서 매핑

### EvidenceData
- `EvidenceId`, `DisplayName`, `Description`, `Category`
- `Visibility`: `Public` | `PrivateClue` | `CulpritOnly`
- `IsTamperable` (bool), `TamperCooldownSec` (float), `ResidueEvidenceId`

### ChatMessageData
- `MessageId`, `Channel`: `Global` | `Whisper` | `System` | `ClueShare`
- `SenderClientId`, `TargetClientId` (`Whisper` 전용)
- `Payload`, `TimestampUtc`, `IsRead` (클라이언트 로컬 상태)
