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
        public static readonly List<List<Vector2>> LavaPaths = new List<List<Vector2>>(); // 매끈하게 다듬은 용암 줄기 (그리기용, 조각과 같은 선)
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
            All.Clear(); Circs.Clear(); Lava.Clear(); LavaPaths.Clear(); veinDef = null;
            foreach (var s in spots)
            {
                switch (s.id)
                {
                    case "ice": Add("ice", L.T("빙원"), L.T("매끈한 얼음은 미끄러워요! 얼음 결정을 드릴로 캐면 사파이어"), s.x, s.z, 48f); break;
                    case "geyser": Add("geyser", L.T("온천 분지"), L.T("따뜻해서 산소가 덜 닳고, 온천물에 들어가면 산소가 차요. 노란 결정은 금·은"), s.x, s.z, 40f); break;
                    case "shroomf": Add("shroomf", L.T("버섯 숲"), L.T("말랑한 바닥이라 점프가 높아요. 빛버섯은 에메랄드, 파란 포자는 산소"), s.x, s.z, 44f); break;
                    case "wreck": Add("wreck", L.T("고철 지대"), L.T("탈것 배터리가 천천히 차요 (충전 발판은 빨리). 고철 더미는 금속 광석"), s.x, s.z, 42f); break;
                    case "ruin": Add("ruin", L.T("고대 유적"), L.T("돌 바닥 위에선 빨라져요. 항아리를 캐면 뭐가 나올지 몰라요"), s.x, s.z, 42f); break;
                    case "vein": Add("vein", L.T("노천 광맥"), L.T("여기선 드릴이 빨라요. 금 덩어리를 캐요"), s.x, s.z, 42f); break;
                }
            }
            Add("lava", L.T("용암 균열대"), L.T("산소가 빨리 닳아요! 용암 줄기와 튀는 용암 조심. 흑요석은 금·에메랄드·다이아"), Mathf.Cos(4.1f) * 150f, Mathf.Sin(4.1f) * 150f, 38f);
            Add("dunes", L.T("모래 사구"), L.T("모래라 조금 느려요. 소용돌이 유사에 빠지면 점프! 보물 상자엔 뭐든 들어 있어요"), Mathf.Cos(0.95f) * 150f, Mathf.Sin(0.95f) * 150f, 36f);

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
                    // 화산(가운데)에서 바깥으로 구불구불 흘러내림 → 꺾인 점을 곡선으로 다듬음
                    float a = k / 5f * Mathf.PI * 2f + R(-0.3f, 0.3f), x = lv.x + Mathf.Cos(a) * 4.5f, z = lv.z + Mathf.Sin(a) * 4.5f;
                    int n = 9 + rnd.Next(5);
                    var raw = new List<Vector2> { new Vector2(x, z) };
                    for (int s = 0; s < n; s++)
                    {
                        a += R(-0.45f, 0.45f);
                        x += Mathf.Cos(a) * 2.4f; z += Mathf.Sin(a) * 2.4f;
                        raw.Add(new Vector2(x, z));
                    }
                    var path = new List<Vector2>();
                    for (int i = 0; i < raw.Count - 1; i++)
                    {
                        Vector2 p0 = raw[Mathf.Max(0, i - 1)], p1 = raw[i], p2 = raw[i + 1], p3 = raw[Mathf.Min(raw.Count - 1, i + 2)];
                        for (int q = 0; q < 4; q++)
                        {
                            float t = q / 4f, t2 = t * t, t3 = t2 * t; // 캣멀롬 곡선
                            path.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                        }
                    }
                    path.Add(raw[raw.Count - 1]);
                    LavaPaths.Add(path);
                    for (int i = 0; i < path.Count - 1; i++) Lava.Add(new Vector4(path[i].x, path[i].y, path[i + 1].x, path[i + 1].y));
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

        // ---------- 보로노이 (판 무늬: 얼음 판, 용암 현무암 판) ----------
        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + 362437);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        // edge: 판 경계까지 대략 거리(m), id: 판마다 0~1
        public static void Vor(float x, float z, float cell, out float edge, out float id)
        {
            float gx = x / cell, gz = z / cell;
            int ix = Mathf.FloorToInt(gx), iz = Mathf.FloorToInt(gz);
            float f1 = 9f, f2 = 9f; id = 0f;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = ix + dx, cz = iz + dz;
                    float px = cx + 0.12f + 0.76f * Hash(cx, cz), pz = cz + 0.12f + 0.76f * Hash(cx + 17, cz - 31);
                    float d = Mathf.Sqrt((gx - px) * (gx - px) + (gz - pz) * (gz - pz));
                    if (d < f1) { f2 = f1; f1 = d; id = Hash(cx * 3 + 5, cz * 7 - 2); }
                    else if (d < f2) f2 = d;
                }
            edge = (f2 - f1) * cell * 0.5f;
        }

        // 지형 정점 빛 (1 = 안 빛남, 0에 가까울수록 자기 색으로 빛남. DopaminToon 정점 알파)
        public static float Glow(float x, float z)
        {
            var g = Get("lava");
            if (g == null) return 1f;
            float w = W(g, x, z);
            if (w <= 0.05f) return 1f;
            float halo = 1f - U.Sstep(LavaW * 0.8f, LavaW + 1.8f, LavaDist(x, z)); // 용암 줄기 옆 바닥만 은은하게 (가는 금 무늬는 격자에 계단져 보여서 뺌)
            return 1f - halo * 0.35f;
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
                    case "lava":
                        {
                            h = Mathf.Lerp(h, Terrace(h, 2.6f), w * 0.75f);
                            float e, id; Vor(x, z, 5.5f, out e, out id);
                            float ld = LavaDist(x, z), bank = U.Sstep(LavaW, LavaW + 2.2f, ld);
                            h += w * bank * (0.25f + id * 0.5f) * U.Sstep(0.3f, 1.4f, e);  // 현무암 판은 볼록 (경계는 완만하게)
                            break;
                        }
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

        // 언덕·절벽(지형 특징)까지 다 얹은 뒤의 모양: 노천 광맥 언덕을 층층이 깎인 바위 절벽으로
        static RegionDef veinDef;
        public static float Post(float x, float z, float h)
        {
            if (veinDef == null || veinDef.id != "vein") { veinDef = Get("vein"); if (veinDef == null) return h; }
            float w = W(veinDef, x, z);
            if (w <= 0f) return h;
            float t = h / 2.4f, fl = Mathf.Floor(t);
            float th = (fl + U.Sstep(0.15f, 0.55f, t - fl)) * 2.4f; // 턱은 넓게, 벽은 가파르게
            return Mathf.Lerp(h, th, w * 0.9f);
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
            var g = Get("lava");
            if (g == null || Mathf.Abs(x - g.x) > g.r * 1.2f || Mathf.Abs(z - g.z) > g.r * 1.2f) return best; // 멀면 바로 끝 (줄기는 화산 근처에만)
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
                p.iceK = p.regId == "ice" && !p.riding ? U.Sstep(0.42f, 0.62f, w) : 0f;
                // 잠김: 온천물 / 유사
                var c = p.onGround ? Region.CircAt(p.pos.x, p.pos.z) : null;
                float before = p.sink;
                if (c != null && c.kind == "pool")
                {
                    p.sink = Mathf.MoveTowards(p.sink, RegCfg.PoolSink, dt * 3f);
                    p.o2 = Mathf.Min(100f, p.o2 + RegCfg.PoolO2 * dt);
                    if (before < 0.05f) { RegSplash(p.pos, RHex(0xbff8f4), 8); if (p == me) Toast(L.T("온천 퐁당! 따뜻해서 산소가 차요")); }
                }
                else if (c != null && c.kind == "sand")
                {
                    p.sink = Mathf.Min(RegCfg.SandSinkMax, p.sink + RegCfg.SandSinkRate * dt);
                    if (before < 0.05f) { RegSplash(p.pos, RHex(0xf5c070), 6); if (p == me) Toast(L.T("유사에 빠졌어요! 점프로 빠져나와요"), 1); }
                    if (U.Chance(dt * 6f)) Vfx("smoke", p.pos + new Vector3(U.R(-0.5f, 0.5f), 0.1f, U.R(-0.5f, 0.5f)), Vector3.up * 0.6f, new Color(0.91f, 0.69f, 0.38f, 0.7f), U.R(0.6f, 1f), 0.8f);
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
                        Hop(p, 10f, RegCfg.LavaO2Hit, away, L.T("앗 뜨거! 산소 -") + (int)RegCfg.LavaO2Hit);
                        RegSplash(p.pos, RHex(0xffa030), 8);
                    }
                }
                // 고철 지대: 탈것 배터리 충전
                if (p.regId == "wreck" && p.veh != null)
                {
                    bool onPad = hasPad && U.DistXZ(p.pos, chargePad) < 3f;
                    float rate = onPad ? 1f / RegCfg.PadCharge : w > 0.4f ? 1f / RegCfg.WreckCharge : 0f;
                    if (rate > 0f) foreach (var kv in p.veh) kv.Value.bat = Mathf.Min(1f, kv.Value.bat + dt * rate);
                    if (onPad && p == me && U.Chance(dt * 6f)) Vfx("sparkF", chargePad + new Vector3(U.R(-1.5f, 1.5f), U.R(0.5f, 2f), U.R(-1.5f, 1.5f)), Random.insideUnitSphere * 3f, RHex(0x9ffcff), U.R(0.08f, 0.14f), 0.3f);
                }
                // 포자 주머니: 닿으면 산소
                if (p.regId == "shroomf")
                    foreach (var pod in pods)
                    {
                        if (pod.cd > 0f || U.DistXZ(p.pos, pod.p) > 1.6f) continue;
                        pod.cd = RegCfg.PodRegrow; pod.t.gameObject.SetActive(false);
                        p.o2 = Mathf.Min(100f, p.o2 + RegCfg.PodO2);
                        RegSplash(pod.p, RHex(0x9fe8ff), 12);
                        if (p == me) { Sfx.Pick(); Toast(L.T("포자 주머니 펑! 산소 +") + (int)RegCfg.PodO2, 2); }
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
                                bt.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
                {
                    Vector3 vp = v.p + new Vector3(U.R(-0.3f, 0.3f), on ? U.R(0f, 2f) : 0f, U.R(-0.3f, 0.3f)), vv = new Vector3(U.R(-0.5f, 0.5f), on ? U.R(5f, 9f) : U.R(1f, 2f), U.R(-0.5f, 0.5f));
                    if (v.lava) { Vfx("smoke", vp, vv * 0.6f, new Color(0.85f, 0.8f, 0.78f, 0.55f), U.R(1.4f, 2.4f), 2.4f, U.R(0, 360), U.R(-30, 30)); if (U.Chance(0.6f)) Vfx("ember", vp, vv + Random.insideUnitSphere * 2f, RHex(0xffb040), U.R(0.1f, 0.18f), 1.2f); }
                    else Vfx("smoke", vp, vv * 0.7f, new Color(1f, 1f, 1f, on ? 0.75f : 0.5f), on ? U.R(1.6f, 2.6f) : U.R(1f, 1.6f), 2f, U.R(0, 360), U.R(-30, 30));
                }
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
                        if (U.DistXZ(p.pos, b.p) < 1.6f) { p.lavaCd = 1f; Hop(p, 9f, RegCfg.BlobO2Hit, p.pos - b.p, L.T("튀는 용암에 맞았어요! 산소 -") + (int)RegCfg.BlobO2Hit); }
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
                        case "ice": for (int i = 0; i < 3; i++) Vfx("snow", at + Random.insideUnitSphere * 6f + Vector3.up * 4f, new Vector3(U.R(-0.5f, 0.5f), -0.8f, U.R(-0.5f, 0.5f)), Color.white, U.R(0.15f, 0.3f), 4f, U.R(0, 360), U.R(-60, 60)); if (U.Chance(0.4f)) Vfx("star", at, Vector3.zero, RHex(0xc8f4ff), U.R(0.3f, 0.6f), 0.5f, U.R(0, 360)); break; // 눈송이 + 얼음 반짝
                        case "lava": for (int i = 0; i < 2; i++) Vfx("ember", at, new Vector3(U.R(-0.4f, 0.4f), U.R(1.5f, 3f), U.R(-0.4f, 0.4f)), RHex(0xffa040), U.R(0.08f, 0.15f), 2f); break;   // 불티
                        case "dunes": Vfx("smoke", at, new Vector3(U.R(3f, 5f), 0.3f, U.R(1f, 2f)), new Color(0.96f, 0.78f, 0.5f, 0.45f), U.R(1.2f, 2f), 1.6f, U.R(0, 360), 20f); break; // 날리는 모래
                        case "wreck": if (U.Chance(0.3f)) Vfx("sparkF", at, Random.insideUnitSphere * 3f, RHex(0x9ffcff), 0.1f, 0.25f); break;        // 지지직
                        case "vein": if (U.Chance(0.6f)) Vfx("star", at, Vector3.zero, RHex(0xffe070), U.R(0.25f, 0.5f), 0.6f, U.R(0, 360)); break;    // 금가루 반짝
                        case "shroomf": Vfx("glow", at, new Vector3(U.R(-0.2f, 0.2f), U.R(0.3f, 0.7f), U.R(-0.2f, 0.2f)), U.Chance(0.5f) ? new Color(0.62f, 1f, 0.45f, 0.8f) : new Color(1f, 0.6f, 0.9f, 0.8f), U.R(0.25f, 0.45f), 3f); break; // 떠다니는 포자
                        case "geyser": if (U.Chance(0.5f)) Vfx("smoke", at, Vector3.up * 0.8f, new Color(1f, 1f, 1f, 0.35f), U.R(1.5f, 2.5f), 2.5f, U.R(0, 360), 15f); break; // 김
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
            for (int i = 0; i < n; i++) Vfx("spark", at + Vector3.up * 0.3f, new Vector3(U.R(-3f, 3f), U.R(3f, 6f), U.R(-3f, 3f)), c, U.R(0.12f, 0.22f), 0.6f);
            Vfx("smoke", at + Vector3.up * 0.4f, Vector3.up, new Color(c.r, c.g, c.b, 0.5f), 1.2f, 0.8f);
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
                            float e, id; Region.Vor(x, z, 4.5f, out e, out id);
                            Color plate = Color.Lerp(DB.Hex(0x96cdf0), DB.Hex(0xb6e0f8), id);
                            Color frost = Color.Lerp(DB.Hex(0xeceaf8), DB.Hex(0xd6d2ee), n1);
                            float iceK = U.Sstep(0.42f, 0.62f, w + (n1 - 0.5f) * 0.2f);
                            plate = Color.Lerp(plate, DB.Hex(0xd8eefc), (1f - U.Sstep(0.1f, 1.1f, e)) * 0.55f); // 판 가장자리는 부드럽게 하얘짐 (가는 선은 격자에 계단져 보여서)
                            k = Color.Lerp(frost, plate, iceK);
                            k = Color.Lerp(k, DB.Hex(0xfafaff), U.Sstep(0.5f, 1.0f, sl) * 0.8f); // 가파른 비탈은 눈
                            if (iceK < 0.5f && n2 > 0.62f) k = Color.Lerp(k, DB.Hex(0xffffff), 0.6f); // 눈 무더기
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
                            k = Color.Lerp(DB.Hex(0xf1dcc2), DB.Hex(0xe8cfae), n1);
                            k = Color.Lerp(k, DB.Hex(0xd6bc98), U.Sstep(0.45f, 0.8f, n2) * 0.5f); // 모래 먼지가 넓게 번짐 (돌판은 소품으로 깖)
                            a = U.Sstep(0f, 0.6f, w);
                            break;
                        }
                    case "vein":
                        {
                            // 따뜻한 흙바닥 + 넓게 번지는 금가루 빛 (금 무늬는 바닥에 긋지 않고 바위·금덩이 소품으로)
                            k = Color.Lerp(DB.Hex(0xeca870), DB.Hex(0xdc9468), n1);                    // 주황 모래 바닥
                            k = Color.Lerp(k, DB.Hex(0xf2c07a), U.Sstep(0.5f, 0.85f, n2) * 0.4f);      // 금가루 빛
                            k = Color.Lerp(k, Color.Lerp(DB.Hex(0xb0848c), DB.Hex(0x96707e), n2), U.Sstep(0.35f, 0.9f, sl)); // 절벽은 보랏빛 바위
                            a = U.Sstep(0f, 0.6f, w) * 0.9f;
                            break;
                        }
                    case "lava":
                        {
                            // 현무암 판: 판마다 살짝 다른 색, 가장자리로 갈수록 부드럽게 어두워짐 (선으로 긋지 않음)
                            float e, id; Region.Vor(x, z, 5.5f, out e, out id);
                            k = Color.Lerp(DB.Hex(0x7a6e82), DB.Hex(0x8e8296), id * 0.7f + n1 * 0.3f);
                            k = Color.Lerp(k, DB.Hex(0x5e5268), (1f - U.Sstep(0.1f, 1.3f, e)) * 0.45f);
                            k = Color.Lerp(k, DB.Hex(0x5a4e62), U.Sstep(0.45f, 1.1f, sl) * 0.5f);      // 비탈은 진하게
                            float halo = 1f - U.Sstep(Region.LavaW * 0.8f, Region.LavaW + 1.8f, Region.LavaDist(x, z));
                            k = Color.Lerp(k, DB.Hex(0xd8582a), halo * 0.8f);                   // 용암 옆은 달궈진 주황
                            k = Color.Lerp(k, DB.Hex(0xe0844a), (1f - U.Sstep(0.3f, 0.6f, w)) * U.Sstep(0.4f, 0.75f, n2) * 0.6f); // 바깥은 주황 흙 섞임
                            a = U.Sstep(0f, 0.55f, w);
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
