# PHASE 2 완료 보고서 — 멀티플레이 기반 구축

> 작성일: 2026-12-26
> 중요: 본 보고서는 **코드 구현 및 순수 C# 단위 테스트 결과**와 **실제 Unity/Steam 네트워크 테스트 결과(미검증)**를 엄격히 구분하여 기록한다.

## 1. 설치한 패키지와 버전 / 실제 사용한 Transport
- **설치한 Unity 패키지**: 없음 (현재 작업 환경은 Unity Editor / Steam 클라이언트 미설치 원격 Linux VM)
- **로컬 테스트 도구**: `.NET SDK 10.0.115` (순수 C# 코어 로직 단위 테스트용)
- **실제 사용한 Transport**: 인터페이스(`ITransportAdapter`)만 정의. Unity 6.7 LTS + NGO 2.x + Steam Networking Sockets(SDR) 실연결 패키지 설치 및 실측은 **Windows PC Unity 환경에서 수행 대기**.

## 2. 구현한 기능 (코드 작성 완료)
| 단계 | 파일 | 주요 구현 내용 |
|---|---|---|
| STEP 1 | `Network/Core/NetworkConfig.cs` | App ID 480(개발) / Production 분리, 최소 4·최대 6(초기 테스트 2인 허용), 고유 로비 필터 태그(`cu_game`, `cu_ver`) |
| STEP 1 | `Network/Transport/ITransportAdapter.cs` | Unity Transport ↔ Steam Networking Sockets(SDR) 교체 가능 어댑터 인터페이스 |
| STEP 1 | `Network/Steam/SteamSessionBootstrap.cs` | Steam API 초기화/종료, 사용자 정보, 연결 끊김 콜백 (`#if STEAMWORKS_NET` 가드) |
| STEP 2 & 4 | `Network/Lobby/LobbyModels.cs`, `LobbyService.cs` | 방 생성, 공개/친구전용, App ID 480 오염 방지 필터 목록 조회, 참가/나가기, 친구 초대, 랜덤 매칭 후보 선정, 준비/시작 조건 검증 |
| STEP 3 | `Network/Session/SessionManager.cs` | 호스트/클라이언트 구분, 입퇴장 감지, 중복 Steam ID 차단, 최대 6인 제한, 호스트 종료 시 세션 정리 |
| STEP 5 | `Network/Sync/PlayerNetworkState.cs`, `GameFlowSync.cs` | 공개 플레이어 정보/위치/상태/게임 진행 단계 동기화 (비밀 역할 정보 제외) |
| STEP 6 | `Roles/RoleAssignmentCore.cs`, `RoleNetworkService.cs` | 정확히 1명 무작위 범인 선정(호스트 포함), `ClientRpcParams` 개별 비공개 전송, 개발 로그 내 범인 ID 미출력 |

## 3. 테스트 환경 및 결과

### A. 순수 C# 코어 로직 단위 테스트 (실제 실행 완료)
- **환경**: Linux VM, `.NET 10.0.115`, `Tests/CoreLogic.Tests`
- **결과**: **`24 passed, 0 failed`**
  - App ID 480(개발) / Production(0, 480 차단) 검증 통과
  - 인원 제한(0~6 허용, 6/6 차단), 초기 2인/정식 4~6인 시작 조건, 비호스트 시작 차단, 미준비 차단 통과
  - 랜덤 매칭 공개/버전/정원 필터링 통과
  - 4/5/6인(및 초기 2인) 정확히 1명 범인 배정, **호스트 및 클라이언트 모두 범인 선정 가능**, 중복 ID 차단, Reset 검증 통과

### B. 실제 Unity / Steam 네트워크 테스트 (미검증 — 대기)
아래 항목은 **아직 실제 실행 및 검증되지 않았습니다**:
1. 호스트 방 생성 (Steam Lobby)
2. 다른 Steam 계정에서 방 검색 (App ID 480)
3. 클라이언트 방 참가
4. 2명 → 4명 → 6명 접속 상태 동기화
5. 플레이어 입·퇴장 실제 네트워크 처리
6. 게임 시작 요청 실제 네트워크 처리
7. 호스트 종료 시 클라이언트 정상 세션 이탈
8. Steam 연결 끊김 오류 처리

## 4. 해결되지 않은 문제 및 다음 페이즈 준비 상태
- **해결 필요**: Windows PC에 Unity 6.7 LTS + `com.unity.netcode.gameobjects`(2.x) + `Steamworks.NET` + Steam Networking Sockets(SDR) Transport 어댑터 설치 및 컴파일 확인
- **준비 상태**: Phase 2 기반 C# 모듈과 순수 로직 검증이 완료되어, Windows Unity 환경 연결 직후 **2인 → 4인 → 6인 Steam App ID 480 실테스트**를 진행할 수 있는 상태
