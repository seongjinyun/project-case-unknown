# 단일 PC 초기 멀티플레이 테스트 설계 및 절차

> 작성일: 2026-12-26
> 상태: 코드 및 Windows 스크립트 작성 완료 / 실제 Unity Editor + 빌드 동시 실행 테스트 대기(미검증)

## 1. 지원 실행 방식
1. **Unity Editor → Host** (`LocalTestBootstrapper` 기본값: `Role=Host`, `InstanceId=editor-host`)
2. **빌드된 실행 파일 → Client** (`Builds/LocalTest/ProjectCaseUnknown.exe`, `Run-LocalClient.ps1`로 실행)

## 2. 로컬 네트워크 테스트 vs Steam 테스트 구분
| 구분 | 모드 | Transport / 인증 | 동일 PC 다중 실행 |
|---|---|---|---|
| **일반 로컬 네트워크** | `LocalLoopback` (`--test-mode=local`) | `Unity Transport` (`127.0.0.1:7777`), Steam 미사용 | 가능 (Steam 충돌 없음) |
| **Steam Lobby/인증 테스트** | `SteamAppId480` (`--test-mode=steam480`) | Steamworks App ID 480 + Steam Lobby | **동일 Steam 계정 충돌 가능** (별도 계정/PC 권장) |

- `LocalTestConfig.HasSteamAccountCollisionRisk`로 동일 Steam ID 충돌 위험을 판별한다.
- 동일 Steam 계정으로 두 인스턴스를 실행해도 정상 작동한다고 가정하지 않는다.

## 3. 별도 빌드 폴더 및 인스턴스별 로그 분리
- 테스트 빌드 경로: `Builds/LocalTest/ProjectCaseUnknown.exe`
- Unity 엔진 로그: `logs/instances/unity_client_<InstanceId>_<timestamp>.log`
- 앱 인스턴스 로그: `logs/instances/<role>_<InstanceId>_<timestamp>.log` (비공개 역할/범인 ID 출력 금지)

## 4. 단일 PC 테스트 확인 체크리스트 (실측 대기)
- [ ] 동일 PC에서 Unity Editor(Host)와 빌드 실행 파일(Client) 동시 실행
- [ ] 각 실행 인스턴스의 플레이어 ID 구분 (`editor-host` / `build-client-1` 등)
- [ ] 서로 다른 플레이어로 정상 등록
- [ ] 캐릭터 위치 및 게임 진행 상태 동기화
- [ ] 전체 채팅 전달
- [ ] 1:1 귓속말 전달 (송신자·수신자 전용, 제3자 미노출)
- [ ] 연결 종료 및 호스트 종료 처리
