using UnityEngine;

namespace Dopamin
{
    // ---------- 광산 슬롯 전체 화면 (유저 제미나이 그림 2026-12-12) ----------
    // 회색 창 대신: 수정 광산 카지노 배경 + 구리·놋쇠 슬롯머신 + 옆 레버. 릴은 그림의 초록 창(투명) 자리에 그림
    // 그림: Resources/SlotUI (원본 /mnt/project-files/ui/slot_refs). 그림 좌표는 slot_cabinet.png(668×1033) 픽셀 기준
    //  위 검은 간판 = 누적 잭팟 금액 · 아래 검은 띠 = 결과 글씨 · 빨간 버튼/레버 클릭 = 돌리기
    //  왼쪽 판 = 잭팟 몫 표 · 오른쪽 판 = 드릴 충전·가방·확률
    // 릴 움직임·리치·아깝다·잭팟 연출은 SlotFx.cs, 상금통은 SlotPot.cs
    public partial class Game
    {
        static class SlotArt
        {
            public const float W = 668f, H = 1033f;
            public static readonly Rect[] Win = { new Rect(138, 359, 115, 203), new Rect(276, 359, 116, 203), new Rect(415, 359, 115, 203) };
            public static readonly Rect Marquee = new Rect(100, 63, 467, 184);
            public static readonly Rect Strip = new Rect(124, 618, 420, 52);
            public static readonly Vector2 Button = new Vector2(334, 708);
            public const float ButtonR = 46f;
            public static readonly Vector2 Drum = new Vector2(652, 443); // 오른쪽 둥근 통 (레버 붙는 곳)
            // 전구 (시계 방향)
            public static readonly Vector2[] Bulbs =
            {
                new Vector2(70, 225), new Vector2(70, 172), new Vector2(138, 104), new Vector2(176, 73), new Vector2(227, 49), new Vector2(278, 33),
                new Vector2(334, 28), new Vector2(388, 35), new Vector2(440, 50), new Vector2(489, 74), new Vector2(530, 107), new Vector2(598, 173),
                new Vector2(598, 225), new Vector2(546, 277), new Vector2(493, 277), new Vector2(440, 277), new Vector2(387, 277), new Vector2(334, 277),
                new Vector2(279, 276), new Vector2(227, 277), new Vector2(174, 277), new Vector2(121, 277)
            };
        }

        static Texture2D slTexCab, slTexBg, slTexKnob, slTexRod, slTexBase;
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> slSymTex = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static bool slArtTried;
        float slLeverT = -9f;

        static bool SlotArtReady()
        {
            if (!slArtTried)
            {
                slArtTried = true;
                slTexCab = Resources.Load<Texture2D>("SlotUI/slot_cabinet");
                slTexBg = Resources.Load<Texture2D>("SlotUI/slot_bg");
                slTexKnob = Resources.Load<Texture2D>("SlotUI/slot_lever_knob");
                slTexRod = Resources.Load<Texture2D>("SlotUI/slot_lever_rod");
                slTexBase = Resources.Load<Texture2D>("SlotUI/slot_lever_base");
                foreach (var k in DB.SlotSyms) { var t = Resources.Load<Texture2D>("SlotUI/slot_sym_" + k); if (t != null) slSymTex[k] = t; }
            }
            return slTexCab != null;
        }

        Texture SlotSymTex(string k) { Texture2D t; return slSymTex.TryGetValue(k, out t) ? t : OreIcon(k); }

