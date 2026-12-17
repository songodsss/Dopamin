using UnityEngine;

namespace Dopamin
{
    // ---------- 발사 관제실 = 전투 슬롯 전체 화면 (유저 제미나이 그림 2026-12-16) ----------
    // 광산 슬롯(SlotWindow.cs)처럼: 강철 슬롯머신 + 옆 레버 + 왼쪽 당첨표 + 오른쪽 '가진 미사일 쏘기' 판
    // 그림: Resources/WarUI (원본 /mnt/project-files/ui/war_refs). 좌표는 war_cabinet.png(844×1116) 픽셀 기준
    //  위 검은 화면 = 전투 충전·결과 글씨 · 빨간 발사 버튼/레버 = 돌리기 · 초록 창(투명) 자리에 릴
    // 규칙·확률·릴 움직임은 WarSlot.cs
    public partial class Game
    {
        static class WarArt
        {
            public const float W = 844f, H = 1116f;
            public static readonly Rect[] Win = { new Rect(216, 392, 113, 202), new Rect(354, 392, 115, 202), new Rect(494, 392, 113, 202) };
            public static readonly Rect Screen = new Rect(178, 140, 466, 138);
            public static readonly Vector2 Button = new Vector2(420, 752);
            public const float ButtonR = 46f;
            public static readonly Vector2 Drum = new Vector2(716, 482); // 오른쪽 둥근 통 (레버 붙는 곳)
            public static readonly Vector2[] Bulbs =
            {
                new Vector2(147, 255), new Vector2(147, 204), new Vector2(215, 139), new Vector2(256, 105), new Vector2(304, 81), new Vector2(357, 67),
                new Vector2(465, 66), new Vector2(517, 81), new Vector2(566, 105), new Vector2(608, 139), new Vector2(675, 204), new Vector2(675, 256),
                new Vector2(624, 308), new Vector2(569, 308), new Vector2(517, 307), new Vector2(464, 308), new Vector2(411, 308), new Vector2(358, 308),
                new Vector2(305, 309), new Vector2(251, 308), new Vector2(198, 308)
            };
            // 레버 그림: 위(손잡이+막대, 218×680)는 막대 아래 끝(140, 680)을 축으로 접힘. 받침(218×244)의 원판 가운데 = (60, 120)
            public static readonly Vector2 RodPivot = new Vector2(140, 680), BaseDisk = new Vector2(60, 120);
        }

        static Texture2D warTexCab, warTexBg, warTexRod, warTexBase;
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> warSymTex = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static bool warArtTried;

        static bool WarArtReady()
        {
            if (!warArtTried)
            {
                warArtTried = true;
                warTexCab = Resources.Load<Texture2D>("WarUI/war_cabinet");
                warTexBg = Resources.Load<Texture2D>("WarUI/war_bg"); // 아직 없음 (그림 받으면 넣기). 없으면 남색 바탕
                warTexRod = Resources.Load<Texture2D>("WarUI/war_lever_rod");
                warTexBase = Resources.Load<Texture2D>("WarUI/war_lever_base");
                foreach (var k in WarCfg.Syms) { var t = Resources.Load<Texture2D>("WarUI/war_sym_" + k); if (t != null) warSymTex[k] = t; }
            }
            return warTexCab != null && warSymTex.Count == WarCfg.Syms.Length;
        }

