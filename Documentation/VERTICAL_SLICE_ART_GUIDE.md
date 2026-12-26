# VERTICAL_SLICE_ART_GUIDE — PROJECT: CASE UNKNOWN

> **목적**: Windows 개발 PC(Intel i5-11300H / 16GB RAM / RTX 3050 Laptop)에서 **첫 번째 저택 복도 1개 구역(Vertical Slice)**을 빠르게 구축하고, **STEP 6(시각적 완성도 및 성능 검증)**을 통과하기 위한 실행 가이드입니다.  
> **기준 스타일**: **High-Craft Dark Low-Poly 3D + 고디테일 2D 증거 확대 뷰** ([`ART_DIRECTION.md`](ART_DIRECTION.md))

---

## 1. 1차 그레이박스 / 복도 구성 체크리스트

Unity 6.7 LTS (`6000.7`) URP Forward Renderer(DX11) 프로젝트에서 `WestHallway_VS` 테스트 씬을 생성합니다.

- **그리드 규격**: 바닥 타일 `2m × 2m`, 복도 폭 `4m`, 길이 `14m`, 천장 높이 `3.0m`
- **필수 배치 요소**:
  1. 좌측 콘솔 테이블 (`0.78m` 높이) + 증거 소품 2개 (회중시계, 찢어진 편지)
  2. 좌측 벽등 (`Warm Amber #E5A952`, `Baked/Mixed PointLight`)
  3. 복도 끝 창문 역광 (`Cold Moon Slate #6E8EA8`, `Directional/Spot` 또는 Emissive 패널 + 약한 `SpotLight`)
  4. 조사관 플레이어 테스트 프리팹 (`1.75m` 신장, 손전등 `SpotLight` 1개)
  5. NPC 집사/목격자 1명 (경직된 `Idle` 자세, 채도 20~30% 하향)
  6. 이상현상 테스트 프롭: 벽면 액자 1개 (회전 각도 변화 테스트)

---

## 2. URP 조명 및 Global Volume 기본 세팅

- **Environment Lighting**: 완전 검정 금지. `Source: Color`, `Ambient Color: #16202B` (약한 슬레이트 바운스 유지)
- **Fog**: `Enabled`, `Color: #14202B`, `Mode: Exponential Squared`, `Density: 0.035 ~ 0.05`
- **Global Volume (ACES 기준)**:
  - `Tonemapping`: `ACES`
  - `Color Adjustments`: `Post Exposure: 0.1`, `Contrast: +12`, `Saturation: -15`
  - `Vignette`: `Intensity: 0.25`, `Smoothness: 0.45`
  - `Bloom`: `Threshold: 1.0`, `Intensity: 0.25` (벽등·증거 림 강조용)
- **그림자 설정 (URP Asset)**:
  - `Shadow Resolution`: `2048` (필요 시 `1024`)
  - `Shadow Distance`: `18m ~ 22m`
  - `Additional Lights`: Per Pixel, 그림자 켜진 동적 광원 최소화

---

## 3. 증거 림 하이라이트(Rim Glow) 체크리스트

- **적용 대상**: 상호작용 가능한 증거 오브젝트 3D 프롭에만 적용 (`Clue Gold #F4C96B`)
- **셰이더 원칙**: 단순 `Fresnel Effect` × `_HighlightStrength` → Emissive 출력 (거리 `5m` 이내에서만 서서히 켜지게 제어)
- **2D 증거 확대 뷰 원칙**:
  - 문서/편지류 증거는 **텍스트 없는 빈 양피지 카드 배경 + Unity TextMeshPro 텍스트 레이어** 조합으로 제작합니다. (다국어 지원 및 범인의 증거 조작 상태 동적 반영 유리)
  - 사물류(회중시계, 열쇠, 잔 등)는 `1024×1024` 고디테일 2D 일러스트/이미지를 사용합니다.
  - 샘플 시안: 본 대화 아티팩트 내 `evidence_card_pocket_watch`, `evidence_card_torn_letter` 참고 *(최종 적용 전 텍스트 영역은 TMP로 분리)*

---

## 4. STEP 6 검증 체크리스트 (Windows / RTX 3050 Laptop)

| 검증 항목 | 통과 기준 | 확인 방법 |
|---|---|---|
| **캐릭터 ↔ 배경 일관성** | 플레이어·NPC·가구 채도와 명도가 튀지 않고 한 공간처럼 어울림 | 1080p 플레이 스크린샷 3장(정면/테이블/역광) 점검 |
| **UI ↔ 화면 일관성** | 채팅창(`[ALL]`/`[WHISPER]`)과 `[E]` 프롬프트가 어두운 배경/밝은 벽등 위에서 모두 즉시 읽힘 | 벽등 바로 앞 + 복도 끝 암부에서 각각 확인 |
| **증거 오브젝트 시인성** | 손전등을 켜지 않아도 콘솔 테이블의 증거 실루엣이 2초 내 식별됨 | 첫 진입 시 5초 테스트 |
| **공포 분위기** | 갑작스러운 점프스케어 없이 불안감·기괴한 정적이 느껴짐 | 안개/역광/NPC 경직 자세/드론 사운드 조합 확인 |
| **성능 (60 FPS)** | 1080p, Listen Server + 클라이언트 환경에서 **60 FPS 안정 유지** | Unity Profiler / Frame Debugger (`SetPass < 300`, `Tris < 300K`) |
| **라이선스 정합성** | 임포트한 모든 에셋이 [`Licenses/ASSET_LICENSES.csv`](Licenses/ASSET_LICENSES.csv)에 기록됨 | 누락 파일 0건 확인 |

---

## 5. 다음 권장 구현 순서
1. `ASSET_CATALOG.md`의 CC0 패키지(`Quaternius`, `KayKit`, `Kenney`, `Pretendard`, `Lucide`) 다운로드 및 `Assets/ThirdParty/` 임포트
2. 위 `WestHallway_VS` 씬 조립 및 LIGHTING/Volume 값 적용
3. `[E]` 조사 UI 팝업 + 2D 증거 카드 연동 테스트
4. Frame Debugger / Profiler 실측 결과를 기록하고 STEP 6 검증 완료 처리
