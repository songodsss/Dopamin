# 도파민게임 — Unity 프로토타입

웹 프로토타입을 Unity로 옮긴 버전. 씬 설정 없이 코드가 Play 순간에 맵/건물/캐릭터/UI를 전부 만듦.

## 여는 법
1. Unity Hub에서 Unity 6 (6000.0 이상) 설치
2. Unity Hub → Add → Add project from disk → 이 폴더(DopaminUnity) 선택
3. 버전 고르라고 하면 설치한 Unity 6 선택 → 열기 (처음엔 몇 분 걸림)
4. 처음 열리면 Assets/Scenes/Main 씬이 자동으로 만들어지고 열림 (안 열리면 위 메뉴 "도파민 > 게임 씬 열기")
5. 위쪽 ▶ Play

## 구조
- Assets/Scripts/Data.cs: 숫자(Cfg), 광석, 종족
- Land.cs: 지형 높이 공식 (언덕/능선/운석 구덩이/탐사지점별 지형, 시드 고정)
- Game.cs: 메인 루프, 카메라, 이동, 산소
- GameWorld.cs: 지형 메시/건물/기지 만들기
- GameSpots.cs: 황무지 탐사지점 6곳 (모양 + 지점별 기능 + E 탐사 보상)
- GameSystems.cs: 시장 판매 연동, 유성, 미사일, 봇, 라운드
- GameUI.cs: 화면 UI (IMGUI) + 슬롯/가챠/룰렛/주사위
- Miner.cs: 플레이어 데이터, 시세(Market)
- Researchers.cs: 연구소 연구원 뽑기 (채굴/탐사/산소/방어/상인 연구원, 등급·중복 강화, 기지 자동 채굴·창고)
- Vehicles.cs: 연구소 탈것 뽑기 (호버보드/로버/제트팩/귀환 비콘), 설치·탑승
- Hotbar.cs: 단축칸 1~9(손에 든 도구: 드릴·삽), 가방 화면(B), 시간이 걸리는 탐사
- Keys.cs: 키 설정 (홈/일시정지 메뉴 → 키 설정, 자동 저장). 새 키는 Defaults 목록에 한 줄 추가 후 Keys.Down("id")로 사용
- Juice.cs: 연출과 효과음 (잭팟, 미사일 경보·요격·폭발, 기지 파괴, 승리 불꽃놀이, 합성 효과음)
- Visual.cs: 툰 재질, 모델 불러오기, 캐릭터 코드 애니메이션, 효과음, 파티클
- Assets/Resources/Models/*.glb: Blender로 만든 건물/기지/12종족 모델 (glTFast로 임포트). 없으면 기본 도형으로 대체
- Assets/Resources/DopaminToon.shader: 3단 툰 + 외곽선 (Built-in 렌더 파이프라인)

## 친구와 온라인 (멀티플레이)
홈 화면 → **친구와 온라인** → 한 명이 **방 만들기** → 나온 코드를 디스코드/카톡으로 보냄 → 친구들은 **코드로 참가** → 방장이 **게임 시작**. 2~6명, 빈자리는 봇으로 채울 수 있음.

### 온라인 준비 (이 프로젝트에서 처음 한 번만)
1. Unity 계정으로 로그인한 상태에서 위 메뉴 **Edit → Project Settings → Services**
2. **Use an existing Unity project ID** 또는 **Create project ID** → 조직 고르고 **Create/Link**
3. 끝. (Relay/세션 무료 사용량 안에서 친구끼리 노는 건 돈 안 듦. 대시보드 cloud.unity.com 에서 확인 가능)

### 혼자 테스트하는 법 (창 두 개)
- Package Manager(Window → Package Manager)에서 **Multiplayer Play Mode** 설치
- 위 메뉴 **Window → Multiplayer → Multiplayer Play Mode** → **Player 2** 체크 → ▶ Play
- 메인 창에서 방 만들기 → 코드 복사 → Player 2 창에서 코드로 참가
- 또는 **File → Build Profiles → Build** 로 exe 를 만들어 친구에게 보내면 됨 (친구도 같은 빌드여야 함)

### 어떻게 동작하나 (Net.cs, GameNet.cs)
- 방 만들기/참가: Unity Multiplayer Services 세션 + Relay (포트포워딩 필요 없음)
- 동기화: Netcode for GameObjects 메시지. 씬을 코드로 만드는 구조라 NetworkObject 프리팹은 안 씀
- 방장이 맵 씨앗을 나눠 줘서 모두 같은 맵이 만들어짐
- 방장이 주인: 기지 체력, 미사일(방어 연구원 요격 포함), 탈락/승리, 시세, 유성 파편, 유성 예언 위치, 황무지 광석, 노천 광맥 광석, 탐사 지점 쿨타임, 봇
- 각자 주인: 내 캐릭터 이동, 코인, 가방, 슬롯, 가챠(연구원/탈것), 도박 → 연구원·탈것·베팅·코인은 0.5초마다 다른 사람에게 알려 줌 (채굴 드릴, 타고 있는 탈것이 남 화면에도 보임)
- 불꽃족 질주 자국은 모두 화면에 그려짐
- 판 끝나면 방장이 "같은 방에서 다시" → 모두 로비로 돌아감
- 방장이 나가면 게임이 끝남 (방장 넘기기는 아직 없음)

## 황무지 탐사지점
- 우주선 잔해: 코인, 가끔 타겟 심볼
- 얼음 동굴: 사파이어/은. 입구 안에 서 있으면 산소가 안 닳고 천천히 참
- 고대 유적(고원 위): 희귀 광석 + 다음 유성 떨어질 위치를 나만 알게 됨 (지도에 분홍 점)
- 간헐천(분지): 20초마다 분출. 분출 때 위에 서 있으면 높이 날아가고 산소 가득
- 노천 광맥: 금/에메랄드. 주변에 떠 있는 광석은 그냥 주우면 됨 (50초 뒤 다시 생김)
- 버섯 숲(골짜기): 광석/산소 포자. 분홍 작은 버섯을 밟으면 트램펄린처럼 튕김
- 황무지 광석은 마을에서 멀수록 좋은 게 나옴

## 아직 없음
음성(근접/무전), 방장 넘기기, 밸런스
