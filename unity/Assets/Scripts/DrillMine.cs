using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 드릴로 직접 캐기 ----------
    // 황무지 광석 · 노천 광맥 광석 · 유성 덩이는 옆에 가서 드릴 키(기본 R)를 꾹 눌러야 캐짐.
    //  - 누르면 단축칸이 자동으로 드릴로 바뀜. 드릴을 앞으로 겨누고 덜덜 떨며 날이 돌아감
    //  - 진행 막대가 차면 1개 획득 (좋은 광석일수록 조금 오래). 유성 큰 덩이는 4번 캐야 다 나옴
    //  - 드릴 스킨마다 캘 때 효과(불꽃/눈/거품/번개/불길…)와 소리가 다름. 단계 높은 스킨일수록 화려함
    //  - 광산 슬롯에는 아무 영향 없음 (슬롯은 운)
    //  - 온라인: 참가자는 다 캐면 방장에게 기존 "주울게"(C_PICK / C_CLAIM) 요청. 캐는 모습은 상태 플래그로 모두에게 보임
    //  - 봇: 광석/유성에 도착하면 서서 캠 (난이도별 속도 BotCfg.DrillSpeed)
    public partial class Miner
    {
        public bool drilling;      // 지금 드릴 키를 누르고 있음 (온라인으로도 보냄)
        public object drillTgt;    // 캐는 대상 (Node / Gem / Chunk)
        public float drillT, drillFxAcc, drillSndAcc;
        public Transform handDrill; public string handDrillKey; // 다른 사람 손에 보이는 드릴
        public Transform glowT; public Light glowL;                // 드릴 끝 빛
        public bool drillFxSeen;                                     // 이번 프레임에 효과를 그렸는지 (빛 끄기용)
        public int drillCombo; public float drillLastHit = -99f;     // 연속 캐기 콤보
    }

    static class DrillExt
    {
        // null 안전하게 한 줄로 설정 (DSpawn 이 개수 제한에 걸리면 null)
        public static void Let<T>(this T x, System.Action<T> f) where T : class { if (x != null) f(x); }
    }

    // 드릴 스킨별 캐기 효과
    public class DrillFxDef
    {
        public string style;   // spark candy neon frost rainbow bee gold bubble steam zap prism fire star
        public Color[] cols;   // 튀는 것 색
        public float pitch;    // 드릴 소리 높이(Hz)
        public int wave;       // 0 sine 1 square 2 saw 3 triangle
        public string label;   // 꾸미기 설명용
        public DrillFxDef(string style, float pitch, int wave, string label, params uint[] c)
        {
            this.style = style; this.pitch = pitch; this.wave = wave; this.label = label;
            cols = new Color[c.Length];
            for (int i = 0; i < c.Length; i++) cols[i] = DB.Hex(c[i]);
        }
    }

    public static class DrillFx
    {
        public static readonly Dictionary<string, DrillFxDef> Defs = new Dictionary<string, DrillFxDef>
        {
            { "drill_base",    new DrillFxDef("spark",   170f, 2, "주황 불티",                 0xffc04d, 0xff8a2a, 0xfff2c0) },
            { "drill_candy",   new DrillFxDef("candy",   300f, 3, "사탕 가루와 하트",           0xff4d6d, 0xffffff, 0x7fe8c8, 0xff9ac0) },
            { "drill_neon",    new DrillFxDef("neon",    260f, 1, "빛줄기 불티 (하늘·분홍)",    0x5cfff0, 0xff5af0, 0xffffff) },
            { "drill_ice",     new DrillFxDef("frost",   340f, 3, "눈송이와 서리 김",           0xe8fbff, 0x9fd8ff, 0xffffff) },
            { "drill_rainbow", new DrillFxDef("rainbow", 280f, 0, "무지개 반짝이",              0xff5a5a, 0xffb84d, 0xffe45c, 0x6ae86a, 0x5ab0ff, 0xb89aff) },
            { "drill_bee",     new DrillFxDef("bee",     220f, 1, "꽃가루 + 꿀방울 + 윙윙",     0xffd23c, 0xffb03a, 0x2a2438, 0xfff6c0) },
            { "drill_gold",    new DrillFxDef("gold",    240f, 0, "금가루 + 튀는 동전",         0xffc93c, 0xfff2a0, 0xff3a5a) },
            { "drill_shark",   new DrillFxDef("bubble",  150f, 0, "물보라 거품",                0x5ab8ff, 0xe6fbff, 0x6a8ab8, 0xffffff) },
            { "drill_steam",   new DrillFxDef("steam",   120f, 2, "칙칙 증기 + 황동 불티",      0xf0f0f0, 0xc8c0d8, 0xe0b870, 0xff6a3a) },
            { "drill_plasma",  new DrillFxDef("zap",     200f, 2, "보라 번개 + 전기 고리",      0xc06aff, 0xe8c0ff, 0x5cfff0, 0xffffff) },
            { "drill_crystal", new DrillFxDef("prism",   420f, 3, "보석 조각 + 무지개빛",       0xff9ae8, 0x9ff4ff, 0xffffff, 0xffd0f4) },
            { "drill_dragon",  new DrillFxDef("fire",    110f, 2, "불길 + 불티 회오리",         0xff5a1a, 0xffb03a, 0xffe45c, 0xc02a3a) },
            { "drill_galaxy",  new DrillFxDef("star",    330f, 0, "별가루 + 도는 작은 행성",    0xfff38a, 0xff8ad8, 0x8a7ad0, 0xffffff) },
        };
        public static DrillFxDef Of(string id) { DrillFxDef d; return id != null && Defs.TryGetValue(id, out d) ? d : Defs["drill_base"]; }
        public static int TierOf(string id) { var it = Cos.Item(id); return it == null ? 0 : it.Tier; }

        // 광석마다 캐는 시간(초). 좋은 광석일수록 조금 오래
        public static float Need(string ore)
        {
            switch (ore)
            {
                case "cu": return 0.7f;
                case "ag": return 0.85f;
                case "au": return 1.0f;
                case "sap": return 1.2f;
                case "eme": return 1.4f;
                case "dia": return 1.7f;
                case "met": return 0.8f;
            }
            return 1f;
        }
        public const float Reach = 2.4f, ReachBig = 3.1f;
    }

    public partial class Game
    {
        float drillWarn;

        // ---------- 대상 찾기 ----------
        object FindDrillTarget(Miner p, out Vector3 at, out string ore)
        {
            object best = null; float bd = 1e9f; at = Vector3.zero; ore = null;
            foreach (var n in nodes)
            {
                if (!n.alive || n.t == null) continue;
                float d = U.DistXZ(p.pos, n.t.position);
                if (d < DrillFx.Reach && d < bd) { bd = d; best = n; at = n.t.position; ore = n.k; }
            }
            foreach (var g in gems)
            {
                if (!g.alive || g.t == null) continue;
                float d = U.DistXZ(p.pos, g.p);
                if (d < DrillFx.Reach && d < bd) { bd = d; best = g; at = g.p; ore = g.k; }
            }
            foreach (var ck in chunks)
            {
                if (ck.t == null || ck.n <= 0) continue;
                float d = U.DistXZ(p.pos, ck.t.position) - (ck.big ? DrillFx.ReachBig - DrillFx.Reach : 0f);
                if (d < DrillFx.Reach && d < bd) { bd = d; best = ck; at = ck.t.position; ore = "met"; }
            }
            return best;
        }
        public object DrillTargetFor(Miner p) { Vector3 a; string o; return FindDrillTarget(p, out a, out o); }

        float DrillSpeedOf(Miner p) { return p.isBot ? BotCfg.DrillSpeed[Mathf.Clamp(BotLv, 0, 2)] : 1f; }

        // ---------- 매 프레임 ----------
        void UpdateDrilling(float dt)
        {
            drillWarn -= dt;
            foreach (var p in players) p.drillFxSeen = false;
            UpdateDrillingInner(dt);
            foreach (var p in players) if (!p.drillFxSeen) DrillGlow(p, Vector3.zero, false, null, 0, false); // 안 캐면 빛 끔
            UpdateDParts(dt);
        }

        void UpdateDrillingInner(float dt)
        {
            foreach (var p in players)
            {
                if (p.dead || p.room != null) { p.drilling = false; p.drillTgt = null; p.drillT = 0f; UpdateHandDrill(p, dt); continue; }
                if (p.remote)
                {
                    // 다른 컴퓨터 사람: 캐는 모습만 (실제 캐기는 그 사람 컴퓨터가 함)
                    if (p.drilling)
                    {
                        Vector3 a; string o;
                        var tg = FindDrillTarget(p, out a, out o);
                        Vector3 tip = tg != null ? DrillTip(p, a) : p.pos + p.tr.forward * 1.5f + Vector3.up * 0.7f;
                        DrillFxStep(p, tip, tg != null, o != null ? DB.Ore(o).col : DB.Hex(0x8a7a6a), dt);
                    }
                    UpdateHandDrill(p, dt);
                    continue;
                }
                bool want;
                if (p == me)
                {
                    want = !panelOpen && !menuOpen && !keyMenuOpen && me.stun <= 0f && Keys.Held("drill");
                    if (want && Keys.Down("drill"))
                    {
                        int di = me.hotbar.IndexOf("drill");
                        if (di >= 0 && me.hotSel != di) { me.hotSel = di; Sfx.Tick(); } // 누르면 드릴을 손에 듦
                    }
                    if (want && me.riding) { if (Keys.Down("drill")) Toast("탈것에서 내려야 드릴을 쓸 수 있어요 (" + Keys.Name("use") + ")", 1); want = false; }
                }
                else want = p.isBot && p.ai != null && (p.ai.s == "node" || p.ai.s == "meteor" || p.ai.s == "meteorWait");
                DrillStep(p, want, dt);
                UpdateHandDrill(p, dt);
            }
        }

        Vector3 DrillTip(Miner p, Vector3 at)
        {
            Vector3 toP = p.pos - at; toP.y = 0f;
            return at + (toP.sqrMagnitude > 0.01f ? toP.normalized * 0.4f : Vector3.zero) + Vector3.up * 0.1f;
        }

        void DrillStep(Miner p, bool want, float dt)
        {
            Vector3 at = Vector3.zero; string ore = null;
            object tg = want ? FindDrillTarget(p, out at, out ore) : null;
            if (p.isBot && want && tg == null) want = false; // 봇은 대상 없으면 안 돌림
            p.drilling = want;
            if (tg != p.drillTgt) { p.drillT = 0f; p.drillTgt = tg; }
            if (!want) { p.drillT = 0f; p.drillTgt = null; return; }
            if (tg == null)
            {
                // 허공에 드릴: 살짝 먼지만. 처음 한 번 안내
                if (p == me && Keys.Down("drill") && !NearDrillable(me, 7f)) Toast("근처에 캘 게 없어요. 황무지 광석 · 노천 광맥 · 유성 덩이 옆에서 꾹!");
                DrillFxStep(p, p.pos + p.tr.forward * 1.5f + Vector3.up * 0.7f, false, DB.Hex(0x8a7a6a), dt);
                return;
            }
            // 대상 쪽으로 몸 돌리기
            float ty = Mathf.Atan2(at.x - p.pos.x, at.z - p.pos.z) * Mathf.Rad2Deg;
            p.yaw = Mathf.LerpAngle(p.yaw, ty, Mathf.Min(1f, dt * 10f));
            Vector3 tip = DrillTip(p, at);
            Color oc = DB.Ore(ore).col;
            if (p.BagCount() >= p.cap)
            {
                p.drillT = 0f;
                if (p == me && drillWarn <= 0f) { drillWarn = 3f; Toast("가방이 꽉 찼어요. 상인에게 팔고 오세요", 1); }
                DrillFxStep(p, tip, false, oc, dt);
                return;
            }
            p.drillT += dt * DrillSpeedOf(p);
            DrillFxStep(p, tip, true, oc, dt);
            // 대상이 덜덜 떨림
            var tt = DrillTargetTr(tg);
            if (tt != null)
            {
                float k = p.drillT / DrillFx.Need(ore);
                tt.position += Vector3.up * U.R(-0.06f, 0.06f) * (0.5f + k);
                tt.rotation *= Quaternion.Euler(U.R(-6f, 6f) * k, U.R(-6f, 6f) * k, 0f);
            }
            if (p == me) shake = Mathf.Max(shake, 0.05f);
            if (p.drillT >= DrillFx.Need(ore))
            {
                p.drillT = 0f;
                DrillBreakFx(p, at, oc);
                DrillCollect(p, tg);
            }
        }

        Transform DrillTargetTr(object tg)
        {
            var n = tg as Node; if (n != null) return n.t;
            var g = tg as Gem; if (g != null) return g.t;
            var c = tg as Chunk; if (c != null) return c.t;
            return null;
        }

        bool NearDrillable(Miner p, float r)
        {
            foreach (var n in nodes) if (n.alive && n.t != null && U.DistXZ(p.pos, n.t.position) < r) return true;
            foreach (var g in gems) if (g.alive && g.t != null && U.DistXZ(p.pos, g.p) < r) return true;
            foreach (var c in chunks) if (c.t != null && U.DistXZ(p.pos, c.t.position) < r) return true;
            return false;
        }

        // ---------- 다 캤을 때: 기존 줍기 규칙 그대로 (온라인은 방장에게 요청) ----------
        void DrillCollect(Miner p, object tg)
        {
            var n = tg as Node;
            if (n != null)
            {
                int idx = nodes.IndexOf(n);
                if (Net.IsClientOnly) { if (p == me) ClaimPick(0, idx, n.k, ref n.warnT); return; }
                if (p.AddOre(n.k, 1) > 0)
                {
                    n.alive = false; n.respawn = 60f; n.t.gameObject.SetActive(false);
                    NetPickSync(0, idx);
                    if (p == me) { Sfx.Pick(); Toast("+1 " + DB.Ore(n.k).name); }
                }
                return;
            }
            var g = tg as Gem;
            if (g != null)
            {
                int idx = gems.IndexOf(g);
                if (Net.IsClientOnly) { if (p == me) { float w = 0f; ClaimPick(1, idx, g.k, ref w); } return; }
                if (p.AddOre(g.k, 1) > 0)
                {
                    g.alive = false; g.respawn = 50f; g.t.gameObject.SetActive(false);
                    NetPickSync(1, idx);
                    if (p == me) { Sfx.Pick(); Toast("+1 " + DB.Ore(g.k).name + " (노천 광맥)"); }
                }
                return;
            }
            var ck = tg as Chunk;
            if (ck != null)
            {
                if (Net.IsClientOnly) { if (p == me) ClaimChunk(ck, 1); return; }
                int got = p.AddOre("met", 1); // 드릴 한 번에 1개 (큰 덩이는 4번)
                if (got <= 0) return;
                ck.n -= got;
                if (p == me) { Sfx.Coin(); Toast("운석 +1" + (ck.n > 0 ? " (덩이에 " + ck.n + "개 남음)" : "!"), 2); }
                else if (U.DistXZ(me.pos, p.pos) < 60f) Toast(p.name + "이(가) 운석을 캤어요");
                if (ck.n <= 0) { Destroy(ck.t.gameObject); chunks.Remove(ck); }
                else if (ck.big) ck.t.localScale = Vector3.one * (0.9f + 0.9f * ck.n / 4f); // 캘수록 작아짐
            }
        }

        // ---------- 드릴 자세 ----------
        // 모델은 날이 아래(-Y)를 보게 만들어져 있음 → X축 -70도 돌리면 앞쪽 아래를 겨눔
        void PoseDrilling(Transform t, Miner p, float dt)
        {
            bool hit = p.drillTgt != null;
            float j = hit ? 0.045f : 0.015f;
            t.localPosition = new Vector3(0.55f, 0.85f + (p.riding ? RideLift(p.rideId) : 0f), 0.75f) + new Vector3(U.R(-j, j), U.R(-j, j), U.R(-j, j));
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(-70f + U.R(-2f, 2f), -12f, 0f), Mathf.Min(1f, dt * 14f));
            var bit = t.Find("bit");
            if (bit != null) bit.localRotation = Quaternion.Euler(0, T * (hit ? 2100f : 1300f), 0);
        }

        // 다른 사람(봇/온라인) 손에 보이는 드릴: 캘 때만 꺼냄
        void UpdateHandDrill(Miner p, float dt)
        {
            if (p == me || p.tr == null) return;
            bool show = p.drilling && !p.dead && p.room == null;
            if (!show) { if (p.handDrill != null && p.handDrill.gameObject.activeSelf) p.handDrill.gameObject.SetActive(false); return; }
            string key = p.look != null ? p.look.drill : "drill_base";
            if (p.handDrill == null || p.handDrillKey != key)
            {
                if (p.handDrill != null) Destroy(p.handDrill.gameObject);
                p.handDrill = new GameObject("hand_drill").transform;
                p.handDrill.SetParent(p.tr, false);
                CosBuild.Drill(key, p.handDrill);
                p.handDrillKey = key;
            }
            if (!p.handDrill.gameObject.activeSelf) p.handDrill.gameObject.SetActive(true);
            PoseDrilling(p.handDrill, p, dt);
        }

        // ---------- 캐는 중 효과 (스킨별, 모양이 다른 파티클 + 빛 + 콤보) ----------
        // 모양 파티클: 불티 줄기 / 하트 / 사탕 / 링 / 눈송이 / 얼음 조각 / 별 / 꿀 육각 / 꿀벌 / 동전 / 거품 / 물방울
        //             / 톱니 / 증기 구름 / 번개 / 보석 / 불꽃 / 작은 행성. 스킨마다 다른 조합·움직임
        class DPart { public Transform t; public Vector3 v, spin; public float life, max, drag, grav, s0, wob; public int mode; public Vector3 c; public float orbR, orbA, orbS; }
        readonly List<DPart> dparts = new List<DPart>();
        static Material glowMat;
        public const int DPartCap = 450;

        // mode 0 굴러가며 작아짐, 1 속도 방향으로 늘어난 줄기, 2 흔들흔들 떠다님, 3 중심 둘레를 돎, 4 반짝(짧게 커졌다 사라짐), 5 링 퍼짐
        DPart DSpawn(Transform t, Vector3 at, Vector3 v, float life, float size, int mode, float grav = 0f, float drag = 0f)
        {
            if (dparts.Count >= DPartCap) { Destroy(t.gameObject); return null; }
            t.SetParent(world, true); t.position = at; t.localScale = Vector3.one * size;
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mode != 1) t.rotation = Random.rotation;
            var d = new DPart { t = t, v = v, life = life, max = life, s0 = size, mode = mode, grav = grav, drag = drag, spin = Random.insideUnitSphere * 400f, wob = Random.value * 10f };
            dparts.Add(d); return d;
        }

        void UpdateDParts(float dt)
        {
            for (int i = dparts.Count - 1; i >= 0; i--)
            {
                var d = dparts[i];
                d.life -= dt;
                if (d.t == null || d.life <= 0f) { if (d.t != null) Destroy(d.t.gameObject); dparts.RemoveAt(i); continue; }
                float k = 1f - d.life / d.max;
                float pop = k < 0.12f ? Mathf.SmoothStep(0.2f, 1.2f, k / 0.12f) : k < 0.22f ? Mathf.Lerp(1.2f, 1f, (k - 0.12f) / 0.1f) : k > 0.7f ? Mathf.Lerp(1f, 0f, (k - 0.7f) / 0.3f) : 1f;
                d.v.y -= d.grav * dt;
                d.v *= 1f - Mathf.Min(1f, d.drag * dt);
                switch (d.mode)
                {
                    case 1: // 줄기
                        d.t.position += d.v * dt;
                        if (d.v.sqrMagnitude > 0.01f) d.t.rotation = Quaternion.LookRotation(d.v);
                        d.t.localScale = new Vector3(d.s0 * (1f - k), d.s0 * (1f - k), d.s0 * (1.5f + d.v.magnitude * 0.35f));
                        break;
                    case 2: // 흔들흔들
                        d.t.position += (d.v + new Vector3(Mathf.Sin(T * 5f + d.wob), 0, Mathf.Cos(T * 4f + d.wob)) * 0.9f) * dt;
                        d.t.rotation *= Quaternion.Euler(d.spin * 0.25f * dt);
                        d.t.localScale = Vector3.one * d.s0 * pop;
                        break;
                    case 3: // 돎
                        d.orbA += d.orbS * dt; d.c += d.v * dt;
                        d.t.position = d.c + new Vector3(Mathf.Cos(d.orbA), Mathf.Sin(d.orbA * 0.5f) * 0.25f, Mathf.Sin(d.orbA)) * d.orbR * (1f + k * 0.6f);
                        d.t.rotation *= Quaternion.Euler(0, 200f * dt, 0);
                        d.t.localScale = Vector3.one * d.s0 * pop;
                        break;
                    case 4: // 반짝
                        d.t.position += d.v * dt;
                        d.t.localScale = Vector3.one * d.s0 * Mathf.Sin(k * Mathf.PI) * 1.3f;
                        if (U.Chance(0.5f)) d.t.rotation = Random.rotation; // 번개처럼 깜빡깜빡
                        break;
                    case 5: // 링 퍼짐
                        d.t.position += d.v * dt;
                        float r = d.s0 * (0.3f + Mathf.Sqrt(k) * 1.4f);
                        d.t.localScale = new Vector3(r, r * (1f - k * 0.8f), r);
                        break;
                    default: // 굴러감
                        d.t.position += d.v * dt;
                        d.t.rotation *= Quaternion.Euler(d.spin * dt);
                        d.t.localScale = Vector3.one * d.s0 * pop;
                        break;
                }
            }
        }

        // ----- 모양 만들기 -----
        Transform Shape(string kind, Color c, Color c2)
        {
            var t = new GameObject("dfx_" + kind).transform;
            Color em = c * 0.75f;
            switch (kind)
            {
                case "streak": Toon.Prim(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.35f, 0.35f, 1f), c, 0f, c); break;
                case "heart": CosBuild.MeshObj(CosBuild.Heart(1f, 0.35f), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0.02f, em); break;
                case "star": CosBuild.MeshObj(CosBuild.Star(5, 0.55f, 0.24f, 0.18f), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0.02f, em); break;
                case "bolt": CosBuild.MeshObj(CosBuild.Bolt(1.2f, 0.18f), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0f, c); break;
                case "gem": CosBuild.MeshObj(CosBuild.Gem(0.32f, 0.75f), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0.02f, em * 0.8f); break;
                case "ring": CosBuild.MeshObj(CosBuild.Torus(0.5f, 0.035f), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0f, c); break;
                case "coin":
                    Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.8f, 0.06f, 0.8f), c, 0.02f, c * 0.45f);
                    Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.5f, 0.075f, 0.5f), c2, 0f, c2 * 0.5f);
                    break;
                case "snow":
                    for (int i = 0; i < 3; i++)
                    {
                        var b = Toon.Prim(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.1f, 1f, 0.06f), c, 0f, c * 0.8f);
                        b.transform.localRotation = Quaternion.Euler(0, 0, i * 60f);
                        for (int s = -1; s <= 1; s += 2) Toon.Prim(PrimitiveType.Sphere, t, Quaternion.Euler(0, 0, i * 60f) * new Vector3(0, s * 0.5f, 0), Vector3.one * 0.18f, c2, 0f, c2 * 0.8f);
                    }
                    break;
                case "candy":
                    Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.55f, c, 0.02f, em * 0.5f);
                    for (int s = -1; s <= 1; s += 2) CosBuild.MeshObj(CosBuild.Cone(0.02f, 0.22f, 0.3f, 8), t, new Vector3(s * 0.3f, 0, 0), new Vector3(0, 0, s * 90f), Vector3.one, c2, 0.01f);
                    break;
                case "hex": CosBuild.MeshObj(CosBuild.Cone(0.45f, 0.45f, 0.25f, 6), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, c, 0.02f, em * 0.6f); CosBuild.MeshObj(CosBuild.Cone(0.3f, 0.3f, 0.27f, 6), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, c2, 0f, c2 * 0.6f); break;
                case "bee":
                    Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.6f, 0.5f, 0.8f), DB.Hex(0xffd23c), 0.02f, DB.Hex(0x403010));
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0, -0.05f), new Vector3(0.62f, 0.52f, 0.12f), DB.Hex(0x2a2438), 0f);
                    for (int s = -1; s <= 1; s += 2) Toon.Prim(PrimitiveType.Sphere, t, new Vector3(s * 0.32f, 0.3f, 0), new Vector3(0.45f, 0.08f, 0.3f), Color.white, 0.01f, DB.Hex(0x506070));
                    break;
                case "bubble":
                    {
                        var g = Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one, c, 0f, c * 0.3f);
                        var m = AlphaMat(c, 0.45f); if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
                        Toon.Prim(PrimitiveType.Sphere, t, new Vector3(-0.2f, 0.22f, -0.2f), Vector3.one * 0.25f, Color.white, 0f, Color.white);
                        break;
                    }
                case "gear":
                    CosBuild.MeshObj(CosBuild.Torus(0.36f, 0.12f), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, c, 0.02f, em * 0.4f);
                    for (int i = 0; i < 8; i++) { var g = Toon.Prim(PrimitiveType.Cube, t, Quaternion.Euler(0, 0, i * 45f) * new Vector3(0, 0.52f, 0), new Vector3(0.16f, 0.2f, 0.18f), c, 0.01f, em * 0.4f); g.transform.localRotation = Quaternion.Euler(0, 0, i * 45f); }
                    break;
                case "cloud":
                    for (int i = 0; i < 4; i++) Toon.Prim(PrimitiveType.Sphere, t, new Vector3((i - 1.5f) * 0.3f, (i % 2) * 0.2f, 0), Vector3.one * (0.55f + (i % 2) * 0.2f), c, 0.02f, c * 0.35f);
                    break;
                case "flame":
                    CosBuild.MeshObj(CosBuild.Cone(0.45f, 0f, 1.2f, 10), t, Vector3.zero, Vector3.zero, Vector3.one, c, 0f, c);
                    CosBuild.MeshObj(CosBuild.Cone(0.25f, 0f, 0.7f, 8), t, new Vector3(0, 0.05f, 0), Vector3.zero, Vector3.one, c2, 0f, c2);
                    break;
                case "planet":
                    Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.7f, c, 0.02f, c * 0.4f);
                    CosBuild.MeshObj(CosBuild.Torus(0.55f, 0.05f), t, Vector3.zero, new Vector3(70, 0, 20), Vector3.one, c2, 0f, c2 * 0.7f);
                    break;
                case "drop": Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.7f, 1f, 0.7f), c, 0.01f, c * 0.5f); break;
                default: Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one, c, 0f, c * 0.6f); break;
            }
            return t;
        }
        // 반투명 재질 (색별로 하나만 만들어 재사용)
        static readonly Dictionary<int, Material> alphaMats = new Dictionary<int, Material>();
        static Material AlphaMat(Color c, float a)
        {
            var b = GlowMat(); if (b == null) return null;
            int key = ((int)(c.r * 31) << 15) | ((int)(c.g * 31) << 10) | ((int)(c.b * 31) << 5) | (int)(a * 31);
            Material m;
            if (!alphaMats.TryGetValue(key, out m) || m == null) { m = new Material(b); m.color = new Color(c.r, c.g, c.b, a); alphaMats[key] = m; }
            return m;
        }
        // 무지개 색은 12단계로만 (재질 캐시가 끝없이 늘지 않게)
        static Color Hue12(float h, float sat) { return Color.HSVToRGB(Mathf.Floor(Mathf.Repeat(h, 1f) * 12f) / 12f, sat, 1f); }
        static Material GlowMat()
        {
            if (glowMat == null) { var sh = Shader.Find("Sprites/Default"); if (sh == null) return null; glowMat = new Material(sh); }
            return glowMat;
        }

        // ---------- 드릴 끝 빛 (발광 구 + 점 조명) ----------
        void DrillGlow(Miner p, Vector3 tip, bool on, DrillFxDef d, int tier, bool hit)
        {
            if (!on)
            {
                if (p.glowT != null && p.glowT.gameObject.activeSelf) p.glowT.gameObject.SetActive(false);
                return;
            }
            if (p.glowT == null)
            {
                p.glowT = new GameObject("drill_glow").transform;
                p.glowT.SetParent(world, false);
                var core = Toon.Prim(PrimitiveType.Sphere, p.glowT, Vector3.zero, Vector3.one, d.cols[0], 0f, d.cols[0]);
                core.name = "core";
                var m = GlowMat(); var rr = core.GetComponent<Renderer>(); rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (m != null) rr.material = m;
                var l = p.glowT.gameObject.AddComponent<Light>();
                l.type = LightType.Point; l.shadows = LightShadows.None;
                p.glowL = l;
            }
            if (!p.glowT.gameObject.activeSelf) p.glowT.gameObject.SetActive(true);
            Color c = d.style == "rainbow" || d.style == "prism" ? Hue12(Mathf.Repeat(T * 0.6f, 1f), 0.6f) : d.cols[0];
            float pulse = 0.75f + 0.25f * Mathf.Sin(T * (hit ? 30f : 12f)) + (d.style == "zap" && U.Chance(0.2f) ? 0.6f : 0f);
            p.glowT.position = tip;
            var cr = p.glowT.Find("core").GetComponent<Renderer>();
            cr.material.color = new Color(c.r, c.g, c.b, (hit ? 0.32f : 0.18f) + tier * 0.04f);
            p.glowT.localScale = Vector3.one * (hit ? 0.55f + tier * 0.12f : 0.35f) * pulse;
            if (p.glowL != null) { p.glowL.color = c; p.glowL.range = 3.5f + tier * 1.2f; p.glowL.intensity = (hit ? 2.2f + tier * 0.9f : 0.8f) * pulse; }
        }

        void DrillFxStep(Miner p, Vector3 tip, bool hit, Color oreCol, float dt)
        {
            if (cam == null || Vector3.Distance(cam.transform.position, tip) > 90f) { DrillGlow(p, tip, false, null, 0, false); return; }
            string id = p.look != null ? p.look.drill : "drill_base";
            var d = DrillFx.Of(id);
            int tier = DrillFx.TierOf(id);
            p.drillFxSeen = true;
            DrillGlow(p, tip, true, d, tier, hit);
            // 소리: 짧은 톤을 빠르게 반복 (스킨마다 높이/음색)
            p.drillSndAcc += dt;
            if (p.drillSndAcc >= 0.08f)
            {
                p.drillSndAcc = 0f;
                float v = (p == me ? 0.32f : 0.22f) * VolAt(tip, 70f);
                float f = d.pitch * (hit ? 1f : 1.35f) + Mathf.Sin(T * 40f) * 12f;
                Snd.Tone(f, 0.07f, d.wave, v, hit ? -40f : 0f);
                if (d.style == "bee" && U.Chance(0.5f)) Snd.Tone(d.pitch * 1.5f, 0.05f, 1, v * 0.6f, 30f); // 윙윙
                if (d.style == "steam" && U.Chance(0.25f)) Snd.Tone(1800f, 0.12f, 2, v * 0.35f, -900f); // 칙
                if (d.style == "zap" && U.Chance(0.3f)) Snd.Tone(900f, 0.04f, 1, v * 0.5f, 600f); // 찌릿
                if (d.style == "candy" && U.Chance(0.2f)) Snd.Tone(1200f + U.R(0, 400), 0.05f, 0, v * 0.5f, 200f); // 띠링
                if (d.style == "gold" && U.Chance(0.2f)) Snd.Tone(1600f, 0.05f, 0, v * 0.45f, 0f); // 짤랑
            }
            if (p == me && hit) shake = Mathf.Max(shake, 0.05f + tier * 0.02f);
            p.drillFxAcc += dt;
            float step = hit ? 0.05f : 0.14f;
            if (p.drillFxAcc < step) return;
            p.drillFxAcc = 0f;
            Vector3 dir = p.tr != null ? p.tr.forward : Vector3.forward;
            // 공통: 광석 가루 (캐는 대상 색)
            if (hit) fx.Puff(tip + Random.insideUnitSphere * 0.2f, oreCol, U.R(0.12f, 0.22f), U.R(0.3f, 0.5f), (Random.insideUnitSphere * 3f + Vector3.up * 3f - dir * 2f), 0.4f);
            float mul = hit ? 1f + tier * 0.5f : 0.35f;
            StyleTick(p, d, tier, tip, dir, hit, mul);
        }

        // 확률 n개 (소수 부분은 확률)
        static int N(float x) { int n = Mathf.FloorToInt(x); if (U.Chance(x - n)) n++; return n; }
        Vector3 Spray(Vector3 dir, float up = 4f, float side = 4f, float back = 3f) { return Random.insideUnitSphere * side + Vector3.up * up - dir * back; }

        void StyleTick(Miner p, DrillFxDef d, int tier, Vector3 tip, Vector3 dir, bool hit, float mul)
        {
            Color A = d.cols[0], B = d.cols[1], C = d.cols.Length > 2 ? d.cols[2] : Color.white;
            float s = 0.16f + tier * 0.03f;
            switch (d.style)
            {
                case "spark": // 주황 불티 줄기가 사방으로, 떨어짐
                    for (int i = 0; i < N(3f * mul); i++) DSpawn(Shape("streak", U.Pick(d.cols), A), tip, Spray(dir, 5f, 6f) * 1.3f, U.R(0.25f, 0.45f), 0.07f + tier * 0.01f, 1, 14f);
                    break;
                case "candy": // 하트가 둥실 떠오르고, 사탕이 톡톡 튐
                    for (int i = 0; i < N(0.6f * mul); i++) DSpawn(Shape("heart", U.Chance(0.6f) ? A : DB.Hex(0xff9ac0), Color.white), tip + Vector3.up * 0.3f, new Vector3(U.R(-0.6f, 0.6f), U.R(1.5f, 2.5f), U.R(-0.6f, 0.6f)), U.R(0.9f, 1.3f), s * 1.6f, 2);
                    for (int i = 0; i < N(0.9f * mul); i++) DSpawn(Shape("candy", U.Pick(d.cols), C), tip, Spray(dir, 5f, 3f), U.R(0.6f, 0.9f), s * 1.1f, 0, 14f);
                    for (int i = 0; i < N(1.5f * mul); i++) DSpawn(Shape("streak", U.Pick(d.cols), A), tip, Spray(dir, 4f, 5f), 0.35f, 0.05f, 1, 10f);
                    break;
                case "neon": // 중력 없는 레이저 줄기 + 퍼지는 네온 링
                    for (int i = 0; i < N(3f * mul); i++) DSpawn(Shape("streak", U.Chance(0.5f) ? A : B, A), tip, Spray(dir, 2f, 9f, 2f) * 1.6f, U.R(0.15f, 0.3f), 0.05f, 1, 0f, 2f);
                    if (U.Chance(0.25f * mul)) { var r = DSpawn(Shape("ring", U.Chance(0.5f) ? A : B, A), tip, Vector3.zero, 0.45f, 0.6f, 5); if (r != null) r.t.rotation = Quaternion.LookRotation(dir); }
                    break;
                case "frost": // 눈송이가 빙글빙글 천천히 내려옴 + 얼음 조각 튐 + 서리 김
                    for (int i = 0; i < N(0.9f * mul); i++) DSpawn(Shape("snow", Color.white, B), tip + Vector3.up * U.R(0.5f, 1.2f) + Random.insideUnitSphere * 0.6f, new Vector3(U.R(-0.5f, 0.5f), U.R(-0.8f, -0.3f), U.R(-0.5f, 0.5f)), U.R(1.2f, 1.8f), s * 1.6f, 2);
                    for (int i = 0; i < N(1f * mul); i++) DSpawn(Shape("gem", B, Color.white), tip, Spray(dir, 4f, 4f), U.R(0.5f, 0.8f), s, 0, 12f);
                    if (U.Chance(0.5f)) fx.Puff(tip + Random.insideUnitSphere * 0.3f, A, 0.3f, U.R(0.6f, 1f), new Vector3(U.R(-1, 1), U.R(0.5f, 1.5f), U.R(-1, 1)), 1.4f);
                    break;
                case "rainbow": // 무지개색 별이 나선으로 퍼져 나감
                    for (int i = 0; i < N(1.4f * mul); i++)
                    {
                        var st = DSpawn(Shape("star", Hue12(Mathf.Repeat(T * 0.7f + i * 0.13f, 1f), 0.65f), Color.white), tip, Vector3.up * 1.2f, U.R(0.8f, 1.1f), s * 1.3f, 3);
                        if (st != null) { st.c = tip; st.orbR = U.R(0.5f, 1f); st.orbA = T * 6f + i; st.orbS = 7f; }
                    }
                    for (int i = 0; i < N(1.5f * mul); i++) DSpawn(Shape("streak", Hue12(Random.value, 0.7f), A), tip, Spray(dir, 4f, 5f), 0.4f, 0.05f, 1, 8f);
                    break;
                case "bee": // 꿀 육각이 굴러 떨어지고 꿀방울 뚝뚝, 꿀벌이 드릴 끝을 맴돎
                    for (int i = 0; i < N(0.8f * mul); i++) DSpawn(Shape("hex", B, A), tip, Spray(dir, 4f, 3f), U.R(0.6f, 0.9f), s * 1.2f, 0, 12f);
                    for (int i = 0; i < N(0.7f * mul); i++) DSpawn(Shape("drop", DB.Hex(0xffb03a), A), tip, new Vector3(U.R(-1, 1), U.R(0, 1), U.R(-1, 1)), 0.8f, s * 0.8f, 0, 10f);
                    if (hit && CountShape(p, "dfx_bee") < 1 + tier) { var b = DSpawn(Shape("bee", A, C), tip, Vector3.up * 0.4f, 1.6f, 0.35f, 3); if (b != null) { b.c = tip; b.orbR = U.R(0.6f, 0.9f); b.orbA = Random.value * 6f; b.orbS = U.R(5f, 8f); b.t.name = "dfx_bee"; } }
                    break;
                case "gold": // 동전이 뒤집히며 분수처럼 + 금별 반짝
                    for (int i = 0; i < N(0.9f * mul); i++) DSpawn(Shape("coin", A, B), tip, Spray(dir, 6f, 3f), U.R(0.7f, 1f), s * 0.9f, 0, 16f).Let(x => x.spin = new Vector3(U.R(600f, 900f), 0, 0));
                    for (int i = 0; i < N(1.2f * mul); i++) DSpawn(Shape("star", B, A), tip + Random.insideUnitSphere * 0.6f, Vector3.up * 0.5f, 0.35f, s * 0.9f, 4);
                    break;
                case "bubble": // 크기 다른 거품이 흔들리며 올라감 + 물방울 튐
                    for (int i = 0; i < N(1.4f * mul); i++) DSpawn(Shape("bubble", U.Chance(0.5f) ? A : B, A), tip + Random.insideUnitSphere * 0.3f, new Vector3(0, U.R(1.2f, 2.4f), 0), U.R(0.9f, 1.4f), s * U.R(1f, 2.6f), 2);
                    for (int i = 0; i < N(1.2f * mul); i++) DSpawn(Shape("drop", A, B), tip, Spray(dir, 5f, 4f), 0.5f, s * 0.6f, 0, 14f);
                    break;
                case "steam": // 톱니가 빙글 날아가고 증기 구름이 칙칙 솟음
                    for (int i = 0; i < N(0.6f * mul); i++) DSpawn(Shape("gear", C, A), tip, Spray(dir, 5f, 3f), U.R(0.7f, 1f), s * 1.1f, 0, 13f).Let(x => x.spin = new Vector3(0, 0, U.R(-700f, 700f)));
                    if (U.Chance(0.5f * Mathf.Min(1f, mul))) DSpawn(Shape("cloud", A, B), tip + Vector3.up * 0.4f - dir * 0.4f, new Vector3(U.R(-0.4f, 0.4f), U.R(2f, 3f), U.R(-0.4f, 0.4f)), U.R(0.9f, 1.3f), s * 1.6f, 2, 0f, 1f);
                    for (int i = 0; i < N(1.5f * mul); i++) DSpawn(Shape("streak", d.cols[3], C), tip, Spray(dir, 4f, 5f), 0.3f, 0.05f, 1, 12f);
                    break;
                case "zap": // 번개가 번쩍번쩍 + 전기 링
                    for (int i = 0; i < N(1.2f * mul); i++) DSpawn(Shape("bolt", U.Chance(0.6f) ? A : C, A), tip + Random.insideUnitSphere * 0.7f, Vector3.zero, U.R(0.15f, 0.3f), s * 2f, 4);
                    if (U.Chance(0.3f * mul)) { var r = DSpawn(Shape("ring", B, A), tip, Vector3.zero, 0.35f, 0.5f, 5); if (r != null) r.t.rotation = Random.rotation; }
                    for (int i = 0; i < N(1.5f * mul); i++) DSpawn(Shape("streak", A, A), tip, Spray(dir, 3f, 8f) * 1.4f, 0.2f, 0.04f, 1, 0f, 3f);
                    break;
                case "prism": // 무지개빛 보석 조각이 반짝이며 튐
                    for (int i = 0; i < N(1.2f * mul); i++) DSpawn(Shape("gem", Hue12(Random.value, 0.4f), Color.white), tip, Spray(dir, 5f, 4f), U.R(0.6f, 0.9f), s * 1.1f, 0, 13f);
                    for (int i = 0; i < N(1f * mul); i++) DSpawn(Shape("star", Color.white, A), tip + Random.insideUnitSphere * 0.7f, Vector3.zero, 0.3f, s * 0.8f, 4);
                    break;
                case "fire": // 불꽃 혀가 날름날름 솟고 불티가 회오리
                    for (int i = 0; i < N(1.3f * mul); i++) DSpawn(Shape("flame", U.Chance(0.5f) ? A : B, C), tip + Random.insideUnitSphere * 0.25f, new Vector3(U.R(-0.5f, 0.5f), U.R(2.5f, 4f), U.R(-0.5f, 0.5f)) - dir * 1.2f, U.R(0.35f, 0.55f), s * 1.6f, 2).Let(x => x.t.rotation = Quaternion.identity);
                    for (int i = 0; i < N(2f * mul); i++)
                    {
                        var e = DSpawn(Shape("streak", C, B), tip, Vector3.up * U.R(1.5f, 3f), 0.7f, 0.05f, 3);
                        if (e != null) { e.c = tip; e.orbR = U.R(0.3f, 0.7f); e.orbA = Random.value * 6f; e.orbS = 9f; }
                    }
                    break;
                case "star": // 별가루 + 드릴 끝을 도는 작은 행성들
                    for (int i = 0; i < N(1.3f * mul); i++) DSpawn(Shape("star", U.Pick(d.cols), Color.white), tip + Random.insideUnitSphere * 0.4f, Spray(dir, 2f, 2f, 1f), U.R(0.6f, 0.9f), s, 0, 2f, 1f);
                    if (hit && CountShape(p, "dfx_planet") < 2 + tier / 2)
                    {
                        var pl = DSpawn(Shape("planet", U.Chance(0.5f) ? B : DB.Hex(0x5ab0ff), A), tip, Vector3.zero, 1.4f, 0.32f, 3);
                        if (pl != null) { pl.c = tip; pl.orbR = U.R(0.7f, 1.1f); pl.orbA = Random.value * 6f; pl.orbS = U.R(3f, 5f); pl.t.name = "dfx_planet"; }
                    }
                    break;
                default:
                    fx.Puff(tip, A, s, 0.3f, Spray(dir), 0.2f);
                    break;
            }
        }
        int CountShape(Miner p, string name)
        {
            int n = 0;
            foreach (var d in dparts) if (d.t != null && d.t.name == name) n++;
            return n;
        }

        // ---------- 하나 다 캤을 때 팡 (스킨 모양 + 단계 + 콤보로 커짐) ----------
        void DrillBreakFx(Miner p, Vector3 at, Color oreCol)
        {
            // 콤보: 3초 안에 계속 캐면 쌓임
            if (Time.time - p.drillLastHit < 3f) p.drillCombo++; else p.drillCombo = 1;
            p.drillLastHit = Time.time;
            if (cam == null || Vector3.Distance(cam.transform.position, at) > 90f) return;
            string id = p.look != null ? p.look.drill : "drill_base";
            var d = DrillFx.Of(id);
            int tier = DrillFx.TierOf(id);
            int combo = Mathf.Min(p.drillCombo, 6);
            float big = 1f + tier * 0.25f + (combo - 1) * 0.12f;
            Color A = d.cols[0], B = d.cols[1], C = d.cols.Length > 2 ? d.cols[2] : Color.white;
            Snd.Tone(d.pitch * 2.2f + combo * 60f, 0.08f, 3, 0.45f * VolAt(at, 70f), 300f);
            if (combo >= 2) Snd.Tone(700f + combo * 120f, 0.1f, 0, 0.3f * VolAt(at, 70f), 400f);
            if (p == me) shake = Mathf.Max(shake, 0.22f + tier * 0.06f + combo * 0.03f);
            LightFlash(at + Vector3.up * 0.8f, A, 3f + tier * 1.5f, 8f + tier * 3f, 0.3f);
            // 광석 조각 + 하얀 번쩍
            FxDebris(at, 1f, 5, 4.5f, 0.8f, t => Toon.Prim(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.18f, oreCol, 0.02f, oreCol * 0.3f));
            DSpawn(Shape("ball", Color.white, Color.white), at, Vector3.zero, 0.14f, 0.6f * big, 4);
            { var r = DSpawn(Shape("ring", A, A), at - Vector3.up * 0.3f, Vector3.zero, 0.5f, 0.55f * big, 5); if (r != null) r.t.rotation = Quaternion.Euler(90, 0, 0); }
            // 스킨 모양 터짐
            int n = Mathf.RoundToInt((10 + tier * 5) * (1f + (combo - 1) * 0.2f));
            float s = 0.2f + tier * 0.035f;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = (Random.onUnitSphere + Vector3.up * 0.9f) * U.R(3f, 5.5f) * (0.8f + big * 0.25f);
                switch (d.style)
                {
                    case "spark": DSpawn(Shape("streak", U.Pick(d.cols), A), at, v * 1.6f, 0.45f, 0.08f, 1, 12f); break;
                    case "candy": DSpawn(Shape(i % 3 == 0 ? "heart" : "candy", U.Pick(d.cols), Color.white), at, v, 0.9f, s * 1.4f, 0, 10f); break;
                    case "neon": DSpawn(Shape("streak", i % 2 == 0 ? A : B, A), at, Random.onUnitSphere * 9f, 0.35f, 0.06f, 1, 0f, 1f); break;
                    case "frost": DSpawn(Shape(i % 2 == 0 ? "snow" : "gem", i % 2 == 0 ? Color.white : B, B), at, v * 0.8f, 1f, s * 1.4f, i % 2 == 0 ? 2 : 0, i % 2 == 0 ? 0f : 10f, 1.5f); break;
                    case "rainbow": DSpawn(Shape("star", Hue12(i / (float)n, 0.65f), Color.white), at, v, 0.9f, s * 1.4f, 0, 6f, 1f); break;
                    case "bee": DSpawn(Shape(i % 4 == 0 ? "bee" : "hex", A, B), at, v, 1f, i % 4 == 0 ? 0.4f : s * 1.3f, 0, i % 4 == 0 ? 0f : 10f, 1f); break;
                    case "gold": DSpawn(Shape("coin", A, B), at, v * 1.2f, 1.1f, s * 1.1f, 0, 16f).Let(x => x.spin = new Vector3(U.R(600f, 1000f), 0, 0)); break;
                    case "bubble": DSpawn(Shape(i % 2 == 0 ? "bubble" : "drop", i % 2 == 0 ? A : B, A), at, i % 2 == 0 ? new Vector3(v.x * 0.4f, U.R(2f, 4f), v.z * 0.4f) : v, 1.1f, s * U.R(1f, 2.4f), i % 2 == 0 ? 2 : 0, i % 2 == 0 ? 0f : 14f); break;
                    case "steam": DSpawn(Shape(i % 3 == 0 ? "cloud" : "gear", i % 3 == 0 ? A : C, A), at, v, 1f, s * 1.4f, 0, i % 3 == 0 ? 0f : 12f, 1f); break;
                    case "zap": DSpawn(Shape("bolt", i % 2 == 0 ? A : C, A), at + Random.onUnitSphere * U.R(0.3f, 1.4f) * big, Vector3.zero, U.R(0.15f, 0.3f), s * 2.2f, 4); break;
                    case "prism": DSpawn(Shape("gem", Hue12(Random.value, 0.45f), Color.white), at, v, 1f, s * 1.3f, 0, 12f); break;
                    case "fire": DSpawn(Shape("flame", i % 2 == 0 ? A : B, C), at + new Vector3(v.x, 0, v.z).normalized * U.R(0.2f, 0.9f), Vector3.up * U.R(3f, 6f), U.R(0.4f, 0.6f), s * 1.3f, 2).Let(x => x.t.rotation = Quaternion.identity); break;
                    case "star": DSpawn(Shape(i % 5 == 0 ? "planet" : "star", U.Pick(d.cols), A), at, v, 1f, s * 1.3f, 0, 3f, 1f); break;
                }
            }
            if (tier >= 2) { var r = DSpawn(Shape("ring", B, B), at - Vector3.up * 0.3f, Vector3.zero, 0.65f, 0.75f * big, 5); if (r != null) r.t.rotation = Quaternion.Euler(90, 0, 0); }
            if (tier >= 3) FxBurst(at + Vector3.up * 0.4f, 1f, new[] { Color.white, A }, 14, 6f, 0.1f, 0.6f, 1.6f);
            if (tier >= 4) { FxPillar(at - Vector3.up * 0.5f, 1f, A, 4.5f, 0.45f, 0.7f); FxPillar(at - Vector3.up * 0.5f, 1f, B, 3f, 0.8f, 0.5f, 0.08f); }
            // 떠오르는 글자: 콤보
            if (combo >= 2) { var pt = PopText("콤보 x" + combo, at + Vector3.up * 1.4f, Color.Lerp(Color.white, A, 0.5f), 0.9f + combo * 0.08f); AddProp(pt, 0.9f, true, Vector3.up * 1.6f, false); }
        }

        // ---------- 화면 안내 ----------
        void DrawDrillHud(float y0)
        {
            if (me == null || me.dead || me.room != null || exploring != null) return;
            Rect pr = new Rect(VW / 2 - 150, y0 - 66, 300, 26);
            if (me.drilling && me.drillTgt != null)
            {
                Vector3 a; string ore;
                FindDrillTarget(me, out a, out ore);
                if (ore == null) return;
                float k = Mathf.Clamp01(me.drillT / DrillFx.Need(ore));
                var it = Cos.Item(me.look != null ? me.look.drill : "drill_base");
                Fill(pr, new Color(0.08f, 0.07f, 0.16f, 0.9f), 13f);
                Bar(new Rect(pr.x + 8, pr.y + 17, pr.width - 16, 5), k, DB.Ore(ore).col);
                GUI.Label(new Rect(pr.x, pr.y - 1, pr.width, 20), DB.Ore(ore).name + " 캐는 중…" + (it != null && it.id != "drill_base" ? "  <color=" + Hx(CDim) + ">" + it.name + "</color>" : ""), new GUIStyle(sLabel) { fontSize = 13, alignment = TextAnchor.UpperCenter });
                return;
            }
            if (!me.drilling && !panelOpen && DrillTargetFor(me) != null)
            {
                Fill(pr, new Color(0.08f, 0.07f, 0.16f, 0.8f), 13f);
                GUI.Label(pr, "<b>" + Keys.Name("drill") + "</b> 꾹: 드릴로 캐기", new GUIStyle(sLabel) { fontSize = 13, alignment = TextAnchor.MiddleCenter });
            }
        }
    }
}