        void DrawSlotWindow()
        {
            SlotInit(); // 첫 돌리기 전에도 릴 그림이 있어야 함 (없으면 오류로 하얀 사각형만 남고 기계가 안 그려졌음, 테스터 제보 2026-12-25)
            float since = T - slResultT;
            bool jack = slMax == 3 && since < 4f, win2 = slMax == 2 && since < 1.6f;
            bool reachNow = slReach && slPh[2] != 0;
            bool rep = Event.current.type == EventType.Repaint;

            // ---- 배경 ----
            if (rep)
            {
                if (slTexBg != null) GUI.DrawTexture(new Rect(0, 0, VW, VH), slTexBg, ScaleMode.ScaleAndCrop);
                else Fill(new Rect(0, 0, VW, VH), DB.Hex(0x140a22));
                Fill(new Rect(0, 0, VW, VH), reachNow ? new Color(0.12f, 0.0f, 0.05f, 0.55f) : new Color(0.04f, 0.0f, 0.08f, 0.22f));
                for (int b = 0; b < 8; b++) // 가장자리 어둡게
                {
                    float al = 0.07f * (8 - b) / 8f, e = b * 18f;
                    Fill(new Rect(0, e, VW, 18), new Color(0, 0, 0, al)); Fill(new Rect(0, VH - e - 18, VW, 18), new Color(0, 0, 0, al));
                    Fill(new Rect(e, 0, 18, VH), new Color(0, 0, 0, al)); Fill(new Rect(VW - e - 18, 0, 18, VH), new Color(0, 0, 0, al));
                }
            }

            // ---- 기계 위치 ----
            float h = Mathf.Min(VH * 0.95f, SlotArt.H), sc = h / SlotArt.H, w = SlotArt.W * sc;
            Vector2 o = new Vector2(VW / 2f - w / 2f - 40f * sc, (VH - h) / 2f + 6f) + SlotShakeOfs();
            System.Func<Rect, Rect> R = a => new Rect(o.x + a.x * sc, o.y + a.y * sc, a.width * sc, a.height * sc);
            System.Func<Vector2, Vector2> P = a => new Vector2(o.x + a.x * sc, o.y + a.y * sc);
            Rect w0 = R(SlotArt.Win[0]), w2 = R(SlotArt.Win[2]);
            Vector2 reelC = new Vector2((w0.x + w2.xMax) / 2f, w0.center.y);

            if (rep)
            {
                DrawSlotSpots(o, w, h, reachNow, jack);
                Fill(new Rect(o.x - 30 * sc, o.y + h - 40 * sc, w + 60 * sc, 60 * sc), new Color(0, 0, 0, 0.35f), 30f * sc); // 바닥 그림자
                if (jack) DrawSlotRays(reelC, 620f * sc, since);
                if (reachNow) Fill(new Rect(o.x - 20 * sc, o.y + 300 * sc, w + 40 * sc, 330 * sc), new Color(1f, 0.25f, 0.2f, 0.12f + 0.12f * Mathf.Sin(T * 9f)), 60f * sc);

                // ---- 릴 (기계 그림 뒤) ----
                for (int i = 0; i < 3; i++) { Rect wr = R(SlotArt.Win[i]); DrawSlotReelArt(i, new Rect(wr.x - 3, wr.y - 3, wr.width + 6, wr.height + 6), reachNow); }
                // 당첨선
                Fill(new Rect(w0.x, reelC.y - 1.5f, w2.xMax - w0.x, 3f), reachNow ? new Color(1f, 0.3f, 0.3f, 0.7f) : new Color(1f, 0.85f, 0.35f, 0.45f));

                // ---- 기계 ----
                GUI.DrawTexture(new Rect(o.x, o.y, w, h), slTexCab, ScaleMode.StretchToFill, true);
                DrawSlotArtBulbs(P, sc, jack, win2, reachNow);

                // 당첨/리치 창 테두리 빛
                for (int i = 0; i < 3; i++)
                {
                    bool lit = reelWin[i] && !slotSpinning;
                    Color gc = Color.clear;
                    if (lit) gc = new Color(1f, 0.85f, 0.3f, 0.55f + 0.35f * Mathf.Sin(T * 10f));
                    else if (reachNow && i < 2) gc = new Color(1f, 0.85f, 0.3f, 0.45f + 0.3f * Mathf.Sin(T * 8f));
                    else if (reachNow && i == 2) gc = Mathf.Repeat(T * 6f, 1f) < 0.5f ? new Color(1f, 0.3f, 0.3f, 0.85f) : new Color(1f, 0.85f, 0.25f, 0.85f);
                    if (gc.a > 0f) SlotOutline(R(SlotArt.Win[i]), gc, 4f * Mathf.Max(1f, sc));
                }
                // 화살표
                var arrow = St(sCenter, size: Mathf.RoundToInt(30 * sc), col: reachNow ? DB.Hex(0xff5a4a) : DB.Hex(0xffd23c));
                GUI.Label(new Rect(w0.x - 34 * sc, reelC.y - 18 * sc, 28 * sc, 36 * sc), "▶", arrow);
                GUI.Label(new Rect(w2.xMax + 6 * sc, reelC.y - 18 * sc, 28 * sc, 36 * sc), "◀", arrow);

                // ---- 위 간판: 누적 잭팟 ----
                Rect mq = R(SlotArt.Marquee);
                float bump = Mathf.Max(0f, 0.3f - (T - jpBumpT)) / 0.3f;
                Color gold = jack ? Color.HSVToRGB(Mathf.Repeat(T * 1.2f, 1f), 0.45f, 1f) : Color.Lerp(DB.Hex(0xffd23c), Color.white, bump * 0.6f);
                GUI.Label(new Rect(mq.x, mq.y + mq.height * 0.18f, mq.width, mq.height * 0.22f), L.T("누적 잭팟"), St(sTitle, size: Mathf.RoundToInt(26 * sc), align: TextAnchor.MiddleCenter, col: DB.Hex(0xffb3e6)));
                string amt = Comma(Mathf.RoundToInt(jpShown));
                int big = Mathf.RoundToInt((amt.Length > 6 ? 62 : 70) * sc * (1f + bump * 0.08f));
                Rect ar = new Rect(mq.x, mq.y + mq.height * 0.4f, mq.width, mq.height * 0.42f);
                var glow = St(sTitle, size: big, align: TextAnchor.MiddleCenter, col: new Color(gold.r, gold.g * 0.7f, 0.1f, 0.35f));
                for (int g = 0; g < 4; g++) GUI.Label(new Rect(ar.x + (g % 2 == 0 ? -3 : 3) * sc, ar.y + (g < 2 ? -3 : 3) * sc, ar.width, ar.height), amt, glow);
                GUI.Label(ar, amt, St(sTitle, size: big, align: TextAnchor.MiddleCenter, col: gold));
                float wk = T - jpWinT;
                if (wk >= 0f && wk < 2.5f)
                    DrawSlotTag(new Vector2(mq.center.x, mq.y - 10 * sc - wk * 14f), "+" + Comma(jpWinAmt) + L.T(" 코인"), new Color(0.55f, 1f, 0.6f, Mathf.Clamp01(2.5f - wk)), 1.1f);

                // ---- 아래 띠: 결과 글씨 ----
                Rect sr = R(SlotArt.Strip);
                string line = slotMsg;
                Color lc = slMax == 3 && !slotSpinning ? DB.Hex(0xffd23c) : DB.Hex(0xfff2d6);
                if (reachNow) { line = DB.Ore(slotRes[0]).name + " " + L.T("잭팟 찬스!"); lc = Mathf.Repeat(T * 5f, 1f) < 0.5f ? DB.Hex(0xff5a4a) : DB.Hex(0xffd23c); }
                else if (slotSpinning) line = "· · ·";
                else if (string.IsNullOrEmpty(line)) line = L.T("돌리기 (") + Keys.Name("spin") + L.T(") 또는 레버를 당겨요");
                GUI.Label(new Rect(sr.x + 10, sr.y, sr.width - 20, sr.height), line, St(sLabel, size: Mathf.RoundToInt(19 * sc), align: TextAnchor.MiddleCenter, wrap: false, col: lc, clip: TextClipping.Clip));

                // 리치 / 아깝다 / 잭팟 큰 글씨 (릴 창 위)
                Vector2 tagP = new Vector2(reelC.x, w0.y - 12 * sc);
                if (reachNow) DrawSlotTag(tagP, DB.Ore(slotRes[0]).name + " " + L.T("잭팟 찬스!"), Mathf.Repeat(T * 5f, 1f) < 0.5f ? DB.Hex(0xff4a4a) : DB.Hex(0xffd23c), (1f + 0.08f * Mathf.Sin(T * 12f) + Mathf.Max(0f, 0.6f - (T - slReachT0)) * 1.2f) * Mathf.Max(0.8f, sc));
                else if (slNear && since < 1.8f) DrawSlotTag(tagP, L.T("아깝다!"), DB.Hex(0x9ab0ff), (1f + Mathf.Max(0f, 0.3f - since) * 2f) * Mathf.Max(0.8f, sc));
                else if (jack) DrawSlotTag(tagP, L.T("잭팟!") + " " + DB.Ore(slotRes[0]).name + " ×9", DB.Hex(0xffd23c), (1.2f + 0.08f * Mathf.Sin(T * 10f) + Mathf.Max(0f, 0.4f - since) * 3f) * Mathf.Max(0.8f, sc));

                // 반짝이
                foreach (var s in slSparks)
                {
                    float a = Mathf.Clamp01(s.life / s.max * 1.5f), sz = s.size * (0.5f + 0.5f * a) * Mathf.Max(0.8f, sc);
                    Fill(new Rect(reelC.x + s.p.x * sc - sz / 2f, reelC.y + s.p.y * sc - sz / 2f, sz, sz), new Color(s.col.r, s.col.g, s.col.b, a), sz / 2f);
                }
            }

            // ---- 빨간 버튼 ----
            Vector2 bc = P(SlotArt.Button);
            float br = SlotArt.ButtonR * sc;
            Rect bRect = new Rect(bc.x - br, bc.y - br * 0.8f, br * 2f, br * 1.6f);
            bool hover = bRect.Contains(Event.current.mousePosition);
            if (rep)
            {
                float pk = T - slLeverT;
                if (pk >= 0f && pk < 0.18f) Fill(new Rect(bc.x - br * 0.85f, bc.y - br * 0.55f, br * 1.7f, br * 0.95f), new Color(0.2f, 0f, 0f, 0.35f), br * 0.5f); // 눌림
                else if (hover && !slotSpinning) Fill(new Rect(bc.x - br * 0.9f, bc.y - br * 0.6f, br * 1.8f, br * 1.05f), new Color(1f, 0.9f, 0.6f, 0.25f), br * 0.5f);
                string hint = slotSpinning ? (slReach ? "" : L.T("빨리 멈추기 (") + Keys.Name("spin") + ")") : L.T("돌리기 (") + Keys.Name("spin") + ")";
                GUI.Label(new Rect(bc.x - 160 * sc, bc.y + 44 * sc, 320 * sc, 30 * sc), hint, St(sLabel, size: Mathf.RoundToInt(18 * sc), align: TextAnchor.MiddleCenter, col: DB.Hex(0xffe9b0)));
            }
            if (GUI.Button(bRect, GUIContent.none, GUIStyle.none)) DoSpin();

            // ---- 레버 ----
            DrawSlotLever(P(SlotArt.Drum), sc, rep);

            // ---- 양옆 판 ----
            if (rep)
            {
                float side = 250f;
                float lx = Mathf.Max(16f, o.x - side - 40f * sc);
                if (o.x - lx > side * 0.6f) DrawSlotPayPanel(new Rect(lx, VH / 2f - 190f, side, 340f));
                float rx = Mathf.Min(VW - side - 16f, o.x + w + 150f * sc);
                if (rx > o.x + w + 40f * sc) DrawSlotInfoPanel(new Rect(rx, VH / 2f + 30f, side, 230f));
            }

            // 닫기
            if (!slotSpinning && GUI.Button(new Rect(VW - 64, 18, 46, 46), "×", St(sBig, align: TextAnchor.MiddleCenter))) ClosePanel();
        }

