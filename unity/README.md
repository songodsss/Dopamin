# 도파민게임 — Unity 프로토타입

웹 프로토타입을 Unity로 옮긴 버전. 씬 설정 없이 코드가 Play 순간에 맵/건물/캐릭터/UI를 전부 만듦.

## 여는 법
1. Unity Hub에서 Unity 6 (6000.0 이상) 설치
2. Unity Hub → Add → Add project from disk → 이 폴더(DopaminUnity) 선택
3. 버전 고르라고 하면 설치한 Unity 6 선택 → 열기 (처음엔 몇 분 걸림)
4. 처음 열리면 Assets/Scenes/Main 씬이 자동으로 만들어지고 열림 (안 열리면 위 메뉴 "도파민 > 게임 씬 열기")
5. 위쪽 ▶ Play

## 구조
- Assets/Scripts/Data.cs: 숫자(Cfg), 광석, 종족, 지형 공식
- Game.cs: 메인 루프, 카메라, 이동, 산소
- GameWorld.cs: 지형/건물/기지/탐사지점 만들기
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
- 방장이 주인: 기지 체력, 미사일, 탈락/승리, 시세, 유성 파편, 봇
- 각자 주인: 내 캐릭터 이동, 코인, 가방, 슬롯, 가챠, 도박
- 아직 각자 따로: 황무지 광석, 탐사 지점 쿨타임, 불꽃 자국, 우승자 베팅 내역
- 방장이 나가면 게임이 끝남. 판 끝나고 다시 하려면 방을 새로 만들기

## 음성 채팅 (Voice.cs, Unity Vivox)
온라인 게임이 시작되면 자동으로 켜지고, 끝나면 꺼져요. 혼자 하는 판(봇)에선 안 켜짐.
- **근접 음성**: 가까이 있는 사람 목소리만 들림 (32m 넘으면 안 들림, 6m 안은 또렷). 건물 안은 밖이랑 분리
- **무전** (기본 V 누르는 동안): 고른 한 명에게만 멀리서도 들림. 상대는 T로 바꿈
  - 내 목소리는 내 주변 사람에게도 그냥 들림 (혼잣말처럼). 무전 상대 목소리는 그 사람 귀에만 들림
- **전체 방송** (기본 G 누르는 동안): 모두에게 들림
- **근접 마이크 끄기/켜기**: N (꺼도 무전/방송은 됨)
- 탈락한 사람: 살아 있는 사람에겐 안 들림. 탈락자끼리는 V/G로 대화, 주변 소리는 카메라 위치에서 들음
- 키는 키 설정 화면의 "음성" 묶음에서 바꿀 수 있음

### 음성 준비 (처음 한 번만)
1. 위의 "온라인 준비"를 먼저 끝내기 (Unity Cloud 프로젝트 연결)
2. 브라우저에서 cloud.unity.com → 내 프로젝트 → 왼쪽 메뉴 **Vivox** (없으면 **Products**에서 Vivox 검색) → **Get started / Enable** 눌러 켜기
3. Unity 에디터를 껐다 켜기 (Package Manager가 Vivox 패키지를 자동으로 받음)
4. Windows 설정 → 개인 정보 → **마이크** → "데스크톱 앱이 마이크에 액세스하도록 허용" 켜기
- 친구끼리 노는 정도는 무료 사용량 안. 화면 왼쪽 아래에 "음성 연결 실패"가 뜨면 2번을 확인

### 어떻게 동작하나
- 채널 2개: 근접용 위치 채널 + 무전용 일반 채널. 무전 채널은 기본으로 모두 "내 쪽에서만 음소거"
- 무전/방송 키를 누르면 두 채널 모두로 말하고, "지금 누구에게 말하는 중" 신호를 보냄 → 받는 사람만 음소거를 풂
- Net.cs/게임 코드는 안 건드리고 Voice.cs 하나로 동작 (온라인 상태만 읽음)

## 아직 없음
판 끝난 뒤 같은 방에서 다시 하기, 밸런스

## 오픈소스 도구 (PR: 오픈소스 도구 + 업적)
처음 열 때 Unity 가 아래 패키지를 자동으로 받아요 (몇 분 걸릴 수 있어요).

| 도구 | 하는 일 | 라이선스 | 설치 |
|---|---|---|---|
| Cinemachine 3.1.8 | 카메라 흔들림(Impulse), 홈→게임 화면 전환, 기지 파괴 순간 비추기 (Extras/CamRig.cs) | Unity Companion | 자동 |
| Unity Toon Shader 0.13.4-preview | 시험용 툰 셰이더. 게임 설정에서 켜면 다음 판부터 적용 (Extras/Gfx.cs) | Unity Companion | 자동 |
| Steamworks.NET 2025.165.0 | 스팀 업적, 친구 초대/참가 (Extras/SteamHub.cs) | MIT | 자동 (OpenUPM) |
| Kenney 효과음 | 동전/점프/줍기/발소리 (Assets/Resources/Sfx/Kenney) | CC0 | 들어 있음 |
| DOTween | 업적 알림, 잭팟 때 캐릭터 통통 (Extras/Tw.cs) | 무료 (재배포 X) | **직접**: 위 메뉴 도파민 > DOTween 받기 → 에셋 스토어에서 Add to My Assets → Package Manager > My Assets > DOTween > Import → 뜨는 창에서 Setup DOTween. 안 깔아도 게임은 기본 애니메이션으로 돎 |
| 황무지 소품 (Kenney Space Kit / Quaternius) | Assets/Resources/Props 에 .glb 를 넣으면 황무지에 자동 배치 | CC0 | **직접**: 도파민 > 무료 3D 소품 받기 |

### 스팀 테스트
- 스팀 앱을 켜고 로그인한 상태에서 Play 하면 Console 에 "스팀 연결됨: (내 스팀 이름)"이 떠요. 꺼져 있으면 그냥 건너뛰어요.
- 지금은 Valve 가 테스트용으로 열어 둔 앱 번호 480(Spacewar)을 써요 (`steam_appid.txt`). 그래서 스팀 화면엔 "Spacewar 플레이 중"으로 보이고, 우리 업적은 스팀에 등록이 안 돼 있어서 게임 안 업적으로만 기록돼요.
- 진짜 출시하려면 Steamworks 가입 + 앱 등록비(앱당 100달러)로 내 앱 번호를 받고, `Extras/SteamHub.cs` 의 `AppId` 와 `steam_appid.txt` 두 곳을 바꾸고, ACHIEVEMENTS.md 의 업적을 Steamworks 사이트에 등록하면 돼요.
- 친구 초대: 온라인 방을 만들면 오른쪽 위에 "스팀 친구 초대" 버튼. 스팀 오버레이는 스팀으로 실행한 빌드에서만 열려요 (에디터에선 안 열릴 수 있음).
