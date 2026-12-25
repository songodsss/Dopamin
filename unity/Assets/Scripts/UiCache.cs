using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 글씨 스타일 캐시 (최적화) ----------
    // 예전 HUD 코드는 그릴 때마다 new GUIStyle(...) 을 만들었음. OnGUI 는 한 프레임에 여러 번 불려서
    // 1초에 수천 개가 만들어졌다 버려짐 → 쓰레기 수거(GC) 때 화면이 툭툭 끊김.
    // 같은 조합은 한 번만 만들고 계속 씀. 가져간 스타일을 고치면(색 바꾸기 등) 다른 곳도 바뀌니 고치지 말 것
    public partial class Game
    {
        struct StKey : System.IEquatable<StKey>
        {
            public GUIStyle b; public Font f; public int size, align, wrap, rich, clip; public Color32 col; public bool hasCol;
            public bool Equals(StKey o)
            {
                return ReferenceEquals(b, o.b) && ReferenceEquals(f, o.f) && size == o.size && align == o.align && wrap == o.wrap && rich == o.rich && clip == o.clip
                    && hasCol == o.hasCol && col.r == o.col.r && col.g == o.col.g && col.b == o.col.b && col.a == o.col.a;
            }
            public override bool Equals(object o) { return o is StKey && Equals((StKey)o); }
            public override int GetHashCode()
            {
                unchecked
                {
                    int h = b != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(b) : 0;
                    h = h * 31 + (f != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(f) : 0);
                    h = h * 31 + size; h = h * 31 + align; h = h * 31 + wrap * 3 + rich * 7 + clip * 11;
                    if (hasCol) h = h * 31 + (col.r | col.g << 8 | col.b << 16 | col.a << 24);
                    return h;
                }
            }
        }
        static readonly Dictionary<StKey, GUIStyle> stCache = new Dictionary<StKey, GUIStyle>();

        // b 를 바탕으로 바꾼 스타일. 안 넘긴 값은 b 그대로
        //   size: 글자 크기, align: 정렬, wrap/rich: 줄바꿈/색 태그, font: 글꼴, col: 글자색
        static GUIStyle St(GUIStyle b, int size = 0, TextAnchor? align = null, bool? wrap = null, bool? rich = null, Font font = null, Color? col = null, TextClipping? clip = null)
        {
            var k = new StKey
            {
                b = b, f = font, size = size, align = align.HasValue ? (int)align.Value : -1,
                wrap = wrap.HasValue ? (wrap.Value ? 1 : 0) : -1, rich = rich.HasValue ? (rich.Value ? 1 : 0) : -1,
                clip = clip.HasValue ? (int)clip.Value : -1, hasCol = col.HasValue, col = col ?? Color.clear
            };
            GUIStyle s;
            if (stCache.TryGetValue(k, out s)) return s;
            if (stCache.Count > 4000) stCache.Clear(); // 판을 여러 번 다시 해서 옛 스타일이 쌓이면 비움
            s = new GUIStyle(b);
            if (font != null) s.font = font;
            if (size > 0) s.fontSize = size;
            if (align.HasValue) s.alignment = align.Value;
            if (wrap.HasValue) s.wordWrap = wrap.Value;
            if (rich.HasValue) s.richText = rich.Value;
            if (clip.HasValue) s.clipping = clip.Value;
            if (col.HasValue) s.normal.textColor = col.Value;
            stCache[k] = s;
            return s;
        }

        // 버튼 글씨가 칸보다 길면 (주로 영어) 칸에 맞게 글자 크기를 줄임
        static string FitText(string text, GUIStyle st, float width)
        {
            float room = width - st.padding.horizontal, w = st.CalcSize(Tmp(text)).x - st.padding.horizontal;
            if (w <= room || w <= 0f) return text;
            return "<size=" + Mathf.Max(9, Mathf.FloorToInt(st.fontSize * room / w)) + ">" + text + "</size>";
        }

        // 줄바꿈되는 글이 칸 높이를 넘으면 넘지 않을 때까지 글씨를 줄인 스타일
        static GUIStyle FitH(string text, GUIStyle st, float width, float height)
        {
            var s = st;
            for (int size = st.fontSize; size > 9 && s.CalcHeight(Tmp(text), width) > height; size--) s = St(st, size: size - 1, wrap: true);
            return s;
        }

        // 위 가운데 알림이 겹치지 않게 차례로 쌓음. 0 = 공지, 1 = 시세 폭등 띠, 2 = 미사일 경보, 3 = 거래 신청
        float TopY(int row)
        {
            float y = panelOpen || bigMap ? 90f : htPhase == 3 ? 172f : htPhase > 0 ? 90f : 134f; // 시간 상자·상금통(미니게임 중엔 제목 띠) 아래부터
            if (row > 0) y += toasts.Count * 38f;
            if (row > 1 && spikeOre != null) y += 42f;
            if (row > 2 && incomingToMe > 0) y += 46f;
            return y;
        }

        // 왼쪽 위에서 아래로 쌓는 상자들. 0 = 연구원, 1 = 시세 예보(기계족), 2 = 다음 폭등 예측(기계족), 3 = 빠른 채팅 목록
        float LeftY(int row)
        {
            float y = 224f;
            bool robot = me.Is("robot") && !me.dead;
            if (row > 0 && me.res.Count > 0) y += 28f + me.res.Count * 20f + 6f;
            if (row > 1 && robot) y += 110f + 6f;
            if (row > 2 && robot && spikeOre == null && spikeNext != null) y += 30f + 6f;
            return y;
        }

        // CalcSize 용 GUIContent 도 매번 만들지 않음
        static readonly GUIContent tmpContent = new GUIContent();
        static GUIContent Tmp(string text) { tmpContent.text = text; return tmpContent; }
    }
}
