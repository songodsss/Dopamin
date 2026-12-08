using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 키 설정 ----------
    // 게임 키는 전부 여기 등록해서 씀: Keys.Held("forward"), Keys.Down("jump").
    // 키마다 주 키 + 보조 키 2칸. 플레이어가 홈/일시정지 메뉴의 "키 설정"에서 바꾸고, PlayerPrefs 에 저장됨.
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
        }

        static Bind Def(string id, string label, string group, KeyCode a, KeyCode b = KeyCode.None)
        {
            var k = new Bind { id = id, label = label, group = group };
            k.def[0] = a; k.def[1] = b;
            return k;
        }

        static readonly Bind[] Defaults =
        {
            Def("forward", "앞으로", "이동", KeyCode.W, KeyCode.UpArrow),
            Def("back", "뒤로", "이동", KeyCode.S, KeyCode.DownArrow),
            Def("turnLeft", "왼쪽으로", "이동", KeyCode.A, KeyCode.LeftArrow),
            Def("turnRight", "오른쪽으로", "이동", KeyCode.D, KeyCode.RightArrow),
            Def("run", "달리기", "이동", KeyCode.LeftShift, KeyCode.RightShift),
            Def("jump", "점프 / 제트팩 비행", "이동", KeyCode.Space),
            Def("interact", "상호작용 / 들어가기 / 타기", "행동", KeyCode.E),
            Def("drill", "드릴로 캐기 (꾹 누르기)", "행동", KeyCode.R),
            Def("use", "손에 든 것 사용 / 설치 / 내리기", "행동", KeyCode.F),
            Def("spin", "슬롯 돌리기 (광산 슬롯 창)", "행동", KeyCode.Space),
            Def("bag", "가방", "화면", KeyCode.B),
            Def("map", "큰 지도", "화면", KeyCode.M),
            Def("spectate", "관전 대상 바꾸기 (탈락 후)", "화면", KeyCode.Tab),
            Def("hot1", "단축칸 1", "단축칸", KeyCode.Alpha1, KeyCode.Keypad1),
            Def("hot2", "단축칸 2", "단축칸", KeyCode.Alpha2, KeyCode.Keypad2),
            Def("hot3", "단축칸 3", "단축칸", KeyCode.Alpha3, KeyCode.Keypad3),
            Def("hot4", "단축칸 4", "단축칸", KeyCode.Alpha4, KeyCode.Keypad4),
            Def("hot5", "단축칸 5", "단축칸", KeyCode.Alpha5, KeyCode.Keypad5),
            Def("hot6", "단축칸 6", "단축칸", KeyCode.Alpha6, KeyCode.Keypad6),
            Def("hot7", "단축칸 7", "단축칸", KeyCode.Alpha7, KeyCode.Keypad7),
            Def("hot8", "단축칸 8", "단축칸", KeyCode.Alpha8, KeyCode.Keypad8),
            Def("hot9", "단축칸 9", "단축칸", KeyCode.Alpha9, KeyCode.Keypad9),
            Def("radio", "무전 (누르는 동안, 고른 한 명에게)", "음성", KeyCode.V),
            Def("broadcast", "전체 방송 (누르는 동안)", "음성", KeyCode.G),
            Def("radioTarget", "무전 상대 바꾸기", "음성", KeyCode.T),
            Def("nearMic", "근접 마이크 켜기/끄기", "음성", KeyCode.N),
            Def("trade", "거래 신청 / 수락 (가까운 광부와)", "행동", KeyCode.Y),
            Def("emote", "감정 표현 (꾸미기에서 고른 승리 춤)", "행동", KeyCode.H),
            Def("ability", "종족 능력 (젤리족: 말랑 분신)", "행동", KeyCode.Q),
        };

        // 같은 키를 같이 써도 되는 짝 (창이 열렸을 때만 쓰는 키 등)
        static readonly string[][] SharedOk = { new[] { "jump", "spin" } };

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
                    int v = PlayerPrefs.GetInt("key_" + b.id + "_" + i, -1);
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

        public static bool Held(string id) { var b = Get(id); return b != null && (On(b.key[0], 0) || On(b.key[1], 0)); }
        public static bool Down(string id) { var b = Get(id); return b != null && (On(b.key[0], 1) || On(b.key[1], 1)); }
        public static bool Up(string id) { var b = Get(id); return b != null && (On(b.key[0], 2) || On(b.key[1], 2)); }
        static bool On(KeyCode k, int mode)
        {
            if (k == KeyCode.None || Capturing) return false;
            return mode == 0 ? Input.GetKey(k) : mode == 1 ? Input.GetKeyDown(k) : Input.GetKeyUp(k);
        }

        // 화면에 보여줄 이름 (주 키)
        public static string Name(string id) { var b = Get(id); return b == null ? "?" : KeyName(b.key[0] != KeyCode.None ? b.key[0] : b.key[1]); }

        public static string KeyName(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.None: return "—";
                case KeyCode.Space: return "Space";
                case KeyCode.LeftShift: return "왼Shift";
                case KeyCode.RightShift: return "오른Shift";
                case KeyCode.LeftControl: return "왼Ctrl";
                case KeyCode.RightControl: return "오른Ctrl";
                case KeyCode.LeftAlt: return "왼Alt";
                case KeyCode.RightAlt: return "오른Alt";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.Return: return "Enter";
                case KeyCode.Mouse0: return "마우스 왼쪽";
                case KeyCode.Mouse1: return "마우스 오른쪽";
                case KeyCode.Mouse2: return "마우스 휠 클릭";
                case KeyCode.Mouse3: return "마우스 4";
                case KeyCode.Mouse4: return "마우스 5";
            }
            string s = k.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            if (s.StartsWith("Keypad")) return "숫자패드 " + s.Substring(6);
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
            if (Input.GetKeyDown(KeyCode.Escape)) { capId = null; lastNote = "취소"; return; }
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
                            lastNote = KeyName(k) + " 키는 '" + o.label + "'에서 빠졌어요";
                        }
            b.key[slot] = k;
            Save(b, slot);
        }

        static void Save(Bind b, int i) { PlayerPrefs.SetInt("key_" + b.id + "_" + i, (int)b.key[i]); PlayerPrefs.Save(); }

        public static void ResetAll()
        {
            Load();
            foreach (var b in Defaults) for (int i = 0; i < 2; i++) { b.key[i] = b.def[i]; PlayerPrefs.DeleteKey("key_" + b.id + "_" + i); }
            PlayerPrefs.Save();
            lastNote = "기본값으로 되돌렸어요";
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
                return Keys.Name("forward") + Keys.Name("turnLeft") + Keys.Name("back") + Keys.Name("turnRight") + " 이동 · 마우스 시점 · 휠 줌 · Alt 누르는 동안 커서 · " +
                       Keys.Name("run") + " 달리기 · " + Keys.Name("jump") + " 점프 · " + Keys.Name("interact") + " 상호작용/타기 · " + Keys.Name("drill") + " 꾹 드릴로 캐기 · " + Keys.Name("hot1") + "~" + Keys.Name("hot9") + " 손에 들기 · " +
                       Keys.Name("use") + " 사용/설치/내리기 · " + Keys.Name("bag") + " 가방 · " + Keys.Name("map") + " 지도 · Esc 메뉴";
            }
        }

        void DrawKeySettings()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.8f));
            float w = Mathf.Min(680f, VW - 40f), h = Mathf.Min(720f, VH - 40f);
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, w - 48, 40), "키 설정", sTitle);
            string tip = Keys.Capturing ? "<color=" + Hx(CAccent) + "><b>바꿀 키를 누르세요</b></color> · Backspace 비우기 · Esc 취소" : "칸을 누르고 원하는 키를 누르면 바뀌어요. 자동 저장.";
            GUI.Label(new Rect(r.x + 24, r.y + 58, w - 48, 22), tip + (Keys.lastNote.Length > 0 && !Keys.Capturing ? "  <color=" + Hx(CDim) + ">" + Keys.lastNote + "</color>" : ""), sSmall);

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
                GUILayout.Label(b.label, sLabel, GUILayout.Width(w - 48 - 2 * 150 - 40));
                for (int i = 0; i < 2; i++)
                {
                    bool cap = Keys.IsCapturing(b.id, i);
                    string t = cap ? "… 누르세요" : Keys.KeyName(b.key[i]);
                    if (Btn(t, true, cap, GUILayout.Width(140), GUILayout.Height(30))) Keys.BeginCapture(b.id, i);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float by = r.yMax - 60;
            if (GUI.Button(new Rect(r.x + 24, by, 200, 44), "기본값으로", sBtn)) { Sfx.Tick(); Keys.CancelCapture(); Keys.ResetAll(); }
            if (GUI.Button(new Rect(r.xMax - 224, by, 200, 44), "닫기", sBtnPri)) { Sfx.Tick(); Keys.CancelCapture(); keyMenuOpen = false; }
        }
    }
}
