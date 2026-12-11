using UnityEngine;

namespace Dopamin
{
    // ---------- 게임패드 (엑스박스 패드 배치 기준, 스팀 덱/플스 패드는 스팀 입력이 엑스박스 패드로 바꿔 줌) ----------
    // 옛 Input Manager 로 읽음. 스틱/트리거 축은 Editor/DopaminPadSetup.cs 가 InputManager 에 "Pad*" 축을 자동으로 넣음
    //
    // 게임 중:  왼스틱 이동 · 오른스틱 시점 · A 점프(슬롯 돌리기) · X 상호작용 · Y 가방 · B 사용/설치
    //           RT 꾹 드릴 · LT 누르는 동안 달리기 · LB/RB 단축칸 넘기기 (탈락 후 RB 관전 대상 바꾸기)
    //           오른스틱 누르기 감정 표현 · 십자키 ↑ 무전 ↓ 전체 방송 ← 무전 상대 → 거래 · View 지도 · Menu 메뉴
    // 창이 열렸을 때(커서가 보일 때): 왼스틱으로 커서 이동, A 클릭(누른 채로 끌기 가능), 오른스틱 위아래 스크롤, B 닫기
    //   (윈도우에선 진짜 마우스 커서를 움직이고 클릭을 보냄 → 기존 화면을 고치지 않아도 다 눌림)
    // 패드를 만지면 화면의 키 안내가 패드 버튼 이름으로 바뀜 (Pad.Active), 키보드/마우스를 쓰면 다시 키보드로
    public enum PadIn { None, A, B, X, Y, LB, RB, Back, Start, LS, RS, LT, RT, DUp, DDown, DLeft, DRight, LUp, LDown, LLeft, LRight }

    public static class Pad
    {
        // InputManager 축 이름 (Editor/DopaminPadSetup.cs 와 같아야 함)
        public const string LX = "PadLX", LY = "PadLY", RX = "PadRX", RY = "PadRY", LT_ = "PadLT", RT_ = "PadRT", DX = "PadDX", DY = "PadDY";
        public static readonly string[] AxisNames = { LX, LY, RX, RY, LT_, RT_, DX, DY };

        const float Dead = 0.22f, Press = 0.5f;
        static bool axesOk = true, warned;
        static int frame = -1;
        static readonly bool[] now = new bool[21], prev = new bool[21];
        static Vector2 lstick, rstick;
        public static bool Active;     // 마지막으로 만진 게 패드면 true
        public static bool Connected;  // 패드가 꽂혀 있으면 true

        static float Axis(string n)
        {
            if (!axesOk) return 0f;
            try { return Input.GetAxisRaw(n); }
            catch (System.ArgumentException)
            {
                axesOk = false;
                if (!warned) { warned = true; Debug.LogWarning("[패드] InputManager 에 Pad 축이 없어요. Unity 메뉴 '도파민 > 게임패드 축 설정'을 눌러 주세요 (버튼은 그대로 됨)"); }
                return 0f;
            }
        }

        static float connT = -9f;
        // 한 프레임에 한 번만 읽음
        public static void Poll()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            if (Time.unscaledTime - connT > 2f)
            {
                connT = Time.unscaledTime;
                Connected = false;
                foreach (var n in Input.GetJoystickNames()) if (!string.IsNullOrEmpty(n)) { Connected = true; break; }
            }
            System.Array.Copy(now, prev, now.Length);
            for (int i = 0; i < now.Length; i++) now[i] = false;
            if (!Connected) { lstick = rstick = Vector2.zero; return; }

            lstick = DeadZone(new Vector2(Axis(LX), -Axis(LY)));
            rstick = DeadZone(new Vector2(Axis(RX), -Axis(RY)));
            float lt = Axis(LT_), rt = Axis(RT_), dx = Axis(DX), dy = Axis(DY);
            for (int b = 0; b < 10; b++) now[(int)PadIn.A + b] = Input.GetKey(KeyCode.JoystickButton0 + b);
            now[(int)PadIn.LT] = lt > Press;
            now[(int)PadIn.RT] = rt > Press;
            now[(int)PadIn.DUp] = dy > Press; now[(int)PadIn.DDown] = dy < -Press;
            now[(int)PadIn.DLeft] = dx < -Press; now[(int)PadIn.DRight] = dx > Press;
            now[(int)PadIn.LUp] = lstick.y > Press; now[(int)PadIn.LDown] = lstick.y < -Press;
            now[(int)PadIn.LLeft] = lstick.x < -Press; now[(int)PadIn.LRight] = lstick.x > Press;

            bool any = lstick != Vector2.zero || rstick != Vector2.zero;
            for (int i = 1; i < now.Length && !any; i++) any = now[i];
            if (any) Active = true;
            else if (Active && (Input.anyKeyDown || Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.5f))
                Active = false;
        }

