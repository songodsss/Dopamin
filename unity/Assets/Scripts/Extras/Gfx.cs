using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 그래픽 · 소리 설정 + 무료(CC0) 에셋 연결 ----------
    // 홈 화면/일시정지 메뉴 오른쪽 위 "설정" 버튼으로 켜고 끔 (내 컴퓨터에 저장).
    //   - 카메라 연출 (Cinemachine)           : 기본 켬
    //   - Unity 툰 셰이더 (Unity Toon Shader) : 기본 끔 (시험용, 다음 판부터 적용)
    //   - Kenney 효과음 (CC0)                 : 기본 켬. 동전/점프/줍기/발소리
    //   - 황무지 소품 (Assets/Resources/Props 에 넣은 .glb 를 황무지에 자동 배치)
    public class Gfx : MonoBehaviour
    {
        public static Gfx I;

        public static bool CinemachineOn { get { return PlayerPrefs.GetInt("gfx_cm", 1) == 1; } set { PlayerPrefs.SetInt("gfx_cm", value ? 1 : 0); } }
        public static bool UtsOn { get { return PlayerPrefs.GetInt("gfx_uts", 0) == 1; } set { PlayerPrefs.SetInt("gfx_uts", value ? 1 : 0); } }
        public static bool KenneyOn { get { return PlayerPrefs.GetInt("sfx_kenney", 1) == 1; } set { PlayerPrefs.SetInt("sfx_kenney", value ? 1 : 0); } }
        public static bool StepsOn { get { return PlayerPrefs.GetInt("sfx_steps", 1) == 1; } set { PlayerPrefs.SetInt("sfx_steps", value ? 1 : 0); } }
        public static bool PropsOn { get { return PlayerPrefs.GetInt("gfx_props", 1) == 1; } set { PlayerPrefs.SetInt("gfx_props", value ? 1 : 0); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Gfx");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Gfx>();
        }

        // ---------- Unity Toon Shader ----------
        // 에디터가 Assets/Resources/DopaminUTS.mat 을 만들어 둠 (Editor/DopaminExtrasSetup.cs).
        // 그 재질을 복사해서 색만 바꿔 씀. 패키지가 없거나 재질이 없으면 null → 원래 툰 셰이더
        static Material utsTemplate; static bool utsChecked;
        public static Material UtsTemplate
        {
            get
            {
                if (!UtsOn) return null;
                if (!utsChecked)
                {
                    utsChecked = true;
                    utsTemplate = Resources.Load<Material>("DopaminUTS");
                    if (utsTemplate != null && (utsTemplate.shader == null || !utsTemplate.shader.isSupported)) utsTemplate = null;
                    if (utsTemplate == null) Debug.Log("[도파민] Unity 툰 셰이더 재질이 없어서 원래 툰 셰이더를 써요. 위 메뉴 \"도파민 > 툰 셰이더 재질 다시 만들기\"를 눌러 보세요.");
                }
                return utsTemplate;
            }
        }

        public static Material MakeUts(Color c, float outline, Color e)
        {
            var t = UtsTemplate;
            if (t == null) return null;
            var m = new Material(t);
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            // 그림자 색: 살짝 보라 쪽으로 + 어둡게 (원래 셰이더의 3단 느낌)
            Color sh1 = Color.Lerp(Color.HSVToRGB(h, Mathf.Min(1f, s * 1.1f + 0.05f), v * 0.72f), new Color(0.42f, 0.33f, 0.62f), 0.18f);
            Color sh2 = Color.Lerp(Color.HSVToRGB(h, Mathf.Min(1f, s * 1.15f + 0.08f), v * 0.48f), new Color(0.25f, 0.18f, 0.42f), 0.3f);
            Set(m, "_BaseColor", c); Set(m, "_Color", c);
            Set(m, "_1st_ShadeColor", sh1); Set(m, "_2nd_ShadeColor", sh2);
            Set(m, "_Outline_Width", outline * 1000f); // 원래 셰이더는 오브젝트 단위 거리, UTS 는 ×0.001
            Set(m, "_Emissive_Color", e);
            return m;
        }
        static void Set(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        static void Set(Material m, string p, float f) { if (m.HasProperty(p)) m.SetFloat(p, f); }

        // ---------- Kenney 효과음 (Assets/Resources/Sfx/Kenney) ----------
        static readonly Dictionary<string, AudioClip> kclips = new Dictionary<string, AudioClip>();
        public static AudioClip Kenney(string name)
        {
            if (!KenneyOn) return null;
            AudioClip c;
            if (kclips.TryGetValue(name, out c)) return c;
            c = Resources.Load<AudioClip>("Sfx/Kenney/" + name);
            kclips[name] = c;
            return c;
        }

        // ---------- 발소리 ----------
        AudioSource steps;
        void Update()
        {
            var g = Game.I;
            var me = g != null ? g.me : null;
            bool walk = StepsOn && me != null && g.started && !g.paused && !g.menuOpen && !me.dead && me.onGround && me.moving > 0.3f && me.stun <= 0f && me.Ride == null;
            if (walk && steps == null)
            {
                var clip = Kenney("walking");
                if (clip != null)
                {
                    steps = gameObject.AddComponent<AudioSource>();
                    steps.clip = clip; steps.loop = true; steps.playOnAwake = false; steps.volume = 0.22f; steps.spatialBlend = 0f;
                }
            }
            if (steps != null)
            {
                if (walk && !steps.isPlaying) steps.Play();
                else if (!walk && steps.isPlaying) steps.Pause();
                if (walk) steps.pitch = 0.9f + me.moving * 0.25f;
            }
            ScatterProps(g);
        }

        // ---------- 황무지 소품 ----------
        // Assets/Resources/Props 폴더에 넣은 .glb 들을 황무지에 흩뿌림 (Kenney Space Kit, Quaternius 등 CC0 모델용).
        // 멀티플레이에서 모두 같은 자리에 놓이게 게임 난수와 따로 고정 씨앗을 씀 (게임 난수 순서를 안 건드림).
        Game propsFor;
        void ScatterProps(Game g)
        {
            if (g == null || g == propsFor || g.WorldRoot == null) return;
            propsFor = g;
            if (!PropsOn) return;
            var prefabs = Resources.LoadAll<GameObject>("Props");
            if (prefabs == null || prefabs.Length == 0) return;
            var root = new GameObject("CC0 Props").transform;
            root.SetParent(g.WorldRoot, false);
            var rnd = new System.Random(20261205);
            int placed = 0;
            for (int tries = 0; tries < 400 && placed < 70; tries++)
            {
                float a = (float)(rnd.NextDouble() * Mathf.PI * 2f);
                float r = Mathf.Lerp(Cfg.VillageR + 14f, Cfg.WorldR - 8f, Mathf.Sqrt((float)rnd.NextDouble()));
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                var pf = prefabs[rnd.Next(prefabs.Length)];
                float scale = 1.2f + (float)rnd.NextDouble() * 1.6f, yaw = (float)rnd.NextDouble() * 360f;
                bool blocked = false;
                foreach (var c in g.colls) if ((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y) < (c.z + 5f) * (c.z + 5f)) { blocked = true; break; }
                if (blocked) continue;
                var inst = Instantiate(pf, root);
                inst.name = pf.name;
                foreach (var col in inst.GetComponentsInChildren<Collider>(true)) Destroy(col);
                inst.transform.localScale = Vector3.one * scale;
                inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                inst.transform.position = new Vector3(x, U.H(x, z), z);
                var rs = inst.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    inst.transform.position += Vector3.up * (U.H(x, z) - b.min.y - 0.05f);
                }
                Toon.Toonify(inst);
                placed++;
            }
            Debug.Log("[도파민] 황무지 소품 " + placed + "개 배치 (모델 " + prefabs.Length + "종)");
        }

        // ---------- 설정 창 ----------
        public bool open;
        void OnGUI()
        {
            var g = Game.I;
            if (g == null || g.UiBtn == null) return;
            if (!g.HomeMenuVisible && !g.PauseMenuVisible) { open = false; return; }
            GUI.depth = -10;
            float sc = g.UiScale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float VW = Screen.width / sc;
            if (GUI.Button(new Rect(VW - 300, 16, 120, 44), "설정", g.UiBtn)) { Sfx.Tick(); open = !open; if (open && Ach.I != null) Ach.I.listOpen = false; }
            if (!open) return;
            float w = 400f, h = 330f;
            Rect r = new Rect(VW - w - 20, 70, w, h);
            Game.UiBox(r);
            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 30), "<b>그래픽 · 소리</b>", g.UiBig);
            float y = r.y + 54;
            CinemachineOn = Toggle(new Rect(r.x + 20, y, w - 40, 30), CinemachineOn, "카메라 연출 (흔들림, 화면 전환)", g); y += 34;
            bool uts = Toggle(new Rect(r.x + 20, y, w - 40, 30), UtsOn, "Unity 툰 셰이더 (시험용)", g); y += 26;
            if (uts != UtsOn) { UtsOn = uts; utsChecked = false; }
            GUI.Label(new Rect(r.x + 48, y, w - 68, 22), "<color=#" + ColorUtility.ToHtmlStringRGB(Game.UiDim) + ">다음 판(홈 화면으로 → 새 게임)부터 적용돼요</color>", g.UiSmall); y += 30;
            KenneyOn = Toggle(new Rect(r.x + 20, y, w - 40, 30), KenneyOn, "Kenney 효과음 (동전, 점프, 줍기)", g); y += 34;
            StepsOn = Toggle(new Rect(r.x + 20, y, w - 40, 30), StepsOn, "발소리", g); y += 34;
            PropsOn = Toggle(new Rect(r.x + 20, y, w - 40, 30), PropsOn, "황무지 소품 (Props 폴더 모델)", g); y += 40;
            GUI.Label(new Rect(r.x + 20, y, w - 40, 40), "<color=#" + ColorUtility.ToHtmlStringRGB(Game.UiDim) + ">트윈: " + (Tw.UsingDOTween ? "DOTween 사용 중" : "기본 (DOTween 설치하면 자동 사용)") + " · 스팀: " + (SteamHub.Ready ? "연결됨" : "연결 안 됨") + "</color>", g.UiSmall);
        }

        static bool Toggle(Rect r, bool v, string label, Game g)
        {
            string box = v ? "<color=#7dffa8>■</color>" : "<color=#666080>□</color>";
            if (GUI.Button(r, box + "  " + label, new GUIStyle(g.UiLabel) { alignment = TextAnchor.MiddleLeft })) { Sfx.Tick(); return !v; }
            return v;
        }
    }
}
