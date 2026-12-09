using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 설정 창 ----------
    // 홈 화면 "설정" / Esc 메뉴 "설정" 에서 열림. 탭 4개:
    //   소리   : 전체 / 배경음악 / 효과음 / 음성 채팅 볼륨
    //   화면   : 그래픽 품질, 전체 화면/창 모드, 해상도, 프레임 제한, 수직 동기화, FPS 표시, UI 크기
    //   조작   : 마우스 감도, 위아래 반전, 키 설정 열기
    //   효과   : 카메라 연출, 툰 셰이더, Kenney 효과음, 발소리, 황무지 소품 (예전 오른쪽 위 "설정" 버튼 내용)
    // 바꾸면 바로 적용되고 자동 저장 (Extras/Opt.cs). Esc 로 닫기.
    public partial class Game
    {
        public bool settingsOpen;
        int setTab;
        int resPick = -1; bool fullPick;
        static readonly string[] SetTabs = { "소리", "화면", "조작", "효과" };

        void OpenSettings()
        {
            settingsOpen = true; resPick = -1;
            if (Ach.I != null) Ach.I.listOpen = false;
        }

        void DrawSettings()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.8f));
            float w = Mathf.Min(660f, VW - 40f), h = Mathf.Min(600f, VH - 40f);
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, w - 48, 40), "설정", sTitle);
            GUI.Label(new Rect(r.x + 24, r.y + 22, w - 48, 30), "<color=" + Hx(CDim) + ">바꾸면 바로 적용 · 자동 저장 · Esc 닫기</color>", St(sSmall, align: TextAnchor.MiddleRight));

            // 탭
            float tw = (w - 48 - 3 * 8) / 4f;
            for (int i = 0; i < SetTabs.Length; i++)
                if (GUI.Button(new Rect(r.x + 24 + i * (tw + 8), r.y + 66, tw, 40), SetTabs[i], i == setTab ? sBtnPri : sBtn)) { Sfx.Tick(); setTab = i; }

            Rect body = new Rect(r.x + 32, r.y + 124, w - 64, h - 200);
            float y = body.y;
            switch (setTab)
            {
                case 0: SetSound(body, ref y); break;
                case 1: SetScreen(body, ref y); break;
                case 2: SetControls(body, ref y); break;
                default: SetEffects(body, ref y); break;
            }

            float by = r.yMax - 60;
            if (GUI.Button(new Rect(r.x + 24, by, 200, 44), "이 탭 기본값으로", sBtn)) { Sfx.Tick(); ResetTab(setTab); }
            if (GUI.Button(new Rect(r.xMax - 224, by, 200, 44), "닫기", sBtnPri)) { Sfx.Tick(); PlayerPrefs.Save(); settingsOpen = false; }
        }

        // ---- 탭: 소리 ----
        void SetSound(Rect b, ref float y)
        {
            Opt.Master = SetSlider(b, ref y, "전체 볼륨", Opt.Master, 0f, 1f, Pct(Opt.Master));
            Opt.MusicVol = SetSlider(b, ref y, "배경음악", Opt.MusicVol, 0f, 1f, Pct(Opt.MusicVol));
            Opt.SfxVol = SetSlider(b, ref y, "효과음", Opt.SfxVol, 0f, 1f, Pct(Opt.SfxVol));
            Opt.VoiceVol = SetSlider(b, ref y, "음성 채팅 (다른 사람 목소리)", Opt.VoiceVol, 0f, 1f, Pct(Opt.VoiceVol));
            y += 6;
            string now = Music.NowPlaying;
            GUI.Label(new Rect(b.x, y, b.width, 24), "<color=" + Hx(CDim) + ">지금 나오는 곡: " + MusicName(now) + "</color>", sSmall); y += 24;
            GUI.Label(new Rect(b.x, y, b.width, 44), "<color=" + Hx(CDim) + ">곡은 장소마다 바뀌어요: 홈 · 마을 · 황무지 · 건물 5곳 · 내 기지가 위험할 때</color>", sSmall);
        }

        static string Pct(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }
        static string MusicName(string id)
        {
            switch (id)
            {
                case "home": return "홈 화면";
                case "town": return "마을";
                case "waste": return "황무지";
                case "lounge": return "베팅 라운지 (재즈)";
                case "tension": return "기지 위험!";
                case "mine": return "광산";
                case "shop": return "상인 가게";
                case "lab": return "연구소";
                case "launch": return "발사 관제실";
            }
            return "준비 중…";
        }

        // ---- 탭: 화면 ----
        void SetScreen(Rect b, ref float y)
        {
            // 그래픽 품질
            GUI.Label(new Rect(b.x, y, 200, 34), "그래픽 품질", sLabel);
            float qx = b.x + 200, qw = (b.width - 200 - 3 * 6) / 4f;
            for (int i = 0; i < 4; i++)
                if (GUI.Button(new Rect(qx + i * (qw + 6), y, qw, 34), Opt.QualityNames[i], Opt.Quality == i ? sBtnPri : sBtn)) { Sfx.Tick(); Opt.Quality = i; }
            y += 40;
            GUI.Label(new Rect(qx, y, b.width - 200, 20), "<color=" + Hx(CDim) + ">낮음: 그림자 끔 · 최고: 부드러운 그림자 멀리까지 + 계단 현상 줄이기</color>", St(sSmall, size: 12));
            y += 30;

            // 화면 모드 + 해상도
            var list = Opt.Resolutions();
            if (resPick < 0)
            {
                fullPick = Screen.fullScreen;
                resPick = list.Count - 1;
                for (int i = 0; i < list.Count; i++) if (list[i].x == Screen.width && list[i].y == Screen.height) resPick = i;
            }
            resPick = Mathf.Clamp(resPick, 0, list.Count - 1);
            GUI.Label(new Rect(b.x, y, 200, 34), "화면 모드", sLabel);
            float hw = (b.width - 200 - 6) / 2f;
            if (GUI.Button(new Rect(qx, y, hw, 34), "전체 화면", fullPick ? sBtnPri : sBtn)) { Sfx.Tick(); fullPick = true; }
            if (GUI.Button(new Rect(qx + hw + 6, y, hw, 34), "창 모드", !fullPick ? sBtnPri : sBtn)) { Sfx.Tick(); fullPick = false; }
            y += 42;
            GUI.Label(new Rect(b.x, y, 200, 34), "해상도", sLabel);
            if (GUI.Button(new Rect(qx, y, 44, 34), "◀", sBtn)) { Sfx.Tick(); resPick = Mathf.Max(0, resPick - 1); }
            GUI.Label(new Rect(qx + 50, y, b.width - 200 - 100, 34), list[resPick].x + " × " + list[resPick].y, St(sLabel, align: TextAnchor.MiddleCenter));
            if (GUI.Button(new Rect(b.xMax - 44, y, 44, 34), "▶", sBtn)) { Sfx.Tick(); resPick = Mathf.Min(list.Count - 1, resPick + 1); }
            y += 42;
            bool changed = fullPick != Screen.fullScreen || list[resPick].x != Screen.width || list[resPick].y != Screen.height;
            GUI.enabled = changed;
            if (GUI.Button(new Rect(qx, y, b.width - 200, 36), changed ? "화면 적용" : "적용됨 (" + Screen.width + "×" + Screen.height + ")", changed ? sBtnPri : sBtn)) { Sfx.Tick(); Opt.SetScreen(fullPick, list[resPick].x, list[resPick].y); }
            GUI.enabled = true;
            y += 48;

            // 프레임 제한 / 수직 동기화
            GUI.Label(new Rect(b.x, y, 200, 34), "최대 프레임", sLabel);
            float fw = (b.width - 200 - 4 * 6) / 5f;
            for (int i = 0; i < Opt.FpsList.Length; i++)
            {
                GUI.enabled = !Opt.VSync;
                if (GUI.Button(new Rect(qx + i * (fw + 6), y, fw, 34), Opt.FpsList[i] == 0 ? "무제한" : Opt.FpsList[i].ToString(), Opt.FpsIdx == i && !Opt.VSync ? sBtnPri : sBtn)) { Sfx.Tick(); Opt.FpsIdx = i; }
                GUI.enabled = true;
            }
            y += 42;
            bool vs = SetToggle(new Rect(qx, y, b.width - 200, 30), Opt.VSync, "수직 동기화 (화면 찢어짐 방지)");
            if (vs != Opt.VSync) Opt.VSync = vs;
            y += 36;
            bool sf = SetToggle(new Rect(qx, y, b.width - 200, 30), Opt.ShowFps, "FPS 표시 (화면 위쪽, 렉 확인용)");
            if (sf != Opt.ShowFps) Opt.ShowFps = sf;
            y += 40;
            Opt.UiSize = SetSlider(b, ref y, "글씨·버튼 크기", Opt.UiSize, 0.75f, 1.4f, Pct(Opt.UiSize));
        }

        // ---- 탭: 조작 ----
        void SetControls(Rect b, ref float y)
        {
            Opt.MouseSens = SetSlider(b, ref y, "마우스 감도", Opt.MouseSens, 0.2f, 3f, Opt.MouseSens.ToString("0.0") + "배");
            Opt.InvertY = SetToggle(new Rect(b.x, y, b.width, 30), Opt.InvertY, "마우스 위아래 반전");
            y += 40;
            Opt.MouseLook = SetToggle(new Rect(b.x, y, b.width, 30), Opt.MouseLook, "마우스 시점 (커서 숨김, Alt 누르면 커서) · 끄면 드래그로 시점");
            y += 40;
            Opt.SeeThrough = SetToggle(new Rect(b.x, y, b.width, 30), Opt.SeeThrough, "캐릭터를 가리는 건물 반투명하게");
            y += 50;
            GUI.Label(new Rect(b.x, y, b.width, 24), "<color=" + Hx(CDim) + ">이동·행동·단축칸·음성 키는 키 설정에서 바꿔요</color>", sSmall); y += 30;
            if (GUI.Button(new Rect(b.x, y, 260, 46), "키 설정 열기", sBtnPri)) { Sfx.Tick(); keyMenuOpen = true; }
        }

        // ---- 탭: 효과 (예전 그래픽·소리 토글) ----
        void SetEffects(Rect b, ref float y)
        {
            Gfx.CinemachineOn = SetToggle(new Rect(b.x, y, b.width, 30), Gfx.CinemachineOn, "카메라 연출 (흔들림, 화면 전환)"); y += 36;
            bool uts = SetToggle(new Rect(b.x, y, b.width, 30), Gfx.UtsOn, "Unity 툰 셰이더 (시험용)"); y += 26;
            if (uts != Gfx.UtsOn) Gfx.SetUts(uts);
            GUI.Label(new Rect(b.x + 28, y, b.width - 28, 22), "<color=" + Hx(CDim) + ">다음 판(홈 화면으로 → 새 게임)부터 적용돼요</color>", sSmall); y += 32;
            Gfx.KenneyOn = SetToggle(new Rect(b.x, y, b.width, 30), Gfx.KenneyOn, "Kenney 효과음 (동전, 점프, 줍기)"); y += 36;
            Gfx.StepsOn = SetToggle(new Rect(b.x, y, b.width, 30), Gfx.StepsOn, "발소리"); y += 36;
            Gfx.PropsOn = SetToggle(new Rect(b.x, y, b.width, 30), Gfx.PropsOn, "황무지 소품 (Props 폴더 모델)"); y += 44;
            GUI.Label(new Rect(b.x, y, b.width, 40), "<color=" + Hx(CDim) + ">트윈: " + (Tw.UsingDOTween ? "DOTween 사용 중" : "기본 (DOTween 설치하면 자동 사용)") + " · 스팀: " + (SteamHub.Ready ? "연결됨" : "연결 안 됨") + "</color>", sSmall);
        }

        void ResetTab(int tab)
        {
            string[] keys;
            switch (tab)
            {
                case 0: keys = new[] { "opt_master", "opt_music", "opt_sfx", "opt_voice" }; break;
                case 1: keys = new[] { "opt_quality", "opt_fps", "opt_vsync", "opt_ui", "opt_showfps" }; break;
                case 2: keys = new[] { "opt_mouse", "opt_invy" }; break;
                default: keys = new[] { "gfx_cm", "gfx_uts", "sfx_kenney", "sfx_steps", "gfx_props" }; break;
            }
            foreach (var k in keys) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
            if (tab == 0) { AudioListener.volume = Opt.Master; Opt.VoiceVol = Opt.VoiceVol; }
            if (tab == 1) Opt.ApplyGraphics();
            if (tab == 3) Gfx.SetUts(Gfx.UtsOn);
        }

        // ---- 작은 위젯 ----
        bool SetToggle(Rect r, bool v, string label)
        {
            string box = v ? "<color=#7dffa8>■</color>" : "<color=#666080>□</color>";
            if (GUI.Button(r, box + "  " + label, St(sLabel, align: TextAnchor.MiddleLeft, rich: true))) { Sfx.Tick(); return !v; }
            return v;
        }

        // 이름 + 막대 + 값. 막대를 누르거나 끌어서 바꿈
        float SetSlider(Rect b, ref float y, string label, float v, float min, float max, string valText)
        {
            GUI.Label(new Rect(b.x, y, b.width - 80, 26), label, sLabel);
            GUI.Label(new Rect(b.xMax - 80, y, 80, 26), "<b>" + valText + "</b>", St(sLabel, align: TextAnchor.MiddleRight, rich: true));
            Rect tr = new Rect(b.x, y + 30, b.width, 22);
            int id = GUIUtility.GetControlID(FocusType.Passive);
            var e = Event.current;
            float k = Mathf.InverseLerp(min, max, v), k0 = k;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (tr.Contains(e.mousePosition)) { GUIUtility.hotControl = id; k = Mathf.Clamp01((e.mousePosition.x - tr.x) / tr.width); e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) { k = Mathf.Clamp01((e.mousePosition.x - tr.x) / tr.width); e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); Sfx.Tick(); }
                    break;
                case EventType.Repaint:
                    Fill(new Rect(tr.x, tr.y + 7, tr.width, 8), new Color(0.06f, 0.05f, 0.14f, 1f), 4f);
                    Fill(new Rect(tr.x, tr.y + 7, tr.width * k, 8), CAccent, 4f);
                    Fill(new Rect(tr.x + tr.width * k - 11, tr.y, 22, 22), GUIUtility.hotControl == id ? Color.white : DB.Hex(0xffe0a8), 11f);
                    break;
            }
            y += 66;
            return k != k0 ? Mathf.Lerp(min, max, k) : v; // 안 건드렸으면 그대로
        }
    }
}
