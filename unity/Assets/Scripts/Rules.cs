using UnityEngine;

namespace Dopamin
{
    // ---------- 방 규칙 (방장이 고름, 혼자 하기도 같은 값) ----------
    // 기지 체력 / 미사일 값 / 시작 코인 / 미니게임 켜기·끄기.
    // 혼자: 내 Prefs 값. 온라인: 방장이 H_START 에 실어 보낸 값 (모두 같음).
    // 새 규칙 추가: 배열 하나 + Prefs 키 + ToNet/FromNet 칸 + DrawRules 한 줄
    public static class Rules
    {
        public static readonly int[] HpOpts = { 100, 200, 300 };
        public static readonly float[] PriceOpts = { 0.7f, 1f, 1.5f };
        public static readonly int[] CoinOpts = { 500, 2000, 5000 };
        public static string[] HpNames { get { return new[] { L.T("짧게 100"), L.T("보통 200"), L.T("길게 300") }; } }
        public static string[] PriceNames { get { return new[] { L.T("싸게"), L.T("보통"), L.T("비싸게") }; } }
        public static string[] CoinNames { get { return new[] { "500", "2000", "5000" }; } }

        // 내가 고른 값 (혼자 하기 / 내가 방장일 때)
        public static int MyHp { get { return Mathf.Clamp(Prefs.GetInt("rule_hp", 1), 0, 2); } set { Prefs.SetInt("rule_hp", value); Prefs.Save(); } }
        public static int MyPrice { get { return Mathf.Clamp(Prefs.GetInt("rule_price", 1), 0, 2); } set { Prefs.SetInt("rule_price", value); Prefs.Save(); } }
        public static int MyCoins { get { return Mathf.Clamp(Prefs.GetInt("rule_coins", 0), 0, 2); } set { Prefs.SetInt("rule_coins", value); Prefs.Save(); } }
        public static bool MyMinigames { get { return Prefs.GetInt("rule_mg", 1) != 0; } set { Prefs.SetInt("rule_mg", value ? 1 : 0); Prefs.Save(); } }

        // 온라인 판: 방장이 보낸 값 (null = 혼자 하기 → 내 값)
        static int[] net;
        public static void SetNet(string s) { net = FromNet(s); }
        public static void ClearNet() { net = null; }
        static int Cur(int i)
        {
            if (net != null && Net.Online) return net[i];
            return i == 0 ? MyHp : i == 1 ? MyPrice : i == 2 ? MyCoins : (MyMinigames ? 1 : 0);
        }

        public static int HP { get { return HpOpts[Mathf.Clamp(Cur(0), 0, 2)]; } }
        public static float PriceMul { get { return PriceOpts[Mathf.Clamp(Cur(1), 0, 2)]; } }
        public static int StartCoins { get { return CoinOpts[Mathf.Clamp(Cur(2), 0, 2)]; } }
        public static bool Minigames { get { return Cur(3) != 0; } }
        public static bool IsDefault { get { return Cur(0) == 1 && Cur(1) == 1 && Cur(2) == 0 && Cur(3) == 1; } }
        public static int Price(int baseCost) { return Mathf.RoundToInt(baseCost * PriceMul / 10f) * 10; }

        public static string MyToNet() { return MyHp + "," + MyPrice + "," + MyCoins + "," + (MyMinigames ? 1 : 0); }
        static int[] FromNet(string s)
        {
            var r = new[] { 1, 1, 0, 1 };
            if (string.IsNullOrEmpty(s)) return r;
            var f = s.Split(',');
            for (int i = 0; i < r.Length && i < f.Length; i++) { int v; if (int.TryParse(f[i], out v)) r[i] = v; }
            return r;
        }

        // 판 시작 안내 한 줄 (기본값이면 null)
        public static string Summary()
        {
            if (IsDefault) return null;
            return L.T("방 규칙: 기지 체력 ") + HP + L.T(" · 미사일 ") + PriceNames[Mathf.Clamp(Cur(1), 0, 2)] + L.T(" · 시작 코인 ") + StartCoins + (Minigames ? "" : L.T(" · 미니게임 없음"));
        }
    }

    public partial class Game
    {
        bool rulesOpen;

        // 로비 줄에 넣는 버튼 (혼자 하기 대기실 / 온라인 방장)
        void RulesButton(float h)
        {
            string tag = IsMyRulesDefault() ? L.T("방 규칙") : L.T("방 규칙 *");
            if (Btn(tag, true, false, GUILayout.Width(110), GUILayout.Height(h))) { Sfx.Tick(); rulesOpen = true; }
        }
        static bool IsMyRulesDefault() { return Rules.MyHp == 1 && Rules.MyPrice == 1 && Rules.MyCoins == 0 && Rules.MyMinigames; }

        void DrawRules()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.75f));
            float w = 620f, h = 380f;
            var r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x, r.y + 16, w, 40), L.T("방 규칙"), new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 28 });
            GUILayout.BeginArea(new Rect(r.x + 30, r.y + 70, w - 60, h - 90));
            RuleRow(L.T("기지 체력"), Rules.HpNames, Rules.MyHp, v => Rules.MyHp = v);
            RuleRow(L.T("미사일 값"), Rules.PriceNames, Rules.MyPrice, v => Rules.MyPrice = v);
            RuleRow(L.T("시작 코인"), Rules.CoinNames, Rules.MyCoins, v => Rules.MyCoins = v);
            RuleRow(L.T("미니게임"), new[] { L.T("끄기"), L.T("켜기") }, Rules.MyMinigames ? 1 : 0, v => Rules.MyMinigames = v == 1);
            GUILayout.Space(6);
            GUILayout.Label("<color=" + Hx(CDim) + ">" + L.T("짧게 한 판 하고 싶으면 기지 체력 100 + 시작 코인 2000 추천. 온라인은 방장 규칙을 모두 같이 써요.") + "</color>", St(sSmall, 0, null, true));
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            if (Btn(L.T("기본으로"), true, false, GUILayout.Width(140), GUILayout.Height(44))) { Rules.MyHp = 1; Rules.MyPrice = 1; Rules.MyCoins = 0; Rules.MyMinigames = true; Sfx.Tick(); }
            GUILayout.FlexibleSpace();
            if (Btn(L.T("닫기"), true, true, GUILayout.Width(160), GUILayout.Height(44))) { Sfx.Tick(); rulesOpen = false; }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (Input.GetKeyDown(KeyCode.Escape)) rulesOpen = false;
        }

        void RuleRow(string label, string[] names, int cur, System.Action<int> set)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, sLabel, GUILayout.Width(120), GUILayout.Height(40));
            for (int i = 0; i < names.Length; i++)
                if (Btn(names[i], true, cur == i, GUILayout.Width(130), GUILayout.Height(40))) { set(i); Sfx.Tick(); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }
    }
}
