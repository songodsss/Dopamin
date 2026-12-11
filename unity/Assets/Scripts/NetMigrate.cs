using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode;
using Unity.Services.Multiplayer;

namespace Dopamin
{
    // ---------- 방장 넘기기 (게임 중에 방장이 나가도 판이 이어짐) ----------
    // 1) 방장은 2초마다 "누가 몇 번 자리에 아직 붙어 있는지 + 봇 난이도"를 모두에게 보냄 (H_MIGINFO)
    // 2) 방장이 끊기면 남은 사람 모두가 같은 규칙으로 새 방장을 정함: 붙어 있던 사람 중 자리 번호가 제일 작은 사람
    // 3) 새 방장은 "원래 방 id + -m + 횟수" 이름으로 새 세션(Relay)을 만들고, 나머지는 그 이름으로 다시 들어감
    //    (방 코드를 따로 주고받을 필요 없음. 새 방장 후보가 8초 안에 못 만들면 다음 후보가 대신 만듦)
    // 4) 다시 들어온 사람은 C_REJOIN 으로 "나 원래 몇 번 자리"를 알림 → 새 방장이 그 자리에 연결해 줌
    // 5) 공용 상태(기지 체력, 시세, 유성 파편, 탐사 쿨타임, 광석)는 모두가 스냅샷으로 이미 갖고 있어서 그대로 이어감.
    //    새 방장은 봇 조종, 유성 떨어뜨리기, 미사일 판정, 시세 계산을 이어받음.
    // - 나간 방장의 기지는 다른 사람이 나갔을 때와 똑같이 탈락 처리
    // - 음성 채팅은 처음 방 코드로 만든 채널을 그대로 써서 끊기지 않음
    public partial class Net
    {
        public bool migrating;          // 새 방장 찾는/연결하는 중
        public string migStatus = "";
        string baseId;                  // 처음 만든 방의 세션 id (방장 넘기기 이름의 뿌리)
        int migGen;                     // 몇 번째 방장 넘기기인지 (모두 같은 값)
        int oldHostSlot = -1;
        bool rejoinPending;             // 참가자: 새 방장에게 C_REJOIN 보내야 함
        float migJoinDeadline;
        float migInfoAcc;
        float rejoinWaitUntil;          // 새 방장: 이 시간까지 안 돌아온 사람은 나간 걸로
        int hostBotLv = -1;
        readonly bool[] slotConnected = new bool[MaxPlayers];
        readonly HashSet<int> awaiting = new HashSet<int>();
        readonly string[] knownProfile = new string[MaxPlayers]; // 다른 사람 프로필 (새 방장이 되면 다시 들어온 사람에게 전달)

        const float MigTurn = 8f, MigTotal = 45f, RejoinWait = 30f;

        void MigReset()
        {
            migrating = false; rejoinPending = false; migStatus = "";
            baseId = null; migGen = 0; oldHostSlot = -1; rejoinWaitUntil = 0f; hostBotLv = -1;
            awaiting.Clear();
            for (int i = 0; i < MaxPlayers; i++) { slotConnected[i] = false; knownProfile[i] = null; }
            Game.NetBotLv = -1;
        }

        // ---------- 방장이 끊겼을 때 (참가자 쪽) ----------
        bool TryMigrate()
        {
            var g = Game.I;
            if (g == null || !g.started || g.gameOver || string.IsNullOrEmpty(baseId) || mySlot < 0 || mySlot >= roster.Count) return false;
            int hostSlot = roster.FindIndex(r => !r.bot && r.owner == NetworkManager.ServerClientId);

            // 방장이 빠지면 살아남는 기지가 1개 이하 → 그냥 판 끝 (우승 화면 보여 주고 네트워크만 정리)
            int aliveOthers = 0;
            for (int i = 0; i < g.players.Count; i++) if (i != hostSlot && !g.players[i].dead) aliveOthers++;
            if (aliveOthers <= 1)
            {
                string hn = hostSlot >= 0 ? roster[hostSlot].name : L.T("방장");
                var s0 = session; session = null;
                if (s0 != null) LeaveQuiet(s0);
                if (hostSlot >= 0) g.NetPlayerLeft(hostSlot, hn);
                inGame = false; wasConnected = false; helloSent = false;
                return true;
            }

            // 새 방장 후보: 붙어 있던 사람 (방장 빼고), 자리 번호 순
            var cand = new List<int>();
            for (int i = 0; i < roster.Count && i < MaxPlayers; i++)
                if (!roster[i].bot && i != hostSlot && (slotConnected[i] || i == mySlot)) cand.Add(i);
            Migrate(cand, hostSlot);
            return true;
        }

