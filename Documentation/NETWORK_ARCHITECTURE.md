# NETWORK ARCHITECTURE — PROJECT: CASE UNKNOWN

## 1. 토폴로지
- 별도 전용 게임 서버 없음 (**Listen Server / Host-Authoritative**)
- 지원 인원: **4~6인** (최소 4, 최대 6)
- Host Migration: MVP 미구현 (호스트 종료 시 세션 종료 후 로비 복귀)

## 2. 프레임워크 & Transport
- **프레임워크**: Unity Netcode for GameObjects (NGO) 2.x
- **로컬/에디터 개발**: `Unity Transport`
- **Steam 연동 (검증 후 확정)**: `Steamworks.NET` (MIT) + **Steam Networking Sockets (SDR)** 기반 `NetworkTransport` 어댑터
  - `FacepunchTransport`는 2020년 이후 유지보수 정체 논란이 있어 우선 후보에서 제외하고, 실제 Unity 6.7 LTS + NGO 2.x 호환성 실측 후 확정

## 3. 호스트 권한 및 보안 설계
### 호스트가 관리하는 정보
- 역할 배정 결과 (범인 1명 / 조사관 N명)
- 사건의 실제 정답 및 범행 타임라인
- 증거 생성, 발견, 제한적 조작/은폐 검증
- NPC 행동, 호러 이벤트 발생 로그, 게임 진행 단계, 최종 투표 판정

### 권한 분리 및 비공개 정보 전달
- 역할 정보 및 개인 단서는 `ClientRpcParams`로 해당 `ClientId`에만 전송
- 클라이언트는 조사/조작/투표 요청(`ServerRpc`)만 전송하고 호스트가 검증 후 상태 변경
- 귓속말은 지정 수신자 `ClientId`로만 라우팅하며, 일반 채팅 로그나 호스트 UI에 표시하지 않음

### Listen Server 구조의 기술적 한계 (명확히 고지)
- 전용 서버가 없으므로 호스트 PC가 서버 메모리를 소유함
- **호스트가 범인일 때**: 정상 진행 가능하나, 서버 권한으로 타 클라이언트 데이터에 기술적 접근 가능성 존재
- **호스트가 조사관일 때**: 정상 UI에서는 범인 정보가 가려지지만, 악의적인 메모리 검사/패킷 스니핑은 클라이언트 단독으로 완전 차단 불가능
- **귓속말 E2EE(선택 고도화)**: 메시지 내용 보호는 가능하나 메타데이터 및 호스트의 역할 열람 자체는 전용 서버 없이는 완전 차단 불가

## 4. 추후 호스트 선정 평가 인터페이스 (확장성)
- MVP: 방장(호스트) 고정
- 추후 확장: RTT, 패킷 손실률, 업로드 안정성, CPU/RAM 여유 측정값을 수집하는 `IHostMetricsProvider` 인터페이스만 선설계
