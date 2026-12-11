#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif
using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace Dopamin
{
    // ---------- 저장 (스팀 클라우드) ----------
    // PlayerPrefs 와 똑같이 쓰는 저장소: Prefs.GetInt / SetInt / GetString / Save …
    // - 내용은 파일 하나(save.txt)에 모아서 내 컴퓨터(Application.persistentDataPath)와 스팀 클라우드에 같이 씀
    //   → 다른 컴퓨터에서 스팀으로 켜도 꾸미기·별조각·종족 레벨·업적 보상·키 설정·언어 등이 그대로 있음
    // - 스팀이 꺼져 있으면 내 컴퓨터 파일만 씀. 둘 다 있으면 더 나중에 저장된 쪽을 씀
    // - 예전(PlayerPrefs)에 저장된 값은 처음 읽을 때 자동으로 옮겨 옴
    // - 해상도·전체 화면·그래픽 품질처럼 컴퓨터마다 다른 값은 LocalOnly 에 넣어서 PlayerPrefs 에 그대로 둠
    // - 스팀 쪽 설정(한 번만): Steamworks → 앱 관리 → Steam 클라우드 → 사용자당 바이트 할당량 / 파일 수 (README "스팀 클라우드")
    public static class Prefs
    {
        public const string FileName = "save.txt";
        const int Version = 1;

        // 컴퓨터마다 다른 값 (클라우드에 안 올림)
        static readonly string[] LocalOnly = { "opt_full", "opt_resw", "opt_resh", "opt_quality", "opt_fps", "opt_vsync", "opt_ui", "opt_showfps" };
        static bool IsLocal(string k) { foreach (var s in LocalOnly) if (s == k) return true; return false; }

        // 값은 앞에 종류 글자: i(정수) f(소수) s(글자)
        static Dictionary<string, string> data;
        static bool dirty;
        static long savedAt;
        public static string Where = ""; // 설정 창에 보여 줄 "어디서 불러왔는지"

        static string LocalPath { get { return Application.persistentDataPath + "/" + FileName; } }

        static void Load()
        {
            if (data != null) return;
            data = new Dictionary<string, string>();
            SteamHub.TryInit(); // 클라우드 파일을 읽으려면 스팀이 먼저 켜져 있어야 함

            long tLocal = -1, tCloud = -1;
            Dictionary<string, string> local = null, cloud = null;
            try
            {
                if (System.IO.File.Exists(LocalPath)) local = Parse(System.IO.File.ReadAllText(LocalPath, Encoding.UTF8), out tLocal);
            }
            catch (System.Exception e) { Debug.LogWarning("[저장] 내 컴퓨터 파일 읽기 실패: " + e.Message); }
            string cs = CloudRead();
            if (cs != null) cloud = Parse(cs, out tCloud);

            if (cloud != null && (local == null || tCloud > tLocal)) { data = cloud; savedAt = tCloud; Where = "cloud"; }
            else if (local != null) { data = local; savedAt = tLocal; Where = "local"; }
            else Where = "new";
            Debug.Log("[저장] 불러옴: " + Where + " (내 컴퓨터 " + tLocal + ", 클라우드 " + tCloud + ")");
        }

        static Dictionary<string, string> Parse(string text, out long t)
        {
            t = 0;
            var d = new Dictionary<string, string>();
            foreach (var line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string k = Unesc(line.Substring(0, tab)), v = Unesc(line.Substring(tab + 1));
                if (k == "#t") { long.TryParse(v, out t); continue; }
                if (k.StartsWith("#")) continue;
                d[k] = v;
            }
            return d;
        }

        static string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("#v\t").Append(Version).Append('\n');
            sb.Append("#t\t").Append(savedAt).Append('\n');
            var keys = new List<string>(data.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            foreach (var k in keys) sb.Append(Esc(k)).Append('\t').Append(Esc(data[k])).Append('\n');
            return sb.ToString();
        }

        static string Esc(string s) { return s.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", "\\r"); }
        static string Unesc(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    sb.Append(n == 't' ? '\t' : n == 'n' ? '\n' : n == 'r' ? '\r' : n);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        // 예전 PlayerPrefs 값 옮겨 오기 (없으면 false)
        static bool Raw(string k, char type, out string v)
        {
            Load();
            if (data.TryGetValue(k, out v) && v.Length > 0 && v[0] == type) { v = v.Substring(1); return true; }
            v = null;
            if (!PlayerPrefs.HasKey(k)) return false;
            if (type == 'i') v = PlayerPrefs.GetInt(k).ToString();
            else if (type == 'f') v = PlayerPrefs.GetFloat(k).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            else v = PlayerPrefs.GetString(k);
            data[k] = type + v; dirty = true;
            return true;
        }

        public static bool HasKey(string k) { if (IsLocal(k)) return PlayerPrefs.HasKey(k); Load(); return data.ContainsKey(k) || PlayerPrefs.HasKey(k); }

        public static int GetInt(string k, int d = 0)
        {
            if (IsLocal(k)) return PlayerPrefs.GetInt(k, d);
            string v; int r;
            return Raw(k, 'i', out v) && int.TryParse(v, out r) ? r : d;
        }
        public static float GetFloat(string k, float d = 0f)
        {
            if (IsLocal(k)) return PlayerPrefs.GetFloat(k, d);
            string v; float r;
            return Raw(k, 'f', out v) && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r) ? r : d;
        }
        public static string GetString(string k, string d = "")
        {
            if (IsLocal(k)) return PlayerPrefs.GetString(k, d);
            string v;
            return Raw(k, 's', out v) ? v : d;
        }

        public static void SetInt(string k, int v) { if (IsLocal(k)) { PlayerPrefs.SetInt(k, v); return; } Put(k, "i" + v); }
        public static void SetFloat(string k, float v) { if (IsLocal(k)) { PlayerPrefs.SetFloat(k, v); return; } Put(k, "f" + v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); }
        public static void SetString(string k, string v) { if (IsLocal(k)) { PlayerPrefs.SetString(k, v); return; } Put(k, "s" + (v ?? "")); }
        static void Put(string k, string v)
        {
            Load();
            string old;
            if (data.TryGetValue(k, out old) && old == v) return;
            data[k] = v; dirty = true;
        }

        public static void DeleteKey(string k)
        {
            PlayerPrefs.DeleteKey(k); // 예전 값이 다시 옮겨 오지 않게 같이 지움
            if (IsLocal(k)) return;
            Load();
            if (data.Remove(k)) dirty = true;
        }

        // 바로 쓰지 않고 표시만 → PrefsRunner 가 1초에 한 번, 그리고 끌 때 씀
        public static void Save() { PlayerPrefs.Save(); }

        public static void Flush()
        {
            if (data == null || !dirty) return;
            dirty = false;
            savedAt = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string text = Serialize();
            try
            {
                string tmp = LocalPath + ".tmp";
                System.IO.File.WriteAllText(tmp, text, Encoding.UTF8);
                if (System.IO.File.Exists(LocalPath)) System.IO.File.Delete(LocalPath);
                System.IO.File.Move(tmp, LocalPath);
            }
            catch (System.Exception e) { Debug.LogWarning("[저장] 내 컴퓨터 파일 쓰기 실패: " + e.Message); }
            CloudWrite(text);
        }

        public static bool CloudOn
        {
            get
            {
#if DISABLESTEAMWORKS
                return false;
#else
                try { return SteamHub.Ready && SteamRemoteStorage.IsCloudEnabledForAccount() && SteamRemoteStorage.IsCloudEnabledForApp(); }
                catch (System.Exception) { return false; }
#endif
            }
        }

        static string CloudRead()
        {
#if DISABLESTEAMWORKS
            return null;
#else
            if (!SteamHub.Ready) return null;
            try
            {
                if (!SteamRemoteStorage.FileExists(FileName)) return null;
                int n = SteamRemoteStorage.GetFileSize(FileName);
                if (n <= 0) return null;
                var buf = new byte[n];
                int got = SteamRemoteStorage.FileRead(FileName, buf, n);
                return got > 0 ? Encoding.UTF8.GetString(buf, 0, got) : null;
            }
            catch (System.Exception e) { Debug.LogWarning("[저장] 클라우드 읽기 실패: " + e.Message); return null; }
#endif
        }

        static void CloudWrite(string text)
        {
#if !DISABLESTEAMWORKS
            if (!SteamHub.Ready) return;
            try
            {
                var buf = Encoding.UTF8.GetBytes(text);
                if (!SteamRemoteStorage.FileWrite(FileName, buf, buf.Length))
                    Debug.LogWarning("[저장] 스팀 클라우드에 못 씀 (Steamworks 에서 Steam 클라우드 할당량을 설정했는지 확인)");
            }
            catch (System.Exception e) { Debug.LogWarning("[저장] 클라우드 쓰기 실패: " + e.Message); }
#endif
        }
    }

    // 저장 파일을 주기적으로 / 끌 때 써 주는 관리자 (자동 생성)
    public class PrefsRunner : MonoBehaviour
    {
        float t;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Prefs");
            DontDestroyOnLoad(go);
            go.AddComponent<PrefsRunner>();
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t < 1f) return;
            t = 0f;
            Prefs.Flush();
        }

        void OnApplicationPause(bool p) { if (p) Prefs.Flush(); }
        void OnApplicationFocus(bool f) { if (!f) Prefs.Flush(); }
        void OnApplicationQuit() { Prefs.Flush(); }
    }
}
