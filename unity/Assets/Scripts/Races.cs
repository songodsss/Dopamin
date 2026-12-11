using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 종족 선택 화면(시간 제한, 안 고르면 자동) + 종족 능력 화면 표시
    // - 혼자: 게임 시작 → 모선 대기실(컴퓨터 수/난이도) → 출발 → 이 화면 → 고르거나 시간이 끝나면 시작. 봇은 남은 종족 중 랜덤
    // - 온라인: 방장이 게임 시작 → 모두 이 화면. 먼저 고른 사람이 임자(겹치기 없음). 방장이 판정 (Net.cs)
    public partial class Game
    {
        float pickLeft = -1f;  // 혼자 하기 남은 선택 시간 (-1 = 아직 화면 안 열림)
        string myPickId;

        bool OnlinePicking { get { return Net.I != null && Net.I.drafting; } }

        // 홈의 "게임 시작" 누르면 부름
        void OpenSoloPick()
        {
            atHome = false; homeHelp = false;
            pickLeft = Abil.PickTime; myPickId = null;
        }

        void UpdateRacePick(float dt)
        {
            if (started || atHome || OnlinePicking || pickLeft < 0f) return;
            pickLeft -= dt;
            if (myPickId != null && pickLeft > 1.5f) pickLeft = 1.5f; // 혼자면 고르고 잠깐 뒤 바로 시작 (그 사이 바꿀 수 있음)
            if (pickLeft > 0f) return;
            pickLeft = -1f;
            string id = myPickId ?? U.Pick(DB.Races).id;
            if (myPickId == null) Toast(L.T("시간 끝! 자동으로 ") + DB.Race(id).name + L.T("으로 변신했어요"), 2);
            StartGame(id);
        }

        // ---------- 종족 선택 화면 ----------
        void DrawSoloPick()
        {
            if (pickLeft < 0f) pickLeft = Abil.PickTime;
            DrawRacePick(pickLeft, id => null, myPickId, id => { myPickId = id; Sfx.Pick(); }, true);
        }

        void DrawOnlinePick()
        {
            var net = Net.I;
            DrawRacePick(net.draftLeft, id =>
            {
                for (int i = 0; i < net.draftPicks.Count; i++) if (net.draftPicks[i] == id && i != net.MyDraftIdx) return net.draftMembers[i].name;
                return null;
            }, net.MyDraftIdx >= 0 ? net.draftPicks[net.MyDraftIdx] : null, id => { net.Pick(id); Sfx.Pick(); }, false);
        }

        void DrawRacePick(float left, System.Func<string, string> takenBy, string mine, System.Action<string> onPick, bool solo)
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.06f, 0.05f, 0.13f, lobby != null ? 0.62f : 0.86f)); // 뒤에 모선 대기실이 비쳐 보이게
            float W = Mathf.Min(1180f, VW - 30f), x0 = (VW - W) / 2f, y = 18f;
            GUI.Label(new Rect(0, y, VW, 44), L.T("이번 판 변신 DNA 고르기"), new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter }); y += 46;

            // 남은 시간
            int sec = Mathf.Max(0, Mathf.CeilToInt(left));
            bool hurry = left < 5f;
            string sub = mine != null
                ? "<b>" + DB.Race(mine).name + L.T("</b> DNA 선택! ") + (solo ? L.T("곧 변신해요 (다른 걸 누르면 바꿀 수 있음)") : L.T("다른 이주민을 기다리는 중… 아직 바꿀 수 있어요"))
                : "<b>" + sec + L.T("초</b> 안에 골라요. 이 몸으로 새 행성에서 버텨 봐요! 안 고르면 남은 DNA로 자동 변신") + (solo ? "" : L.T(" · 먼저 고른 사람이 임자"));
            GUI.Label(new Rect(0, y, VW, 24), "<color=" + Hx(hurry && mine == null ? CBad : CDim) + ">" + sub + "</color>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter }); y += 28;
            Bar(new Rect(x0 + W * 0.2f, y, W * 0.6f, 10), left / Abil.PickTime, hurry ? CBad : CAccent); y += 22;

            // 4 × 3 카드
            const int cols = 4;
            float gap = 10f, cw = (W - gap * (cols - 1)) / cols, ch = Mathf.Clamp((VH - y - 130f) / 3f - gap, 132f, 178f);
            for (int i = 0; i < DB.Races.Length; i++)
            {
                var r = DB.Races[i];
                Rect rr = new Rect(x0 + (i % cols) * (cw + gap), y + (i / cols) * (ch + gap), cw, ch);
                string who = takenBy(r.id);
                bool isMine = mine == r.id, taken = who != null;
                bool hover = !taken && rr.Contains(Event.current.mousePosition);
                Color edge = isMine ? CAccent : hover ? CDim : CEdge;
                GUI.DrawTexture(rr, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, edge, 0f, 14f);
                GUI.DrawTexture(new Rect(rr.x + (isMine ? 3 : 1), rr.y + (isMine ? 3 : 1), rr.width - (isMine ? 6 : 2), rr.height - (isMine ? 6 : 2)), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, isMine ? new Color(0.22f, 0.17f, 0.32f, 0.97f) : CPanel, 0f, 13f);
                Fill(new Rect(rr.x + 14, rr.y + 14, 26, 26), r.col, 13f);
                GUI.Label(new Rect(rr.x + 48, rr.y + 10, cw - 60, 32), r.name, new GUIStyle(sBig) { fontSize = 21 });
                var chip = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, fontSize = 12, wordWrap = false };
                chip.normal.textColor = Color.white;
                Rect cr = new Rect(rr.xMax - 62, rr.y + 15, 50, 20);
                Fill(cr, new Color(r.col.r, r.col.g, r.col.b, 0.45f), 10f);
                GUI.Label(cr, r.tag, chip);
                GUI.Label(new Rect(rr.x + 14, rr.y + 44, cw - 26, 22), "<color=" + Hx(CAccent) + "><b>" + r.abil + "</b></color>", sLabel);
                GUI.Label(new Rect(rr.x + 14, rr.y + 66, cw - 26, ch - 92), r.desc, new GUIStyle(sSmall) { fontSize = 13, normal = { textColor = Color.white } });
                GUI.Label(new Rect(rr.x + 14, rr.yMax - 26, cw - 26, 22), r.tip, new GUIStyle(sSmall) { fontSize = 11, wordWrap = false, clipping = TextClipping.Clip });
                if (taken)
                {
                    Fill(rr, new Color(0.04f, 0.03f, 0.08f, 0.72f), 14f);
                    GUI.Label(rr, "<b>" + who + L.T("</b> 선택"), new GUIStyle(sCenter) { fontSize = 18 });
                }
                else if (isMine) GUI.Label(new Rect(rr.xMax - 90, rr.yMax - 28, 80, 22), "<color=" + Hx(CAccent) + L.T("><b>내 선택 ✓</b></color>"), new GUIStyle(sLabel) { alignment = TextAnchor.MiddleRight });
                if (!taken && !isMine && GUI.Button(rr, GUIContent.none, GUIStyle.none)) onPick(r.id);
            }
            y += 3 * (ch + gap) + 4;

            // 아래 버튼
            GUILayout.BeginArea(new Rect(x0, y, W, VH - y));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn(L.T("랜덤으로 고르기"), true, false, GUILayout.Width(200), GUILayout.Height(40)))
            {
                var free = new List<string>();
                foreach (var r in DB.Races) if (takenBy(r.id) == null && r.id != mine) free.Add(r.id);
                if (free.Count > 0) onPick(U.Pick(free));
            }
            bool fromLobby = solo && soloLobby; // 대기실에서 왔으면 컴퓨터 수/난이도는 대기실에서 정함
            if (solo && !fromLobby)
            {
                GUILayout.Space(30);
                GUILayout.Label(L.T("봇 수"), sLabel, GUILayout.Width(46), GUILayout.Height(40));
                for (int n = 1; n <= 5; n++) if (Btn(n.ToString(), true, botCount == n, GUILayout.Width(44), GUILayout.Height(40))) botCount = n;
            }
            if (solo)
            {
                GUILayout.Space(30);
                if (Btn(fromLobby ? L.T("← 대기실로") : L.T("← 홈으로"), true, false, GUILayout.Width(140), GUILayout.Height(40))) { atHome = true; pickLeft = -1f; myPickId = null; }
            }
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            if (solo && !fromLobby)
            {
                // 봇 난이도 (Bots.cs)
                GUILayout.Space(6);
                GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
                BotLvButtons(32);
                GUILayout.Space(12);
                GUILayout.Label("<color=" + Hx(CDim) + ">" + BotCfg.Descs[BotLv] + "</color>", new GUIStyle(sSmall) { wordWrap = false }, GUILayout.Height(32));
                GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            }
            GUILayout.Label("<color=" + Hx(CDim) + L.T(">DNA는 종족마다 한 개뿐이라 한 판에 같은 종족은 한 명만. ") + (solo ? L.T("봇은 남은 DNA로 변신해요.") : L.T("봇은 사람이 다 고른 뒤 남은 DNA를 가져가요.")) + L.T(" 꾸미기와 기지 우주선은 변신해도 그대로!</color>"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
            GUILayout.EndArea();
        }

        // ---------- 게임 중 능력 표시 ----------
        // 기계족: 어디서든 시세 예보
        void DrawRaceHUD()
        {
            if (me == null || !me.Is("robot") || me.dead) return;
            float top = 222f + (me.res.Count > 0 ? 28 + me.res.Count * 20 + 8 : 0);
            var ids = new[] { "cu", "ag", "au", "sap", "eme", "dia", "rare", "met" };
            Rect r = new Rect(14, top, 250, 30 + 4 * 20);
            Box(r);
            GUI.Label(new Rect(r.x + 14, r.y + 6, 220, 20), L.T("시세 예보 <color=") + Hx(CDim) + L.T(">(기계족)</color>"), sSmall);
            for (int i = 0; i < ids.Length; i++)
            {
                var o = DB.Ore(ids[i]);
                float v = market.Predict(o.id);
                string arrow = Mathf.Abs(v) < 0.4f ? "–" : (v > 0 ? "<color=" + Hx(CGood) + ">▲</color>" : "<color=" + Hx(CBad) + ">▼</color>");
                GUI.Label(new Rect(r.x + 14 + (i % 2) * 116, r.y + 26 + (i / 2) * 20, 116, 20), "<color=" + Hx(o.col) + ">◆</color>" + o.name + " " + market.Price(o.id) + " " + arrow, new GUIStyle(sSmall) { wordWrap = false });
            }
        }

        // 버섯족: 유성이 떨어지는 중이면 착지 지점을 앎
        bool ShroomSeesFall { get { return me != null && me.Is("shroom") && meteorObj != null; } }

        // 미니맵/큰 지도에 종족 표시. P = 월드→지도 좌표, k = 점 크기 배수
        void RaceMapMarks(System.Func<float, float, Vector2> P, System.Action<Vector2, float, Color> Dot, float k)
        {
            if (me == null) return;
            if (me.Is("owl"))
            {
                foreach (var n in nodes)
                {
                    if (!n.alive || n.t == null) continue;
                    Vector3 np = n.t.position;
                    if (U.DistXZ(np, me.pos) > Abil.OwlRadar) continue;
                    Dot(P(np.x, np.z), 2.4f * k, DB.Ore(n.k).col);
                }
            }
            if (ShroomSeesFall)
            {
                Vector2 m = P(meteorTo.x, meteorTo.z);
                float pulse = 1f + Mathf.Repeat(T * 2f, 1f) * 0.6f;
                Dot(m, 5f * k * pulse, new Color(0.91f, 0.31f, 0.36f, 0.5f));
                Dot(m, 3.5f * k, DB.Hex(0xe8505b));
            }
        }
    }
}