        static Vector2 DeadZone(Vector2 v)
        {
            float m = v.magnitude;
            if (m < Dead) return Vector2.zero;
            return v / m * Mathf.Clamp01((m - Dead) / (1f - Dead));
        }

        public static bool Held(PadIn b) { Poll(); return b != PadIn.None && now[(int)b]; }
        public static bool Down(PadIn b) { Poll(); return b != PadIn.None && now[(int)b] && !prev[(int)b]; }
        public static bool Up(PadIn b) { Poll(); return b != PadIn.None && !now[(int)b] && prev[(int)b]; }
        public static Vector2 Move { get { Poll(); return lstick; } }
        public static Vector2 Look { get { Poll(); return rstick; } }

        // LB/RB: 단축칸 넘기기 (-1 / +1)
        public static int HotStep() { return (Down(PadIn.RB) ? 1 : 0) - (Down(PadIn.LB) ? 1 : 0); }

        public static string Name(PadIn b)
        {
            switch (b)
            {
                case PadIn.None: return "—";
                case PadIn.LS: return "L3";
                case PadIn.RS: return "R3";
                case PadIn.Back: return "View";
                case PadIn.Start: return "Menu";
                case PadIn.DUp: return L.T("십자↑");
                case PadIn.DDown: return L.T("십자↓");
                case PadIn.DLeft: return L.T("십자←");
                case PadIn.DRight: return L.T("십자→");
                case PadIn.LUp: return L.T("왼스틱↑");
                case PadIn.LDown: return L.T("왼스틱↓");
                case PadIn.LLeft: return L.T("왼스틱←");
                case PadIn.LRight: return L.T("왼스틱→");
            }
            return b.ToString();
        }
    }

    // 창이 열렸을 때 패드로 마우스 커서 움직이기 / 클릭 (자동 생성)
    public class PadCursor : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("PadCursor");
            DontDestroyOnLoad(go);
            go.AddComponent<PadCursor>();
        }

        float wheelAcc;
        bool clickDown;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR_OSX && !UNITY_EDITOR_LINUX
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct POINT { public int x, y; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, System.UIntPtr extra);
        const uint LDOWN = 0x0002, LUP = 0x0004, WHEEL = 0x0800;
        static bool Can { get { return true; } }
        static void MoveBy(int dx, int dy) { POINT p; if (GetCursorPos(out p)) SetCursorPos(p.x + dx, p.y + dy); }
        static void Click(bool down) { mouse_event(down ? LDOWN : LUP, 0, 0, 0, System.UIntPtr.Zero); }
        static void Wheel(int notches) { mouse_event(WHEEL, 0, 0, notches * 120, System.UIntPtr.Zero); }
#else
        static bool Can { get { return false; } }
        static void MoveBy(int dx, int dy) { }
        static void Click(bool down) { }
        static void Wheel(int notches) { }
#endif

        void Update()
        {
            Pad.Poll();
            if (!Can || !Pad.Connected || !Application.isFocused) { if (clickDown) { clickDown = false; } return; }
            bool free = Cursor.visible && Cursor.lockState != CursorLockMode.Locked;
            if (!free) { if (clickDown) { Click(false); clickDown = false; } return; }

            // 왼스틱 → 커서 (끝까지 밀면 빠르게)
            Vector2 m = Pad.Move;
            if (m != Vector2.zero)
            {
                float sp = Mathf.Lerp(250f, 1400f, m.magnitude * m.magnitude) * Screen.height / 1080f * Opt.PadSens;
                Vector3 mp = Input.mousePosition;
                int dx = Mathf.RoundToInt(m.x * sp * Time.unscaledDeltaTime);
                int dy = Mathf.RoundToInt(-m.y * sp * Time.unscaledDeltaTime);
                // 게임 창 밖으로 안 나가게
                if (mp.x + dx < 2) dx = Mathf.Max(0, 2 - (int)mp.x); if (mp.x + dx > Screen.width - 2) dx = Mathf.Min(0, Screen.width - 2 - (int)mp.x);
                if (mp.y - dy < 2) dy = Mathf.Min(0, (int)mp.y - 2); if (mp.y - dy > Screen.height - 2) dy = Mathf.Max(0, (int)mp.y - (Screen.height - 2));
                if (dx != 0 || dy != 0) MoveBy(dx, dy);
            }

            // A → 왼쪽 클릭 (누른 채로 끌기 됨)
            if (Pad.Down(PadIn.A) && !clickDown) { Click(true); clickDown = true; }
            else if (clickDown && !Pad.Held(PadIn.A)) { Click(false); clickDown = false; }

            // 오른스틱 위아래 → 스크롤
            float ry = Pad.Look.y;
            if (Mathf.Abs(ry) > 0.01f)
            {
                wheelAcc += ry * 8f * Time.unscaledDeltaTime;
                int n = (int)wheelAcc;
                if (n != 0) { Wheel(n); wheelAcc -= n; }
            }
            else wheelAcc = 0f;
        }
    }
}
