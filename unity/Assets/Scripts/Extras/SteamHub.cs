#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif
using System.Collections.Generic;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace Dopamin
{
    // ---------- 스팀 연결 (Steamworks.NET) ----------
    // - 스팀 클라이언트가 켜져 있으면 자동으로 연결. 꺼져 있으면 조용히 건너뛰고 게임은 그대로 돎.
    // - 업적: Ach.Unlock 이 부르면 스팀 업적도 열어 줌. 연결될 때 이미 딴 업적은 한꺼번에 맞춰 줌.
    // - 친구 초대: 온라인 방에 있으면 "스팀 친구 초대" 버튼이 뜸. 친구가 초대를 받거나
    //   친구 목록에서 "게임 참가"를 누르면 그 방 코드로 바로 들어옴.
    // - 게임 안 친구 목록: 방에 있으면 온라인 친구 옆 "초대" 버튼(스팀 오버레이 없이 바로 초대 보냄).
    //   방에 없으면 "Jackpot Survival 방에 있는 친구" 목록이 떠서 "참가"로 바로 들어감.
    // - 다른 방 로비에 있을 때 초대를 받으면 그 방에서 나와서 초대한 방으로 감. 게임 중이면 판이 끝난 뒤 들어감.
    // - 지금은 테스트용 앱 번호 480(Valve 의 Spacewar)을 씀 (unity/steam_appid.txt).
    //   480 에는 우리 업적이 등록돼 있지 않아서 스팀 쪽 업적은 안 뜨고 게임 안 업적으로만 기록됨.
    //   진짜 앱 번호를 받으면 AppId 와 steam_appid.txt 두 곳만 바꾸면 됨.
    public class SteamHub : MonoBehaviour
    {
        public const uint AppId = 480;
        public static SteamHub I;
        public static bool Ready { get { return ok; } }
        public static string Status = "";

        static bool ok, tried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Steam");
            DontDestroyOnLoad(go);
            I = go.AddComponent<SteamHub>();
        }

#if DISABLESTEAMWORKS
        public static void TryInit() { }
        public static string Language { get { return ""; } }
        public static ulong MyId { get { return 0; } }
        public static bool IsIgnored(ulong id) { return false; }
        public static void OpenProfile(ulong id) { }
        void Awake() { Status = "이 플랫폼에선 스팀을 안 씀"; }
        public static void Unlock(string id) { }
        public static void Progress(string id, int cur, int max) { }
#else
        Callback<GameRichPresenceJoinRequested_t> joinCb;
        string pendingJoin;       // 스팀으로 실행될 때 받은 방 코드 (+dopjoin 코드)
        string presenceCode = null;
        bool warned480;

        // 스팀 켜기 (한 번만). 저장(Prefs)이 클라우드 파일을 읽으려고 제일 먼저 부를 수 있음
        public static void TryInit()
        {
            if (tried) return;
            tried = true;
            if (!Packsize.Test()) { Status = "Steamworks.NET 패키지 버전이 플랫폼과 안 맞아요"; return; }
            if (!DllCheck.Test()) { Status = "steam_api 파일 버전이 안 맞아요"; return; }
            try
            {
#if !UNITY_EDITOR
                // 스팀 밖에서 exe 를 바로 켜면 스팀으로 다시 켜 줌 (테스트 앱 480 일 땐 안 함)
                if (AppId != 480 && SteamAPI.RestartAppIfNecessary(new AppId_t(AppId))) { Application.Quit(); return; }
#endif
                ok = SteamAPI.Init();
            }
            catch (System.DllNotFoundException e)
            {
                Status = "steam_api 파일을 못 찾았어요: " + e.Message;
                ok = false;
                return;
            }
            if (!ok) { Status = "스팀이 꺼져 있어서 연결 안 함 (게임은 그대로 할 수 있어요)"; Debug.Log("[도파민] " + Status); return; }
            Status = "스팀 연결됨: " + SteamFriends.GetPersonaName();
            Debug.Log("[도파민] " + Status);
        }

        // 스팀 클라이언트 언어 ("koreana", "english", "japanese", "schinese" …). 스팀이 없으면 ""
        public static string Language
        {
            get { try { return ok ? SteamApps.GetCurrentGameLanguage() : ""; } catch (System.Exception) { return ""; } }
        }
        public static ulong MyId { get { try { return ok ? SteamUser.GetSteamID().m_SteamID : 0; } catch (System.Exception) { return 0; } } }
        // 스팀에서 "차단"한 사람이면 음성을 처음부터 음소거
        public static bool IsIgnored(ulong id)
        {
            if (!ok || id == 0) return false;
            try { return SteamFriends.GetFriendRelationship(new CSteamID(id)) == EFriendRelationship.k_EFriendRelationshipIgnored; }
            catch (System.Exception) { return false; }
        }
        // 그 사람 스팀 프로필을 오버레이로 열기 (프로필의 "…" → "신고" / "차단")
        public static void OpenProfile(ulong id)
        {
            if (!ok || id == 0) return;
            SteamFriends.ActivateGameOverlayToUser("steamid", new CSteamID(id));
        }

        void Awake()
        {
            TryInit();
            if (!ok) return;
            joinCb = Callback<GameRichPresenceJoinRequested_t>.Create(OnJoinRequested);

            // 온라인 이름을 아직 안 정했으면 스팀 이름으로
            if (!Prefs.HasKey("dop_name")) Prefs.SetString("dop_name", SteamFriends.GetPersonaName());

            // 스팀 친구 목록에서 "게임 참가"로 켜졌으면 명령줄에 방 코드가 붙어 옴
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "+dopjoin") pendingJoin = args[i + 1];

            // 이미 딴 업적은 스팀에도 맞춰 놓기
            bool any = false;
            foreach (var d in Ach.Defs) if (Ach.Has(d.id)) any |= SteamUserStats.SetAchievement(d.id);
            if (any) SteamUserStats.StoreStats();
        }

        void Update()
        {
            if (!ok) return;
            SteamAPI.RunCallbacks();

            var g = Game.I;
            if (pendingJoin != null && g != null && !g.started)
            {
                string c = pendingJoin; pendingJoin = null;
                g.OpenNetLobbyAndJoin(c);
            }

            // 게임 안 친구 목록 (온라인 화면이 열려 있을 때만 3초마다)
            if (g != null && g.NetLobbyVisible)
            {
                friendsAcc += Time.unscaledDeltaTime;
                if (friendsAcc > 3f) { friendsAcc = 0f; RefreshFriends(); }
            }
            else friendsAcc = 99f;

            // 온라인 방에 있으면 친구들한테 "게임 참가" 버튼이 보이게
            string code = Net.I != null && Net.I.InSession && !string.IsNullOrEmpty(Net.I.code) ? Net.I.code : null;
            if (code != presenceCode)
            {
                presenceCode = code;
                if (code != null)
                {
                    SteamFriends.SetRichPresence("connect", "+dopjoin " + code);
                    SteamFriends.SetRichPresence("status", L.T("Jackpot Survival 온라인 방에서 노는 중"));
                }
                else SteamFriends.ClearRichPresence();
            }
        }

        void OnJoinRequested(GameRichPresenceJoinRequested_t e)
        {
            string s = e.m_rgchConnect ?? "";
            int k = s.IndexOf("+dopjoin ");
            if (k < 0) return;
            string code = s.Substring(k + 9).Trim();
            var g = Game.I;
            if (g != null && g.started)
            {
                pendingJoin = code; // 판이 끝나고 홈/로비로 돌아가면 들어감
                g.Toast(L.T("스팀 초대를 받았어요. 지금 판이 끝나면 그 방으로 가요"), 2);
                return;
            }
            if (g != null) g.OpenNetLobbyAndJoin(code); else pendingJoin = code;
        }

        public static void Unlock(string id)
        {
            if (!Ready) return;
            bool done = SteamUserStats.SetAchievement(id);
            if (done) SteamUserStats.StoreStats();
            else if (!I.warned480)
            {
                I.warned480 = true;
                Debug.Log("[도파민] 스팀에 업적 '" + id + "'이(가) 등록돼 있지 않아요. 테스트 앱(480)에선 정상이에요. 게임 안 업적으로는 기록됐어요.");
            }
        }

        public static void Progress(string id, int cur, int max)
        {
            if (!Ready) return;
            SteamUserStats.IndicateAchievementProgress(id, (uint)cur, (uint)max);
        }

        public static void OpenInvite()
        {
            if (!Ready || Net.I == null || string.IsNullOrEmpty(Net.I.code)) return;
            SteamFriends.ActivateGameOverlayInviteDialogConnectString("+dopjoin " + Net.I.code);
            Ach.InviteOpened();
        }

        // ---------- 게임 안 스팀 친구 목록 ----------
        class Friend { public CSteamID id; public string name; public bool playing; public string room; }
        readonly List<Friend> friends = new List<Friend>();
        readonly Dictionary<ulong, float> invitedAt = new Dictionary<ulong, float>();
        float friendsAcc = 99f;
        bool showFriends = true;
        Vector2 friendScroll;

        void RefreshFriends()
        {
            friends.Clear();
            var flag = EFriendFlags.k_EFriendFlagImmediate;
            int n = SteamFriends.GetFriendCount(flag);
            for (int i = 0; i < n; i++)
            {
                var id = SteamFriends.GetFriendByIndex(i, flag);
                if (SteamFriends.GetFriendPersonaState(id) == EPersonaState.k_EPersonaStateOffline) continue;
                var f = new Friend { id = id, name = SteamFriends.GetFriendPersonaName(id) };
                FriendGameInfo_t gi;
                f.playing = SteamFriends.GetFriendGamePlayed(id, out gi) && gi.m_gameID.AppID().m_AppId == AppId;
                if (f.playing)
                {
                    SteamFriends.RequestFriendRichPresence(id); // 다음 새로고침 때 방 코드가 보임
                    string c = SteamFriends.GetFriendRichPresence(id, "connect") ?? "";
                    int k = c.IndexOf("+dopjoin ");
                    if (k >= 0) f.room = c.Substring(k + 9).Trim();
                }
                friends.Add(f);
            }
            // 방에 있는 친구 → 게임 중인 친구 → 이름 순
            friends.Sort((a, b) =>
            {
                int ra = a.room != null ? 0 : a.playing ? 1 : 2, rb = b.room != null ? 0 : b.playing ? 1 : 2;
                return ra != rb ? ra.CompareTo(rb) : string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase);
            });
        }

        public static bool InviteFriend(CSteamID id)
        {
            if (!Ready || Net.I == null || string.IsNullOrEmpty(Net.I.code)) return false;
            bool sent = SteamFriends.InviteUserToGame(id, "+dopjoin " + Net.I.code);
            if (sent) { I.invitedAt[id.m_SteamID] = Time.unscaledTime; Ach.InviteOpened(); }
            return sent;
        }

        // 온라인 화면: 오른쪽 위 "스팀 친구 초대"(오버레이) + 오른쪽 친구 목록
        void OnGUI()
        {
            var g = Game.I;
            if (!ok || g == null || g.UiBtn == null || !g.NetLobbyVisible || Net.I == null) return;
            GUI.depth = -9;
            float sc = g.UiScale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float VW = Screen.width / sc, VH = Screen.height / sc;
            string dim = "<color=#" + ColorUtility.ToHtmlStringRGB(Game.UiDim) + ">";
            bool inRoom = Net.I.InSession && !string.IsNullOrEmpty(Net.I.code);

            if (inRoom)
            {
                if (GUI.Button(new Rect(VW - 230, 16, 210, 44), L.T("스팀 친구 초대"), g.UiBtnPri)) { Sfx.Tick(); OpenInvite(); }
                GUI.Label(new Rect(VW - 330, 62, 310, 40), dim + L.T("스팀 오버레이(Shift+Tab)가 켜져야 열려요. 안 열리면 아래 목록에서 바로 초대하세요.</color>"), g.UiSmall);
            }

            // 화면이 좁으면 접기 버튼만
            float w = 300f, x = VW - w - 20f, y = 108f, h = Mathf.Min(460f, VH - y - 20f);
            if (VW < 1180f && !showFriends)
            {
                if (GUI.Button(new Rect(VW - 170, y, 150, 40), L.T("친구 목록 ▸"), g.UiBtn)) showFriends = true;
                return;
            }
            var box = new Rect(x, y, w, h);
            Game.UiBox(box);
            GUILayout.BeginArea(new Rect(box.x + 14, box.y + 10, box.width - 28, box.height - 20));
            GUILayout.BeginHorizontal();
            GUILayout.Label(inRoom ? L.T("<b>스팀 친구</b>") : L.T("<b>방에 있는 스팀 친구</b>"), g.UiLabel);
            GUILayout.FlexibleSpace();
            if (VW < 1180f && GUILayout.Button(L.T("접기"), g.UiBtn, GUILayout.Width(64))) showFriends = false;
            GUILayout.EndHorizontal();
            friendScroll = GUILayout.BeginScrollView(friendScroll);
            int shown = 0;
            foreach (var f in friends)
            {
                if (!inRoom && f.room == null) continue; // 방 밖: 참가할 수 있는 친구만
                shown++;
                GUILayout.BeginHorizontal();
                string tag = f.room != null ? L.T("<color=#7dffa8>Jackpot Survival 방에 있음</color>") : f.playing ? L.T("<color=#ffd166>Jackpot Survival 하는 중</color>") : dim + L.T("온라인</color>");
                GUILayout.Label(f.name + "\n<size=13>" + tag + "</size>", g.UiSmall, GUILayout.Width(160));
                GUILayout.FlexibleSpace();
                if (inRoom)
                {
                    bool same = f.room != null && f.room == Net.I.code;
                    float t;
                    bool recent = invitedAt.TryGetValue(f.id.m_SteamID, out t) && Time.unscaledTime - t < 8f;
                    if (same) GUILayout.Label(dim + L.T("같은 방</color>"), g.UiSmall, GUILayout.Width(70));
                    else if (recent) GUILayout.Label(L.T("<color=#7dffa8>보냄 ✓</color>"), g.UiSmall, GUILayout.Width(70));
                    else if (GUILayout.Button(L.T("초대"), g.UiBtnPri, GUILayout.Width(70), GUILayout.Height(36))) { Sfx.Tick(); InviteFriend(f.id); }
                }
                else if (GUILayout.Button(L.T("참가"), g.UiBtnPri, GUILayout.Width(70), GUILayout.Height(36)) && !Net.I.busy) { Sfx.Tick(); g.OpenNetLobbyAndJoin(f.room); }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
            if (shown == 0)
                GUILayout.Label(dim + (inRoom ? L.T("지금 온라인인 스팀 친구가 없어요.") : L.T("Jackpot Survival 방에 있는 친구가 없어요.\n친구가 방을 만들면 여기 떠요.")) + "</color>", g.UiSmall);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void OnApplicationQuit()
        {
            Prefs.Flush(); // 스팀이 꺼지기 전에 클라우드 파일 쓰기
            if (ok) { SteamAPI.Shutdown(); ok = false; }
        }
#endif
    }
}
