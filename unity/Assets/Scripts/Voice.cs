using System.Collections.Generic;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Vivox;

namespace Dopamin
{
    // 음성 채팅 (Unity Vivox)
    // - 근접 음성: 가까이 있는 사람 목소리만 들림 (멀수록 작게). 건물 안은 멀리 떨어진 방이라 밖이랑 자연스럽게 분리됨
    // - 무전(기본 V, 누르는 동안): 고른 한 사람에게만 멀리서도 들림. 내 목소리는 내 주변 사람에게도 그냥 들림(혼잣말처럼)
    //   무전 상대의 목소리는 그 사람 귀에만 들리고, 상대 주변 사람에겐 안 들림
    // - 전체 방송(기본 G, 누르는 동안). 키는 Keys.cs "음성" 묶음에서 바꿀 수 있음: 모두에게 들림
    // - 탈락한 사람: 살아 있는 사람에겐 안 들림. 탈락한 사람끼리는 V/G로 대화 가능, 주변 소리는 카메라 위치에서 들음
    //   살아 있는 사람 목소리는 들림: 관전 카메라 주변 근접 음성 + 모든 무전/방송 (남의 1:1 무전도 엿들을 수 있음)
    //
    // 원리: 채널 2개에 모두 들어감
    //   near  = 위치 채널(근접). 평소엔 여기로만 말함
    //   radio = 일반 채널(무전). 여기 들어온 사람은 기본으로 전부 "내 쪽에서만 음소거"
    //   무전/방송 키를 누르면 두 채널 모두로 말하고, 텍스트 신호로 "지금 누구한테 말하는 중"을 알림
    //   → 받는 사람만 radio 쪽에서 그 사람 음소거를 풀고, near 쪽은 잠깐 음소거(같은 목소리 두 번 안 들리게)
    //
    // Net.cs / Game 코드는 건드리지 않음. 온라인 게임이 시작되면 알아서 켜지고 끝나면 꺼짐
    public class Voice : MonoBehaviour
    {
        public static Voice I;

        // 근접 음성 거리 (미터)
        const int AudibleDist = 32, ConvDist = 6;
        const float SignalEvery = 1.5f, SignalTimeout = 3.5f, PosEvery = 0.1f;
        const int TO_ALL = -1, TO_DEAD = -2;

        enum St { Off, Starting, On, Failed }
        St st = St.Off;
        string near, radio;     // 이번 판 채널 이름
        bool nearJoined, radioJoined, subscribed;
        string error = "";

        // 키 설정
        public bool nearMic = true;          // N: 근접 마이크 켜기/끄기
        int target = -1;                     // 무전 상대 슬롯
        int talkMode;                        // 0 안 함, 1 무전, 2 방송
        public int TalkMode { get { return talkMode; } } // 업적에서 읽음
        int sentMode = -99, sentTarget = -99;
        float signalT, posT;

        // 전송 모드 (비동기라 겹치지 않게)
        int wantTx = -1, haveTx = -2; bool txBusy;

        // 슬롯별 참가자
        readonly Dictionary<int, VivoxParticipant> nearP = new Dictionary<int, VivoxParticipant>();
        readonly Dictionary<int, VivoxParticipant> radioP = new Dictionary<int, VivoxParticipant>();
        VivoxParticipant selfNear;
        // 지금 나한테 무전/방송하는 사람: 슬롯 → (모드, 마지막 신호 시각)
        class Incoming { public int mode; public float t; }
        readonly Dictionary<int, Incoming> incoming = new Dictionary<int, Incoming>();

        Font font; GUIStyle sL, sS, sTag;

        // ---------- 플레이어별 음소거 / 신고 (Esc 메뉴 → "플레이어" 창, VoicePlayers.cs) ----------
        // 음소거: 그 사람 목소리를 내 쪽에서만 끔 (근접 + 무전 둘 다). 스팀 ID 가 있으면 기억해서 다음 판에도 계속 음소거 (Prefs "voice_muted")
        // 스팀에서 차단한 사람은 처음부터 음소거
        // 신고: 스팀 오버레이로 그 사람 프로필을 열어 줌 → 프로필의 "…" 메뉴에서 신고/차단 (스팀 공식 신고). 신고하면 자동 음소거
        readonly HashSet<int> mutedSlots = new HashSet<int>();
        static HashSet<ulong> mutedIds;
        readonly Dictionary<int, bool> appliedMute = new Dictionary<int, bool>();
        float muteCheckT;

