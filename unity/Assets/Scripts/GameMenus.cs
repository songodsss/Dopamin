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
            GUI.Label(new Rect(4, VH * 0.12f + 5 + bob, VW, 120), "잭팟 서바이벌", title);
            GUI.color = CAccent;
            GUI.Label(new Rect(0, VH * 0.12f + bob, VW, 120), "잭팟 서바이벌", title);
            GUI.color = old;
            GUI.Label(new Rect(0, VH * 0.12f + 112, VW, 30), "<color=" + Hx(CDim) + ">변신 이주민들의 새 행성 적응 테스트 · 슬롯은 운, 승부는 말빨</color>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 20 });

            // 버튼 배치 (유저 2026-12-09): 같은 결인 "게임 시작"/"친구와 플레이"는 가운데 아래에 세로로 크게,
            // 나머지 메뉴는 오른쪽 아래 구석에 작게 세로로. 종족들이 서 있는 가운데는 가리지 않음
            var big = new GUIStyle(sBtnPri) { fontSize = 26, padding = new RectOffset(14, 14, 12, 12) };
            var big2 = new GUIStyle(sBtnPri) { fontSize = 23, padding = new RectOffset(14, 14, 10, 10) };
            float bw = 340f, by = VH - 190f;
            if (GUI.Button(new Rect(VW / 2 - bw / 2, by, bw, 66), "게임 시작", big)) { Sfx.Tick(); tutForce = false; soloLobby = true; homeHelp = false; } // 혼자 하기도 모선 대기실부터 (MothershipLobby.cs)
            if (GUI.Button(new Rect(VW / 2 - bw / 2, by + 78, bw, 58), "친구와 플레이", big2)) { Sfx.Tick(); netLobby = true; soloLobby = false; homeHelp = false; }
            GUI.Label(new Rect(VW / 2 - bw / 2, by + 140, bw, 22), "<color=" + Hx(CDim) + ">혼자 컴퓨터와 · 친구 방 만들기/코드로 참가</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = 13 });

            var nrm = new GUIStyle(sBtn) { fontSize = 16, padding = new RectOffset(10, 10, 6, 6), richText = true };
            string[] labels = { "꾸미기  <color=#fff38a>★ " + Cos.Shards + "</color>", homeHelp ? "게임 방법 닫기" : "게임 방법", "튜토리얼" + (TutDone ? "" : "  <color=#fff38a>NEW</color>"), "설정", "나가기" };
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
                float w = Mathf.Min(560f, VW - 40f);
                Rect r = new Rect(VW / 2 - w / 2, VH * 0.24f + 60, w, 300);
                Box(r);
                GUI.Label(new Rect(r.x + 22, r.y + 16, r.width - 44, r.height - 30),
                    "<b>이주 적응 테스트</b>: 고향 별을 잃은 우리는 변신 이주민! 판마다 다른 종족으로 변신해 새 행성에서 살아 봐요\n" +
                    "<b>목표</b>: 정착권은 한정! 미사일로 상대 기지를 전부 부수고 끝까지 버티기. 시간제한 없음\n" +
                    "기지 체력 " + Cfg.BaseHP + ", 0이 되면 탈락 (모선에서 관전하면서 베팅 가능)\n\n" +
                    "1. <b>광산</b>에 들어가 슬롯 드릴로 광석 캐기\n" +
                    "2. <b>상인 가게</b>(모선 보급관)에서 팔기 (많이 팔리면 시세가 내려가요)\n" +
                    "3. 코인으로 <b>발사 관제실</b> 미사일, <b>연구소</b> 연구원 뽑기(채굴 연구원은 기지에서 자동 채굴)·운빨 강화, <b>베팅 라운지</b> 도박\n" +
                    "4. 산소는 계속 닳아요. <b>내 기지</b>에서 충전\n" +
                    "5. 유성이 떨어지면 드릴(" + Keys.Name("drill") + " 꾹)로 먼저 캐는 사람이 임자\n\n" +
                    "<color=" + Hx(CDim) + ">" + Controls + "</color>", sLabel);
            }
            GUI.Label(new Rect(14, VH - 28, 400, 22), "프로토타입", sSmall);
        }

        // ---------- 큰 지도 ----------
        void DrawBigMap()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.75f));
            float S = Mathf.Min(VH - 110f, VW - 80f);
            Rect r = new Rect(VW / 2 - S / 2, 60, S, S);
            GUI.Label(new Rect(0, 16, VW, 36), "지도  <size=14><color=" + Hx(CDim) + ">M 또는 Esc 로 닫기</color></size>", new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter, richText = true });
            Fill(r, CEdge, S / 2);
            Fill(new Rect(r.x + 3, r.y + 3, S - 6, S - 6), DB.Hex(0x5a3040), S / 2 - 3);
            float c = S / 2, sc = (S / 2 - 14) / Cfg.WorldR;
            float vr = Cfg.VillageR * sc;
            Fill(new Rect(r.x + c - vr, r.y + c - vr, vr * 2, vr * 2), DB.Hex(0x8a5a5a), vr);
            System.Func<float, float, Vector2> P = (x, z) => new Vector2(r.x + c + x * sc, r.y + c - z * sc);
            System.Action<Vector2, float, Color> Dot = (p, rad, col) => Fill(new Rect(p.x - rad, p.y - rad, rad * 2, rad * 2), col, rad);
            var tag = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, font = fontT, fontSize = 14 };
            System.Action<Vector2, string, Color> Tag = (p, text, col) =>
            {
                tag.normal.textColor = col;
                Vector2 sz = tag.CalcSize(new GUIContent(text));
                Rect tr = new Rect(p.x - sz.x / 2 - 6, p.y + 7, sz.x + 12, 20);
                Fill(tr, new Color(0.08f, 0.07f, 0.16f, 0.85f), 10f);
                GUI.Label(tr, text, tag);
            };
            GUI.Label(new Rect(r.x, r.y + c - vr + 6, S, 20), "<color=" + Hx(CDim) + ">마을</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(r.x, r.y + 30, S, 20), "<color=" + Hx(CDim) + ">황무지 (산소 빨리 닳음)</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            string[] names = { "광산", "상인 가게", "연구소", "발사 관제실", "베팅 라운지" };
            for (int i = 0; i < Sites.Length; i++) { var p = P(Sites[i].x, Sites[i].z); Dot(p, 6f, DB.Hex(0xffe0a8)); Tag(p, names[i], DB.Hex(0xffe0a8)); }
            foreach (var s in spots)
            {
                var p = P(s.x, s.z);
                Dot(p, 6f, s.cd > 0f ? new Color(1, 1, 1, 0.35f) : Color.white);
                Tag(p, s.name + (s.cd > 0f ? " (" + Mathf.CeilToInt(s.cd) + "초)" : ""), s.cd > 0f ? CDim : Color.white);
                GUI.Label(new Rect(p.x - 110, p.y + 27, 220, 18), "<color=" + Hx(CDim) + ">" + SpotHint(s.id) + "</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 11, wordWrap = false });
            }
            if (me.SeesMeteor) foreach (var ck in chunks) Dot(P(ck.t.position.x, ck.t.position.z), ck.big ? 6f : 4f, DB.Hex(0xff5a2a));
            if (meteorIntel) { Vector2 mi = PeekMeteor(); var mp_ = P(mi.x, mi.y); Dot(mp_, 9f, DB.Hex(0xff8cf0)); Dot(mp_, 5f, DB.Hex(0x2a0a2a)); Tag(mp_, "예언된 유성", DB.Hex(0xff8cf0)); }
            RaceMapMarks((x, z) => P(x, z), (pt, rad, col) => Dot(pt, rad, col), 1.6f);
            LuckMapMarks((x, z) => P(x, z), (pt, rad, col) => Dot(pt, rad, col), 1.6f); // 황금 유성 / 정체불명 원석
            foreach (var p in players)
            {
                Vector2 bp = P(p.site.pos.x, p.site.pos.z);
                Fill(new Rect(bp.x - 7, bp.y - 7, 14, 14), p.race.col, 2f);
                Tag(bp, p == me ? "내 기지" : p.name + " 기지", p.race.col);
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
            GUI.Label(new Rect(mp.x - 40, mp.y - 30, 80, 20), "<b>나</b>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 14 });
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
            GUILayout.Label("<color=" + Hx(CBad) + "><b>탈락</b></color> · 관전: <b>" + (t == me ? "-" : t.name) + "</b>", sLabel, GUILayout.Width(200));
            if (Btn("◀", true, false, GUILayout.Width(44))) specIdx--;
            if (Btn("▶", true, false, GUILayout.Width(44))) specIdx++;
            if (Btn("베팅하기", true, true, GUILayout.Width(110))) { OpenPanel(PanelType.Lounge, true); loungeTab = me.betOn == null ? 2 : 0; }
            if (!Net.Online && Btn(Time.timeScale > 1f ? "보통 속도" : "빨리 감기 ×3", true, false, GUILayout.Width(130))) Time.timeScale = Time.timeScale > 1f ? 1f : 3f;
            if (Btn("홈으로", true, false, GUILayout.Width(90))) Restart();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // ---------- 일시정지 메뉴 ----------
        void DrawPauseMenu()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.7f));
            float w = 320f;
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - 182, w, 364);
            Box(r);
            GUI.Label(new Rect(r.x, r.y + 18, w, 40), Net.Online ? "메뉴 (게임은 계속돼요)" : "일시정지", new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter, fontSize = Net.Online ? 22 : 30 });
            var nrm = new GUIStyle(sBtn) { fontSize = 19, padding = new RectOffset(14, 14, 10, 10) };
            if (GUI.Button(new Rect(r.x + 30, r.y + 80, w - 60, 52), "계속하기", sBtnPri)) { Sfx.Tick(); menuOpen = false; }
            if (GUI.Button(new Rect(r.x + 30, r.y + 144, w - 60, 52), "설정", nrm)) { Sfx.Tick(); OpenSettings(); }
            if (GUI.Button(new Rect(r.x + 30, r.y + 208, w - 60, 52), "홈 화면으로", nrm)) { Sfx.Tick(); Restart(); }
            if (GUI.Button(new Rect(r.x + 30, r.y + 272, w - 60, 52), "게임 끄기", nrm)) QuitGame();
        }
    }
}
