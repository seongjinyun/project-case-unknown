# ASSET_CATALOG — PROJECT: CASE UNKNOWN

> **상태**: STEP 5 초기 무료 에셋 조사 완료 (2026-12-26)  
> **기준 아트스타일**: **High-Craft Dark Low-Poly 3D + 고디테일 2D 증거 확대 뷰**  
> **정책**: 상업적 이용이 명확한 **무료 에셋 우선(CC0 / OFL / ISC / 로열티 프리)**. 유료 에셋 구매는 사용자 승인 없이 진행하지 않음. 라이선스 전체 원장은 [`Licenses/ASSET_LICENSES.csv`](Licenses/ASSET_LICENSES.csv) 참고.

---

## 1. 3D 에셋 (캐릭터 / 환경 / 가구 / 소품)

| 카테고리 | 에셋명 | 출처 | 라이선스 | 사용 목적 | 적용 위치 | Unity 6 / 비고 |
|---|---|---|---|---|---|---|
| 플레이어/NPC 캐릭터 | **Quaternius — Ultimate Modular Characters** | [quaternius.com](https://quaternius.com/packs/ultimatemodularcharacters.html) | CC0 | 플레이어 4~6인 및 NPC 기본 모듈러 베이스 | `Assets/ThirdParty/Quaternius/` | FBX/glTF 지원, Humanoid 리타겟팅 가능 |
| 플레이어/NPC 베이스 | **Quaternius — Universal Base Characters** | [quaternius.com](https://quaternius.com/packs/universalbasecharacters.html) | CC0 | Universal Animation Library 호환 기본 캐릭터 | `Assets/ThirdParty/Quaternius/` | 의상 색상 변형으로 6인 구분 |
| 실내 가구/소품 | **KayKit — Furniture Bits** | [itch.io](https://kaylousberg.itch.io/furniture-bits) | CC0 | 테이블, 의자, 책장, 침대 등 저택 실내 가구 | `Assets/ThirdParty/KayKit/` | 50+ 모델, 1024×1024 단일 그라디언트 아틀라스(128px 다운샘플 가능) |
| 실내 가구/소품 (보조) | **Kenney — Furniture Kit (CC0)** | [itch.io (GLB pack)](https://eclair-assets.itch.io/furniture-kit-glb-pack-140-free-cc0-3d-models) | CC0 | 보조 가구·소품 140종 조합용 | `Assets/ThirdParty/Kenney/` | 채도 낮추기 및 단일 머티리얼 정리 권장 |
| 호러/외곽 소품 | **Kenney — Graveyard Kit** | [itch.io](https://kenney-assets.itch.io/graveyard-kit) | CC0 | 저택 외부 창밖 정원·담장·촛대·으스스한 실루엣 | `Assets/ThirdParty/Kenney/` | 80+ 모델, 창밖 달빛 역광 연출용 |
| 건축/외부 도시 | **Kenney — Retro Urban Kit** | [itch.io](https://kenney-assets.itch.io/retro-urban-kit) | CC0 | 추후 타 사건 맵(거리·건물 외곽) 확장 후보 | `Assets/ThirdParty/Kenney/` | OBJ/FBX/glTF 포함 |
| 실내 모듈러(검토) | **Unity Asset Store — Low Poly House Interior (Free 검색 후보)** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/low-poly-house-interior-228744) | Unity Standard EULA *(임포트 전 무료 여부 재확인)* | 저택 기본 방/복도 모듈 보완 후보 | `Assets/ThirdParty/UnityStore/` | **다운로드 전 가격($0 여부) 및 URP 호환 재검증 필수** |
| 증거 3D 소품 | Unity 기본 프리미티브 + 소품 수정 | 자체 조합 | 자체 제작 | 회중시계, 편지, 열쇠, 잔, 파일 등 월드 배치용 | `Assets/_Project/Art/EvidenceProps/` | 상세 판독은 **2D 증거 확대 뷰**가 담당 |

> **무료 에셋 부족 시 대안 순서**:  
> 1) 다른 무료 CC0 에셋 검색 → 2) 기존 에셋 조합/수정 → 3) Unity 기본 프리미티브/ProBuilder → 4) Blender 로우폴리 자체 제작 → 5) 생성형 AI (2D 증거 카드 우선)

---

## 2. 그래픽 / 텍스처 / 머티리얼 / 효과

