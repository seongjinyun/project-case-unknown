# 단일 PC 멀티플레이 로컬 테스트 도구

한 대의 Windows PC에서 **Unity Editor(Host)**와 **빌드된 실행 파일(Client)**을 동시에 실행해 초기 멀티플레이를 테스트하기 위한 스크립트입니다.

## 1. 개발 PC 자동 환경 세팅

```powershell
# 점검만 수행 (변경 없음)
.\tools\local-test\Setup-DevEnvironment.ps1 -DryRun

# 폴더 생성 및 상태 점검
.\tools\local-test\Setup-DevEnvironment.ps1

# 누락 도구까지 사용자 승인 후 winget 설치
.\tools\local-test\Setup-DevEnvironment.ps1 -InstallMissing
```

## 2. 단일 PC 테스트 절차 (로컬 네트워크)

1. Unity에서 테스트 빌드를 `Builds/LocalTest/ProjectCaseUnknown.exe` 경로에 생성합니다.
2. Unity Editor에서 Play를 실행합니다 (`LocalTestBootstrapper`가 Editor를 기본 `Host`로 설정, `127.0.0.1:7777`).
3. PowerShell에서 아래 명령으로 빌드 클라이언트를 실행합니다.

```powershell
.\tools\local-test\Run-LocalClient.ps1 -InstanceId build-client-1 -TestMode local
# 추가 클라이언트 실행 시 InstanceId만 다르게 지정
.\tools\local-test\Run-LocalClient.ps1 -InstanceId build-client-2 -TestMode local
```

## 3. 로그 분리 위치
- Unity 엔진 로그: `logs/instances/unity_client_<InstanceId>_<timestamp>.log`
- 앱 인스턴스 로그: `logs/instances/<role>_<InstanceId>_<timestamp>.log`

## 4. Steam 테스트와의 구분
- `local` (`LocalLoopback`): Steamworks 초기화를 건너뛰고 `Unity Transport` localhost로 연결합니다.
- `steam480` (`SteamAppId480`): Steam Lobby 및 Steam 인증을 테스트합니다. **동일 Steam 계정으로 두 인스턴스를 실행하면 세션/인증 충돌이 발생할 수 있으므로, 별도 계정 또는 별도 PC 테스트를 권장합니다.**
