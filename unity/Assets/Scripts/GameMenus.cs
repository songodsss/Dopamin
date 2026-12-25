using UnityEngine;

namespace Dopamin
{
    // 홈 화면, 큰 지도, 일시정지 메뉴
    public partial class Game
    {
        bool homeHelp;

        // 건물 안이면 그 건물 위치를 지도에 찍음
        static Vector3 MapPos(Miner p) { return p.room != null ? p.room.site : p.pos; }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- 홈 화면 ----------
        void DrawHome()
        {
            if (cosOpen) { DrawCosRoom(); return; } // 꾸미기 방 (GameCos.cs)
            if (InLobby) { DrawNetLobby(); return; } // 모선 대기실 (온라인/혼자 하기): 3D 방이 배경 (MothershipLobby.cs)
            // 배경: 유저가 뽑은 제미나이 광장 그림 (12종족 + 별하늘). 없으면 3D 광장이 보임
            if (homeBg == null) homeBg = Resources.Load<Texture2D>("home_bg");
            if (homeBg != null) DrawHomeAlive(); // 별똥별/행성/표정/불꽃 (HomeAlive.cs)
            // 아래쪽만 어둡게 (버튼 잘 보이게, 종족들은 가리지 않게)
            for (int i = 0; i < 10; i++)
                Fill(new Rect(0, VH * (0.72f + i * 0.028f), VW, VH * 0.028f + 1), new Color(0.06f, 0.05f, 0.13f, 0.07f * i));
            Fill(new Rect(0, VH * 0.995f, VW, VH * 0.01f), new Color(0.06f, 0.05f, 0.13f, 0.7f));
            Fill(new Rect(0, 0, VW, VH * 0.08f), new Color(0.06f, 0.05f, 0.13f, 0.2f));

            float bob = Mathf.Sin(T * 2f) * 4f;
            var title = new GUIStyle(sHuge) { fontSize = 92 };
            Color old = GUI.color;
            GUI.color = new Color(0.16f, 0.09f, 0.0f, 0.75f);
            GUI.Label(new Rect(4, VH * 0.12f + 5 + bob, VW, 120), L.Title, title);
            GUI.color = CAccent;
            GUI.Label(new Rect(0, VH * 0.12f + bob, VW, 120), L.Title, title);
            GUI.color = old;
            GUI.Label(new Rect(0, VH * 0.12f + 112, VW, 30), "<color=" + Hx(CDim) + L.T(">변신 이주민들의 새 행성 적응 테스트 · 슬롯은 운, 승부는 말빨</color>"), new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 20 });

            // 버튼 배치 (유저 2026-12-09): 같은 결인 "게임 시작"/"친구와 플레이"는 가운데 아래에 세로로 크게,
            // 나머지 메뉴는 오른쪽 아래 구석에 작게 세로로. 종족들이 서 있는 가운데는 가리지 않음
            var big = new GUIStyle(sBtnPri) { fontSize = 26, padding = new RectOffset(14, 14, 12, 12) };
            var big2 = new GUIStyle(sBtnPri) { fontSize = 23, padding = new RectOffset(14, 14, 10, 10) };
            float bw = 340f, by = VH - 190f;
            if (GUI.Button(new Rect(VW / 2 - bw / 2, by, bw, 66), L.T("게임 시작"), big)) { Sfx.Tick(); tutForce = false; soloLobby = true; homeHelp = false; } // 혼자 하기도 모선 대기실부터 (MothershipLobby.cs)
            if (GUI.Button(new Rect(VW / 2 - bw / 2, by + 78, bw, 58), L.T("친구와 플레이"), big2)) { Sfx.Tick(); netLobby = true; soloLobby = false; homeHelp = false; }
            GUI.Label(new Rect(VW / 2 - bw / 2, by + 140, bw, 22), "<color=" + Hx(CDim) + L.T(">혼자 컴퓨터와 · 친구 방 만들기/코드로 참가</color>"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = 13 });

