using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 일일 미션 (유저 2026-12-13) ----------
    // 매일(내 컴퓨터 날짜) 아래 목록에서 3개를 골라 줌. 혼자/온라인/봇 판 다 셈.
    // 다 채우면 바로 별조각 (Cos.AddShards), 3개 다 하면 보너스. 진행은 Prefs(스팀 클라우드)에 저장.
    // 세는 곳: Extras/Ach.cs 훅(슬롯/판매/거래/미사일/명중/부순 기지/운석/판 끝) + QuickChat.cs
    // 새 미션 추가: Pool 에 한 줄 + 그 일이 생기는 곳에서 Daily.Add("id", n)
    public static class Daily
    {
        public class Def
        {
            public string id; public int goal, reward; System.Func<string> text;
            public Def(string id, int goal, int reward, System.Func<string> text) { this.id = id; this.goal = goal; this.reward = reward; this.text = text; }
            public string Text { get { return text(); } }
        }

        public static readonly Def[] Pool =
        {
            new Def("jackpot", 1, 40, () => L.T("광산 슬롯 잭팟 1번 터뜨리기")),
            new Def("spin", 25, 20, () => L.T("광산 슬롯 25번 돌리기")),
            new Def("sell", 3000, 20, () => L.T("광석 3,000코인어치 팔기")),
            new Def("fire", 3, 20, () => L.T("미사일 3번 쏘기")),
            new Def("hit", 2, 30, () => L.T("미사일 2번 맞히기")),
            new Def("ko", 1, 40, () => L.T("상대 기지 1개 부수기")),
            new Def("meteor", 8, 25, () => L.T("운석 8개 줍기")),
            new Def("trade", 1, 25, () => L.T("다른 광부와 거래 1번")),
            new Def("games", 2, 30, () => L.T("판 2번 끝까지 하기")),
            new Def("chat", 5, 10, () => L.T("빠른 채팅 5번 하기")),
        };
        public const int Count = 3, AllBonus = 30;

        static int day = -1;
        static readonly int[] ids = new int[Count];
        static readonly int[] prog = new int[Count];
        static readonly bool[] done = new bool[Count];

        static int Today { get { var d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; } }

        static void Load()
        {
            int t = Today;
            if (day == t) return;
            day = t;
            if (Prefs.GetInt("dm_day", 0) == t && Parse(Prefs.GetString("dm_ids", ""), ids) && Parse(Prefs.GetString("dm_p", ""), prog))
            {
                var c = new int[Count]; Parse(Prefs.GetString("dm_c", ""), c);
                for (int i = 0; i < Count; i++) done[i] = c[i] == 1;
                return;
            }
            // 새 날: 날짜로 섞어서 3개 (같은 날엔 다시 켜도 같음)
            var rnd = new System.Random(t);
            var all = new List<int>(); for (int i = 0; i < Pool.Length; i++) all.Add(i);
            for (int i = 0; i < Count; i++) { int k = rnd.Next(all.Count); ids[i] = all[k]; all.RemoveAt(k); prog[i] = 0; done[i] = false; }
            Save();
        }

        static bool Parse(string s, int[] into)
        {
            var f = s.Split(',');
            if (f.Length != Count) return false;
            for (int i = 0; i < Count; i++) { int v; if (!int.TryParse(f[i], out v)) return false; into[i] = v; }
            for (int i = 0; i < Count && into == ids; i++) if (into[i] < 0 || into[i] >= Pool.Length) return false;
            return true;
        }

        static void Save()
        {
            Prefs.SetInt("dm_day", day);
            Prefs.SetString("dm_ids", ids[0] + "," + ids[1] + "," + ids[2]);
            Prefs.SetString("dm_p", prog[0] + "," + prog[1] + "," + prog[2]);
            Prefs.SetString("dm_c", (done[0] ? 1 : 0) + "," + (done[1] ? 1 : 0) + "," + (done[2] ? 1 : 0));
            Prefs.Save();
        }

        // 게임 코드에서: 그 일이 n번(또는 n만큼) 일어남. 내 캐릭터 것만 불러야 함
        public static void Add(string id, int n = 1)
        {
            if (n <= 0) return;
            Load();
            bool changed = false;
            for (int i = 0; i < Count; i++)
            {
                var d = Pool[ids[i]];
                if (d.id != id || done[i]) continue;
                prog[i] = Mathf.Min(d.goal, prog[i] + n);
                changed = true;
                if (prog[i] >= d.goal)
                {
                    done[i] = true;
                    Cos.AddShards(d.reward, "daily");
                    Say(L.T("일일 미션 완료! ") + d.Text + L.T(" · 별조각 +") + d.reward);
                    if (done[0] && done[1] && done[2]) { Cos.AddShards(AllBonus, "daily_all"); Say(L.T("오늘 미션 전부 완료! 보너스 별조각 +") + AllBonus); }
                }
            }
            if (changed) Save();
        }

        static void Say(string s) { if (Game.I != null) Game.I.Toast(s, 2); Snd.Tone(1320f, 0.08f, 1, 0.35f, 300f); }

        // 화면용
        public static int N { get { Load(); return Count; } }
        public static Def DefAt(int i) { Load(); return Pool[ids[i]]; }
        public static int ProgAt(int i) { Load(); return prog[i]; }
        public static bool DoneAt(int i) { Load(); return done[i]; }
    }

    public partial class Game
    {
        // 홈 화면 왼쪽 아래 "오늘의 미션" (GameMenus.DrawHome)
        void DrawDailyBox()
        {
            float w = 360f, h = 44f + Daily.Count * 40f;
            var r = new Rect(20, VH - 40 - h, w, h);
            Box(r);
            var now = System.DateTime.Now;
            var left = now.Date.AddDays(1) - now;
            GUI.Label(new Rect(r.x + 16, r.y + 10, 200, 24), "<b>" + L.T("오늘의 미션") + "</b>", St(sLabel, rich: true, wrap: false));
            GUI.Label(new Rect(r.x + 150, r.y + 12, w - 166, 20), "<color=" + Hx(CDim) + ">" + L.T("새 미션까지 ") + left.Hours + L.T("시간 ") + left.Minutes + L.T("분") + "</color>", St(sSmall, align: TextAnchor.MiddleRight, rich: true, wrap: false));
            float y = r.y + 42;
            for (int i = 0; i < Daily.Count; i++)
            {
                var d = Daily.DefAt(i); int p = Daily.ProgAt(i); bool ok = Daily.DoneAt(i);
                string txt = (ok ? "<color=#7dffa8>✔ " : "") + d.Text + (ok ? "</color>" : "");
                GUI.Label(new Rect(r.x + 16, y, w - 110, 20), txt, St(sSmall, rich: true, wrap: false, clip: TextClipping.Clip));
                GUI.Label(new Rect(r.xMax - 96, y, 80, 20), "<color=" + Hx(CAccent) + ">★" + d.reward + "</color>", St(sSmall, align: TextAnchor.MiddleRight, rich: true, wrap: false));
                Bar(new Rect(r.x + 16, y + 23, w - 32, 6), p / (float)d.goal, ok ? CGood : CAccent);
                y += 40f;
            }
        }
    }
}
