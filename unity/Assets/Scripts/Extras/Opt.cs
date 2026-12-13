using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 플레이어 설정 (Prefs: 내 컴퓨터 + 스팀 클라우드, 화면 설정은 이 컴퓨터에만) ----------
    // 소리: 전체 / 배경음악 / 효과음 / 음성 채팅 볼륨
    // 조작: 마우스 감도, 위아래 반전
    // 화면: 그래픽 품질, 전체 화면/창 모드, 해상도, 프레임 제한, 수직 동기화, UI 크기
    // 화면은 GameSettings.cs 의 설정 창에서 바꿈
    public static class Opt
    {
        static float F(string k, float d) { return Prefs.GetFloat(k, d); }
        static void SF(string k, float v) { Prefs.SetFloat(k, v); }
        static int N(string k, int d) { return Prefs.GetInt(k, d); }
        static void SN(string k, int v) { Prefs.SetInt(k, v); }

        // ---- 소리 (0~1) ----
        public static float Master { get { return F("opt_master", 0.6f); } set { SF("opt_master", Mathf.Clamp01(value)); AudioListener.volume = value; } }
        public static float MusicVol { get { return F("opt_music", 0.5f); } set { SF("opt_music", Mathf.Clamp01(value)); } }
        public static float SfxVol { get { return F("opt_sfx", 0.7f); } set { SF("opt_sfx", Mathf.Clamp01(value)); } }
        public static float VoiceVol { get { return F("opt_voice", 0.8f); } set { SF("opt_voice", Mathf.Clamp01(value)); voiceDirty = true; } }

        // ---- 조작 ----
        public static float MouseSens { get { return F("opt_mouse", 1f); } set { SF("opt_mouse", Mathf.Clamp(value, 0.2f, 3f)); } }
        // 마우스 시점: 켜면 커서를 숨기고 마우스만 움직여도 시점이 돎 (끄면 예전처럼 드래그)
        public static bool MouseLook { get { return N("opt_mlook", 1) == 1; } set { SN("opt_mlook", value ? 1 : 0); } }
        // 카메라와 내 캐릭터 사이를 가리는 건물을 반투명하게
        public static bool SeeThrough { get { return N("opt_seethru", 1) == 1; } set { SN("opt_seethru", value ? 1 : 0); } }
        // 게임패드: 오른스틱 시점 감도 / 위아래 반전 (창에서 커서 움직이는 속도도 같이)
        public static float PadSens { get { return F("opt_padsens", 1f); } set { SF("opt_padsens", Mathf.Clamp(value, 0.3f, 3f)); } }
        public static bool PadInvertY { get { return N("opt_padinv", 0) == 1; } set { SN("opt_padinv", value ? 1 : 0); } }
        public static bool InvertY { get { return N("opt_invy", 0) == 1; } set { SN("opt_invy", value ? 1 : 0); } }

        // ---- 화면 ----
        public static readonly string[] QualityNames = { L.T("낮음"), L.T("보통"), L.T("높음"), L.T("최고") };
        public static int Quality { get { return N("opt_quality", 2); } set { SN("opt_quality", Mathf.Clamp(value, 0, 3)); ApplyGraphics(); } }
        public static readonly int[] FpsList = { 30, 60, 120, 144, 0 };
        public static int FpsIdx { get { return N("opt_fps", 2); } set { SN("opt_fps", Mathf.Clamp(value, 0, FpsList.Length - 1)); ApplyGraphics(); } }
        public static bool VSync { get { return N("opt_vsync", 1) == 1; } set { SN("opt_vsync", value ? 1 : 0); ApplyGraphics(); } }
        // FPS 표시: 화면 위쪽에 초당 프레임 + 가장 느렸던 프레임(ms). 렉 확인용 (OptRunner.OnGUI)
        public static bool ShowFps { get { return N("opt_showfps", 0) == 1; } set { SN("opt_showfps", value ? 1 : 0); } }
        public static float UiSize { get { return F("opt_ui", 1f); } set { SF("opt_ui", Mathf.Clamp(value, 0.75f, 1.4f)); } }
        public static bool Fullscreen { get { return N("opt_full", 1) == 1; } }
        public static int ResW { get { return N("opt_resw", 0); } }
        public static int ResH { get { return N("opt_resh", 0); } }

        // 해상도 목록 (같은 크기 중복 제거, 작은 것부터)
        public static List<Vector2Int> Resolutions()
        {
            var l = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x >= 800 && !l.Contains(v)) l.Add(v);
            }
            if (l.Count == 0) l.Add(new Vector2Int(Screen.width, Screen.height));
            l.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return l;
        }

        public static void SetScreen(bool full, int w, int h)
        {
            SN("opt_full", full ? 1 : 0); SN("opt_resw", w); SN("opt_resh", h); Prefs.Save();
            if (w <= 0 || h <= 0) { w = Screen.currentResolution.width; h = Screen.currentResolution.height; }
            Screen.SetResolution(w, h, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        // 그래픽 품질: 그림자 / 안티에일리어싱 / 그림자 거리 / 프레임 제한
        public static void ApplyGraphics()
        {
            int q = Quality;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : (FpsList[FpsIdx] == 0 ? -1 : FpsList[FpsIdx]);
            QualitySettings.antiAliasing = q == 0 ? 0 : q == 1 ? 2 : q == 2 ? 4 : 8;
            QualitySettings.shadowDistance = q == 0 ? 0f : q == 1 ? 60f : q == 2 ? 90f : 140f;
            QualitySettings.shadowResolution = q <= 1 ? ShadowResolution.Low : q == 2 ? ShadowResolution.Medium : ShadowResolution.High;
            QualitySettings.shadowCascades = q >= 3 ? 2 : 0;
            QualitySettings.pixelLightCount = q == 0 ? 1 : 4;
            QualitySettings.anisotropicFiltering = q >= 2 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.lodBias = q == 0 ? 0.6f : q == 1 ? 1f : q == 2 ? 1.5f : 2f;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && l.isActiveAndEnabled)
                    l.shadows = q == 0 ? LightShadows.None : q == 1 ? LightShadows.Hard : LightShadows.Soft;
        }

        // ---- 효과음 재생 (모든 효과음이 여기를 거침) ----
        // 효과음 볼륨 적용 + 같은 소리가 한 프레임에 여러 번 겹쳐서 귀 아프게 커지는 것 막기
        //   같은 소리 0.04초 안에 또 → 무시, 0.12초 안에 또 → 작게
        static readonly Dictionary<AudioClip, float> lastPlay = new Dictionary<AudioClip, float>();
        public static void PlaySfx(AudioSource src, AudioClip c, float vol)
        {
            if (src == null || c == null) return;
            vol *= SfxVol;
            if (vol <= 0.01f) return;
            float now = Time.unscaledTime, last;
            if (lastPlay.TryGetValue(c, out last))
            {
                float dt = now - last;
                if (dt < 0.04f) return;
                if (dt < 0.12f) vol *= 0.6f;
            }
            lastPlay[c] = now;
            src.PlayOneShot(c, vol);
        }

        // ---- 음성 채팅 볼륨: Vivox 출력 볼륨(-50~50, 0 = 기본) ----
        static bool voiceDirty = true;
        public static void VoiceWasReset() { voiceDirty = true; }
        public static void ApplyVoice()
        {
            if (!voiceDirty) return;
            try
            {
                var vx = Unity.Services.Vivox.VivoxService.Instance;
                if (vx == null || !vx.IsLoggedIn) return;
                // 0 → -50 (거의 안 들림), 0.8 → 0 (기본), 1 → +12
                float v = VoiceVol;
                int db = v <= 0.8f ? Mathf.RoundToInt(Mathf.Lerp(-50f, 0f, v / 0.8f)) : Mathf.RoundToInt(Mathf.Lerp(0f, 12f, (v - 0.8f) / 0.2f));
                vx.SetOutputDeviceVolume(db);
                voiceDirty = false;
            }
            catch (System.Exception) { }
        }
    }

    // 설정을 게임에 계속 적용해 주는 작은 관리자 (자동 생성)
    public class OptRunner : MonoBehaviour
    {
        Game appliedFor; bool loggedIn; float voiceT;
        // FPS 표시: 0.5초마다 평균 FPS 와 그동안 가장 느렸던 프레임 시간을 갱신
        float fpsAcc, fpsWorst, fpsShowWorst; int fpsFrames; string fpsText = ""; GUIStyle fpsSt; Color fpsCol = Color.white;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Opt");
            DontDestroyOnLoad(go);
            go.AddComponent<OptRunner>();
            AudioListener.volume = 0f; // Update 에서 서서히 키움
            if (Opt.ResW > 0 && (Screen.width != Opt.ResW || Screen.height != Opt.ResH || Screen.fullScreen != Opt.Fullscreen))
                Opt.SetScreen(Opt.Fullscreen, Opt.ResW, Opt.ResH);
        }

        void OnGUI()
        {
            if (!Opt.ShowFps || fpsText.Length == 0 || Event.current.type != EventType.Repaint || Game.HideAllUI) return;
            if (fpsSt == null) fpsSt = new GUIStyle(GUI.skin.label) { font = UiFonts.Body, fontSize = 14, alignment = TextAnchor.MiddleLeft };
            GUI.depth = -100; // 다른 UI 위에
            float s = Mathf.Clamp(Screen.height / 900f, 0.7f, 2.2f) * Opt.UiSize; // 게임 UI 와 같은 크기
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            var r = new Rect(Screen.width / s / 2f + 100f, 14f, 190, 22); // 위 가운데 "남은 기지" 칸 오른쪽 (빈 자리)
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.55f), 0f, 8f);
            fpsSt.normal.textColor = fpsCol;
            GUI.Label(new Rect(r.x + 8, r.y, r.width - 8, r.height), fpsText, fpsSt);
            GUI.matrix = Matrix4x4.identity;
        }

        void Update()
        {
            // 새 판(Game 다시 만들어짐)마다 그래픽 설정 다시 적용 (Game.Awake 가 기본값을 넣기 때문)
            var g = Game.I;
            if (g != null && g != appliedFor) { appliedFor = g; Opt.ApplyGraphics(); }
            // 켜자마자 소리가 확 크게 나지 않게 처음 1.5초 동안 서서히 키움
            AudioListener.volume = Opt.Master * Mathf.Clamp01(Time.unscaledTime / 1.5f);
            if (Opt.ShowFps)
            {
                float udt = Time.unscaledDeltaTime;
                fpsAcc += udt; fpsFrames++; fpsWorst = Mathf.Max(fpsWorst, udt);
                if (fpsAcc >= 0.5f)
                {
                    float fps = fpsFrames / fpsAcc;
                    fpsShowWorst = fpsWorst * 1000f;
                    fpsText = Mathf.RoundToInt(fps) + L.T(" FPS  ·  최저 ") + Mathf.RoundToInt(fpsShowWorst) + "ms";
                    fpsCol = fps >= 55f ? new Color(0.49f, 1f, 0.66f) : fps >= 30f ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.42f, 0.48f);
                    fpsAcc = 0f; fpsFrames = 0; fpsWorst = 0f;
                }
            }
            voiceT -= Time.unscaledDeltaTime;
            if (voiceT <= 0f)
            {
                voiceT = 1f;
                bool li = false;
                try { var vx = Unity.Services.Vivox.VivoxService.Instance; li = vx != null && vx.IsLoggedIn; } catch (System.Exception) { }
                if (li && !loggedIn) Opt.VoiceWasReset(); // 다시 로그인하면 볼륨이 기본으로 돌아가서 다시 적용
                loggedIn = li;
                Opt.ApplyVoice();
            }
        }
    }
}
