using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 다국어 (언어 바꾸기) ----------
    // 게임 글씨는 한국어로 쓰고 L.T("한국어") 로 감쌈 → 고른 언어의 번역을 돌려줌 (없으면 한국어 그대로)
    // 번역표: Resources/Lang/<코드>.txt  한 줄에 "한국어<탭>번역". \n 은 줄바꿈. # 으로 시작하면 메모
    //   en.txt = 영어. 일본어/중국어 간체는 ja.txt / zh-Hans.txt 파일만 넣으면 설정 창 언어 목록에 자동으로 생김
    // 처음 켤 때: 스팀 언어(없으면 윈도우 언어)를 보고 자동으로 고름. 한국어가 아니면 영어 (번역이 있으면 그 언어)
    // 설정 > 화면 > 언어 에서 바꿈 (Prefs "lang", 스팀 클라우드에 같이 저장)
    // 게임 제목은 모든 언어에서 영어 "Jackpot Survival" 고정 (L.Title)
    //
    // 새 글씨를 넣을 때: 코드에 L.T("새 문장") 으로 쓰고, en.txt 에 "새 문장<탭>New sentence" 한 줄 추가
    //   빠진 번역은 에디터 플레이 중 콘솔에 한 번씩 "[번역 없음]" 으로 뜸
    public static class L
    {
        public const string Title = "Jackpot Survival";

        public static readonly string[] Codes = { "ko", "en", "ja", "zh-Hans" };
        public static readonly string[] Names = { "한국어", "English", "日本語", "简体中文" };

        static int cur = -1;
        static Dictionary<string, string> table;
        static bool[] avail;
        static HashSet<string> missing;
        public static int Version; // 언어가 바뀔 때마다 +1 (캐시해 둔 글씨를 다시 만들 때 씀)

        public static int Cur { get { Init(); return cur; } }
        public static string Code { get { return Codes[Cur]; } }
        public static bool Korean { get { return Cur == 0; } }
        public static bool En { get { return Cur == 1; } } // 영어는 글이 길어서 버튼 폭을 더 줄 때

        // 번역표 파일이 있는 언어만 고를 수 있음 (한국어는 항상)
        public static bool Available(int i)
        {
            if (avail == null)
            {
                avail = new bool[Codes.Length];
                avail[0] = true;
                for (int k = 1; k < Codes.Length; k++) avail[k] = Resources.Load<TextAsset>("Lang/" + Codes[k]) != null;
            }
            return i >= 0 && i < Codes.Length && avail[i];
        }

        static void Init()
        {
            if (cur >= 0) return;
            string saved = Prefs.GetString("lang", "");
            int i = System.Array.IndexOf(Codes, saved);
            if (i < 0 || !Available(i)) i = Detect();
            Apply(i, false);
        }

        // 스팀 언어 → 윈도우 언어 순서로 보고 고름
        static int Detect()
        {
            string s = SteamHub.Language;
            int i = -1;
            switch (s)
            {
                case "koreana": i = 0; break;
                case "english": i = 1; break;
                case "japanese": i = 2; break;
                case "schinese": i = 3; break;
            }
            if (i < 0 && string.IsNullOrEmpty(s))
            {
                switch (Application.systemLanguage)
                {
                    case SystemLanguage.Korean: i = 0; break;
                    case SystemLanguage.Japanese: i = 2; break;
                    case SystemLanguage.ChineseSimplified: case SystemLanguage.Chinese: i = 3; break;
                }
            }
            if (i < 0 || !Available(i)) i = Available(1) ? 1 : 0;
            return i;
        }

        public static void Set(int i) { if (Available(i)) Apply(i, true); }

        static void Apply(int i, bool save)
        {
            cur = i;
            table = null;
            missing = null;
            if (i > 0)
            {
                var ta = Resources.Load<TextAsset>("Lang/" + Codes[i]);
                if (ta != null) table = Parse(ta.text);
            }
            if (save) { Prefs.SetString("lang", Codes[i]); Prefs.Save(); }
            Version++;
        }

        static Dictionary<string, string> Parse(string text)
        {
            var d = new Dictionary<string, string>(4096);
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                d[Unesc(line.Substring(0, tab))] = Unesc(line.Substring(tab + 1));
            }
            return d;
        }

        static string Unesc(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    sb.Append(n == 'n' ? '\n' : n == 't' ? '\t' : n);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        // 번역. 한국어면 그대로, 번역표에 없으면 한국어 그대로
        public static string T(string ko)
        {
            if (cur < 0) Init();
            if (cur == 0 || table == null || string.IsNullOrEmpty(ko)) return ko;
            string t;
            if (table.TryGetValue(ko, out t)) return t;
#if UNITY_EDITOR
            if (missing == null) missing = new HashSet<string>();
            if (missing.Add(ko)) Debug.Log("[번역 없음] " + Codes[cur] + ": " + ko.Replace("\n", "\\n"));
#endif
            return ko;
        }

        // string.Format 과 같음: L.F("{0}개 팔았어요", n)
        public static string F(string ko, params object[] a) { return string.Format(T(ko), a); }
    }
}