        static HashSet<ulong> MutedIds
        {
            get
            {
                if (mutedIds == null)
                {
                    mutedIds = new HashSet<ulong>();
                    foreach (var t in Prefs.GetString("voice_muted", "").Split(',')) { ulong v; if (ulong.TryParse(t, out v) && v != 0) mutedIds.Add(v); }
                }
                return mutedIds;
            }
        }
        static void SaveMutedIds()
        {
            var l = new List<string>(); foreach (var v in MutedIds) l.Add(v.ToString());
            Prefs.SetString("voice_muted", string.Join(",", l.ToArray())); Prefs.Save();
        }

        static ulong SteamOf(int s) { var g = Game.I; return g != null && s >= 0 && s < g.players.Count ? g.players[s].steamId : 0; }

        public bool IsMuted(int s)
        {
            if (mutedSlots.Contains(s)) return true;
            ulong id = SteamOf(s);
            return id != 0 && (MutedIds.Contains(id) || SteamHub.IsIgnored(id));
        }
        public bool BlockedOnSteam(int s) { return SteamHub.IsIgnored(SteamOf(s)); }

        public void SetMuted(int s, bool on)
        {
            ulong id = SteamOf(s);
            if (on) { mutedSlots.Add(s); if (id != 0 && MutedIds.Add(id)) SaveMutedIds(); }
            else { mutedSlots.Remove(s); if (id != 0 && MutedIds.Remove(id)) SaveMutedIds(); }
            RefreshMute(s);
        }

        // 신고: 스팀 프로필 열기 + 음소거. 스팀 ID 를 모르면 false
        public bool Report(int s)
        {
            ulong id = SteamOf(s);
            SetMuted(s, true);
            if (id == 0 || !SteamHub.Ready) return false;
            SteamHub.OpenProfile(id);
            return true;
        }

