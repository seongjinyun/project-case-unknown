# TECHNICAL ARCHITECTURE — PROJECT: CASE UNKNOWN

## 1. 기술 스택
- **엔진**: Unity 6.7 LTS (`6000.7`)
- **언어**: C#
- **렌더 파이프라인**: URP Forward Renderer (DirectX 11 우선)
- **그래픽 스타일**: Stylized Dark Low Poly (3D)
- **대상 PC 기준**: Intel Core i5-11300H / RAM 16GB / NVIDIA RTX 3050 Laptop GPU
- **성능 목표**: MSAA 2x, 텍스처 1K~2K, Shadow Distance 30~50m(기본 40m), Baked Lighting 우선, 60 FPS (최소 30 FPS 안정)

## 2. 계층별 아키텍처
```text
Assets/_Project/
├── Core/         # 게임 상태 머신, 이벤트 버스, 세션 라이프사이클
├── Network/      # NGO Host/Client, SteamLobby, Transport 어댑터, HostMetrics 인터페이스
├── CaseSystem/   # 역할 배정기, 진실 우선 사건 생성기, 증거 조작 검증기, 모순 검증기
├── Chat/         # 전체 채팅, 1:1 귓속말 라우팅, 개인 메모, 단서 공유, 읽음/미확인 배지
├── Horror/       # 이상현상 매니저, 공간/조명 변화, 플레이어별 개별 현상 트리거
├── Interaction/  # 조사, 증거 수집, NPC 심문
└── UI/           # 사건 보드, 채팅/귓속말, 최종 투표, 결과 화면
```

## 3. 사건 생성 파이프라인
1. 사건 시나리오 템플릿 확정
2. 범행 내용 및 실제 진실 확정
3. 배정된 범인 플레이어의 행동/시간대 확정
4. 객관적 증거(잔여 흔적 포함) 및 NPC 목격 정보 배치
5. 범인 알리바이 및 조사관 확인 정보 구성
6. 논리적 모순 및 해결 가능성 자동 검증