        void SlotOutline(Rect r, Color c, float t)
        {
            Fill(new Rect(r.x - t, r.y - t, r.width + t * 2, t), c); Fill(new Rect(r.x - t, r.yMax, r.width + t * 2, t), c);
            Fill(new Rect(r.x - t, r.y, t, r.height), c); Fill(new Rect(r.xMax, r.y, t, r.height), c);
        }

        // 위에서 내려오는 조명 두 개 (흔들림). 리치=빨강, 잭팟=무지개
        void DrawSlotSpots(Vector2 o, float w, float h, bool reach, bool jack)
        {
            Matrix4x4 m = GUI.matrix;
            float sp = slotSpinning ? 1.6f : 0.6f;
            for (int j = 0; j < 2; j++)
            {
                Vector2 piv = new Vector2(j == 0 ? VW * 0.12f : VW * 0.88f, -20f);
                float ang = (j == 0 ? -38f : 38f) + Mathf.Sin(T * sp + j * 2f) * 12f;
                Color c = jack ? Color.HSVToRGB(Mathf.Repeat(T * 0.8f + j * 0.5f, 1f), 0.5f, 1f) : reach ? new Color(1f, 0.25f, 0.2f) : (j == 0 ? new Color(1f, 0.6f, 0.9f) : new Color(0.5f, 0.9f, 1f));
                GUIUtility.RotateAroundPivot(ang, piv);
                for (int k = 0; k < 3; k++)
                {
                    float bw = 70f + k * 50f;
                    Fill(new Rect(piv.x - bw / 2f, piv.y, bw, VH * 1.4f), new Color(c.r, c.g, c.b, (jack ? 0.07f : 0.045f)));
                }
                GUI.matrix = m;
            }
        }