        // 지금 말하는 중인지 (플레이어 창에 표시)
        public bool Talking(int s)
        {
            VivoxParticipant p;
            try { return (nearP.TryGetValue(s, out p) && p.SpeechDetected) || (radioP.TryGetValue(s, out p) && p.SpeechDetected); } catch { return false; }
        }
        public bool InVoice(int s) { return st == St.On && (nearP.ContainsKey(s) || radioP.ContainsKey(s)); }
        public bool Running { get { return st == St.On; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Voice");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Voice>();
        }

        static int MySlot { get { return Net.I != null ? Net.I.mySlot : -1; } }

        bool WantOn
        {
            get
            {
                var g = Game.I;
                return Net.Online && g != null && g.started && g.me != null && MySlot >= 0
                    && !string.IsNullOrEmpty(Net.I.code) && UnityServices.State == ServicesInitializationState.Initialized;
            }
        }

        // ---------- 켜기 / 끄기 ----------
        void Update()
        {
            bool want = WantOn;
            if (want && st == St.Off) StartVoice();
            else if (!want && st != St.Off) StopVoice();
            if (st != St.On) return;

            var g = Game.I;
            bool dead = g.me.dead;

            // 키 입력
            if (Keys.Down("nearMic")) nearMic = !nearMic;
            if (Keys.Down("radioTarget")) CycleTarget(dead);
            FixTarget(dead);
            int mode = 0;
            if (Keys.Held("broadcast")) mode = 2;
            else if (Keys.Held("radio") && (target >= 0 || dead)) mode = 1;
            talkMode = mode;

            // 누구한테 말하는지 신호 보내기 (바뀌었을 때 + 말하는 동안 주기적으로)
            int to = mode == 0 ? -99 : dead ? TO_DEAD : mode == 2 ? TO_ALL : target;
            signalT -= Time.unscaledDeltaTime;
            if (mode != sentMode || to != sentTarget || (mode != 0 && signalT <= 0f))
            {
                if (mode != 0 || sentMode > 0) SendSignal(mode, to);
                sentMode = mode; sentTarget = to; signalT = SignalEvery;
            }

            // 전송 채널: 무전/방송 중이면 둘 다, 아니면 근접만 (근접 마이크 끄면 아무 데도)
            wantTx = mode != 0 ? 2 : (nearMic && !dead ? 1 : 0);
            ApplyTx();

            // 위치 (근접 채널)
            posT -= Time.unscaledDeltaTime;
            if (nearJoined && posT <= 0f)
            {
                posT = PosEvery;
                var cam = Camera.main;
                Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
                fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
                Vector3 mouth, ear;
                if (dead)
                {
                    mouth = new Vector3(0f, -5000f, 0f);            // 살아 있는 사람에게 안 들리게
                    ear = cam != null ? cam.transform.position : g.me.pos;
                }
                else { mouth = ear = g.me.pos + Vector3.up * 1.2f; }
                try { VivoxService.Instance.Set3DPosition(mouth, ear, fwd, Vector3.up, near); }
                catch (System.Exception e) { Debug.LogWarning("[음성] 위치 갱신 실패: " + e.Message); posT = 2f; }
            }

            // 음소거 상태가 바뀌었으면 다시 적용 (스팀 ID 가 늦게 도착하거나 스팀에서 차단했을 때)
            muteCheckT -= Time.unscaledDeltaTime;
            if (muteCheckT <= 0f)
            {
                muteCheckT = 1f;
                var slots = new List<int>(nearP.Keys);
                foreach (var k in radioP.Keys) if (!slots.Contains(k)) slots.Add(k);
                foreach (var k in slots) { bool m = IsMuted(k), was; if (!appliedMute.TryGetValue(k, out was) || was != m) RefreshMute(k); }
            }

            // 무전 신호 만료
            var gone = new List<int>();
            foreach (var kv in incoming) if (Time.unscaledTime - kv.Value.t > SignalTimeout) gone.Add(kv.Key);
            foreach (var s in gone) { incoming.Remove(s); RefreshMute(s); }
        }

        async void StartVoice()
        {
            st = St.Starting; error = "";
            near = "dop_" + Net.I.code + "_near";
            radio = "dop_" + Net.I.code + "_radio";
            nearJoined = radioJoined = false;
            nearP.Clear(); radioP.Clear(); incoming.Clear(); selfNear = null; appliedMute.Clear(); mutedSlots.Clear(); // 판마다 자리 번호가 바뀜 (스팀 ID 로 기억한 음소거는 남음)
            sentMode = sentTarget = -99; haveTx = -2; wantTx = -1; target = -1;
            try
            {
                var vx = VivoxService.Instance;
                if (vx.InitializationState == VivoxInitializationState.Uninitialized || vx.InitializationState == VivoxInitializationState.Failed) await vx.InitializeAsync();   // Net.cs 가 이미 Unity 서비스 초기화 + 익명 로그인 해 둠
                Subscribe();
                if (!vx.IsLoggedIn) await vx.LoginAsync(new LoginOptions { DisplayName = "s" + MySlot });
                if (st != St.Starting) return;
                await vx.JoinPositionalChannelAsync(near, ChatCapability.AudioOnly,
                    new Channel3DProperties(AudibleDist, ConvDist, 1.0f, AudioFadeModel.InverseByDistance));
                await vx.JoinGroupChannelAsync(radio, ChatCapability.TextAndAudio);
                if (st != St.Starting) return;
                st = St.On;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                st = St.Failed;
                error = L.T("음성 연결 실패 — Unity 대시보드에서 Vivox를 켰는지 확인해 주세요 (README '음성 준비')");
            }
        }

        async void StopVoice()
        {
            st = St.Off;
            nearJoined = radioJoined = false;
            nearP.Clear(); radioP.Clear(); incoming.Clear(); selfNear = null;
            try
            {
                var vx = VivoxService.Instance;
                if (vx == null || !vx.IsLoggedIn) return;
                await vx.LeaveAllChannelsAsync();
                await vx.LogoutAsync();   // 다음 판엔 슬롯 번호가 바뀌니 새 이름으로 다시 로그인
            }
            catch (System.Exception e) { Debug.LogWarning("[음성] 끄기: " + e.Message); }
        }

        void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            var vx = VivoxService.Instance;
            vx.ChannelJoined += OnJoined;
            vx.ChannelLeft += OnLeft;
            vx.ParticipantAddedToChannel += OnAdded;
            vx.ParticipantRemovedFromChannel += OnRemoved;
            vx.ChannelMessageReceived += OnText;
        }

