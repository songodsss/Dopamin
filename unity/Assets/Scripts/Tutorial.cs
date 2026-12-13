using UnityEngine;

namespace Dopamin
{
    // ---------- 첫 판 튜토리얼 ----------
    // 처음 혼자 하기를 시작하면 자동으로 켜짐 (끝내거나 건너뛰면 다시 안 나옴. 홈의 "튜토리얼" 버튼으로 다시 볼 수 있음)
    // 화면 오른쪽에 할 일을 하나씩 보여 주고, 실제로 해 보면 다음 단계로 넘어감. 갈 곳은 화살표 표시
    // 튜토리얼 중엔 봇이 처음 8분 동안 미사일을 안 쏨 (Bots.cs BotCfg.TutorialHold)
    public partial class Game
    {
        public static bool tutForce;   // 홈에서 "튜토리얼" 누르고 시작 (Restart 해도 남아야 해서 static)
        public bool tutOn;
        int tutStep;
        bool tutChecked;
        float tutT;                    // 이 단계 시작 후 지난 시간
        Vector3 tutPos; int tutBag, tutCoins, tutHot; float tutMis;

        const int TutLast = 9;
        static bool TutDone { get { return Prefs.GetInt("tut_done", 0) == 1; } }

        void TutFinish()
        {
            tutOn = false;
            Prefs.SetInt("tut_done", 1); Prefs.Save();
        }

        void TutGo(int step)
        {
            tutStep = step; tutT = 0f;
            tutPos = me.pos; tutBag = me.BagCount(); tutCoins = me.coins; tutHot = me.hotSel; tutMis = me.lastMissile;
            if (step > 0) Sfx.Pick();
            if (step > TutLast) TutFinish();
        }

        Room RoomNamed(string n) { foreach (var r in rooms) if (r.name == n) return r; return null; }

        // 방 안에서 이름이 text 로 시작하는 상호작용 중 제일 가까운 곳
        Vector3? NearestInter(string text)
        {
            Vector3? best = null; float bd = 1e9f;
            foreach (var it in inters)
            {
                float d = U.DistXZ(it.p, me.pos);
                if (d > 60f || d >= bd) continue;
                string t = it.text();
                if (t == null || !t.StartsWith(text)) continue;
                bd = d; best = it.p;
            }
            return best;
        }

        // Update 에서 부름
        void TutUpdate(float dt)
        {
            if (!started || me == null) return;
            if (!tutChecked)
            {
                tutChecked = true;
                if (!Net.Online && (tutForce || !TutDone)) { tutOn = true; TutGo(0); }
                tutForce = false;
            }
            if (!tutOn) return;
            if (me.dead || gameOver) { TutFinish(); return; }
            tutT += dt;
            // 커서가 잠겨 있으니 버튼 대신 Enter 로도 넘김
            if (!panelOpen && !menuOpen && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Pad.Down(PadIn.A)))
            {
                if (tutStep == 0) { TutGo(1); return; }
                if (tutStep == 7) { TutGo(8); return; }
                if (tutStep == 8) { TutGo(9); return; }
                if (tutStep >= TutLast) { TutGo(TutLast + 1); return; }
            }
            switch (tutStep)
            {
                case 1: if (U.DistXZ(me.pos, tutPos) > 8f) TutGo(2); break;
                case 2: if (me.room != null && me.room == RoomNamed(L.T("광산"))) TutGo(3); break;
                case 3: if (me.BagCount() > tutBag || me.BagCount() >= me.cap) TutGo(4); break;
                case 4: if (me.coins > tutCoins && me.BagCount() < tutBag) TutGo(5); break;
                case 5: if (me.hotSel != tutHot || bagOpen) TutGo(6); break;
                case 6: if (me.room == null && U.DistXZ(me.pos, me.site.pos) < 9f) TutGo(7); break;
                case 8: if (me.lastMissile != tutMis) TutGo(9); break;
            }
        }

        // 갈 곳: 밖이면 건물 입구, 그 건물 안이면 기계 앞, 다른 방이면 출구
        void TutPoint(string roomName, string station, string label)
        {
            var R = RoomNamed(roomName);
            if (R == null) return;
            if (me.room == null) { EdgeMarker(R.outside + Vector3.up * 2.5f, "▼ " + label + " " + Mathf.RoundToInt(U.DistXZ(me.pos, R.outside)) + "m", CAccent, DB.Hex(0x2a1700)); return; }
            if (me.room == R)
            {
                var p = NearestInter(station);
                if (p.HasValue) EdgeMarker(p.Value + Vector3.up * 2.5f, L.T("▼ 여기서 ") + Keys.Name("interact"), CAccent, DB.Hex(0x2a1700));
                return;
            }
            EdgeMarker(me.room.c + new Vector3(0, 2.5f, -me.room.hd + 1.2f), L.T("▼ 밖으로 나가기 (") + Keys.Name("interact") + ")", CAccent, DB.Hex(0x2a1700));
        }