        void DrawWarWindow()
        {
            WarInit();
            bool rep = Event.current.type == EventType.Repaint;
            float since = T - warDoneT;
            bool won = !warSpin && warWin != null && since < 3f;
            bool near = !warSpin && warWin == null && warRes[0] == warRes[1] && warRes[0] != "dud" && since < 1.8f;
            bool reach = WarReach;

            // ---- 배경 ----
            if (rep)
            {
                if (warTexBg != null) GUI.DrawTexture(new Rect(0, 0, VW, VH), warTexBg, ScaleMode.ScaleAndCrop);
                else
                {
                    for (int b = 0; b < 12; b++) Fill(new Rect(0, VH * b / 12f, VW, VH / 12f + 1), Color.Lerp(DB.Hex(0x161a33), DB.Hex(0x0a0b18), b / 11f));
                    Fill(new Rect(0, VH * 0.82f, VW, 10), DB.Hex(0x2a2f4a));
                    for (float x = -40f; x < VW; x += 46f) Fill(new Rect(x + Mathf.Repeat(T * 6f, 46f), VH * 0.82f + 2, 22, 6), new Color(1f, 0.8f, 0.15f, 0.35f)); // 바닥 경고 줄
                }
                Fill(new Rect(0, 0, VW, VH), reach ? new Color(0.14f, 0f, 0.02f, 0.5f) : new Color(0f, 0.02f, 0.08f, 0.2f));
            }

            // ---- 기계 위치 (오른쪽에 쏘기 판 자리 남김) ----
            float h = Mathf.Min(VH * 0.94f, WarArt.H), sc = h / WarArt.H, w = WarArt.W * sc;
            float side = 360f;
            Vector2 sh = warShake > 0f ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * warShake : Vector2.zero;
            float lw = 240f, lever = 130f * sc;
            bool showPay = VW >= lw + 24f + w + lever + 20f + side + 32f;
            float total = (showPay ? lw + 24f : 0f) + w + lever + 20f + side;
            float x0 = Mathf.Max(16f, (VW - total) / 2f);
            Vector2 o = new Vector2(x0 + (showPay ? lw + 24f : 0f), (VH - h) / 2f + 4f) + sh;
            System.Func<Rect, Rect> R = a => new Rect(o.x + a.x * sc, o.y + a.y * sc, a.width * sc, a.height * sc);
            System.Func<Vector2, Vector2> P = a => new Vector2(o.x + a.x * sc, o.y + a.y * sc);
            Rect w0 = R(WarArt.Win[0]), w2 = R(WarArt.Win[2]);
            Vector2 reelC = new Vector2((w0.x + w2.xMax) / 2f, w0.center.y);

            if (rep)
            {
                // 경고등 빛 (위에서 도는 빨간 회전등)
                Matrix4x4 m = GUI.matrix;
                for (int j = 0; j < 2; j++)
                {
                    Vector2 piv = new Vector2(j == 0 ? VW * 0.08f : VW * 0.92f, -10f);
                    GUIUtility.RotateAroundPivot((j == 0 ? -30f : 30f) + Mathf.Sin(T * (warSpin ? 3f : 1f) + j * 2f) * 25f, piv);
                    Color c = won ? WarCol(warWin) : reach ? new Color(1f, 0.2f, 0.15f) : (j == 0 ? new Color(1f, 0.3f, 0.25f) : new Color(0.4f, 0.85f, 1f));
                    for (int k = 0; k < 3; k++) Fill(new Rect(piv.x - (60f + k * 50f) / 2f, piv.y, 60f + k * 50f, VH * 1.4f), new Color(c.r, c.g, c.b, won ? 0.07f : 0.04f));
                    GUI.matrix = m;
                }
                Fill(new Rect(o.x - 20 * sc, o.y + h - 46 * sc, w + 40 * sc, 60 * sc), new Color(0, 0, 0, 0.4f), 30f * sc); // 바닥 그림자
                if (won) DrawSlotRays(reelC, 560f * sc, since);
                if (reach) Fill(new Rect(o.x, o.y + 360 * sc, w, 260 * sc), new Color(1f, 0.2f, 0.15f, 0.12f + 0.12f * Mathf.Sin(T * 9f)), 60f * sc);

                // ---- 릴 (기계 그림 뒤) ----
                for (int i = 0; i < 3; i++) { Rect wr = R(WarArt.Win[i]); DrawWarReel(i, new Rect(wr.x - 3, wr.y - 3, wr.width + 6, wr.height + 6), won, reach); }
                Fill(new Rect(w0.x, reelC.y - 1.5f, w2.xMax - w0.x, 3f), reach ? new Color(1f, 0.3f, 0.3f, 0.7f) : new Color(1f, 0.85f, 0.35f, 0.4f));
            }

            // ---- 레버 (기계 뒤쪽 통에 붙음) ----
            DrawWarLever(P(WarArt.Drum), sc, rep);

            if (rep)
            {
                // ---- 기계 ----
                GUI.DrawTexture(new Rect(o.x, o.y, w, h), warTexCab, ScaleMode.StretchToFill, true);
                DrawWarBulbs(P, sc, won, reach);
                for (int i = 0; i < 3; i++)
                {
                    Color gc = Color.clear;
                    if (won) gc = new Color(1f, 0.85f, 0.3f, 0.55f + 0.35f * Mathf.Sin(T * 10f));
                    else if (reach && i < 2) gc = new Color(1f, 0.85f, 0.3f, 0.45f + 0.3f * Mathf.Sin(T * 8f));
                    else if (reach && i == 2) gc = Mathf.Repeat(T * 6f, 1f) < 0.5f ? new Color(1f, 0.3f, 0.3f, 0.85f) : new Color(1f, 0.85f, 0.25f, 0.85f);
                    if (gc.a > 0f) SlotOutline(R(WarArt.Win[i]), gc, 4f * Mathf.Max(1f, sc));
                }

                // ---- 위 화면: 전투 충전 + 결과 ----
                Rect scr = R(WarArt.Screen);
                GUI.Label(new Rect(scr.x, scr.y + scr.height * 0.06f, scr.width, scr.height * 0.26f), L.T("전투 슬롯"), St(sTitle, size: Mathf.RoundToInt(24 * sc), align: TextAnchor.MiddleCenter, col: DB.Hex(0xff8a7a)));
                float pip = 30f * sc, gap = 14f * sc, px = scr.center.x - (WarCfg.MaxCharges * pip + (WarCfg.MaxCharges - 1) * gap) / 2f, py = scr.y + scr.height * 0.36f;
                for (int c = 0; c < WarCfg.MaxCharges; c++)
                {
                    Rect pr = new Rect(px + c * (pip + gap), py, pip, pip);
                    Fill(pr, new Color(0.2f, 0.22f, 0.3f, 1f), pip / 2f);
                    float f = c < me.warCh ? 1f : c == me.warCh ? Mathf.Clamp01(me.warAcc / me.WarChargeTime) : 0f;
                    if (f >= 1f) { Fill(new Rect(pr.x - 4, pr.y - 4, pr.width + 8, pr.height + 8), new Color(1f, 0.3f, 0.2f, 0.25f), pip); Fill(pr, DB.Hex(0xff4a3a), pip / 2f); Fill(new Rect(pr.x + pip * 0.22f, pr.y + pip * 0.15f, pip * 0.3f, pip * 0.25f), new Color(1f, 1f, 1f, 0.7f), pip * 0.12f); }
                    else if (f > 0f) Fill(new Rect(pr.x, pr.yMax - pip * f, pip, pip * f), new Color(1f, 0.35f, 0.25f, 0.55f), pip * 0.3f);
                }
                string line; Color lc = DB.Hex(0xe8ecff);
                if (reach) { line = WarName(warRes[0]) + " " + L.T("찬스!"); lc = Mathf.Repeat(T * 5f, 1f) < 0.5f ? DB.Hex(0xff5a4a) : DB.Hex(0xffd23c); }
                else if (warSpin) line = "· · ·";
                else if (!string.IsNullOrEmpty(warMsg) && since < 6f) { line = warMsg; if (won) lc = DB.Hex(0xffd23c); }
                else if (me.warCh < WarCfg.MaxCharges) line = L.T("다음 충전까지 ") + Mathf.CeilToInt(me.WarChargeTime - me.warAcc) + L.T("초");
                else line = L.T("충전 가득! 돌려요");
                GUI.Label(new Rect(scr.x + 10, scr.y + scr.height * 0.68f, scr.width - 20, scr.height * 0.28f), line, St(sLabel, size: Mathf.RoundToInt(19 * sc), align: TextAnchor.MiddleCenter, wrap: false, col: lc, clip: TextClipping.Clip));

                // 큰 글씨 (릴 창 위)
                Vector2 tagP = new Vector2(reelC.x, w0.y - 16 * sc);
                if (reach) DrawSlotTag(tagP, WarName(warRes[0]) + " " + L.T("찬스!"), Mathf.Repeat(T * 5f, 1f) < 0.5f ? DB.Hex(0xff4a4a) : DB.Hex(0xffd23c), (1f + 0.08f * Mathf.Sin(T * 12f)) * Mathf.Max(0.8f, sc));
                else if (near) DrawSlotTag(tagP, L.T("아깝다!"), DB.Hex(0x9ab0ff), (1f + Mathf.Max(0f, 0.3f - since) * 2f) * Mathf.Max(0.8f, sc));
                else if (won) DrawSlotTag(tagP, WarName(warWin) + "!", WarCol(warWin) == DB.Hex(0xf4f0ff) ? DB.Hex(0xffd23c) : WarCol(warWin), (1.15f + 0.08f * Mathf.Sin(T * 10f) + Mathf.Max(0f, 0.4f - since) * 3f) * Mathf.Max(0.8f, sc));
            }

            // ---- 빨간 발사 버튼 = 돌리기 ----
            Vector2 bc = P(WarArt.Button);
            float br = WarArt.ButtonR * sc;
            Rect bRect = new Rect(bc.x - br, bc.y - br * 0.8f, br * 2f, br * 1.6f);
            bool hover = bRect.Contains(Event.current.mousePosition);
            if (rep)
            {
                float pk = T - warLeverT;
                if (pk >= 0f && pk < 0.18f) Fill(new Rect(bc.x - br * 0.8f, bc.y - br * 0.5f, br * 1.6f, br * 0.9f), new Color(0.2f, 0f, 0f, 0.35f), br * 0.5f);
                else if (hover && !warSpin) Fill(new Rect(bc.x - br * 0.9f, bc.y - br * 0.6f, br * 1.8f, br * 1.05f), new Color(1f, 0.9f, 0.6f, 0.25f), br * 0.5f);
                string hint = warSpin ? (reach ? "" : L.T("빨리 멈추기 (") + Keys.Name("spin") + ")") : me.warCh > 0 ? L.T("돌리기 (") + Keys.Name("spin") + ")" : L.T("충전 중…");
                GUI.Label(new Rect(bc.x - 160 * sc, bc.y + 90 * sc, 320 * sc, 30 * sc), hint, St(sLabel, size: Mathf.RoundToInt(18 * sc), align: TextAnchor.MiddleCenter, col: DB.Hex(0xffe9b0)));
            }
            if (GUI.Button(bRect, GUIContent.none, GUIStyle.none)) DoWarSpin();

            // ---- 왼쪽 판: 당첨표 / 오른쪽 판: 가진 미사일 쏘기 ----
            if (rep && showPay) DrawWarPayPanel(new Rect(o.x - sh.x - lw - 24f, VH / 2f - 200f, lw, 330f));
            float rx = Mathf.Min(VW - side - 16f, o.x - sh.x + w + lever + 20f);
            Rect fr = new Rect(rx, VH / 2f - 250f, side, 500f);
            if (rep) SlotSideBox(fr);
            GUILayout.BeginArea(new Rect(fr.x + 16, fr.y + 12, fr.width - 32, fr.height - 20));
            GUILayout.Label("<b>" + L.T("가진 미사일") + "</b>  " + L.T("보통 ") + me.missiles + " · " + L.T("지정 ") + me.tMissiles + " · " + L.T("큰 ") + me.bigMissiles + (me.shield ? "  <color=#7ad8ff>" + L.T("방어막 켜짐") + "</color>" : ""), sLabel);
            GUILayout.Space(6);
            DrawLaunchFire(false);
            GUILayout.EndArea();

            // 닫기
            if (!warSpin && GUI.Button(new Rect(VW - 64, 18, 46, 46), "×", St(sBig, align: TextAnchor.MiddleCenter))) ClosePanel();
        }