        void OnDestroy()
        {
            if (!subscribed) return;
            var vx = VivoxService.Instance;
            if (vx == null) return;
            vx.ChannelJoined -= OnJoined;
            vx.ChannelLeft -= OnLeft;
            vx.ParticipantAddedToChannel -= OnAdded;
            vx.ParticipantRemovedFromChannel -= OnRemoved;
            vx.ChannelMessageReceived -= OnText;
        }

        void OnApplicationQuit() { if (st != St.Off) StopVoice(); }

        // ---------- Vivox 이벤트 ----------
        void OnJoined(string ch)
        {
            if (ch == near) nearJoined = true;
            if (ch == radio) radioJoined = true;
            haveTx = -2; // 채널이 늘었으니 전송 모드 다시 적용
        }

        void OnLeft(string ch)
        {
            if (ch == near) nearJoined = false;
            if (ch == radio) radioJoined = false;
            haveTx = -2;
        }

        static int SlotOf(VivoxParticipant p)
        {
            int s;
            var n = p.DisplayName;
            if (string.IsNullOrEmpty(n) || n[0] != 's' || !int.TryParse(n.Substring(1), out s)) return -1;
            return s;
        }

        void OnAdded(VivoxParticipant p)
        {
            if (p.IsSelf) { if (p.ChannelName == near) selfNear = p; return; }
            int s = SlotOf(p);
            if (s < 0) return;
            if (p.ChannelName == near) nearP[s] = p;
            else if (p.ChannelName == radio) radioP[s] = p;
            RefreshMute(s);
        }

        void OnRemoved(VivoxParticipant p)
        {
            if (p.IsSelf) { if (p == selfNear) selfNear = null; return; }
            int s = SlotOf(p);
            if (s < 0) return;
            VivoxParticipant cur;
            if (p.ChannelName == near && nearP.TryGetValue(s, out cur) && cur == p) nearP.Remove(s);
            if (p.ChannelName == radio && radioP.TryGetValue(s, out cur) && cur == p) radioP.Remove(s);
            incoming.Remove(s);
        }

        // 신호 형식: "R|보낸슬롯|받는슬롯|모드"  (받는슬롯 -1 = 전체, -2 = 탈락자끼리)
        void SendSignal(int mode, int to)
        {
            if (!radioJoined) return;
            string msg = "R|" + MySlot + "|" + (mode == 0 ? -99 : to) + "|" + mode;
            SendText(msg);
        }

        async void SendText(string msg)
        {
            try { await VivoxService.Instance.SendChannelTextMessageAsync(radio, msg); }
            catch (System.Exception e) { Debug.LogWarning("[음성] 신호 전송 실패: " + e.Message); }
        }

        void OnText(VivoxMessage m)
        {
            if (m.FromSelf || m.ChannelName != radio || string.IsNullOrEmpty(m.MessageText)) return;
            var a = m.MessageText.Split('|');
            int from, to, mode;
            if (a.Length != 4 || a[0] != "R" || !int.TryParse(a[1], out from) || !int.TryParse(a[2], out to) || !int.TryParse(a[3], out mode)) return;
            if (from == MySlot) return;
            bool imDead = Game.I != null && Game.I.me != null && Game.I.me.dead;
            // 탈락자는 살아 있는 사람의 무전/방송도 전부 들음 (유저 2026-12-13: 관전 재미). 탈락자 목소리는 여전히 살아 있는 사람에게 안 들림
            bool forMe = mode != 0 && (imDead || to == MySlot || to == TO_ALL);
            if (forMe)
            {
                Incoming inc;
                if (!incoming.TryGetValue(from, out inc)) { inc = new Incoming(); incoming[from] = inc; }
                inc.mode = to == TO_ALL ? 2 : 1; inc.t = Time.unscaledTime;
            }
            else incoming.Remove(from);
            RefreshMute(from);
        }