            var nrm = new GUIStyle(sBtn) { fontSize = 16, padding = new RectOffset(10, 10, 6, 6), richText = true };
            string[] labels = { L.T("꾸미기  <color=#fff38a>★ ") + Cos.Shards + "</color>", homeHelp ? L.T("게임 방법 닫기") : L.T("게임 방법"), L.T("튜토리얼") + (TutDone ? "" : "  <color=#fff38a>NEW</color>"), L.T("설정"), L.T("나가기") };
            float sw = 190f, sh = 40f, gap = 8f, sx = VW - sw - 22f, sy = VH - 22f - labels.Length * (sh + gap) + gap;
            for (int i = 0; i < labels.Length; i++)
            {
                if (!GUI.Button(new Rect(sx, sy + i * (sh + gap), sw, sh), labels[i], nrm)) continue;
                Sfx.Tick();
                switch (i)
                {
                    case 0: OpenCos(); break;
                    case 1: homeHelp = !homeHelp; break;
                    case 2: tutForce = true; OpenSoloPick(); break; // Tutorial.cs
                    case 3: OpenSettings(); homeHelp = false; break;
                    case 4: QuitGame(); break;
                }
            }

            if (homeHelp)
            {
                float w = Mathf.Min(700f, VW - 440f);
                string help =
                    L.T("<b>이주 적응 테스트</b>: 고향 별을 잃은 우리는 변신 이주민! 판마다 다른 종족으로 변신해 새 행성에서 살아 봐요\n") +
                    L.T("<b>목표</b>: 정착권은 한정! 미사일로 상대 기지를 전부 부수고 끝까지 버티기. 시간제한 없음\n") +
                    L.T("기지 체력 ") + Cfg.BaseHP + L.T(", 0이 되면 탈락 (그 뒤엔 관전)\n\n") +
                    L.T("1. <b>광산</b>에 들어가 슬롯 드릴로 광석 캐기\n") +
                    L.T("2. <b>상인 가게</b>(모선 보급관)에서 팔기 (많이 팔리면 시세가 내려가요)\n") +
                    L.T("3. <b>발사 관제실</b> 전투 슬롯에서 미사일 뽑아 쏘기, 코인으로 <b>연구소</b> 연구원 뽑기(채굴 연구원은 기지에서 자동 채굴)·운빨 강화, <b>베팅 라운지</b> 도박\n") +
                    L.T("4. 산소는 계속 닳아요. <b>내 기지</b>에서 충전\n") +
                    L.T("5. 유성이 떨어지면 드릴(") + Keys.Name("drill") + L.T(" 꾹)로 먼저 캐는 사람이 임자\n\n") +
                    "<color=" + Hx(CDim) + ">" + Controls + "</color>";
                // 글이 길어도(영어) 아래 버튼과 안 겹치고 안 잘리게 높이를 글에 맞춤
                float hMax = VH - 190f - 14f - 60f;
                var hst = FitH(help, sLabel, w - 44, hMax - 32);
                float hh = Mathf.Min(hMax, hst.CalcHeight(Tmp(help), w - 44) + 34);
                Rect r = new Rect(VW / 2 - w / 2, Mathf.Min(VH * 0.24f + 60, VH - 190f - 14f - hh), w, hh);
                Box(r);
                GUI.Label(new Rect(r.x + 22, r.y + 16, r.width - 44, r.height - 30), help, hst);
            }
            if (!homeHelp) DrawDailyBox(); // 오늘의 미션 (Daily.cs)
            GUI.Label(new Rect(14, VH - 28, 400, 22), L.T("프로토타입"), sSmall);
        }

