# 무료 에셋 자동 다운로드 도구 (`tools/assets/`)

원격 환경 제한 및 Git 저장소 용량 보호를 위해, Windows 개발 PC에서 아래 스크립트를 1회 실행하여 무료 CC0/OFL/ISC 에셋을 `UnityGame/Assets/ThirdParty/`에 자동 배치합니다.  
**Unity 에디터를 열면 `Assets/ThirdParty/` 내부 파일이 자동으로 임포트됩니다.**

## 사용법 (PowerShell)

```powershell
# 1. 미리 보기 (다운로드 없이 확인)
.\tools\assets\Download-ThirdPartyAssets.ps1 -DryRun

# 2. 자동 다운로드 가능한 항목 일괄 다운로드 및 압축 해제
.\tools\assets\Download-ThirdPartyAssets.ps1

# 3. 수동 클릭(itch.io / Mixamo) 필요 페이지까지 브라우저로 한 번에 열기
.\tools\assets\Download-ThirdPartyAssets.ps1 -OpenManualLinks
```

## 참고
- `tools/assets/cache/` 및 `UnityGame/Assets/ThirdParty/`는 `.gitignore`에 등록되어 Git에 올라가지 않습니다.
- 수동 다운로드 팩은 안내되는 배치 위치(`UnityGame\Assets\ThirdParty\...`)에 압축만 풀어두면 됩니다.
- 라이선스 출처 원장은 [`../../Documentation/Licenses/ASSET_LICENSES.csv`](../../Documentation/Licenses/ASSET_LICENSES.csv)를 참고하세요.
