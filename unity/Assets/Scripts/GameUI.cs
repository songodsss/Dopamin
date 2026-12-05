using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    public enum PanelType { None, Slot, Merchant, Gacha, Launch, Lounge, RoundEnd }

    // 화면 UI 전부 (IMGUI: 씬 설정 없이 코드만으로 그려짐)
    public partial class Game
    {
        public PanelType panel = PanelType.None;
        public bool panelOpen { get { return panel != PanelType.None; } }
        int panelOpenedFrame;

        // 슬롯
        string[] reelShown = { "cu", "ag", "au" };
        string[] slotRes;
        bool slotSpinning;
        float slotT;
        int reelsStopped;
        string slotMsg = "";
        bool[] reelWin = new bool[3];
        float[] reelPop = { -9f, -9f, -9f }; // 릴 멈출 때 통 튀는 연출
        // 가챠
        bool gachaSpin; float gachaT; string gachaMsg = ""; string gachaId;
        // 라운지
        int loungeTab, betAmt = 100;
        bool loungeBusy; float loungeT; string loungeMsg = "";
        int rouN = -1; string rouPick; int[] dice = { 3, 4 }; string dicePick;

        public void OpenPanel(PanelType t, bool force = false)
        {
            if (!force && me != null && me.stun > 0f) return;
            panel = t;
            panelOpenedFrame = Time.frameCount;
            if (t == PanelType.Slot) { slotMsg = ""; reelWin = new bool[3]; }
            if (t == PanelType.Gacha) gachaMsg = "";
            if (t == PanelType.Lounge) loungeMsg = "";
            Sfx.Tick();
        }

        public void ClosePanel(bool force = false)
        {
            if (!force && (slotSpinning || gachaSpin || loungeBusy || resSpin || vehSpin)) return;
            if (force) { slotSpinning = false; gachaSpin = false; loungeBusy = false; resSpin = false; vehSpin = false; }
            if (!force && panel == PanelType.RoundEnd) return;
            panel = PanelType.None;
        }

        void UpdatePanels(float dt)
        {
            if (fadeT > 0f) fadeT -= dt;
            for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i].t -= dt; if (toasts[i].t <= 0f) toasts.RemoveAt(i); }
            if (!started) return;

            if (panelOpen && Time.frameCount != panelOpenedFrame)
            {
                if ((Input.GetKeyDown(KeyCode.Escape) && !Keys.Capturing) || (Keys.Down("interact") && panel != PanelType.Lounge)) ClosePanel();
                else if (panel == PanelType.Slot && Keys.Down("spin")) DoSpin();
            }

            // 슬롯 애니메이션
            if (slotSpinning)
            {
                slotT += dt * SpinSpeed(); // 드릴 들고 있으면 2배
                int tick = (int)(slotT / 0.07f);
                for (int i = reelsStopped; i < 3; i++) reelShown[i] = DB.SlotSyms[(tick + i * 2) % DB.SlotSyms.Length];
                if (Mathf.FloorToInt((slotT - dt) / 0.07f) != tick) Sfx.Tick();
                // 앞의 두 개가 같으면 마지막 릴을 질질 끌어서 두근두근
                bool tease = reelsStopped == 2 && slotRes[0] == slotRes[1];
                float stopAt = 0.6f + reelsStopped * 0.35f + (tease ? 1.0f : 0f);
                if (tease && Mathf.FloorToInt((slotT - dt) / 0.07f) != tick) Snd.Tone(600f + (slotT - 1.3f) * 700f, 0.04f, 1, 0.2f);
                if (slotT >= stopAt)
                {
                    reelShown[reelsStopped] = slotRes[reelsStopped];
                    reelPop[reelsStopped] = T;
                    Snd.ReelStop(reelsStopped);
                    reelsStopped++;
                    if (reelsStopped == 3) FinishSpin();
                }
            }
            UpdateResearcherPanel(dt);
            UpdateVehiclePanel(dt);
            if (gachaSpin)
            {
                gachaT += dt;
                if (Mathf.FloorToInt((gachaT - dt) / 0.09f) != Mathf.FloorToInt(gachaT / 0.09f)) Sfx.Tick();
                if (gachaT >= 1.4f) FinishGacha();
            }
            if (loungeBusy)
            {
                loungeT += dt;
                if (Mathf.FloorToInt((loungeT - dt) / 0.08f) != Mathf.FloorToInt(loungeT / 0.08f))
                {
                    Sfx.Tick();
                    if (loungeTab == 0) rouN = U.RI(0, 24); else { dice[0] = U.RI(1, 6); dice[1] = U.RI(1, 6); }
                }
                if (loungeTab == 0 && loungeT >= 2.2f) FinishRoulette();
                if (loungeTab == 1 && loungeT >= 1.0f) FinishDice();
            }
        }

        // ---------- 슬롯 ----------
        void DoSpin()
        {
            if (slotSpinning) return;
            if (me.charges < 1) { slotMsg = "드릴 충전 중… " + Mathf.CeilToInt(me.chTime - me.chAcc) + "초"; Sfx.Bad(); return; }
            me.charges--;
            slotSpinning = true; slotT = 0f; reelsStopped = 0; slotMsg = ""; reelWin = new bool[3];
            slotRes = new string[3];
            for (int i = 0; i < 3; i++) slotRes[i] = U.WPick(me.slotW);
        }

        void FinishSpin()
        {
            slotSpinning = false;
            int max;
            var win = SlotPayout(slotRes, out max);
            if (me.Is("rock") && U.Chance(0.15f)) win["rare"] = 1;
            int lost = 0;
            var parts = new List<string>();
            foreach (var kv in win)
            {
                int t = me.AddOre(kv.Key, kv.Value);
                lost += kv.Value - t;
                if (t > 0) parts.Add(DB.Ore(kv.Key).name + " " + t);
            }
            if (max >= 2)
            {
                for (int j = 0; j < 3; j++) { int c = 0; foreach (var r in slotRes) if (r == slotRes[j]) c++; reelWin[j] = c == max; }
            }
            string joined = string.Join(", ", parts);
            if (max == 3) { JackpotFX(slotRes[0]); slotMsg = "잭팟! " + joined; }
            else if (max == 2) { string pk = slotRes[0] == slotRes[1] || slotRes[0] == slotRes[2] ? slotRes[0] : slotRes[1]; PairFX(pk); slotMsg = "두 개 일치! " + joined; }
            else { Sfx.Bad(); slotMsg = "꽝… " + (joined.Length > 0 ? joined : "돌멩이"); }
            if (win.ContainsKey("rare")) slotMsg += " · 광맥 감각: 별빛석!";
            if (lost > 0) slotMsg += " (가방 꽉 차서 " + lost + "개 버림)";
        }

        // ---------- 가챠 ----------
        static readonly string[][] Gacha =
        {
            new[] { "gold", "황금 심볼", "18", "0" },
            new[] { "gem", "보석 심볼", "9", "1" },
            new[] { "drill", "드릴 부품", "15", "1" },
            new[] { "bag", "큰 가방", "14", "0" },
            new[] { "target", "타겟 심볼", "14", "0" },
            new[] { "scan", "유성 스캐너", "7", "1" },
            new[] { "coin", "코인 주머니", "23", "0" },
        };

        void DoGacha()
        {
            if (gachaSpin || me.coins < Cfg.GachaCost) return;
            me.coins -= Cfg.GachaCost;
            gachaSpin = true; gachaT = 0f; gachaMsg = "";
            var w = new Dictionary<string, float>();
            foreach (var g in Gacha)
            {
                float wt = float.Parse(g[2]);
                if (me.Is("star")) wt *= g[3] == "1" ? 1.9f : (g[0] == "coin" ? 0.5f : 1f);
                w[g[0]] = wt;
            }
            gachaId = U.WPick(w);
        }

        void FinishGacha()
        {
            gachaSpin = false;
            string d = "", name = "", rare = "0";
            foreach (var g in Gacha) if (g[0] == gachaId) { name = g[1]; rare = g[3]; }
            switch (gachaId)
            {
                case "gold": me.slotW["au"] += 8; me.slotW["cu"] = Mathf.Max(6, me.slotW["cu"] - 8); d = "슬롯에서 금이 더 잘 나와요"; break;
                case "gem": me.slotW["sap"] += 3; me.slotW["eme"] += 2; me.slotW["dia"] += 2; me.slotW["cu"] = Mathf.Max(6, me.slotW["cu"] - 7); d = "슬롯에서 보석이 더 잘 나와요"; break;
                case "drill": me.chTime *= 0.75f; me.maxCh += 1; me.charges++; d = "드릴 충전 빨라짐, 최대 +1"; break;
                case "bag": me.cap += 8; d = "가방 " + me.cap + "칸"; break;
                case "target": me.targets++; d = "미사일 지정 공격 1회"; break;
                case "scan":
                    if (me.scanner) { me.coins += 250; d = "이미 있어서 250코인으로 바꿈"; }
                    else { me.scanner = true; d = "유성 위치가 보여요"; }
                    break;
                case "coin": { int c = U.RI(15, 40) * 10; me.coins += c; d = "+" + c + "코인"; break; }
            }
            gachaMsg = (rare == "1" ? "★ " : "") + name + "! " + d;
            if (rare == "1") Sfx.Win(); else Sfx.Coin();
        }

        // ---------- 라운지 ----------
        static bool IsRed(int n) { return n != 0 && n % 2 == 1; }
        void DoRoulette(string pick)
        {
            int amt = Mathf.Min(betAmt, me.coins);
            if (amt <= 0 || loungeBusy) return;
            me.coins -= amt; loungeBusy = true; loungeT = 0f; rouPick = pick; loungeMsg = "";
            pendingBet = amt;
        }
        int pendingBet;
        void FinishRoulette()
        {
            loungeBusy = false;
            int n = U.RI(0, 24); rouN = n;
            string col = n == 0 ? "green" : (IsRed(n) ? "red" : "black");
            string nm = col == "green" ? "초록" : (col == "red" ? "빨강" : "검정");
            if (col == rouPick)
            {
                int w = pendingBet * (rouPick == "green" ? 20 : 2);
                me.coins += w; me.roundEarn += w - pendingBet; Sfx.Win();
                loungeMsg = n + " " + nm + "! +" + w + " 코인";
            }
            else { Sfx.Bad(); loungeMsg = n + " " + nm + "… -" + pendingBet; }
        }
        void DoDice(string pick)
        {
            int amt = Mathf.Min(betAmt, me.coins);
            if (amt <= 0 || loungeBusy) return;
            me.coins -= amt; loungeBusy = true; loungeT = 0f; dicePick = pick; loungeMsg = ""; pendingBet = amt;
        }
        void FinishDice()
        {
            loungeBusy = false;
            dice[0] = U.RI(1, 6); dice[1] = U.RI(1, 6);
            int s = dice[0] + dice[1];
            bool ok = (dicePick == "low" && s <= 6) || (dicePick == "high" && s >= 8) || (dicePick == "seven" && s == 7);
            if (ok)
            {
                int w = Mathf.RoundToInt(pendingBet * (dicePick == "seven" ? 5f : 2.2f));
                me.coins += w; me.roundEarn += w - pendingBet; Sfx.Win();
                loungeMsg = "합 " + s + "! +" + w + " 코인";
            }
            else { Sfx.Bad(); loungeMsg = "합 " + s + "… -" + pendingBet; }
        }

        // =====================================================================
        // 그리기
        // =====================================================================
        Font font;
        GUIStyle sLabel, sSmall, sBig, sTitle, sBtn, sBtnPri, sCenter, sHuge;
        Texture2D texBtn, texBtnHover, texPri, texPriHover;
        float uiScale = 1f;
        float VW { get { return Screen.width / uiScale; } }
        float VH { get { return Screen.height / uiScale; } }

        static readonly Color CPanel = new Color(0.12f, 0.10f, 0.24f, 0.93f);
        static readonly Color CEdge = new Color(0.29f, 0.25f, 0.53f, 1f);
        static readonly Color CAccent = DB.Hex(0xffb347);
        static readonly Color CDim = DB.Hex(0xb7aedb);
        static readonly Color CGood = DB.Hex(0x7dffa8);
        static readonly Color CBad = DB.Hex(0xff6b7a);
        static readonly Color CO2 = DB.Hex(0x6fd6ff);

        static Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
        static string Hx(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        void InitStyles()
        {
            if (sLabel != null) return;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleGothic", "Noto Sans CJK KR", "NanumGothic", "Arial" }, 16);
            texBtn = Tex(DB.Hex(0x2a2350)); texBtnHover = Tex(DB.Hex(0x3a3070)); texPri = Tex(CAccent); texPriHover = Tex(DB.Hex(0xffc670));
            sLabel = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16, richText = true, wordWrap = true };
            sLabel.normal.textColor = Color.white;
            sSmall = new GUIStyle(sLabel) { fontSize = 13 };
            sSmall.normal.textColor = CDim;
            sBig = new GUIStyle(sLabel) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false };
            sTitle = new GUIStyle(sLabel) { fontSize = 30, fontStyle = FontStyle.Bold, wordWrap = false };
            sHuge = new GUIStyle(sTitle) { fontSize = 60, alignment = TextAnchor.MiddleCenter };
            sCenter = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold };
            sBtn = new GUIStyle(GUI.skin.button) { font = font, fontSize = 16, fontStyle = FontStyle.Bold, richText = true, padding = new RectOffset(14, 14, 8, 8), margin = new RectOffset(4, 4, 4, 4) };
            sBtn.normal.background = texBtn; sBtn.hover.background = texBtnHover; sBtn.active.background = texPri;
            sBtn.normal.textColor = sBtn.hover.textColor = Color.white; sBtn.active.textColor = DB.Hex(0x2a1700);
            sBtnPri = new GUIStyle(sBtn);
            sBtnPri.normal.background = texPri; sBtnPri.hover.background = texPriHover;
            sBtnPri.normal.textColor = sBtnPri.hover.textColor = DB.Hex(0x2a1700);
        }

        static void Fill(Rect r, Color c, float radius = 0f)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }
        static void Box(Rect r)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, CEdge, 0f, 14f);
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, CPanel, 0f, 13f);
        }
        void Bar(Rect r, float v, Color c)
        {
            Fill(r, new Color(0, 0, 0, 0.45f), r.height / 2f);
            if (v > 0.01f) Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), c, r.height / 2f);
        }
        bool Btn(string text, bool enabled = true, bool pri = false, params GUILayoutOption[] opts)
        {
            bool old = GUI.enabled;
            GUI.enabled = old && enabled;
            bool r = GUILayout.Button(text, pri ? sBtnPri : sBtn, opts);
            GUI.enabled = old;
            if (r) Sfx.Tick();
            return r;
        }

        void OnGUI()
        {
            InitStyles();
            uiScale = Mathf.Clamp(Screen.height / 900f, 0.7f, 2.2f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            if (!started) { if (atHome) DrawHome(); else DrawStart(); if (keyMenuOpen) DrawKeySettings(); return; }
            DrawLabels();
            DrawHUD();
            DrawResearcherHUD();
            if (!panelOpen && !bigMap) DrawHotbar();
            if (bagOpen && !panelOpen && !bigMap) DrawBag();
            DrawMinimap();
            if (me.room == null) DrawEdgeMarkers();
            if (bigMap && !panelOpen) DrawBigMap();
            if (panelOpen) DrawPanel();
            if (me.dead && !panelOpen && !gameOver) DrawSpectate();
            if (menuOpen && !panelOpen && !keyMenuOpen) DrawPauseMenu();
            DrawJuiceOverlay();
            if (keyMenuOpen) DrawKeySettings();
            if (fadeT > 0f)
            {
                Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, Mathf.Clamp01(fadeT / 0.5f)));
                GUI.Label(new Rect(0, VH / 2 - 30, VW, 60), fadeText, sCenter);
            }
        }

        // ---------- 시작 화면 ----------
        void DrawStart()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.08f, 0.07f, 0.16f, 0.55f));
            float w = Mathf.Min(780f, VW - 32f), x = (VW - w) / 2f;
            GUILayout.BeginArea(new Rect(x, 40, w, VH - 60));
            GUILayout.Label("도파민게임", sHuge, GUILayout.Height(80));
            GUILayout.Label("<color=" + Hx(CDim) + ">Unity 프로토타입 · 슬롯은 운, 승부는 말빨</color>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(10);
            GUILayout.Label("이번 판 종족 후보 2개. 하나 골라요.", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            foreach (var id in pickIds)
            {
                var r = DB.Race(id);
                GUILayout.BeginVertical(GUILayout.Width(w / 2f - 8f));
                Rect rr = GUILayoutUtility.GetRect(w / 2f - 8f, 130f);
                Box(rr);
                Fill(new Rect(rr.x + 16, rr.y + 20, 22, 22), r.col, 11f);
                GUI.Label(new Rect(rr.x + 48, rr.y + 12, rr.width - 60, 40), r.name, sTitle);
                GUI.Label(new Rect(rr.x + 16, rr.y + 56, rr.width - 32, 70), "<b>" + r.abil + "</b>: " + r.desc, sLabel);
                if (GUI.Button(rr, GUIContent.none, GUIStyle.none)) { StartGame(id); GUILayout.EndVertical(); GUILayout.EndHorizontal(); GUILayout.EndArea(); return; }
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn(rerolled ? "다시 뽑기 다 씀" : "다시 뽑기 (1회)", !rerolled, false, GUILayout.Width(200))) Reroll();
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            GUILayout.Label("봇 수", sLabel, GUILayout.Width(50));
            for (int n = 1; n <= 5; n++) if (Btn(n.ToString(), true, botCount == n, GUILayout.Width(48))) botCount = n;
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(14);
            GUILayout.Label("광산 슬롯으로 광석 캐기 → 상인에게 팔기(시세 변동) → 코인으로 가챠·미사일·도박.\n산소는 계속 닳고 내 기지에서 충전. 다 떨어지면 기지로 텔레포트 + " + (int)Cfg.O2Penalty + "초 못 움직임.\n유성이 떨어지면 먼저 줍는 사람이 임자. 미사일로 상대 기지를 전부 부수면 승리 (시간제한 없음).", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(8);
            GUILayout.Label("<color=" + Hx(CDim) + ">" + Controls + "</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(10);
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn("← 홈으로", true, false, GUILayout.Width(160))) atHome = true;
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // ---------- HUD ----------
        void DrawHUD()
        {
            // 내 정보
            Rect r = new Rect(14, 14, 250, 200);
            Box(r);
            float y = r.y + 10;
            GUI.Label(new Rect(r.x + 14, y, 200, 30), me.coins + " 코인", sBig);
            GUI.Label(new Rect(r.x + 140, y + 4, 100, 24), "<color=" + Hx(me.race.col) + ">" + me.race.name + "</color>", new GUIStyle(sLabel) { alignment = TextAnchor.UpperRight }); y += 34;
            string o2t = me.stun > 0f && me.stun < 50f ? "패널티 " + Mathf.CeilToInt(me.stun) + "초" : Mathf.RoundToInt(me.o2).ToString();
            GUI.Label(new Rect(r.x + 14, y, 100, 20), "산소", sSmall);
            GUI.Label(new Rect(r.x + 100, y, 136, 20), o2t, new GUIStyle(sSmall) { alignment = TextAnchor.UpperRight }); y += 18;
            bool low = me.o2 < 25f && Mathf.Repeat(T, 0.8f) < 0.4f;
            Bar(new Rect(r.x + 14, y, 222, 10), me.o2 / 100f, me.o2 < 25f ? (low ? CBad : CBad * 0.6f) : CO2); y += 16;
            GUI.Label(new Rect(r.x + 14, y, 100, 20), "가방", sSmall);
            GUI.Label(new Rect(r.x + 100, y, 136, 20), me.BagCount() + "/" + me.cap, new GUIStyle(sSmall) { alignment = TextAnchor.UpperRight }); y += 18;
            var parts = new List<string>();
            foreach (var o in DB.Ores) if (me.Get(o.id) > 0) parts.Add("<color=" + Hx(o.col) + ">◆</color>" + o.name + " " + me.Get(o.id));
            GUI.Label(new Rect(r.x + 14, y, 222, 44), parts.Count > 0 ? string.Join(" · ", parts) : "비어 있음", new GUIStyle(sSmall) { richText = true }); y += 44;
            GUI.Label(new Rect(r.x + 14, y, 100, 20), "드릴 충전", sSmall);
            GUI.Label(new Rect(r.x + 100, y, 136, 20), me.charges + "/" + me.maxCh + (me.charges < me.maxCh ? " (" + Mathf.CeilToInt(me.chTime - me.chAcc) + "초)" : ""), new GUIStyle(sSmall) { alignment = TextAnchor.UpperRight }); y += 18;
            var items = new List<string>();
            if (me.scanner) items.Add("스캐너");
            if (me.targets > 0) items.Add("타겟 심볼 ×" + me.targets);
            GUI.Label(new Rect(r.x + 14, y, 222, 20), "<color=" + Hx(CAccent) + ">" + string.Join(" · ", items) + "</color>", sSmall);

            // 남은 기지 + 지난 시간 (시간제한 없음)
            Rect rr = new Rect(VW / 2 - 90, 14, 180, 64);
            Box(rr);
            GUI.Label(new Rect(rr.x, rr.y + 6, rr.width, 20), "남은 기지 " + Alive().Count + "/" + players.Count, new GUIStyle(sLabel) { alignment = TextAnchor.UpperCenter });
            GUI.Label(new Rect(rr.x, rr.y + 26, rr.width, 34), Mathf.FloorToInt(gameT / 60) + ":" + Mathf.FloorToInt(gameT % 60).ToString("00"), new GUIStyle(sBig) { alignment = TextAnchor.UpperCenter, fontSize = 26 });
            int mul = Cfg.Dmg(gameT) / Cfg.MissileDmg;
            string heat = mul > 1 ? "<color=" + Hx(CBad) + "><b>미사일 피해 ×" + mul + "</b></color>" + (mul == 2 ? " · 25분부터 ×3" : "") : "15분부터 미사일 피해 ×2";
            GUI.Label(new Rect(VW / 2 - 200, rr.yMax + 4, 400, 20), heat, new GUIStyle(sSmall) { alignment = TextAnchor.UpperCenter, richText = true });

            // 기지 체력판
            var list = new List<Miner>(players);
            list.Sort((a, b) => a.dead != b.dead ? (a.dead ? 1 : -1) : b.baseHP != a.baseHP ? b.baseHP.CompareTo(a.baseHP) : b.coins.CompareTo(a.coins));
            Rect br = new Rect(VW - 284, 14, 270, 30 + list.Count * 40);
            Box(br);
            float by = br.y + 10;
            foreach (var p in list)
            {
                Fill(new Rect(br.x + 14, by + 4, 12, 12), p.race.col, 6f);
                GUI.Label(new Rect(br.x + 34, by, 170, 22), p.name + (p.isBot ? "" : " ★") + " <size=12><color=" + Hx(CDim) + ">" + p.race.abil + "</color></size>", sLabel);
                GUI.Label(new Rect(br.x + 150, by, 106, 22), p.dead ? "<color=" + Hx(CBad) + ">탈락</color>" : "<b>" + p.baseHP + "</b>", new GUIStyle(sLabel) { alignment = TextAnchor.UpperRight });
                Bar(new Rect(br.x + 34, by + 25, 222, 4), p.baseHP / (float)Cfg.BaseHP, p.baseHP < Cfg.BaseHP * 0.4f ? CBad : CGood);
                by += 40;
            }
            GUI.Label(new Rect(br.x + 14, by - 4, 250, 20), "숫자·막대 = 기지 체력 (0이면 탈락)", sSmall);

            // 상호작용 안내
            string prompt = null;
            if (me.stun > 0f && me.stun < 50f) prompt = "산소 바닥 패널티… " + Mathf.CeilToInt(me.stun) + "초";
            else if (nearInter != null && !panelOpen) prompt = "<color=" + Hx(CAccent) + "><b>[E]</b></color> " + nearInter.text();
            if (prompt != null)
            {
                Vector2 sz = sCenter.CalcSize(new GUIContent(prompt));
                Rect pr = new Rect(VW / 2 - sz.x / 2 - 20, VH - 200, sz.x + 40, 44);
                Box(pr);
                GUI.Label(pr, prompt, sCenter);
            }

            // 토스트
            float ty = 90;
            foreach (var t in toasts)
            {
                var st = new GUIStyle(sCenter) { fontSize = 17 };
                Vector2 sz = st.CalcSize(new GUIContent(t.text));
                Rect tr = new Rect(VW / 2 - sz.x / 2 - 18, ty, sz.x + 36, 32);
                Color edge = t.kind == 1 ? CBad : (t.kind == 2 ? CAccent : CEdge);
                float a = Mathf.Clamp01(t.t / 0.4f);
                Fill(tr, new Color(edge.r, edge.g, edge.b, a), 16f);
                Fill(new Rect(tr.x + 1, tr.y + 1, tr.width - 2, tr.height - 2), new Color(0.08f, 0.07f, 0.16f, 0.92f * a), 15f);
                Color old = GUI.color; GUI.color = new Color(1, 1, 1, a);
                GUI.Label(tr, t.text, st);
                GUI.color = old;
                ty += 38;
            }

            GUI.Label(new Rect(14, VH - 30, 900, 22), Controls, sSmall);
        }

        void DrawLabels()
        {
            foreach (var L in labels)
            {
                Vector3 wp = L.pos();
                float d = Vector3.Distance(cam.transform.position, wp);
                if (d > L.maxD) continue;
                Vector3 sp = cam.WorldToScreenPoint(wp);
                if (sp.z <= 0f) continue;
                float x = sp.x / uiScale, y = (Screen.height - sp.y) / uiScale;
                string text = L.text();
                if (text == null) continue;
                var st = new GUIStyle(sLabel) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold };
                Vector2 sz = st.CalcSize(new GUIContent(text));
                float h = L.hp != null ? 30f : 24f;
                Rect r = new Rect(x - sz.x / 2 - 10, y - h, sz.x + 20, h);
                float a = d > L.maxD * 0.7f ? 0.6f : 1f;
                Fill(r, L.me ? new Color(CAccent.r, CAccent.g, CAccent.b, a) : new Color(0.08f, 0.07f, 0.16f, 0.8f * a), 12f);
                if (L.me) st.normal.textColor = DB.Hex(0x2a1700);
                GUI.Label(new Rect(r.x, r.y + 1, r.width, 22), text, st);
                if (L.hp != null)
                {
                    float hp = L.hp();
                    Bar(new Rect(r.x + 8, r.y + 22, r.width - 16, 4), hp / 100f, hp < 40 ? CBad : CGood);
                }
            }
        }

        void DrawMinimap()
        {
            float S = 180f;
            Rect r = new Rect(VW - S - 14, VH - S - 14, S, S);
            if (bigMap) return;
            GUI.Label(new Rect(r.x, r.y - 22, S, 20), "M 큰 지도", new GUIStyle(sSmall) { alignment = TextAnchor.LowerCenter });
            Fill(r, CEdge, S / 2);
            Fill(new Rect(r.x + 2, r.y + 2, S - 4, S - 4), DB.Hex(0x5a3040), S / 2 - 2);
            float c = S / 2, sc = (S / 2 - 8) / Cfg.WorldR;
            float vr = Cfg.VillageR * sc;
            Fill(new Rect(r.x + c - vr, r.y + c - vr, vr * 2, vr * 2), DB.Hex(0x8a5a5a), vr);
            System.Func<float, float, Vector2> P = (x, z) => new Vector2(r.x + c + x * sc, r.y + c - z * sc);
            System.Action<Vector2, float, Color> Dot = (p, rad, col) => Fill(new Rect(p.x - rad, p.y - rad, rad * 2, rad * 2), col, rad);
            foreach (var s in Sites) Dot(P(s.x, s.z), 3.5f, DB.Hex(0xffe0a8));
            foreach (var s in spots) Dot(P(s.x, s.z), 3.5f, s.cd > 0f ? new Color(1, 1, 1, 0.35f) : Color.white);
            if (me.SeesMeteor) foreach (var ck in chunks) Dot(P(ck.t.position.x, ck.t.position.z), ck.big ? 4f : 2.5f, DB.Hex(0xff5a2a));
            if (meteorIntel) { Vector2 mi = PeekMeteor(); Dot(P(mi.x, mi.y), 4.5f, DB.Hex(0xff8cf0)); }
            foreach (var p in players)
            {
                Vector2 bp = P(p.site.pos.x, p.site.pos.z);
                Fill(new Rect(bp.x - 4, bp.y - 4, 8, 8), p.race.col, 1f);
                if (p != me) { var pw = MapPos(p); Dot(P(pw.x, pw.z), 3.5f, p.race.col); }
            }
            Vector3 mw = MapPos(me);
            Vector2 mp = P(mw.x, mw.z);
            Dot(mp, 5f, DB.Hex(0x2a1700));
            Dot(mp, 4f, CAccent);
            // 바라보는 방향
            float yr = me.yaw * Mathf.Deg2Rad;
            Dot(mp + new Vector2(Mathf.Sin(yr), -Mathf.Cos(yr)) * 8f, 2f, Color.white);
        }

        void DrawEdgeMarkers()
        {
            if (me.SeesMeteor && chunks.Count > 0)
            {
                Chunk best = null; float bd = 1e9f;
                foreach (var c in chunks) { float d = Vector3.Distance(c.t.position, me.pos); if (d < bd) { bd = d; best = c; } }
                EdgeMarker(best.t.position, "운석 " + Mathf.RoundToInt(bd) + "m", DB.Hex(0xff6a3a), Color.white);
            }
            if (me.o2 < 30f && me.stun <= 0f)
                EdgeMarker(me.site.pos + Vector3.up * 4f, "산소! 기지 " + Mathf.RoundToInt(Vector3.Distance(me.pos, me.site.pos)) + "m", CO2, DB.Hex(0x05202c));
        }

        void EdgeMarker(Vector3 wp, string text, Color bg, Color fg)
        {
            Vector3 sp = cam.WorldToScreenPoint(wp);
            float x = sp.x / uiScale, y = (Screen.height - sp.y) / uiScale;
            if (sp.z < 0f) { x = VW - x; y = VH - 60f; }
            x = Mathf.Clamp(x, 300f, VW - 320f); y = Mathf.Clamp(y, 240f, VH - 180f);
            var st = new GUIStyle(sLabel) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold };
            st.normal.textColor = fg;
            Vector2 sz = st.CalcSize(new GUIContent(text));
            Rect r = new Rect(x - sz.x / 2 - 10, y - 12, sz.x + 20, 24);
            Fill(r, bg, 12f);
            GUI.Label(r, text, st);
        }

        // ---------- 패널 ----------
        void DrawPanel()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.35f));
            float w = Mathf.Min(660f, VW - 32f), h = Mathf.Min(panel == PanelType.Merchant ? 680f : panel == PanelType.Gacha ? 640f : 560f, VH - 40f);
            Rect r = new Rect((VW - w) / 2f, (VH - h) / 2f, w, h);
            Box(r);
            GUILayout.BeginArea(new Rect(r.x + 22, r.y + 16, r.width - 44, r.height - 28));
            switch (panel)
            {
                case PanelType.Slot: DrawSlot(); break;
                case PanelType.Merchant: DrawMerchant(); break;
                case PanelType.Gacha: DrawGacha(); break;
                case PanelType.Launch: DrawLaunch(); break;
                case PanelType.Lounge: DrawLounge(); break;
                case PanelType.RoundEnd: DrawRoundEnd(); break;
            }
            GUILayout.EndArea();
            if (panel != PanelType.RoundEnd && GUI.Button(new Rect(r.xMax - 44, r.y + 10, 32, 32), "×", new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter })) ClosePanel();
        }

        string CoinsLine() { return "<color=" + Hx(CAccent) + "><b>" + me.coins + " 코인</b></color>"; }

        void Header(string title, string sub)
        {
            GUILayout.Label(title, sTitle, GUILayout.Height(40));
            GUILayout.Label(sub, sSmall);
            GUILayout.Space(10);
        }

        void DrawSlot()
        {
            Header("광산 슬롯", "3개 같으면 대박(그 광석 9개), 2개 같으면 그 광석 2개, 다 다르면 꽝(돌멩이 2개). 드릴 충전 1개 소모." + (me.Is("rock") ? " <color=" + Hx(CAccent) + ">바위족: 가끔 별빛석 덤!</color>" : ""));
            Rect row = GUILayoutUtility.GetRect(10, 130);
            float rw = 120f, gap = 14f, sx = row.x + (row.width - (rw * 3 + gap * 2)) / 2f;
            for (int i = 0; i < 3; i++)
            {
                Rect rr = new Rect(sx + i * (rw + gap), row.y, rw, 124);
                Fill(rr, reelWin[i] ? CAccent : CEdge, 14f);
                Fill(new Rect(rr.x + 3, rr.y + 3, rr.width - 6, rr.height - 6), DB.Hex(0x0b0918), 12f);
                var o = DB.Ore(reelShown[i]);
                float jit = slotSpinning && i >= reelsStopped ? Mathf.Sin(T * 60f) * 4f : 0f;
                float pk = T - reelPop[i];
                if (pk >= 0f && pk < 0.3f) jit -= Mathf.Sin(pk / 0.3f * Mathf.PI) * 10f;
                if (reelWin[i] && !slotSpinning) jit += Mathf.Sin(T * 8f + i) * 3f;
                Vector2 piv = new Vector2(rr.center.x, rr.y + 48 + jit);
                Fill(new Rect(piv.x - 25, piv.y - 25, 50, 50), new Color(0, 0, 0, 0.5f), 16f);
                Fill(new Rect(piv.x - 22, piv.y - 22, 44, 44), o.col, 14f);
                Fill(new Rect(piv.x - 14, piv.y - 16, 12, 8), new Color(1, 1, 1, 0.55f), 4f);
                GUI.Label(new Rect(rr.x, rr.y + 82, rr.width, 30), o.name, sCenter);
            }
            GUILayout.Space(6);
            GUILayout.Label(slotMsg, sCenter, GUILayout.Height(34));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn("돌리기 (" + Keys.Name("spin") + ")", !slotSpinning, true, GUILayout.Width(170))) DoSpin();
            GUILayout.Label("  드릴 충전 <b>" + me.charges + "/" + me.maxCh + "</b>   가방 <b>" + me.BagCount() + "/" + me.cap + "</b>", sLabel, GUILayout.Width(260));
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(10);
            float tot = 0; foreach (var kv in me.slotW) tot += kv.Value;
            var ps = new List<string>();
            foreach (var k in DB.SlotSyms) ps.Add(DB.Ore(k).name + " " + Mathf.RoundToInt(me.slotW[k] / tot * 100f) + "%");
            GUILayout.Label("내 슬롯 확률: " + string.Join(" · ", ps) + " (연구소 부품 뽑기로 바꿀 수 있음)", sSmall);
        }

        void DrawMerchant()
        {
            bool isBot = me.Is("robot");
            Header("상인", "팔면 전량 지금 가격으로 받고, 그 뒤 판 만큼 시세가 서서히 떨어져요. 안 팔리면 천천히 회복. 다른 광부가 팔아도 떨어져요.  " + CoinsLine());
            GUILayout.BeginHorizontal();
            GUILayout.Label("광석", sSmall, GUILayout.Width(120)); GUILayout.Label("보유", sSmall, GUILayout.Width(50));
            GUILayout.Label("시세", sSmall, GUILayout.Width(60)); GUILayout.Label("최근 흐름", sSmall, GUILayout.Width(110));
            if (isBot) GUILayout.Label("예측", sSmall, GUILayout.Width(44));
            GUILayout.EndHorizontal();
            foreach (var o in DB.Ores)
            {
                var e = market.m[o.id];
                int n = me.Get(o.id), price = market.Price(o.id);
                GUILayout.BeginHorizontal(GUILayout.Height(38));
                GUILayout.Label("<color=" + Hx(o.col) + ">◆</color> " + o.name, sLabel, GUILayout.Width(120));
                GUILayout.Label(n.ToString(), sLabel, GUILayout.Width(50));
                GUILayout.Label("<color=" + Hx(price >= o.basePrice ? CGood : CBad) + ">" + price + "</color>", sLabel, GUILayout.Width(60));
                Rect sr = GUILayoutUtility.GetRect(100, 26, GUILayout.Width(110));
                DrawSpark(sr, e.hist, o.basePrice);
                if (isBot)
                {
                    float v = market.Predict(o.id);
                    string arrow = Mathf.Abs(v) < 0.4f ? "–" : (v > 0 ? "<color=" + Hx(CGood) + ">▲</color>" : "<color=" + Hx(CBad) + ">▼</color>");
                    GUILayout.Label(arrow, sLabel, GUILayout.Width(44));
                }
                GUILayout.FlexibleSpace();
                if (Btn(n > 0 ? "팔기 +" + Mathf.RoundToInt(n * e.price) : "팔기", n > 0, false, GUILayout.Width(130)))
                {
                    int got = market.Sell(me, o.id, n);
                    if (got > 0) { Sfx.Coin(); Toast("+" + got + " 코인", 2); }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (Btn("전부 팔기", me.BagCount() > 0, true, GUILayout.Width(140)))
            {
                int t = 0;
                foreach (var o in DB.Ores) t += market.Sell(me, o.id, me.Get(o.id));
                if (t > 0) { Sfx.Coin(); Toast("+" + t + " 코인", 2); }
            }
            if (Btn(me.scanner ? "스캐너 보유 중" : "유성 스캐너 사기 (" + Cfg.ScannerCost + "코인)", !me.scanner && me.coins >= Cfg.ScannerCost, false, GUILayout.Width(250)))
            {
                me.coins -= Cfg.ScannerCost; me.scanner = true; Sfx.Win(); Toast("유성 스캐너 장착! 운석 위치가 보여요", 2);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(isBot ? "기계족 시세 분석: ▲▼ 는 다음 시세 움직임 예측" : "기계족이면 다음 시세가 오를지 내릴지 화살표로 보여요", sSmall);
        }

        void DrawSpark(Rect r, List<float> hist, float b)
        {
            Fill(new Rect(r.x, r.y + r.height / 2, r.width, 1), new Color(1, 1, 1, 0.12f));
            if (hist.Count < 2) return;
            float mx = b * 1.3f, mn = b * 0.5f;
            foreach (var v in hist) { mx = Mathf.Max(mx, v); mn = Mathf.Min(mn, v); }
            for (int i = 0; i < hist.Count; i++)
            {
                float x = r.x + i / (float)(hist.Count - 1) * r.width;
                float y = r.yMax - (hist[i] - mn) / (mx - mn) * r.height;
                Fill(new Rect(x - 1.5f, y - 1.5f, 3, 3), CAccent, 1.5f);
            }
        }

        void DrawGacha()
        {
            DrawLabTabs();
            if (labTab == 0) { DrawResearcherTab(); return; }
            if (labTab == 2) { DrawVehicleTab(); return; }
            Header("부품 뽑기", "한 번 " + Cfg.GachaCost + "코인. 판이 끝나면 초기화. " + (me.Is("star") ? "<color=" + Hx(CAccent) + ">별족: 좋은 거 확률 UP</color>  " : "") + CoinsLine());
            Rect row = GUILayoutUtility.GetRect(10, 140);
            float jx = gachaSpin ? Mathf.Sin(T * 40f) * 8f : 0f;
            Vector2 piv = new Vector2(row.center.x + jx, row.y + 70);
            Fill(new Rect(piv.x - 60, piv.y - 60, 120, 120), DB.Hex(0x111111), 60f);
            Fill(new Rect(piv.x - 56, piv.y - 56, 112, 112), DB.Hex(0xf4f0ff), 56f);
            Fill(new Rect(piv.x - 56, piv.y - 56, 112, 56), DB.Hex(0xff7eb6), 28f);
            Fill(new Rect(piv.x - 56, piv.y - 28, 112, 28), DB.Hex(0xff7eb6), 0f);
            GUI.Label(new Rect(piv.x - 60, piv.y - 60, 120, 120), gachaSpin || gachaMsg.Length == 0 ? "?" : (gachaMsg.StartsWith("★") ? "★" : "!"), sHuge);
            GUILayout.Label(gachaMsg, sCenter, GUILayout.Height(36));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn("뽑기", me.coins >= Cfg.GachaCost && !gachaSpin, true, GUILayout.Width(160))) DoGacha();
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.Label("나올 수 있는 것: 황금 심볼(슬롯 금↑) · 보석 심볼(슬롯 사파이어·에메랄드·다이아↑) · 드릴 부품(충전 빨라짐, 최대 +1) · 큰 가방(+8) · 타겟 심볼(미사일 지정) · 유성 스캐너 · 코인 주머니", sSmall);
        }

        void DrawLaunch()
        {
            Header("발사대", "미사일 " + Cfg.MissileCost + "코인. 상대 기지 체력 -" + Cfg.Dmg(gameT) + ". 기본은 랜덤 상대, 타겟 심볼이 있으면 지정 가능.  " + CoinsLine() + " · 타겟 심볼 " + me.targets + "개");
            var opp = Alive(me);
            float cool = Cfg.MissileCool - (gameT - me.lastMissile);
            bool ready = cool <= 0f && opp.Count > 0;
            if (!ready && opp.Count > 0) GUILayout.Label("<color=" + Hx(CBad) + ">재장전 중… " + Mathf.CeilToInt(cool) + "초</color>", sLabel);
            if (Btn("랜덤 발사", me.coins >= Cfg.MissileCost && ready, true, GUILayout.Width(180)))
            {
                me.coins -= Cfg.MissileCost; me.lastMissile = gameT; LaunchMissile(me, U.Pick(opp)); ClosePanel(); return;
            }
            GUILayout.Space(14);
            GUILayout.Label("지정 공격 (타겟 심볼 1개 사용)", sSmall);
            GUILayout.BeginHorizontal();
            foreach (var q in opp)
            {
                if (Btn(q.name + " (체력 " + q.baseHP + ")", me.coins >= Cfg.MissileCost && me.targets > 0 && ready))
                {
                    me.coins -= Cfg.MissileCost; me.targets--; me.lastMissile = gameT; LaunchMissile(me, q); ClosePanel();
                    GUILayout.EndHorizontal(); return;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.Label("기지 체력 " + Cfg.BaseHP + " · 한 방 " + Cfg.Dmg(gameT) + " (15분부터 ×2, 25분부터 ×3) · 다시 쏘려면 " + (int)Cfg.MissileCool + "초. 내 기지는 기지 앞에서 E로 수리 (" + Cfg.RepairCost + "코인, +" + Cfg.RepairHP + ")", sSmall);
        }

        void DrawLounge()
        {
            Header("베팅 라운지", CoinsLine());
            GUILayout.BeginHorizontal();
            string[] tabs = { "룰렛", "주사위", "우승자 베팅" };
            for (int i = 0; i < 3; i++) if (Btn(tabs[i], !loungeBusy, loungeTab == i)) { loungeTab = i; loungeMsg = ""; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("건 금액", sLabel, GUILayout.Width(70));
            foreach (var v in new[] { 100, 250, 500, 1000 }) if (Btn(v.ToString(), !loungeBusy, betAmt == v, GUILayout.Width(80))) betAmt = v;
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            if (loungeTab == 0)
            {
                Rect row = GUILayoutUtility.GetRect(10, 120);
                Vector2 c = new Vector2(row.center.x, row.y + 60);
                Color col = rouN < 0 ? CEdge : (rouN == 0 ? DB.Hex(0x2ecc71) : (IsRed(rouN) ? DB.Hex(0xe8505b) : DB.Hex(0x1a1426)));
                Fill(new Rect(c.x - 58, c.y - 58, 116, 116), DB.Hex(0xffc93c), 58f);
                Fill(new Rect(c.x - 52, c.y - 52, 104, 104), col, 52f);
                GUI.Label(new Rect(c.x - 58, c.y - 58, 116, 116), rouN < 0 ? "?" : rouN.ToString(), sHuge);
                GUILayout.Label(loungeMsg, sCenter, GUILayout.Height(34));
                GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
                if (Btn("빨강 ×2", !loungeBusy)) DoRoulette("red");
                if (Btn("검정 ×2", !loungeBusy)) DoRoulette("black");
                if (Btn("초록(0) ×20", !loungeBusy)) DoRoulette("green");
                GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
                GUILayout.Label("0~24 중 하나. 홀수 빨강, 짝수 검정, 0은 초록", sSmall);
            }
            else if (loungeTab == 1)
            {
                GUILayout.Label("주사위 " + dice[0] + "  +  " + dice[1] + "  =  " + (dice[0] + dice[1]), new GUIStyle(sHuge) { fontSize = 44 }, GUILayout.Height(90));
                GUILayout.Label(loungeMsg, sCenter, GUILayout.Height(34));
                GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
                if (Btn("낮음 2~6 ×2.2", !loungeBusy)) DoDice("low");
                if (Btn("딱 7 ×5", !loungeBusy)) DoDice("seven");
                if (Btn("높음 8~12 ×2.2", !loungeBusy)) DoDice("high");
                GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            }
            else
            {
                var alive = Alive();
                int mul = Mathf.Max(2, alive.Count);
                GUILayout.Label("<b>마지막까지 살아남을 사람</b>을 맞히면 건 돈 × <b>" + mul + "</b> (지금 남은 기지 수). 한 판에 한 번, 탈락해도 걸 수 있어요.", sLabel);
                if (me.betOn != null) GUILayout.Label(me.betOn + "에게 " + me.betAmt + "코인 걸었어요 (맞히면 ×" + me.betMul + ")", sCenter);
                else
                {
                    GUILayout.BeginHorizontal();
                    foreach (var q in alive)
                        if (Btn((q == me ? "나" : q.name) + " (체력 " + q.baseHP + ")", me.coins > 0 && alive.Count >= 2))
                            PlaceBet(me, q, Mathf.Min(betAmt, me.coins));
                    GUILayout.EndHorizontal();
                }
                var others = players.FindAll(q => q != me && q.betOn != null);
                if (others.Count > 0) GUILayout.Label("베팅한 사람: " + string.Join(", ", others.ConvertAll(q => q.name)) + " · 누구한테 걸었는지는 말로 떠보세요.", sSmall);
            }
        }

        void DrawRoundEnd()
        {
            Header(winner == me ? "승리! 마지막까지 기지를 지켰어요" : winner.name + " 승리!", "걸린 시간 " + Mathf.FloorToInt(gameT / 60) + "분 " + Mathf.FloorToInt(gameT % 60) + "초");
            GUILayout.BeginHorizontal();
            GUILayout.Label("순위", sSmall, GUILayout.Width(50)); GUILayout.Label("광부", sSmall, GUILayout.Width(160));
            GUILayout.Label("결과", sSmall, GUILayout.Width(170)); GUILayout.Label("코인", sSmall);
            GUILayout.EndHorizontal();
            for (int i = 0; i < standings.Count; i++)
            {
                var p = standings[i];
                string c = p == me ? "<color=" + Hx(CAccent) + ">" : "<color=#ffffff>";
                GUILayout.BeginHorizontal();
                GUILayout.Label(c + (i + 1) + "</color>", sLabel, GUILayout.Width(50));
                GUILayout.Label(c + p.name + "</color>", sLabel, GUILayout.Width(160));
                GUILayout.Label(c + (p == winner ? "생존 (체력 " + p.baseHP + ")" : Mathf.FloorToInt(p.deadAt / 60) + "분 " + Mathf.FloorToInt(p.deadAt % 60) + "초 탈락") + "</color>", sLabel, GUILayout.Width(170));
                GUILayout.Label(c + p.coins + "</color>", sLabel);
                GUILayout.EndHorizontal();
            }
            if (betLines.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label("우승자 베팅", sSmall);
                foreach (var l in betLines) GUILayout.Label("· " + l, sLabel);
            }
            GUILayout.Space(14);
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (!Net.Online) { if (Btn("다시 하기", true, true, GUILayout.Width(200))) Restart(); }
            else if (Net.IsHost) { if (Btn("같은 방에서 다시", true, true, GUILayout.Width(220))) Net.I.BackToLobby(); if (Btn("방 닫고 홈으로", true, false, GUILayout.Width(170))) Restart(); }
            else { GUILayout.Label("방장이 '같은 방에서 다시'를 누르면 같이 돌아가요", sSmall, GUILayout.Width(330)); if (Btn("방 나가기", true, false, GUILayout.Width(130))) Restart(); }
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
        }
    }
}
