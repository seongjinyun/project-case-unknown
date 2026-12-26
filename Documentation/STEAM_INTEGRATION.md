# STEAM INTEGRATION — PROJECT: CASE UNKNOWN

## 1. Steamworks SDK 래퍼
- **우선 후보**: `Steamworks.NET` (MIT 라이선스, Valve C++ SDK 1:1 매핑, 100% API 커버리지)
- 실제 Unity 6.7 LTS Import 및 Windows 빌드 테스트 후 최종 버전 고정

## 2. Steam 등록 전 테스트 (App ID 480 - SpaceWar)
- **목적**: Steam Direct 등록비 지불/상점 페이지 공개 전 초기 멀티플레이 검증
- **테스트 가능 항목**: SDK 초기화, 사용자 정보, Lobby 생성/참가, 공개 방 검색, 친구 초대, 4~6인 소켓 통신
- **제한 및 주의사항**:
  1. **Lobby Pollution**: 공용 App ID라 타 게임 로비가 검색됨 → 고유 메타데이터 필터(예: `case_unknown_ver=0.1`) 필수
  2. **Region Isolation**: 원거리 테스트 시 로비 검색 거리 필터(`Worldwide`) 명시 필요
  3. **`steam_appid.txt`**: 개발/에디터/로컬 테스트 전용, **배포 빌드에서 반드시 제외**
  4. **실제 출시 App ID 전환 시**: 업적, 오버레이, 초대 딥링크 등 전 항목 재검증 필수
