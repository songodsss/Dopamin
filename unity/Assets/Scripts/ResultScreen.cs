using UnityEngine;

namespace Dopamin
{
    // 판 끝 결과 창 (순위 · 우승자 베팅 · 별조각 정산 · 다시 하기)
    // 예전엔 고정 크기 상자(660×560) 안에 자동 배치라서 6명 + 베팅 + 별조각 줄이 많으면 아래가 잘렸음.
    // 이제는 내용 높이를 먼저 계산하고, 화면에 다 들어가도록 창 전체를 비율로 줄여서 그림.
    public partial class Game
    {
        GUIStyle rsTitle, rsSub, rsHead, rsRow, rsRowR, rsSmall, rsShard, rsHint;
        static readonly Color RBg = DB.Hex(0x1a1533);      // 불투명 창 바탕 (뒤 화면 비침 없음)
        static readonly Color RRow = DB.Hex(0x251e47);
        static readonly Color RRowWin = DB.Hex(0x4a3712);
        static readonly Color RText2 = DB.Hex(0xd9d2f5);   // 보조 글씨: 예전 CDim보다 밝게
        const float RW = 880f;                               // 결과 창 기준 너비 (가상 좌표)
        const int RMaxUnlock = 4;                            // "새로 열림" 줄은 최대 4개 + "외 N개"

        void InitResultStyles()
        {
            if (rsTitle != null) return;
            rsTitle = St(sLabel, font: fontT, size: 40, align: TextAnchor.MiddleCenter, wrap: false);
            rsSub = St(sLabel, size: 19, align: TextAnchor.MiddleCenter, wrap: false);
            rsSub.normal.textColor = RText2;
            rsHead = St(sLabel, font: fontT, size: 17, align: TextAnchor.MiddleLeft, wrap: false);
            rsHead.normal.textColor = RText2;
            rsRow = St(sLabel, size: 21, align: TextAnchor.MiddleLeft, wrap: false, clip: TextClipping.Clip);
            rsRowR = St(rsRow, align: TextAnchor.MiddleRight);
            rsSmall = St(sLabel, size: 17, align: TextAnchor.MiddleLeft, wrap: false, clip: TextClipping.Clip);
            rsSmall.normal.textColor = RText2;
            rsShard = St(sLabel, font: fontT, size: 28, align: TextAnchor.MiddleLeft, wrap: false);
            rsHint = St(rsSmall, align: TextAnchor.MiddleCenter);
        }

        void DrawResultScreen()
        {
            InitResultStyles();
            if (bragOpen) { DrawBragCard(); return; } // 자랑 카드 (BragCard.cs)
            Fill(new Rect(0, 0, VW, VH), new Color(0.03f, 0.02f, 0.07f, 0.84f)); // (2026-12-09) 뒤 화면이 밝아 글씨가 묻혀서 더 어둡게

            // ---- 1) 높이 계산 ----
            const float pad = 34f, rowH = 46f, lineH = 28f;
            int unl = cosReward == null ? 0 : cosReward.unlocked.Count;
            int unlShown = Mathf.Min(unl, RMaxUnlock) + (unl > RMaxUnlock ? 1 : 0);
            float hHeader = 56f + 32f + 18f;
            float hTable = 32f + standings.Count * (rowH + 4f);
            float hBets = betLines.Count > 0 ? 18f + lineH + betLines.Count * lineH : 0f;
            float hShard = cosReward != null ? 18f + 20f + 40f + lineH * 3 + unlShown * lineH : 0f;
            float hBtn = 24f + 54f + (Net.Online && !Net.IsHost ? lineH : 0f);
            float H = pad + hHeader + hTable + hBets + hShard + hBtn + pad;

            // ---- 2) 화면에 맞게 줄이기 (넘치면 축소, 크게 늘리진 않음) ----
            float s = Mathf.Min(1.15f, (VW - 32f) / RW, (VH - 32f) / H);
            float ox = (VW - RW * s) / 2f, oy = (VH - H * s) / 2f;
            Matrix4x4 m0 = GUI.matrix;
            GUI.matrix = m0 * Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(s, s, 1f));

            Fill(new Rect(-3, -3, RW + 6, H + 6), winner == me ? CAccent : CEdge, 20f);
            Fill(new Rect(0, 0, RW, H), RBg, 18f);

            float x0 = pad, w = RW - pad * 2, y = pad;

            // ---- 제목 ----
            string title = winner == me ? L.T("적응 성공! 마지막까지 기지를 지켜 정착권 획득") : winner.name + L.T(" 적응 성공! 정착권 획득");
            UiFonts.ShadowLabel(new Rect(x0, y, w, 56f), "<color=" + Hx(winner == me ? CAccent : Color.white) + ">" + title + "</color>", rsTitle);
            if (GUI.Button(new Rect(RW - 14 - 150, 12, 150, 34), L.T("선정식 다시 보기"), St(sBtn, size: 14))) StartCeremony(); // Ceremony.cs
            if (BragArtReady() && GUI.Button(new Rect(14, 12, 130, 34), L.T("자랑 카드"), St(sBtnPri, size: 14))) OpenBragCard(); // BragCard.cs
            y += 56f;
            GUI.Label(new Rect(x0, y, w, 32f), L.T("걸린 시간 ") + Mathf.FloorToInt(gameT / 60) + L.T("분 ") + Mathf.FloorToInt(gameT % 60) + L.T("초"), rsSub);
            y += 32f + 18f;

