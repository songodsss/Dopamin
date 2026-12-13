using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace Dopamin
{
    // ---------- 버그 신고 (Esc 메뉴 → "버그 신고") ----------
    // 메뉴를 열기 전 화면 스크린샷 + 한 줄 설명 + 최근 로그 300줄 + 컴퓨터 정보를 파일로 저장.
    // 저장 위치: (persistentDataPath)/BugReports. "폴더 열기" 버튼으로 바로 열 수 있음.
    // 플레이테스트 때 디스코드로 바로 받고 싶으면: 디스코드 채널 설정 → 연동 → 웹후크 → URL 복사 → BugCfg.WebhookUrl 에 붙여넣기
    public static class BugCfg
    {
        public const string WebhookUrl = ""; // 비워 두면 파일로만 저장
        public const int LogLines = 300;
    }

    // 게임 시작부터 로그를 모아 둠 (오류 줄은 스택까지)
    public static class BugLog
    {
        static readonly Queue<string> lines = new Queue<string>();
        static readonly object gate = new object();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            string t = System.DateTime.Now.ToString("HH:mm:ss");
            string s = "[" + t + " " + type + "] " + msg;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) s += "\n" + stack;
            lock (gate)
            {
                lines.Enqueue(s);
                while (lines.Count > BugCfg.LogLines) lines.Dequeue();
            }
        }

        public static string Dump()
        {
            lock (gate) return string.Join("\n", lines.ToArray());
        }
    }

    public partial class Game
    {
        bool bugOpen, bugSending;
        int bugShotFrames;
        string bugText = "", bugNote = "", bugShotPath, bugStamp;

        static string BugDir { get { var d = System.IO.Path.Combine(Application.persistentDataPath, "BugReports"); System.IO.Directory.CreateDirectory(d); return d; } }

        // 메뉴 버튼: 다음 프레임에 화면(메뉴 빼고)을 찍고 신고 창을 엶
        void BugStart()
        {
            bugStamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            try { bugShotPath = System.IO.Path.Combine(BugDir, "bug_" + bugStamp + ".png"); } catch (System.Exception) { bugShotPath = null; }
            bugText = ""; bugNote = ""; bugSending = false;
            bugShotFrames = 2;
        }

        // Update 에서
        void UpdateBugReport()
        {
            if (bugShotFrames <= 0) return;
            if (bugShotFrames == 2 && bugShotPath != null) ScreenCapture.CaptureScreenshot(bugShotPath);
            bugShotFrames--;
            if (bugShotFrames == 0) bugOpen = true;
        }

        string BugInfo()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("== Jackpot Survival bug report " + bugStamp + " ==");
            sb.AppendLine("version: " + Application.version + " / unity " + Application.unityVersion);
            sb.AppendLine("os: " + SystemInfo.operatingSystem);
            sb.AppendLine("cpu: " + SystemInfo.processorType + " x" + SystemInfo.processorCount + " / ram " + SystemInfo.systemMemorySize + "MB");
            sb.AppendLine("gpu: " + SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsMemorySize + "MB / " + SystemInfo.graphicsDeviceVersion);
            sb.AppendLine("screen: " + Screen.width + "x" + Screen.height + (Screen.fullScreen ? " full" : " window") + " / quality " + QualitySettings.GetQualityLevel() + " / fps " + Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.smoothDeltaTime)));
            sb.AppendLine("lang: " + Application.systemLanguage);
            sb.AppendLine("online: " + Net.Online + (Net.Online ? (Net.IsHost ? " host" : " client") + " players " + players.Count : ""));
            if (started && me != null)
            {
                sb.AppendLine("game: t=" + Mathf.RoundToInt(gameT) + "s race=" + me.race.id + " coins=" + me.coins + " hp=" + me.baseHP + " dead=" + me.dead + " room=" + (me.room == null ? "-" : rooms.IndexOf(me.room).ToString()) + " pos=" + me.pos + " minigame=" + htPhase + " botLv=" + BotLv);
                sb.AppendLine("rules: hp " + Cfg.BaseHP + " missile " + Cfg.MissileCost + " coins " + Cfg.StartCoins + " minigames " + Rules.Minigames);
            }
            return sb.ToString();
        }

        void BugSave()
        {
            string txt = BugInfo() + "\n== 설명 ==\n" + bugText + "\n\n== log ==\n" + BugLog.Dump();
            string path = null;
            try { path = System.IO.Path.Combine(BugDir, "bug_" + bugStamp + ".txt"); System.IO.File.WriteAllText(path, txt); }
            catch (System.Exception e) { bugNote = L.T("저장 실패: ") + e.Message; return; }
            Debug.Log("[도파민 버그 신고] 저장: " + path);
            if (string.IsNullOrEmpty(BugCfg.WebhookUrl)) { bugNote = L.T("저장했어요! '폴더 열기'로 파일을 보내 주세요"); return; }
            StartCoroutine(BugUpload(path));
        }

        IEnumerator BugUpload(string txtPath)
        {
            bugSending = true; bugNote = L.T("보내는 중…");
            var form = new List<IMultipartFormSection>();
            string head = (bugText.Length > 1500 ? bugText.Substring(0, 1500) + "…" : bugText);
            form.Add(new MultipartFormDataSection("content", "**버그 신고** " + bugStamp + "\n" + head));
            byte[] t = null, png = null;
            try { t = System.IO.File.ReadAllBytes(txtPath); } catch (System.Exception) { }
            try { if (bugShotPath != null && System.IO.File.Exists(bugShotPath)) png = System.IO.File.ReadAllBytes(bugShotPath); } catch (System.Exception) { }
            if (t != null) form.Add(new MultipartFormFileSection("files[0]", t, System.IO.Path.GetFileName(txtPath), "text/plain"));
            if (png != null) form.Add(new MultipartFormFileSection("files[1]", png, System.IO.Path.GetFileName(bugShotPath), "image/png"));
            using (var req = UnityWebRequest.Post(BugCfg.WebhookUrl, form))
            {
                req.timeout = 20;
                yield return req.SendWebRequest();
                bugNote = req.result == UnityWebRequest.Result.Success ? L.T("보냈어요! 고마워요") : L.T("보내기 실패 (파일은 저장됐어요): ") + req.error;
            }
            bugSending = false;
        }

        void DrawBug()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.03f, 0.1f, 0.8f));
            float w = 640f, h = 440f;
            var r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x, r.y + 14, w, 40), L.T("버그 신고"), new GUIStyle(sTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 28 });
            GUILayout.BeginArea(new Rect(r.x + 28, r.y + 64, w - 56, h - 80));
            GUILayout.Label("<color=" + Hx(CDim) + ">" + L.T("무슨 일이 있었는지 적어 주세요 (어디서, 뭘 하다가). 화면 사진과 로그는 자동으로 같이 저장돼요.") + "</color>", St(sSmall, 0, null, true));
            GUILayout.Space(6);
            var ta = new GUIStyle(GUI.skin.textArea) { font = font, fontSize = 17, wordWrap = true, padding = new RectOffset(10, 10, 8, 8) };
            bugText = GUILayout.TextArea(bugText, 1500, ta, GUILayout.Height(190));
            GUILayout.Space(8);
            GUILayout.Label(bugNote, St(sSmall, 0, null, true), GUILayout.Height(40));
            GUILayout.BeginHorizontal();
            if (Btn(string.IsNullOrEmpty(BugCfg.WebhookUrl) ? L.T("저장하기") : L.T("보내기"), !bugSending && bugText.Trim().Length > 0, true, GUILayout.Width(170), GUILayout.Height(46))) { Sfx.Tick(); BugSave(); }
            if (Btn(L.T("폴더 열기"), true, false, GUILayout.Width(150), GUILayout.Height(46))) { Sfx.Tick(); try { Application.OpenURL("file:///" + BugDir.Replace('\\', '/')); } catch (System.Exception) { } }
            GUILayout.FlexibleSpace();
            if (Btn(L.T("닫기"), true, false, GUILayout.Width(130), GUILayout.Height(46))) { Sfx.Tick(); bugOpen = false; }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
