using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace Dopamin
{
    public class NetMember { public ulong id; public string name; public string race = "", look = ""; public bool ready, dressing; public Vector3 lpos; public float lyaw; public bool lhas; } // race/look/ready/dressing/lpos: 모선 대기실 (MothershipLobby.cs)
    public class RosterEntry { public string name, race; public bool bot; public ulong owner; public string look = ""; } // look: 대기실에서 입은 꾸미기 (출발 장면 기지 우주선)

    // 온라인 멀티플레이 (친구끼리 코드로 참가)
    // - 방 만들기/참가: Unity 세션 + Relay (포트포워딩 필요 없음)
    // - 게임 동기화: Netcode for GameObjects 의 메시지만 씀 (NetworkObject 프리팹 없음 → 코드로 씬을 만드는 지금 구조 그대로)
    // - 방장(호스트)이 공용 상태의 주인: 기지 체력, 미사일, 탈락/승리, 시세, 유성, 봇
    // - 각자 자기 캐릭터 이동/코인/가방은 자기 컴퓨터가 주인
    public partial class Net : MonoBehaviour
    {
        public static Net I;
        public const int MaxPlayers = 6;
        const string MSG = "dop";
        const float SendRate = 1f / 15f;

        // 메시지 종류
        const byte C_HELLO = 1, C_STATE = 2, C_MISSILE = 3, C_REPAIR = 4, C_SELL = 5, C_CLAIM = 6, C_PICK = 7, C_EXPLORE = 8, C_PROFILE = 9, C_RACE = 10, C_REJOIN = 11, C_TRADE = 12, C_LOBBYME = 14, C_LOBBYPOS = 15; // 13 = C_LUCK (Luck.cs)
        const byte H_LOBBY = 20, H_START = 21, H_SNAP = 22, H_MISSILE = 23, H_METEOR = 24, H_GRANT = 25, H_REJECT = 26, H_PICK = 27, H_GIVE = 28, H_PROFILE = 29, H_TOLOBBY = 30, H_PICKS = 31, H_MIGINFO = 32, H_TRADE = 33, H_LOBBYPOS = 35, H_BACK = 36; // 34 = H_LUCK (Luck.cs), 36 = 끊겼다 돌아온 사람에게 AI가 하던 상태 (NetMigrate.cs)

        // 게임 안에서 쓰는 상태
        public static bool Online { get { return I != null && I.inGame; } }
        public static bool IsHost { get { return Online && I.nm != null && I.nm.IsHost; } }
        public static bool IsClientOnly { get { return Online && !IsHost; } }

        public NetworkManager nm;
        ISession session;
        bool registered, helloSent, inGame, startPending, wasConnected, lobbyReturn;
        int startSeed;
        float sendAcc, profileAcc;
        readonly string[] lastProfile = new string[MaxPlayers];

        // 로비 (화면에서 읽음)
        public readonly List<NetMember> members = new List<NetMember>();
        public readonly List<RosterEntry> roster = new List<RosterEntry>();
        public int mySlot = -1;
        public int botCount;
        public bool busy;
        public string status = "", error = "", code = "";
        public string myName;
        public bool InSession { get { return session != null; } }

        // 종족 선택 (게임 시작 직후, 맵 만들기 전). 방장이 판정: 먼저 고른 사람이 임자
        public bool drafting;
        public float draftLeft;
        public readonly List<NetMember> draftMembers = new List<NetMember>();
        public readonly List<string> draftPicks = new List<string>(); // draftMembers 와 같은 순서, 안 골랐으면 ""
        public readonly List<string> draftOffers = new List<string>(); // 각자 받은 DNA 카드 2장 "a,b" (서로 안 겹침, 유저 2026-12-11)
        public string[] MyOffer { get { int i = MyDraftIdx; return i >= 0 && i < draftOffers.Count && draftOffers[i].Contains(",") ? draftOffers[i].Split(',') : null; } }
        bool OfferHas(int idx, string raceId) { return idx >= 0 && idx < draftOffers.Count && System.Array.IndexOf(draftOffers[idx].Split(','), raceId) >= 0; }
        float draftSendAcc;
        public int MyDraftIdx { get { return nm == null ? -1 : draftMembers.FindIndex(m => m.id == nm.LocalClientId); } }
        public bool AmHost { get { return nm != null && nm.IsHost; } }

        // 다른 사람 캐릭터 위치 (부드럽게 따라가게)
        public class Remote { public Vector3 pos; public float yaw, moving; public int room = -1; public bool stunned, running, drilling, has; }
        public Remote[] remote = new Remote[MaxPlayers];

        public static Net Ensure()
        {
            if (I != null) return I;
            var go = new GameObject("Net");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Net>();
            return I;
        }

        void Awake()
        {
            for (int i = 0; i < remote.Length; i++) remote[i] = new Remote();
            myName = Prefs.GetString("dop_name", "");
            if (string.IsNullOrEmpty(myName)) myName = L.T("광부") + Random.Range(100, 1000);
            Market.OnSold = OnLocalSell;
        }

        // ---------- 시작 / 연결 ----------
        void EnsureNM()
        {
            if (nm != null) return;
            nm = NetworkManager.Singleton;
            if (nm == null)
            {
                var go = new GameObject("NetworkManager");
                go.SetActive(false); // 설정 다 넣고 켜야 함
                var tr = go.AddComponent<UnityTransport>();
                nm = go.AddComponent<NetworkManager>();
                nm.NetworkConfig = new NetworkConfig { NetworkTransport = tr, EnableSceneManagement = false, ConnectionApproval = false };
                nm.RunInBackground = true;
                DontDestroyOnLoad(go);
                go.SetActive(true);
            }
            Application.runInBackground = true;
            nm.OnClientDisconnectCallback += OnDisconnect;
        }

        async System.Threading.Tasks.Task<bool> InitServices()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    // 같은 컴퓨터에서 창 두 개로 테스트해도 서로 다른 사람으로 보이게 프로필을 매번 새로
                    var opt = new InitializationOptions();
                    opt.SetProfile("p" + Random.Range(100000, 999999));
                    await UnityServices.InitializeAsync(opt);
                }
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                error = L.T("Unity 온라인 서비스에 연결 못 했어요. 프로젝트를 Unity Cloud에 연결했는지 확인해 주세요 (README의 '온라인 준비').");
                return false;
            }
        }

        public void SetName(string n)
        {
            n = (n ?? "").Trim();
            if (n.Length > 10) n = n.Substring(0, 10);
            if (n.Length == 0) return;
            myName = n;
            Prefs.SetString("dop_name", n);
        }

        public async void Host()
        {
            if (busy || session != null) return;
            busy = true; error = ""; status = L.T("방 만드는 중…");
            EnsureNM();
            if (!await InitServices()) { busy = false; status = ""; return; }
            try
            {
                var opts = new SessionOptions { MaxPlayers = MaxPlayers }.WithRelayNetwork();
                session = await MultiplayerService.Instance.CreateSessionAsync(opts);
                code = session.Code;
                baseId = session.Id;
                botCount = 0;
                status = "";
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                error = L.T("방을 못 만들었어요: ") + e.Message;
                session = null; status = "";
            }
            busy = false;
        }

        public async void Join(string joinCode)
        {
            if (busy || session != null) return;
            joinCode = (joinCode ?? "").Trim().ToUpperInvariant();
            if (joinCode.Length == 0) { error = L.T("코드를 입력해 주세요"); return; }
            busy = true; error = ""; status = L.T("참가하는 중…");
            EnsureNM();
            if (!await InitServices()) { busy = false; status = ""; return; }
            try
            {
                session = await MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode);
                code = session.Code;
                baseId = session.Id;
                status = L.T("방장 컴퓨터에 연결 중…");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                error = L.T("참가 못 했어요. 코드가 맞는지, 방이 아직 있는지 확인해 주세요.");
                session = null; status = "";
            }
            busy = false;
        }

        // 스팀 초대/친구 방 참가: 다른 방(로비)에 있으면 거기서 나와서 들어감. 게임 중이면 false
        public async void JoinInvite(string joinCode)
        {
            joinCode = (joinCode ?? "").Trim().ToUpperInvariant();
            if (joinCode.Length == 0 || busy || inGame || migrating) return;
            if (session != null && code == joinCode) return; // 이미 그 방
            if (session != null || drafting)
            {
                busy = true; status = L.T("지금 방에서 나오는 중…");
                var s = session; session = null;
                drafting = false; members.Clear(); roster.Clear(); mySlot = -1; code = "";
                helloSent = false; wasConnected = false; MigReset();
                if (s != null) { try { await s.LeaveAsync(); } catch (System.Exception e) { Debug.LogWarning("세션 나가기: " + e.Message); } }
                if (nm != null && nm.IsListening) nm.Shutdown();
                float t0 = Time.realtimeSinceStartup;
                while (nm != null && (nm.ShutdownInProgress || nm.IsListening) && Time.realtimeSinceStartup - t0 < 5f) await System.Threading.Tasks.Task.Delay(100);
                busy = false;
            }
            Join(joinCode);
        }

        public async void Leave()
        {
            drafting = false; draftMembers.Clear(); draftPicks.Clear(); draftOffers.Clear();
            MigReset();
            bool had = session != null || inGame;
            var s = session;
            session = null;
            inGame = false; startPending = false; helloSent = false; wasConnected = false;
            members.Clear(); roster.Clear(); mySlot = -1; code = ""; status = "";
            lobbyMeSent = null; myReady = false;
            if (!had) return;
            if (s != null)
            {
                try { await s.LeaveAsync(); } catch (System.Exception e) { Debug.LogWarning("세션 나가기: " + e.Message); }
            }
            if (nm != null && nm.IsListening) nm.Shutdown();
        }

        void OnDisconnect(ulong id)
        {
            if (nm == null || (session == null && !inGame)) return;
            if (nm.IsHost)
            {
                if (id == nm.LocalClientId) return;
                int mi = members.FindIndex(m => m.id == id);
                string who = mi >= 0 ? members[mi].name : L.T("누군가");
                if (mi >= 0) members.RemoveAt(mi);
                if (!inGame)
                {
                    int di = draftMembers.FindIndex(m => m.id == id);
                    if (di >= 0) { draftMembers.RemoveAt(di); draftPicks.RemoveAt(di); if (di < draftOffers.Count) draftOffers.RemoveAt(di); SendPicks(); }
                    SendLobby(); return;
                }
                int slot = roster.FindIndex(r => !r.bot && r.owner == id);
                if (slot >= 0) roster[slot].owner = ulong.MaxValue; // 끊긴 자리: AI가 대신 하다가 다시 들어오면(C_REJOIN) 돌려줌
                if (slot >= 0 && Game.I != null) Game.I.NetPlayerLeft(slot, who);
            }
            else HostGone();
        }

        void HostGone()
        {
            if (migrating) return; // 이미 새 방장 찾는 중
            if (session == null && !inGame) return;
            if (inGame && TryMigrate()) return; // 방장 넘기기 (NetMigrate.cs)
            bool wasInGame = inGame;
            Leave();
            if (wasInGame && Game.I != null) Game.I.NetHostGone();
            else error = L.T("방이 닫혔어요 (방장이 나갔거나 연결이 끊김)");
        }

        // ---------- 매 프레임 ----------
        void Update()
        {
            if (nm == null) return;
            if (nm.IsListening && !registered && nm.CustomMessagingManager != null)
            {
                nm.CustomMessagingManager.RegisterNamedMessageHandler(MSG, OnMessage);
                registered = true;
            }
            if (!nm.IsListening && registered) registered = false;

            if (nm.IsHost && session != null && members.Count == 0)
                members.Add(new NetMember { id = nm.LocalClientId, name = myName });

            if (!nm.IsHost && nm.IsConnectedClient) wasConnected = true;
            if (!nm.IsHost && wasConnected && !nm.IsListening) { HostGone(); return; }
            Keys.NetHold = Reconnecting && inGame; // 다시 연결하는 동안 게임 키 막기 (AI가 대신 하는 중)

            // 참가자: 연결되면 이름 보내기
            if (registered && !nm.IsHost && nm.IsConnectedClient && !helloSent)
            {
                helloSent = true;
                lobbyMeSent = null;
                status = "";
                if (rejoinPending) SendRejoin(); // 방장 넘기기 뒤 새 방장에게 "나 원래 몇 번 자리"
                else
                {
                    var w = W();
                    try { w.WriteByteSafe(C_HELLO); w.WriteValueSafe(myName, false); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
                    finally { w.Dispose(); }
                }
            }

            if (drafting)
            {
                draftLeft -= Time.unscaledDeltaTime;
                if (nm.IsHost)
                {
                    bool all = draftPicks.Count > 0 && !draftPicks.Contains("");
                    if (all && draftLeft > Abil.PickEndWait) { draftLeft = Abil.PickEndWait; SendPicks(); }
                    draftSendAcc += Time.unscaledDeltaTime;
                    if (draftSendAcc > 1f) SendPicks(); // 시간 맞추기
                    if (draftLeft <= 0f) FinishDraft();
                }
            }

            MigUpdate();
            if (!inGame || !registered) return;
            var g = Game.I;
            if (g == null || !g.started) return;

            g.NetSmoothRemotes(Time.deltaTime);

            // 프로필(연구원/탈것/베팅/코인): 바뀌면 보냄
            profileAcc += Time.unscaledDeltaTime;
            if (profileAcc >= 0.5f && Time.realtimeSinceStartup >= profileHoldUntil) // 다시 연결 직후엔 방장 쪽 상태(H_BACK)를 먼저 받음
            {
                profileAcc = 0f;
                for (int i = 0; i < g.players.Count && i < MaxPlayers; i++)
                {
                    var q = g.players[i];
                    if (q.remote) continue; // 내가 움직이는 사람만 (방장: 나 + 봇, 참가자: 나)
                    string s = g.NetProfile(q);
                    if (s == lastProfile[i]) continue;
                    lastProfile[i] = s;
                    if (nm.IsHost) SendProfile(i, s, ulong.MaxValue);
                    else
                    {
                        var pw = W(512);
                        try { pw.WriteByteSafe(C_PROFILE); pw.WriteValueSafe(s, false); ToHost(ref pw, NetworkDelivery.ReliableSequenced); }
                        finally { pw.Dispose(); }
                    }
                }
            }

            sendAcc += Time.unscaledDeltaTime;
            if (sendAcc < SendRate) return;
            sendAcc = 0f;
            if (nm.IsHost)
            {
                var w = W(1024);
                try { w.WriteByteSafe(H_SNAP); g.NetWriteSnap(ref w); ToClients(ref w, NetworkDelivery.UnreliableSequenced); }
                finally { w.Dispose(); }
            }
            else if (g.me != null && !g.me.dead)
            {
                var p = g.me;
                var w = W();
                try
                {
                    w.WriteByteSafe(C_STATE);
                    w.WriteValueSafe(p.pos);
                    w.WriteValueSafe(p.yaw);
                    w.WriteByteSafe((byte)Mathf.RoundToInt(Mathf.Clamp01(p.moving) * 255f));
                    w.WriteByteSafe((byte)(p.room == null ? 255 : g.rooms.IndexOf(p.room)));
                    w.WriteByteSafe((byte)((p.stun > 0f ? 1 : 0) | (p.running ? 2 : 0) | (p.drilling ? 4 : 0)));
                    ToHost(ref w, NetworkDelivery.UnreliableSequenced);
                }
                finally { w.Dispose(); }
            }
        }

        // ---------- 모선 대기실: 내 모습/준비 (MothershipLobby.cs 가 매 프레임 부름, 바뀔 때만 보냄) ----------
        public string myLobbyRace = "", myLobbyLook = "";
        public bool myReady, myDressing;
        string lobbyMeSent;

        public bool IsMe(NetMember m) { return m != null && nm != null && (nm.IsHost ? m.id == nm.LocalClientId : m.id == nm.LocalClientId && m.id != 0); }

        // 방장 말고 모두 준비 완료?
        public bool AllReady
        {
            get
            {
                if (nm == null) return false;
                foreach (var m in members) if (m.id != nm.LocalClientId && !m.ready) return false;
                return true;
            }
        }

        public void SetLobbyMe(string race, string look, bool ready, bool dressing)
        {
            myLobbyRace = race ?? ""; myLobbyLook = look ?? ""; myReady = ready; myDressing = dressing;
            if (session == null || inGame || nm == null || !registered) { if (session == null) lobbyMeSent = null; return; }
            string key = myLobbyRace + "|" + myLobbyLook + "|" + (ready ? "1" : "0") + (dressing ? "1" : "0");
            if (key == lobbyMeSent) return;
            if (nm.IsHost)
            {
                var m = members.Find(x => x.id == nm.LocalClientId);
                if (m == null) return;
                ApplyLobbyMe(m, key);
                lobbyMeSent = key;
                SendLobby();
            }
            else
            {
                if (!nm.IsConnectedClient || !helloSent) return;
                var w = W(512);
                try { w.WriteByteSafe(C_LOBBYME); w.WriteValueSafe(key, false); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
                finally { w.Dispose(); }
                lobbyMeSent = key;
            }
        }

        // 대기실에서 걸어 다니는 자리 (방 기준 x,z + 바라보는 방향). 1초에 10번까지, 바뀌었을 때만. 빠른 대신 잃어버려도 되는 길로
        Vector3 lposSent = new Vector3(9999f, 0f, 0f); float lyawSent, lposAcc; bool lposDirty;
        public void SetLobbyPos(Vector3 pos, float yaw)
        {
            if (session == null || inGame || nm == null || !registered) return;
            lposAcc += Time.unscaledDeltaTime;
            if (lposAcc < 0.1f) return;
            if (nm.IsHost)
            {
                var me = members.Find(x => x.id == nm.LocalClientId);
                if (me != null && ((me.lpos - pos).sqrMagnitude > 0.0004f || Mathf.Abs(Mathf.DeltaAngle(me.lyaw, yaw)) > 2f || !me.lhas)) { me.lpos = pos; me.lyaw = yaw; me.lhas = true; lposDirty = true; }
                if (!lposDirty && lposAcc < 1f) return; // 안 바뀌어도 1초마다 한 번 (잃어버린 소식 메우기)
                lposAcc = 0f; lposDirty = false;
                var w = W(512);
                try
                {
                    w.WriteByteSafe(H_LOBBYPOS);
                    int cnt = 0; foreach (var m in members) if (m.lhas) cnt++;
                    w.WriteValueSafe(cnt);
                    foreach (var m in members) if (m.lhas) { w.WriteValueSafe(m.id); w.WriteValueSafe(m.lpos.x); w.WriteValueSafe(m.lpos.z); w.WriteValueSafe(m.lyaw); }
                    ToClients(ref w, NetworkDelivery.UnreliableSequenced);
                }
                finally { w.Dispose(); }
            }
            else
            {
                if (!nm.IsConnectedClient || !helloSent) return;
                if ((lposSent - pos).sqrMagnitude < 0.0004f && Mathf.Abs(Mathf.DeltaAngle(lyawSent, yaw)) < 2f && lposAcc < 1f) return;
                lposAcc = 0f; lposSent = pos; lyawSent = yaw;
                var w = W(64);
                try { w.WriteByteSafe(C_LOBBYPOS); w.WriteValueSafe(pos.x); w.WriteValueSafe(pos.z); w.WriteValueSafe(yaw); ToHost(ref w, NetworkDelivery.UnreliableSequenced); }
                finally { w.Dispose(); }
            }
        }

        static bool ApplyLobbyMe(NetMember m, string key)
        {
            var f = (key ?? "").Split('|');
            if (f.Length < 3 || f[2].Length < 2) return false;
            m.race = f[0].Length > 20 ? f[0].Substring(0, 20) : f[0];
            m.look = f[1].Length > 400 ? "" : f[1];
            m.ready = f[2][0] == '1'; m.dressing = f[2][1] == '1';
            return true;
        }

        // ---------- 보내기 ----------
        static FastBufferWriter W(int size = 256) { return new FastBufferWriter(size, Allocator.Temp, 60000); }

        bool CanSend { get { return nm != null && nm.IsListening && nm.CustomMessagingManager != null; } } // 방장 넘기는 중엔 잠깐 못 보냄

        void ToHost(ref FastBufferWriter w, NetworkDelivery d)
        {
            if (!CanSend) return;
            nm.CustomMessagingManager.SendNamedMessage(MSG, NetworkManager.ServerClientId, w, d);
        }

        void ToClients(ref FastBufferWriter w, NetworkDelivery d, ulong only = ulong.MaxValue)
        {
            if (!CanSend) return;
            foreach (var id in nm.ConnectedClientsIds)
            {
                if (id == nm.LocalClientId) continue;
                if (only != ulong.MaxValue && id != only) continue;
                nm.CustomMessagingManager.SendNamedMessage(MSG, id, w, d);
            }
        }

        void SendLobby()
        {
            if (!registered || !nm.IsHost) return;
            var w = W(2048);
            try
            {
                w.WriteByteSafe(H_LOBBY);
                w.WriteValueSafe(botCount);
                w.WriteValueSafe(members.Count);
                foreach (var m in members)
                {
                    w.WriteValueSafe(m.name, false); w.WriteValueSafe(m.id);
                    w.WriteValueSafe(m.race ?? "", false); w.WriteValueSafe(m.look ?? "", false);
                    w.WriteValueSafe(m.ready); w.WriteValueSafe(m.dressing);
                }
                ToClients(ref w, NetworkDelivery.ReliableFragmentedSequenced);
            }
            finally { w.Dispose(); }
        }

        public void SetBots(int n)
        {
            botCount = Mathf.Clamp(n, 0, MaxPlayers - members.Count);
            SendLobby();
        }

        // 방장: 게임 시작 → 먼저 종족 선택 (모두 같은 화면). 끝나면 FinishDraft 가 실제로 판을 시작
        public void StartMatch()
        {
            if (!AmHost || inGame || drafting || members.Count + botCount < 2 || !AllReady) return;
            draftMembers.Clear(); draftPicks.Clear(); draftOffers.Clear();
            // DNA 카드 나눠 주기: 12종족을 섞어서 한 사람에 2장씩 (최대 6명 = 12장이라 겹치지 않음)
            var deck = new List<string>();
            foreach (var rd in DB.Races) deck.Add(rd.id);
            U.Shuffle(deck);
            int di = 0;
            foreach (var m in members) { draftMembers.Add(new NetMember { id = m.id, name = m.name }); draftPicks.Add(""); draftOffers.Add(deck[di % deck.Count] + "," + deck[(di + 1) % deck.Count]); di += 2; }
            drafting = true;
            draftLeft = Abil.PickTime;
            SendPicks();
        }

        // 내가 종족을 고름 (방장은 바로 판정, 참가자는 방장에게 요청)
        public void Pick(string raceId)
        {
            if (!drafting) return;
            if (nm.IsHost) { TryPick(MyDraftIdx, raceId); return; }
            int me = MyDraftIdx;
            if (me >= 0 && OfferHas(me, raceId)) draftPicks[me] = raceId; // 화면엔 바로 보이게 (방장이 거절하면 다음 소식에 되돌아감)
            var w = W();
            try { w.WriteByteSafe(C_RACE); w.WriteValueSafe(raceId, false); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        void TryPick(int idx, string raceId)
        {
            if (!drafting || idx < 0 || idx >= draftPicks.Count) return;
            bool valid = false;
            foreach (var rd in DB.Races) if (rd.id == raceId) valid = true;
            if (!valid || !OfferHas(idx, raceId)) return; // 내가 받은 카드 2장 중에서만
            for (int i = 0; i < draftPicks.Count; i++) if (i != idx && draftPicks[i] == raceId) { SendPicks(); return; } // 이미 누가 가져감
            draftPicks[idx] = raceId;
            SendPicks();
        }

        void SendPicks()
        {
            draftSendAcc = 0f;
            if (!registered || nm == null || !nm.IsHost) return;
            var w = W(1024);
            try
            {
                w.WriteByteSafe(H_PICKS);
                w.WriteValueSafe(drafting);
                w.WriteValueSafe(draftLeft);
                w.WriteValueSafe(draftMembers.Count);
                for (int i = 0; i < draftMembers.Count; i++) { w.WriteValueSafe(draftMembers[i].name, false); w.WriteValueSafe(draftMembers[i].id); w.WriteValueSafe(draftPicks[i], false); w.WriteValueSafe(i < draftOffers.Count ? draftOffers[i] : "", false); }
                ToClients(ref w, NetworkDelivery.ReliableSequenced);
            }
            finally { w.Dispose(); }
        }

        // 시간 끝: 안 고른 사람 → 남은 종족 중 랜덤, 봇도 남은 것 중에서. 그리고 판 시작
        void FinishDraft()
        {
            drafting = false;
            var free = new List<string>();
            // 안 고른 사람 → 받은 카드 2장 중 랜덤 (다른 사람이 이미 가진 건 빼고)
            for (int i = 0; i < draftPicks.Count; i++)
            {
                if (!string.IsNullOrEmpty(draftPicks[i])) continue;
                var mine = new List<string>();
                if (i < draftOffers.Count) foreach (var o in draftOffers[i].Split(',')) if (o.Length > 0 && !draftPicks.Contains(o)) mine.Add(o);
                if (mine.Count > 0) draftPicks[i] = U.Pick(mine);
            }
            foreach (var rd in DB.Races) if (!draftPicks.Contains(rd.id)) free.Add(rd.id);
            U.Shuffle(free);
            int k = 0;
            for (int i = 0; i < draftPicks.Count; i++) if (string.IsNullOrEmpty(draftPicks[i])) draftPicks[i] = free[k++];
            int seed = Random.Range(1, int.MaxValue);
            roster.Clear();
            for (int i = 0; i < draftMembers.Count; i++) { var mm = members.Find(x => x.id == draftMembers[i].id); roster.Add(new RosterEntry { name = draftMembers[i].name, race = draftPicks[i], bot = false, owner = draftMembers[i].id, look = mm != null ? mm.look ?? "" : "" }); }
            for (int b = 0; b < botCount && roster.Count < MaxPlayers && k < free.Count; b++) { var id = free[k++]; roster.Add(new RosterEntry { name = DB.Race(id).name, race = id, bot = true, owner = nm.LocalClientId }); }
            SendPicks(); // drafting=false 알림
            var w = W(1024);
            try
            {
                w.WriteByteSafe(H_START);
                w.WriteValueSafe(seed);
                w.WriteValueSafe(roster.Count);
                foreach (var r in roster) { w.WriteValueSafe(r.name, false); w.WriteValueSafe(r.race, false); w.WriteValueSafe(r.bot); w.WriteValueSafe(r.owner); w.WriteValueSafe(r.look ?? "", false); }
                w.WriteValueSafe(Rules.MyToNet(), false); // 방 규칙 (Rules.cs)
                ToClients(ref w, NetworkDelivery.ReliableFragmentedSequenced);
            }
            finally { w.Dispose(); }
            Rules.SetNet(Rules.MyToNet());
            BeginLocal(seed);
        }

        void BeginLocal(int seed)
        {
            for (int i = 0; i < lastProfile.Length; i++) lastProfile[i] = null;
            mySlot = roster.FindIndex(r => !r.bot && r.owner == nm.LocalClientId);
            for (int i = 0; i < remote.Length; i++) remote[i] = new Remote();
            inGame = true;
            startPending = true;
            startSeed = seed;
            if (Game.I != null) Game.I.Restart(true); else new GameObject("Game").AddComponent<Game>();
        }

        // 방장: 판 끝나고 모두 같은 방 로비로
        public void BackToLobby()
        {
            if (!AmHost || !inGame) return;
            var w = W();
            try { w.WriteByteSafe(H_TOLOBBY); ToClients(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
            ToLobbyLocal();
            SendLobby();
        }

        void ToLobbyLocal()
        {
            Game.NetBotLv = -1;
            inGame = false; roster.Clear(); mySlot = -1;
            lobbyReturn = true;
            foreach (var m in members) m.ready = false; // 대기실로 돌아오면 다시 준비
            myReady = false; lobbyMeSent = null;
            if (Game.I != null) Game.I.Restart(true);
        }

        public static bool TakeLobbyReturn()
        {
            if (I == null || !I.lobbyReturn) return false;
            I.lobbyReturn = false;
            return I.session != null;
        }

        // Game.Awake 에서 부름: 온라인 시작이면 같은 씨앗으로 맵을 만듦
        public static bool TakeStart(out int seed)
        {
            seed = 0;
            if (I == null || !I.startPending) return false;
            I.startPending = false;
            seed = I.startSeed;
            return true;
        }

        public void SendMissile(int from, int target, bool guard, bool big = false, bool crit = false)
        {
            var w = W();
            try { w.WriteByteSafe(H_MISSILE); w.WriteValueSafe(from); w.WriteValueSafe(target); w.WriteValueSafe(guard); w.WriteValueSafe(big); w.WriteValueSafe(crit); ToClients(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        void SendProfile(int slot, string s, ulong except)
        {
            if (!CanSend) return;
            var w = W(512);
            try
            {
                w.WriteByteSafe(H_PROFILE); w.WriteValueSafe(slot); w.WriteValueSafe(s, false);
                foreach (var id in nm.ConnectedClientsIds)
                    if (id != nm.LocalClientId && id != except) nm.CustomMessagingManager.SendNamedMessage(MSG, id, w, NetworkDelivery.ReliableSequenced);
            }
            finally { w.Dispose(); }
        }

        public void SendPick(int type, int idx, bool alive, string k, Vector3 at)
        {
            var w = W();
            try { w.WriteByteSafe(H_PICK); w.WriteByteSafe((byte)type); w.WriteValueSafe(idx); w.WriteValueSafe(alive); w.WriteValueSafe(k ?? "cu", false); w.WriteValueSafe(at.x); w.WriteValueSafe(at.z); ToClients(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendClaimPick(int type, int idx)
        {
            var w = W();
            try { w.WriteByteSafe(C_PICK); w.WriteByteSafe((byte)type); w.WriteValueSafe(idx); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendGive(int slot, string k, int n, string note)
        {
            if (slot < 0 || slot >= roster.Count || roster[slot].owner == ulong.MaxValue) return; // 끊겨서 AI가 하는 자리엔 안 보냄 (NetMigrate.cs)
            var w = W();
            try { w.WriteByteSafe(H_GIVE); w.WriteValueSafe(k, false); w.WriteValueSafe(n); w.WriteValueSafe(note, false); ToClients(ref w, NetworkDelivery.ReliableSequenced, roster[slot].owner); }
            finally { w.Dispose(); }
        }

        public void SendExplore(int idx)
        {
            var w = W();
            try { w.WriteByteSafe(C_EXPLORE); w.WriteValueSafe(idx); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void RequestMissile(int target, bool big = false)
        {
            var w = W();
            try { w.WriteByteSafe(C_MISSILE); w.WriteValueSafe(target); w.WriteValueSafe(big); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendRepair()
        {
            var w = W();
            try { w.WriteByteSafe(C_REPAIR); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        void OnLocalSell(Miner p, string ore, int n)
        {
            if (!IsClientOnly || Game.I == null || p != Game.I.me) return;
            var w = W();
            try { w.WriteByteSafe(C_SELL); w.WriteValueSafe(ore, false); w.WriteValueSafe(n); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendMeteor(Vector3 from, Vector3 to, bool gold = false)
        {
            var w = W();
            try { w.WriteByteSafe(H_METEOR); w.WriteValueSafe(from); w.WriteValueSafe(to); w.WriteValueSafe(gold); ToClients(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendClaim(int chunkId, int space)
        {
            var w = W();
            try { w.WriteByteSafe(C_CLAIM); w.WriteValueSafe(chunkId); w.WriteValueSafe(space); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendGrant(int slot, int got)
        {
            if (slot < 0 || slot >= roster.Count || roster[slot].owner == ulong.MaxValue) return; // 끊겨서 AI가 하는 자리엔 안 보냄 (NetMigrate.cs)
            var w = W();
            try { w.WriteByteSafe(H_GRANT); w.WriteValueSafe(got); ToClients(ref w, NetworkDelivery.ReliableSequenced, roster[slot].owner); }
            finally { w.Dispose(); }
        }

        // 거래 (Trade.cs): 참가자 → 방장
        public void SendTrade(string msg)
        {
            if (!CanSend) return;
            var w = W(512);
            try { w.WriteByteSafe(C_TRADE); w.WriteValueSafe(msg, false); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        // 거래: 방장 → 한 참가자
        public void SendTradeTo(int slot, string msg)
        {
            if (!CanSend || slot < 0 || slot >= roster.Count || roster[slot].bot || roster[slot].owner == ulong.MaxValue) return;
            var w = W(512);
            try { w.WriteByteSafe(H_TRADE); w.WriteValueSafe(msg, false); ToClients(ref w, NetworkDelivery.ReliableSequenced, roster[slot].owner); }
            finally { w.Dispose(); }
        }

        // ---------- 받기 ----------
        int SlotOf(ulong clientId) { return roster.FindIndex(r => !r.bot && r.owner == clientId); }

        void OnMessage(ulong sender, FastBufferReader r)
        {
            try { Handle(sender, ref r); }
            catch (System.Exception e) { Debug.LogWarning("[도파민 네트워크] 메시지 처리 실패: " + e); }
        }

        void Handle(ulong sender, ref FastBufferReader r)
        {
            byte op;
            r.ReadByteSafe(out op);
            var g = Game.I;
            if (nm.IsHost)
            {
                if (op == C_HELLO)
                {
                    string n; r.ReadValueSafe(out n, false);
                    if (inGame || drafting || members.Count >= MaxPlayers)
                    {
                        var w = W();
                        try { w.WriteByteSafe(H_REJECT); w.WriteValueSafe(inGame || drafting ? "이미 게임이 시작된 방이에요" : "방이 꽉 찼어요" /* 한국어로 보내고 받는 쪽이 번역 */, false); ToClients(ref w, NetworkDelivery.ReliableSequenced, sender); }
                        finally { w.Dispose(); }
                        return;
                    }
                    if (string.IsNullOrEmpty(n)) n = L.T("광부");
                    if (n.Length > 10) n = n.Substring(0, 10);
                    members.RemoveAll(m => m.id == sender);
                    members.Add(new NetMember { id = sender, name = n });
                    botCount = Mathf.Clamp(botCount, 0, MaxPlayers - members.Count);
                    SendLobby();
                    return;
                }
                if (op == C_REJOIN) { HandleRejoin(sender, ref r); return; }
                if (op == C_LOBBYME)
                {
                    string ls; r.ReadValueSafe(out ls, false);
                    var lm = members.Find(m => m.id == sender);
                    if (lm != null && !inGame && ApplyLobbyMe(lm, ls)) SendLobby();
                    return;
                }
                if (op == C_LOBBYPOS)
                {
                    float x, z, yw; r.ReadValueSafe(out x); r.ReadValueSafe(out z); r.ReadValueSafe(out yw);
                    var lm = members.Find(m => m.id == sender);
                    if (lm != null && !inGame && !float.IsNaN(x) && !float.IsNaN(z)) { lm.lpos = new Vector3(Mathf.Clamp(x, -20f, 20f), 0.2f, Mathf.Clamp(z, -20f, 20f)); lm.lyaw = yw; lm.lhas = true; lposDirty = true; }
                    return;
                }
                if (op == C_RACE)
                {
                    string rid; r.ReadValueSafe(out rid, false);
                    TryPick(draftMembers.FindIndex(m => m.id == sender), rid);
                    return;
                }
                if (!inGame || g == null || !g.started) return;
                int slot = SlotOf(sender);
                if (slot < 0 || slot >= g.players.Count) return;
                switch (op)
                {
                    case C_STATE:
                        {
                            var rm = remote[slot];
                            Vector3 pos; float yaw; byte mv, room, fl;
                            r.ReadValueSafe(out pos); r.ReadValueSafe(out yaw); r.ReadByteSafe(out mv); r.ReadByteSafe(out room); r.ReadByteSafe(out fl);
                            rm.pos = pos; rm.yaw = yaw; rm.moving = mv / 255f; rm.room = room == 255 ? -1 : room; rm.stunned = (fl & 1) != 0; rm.running = (fl & 2) != 0; rm.drilling = (fl & 4) != 0; rm.has = true;
                            break;
                        }
                    case C_MISSILE: { int t; bool big; r.ReadValueSafe(out t); r.ReadValueSafe(out big); g.NetMissileRequest(slot, t, big); break; }
                    case C_REPAIR: g.NetRepair(slot); break;
                    case C_SELL: { string k; int n; r.ReadValueSafe(out k, false); r.ReadValueSafe(out n); g.NetSold(slot, k, n); break; }
                    case C_CLAIM: { int id, space; r.ReadValueSafe(out id); r.ReadValueSafe(out space); g.NetClaim(slot, id, space); break; }
                    case C_PICK: { byte t; int idx; r.ReadByteSafe(out t); r.ReadValueSafe(out idx); g.NetClaimPick(slot, t, idx); break; }
                    case C_EXPLORE: { int idx; r.ReadValueSafe(out idx); g.NetExplored(idx); break; }
                    case C_PROFILE: { string s; r.ReadValueSafe(out s, false); knownProfile[slot] = s; g.NetApplyProfile(slot, s); SendProfile(slot, s, sender); break; }
                    case C_TRADE: { string s; r.ReadValueSafe(out s, false); g.TradeHandle(slot, s); break; } // 거래 (Trade.cs)
                    case C_LUCK: { string s; r.ReadValueSafe(out s, false); if (!g.QcFromClient(slot, s) && !g.LooseFromClient(slot, s)) g.LuckFromClient(slot, s); break; } // 버린 광석 (OreDrop.cs) // 운빨 이벤트 (Luck.cs)
                }
                return;
            }

            // 참가자 쪽
            switch (op)
            {
                case H_LOBBY:
                    {
                        int bots, n; r.ReadValueSafe(out bots); r.ReadValueSafe(out n);
                        botCount = bots;
                        var oldM = new List<NetMember>(members); // 걷는 자리는 H_LOBBYPOS 로 따로 오니 그대로 둠
                        members.Clear();
                        for (int i = 0; i < n; i++)
                        {
                            var m = new NetMember();
                            r.ReadValueSafe(out m.name, false); r.ReadValueSafe(out m.id);
                            r.ReadValueSafe(out m.race, false); r.ReadValueSafe(out m.look, false);
                            r.ReadValueSafe(out m.ready); r.ReadValueSafe(out m.dressing);
                            var om = oldM.Find(x => x.id == m.id);
                            if (om != null) { m.lpos = om.lpos; m.lyaw = om.lyaw; m.lhas = om.lhas; }
                            members.Add(m);
                        }
                        break;
                    }
                case H_LOBBYPOS:
                    {
                        int n; r.ReadValueSafe(out n);
                        for (int i = 0; i < n && i < 16; i++)
                        {
                            ulong id; float x, z, yw;
                            r.ReadValueSafe(out id); r.ReadValueSafe(out x); r.ReadValueSafe(out z); r.ReadValueSafe(out yw);
                            var m = members.Find(q => q.id == id);
                            if (m != null) { m.lpos = new Vector3(x, 0.2f, z); m.lyaw = yw; m.lhas = true; }
                        }
                        break;
                    }
                case H_PICKS:
                    {
                        bool on; float left; int n;
                        r.ReadValueSafe(out on); r.ReadValueSafe(out left); r.ReadValueSafe(out n);
                        draftMembers.Clear(); draftPicks.Clear(); draftOffers.Clear();
                        for (int i = 0; i < n; i++)
                        {
                            var m = new NetMember(); string pk, of;
                            r.ReadValueSafe(out m.name, false); r.ReadValueSafe(out m.id); r.ReadValueSafe(out pk, false); r.ReadValueSafe(out of, false);
                            draftMembers.Add(m); draftPicks.Add(pk); draftOffers.Add(of);
                        }
                        drafting = on && !inGame; draftLeft = left;
                        break;
                    }
                case H_START:
                    {
                        drafting = false;
                        int seed, n; r.ReadValueSafe(out seed); r.ReadValueSafe(out n);
                        roster.Clear();
                        for (int i = 0; i < n; i++)
                        {
                            var e = new RosterEntry();
                            r.ReadValueSafe(out e.name, false); r.ReadValueSafe(out e.race, false); r.ReadValueSafe(out e.bot); r.ReadValueSafe(out e.owner); r.ReadValueSafe(out e.look, false);
                            roster.Add(e);
                        }
                        string rs = ""; try { r.ReadValueSafe(out rs, false); } catch (System.Exception) { rs = ""; } // 방 규칙 (Rules.cs)
                        Rules.SetNet(rs);
                        BeginLocal(seed);
                        break;
                    }
                case H_REJECT:
                    {
                        string s; r.ReadValueSafe(out s, false); s = L.T(s); // 방장이 한국어로 보냄 → 내 언어로
                        bool wasIn = inGame;
                        Leave();
                        error = s;
                        if (wasIn && g != null) g.NetHostGone(); // 방장 넘기기 뒤 다시 못 들어감
                        break;
                    }
                case H_BACK: { string bd; r.ReadValueSafe(out bd, false); if (g != null && g.started) g.NetTakeBack(bd); break; } // AI가 하던 내 캐릭터 돌려받기
                case H_SNAP: if (inGame && g != null && g.started) g.NetReadSnap(ref r); break;
                case H_MISSILE: { int f, t; bool gd, big, crit; r.ReadValueSafe(out f); r.ReadValueSafe(out t); r.ReadValueSafe(out gd); r.ReadValueSafe(out big); r.ReadValueSafe(out crit); if (g != null && g.started) g.NetMissile(f, t, gd, big, crit); break; }
                case H_PICK:
                    {
                        byte t; int idx; bool alive; string k; float x, z;
                        r.ReadByteSafe(out t); r.ReadValueSafe(out idx); r.ReadValueSafe(out alive); r.ReadValueSafe(out k, false); r.ReadValueSafe(out x); r.ReadValueSafe(out z);
                        if (g != null && g.started) g.NetPickState(t, idx, alive, k, x, z);
                        break;
                    }
                case H_GIVE: { string k, note; int n; r.ReadValueSafe(out k, false); r.ReadValueSafe(out n); r.ReadValueSafe(out note, false); if (g != null && g.started) g.NetGive(k, n, note); break; }
                case H_PROFILE: { int s; string pf; r.ReadValueSafe(out s); r.ReadValueSafe(out pf, false); if (s >= 0 && s < MaxPlayers) knownProfile[s] = pf; if (inGame && g != null && g.started) g.NetApplyProfile(s, pf); break; }
                case H_TOLOBBY: if (inGame) ToLobbyLocal(); break;
                case H_MIGINFO: ReadMigInfo(ref r); break;
                case H_METEOR: { Vector3 a, b; bool gold; r.ReadValueSafe(out a); r.ReadValueSafe(out b); r.ReadValueSafe(out gold); if (g != null && g.started) g.StartMeteorAt(a, b, gold); break; }
                case H_GRANT: { int got; r.ReadValueSafe(out got); if (g != null && g.started) g.NetGranted(got); break; }
                case H_TRADE: { string s; r.ReadValueSafe(out s, false); if (g != null && g.started) g.TradeOnEvent(s); break; }
                case H_LUCK: { string s; r.ReadValueSafe(out s, false); if (g != null && g.started && !g.AiFromHost(s) && !g.QcFromHost(s) && !g.LooseFromHost(s)) g.LuckFromHost(s); break; } // 버린 광석 (OreDrop.cs)
            }
        }
    }
}