        // 깜빡이는 테두리로 화면 UI 짚어 주기
        void TutRing(Rect r)
        {
            float a = 0.45f + 0.45f * Mathf.Sin(T * 6f);
            Color c = new Color(CAccent.r, CAccent.g, CAccent.b, a);
            float t = 3f;
            Fill(new Rect(r.x - t, r.y - t, r.width + t * 2, t), c);
            Fill(new Rect(r.x - t, r.yMax, r.width + t * 2, t), c);
            Fill(new Rect(r.x - t, r.y, t, r.height), c);
            Fill(new Rect(r.xMax, r.y, t, r.height), c);
        }

        static string K(string id) { return "<color=#ffd76a><b>" + Keys.Name(id) + "</b></color>"; }

        void TutText(out string title, out string body)
        {
            string E = K("interact");
            switch (tutStep)
            {
                case 0:
                    title = L.T("새 행성에 온 걸 환영해요!");
                    body = L.T("우리는 고향 별을 잃은 <b>변신 이주민</b>이에요. 모선이 찾은 이 행성에서 어떤 종족 몸이 살기 좋은지, 판마다 다른 종족으로 변신해 버텨 보는 <b>적응 테스트</b> 중이죠.\n\n") +
                           L.T("정착권은 한정! 목표는 <b>미사일로 상대 기지를 전부 부수고 마지막까지 버티기</b>예요. 시간제한은 없어요.\n\n") +
                           L.T("캐기 → 팔기 → 코인으로 미사일. 이 순서만 알면 돼요. 하나씩 같이 해 봐요.\n") +
                           L.T("<color=#9a92b8>(튜토리얼 동안 봇은 한동안 미사일을 안 쏴요)</color>");
                    return;
                case 1:
                    title = L.T("1. 움직이기");
                    body = K("forward") + K("turnLeft") + K("back") + K("turnRight") + L.T(" 로 걸어요 (보는 쪽이 앞).\n") +
                           L.T("마우스를 움직이면 시점, 휠은 확대. 버튼을 누를 땐 Alt.\n") + K("run") + L.T(" 달리기, ") + K("jump") + L.T(" 점프.\n\n조금 걸어 보세요.");
                    return;
                case 2:
                    title = L.T("2. 광산으로 가기");
                    body = L.T("화살표를 따라 <b>광산</b>으로 가요. 입구의 빛나는 발판 위에서 ") + E + L.T(" 를 누르면 들어가요.\n") +
                           L.T("<color=#9a92b8>막히면 ") + K("map") + L.T(" 큰 지도로 위치를 봐요</color>");
                    return;
                case 3:
                    title = L.T("3. 슬롯 드릴 돌리기");
                    body = L.T("슬롯 기계 앞에서 ") + E + " → " + K("spin") + L.T(" 로 돌려요.\n") +
                           L.T("· 3개 같으면 <b>대박</b> (그 광석 9개)\n· 2개 같으면 그 광석 2개\n· 다 다르면 돌멩이 2개\n") +
                           L.T("드릴 충전이 있어야 돌아가요. 시간이 지나면 다시 차요.");
                    return;
                case 4:
                    title = L.T("4. 상인에게 팔기");
                    body = L.T("캔 광석을 <b>상인 가게</b>에서 코인으로 바꿔요.\n") +
                           L.T("많이 팔린 광석은 <b>시세가 내려가고</b>, 안 팔리면 천천히 회복돼요. 언제 팔지가 머리싸움!");
                    return;
                case 5:
                    title = L.T("5. 단축칸 (손에 드는 것)");
                    body = L.T("화면 아래 칸들이 단축칸이에요. 숫자키 ") + K("hot1") + "~" + K("hot9") + L.T(" 로 손에 들 걸 바꿔요.\n") +
                           L.T("· 채굴 드릴: 황무지 광석·노천 광맥·유성 덩이 옆에서 ") + Keys.Name("drill") + L.T(" 꾹 = 직접 캐기\n· 탐사 삽: 황무지 탐사지점에서 빠르게 캐기\n") +
                           L.T("상인 가게에서 산 탈것도 여기 들어가요. ") + K("bag") + L.T(" 는 가방.\n\n숫자키를 눌러 보세요.");
                    return;
                case 6:
                    title = L.T("6. 산소 (중요!)");
                    body = L.T("왼쪽 위 <b>산소</b>는 마을에서도 계속 닳고, 바깥 황무지에선 더 빨리 닳아요.\n") +
                           L.T("0이 되면 기지로 끌려가서 <b>한참 못 움직여요</b>.\n\n") +
                           L.T("<b>내 기지</b>에 가면 산소가 충전돼요. 지금 기지로 가 보세요.");
                    return;
                case 7:
                    title = L.T("7. 내 기지 지키기");
                    body = L.T("오른쪽 위가 모두의 <b>기지 체력</b>이에요. ") + Cfg.BaseHP + L.T("에서 시작, 0이 되면 탈락.\n") +
                           L.T("탈락하면 끝날 때까지 관전해요 (Tab으로 사람 바꾸기).\n\n") +
                           L.T("기지 <b>수리는 없어요</b>. 한 번 깎인 체력은 돌아오지 않으니, 먼저 코인을 모아 쏘는 게 이기는 길!");
                    return;
                case 8:
                    title = L.T("8. 미사일 쏘기");
                    body = "<b>" + Cfg.MissileCost + L.T("코인</b>이 모이면 <b>상인 가게</b>(물건 사기)에서 미사일을 사고, <b>발사 관제실</b>에 가서 쏴요. 상대 기지 -") + Cfg.MissileDmg + ".\n" +
                           L.T("한 번 쏘면 ") + (int)Cfg.MissileCool + L.T("초 기다려야 해요. 15분 뒤엔 피해 ×2, 25분 뒤엔 ×3.\n\n") +
                           L.T("지금 코인: <b>") + me.coins + " / " + Cfg.MissileCost + "</b>" + (me.MissileStock > 0 ? L.T("  <color=#7dffa8>미사일 있음! 발사 관제실로</color>") : me.coins < Cfg.MissileCost ? L.T("  <color=#9a92b8>(더 캐서 팔고 와요)</color>") : L.T("  <color=#7dffa8>상인 가게에서 살 수 있어요!</color>"));
                    return;
                default:
                    title = L.T("준비 끝!");
                    body = L.T("나머지는 해 보면서 익혀요:\n") +
                           L.T("· <b>유성</b>: 가끔 떨어져요. 드릴로 먼저 캐는 사람이 임자. 아주 가끔 <b>황금 유성</b>은 코인 대박!\n") +
                           L.T("· <b>시세 폭등</b>: 가끔 광석 하나가 잠깐 ") + (int)Luck.SpikeMul + L.T("배! 기계족은 다음 폭등을 미리 알아요\n") +
                           L.T("· <b>정체불명 원석</b>: 황무지의 보라색 바위. 드릴로 깨면 코인·보석·미사일… 가끔 독가스나 폭발\n") +
                           L.T("· <b>대박 미사일</b>: 쏠 때 가끔 피해 ") + Luck.CritMul + L.T("배\n") +
                           L.T("· <b>상인 가게</b>(모선 보급관): 지정 미사일(상대 고르기)·큰 미사일·방어막·산소팩·탈것도 팔아요\n") +
                           L.T("· <b>연구소</b>(모선 과학팀): 연구원 뽑기 (채굴 연구원은 기지에서 자동 채굴) · 운빨 강화\n") +
                           L.T("· <b>베팅 라운지</b>: 대기 이주민들의 내기판. 룰렛·주사위·우승자 베팅\n") +
                           L.T("· 친구와 할 땐 <b>말로 협상</b>하는 게 핵심! 슬롯은 운, 승부는 말빨");
                    return;
            }
        }