        // ---------- 큰 지도 ----------
        // 2026-12-09 유저: "지도에 어디가 뭔지 그림으로라도, 이름이 나오면 베스트"
        //  → 건물·탐사지점·지역마다 3D 아이콘 + 이름표, 지역은 색 동그라미로 범위 표시.
        //    마을은 좁아서 이름이 겹치니 오른쪽에 "마을 확대" 창을 따로 그림 (화면이 좁으면 큰 지도에 바로 이름)
        void DrawBigMap()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.8f));
            float S = Mathf.Min(VH - 110f, VW - 80f);
            float Si = Mathf.Min(S * 0.62f, VW - S - 90f);
            bool inset = Si >= 240f;
            float total = S + (inset ? 30f + Si : 0f);
            Rect r = new Rect(VW / 2 - total / 2, 60, S, S);
            GUI.Label(new Rect(0, 16, VW, 36), L.T("지도  <size=14><color=") + Hx(CDim) + L.T(">M 또는 Esc 로 닫기</color></size>"), new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter, richText = true });
            Fill(r, CEdge, S / 2);
            Fill(new Rect(r.x + 3, r.y + 3, S - 6, S - 6), DB.Hex(0x5a3040), S / 2 - 3);
            float c = S / 2, sc = (S / 2 - 14) / Cfg.WorldR;
            float vr = Cfg.VillageR * sc;
            System.Func<float, float, Vector2> P = (x, z) => new Vector2(r.x + c + x * sc, r.y + c - z * sc);
            System.Action<Vector2, float, Color> Dot = (p, rad, col) => Fill(new Rect(p.x - rad, p.y - rad, rad * 2, rad * 2), col, rad);
            var tag = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, font = fontT, fontSize = 14 };
            System.Action<Vector2, string, Color, float> Tag = (p, text, col, dy) =>
            {
                tag.normal.textColor = col;
                Vector2 sz = tag.CalcSize(new GUIContent(text));
                Rect tr = new Rect(p.x - sz.x / 2 - 6, p.y + dy, sz.x + 12, 20);
                Fill(tr, new Color(0.08f, 0.07f, 0.16f, 0.88f), 10f);
                GUI.Label(tr, text, tag);
            };
            var regTag = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, font = fontT, fontSize = 13, richText = true };
            var hintSt = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 11, wordWrap = false };

            // 황무지 지역: 색 동그라미 + 지역 이름 (동그라미 위쪽)
            foreach (var g in Region.All)
            {
                Color rc = RegionCol(g.id);
                var gp = P(g.x, g.z); float gr = g.r * sc;
                Fill(new Rect(gp.x - gr, gp.y - gr, gr * 2, gr * 2), new Color(rc.r, rc.g, rc.b, 0.16f), gr);
                GUI.Label(new Rect(gp.x - 80, gp.y - gr + 2, 160, 18), "<color=" + Hx(rc) + "><b>" + g.name + "</b></color>", regTag);
            }
            // 마을
            Fill(new Rect(r.x + c - vr, r.y + c - vr, vr * 2, vr * 2), DB.Hex(0x8a5a5a), vr);
            GUI.Label(new Rect(r.x, r.y + 30, S, 20), "<color=" + Hx(CDim) + L.T(">황무지 (산소 빨리 닳음)</color>"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            // 탐사지점: 아이콘 + 이름 + 얻는 것
            foreach (var s in spots)
            {
                var p = P(s.x, s.z);
                bool cd = s.cd > 0f;
                MapIconAt(p, s.id, 34f, RegionCol(s.id), cd);
                Tag(p, s.name + (cd ? " (" + Mathf.CeilToInt(s.cd) + L.T("초)") : ""), cd ? CDim : Color.white, 19f);
                GUI.Label(new Rect(p.x - 110, p.y + 40, 220, 18), "<color=" + Hx(CDim) + ">" + SpotHint(s.id) + "</color>", hintSt);
            }
            // 탐사지점이 없는 지역(용암/사구)도 가운데에 아이콘
            foreach (var g in Region.All)
            {
                bool hasSpot = false;
                foreach (var s in spots) if (s.id == g.id) { hasSpot = true; break; }
                if (hasSpot) continue;
                var p = P(g.x, g.z);
                MapIconAt(p, g.id, 34f, RegionCol(g.id));
                GUI.Label(new Rect(p.x - 110, p.y + 20, 220, 18), "<color=" + Hx(CDim) + ">" + (g.id == "lava" ? L.T("흑요석(금·에메랄드·다이아) · 산소 조심") : L.T("보물 상자 · 유사 조심")) + "</color>", hintSt);
            }

            // 마을 건물: 확대 창이 있으면 큰 지도엔 작은 아이콘만, 없으면 이름까지
            for (int i = 0; i < Sites.Length; i++)
            {
                var p = P(Sites[i].x, Sites[i].z);
                MapIconAt(p, SiteIconIds[i], inset ? 20f : 28f, DB.Hex(0xffe0a8));
                if (!inset) Tag(p, SiteNames[i], DB.Hex(0xffe0a8), 15f);
            }
            if (inset) GUI.Label(new Rect(r.x + c - 60, r.y + c - vr - 20, 120, 18), "<color=" + Hx(DB.Hex(0xffe0a8)) + L.T("><b>마을</b> (오른쪽 확대 →)</color>"), regTag);
            else GUI.Label(new Rect(r.x, r.y + c - vr + 6, S, 20), "<color=" + Hx(CDim) + L.T(">마을</color>"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            if (me.SeesMeteor) foreach (var ck in chunks) Dot(P(ck.t.position.x, ck.t.position.z), ck.big ? 6f : 4f, DB.Hex(0xff5a2a));
            if (meteorIntel) { Vector2 mi = PeekMeteor(); var mp_ = P(mi.x, mi.y); Dot(mp_, 9f, DB.Hex(0xff8cf0)); Dot(mp_, 5f, DB.Hex(0x2a0a2a)); Tag(mp_, L.T("예언된 유성"), DB.Hex(0xff8cf0), 7f); }
            RaceMapMarks((x, z) => P(x, z), (pt, rad, col) => Dot(pt, rad, col), 1.6f);
            LuckMapMarks((x, z) => P(x, z), (pt, rad, col) => Dot(pt, rad, col), 1.6f); // 황금 유성 / 정체불명 원석
            foreach (var p in players)
            {
                Vector2 bp = P(p.site.pos.x, p.site.pos.z);
                Fill(new Rect(bp.x - 6, bp.y - 6, 12, 12), p.dead ? new Color(0.3f, 0.3f, 0.3f) : p.race.col, 2f);
                if (!inset) Tag(bp, p == me ? L.T("내 기지") : p.name + L.T(" 기지"), p.race.col, 7f);
            }
            foreach (var p in players)
            {
                if (p == me) continue;
                var w = MapPos(p);
                Dot(P(w.x, w.z), 5f, p.race.col);
            }
            Vector3 mw = MapPos(me);
            Vector2 mp = P(mw.x, mw.z);
            Dot(mp, 9f, DB.Hex(0x2a1700));
            Dot(mp, 7.5f, CAccent);
            float yr = me.room != null ? 0f : me.yaw * Mathf.Deg2Rad;
            Dot(mp + new Vector2(Mathf.Sin(yr), -Mathf.Cos(yr)) * 13f, 3f, Color.white);
            GUI.Label(new Rect(mp.x - 40, mp.y - 30, 80, 20), L.T("<b>나</b>"), new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 14 });

            if (inset) DrawVillageInset(new Rect(r.xMax + 30, r.y + (S - Si) / 2, Si, Si), Tag, Dot);
        }

        // 마을 확대 창: 건물 아이콘 + 이름, 기지 이름, 사람들
        void DrawVillageInset(Rect r, System.Action<Vector2, string, Color, float> Tag, System.Action<Vector2, float, Color> Dot)
        {
            float S = r.width, c = S / 2;
            float R = Cfg.VillageR + 6f, sc = (S / 2 - 10) / R;
            GUI.Label(new Rect(r.x, r.y - 26, S, 22), L.T("<b>마을 확대</b>"), new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 16 });
            Fill(r, CEdge, S / 2);
            Fill(new Rect(r.x + 3, r.y + 3, S - 6, S - 6), DB.Hex(0x5a3040), S / 2 - 3);
            float vr = Cfg.VillageR * sc;
            Fill(new Rect(r.x + c - vr, r.y + c - vr, vr * 2, vr * 2), DB.Hex(0x8a5a5a), vr);
            System.Func<float, float, Vector2> P = (x, z) => new Vector2(r.x + c + x * sc, r.y + c - z * sc);
            System.Func<Vector2, bool> In = p => (p - new Vector2(r.x + c, r.y + c)).magnitude < S / 2 - 4;
            float ic = Mathf.Clamp(S * 0.12f, 34f, 54f);
            for (int i = 0; i < Sites.Length; i++)
            {
                var p = P(Sites[i].x, Sites[i].z);
                MapIconAt(p, SiteIconIds[i], ic, DB.Hex(0xffe0a8));
                Tag(p, SiteNames[i], DB.Hex(0xffe0a8), ic / 2 + 2f);
            }
            foreach (var p in players)
            {
                Vector2 bp = P(p.site.pos.x, p.site.pos.z);
                if (!In(bp)) continue;
                Fill(new Rect(bp.x - 8, bp.y - 8, 16, 16), p.dead ? new Color(0.3f, 0.3f, 0.3f) : p.race.col, 3f);
                Tag(bp, p == me ? L.T("내 기지") : p.name + L.T(" 기지"), p.race.col, 9f);
            }
            foreach (var p in players)
            {
                var w = MapPos(p);
                var pp = P(w.x, w.z);
                if (!In(pp)) continue;
                if (p == me)
                {
                    Dot(pp, 8f, DB.Hex(0x2a1700)); Dot(pp, 6.5f, CAccent);
                    float yr = me.room != null ? 0f : me.yaw * Mathf.Deg2Rad;
                    Dot(pp + new Vector2(Mathf.Sin(yr), -Mathf.Cos(yr)) * 12f, 2.5f, Color.white);
                }
                else Dot(pp, 5f, p.race.col);
            }
        }

        // ---------- 탈락 후 관전 ----------
        void DrawSpectate()
        {
            var t = CamTarget();
            float w = Mathf.Min(760f, VW - 40f);
            Rect r = new Rect(VW / 2 - w / 2, VH - 190, w, 64);
            Box(r);
            GUILayout.BeginArea(new Rect(r.x + 12, r.y + 10, r.width - 24, r.height - 16));
            GUILayout.BeginHorizontal();
            GUILayout.Label("<color=" + Hx(CBad) + L.T("><b>탈락</b></color> · 관전: <b>") + (t == me ? "-" : t.name) + "</b>", sLabel, GUILayout.Width(200));
            if (Btn("◀", true, false, GUILayout.Width(44))) specIdx--;
            if (Btn("▶", true, false, GUILayout.Width(44))) specIdx++;
            if (!Net.Online && Btn(Time.timeScale > 1f ? L.T("보통 속도") : L.T("빨리 감기 ×3"), true, false, GUILayout.Width(164))) Time.timeScale = Time.timeScale > 1f ? 1f : 3f;
            if (Btn(L.T("홈으로"), true, false, GUILayout.Width(90))) Restart();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // ---------- 일시정지 메뉴 ----------
        void DrawPauseMenu()
        {
            if (playersView && Net.Online) { DrawPlayersMenu(); return; } // 음성 음소거/신고 (VoicePlayers.cs)
            playersView = false;
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.7f));
            float w = 320f;
            bool on = Net.Online;
            float h = on ? 492f : 428f;
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x, r.y + 18, w, 40), Net.Online ? L.T("메뉴 (게임은 계속돼요)") : L.T("일시정지"), new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter, fontSize = Net.Online ? 22 : 30 });
            var nrm = new GUIStyle(sBtn) { fontSize = 19, padding = new RectOffset(14, 14, 10, 10) };
            float by = r.y + 80;
            if (GUI.Button(new Rect(r.x + 30, by, w - 60, 52), L.T("계속하기"), sBtnPri)) { Sfx.Tick(); menuOpen = false; }
            by += 64;
            if (on) { if (GUI.Button(new Rect(r.x + 30, by, w - 60, 52), L.T("플레이어 (음소거·신고)"), nrm)) { Sfx.Tick(); playersView = true; playersNote = ""; } by += 64; }
            if (GUI.Button(new Rect(r.x + 30, by, w - 60, 52), L.T("설정"), nrm)) { Sfx.Tick(); OpenSettings(); }
            by += 64;
            float hw = (w - 72) / 2f;
            if (GUI.Button(new Rect(r.x + 30, by, hw, 52), L.T("사진 모드"), nrm)) { Sfx.Tick(); menuOpen = false; PhotoEnter(); } // PhotoMode.cs
            if (GUI.Button(new Rect(r.x + 42 + hw, by, hw, 52), L.T("버그 신고"), nrm)) { Sfx.Tick(); BugStart(); } // BugReport.cs
            by += 64;
            if (GUI.Button(new Rect(r.x + 30, by, w - 60, 52), L.T("홈 화면으로"), nrm)) { Sfx.Tick(); Restart(); }
            by += 64;
            if (GUI.Button(new Rect(r.x + 30, by, w - 60, 52), L.T("게임 끄기"), nrm)) QuitGame();
        }
    }
}