        async void LeaveQuiet(ISession s)
        {
            try { await s.LeaveAsync(); } catch (System.Exception e) { Debug.Log("[도파민 방장 넘기기] 옛 방 나가기: " + e.Message); }
        }

        async void Migrate(List<int> cand, int hostSlot)
        {
            migrating = true; rejoinPending = false;
            wasConnected = false; helloSent = false;
            oldHostSlot = hostSlot;
            migGen++;
            string id = baseId + "-m" + migGen;
            string hostName = hostSlot >= 0 ? roster[hostSlot].name : L.T("방장");
            migStatus = hostName + L.T(" 님(방장)이 나갔어요. 새 방장으로 이어가는 중…");
            members.Clear();
            var old = session; session = null;
            if (Game.I != null) Game.I.NetMigrationBegin(hostSlot, hostName);
            if (old != null) { try { await old.LeaveAsync(); } catch (System.Exception e) { Debug.Log("[도파민 방장 넘기기] 옛 방 나가기: " + e.Message); } }

            // 네트워크가 완전히 꺼질 때까지 기다림 (켜진 채로는 새로 못 켬)
            float t0 = Time.realtimeSinceStartup;
            while (nm != null && (nm.ShutdownInProgress || nm.IsListening) && Time.realtimeSinceStartup - t0 < 6f)
            {
                if (nm.IsListening && !nm.ShutdownInProgress) nm.Shutdown();
                await Task.Delay(100);
            }

            int rank = cand.IndexOf(mySlot);
            float start = Time.realtimeSinceStartup;
            while (migrating && Time.realtimeSinceStartup - start < MigTotal)
            {
                float el = Time.realtimeSinceStartup - start;
                bool myTurn = rank >= 0 && el >= rank * MigTurn; // 내 차례가 오면 "있으면 들어가고 없으면 만들기"
                try
                {
                    ISession s;
                    if (myTurn) s = await MultiplayerService.Instance.CreateOrJoinSessionAsync(id, new SessionOptions { MaxPlayers = MaxPlayers }.WithRelayNetwork());
                    else s = await MultiplayerService.Instance.JoinSessionByIdAsync(id);
                    if (!migrating) { LeaveQuiet(s); return; } // 그사이 내가 나가기를 누름
                    session = s;
                    code = s.Code;
                    if (s.IsHost) BecomeHost();
                    else
                    {
                        rejoinPending = true;
                        migJoinDeadline = Time.realtimeSinceStartup + 20f;
                        migStatus = L.T("새 방장 컴퓨터에 연결 중…");
                    }
                    return;
                }
                catch (System.Exception e) { Debug.Log("[도파민 방장 넘기기] 아직 연결 안 됨: " + e.Message); }
                await Task.Delay(myTurn ? 1500 : 2000);
            }
            if (migrating) MigFail();
        }

        void MigFail()
        {
            migrating = false; rejoinPending = false; migStatus = "";
            bool wasInGame = inGame;
            Leave();
            if (wasInGame && Game.I != null) Game.I.NetHostGone();
        }

        void BecomeHost()
        {
            migrating = false; rejoinPending = false; migStatus = "";
            ulong me = nm.LocalClientId;
            members.Clear();
            members.Add(new NetMember { id = me, name = myName });
            awaiting.Clear();
            for (int i = 0; i < roster.Count; i++)
            {
                var e = roster[i];
                if (e.bot || i == mySlot) { e.owner = me; continue; }
                e.owner = ulong.MaxValue; // 다시 들어오면 C_REJOIN 으로 채워짐
                if (i != oldHostSlot && slotConnected[i]) awaiting.Add(i);
            }
            for (int i = 0; i < MaxPlayers; i++) lastProfile[i] = null; // 내 것 + 봇 것 다시 보내기
            rejoinWaitUntil = Time.realtimeSinceStartup + RejoinWait;
            if (hostBotLv >= 0) Game.NetBotLv = hostBotLv;
            if (Game.I != null) Game.I.NetBecameHost();
            SendMigInfo();
        }

