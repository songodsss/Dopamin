using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 업적/스팀/카메라/그래픽 같은 "바깥 도구" 코드가 게임 안쪽 값을 읽을 수 있게 열어 주는 창구.
    // (게임 코드 파일을 거의 안 건드리고 기능을 붙이려고 따로 둠)
    public partial class Game
    {
        public float ShakeAmt { get { return shake; } set { shake = value; } }
        public Camera Cam { get { return cam; } }
        public Transform WorldRoot { get { return world; } }
        public bool HomeMenuVisible { get { return !started && atHome && !netLobby && !keyMenuOpen && !settingsOpen && !homeHelp; } }
        public bool PauseMenuVisible { get { return started && menuOpen && !keyMenuOpen && !settingsOpen; } }
        public bool NetLobbyVisible { get { return !started && netLobby; } }
        public float UiScale { get { return uiScale; } }
        public GUIStyle UiLabel { get { return sLabel; } }
        public GUIStyle UiSmall { get { return sSmall; } }
        public GUIStyle UiBig { get { return sBig; } }
        public GUIStyle UiBtn { get { return sBtn; } }
        public GUIStyle UiBtnPri { get { return sBtnPri; } }
        public static void UiFill(Rect r, Color c, float radius = 0f) { Fill(r, c, radius); }
        public static void UiBox(Rect r) { Box(r); }
        public static Color UiAccent { get { return CAccent; } }
        public static Color UiDim { get { return CDim; } }

        // 스팀 친구 초대로 들어왔을 때: 홈의 온라인 화면을 열고 그 코드로 참가
        public void OpenNetLobbyAndJoin(string code)
        {
            if (started) return;
            atHome = true; netLobby = true; homeHelp = false;
            Net.Ensure().JoinInvite(code); // 다른 방 로비에 있었으면 나와서 들어감
        }
    }
}
