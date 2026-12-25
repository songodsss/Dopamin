using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 종족 선택 화면(시간 제한, 안 고르면 자동) + 종족 능력 화면 표시
    // - 혼자: 게임 시작 → 모선 대기실(컴퓨터 수/난이도) → 출발 → 이 화면 → 고르거나 시간이 끝나면 시작. 봇은 남은 종족 중 랜덤
    // - 온라인: 방장이 게임 시작 → 모두 이 화면. 방장이 서로 안 겹치는 DNA 카드 2장씩 나눠 줌 (Net.cs draftOffers)
    // - 카드처럼 보여 줌 (유저 2026-12-11, 제미나이 그림 Resources/UI/dna_card_front/back.png): 2장 중 1장, 카드 속 캐릭터 = 내가 꾸민 모습
    public partial class Game
    {
        float pickLeft = -1f;  // 혼자 하기 남은 선택 시간 (-1 = 아직 화면 안 열림)
        string myPickId;
        string[] soloOffer;    // 혼자 하기: 받은 DNA 카드 2장

        bool OnlinePicking { get { return Net.I != null && Net.I.drafting; } }

        // 홈의 "게임 시작" / 대기실 "출발!" 누르면 부름. DNA 카드 2장을 나눠 줌 (유저 2026-12-11: 2장 중 1장)
        void OpenSoloPick()
        {
            atHome = false; homeHelp = false;
            pickLeft = Abil.PickTime; myPickId = null;
            var deck = new List<string>();
            foreach (var r in DB.Races) deck.Add(r.id);
            U.Shuffle(deck);
            soloOffer = new[] { deck[0], deck[1] };
            pickStageKey = null; // 카드를 새로 나눠 주는 연출부터
        }

        // 지금 화면에 깔린 내 카드 2장 (없으면 null)
        string[] CurOffer()
        {
            if (started) return null;
            if (OnlinePicking) return Net.I.MyOffer;
            if (!atHome && pickLeft >= 0f) return soloOffer;
            return null;
        }

        void UpdateRacePick(float dt)
        {
            UpdatePickStage(dt);
            if (started || atHome || OnlinePicking || pickLeft < 0f) return;
            pickLeft -= dt;
            if (myPickId != null && pickLeft > 1.5f) pickLeft = 1.5f; // 혼자면 고르고 잠깐 뒤 바로 시작 (그 사이 바꿀 수 있음)
            if (pickLeft > 0f) return;
            pickLeft = -1f;
            string id = myPickId ?? (soloOffer != null ? U.Pick(soloOffer) : U.Pick(DB.Races).id);
            if (myPickId == null) Toast(L.T("시간 끝! 자동으로 ") + DB.Race(id).name + L.T("으로 변신했어요"), 2);
            StartGame(id);
        }

        // ---------- 카드 속 3D 캐릭터 (내가 꾸민 모습 그대로) ----------
        // 멀리 떨어진 무대에 카드 2장 몫의 캐릭터를 세우고, 카드마다 작은 카메라로 찍어서 카드 창에 그림
        static readonly Vector3 PickStagePos = new Vector3(-5000f, 0f, 5000f);
        Transform pickStage;
        readonly Camera[] pickCam = new Camera[2];
        readonly RenderTexture[] pickRT = new RenderTexture[2];
        readonly CharVisual[] pickVis = new CharVisual[2];
        readonly CosLook[] pickLook = new CosLook[2];
        string pickStageKey, pickEmoteFor;
        float pickOpenT, pickEmoteT;
        readonly float[] cardFlip = new float[2], cardLift = new float[2];
        readonly bool[] cardFlipWant = new bool[2], cardHover = new bool[2];
        static Texture2D texCardFront, texCardBack, texGlow;

        void UpdatePickStage(float dt)
        {
            var off = CurOffer();
            if (off == null || off.Length < 2) { if (pickStage != null) DestroyPickStage(); return; }
            string key = off[0] + "," + off[1];
            if (pickStage == null || key != pickStageKey) BuildPickStage(off, key);
            pickOpenT += dt;
            float tt = Time.unscaledTime;
            string mine = OnlinePicking ? (Net.I.MyDraftIdx >= 0 ? Net.I.draftPicks[Net.I.MyDraftIdx] : null) : myPickId;
            if (mine != pickEmoteFor) { pickEmoteFor = mine; pickEmoteT = 0f; }
            pickEmoteT += dt;
            for (int i = 0; i < 2; i++)
            {
                // 뒤집기: 나눠 준 뒤 한 장씩 저절로, 또는 클릭하면 바로
                bool want = cardFlipWant[i] || pickOpenT > 0.95f + i * 0.45f;
                float before = cardFlip[i];
                cardFlip[i] = Mathf.MoveTowards(cardFlip[i], want ? 1f : 0f, dt / 0.42f);
                if (before < 0.5f && cardFlip[i] >= 0.5f) { Snd.Reveal(0); Snd.Whoosh(0.35f); }
                cardLift[i] = Mathf.MoveTowards(cardLift[i], cardHover[i] ? 1f : 0f, dt * 6f);
                var v = pickVis[i];
                if (v == null) continue;
                bool sel = mine == off[i];
                float yaw = sel ? Mathf.Sin(tt * 1.6f) * 12f : Mathf.Sin(tt * 0.7f + i * 2f) * 22f + (cardHover[i] ? Mathf.Sin(tt * 3f) * 10f : 0f);
                v.root.localRotation = Quaternion.Euler(0, yaw, 0);
                v.Animate(tt, cardHover[i] || sel ? 0.6f : 0f, false);
                if (sel && pickLook[i] != null) CosBuild.Emote(v, pickLook[i].emote, Mathf.Repeat(pickEmoteT, 2.6f)); // 고른 카드는 내 감정표현을 반복
                CosBuild.Bob(v, tt);
            }
        }

        void BuildPickStage(string[] off, string key)
        {
            if (pickStage != null) DestroyPickStage();
            pickStageKey = key; pickOpenT = 0f; pickEmoteFor = null;
            pickStage = new GameObject("DnaCardStage").transform;
            pickStage.position = PickStagePos;
            for (int i = 0; i < 2; i++)
            {
                cardFlip[i] = 0f; cardLift[i] = 0f; cardFlipWant[i] = false; cardHover[i] = false;
                var holder = new GameObject("card" + i).transform;
                holder.SetParent(pickStage, false);
                holder.localPosition = new Vector3(i * 40f, 0f, 0f);
                var rd = DB.Race(off[i]);
                pickVis[i] = new CharVisual(rd, holder);
                pickLook[i] = Cos.LookFor(rd.id);
                CosBuild.Dress(pickVis[i], pickLook[i]);
                var cg = new GameObject("cam");
                cg.transform.SetParent(holder, false);
                var cam = cg.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f); // 투명: 카드 창의 별 하늘이 비쳐 보이게
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
                cam.depth = -6;
                Vector3 look = holder.position + new Vector3(0f, 1.05f, 0f);
                cam.transform.position = look + new Vector3(0f, 0.55f, 6.2f);
                cam.transform.LookAt(look);
                pickRT[i] = new RenderTexture(512, 560, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "DnaCard" + i };
                cam.targetTexture = pickRT[i];
                pickCam[i] = cam;
            }
        }

        void DestroyPickStage()
        {
            if (pickStage != null) Destroy(pickStage.gameObject);
            for (int i = 0; i < 2; i++)
            {
                if (pickRT[i] != null) { pickRT[i].Release(); Destroy(pickRT[i]); }
                pickRT[i] = null; pickCam[i] = null; pickVis[i] = null; pickLook[i] = null;
            }
            pickStage = null; pickStageKey = null;
        }

        static void LoadCardTex()
        {
            if (texCardFront == null) texCardFront = Resources.Load<Texture2D>("UI/dna_card_front");
            if (texCardBack == null) texCardBack = Resources.Load<Texture2D>("UI/dna_card_back");
            if (texGlow == null)
            {
                const int N = 64;
                texGlow = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "CardGlow" };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                    }
                texGlow.SetPixels32(px); texGlow.Apply();
            }
        }

        // ---------- 종족 선택 화면 ----------
        void DrawSoloPick()
        {
            if (pickLeft < 0f) OpenSoloPick();
            DrawRacePick(pickLeft, soloOffer, myPickId, id => { myPickId = id; Sfx.Pick(); }, true);
        }

        void DrawOnlinePick()
        {
            var net = Net.I;
            DrawRacePick(net.draftLeft, net.MyOffer, net.MyDraftIdx >= 0 ? net.draftPicks[net.MyDraftIdx] : null, id => { net.Pick(id); Sfx.Pick(); }, false);
        }

        static readonly Color CGold = DB.Hex(0xffd36b);
        static readonly Color CCardInk = DB.Hex(0x2e2850);

        void DrawRacePick(float left, string[] offer, string mine, System.Action<string> onPick, bool solo)
        {
            LoadCardTex();
            Fill(new Rect(0, 0, VW, VH), new Color(0.06f, 0.05f, 0.13f, lobby != null ? 0.55f : 0.86f)); // 뒤에 모선 대기실이 비쳐 보이게
            float W = Mathf.Min(1180f, VW - 30f), x0 = (VW - W) / 2f, y = 16f;
            float tt = Time.unscaledTime;

            // 제목 띠 (그림처럼 보라 알약 + 금색 글씨 + 반짝이)
            string title = L.T("이번 판 변신 DNA 고르기");
            var ts = St(sTitle, 30, TextAnchor.MiddleCenter, false);
            float tw = ts.CalcSize(Tmp(title)).x + 90f;
            Rect tr = new Rect((VW - tw) / 2f, y, tw, 54);
            Fill(new Rect(tr.x - 3, tr.y - 3, tr.width + 6, tr.height + 6), new Color(1f, 0.85f, 0.45f, 0.55f), 30f);
            Fill(tr, DB.Hex(0x6b4fb8), 27f);
            Fill(new Rect(tr.x + 6, tr.y + 4, tr.width - 12, tr.height * 0.42f), new Color(1f, 1f, 1f, 0.10f), 20f);
            Shadowed(tr, title, ts, CGold, new Color(0.18f, 0.08f, 0.3f, 0.9f), 3f);
            for (int s = 0; s < 4; s++)
            {
                float tw2 = 0.6f + 0.4f * Mathf.Sin(tt * 3f + s * 1.7f);
                float sz = (s % 2 == 0 ? 22f : 14f) * tw2;
                Vector2 p = new Vector2(s < 2 ? tr.x - 8 + (s == 1 ? -18 : 0) : tr.xMax + 8 + (s == 3 ? 18 : 0), tr.y + (s % 2 == 0 ? 10 : 40));
                GUI.Label(new Rect(p.x - 20, p.y - 20, 40, 40), "✦", St(sLabel, Mathf.Max(8, Mathf.RoundToInt(sz)), TextAnchor.MiddleCenter, false, col: CGold));
            }
            y += 62;

            // 안내 + 남은 시간
            int sec = Mathf.Max(0, Mathf.CeilToInt(left));
            bool hurry = left < 5f;
            string sub = mine != null
                ? "<b>" + DB.Race(mine).name + L.T("</b> DNA 선택! ") + (solo ? L.T("곧 변신해요 (다른 카드를 누르면 바꿀 수 있음)") : L.T("다른 이주민을 기다리는 중… 아직 바꿀 수 있어요"))
                : L.T("DNA 카드 2장 중 1장! <b>") + sec + L.T("초</b> 안에 안 고르면 둘 중 하나로 자동 변신");
            GUI.Label(new Rect(0, y, VW, 24), "<color=" + Hx(hurry && mine == null ? CBad : CDim) + ">" + sub + "</color>", St(sLabel, 0, TextAnchor.MiddleCenter, false, true)); y += 28;
            Rect bar = new Rect(VW / 2f - W * 0.25f, y, W * 0.5f, 12);
            Bar(bar, left / Abil.PickTime, hurry ? CBad : DB.Hex(0x5fe0d0));
            GUI.Label(new Rect(bar.x - 34, bar.y - 9, 30, 30), "⏱", St(sLabel, 18, TextAnchor.MiddleCenter, false, col: CGold));
            y += 26;

            // 카드 2장
            float bottomH = solo && !(solo && soloLobby) ? 150f : 96f;
            float ch = Mathf.Clamp(VH - y - bottomH - 64f, 300f, 600f), cw = ch * 0.64f;
            float gap = Mathf.Max(70f, cw * 0.32f);
            float cy = y + 34f + ch / 2f; // 들린 카드가 시간 막대를 덮지 않게 위를 띄움
            if (offer != null && offer.Length >= 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector2 c = new Vector2(VW / 2f + (i == 0 ? -1f : 1f) * (cw / 2f + gap / 2f), cy);
                    DrawDnaCard(i, offer[i], c, cw, ch, mine, onPick);
                }
            }
            else GUI.Label(new Rect(0, cy - 20, VW, 40), "<color=" + Hx(CDim) + ">" + L.T("카드를 나눠 주는 중…") + "</color>", St(sBig, 0, TextAnchor.MiddleCenter, false, true));
            y = cy + ch / 2f + 34f;

            // 아래 버튼
            GUILayout.BeginArea(new Rect(x0, y, W, VH - y));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn(L.T("✦ 운에 맡기기"), offer != null, true, GUILayout.Width(220), GUILayout.Height(44)))
            {
                var free = new List<string>();
                foreach (var id in offer) if (id != mine) free.Add(id);
                if (free.Count > 0) { var pick = U.Pick(free); cardFlipWant[System.Array.IndexOf(offer, pick)] = true; onPick(pick); }
            }
            bool fromLobby = solo && soloLobby; // 대기실에서 왔으면 컴퓨터 수/난이도는 대기실에서 정함
            if (solo && !fromLobby)
            {
                GUILayout.Space(30);
                GUILayout.Label(L.T("봇 수"), sLabel, GUILayout.Width(46), GUILayout.Height(44));
                for (int n = 1; n <= 5; n++) if (Btn(n.ToString(), true, botCount == n, GUILayout.Width(44), GUILayout.Height(44))) botCount = n;
            }
            if (solo)
            {
                GUILayout.Space(30);
                if (Btn(fromLobby ? L.T("← 대기실로") : L.T("← 홈으로"), true, false, GUILayout.Width(140), GUILayout.Height(44))) { atHome = true; pickLeft = -1f; myPickId = null; }
            }
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            if (solo && !fromLobby)
            {
                // 봇 난이도 (Bots.cs)
                GUILayout.Space(6);
                GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
                BotLvButtons(32);
                GUILayout.Space(12);
                RulesButton(32); // 방 규칙 (Rules.cs)
                GUILayout.Space(12);
                GUILayout.Label("<color=" + Hx(CDim) + ">" + BotCfg.Descs[BotLv] + "</color>", St(sSmall, 0, null, false), GUILayout.Height(32));
                GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            }
            GUILayout.Label("<color=" + Hx(CDim) + ">" + L.T("DNA는 종족마다 한 개뿐이라 모두 서로 다른 카드를 받아요. ") + (solo ? L.T("봇은 남은 DNA로 변신해요.") : L.T("봇은 남은 DNA를 가져가요.")) + L.T(" 꾸미기와 기지 우주선은 변신해도 그대로!") + "</color>", St(sSmall, 0, TextAnchor.MiddleCenter));
            GUILayout.EndArea();
        }

        // 카드 한 장: 아래에서 날아와 앉고 → 뒤집히고 → 마우스 올리면 들림, 누르면 선택
        void DrawDnaCard(int i, string id, Vector2 c, float cw, float ch, string mine, System.Action<string> onPick)
        {
            var r = DB.Race(id);
            float d = Mathf.Clamp01((pickOpenT - i * 0.18f) / 0.55f), e = 1f - Mathf.Pow(1f - d, 3f);
            bool isMine = mine == id, front = cardFlip[i] >= 0.5f, landed = d >= 1f;
            float tt = Time.unscaledTime, lift = cardLift[i];
            Vector2 pos = Vector2.LerpUnclamped(new Vector2(VW / 2f, VH + ch * 0.7f), c, e);
            pos.y += Mathf.Sin(tt * 1.4f + i * 1.9f) * 4f * e - lift * 18f - (isMine ? 12f : 0f); // 둥실둥실 + 들림
            float tilt = (i == 0 ? -4f : 4f) * (1f - Mathf.Max(lift, isMine ? 1f : 0f)) + (1f - e) * (i == 0 ? -30f : 30f);
            float sc = 1f + lift * 0.05f + (isMine ? 0.04f : 0f);
            Rect rr = new Rect(pos.x - cw / 2f, pos.y - ch / 2f, cw, ch);
            bool hover = landed && rr.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint) cardHover[i] = hover;
            float sx = Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(cardFlip[i] * Mathf.PI)));

            Matrix4x4 m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(tilt, pos);
            GUIUtility.ScaleAroundPivot(new Vector2(sc * sx, sc), pos);
            // 그림자 + 빛
            GUI.DrawTexture(new Rect(rr.x - cw * 0.08f, rr.yMax - ch * 0.02f, cw * 1.16f, ch * 0.12f), texGlow, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.55f * e), 0f, 0f);
            if (isMine || hover)
            {
                float pulse = isMine ? 0.75f + 0.25f * Mathf.Sin(tt * 4f) : 0.55f;
                Color gc = isMine ? new Color(1f, 0.8f, 0.3f, pulse) : new Color(1f, 0.9f, 0.6f, pulse * 0.7f);
                GUI.DrawTexture(new Rect(rr.x - cw * 0.22f, rr.y - ch * 0.14f, cw * 1.44f, ch * 1.28f), texGlow, ScaleMode.StretchToFill, true, 0f, gc, 0f, 0f);
                Fill(new Rect(rr.x - 4, rr.y - 4, cw + 8, ch + 8), new Color(1f, 0.86f, 0.45f, isMine ? 0.95f : 0.55f), cw * 0.075f);
            }
            Texture tex = front ? texCardFront : texCardBack;
            if (tex != null) GUI.DrawTexture(rr, tex, ScaleMode.StretchToFill, true);
            else Fill(rr, CPanel, cw * 0.07f);
            if (front) DrawCardFace(rr, r, i, isMine);
            else if (hover) GUI.Label(new Rect(rr.x, rr.yMax - ch * 0.16f, cw, 30), L.T("<b>클릭해서 뒤집기</b>"), St(sLabel, Mathf.RoundToInt(cw / 384f * 17f), TextAnchor.MiddleCenter, false, true, col: CGold));
            if (landed && GUI.Button(rr, GUIContent.none, GUIStyle.none))
            {
                if (!front) cardFlipWant[i] = true;
                else if (!isMine) onPick(id);
            }
            GUI.matrix = m0;

            // 카드 밑에 한 줄 팁 (뒤집힌 뒤)
            if (front && cardFlip[i] >= 1f)
                GUI.Label(new Rect(pos.x - cw * 0.75f, pos.y + ch * sc / 2f + 6f, cw * 1.5f, 22), "<color=" + Hx(CDim) + ">" + r.tip + "</color>", St(sSmall, 12, TextAnchor.MiddleCenter, false, true, clip: TextClipping.Clip));
        }

        // 카드 앞면 내용: 창 = 꾸민 3D 캐릭터, 오른쪽 위 동그라미 = 종족 색 + 분류, 리본 = 이름, 띠 = 능력, 상자 = 설명
        void DrawCardFace(Rect rr, RaceDef r, int i, bool isMine)
        {
            float W = rr.width, H = rr.height, k = W / 384f;
            Rect win = new Rect(rr.x + W * 0.15f, rr.y + H * 0.06f, W * 0.706f, H * 0.47f);
            // 발밑에 종족 색 빛
            GUI.DrawTexture(new Rect(win.x + win.width * 0.12f, win.y + win.height * 0.62f, win.width * 0.76f, win.height * 0.36f), texGlow, ScaleMode.StretchToFill, true, 0f, new Color(r.col.r, r.col.g, r.col.b, 0.55f), 0f, 0f);
            if (pickRT[i] != null) GUI.DrawTexture(win, pickRT[i], ScaleMode.ScaleAndCrop, true);
            // 동그라미 배지
            float br = W * 0.06f;
            Rect bd = new Rect(rr.x + W * 0.878f - br, rr.y + H * 0.079f - br, br * 2f, br * 2f);
            Fill(bd, r.col, br);
            Fill(new Rect(bd.x + br * 0.25f, bd.y + br * 0.12f, br * 1.5f, br * 0.7f), new Color(1f, 1f, 1f, 0.22f), br * 0.35f);
            Shadowed(bd, r.tag, St(sBig, Mathf.RoundToInt(15f * k), TextAnchor.MiddleCenter, false), Color.white, new Color(0f, 0f, 0f, 0.45f), 1.5f);
            // 이름 (리본)
            Rect nr = new Rect(rr.x + W * 0.18f, rr.y + H * 0.533f, W * 0.64f, H * 0.062f);
            Shadowed(nr, r.name, St(sTitle, Mathf.RoundToInt(28f * k), TextAnchor.MiddleCenter, false), DB.Hex(0x5b3417), new Color(1f, 1f, 1f, 0.55f), 1.5f);
            // 능력 이름 (작은 띠)
            Rect ar = new Rect(rr.x + W * 0.27f, rr.y + H * 0.661f, W * 0.46f, H * 0.04f);
            GUI.Label(ar, "<b>" + r.abil + "</b>", St(sLabel, Mathf.RoundToInt(16f * k), TextAnchor.MiddleCenter, false, true, col: DB.Hex(0x4a2f9a)));
            // 설명 (큰 상자)
            Rect dr = new Rect(rr.x + W * 0.175f, rr.y + H * 0.718f, W * 0.65f, H * 0.172f);
            float dsz = r.desc.Length > 85 ? 12.5f : r.desc.Length > 60 ? 13.5f : 15f; // 긴 설명(행성족 등)은 상자에 들어가게 글씨를 줄임
            GUI.Label(dr, r.desc, St(sSmall, Mathf.RoundToInt(dsz * k), TextAnchor.MiddleCenter, true, false, col: CCardInk));
            if (isMine)
            {
                Rect pill = new Rect(rr.x + W * 0.08f, rr.y + H * 0.035f, W * 0.34f, H * 0.05f);
                Fill(pill, CGold, pill.height / 2f);
                GUI.Label(pill, L.T("<b>내 선택 ✓</b>"), St(sLabel, Mathf.RoundToInt(14f * k), TextAnchor.MiddleCenter, false, true, col: DB.Hex(0x3a2200)));
            }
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
