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

## 아직 없음
멀티플레이, 음성, 밸런스
