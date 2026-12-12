using UnityEngine;

namespace Dopamin
{
    // ---------- 누적 잭팟 상금통 (유저 결정 2026-12-12) ----------
    // 누가 슬롯을 돌릴 때마다(봇 포함) 모두의 상금통이 커짐. 화면 위에 늘 보임
    // 보석 잭팟이 터지면 상금통의 몫을 가져감: 사파이어 30% · 에메랄드 60% · 다이아 100%. 구리·은·금 잭팟은 광석만
    // 확률 조정(JpTune): 구리·은 잭팟은 절반으로, 보석 잭팟은 살짝 더 (사파이어 이상 잭팟 약 1500번에 1번 → 970번에 1번)
    // 돌리는 사람 돈을 떼는 게 아니라 모선이 적립하는 돈 (아무도 잃지 않음)
    // 온라인: 방장이 금액을 정함. 참가자 → 방장 "jp|s|<잭팟 광석 또는 ->", 방장 → 모두 "jp|p|<금액>" / "jp|w|<슬롯>|<광석>|<받은 돈>|<남은 금액>"
    public static class JpCfg
    {
        public const int Seed = 3000;    // 판 시작 금액, 그리고 바닥 (다이아로 통째로 가져가면 여기서 다시)
        public const int PerSpin = 20;   // 한 번 돌릴 때마다 쌓이는 돈
        public const float CheapCut = 0.5f;  // 구리·은 잭팟이 나오면 이 확률로 마지막 칸을 다른 걸로 (잭팟 절반)
        public const float GemBoost = 0.04f; // 앞 두 칸이 보석으로 같으면 마지막 칸도 맞을 확률 +4%p (보석 잭팟 약 1.5배)
        public static float Share(string ore)
        {
            switch (ore)
            {
                case "sap": return 0.30f;   // 구리·은·금 잭팟은 광석 9개만 (유저 2026-12-12: 싼 잭팟이 상금통을 너무 먹음)
                case "eme": return 0.60f;
                case "dia": return 1f;
            }
            return 0f;
        }
    }

    public partial class Game
    {
        int jpPot = JpCfg.Seed;
        float jpShown = JpCfg.Seed, jpBumpT = -9f, jpWinT = -9f;
        int jpWinAmt;

        static readonly string[] JpGems = { "sap", "eme", "dia" };
        public static void JpTune(Miner p, string[] res)
        {
            bool pair = res[0] == res[1];
            if (pair && res[2] == res[0] && (res[0] == "cu" || res[0] == "ag") && U.Chance(JpCfg.CheapCut))
            {
                for (int n = 0; n < 20 && res[2] == res[0]; n++) res[2] = U.WPick(p.slotW);
                if (res[2] == res[0]) res[2] = res[0] == "cu" ? "ag" : "cu";
            }
            else if (pair && res[2] != res[0] && System.Array.IndexOf(JpGems, res[0]) >= 0 && U.Chance(JpCfg.GemBoost + EnhCfg.SlotGem(p.E("slot")))) res[2] = res[0];
        }

        void JpBegin() { jpPot = JpCfg.Seed; jpShown = jpPot; jpWinT = -9f; }

        // 이 컴퓨터에서 누가 슬롯을 돌림 (나, 또는 방장 컴퓨터의 봇)
        void JpSpin(Miner p, string[] res, int max)
        {
            string jack = max == 3 ? res[0] : null;
            if (Net.IsClientOnly) { Net.I.SendLuckReq("jp|s|" + (jack ?? "-")); return; }
            JpHostSpin(players.IndexOf(p), jack);
        }

        void JpHostSpin(int slot, string jack)
        {
            jpPot += JpCfg.PerSpin; jpBumpT = T;
            if (jack != null && slot >= 0 && slot < players.Count && JpCfg.Share(jack) > 0f)
            {
                int amt = Mathf.RoundToInt(jpPot * JpCfg.Share(jack));
                jpPot = Mathf.Max(JpCfg.Seed, jpPot - amt);
                JpWon(slot, jack, amt);
                LuckSend("jp|w|" + slot + "|" + jack + "|" + amt + "|" + jpPot);
            }
            else LuckSend("jp|p|" + jpPot);
        }