        void DrawSlotArtBulbs(System.Func<Vector2, Vector2> P, float sc, bool jack, bool win2, bool reach)
        {
            int n = SlotArt.Bulbs.Length;
            float rr = 11f * sc;
            for (int j = 0; j < n; j++)
            {
                Vector2 p = P(SlotArt.Bulbs[j]);
                bool on; Color c = DB.Hex(0xfff0a8);
                if (jack) { on = true; c = Color.HSVToRGB(Mathf.Repeat(j / (float)n * 2f + T * 1.5f, 1f), 0.55f, 1f); }
                else if (reach) { on = ((int)(T * 10f) + j) % 2 == 0; c = j % 2 == 0 ? DB.Hex(0xff4a4a) : DB.Hex(0xffd23c); }
                else if (win2) { on = (int)(T * 7f) % 2 == 0; c = DB.Hex(0xffe066); }
                else if (slotSpinning) on = (j + (int)(T * 16f)) % 3 == 0;
                else on = (j + (int)(T * 4f)) % 4 == 0;
                if (on)
                {
                    Fill(new Rect(p.x - rr * 2f, p.y - rr * 2f, rr * 4f, rr * 4f), new Color(c.r, c.g, c.b, 0.22f), rr * 2f);
                    Fill(new Rect(p.x - rr, p.y - rr, rr * 2f, rr * 2f), new Color(c.r, c.g, c.b, 0.85f), rr);
                    Fill(new Rect(p.x - rr * 0.45f, p.y - rr * 0.55f, rr * 0.7f, rr * 0.6f), new Color(1f, 1f, 1f, 0.8f), rr * 0.3f);
                }
                else Fill(new Rect(p.x - rr * 0.9f, p.y - rr * 0.9f, rr * 1.8f, rr * 1.8f), new Color(0.25f, 0.1f, 0.05f, 0.55f), rr);
            }
        }

