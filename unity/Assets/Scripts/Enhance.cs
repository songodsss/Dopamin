using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 운빨 강화 (연구소 "운빨 강화" 탭) ----------
    // 코인을 내고 +1 ~ +5 까지 강화. 단계가 오를수록 성공 확률이 떨어짐 (90/70/50/30/15%).
    //  - 실패해도 부서지거나 내려가지 않음. 코인만 잃고, 실패할 때마다 다음 확률 +5%p (성공하면 초기화)
    //  - 5% 확률 "대박 성공": 한 번에 +2 (큰 번쩍임·코인비)
    //  - 강화 대상: 탐사 삽 · 채굴 드릴 · 슬롯 행운 · 연구원 · 기지 장갑 · 탈것 배터리
    //  - 판이 끝나면 초기화 (Miner 가 새로 만들어지므로 자동)
    //  - 온라인: 연구원 뽑기처럼 각자 자기 화면에서 굴리고, 레벨은 프로필(7번째 칸)로 모두에게 보냄.
    //    기지 장갑 피해 계산은 방장이 그 레벨로 함
    public static class EnhCfg
    {
        public const int MaxLv = 5;
        public static readonly int[] Cost = { 500, 800, 1200, 1800, 2500 };     // 지금 단계 → 다음 단계 값
        public static readonly float[] Chance = { 0.9f, 0.7f, 0.5f, 0.3f, 0.15f }; // 지금 단계 → 다음 단계 성공 확률
        public const float Pity = 0.05f;      // 실패할 때마다 다음 확률 +5%p
        public const float GreatChance = 0.05f; // 성공했을 때 5% = 대박 성공 (+2)
        public const float SpinDur = 1.3f;

        public static readonly string[] Ids = { "shovel", "drill", "slot", "res", "armor", "veh" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "shovel": return L.T("탐사 삽");
                case "drill": return L.T("채굴 드릴");
                case "slot": return L.T("슬롯 행운");
                case "res": return L.T("연구원");
                case "armor": return L.T("기지 장갑");
                case "veh": return L.T("탈것 배터리");
            }
            return id;
        }
        public static Color Col(string id)
        {
            switch (id)
            {
                case "shovel": return DB.Hex(0xb07a5a);
                case "drill": return DB.Hex(0xffb347);
                case "slot": return DB.Hex(0xffc93c);
                case "res": return DB.Hex(0x5aa8ff);
                case "armor": return DB.Hex(0x9aa8bb);
                case "veh": return DB.Hex(0x6fd6ff);
            }
            return Color.white;
        }
        public static string Glyph(string id)
        {
            switch (id)
            {
                case "shovel": return "♠";
                case "drill": return "⚙";
                case "slot": return "7";
                case "res": return "★";
                case "armor": return "◆";
                case "veh": return "⚡";
            }
            return "?";
        }

        // ----- 효과 수치 (lv = 0~5) -----
        public static float ShovelTime(int lv) { return 0.8f * (1f - 0.12f * lv); }   // 탐사 시간 0.8초 → +5면 0.32초
        public static float ShovelDouble(int lv) { return 0.12f * lv; }              // 삽 보너스 광석이 2개 나올 확률
        public static float DrillSpeed(int lv) { return 1f + 0.15f * lv; }           // 직접 캐기 속도
        public static float DrillCharge(int lv) { return 1f - 0.06f * lv; }          // 슬롯 드릴 충전 시간 배수
        public static float SlotJack(int lv) { return 0.025f * lv; }                 // 슬롯을 돌릴 때 이 확률로 무조건 잭팟 (구리·은·금만, 상금통 안 깨지게)
        // 슬롯 행운 단계별 '보석 잭팟 확정' 확률 (원래 보석 잭팟 약 0.1%에 더해짐). +4 ≈ 200번에 1번, +5 ≈ 100번에 1번 (2026-12-12)
        public static readonly float[] SlotGemTbl = { 0f, 0.0005f, 0.0012f, 0.0025f, 0.004f, 0.009f };
        public static float SlotGem(int lv) { return SlotGemTbl[Mathf.Clamp(lv, 0, SlotGemTbl.Length - 1)]; }
        public static float SlotGemTotal(int lv) { return 0.00103f + SlotGem(lv); }
        public static int ResBonus(int lv) { return (lv + 1) / 2; }                  // 연구원 효과 Lv +0/1/1/2/2/3
        public static float Armor(int lv) { return 0.04f * lv; }                     // 미사일 피해 -4%씩 (최대 -20%). 수리가 없어서 적당히
        public static float VehRange(int lv) { return 1f + 0.2f * lv; }              // 탈것 배터리 거리 배수 (+5면 2배)

        public static string Effect(string id, int lv)
        {
            switch (id)
            {
                case "shovel": return L.T("탐사 ") + ShovelTime(lv).ToString("0.00") + L.T("초 · 보너스 광석 2개 ") + Mathf.RoundToInt(ShovelDouble(lv) * 100) + "%";
                case "drill": return L.T("캐기 속도 ×") + DrillSpeed(lv).ToString("0.00") + L.T(" · 슬롯 충전 -") + Mathf.RoundToInt((1f - DrillCharge(lv)) * 100) + "%";
                case "slot": return L.T("잭팟 확률 +") + (SlotJack(lv) * 100f).ToString("0.#") + L.T("% · 보석 잭팟 ") + Mathf.RoundToInt(1f / SlotGemTotal(lv)) + L.T("번에 1번");
                case "res": return L.T("모든 연구원 효과 Lv +") + ResBonus(lv);
                case "armor": return L.T("미사일 피해 -") + Mathf.RoundToInt(Armor(lv) * 100) + "%";
                case "veh": return L.T("탈것 이동 거리 ×") + VehRange(lv).ToString("0.0");
            }
            return "";
        }
        public static string Desc(string id)
        {
            switch (id)
            {
                case "shovel": return L.T("탐사 삽을 들고 탐사할 때 더 빨리 파고, 보너스 광석이 2개 나올 때가 있어요");
                case "drill": return L.T("R 꾹 직접 캐기가 빨라지고, 광산 슬롯 드릴 충전도 빨라져요");
                case "slot": return L.T("광산 슬롯에서 구리·은·금 잭팟이 더 잘 터지고, 보석 잭팟도 조금 더 잘 터져요. 전투 슬롯 당첨도 단계마다 ×1.08");
                case "res": return L.T("내 연구원 전부 레벨이 오른 것처럼 효과가 세져요");
                case "armor": return L.T("내 기지가 미사일에 덜 깎여요 (수리가 없으니 조금만)");
                case "veh": return L.T("탈것 배터리로 더 멀리 갈 수 있어요");
            }
            return "";
        }
    }

    public partial class Miner
    {
        public bool fluffLuck; // 이번 슬롯에서 솜털 행운으로 다시 돌렸는지 (메시지용)
        public readonly Dictionary<string, int> enh = new Dictionary<string, int>();      // 강화 단계
        public readonly Dictionary<string, int> enhFail = new Dictionary<string, int>();  // 연속 실패 (확률 보정)
        public int enhTries;

        public int E(string id) { int v; return enh.TryGetValue(id, out v) ? v : 0; }
        public float EnhChance(string id)
        {
            int lv = E(id);
            if (lv >= EnhCfg.MaxLv) return 0f;
            int f; enhFail.TryGetValue(id, out f);
            return Mathf.Min(1f, EnhCfg.Chance[lv] + (EnhCfg.Pity + (Is("star") ? Abil.StarPity : 0f)) * f + (Is("star") ? Abil.StarEnhance : 0f)); // 별족: 기본 +5%p, 실패할 때마다 +5%p 더
        }
        public int EnhCost(string id) { int lv = E(id); return lv >= EnhCfg.MaxLv ? 0 : EnhCfg.Cost[lv]; }

        // 기지 장갑: 피해를 줄임 (반올림해서 정수)
        public int ArmorDmg(int dmg) { return E("armor") <= 0 ? dmg : Mathf.Max(1, Mathf.RoundToInt(dmg * (1f - EnhCfg.Armor(E("armor"))))); }
        public float ChargeTime { get { return chTime * EnhCfg.DrillCharge(E("drill")); } }

        public string EnhToNet()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var id in EnhCfg.Ids) { if (sb.Length > 0) sb.Append(','); sb.Append(E(id)); }
            return sb.ToString();
        }
        public void EnhFromNet(string s)
        {
            var f = s.Split(',');
            for (int i = 0; i < EnhCfg.Ids.Length && i < f.Length; i++)
            {
                int v;
                if (int.TryParse(f[i], out v)) enh[EnhCfg.Ids[i]] = Mathf.Clamp(v, 0, EnhCfg.MaxLv);
            }
        }
    }

    public partial class Game
    {
        // 결과: 0 실패, 1 성공, 2 대박 성공(+2)
        public int TryEnhance(Miner p, string id)
        {
            int lv = p.E(id);
            if (lv >= EnhCfg.MaxLv) return -1;
            int cost = EnhCfg.Cost[lv];
            if (p.coins < cost) return -1;
            p.coins -= cost; p.enhTries++;
            int f; p.enhFail.TryGetValue(id, out f);
            if (!U.Chance(p.EnhChance(id)))
            {
                p.enhFail[id] = f + 1;
                return 0;
            }
            p.enhFail[id] = 0;
            bool great = U.Chance(EnhCfg.GreatChance) && lv + 2 <= EnhCfg.MaxLv;
            p.enh[id] = Mathf.Min(EnhCfg.MaxLv, lv + (great ? 2 : 1));
            if (p.isBot && me != null && (great || p.enh[id] == EnhCfg.MaxLv))
                Toast(p.name + L.T("이(가) ") + EnhCfg.Name(id) + " " + (great ? L.T("대박 성공! ") : "") + "+" + p.enh[id] + L.T(" 강화!"), 2);
            return great ? 2 : 1;
        }

        // 슬롯 굴리기 (사람·봇 공용): 슬롯 행운 강화면 가끔 무조건 잭팟
        public static string[] RollSlot(Miner p)
        {
            var res = new string[3];
            for (int i = 0; i < 3; i++) res[i] = U.WPick(p.slotW);
            p.fluffLuck = false;
            if (p.Is("fluff") && res[0] != res[1] && res[1] != res[2] && res[0] != res[2] && U.Chance(Abil.FluffReroll))
            { // 솜털족 행운: 꽝이면 솜털이 날려서 한 번 더 (2026-12-08)
                for (int i = 0; i < 3; i++) res[i] = U.WPick(p.slotW);
                p.fluffLuck = true;
            }
            JpTune(p, res); // 싼 잭팟은 덜, 보석 잭팟은 살짝 더 (SlotPot.cs, 유저 2026-12-12)
            if (p.E("slot") > 0 && U.Chance(EnhCfg.SlotJack(p.E("slot"))))
            { // 강화 잭팟은 구리·은·금 중에서 (보석이면 상금통이 너무 쉽게 터짐, 2026-12-12)
                string k = res[0];
                for (int n = 0; n < 20 && k != "cu" && k != "ag" && k != "au"; n++) k = U.WPick(p.slotW);
                if (k != "cu" && k != "ag" && k != "au") k = "cu";
                res[0] = res[1] = res[2] = k;
            }
            else if (p.E("slot") > 0 && U.Chance(EnhCfg.SlotGem(p.E("slot"))))
            { // 보석 잭팟 확정: 사파이어 72% · 에메랄드 22% · 다이아 6%
                float g = Random.value;
                string k = g < 0.72f ? "sap" : g < 0.94f ? "eme" : "dia";
                res[0] = res[1] = res[2] = k;
            }
            return res;
        }

        // ---------- 봇 ----------
        // 연구소에 온 김에 가끔 강화. 어떤 걸 고를지: 기지가 깎였으면 장갑, 아니면 드릴/슬롯/연구원 위주
        void BotEnhance(Miner p)
        {
            if (U.Chance(BotLv == 0 ? 0.35f : 0.55f) == false) return;
            var w = new Dictionary<string, float>
            {
                { "drill", 3f }, { "slot", 3f }, { "shovel", 1f },
                { "res", p.res.Count >= 2 ? 3f : 0.5f },
                { "armor", p.baseHP < Cfg.BaseHP * 0.7f ? 4f : 1f },
                { "veh", p.veh.Count > 0 ? 1.5f : 0f },
            };
            for (int n = 0; n < 3; n++)
            {
                string id = U.WPick(w);
                if (p.E(id) >= EnhCfg.MaxLv || p.coins < p.EnhCost(id) + 600) return; // 미사일 살 돈은 남김
                TryEnhance(p, id);
                if (!U.Chance(0.4f)) return;
            }
        }

        // =====================================================================
        // 연구소 UI: 운빨 강화 탭
        // =====================================================================
        string enhSel = "drill";
        bool enhSpin; float enhT, enhRevealT = -1f; int enhLast = -1; string enhLastId; int enhLastLv;

        void DoEnhance()
        {
            if (enhSpin || me.E(enhSel) >= EnhCfg.MaxLv || me.coins < me.EnhCost(enhSel)) return;
            enhLastId = enhSel; enhLastLv = me.E(enhSel);
            enhLast = TryEnhance(me, enhSel);
            if (enhLast < 0) return;
            enhSpin = true; enhT = 0f; enhRevealT = -1f;
        }

        void UpdateEnhancePanel(float dt)
        {
            if (enhRevealT >= 0f) enhRevealT += dt;
            if (!enhSpin) return;
            enhT += dt;
            float iv = Mathf.Lerp(0.18f, 0.035f, enhT / EnhCfg.SpinDur);
            if (Mathf.Repeat(enhT, iv) < dt) Snd.Tone(380f + enhT * 700f, 0.03f, 3, 0.3f);
            if (enhT >= EnhCfg.SpinDur)
            {
                enhSpin = false; enhRevealT = 0f;
                Color c = EnhCfg.Col(enhLastId);
                if (enhLast == 2)
                {
                    Snd.Jackpot(); Flash(DB.Hex(0xffc93c), 1f); shake = Mathf.Max(shake, 0.7f);
                    CoinRain(60, DB.Hex(0xffc93c));
                    Banner(L.T("대박 성공! ") + EnhCfg.Name(enhLastId) + " +" + me.E(enhLastId), DB.Hex(0xffc93c), 2.6f);
                }
                else if (enhLast == 1)
                {
                    Snd.Reveal(me.E(enhLastId) >= 4 ? 2 : 1); Flash(c, 0.5f);
                    if (me.E(enhLastId) == EnhCfg.MaxLv) { CoinRain(30, c); Banner(EnhCfg.Name(enhLastId) + L.T(" 최대 강화 +5!"), c, 2f); }
                }
                else { Sfx.Bad(); shake = Mathf.Max(shake, 0.2f); }
            }
        }

        void DrawEnhanceTab()
        {
            GUILayout.Label(L.T("운빨 강화"), sTitle, GUILayout.Height(34));
            GUILayout.Label(L.T("코인을 넣고 +5까지 강화. 실패해도 <b>안 부서지고 안 내려가요</b> (코인만 날아감). 실패할수록 다음 확률이 <color=") + Hx(CGood) + ">+" + Mathf.RoundToInt(EnhCfg.Pity * 100) + L.T("%</color>씩 올라가고, 가끔 <color=#ffc93c><b>대박 성공(+2)</b></color>! 판 끝나면 초기화."), sSmall);
            GUILayout.Space(4);
            // 대상 고르기: 6칸
            Rect grid = GUILayoutUtility.GetRect(10, 112);
            float cw = (grid.width - 5 * 8f) / 6f;
            for (int i = 0; i < EnhCfg.Ids.Length; i++)
            {
                string id = EnhCfg.Ids[i];
                Rect cr = new Rect(grid.x + i * (cw + 8f), grid.y, cw, 104);
                bool sel = enhSel == id;
                Color c = EnhCfg.Col(id);
                Fill(new Rect(cr.x - 2, cr.y - 2, cr.width + 4, cr.height + 4), sel ? c : new Color(1, 1, 1, 0.08f), 14f);
                Fill(cr, DB.Hex(0x1c1838), 12f);
                Fill(new Rect(cr.center.x - 22, cr.y + 8, 44, 44), new Color(c.r, c.g, c.b, 0.9f), 22f);
                GUI.Label(new Rect(cr.center.x - 22, cr.y + 8, 44, 44), "<b>" + EnhCfg.Glyph(id) + "</b>", St(sHuge, size: 24));
                GUI.Label(new Rect(cr.x, cr.y + 54, cr.width, 20), EnhCfg.Name(id), St(sSmall, align: TextAnchor.MiddleCenter, size: 12));
                int lv = me.E(id);
                for (int s = 0; s < EnhCfg.MaxLv; s++)
                {
                    float px = cr.center.x - EnhCfg.MaxLv * 7f + s * 14f + 2f;
                    Fill(new Rect(px, cr.y + 80, 10, 10), s < lv ? c : new Color(1, 1, 1, 0.15f), 5f);
                }
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none) && !enhSpin) { enhSel = id; enhRevealT = -1f; Sfx.Tick(); }
            }

            // 가운데: 강화 기계 (돌아가는 링 + 결과)
            Rect row = GUILayoutUtility.GetRect(10, 128);
            Vector2 ctr = new Vector2(row.center.x, row.y + 62);
            Color sc = EnhCfg.Col(enhSel);
            if (enhSpin)
            {
                float k = enhT / EnhCfg.SpinDur;
                int n = 12;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n + T * (4f + k * 14f);
                    float rad = 52f - k * 10f, sz = 8f + k * 4f;
                    Fill(new Rect(ctr.x + Mathf.Cos(a) * rad - sz / 2, ctr.y + Mathf.Sin(a) * rad - sz / 2, sz, sz), Color.Lerp(sc, Color.white, k), sz / 2);
                }
                float jx = Mathf.Sin(T * 50f) * k * 6f;
                Fill(new Rect(ctr.x - 34 + jx, ctr.y - 34, 68, 68), Color.Lerp(sc, Color.white, Mathf.Repeat(T * 8f, 1f) < 0.5f ? k * 0.6f : 0f), 34f);
                GUI.Label(new Rect(ctr.x - 34 + jx, ctr.y - 34, 68, 68), "<b>?</b>", sHuge);
            }
            else if (enhRevealT >= 0f && enhLastId != null)
            {
                float pop = Mathf.Min(1f, enhRevealT / 0.25f);
                Color rc = enhLast == 2 ? DB.Hex(0xffc93c) : enhLast == 1 ? EnhCfg.Col(enhLastId) : DB.Hex(0x5a5470);
                if (enhLast >= 1)
                {
                    int n = enhLast == 2 ? 20 : 10;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n + T * (enhLast == 2 ? 2f : 1f);
                        float rad = 60f + Mathf.Sin(T * 5f + i) * 8f, sz = enhLast == 2 ? 10f : 7f;
                        Fill(new Rect(ctr.x + Mathf.Cos(a) * rad - sz / 2, ctr.y + Mathf.Sin(a) * rad * 0.85f - sz / 2, sz, sz), new Color(rc.r, rc.g, rc.b, 0.85f), sz / 2);
                    }
                }
                float R0 = 40f * (1f + Mathf.Sin(pop * Mathf.PI) * 0.3f) * pop + (enhLast == 0 ? Mathf.Sin(T * 30f) * Mathf.Max(0f, 0.4f - enhRevealT) * 8f : 0f);
                Fill(new Rect(ctr.x - R0, ctr.y - R0, R0 * 2, R0 * 2), rc, R0);
                string big = enhLast == 0 ? "…" : "+" + me.E(enhLastId);
                GUI.Label(new Rect(ctr.x - 60, ctr.y - 40, 120, 80), "<b>" + big + "</b>", St(sHuge, size: Mathf.Max(1, Mathf.RoundToInt(38 * pop))));
            }
            else
            {
                Fill(new Rect(ctr.x - 40, ctr.y - 40, 80, 80), new Color(sc.r, sc.g, sc.b, 0.85f), 40f);
                GUI.Label(new Rect(ctr.x - 60, ctr.y - 40, 120, 80), "<b>+" + me.E(enhSel) + "</b>", St(sHuge, size: 38));
            }

            string msg;
            if (!enhSpin && enhRevealT >= 0f && enhLastId != null)
            {
                if (enhLast == 2) msg = L.T("<color=#ffc93c><b>대박 성공!</b></color> ") + EnhCfg.Name(enhLastId) + " +" + enhLastLv + " → <b>+" + me.E(enhLastId) + "</b>";
                else if (enhLast == 1) msg = "<color=" + Hx(CGood) + L.T("><b>성공!</b></color> ") + EnhCfg.Name(enhLastId) + " <b>+" + me.E(enhLastId) + "</b>";
                else msg = "<color=" + Hx(CBad) + L.T(">실패…</color> 그대로 +") + me.E(enhLastId) + L.T(". 다음 확률 <b>") + Mathf.RoundToInt(me.EnhChance(enhLastId) * 100) + L.T("%</b>로 올라감");
            }
            else msg = "<b>" + EnhCfg.Name(enhSel) + "</b>  <color=" + Hx(CDim) + ">" + EnhCfg.Desc(enhSel) + "</color>";
            GUILayout.Label(msg, sCenter, GUILayout.Height(30));

            int cur = me.E(enhSel);
            bool maxed = cur >= EnhCfg.MaxLv;
            GUILayout.Label(maxed
                ? "<color=" + Hx(CGood) + L.T(">최대 강화!</color>  지금: ") + EnhCfg.Effect(enhSel, cur)
                : L.T("지금 +") + cur + ": <color=" + Hx(CDim) + ">" + EnhCfg.Effect(enhSel, cur) + "</color>   →   +" + (cur + 1) + ": <b>" + EnhCfg.Effect(enhSel, cur + 1) + "</b>", St(sSmall, align: TextAnchor.MiddleCenter), GUILayout.Height(22));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            string bl = maxed ? L.T("최대 강화") : L.T("강화하기 (") + me.EnhCost(enhSel) + L.T("코인 · 성공 ") + Mathf.RoundToInt(me.EnhChance(enhSel) * 100) + "%)";
            if (Btn(bl, !maxed && !enhSpin && me.coins >= me.EnhCost(enhSel), true, GUILayout.Width(330))) DoEnhance();
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(4);
            GUILayout.Label(L.T("성공 확률: +1 ") + P(0) + " · +2 " + P(1) + " · +3 " + P(2) + " · +4 " + P(3) + " · +5 " + P(4) + L.T("   (값 ") + string.Join("/", System.Array.ConvertAll(EnhCfg.Cost, x => x.ToString())) + L.T("코인)"), St(sSmall, align: TextAnchor.MiddleCenter));
        }
        static string P(int i) { return Mathf.RoundToInt(EnhCfg.Chance[i] * 100) + "%"; }
    }
}
