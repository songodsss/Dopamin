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

        // ---------- 캐는 중 효과 (스킨별) ----------
        void DrillFxStep(Miner p, Vector3 tip, bool hit, Color oreCol, float dt)
        {
            if (cam == null || Vector3.Distance(cam.transform.position, tip) > 90f) return;
            string id = p.look != null ? p.look.drill : "drill_base";
            var d = DrillFx.Of(id);
            int tier = DrillFx.TierOf(id);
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
            }
            p.drillFxAcc += dt;
            float step = hit ? 0.045f : 0.12f;
            if (p.drillFxAcc < step) return;
            p.drillFxAcc = 0f;
            Vector3 dir = p.tr != null ? p.tr.forward : Vector3.forward;
            // 공통: 광석 가루 (캐는 대상 색)
            if (hit) fx.Puff(tip + Random.insideUnitSphere * 0.2f, oreCol, U.R(0.12f, 0.22f), U.R(0.3f, 0.5f), (Random.insideUnitSphere * 3f + Vector3.up * 3f - dir * 2f), 0.4f);
            int n = hit ? 2 + tier : 1;
            for (int i = 0; i < n; i++) StylePuff(d, tier, tip, dir, hit);
        }

        void StylePuff(DrillFxDef d, int tier, Vector3 tip, Vector3 dir, bool hit)
        {
            Color c = U.Pick(d.cols);
            Vector3 spray = (Random.insideUnitSphere * 4f + Vector3.up * 4f - dir * 3f) * (hit ? 1f : 0.4f);
            float sz = 0.09f + tier * 0.015f;
            switch (d.style)
            {
                case "spark":
                case "neon":
                    fx.Puff(tip, c, sz, U.R(0.2f, 0.4f), spray * 1.4f, 0.1f);
                    break;
                case "candy":
                    fx.Puff(tip, c, sz * 1.3f, U.R(0.4f, 0.7f), spray * 0.8f, 0.4f);
                    if (hit && U.Chance(0.08f)) FxHeart(tip + Vector3.up * 0.5f);
                    break;
                case "frost":
                    fx.Puff(tip + Random.insideUnitSphere * 0.3f, c, sz * 1.6f, U.R(0.6f, 1f), new Vector3(U.R(-1, 1), U.R(0.5f, 1.5f), U.R(-1, 1)), 1.4f); // 서리 김
                    if (U.Chance(0.5f)) fx.Puff(tip + Vector3.up * 0.4f, Color.white, sz * 0.8f, U.R(0.8f, 1.2f), new Vector3(U.R(-1.5f, 1.5f), U.R(-1.5f, -0.5f), U.R(-1.5f, 1.5f)), 0f); // 눈송이
                    break;
                case "rainbow":
                    fx.Puff(tip, Color.HSVToRGB(Mathf.Repeat(T * 0.8f + Random.value * 0.2f, 1f), 0.7f, 1f), sz * 1.2f, U.R(0.4f, 0.7f), spray, 0.3f);
                    break;
                case "bee":
                    fx.Puff(tip + Random.insideUnitSphere * 0.3f, c, sz, U.R(0.5f, 0.9f), spray * 0.5f, 0.2f); // 꽃가루
                    if (hit && U.Chance(0.15f)) fx.Puff(tip, DB.Hex(0xffb03a), sz * 1.5f, 0.8f, new Vector3(U.R(-1, 1), -2.5f, U.R(-1, 1)), 0f); // 꿀방울
                    break;
                case "gold":
                    fx.Puff(tip, c, sz, U.R(0.3f, 0.6f), spray * 1.2f, 0.2f);
                    if (hit && U.Chance(0.12f)) FxDebris(tip, 1f, 1, 5f, 0.9f, t => { var cn = Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.28f, 0.03f, 0.28f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x806010)); cn.transform.localRotation = Quaternion.Euler(90, 0, 0); });
                    break;
                case "bubble":
                    fx.Puff(tip + Random.insideUnitSphere * 0.3f, c, sz * U.R(1f, 2.2f), U.R(0.6f, 1.1f), new Vector3(U.R(-1.2f, 1.2f), U.R(1.5f, 3f), U.R(-1.2f, 1.2f)), 0.6f);
                    break;
                case "steam":
                    if (U.Chance(0.45f)) fx.Puff(tip + Vector3.up * 0.5f - dir * 0.5f, c, sz * 3f, U.R(0.8f, 1.3f), new Vector3(U.R(-0.5f, 0.5f), U.R(2f, 3.5f), U.R(-0.5f, 0.5f)), 1.8f); // 칙칙 김
                    else fx.Puff(tip, d.cols[2], sz, U.R(0.2f, 0.4f), spray * 1.3f, 0.1f);
                    break;
                case "zap":
                    fx.Puff(tip + Random.insideUnitSphere * 0.5f, c, sz * 0.8f, 0.12f, Vector3.zero, 0.2f); // 번쩍
                    fx.Puff(tip, c, sz, U.R(0.15f, 0.3f), spray * 1.6f, 0.1f);
                    if (hit && U.Chance(0.06f + tier * 0.02f)) FxRing(tip, 0.25f, d.cols[0], 0.35f, 0f, 3f, 0.15f);
                    break;
                case "prism":
                    fx.Puff(tip, Color.HSVToRGB(Random.value, 0.35f, 1f), sz, U.R(0.4f, 0.7f), spray, 0.2f);
                    if (hit && U.Chance(0.1f)) FxDebris(tip, 1f, 1, 4f, 0.8f, t => Toon.Prim(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.14f, U.Pick(d.cols), 0.02f, d.cols[0] * 0.6f));
                    break;
                case "fire":
                    fx.Puff(tip + Random.insideUnitSphere * 0.2f, U.Chance(0.5f) ? d.cols[0] : d.cols[1], sz * 2.2f, U.R(0.3f, 0.5f), new Vector3(U.R(-1, 1), U.R(2f, 4f), U.R(-1, 1)) - dir * 1.5f, 1.2f); // 불길
                    if (U.Chance(0.6f)) { float a = T * 9f + Random.value; fx.Puff(tip + new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * 0.5f, d.cols[2], sz * 0.7f, 0.7f, new Vector3(Mathf.Cos(a + 1.6f) * 2f, 3f, Mathf.Sin(a + 1.6f) * 2f), 0f); } // 불티 회오리
                    break;
                case "star":
                    fx.Puff(tip + Random.insideUnitSphere * 0.4f, c, sz, U.R(0.5f, 0.9f), spray * 0.6f, 0.1f);
                    { float a = T * 5f; fx.Puff(tip + new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)) * 0.8f, d.cols[1], sz * 1.6f, 0.15f, Vector3.zero, 0f); fx.Puff(tip + new Vector3(Mathf.Cos(a + 3.1f), 0.5f, Mathf.Sin(a + 3.1f)) * 0.6f, d.cols[2], sz * 1.2f, 0.15f, Vector3.zero, 0f); } // 도는 작은 행성
                    break;
                default:
                    fx.Puff(tip, c, sz, 0.3f, spray, 0.2f);
                    break;
            }
        }

        void FxHeart(Vector3 at)
        {
            var r = PropRoot(at, 0.35f);
            Toon.Prim(PrimitiveType.Sphere, r, new Vector3(-0.25f, 0.1f, 0), Vector3.one * 0.6f, DB.Hex(0xff4d6d), 0f, DB.Hex(0x802030));
            Toon.Prim(PrimitiveType.Sphere, r, new Vector3(0.25f, 0.1f, 0), Vector3.one * 0.6f, DB.Hex(0xff4d6d), 0f, DB.Hex(0x802030));
            var b = Toon.Prim(PrimitiveType.Cube, r, new Vector3(0, -0.15f, 0), Vector3.one * 0.5f, DB.Hex(0xff4d6d), 0f, DB.Hex(0x802030));
            b.transform.localRotation = Quaternion.Euler(0, 0, 45);
            AddProp(r, 0.9f, true, Vector3.up * 1.5f, false);
        }

        // ---------- 하나 다 캤을 때 팡 (스킨 단계가 높을수록 큼) ----------
        void DrillBreakFx(Miner p, Vector3 at, Color oreCol)
        {
            if (cam == null || Vector3.Distance(cam.transform.position, at) > 90f) return;
            string id = p.look != null ? p.look.drill : "drill_base";
            var d = DrillFx.Of(id);
            int tier = DrillFx.TierOf(id);
            Snd.Tone(d.pitch * 2.2f, 0.08f, 3, 0.4f * VolAt(at, 70f), 300f);
            // 광석 조각이 튐
            FxDebris(at, 1f, 4, 4.5f, 0.8f, t => Toon.Prim(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.18f, oreCol, 0.02f, oreCol * 0.3f));
            // 스킨 색 터짐
            FxBurst(at, 1f, d.cols, 8 + tier * 5, 3.5f + tier * 0.6f, 0.14f, 0.5f, 0.8f);
            if (tier >= 2 || d.style == "zap") FxRing(at - Vector3.up * 0.4f, 0.5f, d.cols[0], 0.5f, 0f, 2f + tier * 0.5f, 0.06f);
            if (tier >= 3) { FxBurst(at + Vector3.up * 0.4f, 1f, new[] { Color.white, d.cols[0] }, 10, 5f, 0.1f, 0.6f, 1.6f); FxRing(at - Vector3.up * 0.4f, 0.5f, d.cols[1], 0.6f, 0.12f, 2.5f + tier * 0.6f, 0.05f); }
            if (tier >= 4) FxPillar(at - Vector3.up * 0.5f, 1f, d.cols[0], 3.5f, 0.35f, 0.6f);
            switch (d.style)
            {
                case "candy": FxHeart(at + Vector3.up * 0.8f); break;
                case "gold": FxDebris(at, 1f, 3, 6f, 1f, t => { var cn = Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.3f, 0.03f, 0.3f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x806010)); cn.transform.localRotation = Quaternion.Euler(90, 0, 0); }); break;
                case "frost": for (int i = 0; i < 8; i++) fx.Puff(at, Color.white, 0.35f, 0.9f, new Vector3(U.R(-2, 2), U.R(0.5f, 2f), U.R(-2, 2)), 1.6f); break;
                case "fire": for (int i = 0; i < 6; i++) fx.Puff(at, d.cols[i % 2], 0.5f, 0.5f, new Vector3(U.R(-1, 1), U.R(3, 6), U.R(-1, 1)), 1.4f); break;
                case "steam": for (int i = 0; i < 5; i++) fx.Puff(at + Vector3.up * 0.5f, d.cols[0], 0.6f, 1.2f, new Vector3(U.R(-1, 1), U.R(2, 4), U.R(-1, 1)), 2f); break;
                case "bubble": for (int i = 0; i < 10; i++) fx.Puff(at, d.cols[i % 2], U.R(0.15f, 0.35f), U.R(0.8f, 1.3f), new Vector3(U.R(-2, 2), U.R(2, 5), U.R(-2, 2)), 0.5f); break;
            }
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
