using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 꾸미기 (판이 끝나도 남는 것) ----------
    // 능력에는 영향 없음, 겉모습만.
    // 판이 끝나면 별조각을 받고, 홈 화면의 "꾸미기"에서 사서 미리 장착해 둠.
    // 판에서 어떤 종족이 걸려도 모자/얼굴/드릴/기지 디자인/미사일 궤적/승리 춤/칭호가 그대로 적용됨.
    // 종족 레벨(그 종족으로 한 판 수)로 종족 전용 스킨과 반짝이가 열림.
    //
    // 다른 기능에서 쓰는 법 (업적 등):
    //   Cos.Unlock("hat_crown", "첫 승리");   // 아이템 해금
    //   Cos.AddShards(50, "업적 달성");        // 별조각 주기
    public class CosItem
    {
        public string id, slot, name, desc, unlock; // unlock: "" = 상점, "free", "ach:키", "lv:숫자"
        public int price;
        public Color c1, c2;
        public int Tier { get { return Cos.TierOf(unlock); } } // 0 = 상점/기본, 1 동 2 은 3 금 4 전설
        public CosItem(string slot, string id, string name, int price, string unlock, string desc, uint c1 = 0xffffff, uint c2 = 0xffffff)
        {
            this.slot = slot; this.id = id; this.name = name; this.price = price; this.unlock = unlock; this.desc = desc;
            this.c1 = DB.Hex(c1); this.c2 = DB.Hex(c2);
        }
    }

    // 한 사람의 겉모습 (온라인으로 보내는 것도 이것)
    public class CosLook
    {
        public string hat = "hat_none", face = "face_none", drill = "drill_base", flag = "flag_base", baseId = "base_dome",
            trail = "trail_base", emote = "emote_hop", title = "title_none", skin = "skin_base", ride = "ride_base";
        public bool aura;
        public int emoteSeq;

        public string ToNet()
        {
            return string.Join(",", new[] { hat, face, drill, flag, baseId, trail, emote, title, skin, aura ? "1" : "0", emoteSeq.ToString(), ride });
        }
        public static CosLook FromNet(string s)
        {
            var f = s.Split(',');
            if (f.Length < 11) return null;
            var L = new CosLook { hat = f[0], face = f[1], drill = f[2], flag = f[3], baseId = f[4], trail = f[5], emote = f[6], title = f[7], skin = f[8], aura = f[9] == "1" };
            int.TryParse(f[10], out L.emoteSeq);
            if (f.Length >= 12 && f[11].StartsWith("ride_")) L.ride = f[11];
            return L;
        }
        public string VisKey() { return hat + face + baseId + flag + skin; }
    }

    [System.Serializable]
    public class CosSave
    {
        public int shards, games, wins, jackpots, hits, kills, betsWon, flawless, comebacks;
        public List<string> owned = new List<string>(), played = new List<string>(), auraOn = new List<string>();
        public List<string> raceIds = new List<string>(), raceSkin = new List<string>(), wonRaces = new List<string>();
        public List<int> raceXp = new List<int>();
        public string hat, face, drill, flag, baseId, trail, emote, title, ride;
    }

    public static partial class Cos
    {
        public static readonly CosItem[] Items =
        {
            // 모자: 종족마다 머리 높이/크기에 맞춰 자동으로 씌움
            new CosItem("hat", "hat_none", L.T("없음"), 0, "free", L.T("맨머리")),
            new CosItem("hat", "hat_helmet", L.T("광부 헬멧"), 0, "free", L.T("이마에 램프가 달린 기본 헬멧"), 0xffc93c, 0xfff6c0),
            new CosItem("hat", "hat_party", L.T("파티 고깔"), 120, "", L.T("판마다 생일 기분"), 0xf47aa8, 0xffffff),
            new CosItem("hat", "hat_beanie", L.T("털모자"), 120, "", L.T("방울 달린 포근한 털모자"), 0x4a7cb4, 0xffffff),
            new CosItem("hat", "hat_sprout", L.T("새싹"), 150, "", L.T("머리에서 새싹이 쏙"), 0x8ccf4e, 0x5a9a34),
            new CosItem("hat", "hat_cat", L.T("고양이 귀"), 200, "", L.T("쫑긋한 고양이 귀"), 0xf4a88a, 0xffb8c8),
            new CosItem("hat", "hat_bow", L.T("리본"), 200, "", L.T("커다란 리본"), 0xf598b4, 0xffd0e0),
            new CosItem("hat", "hat_top", L.T("신사 모자"), 300, "", L.T("협상할 때 믿음직해 보임"), 0x2e2c34, 0xc8343e),
            new CosItem("hat", "hat_cowboy", L.T("카우보이 모자"), 300, "", L.T("황무지의 무법자"), 0x8e5a36, 0x5a3622),
            new CosItem("hat", "hat_antenna", L.T("더듬이"), 250, "", L.T("통통 튀는 빛나는 더듬이"), 0x6ff0f0, 0x9a9eac),
            new CosItem("hat", "hat_wizard", L.T("마법사 모자"), 450, "", L.T("슬롯 운이 좋아질 것 같은 기분 (기분만)"), 0x7a58b0, 0xffd84a),
            new CosItem("hat", "hat_crown", L.T("왕관"), 0, "ach:firstwin", L.T("루비가 박힌 반짝 왕관"), 0xf2b638, 0xd8243e),
            new CosItem("hat", "hat_halo", L.T("천사 고리"), 0, "ach:allraces", L.T("머리 위에 둥실 떠 있는 빛나는 고리"), 0xfff38a, 0xffffff),
            new CosItem("hat", "hat_chick", L.T("병아리"), 0, "ach:games5", L.T("머리 위에 앉은 노란 병아리가 삐약"), 0xffe04a, 0xff9a3a),
            new CosItem("hat", "hat_propeller", L.T("프로펠러 모자"), 0, "ach:played4", L.T("꼭대기 프로펠러가 뱅글뱅글"), 0x5ab0ff, 0xff4d6d),
            new CosItem("hat", "hat_viking", L.T("바이킹 투구"), 0, "ach:kills3", L.T("뿔 달린 강철 투구"), 0xb8bccb, 0xfff2d8),
            new CosItem("hat", "hat_pirate", L.T("해적 모자"), 0, "ach:bets3", L.T("해골 무늬 삼각 모자, 금테 두름"), 0x2a2438, 0xffc93c),
            new CosItem("hat", "hat_flame", L.T("불꽃 왕관"), 0, "ach:wins10", L.T("활활 타오르는 불꽃이 일렁이는 왕관"), 0xff6a1a, 0xffe45c),
            new CosItem("hat", "hat_unicorn", L.T("유니콘 뿔"), 0, "ach:flawless1", L.T("빛나는 무지개 뿔 + 반짝이 가루"), 0xfff0ff, 0xb89aff),
            new CosItem("hat", "hat_saucer", L.T("꼬마 UFO"), 0, "ach:kills25", L.T("머리 위에 떠서 빛을 쏘는 UFO, 불빛이 돌아가요"), 0x9aa8c8, 0x7dff8a),
            new CosItem("hat", "hat_jackpot", L.T("잭팟 머신 모자"), 0, "ach:jackpot100", L.T("머리 위 슬롯머신, 릴이 계속 돌고 전구가 번쩍"), 0xe8304a, 0xffc93c),
            new CosItem("hat", "hat_galaxy", L.T("은하 왕관"), 0, "ach:wonraces12", L.T("작은 행성들이 빙글빙글 도는 별빛 왕관"), 0x6a4ad6, 0xfff38a),
            // 2차 추가 (제미나이 그림 2026-12-11, CosRef2.cs)
            new CosItem("hat", "hat_chef", L.T("요리사 모자"), 150, "", L.T("뭉게뭉게 부푼 하얀 요리사 모자"), 0xfbfaf6, 0xe6e2dc),
            new CosItem("hat", "hat_frog", L.T("개구리 후드"), 220, "", L.T("큰 눈이 달린 초록 개구리 후드"), 0x7cc84a, 0xffffff),
            new CosItem("hat", "hat_straw", L.T("밀짚모자"), 180, "", L.T("분홍 꽃이 달린 여름 밀짚모자"), 0xe8c27a, 0xff8aa8),
            new CosItem("hat", "hat_berry", L.T("딸기 모자"), 200, "", L.T("씨가 콕콕 박힌 새빨간 딸기"), 0xe8343e, 0x5aa83a),
            new CosItem("hat", "hat_grad", L.T("학사모"), 250, "", L.T("금색 술이 달린 졸업 모자"), 0x2a3050, 0xffc93c),
            new CosItem("hat", "hat_bunny", L.T("토끼 귀"), 200, "", L.T("한쪽이 살짝 접힌 토끼 귀 머리띠"), 0xfbf8fb, 0xffb0c4),
            new CosItem("hat", "hat_pumpkin", L.T("호박 모자"), 260, "", L.T("노랗게 빛나는 잭오랜턴 호박"), 0xff8a2a, 0x4a8a2a),
            new CosItem("hat", "hat_snowman", L.T("눈사람 머리"), 300, "", L.T("당근 코 눈사람이 머리 위에"), 0xfbfdff, 0xff8a2a),
            new CosItem("hat", "hat_knight", L.T("기사 투구"), 350, "", L.T("금 면갑과 빨간 깃털 장식 투구"), 0xe8b84a, 0xe8303a),
            new CosItem("hat", "hat_astro", L.T("우주 헬멧"), 400, "", L.T("머리를 통째로 감싸는 투명 공기방울 헬멧"), 0xd8dce6, 0x9fe8ff),
            new CosItem("hat", "hat_cloud", L.T("먹구름"), 0, "ach:comeback1", L.T("머리 위 먹구름에서 번개가 번쩍"), 0x8a90a8, 0xffe45c),
            new CosItem("hat", "hat_coins", L.T("금화 왕관"), 0, "ach:jackpot30", L.T("금화 탑을 얹은 번쩍이는 왕관"), 0xffc93c, 0xffd84a),

            // 얼굴
            new CosItem("face", "face_none", L.T("없음"), 0, "free", L.T("맨얼굴")),
            new CosItem("face", "face_round", L.T("동그란 안경"), 100, "", L.T("똑똑해 보이는 안경"), 0x6a5a4a, 0xdff6ff),
            new CosItem("face", "face_sun", L.T("선글라스"), 180, "", L.T("협상할 때 표정 숨기기"), 0x9a9ea8, 0x22222a),
            new CosItem("face", "face_star", L.T("별 안경"), 220, "", L.T("파티용 반짝 별 안경"), 0xf06ad2, 0xffd6f4),
            new CosItem("face", "face_goggle", L.T("광부 고글"), 160, "", L.T("이마에 올려 쓴 먼지 막는 고글"), 0x8a5a34, 0x8ff0f0),
            new CosItem("face", "face_mono", L.T("외눈 안경"), 260, "", L.T("시세를 꿰뚫어 보는 척"), 0xe0b048, 0xdff6ff),
            new CosItem("face", "face_stache", L.T("콧수염"), 200, "", L.T("끝이 말려 올라간 근엄한 콧수염"), 0x8a5630, 0x6a3e22),
            new CosItem("face", "face_heart", L.T("하트 안경"), 0, "ach:hits10", L.T("분홍 하트 렌즈"), 0xff4d8a, 0xffb0d0),
            new CosItem("face", "face_3d", L.T("3D 안경"), 0, "ach:games25", L.T("빨강 파랑 렌즈, 세상이 입체로"), 0xf4f2ff, 0xff4d5a),
            new CosItem("face", "face_visor", L.T("사이버 바이저"), 0, "ach:kills3", L.T("하늘색 빛줄기가 흐르는 바이저"), 0x2a2440, 0x5cfff0),
            new CosItem("face", "face_laser", L.T("레이저 고글"), 0, "ach:wins10", L.T("빨갛게 번쩍이는 고글, 눈빛이 깜빡여요"), 0x3a2a3a, 0xff3a4a),
            new CosItem("face", "face_diamond", L.T("다이아 안경"), 0, "ach:jackpot30", L.T("다이아몬드 테가 반짝반짝"), 0x9ff4ff, 0xffffff),
            new CosItem("face", "face_clown", L.T("빨간 코"), 100, "", L.T("반질반질 광대 코"), 0xe8202a, 0xffffff),
            new CosItem("face", "face_patch", L.T("해적 안대"), 150, "", L.T("한쪽 눈을 가린 검은 안대"), 0x2a2630, 0x6a6670),
            new CosItem("face", "face_catmask", L.T("고양이 마스크"), 150, "", L.T("고양이 입이 그려진 하늘색 마스크"), 0xcfeaf6, 0x3a4a5a),
            new CosItem("face", "face_swirl", L.T("뱅글이 안경"), 180, "", L.T("렌즈 속 나선이 빙글빙글"), 0x2a2a30, 0xf4f6fa),
            new CosItem("face", "face_snorkel", L.T("스노클 물안경"), 250, "", L.T("물안경에 노란 끝 스노클"), 0x5aa8e0, 0xffc83a),
            new CosItem("face", "face_ski", L.T("스키 고글"), 220, "", L.T("주황 거울 렌즈 고글"), 0xdfe3ec, 0xffa020),
            new CosItem("face", "face_bandage", L.T("반창고"), 80, "", L.T("볼에 붙인 반창고, 광부의 훈장"), 0xf0c08a, 0xe0a46a),
            new CosItem("face", "face_groucho", L.T("변장 안경"), 250, "", L.T("큰 코, 굵은 눈썹, 콧수염까지 한 번에"), 0x24222a, 0xf0a090),
            new CosItem("face", "face_butterfly", L.T("나비 가면"), 300, "", L.T("금테 두른 파티 가면"), 0xf2b0e0, 0xf2c040),
            new CosItem("face", "face_pixel", L.T("픽셀 선글라스"), 350, "", L.T("딜 윗 잇. 협상 끝"), 0x101014, 0xffffff),
            new CosItem("face", "face_ninja", L.T("닌자 복면"), 300, "", L.T("코 아래를 가리는 남색 천, 매듭이 살랑"), 0x2a2e48, 0x1e2236),
            new CosItem("face", "face_money", L.T("황금 $ 안경"), 0, "ach:bets10", L.T("눈에 돈이 보여요"), 0xf2c040, 0xfff38a),
            new CosItem("face", "face_cosmic", L.T("우주 고글"), 0, "ach:hits300", L.T("렌즈 속에서 은하가 소용돌이치고 별가루가 흩날려요"), 0x6a4ad6, 0xff8ad8),

            // 드릴 (손에 드는 채굴 드릴)
            new CosItem("drill", "drill_base", L.T("기본 드릴"), 0, "free", L.T("주황 몸통, 은색 나선 날, 초록 램프"), 0xffb84d, 0xe6fbff),
            new CosItem("drill", "drill_candy", L.T("사탕 드릴"), 150, "", L.T("사탕처럼 빨강 하양 줄무늬, 민트 손잡이"), 0xff4d6d, 0xffffff),
            new CosItem("drill", "drill_neon", L.T("네온 드릴"), 250, "", L.T("검은 몸통에 하늘색 빛줄기, 날도 빛나요"), 0x2a2a4a, 0x5cfff0),
            new CosItem("drill", "drill_ice", L.T("얼음 드릴"), 250, "", L.T("얼음 결정이 돋은 몸통과 얼음 날"), 0x9fd8ff, 0xe8fbff),
            new CosItem("drill", "drill_rainbow", L.T("무지개 드릴"), 400, "", L.T("무지개 고리와 보라 날"), 0xff5a5a, 0x5ab0ff),
            new CosItem("drill", "drill_bee", L.T("꿀벌 드릴"), 0, "ach:jackpot3", L.T("노랑 검정 줄무늬에 작은 날개가 파닥"), 0xffd23c, 0x2a2438),
            new CosItem("drill", "drill_gold", L.T("황금 드릴"), 0, "ach:jackpot10", L.T("루비 박힌 황금 드릴"), 0xffc93c, 0xfff2a0),
            new CosItem("drill", "drill_shark", L.T("상어 드릴"), 0, "ach:kills3", L.T("등지느러미와 이빨이 달린 상어 드릴"), 0x6a8ab8, 0xffffff),
            new CosItem("drill", "drill_steam", L.T("증기 드릴"), 0, "ach:games25", L.T("황동 파이프와 압력계, 칙칙폭폭 김이 나요"), 0xc8903a, 0x8a5a2a),
            new CosItem("drill", "drill_plasma", L.T("플라즈마 드릴"), 0, "ach:kills25", L.T("빛나는 고리가 돌고 날이 전기로 번쩍"), 0x1e1a2e, 0xc06aff),
            new CosItem("drill", "drill_crystal", L.T("크리스탈 드릴"), 0, "ach:flawless1", L.T("투명한 보석 몸통, 날이 무지개빛으로 빛나요"), 0xd8f4ff, 0xff9ae8),
            new CosItem("drill", "drill_dragon", L.T("용 드릴"), 0, "ach:wins50", L.T("뿔과 비늘, 불붙은 날에서 불티가 튀어요"), 0xc02a3a, 0xffb03a),
            new CosItem("drill", "drill_melon", L.T("수박 드릴"), 200, "", L.T("줄무늬 수박 몸통에 씨가 박힌 빨간 날"), 0x4aa83a, 0xf0424e),
            new CosItem("drill", "drill_block", L.T("장난감 블록 드릴"), 220, "", L.T("알록달록 블록을 끼워 만든 드릴"), 0x2a6ad8, 0xffd23c),
            new CosItem("drill", "drill_pirate", L.T("해적 드릴"), 300, "", L.T("나무통 몸통, 황동 날, 해골 장식"), 0x9a5e34, 0xd8a43a),
            new CosItem("drill", "drill_icecream", L.T("아이스크림 드릴"), 280, "", L.T("와플 콘 몸통에 소프트아이스크림 날"), 0xe8b06a, 0xffb0c8),
            new CosItem("drill", "drill_robot", L.T("로봇 드릴"), 350, "", L.T("화면 얼굴이 웃는 로봇, 빛나는 고리 날"), 0xd8dce6, 0x5cf0ff),
            new CosItem("drill", "drill_kitty", L.T("고양이 드릴"), 320, "", L.T("고양이 얼굴 몸통에 분홍 소라 날"), 0xfff2f4, 0xffb4c6),
            new CosItem("drill", "drill_cactus", L.T("선인장 드릴"), 260, "", L.T("가시 돋친 선인장, 위에 분홍 꽃"), 0x4aa84a, 0xff8ab0),
            new CosItem("drill", "drill_star", L.T("전설의 별 드릴"), 0, "ach:bets10", L.T("밤하늘 몸통에 금빛 별 날이 반짝반짝"), 0x2a2470, 0xffd84a),
            new CosItem("drill", "drill_galaxy", L.T("은하 드릴"), 0, "ach:wonraces12", L.T("별이 박힌 밤하늘 몸통 주위로 행성이 돌아요"), 0x2a1a5a, 0xfff38a),

            // 기지 깃발 문장: 유저 결정(2026-12-06)으로 뺌. 기본만 남김 (목록에 안 보임)
            new CosItem("flag", "flag_base", L.T("기본 깃발"), 0, "free", L.T("흰 줄무늬"), 0xffffff, 0xffffff),

            // 기지 디자인: 유저 결정(2026-12-07)으로 기지 색 고르기를 빼고 모양을 고름. 색은 늘 종족 색 (BaseDesigns.cs)
            new CosItem("base", "base_dome", L.T("기본 돔"), 0, "free", L.T("흰 돔에 종족 색 띠와 지붕, 산소통이 달린 기본 기지"), 0xebe8f8, 0x45e8e0),
            new CosItem("base", "base_mush", L.T("버섯 집"), 200, "", L.T("점박이 버섯 갓 지붕, 동그란 창과 꼬마 버섯"), 0xfff0d8, 0xffffff),
            new CosItem("base", "base_igloo", L.T("얼음 이글루"), 200, "", L.T("얼음 벽돌 돔과 터널 입구, 눈꽃이 천천히 돌아요"), 0xe8f6ff, 0x9ae4ff),
            new CosItem("base", "base_cake", L.T("케이크 기지"), 300, "", L.T("3단 케이크에 크림이 흘러내리고 촛불이 일렁여요"), 0xffe2b4, 0xff8aa8),
            new CosItem("base", "base_rocket", L.T("로켓 기지"), 300, "", L.T("발사대 위 로켓, 꼭대기 불빛이 깜빡깜빡"), 0xf4f2ff, 0xff4d5a),
            new CosItem("base", "base_cat", L.T("고양이 집"), 350, "", L.T("귀 쫑긋 고양이 얼굴 집, 꼬리가 살랑살랑"), 0xfff4ea, 0xffb0c4),
            new CosItem("base", "base_mill", L.T("풍차 오두막"), 400, "", L.T("날개가 빙글빙글 도는 풍차, 창가에 꽃 상자"), 0xf6ecdc, 0xa8683e),
            new CosItem("base", "base_shell", L.T("소라 껍데기 집"), 250, "", L.T("나선 줄무늬 소라, 진주빛 둥근 문과 불가사리"), 0xffe4cc, 0xffd0dc),
            new CosItem("base", "base_teapot", L.T("찻주전자 집"), 300, "", L.T("주둥이에서 김이 폴폴, 옆에 찻잔 창고"), 0xfbf8ff, 0x8ad8ff),
            new CosItem("base", "base_light", L.T("등대"), 350, "", L.T("줄무늬 등대, 꼭대기 렌즈가 빙글빙글 돌아요"), 0xf8f6ff, 0xfff08a),
            new CosItem("base", "base_balloon", L.T("열기구 기지"), 400, "", L.T("바구니 집 위에 열기구가 둥실둥실"), 0xd09a5e, 0xfff6e8),
            new CosItem("base", "base_crystal", L.T("크리스탈 동굴"), 450, "", L.T("보석 결정이 돋은 바위 갱도, 옆에 광차"), 0x9a8aae, 0x7af0ff),
            new CosItem("base", "base_tree", L.T("나무 위 오두막"), 300, "", L.T("큰 나무 위 통나무 집, 줄사다리와 흔들리는 등불"), 0xb8784a, 0x5aa84a),
            new CosItem("base", "base_pumpkin", L.T("호박 집"), 250, "", L.T("골이 파인 큰 호박, 구불구불 꼭지와 덩굴"), 0xf28a2a, 0x4a9a3a),
            new CosItem("base", "base_sub", L.T("노란 잠수함"), 350, "", L.T("잠망경과 둥근 해치, 꼬리 프로펠러가 빙글빙글"), 0xf2c23a, 0xc8963a),
            new CosItem("base", "base_robot", L.T("로봇 머리"), 350, "", L.T("은색 로봇 머리, 파란 눈이 깜빡이고 안테나 불이 번쩍"), 0xc8cee0, 0x5cf0ff),
            new CosItem("base", "base_hive", L.T("벌집"), 300, "", L.T("꿀이 흘러내리는 벌통, 꿀벌 두 마리가 빙빙"), 0xf2b83a, 0xffb020),
            new CosItem("base", "base_gift", L.T("선물 상자 집"), 250, "", L.T("물방울무늬 상자에 리본 매듭이 통통"), 0xfffaf2, 0x9ae8e0),
            new CosItem("base", "base_observ", L.T("천문대"), 400, "", L.T("별이 그려진 돔이 돌아보고 망원경이 하늘을 봐요"), 0x2a3270, 0xffd23c),
            new CosItem("base", "base_vault", L.T("황금 금고"), 0, "ach:jackpot100", L.T("리벳 박힌 황금 돔 금고, 문 앞에 금화와 보석 더미"), 0xf2c040, 0xffe27a),
            new CosItem("base", "base_ufo", L.T("UFO 기지"), 0, "ach:hits100", L.T("다리 셋 달린 비행접시, 테두리 불빛이 돌아가요"), 0xc8cee0, 0x7dff8a),
            new CosItem("base", "base_slot", L.T("슬롯머신 기지"), 0, "ach:jackpot30", L.T("릴이 돌고 레버가 철컥, 전구가 번쩍번쩍"), 0xff4d6d, 0xffc93c),
            new CosItem("base", "base_castle", L.T("꼬마 성"), 0, "ach:wins50", L.T("고깔 지붕 탑 다섯 개와 금테 성문"), 0xf6ecd8, 0xffc93c),

            // 미사일 테마: 미사일 모양 + 날아가는 꼬리 + 터지는 연출이 같이 바뀜 (id 는 옛 이름 trail_ 유지)
            new CosItem("trail", "trail_base", L.T("기본 미사일"), 0, "free", L.T("하양 빨강 미사일 + 주황 연기"), 0xffc04d, 0xdcd4e8),
            new CosItem("trail", "trail_plane", L.T("종이비행기"), 200, "", L.T("무지개 꼬리를 끌고 날아가서 색종이가 흩날려요"), 0xffffff, 0xd8e4ff),
            new CosItem("trail", "trail_balloon", L.T("물풍선"), 200, "", L.T("출렁이며 날아가서 첨벙! 물방울이 튀어요"), 0x4a9cf0, 0xbfe8ff),
            new CosItem("trail", "trail_duck", L.T("고무오리"), 250, "", L.T("꽥! 물보라와 비눗방울"), 0xffd23c, 0xff8a3a),
            new CosItem("trail", "trail_gift", L.T("선물 상자"), 250, "", L.T("사탕 줄무늬 꼬리를 끌고 날아가서 색종이 폭죽"), 0xe8303a, 0xfff0c8),
            new CosItem("trail", "trail_comet", L.T("별똥별"), 300, "", L.T("웃는 별이 금빛 꼬리와 작은 별을 흘리며 떨어져요"), 0xffd84a, 0xffffff),
            new CosItem("trail", "trail_jackpot", L.T("잭팟 동전 자루"), 350, "", L.T("슬롯처럼 777이 뜨고 동전이 솟아올라 쌓여요"), 0xffc93c, 0x9a6a3a),
            new CosItem("trail", "trail_gem", L.T("다이아 운석"), 400, "", L.T("반짝이는 다이아가 파편을 흘리며 떨어져 깨져요"), 0x5ce8f0, 0xffffff),
            // 업적 미사일: 단계(동 < 은 < 금 < 전설)가 높을수록 터지는 연출이 커짐
            new CosItem("trail", "trail_toy", L.T("장난감 로켓"), 0, "ach:games5", L.T("태엽 감는 양철 로켓, 펑! 하고 장난감 부품이 튀어요"), 0xff4d5a, 0x5ab0ff),
            new CosItem("trail", "trail_banana", L.T("바나나"), 0, "ach:hits10", L.T("빙글빙글 날아와 미끌! 바나나 껍질이 흩어져요"), 0xffe04a, 0x6a4a2a),
            new CosItem("trail", "trail_clover", L.T("네잎클로버"), 0, "ach:jackpot3", L.T("행운의 잎이 날아와 초록 잎사귀가 흩날려요"), 0x5ce86a, 0xfff38a),
            new CosItem("trail", "trail_ufo", L.T("꼬마 UFO"), 0, "ach:played4", L.T("외계인이 탄 접시가 내려와 빛줄기를 쏴요"), 0x9aa8c8, 0x7dff8a),
            new CosItem("trail", "trail_storm", L.T("번개 구름"), 0, "ach:kills3", L.T("화난 구름이 날아와 번개가 우르릉 꽝"), 0xd8dcf0, 0xffe45c),
            new CosItem("trail", "trail_dice", L.T("주사위"), 0, "ach:bets3", L.T("데굴데굴 굴러와 주사위들이 튀고 6이 떠요"), 0xffffff, 0xe8304a),
            new CosItem("trail", "trail_shark", L.T("상어"), 0, "ach:wins5", L.T("상어가 물살을 가르며 덥석! 물보라가 솟아요"), 0x6a8ab8, 0xffffff),
            new CosItem("trail", "trail_firework", L.T("불꽃놀이 로켓"), 0, "ach:hits30", L.T("빨강 노랑 줄무늬 로켓, 맞으면 무지개 폭죽이 터져요"), 0xe8303a, 0xffd23c),
            new CosItem("trail", "trail_cat", L.T("행운 고양이"), 0, "ach:jackpot10", L.T("손짓하는 고양이가 날아와 금화와 복주머니가 쏟아져요"), 0xffffff, 0xe8304a),
            new CosItem("trail", "trail_dragon", L.T("드래곤"), 0, "ach:wins10", L.T("꼬마 용이 날아와 불을 뿜어 불기둥이 솟아요"), 0x4ad67a, 0xff6a1a),
            new CosItem("trail", "trail_blackhole", L.T("블랙홀"), 0, "ach:kills25", L.T("주변을 빨아들이다가 보랏빛으로 폭발해요"), 0x1a1026, 0xc06aff),
            new CosItem("trail", "trail_angel", L.T("수호천사"), 0, "ach:flawless1", L.T("날개 달린 천사가 내려와 빛기둥과 깃털이 쏟아져요"), 0xfffaf0, 0xffe27a),
            new CosItem("trail", "trail_lava", L.T("용암 운석"), 0, "ach:comeback1", L.T("갈라진 틈이 이글거리는 운석, 용암이 튀고 땅이 달아올라요"), 0x3a2a2a, 0xff6a1a),
            new CosItem("trail", "trail_phoenix", L.T("불사조"), 0, "ach:wonraces12", L.T("불꽃 날개의 불사조가 내리꽂혀 하늘까지 불기둥, 불깃털이 흩날려요"), 0xff5a2a, 0xffe45c),
            new CosItem("trail", "trail_slot", L.T("잭팟 머신"), 0, "ach:jackpot100", L.T("슬롯머신이 떨어져 777 대박! 금화 분수가 솟아요"), 0xe8304a, 0xffc93c),
            new CosItem("trail", "trail_planet", L.T("행성 충돌"), 0, "ach:wins50", L.T("고리 달린 행성이 떨어져 거대한 충격파가 연달아 퍼져요"), 0x5ab0ff, 0xffd8a0),
            new CosItem("trail", "trail_chicken", L.T("고무 닭"), 250, "", L.T("꽥꽥 날아가 깃털이 펑 흩날려요"), 0xffd23c, 0xffffff),
            new CosItem("trail", "trail_donut", L.T("왕도넛"), 250, "", L.T("스프링클 꼬리, 터지면 분홍 크림이 철퍽"), 0xff8ab8, 0xe8b070),
            new CosItem("trail", "trail_lantern", L.T("종이 등불"), 300, "", L.T("금빛 불티를 끌고 가 불꽃놀이처럼 팡"), 0xe8303a, 0xffc93c),
            new CosItem("trail", "trail_snow", L.T("눈덩이"), 280, "", L.T("눈송이 꼬리, 퍽 하고 눈보라"), 0xf4fbff, 0x9fe0ff),
            new CosItem("trail", "trail_popcorn", L.T("팝콘 로켓"), 300, "", L.T("팝콘을 흘리며 날아가 팝팝팝 터져요"), 0xe8303a, 0xfff6d8),
            new CosItem("trail", "trail_piggy", L.T("돼지 저금통"), 350, "", L.T("동전 꼬리, 깨지면 금화가 와르르"), 0xffa8c4, 0xffc93c),
            new CosItem("trail", "trail_teddy", L.T("곰인형 로켓"), 380, "", L.T("하트 꼬리, 터지면 솜뭉치가 폭신"), 0xb8784a, 0xff8ab0),
            new CosItem("trail", "trail_trophy", L.T("전설의 황금 트로피"), 0, "ach:games100", L.T("금빛 별가루, 거대한 황금 별이 번쩍"), 0xffc93c, 0xfff6c0),
            new CosItem("ride", "ride_base", L.T("기본 호버보드"), 0, "free", L.T("하얀 판에 종족 색 띠, 파란 빛"), 0xf4f0ff, 0x6fd6ff),
            new CosItem("ride", "ride_sled", L.T("채굴 호버 썰매"), 250, "", L.T("전조등 달린 주황 썰매, 하늘색 분사구"), 0xff8a2a, 0x5cf0ff),
            new CosItem("ride", "ride_donut", L.T("도넛 튜브"), 220, "", L.T("분홍 크림에 스프링클, 폭신한 도넛을 타요"), 0xff8ab8, 0xe8b070),
            new CosItem("ride", "ride_leaf", L.T("나뭇잎 보드"), 200, "", L.T("커다란 초록 잎을 타고 미끄러져요"), 0x5cc86a, 0xc8f07a),
            new CosItem("ride", "ride_shark", L.T("상어 보드"), 320, "", L.T("이빨 드러낸 상어 위에 올라타요"), 0x6a8ab8, 0xffffff),
            new CosItem("ride", "ride_carpet", L.T("마법 양탄자"), 350, "", L.T("금빛 술이 달린 보라 양탄자가 펄럭여요"), 0x8a4ac8, 0xffc93c),
            new CosItem("ride", "ride_ufo", L.T("UFO 호버"), 400, "", L.T("빛을 뿜는 은색 접시"), 0xb8c0d8, 0x7dff8a),
            new CosItem("ride", "ride_duck", L.T("오리 보트"), 300, "", L.T("노란 고무오리 등에 타요"), 0xffd23c, 0xff8a3a),
            new CosItem("ride", "ride_slot", L.T("잭팟 슬롯 수레"), 0, "ach:jackpot30", L.T("777 릴과 전구가 번쩍이는 황금 수레"), 0xd8303a, 0xffc93c),
            new CosItem("trail", "trail_whale", L.T("은하 고래"), 0, "ach:hits300", L.T("별빛 고래가 헤엄쳐 와 별의 물보라를 뿜어요"), 0x2a3a8a, 0x9ff4ff),

            // 승리 춤 (판 끝나면 우승자가 춤, 판 중에도 H 키)
            new CosItem("emote", "emote_hop", L.T("방방"), 0, "free", L.T("제자리에서 통통")),
            new CosItem("emote", "emote_spin", L.T("빙글빙글"), 150, "", L.T("제자리 회전")),
            new CosItem("emote", "emote_wiggle", L.T("흔들흔들"), 150, "", L.T("좌우로 씰룩씰룩")),
            new CosItem("emote", "emote_squash", L.T("꿀렁꿀렁"), 200, "", L.T("납작해졌다 길쭉해졌다")),
            new CosItem("emote", "emote_flip", L.T("공중제비"), 300, "", L.T("점프해서 한 바퀴")),
            new CosItem("emote", "emote_float", L.T("둥실둥실"), 350, "", L.T("반짝이며 떠오름")),
            new CosItem("emote", "emote_bow", L.T("꾸벅 인사"), 0, "ach:games5", L.T("공손하게 꾸벅, 머리 위에 하트")),
            new CosItem("emote", "emote_dizzy", L.T("어질어질"), 0, "ach:bets3", L.T("비틀비틀, 머리 위로 별이 빙글빙글")),
            new CosItem("emote", "emote_moon", L.T("문워크"), 0, "ach:hits30", L.T("미끄러지듯 뒤로 쓱쓱, 반짝이 발자국")),
            new CosItem("emote", "emote_rocket", L.T("로켓 점프"), 0, "ach:wins10", L.T("불꽃을 뿜으며 하늘로 슝 올랐다 쿵")),
            new CosItem("emote", "emote_rain", L.T("돈비"), 0, "ach:jackpot30", L.T("머리 위에서 금화가 쏟아져요")),
            new CosItem("emote", "emote_nova", L.T("초신성"), 0, "ach:wins50", L.T("빛을 모았다가 번쩍! 빛의 고리가 퍼져요")),
            new CosItem("emote", "emote_pogo", L.T("콩콩 스텝"), 180, "", L.T("좌우로 번갈아 콩콩 뛰기")),
            new CosItem("emote", "emote_shy", L.T("부끄부끄"), 180, "", L.T("몸을 배배 꼬며 하트 뿅")),
            new CosItem("emote", "emote_jelly", L.T("젤리 출렁"), 220, "", L.T("젤리처럼 출렁출렁 흔들려요")),
            new CosItem("emote", "emote_headbang", L.T("헤드뱅잉"), 250, "", L.T("앞뒤로 격하게 끄덕끄덕")),
            new CosItem("emote", "emote_ballet", L.T("발레 회전"), 300, "", L.T("까치발로 쭉 늘어나며 우아하게 빙글")),
            new CosItem("emote", "emote_roll", L.T("데굴데굴"), 350, "", L.T("동그라미를 그리며 데굴데굴 굴러요")),
            new CosItem("emote", "emote_coins", L.T("잭팟 댄스"), 0, "ach:jackpot10", L.T("777! 흔들 때마다 금화가 튀어요")),
            new CosItem("emote", "emote_tornado", L.T("회오리"), 0, "ach:kills25", L.T("점점 빨라지며 먼지 회오리를 일으켜요")),

            // 칭호 (이름 앞에 붙음)
            new CosItem("title", "title_none", L.T("없음"), 0, "free", L.T("이름만")),
            new CosItem("title", "title_rookie", L.T("신입 광부"), 0, "free", ""),
            new CosItem("title", "title_talker", L.T("말빨왕"), 300, "", ""),
            new CosItem("title", "title_gambler", L.T("도박꾼"), 200, "", ""),
            new CosItem("title", "title_peace", L.T("평화주의자"), 200, "", L.T("미사일은 쏘지만")),
            new CosItem("title", "title_jackpot", L.T("잭팟 장인"), 0, "ach:jackpot10", ""),
            new CosItem("title", "title_sniper", L.T("명사수"), 0, "ach:hits30", ""),
            new CosItem("title", "title_survivor", L.T("마지막 생존자"), 0, "ach:firstwin", ""),
            new CosItem("title", "title_king", L.T("광산왕"), 0, "ach:wins10", ""),
            new CosItem("title", "title_traveler", L.T("우주 여행자"), 0, "ach:allraces", ""),
            new CosItem("title", "title_step", L.T("첫 걸음"), 0, "ach:games5", ""),
            new CosItem("title", "title_aim", L.T("조준 연습생"), 0, "ach:hits10", ""),
            new CosItem("title", "title_lucky", L.T("운 좋은 광부"), 0, "ach:jackpot3", ""),
            new CosItem("title", "title_tourist", L.T("행성 관광객"), 0, "ach:played4", ""),
            new CosItem("title", "title_firstboom", L.T("첫 폭파"), 0, "ach:kills1", ""),
            new CosItem("title", "title_nose", L.T("눈치왕"), 0, "ach:bets1", ""),
            new CosItem("title", "title_breaker", L.T("기지 브레이커"), 0, "ach:kills3", ""),
            new CosItem("title", "title_seer", L.T("예언자"), 0, "ach:bets3", ""),
            new CosItem("title", "title_veteran", L.T("베테랑"), 0, "ach:games25", ""),
            new CosItem("title", "title_champ", L.T("챔피언"), 0, "ach:wins5", ""),
            new CosItem("title", "title_destroyer", L.T("행성 파괴자"), 0, "ach:kills25", ""),
            new CosItem("title", "title_flawless", L.T("무결점"), 0, "ach:flawless1", ""),
            new CosItem("title", "title_comeback", L.T("역전의 명수"), 0, "ach:comeback1", ""),
            new CosItem("title", "title_iron", L.T("철인 광부"), 0, "ach:games100", ""),
            new CosItem("title", "title_oracle", L.T("도박의 신"), 0, "ach:bets10", ""),
            new CosItem("title", "title_ace", L.T("에이스 포병"), 0, "ach:hits100", ""),
            new CosItem("title", "title_legend", L.T("전설의 광부"), 0, "ach:wins50", ""),
            new CosItem("title", "title_jackgod", L.T("잭팟의 신"), 0, "ach:jackpot100", ""),
            new CosItem("title", "title_gunner", L.T("은하 포병"), 0, "ach:hits300", ""),
            new CosItem("title", "title_universe", L.T("우주 정복자"), 0, "ach:wonraces12", ""),
            new CosItem("title", "title_dealer", L.T("거래의 달인"), 300, "", ""),
            new CosItem("title", "title_bluff", L.T("허세왕"), 250, "", ""),
            new CosItem("title", "title_rich", L.T("부자 광부"), 400, "", ""),
            new CosItem("title", "title_digger", L.T("땅굴 장인"), 150, "", ""),
            new CosItem("title", "title_oxygen", L.T("산소 부족"), 150, "", L.T("늘 숨이 차요")),
            new CosItem("title", "title_dust", L.T("우주 먼지"), 100, "", ""),
            new CosItem("title", "title_spy", L.T("시세 스파이"), 250, "", ""),
            new CosItem("title", "title_migrant", L.T("새내기 이주민"), 120, "", ""),
            new CosItem("title", "title_hunter", L.T("대박 사냥꾼"), 0, "ach:jackpot30", ""),
            new CosItem("title", "title_wall", L.T("철벽 기지"), 300, "", ""),

            // 종족 전용 (종족마다 따로 저장)
            new CosItem("skin", "skin_base", L.T("기본 색"), 0, "free", L.T("원래 모습")),
            new CosItem("skin", "skin_pastel", L.T("파스텔 스킨"), 0, "lv:3", L.T("종족 레벨 3에서 열려요")),
            new CosItem("skin", "skin_gold", L.T("황금 스킨"), 0, "lv:5", L.T("종족 레벨 5에서 열려요")),
            new CosItem("skin", "skin_glass", L.T("유리 젤리 스킨"), 300, "", L.T("속이 비칠 듯 맑은 하늘빛, 안에서 은은하게 빛나요"), 0x9fe6f2, 0xeaffea),
            new CosItem("skin", "skin_candy", L.T("솜사탕 스킨"), 300, "", L.T("분홍과 하늘이 섞인 폭신한 솜사탕"), 0xffbce0, 0xa8ccff),
            new CosItem("skin", "skin_chrome", L.T("크롬 스킨"), 400, "", L.T("번쩍이는 은빛 금속"), 0xb8c0cc, 0xffffff),
            new CosItem("skin", "skin_neon", L.T("네온 스킨"), 450, "", L.T("어두운 몸에 하늘색 네온 테두리"), 0x1a1c26, 0x5cffff),
            new CosItem("skin", "skin_marble", L.T("대리석 스킨"), 500, "", L.T("하얀 대리석에 금빛 결"), 0xf4f2ee, 0xe0a83a),
            new CosItem("skin", "skin_galaxy", L.T("은하 스킨"), 0, "ach:wonraces12", L.T("짙은 보라 몸에 별이 반짝반짝"), 0x3a2470, 0xfff38a),
            new CosItem("skin", "aura", L.T("종족 반짝이"), 0, "lv:2", L.T("주변에 종족 색 반짝이가 맴돌아요. 종족 레벨 2에서 열려요")),
        };

        public static readonly string[] Slots = { "hat", "face", "drill", "base", "trail", "emote", "title", "skin", "ride" };
        public static readonly string[] SlotNames = { L.T("모자"), L.T("얼굴"), L.T("드릴"), L.T("기지"), L.T("미사일 테마"), L.T("승리 춤"), L.T("칭호"), L.T("종족 스킨"), L.T("탈것") };
        public static readonly int[] LvXp = { 0, 2, 5, 9, 15 }; // Lv1~5 에 필요한 누적 경험치

        public static CosItem Item(string id) { foreach (var it in Items) if (it.id == id) return it; return null; }
        public static string SlotName(string slot) { int i = System.Array.IndexOf(Slots, slot); return i < 0 ? slot : SlotNames[i]; }

        // ---------- 저장 데이터 ----------
        static CosSave S;
        const string Key = "dopamin_cos_v1";
        static readonly CosLook look = new CosLook();
        public static CosLook Look { get { Load(); return look; } }
        public static int Shards { get { Load(); return S.shards; } }
        public static CosSave Data { get { Load(); return S; } }

        static void Load()
        {
            if (S != null) return;
            string js = Prefs.GetString(Key, "");
            try { if (js.Length > 0) S = JsonUtility.FromJson<CosSave>(js); } catch { S = null; }
            if (S == null) S = new CosSave();
            if (S.owned == null) S.owned = new List<string>();
            if (S.played == null) S.played = new List<string>();
            if (S.auraOn == null) S.auraOn = new List<string>();
            if (S.wonRaces == null) S.wonRaces = new List<string>();
            if (S.raceIds == null) { S.raceIds = new List<string>(); S.raceXp = new List<int>(); S.raceSkin = new List<string>(); }
            look.hat = Valid(S.hat, "hat", "hat_helmet");
            look.face = Valid(S.face, "face", "face_none");
            look.drill = Valid(S.drill, "drill", "drill_base");
            look.flag = Valid(S.flag, "flag", "flag_base");
            look.baseId = Valid(S.baseId, "base", "base_dome");
            look.trail = Valid(S.trail, "trail", "trail_base");
            look.emote = Valid(S.emote, "emote", "emote_hop");
            look.title = Valid(S.title, "title", "title_none");
            look.ride = Valid(S.ride, "ride", "ride_base");
            // 기지 색(col_*)은 2026-12-07 에 빠짐 → 샀던 별조각을 한 번 돌려줌
            int refund = 0;
            S.owned.RemoveAll(id =>
            {
                if (!id.StartsWith("col_")) return false;
                refund += id == "col_gold" ? 500 : id == "col_obsidian" ? 200 : id == "col_white" ? 120 : 80;
                return true;
            });
            if (refund > 0) { S.shards += refund; Save(); }
        }
        static string Valid(string id, string slot, string def)
        {
            var it = id == null ? null : Item(id);
            return it != null && it.slot == slot && Owns(id) ? id : def;
        }

        public static void Save()
        {
            Load();
            S.hat = look.hat; S.face = look.face; S.drill = look.drill; S.flag = look.flag; S.baseId = look.baseId;
            S.trail = look.trail; S.emote = look.emote; S.title = look.title; S.ride = look.ride;
            Prefs.SetString(Key, JsonUtility.ToJson(S));
            Prefs.Save();
        }

        // ★ 테스트 모드: 꾸미기 상점 물건 전부(업적·종족 레벨 보상 포함) 열린 상태로 보여 줌.
        //   저장 데이터(산 것·별조각)는 안 건드려서, false 로 바꾸면 원래대로 돌아감.
        //   스팀 출시 전에 반드시 false 로!
        public static readonly bool TestUnlockAll = true;

        public static bool Owns(string id)
        {
            Load();
            var it = Item(id);
            if (it == null) return false;
            if (TestUnlockAll) return true;
            if (it.unlock == "free") return true;
            if (it.unlock.StartsWith("lv:")) return false; // 종족마다 다름 → OwnsFor
            return S.owned.Contains(id);
        }

        // 종족 전용은 그 종족 레벨로 판단
        public static bool OwnsFor(string id, string race)
        {
            var it = Item(id);
            if (it == null) return false;
            if (TestUnlockAll) return true;
            if (it.unlock.StartsWith("lv:")) return Level(race) >= int.Parse(it.unlock.Substring(3));
            return Owns(id);
        }

        public static void Unlock(string id, string why = null)
        {
            Load();
            if (Item(id) == null || S.owned.Contains(id)) return;
            S.owned.Add(id);
            Save();
        }

        public static void AddShards(int n, string why = null)
        {
            Load();
            S.shards = Mathf.Max(0, S.shards + n);
            Save();
        }

        public static bool Buy(CosItem it)
        {
            Load();
            if (it.unlock != "" || Owns(it.id) || S.shards < it.price) return false;
            S.shards -= it.price;
            S.owned.Add(it.id);
            Save();
            return true;
        }

        // ---------- 종족 레벨 ----------
        static int RaceIdx(string race)
        {
            Load();
            int i = S.raceIds.IndexOf(race);
            if (i < 0) { S.raceIds.Add(race); S.raceXp.Add(0); S.raceSkin.Add("skin_base"); i = S.raceIds.Count - 1; }
            return i;
        }
        public static int Xp(string race) { return Data.raceXp[RaceIdx(race)]; }
        public static int Level(string race)
        {
            int xp = Xp(race), lv = 1;
            for (int i = 0; i < LvXp.Length; i++) if (xp >= LvXp[i]) lv = i + 1;
            return lv;
        }
        public static string Skin(string race) { string s = Data.raceSkin[RaceIdx(race)]; return OwnsFor(s, race) ? s : "skin_base"; }
        public static void SetSkin(string race, string skin) { Data.raceSkin[RaceIdx(race)] = skin; Save(); }
        public static bool Aura(string race) { return Data.auraOn.Contains(race) && OwnsFor("aura", race); } // 예전엔 레벨만 봐서 테스트 모드에선 켜도 안 켜졌음
        public static void SetAura(string race, bool on) { Data.auraOn.Remove(race); if (on) Data.auraOn.Add(race); Save(); }

        // 그 종족으로 판에 나갈 때의 내 겉모습
        public static CosLook LookFor(string race)
        {
            Load();
            return new CosLook
            {
                hat = look.hat, face = look.face, drill = look.drill, flag = look.flag, baseId = look.baseId,
                trail = look.trail, emote = look.emote, title = look.title, ride = look.ride, skin = Skin(race), aura = Aura(race)
            };
        }

        // ---------- 판 끝 정산 ----------
        public class Reward
        {
            public int total, rankPts, jackPts, hitPts, timePts, rank, xpGain, lvBefore, lvAfter;
            public string race;
            public List<string> unlocked = new List<string>();
        }

        public static Reward Finish(string race, int rank, int jackpots, int hits, float minutes, bool won)
        {
            return Finish(race, rank, jackpots, hits, minutes, won, 0, -1, Cfg.BaseHP);
        }

        // kills: 이번 판에 내가 부순 기지 수, baseHP: 끝났을 때 내 기지 체력 (-1 = 모름)
        public static Reward Finish(string race, int rank, int jackpots, int hits, float minutes, bool won, int kills, int baseHP, int maxHP)
        {
            Load();
            var R = new Reward { rank = rank, race = race };
            R.rankPts = rank == 1 ? 60 : rank == 2 ? 40 : rank == 3 ? 30 : 20;
            R.jackPts = Mathf.Min(jackpots, 5) * 8;
            R.hitPts = Mathf.Min(hits, 10) * 4;
            R.timePts = Mathf.Min(20, Mathf.FloorToInt(minutes));
            R.total = R.rankPts + R.jackPts + R.hitPts + R.timePts;
            S.shards += R.total;
            S.games++;
            S.jackpots += jackpots; S.hits += hits; S.kills += kills;
            if (won)
            {
                S.wins++;
                if (!S.wonRaces.Contains(race)) S.wonRaces.Add(race);
                if (baseHP >= maxHP) S.flawless++;
                else if (baseHP >= 0 && baseHP <= 30) S.comebacks++;
            }
            if (!S.played.Contains(race)) S.played.Add(race);
            // 종족 경험치: 한 판 +1, 3등 안 +1, 우승 +1
            R.lvBefore = Level(race);
            R.xpGain = 1 + (rank <= 3 ? 1 : 0) + (won ? 1 : 0);
            S.raceXp[RaceIdx(race)] += R.xpGain;
            R.lvAfter = Level(race);
            for (int lv = R.lvBefore + 1; lv <= R.lvAfter; lv++)
            {
                if (lv == 2) R.unlocked.Add(DB.Race(race).name + L.T(" 전용 반짝이"));
                if (lv == 3) R.unlocked.Add(DB.Race(race).name + L.T(" 파스텔 스킨"));
                if (lv == 4) { S.shards += 100; R.total += 100; R.unlocked.Add(L.T("종족 레벨 4 보너스 별조각 100")); }
                if (lv == 5) R.unlocked.Add(DB.Race(race).name + L.T(" 황금 스킨"));
            }
            CheckAch(R.unlocked);
            Save();
            return R;
        }
    }

    // 꾸미기 관련 캐릭터 상태
    public partial class Miner
    {
        public CosLook look = new CosLook();
        public string lookKey;      // 지금 몸에 붙어 있는 겉모습 (바뀌면 다시 만듦)
        public int cosJack, cosHits, cosKills; // 이번 판 잭팟/미사일 명중/부순 기지
        public float emoteT = -1f;
        public string emoteId;
        public int emoteSeqSeen;
        public bool netLookSeen;
    }

    // ---------- 모양 만들기 (코드로 만든 메쉬) ----------
    public static partial class CosBuild
    {
        // 종족마다 모자/안경 위치 (glb 모델을 재서 맞춤. 단위: 모델 원래 좌표)
        // minY: 모델 바닥(ModelLib 이 이만큼 올려서 세움), head: 모자 놓을 높이, w: 머리 폭, hz: 머리 앞뒤 중심,
        // eyeY/eyeZ/eyeX: 눈 높이/앞면/좌우 간격, eyes: 눈 개수, mouthY/mouthZ: 입
        public struct Fit { public float minY, head, w, hz, eyeY, eyeZ, eyeX, mouthY, mouthZ; public int eyes; }
        static Fit F(float minY, float head, float w, float hz, float eyeY, float eyeZ, float eyeX, int eyes, float mouthY, float mouthZ)
        { return new Fit { minY = minY, head = head, w = w, hz = hz, eyeY = eyeY, eyeZ = eyeZ, eyeX = eyeX, eyes = eyes, mouthY = mouthY, mouthZ = mouthZ }; }
        static readonly Dictionary<string, Fit> Fits = new Dictionary<string, Fit>
        {
            { "rock",   F(-0.01f, 1.40f, 0.95f, 0.00f, 0.72f, 0.78f, 0.22f, 2, 0.48f, 0.72f) },
            { "cactus", F( 0.00f, 1.40f, 0.80f, 0.00f, 0.74f, 0.66f, 0.20f, 2, 0.52f, 0.59f) },
            { "flame",  F( 0.16f, 1.50f, 0.90f,-0.10f, 0.76f, 0.66f, 0.19f, 2, 0.57f, 0.59f) },
            { "fluff",  F(-0.08f, 1.55f, 0.90f, 0.00f, 0.76f, 0.79f, 0.18f, 2, 0.55f, 0.72f) },
            { "ghost",  F( 0.17f, 1.50f, 0.95f, 0.00f, 1.21f, 0.70f, 0.20f, 2, 1.00f, 0.63f) },
            { "jelly",  F(-0.02f, 1.17f, 1.15f, 0.00f, 0.72f, 0.83f, 0.28f, 2, 0.46f, 0.77f) },
            { "owl",    F( 0.00f, 1.42f, 0.85f, 0.00f, 0.97f, 0.78f, 0.25f, 2, 0.74f, 0.70f) },
            { "planet", F( 0.44f, 1.56f, 0.85f, 0.00f, 1.10f, 0.68f, 0.18f, 2, 0.90f, 0.61f) },
            { "robot",  F( 0.26f, 1.44f, 0.95f, 0.00f, 1.04f, 0.54f, 0.17f, 2, 0.86f, 0.52f) },
            { "shell",  F( 0.00f, 0.95f, 0.75f, 0.20f, 0.60f, 0.82f, 0.19f, 2, 0.36f, 0.74f) },
            { "shroom", F( 0.00f, 1.42f, 1.05f, 0.00f, 0.50f, 0.68f, 0.20f, 2, 0.28f, 0.61f) },
            { "star",   F(-0.04f, 1.56f, 0.72f, 0.00f, 0.92f, 0.58f, 0.16f, 2, 0.72f, 0.53f) },
        };
        public static Fit FitOf(string race) { Fit f; return Fits.TryGetValue(race, out f) ? f : F(0f, 1.4f, 1f, 0f, 0.95f, 0.7f, 0.25f, 2, 0.7f, 0.65f); }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        // 원뿔/원뿔대 (r0 아래, r1 위). 바닥 y=0
        public static Mesh Cone(float r0, float r1, float h, int seg = 20, bool caps = true)
        {
            string key = "cone" + r0 + "_" + r1 + "_" + h + "_" + seg + caps;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                v.Add(new Vector3(c * r0, 0, s * r0)); v.Add(new Vector3(c * r1, h, s * r1));
            }
            for (int i = 0; i < seg; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
            if (caps)
            {
                int cb = v.Count; v.Add(Vector3.zero);
                for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a) * r0, 0, Mathf.Sin(a) * r0)); }
                for (int i = 0; i < seg; i++) t.AddRange(new[] { cb, cb + 1 + i, cb + 2 + i });
                if (r1 > 0.001f)
                {
                    int ct = v.Count; v.Add(new Vector3(0, h, 0));
                    for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a) * r1, h, Mathf.Sin(a) * r1)); }
                    for (int i = 0; i < seg; i++) t.AddRange(new[] { ct, ct + 2 + i, ct + 1 + i });
                }
            }
            m = Finish(key, v, t);
            return m;
        }

        // 도넛 (XZ 평면에 누움)
        public static Mesh Torus(float R, float r, int seg = 24, int side = 10)
        {
            string key = "torus" + R + "_" + r;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                for (int j = 0; j <= side; j++)
                {
                    float b = j / (float)side * Mathf.PI * 2f;
                    float rr = R + Mathf.Cos(b) * r;
                    v.Add(new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(b) * r, Mathf.Sin(a) * rr));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = a + side + 1;
                    t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            m = Finish(key, v, t);
            return m;
        }

        // 납작한 별 (XY 평면, 두께는 Z)
        public static Mesh Star(int pts, float ro, float ri, float depth)
        {
            string key = "star" + pts + "_" + ro + "_" + ri + "_" + depth;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var outline = new List<Vector2>();
            for (int i = 0; i < pts * 2; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / pts, r = i % 2 == 0 ? ro : ri;
                outline.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            m = Extrude(key, outline, depth);
            return m;
        }

        // 하트 (XY 평면)
        public static Mesh Heart(float size, float depth)
        {
            string key = "heart" + size + "_" + depth;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var outline = new List<Vector2>();
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(a), 3f);
                float y = 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2 * a) - 2f * Mathf.Cos(3 * a) - Mathf.Cos(4 * a);
                outline.Add(new Vector2(x, y + 2f) * (size / 34f));
            }
            m = Extrude(key, outline, depth);
            return m;
        }

        // 번개 (XY 평면)
        public static Mesh Bolt(float size, float depth)
        {
            string key = "bolt" + size + "_" + depth;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var o = new List<Vector2> { new Vector2(0.1f, 0.5f), new Vector2(-0.25f, -0.05f), new Vector2(0.0f, -0.05f), new Vector2(-0.12f, -0.5f), new Vector2(0.27f, 0.08f), new Vector2(0.02f, 0.08f) };
            for (int i = 0; i < o.Count; i++) o[i] *= size;
            m = Extrude(key, o, depth, false);
            return m;
        }

        // 정팔면체 (보석)
        public static Mesh Gem(float r, float h)
        {
            string key = "gem" + r + "_" + h;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 top = new Vector3(0, h, 0), bot = new Vector3(0, -h, 0);
            int n = 6;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), p1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                int b = v.Count; v.AddRange(new[] { top, p1, p0 }); t.AddRange(new[] { b, b + 1, b + 2 });
                b = v.Count; v.AddRange(new[] { bot, p0, p1 }); t.AddRange(new[] { b, b + 1, b + 2 });
            }
            m = Finish(key, v, t);
            return m;
        }

        // 면마다 각지게 (보석처럼): 정점을 삼각형마다 따로 씀
        public static Mesh Facet(Mesh src)
        {
            string key = src.name + "_facet";
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var sv = src.vertices; var st = src.triangles;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < st.Length; i++) { v.Add(sv[st[i]]); t.Add(i); }
            return Finish(key, v, t);
        }

        // 2D 윤곽을 두께만큼 밀어냄 (중심에서 부채꼴로 채우기 → 별/하트처럼 중심이 보이는 모양만)
        static Mesh Extrude(string key, List<Vector2> o, float depth, bool fanFromCenter = true)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float hz = depth / 2f;
            int n = o.Count;
            Vector2 c = Vector2.zero; foreach (var p in o) c += p; c /= n;
            // 윤곽이 시계/반시계 어느 쪽이든 바깥을 보게 감음 (양면으로 정점을 같이 쓰면 노멀이 0이 되어 검게 보이고 외곽선도 안 생김)
            float area = 0f; for (int i = 0; i < n; i++) { Vector2 q0 = o[i], q1 = o[(i + 1) % n]; area += q0.x * q1.y - q1.x * q0.y; }
            bool ccw = area > 0f;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? hz : -hz;
                int cb = v.Count;
                v.Add(new Vector3(c.x, c.y, z));
                foreach (var p in o) v.Add(new Vector3(p.x, p.y, z));
                for (int i = 0; i < n; i++)
                {
                    int a = cb + 1 + i, b = cb + 1 + (i + 1) % n;
                    if ((side == 0) == ccw) t.AddRange(new[] { cb, a, b }); else t.AddRange(new[] { cb, b, a });
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = o[i], p1 = o[(i + 1) % n];
                int b = v.Count;
                v.AddRange(new[] { new Vector3(p0.x, p0.y, hz), new Vector3(p1.x, p1.y, hz), new Vector3(p0.x, p0.y, -hz), new Vector3(p1.x, p1.y, -hz) });
                if (ccw) t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                else t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });
            }
            return Finish(key, v, t);
        }

        static Mesh Finish(string key, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = key };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            meshes[key] = m;
            return m;
        }

        public static GameObject MeshObj(Mesh mesh, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Color c, float outline = 0.02f, Color? emission = null)
        {
            var g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Toon.Mat(c, outline, emission);
            return g;
        }

        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, Color? em = null, float outline = 0.03f)
        {
            return Toon.Prim(t, parent, pos, scale, c, outline, em);
        }

        // ---------- 모자: 단위 크기(머리 폭 1)로 만들고 머리 폭만큼 키움 ----------
        public static Transform Hat(string id, Transform body, string race)
        {
            var it = Cos.Item(id);
            if (it == null || id == "hat_none") return null;
            var f = FitOf(race);
            var t = new GameObject("cos_hat").transform;
            t.SetParent(body, false);
            t.localPosition = new Vector3(0f, f.head - f.minY - 0.06f * f.w, f.hz);
            t.localScale = Vector3.one * f.w;
            Color a = it.c1, b = it.c2;
            if (CosRef.Hat(id, t, a, b) || CosRef2.Hat(id, t, a, b)) { TierSparkle(t, it); return t; }
            switch (id)
            {
                default: HatX(id, t, a, b); break;
            }
            TierSparkle(t, it);
            return t;
        }

        // ---------- 얼굴 (눈 위치에 맞춤) ----------
        public static Transform Face(string id, Transform body, string race)
        {
            var it = Cos.Item(id);
            if (it == null || id == "face_none") return null;
            var f = FitOf(race);
            var t = new GameObject("cos_face").transform;
            t.SetParent(body, false);
            t.localPosition = new Vector3(0f, f.eyeY - f.minY, f.eyeZ);
            Color a = it.c1, b = it.c2;
            float lr = f.eyes == 1 ? 0.2f : Mathf.Clamp(f.eyeX * 0.62f, 0.1f, 0.16f);
            var eyesX = f.eyes == 1 ? new[] { 0f } : new[] { -f.eyeX, f.eyeX };
            System.Action<float, Color, Color?> Ring = (x, col, lens) =>
            {
                MeshObj(Torus(lr, 0.022f), t, new Vector3(x, 0, 0), new Vector3(90, 0, 0), Vector3.one, col, 0f);
                if (lens.HasValue) MeshObj(Cone(lr, lr, 0.01f), t, new Vector3(x, 0, -0.005f), new Vector3(90, 0, 0), Vector3.one, lens.Value, 0f);
            };
            System.Action<Color> Bridge = col =>
            {
                if (f.eyes == 2) P(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0), new Vector3(f.eyeX * 2f - lr * 2f + 0.02f, 0.03f, 0.03f), col, null, 0f);
            };
            var mo = new Vector3(0f, f.mouthY - f.eyeY, f.mouthZ - f.eyeZ);
            if (CosRef.Face(id, t, a, b, eyesX, lr, f.eyes, f.eyeX, f.eyeZ - f.hz, mo, f.w) || CosRef2.Face(id, t, a, b, eyesX, lr, f.eyes, f.eyeX, f.eyeZ - f.hz, mo, f.w)) { TierSparkle(t, it); return t; }
            switch (id)
            {
                default: FaceX(id, t, a, b, eyesX, lr, f.eyes, f.eyeX); break;
            }
            TierSparkle(t, it);
            return t;
        }

        // ---------- 손에 든 드릴 (항상 손에 들고 다니니까 제일 공들임) ----------
        // 위: T자 손잡이, 가운데: 모터 몸통(통풍구, 배터리, 램프), 아래: 척 + 나선 날("bit", 돌아감)
        public static void Drill(string id, Transform t)
        {
            if (CosRef2.Drill(id, t)) return; // 총 모양 드릴 (2차 추가)
            var it = Cos.Item(id) ?? Cos.Item("drill_base");
            Color body = it.c1, bitC = it.c2;
            Color grip = DB.Hex(0x3a3448), metal = DB.Hex(0xb8bccb), dark = DB.Hex(0x2a2636), lamp = DB.Hex(0x7dff8a), acc = DB.Hex(0x4a4458);
            Color? bitEm = null, lampEm = null, accEm = null;
            switch (id)
            {
                case "drill_candy": body = Color.white; grip = DB.Hex(0x7fe8c8); acc = DB.Hex(0xff4d6d); bitC = DB.Hex(0xff8fb0); lamp = DB.Hex(0xff4d6d); break;
                case "drill_neon": body = DB.Hex(0x1e1a2e); grip = DB.Hex(0x2a2440); acc = DB.Hex(0x5cfff0); accEm = acc * 0.9f; bitC = DB.Hex(0x9ffff6); bitEm = DB.Hex(0x2a8a84); lamp = DB.Hex(0xff5af0); break;
                case "drill_ice": body = DB.Hex(0xbfe8ff); grip = DB.Hex(0x5a8ab8); acc = DB.Hex(0xffffff); bitC = DB.Hex(0xe8fbff); bitEm = DB.Hex(0x2a4a5a); lamp = DB.Hex(0x9fe8ff); metal = DB.Hex(0xd8f0ff); break;
                case "drill_rainbow": body = DB.Hex(0xfff6fb); grip = DB.Hex(0x6a5ad6); acc = DB.Hex(0xffd23c); bitC = DB.Hex(0xb89aff); lamp = DB.Hex(0xff5a8a); break;
                case "drill_gold": body = DB.Hex(0xffc93c); grip = DB.Hex(0x7a3a1a); acc = DB.Hex(0xfff2a0); accEm = DB.Hex(0x403010); bitC = DB.Hex(0xffe27a); bitEm = DB.Hex(0x3a2a08); metal = DB.Hex(0xffd86a); lamp = DB.Hex(0xff3a5a); break;
                default: acc = DB.Hex(0x4a4458); DrillPal(id, ref body, ref grip, ref acc, ref accEm, ref bitC, ref bitEm, ref lamp, ref metal); break;
            }
            lampEm = lamp * 0.9f;
            var root = new GameObject("drill_model").transform;
            root.SetParent(t, false);
            root.localScale = Vector3.one * 1.25f;
            // 손잡이
            var g1 = Toon.Prim(PrimitiveType.Capsule, root, new Vector3(0, 0.44f, 0), new Vector3(0.09f, 0.17f, 0.09f), grip, 0.02f);
            g1.transform.localRotation = Quaternion.Euler(0, 0, 90);
            for (int s = -1; s <= 1; s += 2) MeshObj(Torus(0.045f, 0.012f), root, new Vector3(s * 0.08f, 0.44f, 0), new Vector3(0, 0, 90), Vector3.one, acc, 0f, accEm);
            MeshObj(Cone(0.05f, 0.04f, 0.08f, 16), root, new Vector3(0, 0.34f, 0), Vector3.zero, Vector3.one, metal, 0.01f);
            // 몸통 (위아래 둥근 원통)
            MeshObj(Cone(0.15f, 0.15f, 0.22f, 28), root, new Vector3(0, 0.1f, 0), Vector3.zero, Vector3.one, body, 0.02f);
            Toon.Prim(PrimitiveType.Sphere, root, new Vector3(0, 0.32f, 0), new Vector3(0.3f, 0.1f, 0.3f), body, 0.02f);
            MeshObj(Torus(0.152f, 0.018f), root, new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one, acc, 0f, accEm);
            MeshObj(Torus(0.152f, 0.018f), root, new Vector3(0, 0.12f, 0), Vector3.zero, Vector3.one, acc, 0f, accEm);
            // 통풍구 3줄 (앞)
            for (int i = 0; i < 3; i++)
                Toon.Prim(PrimitiveType.Cube, root, new Vector3(-0.05f + i * 0.05f, 0.21f, 0.143f), new Vector3(0.022f, 0.09f, 0.02f), id == "drill_neon" ? acc : dark, 0f, id == "drill_neon" ? accEm : null);
            // 상태 램프
            Toon.Prim(PrimitiveType.Sphere, root, new Vector3(0.09f, 0.27f, 0.12f), Vector3.one * 0.04f, lamp, 0f, lampEm);
            // 옆 배터리
            Toon.Prim(PrimitiveType.Cube, root, new Vector3(0.16f, 0.2f, 0), new Vector3(0.06f, 0.14f, 0.12f), acc, 0.01f, accEm);
            Toon.Prim(PrimitiveType.Cube, root, new Vector3(0.19f, 0.2f, 0), new Vector3(0.012f, 0.1f, 0.08f), lamp, 0f, lampEm);
            // 척 (날 잡는 부분)
            MeshObj(Cone(0.1f, 0.14f, 0.05f, 24), root, new Vector3(0, 0.05f, 0), Vector3.zero, Vector3.one, metal, 0.01f);
            MeshObj(Cone(0.05f, 0.1f, 0.09f, 24), root, new Vector3(0, -0.04f, 0), Vector3.zero, Vector3.one, metal, 0.01f);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f;
                var rib = Toon.Prim(PrimitiveType.Cube, root, Quaternion.Euler(0, ang, 0) * new Vector3(0, 0.01f, 0.08f), new Vector3(0.015f, 0.08f, 0.02f), dark, 0f);
                rib.transform.localRotation = Quaternion.Euler(0, ang, 0);
            }
            // 나선 날 (돌아가는 부분)
            var bit = new GameObject("bit").transform;
            bit.SetParent(t, false);
            bit.localPosition = new Vector3(0, -0.05f * 1.25f, 0);
            bit.localScale = Vector3.one * 1.25f;
            if (!DrillBitX(id, bit, bitC, bitEm, metal)) // 스킨마다 날 모양이 다름 (CosModels.cs)
            {
                Toon.Prim(PrimitiveType.Cylinder, bit, new Vector3(0, -0.17f, 0), new Vector3(0.05f, 0.17f, 0.05f), metal, 0f);
                MeshObj(Helix(0.3f, 0.024f, 0.072f, 2.6f), bit, new Vector3(0, -0.34f, 0), Vector3.zero, Vector3.one, bitC, 0f, bitEm);
                MeshObj(Cone(0.03f, 0f, 0.07f, 12), bit, new Vector3(0, -0.34f, 0), new Vector3(180, 0, 0), Vector3.one, bitC, 0f, bitEm);
            }
            // 스킨별 장식
            switch (id)
            {
                case "drill_candy":
                    for (int i = 0; i < 4; i++) MeshObj(Torus(0.153f, 0.02f), root, new Vector3(0, 0.15f + i * 0.045f, 0), new Vector3(18, 0, 0), Vector3.one, DB.Hex(0xff4d6d), 0f);
                    break;
                case "drill_rainbow":
                    {
                        Color[] rb = { DB.Hex(0xff5a5a), DB.Hex(0xffb84d), DB.Hex(0xffe45c), DB.Hex(0x6ee36a), DB.Hex(0x5ab0ff), DB.Hex(0x9a6aff) };
                        for (int i = 0; i < rb.Length; i++) MeshObj(Torus(0.153f, 0.014f), root, new Vector3(0, 0.14f + i * 0.028f, 0), Vector3.zero, Vector3.one, rb[i], 0f);
                        break;
                    }
                case "drill_neon":
                    MeshObj(Torus(0.06f, 0.012f), root, new Vector3(0, 0.375f, 0), Vector3.zero, Vector3.one, acc, 0f, accEm);
                    break;
                case "drill_ice":
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90f + 30f;
                        MeshObj(Gem(0.035f, 0.07f), root, Quaternion.Euler(0, ang, 0) * new Vector3(0, 0.33f, 0.12f), new Vector3(25, ang, 0), Vector3.one, DB.Hex(0xe8fbff), 0.01f, DB.Hex(0x2a4a5a));
                    }
                    MeshObj(Gem(0.05f, 0.1f), root, new Vector3(-0.08f, 0.38f, 0.04f), new Vector3(0, 0, 20), Vector3.one, DB.Hex(0xbfe8ff), 0.01f, DB.Hex(0x2a4a5a));
                    break;
                case "drill_gold":
                    MeshObj(Gem(0.04f, 0.05f), root, new Vector3(0, 0.21f, 0.15f), new Vector3(90, 0, 0), new Vector3(1, 1, 0.6f), DB.Hex(0xff3a5a), 0.01f, DB.Hex(0x500a14));
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f;
                        MeshObj(Cone(0.025f, 0f, 0.06f, 6), root, Quaternion.Euler(0, ang, 0) * new Vector3(0, 0.36f, 0.12f), Vector3.zero, Vector3.one, DB.Hex(0xffc93c), 0.01f, DB.Hex(0x403010));
                    }
                    break;
                default: DrillX(id, root, bit, acc); break;
            }
        }

        // 나선 날: 축 둘레로 두 갈래 날개가 꼬여 내려감. 위(y=0)에서 아래(-len)로, 끝으로 갈수록 가늘어짐
        public static Mesh Helix(float len, float r0, float r1, float turns)
        {
            string key = "helix" + len + "_" + r0 + "_" + r1 + "_" + turns;
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            int n = 64;
            for (int f = 0; f < 2; f++)
            {
                int start = v.Count;
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n, a = k * turns * Mathf.PI * 2f + f * Mathf.PI;
                    float taper = Mathf.Lerp(1f, 0.35f, k);
                    float y = len * (1f - k);
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    float th = 0.012f; // 날 두께
                    v.Add(dir * r0 + Vector3.up * (y + th));
                    v.Add(dir * (r0 + (r1 - r0) * taper) + Vector3.up * (y + th * 0.4f));
                    v.Add(dir * (r0 + (r1 - r0) * taper) + Vector3.up * (y - th * 0.4f));
                    v.Add(dir * r0 + Vector3.up * (y - th));
                }
                for (int i = 0; i < n; i++)
                {
                    int a0 = start + i * 4, b0 = a0 + 4;
                    for (int e = 0; e < 4; e++)
                    {
                        int e1 = (e + 1) % 4;
                        t.AddRange(new[] { a0 + e, b0 + e, a0 + e1, a0 + e1, b0 + e, b0 + e1 });
                        t.AddRange(new[] { a0 + e, a0 + e1, b0 + e, a0 + e1, b0 + e1, b0 + e }); // 양면
                    }
                }
            }
            m = Finish(key, v, t);
            return m;
        }

        // ---------- 깃발 문장 ----------
        public static GameObject Emblem(string id, Transform parent, Vector3 pos, Quaternion rot, float size)
        {
            var it = Cos.Item(id);
            if (it == null || id == "flag_base") return null;
            var g = new GameObject("cos_emblem").transform;
            g.SetParent(parent, true);
            g.position = pos; g.rotation = rot;
            g.localScale = Vector3.one; // 부모 크기 영향 상쇄
            Vector3 ls = parent.lossyScale;
            g.localScale = new Vector3(size / Mathf.Max(0.001f, ls.x), size / Mathf.Max(0.001f, ls.y), size / Mathf.Max(0.001f, ls.z));
            Color a = it.c1, b = it.c2;
            switch (id)
            {
                case "flag_star": MeshObj(Star(5, 0.5f, 0.22f, 0.12f), g, Vector3.zero, Vector3.zero, Vector3.one, a, 0.02f); break;
                case "flag_heart": MeshObj(Heart(0.9f, 0.12f), g, Vector3.zero, Vector3.zero, Vector3.one, a, 0.02f); break;
                case "flag_bolt": MeshObj(Bolt(1f, 0.12f), g, Vector3.zero, Vector3.zero, Vector3.one, a, 0.02f); break;
                case "flag_gem": MeshObj(Gem(0.32f, 0.45f), g, Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 0.35f), a, 0.02f, a * 0.25f); break;
                case "flag_ore":
                    Toon.Prim(PrimitiveType.Sphere, g, new Vector3(-0.12f, -0.08f, 0), new Vector3(0.45f, 0.4f, 0.15f), b, 0f);
                    MeshObj(Gem(0.14f, 0.2f), g, new Vector3(0.05f, 0.08f, 0), Vector3.zero, new Vector3(1, 1, 0.5f), a, 0.02f);
                    MeshObj(Gem(0.1f, 0.15f), g, new Vector3(0.2f, -0.06f, 0), Vector3.zero, new Vector3(1, 1, 0.5f), a, 0.02f);
                    break;
                case "flag_crown":
                    {
                        Toon.Prim(PrimitiveType.Cube, g, new Vector3(0, -0.15f, 0), new Vector3(0.7f, 0.22f, 0.1f), a, 0f);
                        for (int i = -1; i <= 1; i++) MeshObj(Cone(0.12f, 0f, 0.3f, 4), g, new Vector3(i * 0.25f, -0.05f, 0), new Vector3(0, 45, 0), new Vector3(1, 1, 0.4f), a, 0.02f);
                        Toon.Prim(PrimitiveType.Sphere, g, new Vector3(0, -0.15f, 0.05f), Vector3.one * 0.1f, b, 0f);
                        break;
                    }
            }
            return g.gameObject;
        }

        // 종이비행기 (앞 = +Y)
        public static Mesh PaperPlane()
        {
            string key = "paperplane";
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            Vector3 nose = new Vector3(0, 1.5f, 0), wl = new Vector3(-1.1f, -1.1f, 0.15f), wr = new Vector3(1.1f, -1.1f, 0.15f), keel = new Vector3(0, -1.1f, -0.5f), mid = new Vector3(0, -1.1f, 0.05f);
            // 앞면/뒷면 정점을 따로 둬야 노멀이 서로 지워지지 않음 (안 그러면 검게 보임)
            var tri = new[] { nose, wl, mid, nose, mid, wr, nose, mid, keel };
            var v = new List<Vector3>(tri); v.AddRange(tri);
            var t = new List<int>();
            for (int i = 0; i < 9; i += 3) t.AddRange(new[] { i, i + 1, i + 2, 9 + i, 9 + i + 2, 9 + i + 1 });
            return Finish(key, v, t);
        }

        // ---------- 미사일 테마 모양 (앞 = +Y, 기본 미사일과 비슷한 크기) ----------
        public static bool Missile(string id, Transform g)
        {
            var it = Cos.Item(id);
            if (it == null || id == "trail_base") return false;
            Color a = it.c1, b = it.c2;
            var t = new GameObject("cos_missile").transform;
            t.SetParent(g, false);
            System.Action<Transform, Vector3, float> Eyes = (par, c, sc) =>
            {
                // 캐릭터들과 같은 눈: 흰자 + 갈색 눈동자 + 하이라이트 + 볼터치
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 e = c + new Vector3(s * 0.22f * sc, 0, 0);
                    Toon.Prim(PrimitiveType.Sphere, par, e, new Vector3(0.2f, 0.24f, 0.08f) * sc, Color.white, 0f);
                    Toon.Prim(PrimitiveType.Sphere, par, e + new Vector3(0, -0.01f, 0.03f) * sc, new Vector3(0.14f, 0.18f, 0.06f) * sc, DB.Hex(0x3a2416), 0f);
                    Toon.Prim(PrimitiveType.Sphere, par, e + new Vector3(0.03f, 0.04f, 0.06f) * sc, Vector3.one * 0.05f * sc, Color.white, 0f, Color.white * 0.6f);
                    Toon.Prim(PrimitiveType.Sphere, par, e + new Vector3(s * 0.1f, -0.16f, -0.01f) * sc, new Vector3(0.12f, 0.07f, 0.04f) * sc, DB.Hex(0xff9aaa), 0f);
                }
            };
            switch (id)
            {
                case "trail_duck":
                    {
                        var d = new GameObject("duck").transform; d.SetParent(t, false); d.localRotation = Quaternion.Euler(-90, 0, 0); d.localScale = Vector3.one * 1.2f;
                        Toon.Prim(PrimitiveType.Sphere, d, new Vector3(0, 0, -0.1f), new Vector3(1.5f, 1.1f, 1.9f), a, 0.04f);
                        for (int s = -1; s <= 1; s += 2) Toon.Prim(PrimitiveType.Sphere, d, new Vector3(s * 0.68f, 0.15f, -0.2f), new Vector3(0.35f, 0.55f, 1.0f), DB.Hex(0xffc020), 0.03f).transform.localRotation = Quaternion.Euler(-15, 0, s * -20f);
                        Toon.Prim(PrimitiveType.Sphere, d, new Vector3(0, 0.78f, 0.55f), Vector3.one * 1.0f, a, 0.04f);
                        Toon.Prim(PrimitiveType.Sphere, d, new Vector3(0, 0.66f, 1.1f), new Vector3(0.6f, 0.16f, 0.5f), b, 0.03f);
                        Toon.Prim(PrimitiveType.Sphere, d, new Vector3(0, 0.56f, 1.05f), new Vector3(0.5f, 0.12f, 0.4f), DB.Hex(0xe86a20), 0.02f);
                        var eyes = new GameObject("eyes").transform; eyes.SetParent(d, false); eyes.localPosition = new Vector3(0, 0.92f, 0.98f);
                        DotFace(eyes, Vector3.zero, 0.9f, false);
                        MeshObj(Cone(0.28f, 0f, 0.5f, 12), d, new Vector3(0, 0.3f, -0.95f), new Vector3(-55, 0, 0), Vector3.one, a);
                        Toon.Prim(PrimitiveType.Sphere, d, new Vector3(-0.25f, 0.4f, 0.25f), new Vector3(0.3f, 0.2f, 0.4f), DB.Hex(0xfff6c0), 0f, DB.Hex(0x605020));
                        break;
                    }
                case "trail_gift":
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, -0.1f, 0), new Vector3(1.5f, 1.4f, 1.5f), a, 0.05f);
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.65f, 0), new Vector3(1.68f, 0.32f, 1.68f), a, 0.05f); // 뚜껑
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.1f, 0), new Vector3(1.72f, 1.82f, 0.3f), b, 0f);
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.1f, 0), new Vector3(0.3f, 1.82f, 1.72f), b, 0f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MeshObj(Torus(0.28f, 0.09f), t, new Vector3(s * 0.3f, 1.05f, 0), new Vector3(90, s * 25f, 0), new Vector3(1f, 1f, 0.7f), b, 0.03f);
                        Toon.Prim(PrimitiveType.Cube, t, new Vector3(s * 0.22f, 0.9f, 0.3f), new Vector3(0.14f, 0.4f, 0.04f), b, 0f).transform.localRotation = Quaternion.Euler(30, 0, s * 25f);
                    }
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0.95f, 0), Vector3.one * 0.26f, b, 0.02f);
                    for (int i = 0; i < 6; i++) Toon.Prim(PrimitiveType.Sphere, t, new Vector3(U.R(-0.6f, 0.6f), U.R(-0.6f, 0.4f), 0.76f), Vector3.one * 0.14f, Color.white, 0f).transform.localScale = new Vector3(0.14f, 0.14f, 0.02f);
                    break;
                case "trail_jackpot":
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.2f, 0), new Vector3(1.7f, 1.8f, 1.7f), b, 0.05f);
                    for (int i = 0; i < 5; i++) Toon.Prim(PrimitiveType.Sphere, t, Quaternion.Euler(0, i * 72f, 0) * new Vector3(0, 0.45f, 0.42f), new Vector3(0.35f, 0.45f, 0.25f), b * 0.92f, 0.02f); // 주름
                    MeshObj(Cone(0.5f, 0.3f, 0.5f, 24), t, new Vector3(0, 0.55f, 0), Vector3.zero, Vector3.one, b);
                    MeshObj(Torus(0.34f, 0.08f), t, new Vector3(0, 0.75f, 0), Vector3.zero, Vector3.one, a, 0.02f, a * 0.3f);
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.36f, 0.62f, 0.12f), new Vector3(0.12f, 0.22f, 0.12f), a, 0.01f, a * 0.3f); // 매듭 끈
                    for (int i = 0; i < 4; i++) // 입구로 삐져나온 동전
                        Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(-0.15f + i * 0.1f, 1.05f + (i % 2) * 0.06f, -0.05f + (i % 3) * 0.05f), new Vector3(0.32f, 0.03f, 0.32f), a, 0.01f, a * 0.35f).transform.localRotation = Quaternion.Euler(70 - i * 25f, i * 40f, 0);
                    {
                        var coin = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, -0.15f, 0.86f), new Vector3(0.8f, 0.05f, 0.8f), a, 0.02f, a * 0.35f);
                        coin.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        MeshObj(Star(5, 0.22f, 0.1f, 0.05f), t, new Vector3(0, -0.15f, 0.92f), Vector3.zero, Vector3.one, DB.Hex(0xfff2a0), 0f, DB.Hex(0x605010));
                    }
                    break;
                case "trail_comet":
                    {
                        // 통통한 별 + 얼굴 (캐릭터 느낌)
                        var st = MeshObj(Star(5, 1.0f, 0.55f, 0.55f), t, Vector3.zero, Vector3.zero, Vector3.one, a, 0.03f, a * 0.45f);
                        var face = new GameObject("face").transform; face.SetParent(st.transform, false); face.localPosition = new Vector3(0, 0.05f, 0.28f);
                        DotFace(face, Vector3.zero, 0.95f, true);
                        break;
                    }
                case "trail_gem":
                    // 브릴리언트 컷: 테이블 + 크라운(8면) + 파빌리온
                    MeshObj(Facet(Cone(1.0f, 0.62f, 0.45f, 8)), t, new Vector3(0, 0.1f, 0), Vector3.zero, Vector3.one, a, 0.04f, a * 0.3f);
                    MeshObj(Facet(Cone(1.0f, 0f, 1.25f, 8)), t, new Vector3(0, 0.1f, 0), new Vector3(180, 22.5f, 0), Vector3.one, a * 0.85f, 0.04f, a * 0.25f);
                    MeshObj(Facet(Cone(0.62f, 0.62f, 0.02f, 8)), t, new Vector3(0, 0.55f, 0), Vector3.zero, Vector3.one, b, 0f, b * 0.35f);
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.35f, 0.4f, 0.5f), new Vector3(0.18f, 0.18f, 0.05f), Color.white, 0f, Color.white * 0.8f);
                    break;
                case "trail_balloon":
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0.2f, 0), new Vector3(1.5f, 1.8f, 1.5f), a, 0.04f);
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.35f, 0.7f, 0.5f), new Vector3(0.25f, 0.42f, 0.18f), b, 0f, b * 0.5f);
                    {
                        var face = new GameObject("face").transform; face.SetParent(t, false); face.localPosition = new Vector3(0, 0.15f, 0.72f);
                        DotFace(face, Vector3.zero, 1f, true);
                    }
                    MeshObj(Cone(0.05f, 0.2f, 0.25f, 12), t, new Vector3(0, -0.92f, 0), Vector3.zero, Vector3.one, a);
                    MeshObj(Torus(0.08f, 0.04f), t, new Vector3(0, -0.95f, 0), Vector3.zero, Vector3.one, a * 0.85f);
                    for (int i = 0; i < 3; i++) Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(Mathf.Sin(i * 1.8f) * 0.06f, -1.12f - i * 0.18f, 0), new Vector3(0.02f, 0.09f, 0.02f), Color.white, 0f);
                    break;
                case "trail_plane":
                    {
                        var pl = MeshObj(PaperPlane(), t, Vector3.zero, Vector3.zero, Vector3.one * 1.1f, a, 0.03f);
                        Toon.Prim(PrimitiveType.Cube, pl.transform, new Vector3(0, 0.2f, 0.06f), new Vector3(0.025f, 2.6f, 0.02f), DB.Hex(0xb8c4e8), 0f).transform.localRotation = Quaternion.identity;
                        break;
                    }
                case "trail_firework":
                    {
                        // 빨강 노랑 사선 줄무늬 몸통 + 빨간 뾰족 머리 + 뒤로 나무 막대 (제미나이 시트 기준)
                        Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.9f, 1.2f, 0.9f), b, 0.04f);
                        for (int i = 0; i < 5; i++) MeshObj(Torus(0.455f, 0.11f), t, new Vector3(0, -0.95f + i * 0.47f, 0), new Vector3(22f, 0, 0), Vector3.one, a, 0f);
                        MeshObj(Torus(0.47f, 0.06f), t, new Vector3(0, 1.18f, 0), Vector3.zero, Vector3.one, DB.Hex(0xfff0c8), 0f);
                        MeshObj(Cone(0.5f, 0f, 1.0f, 20), t, new Vector3(0, 1.2f, 0), Vector3.zero, Vector3.one, a, 0.03f);
                        Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.14f, 1.55f, 0.28f), new Vector3(0.12f, 0.2f, 0.06f), Color.white, 0f, Color.white * 0.4f);
                        Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0.18f, -2.1f, -0.1f), new Vector3(0.12f, 1.1f, 0.12f), DB.Hex(0xc8904a), 0.02f).transform.localRotation = Quaternion.Euler(-6, 0, 6);
                        Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, -1.32f, 0), new Vector3(0.95f, 0.1f, 0.95f), DB.Hex(0x8a5a3a), 0.02f);
                        var fuse = MeshObj(Cone(0.12f, 0f, 0.35f, 10), t, new Vector3(-0.2f, -1.45f, 0.15f), new Vector3(160, 0, 20), Vector3.one, DB.Hex(0xffe45c), 0f, DB.Hex(0xffa020));
                        var ff = CosFx.On(fuse); ff.pulse = 25f; ff.pulseAmp = 0.3f;
                        Sparkle(fuse.transform, 20f, DB.Hex(0xffe45c), 0.3f, 1.2f, DB.Hex(0xff8a3a));
                        break;
                    }
                default: MissileX(id, t, a, b); break;
            }
            MissileTier(t, it.Tier, a, b);
            return true;
        }

        // ---------- 종족 스킨: 모델 색을 바꿈 (눈/하이라이트 같은 흑백은 그대로) ----------
        class Mem : MonoBehaviour { public Renderer[] rs; public Material[][] orig; }

        public static void Skin(Transform body, string skin)
        {
            var mem = body.GetComponent<Mem>();
            if (mem == null)
            {
                var list = new List<Renderer>();
                foreach (var r in body.GetComponentsInChildren<Renderer>(true)) if (!IsCos(r.transform, body)) list.Add(r);
                mem = body.gameObject.AddComponent<Mem>();
                mem.rs = list.ToArray();
                mem.orig = new Material[mem.rs.Length][];
                for (int i = 0; i < mem.rs.Length; i++) mem.orig[i] = mem.rs[i].sharedMaterials;
            }
            for (int i = 0; i < mem.rs.Length; i++)
            {
                var r = mem.rs[i];
                if (r == null) continue;
                var src = mem.orig[i];
                if (skin == "skin_base") { r.sharedMaterials = src; continue; }
                var ms = new Material[src.Length];
                for (int k = 0; k < src.Length; k++)
                {
                    var m = src[k];
                    if (m == null || !m.HasProperty("_Color")) { ms[k] = m; continue; }
                    Color c = m.GetColor("_Color");
                    Color e = m.HasProperty("_Emission") ? m.GetColor("_Emission") : Color.black;
                    float ol = m.HasProperty("_Outline") ? m.GetFloat("_Outline") : 0f;
                    float h, s, v; Color.RGBToHSV(c, out h, out s, out v);
                    if (s < 0.12f && (v < 0.25f || v > 0.9f)) { ms[k] = m; continue; } // 눈, 흰자, 하이라이트
                    if (skin == "skin_pastel") { c = Color.Lerp(c, new Color(1f, 0.86f, 0.95f), 0.55f); e = new Color(0.08f, 0.05f, 0.08f); } // 연분홍 쪽으로 확 밝게 (예전 0.45 흰색은 티가 잘 안 났음)
                    else if (skin == "skin_gold")
                    {
                        float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                        c = new Color(1f, 0.78f, 0.25f) * Mathf.Clamp(0.55f + lum * 0.7f, 0.5f, 1.15f);
                        e = new Color(0.25f, 0.17f, 0.02f);
                    }
                    else if (SkinMat2(skin, ref c, ref e, ref ol)) { }
                    c.a = 1f;
                    ms[k] = OutlineTint(skin, Toon.Mat(c, ol, e));
                }
                r.sharedMaterials = ms;
            }
        }

        // 2차 스킨 6종 (제미나이 그림 cosmetics/ref2/skins2_gemini_ref.png, 2026-12-14)
        // 밝기(lum)를 살려서 원래 모양의 명암·무늬는 그대로 보이게 색만 바꿈
        static bool SkinMat2(string skin, ref Color c, ref Color e, ref float ol)
        {
            float lum = Mathf.Clamp01(c.r * 0.3f + c.g * 0.59f + c.b * 0.11f);
            switch (skin)
            {
                case "skin_glass": // 유리/젤리: 연하늘 + 안에서 은은한 빛
                    c = Color.Lerp(new Color(0.62f, 0.9f, 0.95f), new Color(0.92f, 1f, 0.9f), lum);
                    e = new Color(0.12f, 0.2f, 0.18f);
                    return true;
                case "skin_candy": // 솜사탕: 밝은 곳 분홍, 어두운 곳 하늘
                    c = Color.Lerp(new Color(0.66f, 0.8f, 1f), new Color(1f, 0.74f, 0.88f), Mathf.Pow(lum, 0.8f));
                    e = new Color(0.1f, 0.06f, 0.1f);
                    ol *= 0.7f;
                    return true;
                case "skin_chrome": // 크롬 금속: 회색 + 살짝 푸른 반사
                    c = new Color(0.72f, 0.75f, 0.8f) * Mathf.Clamp(0.65f + lum * 0.6f, 0.6f, 1.2f);
                    e = new Color(0.08f, 0.09f, 0.11f);
                    return true;
                case "skin_neon": // 네온: 어두운 몸 + 하늘색 외곽선 (OutlineTint)
                    c = new Color(0.1f, 0.11f, 0.15f) * Mathf.Clamp(0.8f + lum * 0.5f, 0.8f, 1.3f);
                    e = new Color(0.01f, 0.04f, 0.05f);
                    ol = Mathf.Max(ol, 0.02f) * 1.4f;
                    return true;
                case "skin_marble": // 하얀 대리석 + 금빛 외곽선 (OutlineTint)
                    c = new Color(0.95f, 0.94f, 0.92f) * Mathf.Clamp(0.85f + lum * 0.2f, 0.85f, 1.05f);
                    e = new Color(0.08f, 0.07f, 0.04f);
                    return true;
                case "skin_galaxy": // 은하: 짙은 보라 + 별 (SkinFx2)
                    c = Color.Lerp(new Color(0.18f, 0.12f, 0.38f), new Color(0.42f, 0.28f, 0.7f), lum);
                    e = new Color(0.06f, 0.03f, 0.12f);
                    return true;
            }
            return false;
        }

        // 외곽선 색 바꾸기 (네온 = 하늘색, 대리석 = 금색, 유리 = 연하늘). 재질마다 한 번만 만들어 둠
        static readonly Dictionary<Material, Dictionary<string, Material>> olTint = new Dictionary<Material, Dictionary<string, Material>>();
        static Material OutlineTint(string skin, Material m)
        {
            Color oc;
            if (skin == "skin_neon") oc = new Color(0.35f, 1f, 1f);
            else if (skin == "skin_marble") oc = new Color(0.85f, 0.65f, 0.2f);
            else if (skin == "skin_glass") oc = new Color(0.45f, 0.75f, 0.85f);
            else return m;
            if (m == null || !m.HasProperty("_OutlineColor")) return m;
            Dictionary<string, Material> per;
            if (!olTint.TryGetValue(m, out per)) { per = new Dictionary<string, Material>(); olTint[m] = per; }
            Material t;
            if (per.TryGetValue(skin, out t) && t != null) return t;
            t = new Material(m) { name = m.name + "_" + skin };
            t.SetColor("_OutlineColor", oc);
            per[skin] = t;
            return t;
        }

        // 은하 스킨: 몸 표면에 반짝이는 작은 별 (cos_ 이름이라 다시 입힐 때 지워짐)
        static void SkinFx2(Transform body, string skin)
        {
            if (skin != "skin_galaxy") return;
            var mem = body.GetComponent<Mem>();
            if (mem == null || mem.rs.Length == 0) return;
            Bounds b = new Bounds(); bool has = false;
            foreach (var r in mem.rs)
            {
                if (r == null) continue;
                var lb = new Bounds(body.InverseTransformPoint(r.bounds.min), Vector3.zero);
                lb.Encapsulate(body.InverseTransformPoint(r.bounds.max));
                if (!has) { b = lb; has = true; } else b.Encapsulate(lb);
            }
            if (!has) return;
            var root = new GameObject("cos_skinfx").transform;
            root.SetParent(body, false);
            var rnd = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                // 타원체 표면에 흩뿌림 (아래 바닥 쪽은 뺌)
                float th = (float)rnd.NextDouble() * Mathf.PI * 2f, ph = Mathf.Acos(Mathf.Lerp(-0.6f, 0.95f, (float)rnd.NextDouble()));
                Vector3 d = new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th));
                Vector3 p = b.center + Vector3.Scale(d, b.extents * 0.98f);
                bool white = i % 3 == 0;
                var s = Toon.Prim(PrimitiveType.Sphere, root, p, Vector3.one * (white ? 0.045f : 0.03f), white ? Color.white : new Color(1f, 0.92f, 0.55f), 0f, white ? Color.white * 0.9f : new Color(1f, 0.85f, 0.4f) * 0.8f);
                var fx = CosFx.On(s.transform); fx.pulse = 3f + i % 4; fx.pulseAmp = 0.6f; fx.phase = i * 0.9f;
            }
        }

        static bool IsCos(Transform t, Transform stop)
        {
            for (var x = t; x != null && x != stop; x = x.parent) if (x.name.StartsWith("cos_")) return true;
            return false;
        }

        // ---------- 몸에 겉모습 입히기 ----------
        public static void Dress(CharVisual vis, CosLook L)
        {
            if (vis == null || vis.body == null) return;
            for (int i = vis.body.childCount - 1; i >= 0; i--)
            {
                var c = vis.body.GetChild(i);
                if (c.name.StartsWith("cos_")) Object.Destroy(c.gameObject);
            }
            Skin(vis.body, L.skin);
            SkinFx2(vis.body, L.skin);
            Hat(L.hat, vis.body, vis.race);
            Face(L.face, vis.body, vis.race);
        }

        // ---------- 춤 (몸통 움직임만 덮어씀) ----------
        public static void Emote(CharVisual vis, string id, float t)
        {
            if (vis == null || t < 0f) return;
            Vector3 pivot = Vector3.up * 0.75f;
            Quaternion R = Quaternion.identity;
            float y = 0f, sq = 1f, z = 0f;
            switch (id)
            {
                case "emote_spin":
                    R = Quaternion.Euler(0f, t * 540f, 0f);
                    y = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.25f;
                    break;
                case "emote_wiggle":
                    R = Quaternion.Euler(0f, Mathf.Sin(t * 5f) * 25f, Mathf.Sin(t * 10f) * 22f);
                    y = Mathf.Abs(Mathf.Sin(t * 10f)) * 0.12f;
                    break;
                case "emote_squash":
                    sq = 1f + Mathf.Sin(t * 8f) * 0.32f;
                    y = Mathf.Max(0f, Mathf.Sin(t * 8f)) * 0.15f;
                    break;
                case "emote_flip":
                    {
                        float p = Mathf.Repeat(t, 1.3f) / 1.3f;
                        if (p < 0.6f)
                        {
                            float k = p / 0.6f;
                            y = Mathf.Sin(k * Mathf.PI) * 1.6f;
                            R = Quaternion.Euler(-360f * Mathf.SmoothStep(0f, 1f, k), 0f, 0f);
                        }
                        else sq = 1f - Mathf.Sin((p - 0.6f) / 0.4f * Mathf.PI) * 0.2f;
                        break;
                    }
                case "emote_float":
                    y = 0.5f + Mathf.Sin(t * 2.4f) * 0.2f;
                    R = Quaternion.Euler(0f, t * 90f, Mathf.Sin(t * 2.4f) * 8f);
                    break;
                case "emote_bow":
                    {
                        float p = Mathf.Repeat(t, 1.6f) / 1.6f;
                        float k = p < 0.3f ? Mathf.SmoothStep(0f, 1f, p / 0.3f) : p < 0.6f ? 1f : Mathf.SmoothStep(1f, 0f, (p - 0.6f) / 0.3f);
                        R = Quaternion.Euler(45f * k, 0f, 0f);
                        break;
                    }
                case "emote_dizzy":
                    R = Quaternion.Euler(Mathf.Sin(t * 3f) * 14f, Mathf.Sin(t * 1.3f) * 30f, Mathf.Cos(t * 3f) * 14f);
                    z = Mathf.Sin(t * 1.5f) * 0.15f;
                    break;
                case "emote_moon":
                    {
                        float p = Mathf.Repeat(t, 1.2f) / 1.2f;
                        z = -p * 0.9f + 0.45f;
                        R = Quaternion.Euler(-8f, 0f, Mathf.Sin(t * 10.5f) * 6f);
                        y = Mathf.Abs(Mathf.Sin(t * 10.5f)) * 0.06f;
                        break;
                    }
                case "emote_rocket":
                    {
                        float p = Mathf.Repeat(t, 2.2f) / 2.2f;
                        y = RocketY(t);
                        if (p < 0.15f) sq = 1f - Mathf.Sin(p / 0.15f * Mathf.PI) * 0.25f;
                        else if (p > 0.85f) sq = 1f - Mathf.Sin((p - 0.85f) / 0.15f * Mathf.PI) * 0.3f;
                        if (p > 0.15f && p < 0.85f) R = Quaternion.Euler(0f, (p - 0.15f) / 0.7f * 720f, 0f);
                        break;
                    }
                case "emote_rain":
                    y = Mathf.Abs(Mathf.Sin(t * 6f)) * 0.3f;
                    R = Quaternion.Euler(0f, Mathf.Sin(t * 3f) * 20f, Mathf.Sin(t * 6f) * 10f);
                    break;
                case "emote_nova":
                    {
                        float p = Mathf.Repeat(t, 2.5f) / 2.5f;
                        if (p < 0.5f)
                        {
                            float k = p / 0.5f;
                            sq = 1f - k * 0.22f;
                            R = Quaternion.Euler(Random.Range(-4f, 4f) * k, Random.Range(-6f, 6f) * k, Random.Range(-4f, 4f) * k);
                        }
                        else
                        {
                            float k = (p - 0.5f) / 0.5f;
                            sq = 1f + Mathf.Max(0f, 0.35f - k * 1.2f);
                            y = Mathf.Sin(Mathf.Min(1f, k * 1.4f) * Mathf.PI) * 0.9f;
                            R = Quaternion.Euler(0f, k * 360f, 0f);
                        }
                        break;
                    }
                case "emote_pogo":
                    {
                        float p = Mathf.Repeat(t * 2.4f, 1f), side = Mathf.Repeat(t * 1.2f, 1f) < 0.5f ? 1f : -1f;
                        y = Mathf.Sin(p * Mathf.PI) * 0.45f;
                        R = Quaternion.Euler(0f, 0f, side * 14f * Mathf.Sin(p * Mathf.PI));
                        sq = p < 0.12f ? 0.82f : 1f;
                        break;
                    }
                case "emote_shy":
                    R = Quaternion.Euler(10f, Mathf.Sin(t * 3f) * 35f, Mathf.Sin(t * 3f) * 8f);
                    sq = 0.92f + Mathf.Sin(t * 6f) * 0.03f;
                    break;
                case "emote_jelly":
                    {
                        float w = Mathf.Sin(t * 14f) * Mathf.Lerp(0.3f, 0.08f, Mathf.Repeat(t, 1.4f) / 1.4f);
                        sq = 1f + w;
                        R = Quaternion.Euler(Mathf.Sin(t * 7f) * 6f, 0f, Mathf.Cos(t * 7f) * 6f);
                        break;
                    }
                case "emote_headbang":
                    R = Quaternion.Euler(Mathf.Sin(t * 12f) * 28f, 0f, 0f);
                    y = Mathf.Abs(Mathf.Sin(t * 12f)) * 0.08f;
                    break;
                case "emote_ballet":
                    {
                        float p = Mathf.Repeat(t, 2f) / 2f;
                        float k = Mathf.Sin(p * Mathf.PI);
                        sq = 1f + k * 0.28f;
                        y = k * 0.25f;
                        R = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 1f, p) * 720f, Mathf.Sin(t * 3f) * 5f);
                        break;
                    }
                case "emote_roll":
                    {
                        float ag = t * 2.2f;
                        z = Mathf.Sin(ag) * 0.6f;
                        float x = (Mathf.Cos(ag) - 1f) * 0.6f;
                        R = Quaternion.Euler(0f, -ag * Mathf.Rad2Deg, 0f) * Quaternion.Euler(t * 300f, 0f, 0f);
                        y = Mathf.Abs(Mathf.Sin(t * 4.4f)) * 0.05f;
                        vis.body.localScale = Vector3.one;
                        vis.body.localRotation = R;
                        vis.body.localPosition = new Vector3(x, y, z) + pivot - R * pivot;
                        return;
                    }
                case "emote_coins":
                    {
                        float p = Mathf.Repeat(t * 2f, 1f);
                        R = Quaternion.Euler(0f, Mathf.Sin(t * 4f) * 30f, Mathf.Sin(t * 8f) * 14f);
                        y = Mathf.Sin(p * Mathf.PI) * 0.35f;
                        sq = p < 0.1f ? 0.85f : 1f;
                        break;
                    }
                case "emote_tornado":
                    {
                        float p = Mathf.Repeat(t, 3f) / 3f;
                        float spd = p < 0.7f ? Mathf.Lerp(200f, 1500f, p / 0.7f) : Mathf.Lerp(1500f, 0f, (p - 0.7f) / 0.3f);
                        R = Quaternion.Euler(0f, t * spd, 0f);
                        sq = 1f + (p < 0.7f ? p / 0.7f * 0.25f : 0f);
                        y = p < 0.7f ? p / 0.7f * 0.6f : Mathf.Lerp(0.6f, 0f, (p - 0.7f) / 0.3f);
                        break;
                    }
                default: // 방방
                    {
                        float p = Mathf.Repeat(t * 1.6f, 1f);
                        y = Mathf.Sin(p * Mathf.PI) * 0.9f;
                        sq = p < 0.1f ? 0.8f : 1f + Mathf.Sin(p * Mathf.PI) * 0.12f;
                        break;
                    }
            }
            float inv = 1f / Mathf.Sqrt(sq);
            vis.body.localScale = new Vector3(inv, sq, inv);
            vis.body.localRotation = R;
            vis.body.localPosition = Vector3.up * y + Vector3.forward * z + pivot - R * pivot;
        }

        // 로켓 점프 높이 (춤과 불꽃 위치가 같이 씀)
        public static float RocketY(float t)
        {
            float p = Mathf.Repeat(t, 2.2f) / 2.2f;
            if (p < 0.15f || p > 0.85f) return 0f;
            float k = (p - 0.15f) / 0.7f;
            return Mathf.Sin(k * Mathf.PI) * 4f;
        }

        // 모자 장식 통통 (더듬이 공, 천사 고리)
        public static void Bob(CharVisual vis, float t)
        {
            if (vis == null || vis.body == null) return;
            foreach (Transform c in vis.body)
            {
                if (c.name != "cos_hat") continue;
                foreach (Transform b in c)
                    if (b.name == "bob")
                    {
                        var lp = b.localPosition;
                        lp.y = (lp.x == 0f ? 0.32f : 0.4f) + Mathf.Sin(t * 4f + lp.x * 5f) * 0.035f;
                        b.localPosition = lp;
                    }
            }
        }
    }
}