        // 그림 속 초록 창 자리에 그리는 릴
        void DrawWarReel(int i, Rect inner, bool won, bool reach)
        {
            Fill(inner, DB.Hex(0xe9eef6));
            GUI.BeginGroup(inner);
            float w = inner.width, h = inner.height, cy = h / 2f, cell = h * 0.42f;
            bool stopped = !warSpin || warT >= warStopT[i];
            if (won || (reach && i < 2)) Fill(new Rect(4, cy - cell * 0.5f, w - 8, cell), new Color(1f, 0.8f, 0.25f, won ? 0.35f + 0.25f * Mathf.Sin(T * 10f) : 0.3f), 12f);
            float pos = warPos[i];
            float vel = stopped ? 0f : warDist[i] * 3f / warStopT[i] * Mathf.Pow(1f - Mathf.Clamp01(warT / warStopT[i]), 2f);
            float blur = Mathf.Clamp01((vel - 5f) / 14f);
            int k0 = Mathf.FloorToInt(pos) - 2;
            Color old = GUI.color;
            for (int k = k0; k <= k0 + 5; k++)
            {
                float y = cy - (k - pos) * cell; // 띠가 아래로 흐름
                float off = (y - cy) / (h / 2f);
                if (Mathf.Abs(off) > 1.4f) continue;
                float scl = 1f - 0.22f * off * off, a = 1f - 0.45f * Mathf.Abs(off);
                string s = WarSym(i, k);
                Texture2D tex; warSymTex.TryGetValue(s, out tex);
                float sz = Mathf.Min(w * 0.88f, cell * 0.98f) * scl;
                if (blur > 0.01f)
                    for (int g = 1; g <= 2; g++)
                    {
                        GUI.color = new Color(1f, 1f, 1f, a * 0.28f * blur / g);
                        GUI.DrawTexture(new Rect(w / 2f - sz / 2f, y - sz / 2f - g * vel * 0.011f * cell, sz, sz), tex, ScaleMode.ScaleToFit, true);
                    }
                GUI.color = new Color(1f, 1f, 1f, a * (1f - blur * 0.5f));
                GUI.DrawTexture(new Rect(w / 2f - sz / 2f, y - sz / 2f, sz, sz), tex, ScaleMode.ScaleToFit, true);
            }
            GUI.color = old;
            // 위아래 그늘 (둥근 릴 느낌)
            for (int b = 0; b < 6; b++) { float al = 0.32f * (6 - b) / 6f; Fill(new Rect(0, b * h * 0.04f, w, h * 0.04f), new Color(0.05f, 0.06f, 0.12f, al)); Fill(new Rect(0, h - (b + 1) * h * 0.04f, w, h * 0.04f), new Color(0.05f, 0.06f, 0.12f, al)); }
            GUI.EndGroup();
        }

