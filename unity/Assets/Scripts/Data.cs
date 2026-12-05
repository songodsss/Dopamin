using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 숫자 조절은 여기서
    public static class Cfg
    {
        // 시간제한 없음: 기지 체력 0 = 탈락, 마지막까지 기지가 남은 사람이 승리
        public const int BaseHP = 200;
        public const int StartCoins = 500;
        public const int BagCap = 24;

        // 산소 (초당)
        public const float O2Village = 0.45f;
        public const float O2Waste = 1.5f;
        public const float O2Run = 1.0f;
        public const float O2Charge = 30f;
        public const float O2Penalty = 15f; // 바닥나면 기지로 텔레포트 + 이 시간(초) 동안 못 움직임

        public const int MissileCost = 900;
        public const int MissileDmg = 10;      // 기지 체력 200 → 20방
        public const float MissileCool = 40f;  // 한 사람이 다시 쏘려면 기다리는 시간(초)
        public const int RepairCost = 600;     // 내 기지에서 수리
        public const int RepairHP = 10;
        public const float RepairCool = 30f;
        // 수리로 무한히 버티지 않게: 시간이 지나면 미사일이 세짐
        public const float Overheat1 = 900f;   // 15분부터 ×2
        public const float Overheat2 = 1500f;  // 25분부터 ×3
        public static int Dmg(float t) { return MissileDmg * (t >= Overheat2 ? 3 : t >= Overheat1 ? 2 : 1); }
        public const int GachaCost = 300;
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
        public string id, name, abil, desc;
        public Color col;
        public RaceDef(string id, string name, uint col, string abil, string desc)
        {
            this.id = id; this.name = name; this.col = DB.Hex(col); this.abil = abil; this.desc = desc;
        }
    }

    public static class DB
    {
        public static Color Hex(uint h)
        {
            return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1f);
        }

        public static readonly OreDef[] Ores =
        {
            new OreDef("cu", "구리", 0xe08a4a, 50),
            new OreDef("ag", "은", 0xa4adbb, 110),
            new OreDef("au", "금", 0xffcf3a, 240),
            new OreDef("sap", "사파이어", 0x3a6bff, 360),
            new OreDef("eme", "에메랄드", 0x2ee07a, 480),
            new OreDef("dia", "다이아", 0xe6fbff, 750),
            new OreDef("rare", "별빛석", 0xff8cf0, 900),
            new OreDef("met", "운석", 0xff5a2a, 300),
            new OreDef("stone", "돌멩이", 0x9a9088, 20),
        };

        public static readonly string[] SlotSyms = { "cu", "ag", "au", "sap", "eme", "dia" };

        public static readonly RaceDef[] Races =
        {
            new RaceDef("rock", "바위족", 0x8f8478, "광맥 감각", "슬롯 돌릴 때 가끔 희귀 광석(별빛석)이 덤으로 나옴"),
            new RaceDef("jelly", "젤리족", 0x6ee36a, "말랑 주머니", "가방이 50% 더 큼"),
            new RaceDef("robot", "기계족", 0xff9a3c, "시세 분석", "상인에게서 다음 시세가 오를지 내릴지 화살표로 보임"),
            new RaceDef("shroom", "버섯족", 0xe8505b, "포자 탐지", "유성 파편 위치가 지도와 화면에 보임 (스캐너 없이)"),
            new RaceDef("shell", "소라족", 0xff8fa3, "흥정", "내가 팔고 난 뒤 시세가 절반만 떨어짐"),
            new RaceDef("fluff", "솜털족", 0xffd76a, "높이뛰기", "아주 높이 뜀. 언덕 지름길"),
            new RaceDef("star", "별족", 0xffc93c, "별의 행운", "가챠에서 좋은 게 더 잘 나옴"),
            new RaceDef("cactus", "선인장족", 0x5cb85c, "산소 저장", "산소가 1/3 속도로 닳음. 황무지 멀리 탐사"),
            new RaceDef("flame", "불꽃족", 0xff7a2e, "불꽃 질주", "달리면 불길 자국이 남음. 밟은 사람은 누구나 잠깐 빨라짐"),
            new RaceDef("planet", "행성족", 0x5b7cfa, "중력 끌기", "주변의 작은 광석·파편을 끌어당김"),
            new RaceDef("owl", "부엉이족", 0xa0714f, "밤눈", "황무지에서 시야가 훨씬 넓음"),
            new RaceDef("ghost", "유령족", 0xb9a6ff, "유령 걸음", "30% 빠르지만 가방이 작음"),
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

        public static float H(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float t = Sstep(Cfg.VillageR - 6f, Cfg.VillageR + 28f, r);
            float h = (Hills(x, z) * (0.9f + r / 140f) + 4f) * t;
            h += (1f - t) * 0.35f * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.06f);
            h += Sstep(Cfg.WorldR - 15f, Cfg.WorldR + 25f, r) * 35f;
            return h;
        }

        public static bool IsWaste(float x, float z) { return Mathf.Sqrt(x * x + z * z) > Cfg.VillageR + 6f; }

        public static float DistXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static Vector3 OnGround(float x, float z, float up = 0f) { return new Vector3(x, H(x, z) + up, z); }
    }
}
