using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 연구원 가챠 ----------
    // 연구소에서 코인으로 연구원을 뽑음. 등급 일반/희귀/전설, 같은 종류가 또 나오면 강화.
    // 판이 끝나면 초기화 (Miner 가 새로 만들어지므로 자동).
    public static class ResCfg
    {
        public const int Cost = 400;
        public const int MaxLv = 5;
        public const int MaxedRefund = 200; // 이미 최고 등급·최고 레벨인데 또 나오면 코인으로 돌려줌
        public static readonly string[] GradeName = { L.T("일반"), L.T("희귀"), L.T("전설") };
        public static readonly Color[] GradeCol = { DB.Hex(0xb7c4d8), DB.Hex(0x5aa8ff), DB.Hex(0xffc93c) };
        public static readonly float[] GradeW = { 70, 25, 5 };
        public static readonly float[] GradeWStar = { 55, 33, 12 }; // 별족: 좋은 등급이 더 잘 나옴
        // 되팔기: 연구소에서 연구원을 코인으로 돌려받음 (뽑기 값 400 기준, 등급·레벨 따라)
        public static int SellPrice(int g, int lv) { return new[] { 160, 320, 700 }[g] + 80 * (lv - 1); }
        // 거래할 때 봇이 매기는 값어치 (되판 값의 2배, 봇과 같은 종족이면 1.5배 더)
        public static int Worth(int g, int lv, string race, Miner viewer)
        {
            float v = SellPrice(g, lv) * 2f;
            if (viewer != null && viewer.race != null && viewer.race.id == race) v *= 1.5f;
            return Mathf.RoundToInt(v);
        }
    }

    public class ResDef
    {
        public string id, name, shortDesc;
        public float weight;
        public ResDef(string id, string name, float weight, string shortDesc) { this.id = id; this.name = name; this.weight = weight; this.shortDesc = shortDesc; }
    }

    public class Researcher
    {
        public ResDef def;
        public int grade, lv = 1;
        public string race; // 연구원 종족: 이번 판에 참가한 종족 중에서만 나옴. 내 종족과 같으면 동족 보너스(Lv+1 효과)
        public Transform rig;   // 채굴 연구원: 기지 옆 드릴
        public CharVisual vis;
        public Label label;     // 채굴 연구원: 창고 표시 (내 것만)
    }

    public partial class Miner
    {
        public readonly Dictionary<string, Researcher> res = new Dictionary<string, Researcher>();
        public readonly Dictionary<string, int> store = new Dictionary<string, int>(); // 기지 창고 (채굴 연구원이 캔 것)
        public float drillAcc;
        public int resPulls;

        public Researcher R(string id) { Researcher r; return res.TryGetValue(id, out r) ? r : null; }
        // 효과에 쓰는 레벨: 내 종족 연구원이면 +1 (동족 보너스 → 같은 종족 연구원을 거래로 구할 이유)
        public int L(Researcher r) { return r.lv + (race != null && r.race == race.id ? 1 : 0) + EnhCfg.ResBonus(E("res")); } // + 운빨 강화 "연구원"
        public bool Kin(Researcher r) { return race != null && r.race == race.id; }
        public int StoreCount() { int s = 0; foreach (var kv in store) s += kv.Value; return s; }

        // 효과 수치 (등급 g, 레벨 lv)
        public static float DrillInterval(int g, int lv) { return new[] { 24f, 17f, 11f }[g] * Mathf.Pow(0.88f, lv - 1); }
        public static int StoreCap(int g, int lv) { return new[] { 8, 12, 18 }[g] + 3 * (lv - 1); }
        public static float O2CutOf(int g, int lv) { return Mathf.Min(0.6f, new[] { 0.15f, 0.25f, 0.35f }[g] + 0.05f * (lv - 1)); }
        public static float GuardOf(int g, int lv) { return Mathf.Min(0.45f, new[] { 0.12f, 0.2f, 0.3f }[g] + 0.04f * (lv - 1)); }
        public static float TradeOf(int g, int lv) { return new[] { 0.05f, 0.08f, 0.12f }[g] + 0.02f * (lv - 1); }
        public static int ExploreOf(int g, int lv) { return g + 1 + (lv - 1) / 2; }
        // 포병 연구원: 전투 슬롯 충전 빨리 + 지정 미사일 값 할인 (보통·큰 미사일은 가게에서 안 팜, 2026-12-16)
        public static float GunOf(int g, int lv) { return Mathf.Min(0.25f, new[] { 0.08f, 0.12f, 0.16f }[g] + 0.02f * (lv - 1)); }
        // 정보 연구원: 나를 쏜 사람을 추적해 발사 관제실에서 반격 지정할 수 있게 될 확률
        public static float SpyOf(int g, int lv) { return Mathf.Min(0.7f, new[] { 0.25f, 0.35f, 0.5f }[g] + 0.05f * (lv - 1)); }

        public float O2Cut { get { var r = R("o2"); return r == null ? 0f : O2CutOf(r.grade, L(r)); } }
        public float GuardChance { get { var r = R("guard"); return r == null ? 0f : GuardOf(r.grade, L(r)); } }
        public float SellBonus { get { var r = R("trade"); return r == null ? 0f : TradeOf(r.grade, L(r)); } }
        public int BigMissileCost { get { var r = R("gun"); return Mathf.RoundToInt(Cfg.BigMissileCost * (r == null ? 1f : 1f - GunOf(r.grade, L(r))) * ShopMul / 10f) * 10; } } // 큰 미사일도 포병 할인
        public int MissileCost { get { var r = R("gun"); return Mathf.RoundToInt(Cfg.MissileCost * (r == null ? 1f : 1f - GunOf(r.grade, L(r))) * ShopMul / 10f) * 10; } } // 포병 연구원 + 소라족 할인
        public float SpyChance { get { var r = R("intel"); return r == null ? 0f : SpyOf(r.grade, L(r)); } }
        public bool HasIntel { get { return R("intel") != null; } }
    }

    public partial class Game
    {
        public static readonly ResDef[] ResDefs =
        {
            new ResDef("mine", L.T("채굴 연구원"), 24, L.T("내 기지에서 천천히 자동 채굴 → 기지 창고에 쌓임 (대박은 직접 돌릴 때만)")),
            new ResDef("explore", L.T("탐사 연구원"), 13, L.T("탐사 지점에서 광석을 더 찾아냄")),
            new ResDef("o2", L.T("산소 연구원"), 13, L.T("산소가 덜 닳음")),
            new ResDef("guard", L.T("방어 연구원"), 13, L.T("내 기지로 오는 미사일을 확률로 요격")),
            new ResDef("trade", L.T("상인 연구원"), 13, L.T("광석 팔 때 코인 더 받음")),
            new ResDef("gun", L.T("포병 연구원"), 13, L.T("전투 슬롯 충전이 빨라지고 지정 미사일이 쌈")),
            new ResDef("intel", L.T("정보 연구원"), 13, L.T("상대 코인이 보이고, 나를 쏜 사람을 추적해 발사 관제실에서 그 사람에게 보통 미사일로 반격 가능")),
        };

        public static string EffectText(string id, int g, int lv)
        {
            switch (id)
            {
                case "mine": return Mathf.RoundToInt(Miner.DrillInterval(g, lv)) + L.T("초마다 1개 · 창고 ") + Miner.StoreCap(g, lv) + L.T("칸");
                case "explore": return L.T("탐사할 때 광석 +") + Miner.ExploreOf(g, lv);
                case "o2": return L.T("산소 ") + Mathf.RoundToInt(Miner.O2CutOf(g, lv) * 100) + L.T("% 덜 닳음");
                case "guard": return L.T("요격 확률 ") + Mathf.RoundToInt(Miner.GuardOf(g, lv) * 100) + "%";
                case "trade": return L.T("판매가 +") + Mathf.RoundToInt(Miner.TradeOf(g, lv) * 100) + "%";
                case "gun": return L.T("전투 충전 ") + Mathf.RoundToInt(Miner.GunOf(g, lv) * 100) + L.T("% 빨리 · 지정 미사일 할인");
                case "intel": return L.T("상대 코인 보임 · 반격 추적 ") + Mathf.RoundToInt(Miner.SpyOf(g, lv) * 100) + "%";
            }
            return "";
        }

        public class PullResult { public ResDef def; public int grade; public string race; public string kind; public Researcher r; public bool kin; } // kind: new / gradeup / lvup / refund

        public PullResult PullResearcher(Miner p)
        {
            var tw = new Dictionary<string, float>();
            foreach (var d in ResDefs) tw[d.id] = d.weight;
            string id = U.WPick(tw);
            ResDef def = null; foreach (var d in ResDefs) if (d.id == id) def = d;
            var gw = p.Is("star") ? ResCfg.GradeWStar : ResCfg.GradeW;
            int g = U.WPick(new Dictionary<string, float> { { "0", gw[0] }, { "1", gw[1] }, { "2", gw[2] } })[0] - '0';
            var pr = new PullResult { def = def, grade = g, race = U.Pick(MatchRaces()) };
            p.resPulls++;
            var have = p.R(id);
            if (have == null)
            {
                have = new Researcher { def = def, grade = g, race = pr.race };
                p.res[id] = have;
                pr.kind = "new";
                if (id == "mine") BuildDrillRig(p, have);
            }
            else if (g > have.grade) { have.grade = g; pr.kind = "gradeup"; }
            else if (have.lv < ResCfg.MaxLv) { have.lv++; pr.kind = "lvup"; }
            else { p.coins += ResCfg.MaxedRefund; pr.kind = "refund"; }
            // 중복이어도 이번에 나온 게 내 종족이면 동족 연구원으로 바뀜 (동족 보너스)
            pr.kin = false;
            if (pr.kind != "new" && pr.race == p.race.id && have.race != p.race.id) { SetResRace(have, pr.race); pr.kin = true; }
            pr.r = have;
            if (p.isBot && pr.grade == 2 && me != null) Toast(p.name + L.T("이(가) 전설 ") + def.name + L.T("을(를) 뽑았어요!"), 2);
            return pr;
        }

        // 이번 판에 참가한 종족들 (연구원은 이 중에서만 나옴 → 서로 바꿀 이유가 생김)
        public string[] MatchRaces()
        {
            var l = new List<string>();
            foreach (var q in players) if (q.race != null && !l.Contains(q.race.id)) l.Add(q.race.id);
            if (l.Count == 0) foreach (var r in DB.Races) l.Add(r.id);
            return l.ToArray();
        }

        public static ResDef ResDefOf(string id) { foreach (var d in ResDefs) if (d.id == id) return d; return null; }

        // 연구원 종족 바꾸기 (채굴 연구원은 기지 옆 캐릭터도 갈아 끼움)
        public void SetResRace(Researcher r, string race)
        {
            if (r.race == race) return;
            r.race = race;
            if (r.rig == null) return;
            var who = r.rig.Find("researcher");
            if (who == null) return;
            if (r.vis != null && r.vis.root != null) Destroy(r.vis.root.gameObject);
            r.vis = new CharVisual(DB.Race(race), who);
        }

        // 연구원 내보내기 (되팔기 / 거래로 넘김). 기지 창고에 쌓인 광석은 그대로 남음
        public void RemoveResearcher(Miner p, string id)
        {
            var r = p.R(id);
            if (r == null) return;
            p.res.Remove(id);
            if (r.rig != null)
            {
                Vector3 rp = r.rig.position;
                colls.RemoveAll(c => Mathf.Abs(c.x - rp.x) < 0.01f && Mathf.Abs(c.y - rp.z) < 0.01f);
                Destroy(r.rig.gameObject);
                r.rig = null;
            }
            if (r.label != null) { labels.Remove(r.label); r.label = null; }
            if (id == "mine") p.drillAcc = 0f;
        }

        // 연구원 받기 (거래). 이미 같은 연구원이 있으면 합침: 높은 등급 + 레벨 +1, 둘 중 내 종족이 있으면 동족으로
        public Researcher GiveResearcher(Miner p, string id, int g, int lv, string race)
        {
            var def = ResDefOf(id);
            if (def == null) return null;
            g = Mathf.Clamp(g, 0, 2); lv = Mathf.Clamp(lv, 1, ResCfg.MaxLv);
            var have = p.R(id);
            if (have == null)
            {
                have = new Researcher { def = def, grade = g, lv = lv, race = race };
                p.res[id] = have;
                if (id == "mine") BuildDrillRig(p, have);
                return have;
            }
            have.grade = Mathf.Max(have.grade, g);
            have.lv = Mathf.Min(ResCfg.MaxLv, Mathf.Max(have.lv, lv) + 1);
            if (race == p.race.id) SetResRace(have, race);
            return have;
        }

        // 채굴 연구원: 기지 옆에 작은 드릴 + 연구원 캐릭터
        void BuildDrillRig(Miner p, Researcher r)
        {
            var site = p.site;
            var rig = new GameObject("DrillRig_" + p.name).transform;
            rig.SetParent(world, false);
            Vector3 local = new Vector3(5.2f, 0f, 1.6f);
            Vector3 wp = site.pos + (site.tr != null ? site.tr.rotation : Quaternion.identity) * local;
            rig.position = U.OnGround(wp.x, wp.z);
            rig.rotation = site.tr != null ? site.tr.rotation : Quaternion.identity;
            Toon.Prim(PrimitiveType.Cylinder, rig, new Vector3(0, 0.15f, 0), new Vector3(2.2f, 0.15f, 2.2f), DB.Hex(0x4a4e5c));
            Toon.Prim(PrimitiveType.Cube, rig, new Vector3(-0.7f, 1.4f, 0), new Vector3(0.25f, 2.6f, 0.25f), DB.Hex(0xffb84d));
            Toon.Prim(PrimitiveType.Cube, rig, new Vector3(0.7f, 1.4f, 0), new Vector3(0.25f, 2.6f, 0.25f), DB.Hex(0xffb84d));
            Toon.Prim(PrimitiveType.Cube, rig, new Vector3(0, 2.7f, 0), new Vector3(1.7f, 0.3f, 0.5f), DB.Hex(0xffb84d));
            var bit = new GameObject("bit").transform; bit.SetParent(rig, false); bit.localPosition = new Vector3(0, 1.2f, 0);
            Toon.Prim(PrimitiveType.Cylinder, bit, new Vector3(0, 0.6f, 0), new Vector3(0.5f, 0.6f, 0.5f), DB.Hex(0xa4adbb));
            var tip = Toon.Prim(PrimitiveType.Capsule, bit, new Vector3(0, -0.3f, 0), new Vector3(0.45f, 0.7f, 0.45f), DB.Hex(0xe6fbff));
            // 창고 상자
            var crate = Toon.Prim(PrimitiveType.Cube, rig, new Vector3(0f, 0.55f, -1.9f), new Vector3(1.4f, 1f, 1.1f), DB.Hex(0x8a5a3a));
            Toon.Prim(PrimitiveType.Cube, crate.transform, new Vector3(0, 0.52f, 0), new Vector3(1.05f, 0.08f, 1.05f), p.race.col);
            var pile = new GameObject("pile").transform; pile.SetParent(rig, false); pile.localPosition = new Vector3(0, 1.1f, -1.9f);
            var pileCubes = new List<GameObject>();
            for (int i = 0; i < 8; i++)
            {
                var c = Toon.Prim(PrimitiveType.Cube, pile, new Vector3((i % 3 - 1) * 0.35f, (i / 3) * 0.28f, (i % 2) * 0.25f - 0.1f), Vector3.one * 0.3f, DB.Hex(0xe08a4a), 0.02f);
                c.transform.localRotation = Quaternion.Euler(0, i * 37f, 20f);
                c.SetActive(false);
                pileCubes.Add(c);
            }
            // 연구원 캐릭터 (작게)
            var who = new GameObject("researcher").transform; who.SetParent(rig, false);
            who.localPosition = new Vector3(1.6f, 0f, -0.6f); who.localScale = Vector3.one * 0.6f; who.localRotation = Quaternion.Euler(0, -60f, 0);
            r.vis = new CharVisual(DB.Race(r.race), who);
            r.rig = rig;
            colls.Add(new Vector3(rig.position.x, rig.position.z, 1.3f));
            var pp = p; var rr = r; float ph = Random.value * 5f;
            anim.Add(t =>
            {
                if (rig == null) return;
                bool on = !pp.dead && pp.StoreCount() < Miner.StoreCap(rr.grade, pp.L(rr));
                bit.localRotation = Quaternion.Euler(0, on ? t * 720f : 0f, 0);
                bit.localPosition = new Vector3(0, 1.2f + (on ? Mathf.Sin(t * 14f) * 0.08f : 0.4f), 0);
                if (rr.vis != null) rr.vis.Animate(t + ph, 0f, pp.dead);
                int n = Mathf.Min(pileCubes.Count, pp.StoreCount());
                for (int i = 0; i < pileCubes.Count; i++) if (pileCubes[i].activeSelf != i < n) pileCubes[i].SetActive(i < n);
            });
            if (p == me)
            {
                r.label = new Label { pos = () => rig != null ? rig.position + Vector3.up * 3.6f : Vector3.one * 1e6f, text = () => pp.dead || rig == null ? null : L.T("창고 ") + pp.StoreCount() + "/" + Miner.StoreCap(rr.grade, pp.L(rr)), maxD = 60f };
                labels.Add(r.label);
            }
        }

        // 매 프레임: 자동 채굴 + 창고 회수
        void UpdateResearchers(float dt)
        {
            foreach (var p in players)
            {
                if (p.dead) continue;
                var r = p.R("mine");
                if (r != null)
                {
                    int cap = Miner.StoreCap(r.grade, p.L(r));
                    if (p.StoreCount() < cap)
                    {
                        p.drillAcc += dt;
                        if (p.drillAcc >= Miner.DrillInterval(r.grade, p.L(r)))
                        {
                            p.drillAcc = 0f;
                            // 자동 채굴은 한 개씩만: 3개 맞추는 대박은 없음. 보석은 직접 돌릴 때보다 덜 나옴
                            var w = new Dictionary<string, float>();
                            foreach (var kv in p.slotW) w[kv.Key] = kv.Value * (kv.Key == "cu" || kv.Key == "ag" ? 1.6f : 0.6f);
                            string k = U.WPick(w);
                            int n = r.grade == 2 && U.Chance(0.2f) ? 2 : 1;
                            int c; p.store.TryGetValue(k, out c); p.store[k] = c + Mathf.Min(n, cap - p.StoreCount());
                            if (r.rig != null && me != null && Vector3.Distance(cam.transform.position, r.rig.position) < 70f)
                                for (int i = 0; i < 6; i++) fx.Puff(r.rig.position + Vector3.up * 0.6f, DB.Ore(k).col, 0.25f, 0.7f, new Vector3(U.R(-2, 2), U.R(2, 5), U.R(-2, 2)), 1f);
                        }
                    }
                    else p.drillAcc = 0f;
                }
                // 기지 근처에 오면 창고 광석을 가방으로
                if (p.StoreCount() > 0 && p.room == null && U.DistXZ(p.pos, p.site.pos) < 9f)
                {
                    int took = 0;
                    var keys = new List<string>(p.store.Keys);
                    foreach (var k in keys)
                    {
                        int t = p.AddOre(k, p.store[k]);
                        p.store[k] -= t; took += t;
                    }
                    if (took > 0 && p == me)
                    {
                        Snd.Collect();
                        Toast(L.T("기지 창고에서 광석 ") + took + L.T("개 챙김") + (p.StoreCount() > 0 ? L.T(" (가방 꽉 참, ") + p.StoreCount() + L.T("개 남음)") : ""), 2);
                        if (r != null && r.rig != null) for (int i = 0; i < 12; i++) fx.Puff(r.rig.position + Vector3.up, CAccent, 0.3f, 0.6f, (me.pos - r.rig.position) * 1.5f + Vector3.up * 3f, 1f);
                    }
                    else if (took == 0 && p == me && storeWarnT <= 0f) { storeWarnT = 6f; Toast(L.T("가방이 꽉 차서 창고 광석을 못 챙겨요"), 1); }
                }
            }
            storeWarnT -= dt;
        }
        float storeWarnT;

        // 정보 연구원: 미사일이 날아오면 쏜 사람을 추적 → 확률로 반격 표식 (그 사람에게 보통 미사일 지정 발사)
        // 미사일은 모든 컴퓨터에서 같이 만들어지지만, 심볼은 각자 자기 것만 (봇은 방장이 계산)
        void SpyTrace(Miner from, Miner target)
        {
            if (from == null || target == null || from == target || target.dead) return;
            bool mine = target == me || (target.isBot && !Net.IsClientOnly);
            if (!mine || target.SpyChance <= 0f || !U.Chance(target.SpyChance)) return;
            target.revenge = from;
            if (target == me) Toast(L.T("정보 연구원: ") + from.name + L.T("이(가) 쏜 걸 알아냈어요! 발사 관제실에서 보통 미사일로 반격 지정 가능"), 2);
        }

        // 탐사 연구원 보너스
        void ExploreBonus(Miner p, List<string> got)
        {
            var r = p.R("explore");
            if (r == null) return;
            string k = U.Pick(new[] { "ag", "au", "au", "sap" });
            int t = p.AddOre(k, Miner.ExploreOf(r.grade, p.L(r)));
            if (t > 0) got.Add(L.T("연구원 발견: ") + DB.Ore(k).name + " " + t);
        }

        // =====================================================================
        // 연구소 UI: 연구원 뽑기 탭
        // =====================================================================
        int labTab; // 0 연구원, 1 운빨 강화 (탈것은 상인 가게로 옮김)
        bool resSpin; float resT; PullResult resLast; float resRevealT = -1f;
        const float ResSpinDur = 1.7f;

        void DoResearcherPull()
        {
            if (resSpin || me.coins < ResCfg.Cost) return;
            me.coins -= ResCfg.Cost;
            resSpin = true; resT = 0f; resRevealT = -1f;
            resLast = PullResearcher(me);
        }

        void UpdateResearcherPanel(float dt)
        {
            if (resRevealT >= 0f) resRevealT += dt;
            if (!resSpin) return;
            resT += dt;
            // 점점 빨라지는 딸깍
            float iv = Mathf.Lerp(0.16f, 0.04f, resT / ResSpinDur);
            if (Mathf.Repeat(resT, iv) < dt) Snd.Tone(500f + resT * 500f, 0.03f, 1, 0.25f);
            if (resT >= ResSpinDur)
            {
                resSpin = false; resRevealT = 0f;
                Snd.Reveal(resLast.grade);
                if (resLast.grade == 2) { Flash(ResCfg.GradeCol[2], 0.9f); shake = Mathf.Max(shake, 0.5f); CoinRain(40, ResCfg.GradeCol[2]); }
                else if (resLast.grade == 1) Flash(ResCfg.GradeCol[1], 0.45f);
            }
        }

        void DrawLabTabs()
        {
            GUILayout.BeginHorizontal();
            bool idle = !resSpin && !enhSpin;
            if (Btn(L.T("연구원 뽑기 (") + ResCfg.Cost + ")", idle, labTab == 0, GUILayout.Width(190))) labTab = 0;
            if (Btn(L.T("운빨 강화"), idle, labTab == 1, GUILayout.Width(170))) labTab = 1;
            GUILayout.FlexibleSpace();
            GUILayout.Label(CoinsLine(), sLabel, GUILayout.Width(110));
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        void DrawResearcherTab()
        {
            GUILayout.Label(L.T("연구원 뽑기"), sTitle, GUILayout.Height(38));
            GUILayout.Label(L.T("일반 ") + (int)(me.Is("star") ? ResCfg.GradeWStar[0] : ResCfg.GradeW[0]) + L.T("% · 희귀 ") + (int)(me.Is("star") ? ResCfg.GradeWStar[1] : ResCfg.GradeW[1]) + L.T("% · 전설 ") + (int)(me.Is("star") ? ResCfg.GradeWStar[2] : ResCfg.GradeW[2]) + "%" + (me.Is("star") ? " <color=" + Hx(CAccent) + L.T(">(별족 보너스)</color>") : "") + L.T(". 같은 연구원이 또 나오면 강화 (최대 Lv") + ResCfg.MaxLv + L.T("). 연구원은 이번 판 참가 종족 중에서만 나오고, <color=") + Hx(CAccent) + L.T(">내 종족이면 동족 보너스(효과 Lv+1)</color>. 다른 광부와 [") + Keys.Name("trade") + L.T("] 거래로 바꾸거나 여기서 되팔 수 있어요. 판 끝나면 초기화."), sSmall);
            Rect row = GUILayoutUtility.GetRect(10, 150);
            Vector2 c = new Vector2(row.center.x, row.y + 75);
            if (resSpin)
            {
                // 캡슐이 점점 세게 흔들림
                float k = resT / ResSpinDur;
                float jx = Mathf.Sin(T * (30f + k * 50f)) * (4f + k * 14f);
                DrawCapsule(new Vector2(c.x + jx, c.y), 1f + k * 0.15f, Color.Lerp(DB.Hex(0xff7eb6), Color.white, Mathf.Repeat(T * 6f, 1f) < 0.5f ? k * 0.5f : 0f));
            }
            else if (resLast != null && resRevealT >= 0f)
            {
                Color gc = ResCfg.GradeCol[resLast.grade];
                // 주위를 도는 반짝이
                int rays = resLast.grade == 2 ? 18 : resLast.grade == 1 ? 12 : 6;
                for (int i = 0; i < rays; i++)
                {
                    float a = i * Mathf.PI * 2f / rays + T * (resLast.grade == 2 ? 1.6f : 0.8f);
                    float rad = 78f + Mathf.Sin(T * 4f + i) * 8f + resLast.grade * 6f;
                    float sz = 6f + resLast.grade * 3f + Mathf.Sin(T * 7f + i * 1.7f) * 2f;
                    Fill(new Rect(c.x + Mathf.Cos(a) * rad - sz / 2, c.y + Mathf.Sin(a) * rad * 0.8f - sz / 2, sz, sz), new Color(gc.r, gc.g, gc.b, 0.85f), sz / 2);
                }
                float pop = Mathf.Min(1f, resRevealT / 0.25f);
                float s = (1f + Mathf.Sin(pop * Mathf.PI) * 0.25f) * pop;
                float R0 = 54f * s;
                Fill(new Rect(c.x - R0 - 4, c.y - R0 - 4, (R0 + 4) * 2, (R0 + 4) * 2), gc, R0 + 4);
                Color rc = DB.Race(resLast.race).col;
                Fill(new Rect(c.x - R0, c.y - R0, R0 * 2, R0 * 2), rc, R0);
                // 눈
                for (int e = -1; e <= 1; e += 2)
                {
                    Fill(new Rect(c.x + e * R0 * 0.32f - R0 * 0.12f, c.y - R0 * 0.2f, R0 * 0.24f, R0 * 0.3f), DB.Hex(0x3a2418), R0 * 0.12f);
                    Fill(new Rect(c.x + e * R0 * 0.32f - R0 * 0.04f, c.y - R0 * 0.16f, R0 * 0.08f, R0 * 0.08f), Color.white, R0 * 0.04f);
                }
                string stars = new string('★', resLast.grade + 1);
                GUI.Label(new Rect(c.x - 100, c.y + R0 - 6, 200, 30), "<color=" + Hx(gc) + "><b>" + stars + "</b></color>", sCenter);
            }
            else DrawCapsule(c, 1f, DB.Hex(0xff7eb6));

            string msg = "";
            if (!resSpin && resLast != null && resRevealT >= 0f)
            {
                var gc = Hx(ResCfg.GradeCol[resLast.grade]);
                string who = DB.Race(resLast.race).name + " ";
                switch (resLast.kind)
                {
                    case "new": msg = "<color=" + gc + ">[" + ResCfg.GradeName[resLast.grade] + "]</color> " + who + resLast.def.name + L.T(" 합류!"); break;
                    case "gradeup": msg = resLast.def.name + L.T(" 등급 업 → <color=") + gc + ">" + ResCfg.GradeName[resLast.grade] + "</color>!"; break;
                    case "lvup": msg = resLast.def.name + L.T(" 중복 → <b>Lv") + resLast.r.lv + L.T("</b> 강화!"); break;
                    default: msg = resLast.def.name + L.T(" 이미 최고라 ") + ResCfg.MaxedRefund + L.T("코인으로 돌려받음"); break;
                }
                if (resLast.kin) msg += " <color=" + Hx(CAccent) + L.T(">동족 연구원으로 교체!</color>");
            }
            GUILayout.Label(msg, sCenter, GUILayout.Height(32));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn(L.T("연구원 뽑기 (") + ResCfg.Cost + L.T("코인)"), me.coins >= ResCfg.Cost && !resSpin, true, GUILayout.Width(240))) DoResearcherPull();
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(6);
            // 내 연구원 목록
            foreach (var d in ResDefs)
            {
                var r = me.R(d.id);
                GUILayout.BeginHorizontal(GUILayout.Height(24));
                if (r == null)
                {
                    GUILayout.Label("<color=" + Hx(CDim) + ">· " + d.name + " — " + d.shortDesc + "</color>", sSmall);
                }
                else
                {
                    GUILayout.Label(ResLine(r) + "  <color=" + Hx(CDim) + ">" + EffectText(d.id, r.grade, me.L(r)) + "</color>", St(sLabel, size: 13));
                    int price = ResCfg.SellPrice(r.grade, r.lv);
                    bool confirm = sellAsk == d.id && T < sellAskT;
                    if (Btn(confirm ? L.T("정말 팔기?") : L.T("되팔기 +") + price, !resSpin, confirm, GUILayout.Width(118)))
                    {
                        if (confirm) { DoResearcherSell(d.id); sellAsk = null; }
                        else { sellAsk = d.id; sellAskT = T + 3f; }
                    }
                }
                GUILayout.EndHorizontal();
            }
        }

        string sellAsk; float sellAskT;

        // "★★ 채굴 연구원 Lv2 · 바위족(동족)"
        public string ResLine(Researcher r, Miner owner = null)
        {
            owner = owner ?? me;
            var rc = DB.Race(r.race);
            return "<color=" + Hx(ResCfg.GradeCol[r.grade]) + "><b>" + new string('★', r.grade + 1) + " " + r.def.name + "</b></color> Lv" + r.lv
                + " <color=" + Hx(rc.col) + ">" + rc.name + "</color>" + (owner != null && owner.Kin(r) ? "<color=" + Hx(CAccent) + L.T(">(동족)</color>") : "");
        }

        // 되팔기: 연구원을 내보내고 코인을 받음
        void DoResearcherSell(string id)
        {
            var r = me.R(id);
            if (r == null || resSpin) return;
            int price = ResCfg.SellPrice(r.grade, r.lv);
            RemoveResearcher(me, id);
            me.coins += price;
            if (resLast != null && resLast.r == r) { resLast = null; resRevealT = -1f; }
            Snd.Collect();
            Toast(r.def.name + L.T("을(를) 내보내고 ") + price + L.T("코인을 받았어요"), 2);
        }

        void DrawCapsule(Vector2 c, float s, Color top)
        {
            float R0 = 56f * s;
            Fill(new Rect(c.x - R0 - 4, c.y - R0 - 4, (R0 + 4) * 2, (R0 + 4) * 2), DB.Hex(0x111111), R0 + 4);
            Fill(new Rect(c.x - R0, c.y - R0, R0 * 2, R0 * 2), DB.Hex(0xf4f0ff), R0);
            Fill(new Rect(c.x - R0, c.y - R0, R0 * 2, R0), top, R0 / 2f);
            Fill(new Rect(c.x - R0, c.y - R0 / 2f, R0 * 2, R0 / 2f), top, 0f);
            Fill(new Rect(c.x - R0, c.y - 3, R0 * 2, 6), DB.Hex(0x111111), 0f);
            Fill(new Rect(c.x - R0 * 0.6f, c.y - R0 * 0.75f, R0 * 0.35f, R0 * 0.2f), new Color(1, 1, 1, 0.6f), R0 * 0.1f);
            GUI.Label(new Rect(c.x - R0, c.y - R0, R0 * 2, R0 * 2), "?", sHuge);
        }

        // HUD: 내 연구원 요약 (왼쪽 정보 상자 아래)
        void DrawResearcherHUD()
        {
            if (me.res.Count == 0) return;
            float h = 28 + me.res.Count * 20;
            Rect r = new Rect(14, LeftY(0), 250, h);
            Box(r);
            GUI.Label(new Rect(r.x + 14, r.y + 6, 220, 20), L.T("연구원"), sSmall);
            float y = r.y + 24;
            foreach (var d in ResDefs)
            {
                var rs = me.R(d.id);
                if (rs == null) continue;
                string extra = d.id == "mine" ? L.T("  창고 ") + me.StoreCount() + "/" + Miner.StoreCap(rs.grade, me.L(rs)) : "";
                var rc = DB.Race(rs.race);
                GUI.Label(new Rect(r.x + 14, y, 230, 20), "<color=" + Hx(ResCfg.GradeCol[rs.grade]) + ">" + new string('★', rs.grade + 1) + "</color> " + d.name.Replace(" 연구원", "") + " Lv" + rs.lv + " <color=" + Hx(rc.col) + ">" + rc.name.Replace("족", "") + (me.Kin(rs) ? "+" : "") + "</color><color=" + Hx(CDim) + ">" + extra + "</color>", St(sLabel, size: 13));
                y += 20;
            }
        }
    }
}
