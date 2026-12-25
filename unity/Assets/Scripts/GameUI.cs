using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    public enum PanelType { None, Slot, Merchant, Gacha, Launch, Lounge, RoundEnd, Trade }

    // 화면 UI 전부 (IMGUI: 씬 설정 없이 코드만으로 그려짐)
    public partial class Game
    {
        public PanelType panel = PanelType.None;
        public bool panelOpen { get { return panel != PanelType.None; } }
        int panelOpenedFrame;

        // 슬롯
        string[] slotRes;
        bool slotSpinning;
        float slotT;
        int reelsStopped;
        string slotMsg = "";
        bool[] reelWin = new bool[3];
        float[] reelPop = { -9f, -9f, -9f }; // 릴 멈출 때 통 튀는 연출
        // 가챠
        // 라운지
        int loungeTab, betAmt = 100;
        bool loungeBusy; float loungeT; string loungeMsg = "";
        int rouN = -1; string rouPick; int[] dice = { 3, 4 }; string dicePick;

        public void OpenPanel(PanelType t, bool force = false)
        {
            if (!force && me != null && me.stun > 0f) return;
            if (t == PanelType.Merchant && panel != PanelType.Merchant) merchTab = 0; // 상인 가게는 열 때마다 '광석 팔기'부터 (유저 2026-12-08)
            panel = t;
            panelOpenedFrame = Time.frameCount;
            if (t == PanelType.Slot) { slotMsg = ""; reelWin = new bool[3]; }
            if (t == PanelType.Gacha) enhRevealT = -1f;
            if (t == PanelType.Lounge) loungeMsg = "";
            Sfx.Tick();
        }

        public void ClosePanel(bool force = false)
        {
            if (!force && (slotSpinning || enhSpin || loungeBusy || resSpin)) return;
            if (force) { SettleSpins(); slotSpinning = false; enhSpin = false; loungeBusy = false; resSpin = false; }
            if (!force && panel == PanelType.RoundEnd) return;
            panel = PanelType.None;
        }

        // 도는 중에 창이 강제로 닫힘 (산소 바닥 / 미니게임 시작 / 거래 창 등): 이미 쓴 충전·건 코인이 날아가지 않게 결과를 바로 줌.
        // 내가 탈락했거나 판이 끝났으면 결과 없이 정리만. (연구원 뽑기·강화는 누를 때 이미 결과를 줬음)
        void SettleSpins()
        {
            bool give = me != null && !me.dead && !gameOver;
            if (slotSpinning)
            {
                SlotAbort();
                if (give) { FinishSpin(); Toast(L.T("광산 슬롯") + L.T(" 결과: ") + slotMsg); }
            }
            if (loungeBusy && give)
            {
                string game = loungeTab == 0 ? L.T("룰렛") : L.T("주사위");
                if (loungeTab == 0) FinishRoulette(); else FinishDice();
                Toast(game + L.T(" 결과: ") + loungeMsg);
            }
        }

        void UpdatePanels(float dt)
        {
            if (fadeT > 0f) fadeT -= dt;
            // 출발 장면·탈락 연출 중엔 알림이 안 그려지니 시간도 멈춤 (판 시작 안내가 못 본 채 사라졌음)
            if (!LaunchOn && !KillCamOn) for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i].t -= dt; if (toasts[i].t <= 0f) toasts.RemoveAt(i); }
            if (!started) return;

            if (panelOpen && Time.frameCount != panelOpenedFrame)
            {
                if ((Keys.EscDown(true) && !Keys.Capturing) || (Keys.Down("interact") && panel != PanelType.Lounge)) ClosePanel();
                else if (panel == PanelType.Slot && Keys.Down("spin")) DoSpin();
                else if (panel == PanelType.Launch && Keys.Down("spin")) DoWarSpin(); // 전투 슬롯 (WarSlot.cs)
                else if (panel == PanelType.Merchant && merchTab == 0 && Keys.Down("sellAll")) SellAllOres(); // 전부 팔기 단축키 (ShopWindow.cs)
            }

            UpdateSlotReels(dt); // 슬롯 릴 연출 (SlotFx.cs)
            UpdateJpShown(dt);
            UpdateWarSlot(dt); // 발사 관제실 전투 슬롯 (WarSlot.cs)
            UpdateResearcherPanel(dt);
            UpdateEnhancePanel(dt);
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
            if (slotSpinning) { SlotHurry(); return; } // 도는 중에 한 번 더 누르면 빨리 멈춤
            if (me.charges < 1) { slotMsg = L.T("드릴 충전 중… ") + Mathf.CeilToInt(me.ChargeTime - me.chAcc) + L.T("초"); Sfx.Bad(); return; }
            me.charges--;
            slotSpinning = true; slotT = 0f; reelsStopped = 0; slotMsg = ""; reelWin = new bool[3];
            slotRes = RollSlot(me); // 운빨 강화 "슬롯 행운"이면 가끔 무조건 잭팟 (Enhance.cs)
            SlotStart();
        }

        void FinishSpin()
        {
            slotSpinning = false;
            int max;
            var win = SlotPayout(slotRes, out max);
            if (me.Is("rock") && U.Chance(Abil.RockRare)) win["rare"] = 1;
            int lost = 0;
            var parts = new List<string>();
            foreach (var kv in win)
            {
                int t = me.AddOre(kv.Key, kv.Value);
                lost += kv.Value - t;
                if (kv.Value > t) SpillOre(me, kv.Key, kv.Value - t); // 가방이 꽉 차면 슬롯 앞 바닥에 떨어짐, 아무나 주움 (OreDrop.cs)
                if (t > 0) parts.Add(DB.Ore(kv.Key).name + " " + t);
            }
            if (max >= 2)
            {
                for (int j = 0; j < 3; j++) { int c = 0; foreach (var r in slotRes) if (r == slotRes[j]) c++; reelWin[j] = c == max; }
            }
            string joined = string.Join(", ", parts);
            SlotResultFx(max);
            JpSpin(me, slotRes, max); // 누적 잭팟 상금통 (SlotPot.cs)
            if (me.fluffLuck) joined = L.T("<color=#ffd76a>솜털 행운! 꽝이 날아가고 한 번 더</color> → ") + joined;
            if (max == 3) { me.cosJack++; JackpotFX(slotRes[0]); slotMsg = L.T("잭팟! ") + joined; }
            else if (max == 2) { string pk = slotRes[0] == slotRes[1] || slotRes[0] == slotRes[2] ? slotRes[0] : slotRes[1]; PairFX(pk); slotMsg = (slNear ? L.T("아깝다! ") : "") + L.T("두 개 일치! ") + joined; }
            else { Sfx.Bad(); slotMsg = L.T("꽝… ") + (joined.Length > 0 ? joined : L.T("돌멩이")); }
            if (win.ContainsKey("rare")) slotMsg += L.T(" · 광맥 감각: 별빛석!");
            if (lost > 0) slotMsg += L.T(" (가방 꽉 차서 ") + lost + L.T("개 버림)");
            Ach.Slot(max, slotRes[0]);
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
            string nm = col == "green" ? L.T("초록") : (col == "red" ? L.T("빨강") : L.T("검정"));
            if (col == rouPick)
            {
                int w = pendingBet * (rouPick == "green" ? 20 : 2);
                me.coins += w; me.roundEarn += w - pendingBet; Sfx.Win();
                loungeMsg = n + " " + nm + "! +" + w + L.T(" 코인");
            }
            else { Sfx.Bad(); loungeMsg = n + " " + nm + "… -" + pendingBet; }
            Ach.Roulette(col == rouPick, rouPick);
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
                loungeMsg = L.T("합 ") + s + "! +" + w + L.T(" 코인");
            }
            else { Sfx.Bad(); loungeMsg = L.T("합 ") + s + "… -" + pendingBet; }
            Ach.Dice(ok, dicePick);
        }

        // =====================================================================
        // 그리기
        // =====================================================================
        Font font, fontT; // font = 본문(나눔스퀘어라운드), fontT = 제목·버튼(주아) — UiFonts.cs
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
            font = UiFonts.Body; fontT = UiFonts.Title;
            texBtn = Tex(DB.Hex(0x2a2350)); texBtnHover = Tex(DB.Hex(0x3a3070)); texPri = Tex(CAccent); texPriHover = Tex(DB.Hex(0xffc670));
            sLabel = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16, richText = true, wordWrap = true };
            sLabel.normal.textColor = Color.white;
            sSmall = new GUIStyle(sLabel) { fontSize = 13 };
            sSmall.normal.textColor = CDim;
            // 제목·큰 숫자·버튼은 둥근 제목 글꼴 (글꼴 자체가 굵어서 가짜 굵게는 끔)
            sBig = new GUIStyle(sLabel) { font = fontT, fontSize = 23, wordWrap = false };
            sTitle = new GUIStyle(sLabel) { font = fontT, fontSize = 32, wordWrap = false };
            sHuge = new GUIStyle(sTitle) { fontSize = 62, alignment = TextAnchor.MiddleCenter };
            sCenter = new GUIStyle(sLabel) { font = fontT, alignment = TextAnchor.MiddleCenter, fontSize = 21 };
            sBtn = new GUIStyle(GUI.skin.button) { font = fontT, fontSize = 17, richText = true, padding = new RectOffset(14, 14, 8, 8), margin = new RectOffset(4, 4, 4, 4) };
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
            uiScale = Mathf.Clamp(Screen.height / 900f, 0.7f, 2.2f) * Opt.UiSize; // 설정: UI 크기
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            if (!started) { if (rulesOpen) { DrawRules(); return; } if (OnlinePicking) DrawOnlinePick(); else if (atHome) { if (!settingsOpen || cosOpen) DrawHome(); } else DrawSoloPick(); if (keyMenuOpen) DrawKeySettings(); else if (settingsOpen) DrawSettings(); DrawToasts(); return; } // 대기실에서도 알림이 보이게 (방 코드 복사, 스팀 초대)
            if (bugShotFrames > 0) return; // 버그 신고: 메뉴 빼고 화면 찍는 중 (BugReport.cs)
            if (photoOn) { DrawPhoto(); return; } // 사진 모드: 글씨 전부 숨김 (PhotoMode.cs)
            if (LaunchOn) { DrawLaunchSeq(); return; } // 출발 장면 (LaunchSeq.cs)
            if (CeremonyOn && !keyMenuOpen && !settingsOpen) { DrawCeremony(); return; } // 판 끝 시상식 (Ceremony.cs)
            if (WinCamOn && !menuOpen && !keyMenuOpen && !settingsOpen) { DrawJuiceOverlay(); DrawWinCam(); return; } // 우승자 기지 비추기 (KillCam.cs)
            if (KillCamOn && !menuOpen && !keyMenuOpen && !settingsOpen)
            {
                // 기지 파괴 연출 중: HUD·상점 창은 잠깐 숨기고 영화처럼 보여 줌 (KillCam.cs)
                DrawJuiceOverlay();
                DrawKillCam();
                return;
            }
            DrawLabels();
            DrawQuickChat(); // 빠른 채팅 말풍선/목록/휠 (QuickChat.cs)
            DrawHUD();
            DrawResearcherHUD();
            DrawRaceHUD();
            DrawHalftime(); // 하프타임 미니게임 (Halftime.cs)
            DrawLuckHUD(); // 시세 폭등 띠 / 기계족 다음 폭등 예측 (Luck.cs)
            if (!panelOpen && !bigMap) DrawHotbar();
            if (bagOpen && !panelOpen && !bigMap) DrawBag();
            DrawMinimap();
            if (me.room == null) { DrawEdgeMarkers(); LuckEdgeMarkers(); }
            if (bigMap && !panelOpen) DrawBigMap();
            if (panelOpen) DrawPanel();
            DrawToasts(); // 전체 공지는 창 위에 (2026-12-16)
            DrawTradeHUD(); // 거래 안내/신청 알림 (Trade.cs)
            DrawTutorial(); // 첫 판 튜토리얼 (Tutorial.cs)
            if (me.dead && !panelOpen && !gameOver) DrawSpectate();
            if (menuOpen && !panelOpen && !keyMenuOpen && !settingsOpen && !bugOpen) DrawPauseMenu();
            if (bugOpen && !keyMenuOpen && !settingsOpen) DrawBug(); // 버그 신고 (BugReport.cs)
            DrawJuiceOverlay();
            if (keyMenuOpen) DrawKeySettings();
            else if (settingsOpen) DrawSettings(); // 설정 창 (GameSettings.cs)
            if (fadeT > 0f)
            {
                Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, Mathf.Clamp01(fadeT / 0.5f)));
                UiFonts.ShadowLabel(new Rect(0, VH / 2 - 30, VW, 60), fadeText, sCenter);
            }
        }

        // ---------- HUD ----------
        void DrawHUD()
        {
            // 내 정보
            Rect r = new Rect(14, 14, 250, 206);
            Box(r);
            float y = r.y + 10;
            GUI.Label(new Rect(r.x + 14, y, 200, 30), me.coins + L.T(" 코인"), sBig);
            GUI.Label(new Rect(r.x + 140, y + 4, 100, 24), "<color=" + Hx(me.race.col) + ">" + me.race.name + "</color>", St(sLabel, align: TextAnchor.UpperRight)); y += 34;
            string o2t = me.stun > 0f && gameT < me.luckStunUntil ? L.T("기절 ") + Mathf.CeilToInt(me.stun) + L.T("초") : me.stun > 0f && me.stun < 50f ? L.T("패널티 ") + Mathf.CeilToInt(me.stun) + L.T("초") : Mathf.RoundToInt(me.o2).ToString();
            GUI.Label(new Rect(r.x + 14, y, 100, 20), L.T("산소"), sSmall);
            GUI.Label(new Rect(r.x + 100, y, 136, 20), o2t, St(sSmall, align: TextAnchor.UpperRight)); y += 18;
            bool low = me.o2 < 25f && Mathf.Repeat(T, 0.8f) < 0.4f;
            Bar(new Rect(r.x + 14, y, 222, 10), me.o2 / 100f, me.o2 < 25f ? (low ? CBad : CBad * 0.6f) : CO2); y += 16;
            GUI.Label(new Rect(r.x + 14, y, 100, 20), L.T("가방"), sSmall);
            GUI.Label(new Rect(r.x + 100, y, 136, 20), me.BagCount() + "/" + me.cap, St(sSmall, align: TextAnchor.UpperRight)); y += 18;
            var parts = new List<string>();
            foreach (var o in DB.Ores) if (me.Get(o.id) > 0) parts.Add("<color=" + Hx(o.col) + ">◆</color>" + o.name + " " + me.Get(o.id));
            string oreT = parts.Count > 0 ? string.Join(" · ", parts) : L.T("비어 있음");
            GUI.Label(new Rect(r.x + 14, y, 222, 44), oreT, FitH(oreT, St(sSmall, rich: true), 222, 44)); y += 44;
            GUI.Label(new Rect(r.x + 14, y, 100, 20), L.T("드릴 충전"), sSmall);
            GUI.Label(new Rect(r.x + 100, y, 136, 20), me.charges + "/" + me.maxCh + (me.charges < me.maxCh ? " (" + Mathf.CeilToInt(me.ChargeTime - me.chAcc) + L.T("초)") : ""), St(sSmall, align: TextAnchor.UpperRight)); y += 18;
            var items = new List<string>();
            if (me.scanner) items.Add(L.T("스캐너"));
            if (me.tMissiles > 0) items.Add(L.T("지정 미사일 ×") + me.tMissiles);
            if (me.shield) items.Add(L.T("방어막"));
            if (me.o2packs > 0) items.Add(L.T("산소팩 ×") + me.o2packs);
            if (me.missiles > 0) items.Add(L.T("미사일 ×") + me.missiles);
            if (me.bigMissiles > 0) items.Add(L.T("큰 미사일 ×") + me.bigMissiles);
            string itemT = "<color=" + Hx(CAccent) + ">" + string.Join(" · ", items) + "</color>";
            GUI.Label(new Rect(r.x + 14, y, 222, 28), itemT, FitH(itemT, sSmall, 222, 28));

            // 남은 기지 + 지난 시간 (시간제한 없음)
            Rect rr = new Rect(VW / 2 - 90, 14, 180, 64);
            Box(rr);
            GUI.Label(new Rect(rr.x, rr.y + 6, rr.width, 20), L.T("남은 기지 ") + Alive().Count + "/" + players.Count, St(sLabel, align: TextAnchor.UpperCenter));
            GUI.Label(new Rect(rr.x, rr.y + 26, rr.width, 34), Mathf.FloorToInt(gameT / 60) + ":" + Mathf.FloorToInt(gameT % 60).ToString("00"), St(sBig, align: TextAnchor.UpperCenter, size: 26));
            if (htPhase == 0) // 미니게임 중엔 이 자리에 미니게임 제목이 나옴
            {
            int mul = Cfg.Dmg(gameT) / Cfg.MissileDmg;
            string heat = mul > 1 ? "<color=" + Hx(CBad) + L.T("><b>미사일 피해 ×") + mul + "</b></color>" + (mul == 2 ? L.T(" · 25분부터 ×3") : "") : L.T("15분부터 미사일 피해 ×2");
            GUI.Label(new Rect(VW / 2 - 200, rr.yMax + 4, 400, 20), heat, St(sSmall, align: TextAnchor.UpperCenter, rich: true));
            DrawJpHud(rr.yMax + 26); // 누적 잭팟 상금통 (SlotPot.cs)
            }

            // 기지 체력판
            var list = new List<Miner>(players);
            list.Sort((a, b) => a.dead != b.dead ? (a.dead ? 1 : -1) : b.baseHP != a.baseHP ? b.baseHP.CompareTo(a.baseHP) : b.coins.CompareTo(a.coins));
            bool intel = me.HasIntel; // 정보 연구원: 상대 코인 보임
            float rowH = intel ? 52f : 40f;
            Rect br = new Rect(VW - 284, 14, 270, 30 + list.Count * rowH);
            Box(br);
            float by = br.y + 10;
            foreach (var p in list)
            {
                Fill(new Rect(br.x + 14, by + 4, 12, 12), p.race.col, 6f);
                string nm = p.name + (p.netAi ? " <size=12>(AI)</size>" : p.isBot ? "" : " ★");
                string nmA = nm + " <size=12><color=" + Hx(CDim) + ">" + p.race.abil + "</color></size>";
                var ns = St(sLabel, wrap: false);
                // 능력 이름까지 한 줄에 안 들어가면 이름만
                GUI.Label(new Rect(br.x + 34, by, 188, 22), ns.CalcSize(Tmp(nmA)).x <= 186f ? nmA : FitText(nm, ns, 186f), ns);
                GUI.Label(new Rect(br.x + 150, by, 106, 22), p.dead ? "<color=" + Hx(CBad) + L.T(">탈락</color>") : "<b>" + p.baseHP + "</b>", St(sLabel, align: TextAnchor.UpperRight));
                Bar(new Rect(br.x + 34, by + 25, 222, 4), p.baseHP / (float)Cfg.BaseHP, p.baseHP < Cfg.BaseHP * 0.4f ? CBad : CGood);
                if (intel && p != me && !p.dead)
                    GUI.Label(new Rect(br.x + 34, by + 30, 222, 18), "<color=" + Hx(CAccent) + ">" + p.coins + L.T(" 코인</color>") + (p.MissileStock > 0 ? "  <color=" + Hx(CBad) + L.T(">미사일 ") + p.MissileStock + L.T("개 보유</color>") : ""), sSmall);
                by += rowH;
            }
            GUI.Label(new Rect(br.x + 14, by - 4, 250, 20), L.T("숫자·막대 = 기지 체력 (0이면 탈락)"), sSmall);

            // 상호작용 안내
            string prompt = null;
            if (me.stun > 0f && gameT < me.luckStunUntil) prompt = L.T("쾅! 원석 폭발로 기절… ") + Mathf.CeilToInt(me.stun) + L.T("초");
            else if (me.stun > 0f && me.stun < 50f) prompt = L.T("산소 바닥 패널티… ") + Mathf.CeilToInt(me.stun) + L.T("초");
            else if (nearInter != null && !panelOpen) prompt = "<color=" + Hx(CAccent) + "><b>[E]</b></color> " + nearInter.text();
            if (prompt != null)
            {
                Vector2 sz = sCenter.CalcSize(Tmp(prompt));
                Rect pr = new Rect(VW / 2 - sz.x / 2 - 20, VH - 200, sz.x + 40, 44);
                Box(pr);
                GUI.Label(pr, prompt, sCenter);
            }

            var cs = St(sSmall, wrap: false);
            GUI.Label(new Rect(14, VH - 30, VW - 222, 22), FitText(Controls, cs, VW - 226), cs);
        }

        // ---------- 토스트 (전체 공지: 유성 낙하 등) ----------
        // 유저(2026-12-16): 광산 슬롯(룰렛) 돌리는 중엔 전체 화면 창이 HUD를 덮어서 공지가 안 보였음
        // → HUD 안이 아니라 창(DrawPanel)보다 나중에 그려서 어떤 창 위에서도 보이게
        void DrawToasts()
        {
            float ty = TopY(0);
            foreach (var t in toasts)
            {
                var st = St(sCenter, size: 17);
                Vector2 sz = st.CalcSize(Tmp(t.text));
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
                var st = St(sLabel, size: 16, align: TextAnchor.MiddleCenter, wrap: false, font: fontT);
                Vector2 sz = st.CalcSize(Tmp(text));
                float h = L.hp != null ? 30f : 24f;
                Rect r = new Rect(x - sz.x / 2 - 10, y - h, sz.x + 20, h);
                float a = d > L.maxD * 0.7f ? 0.6f : 1f;
                Fill(r, L.me ? new Color(CAccent.r, CAccent.g, CAccent.b, a) : new Color(0.08f, 0.07f, 0.16f, 0.8f * a), 12f);
                if (L.me) GUI.Label(new Rect(r.x, r.y + 1, r.width, 22), text, St(st, col: DB.Hex(0x2a1700)));
                else UiFonts.ShadowLabel(new Rect(r.x, r.y + 1, r.width, 22), text, st, 1.5f);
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
            GUI.Label(new Rect(r.x, r.y - 22, S, 20), L.T("M 큰 지도"), St(sSmall, align: TextAnchor.LowerCenter));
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
            RaceMapMarks((x, z) => P(x, z), Dot, 1f); // 부엉이 광석 / 버섯 착지 지점
            LuckMapMarks((x, z) => P(x, z), Dot, 1f); // 황금 유성 / 정체불명 원석 (Luck.cs)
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
            if (ShroomSeesFall) EdgeMarker(meteorTo + Vector3.up * 2f, L.T("포자 감지: 유성 착지 ") + Mathf.RoundToInt(U.DistXZ(meteorTo, me.pos)) + "m", DB.Hex(0xe8505b), Color.white);
            if (me.SeesMeteor && chunks.Count > 0)
            {
                Chunk best = null; float bd = 1e9f;
                foreach (var c in chunks) { float d = Vector3.Distance(c.t.position, me.pos); if (d < bd) { bd = d; best = c; } }
                EdgeMarker(best.t.position, L.T("운석 ") + Mathf.RoundToInt(bd) + "m", DB.Hex(0xff6a3a), Color.white);
            }
            if (me.o2 < 30f && me.stun <= 0f)
                EdgeMarker(me.site.pos + Vector3.up * 4f, L.T("산소! 기지 ") + Mathf.RoundToInt(Vector3.Distance(me.pos, me.site.pos)) + "m", CO2, DB.Hex(0x05202c));
        }

        void EdgeMarker(Vector3 wp, string text, Color bg, Color fg)
        {
            Vector3 sp = cam.WorldToScreenPoint(wp);
            float x = sp.x / uiScale, y = (Screen.height - sp.y) / uiScale;
            if (sp.z < 0f) { x = VW - x; y = VH - 60f; }
            x = Mathf.Clamp(x, 300f, VW - 320f); y = Mathf.Clamp(y, 240f, VH - 180f);
            var st = St(sLabel, size: 15, align: TextAnchor.MiddleCenter, wrap: false, font: fontT, col: fg);
            Vector2 sz = st.CalcSize(Tmp(text));
            Rect r = new Rect(x - sz.x / 2 - 10, y - 12, sz.x + 20, 24);
            Fill(r, bg, 12f);
            GUI.Label(r, text, st);
        }

        // ---------- 패널 ----------
        void DrawPanel()
        {
            if (panel != PanelType.RoundEnd && bragOpen) CloseBragCard(); // 자랑 카드 보던 중 방장이 다시 시작 등
            if (panel == PanelType.RoundEnd) { DrawResultScreen(); return; } // 판 끝 결과 창 (ResultScreen.cs)
            if (panel == PanelType.Merchant) { DrawMerchantWindow(); return; } // 상인 가게 창 (ShopWindow.cs)
            if (panel == PanelType.Slot && SlotArtReady()) { DrawSlotWindow(); return; } // 광산 슬롯 전체 화면 (SlotWindow.cs)
            if (panel == PanelType.Launch && WarArtReady()) { DrawWarWindow(); return; } // 발사 관제실 = 전투 슬롯 전체 화면 (WarWindow.cs)
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, SlotDim ? 0.62f : 0.35f)); // 리치 때 더 어둡게 (SlotFx.cs)
            float w = Mathf.Min(panel == PanelType.Trade ? 780f : 660f, VW - 32f), h = Mathf.Min(panel == PanelType.Merchant || panel == PanelType.Launch ? 680f : panel == PanelType.Gacha ? 640f : 560f, VH - 40f);
            Rect r = new Rect((VW - w) / 2f, (VH - h) / 2f, w, h);
            if (panel == PanelType.Slot) r.position += SlotShakeOfs(); // 잭팟·리치 때 창 흔들림
            Box(r);
            GUILayout.BeginArea(new Rect(r.x + 22, r.y + 16, r.width - 44, r.height - 28));
            switch (panel)
            {
                case PanelType.Slot: DrawSlot(); break;
                case PanelType.Gacha: DrawGacha(); break;
                case PanelType.Launch: DrawLaunch(); break;
                case PanelType.Lounge: DrawLounge(); break;
                case PanelType.Trade: DrawTrade(); break; // Trade.cs
            }
            GUILayout.EndArea();
            if (panel != PanelType.RoundEnd && GUI.Button(new Rect(r.xMax - 44, r.y + 10, 32, 32), "×", St(sBig, align: TextAnchor.MiddleCenter))) ClosePanel();
        }

        string CoinsLine() { return "<color=" + Hx(CAccent) + "><b>" + me.coins + L.T(" 코인</b></color>"); }

        void Header(string title, string sub)
        {
            GUILayout.Label(title, sTitle, GUILayout.Height(40));
            GUILayout.Label(sub, sSmall);
            GUILayout.Space(10);
        }

        void DrawSlot()
        {
            Header(L.T("광산 슬롯"), L.T("3개 같으면 대박(그 광석 9개 + 보석이면 누적 잭팟 몫: 사파이어 30% · 에메랄드 60% · 다이아 100%), 2개 같으면 그 광석 2개, 다 다르면 꽝(돌멩이 2개). 드릴 충전 1개 소모.") + (me.Is("rock") ? " <color=" + Hx(CAccent) + L.T(">바위족: 가끔 별빛석 덤!</color>") : ""));
            { Rect jr = GUILayoutUtility.GetRect(10, 46); if (Event.current.type == EventType.Repaint) DrawJpBoard(new Rect(jr.center.x - 200, jr.y + 2, 400, 42)); } // 누적 잭팟 (SlotPot.cs)
            DrawSlotMachine(GUILayoutUtility.GetRect(10, 236)); // 릴·전구·리치 연출 (SlotFx.cs)
            GUILayout.Space(6);
            GUILayout.Label(slotMsg, slMax == 3 && !slotSpinning ? St(sCenter, size: 25, col: DB.Hex(0xffd23c)) : sCenter, GUILayout.Height(34));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (slotSpinning) { if (Btn(L.T("빨리 멈추기 (") + Keys.Name("spin") + ")", !slHurry && !slReach, false, GUILayout.Width(170))) DoSpin(); }
            else if (Btn(L.T("돌리기 (") + Keys.Name("spin") + ")", true, true, GUILayout.Width(170))) DoSpin();
            GUILayout.Label(L.T("  드릴 충전 <b>") + me.charges + "/" + me.maxCh + L.T("</b>   가방 <b>") + me.BagCount() + "/" + me.cap + "</b>", sLabel, GUILayout.Width(260));
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(10);
            float tot = 0; foreach (var kv in me.slotW) tot += kv.Value;
            var ps = new List<string>();
            foreach (var k in DB.SlotSyms) ps.Add(DB.Ore(k).name + " " + Mathf.RoundToInt(me.slotW[k] / tot * 100f) + "%");
            GUILayout.Label(L.T("내 슬롯 확률: ") + string.Join(" · ", ps) + (me.E("slot") > 0 ? " · <color=" + Hx(CAccent) + L.T(">슬롯 행운 +") + me.E("slot") + L.T(": 잭팟 +") + (EnhCfg.SlotJack(me.E("slot")) * 100f).ToString("0.#") + "%</color>" : L.T(" (연구소 운빨 강화 '슬롯 행운'으로 잭팟 확률 UP)")), sSmall);
        }

        void DrawGacha()
        {
            DrawLabTabs();
            if (labTab == 0) { DrawResearcherTab(); return; }
            DrawEnhanceTab(); // 운빨 강화 (Enhance.cs). 옛 부품 뽑기는 없앰 (유저 결정 2026-12-07)
        }

        void DrawLounge()
        {
            Header(L.T("베팅 라운지"), L.T("대기 이주민들의 내기판   ") + CoinsLine());
            GUILayout.BeginHorizontal();
            string[] tabs = { L.T("룰렛"), L.T("주사위") }; // 우승자 베팅은 없앰 (유저 2026-12-13)
            if (loungeTab > 1) loungeTab = 0;
            for (int i = 0; i < 2; i++) if (Btn(tabs[i], !loungeBusy, loungeTab == i)) { loungeTab = i; loungeMsg = ""; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(L.T("건 금액"), sLabel, GUILayout.Width(70));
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
                if (Btn(L.T("빨강 ×2"), !loungeBusy)) DoRoulette("red");
                if (Btn(L.T("검정 ×2"), !loungeBusy)) DoRoulette("black");
                if (Btn(L.T("초록(0) ×20"), !loungeBusy)) DoRoulette("green");
                GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
                GUILayout.Label(L.T("0~24 중 하나. 홀수 빨강, 짝수 검정, 0은 초록"), sSmall);
            }
            else if (loungeTab == 1)
            {
                GUILayout.Label(L.T("주사위 ") + dice[0] + "  +  " + dice[1] + "  =  " + (dice[0] + dice[1]), St(sHuge, size: 44), GUILayout.Height(90));
                GUILayout.Label(loungeMsg, sCenter, GUILayout.Height(34));
                GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
                if (Btn(L.T("낮음 2~6 ×2.2"), !loungeBusy)) DoDice("low");
                if (Btn(L.T("딱 7 ×5"), !loungeBusy)) DoDice("seven");
                if (Btn(L.T("높음 8~12 ×2.2"), !loungeBusy)) DoDice("high");
                GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            }
        }
    }
}