        void SendRejoin()
        {
            rejoinPending = false; migrating = false; migStatus = "";
            for (int i = 0; i < MaxPlayers; i++) lastProfile[i] = null; // 내 프로필 다시 보내기
            var w = W();
            try { w.WriteByteSafe(C_REJOIN); w.WriteValueSafe(mySlot); w.WriteValueSafe(startSeed); w.WriteValueSafe(myName, false); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
            if (Game.I != null) Game.I.Toast(L.T("새 방장에게 다시 연결됐어요. 게임 계속!"), 2);
        }

        // ---------- 매 프레임 (Net.Update 에서) ----------
        void MigUpdate()
        {
            if (nm == null) return;
            if (rejoinPending && Time.realtimeSinceStartup > migJoinDeadline) { MigFail(); return; }
            if (!inGame || !registered || !nm.IsHost) return;
            var g = Game.I;
            if (g == null || !g.started) return;

            // 새 방장: 기다려도 안 돌아온 사람은 나간 걸로
            if (rejoinWaitUntil > 0f && Time.realtimeSinceStartup > rejoinWaitUntil)
            {
                rejoinWaitUntil = 0f;
                foreach (var s in awaiting) if (s < g.players.Count) g.NetPlayerLeft(s, roster[s].name);
                awaiting.Clear();
            }

            migInfoAcc += Time.unscaledDeltaTime;
            if (migInfoAcc >= 2f) SendMigInfo();
        }

        void SendMigInfo()
        {
            migInfoAcc = 0f;
            if (!registered || nm == null || !nm.IsHost || !inGame) return;
            var ids = new HashSet<ulong>(nm.ConnectedClientsIds);
            var w = W(256);
            try
            {
                w.WriteByteSafe(H_MIGINFO);
                w.WriteValueSafe(migGen);
                w.WriteValueSafe(Game.BotLv);
                w.WriteValueSafe(roster.Count);
                for (int i = 0; i < roster.Count; i++)
                {
                    var e = roster[i];
                    bool on = !e.bot && (e.owner == nm.LocalClientId || ids.Contains(e.owner));
                    if (i < MaxPlayers) slotConnected[i] = on;
                    w.WriteValueSafe(e.owner);
                    w.WriteValueSafe(on);
                }
                ToClients(ref w, NetworkDelivery.ReliableSequenced);
            }
            finally { w.Dispose(); }
        }

        void ReadMigInfo(ref FastBufferReader r)
        {
            int gen, lv, n;
            r.ReadValueSafe(out gen); r.ReadValueSafe(out lv); r.ReadValueSafe(out n);
            migGen = gen; hostBotLv = lv;
            for (int i = 0; i < n; i++)
            {
                ulong owner; bool on;
                r.ReadValueSafe(out owner); r.ReadValueSafe(out on);
                if (i < roster.Count) roster[i].owner = owner;
                if (i < MaxPlayers) slotConnected[i] = on;
            }
        }

        // 새 방장: 다시 들어온 사람을 원래 자리에 연결
        void HandleRejoin(ulong sender, ref FastBufferReader r)
        {
            int slot, seed; string n;
            r.ReadValueSafe(out slot); r.ReadValueSafe(out seed); r.ReadValueSafe(out n, false);
            var g = Game.I;
            bool ok = inGame && g != null && g.started && seed == startSeed && slot >= 0 && slot < roster.Count
                      && !roster[slot].bot && slot != mySlot && slot != oldHostSlot && roster[slot].owner == ulong.MaxValue;
            if (!ok)
            {
                var w = W();
                try { w.WriteByteSafe(H_REJECT); w.WriteValueSafe("이어서 할 자리를 못 찾았어요" /* 받는 쪽이 번역 */, false); ToClients(ref w, NetworkDelivery.ReliableSequenced, sender); }
                finally { w.Dispose(); }
                return;
            }
            roster[slot].owner = sender;
            awaiting.Remove(slot);
            members.RemoveAll(m => m.id == sender);
            members.Add(new NetMember { id = sender, name = roster[slot].name });
            // 다른 사람들 프로필(연구원/탈것/꾸미기…)을 이 사람에게 다시 보내 줌
            for (int i = 0; i < g.players.Count && i < MaxPlayers; i++)
            {
                if (i == slot) continue;
                string s = g.players[i].remote ? knownProfile[i] : lastProfile[i];
                if (string.IsNullOrEmpty(s)) continue;
                var w = W(512);
                try { w.WriteByteSafe(H_PROFILE); w.WriteValueSafe(i); w.WriteValueSafe(s, false); ToClients(ref w, NetworkDelivery.ReliableSequenced, sender); }
                finally { w.Dispose(); }
            }
            SendMigInfo();
        }

        // ---------- 화면: 방장 넘기는 중 안내 ----------
        void OnGUI()
        {
            if (!migrating && !rejoinPending) return;
            var g = Game.I;
            if (g == null || !g.started || g.UiLabel == null) return;
            GUI.depth = -8;
            float sc = g.UiScale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float VW = Screen.width / sc;
            var r = new Rect(VW / 2 - 300, 70, 600, 64);
            Game.UiFill(r, new Color(0.08f, 0.05f, 0.16f, 0.88f), 12f);
            string dots = new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);
            GUI.Label(new Rect(r.x + 18, r.y + 8, r.width - 36, r.height - 16),
                "<b>" + migStatus + dots + L.T("</b>\n<size=15>게임은 계속 돌아가요. 잠깐만 기다려 주세요</size>"), g.UiLabel);
        }
    }
}