        // 그림 속 초록 창 자리에 그리는 릴 (테두리는 기계 그림이 덮음)
        void DrawSlotReelArt(int i, Rect inner, bool reachNow)
        {
            bool lit = reelWin[i] && !slotSpinning;
            Fill(inner, DB.Hex(0xfbf3df));
            GUI.BeginGroup(inner);
            float w = inner.width, h = inner.height, cy = h / 2f, cell = h * 0.42f;
            if (lit || (reachNow && i < 2)) Fill(new Rect(4, cy - cell * 0.5f, w - 8, cell), new Color(1f, 0.8f, 0.25f, lit ? 0.35f + 0.25f * Mathf.Sin(T * 10f) : 0.3f), 12f);
            float pos = slPos[i], vel = slPh[i] == 0 ? 0f : Mathf.Abs(slVel[i]);
            float blur = Mathf.Clamp01((vel - 6f) / 14f);
            int k0 = Mathf.FloorToInt(pos) - 2;
            Color old = GUI.color;
            for (int k = k0; k <= k0 + 5; k++)
            {
                float y = cy + (pos - k) * cell;
                float off = (y - cy) / (h / 2f);
                if (Mathf.Abs(off) > 1.4f) continue;
                float scl = 1f - 0.22f * off * off, a = 1f - 0.45f * Mathf.Abs(off);
                string s = SlSym(i, k);
                var od = DB.Ore(s);
                var tex = SlotSymTex(s);
                float sz = Mathf.Min(w * 0.86f, cell * 0.95f) * scl;
                if (blur > 0.01f)
                    for (int g = 1; g <= 2; g++)
                    {
                        GUI.color = new Color(1f, 1f, 1f, a * 0.28f * blur / g);
                        DrawIcon(new Rect(w / 2f - sz / 2f, y - sz / 2f - g * vel * 0.011f * cell, sz, sz), tex, od.col, null);
                    }
                float pk = T - slLand[i];
                if (Mathf.Abs(off) < 0.3f && pk >= 0f && pk < 0.25f) sz *= 1f + 0.18f * Mathf.Sin(pk / 0.25f * Mathf.PI);
                if (lit && Mathf.Abs(off) < 0.3f) sz *= 1f + 0.07f * Mathf.Sin(T * 10f);
                GUI.color = new Color(1f, 1f, 1f, a * (1f - 0.35f * blur));
                DrawIcon(new Rect(w / 2f - sz / 2f, y - sz / 2f, sz, sz), tex, od.col, od.name.Substring(0, 1));
            }
            GUI.color = old;
            for (int b = 0; b < 7; b++) // 둥근 통 그늘
            {
                float al = 0.4f * (1f - b / 7f), bh = h * 0.035f;
                Fill(new Rect(0, b * bh, w, bh), new Color(0.15f, 0.05f, 0.05f, al));
                Fill(new Rect(0, h - (b + 1) * bh, w, bh), new Color(0.15f, 0.05f, 0.05f, al));
            }
            float lk = T - slLand[i];
            if (lk >= 0f && lk < 0.2f) Fill(new Rect(0, 0, w, h), new Color(1f, 1f, 1f, 0.45f * (1f - lk / 0.2f)));
            GUI.EndGroup();
        }