        void DrawWarBulbs(System.Func<Vector2, Vector2> P, float sc, bool won, bool reach)
        {
            int n = WarArt.Bulbs.Length;
            float rr = 11f * sc;
            for (int j = 0; j < n; j++)
            {
                Vector2 p = P(WarArt.Bulbs[j]);
                bool on; Color c = DB.Hex(0xff5a4a);
                if (won) { on = true; c = Color.Lerp(WarCol(warWin), DB.Hex(0xffd23c), 0.5f + 0.5f * Mathf.Sin(T * 8f + j)); }
                else if (reach) { on = ((int)(T * 10f) + j) % 2 == 0; c = j % 2 == 0 ? DB.Hex(0xff3a2a) : DB.Hex(0xffd23c); }
                else if (warSpin) on = (j + (int)(T * 16f)) % 3 == 0;
                else on = (j + (int)(T * 3f)) % 5 == 0;
                if (!on) continue; // 꺼진 건 그림 그대로
                Fill(new Rect(p.x - rr * 2f, p.y - rr * 2f, rr * 4f, rr * 4f), new Color(c.r, c.g, c.b, 0.25f), rr * 2f);
                Fill(new Rect(p.x - rr, p.y - rr, rr * 2f, rr * 2f), new Color(c.r, c.g, c.b, 0.8f), rr);
                Fill(new Rect(p.x - rr * 0.45f, p.y - rr * 0.55f, rr * 0.7f, rr * 0.6f), new Color(1f, 1f, 1f, 0.8f), rr * 0.3f);
            }
        }

