using UnityEngine;

namespace Dopamin
{
    // 게임 전체 글씨체. Resources/Fonts 의 두 글꼴을 씀 (둘 다 OFL, 상업용 OK — Fonts/LICENSE.txt)
    //  Title: 주아 기반 (둥글고 귀여운 제목·버튼·큰 숫자)
    //  Body : 나눔스퀘어라운드 Bold 기반 (작은 글씨도 잘 읽히는 본문)
    // 파일이 없으면 예전처럼 윈도우 기본 글꼴(맑은 고딕)로 돌아감.
    public static class UiFonts
    {
        static Font title, body;
        static readonly string[] OsFallback = { "Malgun Gothic", "맑은 고딕", "Segoe UI Symbol", "Segoe UI Emoji", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" };

        public static Font Title { get { if (title == null) title = Load("Fonts/DopaminTitle"); return title; } }
        public static Font Body { get { if (body == null) body = Load("Fonts/DopaminBody"); return body; } }

        static Font Load(string path)
        {
            Font f = null;
            try { f = Resources.Load<Font>(path); } catch { }
            if (f == null) return Font.CreateDynamicFontFromOSFont(OsFallback, 16);
            return f;
        }

        static readonly System.Text.RegularExpressions.Regex RxColor = new System.Text.RegularExpressions.Regex("</?color[^>]*>");
        static GUIStyle shadowSt;

        // 글자 아래에 살짝 그림자를 깔아서 밝은 배경·3D 화면 위에서도 또렷하게 보이게
        public static void ShadowLabel(Rect r, string text, GUIStyle st, float off = 2f, float alpha = 0.8f)
        {
            if (shadowSt == null) shadowSt = new GUIStyle(st);
            else
            {
                shadowSt.font = st.font; shadowSt.fontSize = st.fontSize; shadowSt.fontStyle = st.fontStyle;
                shadowSt.alignment = st.alignment; shadowSt.wordWrap = st.wordWrap; shadowSt.richText = st.richText;
                shadowSt.clipping = st.clipping; shadowSt.padding = st.padding;
            }
            shadowSt.normal.textColor = new Color(0.07f, 0.04f, 0.16f, alpha * st.normal.textColor.a);
            GUI.Label(new Rect(r.x + off * 0.5f, r.y + off, r.width, r.height), st.richText ? RxColor.Replace(text, "") : text, shadowSt);
            GUI.Label(r, text, st);
        }
    }
}