        // 레버: 받침은 그대로, 막대는 당기면 앞으로 넘어오며 짧아졌다(아래로 뒤집힘) 다시 올라감
        void DrawSlotLever(Vector2 drum, float sc, bool rep)
        {
            if (slTexBase == null || slTexRod == null || slTexKnob == null) return;
            float ls = sc * 0.5f;
            // 받침 그림(237×251): 왼쪽 원판을 기계 통에 붙임. 막대 들어가는 곳 = (148, 8)
            Rect baseR = new Rect(drum.x - 14f * ls, drum.y - 140f * ls, slTexBase.width * ls, slTexBase.height * ls);
            Vector2 anchor = new Vector2(baseR.x + 148f * ls, baseR.y + 10f * ls);
            float pk = T - slLeverT, th = 0f;
            if (pk >= 0f && pk < 0.2f) th = Mathf.SmoothStep(0f, 150f, pk / 0.2f);
            else if (pk >= 0.2f && pk < 0.3f) th = 150f;
            else if (pk >= 0.3f && pk < 0.85f) { float u = (pk - 0.3f) / 0.55f; th = 150f * (1f - SlBackEase(u)); }
            float c = Mathf.Cos(th * Mathf.Deg2Rad), sn = Mathf.Sin(th * Mathf.Deg2Rad);
            float rodW = slTexRod.width * ls, rodL = slTexRod.height * ls;
            float kw = slTexKnob.width * ls * (1f + 0.25f * sn), kh = slTexKnob.height * ls * (1f + 0.25f * sn);
            Vector2 tip = anchor + new Vector2(0f, -rodL * c);
            Rect knobR = new Rect(tip.x - kw / 2f, tip.y - kh * (c >= 0f ? 0.92f : 0.08f), kw, kh);
            if (rep)
            {
                GUI.DrawTexture(baseR, slTexBase, ScaleMode.StretchToFill, true);
                float len = Mathf.Abs(rodL * c);
                if (len > 1f)
                {
                    if (c >= 0f) GUI.DrawTexture(new Rect(anchor.x - rodW / 2f, anchor.y - len, rodW, len), slTexRod, ScaleMode.StretchToFill, true);
                    else GUI.DrawTextureWithTexCoords(new Rect(anchor.x - rodW / 2f, anchor.y, rodW, len), slTexRod, new Rect(0f, 1f, 1f, -1f)); // 아래로 뒤집힘
                }
                if (!slotSpinning && knobR.Contains(Event.current.mousePosition)) Fill(new Rect(knobR.x - 6, knobR.y - 6, knobR.width + 12, knobR.height + 12), new Color(1f, 0.9f, 0.6f, 0.25f), knobR.width);
                GUI.DrawTexture(knobR, slTexKnob, ScaleMode.StretchToFill, true);
            }
            if (GUI.Button(knobR, GUIContent.none, GUIStyle.none) && !slotSpinning) DoSpin();
        }

