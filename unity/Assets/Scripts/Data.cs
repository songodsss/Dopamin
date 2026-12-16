using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 숫자 조절은 여기서
    public static class Cfg
    {
        // 시간제한 없음: 기지 체력 0 = 탈락, 마지막까지 기지가 남은 사람이 승리
        public static int BaseHP { get { return Rules.HP; } } // 방 규칙 (Rules.cs): 100/200/300, 기본 200
        public static int StartCoins { get { return Rules.StartCoins; } } // 방 규칙: 500/2000/5000, 기본 500
        public const int BagCap = 32; // 가방 뽑기(큰 가방 +8)를 없애고 기본칸을 늘림 (유저 결정 2026-12-07)

        // 산소 (초당)
        public const float O2Village = 0.45f;
        public const float O2Waste = 1.5f;
        public const float O2Run = 1.0f;
        public const float O2Charge = 30f;
        public const float O2Penalty = 15f; // 바닥나면 기지로 텔레포트 + 이 시간(초) 동안 못 움직임

        public static int MissileCost { get { return Rules.Price(1500); } } // 방 규칙 미사일 값 ×0.7/×1/×1.5.   // 유저 결정 2026-12-07 (900 → 1500)
        public const int MissileDmg = 10;      // 기지 체력 200 → 20방
        public static int BigMissileCost { get { return Rules.Price(5000); } } // 방 규칙 미사일 값 적용. // 큰 미사일 (유저 결정 2026-12-07). 같은 쿨타임 공유
        public const int BigMissileMul = 3;     // 큰 미사일 피해 = 보통 × 3 (-30)
        public const float MissileCool = 20f;  // 한 사람이 다시 쏘려면 기다리는 시간(초). 40초는 너무 길다고 해서 20초 (2026-12-07). 미사일값(1500)이 커서 보통은 돈이 먼저 막힘
        // 기지 수리는 없앰 (유저 결정 2026-12-07: 수리 때문에 판이 안 끝남). 깎인 체력은 돌아오지 않음
        // 오래 끌지 않게: 시간이 지나면 미사일이 세짐
        public const float Overheat1 = 900f;   // 15분부터 ×2
        public const float Overheat2 = 1500f;  // 25분부터 ×3
        public static int Dmg(float t) { return MissileDmg * (t >= Overheat2 ? 3 : t >= Overheat1 ? 2 : 1); }
        public const int ScannerCost = 400;
        public const float SpotCooldown = 40f;

        public const float WorldR = 190f;
        public const float VillageR = 52f;

        public const int ScoreHpMul = 20; // 점수 = 코인 + 기지 체력 × 20 (임시)
    }

    public class OreDef
    {
        public string id, name;
        public Color col;
        public int basePrice;
        public OreDef(string id, string name, uint col, int basePrice)
        {
            this.id = id; this.name = name; this.col = DB.Hex(col); this.basePrice = basePrice;
        }
    }

    public class RaceDef
    {
        public string id, name, abil, desc, tag, tip;
        public Color col;
        public RaceDef(string id, string name, uint col, string abil, string desc, string tag, string tip)
        {
            this.id = id; this.name = name; this.col = DB.Hex(col); this.abil = abil; this.desc = desc; this.tag = tag; this.tip = tip;
        }
    }

    // 종족 능력 숫자 (밸런스는 여기서만 조절)
    public static class Abil
    {
        public const float PickTime = 20f;         // 종족 선택 시간(초). 안 고르면 남은 종족 중 자동
        public const float PickEndWait = 3f;       // 모두 고르면 이만큼 뒤 시작 (바꿀 시간)

        public const float RockRare = 0.04f;       // 바위: 슬롯마다 별빛석 덤 확률 (6% → 4%, 유저 "너무 높음" + 시뮬 2026-12-08)
        // 젤리: 2026-12-08 유저 선택으로 "말랑 기지"(미사일 피해 감소)로 바뀜. 옛 가방 +50%·느려짐은 없앰
        public const float JellyBag = 1f;          // 젤리: 가방 배수 (보통과 같음)
        public const float JellySlowMax = 0f;      // 젤리: (옛) 가방 가득일 때 느려지는 정도 — 0 = 안 느려짐
        public const float JellyBaseDmg = 0.9f;    // 젤리: 내 기지가 받는 미사일 피해 배수 (-10%. -20%는 시뮬 승률 31%로 너무 셈)
        public const float ShellPressure = 0.5f;   // 소라: 판 뒤 시세 하락 배수
        public const float ShellShop = 0.8f;       // 소라: 상인 가게 물건값 배수 (20% 할인, 2026-12-08)
        public const float FluffJump = 16f;        // 솜털: 점프 힘 (보통 11)
        public const float FluffGlideFall = 3.5f;  // 솜털: 활공 중 최대 낙하 속도
        public const float FluffGlideSpeed = 1.15f;// 솜털: 활공 중 이동 속도 배수
        public const float CactusO2 = 0.5f;        // 선인장: 산소 닳는 배수 (옛 1/3은 마을에서 산소를 거의 안 씀)
        public const float FlameRun = 1f;          // 불꽃: (옛) 달리기 속도 배수 — 2026-12-08 불붙은 미사일로 바뀌며 없앰
        public const float FlameRunO2 = 1f;        // 불꽃: (옛) 달리기 추가 산소 배수
        public const float FlameMissile = 0.2f;    // 불꽃: 내 미사일 피해 +20% (보통 -10 → -12, 시뮬 2026-12-08)
        public const float FluffReroll = 0.5f;     // 솜털: 슬롯 꽝(셋 다 다름)이면 이 확률로 한 번 더 (시뮬 2026-12-08)
        public const float PlanetMeteorR = 80f;    // 행성: 유성 착지점이 이 거리 안이면 끌어옴 (2026-12-08, 유저 선택)
        public const float PlanetBend = 0.5f;      // 행성: 착지점이 행성족 쪽으로 휘는 비율
        public const float PlanetR = 14f;          // 행성: 끌어당기는 거리 (10 → 14, 2026-12-08)
        public const float OwlRadar = 90f;         // 부엉이: 미니맵에 황무지 광석 보이는 거리
        public const int OwlNodeMul = 2;           // 부엉이: 황무지 광석 덩이를 캐면 이만큼 나옴 (보통 1, 2026-12-08)
        public const float StarEnhance = 0.05f;    // 별: 연구소 강화 성공률 +5%p (2026-12-08)
        public const float StarPity = 0.05f;       // 별: 강화 실패할 때마다 오르는 확률 추가 (보통 +5%p → 별 +10%p, 유저 2026-12-08)
        public const float GhostSpeed = 1.2f;      // 유령: 속도 배수 (옛 1.3)
        public const float GhostBag = 0.75f;       // 유령: 가방 배수
    }

    public static class DB
    {
        public static Color Hex(uint h)
        {
            return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1f);
        }

        public static readonly OreDef[] Ores =
        {
            new OreDef("cu", L.T("구리"), 0xe08a4a, 50),
            new OreDef("ag", L.T("은"), 0xa4adbb, 110),
            new OreDef("au", L.T("금"), 0xffcf3a, 240),
            new OreDef("sap", L.T("사파이어"), 0x3a6bff, 360),
            new OreDef("eme", L.T("에메랄드"), 0x2ee07a, 480),
            new OreDef("dia", L.T("다이아"), 0xe6fbff, 750),
            new OreDef("rare", L.T("별빛석"), 0xff8cf0, 900),
            new OreDef("met", L.T("운석"), 0xff5a2a, 300),
            new OreDef("stone", L.T("돌멩이"), 0x9a9088, 20),
        };

        public static readonly string[] SlotSyms = { "cu", "ag", "au", "sap", "eme", "dia" };

        // 12종족. 밸런스 기준: 기본 수입(슬롯 1회 평균 약 190코인, 분당 약 2,900코인) 대비 +10~15% 정도의 값어치,
        // 대신 각자 잘하는 플레이 방식이 다름. 숫자는 Abil 에서 조절
        public static readonly RaceDef[] Races =
        {
            new RaceDef("rock", L.T("바위족"), 0x8f8478, L.T("광맥 감각"), L.T("슬롯 돌릴 때 4% 확률로 별빛석(900) 1개 덤"), L.T("광산"), L.T("광산에 붙어서 슬롯을 많이 돌릴수록 이득")),
            new RaceDef("jelly", L.T("젤리족"), 0x6ee36a, L.T("말랑 기지"), L.T("내 기지가 말랑해서 미사일을 맞으면 출렁 튕기며 피해 10% 감소 (-10 → -9)"), L.T("생존"), L.T("남보다 오래 버팀. 마지막 생존자 싸움에 강함")),
            new RaceDef("robot", L.T("기계족"), 0xff9a3c, L.T("시세 분석"), L.T("다음 시세가 오를지 내릴지 화살표로 보임 + 시세 폭등이 끝나자마자 다음 폭등 광석을 앎 (나만 봄)"), L.T("시세"), L.T("팔 타이밍을 알고, 그 정보를 다른 사람에게 팔 수도 있음")),
            new RaceDef("shroom", L.T("버섯족"), 0xe8505b, L.T("포자 감지"), L.T("유성이 떨어지기 시작할 때 착지 지점이 지도에 바로 보임 + 파편 위치 보임(스캐너 없이)"), L.T("유성"), L.T("유성 경쟁에서 몇 초 먼저 출발")),
            new RaceDef("shell", L.T("소라족"), 0xff8fa3, L.T("흥정"), L.T("상인 가게 물건 전부 20% 할인 (방어막 3000 → 2400) + 내가 판 뒤 시세가 절반만 떨어짐"), L.T("상점"), L.T("지정 미사일·방어막을 남보다 싸게, 같은 광석을 나눠 팔아도 값이 잘 안 떨어짐")),
            new RaceDef("fluff", L.T("솜털족"), 0xffd76a, L.T("솜털 행운"), L.T("슬롯이 꽝(셋 다 다름)이면 50% 확률로 솜털이 날려서 한 번 더 돌림 + 높이 뛰고 점프 키 꾹 누르면 활공"), L.T("슬롯"), L.T("꽝이 잘 안 나와서 슬롯 수입이 꾸준함")),
            new RaceDef("star", L.T("별족"), 0xffc93c, L.T("별의 행운"), L.T("연구원 뽑기에서 좋은 게 더 잘 나옴 (전설 5% → 12%) + 연구소 강화 성공률 +5%p, 실패하면 다음 확률이 두 배로 오름(+10%p)"), L.T("뽑기"), L.T("코인을 뽑기·강화에 쓸수록 이득")),
            new RaceDef("cactus", L.T("선인장족"), 0x5cb85c, L.T("산소 저장"), L.T("산소가 절반 속도로 닳음. 기지에 덜 돌아가고 황무지 멀리 탐사"), L.T("탐사"), L.T("황무지 깊은 곳(좋은 광석)까지 오래 머무름")),
            new RaceDef("flame", L.T("불꽃족"), 0xff7a2e, L.T("불붙은 미사일"), L.T("내가 쏜 미사일 피해 +20% (-10 → -12). 달리면 불길 자국이 남고, 밟은 사람은 누구나 잠깐 빨라짐"), L.T("공격"), L.T("미사일 싸움에 강함. 남보다 적은 발로 기지를 부숨")),
            new RaceDef("planet", L.T("행성족"), 0x5b7cfa, L.T("중력 끌기"), L.T("유성이 떨어질 때 착지점 80m 안에 있으면 유성이 내 쪽으로 절반 휘어 옴 + 주변 14m의 작은 유성 파편과 황무지 광석이 나에게 끌려옴 (큰 덩이는 안 끌림)"), L.T("유성"), L.T("유성 싸움에서 작은 파편을 쓸어 담음")),
            new RaceDef("owl", L.T("부엉이족"), 0xa0714f, L.T("밤눈"), L.T("황무지 시야가 훨씬 넓고, 주변 90m의 황무지 광석이 미니맵에 보임 + 황무지 광석을 캐면 2개"), L.T("탐사"), L.T("황무지에서 광석을 남보다 빨리 찾고 두 배로 캠")),
            new RaceDef("ghost", L.T("유령족"), 0xb9a6ff, L.T("유령 걸음"), L.T("항상 20% 빠름. 대신 가방 18칸(-25%)"), L.T("이동"), L.T("유성·탐사지점에 제일 먼저 도착. 자주 팔러 가야 함")),
        };

        static Dictionary<string, OreDef> oreMap;
        public static OreDef Ore(string id)
        {
            if (oreMap == null)
            {
                oreMap = new Dictionary<string, OreDef>();
                foreach (var o in Ores) oreMap[o.id] = o;
            }
            return oreMap[id];
        }

        public static RaceDef Race(string id)
        {
            foreach (var r in Races) if (r.id == id) return r;
            return Races[0];
        }
    }

    public static class U
    {
        public static float R(float a, float b) { return Random.Range(a, b); }
        public static int RI(int a, int b) { return Random.Range(a, b + 1); }
        public static T Pick<T>(IList<T> l) { return l[Random.Range(0, l.Count)]; }
        public static bool Chance(float p) { return Random.value < p; }

        public static float Sstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static string WPick(Dictionary<string, float> w)
        {
            float s = 0f;
            foreach (var kv in w) s += Mathf.Max(0f, kv.Value);
            float r = Random.value * s;
            string last = null;
            foreach (var kv in w)
            {
                last = kv.Key;
                r -= Mathf.Max(0f, kv.Value);
                if (r <= 0f) return kv.Key;
            }
            return last;
        }

        public static void Shuffle<T>(IList<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T t = l[i]; l[i] = l[j]; l[j] = t;
            }
        }

        // ---------- 지형 (웹 버전과 같은 공식) ----------
        public static float Hills(float x, float z)
        {
            return 5.5f * Mathf.Sin(x * 0.018f + 1.3f) * Mathf.Cos(z * 0.015f + 0.4f)
                 + 3.2f * Mathf.Sin(x * 0.043f + z * 0.037f)
                 + 1.8f * Mathf.Sin(z * 0.081f - x * 0.029f + 2f)
                 + 0.7f * Mathf.Sin(x * 0.15f + z * 0.12f);
        }

        public static float H(float x, float z) { return Land.H(x, z); } // 공식은 Land.cs

        public static bool IsWaste(float x, float z) { return Mathf.Sqrt(x * x + z * z) > Cfg.VillageR + 6f; }

        public static float DistXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static Vector3 OnGround(float x, float z, float up = 0f) { return new Vector3(x, H(x, z) + up, z); }
    }
}
