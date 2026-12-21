using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 전투 슬롯 (발사 관제실, 유저 결정 2026-12-16) ----------
    //  유저: "미사일을 먼저 사면 호구가 되는 느낌이라 안 사게 됨" → 미사일은 코인으로 사지 않고 슬롯에서 나옴
    //  유저: 전투 슬롯은 차는 데 더 오래 걸려야 함 → 광산 드릴 충전과 따로, 전투 충전(15초마다 1칸, 최대 3칸)
    //   광석 캐기를 포기하고 돌리는 게 아니라서 미사일을 쏴도 손해 느낌이 없음
    //  릴 그림 5개: 미사일 / 과녁(지정 미사일) / 큰 미사일 / 방어막 / 불발(꽝). 3개 같아야 받음, 2개면 '아깝다'만
    //  당첨 15%쯤 → 쉬지 않고 돌리면 2분에 물건 하나쯤, 보통 미사일은 2분 반에 한 발쯤
    //  상인 가게는 보통·큰 미사일을 안 팜. 지정 미사일·방어막은 가게에서도 살 수 있음
    public static class WarCfg
    {
        public static readonly string[] Syms = { "missile", "tmissile", "bigmissile", "shield", "dud" };
        public const float ChargeTime = 15f;  // 전투 충전 1칸 차는 시간(초)
        public const int MaxCharges = 3;
        // 유저(2026-12-17): "확률이 너무 구려서 큰 미사일은 절대 못 봄" → 올림 + 꽝 연속 보정 + 슬롯 행운 강화가 여기도 먹힘
        public const float PMissile = 0.13f;  // 보통 미사일
        public const float PTarget = 0.04f;   // 지정 미사일
        public const float PBig = 0.025f;     // 큰 미사일 (쉬지 않고 돌리면 10분에 한 번쯤)
        public const float PShield = 0.02f;   // 방어막. 이미 켜져 있으면 보통 미사일로 바꿔 줌
        public const int PityAt = 8;          // 꽝이 8번 연속이면 다음은 무조건 미사일 이상
        public const float LuckPerLv = 0.08f; // 연구소 '슬롯 행운' 강화 1단계마다 당첨 확률 ×1.08 (+5면 ×1.4)
        public static float Mul(Miner p) { return 1f + LuckPerLv * p.E("slot"); }
        public const float PNear = 0.22f;     // 꽝 중에서 앞 두 칸이 같은 '아깝다' 모양 비율 (그림만)
        public static readonly float[] Stop = { 1.0f, 1.45f, 1.9f }; // 릴마다 서는 시간
        public const float ReachExtra = 1.2f; // 두 개 맞으면 마지막 릴이 이만큼 더 돎
        public static float Chance { get { return PMissile + PTarget + PBig + PShield; } }
    }

    public partial class Miner
    {
        public int warCh;     // 전투 충전 (판 시작 0칸)
        public int warDry;    // 전투 슬롯 꽝 연속 횟수 (WarCfg.PityAt)
        public float warAcc;
        public void TickWar(float dt)
        {
            if (warCh < WarCfg.MaxCharges) { warAcc += dt; if (warAcc >= WarChargeTime) { warAcc = 0f; warCh++; } } else warAcc = 0f;
        }
        // 포병 연구원이면 더 빨리 참 (Researchers.cs GunOf)
        public float WarChargeTime { get { var r = R("gun"); return WarCfg.ChargeTime * (r == null ? 1f : 1f - GunOf(r.grade, L(r))); } }
    }

    public partial class Game
    {
        // 결과 굴리기 (사람·봇 공용). 반환: 받을 물건 id, 꽝이면 null. res 에 릴 3칸 그림
        public static string RollWar(Miner p, string[] res)
        {
            float m = WarCfg.Mul(p);
            float pm = WarCfg.PMissile * m, pt = WarCfg.PTarget * m, pb = WarCfg.PBig * m, ps = WarCfg.PShield * m;
            bool pity = p.warDry >= WarCfg.PityAt;
            float r = Random.value * (pity ? pm + pt + pb + ps : 1f); // 보정이면 당첨 칸 안에서만 굴림
            string win = null;
            if (r < pm) win = "missile";
            else if ((r -= pm) < pt) win = "tmissile";
            else if ((r -= pt) < pb) win = "bigmissile";
            else if ((r -= pb) < ps) win = "shield";
            else if (pity) win = "missile";
            p.warDry = win == null ? p.warDry + 1 : 0;
            if (win != null) { res[0] = res[1] = res[2] = win; return win; }
            // 꽝: 셋이 다 같지 않게. 가끔 앞 두 칸이 같게 (아깝다)
            res[0] = U.Pick(WarCfg.Syms);
            res[1] = U.Chance(WarCfg.PNear) ? res[0] : U.Pick(WarCfg.Syms);
            for (int n = 0; n < 20 && (res[2] = U.Pick(WarCfg.Syms)) == res[0] && res[0] == res[1]; n++) { }
            if (res[0] == res[1] && res[1] == res[2]) res[2] = res[0] == "dud" ? "missile" : "dud";
            if (res[0] == "dud" && res[1] == "dud" && res[2] == "dud") res[2] = "missile";
            return null;
        }

        // 받은 물건 넣기. 넣은 물건 id 를 돌려줌 (꽉 찼으면 null)
        string GiveWar(Miner p, string win)
        {
            if (win == null) return null;
            if (win == "shield")
            {
                if (!p.shield) { SetShield(p, true); return "shield"; }
                win = "missile"; // 이미 켜져 있으면 보통 미사일로
            }
            int have = win == "bigmissile" ? p.bigMissiles : win == "tmissile" ? p.tMissiles : p.missiles;
            if (have >= ShopCfg.HoldMax) return null;
            if (win == "bigmissile") p.bigMissiles++; else if (win == "tmissile") p.tMissiles++; else p.missiles++;
            return win;
        }

        static string WarName(string k)
        {
            switch (k)
            {
                case "missile": return L.T("미사일");
                case "tmissile": return L.T("지정 미사일");
                case "bigmissile": return L.T("큰 미사일");
                case "shield": return L.T("방어막");
            }
            return L.T("불발");
        }
        static Color WarCol(string k)
        {
            switch (k)
            {
                case "missile": return DB.Hex(0xf4f0ff);
                case "tmissile": return DB.Hex(0xff8a9a);
                case "bigmissile": return DB.Hex(0xffd23c);
                case "shield": return DB.Hex(0x7ad8ff);
            }
            return DB.Hex(0x8a8496);
        }

        // ---------- 봇 ----------
        // 발사 관제실에 오면 전투 충전이 남은 만큼 돌림
        void BotWarSpin(Miner p)
        {
            while (p.warCh > 0 && p.MissileStock < 3)
            {
                p.warCh--;
                var res = new string[3];
                string got = GiveWar(p, RollWar(p, res));
                if (got != null) BotSay(p, WarName(got) + L.T(" 당첨!"));
            }
        }

        // ---------- 내 전투 슬롯 (발사 관제실 창 위쪽) ----------
        readonly string[] warRes = { "missile", "tmissile", "dud" };
        string warWin, warMsg = "";
        bool warSpin; float warT, warDoneT = -9f, warLeverT = -9f;
        int warStopped;
        float warShake;
        // 릴 띠: 칸 12개를 돌림. 멈출 칸에 결과를 미리 끼워 두고 감속하며 거기 섬
        const int WarStripN = 12;
        string[][] warStrip;
        readonly float[] warPos = new float[3], warFrom = new float[3], warStopT = { 0.55f, 0.85f, 1.25f };
        readonly int[] warDist = new int[3];
        public bool WarSpinning { get { return warSpin; } } // 방 안 3D 슬롯머신이 따라 돎 (RoomWarSlot.cs)
        bool WarReach { get { return warSpin && warStopped == 2 && warRes[0] == warRes[1] && warRes[0] != "dud"; } }
        string WarSym(int i, int k) { return warStrip[i][((k % WarStripN) + WarStripN) % WarStripN]; }
        void WarInit()
        {
            if (warStrip != null) return;
            warStrip = new string[3][];
            for (int i = 0; i < 3; i++) { warStrip[i] = new string[WarStripN]; for (int k = 0; k < WarStripN; k++) warStrip[i][k] = WarCfg.Syms[(k + i * 2) % WarCfg.Syms.Length]; warStrip[i][0] = warRes[i]; }
        }

        void DoWarSpin()
        {
            if (warSpin) { if (!WarReach) for (int i = 0; i < 3; i++) warStopT[i] = Mathf.Min(warStopT[i], warT + 0.12f + 0.1f * i); return; } // 한 번 더 누르면 빨리 멈춤
            if (htPhase > 0) { warMsg = L.T("미니게임 동안은 못 돌려요"); return; }
            if (me.warCh < 1) { warMsg = L.T("전투 충전 중… ") + Mathf.CeilToInt(me.WarChargeTime - me.warAcc) + L.T("초"); Sfx.Bad(); return; }
            me.warCh--;
            WarInit();
            warWin = RollWar(me, warRes);
            warSpin = true; warT = 0f; warStopped = 0; warMsg = ""; warLeverT = T;
            for (int i = 0; i < 3; i++)
            {
                warStopT[i] = WarCfg.Stop[i];
                warFrom[i] = Mathf.Round(warPos[i]);
                warDist[i] = WarStripN * (2 + i) + U.RI(0, WarStripN - 1);
                int land = Mathf.RoundToInt(warFrom[i]) + warDist[i];
                for (int k = 2; k < WarStripN - 2; k++) warStrip[i][((land + k) % WarStripN + WarStripN) % WarStripN] = U.Pick(WarCfg.Syms); // 안 보이는 칸은 새로 섞음
                warStrip[i][((land % WarStripN) + WarStripN) % WarStripN] = warRes[i];
            }
            if (warRes[0] == warRes[1] && warRes[0] != "dud") warStopT[2] += WarCfg.ReachExtra; // 두 개 맞으면 마지막 릴이 더 오래 돎
            Snd.Lever();
        }

        void UpdateWarSlot(float dt)
        {
            if (!warSpin) return;
            warT += dt;
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Clamp01(warT / warStopT[i]);
                float e = 1f - Mathf.Pow(1f - u, 3f); // 끝에서 감속
                warPos[i] = warFrom[i] + warDist[i] * e;
            }
            int st = 0; foreach (var s in warStopT) if (warT >= s) st++;
            while (warStopped < st)
            {
                warStopped++;
                Snd.BigStop(); warShake = Mathf.Max(warShake, 3f);
                if (warStopped == 2 && warRes[0] == warRes[1] && warRes[0] != "dud") { Snd.Reach(); warShake = 6f; }
            }
            warShake = Mathf.Max(0f, warShake - dt * 20f);
            if (WarReach && Mathf.Repeat(warT, 0.45f) < dt) Snd.Heartbeat();
            if (warT >= warStopT[2]) FinishWarSpin();
        }

        void FinishWarSpin()
        {
            warSpin = false; warDoneT = T;
            string got = GiveWar(me, warWin);
            if (warWin == null)
            {
                if (warRes[0] == warRes[1] && warRes[0] != "dud") { Snd.NearMiss(); warMsg = L.T("아깝다! ") + WarName(warRes[0]) + L.T(" 두 개…"); }
                else { Sfx.Bad(); warMsg = L.T("불발… 꽝"); }
            }
            else if (got == null) { Sfx.Bad(); warMsg = WarName(warWin) + L.T(" 당첨! 그런데 더 못 들어요 (종류마다 ") + ShopCfg.HoldMax + L.T("개)"); }
            else
            {
                Sfx.Win(); Flash(WarCol(got), 0.35f); warShake = 14f;
                if (got == "bigmissile") { Snd.Jackpot(); Banner(L.T("큰 미사일!"), DB.Hex(0xffd23c), 1.8f); shake = Mathf.Max(shake, 0.35f); }
                warMsg = got == "shield" ? L.T("방어막 당첨! 내 기지 방어막이 켜졌어요") : WarName(got) + L.T(" 당첨! 바로 쏠 수 있어요");
                if (warWin == "shield" && got != "shield") warMsg = L.T("방어막은 이미 켜져 있어서 미사일로 바꿔 줬어요");
            }
        }

        void DrawWarSlot()
        {
            GUILayout.BeginHorizontal();
            Rect area = GUILayoutUtility.GetRect(330f, 96f, GUILayout.Width(330f));
            Fill(area, new Color(0.07f, 0.05f, 0.16f, 0.95f), 10f);
            bool lit = !warSpin && warWin != null && T - warDoneT < 2.5f;
            for (int i = 0; i < 3; i++)
            {
                Rect c = new Rect(area.x + 10f + i * 106f, area.y + 8f, 98f, 80f);
                bool stopped = !warSpin || warT >= warStopT[i];
                string k = stopped ? warRes[i] : WarCfg.Syms[(int)(warT * 18f + i * 2) % WarCfg.Syms.Length];
                Color bg = lit ? Color.Lerp(DB.Hex(0x2a2350), WarCol(warRes[i]), 0.35f + 0.15f * Mathf.Sin(T * 10f)) : DB.Hex(0x2a2350);
                Fill(c, bg, 8f);
                float sz = stopped ? 60f : 54f;
                Rect ic = new Rect(c.center.x - sz / 2f, c.y + 4f, sz, sz);
                if (!stopped) GUI.color = new Color(1f, 1f, 1f, 0.6f);
                if (k == "dud") GUI.Label(ic, "<size=34><color=#8a8496>✕</color></size>", sCenter);
                else DrawIcon(ic, ItemIcon(k), WarCol(k), null);
                GUI.color = Color.white;
                if (stopped) GUI.Label(new Rect(c.x, c.yMax - 20f, c.width, 18f), WarName(k), St(sSmall, size: 13, align: TextAnchor.MiddleCenter));
            }
            GUILayout.Space(12);
            GUILayout.BeginVertical();
            GUILayout.Label("<b>" + L.T("전투 슬롯") + "</b>  " + L.T("충전 ") + me.warCh + "/" + WarCfg.MaxCharges + (me.warCh < WarCfg.MaxCharges ? " (" + Mathf.CeilToInt(me.WarChargeTime - me.warAcc) + L.T("초)") : ""), sLabel);
            if (Btn(warSpin ? L.T("멈추기!") : L.T("돌리기 (충전 1)"), warSpin || me.warCh > 0, true, GUILayout.Width(200))) DoWarSpin();
            GUILayout.Label(warMsg, sSmall);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Label(L.T("같은 그림 3개면 받아요: 미사일 ") + WarPct(WarCfg.PMissile * WarCfg.Mul(me)) + L.T(" · 지정 미사일 ") + WarPct(WarCfg.PTarget * WarCfg.Mul(me)) + L.T(" · 큰 미사일 ") + WarPct(WarCfg.PBig * WarCfg.Mul(me)) + L.T(" · 방어막 ") + WarPct(WarCfg.PShield * WarCfg.Mul(me)) + L.T(". 충전은 ") + Mathf.RoundToInt(me.WarChargeTime) + L.T("초마다 1칸 (광산 드릴 충전과 따로)"), sSmall);
        }
        static string WarPct(float p) { return (p * 100f).ToString(p < 0.01f ? "0.0" : "0.#") + "%"; }
    }
}