        void SlotSideBox(Rect r)
        {
            Fill(r, DB.Hex(0xc9933a), 16f);
            Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), new Color(0.12f, 0.05f, 0.14f, 0.92f), 14f);
        }

        // 왼쪽: 잭팟 몫 표
        void DrawSlotPayPanel(Rect r)
        {
            SlotSideBox(r);
            GUI.Label(new Rect(r.x, r.y + 10, r.width, 28), L.T("잭팟 몫"), St(sTitle, size: 22, align: TextAnchor.MiddleCenter, col: DB.Hex(0xffd23c)));
            GUI.Label(new Rect(r.x + 12, r.y + 38, r.width - 24, 20), L.T("3개 같으면 광석 9개 + 누적 잭팟의"), St(sSmall, size: 13, align: TextAnchor.MiddleCenter, col: DB.Hex(0xe6dcf5)));
            float y = r.y + 64;
            for (int i = DB.SlotSyms.Length - 1; i >= 0; i--)
            {
                string k = DB.SlotSyms[i];
                Texture t = SlotSymTex(k);
                for (int q = 0; q < 3; q++) DrawIcon(new Rect(r.x + 16 + q * 30, y, 32, 32), t, DB.Ore(k).col, null);
                bool mine = slMax == 3 && T - slResultT < 4f && slotRes != null && slotRes[0] == k;
                GUI.Label(new Rect(r.x + 112, y, r.width - 126, 32), JpCfg.Share(k) > 0f ? "<b>" + Mathf.RoundToInt(JpCfg.Share(k) * 100) + "%</b>" : L.T("광석만"), St(sLabel, size: 20, align: TextAnchor.MiddleRight, col: mine ? Color.white : (JpCfg.Share(k) >= 0.5f ? DB.Hex(0xffd23c) : DB.Hex(0xf0e6ff))));
                y += 38f;
            }
            GUI.Label(new Rect(r.x + 10, r.yMax - 46, r.width - 20, 40), L.T("누가 돌리든 한 번에 +") + JpCfg.PerSpin + L.T(" 코인씩 쌓여요"), St(sSmall, size: 13, align: TextAnchor.MiddleCenter, wrap: true, col: DB.Hex(0xc8b8e8)));
        }

        // 오른쪽: 드릴 충전·가방·확률
        void DrawSlotInfoPanel(Rect r)
        {
            SlotSideBox(r);
            float y = r.y + 14;
            GUI.Label(new Rect(r.x + 16, y, 120, 24), L.T("드릴 충전"), St(sLabel, size: 16, align: TextAnchor.MiddleLeft));
            GUI.Label(new Rect(r.x + 16, y, r.width - 32, 24), "<b>" + me.charges + "/" + me.maxCh + "</b>", St(sLabel, size: 18, align: TextAnchor.MiddleRight, col: me.charges > 0 ? DB.Hex(0xffd23c) : CBad));
            y += 28;
            for (int i = 0; i < me.maxCh; i++)
            {
                float cw = (r.width - 32 - (me.maxCh - 1) * 5f) / me.maxCh;
                Rect cr = new Rect(r.x + 16 + i * (cw + 5f), y, cw, 12);
                Fill(cr, new Color(0, 0, 0, 0.5f), 6f);
                float f = i < me.charges ? 1f : i == me.charges ? Mathf.Clamp01(me.chAcc / me.ChargeTime) : 0f;
                if (f > 0f) Fill(new Rect(cr.x, cr.y, cr.width * f, cr.height), i < me.charges ? DB.Hex(0xffc93c) : new Color(1f, 0.79f, 0.24f, 0.5f), 6f);
            }
            y += 22;
            GUI.Label(new Rect(r.x + 16, y, 120, 24), L.T("가방"), St(sLabel, size: 16, align: TextAnchor.MiddleLeft));
            GUI.Label(new Rect(r.x + 16, y, r.width - 32, 24), me.BagCount() + "/" + me.cap, St(sLabel, size: 16, align: TextAnchor.MiddleRight));
            y += 32;
            float tot = 0; foreach (var kv in me.slotW) tot += kv.Value;
            GUI.Label(new Rect(r.x + 16, y, r.width - 32, 20), L.T("내 슬롯 확률"), St(sSmall, size: 13, align: TextAnchor.MiddleLeft, col: DB.Hex(0xc8b8e8)));
            y += 22;
            for (int i = 0; i < DB.SlotSyms.Length; i++)
            {
                string k = DB.SlotSyms[i];
                float x = r.x + 16 + (i % 3) * ((r.width - 32) / 3f);
                float yy = y + (i / 3) * 34f;
                DrawIcon(new Rect(x, yy, 28, 28), SlotSymTex(k), DB.Ore(k).col, null);
                GUI.Label(new Rect(x + 28, yy, 46, 28), Mathf.RoundToInt(me.slotW[k] / tot * 100f) + "%", St(sSmall, size: 14, align: TextAnchor.MiddleLeft));
            }
            y += 72;
            if (me.E("slot") > 0) GUI.Label(new Rect(r.x + 12, y, r.width - 24, 20), L.T("슬롯 행운 +") + me.E("slot") + L.T(": 잭팟 +") + (EnhCfg.SlotJack(me.E("slot")) * 100f).ToString("0.#") + "%", St(sSmall, size: 13, align: TextAnchor.MiddleCenter, col: CAccent));
        }
    }
}