        // 그 사람을 어느 채널로 들을지: 나한테 무전 중이면 radio로, 아니면 근접으로만
        void RefreshMute(int s)
        {
            bool viaRadio = incoming.ContainsKey(s);
            bool muted = IsMuted(s); // 내가 음소거한 사람은 어느 채널로도 안 들림
            appliedMute[s] = muted;
            VivoxParticipant p;
            try
            {
                if (radioP.TryGetValue(s, out p)) { if (viaRadio && !muted) p.UnmutePlayerLocally(); else p.MutePlayerLocally(); }
                if (nearP.TryGetValue(s, out p)) { if (viaRadio || muted) p.MutePlayerLocally(); else p.UnmutePlayerLocally(); }
            }
            catch (System.Exception e) { Debug.LogWarning("[음성] 음소거 변경 실패: " + e.Message); }
        }

        // 0 = 아무 데도, 1 = 근접만, 2 = 근접 + 무전
        async void ApplyTx()
        {
            if (txBusy || wantTx == haveTx || !nearJoined || !radioJoined) return;
            txBusy = true;
            int w = wantTx;
            try
            {
                var vx = VivoxService.Instance;
                if (w == 2) await vx.SetChannelTransmissionModeAsync(TransmissionMode.All);
                else if (w == 1) await vx.SetChannelTransmissionModeAsync(TransmissionMode.Single, near);
                else await vx.SetChannelTransmissionModeAsync(TransmissionMode.None);
                haveTx = w;
            }
            catch (System.Exception e) { Debug.LogWarning("[음성] 전송 모드 변경 실패: " + e.Message); }
            txBusy = false;
        }

        // ---------- 무전 상대 ----------
        static bool CanRadio(int s, bool dead)
        {
            var net = Net.I; var g = Game.I;
            if (s == MySlot || s < 0 || s >= net.roster.Count || net.roster[s].bot || s >= g.players.Count) return false;
            return g.players[s].dead == dead; // 살아 있는 사람끼리, 탈락한 사람끼리
        }

        void CycleTarget(bool dead)
        {
            int n = Net.I.roster.Count;
            for (int k = 1; k <= n; k++)
            {
                int s = ((target < 0 ? -1 : target) + k + n) % n;
                if (CanRadio(s, dead)) { target = s; return; }
            }
            target = -1;
        }

        void FixTarget(bool dead)
        {
            if (dead) return; // 탈락자는 V/G 둘 다 탈락자 전체에게
            if (target >= 0 && CanRadio(target, dead)) return;
            target = -1;
            CycleTarget(dead);
        }

        string NameOf(int s)
        {
            var g = Game.I;
            if (g != null && s >= 0 && s < g.players.Count) return g.players[s].name;
            return "?";
        }

        // ---------- 화면 ----------
        void Styles()
        {
            if (sL != null) return;
            font = UiFonts.Body; // 게임 공통 글꼴 (UiFonts.cs)
            sL = new GUIStyle(GUI.skin.label) { font = font, fontSize = 15, richText = true };
            sS = new GUIStyle(sL) { fontSize = 13 };
            sTag = new GUIStyle(sL) { font = UiFonts.Title, fontSize = 15, alignment = TextAnchor.MiddleCenter };
        }

