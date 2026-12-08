using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 황무지 지역 테마 8곳 (제미나이 그림: /mnt/project-files/map/region_refs/) ----------
    // 탐사지점 6곳 주변 + 새 지역 2곳. 가운데로 갈수록 바닥이 그 지역 모습으로 서서히 바뀜.
    //  빙원(얼음 동굴)   : 매끈한 얼음은 미끄러짐(관성). 얼음 결정 → 사파이어
    //  온천 분지(간헐천) : 온천물에 몸이 잠김(느려짐, 산소가 참), 작은 증기 구멍이 튕겨 올림, 산소 덜 닳음. 노란 광물 결정 → 금/은
    //  버섯 숲           : 말랑한 이끼 바닥이라 점프 높음. 빛버섯 → 에메랄드, 파란 포자 주머니 → 산소 +30
    //  고철 지대(잔해)   : 탈것 배터리가 천천히 참, 충전 발판은 빨리. 고철 더미 → 구리/은/금
    //  고대 유적         : 돌 바닥 위에선 빨라짐. 무늬 항아리 → 랜덤(가끔 별빛석)
    //  노천 광맥         : 드릴이 빨라짐. 금 덩어리 → 금/에메랄드
    //  용암 균열대(새로) : 산소 빨리 닳음, 용암 줄기 밟으면 "앗 뜨거" 튕김, 작은 화구에서 용암이 튐. 흑요석 → 금/에메랄드/다이아
    //  모래 사구(새로)   : 모래라 조금 느림, 유사(流沙)에 빠지면 점점 잠김(점프로 탈출). 보물 상자 → 아무거나
    // 파밍거리는 황무지 광석 nodes 에 지역 태그(reg)를 붙여 넣음 → 드릴, 부엉이 레이더, 온라인 동기화가 그대로 됨.
    // 웅덩이/유사/용암 줄기 위치는 시드 고정이라 온라인에서도 모두 같음. 튕김·잠김 효과는 각자 자기 캐릭터(와 방장 봇)에만.
    public class RegionDef
    {
        public string id, name, tip;
        public float x, z, r;
        public int idx;
    }

    public static class Region
    {
        public static readonly List<RegionDef> All = new List<RegionDef>();
        public class Circ { public float x, z, r; public string kind; } // pool(온천) / sand(유사)
        public static readonly List<Circ> Circs = new List<Circ>();
        public static readonly List<Vector4> Lava = new List<Vector4>();   // 용암 줄기 조각 (x1, z1, x2, z2)
        public const float LavaW = 0.8f;                                    // 용암 줄기 반폭

        static RegionDef Add(string id, string name, string tip, float x, float z, float r)
        {
            var g = new RegionDef { id = id, name = name, tip = tip, x = x, z = z, r = r, idx = All.Count };
            All.Add(g);
            return g;
        }

        public static RegionDef Get(string id) { foreach (var g in All) if (g.id == id) return g; return null; }

        public static void Setup(IList<Spot> spots)
        {
            All.Clear(); Circs.Clear(); Lava.Clear();
            foreach (var s in spots)
            {
                switch (s.id)
                {
                    case "ice": Add("ice", "빙원", "매끈한 얼음은 미끄러워요! 얼음 결정을 드릴로 캐면 사파이어", s.x, s.z, 48f); break;
                    case "geyser": Add("geyser", "온천 분지", "따뜻해서 산소가 덜 닳고, 온천물에 들어가면 산소가 차요. 노란 결정은 금·은", s.x, s.z, 40f); break;
                    case "shroomf": Add("shroomf", "버섯 숲", "말랑한 바닥이라 점프가 높아요. 빛버섯은 에메랄드, 파란 포자는 산소", s.x, s.z, 44f); break;
                    case "wreck": Add("wreck", "고철 지대", "탈것 배터리가 천천히 차요 (충전 발판은 빨리). 고철 더미는 금속 광석", s.x, s.z, 42f); break;
                    case "ruin": Add("ruin", "고대 유적", "돌 바닥 위에선 빨라져요. 항아리를 캐면 뭐가 나올지 몰라요", s.x, s.z, 42f); break;
                    case "vein": Add("vein", "노천 광맥", "여기선 드릴이 빨라요. 금 덩어리를 캐요", s.x, s.z, 42f); break;
                }
            }
            Add("lava", "용암 균열대", "산소가 빨리 닳아요! 용암 줄기와 튀는 용암 조심. 흑요석은 금·에메랄드·다이아", Mathf.Cos(4.1f) * 150f, Mathf.Sin(4.1f) * 150f, 38f);
            Add("dunes", "모래 사구", "모래라 조금 느려요. 소용돌이 유사에 빠지면 점프! 보물 상자엔 뭐든 들어 있어요", Mathf.Cos(0.95f) * 150f, Mathf.Sin(0.95f) * 150f, 36f);

            // 시드 고정 배치 (온라인에서도 같은 자리)
            var rnd = new System.Random(9191);
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            var gy = Get("geyser");
            if (gy != null)
                for (int i = 0, made = 0; i < 60 && made < 6; i++)
                {
                    float a = R(0, Mathf.PI * 2f), d = R(15f, gy.r * 0.78f), x = gy.x + Mathf.Cos(a) * d, z = gy.z + Mathf.Sin(a) * d, r = R(2.6f, 4.2f);
                    if (Mathf.Sqrt(x * x + z * z) < Cfg.VillageR + 12f || Near(x, z, r + 2.5f)) continue;
                    Circs.Add(new Circ { x = x, z = z, r = r, kind = "pool" }); made++;
                }
            var du = Get("dunes");
            if (du != null)
                for (int i = 0, made = 0; i < 60 && made < 4; i++)
                {
                    float a = R(0, Mathf.PI * 2f), d = R(4f, du.r * 0.75f), x = du.x + Mathf.Cos(a) * d, z = du.z + Mathf.Sin(a) * d, r = R(3f, 4f);
                    if (Near(x, z, r + 5f)) continue;
                    Circs.Add(new Circ { x = x, z = z, r = r, kind = "sand" }); made++;
                }
            var lv = Get("lava");
            if (lv != null)
                for (int k = 0; k < 5; k++)
                {
                    // 화산(가운데)에서 바깥으로 구불구불 흘러내림
                    float a = k / 5f * Mathf.PI * 2f + R(-0.3f, 0.3f), x = lv.x + Mathf.Cos(a) * 4.5f, z = lv.z + Mathf.Sin(a) * 4.5f;
                    int n = 9 + rnd.Next(5);
                    for (int s = 0; s < n; s++)
                    {
                        a += R(-0.45f, 0.45f);
                        float nx = x + Mathf.Cos(a) * 2.4f, nz = z + Mathf.Sin(a) * 2.4f;
                        Lava.Add(new Vector4(x, z, nx, nz));
                        x = nx; z = nz;
                    }
                }
        }

        static bool Near(float x, float z, float gap)
        {
            foreach (var c in Circs) { float dx = x - c.x, dz = z - c.z; if (dx * dx + dz * dz < (gap + c.r) * (gap + c.r)) return true; }
            return false;
        }

        // 지역 세기 0~1 (가장자리는 구불구불하게 섞임)
        public static float W(RegionDef g, float x, float z)
        {
            float dx = x - g.x, dz = z - g.z, d = Mathf.Sqrt(dx * dx + dz * dz) / g.r;
            if (d > 1.5f) return 0f;
            float n = (Mathf.PerlinNoise(x * 0.04f + g.idx * 13.7f + 100f, z * 0.04f - g.idx * 7.1f + 100f) - 0.5f) * 0.45f;
            return 1f - U.Sstep(0.3f, 1.15f, d + n); // 가운데부터 바깥으로 서서히 옅어짐
        }

        public static RegionDef At(float x, float z, out float w)
        {
            RegionDef best = null; w = 0f;
            for (int i = 0; i < All.Count; i++) { float k = W(All[i], x, z); if (k > w) { w = k; best = All[i]; } }
            return best;
        }

        static float Terrace(float h, float step)
        {
            float t = h / step, fl = Mathf.Floor(t);
            return (fl + U.Sstep(0.3f, 0.7f, t - fl)) * step;
        }

        // 지역 모양 (지형 높이): 사구 물결, 용암·온천 계단 바위
        public static float Shape(float x, float z, float h)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var g = All[i];
                if (g.id != "dunes" && g.id != "lava" && g.id != "geyser") continue;
                float w = W(g, x, z);
                if (w <= 0f) continue;
                switch (g.id)
                {
                    case "dunes":
                        {
                            float warp = Mathf.PerlinNoise(x * 0.03f + 40f, z * 0.03f + 40f) * 22f;
                            float s = Mathf.Sin((x * 0.75f + z * 0.66f + warp) * 0.13f);
                            float dune = (s > 0f ? s * s * 2.8f : s * 0.6f) + Mathf.PerlinNoise(x * 0.08f, z * 0.08f) * 1.2f;
                            h = Mathf.Lerp(h, h * 0.4f + dune + 1.2f, w); // 원래 울퉁불퉁함은 줄이고 모래 물결
                            break;
                        }
                    case "lava": h = Mathf.Lerp(h, Terrace(h, 2.6f), w * 0.75f); break;
                    case "geyser":
                        {
                            float dd = Mathf.Sqrt((x - g.x) * (x - g.x) + (z - g.z) * (z - g.z));
                            h = Mathf.Lerp(h, Terrace(h, 1.8f), w * 0.8f * U.Sstep(9f, 16f, dd)); // 간헐천 가운데는 그대로
                            break;
                        }
                }
            }
            return h;
        }

        public static float SegDist(Vector4 s, float x, float z)
        {
            float ex = s.z - s.x, ez = s.w - s.y, l2 = ex * ex + ez * ez;
            float t = l2 > 1e-4f ? Mathf.Clamp01(((x - s.x) * ex + (z - s.y) * ez) / l2) : 0f;
            float px = s.x + ex * t - x, pz = s.y + ez * t - z;
            return Mathf.Sqrt(px * px + pz * pz);
        }

        public static float LavaDist(float x, float z)
        {
            float best = 1e9f;
            foreach (var s in Lava) { float d = SegDist(s, x, z); if (d < best) best = d; }
            return best;
        }

        public static Circ CircAt(float x, float z)
        {
            foreach (var c in Circs) { float dx = x - c.x, dz = z - c.z; if (dx * dx + dz * dz < c.r * c.r) return c; }
            return null;
        }
    }

    public partial class Miner
    {
        public string regId;          // 지금 서 있는 지역 (없으면 null)
        public float regW, iceK, sink; // 지역 세기, 얼음 미끄러움(0~1), 몸이 잠긴 깊이
        public Vector2 slipV;          // 얼음 위 관성 속도
        public float lavaCd, ventCd;
    }

    public partial class Game
    {
        public static class RegCfg
        {
            public const float IceAccel = 4.5f;      // 얼음 위 가속 (보통 땅은 사실상 즉시)
            public const float GeyserO2 = 0.5f, LavaO2 = 1.6f; // 산소 닳는 배수
            public const float PoolO2 = 4f;          // 온천물 안에서 초당 산소 +
            public const float PoolSink = 0.55f, SandSinkMax = 0.95f, SandSinkRate = 0.45f;
            public const float ShroomJump = 1.35f, RuinSpeed = 1.2f, DuneSpeed = 0.87f, VeinDrill = 1.5f;
            public const float PodO2 = 30f, PodRegrow = 40f;
            public const float WreckCharge = 70f, PadCharge = 6f; // 배터리 가득까지 초 (지역 안 / 충전 발판)
            public const float LavaO2Hit = 6f, BlobO2Hit = 4f;
            public static readonly Dictionary<string, int> Nodes = new Dictionary<string, int>
            { { "ice", 7 }, { "geyser", 6 }, { "shroomf", 7 }, { "wreck", 6 }, { "ruin", 7 }, { "vein", 5 }, { "lava", 7 }, { "dunes", 6 } };
        }

        static Dictionary<string, float> RegLoot(string reg)
        {
            switch (reg)
            {
                case "ice": return new Dictionary<string, float> { { "sap", 60 }, { "ag", 30 }, { "dia", 10 } };
                case "geyser": return new Dictionary<string, float> { { "au", 55 }, { "ag", 35 }, { "sap", 10 } };
                case "shroomf": return new Dictionary<string, float> { { "eme", 45 }, { "au", 30 }, { "cu", 25 } };
                case "wreck": return new Dictionary<string, float> { { "cu", 45 }, { "ag", 35 }, { "au", 20 } };
                case "ruin": return new Dictionary<string, float> { { "cu", 15 }, { "ag", 20 }, { "au", 25 }, { "sap", 15 }, { "eme", 12 }, { "dia", 8 }, { "rare", 5 } };
                case "vein": return new Dictionary<string, float> { { "au", 70 }, { "eme", 30 } };
                case "lava": return new Dictionary<string, float> { { "au", 45 }, { "eme", 25 }, { "dia", 22 }, { "rare", 8 } };
                default: return new Dictionary<string, float> { { "cu", 10 }, { "ag", 20 }, { "au", 30 }, { "sap", 15 }, { "eme", 12 }, { "dia", 8 }, { "rare", 5 } };
            }
        }

        // ---------- 상태 ----------
        class Pod { public Transform t; public Vector3 p; public float cd; }
        class Vent { public Vector3 p; public float ph; public bool lava; public bool was; }
        class LavaBlob { public Transform t; public Vector3 p, v; }
        readonly List<Pod> pods = new List<Pod>();
        readonly List<Vent> vents = new List<Vent>();
        readonly List<LavaBlob> blobs = new List<LavaBlob>();
        readonly HashSet<string> regSeen = new HashSet<string>();
        Vector3 chargePad; bool hasPad;
        float regFxAcc;
        System.Random regRnd;
        float RR(float a, float b) { return a + (float)regRnd.NextDouble() * (b - a); }

        Color RHex(uint c) { return DB.Hex(c); }

        // 지역 안 아무 데나 (가운데 탐사지점 소품, 웅덩이, 용암, 부딪힘 원은 피해서)
        bool RegPoint(RegionDef g, float minW, out float x, out float z, bool seeded)
        {
            for (int i = 0; i < 40; i++)
            {
                float a = seeded ? RR(0, Mathf.PI * 2f) : U.R(0, Mathf.PI * 2f), d = (seeded ? RR(0.15f, 0.95f) : U.R(0.15f, 0.95f)) * g.r;
                x = g.x + Mathf.Cos(a) * d; z = g.z + Mathf.Sin(a) * d;
                if (Region.W(g, x, z) < minW) continue;
                if (Mathf.Sqrt(x * x + z * z) < Cfg.VillageR + 10f) continue;
                bool bad = false;
                foreach (var s in spots) if (U.DistXZ(new Vector3(x, 0, z), new Vector3(s.x, 0, s.z)) < (s.id == "ruin" ? 14f : 11f)) bad = true;
                if (bad) continue;
                if (Region.CircAt(x, z) != null || Region.LavaDist(x, z) < 1.8f) continue;
                foreach (var c in colls) { float dx = x - c.x, dz = z - c.y; if (dx * dx + dz * dz < (c.z + 1.4f) * (c.z + 1.4f)) { bad = true; break; } }
                if (bad) continue;
                return true;
            }
            x = g.x; z = g.z;
            return false;
        }

        GameObject RP(Transform t, PrimitiveType k, Vector3 pos, Vector3 sc, Color c, Vector3 rot, float ol = 0.04f, Color? em = null)
        {
            var g = Toon.Prim(k, t, pos, sc, c, ol, em);
            g.transform.localRotation = Quaternion.Euler(rot);
            return g;
        }

        // 크리스탈 무리 (얼음/노란 결정/흑요석/에메랄드)
        void Crystals(Transform t, Vector3 at, float s, Color c, Color em, int n, bool seeded)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (seeded ? RR(0, 6.28f) : U.R(0, 6.28f)), d = i == 0 ? 0f : s * 0.45f, hh = s * (i == 0 ? 1.6f : (seeded ? RR(0.7f, 1.1f) : U.R(0.7f, 1.1f)));
                Vector3 p = at + new Vector3(Mathf.Cos(a) * d, hh * 0.38f, Mathf.Sin(a) * d);
                var g = RP(t, PrimitiveType.Cube, p, new Vector3(s * 0.55f, hh, s * 0.55f), c, new Vector3(Mathf.Cos(a) * (i == 0 ? 6f : 24f), a * 57f, Mathf.Sin(a) * (i == 0 ? 6f : 24f)), 0.05f, em);
                // 뾰족한 머리
                RP(g.transform, PrimitiveType.Cube, new Vector3(0, 0.5f, 0), new Vector3(0.72f, 0.28f, 0.72f), Color.Lerp(c, Color.white, 0.35f), new Vector3(45, 0, 45), 0.03f, em);
            }
        }

        // ---------- 파밍거리 모양 ----------
        Transform RegNodeModel(string reg, string k, Vector3 pos)
        {
            var t = new GameObject("RegNode_" + reg).transform;
            t.SetParent(world, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, U.R(0, 360), 0);
            switch (reg)
            {
                case "ice": Crystals(t, Vector3.zero, 1.0f, RHex(0x8fe8ff), RHex(0x2a7aa0), 4, false); RP(t, PrimitiveType.Sphere, new Vector3(0, 0.05f, 0), new Vector3(2.2f, 0.4f, 2.2f), RHex(0xf2f4ff), Vector3.zero, 0.02f); break;
                case "geyser": Crystals(t, Vector3.zero, 0.9f, RHex(0xffd84a), RHex(0x7a5a00), 4, false); RP(t, PrimitiveType.Sphere, new Vector3(0, 0.05f, 0), new Vector3(2f, 0.35f, 2f), RHex(0xe8c860), Vector3.zero, 0.02f); break;
                case "shroomf":
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2.1f, d = i == 0 ? 0f : 0.7f, s = i == 0 ? 1.1f : 0.65f;
                        Vector3 b = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                        RP(t, PrimitiveType.Cylinder, b + new Vector3(0, s * 0.5f, 0), new Vector3(s * 0.28f, s * 0.5f, s * 0.28f), RHex(0xf6f0c8), Vector3.zero, 0.03f, RHex(0x404020));
                        RP(t, PrimitiveType.Sphere, b + new Vector3(0, s, 0), new Vector3(s * 1.1f, s * 0.6f, s * 1.1f), RHex(0x8dff6a), Vector3.zero, 0.04f, RHex(0x3ac020));
                    }
                    break;
                case "wreck":
                    {
                        uint[] cs = { 0xffc93c, 0x6aa0e8, 0xe8708a, 0xa8a8b8, 0xf0f0f0 };
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 1.1f, d = i == 0 ? 0f : U.R(0.5f, 1.0f), s = U.R(0.5f, 0.85f);
                            RP(t, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * d, s * 0.5f + (i == 0 ? 0.4f : 0f), Mathf.Sin(a) * d), Vector3.one * s, RHex(cs[i % cs.Length]), new Vector3(U.R(-15, 15), U.R(0, 90), U.R(-15, 15)), 0.04f);
                        }
                        RP(t, PrimitiveType.Cylinder, new Vector3(0.9f, 0.5f, 0.3f), new Vector3(0.9f, 0.12f, 0.9f), RHex(0x8a8f9e), new Vector3(70, 20, 0), 0.03f); // 톱니바퀴
                        RP(t, PrimitiveType.Sphere, new Vector3(0, 0.08f, 0), new Vector3(2.4f, 0.4f, 2.2f), RHex(0x6a6470), Vector3.zero, 0.02f);
                        break;
                    }
                case "ruin":
                    {
                        // 주황 무늬 항아리
                        RP(t, PrimitiveType.Sphere, new Vector3(0, 0.6f, 0), new Vector3(1.1f, 1.15f, 1.1f), RHex(0xe0703a), Vector3.zero, 0.05f);
                        RP(t, PrimitiveType.Cylinder, new Vector3(0, 0.62f, 0), new Vector3(1.14f, 0.12f, 1.14f), RHex(0x8ab0e8), Vector3.zero, 0.02f);
                        RP(t, PrimitiveType.Cylinder, new Vector3(0, 0.82f, 0), new Vector3(1.0f, 0.05f, 1.0f), RHex(0xf6e6c8), Vector3.zero, 0.01f);
                        RP(t, PrimitiveType.Cylinder, new Vector3(0, 1.22f, 0), new Vector3(0.62f, 0.1f, 0.62f), RHex(0xc85a2a), Vector3.zero, 0.03f);
                        RP(t, PrimitiveType.Cylinder, new Vector3(0, 1.3f, 0), new Vector3(0.44f, 0.02f, 0.44f), RHex(0x3a1a10), Vector3.zero, 0f);
                        break;
                    }
                case "vein":
                    Crystals(t, Vector3.zero, 1.1f, RHex(0xffcf3a), RHex(0x8a6000), 3, false);
                    RP(t, PrimitiveType.Sphere, new Vector3(0.7f, 0.3f, 0.4f), new Vector3(0.9f, 0.7f, 0.8f), RHex(0xffe066), Vector3.zero, 0.04f, RHex(0x6a4a00));
                    RP(t, PrimitiveType.Cube, new Vector3(-0.6f, 0.4f, -0.5f), new Vector3(0.45f, 0.9f, 0.45f), RHex(0x3fe08a), new Vector3(15, 30, -10), 0.04f, RHex(0x0a5a2a));
                    break;
                case "lava":
                    Crystals(t, Vector3.zero, 1.0f, RHex(0x4a2a6e), RHex(0x2a0a50), 4, false);
                    RP(t, PrimitiveType.Sphere, new Vector3(0, 0.05f, 0), new Vector3(2.2f, 0.4f, 2.2f), RHex(0x3a3040), Vector3.zero, 0.02f);
                    break;
                default:
                    {
                        // 반쯤 묻힌 보물 상자 + 반짝
                        var box = RP(t, PrimitiveType.Cube, new Vector3(0, 0.25f, 0), new Vector3(1.3f, 0.8f, 0.9f), RHex(0x7a5a8a), new Vector3(-12, 0, 6), 0.05f);
                        RP(box.transform, PrimitiveType.Cube, new Vector3(0, 0.5f, 0), new Vector3(1.04f, 0.18f, 1.06f), RHex(0xffc93c), Vector3.zero, 0.02f, RHex(0x5a4000));
                        RP(box.transform, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.52f), new Vector3(0.18f, 0.3f, 0.06f), RHex(0xffe066), Vector3.zero, 0.01f);
                        RP(t, PrimitiveType.Sphere, new Vector3(0.9f, 0.1f, 0.2f), new Vector3(0.7f, 0.18f, 0.6f), RHex(0xffd23c), Vector3.zero, 0.02f, RHex(0x6a5000)); // 쏟아진 동전
                        RP(t, PrimitiveType.Sphere, new Vector3(0, 0.0f, 0), new Vector3(2.4f, 0.55f, 2f), RHex(0xf5c070), Vector3.zero, 0.02f); // 덮인 모래
                        var gl = RP(t, PrimitiveType.Cube, new Vector3(0.3f, 1.5f, 0), Vector3.one * 0.3f, RHex(0xfff6c0), new Vector3(45, 0, 45), 0f, RHex(0xfff0a0));
                        var gt = gl.transform;
                        anim.Add(tt => { if (gt != null) gt.localScale = Vector3.one * (0.15f + 0.25f * Mathf.Max(0f, Mathf.Sin(tt * 3f + pos.x))); });
                        break;
                    }
            }
            return t;
        }

        void RespawnRegNode(Node n)
        {
            var g = Region.Get(n.reg);
            float x, z;
            RegPoint(g, 0.45f, out x, out z, false);
            if (n.t != null) Destroy(n.t.gameObject);
            n.k = U.WPick(RegLoot(n.reg));
            n.t = RegNodeModel(n.reg, n.k, U.OnGround(x, z));
            n.alive = true; n.respawn = 0f;
        }

        // ---------- 만들기 (BuildWorld 에서 황무지 광석 다음에) ----------
        void BuildRegions()
        {
            pods.Clear(); vents.Clear(); blobs.Clear(); regSeen.Clear(); hasPad = false;
            regRnd = new System.Random(5150);
            foreach (var g in Region.All)
            {
                var t = NewGroup("Region_" + g.id);
                switch (g.id)
                {
                    case "ice": BuildIceField(t, g); break;
                    case "geyser": BuildHotSprings(t, g); break;
                    case "shroomf": BuildShroomWoods(t, g); break;
                    case "wreck": BuildScrapField(t, g); break;
                    case "ruin": BuildRuinField(t, g); break;
                    case "vein": BuildVeinField(t, g); break;
                    case "lava": BuildLavaField(t, g); break;
                    default: BuildDunes(t, g); break;
                }
                // 파밍거리 (황무지 광석 목록 뒤에 붙임 → 인덱스가 모두 같음)
                int cnt; RegCfg.Nodes.TryGetValue(g.id, out cnt);
                for (int i = 0; i < cnt; i++) { var n = new Node { reg = g.id }; nodes.Add(n); RespawnRegNode(n); }
                // 이름표: 새 지역은 멀리서도 보이게
                if (g.id == "lava" || g.id == "dunes") { var gg = g; labels.Add(new Label { pos = () => U.OnGround(gg.x, gg.z, 14f), text = () => gg.name, maxD = 400f }); }
            }
        }

        void SnowRock(Transform t, float x, float z, float s)
        {
            float y = U.H(x, z);
            RP(t, PrimitiveType.Cube, new Vector3(x, y + s * 0.35f, z), new Vector3(s * 1.4f, s, s * 1.2f), RHex(0x9a94b8), new Vector3(RR(-8, 8), RR(0, 90), RR(-8, 8)), 0.05f);
            RP(t, PrimitiveType.Sphere, new Vector3(x, y + s * 0.88f, z), new Vector3(s * 1.55f, s * 0.42f, s * 1.35f), RHex(0xf6f6ff), Vector3.zero, 0.04f);
        }

        void BuildIceField(Transform t, RegionDef g)
        {
            float x, z;
            for (int i = 0; i < 12; i++) if (RegPoint(g, 0.15f, out x, out z, true)) { float s = RR(1.2f, 2.6f); SnowRock(t, x, z, s); if (s > 2f) colls.Add(new Vector3(x, z, s * 0.7f)); }
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.3f, out x, out z, true)) Crystals(t, U.OnGround(x, z), RR(0.9f, 1.8f), i % 3 == 0 ? RHex(0xc7a6f5) : RHex(0x7fe0ff), i % 3 == 0 ? RHex(0x4a2a7a) : RHex(0x1a5a80), 4, true);
            for (int i = 0; i < 14; i++) if (RegPoint(g, 0.1f, out x, out z, true)) RP(t, PrimitiveType.Sphere, U.OnGround(x, z, 0.05f), new Vector3(RR(1.5f, 3.5f), RR(0.3f, 0.6f), RR(1.2f, 2.8f)), RHex(0xf4f4ff), new Vector3(0, RR(0, 180), 0), 0.02f); // 눈 더미
        }

        void BuildHotSprings(Transform t, RegionDef g)
        {
            foreach (var c in Region.Circs)
            {
                if (c.kind != "pool") continue;
                float y = U.H(c.x, c.z);
                RP(t, PrimitiveType.Cylinder, new Vector3(c.x, y + 0.02f, c.z), new Vector3(c.r * 2f + 1.6f, 0.12f, c.r * 2f + 1.6f), RHex(0xf2ead4), Vector3.zero, 0.02f);
                RP(t, PrimitiveType.Cylinder, new Vector3(c.x, y + 0.1f, c.z), new Vector3(c.r * 2f + 0.5f, 0.1f, c.r * 2f + 0.5f), RHex(0xe8c860), Vector3.zero, 0.01f);
                var water = RP(t, PrimitiveType.Cylinder, new Vector3(c.x, y + 0.16f, c.z), new Vector3(c.r * 2f, 0.06f, c.r * 2f), RHex(0x5fe8dc), Vector3.zero, 0f, RHex(0x1a7a72));
                water.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var wt = water.transform; float baseY = y + 0.16f, ph = c.x;
                anim.Add(tt => { if (wt != null) wt.position = new Vector3(wt.position.x, baseY + Mathf.Sin(tt * 1.5f + ph) * 0.04f, wt.position.z); });
            }
            float x, z;
            for (int i = 0; i < 8; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    // 작은 증기 구멍 (분화구 모양)
                    float y = U.H(x, z);
                    RP(t, PrimitiveType.Sphere, new Vector3(x, y + 0.35f, z), new Vector3(2.0f, 1.1f, 2.0f), RHex(0xa8909a), Vector3.zero, 0.05f);
                    RP(t, PrimitiveType.Cylinder, new Vector3(x, y + 0.86f, z), new Vector3(0.75f, 0.03f, 0.75f), RHex(0x3a2a30), Vector3.zero, 0f);
                    RP(t, PrimitiveType.Sphere, new Vector3(x + 0.8f, y + 0.25f, z + 0.3f), new Vector3(0.6f, 0.4f, 0.5f), RHex(0xffd84a), Vector3.zero, 0.03f, RHex(0x6a5000));
                    vents.Add(new Vent { p = new Vector3(x, y + 0.9f, z), ph = RR(0, 7f) });
                }
            for (int i = 0; i < 6; i++) if (RegPoint(g, 0.35f, out x, out z, true)) Crystals(t, U.OnGround(x, z), RR(0.8f, 1.4f), RHex(0xffe066), RHex(0x6a5000), 3, true);
        }

        void BuildShroomWoods(Transform t, RegionDef g)
        {
            float x, z;
            for (int i = 0; i < 8; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    float y = U.H(x, z), hh = RR(4f, 8f), cr = hh * RR(0.6f, 0.8f), sr = RR(0.6f, 1.0f);
                    RP(t, PrimitiveType.Cylinder, new Vector3(x, y + hh / 2f, z), new Vector3(sr, hh / 2f, sr), RHex(0xf6ead0), Vector3.zero, 0.04f);
                    RP(t, PrimitiveType.Cylinder, new Vector3(x, y + hh - 0.1f, z), new Vector3(cr * 0.85f, 0.1f, cr * 0.85f), RHex(0xf8d8a8), Vector3.zero, 0.02f);
                    var cap = RP(t, PrimitiveType.Sphere, new Vector3(x, y + hh, z), new Vector3(cr, cr * 0.45f, cr), RHex(0xff7eb6), Vector3.zero, 0.06f, RHex(0x3a0a20));
                    for (int k = 0; k < 5; k++) { float a = k * 1.25f; RP(cap.transform, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.28f, 0.36f, Mathf.Sin(a) * 0.28f), new Vector3(0.16f, 0.1f, 0.16f), RHex(0xffd8e8), Vector3.zero, 0f); }
                    colls.Add(new Vector3(x, z, sr * 0.7f));
                }
            for (int i = 0; i < 14; i++)
                if (RegPoint(g, 0.25f, out x, out z, true))
                {
                    float y = U.H(x, z), s = RR(0.35f, 0.7f);
                    RP(t, PrimitiveType.Cylinder, new Vector3(x, y + s * 0.5f, z), new Vector3(s * 0.25f, s * 0.5f, s * 0.25f), RHex(0xf6f0c8), Vector3.zero, 0.02f);
                    RP(t, PrimitiveType.Sphere, new Vector3(x, y + s, z), new Vector3(s, s * 0.55f, s), i % 3 == 0 ? RHex(0xff9ac8) : RHex(0x9dff7a), Vector3.zero, 0.02f, i % 3 == 0 ? RHex(0x401020) : RHex(0x2a8a10));
                }
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.2f, out x, out z, true)) { float s = RR(0.7f, 1.3f); RP(t, PrimitiveType.Sphere, U.OnGround(x, z, s * 0.25f), new Vector3(s * 1.4f, s * 0.7f, s * 1.3f), i % 2 == 0 ? RHex(0x9a6ae0) : RHex(0xc070d8), new Vector3(0, RR(0, 180), 0), 0.03f); } // 보라 덤불
            for (int i = 0; i < 6; i++)
                if (RegPoint(g, 0.35f, out x, out z, true))
                {
                    // 파란 포자 주머니: 닿으면 산소
                    var pt = new GameObject("Pod").transform; pt.SetParent(t, false); pt.position = U.OnGround(x, z, 0.9f);
                    RP(pt, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.5f, RHex(0x8fd8ff), Vector3.zero, 0.04f, RHex(0x2a7ab0));
                    for (int k = 0; k < 7; k++) { float a = k * 0.9f, b = (k % 3 - 1) * 0.6f; RP(pt, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * 0.75f, Vector3.one * 0.3f, RHex(0xc8f0ff), Vector3.zero, 0.01f, RHex(0x4aa0d0)); }
                    pods.Add(new Pod { t = pt, p = pt.position });
                }
        }

        void BuildScrapField(Transform t, RegionDef g)
        {
            float x, z;
            for (int i = 0; i < 14; i++)
                if (RegPoint(g, 0.2f, out x, out z, true))
                {
                    float s = RR(1.2f, 2.4f);
                    var pl = RP(t, PrimitiveType.Cube, U.OnGround(x, z, 0.06f), new Vector3(s * 1.3f, 0.12f, s), RHex(0xb8bccb), new Vector3(RR(-6, 6), RR(0, 180), RR(-6, 6)), 0.03f);
                    RP(pl.transform, PrimitiveType.Cube, new Vector3(0, 0.6f, 0), new Vector3(0.88f, 0.4f, 0.84f), RHex(0x8a8f9e), Vector3.zero, 0.01f);
                }
            for (int i = 0; i < 6; i++) if (RegPoint(g, 0.2f, out x, out z, true)) RP(t, PrimitiveType.Cylinder, U.OnGround(x, z, 0.3f), new Vector3(1.2f, 0.18f, 1.2f), RHex(0x8a8f9e), new Vector3(RR(50, 85), RR(0, 180), 0), 0.03f); // 굴러다니는 톱니
            // 충전 발판
            if (RegPoint(g, 0.5f, out x, out z, true))
            {
                float y = U.H(x, z);
                chargePad = new Vector3(x, y, z); hasPad = true;
                RP(t, PrimitiveType.Cylinder, new Vector3(x, y + 0.15f, z), new Vector3(5f, 0.15f, 5f), RHex(0x9aa0b5), Vector3.zero, 0.03f);
                RP(t, PrimitiveType.Cylinder, new Vector3(x, y + 0.32f, z), new Vector3(3.6f, 0.04f, 3.6f), RHex(0x6ae8ff), Vector3.zero, 0f, RHex(0x2ab0d0));
                RP(t, PrimitiveType.Cylinder, new Vector3(x, y + 0.36f, z), new Vector3(2.8f, 0.04f, 2.8f), RHex(0x9aa0b5), Vector3.zero, 0f);
                for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2f + 0.4f; RP(t, PrimitiveType.Cube, new Vector3(x + Mathf.Cos(a) * 2.3f, y + 0.3f, z + Mathf.Sin(a) * 2.3f), new Vector3(0.8f, 0.2f, 0.3f), RHex(0xffc93c), new Vector3(0, -a * 57f, 0), 0.02f); }
                RP(t, PrimitiveType.Cube, new Vector3(x, y + 1.2f, z), new Vector3(0.7f, 1.6f, 0.5f), RHex(0xd8dce8), Vector3.zero, 0.04f);
                RP(t, PrimitiveType.Cube, new Vector3(x, y + 1.5f, z + 0.27f), new Vector3(0.45f, 0.5f, 0.04f), RHex(0x6ae8ff), Vector3.zero, 0f, RHex(0x2ab0d0));
                colls.Add(new Vector3(x, z, 0.5f));
                labels.Add(new Label { pos = () => chargePad + Vector3.up * 3f, text = () => "탈것 충전 발판", maxD = 40f });
            }
        }

        void BuildRuinField(Transform t, RegionDef g)
        {
            float x, z;
            for (int i = 0; i < 8; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    float y = U.H(x, z), hh = i % 3 == 2 ? RR(1.2f, 2.2f) : RR(3.2f, 4.8f);
                    RP(t, PrimitiveType.Cube, new Vector3(x, y + hh / 2f, z), new Vector3(1.5f, hh, 1.5f), RHex(0xf0dcc0), new Vector3(0, RR(0, 90), 0), 0.04f);
                    if (hh > 3f)
                    {
                        RP(t, PrimitiveType.Cube, new Vector3(x, y + hh + 0.25f, z), new Vector3(2f, 0.5f, 2f), RHex(0xe6cca8), Vector3.zero, 0.03f);
                        RP(t, PrimitiveType.Cube, new Vector3(x, y + hh * 0.6f, z), new Vector3(1.56f, 1.2f, 1.56f), RHex(0x8a9ad8), new Vector3(0, 0, 0), 0.01f); // 파란 띠
                        RP(t, PrimitiveType.Cube, new Vector3(x, y + hh * 0.6f, z), new Vector3(0.5f, 0.5f, 1.6f), RHex(0xffd84a), new Vector3(45, 0, 0), 0f, RHex(0x5a4000));
                    }
                    colls.Add(new Vector3(x, z, 1.0f));
                }
            for (int i = 0; i < 12; i++) if (RegPoint(g, 0.2f, out x, out z, true)) { float s = RR(0.6f, 1.3f); RP(t, PrimitiveType.Cube, U.OnGround(x, z, s * 0.3f), new Vector3(s * 1.4f, s * 0.8f, s), RHex(0xe8d2b0), new Vector3(RR(-10, 10), RR(0, 90), RR(-10, 10)), 0.03f); } // 무너진 돌
            for (int i = 0; i < 5; i++) if (RegPoint(g, 0.3f, out x, out z, true)) Crystals(t, U.OnGround(x, z), RR(0.6f, 1.1f), RHex(0xffe066), RHex(0x6a5000), 3, true);
        }

        void BuildVeinField(Transform t, RegionDef g)
        {
            float x, z;
            for (int i = 0; i < 9; i++)
                if (RegPoint(g, 0.25f, out x, out z, true))
                {
                    // 금 줄무늬 바위
                    float y = U.H(x, z), s = RR(1.2f, 2.4f);
                    var rk = RP(t, PrimitiveType.Cube, new Vector3(x, y + s * 0.4f, z), new Vector3(s * 1.3f, s, s * 1.1f), RHex(0xb08078), new Vector3(RR(-10, 10), RR(0, 90), RR(-10, 10)), 0.05f);
                    RP(rk.transform, PrimitiveType.Cube, new Vector3(0.1f, 0.15f, 0), new Vector3(1.04f, 0.18f, 0.5f), RHex(0xffcf3a), new Vector3(0, 0, 20), 0f, RHex(0x6a4a00));
                    if (s > 1.8f) colls.Add(new Vector3(x, z, s * 0.6f));
                }
            for (int i = 0; i < 16; i++) if (RegPoint(g, 0.2f, out x, out z, true)) RP(t, PrimitiveType.Sphere, U.OnGround(x, z, 0.1f), Vector3.one * RR(0.25f, 0.5f), RHex(0xffd84a), Vector3.zero, 0.02f, RHex(0x6a4a00)); // 굴러다니는 금 조각
            // 랜턴 기둥 두 개
            for (int i = 0; i < 2; i++)
                if (RegPoint(g, 0.4f, out x, out z, true))
                {
                    float y = U.H(x, z);
                    RP(t, PrimitiveType.Cube, new Vector3(x, y + 1.5f, z), new Vector3(0.3f, 3f, 0.3f), RHex(0x8a5a3a), Vector3.zero, 0.03f);
                    RP(t, PrimitiveType.Cube, new Vector3(x + 0.5f, y + 2.9f, z), new Vector3(1.2f, 0.2f, 0.2f), RHex(0x8a5a3a), Vector3.zero, 0.02f);
                    RP(t, PrimitiveType.Cube, new Vector3(x + 0.95f, y + 2.45f, z), new Vector3(0.4f, 0.55f, 0.4f), RHex(0xffe066), Vector3.zero, 0.02f, RHex(0xffb020));
                }
        }

        void BuildLavaField(Transform t, RegionDef g)
        {
            float cy = U.H(g.x, g.z);
            // 화산 꼭대기 용암 웅덩이
            var top = RP(t, PrimitiveType.Cylinder, new Vector3(g.x, cy + 0.25f, g.z), new Vector3(5f, 0.08f, 5f), RHex(0xffa030), Vector3.zero, 0f, RHex(0xff6a10));
            top.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            vents.Add(new Vent { p = new Vector3(g.x, cy + 0.6f, g.z), ph = 0f, lava = true });
            // 용암 줄기 (빛나는 띠)
            foreach (var s in Region.Lava)
            {
                float x1 = s.x, z1 = s.y, x2 = s.z, z2 = s.w, mx = (x1 + x2) / 2f, mz = (z1 + z2) / 2f;
                float y1 = U.H(x1, z1), y2 = U.H(x2, z2), len = Mathf.Sqrt((x2 - x1) * (x2 - x1) + (z2 - z1) * (z2 - z1));
                float yaw = Mathf.Atan2(x2 - x1, z2 - z1) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(y2 - y1, len) * Mathf.Rad2Deg;
                var seg = RP(t, PrimitiveType.Cube, new Vector3(mx, (y1 + y2) / 2f + 0.06f, mz), new Vector3(Region.LavaW * 2f, 0.14f, len + 0.9f), RHex(0xffb03a), new Vector3(pitch, yaw, 0), 0f, RHex(0xff7a10));
                seg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            float x, z;
            for (int i = 0; i < 6; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    // 작은 화구: 가끔 용암이 튐
                    float y = U.H(x, z);
                    RP(t, PrimitiveType.Sphere, new Vector3(x, y + 0.4f, z), new Vector3(2.4f, 1.4f, 2.4f), RHex(0x5a4e60), Vector3.zero, 0.05f);
                    var gl = RP(t, PrimitiveType.Cylinder, new Vector3(x, y + 1.05f, z), new Vector3(0.9f, 0.04f, 0.9f), RHex(0xffa030), Vector3.zero, 0f, RHex(0xff6a10));
                    gl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    vents.Add(new Vent { p = new Vector3(x, y + 1.1f, z), ph = RR(0, 6.5f), lava = true });
                    colls.Add(new Vector3(x, z, 0.9f));
                }
            for (int i = 0; i < 12; i++) if (RegPoint(g, 0.2f, out x, out z, true)) { float s = RR(0.8f, 1.8f); RP(t, PrimitiveType.Cube, U.OnGround(x, z, s * 0.15f), new Vector3(s * 1.5f, s * 0.5f, s * 1.3f), RHex(0x6a5e72), new Vector3(0, RR(0, 60), 0), 0.04f); } // 현무암 판
            for (int i = 0; i < 5; i++) if (RegPoint(g, 0.3f, out x, out z, true)) Crystals(t, U.OnGround(x, z), RR(0.7f, 1.2f), RHex(0x5a2a8a), RHex(0x2a0a50), 3, true);
        }

        void BuildDunes(Transform t, RegionDef g)
        {
            foreach (var c in Region.Circs)
            {
                if (c.kind != "sand") continue;
                float y = U.H(c.x, c.z);
                RP(t, PrimitiveType.Cylinder, new Vector3(c.x, y + 0.03f, c.z), new Vector3(c.r * 2f, 0.04f, c.r * 2f), RHex(0xd8984e), Vector3.zero, 0f);
                var sw = new GameObject("Swirl").transform; sw.SetParent(t, false); sw.position = new Vector3(c.x, y + 0.07f, c.z);
                for (int k = 0; k < 3; k++) { float a = k * 2.094f; RP(sw, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * c.r * 0.45f, 0, Mathf.Sin(a) * c.r * 0.45f), new Vector3(c.r * 0.8f, 0.03f, 0.35f), RHex(0xc0803e), new Vector3(0, -a * 57f + 60f, 0), 0f); }
                RP(sw, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.9f, 0.03f, 0.9f), RHex(0xa86a30), Vector3.zero, 0f);
                anim.Add(tt => { if (sw != null) sw.localRotation = Quaternion.Euler(0, tt * 25f, 0); });
            }
            float x, z;
            // 커다란 뼈 (갈비뼈 + 해골)
            if (RegPoint(g, 0.5f, out x, out z, true))
            {
                float y = U.H(x, z), yaw = RR(0, 360);
                var b = new GameObject("Bones").transform; b.SetParent(t, false); b.position = new Vector3(x, y, z); b.rotation = Quaternion.Euler(0, yaw, 0);
                for (int k = 0; k < 4; k++) for (int s = -1; s <= 1; s += 2) RP(b, PrimitiveType.Capsule, new Vector3(s * 1.0f, 1.3f, k * 1.2f), new Vector3(0.45f, 1.4f, 0.45f), RHex(0xf4ecd8), new Vector3(0, 0, s * -25f), 0.04f);
                RP(b, PrimitiveType.Capsule, new Vector3(0, 0.4f, 1.8f), new Vector3(0.5f, 2.6f, 0.5f), RHex(0xeee4cc), new Vector3(90, 0, 0), 0.04f);
                RP(b, PrimitiveType.Sphere, new Vector3(0, 0.9f, -1.6f), new Vector3(2.2f, 1.8f, 2.4f), RHex(0xf4ecd8), Vector3.zero, 0.05f);
                RP(b, PrimitiveType.Sphere, new Vector3(0.5f, 1.1f, -2.6f), new Vector3(0.6f, 0.6f, 0.4f), RHex(0x5a4040), Vector3.zero, 0f);
                RP(b, PrimitiveType.Sphere, new Vector3(-0.5f, 1.1f, -2.6f), new Vector3(0.6f, 0.6f, 0.4f), RHex(0x5a4040), Vector3.zero, 0f);
                colls.Add(new Vector3(x, z, 1.4f));
            }
            for (int i = 0; i < 8; i++) if (RegPoint(g, 0.2f, out x, out z, true)) RP(t, PrimitiveType.Capsule, U.OnGround(x, z, 0.3f), new Vector3(0.35f, 0.9f, 0.35f), RHex(0xf4ecd8), new Vector3(RR(20, 60), RR(0, 360), 0), 0.03f); // 삐죽 뼈
            for (int i = 0; i < 7; i++)
                if (RegPoint(g, 0.15f, out x, out z, true))
                {
                    // 작은 선인장
                    float y = U.H(x, z);
                    RP(t, PrimitiveType.Capsule, new Vector3(x, y + 0.5f, z), new Vector3(0.5f, 0.55f, 0.5f), RHex(0x7aa878), Vector3.zero, 0.03f);
                    RP(t, PrimitiveType.Capsule, new Vector3(x + 0.38f, y + 0.6f, z), new Vector3(0.3f, 0.3f, 0.3f), RHex(0x7aa878), new Vector3(0, 0, -40), 0.02f);
                }
            for (int i = 0; i < 6; i++) if (RegPoint(g, 0.3f, out x, out z, true)) { float s = RR(1f, 2f); RP(t, PrimitiveType.Cube, U.OnGround(x, z, s * 0.25f), new Vector3(s * 1.2f, s, s * 0.9f), RHex(0xf0dcc0), new Vector3(RR(-20, 20), RR(0, 90), RR(-25, 25)), 0.04f); } // 묻힌 돌기둥
        }

        // ---------- 매 프레임 ----------
        float RegSpeed(Miner p)
        {
            if (p.room != null || p.regId == null) return 1f;
            float k = 1f;
            if (p.regId == "ruin") k *= Mathf.Lerp(1f, RegCfg.RuinSpeed, U.Sstep(0.45f, 0.7f, p.regW));
            if (p.regId == "dunes") k *= Mathf.Lerp(1f, RegCfg.DuneSpeed, p.regW);
            k *= 1f - 0.5f * Mathf.Clamp01(p.sink);
            return k;
        }
        float RegJump(Miner p) { return p.room == null && p.regId == "shroomf" ? Mathf.Lerp(1f, RegCfg.ShroomJump, p.regW) : 1f; }
        float RegO2(Miner p)
        {
            if (p.room != null || p.regId == null) return 1f;
            if (p.regId == "geyser") return Mathf.Lerp(1f, RegCfg.GeyserO2, p.regW);
            if (p.regId == "lava") return Mathf.Lerp(1f, RegCfg.LavaO2, p.regW);
            return 1f;
        }
        float RegDrill(Miner p) { return p.room == null && p.regId == "vein" ? Mathf.Lerp(1f, RegCfg.VeinDrill, p.regW) : 1f; }

        // 얼음 위 관성: 원하는 속도(vx,vz)로 천천히 따라감
        Vector2 RegMove(Miner p, float vx, float vz, float dt)
        {
            var want = new Vector2(vx, vz);
            if (p.iceK <= 0.01f || p.room != null) { p.slipV = want; return want; }
            float acc = Mathf.Lerp(40f, RegCfg.IceAccel, p.iceK) * (p.onGround ? 1f : 0.3f);
            p.slipV = Vector2.MoveTowards(p.slipV, want, acc * dt);
            return p.slipV;
        }
        void RegAfterMove(Miner p, Vector3 before, float dt)
        {
            if (p.iceK <= 0.01f || dt <= 0f) return;
            var real = new Vector2(p.pos.x - before.x, p.pos.z - before.z) / dt; // 벽에 부딪히면 관성도 줄어듦
            if (real.sqrMagnitude < p.slipV.sqrMagnitude) p.slipV = real;
        }

        void Hop(Miner p, float vy, float o2, Vector3 away, string msg)
        {
            p.vy = vy; p.onGround = false; p.sink = 0f;
            if (away.sqrMagnitude > 1e-4f) { away.y = 0f; p.pos += away.normalized * 1.3f; p.slipV = Vector2.zero; }
            if (o2 > 0f) p.o2 = Mathf.Max(1f, p.o2 - o2);
            if (p == me) { Sfx.Jump(); if (msg != null) Toast(msg, 1); }
        }

        void UpdateRegions(float dt)
        {
            if (Region.All.Count == 0) return;
            foreach (var p in players)
            {
                if (p.dead || p.room != null) { p.regId = null; p.regW = 0f; p.iceK = 0f; p.sink = 0f; continue; }
                float w;
                var g = Region.At(p.pos.x, p.pos.z, out w);
                p.regId = w > 0.12f && g != null ? g.id : null; p.regW = w;
                if (p == me && p.regId != null && w > 0.5f && regSeen.Add(p.regId)) Toast(g.name + " — " + g.tip, 2);
                if (p.remote) continue; // 효과는 자기 캐릭터(와 방장 봇)에만
                p.lavaCd -= dt; p.ventCd -= dt;
                p.iceK = p.regId == "ice" && !p.riding ? U.Sstep(0.5f, 0.72f, w) : 0f;
                // 잠김: 온천물 / 유사
                var c = p.onGround ? Region.CircAt(p.pos.x, p.pos.z) : null;
                float before = p.sink;
                if (c != null && c.kind == "pool")
                {
                    p.sink = Mathf.MoveTowards(p.sink, RegCfg.PoolSink, dt * 3f);
                    p.o2 = Mathf.Min(100f, p.o2 + RegCfg.PoolO2 * dt);
                    if (before < 0.05f) { RegSplash(p.pos, RHex(0xbff8f4), 8); if (p == me) Toast("온천 퐁당! 따뜻해서 산소가 차요"); }
                }
                else if (c != null && c.kind == "sand")
                {
                    p.sink = Mathf.Min(RegCfg.SandSinkMax, p.sink + RegCfg.SandSinkRate * dt);
                    if (before < 0.05f) { RegSplash(p.pos, RHex(0xf5c070), 6); if (p == me) Toast("유사에 빠졌어요! 점프로 빠져나와요", 1); }
                    if (U.Chance(dt * 6f)) fx.Puff(p.pos + new Vector3(U.R(-0.5f, 0.5f), 0.1f, U.R(-0.5f, 0.5f)), RHex(0xe8b060), 0.35f, 0.7f, Vector3.up * 0.6f);
                }
                else p.sink = Mathf.MoveTowards(p.sink, 0f, dt * (p.onGround ? 2.5f : 8f));
                // 용암 줄기: 앗 뜨거 (튕겨 나감)
                if (p.regId == "lava" && p.onGround && p.lavaCd <= 0f)
                {
                    float best = 1e9f; Vector4 bs = Vector4.zero;
                    foreach (var s in Region.Lava) { float d = Region.SegDist(s, p.pos.x, p.pos.z); if (d < best) { best = d; bs = s; } }
                    if (best < Region.LavaW + 0.35f)
                    {
                        float ex = bs.z - bs.x, ez = bs.w - bs.y, l2 = ex * ex + ez * ez;
                        float tt = l2 > 1e-4f ? Mathf.Clamp01(((p.pos.x - bs.x) * ex + (p.pos.z - bs.y) * ez) / l2) : 0f;
                        Vector3 away = new Vector3(p.pos.x - (bs.x + ex * tt), 0, p.pos.z - (bs.y + ez * tt));
                        if (away.sqrMagnitude < 1e-4f) away = new Vector3(-ez, 0, ex);
                        p.lavaCd = 1.2f;
                        Hop(p, 10f, RegCfg.LavaO2Hit, away, "앗 뜨거! 산소 -" + (int)RegCfg.LavaO2Hit);
                        RegSplash(p.pos, RHex(0xffa030), 8);
                    }
                }
                // 고철 지대: 탈것 배터리 충전
                if (p.regId == "wreck" && p.veh != null)
                {
                    bool onPad = hasPad && U.DistXZ(p.pos, chargePad) < 3f;
                    float rate = onPad ? 1f / RegCfg.PadCharge : w > 0.4f ? 1f / RegCfg.WreckCharge : 0f;
                    if (rate > 0f) foreach (var kv in p.veh) kv.Value.bat = Mathf.Min(1f, kv.Value.bat + dt * rate);
                    if (onPad && p == me && U.Chance(dt * 4f)) fx.Puff(chargePad + new Vector3(U.R(-1.5f, 1.5f), U.R(0.5f, 2f), U.R(-1.5f, 1.5f)), RHex(0x9ffcff), 0.18f, 0.4f, Vector3.up * 2f);
                }
                // 포자 주머니: 닿으면 산소
                if (p.regId == "shroomf")
                    foreach (var pod in pods)
                    {
                        if (pod.cd > 0f || U.DistXZ(p.pos, pod.p) > 1.6f) continue;
                        pod.cd = RegCfg.PodRegrow; pod.t.gameObject.SetActive(false);
                        p.o2 = Mathf.Min(100f, p.o2 + RegCfg.PodO2);
                        RegSplash(pod.p, RHex(0x9fe8ff), 12);
                        if (p == me) { Sfx.Pick(); Toast("포자 주머니 펑! 산소 +" + (int)RegCfg.PodO2, 2); }
                    }
            }

            foreach (var pod in pods) if (pod.cd > 0f) { pod.cd -= dt; if (pod.cd <= 0f) pod.t.gameObject.SetActive(true); }
            foreach (var pod in pods) if (pod.cd <= 0f) { float s = 1f + Mathf.Sin(T * 2f + pod.p.x) * 0.06f; pod.t.localScale = Vector3.one * s; }

            // 증기 구멍(온천) / 화구(용암)
            foreach (var v in vents)
            {
                bool near = me != null && U.DistXZ(me.pos, v.p) < 130f;
                float cyc = v.lava ? 6.5f : 7f, ph = Mathf.Repeat(gameT + v.ph, cyc);
                bool on = ph < (v.lava ? 0.5f : 0.8f);
                if (on && !v.was)
                {
                    if (v.lava)
                    {
                        if (near || AnyLocalNear(v.p, 40f))
                            for (int i = 0; i < (v.ph == 0f ? 6 : 3); i++)
                            {
                                float a = U.R(0, Mathf.PI * 2f), sp = U.R(2.5f, 6f);
                                var bt = Toon.Prim(PrimitiveType.Sphere, world, v.p, Vector3.one * 0.55f, RHex(0xffb03a), 0f, RHex(0xff6a10)).transform;
                                blobs.Add(new LavaBlob { t = bt, p = v.p, v = new Vector3(Mathf.Cos(a) * sp, U.R(9f, 14f), Mathf.Sin(a) * sp) });
                            }
                    }
                    else if (near) Sfx.Launch();
                }
                v.was = on;
                if (!v.lava && on)
                    foreach (var p in players)
                    {
                        if (p.remote || p.dead || p.room != null || !p.onGround || p.ventCd > 0f) continue;
                        if (U.DistXZ(p.pos, v.p) < 1.5f) { p.ventCd = 1f; Hop(p, 15f, 0f, Vector3.zero, null); }
                    }
                if (near && (on || U.Chance(dt * (v.lava ? 2f : 3f))))
                    fx.Puff(v.p + new Vector3(U.R(-0.3f, 0.3f), on ? U.R(0f, 3f) : 0f, U.R(-0.3f, 0.3f)), v.lava ? (U.Chance(0.5f) ? RHex(0xffc04d) : RHex(0xd8c8c0)) : RHex(0xf4fbff), on ? U.R(0.5f, 0.9f) : U.R(0.3f, 0.6f), 1.6f, new Vector3(U.R(-0.5f, 0.5f), on ? U.R(5f, 9f) : U.R(1f, 2f), U.R(-0.5f, 0.5f)), 1.8f);
            }

            // 튀는 용암 덩이
            for (int i = blobs.Count - 1; i >= 0; i--)
            {
                var b = blobs[i];
                b.v.y -= 25f * dt; b.p += b.v * dt;
                if (b.t != null) b.t.position = b.p;
                if (b.v.y < 0f && b.p.y <= U.H(b.p.x, b.p.z) + 0.2f)
                {
                    RegSplash(b.p, RHex(0xffa030), 5);
                    foreach (var p in players)
                    {
                        if (p.remote || p.dead || p.room != null || p.lavaCd > 0f) continue;
                        if (U.DistXZ(p.pos, b.p) < 1.6f) { p.lavaCd = 1f; Hop(p, 9f, RegCfg.BlobO2Hit, p.pos - b.p, "튀는 용암에 맞았어요! 산소 -" + (int)RegCfg.BlobO2Hit); }
                    }
                    if (b.t != null) Destroy(b.t.gameObject);
                    blobs.RemoveAt(i);
                }
            }

            // 분위기 효과 (가까이 있을 때만)
            regFxAcc += dt;
            if (regFxAcc >= 0.25f && me != null && me.room == null)
            {
                regFxAcc = 0f;
                float w;
                var g = Region.At(me.pos.x, me.pos.z, out w);
                if (g != null && w > 0.2f)
                {
                    float a = U.R(0, Mathf.PI * 2f), d = U.R(3f, 18f);
                    Vector3 at = U.OnGround(me.pos.x + Mathf.Cos(a) * d, me.pos.z + Mathf.Sin(a) * d, U.R(0.3f, 3f));
                    switch (g.id)
                    {
                        case "ice": fx.Puff(at, RHex(0xffffff), 0.15f, 2.5f, new Vector3(U.R(-0.5f, 0.5f), -0.6f, U.R(-0.5f, 0.5f)), 0.2f); break; // 눈송이
                        case "lava": fx.Puff(at, RHex(0xffa040), 0.12f, 1.8f, new Vector3(0, U.R(1.5f, 3f), 0), 0.3f); break;   // 불티
                        case "dunes": fx.Puff(at, RHex(0xf5c880), 0.4f, 1.2f, new Vector3(U.R(3f, 5f), 0.3f, U.R(1f, 2f)), 2f); break; // 날리는 모래
                        case "wreck": if (U.Chance(0.3f)) fx.Puff(at, RHex(0x9ffcff), 0.12f, 0.3f, Vector3.up, 0.5f); break;        // 지지직
                        case "vein": if (U.Chance(0.5f)) fx.Puff(at, RHex(0xfff0a0), 0.12f, 0.8f, Vector3.up * 0.3f, 0.5f); break;    // 금가루 반짝
                    }
                }
            }
        }

        bool AnyLocalNear(Vector3 at, float r)
        {
            foreach (var p in players) if (!p.remote && !p.dead && p.room == null && U.DistXZ(p.pos, at) < r) return true;
            return false;
        }

        void RegSplash(Vector3 at, Color c, int n)
        {
            if (me == null || U.DistXZ(me.pos, at) > 120f) return;
            for (int i = 0; i < n; i++) fx.Puff(at + Vector3.up * 0.3f, c, U.R(0.2f, 0.45f), 0.6f, new Vector3(U.R(-3f, 3f), U.R(3f, 6f), U.R(-3f, 3f)), 0.6f);
        }

        // ---------- 지형 색 ----------
        static Color RegionTint(float x, float z, float h, float sl, Color c)
        {
            foreach (var g in Region.All)
            {
                float w = Region.W(g, x, z);
                if (w <= 0f) continue;
                float n1 = Mathf.PerlinNoise(x * 0.07f + g.idx * 31f, z * 0.07f), n2 = Mathf.PerlinNoise(x * 0.13f - 50f, z * 0.13f + g.idx * 9f);
                Color k;
                float a = w;
                switch (g.id)
                {
                    case "ice":
                        {
                            Color frost = DB.Hex(0xe9e6f8), ice = DB.Hex(0xa8dcf6), crack = DB.Hex(0x7cb6e2);
                            k = Color.Lerp(frost, ice, U.Sstep(0.5f, 0.72f, w + (n1 - 0.5f) * 0.2f));
                            float n3 = Mathf.PerlinNoise(x * 0.06f + 7f, z * 0.06f - 3f);
                            if (w > 0.6f && Mathf.Abs(n3 - 0.5f) < 0.045f) k = crack; // 얼음 금 (지형 격자보다 굵게)
                            k = Color.Lerp(k, DB.Hex(0xf8f8ff), U.Sstep(0.35f, 0.8f, sl) * 0.8f); // 비탈은 눈
                            a = U.Sstep(0f, 0.55f, w);
                            break;
                        }
                    case "geyser":
                        {
                            k = Color.Lerp(DB.Hex(0xf2ead4), DB.Hex(0xc6ead6), U.Sstep(0.45f, 0.6f, n1));
                            if (n2 > 0.68f) k = Color.Lerp(k, DB.Hex(0xf0c850), 0.75f); // 노란 광물 자국
                            k = Color.Lerp(k, DB.Hex(0xd8c8b0), U.Sstep(0.4f, 0.9f, sl) * 0.6f); // 계단 옆면
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                    case "shroomf":
                        {
                            float moss = U.Sstep(0.38f, 0.5f, n1 + w * 0.25f - 0.12f); // 흙길이 군데군데 남음
                            k = Color.Lerp(DB.Hex(0xe8a070), Color.Lerp(DB.Hex(0xa47ce6), DB.Hex(0xc59cf2), n2), moss);
                            if (n2 > 0.72f && moss > 0.5f) k = Color.Lerp(k, DB.Hex(0x9dff7a), 0.35f); // 빛나는 점
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                    case "wreck":
                        {
                            k = Color.Lerp(DB.Hex(0xeeb07a), DB.Hex(0x7a4a40), U.Sstep(0.35f, 0.9f, w + (n1 - 0.5f) * 0.3f)); // 밝은 모래 → 가운데로 갈수록 그을림
                            if (n2 > 0.66f) k = Color.Lerp(k, DB.Hex(0x5a3a38), 0.55f); // 탄 자국
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                    case "ruin":
                        {
                            k = DB.Hex(0xf1dcc2);
                            if (w > 0.55f)
                            {
                                // 큰 돌판: 판마다 살짝 다른 색
                                float tx = Mathf.Floor(x / 4.6f), tz = Mathf.Floor(z / 4.6f + Mathf.Repeat(tx, 2f) * 0.5f);
                                float hsh = Mathf.Repeat(Mathf.Sin(tx * 12.9898f + tz * 78.233f) * 43758.55f, 1f);
                                k = Color.Lerp(DB.Hex(0xf3e0c8), DB.Hex(0xd6bfa0), hsh * 0.8f);
                            }
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                    case "vein":
                        {
                            k = Color.Lerp(DB.Hex(0xc89080), DB.Hex(0xa87068), n1);
                            if (n2 > 0.72f || (sl > 0.6f && n2 > 0.58f)) k = Color.Lerp(k, DB.Hex(0xffcf3a), 0.85f); // 금빛 반점, 절벽 금 줄기
                            a = w * 0.9f;
                            break;
                        }
                    case "lava":
                        {
                            k = Color.Lerp(DB.Hex(0x766a7c), DB.Hex(0x5c5064), n1);
                            float n3 = Mathf.PerlinNoise(x * 0.06f - 20f, z * 0.06f + 11f);
                            if (Mathf.Abs(n3 - 0.5f) < 0.04f && w > 0.4f) k = DB.Hex(0xffa030); // 빛나는 금
                            if (Region.LavaDist(x, z) < Region.LavaW + 0.9f) k = DB.Hex(0xff8a20); // 용암 줄기 가장자리
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                    default:
                        {
                            float rip = Mathf.Sin((x * 0.75f + z * 0.66f) * 0.45f + n1 * 6f);
                            k = Color.Lerp(DB.Hex(0xf6c472), DB.Hex(0xe8a85a), U.Sstep(0.4f, 0.9f, rip)); // 바람 물결
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                }
                c = Color.Lerp(c, k, a);
            }
            return c;
        }
    }
}