        void JpWon(int slot, string ore, int amt)
        {
            if (slot < 0 || slot >= players.Count) return;
            var p = players[slot];
            if (LuckOwns(p)) { p.coins += amt; p.roundEarn += amt; }
            string big = JpCfg.Share(ore) > 0f ? "🎰 " : "";
            if (p == me)
            {
                jpWinAmt = amt; jpWinT = T;
                Sfx.Coin();
                Toast(big + L.T("누적 잭팟 몫 +") + amt + L.T(" 코인!") + " (" + Nm(ore) + " " + Mathf.RoundToInt(JpCfg.Share(ore) * 100) + "%)", 2);
                if (JpCfg.Share(ore) > 0f) CoinRain(60, DB.Hex(0xffc93c));
            }
            else
            {
                Toast(big + p.name + L.T("이(가) 누적 잭팟을 터뜨렸어요! +") + amt + L.T(" 코인"), 1);
                if (JpCfg.Share(ore) > 0f) { Sfx.Win(); Banner(p.name + " " + L.T("대박 잭팟!"), DB.Hex(0xffc93c), 1.8f); }
            }
        }

        // 참가자 → 방장
        void JpFromClient(int slot, string[] f)
        {
            if (f.Length < 3 || f[1] != "s") return;
            string jack = f[2] == "-" ? null : f[2];
            if (jack != null && System.Array.IndexOf(DB.SlotSyms, jack) < 0) jack = null;
            JpHostSpin(slot, jack);
        }

        // 방장 → 모두
        void JpFromHost(string[] f)
        {
            if (f.Length >= 3 && f[1] == "p") { int v = PI(f[2]); if (v > jpPot) jpBumpT = T; jpPot = v; }
            else if (f.Length >= 6 && f[1] == "w") { JpWon(PI(f[2]), f[3], PI(f[4])); jpPot = PI(f[5]); }
        }

        void UpdateJpShown(float dt)
        {
            // 숫자가 차르륵 따라 올라감
            if (Mathf.Abs(jpShown - jpPot) < 1f) jpShown = jpPot;
            else jpShown = Mathf.Lerp(jpShown, jpPot, 1f - Mathf.Exp(-dt * 6f));
        }

        static string Comma(int v) { return v.ToString("#,0"); }

        // HUD: 위 가운데 시간 상자 아래 작은 상금통
        void DrawJpHud(float y)
        {
            float bump = Mathf.Max(0f, 0.3f - (T - jpBumpT)) / 0.3f;
            string s = L.T("누적 잭팟 ") + "<b>" + Comma(Mathf.RoundToInt(jpShown)) + "</b>";
            var st = St(sLabel, size: 15, align: TextAnchor.MiddleCenter, col: Color.Lerp(DB.Hex(0xffd23c), Color.white, bump * 0.6f));
            Vector2 sz = st.CalcSize(Tmp(s));
            Rect r = new Rect(VW / 2 - sz.x / 2 - 14, y, sz.x + 28, 24);
            Fill(r, new Color(0.12f, 0.05f, 0.18f, 0.85f), 12f);
            Fill(new Rect(r.x, r.y, r.width, 2), new Color(1f, 0.82f, 0.25f, 0.5f + bump * 0.5f), 1f);
            GUI.Label(r, s, st);
        }

        // 슬롯 창 안 상금통 표시 (Rect 위치에)
        void DrawJpBoard(Rect r)
        {
            float bump = Mathf.Max(0f, 0.3f - (T - jpBumpT)) / 0.3f;
            Fill(r, DB.Hex(0xffc93c), 10f);
            Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), DB.Hex(0x120818), 8f);
            GUI.Label(new Rect(r.x + 14, r.y, 140, r.height), L.T("누적 잭팟"), St(sLabel, size: 15, align: TextAnchor.MiddleLeft, col: DB.Hex(0xffe9a8)));
            GUI.Label(new Rect(r.x, r.y, r.width - 16, r.height), Comma(Mathf.RoundToInt(jpShown)) + L.T(" 코인"), St(sTitle, size: Mathf.RoundToInt(24 + bump * 4), align: TextAnchor.MiddleRight, col: Color.Lerp(DB.Hex(0xffd23c), Color.white, bump * 0.7f)));
            float wk = T - jpWinT;
            if (wk >= 0f && wk < 2.5f)
                GUI.Label(new Rect(r.x, r.y - 26 - wk * 10f, r.width - 16, 24), "+" + Comma(jpWinAmt), St(sTitle, size: 22, align: TextAnchor.MiddleRight, col: new Color(0.5f, 1f, 0.6f, Mathf.Clamp01(2.5f - wk))));
        }
    }
}
