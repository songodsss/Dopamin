using UnityEngine;

namespace Dopamin
{
    // ---------- Esc 메뉴 → "플레이어" 창: 음성 음소거 / 신고 (온라인 판에서만) ----------
    // 음소거·신고 기능 자체는 Voice.cs. 여기는 화면만
    public partial class Game
    {
        bool playersView;      // Esc 메뉴 안에서 플레이어 목록을 보는 중
        string playersNote = "";

        void DrawPlayersMenu()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.7f));
            var v = Voice.I;
            var net = Net.I;
            float w = Mathf.Min(620f, VW - 40f), h = Mathf.Min(560f, VH - 40f);
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, w - 48, 40), L.T("플레이어"), sTitle);
            GUI.Label(new Rect(r.x + 24, r.y + 58, w - 48, 40), "<color=" + Hx(CDim) + ">" + L.T("음소거: 그 사람 목소리를 내 쪽에서만 꺼요 (다음 판에도 기억). 신고: 스팀 프로필이 열리면 오른쪽 위 … 메뉴에서 신고/차단") + "</color>", St(sSmall, wrap: true));

            float y = r.y + 108;
            int shown = 0;
            if (net != null && players != null)
            {
                for (int s = 0; s < players.Count && s < net.roster.Count; s++)
                {
                    if (s == net.mySlot || net.roster[s].bot) continue;
                    var p = players[s];
                    shown++;
                    Rect row = new Rect(r.x + 20, y, w - 40, 46);
                    Fill(row, new Color(1f, 1f, 1f, 0.05f), 10f);
                    bool muted = v != null && v.IsMuted(s);
                    string state = v == null || !v.Running ? "" :
                        muted ? (v.BlockedOnSteam(s) ? L.T("스팀에서 차단함") : L.T("음소거됨")) :
                        v.Talking(s) ? "<color=#7dffa8>((·)) " + L.T("말하는 중") + "</color>" :
                        v.InVoice(s) ? L.T("음성 연결됨") : L.T("음성 없음");
                    GUI.Label(new Rect(row.x + 14, row.y, row.width - 300, 46), "<b>" + p.name + "</b>" + (p.dead ? "  <color=" + Hx(CDim) + ">" + L.T("탈락") + "</color>" : "") + "\n<size=12><color=" + Hx(CDim) + ">" + state + "</color></size>", St(sLabel, rich: true, align: TextAnchor.MiddleLeft));
                    if (v != null && GUI.Button(new Rect(row.xMax - 280, row.y + 6, 150, 34), muted ? L.T("음소거 풀기") : L.T("음소거"), muted ? sBtnPri : sBtn))
                    {
                        Sfx.Tick();
                        v.SetMuted(s, !muted);
                        playersNote = muted ? string.Format(L.T("{0} 목소리가 다시 들려요"), p.name) : string.Format(L.T("{0} 목소리를 껐어요"), p.name);
                    }
                    if (v != null && GUI.Button(new Rect(row.xMax - 122, row.y + 6, 110, 34), L.T("신고"), sBtn))
                    {
                        Sfx.Tick();
                        playersNote = v.Report(s)
                            ? string.Format(L.T("{0} 음소거함 · 스팀 프로필의 … 메뉴에서 신고해 주세요"), p.name)
                            : string.Format(L.T("{0} 음소거함 · 스팀이 꺼져 있거나 스팀 정보가 없어서 프로필을 못 열었어요"), p.name);
                    }
                    y += 54;
                    if (y > r.yMax - 130) break;
                }
            }
            if (shown == 0) GUI.Label(new Rect(r.x + 24, y, w - 48, 30), "<color=" + Hx(CDim) + ">" + L.T("같이 하는 사람이 없어요 (컴퓨터 상대는 목록에 안 나와요)") + "</color>", sLabel);

            if (playersNote.Length > 0) GUI.Label(new Rect(r.x + 24, r.yMax - 106, w - 48, 40), "<color=" + Hx(CAccent) + ">" + playersNote + "</color>", St(sSmall, wrap: true));
            float by = r.yMax - 60;
            if (v != null && v.Running && GUI.Button(new Rect(r.x + 24, by, 250, 44), v.nearMic ? L.T("내 근접 마이크 끄기") : L.T("내 근접 마이크 켜기"), sBtn)) { Sfx.Tick(); v.nearMic = !v.nearMic; }
            if (GUI.Button(new Rect(r.xMax - 224, by, 200, 44), L.T("뒤로"), sBtnPri)) { Sfx.Tick(); playersView = false; playersNote = ""; }
        }
    }
}