            // ---- 순위표 ----
            float cRank = x0 + 14, cName = x0 + 80, cRes = x0 + 430, cCoin = x0 + w - 14;
            GUI.Label(new Rect(cRank, y, 60, 28), L.T("순위"), rsHead);
            GUI.Label(new Rect(cName, y, 300, 28), L.T("이주민"), rsHead);
            GUI.Label(new Rect(cRes, y, 260, 28), L.T("결과"), rsHead);
            GUI.Label(new Rect(cCoin - 140, y, 140, 28), L.T("코인"), St(rsHead, align: TextAnchor.MiddleRight));
            y += 32f;
            for (int i = 0; i < standings.Count; i++)
            {
                var p = standings[i];
                Rect row = new Rect(x0, y, w, rowH);
                Fill(row, p == winner ? RRowWin : RRow, 12f);
                if (p == me) { Fill(new Rect(row.x, row.y, 6, row.height), CAccent, 3f); }
                string rank = p == winner ? "<color=#ffd34d>★1</color>" : (i + 1).ToString();
                GUI.Label(new Rect(cRank, y, 60, rowH), rank, rsRow);
                Fill(new Rect(cName, y + rowH / 2 - 7, 14, 14), p.race.col, 7f);
                string nm = (p == me ? "<color=" + Hx(CAccent) + ">" + p.name + L.T(" (나)</color>") : p.name)
                          + "  <size=16><color=" + Hx(RText2) + ">" + p.race.name + "</color></size>";
                GUI.Label(new Rect(cName + 22, y, cRes - cName - 30, rowH), nm, rsRow);
                string res = p == winner ? "<color=" + Hx(CGood) + L.T(">생존 (체력 ") + p.baseHP + ")</color>"
                                         : "<color=" + Hx(RText2) + ">" + Mathf.FloorToInt(p.deadAt / 60) + L.T("분 ") + Mathf.FloorToInt(p.deadAt % 60) + L.T("초 탈락</color>");
                GUI.Label(new Rect(cRes, y, cCoin - 150 - cRes, rowH), res, rsRow);
                GUI.Label(new Rect(cCoin - 140, y, 140, rowH), "<color=" + Hx(CAccent) + ">" + p.coins + "</color>", rsRowR);
                y += rowH + 4f;
            }

            // ---- 우승자 베팅 ----
            if (betLines.Count > 0)
            {
                y += 18f;
                GUI.Label(new Rect(x0, y, w, lineH), L.T("우승자 베팅"), rsHead); y += lineH;
                foreach (var l in betLines) { GUI.Label(new Rect(x0 + 12, y, w - 12, lineH), "· " + l, rsSmall); y += lineH; }
            }

            // ---- 별조각 ----
            if (cosReward != null)
            {
                var R = cosReward;
                y += 18f;
                float bh = 20f + 40f + lineH * 3 + unlShown * lineH;
                Fill(new Rect(x0, y, w, bh), new Color(1f, 0.95f, 0.55f, 0.08f), 14f);
                float bx = x0 + 18, bw = w - 36; y += 10f;
                UiFonts.ShadowLabel(new Rect(bx, y, bw, 40f), L.T("<color=#fff38a>★ 별조각 +") + R.total + "</color>", rsShard); y += 40f;
                GUI.Label(new Rect(bx, y, bw, lineH), L.T("순위 ") + R.rankPts + L.T("  ·  잭팟 ") + R.jackPts + L.T("  ·  미사일 명중 ") + R.hitPts + L.T("  ·  버틴 시간 ") + R.timePts, rsSmall); y += lineH;
                string lv = "<color=#ffffff>" + DB.Race(R.race).name + L.T(" 적응 기록 Lv ") + R.lvAfter + "</color>" + (R.lvAfter > R.lvBefore ? "  <color=" + Hx(CGood) + L.T(">레벨 업!</color>") : "") + L.T("  (경험치 +") + R.xpGain + ")";
                GUI.Label(new Rect(bx, y, bw, lineH), lv, rsSmall); y += lineH;
                for (int i = 0; i < Mathf.Min(unl, RMaxUnlock); i++) { GUI.Label(new Rect(bx, y, bw, lineH), "<color=" + Hx(CGood) + L.T(">새로 열림: ") + R.unlocked[i] + "</color>", rsSmall); y += lineH; }
                if (unl > RMaxUnlock) { GUI.Label(new Rect(bx, y, bw, lineH), "<color=" + Hx(CGood) + L.T(">외 ") + (unl - RMaxUnlock) + L.T("개 더 열림 (꾸미기에서 확인)</color>"), rsSmall); y += lineH; }
                GUI.Label(new Rect(bx, y, bw, lineH), L.T("가진 별조각 ") + Cos.Shards + L.T("  ·  홈 화면 → 꾸미기에서 써요"), rsSmall); y += lineH;
            }

            // ---- 버튼 ----
            y += 24f;
            var bs = St(sBtn, size: 21);
            var bp = St(sBtnPri, size: 21);
            float cx = RW / 2f;
            if (!Net.Online)
            {
                if (GUI.Button(new Rect(cx - 130, y, 260, 54), L.T("다시 하기"), bp)) { Sfx.Tick(); Restart(); }
            }
            else if (Net.IsHost)
            {
                if (GUI.Button(new Rect(cx - 280, y, 300, 54), L.T("같은 방에서 다시"), bp)) { Sfx.Tick(); Net.I.BackToLobby(); }
                if (GUI.Button(new Rect(cx + 40, y, 240, 54), L.T("방 닫고 홈으로"), bs)) { Sfx.Tick(); Restart(); }
            }
            else
            {
                GUI.Label(new Rect(x0, y, w, lineH), L.T("방장이 '같은 방에서 다시'를 누르면 같이 돌아가요"), rsHint); y += lineH;
                if (GUI.Button(new Rect(cx - 120, y, 240, 54), L.T("방 나가기"), bs)) { Sfx.Tick(); Restart(); }
            }

            GUI.matrix = m0;
        }
    }
}
