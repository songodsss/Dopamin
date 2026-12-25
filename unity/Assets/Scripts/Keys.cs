using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 키 설정 ----------
    // 게임 키는 전부 여기 등록해서 씀: Keys.Held("forward"), Keys.Down("jump").
    // 키마다 주 키 + 보조 키 2칸. 플레이어가 홈/일시정지 메뉴의 "키 설정"에서 바꾸고, Prefs(스팀 클라우드)에 저장됨.
    //
    // 새 키 추가하는 법 (음성/무전, 종족 능력 등):
    //   Keys.cs 의 Defaults 목록에 한 줄 추가 → 코드에서 Keys.Down("id") 로 사용
    //   예) Def("ptt", "음성 말하기 (누르는 동안)", "음성", KeyCode.V),
    // Esc 는 메뉴 키라 고정 (바꿀 수 없음).
    public static class Keys
    {
        public class Bind
        {
            public string id, label, group;
            public KeyCode[] def = new KeyCode[2];
            public KeyCode[] key = new KeyCode[2];
            public PadIn pad;   // 게임패드 버튼 (Extras/Pad.cs, 바꾸기는 스팀 입력 설정에서)
        }

        static Bind Def(string id, string label, string group, KeyCode a, KeyCode b = KeyCode.None, PadIn pad = PadIn.None)
        {
            var k = new Bind { id = id, label = label, group = group, pad = pad };
            k.def[0] = a; k.def[1] = b;
            return k;
        }

        static readonly Bind[] Defaults =
        {
            Def("forward", L.T("앞으로"), L.T("이동"), KeyCode.W, KeyCode.UpArrow, PadIn.LUp),
            Def("back", L.T("뒤로"), L.T("이동"), KeyCode.S, KeyCode.DownArrow, PadIn.LDown),
            Def("turnLeft", L.T("왼쪽으로"), L.T("이동"), KeyCode.A, KeyCode.LeftArrow, PadIn.LLeft),
            Def("turnRight", L.T("오른쪽으로"), L.T("이동"), KeyCode.D, KeyCode.RightArrow, PadIn.LRight),
            Def("run", L.T("달리기"), L.T("이동"), KeyCode.LeftShift, KeyCode.RightShift, PadIn.LT),
            Def("jump", L.T("점프 / 제트팩 비행"), L.T("이동"), KeyCode.Space, KeyCode.None, PadIn.A),
            Def("interact", L.T("상호작용 / 들어가기 / 타기"), L.T("행동"), KeyCode.E, KeyCode.None, PadIn.X),
            Def("drill", L.T("드릴로 캐기 (꾹 누르기)"), L.T("행동"), KeyCode.R, KeyCode.None, PadIn.RT),
            Def("use", L.T("손에 든 것 사용 / 설치 / 내리기"), L.T("행동"), KeyCode.F, KeyCode.None, PadIn.B),
            Def("spin", L.T("슬롯 돌리기 (광산 슬롯 창)"), L.T("행동"), KeyCode.Space, KeyCode.None, PadIn.A),
            Def("sellAll", L.T("광석 전부 팔기 (상인 가게 창)"), L.T("행동"), KeyCode.Q, KeyCode.None, PadIn.None),
            Def("bag", L.T("가방"), L.T("화면"), KeyCode.B, KeyCode.None, PadIn.Y),
            Def("map", L.T("큰 지도"), L.T("화면"), KeyCode.M, KeyCode.None, PadIn.Back),
            Def("spectate", L.T("관전 대상 바꾸기 (탈락 후)"), L.T("화면"), KeyCode.Tab, KeyCode.None, PadIn.RB),
            Def("hot1", L.T("단축칸 1"), L.T("단축칸"), KeyCode.Alpha1, KeyCode.Keypad1),
            Def("hot2", L.T("단축칸 2"), L.T("단축칸"), KeyCode.Alpha2, KeyCode.Keypad2),
            Def("hot3", L.T("단축칸 3"), L.T("단축칸"), KeyCode.Alpha3, KeyCode.Keypad3),
            Def("hot4", L.T("단축칸 4"), L.T("단축칸"), KeyCode.Alpha4, KeyCode.Keypad4),
            Def("hot5", L.T("단축칸 5"), L.T("단축칸"), KeyCode.Alpha5, KeyCode.Keypad5),
            Def("hot6", L.T("단축칸 6"), L.T("단축칸"), KeyCode.Alpha6, KeyCode.Keypad6),
            Def("hot7", L.T("단축칸 7"), L.T("단축칸"), KeyCode.Alpha7, KeyCode.Keypad7),
            Def("hot8", L.T("단축칸 8"), L.T("단축칸"), KeyCode.Alpha8, KeyCode.Keypad8),
            Def("hot9", L.T("단축칸 9"), L.T("단축칸"), KeyCode.Alpha9, KeyCode.Keypad9),
            Def("radio", L.T("무전 (누르는 동안, 고른 한 명에게)"), L.T("음성"), KeyCode.V, KeyCode.None, PadIn.DUp),
            Def("broadcast", L.T("전체 방송 (누르는 동안)"), L.T("음성"), KeyCode.G, KeyCode.None, PadIn.DDown),
            Def("radioTarget", L.T("무전 상대 바꾸기"), L.T("음성"), KeyCode.T, KeyCode.None, PadIn.DLeft),
            Def("nearMic", L.T("근접 마이크 켜기/끄기"), L.T("음성"), KeyCode.N),
            Def("trade", L.T("거래 신청 / 수락 (가까운 광부와)"), L.T("행동"), KeyCode.Y, KeyCode.None, PadIn.DRight),
            Def("emote", L.T("감정 표현 (꾸미기에서 고른 승리 춤)"), L.T("행동"), KeyCode.H, KeyCode.None, PadIn.RS),
            Def("drop", L.T("손에 든 광석 버리기 (Ctrl 같이 = 전부)"), L.T("행동"), KeyCode.Q),
            Def("quickchat", L.T("빠른 채팅 휠 (꾹 누르고 마우스로 고르기)"), L.T("음성"), KeyCode.C),
            Def("photo", L.T("사진 모드 켜기/끄기"), L.T("화면"), KeyCode.P),
        };

        // 같은 키를 같이 써도 되는 짝 (창이 열렸을 때만 쓰는 키 등)
        static readonly string[][] SharedOk = { new[] { "jump", "spin" }, new[] { "drop", "sellAll" } }; // drop 은 창 밖에서만, sellAll 은 상인 창에서만

        static Dictionary<string, Bind> map;
        public static List<Bind> All { get { Load(); return new List<Bind>(Defaults); } }

        static void Load()
        {
            if (map != null) return;
            map = new Dictionary<string, Bind>();
            foreach (var b in Defaults)
            {
                for (int i = 0; i < 2; i++)
                {
                    int v = Prefs.GetInt("key_" + b.id + "_" + i, -1);
                    b.key[i] = v < 0 ? b.def[i] : (KeyCode)v;
                }
                map[b.id] = b;
            }
        }

        public static Bind Get(string id)
        {
            Load();
            Bind b;
            if (!map.TryGetValue(id, out b)) { Debug.LogWarning("Keys: 등록 안 된 키 " + id + " (Keys.cs Defaults 에 추가하세요)"); return null; }
            return b;
        }

        // 사진 모드 동안 게임 키 막기 (PhotoMode.cs). Raw = true 인 동안만 사진 모드 자기 키를 읽음
        public static bool Block, Raw, NetHold, Typing; // NetHold: 온라인에서 다시 연결하는 동안 (Net.cs)
        static bool Blocked { get { return (Block || NetHold || Typing) && !Raw; } }

        public static bool Held(string id) { var b = Get(id); return b != null && !Blocked && (On(b.key[0], 0) || On(b.key[1], 0) || (!Capturing && Pad.Held(b.pad))); }
        public static bool Down(string id) { var b = Get(id); return b != null && !Blocked && (On(b.key[0], 1) || On(b.key[1], 1) || (!Capturing && Pad.Down(b.pad))); }
        public static bool Up(string id) { var b = Get(id); return b != null && !Blocked && (On(b.key[0], 2) || On(b.key[1], 2) || (!Capturing && Pad.Up(b.pad))); }

        static bool KeyHeld(string id) { var b = Get(id); return b != null && (On(b.key[0], 0) || On(b.key[1], 0)); }

        // 이동 입력: 키보드(-1/0/1) + 패드 왼스틱(아날로그). f = 앞뒤, r = 옆
        public static void Move(out float f, out float r)
        {
            if (Blocked) { f = 0f; r = 0f; return; }
            f = (KeyHeld("forward") ? 1f : 0f) - (KeyHeld("back") ? 1f : 0f);
            r = (KeyHeld("turnRight") ? 1f : 0f) - (KeyHeld("turnLeft") ? 1f : 0f);
            var m = Pad.Move;
            if (m != Vector2.zero && !Capturing) { f = Mathf.Clamp(f + m.y, -1f, 1f); r = Mathf.Clamp(r + m.x, -1f, 1f); }
        }

        // Esc (메뉴 열기/닫기). 패드: Menu 버튼, 창이 열려 있을 때는 B 도 닫기 (closing = 지금 닫을 창이 있음)
        public static bool EscDown(bool closing)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
            if (Capturing) return false;
            return Pad.Down(PadIn.Start) || (closing && Pad.Down(PadIn.B));
        }
        static bool On(KeyCode k, int mode)
        {
            if (k == KeyCode.None || Capturing) return false;
            return mode == 0 ? Input.GetKey(k) : mode == 1 ? Input.GetKeyDown(k) : Input.GetKeyUp(k);
        }

        // 화면에 보여줄 이름 (주 키)
        // 패드를 쓰는 중이면 패드 버튼 이름
        public static string Name(string id)
        {
            var b = Get(id);
            if (b == null) return "?";
            if (Pad.Active && b.pad != PadIn.None) return Pad.Name(b.pad);
            return KeyName(b.key[0] != KeyCode.None ? b.key[0] : b.key[1]);
        }

        public static string KeyName(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.None: return "—";
                case KeyCode.Space: return "Space";
                case KeyCode.LeftShift: return L.T("왼Shift");
                case KeyCode.RightShift: return L.T("오른Shift");
                case KeyCode.LeftControl: return L.T("왼Ctrl");
                case KeyCode.RightControl: return L.T("오른Ctrl");
                case KeyCode.LeftAlt: return L.T("왼Alt");
                case KeyCode.RightAlt: return L.T("오른Alt");
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.Return: return "Enter";
                case KeyCode.Mouse0: return L.T("마우스 왼쪽");
                case KeyCode.Mouse1: return L.T("마우스 오른쪽");
                case KeyCode.Mouse2: return L.T("마우스 휠 클릭");
                case KeyCode.Mouse3: return L.T("마우스 4");
                case KeyCode.Mouse4: return L.T("마우스 5");
            }
            string s = k.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            if (s.StartsWith("Keypad")) return L.T("숫자패드 ") + s.Substring(6);
            return s;
        }

        // ---------- 바꾸기 ----------
        public static bool Capturing { get { return capId != null; } }
        static string capId; static int capSlot;
        public static string lastNote = "";

        public static void BeginCapture(string id, int slot) { capId = id; capSlot = slot; lastNote = ""; }
        public static bool IsCapturing(string id, int slot) { return capId == id && capSlot == slot; }
        public static void CancelCapture() { capId = null; }

        static KeyCode[] allCodes;
        // 매 프레임 (Game.Update 맨 앞): 키를 기다리는 중이면 눌린 키를 받음
        public static void CaptureUpdate()
        {
            if (capId == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { capId = null; lastNote = L.T("취소"); return; }
            if (allCodes == null)
            {
                var vals = (KeyCode[])System.Enum.GetValues(typeof(KeyCode));
                var l = new List<KeyCode>();
                foreach (var k in vals) if (k != KeyCode.None && k != KeyCode.Escape && k != KeyCode.Mouse0 && k != KeyCode.Mouse1 && (int)k < (int)KeyCode.JoystickButton0) l.Add(k);
                allCodes = l.ToArray();
            }
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) { Set(capId, capSlot, KeyCode.None); capId = null; return; }
            foreach (var k in allCodes)
                if (Input.GetKeyDown(k)) { Set(capId, capSlot, k); capId = null; return; }
        }

        static bool CanShare(string a, string b)
        {
            foreach (var p in SharedOk) if ((p[0] == a && p[1] == b) || (p[0] == b && p[1] == a)) return true;
            return false;
        }

        public static void Set(string id, int slot, KeyCode k)
        {
            var b = Get(id);
            if (b == null) return;
            // 다른 곳에서 이미 쓰는 키면 거기서 빼기
            if (k != KeyCode.None)
                foreach (var o in Defaults)
                    for (int i = 0; i < 2; i++)
                        if (o.key[i] == k && !(o == b && i == slot) && !CanShare(o.id, id))
                        {
                            o.key[i] = KeyCode.None; Save(o, i);
                            lastNote = KeyName(k) + L.T(" 키는 '") + o.label + L.T("'에서 빠졌어요");
                        }
            b.key[slot] = k;
            Save(b, slot);
        }

        static void Save(Bind b, int i) { Prefs.SetInt("key_" + b.id + "_" + i, (int)b.key[i]); Prefs.Save(); }

        public static void ResetAll()
        {
            Load();
            foreach (var b in Defaults) for (int i = 0; i < 2; i++) { b.key[i] = b.def[i]; Prefs.DeleteKey("key_" + b.id + "_" + i); }
            Prefs.Save();
            lastNote = L.T("기본값으로 되돌렸어요");
        }
    }

    // ---------- 키 설정 화면 ----------
    public partial class Game
    {
        public bool keyMenuOpen;
        Vector2 keyScroll;

        static string Controls
        {
            get
            {
                return Keys.Name("forward") + Keys.Name("turnLeft") + Keys.Name("back") + Keys.Name("turnRight") + L.T(" 이동 · 마우스 시점 · 휠 줌 · Alt 누르는 동안 커서 · ") +
                       Keys.Name("run") + L.T(" 달리기 · ") + Keys.Name("jump") + L.T(" 점프 · ") + Keys.Name("interact") + L.T(" 상호작용/타기 · ") + Keys.Name("drill") + L.T(" 꾹 드릴로 캐기 · ") + Keys.Name("hot1") + "~" + Keys.Name("hot9") + L.T(" 손에 들기 · ") +
                       Keys.Name("use") + L.T(" 사용/설치/내리기 · ") + Keys.Name("bag") + L.T(" 가방 · ") + Keys.Name("map") + L.T(" 지도 · Esc 메뉴");
            }
        }

        void DrawKeySettings()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.8f));
            float w = Mathf.Min(680f, VW - 40f), h = Mathf.Min(720f, VH - 40f);
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, w - 48, 40), L.T("키 설정"), sTitle);
            string padTip = Pad.Connected ? "  <color=#7dffa8>" + L.T("패드 연결됨 · 패드 버튼은 스팀 컨트롤러 설정에서 바꿔요") + "</color>" : "";
            string tip = Keys.Capturing ? "<color=" + Hx(CAccent) + L.T("><b>바꿀 키를 누르세요</b></color> · Backspace 비우기 · Esc 취소") : L.T("칸을 누르고 원하는 키를 누르면 바뀌어요. 자동 저장.");
            GUI.Label(new Rect(r.x + 24, r.y + 58, w - 48, 22), tip + (Keys.lastNote.Length > 0 && !Keys.Capturing ? "  <color=" + Hx(CDim) + ">" + Keys.lastNote + "</color>" : padTip), sSmall);

            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 88, w - 48, h - 160));
            keyScroll = GUILayout.BeginScrollView(keyScroll);
            string grp = null;
            foreach (var b in Keys.All)
            {
                if (b.group != grp)
                {
                    grp = b.group;
                    GUILayout.Space(6);
                    GUILayout.Label("<color=" + Hx(CAccent) + "><b>" + grp + "</b></color>", sSmall);
                }
                GUILayout.BeginHorizontal(GUILayout.Height(34));
                GUILayout.Label(b.label + (b.pad != PadIn.None ? "  <color=" + Hx(CDim) + "><size=12>" + L.T("패드") + " " + Pad.Name(b.pad) + "</size></color>" : ""), St(sLabel, rich: true), GUILayout.Width(w - 48 - 2 * 150 - 40));
                for (int i = 0; i < 2; i++)
                {
                    bool cap = Keys.IsCapturing(b.id, i);
                    string t = cap ? L.T("… 누르세요") : Keys.KeyName(b.key[i]);
                    if (Btn(t, true, cap, GUILayout.Width(140), GUILayout.Height(30))) Keys.BeginCapture(b.id, i);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float by = r.yMax - 60;
            if (GUI.Button(new Rect(r.x + 24, by, 200, 44), L.T("기본값으로"), sBtn)) { Sfx.Tick(); Keys.CancelCapture(); Keys.ResetAll(); }
            if (GUI.Button(new Rect(r.xMax - 224, by, 200, 44), L.T("닫기"), sBtnPri)) { Sfx.Tick(); Keys.CancelCapture(); keyMenuOpen = false; }
        }
    }
}
