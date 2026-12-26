# PHASE 3 코어 게임 시스템 보고서

> 작성일: 2026-12-26
> 상태: 순수 C# 코어 로직 구현 및 단위 테스트 완료 (`44 passed, 0 failed`) / Unity 씬·UI·네트워크 통합 대기(미검증)

## 1. 구현 완료 모듈
| 파일 | 역할 |
|---|---|
| `UnityGame/Assets/_Project/CaseSystem/CaseModels.cs` | 시나리오 템플릿, 호스트 전용 `CaseTruth`, 증거(`Public`/`PrivateClue`/`CulpritOnly`), NPC 목격 진술 |
| `UnityGame/Assets/_Project/CaseSystem/CaseGeneratorAndValidator.cs` | 진실 우선 사건 생성(템플릿 → 진실 → 범인 타임라인 → 객관적 증거/NPC 진술 → 개인 단서 → 자동 모순·해결 가능성 검증) |
| `UnityGame/Assets/_Project/CaseSystem/EvidenceTamperService.cs` | 범인 전용 제한적 증거 조작(횟수 제한, 쿨다운, **잔여 흔적 단서 필수 생성**) |
| `UnityGame/Assets/_Project/CaseSystem/VotingSystem.cs` | 최종 투표(90초), 동점 재투표 1회(30초), 재동점/타임아웃/오답 시 범인 승리, 정답 시 조사관 승리 |
| `UnityGame/Assets/_Project/Horror/HorrorEventScheduler.cs` | 비점프스케어 이상현상 및 플레이어별 개별 현상 스케줄러(**증거 진위 왜곡 금지 보장**) |

## 2. 검증 결과
- **`.NET 10.0.115` 단위 테스트 (`Tests/CoreLogic.Tests`)**: **`44 passed, 0 failed`**
  - 기존 34개 (App ID, 로비/매칭, 역할 배정, 로컬 테스트 설정, 채팅 라우팅) + 신규 10개 (사건 모순/해결 가능성, NPC 범인 차단, 증거 조작 제한/잔여 흔적, 최종/재투표 승리 판정, 호러 공정성)
- **미검증**: Unity 6.7 LTS 에디터 컴파일, NGO 네트워크 RPC 연동, UI/씬 배치, Steam App ID 480 실테스트
