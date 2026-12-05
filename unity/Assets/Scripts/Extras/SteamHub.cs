#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif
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
    // - 지금은 테스트용 앱 번호 480(Valve 의 Spacewar)을 씀 (unity/steam_appid.txt).
    //   480 에는 우리 업적이 등록돼 있지 않아서 스팀 쪽 업적은 안 뜨고 게임 안 업적으로만 기록됨.
    //   진짜 앱 번호를 받으면 AppId 와 steam_appid.txt 두 곳만 바꾸면 됨.
    public class SteamHub : MonoBehaviour
    {
        public const uint AppId = 480;
        public static SteamHub I;
        public static bool Ready { get { return I != null && I.ok; } }
        public static string Status = "";

        bool ok;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Steam");
            DontDestroyOnLoad(go);
            I = go.AddComponent<SteamHub>();
        }

#if DISABLESTEAMWORKS
        void Awake() { Status = "이 플랫폼에선 스팀을 안 씀"; }
        public static void Unlock(string id) { }
        public static void Progress(string id, int cur, int max) { }
#else
        Callback<GameRichPresenceJoinRequested_t> joinCb;
        string pendingJoin;       // 스팀으로 실행될 때 받은 방 코드 (+dopjoin 코드)
        string presenceCode = null;
        bool warned480;

        void Awake()
        {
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
            joinCb = Callback<GameRichPresenceJoinRequested_t>.Create(OnJoinRequested);

            // 온라인 이름을 아직 안 정했으면 스팀 이름으로
            if (!PlayerPrefs.HasKey("dop_name")) PlayerPrefs.SetString("dop_name", SteamFriends.GetPersonaName());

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

            // 온라인 방에 있으면 친구들한테 "게임 참가" 버튼이 보이게
            string code = Net.I != null && Net.I.InSession && !string.IsNullOrEmpty(Net.I.code) ? Net.I.code : null;
            if (code != presenceCode)
            {
                presenceCode = code;
                if (code != null)
                {
                    SteamFriends.SetRichPresence("connect", "+dopjoin " + code);
                    SteamFriends.SetRichPresence("status", "도파민게임 온라인 방에서 노는 중");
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
            if (g != null && g.started) { pendingJoin = null; Debug.Log("[도파민] 게임 중이라 초대 참가를 건너뜀: " + code); return; }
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

        // 온라인 방 화면 오른쪽 위에 "스팀 친구 초대" 버튼
        void OnGUI()
        {
            var g = Game.I;
            if (!ok || g == null || g.UiBtn == null || !g.NetLobbyVisible || Net.I == null || !Net.I.InSession || string.IsNullOrEmpty(Net.I.code)) return;
            GUI.depth = -9;
            float sc = g.UiScale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float VW = Screen.width / sc;
            if (GUI.Button(new Rect(VW - 230, 16, 210, 44), "스팀 친구 초대", g.UiBtnPri)) { Sfx.Tick(); OpenInvite(); }
            GUI.Label(new Rect(VW - 330, 62, 310, 40), "<color=#" + ColorUtility.ToHtmlStringRGB(Game.UiDim) + ">스팀 오버레이(Shift+Tab)가 켜져야 열려요. 에디터에선 안 열릴 수 있어요.</color>", g.UiSmall);
        }

        void OnApplicationQuit()
        {
            if (ok) { SteamAPI.Shutdown(); ok = false; }
        }
#endif
    }
}
