using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 빠른 채팅 휠 (C 꾹 → 마우스로 고르고 떼면 말함) ----------
    // 마이크 안 켜는 사람도 협상할 수 있게. 머리 위 말풍선 + 왼쪽 대화 목록에 뜸.
    // 온라인: 문장 번호만 보내고 받는 쪽이 자기 언어로 보여 줌 (참가자 → 방장 C_LUCK "qc|i", 방장 → 모두 H_LUCK "qc|자리|i")
    // 봇도 미사일 맞으면 가끔 한마디 함
    public static class QcCfg
    {
        public static string[] Lines
        {
            get
            {
                return new[] { L.T("거래할래?"), L.T("1등 같이 쏘자!"), L.T("고마워!"), L.T("미안해…"),
                               L.T("나 쏘지 마!"), L.T("유성 떨어진다!"), L.T("잭팟 터졌다!"), L.T("좋아, 약속!") };
            }
        }
        public const float BubbleTime = 3.5f;  // 말풍선 보이는 시간
        public const float FeedTime = 9f;      // 왼쪽 목록에 남는 시간
        public const float Cooldown = 1.2f;    // 도배 막기
        public const float PickDist = 0.35f;   // 마우스를 이만큼 움직여야 고름 (휠 반지름 1 기준)
        public const float BotHitChance = 0.3f;
    }

    public partial class Game
    {
        class QcMsg { public int slot, line; public float t; }
        readonly List<QcMsg> qcFeed = new List<QcMsg>();
        readonly Dictionary<int, QcMsg> qcBubble = new Dictionary<int, QcMsg>();
        bool qcOpen;
        Vector2 qcVec;
        int qcSel = -1;
        float qcCd;

        public bool QcBlocksLook { get { return qcOpen; } }

        // 매 프레임 (Update)
        void UpdateQuickChat()
        {
            qcCd -= Time.unscaledDeltaTime;
            bool can = started && me != null && !me.dead && !gameOver && !panelOpen && !menuOpen && !keyMenuOpen && !settingsOpen && !cosOpen && !LaunchOn && !PhotoOn;
            if (!can) { qcOpen = false; return; }
            if (Keys.Down("quickchat")) { qcOpen = true; qcVec = Vector2.zero; qcSel = -1; }
            if (!qcOpen) return;
            if (Keys.Held("quickchat"))
            {
                qcVec += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 0.08f + Pad.Look * Time.unscaledDeltaTime * 4f;
                if (qcVec.magnitude > 1f) qcVec = qcVec.normalized;
                if (qcVec.magnitude >= QcCfg.PickDist)
                {
                    float ang = Mathf.Atan2(qcVec.x, qcVec.y) * Mathf.Rad2Deg; // 위 = 0, 시계 방향
                    int s = Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / 45f) % 8;
                    if (s != qcSel) Snd.Tone(900f + s * 40f, 0.03f, 1, 0.15f);
                    qcSel = s;
                }
                return;
            }
            // 뗌 → 고른 게 있으면 말함
            qcOpen = false;
            if (qcSel < 0) return;
            if (qcCd > 0f) { Toast(L.T("조금 있다가 다시 말할 수 있어요"), 1); return; }
            qcCd = QcCfg.Cooldown;
            QcSend(qcSel);
        }

        void QcSend(int line)
        {
            int slot = players.IndexOf(me);
            QcShow(slot, line);
            Daily.Add("chat"); // 일일 미션 (Daily.cs)
            if (!Net.Online) return;
            if (Net.IsHost) Net.I.SendLuck("qc|" + slot + "|" + line);
            else Net.I.SendLuckReq("qc|" + line);
        }

        // 봇(이 컴퓨터가 움직이는)이 한마디
        void QcBot(Miner p, int line)
        {
            if (p == null || !p.isBot || p.remote || p.netAi || p.dead) return;
            int slot = players.IndexOf(p);
            QcShow(slot, line);
            if (Net.Online && Net.IsHost) Net.I.SendLuck("qc|" + slot + "|" + line);
        }

        void QcShow(int slot, int line)
        {
            if (slot < 0 || slot >= players.Count || line < 0 || line >= 8) return;
            var m = new QcMsg { slot = slot, line = line, t = Time.unscaledTime };
            qcBubble[slot] = m;
            qcFeed.Add(m);
            if (qcFeed.Count > 6) qcFeed.RemoveAt(0);
            if (players[slot] != me) Snd.Tone(660f, 0.06f, 1, 0.25f, 200f);
        }

        // 참가자 → 방장. 처리했으면 true
        public bool QcFromClient(int slot, string s)
        {
            if (!s.StartsWith("qc|")) return false;
            int line; if (!int.TryParse(s.Substring(3), out line) || line < 0 || line >= 8) return true;
            QcShow(slot, line);
            Net.I.SendLuck("qc|" + slot + "|" + line);
            return true;
        }

        // 방장 → 모두. 처리했으면 true
        public bool QcFromHost(string s)
        {
            if (!s.StartsWith("qc|")) return false;
            var f = s.Split('|');
            int slot, line;
            if (f.Length < 3 || !int.TryParse(f[1], out slot) || !int.TryParse(f[2], out line)) return true;
            if (slot == Net.I.mySlot) return true; // 내 건 이미 보여 줌
            QcShow(slot, line);
            return true;
        }

        string QcName(Miner p) { return p == me ? L.T("나") : p.name; }

        // OnGUI: 말풍선 + 왼쪽 목록 + 휠
        void DrawQuickChat()
        {
            float now = Time.unscaledTime;
            var lines = QcCfg.Lines;
            // 머리 위 말풍선
            foreach (var kv in qcBubble)
            {
                var m = kv.Value;
                float age = now - m.t;
                if (age > QcCfg.BubbleTime || m.slot >= players.Count) continue;
                var p = players[m.slot];
                if (p.dead || p.tr == null) continue;
                Vector3 sp = cam.WorldToScreenPoint(p.pos + Vector3.up * 3.7f);
                if (sp.z <= 0f || sp.z > 120f) continue;
                float x = sp.x / uiScale, y = (Screen.height - sp.y) / uiScale;
                float pop = Mathf.Min(1f, age * 8f), fade = Mathf.Clamp01((QcCfg.BubbleTime - age) * 2f);
                var st = St(sLabel, size: 17, align: TextAnchor.MiddleCenter, wrap: false, font: fontT);
                string text = lines[m.line];
                Vector2 sz = st.CalcSize(Tmp(text));
                float w = (sz.x + 26) * pop, h = 34f * pop;
                var r = new Rect(x - w / 2, y - h, w, h);
                Fill(r, new Color(1f, 1f, 1f, 0.95f * fade), 14f);
                Fill(new Rect(x - 5, r.yMax - 1, 10, 7), new Color(1f, 1f, 1f, 0.95f * fade), 3f);
                if (pop >= 1f) GUI.Label(r, "<color=#2a1a3a>" + text + "</color>", st);
            }
            // 왼쪽 대화 목록 (내 정보 상자 아래)
            float fy = LeftY(3);
            foreach (var m in qcFeed)
            {
                float age = now - m.t;
                if (age > QcCfg.FeedTime || m.slot >= players.Count) continue;
                float a = Mathf.Clamp01((QcCfg.FeedTime - age) * 0.8f);
                var p = players[m.slot];
                var r = new Rect(14, fy, 250, 26);
                Fill(r, new Color(0.08f, 0.07f, 0.16f, 0.7f * a), 8f);
                GUI.Label(new Rect(r.x + 10, r.y + 2, r.width - 16, 22), "<color=" + Hx(Color.Lerp(p.race.col, Color.white, 0.3f)) + "><b>" + QcName(p) + "</b></color>  " + lines[m.line], St(sSmall, rich: true, wrap: false));
                fy += 30f;
            }
            // 휠
            if (!qcOpen) return;
            float cx = VW / 2, cy = VH / 2, R = 150f;
            Fill(new Rect(cx - 46, cy - 46, 92, 92), new Color(0.08f, 0.07f, 0.16f, 0.75f), 46f);
            GUI.Label(new Rect(cx - 46, cy - 46, 92, 92), "<size=13>" + L.T("마우스로\n고르고 떼기") + "</size>", St(sSmall, align: TextAnchor.MiddleCenter, rich: true));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                float x = cx + Mathf.Sin(a) * R, y = cy - Mathf.Cos(a) * R;
                bool on = i == qcSel;
                var st = St(sLabel, size: on ? 18 : 16, align: TextAnchor.MiddleCenter, wrap: false, font: fontT);
                Vector2 sz = st.CalcSize(Tmp(lines[i]));
                var r = new Rect(x - sz.x / 2 - 14, y - 20, sz.x + 28, 40);
                Fill(r, on ? new Color(CAccent.r, CAccent.g, CAccent.b, 0.95f) : new Color(0.1f, 0.08f, 0.2f, 0.85f), 16f);
                GUI.Label(r, on ? "<color=#2a1700>" + lines[i] + "</color>" : lines[i], st);
            }
        }
    }
}