        // 레버: 받침 원판을 기계 오른쪽 통에 붙이고, 손잡이+막대는 아래로 당겨졌다 돌아옴
        void DrawWarLever(Vector2 drum, float sc, bool rep)
        {
            if (warTexRod == null || warTexBase == null) return;
            float ls = sc * 0.46f;
            Rect baseR = new Rect(drum.x - WarArt.BaseDisk.x * ls, drum.y - WarArt.BaseDisk.y * ls, warTexBase.width * ls, warTexBase.height * ls);
            Vector2 anchor = new Vector2(baseR.x + WarArt.RodPivot.x * ls, baseR.y);
            float pk = T - warLeverT, th = 0f;
            if (pk >= 0f && pk < 0.2f) th = Mathf.SmoothStep(0f, 150f, pk / 0.2f);
            else if (pk >= 0.2f && pk < 0.3f) th = 150f;
            else if (pk >= 0.3f && pk < 0.85f) th = 150f * (1f - SlBackEase((pk - 0.3f) / 0.55f));
            float c = Mathf.Cos(th * Mathf.Deg2Rad);
            float rw = warTexRod.width * ls, rl = warTexRod.height * ls, len = Mathf.Abs(rl * c);
            Rect rodR = c >= 0f ? new Rect(anchor.x - WarArt.RodPivot.x * ls, anchor.y - len, rw, len) : new Rect(anchor.x - WarArt.RodPivot.x * ls, anchor.y, rw, len);
            if (rep)
            {
                if (len > 1f)
                {
                    if (c >= 0f) GUI.DrawTexture(rodR, warTexRod, ScaleMode.StretchToFill, true);
                    else GUI.DrawTextureWithTexCoords(rodR, warTexRod, new Rect(0f, 1f, 1f, -1f));
                }
                GUI.DrawTexture(baseR, warTexBase, ScaleMode.StretchToFill, true);
            }
            Rect knob = c >= 0f ? new Rect(rodR.x, rodR.y, rw, Mathf.Max(30f, len * 0.35f)) : new Rect(rodR.x, rodR.yMax - Mathf.Max(30f, len * 0.35f), rw, Mathf.Max(30f, len * 0.35f));
            if (rep && !warSpin && knob.Contains(Event.current.mousePosition)) Fill(new Rect(knob.x + rw * 0.2f, knob.y, rw * 0.8f, knob.height), new Color(1f, 0.9f, 0.6f, 0.2f), rw * 0.4f);
            if (GUI.Button(knob, GUIContent.none, GUIStyle.none) && !warSpin) DoWarSpin();
        }