        void OnGUI()
        {
            if (st == St.Off || Game.I == null || !Game.I.started || Game.I.me == null || Game.HideAllUI) return;
            Styles();
            GUI.depth = -5;
            float sc = Mathf.Clamp(Screen.height / 900f, 0.7f, 2.2f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float VH = Screen.height / sc;
            var g = Game.I;
            bool dead = g.me.dead;

            // 머리 위 "말하는 중" 표시 (근접으로 들리는 사람)
            var cam = Camera.main;
            if (cam != null && st == St.On)
            {
                foreach (var kv in nearP)
                {
                    int s = kv.Key;
                    if (s >= g.players.Count) continue;
                    var p = g.players[s];
                    bool talking = false;
                    try { talking = kv.Value.SpeechDetected && !incoming.ContainsKey(s) && !IsMuted(s); } catch { }
                    if (!talking || p.dead || (p.pos - (dead ? cam.transform.position : g.me.pos)).sqrMagnitude > AudibleDist * AudibleDist) continue;
                    var sp = cam.WorldToScreenPoint(p.pos + Vector3.up * 3.6f);
                    if (sp.z < 0f) continue;
                    float x = sp.x / sc, y = (Screen.height - sp.y) / sc;
                    Pill(new Rect(x - 22, y - 12, 44, 22), "<color=#7dffa8>((·))</color>");
                }
            }

            // 왼쪽 아래 음성 상태
            float w = 270f, h = 118f;
            Rect r = new Rect(14, VH - h - 12f - 30f * Opt.UiSize, w, h);
            Pill(r, "");
            float y0 = r.y + 8;
            if (st == St.Starting) { GUI.Label(new Rect(r.x + 12, y0, w - 24, 22), L.T("음성 연결 중…"), sL); return; }
            if (st == St.Failed) { GUI.Label(new Rect(r.x + 12, y0, w - 24, h - 16), "<color=#ff8a8a>" + error + "</color>", new GUIStyle(sS) { wordWrap = true }); return; }

            bool meTalking = false;
            try { meTalking = selfNear != null && selfNear.SpeechDetected; } catch { }
            string mic = dead ? L.T("<color=#9aa0c0>탈락 — 살아 있는 사람에겐 안 들려요</color>")
                : nearMic ? (meTalking && haveTx >= 1 ? L.T("<color=#7dffa8>● 근접 마이크 켜짐</color>") : L.T("<color=#c8f5d6>○ 근접 마이크 켜짐</color>"))
                : L.T("<color=#ff8a8a>× 근접 마이크 꺼짐</color>");
            GUI.Label(new Rect(r.x + 12, y0, w - 24, 20), mic + (dead ? "" : "  <color=#9aa0c0>[" + Keys.Name("nearMic") + "]</color>"), sS); y0 += 22;

            string tgt = dead ? L.T("탈락한 사람끼리") : target >= 0 ? NameOf(target) : L.T("<color=#9aa0c0>없음</color>");
            GUI.Label(new Rect(r.x + 12, y0, w - 24, 20), L.T("무전 상대: <b>") + tgt + "</b>" + (dead ? "" : "  <color=#9aa0c0>[" + Keys.Name("radioTarget") + L.T("] 바꾸기</color>")), sS); y0 += 20;
            GUI.Label(new Rect(r.x + 12, y0, w - 24, 20), "<color=#9aa0c0>[" + Keys.Name("radio") + L.T("] 누르고 무전 · [") + Keys.Name("broadcast") + L.T("] 누르고 전체 방송</color>"), sS); y0 += 22;

            string now = "";
            if (talkMode == 2) now = L.T("<color=#ffd166>📢 전체 방송 중… (주변에도 들림)</color>");
            else if (talkMode == 1) now = "<color=#ffd166>📻 " + (dead ? L.T("탈락자 무전") : NameOf(target) + L.T("에게 무전")) + L.T(" 중… (주변에도 들림)</color>");
            else if (incoming.Count > 0)
            {
                // (음소거한 사람 무전은 목록에서도 뺌)
                var names = new List<string>();
                foreach (var kv in incoming) if (!IsMuted(kv.Key)) names.Add(NameOf(kv.Key) + (kv.Value.mode == 2 ? L.T("(방송)") : ""));
                if (names.Count > 0) now = "<color=#8fd3ff>📻 " + string.Join(", ", names) + L.T(" 무전 들어옴</color>");
            }
            if (now.Length > 0) GUI.Label(new Rect(r.x + 12, y0, w - 24, 22), now, sS);
        }

        void Pill(Rect r, string text)
        {
            var old = GUI.color;
            GUI.color = new Color(0.06f, 0.05f, 0.13f, 0.72f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Color.white, 0, 10f);
            GUI.color = old;
            if (text.Length > 0) GUI.Label(r, text, sTag);
        }
    }
}