| 카테고리 | 에셋/기능 | 출처 | 라이선스 | 사용 목적 | 적용 위치 | 비고 |
|---|---|---|---|---|---|---|
| PBR 텍스처 (보조) | **Poly Haven — Textures** (Plaster/Wood/Metal) | [polyhaven.com](https://polyhaven.com/textures) | CC0 | 바닥·벽·금속의 미세한 질감 보조 (1K 이하 사용) | `Assets/_Project/Art/Textures/` | 4K/8K 금지, **1K(1024px) 이하**만 사용 |
| PBR 텍스처 (보조) | **ambientCG — Surface Materials** | [ambientcg.com](https://ambientcg.com/list) | CC0 | 목재 마루·석고 벽 등 타일링 텍스처 | `Assets/_Project/Art/Textures/` | 채도 35% 이하로 보정 후 적용 |
| 조명/안개/포스트 프로세싱 | Unity 6 URP 내장 기능 | Unity 6.7 LTS | Unity License | Global Volume, ACES Tonemapping, Vignette, Bloom, Fog | `Assets/_Project/Art/Volumes/` | RTX 3050 Laptop 60 FPS 예산 내 운용 |
| 증거 강조 셰이더 | 자체 URP Shader Graph (Rim Glow) | 자체 제작 | 자체 제작 | 조사 가능 증거 오브젝트 `Clue Gold (#F4C96B)` 외곽 강조 | `Assets/_Project/Art/Shaders/` | 거리 제한 + 단순 Fresnel 연산 |
| 파티클(먼지/안개) | Unity Particle System (기본) | Unity 6.7 LTS | Unity License | 손전등 속 먼지, 복도 바닥 저층 안개 | `Assets/_Project/Art/VFX/` | 낮은 파티클 수 유지 |

---

## 3. 애니메이션

| 카테고리 | 에셋명 | 출처 | 라이선스 | 사용 목적 | 적용 위치 | 비고 |
|---|---|---|---|---|---|---|
| 기본 이동/조사 | **Quaternius — Universal Animation Library (Standard 무료)** | [itch.io](https://quaternius.itch.io/universal-animation-library) | CC0 | 대기, 걷기, 달리기, 상호작용 등 120+ 기본 모션 | `Assets/ThirdParty/Quaternius/Animations/` | Humanoid 리타겟팅, Standard 버전 무료 |
| 추가 모션 | **Quaternius — Universal Animation Library 2** | [itch.io](https://quaternius.itch.io/universal-animation-library-2) | CC0 | 보조 제스처/상호작용 130+ 모션 | `Assets/ThirdParty/Quaternius/Animations/` | 라이선스 txt 확인 후 임포트 |
| 특수 호러/심문 | **Adobe Mixamo** | [mixamo.com](https://www.mixamo.com/) | 무료 로열티 프리 (Adobe ID 필요, 에셋 단독 재배포 금지) | 조사 숙이기, 놀람, 손전등 들기, NPC 경직/비정상 대기 | `Assets/ThirdParty/Mixamo/` | 게임 내 포함 상업 출시 허용 |

---

## 4. 사운드 (환경음 / 효과음 / UI)

| 카테고리 | 에셋명 | 출처 | 라이선스 | 사용 목적 | 적용 위치 | 비고 |
|---|---|---|---|---|---|---|
| UI 효과음 | **Kenney — Interface Sounds** | [GitHub mirror / Kenney](https://github.com/Calinou/kenney-interface-sounds) | CC0 | 버튼 클릭, 채팅 알림, 탭 전환, 투표 확인 등 100종 | `Assets/ThirdParty/Kenney/Audio/` | 일관된 UI 톤 확보 |
| 환경음/발소리/문/시계/드론 | **Freesound (CC0 필터 필수)** | [freesound.org](https://freesound.org/) | **CC0 개별 확인 필수** | 나무 마루 삐걱임, 문 열림, 발소리, 초침, 공포 드론 | `Assets/ThirdParty/Freesound/` | CC-BY 사운드 사용 시 반드시 `ThirdPartyNotices.txt` 기록 |

---

## 5. UI / 폰트 / 아이콘

| 카테고리 | 에셋명 | 출처 | 라이선스 | 사용 목적 | 적용 위치 | 비고 |
|---|---|---|---|---|---|---|
| 한글/영문 주 폰트 | **Pretendard** | [GitHub](https://github.com/orioncactus/pretendard) | SIL OFL 1.1 | HUD, 채팅, 귓속말, 증거 설명, 투표 UI 전반 | `Assets/ThirdParty/Fonts/Pretendard/` | TMP SDF 아틀라스 생성 권장 |
| 보조/폴백 폰트 | **Noto Sans KR** | [Google Fonts](https://fonts.google.com/noto/specimen/Noto+Sans+KR) | SIL OFL 1.1 | 누락 글리프 대비 폴백 | `Assets/ThirdParty/Fonts/NotoSansKR/` | 상업적 이용 및 번들 배포 가능 |
| 벡터/UI 아이콘 | **Lucide Icons** | [lucide.dev](https://lucide.dev/) / [GitHub](https://github.com/lucide-icons/lucide) | ISC | 증거, 메모, 귓속말, 돋보기, 자물쇠, 설정 등 2000+ 아이콘 | `Assets/ThirdParty/Icons/Lucide/` | PNG/SVG 단색 아이콘으로 미니멀 느와르 UI와 완벽 호환 |
| UI 프레임(보조) | **Kenney — UI Pack** | [itch.io](https://kenney-assets.itch.io/ui-pack) | CC0 | 기본 슬라이더/체크박스/프로토타입 패널(재색상) | `Assets/ThirdParty/Kenney/UI/` | 어두운 슬레이트/골드 톤으로 Tint 적용 |

---

## 6. 다음 단계 (에셋 임포트 전 체크)
- Unity 에디터에서 패키지 임포트 시 `Assets/ThirdParty/` 아래에 출처별로 분리 보관.
- 임포트 후 `URP Lit / Simple Lit` 머티리얼 호환성, 스케일, 채도, Draw Call을 STEP 6에서 실측 검증.