        // OnGUI 에서 부름
        void DrawTutorial()
        {
            if (!tutOn || me == null || keyMenuOpen) return;
            string title, body;
            TutText(out title, out body);

            // 갈 곳 화살표 + 화면 UI 짚기 (창이 열려 있지 않을 때)
            if (!panelOpen && !bigMap && !menuOpen)
            {
                switch (tutStep)
                {
                    case 2: TutPoint(L.T("광산"), "", L.T("광산 입구")); break;
                    case 3: TutPoint(L.T("광산"), L.T("슬롯 드릴"), L.T("광산 입구")); break;
                    case 4: TutPoint(L.T("상인 가게"), L.T("상인에게"), L.T("상인 가게")); break;
                    case 5: { float hs = 54f, hw = HotbarSize * hs + (HotbarSize - 1) * 6f; TutRing(new Rect(VW / 2 - hw / 2 - 8, VH - hs - 48f, hw + 16, hs + 16)); break; }
                    case 6:
                        TutRing(new Rect(14, 54, 250, 36));
                        if (me.room != null) EdgeMarker(me.room.c + new Vector3(0, 2.5f, -me.room.hd + 1.2f), L.T("▼ 밖으로 나가기 (") + Keys.Name("interact") + ")", CAccent, DB.Hex(0x2a1700));
                        else EdgeMarker(me.site.pos + Vector3.up * 4f, L.T("▼ 내 기지 ") + Mathf.RoundToInt(U.DistXZ(me.pos, me.site.pos)) + "m", CAccent, DB.Hex(0x2a1700));
                        break;
                    case 7: TutRing(new Rect(VW - 284, 14, 270, 30 + players.Count * 40)); break;
                    case 8:
                        if (me.MissileStock > 0) TutPoint(L.T("발사 관제실"), L.T("미사일 발사"), L.T("발사 관제실"));
                        else if (me.coins >= me.MissileCost) TutPoint(L.T("상인 가게"), L.T("상인에게"), L.T("상인 가게 (미사일 사기)"));
                        break;
                }
            }

            // 창(슬롯/상인 등)이 열려 있으면 작게 한 줄만
            if (panelOpen)
            {
                string tip = tutStep == 3 ? K("spin") + L.T(" 또는 버튼으로 돌려요!") : tutStep == 4 ? L.T("팔 광석을 골라 팔아 보세요") : tutStep == 8 ? (panel == PanelType.Merchant ? L.T("'물건 사기'에서 미사일을 사요") : L.T("골라서 발사!")) : title;
                var st = St(sLabel, size: 15, align: TextAnchor.MiddleCenter, wrap: false, rich: true);
                Vector2 sz = st.CalcSize(new GUIContent(L.T("튜토리얼 · ") + tip));
                Rect tr = new Rect(VW - sz.x - 44, 10, sz.x + 30, 30);
                Fill(tr, CAccent, 15f);
                Fill(new Rect(tr.x + 2, tr.y + 2, tr.width - 4, tr.height - 4), new Color(0.08f, 0.07f, 0.16f, 0.95f), 13f);
                GUI.Label(tr, L.T("튜토리얼 · ") + tip, st);
                return;
            }
            if (bigMap || menuOpen) return;

            // 오른쪽 안내 상자 (기지 체력판 아래)
            float w = 340f, x = VW - w - 14f, y = 14f + 30f + players.Count * 40f + 26f;
            var bs = St(sSmall, size: 14, wrap: true, rich: true, col: Color.white);
            float bh = bs.CalcHeight(new GUIContent(body), w - 28f);
            Rect r = new Rect(x, y, w, bh + 104f);
            Fill(r, CAccent, 14f);
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.09f, 0.08f, 0.18f, 0.96f), 12f);
            GUI.Label(new Rect(r.x + 14, r.y + 8, w - 100, 20), "<color=" + Hx(CDim) + L.T(">튜토리얼 ") + Mathf.Min(tutStep, TutLast) + "/" + (TutLast - 1) + "</color>", St(sSmall, size: 12));
            GUI.Label(new Rect(r.x + 14, r.y + 24, w - 28, 28), "<b>" + title + "</b>", St(sBig, size: 19, wrap: false, rich: true));
            GUI.Label(new Rect(r.x + 14, r.y + 56, w - 28, bh), body, bs);

            // 진행 점
            for (int i = 1; i < TutLast; i++)
                Fill(new Rect(r.xMax - 14 - (TutLast - i) * 13, r.y + 12, 9, 9), i < tutStep ? CGood : i == tutStep ? CAccent : CEdge, 4.5f);

            GUILayout.BeginArea(new Rect(r.x + 14, r.yMax - 42, w - 28, 34));
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (tutStep == 0) { if (Btn(L.T("시작하기 [Enter]"), true, true, GUILayout.Width(150), GUILayout.Height(28))) TutGo(1); }
            else if (tutStep == 7) { if (Btn(L.T("다음 [Enter]"), true, true, GUILayout.Width(120), GUILayout.Height(28))) TutGo(8); }
            else if (tutStep == 8) { if (Btn(L.T("나중에 쏠게요 [Enter]"), true, false, GUILayout.Width(170), GUILayout.Height(28))) TutGo(9); }
            else if (tutStep >= TutLast) { if (Btn(L.T("끝내기 [Enter]"), true, true, GUILayout.Width(130), GUILayout.Height(28))) TutGo(TutLast + 1); }
            else if (tutT > 40f) { if (Btn(L.T("이 단계 넘기기"), true, false, GUILayout.Width(120), GUILayout.Height(28))) TutGo(tutStep + 1); } // 오래 막히면 넘길 수 있게
            if (tutStep < TutLast && Btn(L.T("튜토리얼 끄기"), true, false, GUILayout.Width(110), GUILayout.Height(28))) { TutFinish(); Toast(L.T("튜토리얼을 껐어요. 홈의 '튜토리얼'에서 다시 볼 수 있어요")); }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