        // 왼쪽: 무엇이 나오나
        void DrawWarPayPanel(Rect r)
        {
            SlotSideBox(r);
            GUI.Label(new Rect(r.x, r.y + 10, r.width, 28), L.T("3개 맞으면"), St(sTitle, size: 22, align: TextAnchor.MiddleCenter, col: DB.Hex(0xff8a7a)));
            float y = r.y + 50;
            float mu = WarCfg.Mul(me); float[] pc = { WarCfg.PMissile * mu, WarCfg.PTarget * mu, WarCfg.PBig * mu, WarCfg.PShield * mu };
            for (int i = 0; i < 4; i++)
            {
                string k = WarCfg.Syms[i];
                Texture2D t; warSymTex.TryGetValue(k, out t);
                for (int q = 0; q < 3; q++) GUI.DrawTexture(new Rect(r.x + 12 + q * 26, y, 30, 30), t, ScaleMode.ScaleToFit, true);
                bool mine = !warSpin && warWin == k && T - warDoneT < 3f;
                GUI.Label(new Rect(r.x + 98, y - 4, r.width - 108, 20), WarName(k), St(sLabel, size: 15, align: TextAnchor.MiddleRight, col: mine ? DB.Hex(0xffd23c) : Color.white));
                GUI.Label(new Rect(r.x + 98, y + 14, r.width - 108, 18), WarPct(pc[i]), St(sSmall, size: 13, align: TextAnchor.MiddleRight));
                y += 52f;
            }
            GUI.Label(new Rect(r.x + 12, r.yMax - 64, r.width - 24, 58), L.T("꽝 ") + WarCfg.PityAt + L.T("번 연속이면 다음은 무조건 당첨 (지금 ") + me.warDry + L.T("번). 슬롯 행운 강화도 먹혀요"), St(sSmall, size: 13, align: TextAnchor.MiddleCenter, wrap: true, col: DB.Hex(0xc8c8e8)));
        }
    }
}
