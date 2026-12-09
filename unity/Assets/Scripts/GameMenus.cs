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
        Texture2D homeBg;

        // 홈 배경 (유저 2026-12-08 다시): 그림은 가만히, 그림 속 12종족만 제자리에서 말랑말랑 꿈틀 + 별이 반짝이고 흘러가고 별똥별
        // 꿈틀은 Dopamin/HomeWiggle 셰이더 (Resources/DopaminHomeWiggle.shader). 셰이더가 없으면 그냥 그림
        Material homeWiggleMat;
        bool homeWiggleTried;
        // 그림(1672x941)의 절반 크기 기준 픽셀: 가운데 x, 머리 위 y, 발밑 y, 반폭
        static readonly float[,] HomeChars =
        {
            { 160, 222, 318, 50 }, { 265, 243, 322, 52 }, { 360, 212, 312, 42 }, { 458, 230, 318, 50 }, { 555, 232, 320, 45 }, { 650, 230, 318, 50 }, // 앞줄: 바위 젤리 기계 버섯 소라 솜털
            { 248, 168, 248, 46 }, { 330, 168, 246, 32 }, { 410, 160, 240, 38 }, { 492, 175, 240, 34 }, { 578, 180, 250, 38 }, { 663, 178, 248, 36 }, // 뒷줄: 별 선인장 불꽃 행성 부엉이 유령
        };

        void DrawHomeBgMoving()
        {
            // 화면을 꽉 채우는 자리 (그림 비율 유지, 넘치는 쪽은 잘림) - 움직이지 않음
            float aspect = homeBg.width / (float)Mathf.Max(1, homeBg.height);
            float iw = VW, ih = VW / aspect;
            if (ih < VH) { ih = VH; iw = VH * aspect; }
            float ox = (VW - iw) * 0.5f, oy = (VH - ih) * 0.5f;
            Rect bgR = new Rect(ox, oy, iw, ih);
            if (!homeWiggleTried)
            {
                homeWiggleTried = true;
                var sh = Shader.Find("Dopamin/HomeWiggle");
                if (sh != null && sh.isSupported)
                {
                    homeWiggleMat = new Material(sh) { name = "HomeWiggle" };
                    var ch = new Vector4[12]; var ch2 = new Vector4[12];
                    for (int c = 0; c < 12; c++)
                    {
                        float cx = HomeChars[c, 0], top = HomeChars[c, 1], bot = HomeChars[c, 2], hw = HomeChars[c, 3];
                        ch[c] = new Vector4(cx / 836f, 1f - bot / 470f, hw / 836f, (bot - top) / 470f);
                        ch2[c] = new Vector4(c * 1.37f, 2.1f + (c % 4) * 0.33f + (c % 3) * 0.11f, 0.045f, 0.08f); // 위상, 속도, 찌부, 기울기
                    }
                    homeWiggleMat.SetVectorArray("_Ch", ch);
                    homeWiggleMat.SetVectorArray("_Ch2", ch2);
                    homeWiggleMat.SetFloat("_N", 12f);
                }
            }
            if (homeWiggleMat != null)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    homeWiggleMat.SetFloat("_T", T);
                    Graphics.DrawTexture(bgR, homeBg, homeWiggleMat);
                }
            }
            else GUI.DrawTexture(bgR, homeBg, ScaleMode.StretchToFill, false);

            // 하늘에 아주 천천히 흘러가는 작은 별들 (오른쪽 → 왼쪽, 화면 밖으로 나가면 다시 오른쪽에서)
            for (int i = 0; i < 18; i++)
            {
                float hx = Mathf.Repeat(Mathf.Sin(i * 31.7f) * 9631.3f, 1f);
                float hy = Mathf.Repeat(Mathf.Sin(i * 17.3f) * 4127.9f, 1f);
                float spd = 0.006f + (i % 4) * 0.004f;
                float x = ox + Mathf.Repeat(hx - T * spd, 1f) * iw;
                float y = oy + (0.02f + hy * 0.36f) * ih + Mathf.Sin(T * 0.4f + i) * 2f;
                float a = 0.45f + 0.35f * Mathf.Sin(T * (1.6f + (i % 3) * 0.5f) + i);
                float sz = i % 5 == 0 ? 3.2f : 2f;
                Fill(new Rect(x - sz / 2, y - sz / 2, sz, sz), new Color(0.85f, 0.9f, 1f, a), sz / 2);
            }

            // 위쪽 하늘에 반짝이는 별 (자리는 고정 씨앗, 밝기만 깜빡)
            for (int i = 0; i < 46; i++)
            {
                float hx = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1f);
                float hy = Mathf.Repeat(Mathf.Sin(i * 78.233f) * 12543.21f, 1f);
                float tw = Mathf.Sin(T * (1.1f + (i % 5) * 0.37f) + i * 1.7f);
                float a = Mathf.Clamp01(tw * 0.9f - 0.15f);
                if (a <= 0.02f) continue;
                float sz = (i % 7 == 0 ? 4.5f : 2.5f) * (0.7f + a * 0.5f);
                float sx = ox + hx * iw, sy = oy + hy * ih * 0.42f;
                Fill(new Rect(sx - sz / 2, sy - sz / 2, sz, sz), new Color(1f, 0.97f, 0.85f, a * 0.85f), sz / 2);
                if (i % 7 == 0) // 큰 별은 십자 빛
                {
                    Fill(new Rect(sx - sz * 1.6f, sy - 0.6f, sz * 3.2f, 1.2f), new Color(1f, 0.95f, 0.8f, a * 0.5f));
                    Fill(new Rect(sx - 0.6f, sy - sz * 1.6f, 1.2f, sz * 3.2f), new Color(1f, 0.95f, 0.8f, a * 0.5f));
                }
            }

            // 별똥별: 6초마다 하나, 1.1초 동안 오른쪽 위 → 왼쪽 아래로
            float cyc = 6f, k = Mathf.Repeat(T, cyc) / 1.1f;
            if (k < 1f)
            {
                int n = Mathf.FloorToInt(T / cyc);
                float sx0 = VW * (0.55f + Mathf.Repeat(n * 0.37f, 0.4f)), sy0 = VH * (0.04f + Mathf.Repeat(n * 0.23f, 0.15f));
                Vector2 dir = new Vector2(-0.82f, 0.57f);
                float travel = VW * 0.28f;
                Vector2 head = new Vector2(sx0, sy0) + dir * travel * k;
                float fade = Mathf.Sin(k * Mathf.PI);
                for (int j = 0; j < 14; j++)
                {
                    Vector2 q = head - dir * j * 9f;
                    float aa = fade * (1f - j / 14f);
                    float s2 = 4f * (1f - j / 16f);
                    Fill(new Rect(q.x - s2 / 2, q.y - s2 / 2, s2, s2), new Color(1f, 0.95f, 0.8f, aa), s2 / 2);
                }
            }
        }

        void DrawHome()
        {
            if (cosOpen) { DrawCosRoom(); return; } // 꾸미기 방 (GameCos.cs)
            if (InLobby) { DrawNetLobby(); return; } // 모선 대기실 (온라인/혼자 하기): 3D 방이 배경 (MothershipLobby.cs)
            // 배경: 유저가 뽑은 제미나이 광장 그림 (12종족 + 별하늘). 없으면 3D 광장이 보임
            if (homeBg == null) homeBg = Resources.Load<Texture2D>("home_bg");
            if (homeBg != null) DrawHomeBgMoving();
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

            // 버튼: 종족들이 서 있는 가운데를 가리지 않게 아래쪽에 (큰 시작 버튼 + 한 줄)
            var big = new GUIStyle(sBtnPri) { fontSize = 26, padding = new RectOffset(14, 14, 14, 14) };
            var nrm = new GUIStyle(sBtn) { fontSize = 18, padding = new RectOffset(10, 10, 8, 8), richText = true };
            float bw = 320f, by = VH - 158f;
            if (GUI.Button(new Rect(VW / 2 - bw / 2, by, bw, 64), "게임 시작", big)) { Sfx.Tick(); tutForce = false; soloLobby = true; homeHelp = false; } // 혼자 하기도 모선 대기실부터 (MothershipLobby.cs)
            string[] labels = { "친구와 온라인", "꾸미기  <color=#fff38a>★ " + Cos.Shards + "</color>", homeHelp ? "게임 방법 닫기" : "게임 방법", "설정", "튜토리얼" + (TutDone ? "" : "  <color=#fff38a>NEW</color>"), "나가기" };
            float sw = Mathf.Min(200f, (VW - 60f - 5 * 10f) / 6f), rowX = VW / 2 - (sw * 6 + 50f) / 2, ry = by + 76;
            for (int i = 0; i < labels.Length; i++)
            {
                if (!GUI.Button(new Rect(rowX + i * (sw + 10f), ry, sw, 50), labels[i], nrm)) continue;
                Sfx.Tick();
                switch (i)
                {
                    case 0: netLobby = true; soloLobby = false; homeHelp = false; break;
                    case 1: OpenCos(); break;
                    case 2: homeHelp = !homeHelp; break;
                    case 3: OpenSettings(); homeHelp = false; break;
                    case 4: tutForce = true; OpenSoloPick(); break; // Tutorial.cs
                    case 5: QuitGame(); break;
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
            GUI.Label(new Rect(0, 16, VW, 36), "지도  <size=14><color=" + Hx(CDim) + ">M 또는 Esc 로 닫기</color></size>", new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter, richText = true });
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
            GUI.Label(new Rect(r.x, r.y + 30, S, 20), "<color=" + Hx(CDim) + ">황무지 (산소 빨리 닳음)</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            // 탐사지점: 아이콘 + 이름 + 얻는 것
            foreach (var s in spots)
            {
                var p = P(s.x, s.z);
                bool cd = s.cd > 0f;
                MapIconAt(p, s.id, 34f, RegionCol(s.id), cd);
                Tag(p, s.name + (cd ? " (" + Mathf.CeilToInt(s.cd) + "초)" : ""), cd ? CDim : Color.white, 19f);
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
                GUI.Label(new Rect(p.x - 110, p.y + 20, 220, 18), "<color=" + Hx(CDim) + ">" + (g.id == "lava" ? "흑요석(금·에메랄드·다이아) · 산소 조심" : "보물 상자 · 유사 조심") + "</color>", hintSt);
            }

            // 마을 건물: 확대 창이 있으면 큰 지도엔 작은 아이콘만, 없으면 이름까지
            for (int i = 0; i < Sites.Length; i++)
            {
                var p = P(Sites[i].x, Sites[i].z);
                MapIconAt(p, SiteIconIds[i], inset ? 20f : 28f, DB.Hex(0xffe0a8));
                if (!inset) Tag(p, SiteNames[i], DB.Hex(0xffe0a8), 15f);
            }
            if (inset) GUI.Label(new Rect(r.x + c - 60, r.y + c - vr - 20, 120, 18), "<color=" + Hx(DB.Hex(0xffe0a8)) + "><b>마을</b> (오른쪽 확대 →)</color>", regTag);
            else GUI.Label(new Rect(r.x, r.y + c - vr + 6, S, 20), "<color=" + Hx(CDim) + ">마을</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            if (me.SeesMeteor) foreach (var ck in chunks) Dot(P(ck.t.position.x, ck.t.position.z), ck.big ? 6f : 4f, DB.Hex(0xff5a2a));
            if (meteorIntel) { Vector2 mi = PeekMeteor(); var mp_ = P(mi.x, mi.y); Dot(mp_, 9f, DB.Hex(0xff8cf0)); Dot(mp_, 5f, DB.Hex(0x2a0a2a)); Tag(mp_, "예언된 유성", DB.Hex(0xff8cf0), 7f); }
            RaceMapMarks((x, z) => P(x, z), (pt, rad, col) => Dot(pt, rad, col), 1.6f);
            LuckMapMarks((x, z) => P(x, z), (pt, rad, col) => Dot(pt, rad, col), 1.6f); // 황금 유성 / 정체불명 원석
            foreach (var p in players)
            {
                Vector2 bp = P(p.site.pos.x, p.site.pos.z);
                Fill(new Rect(bp.x - 6, bp.y - 6, 12, 12), p.dead ? new Color(0.3f, 0.3f, 0.3f) : p.race.col, 2f);
                if (!inset) Tag(bp, p == me ? "내 기지" : p.name + " 기지", p.race.col, 7f);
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

            if (inset) DrawVillageInset(new Rect(r.xMax + 30, r.y + (S - Si) / 2, Si, Si), Tag, Dot);
        }

        // 마을 확대 창: 건물 아이콘 + 이름, 기지 이름, 사람들
        void DrawVillageInset(Rect r, System.Action<Vector2, string, Color, float> Tag, System.Action<Vector2, float, Color> Dot)
        {
            float S = r.width, c = S / 2;
            float R = Cfg.VillageR + 6f, sc = (S / 2 - 10) / R;
            GUI.Label(new Rect(r.x, r.y - 26, S, 22), "<b>마을 확대</b>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 16 });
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
                Tag(bp, p == me ? "내 기지" : p.name + " 기지", p.race.col, 9f);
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
