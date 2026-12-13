using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    public partial class Miner
    {
        public bool netAi; // 온라인: 연결이 끊겨서 AI가 대신 하는 중 (다시 들어오면 false)
    }

    // ---------- 끊긴 사람 = AI가 대신, 다시 들어오면 돌려줌 (유저 결정 2026-12-13) ----------
    // 방장: 끊긴 사람 캐릭터를 봇처럼 움직임 (isBot = true, remote = false). 모두에게 Luck 채널 "ai|자리|1" 로 알림.
    // 돌아오면 (NetMigrate.HandleRejoin) NetBackData 를 H_BACK 으로 보내고 NetHandBack → "ai|자리|0".
    // 받는 사람: NetTakeBack 으로 코인/연구원/탈것/강화(프로필) + 위치/산소를 받고, AI가 캔 광석은 내 가방에 더함.
    public partial class Game
    {
        // 모두: 누가 끊김 (방장: OnDisconnect / 방장 넘기기에서 못 돌아온 사람, 참가자: 방장이 나감)
        public void NetPlayerLeft(int slot, string who)
        {
            if (slot < 0 || slot >= players.Count) return;
            var p = players[slot];
            if (p == me) return;
            if (p.dead || gameOver) { Toast(who + L.T(" 님이 나갔어요"), 1); return; }
            if (p.netAi) return;
            NetAiOn(p, true);
            Toast(who + L.T(" 님 연결이 끊겼어요. 돌아올 때까지 AI가 대신 해요"), 1);
            if (Net.IsHost) Net.I.SendLuck("ai|" + slot + "|1");
        }

        void NetAiOn(Miner p, bool on)
        {
            p.netAi = on; p.isBot = on; p.ai = null; p.botNap = 0f;
            if (Net.IsHost) p.remote = !on;
            else p.remote = p != me;
        }

        // 다시 연결 시작 (참가자, 내 화면): 열린 창 닫기. 키는 Net 이 막음 (Keys.NetHold)
        public void NetReconnectBegin()
        {
            ClosePanel(true);
            bagOpen = false; bigMap = false; qcOpen = false;
        }

        // 방장: 돌아온 사람에게 줄 상태 한 줄 (프로필 | 가방 | 산소 | 위치 | 방향)
        public string NetBackData(int slot)
        {
            var p = players[slot];
            var sb = new System.Text.StringBuilder();
            sb.Append(NetProfile(p)).Append('\u0001');
            foreach (var kv in p.bag) if (kv.Value > 0) sb.Append(kv.Key).Append(':').Append(kv.Value).Append(',');
            sb.Append('\u0001').Append(p.o2.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            sb.Append('\u0001').Append(NF(p.pos.x)).Append(',').Append(NF(p.pos.y)).Append(',').Append(NF(p.pos.z));
            sb.Append('\u0001').Append(NF(p.yaw));
            return sb.ToString();
        }
        static string NF(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        static float PFl(string s) { float v; return float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0f; }

        // 방장: 조종을 다시 그 사람에게
        public void NetHandBack(int slot)
        {
            var p = players[slot];
            NetAiOn(p, false);
            p.bag.Clear(); // AI가 캔 건 돌아온 사람 가방으로 넘어감 (NetTakeBack)
            Toast(p.name + L.T(" 님이 돌아왔어요!"), 2);
            Net.I.SendLuck("ai|" + slot + "|0");
        }

        // 참가자: 방장이 알려 준 "누가 AI로 바뀜 / 돌아옴". 처리했으면 true
        public bool AiFromHost(string s)
        {
            if (!s.StartsWith("ai|")) return false;
            var f = s.Split('|');
            int slot;
            if (f.Length < 3 || !int.TryParse(f[1], out slot) || slot < 0 || slot >= players.Count || slot == Net.I.mySlot) return true;
            var p = players[slot];
            bool on = f[2] == "1";
            if (p.netAi == on) return true;
            NetAiOn(p, on);
            if (!p.dead && !gameOver) Toast(on ? p.name + L.T(" 님 연결이 끊겼어요. 돌아올 때까지 AI가 대신 해요") : p.name + L.T(" 님이 돌아왔어요!"), on ? 1 : 2);
            return true;
        }

        // 참가자(나): AI가 하던 내 캐릭터 돌려받기
        public void NetTakeBack(string data)
        {
            if (me == null || string.IsNullOrEmpty(data)) return;
            var f = data.Split('\u0001');
            if (f.Length < 5) return;
            int before = me.coins;
            NetApplyProfile(Net.I.mySlot, f[0], true);
            int got = 0;
            foreach (var e in f[1].Split(','))
            {
                var kv = e.Split(':');
                int n;
                if (kv.Length == 2 && DB.Ore(kv[0]) != null && int.TryParse(kv[1], out n) && n > 0) got += me.AddOre(kv[0], n);
            }
            me.o2 = Mathf.Clamp(PFl(f[2]), 1f, 100f);
            var ps = f[3].Split(',');
            if (ps.Length == 3 && !me.dead) { me.pos = new Vector3(PFl(ps[0]), PFl(ps[1]), PFl(ps[2])); me.yaw = PFl(f[4]); me.vy = 0f; me.stun = 0f; snapCam = true; }
            Net.I.ReleaseProfileHold(); // 이제 내 (돌려받은) 상태를 다시 보냄
            int dc = me.coins - before;
            Toast(L.T("다시 연결됐어요! AI가 하던 걸 이어받아요") + (dc != 0 ? L.T(" · 코인 ") + (dc > 0 ? "+" : "") + dc : "") + (got > 0 ? L.T(" · 광석 +") + got : ""), 2);
        }

        bool NetReconnecting { get { return Net.Online && Net.I != null && Net.I.Reconnecting; } }
    }
}
