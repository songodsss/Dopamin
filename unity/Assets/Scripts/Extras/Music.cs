using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 배경음악 재생 ----------
    // 지금 있는 곳에 맞는 곡을 고르고, 바뀌면 1.6초 동안 부드럽게 겹쳐서(크로스페이드) 넘어감.
    //   홈 화면/종족 고르기/온라인 대기실 → home
    //   마을 → town, 황무지 → waste (경계에서 왔다 갔다 해도 안 깜빡이게 여유 구간 있음)
    //   건물 안: 광산 mine / 상인 가게 shop / 연구소 lab / 발사 관제실 launch / 베팅 라운지 lounge
    //   내 기지 체력 30% 이하 → tension (40% 넘게 수리하면 원래 곡으로)
    //   탈락 후엔 관전 중인 사람이 있는 곳 기준, 판이 끝나면 음악 작게
    // 곡은 MusicGen.cs 가 코드로 작곡 (백그라운드 스레드). 볼륨은 설정의 "배경음악".
    // (2026-12-10) 진짜 연주된 무료(CC0) 음원: Resources/Music/<곡>_1, _2 … 이 있으면 그 곡은 코드 작곡 대신 파일을 씀.
    //   여러 개면 한 곡이 끝날 때마다 다음 곡으로 부드럽게 넘어감(번갈아 재생), 하나면 반복.
    //   지금: town_1~3 (Sunflower Valley / Funked Up / Midnight Cruiser), tension_1 (Megasong), lounge_1 (The Casino). 출처는 Resources/Music/CREDITS.txt
    public class Music : MonoBehaviour
    {
        public static Music I;
        const float Fade = 1.6f, Gain = 0.55f;

        readonly AudioSource[] src = new AudioSource[2];
        readonly float[] fade = new float[2];
        int cur;
        string curId, lastArea = "town";
        bool tension;
        float duck = 1f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float[]> done = new Dictionary<string, float[]>(); // 스레드가 다 만든 것 (lock)
        readonly List<string> queue = new List<string>();
        volatile bool busy;

        public static string NowPlaying { get { return I != null ? I.curId : null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Music>();
        }

        void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                src[i] = gameObject.AddComponent<AudioSource>();
                src[i].loop = true; src[i].playOnAwake = false; src[i].spatialBlend = 0f; src[i].volume = 0f;
                src[i].priority = 0; // 효과음이 많아도 음악은 안 끊기게
            }
            // 자주 쓰는 곡부터 미리 만들어 둠 (파일 음원이 있는 곡은 안 만듦)
            foreach (var id in new[] { "home", "town", "waste", "mine", "shop", "lounge", "tension", "lab", "launch" }) if (Files(id) == null) Request(id, false);
        }

        // ---------- 파일 음원 ----------
        readonly Dictionary<string, AudioClip[]> files = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, int> fileIdx = new Dictionary<string, int>();
        bool curFile; // 지금 곡이 파일 음원(번갈아 재생)인지

        AudioClip[] Files(string id)
        {
            AudioClip[] a;
            if (files.TryGetValue(id, out a)) return a;
            var list = new List<AudioClip>();
            for (int n = 1; n <= 9; n++)
            {
                var c = Resources.Load<AudioClip>("Music/" + id + "_" + n);
                if (c == null) break;
                list.Add(c);
            }
            a = list.Count > 0 ? list.ToArray() : null;
            files[id] = a;
            if (a != null) fileIdx[id] = Random.Range(0, a.Length); // 판마다 다른 곡부터
            return a;
        }

        AudioClip NextFile(string id)
        {
            var a = Files(id);
            int i = fileIdx[id];
            fileIdx[id] = (i + 1) % a.Length;
            return a[i];
        }

        void PlayOn(AudioClip c, bool loop)
        {
            int other = 1 - cur;
            cur = other;
            src[cur].Stop();
            src[cur].clip = c;
            src[cur].loop = loop;
            if (c != null) src[cur].Play();
        }

        void Request(string id, bool urgent)
        {
            if (clips.ContainsKey(id)) return;
            lock (done) if (done.ContainsKey(id)) return;
            int at = queue.IndexOf(id);
            if (at >= 0) { if (urgent && at > 0) { queue.RemoveAt(at); queue.Insert(0, id); } return; }
            if (urgent) queue.Insert(0, id); else queue.Add(id);
        }

        void Work()
        {
            if (busy || queue.Count == 0) return;
            string id = queue[0];
            queue.RemoveAt(0);
            busy = true;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                float[] d = null;
                try { d = MusicGen.Render(id); }
                catch (System.Exception e) { Debug.LogWarning("[음악] " + id + " 만들기 실패: " + e.Message); }
                lock (done) done[id] = d;
                busy = false;
            });
        }

        AudioClip Clip(string id)
        {
            AudioClip c;
            if (clips.TryGetValue(id, out c)) return c;
            float[] d = null; bool have;
            lock (done) { have = done.TryGetValue(id, out d); if (have) done.Remove(id); }
            if (!have) { Request(id, true); return null; }
            if (d == null || d.Length == 0) { clips[id] = null; return null; }
            c = AudioClip.Create("bgm_" + id, d.Length, 1, MusicGen.Rate, false);
            c.SetData(d, 0);
            clips[id] = c;
            return c;
        }

        // 지금 어떤 곡이 어울리나
        string Want()
        {
            var g = Game.I;
            if (g == null || !g.started || g.me == null) return "home";
            var me = g.me;
            // 기지 위험 (살아 있을 때만). 30% 이하로 들어가고 40% 넘으면 나옴
            if (!me.dead && !g.IsGameOver)
            {
                float hp = me.baseHP / (float)Cfg.BaseHP;
                if (!tension && hp <= 0.3f) tension = true;
                else if (tension && hp > 0.4f) tension = false;
            }
            else tension = false;
            if (tension) return "tension";

            var who = g.MusicSubject ?? me;
            if (who.room != null)
            {
                string rn = who.room.name; // 방 이름은 고른 언어로 번역돼 있음 (Loc.cs)
                if (rn == L.T("광산")) return "mine";
                if (rn == L.T("상인 가게")) return "shop";
                if (rn == L.T("연구소")) return "lab";
                if (rn == L.T("발사 관제실")) return "launch";
                if (rn == L.T("베팅 라운지")) return "lounge";
                return "shop";
            }
            float r = new Vector2(who.pos.x, who.pos.z).magnitude;
            if (r < Cfg.VillageR + 8f) lastArea = "town";
            else if (r > Cfg.VillageR + 24f) lastArea = "waste";
            return lastArea;
        }

        void Update()
        {
            Work();
            string want = Want();
            var fl = Files(want);
            if (want != curId && fl != null)
            {
                PlayOn(NextFile(want), fl.Length == 1);
                curFile = fl.Length > 1; curId = want;
            }
            else if (want == curId && curFile && src[cur].clip != null && (!src[cur].isPlaying || src[cur].clip.length - src[cur].time < Fade))
                PlayOn(NextFile(want), false); // 곡이 끝나 감 → 다음 곡으로 겹쳐 넘어감
            else if (want != curId)
            {
                var c = Clip(want);
                if (c != null || clips.ContainsKey(want))
                {
                    int other = 1 - cur;
                    if (src[cur].clip == c && c != null) { /* 같은 곡 */ }
                    else if (src[other].clip == c && c != null && src[other].isPlaying) cur = other; // 방금 나온 곡으로 되돌아감: 이어서 재생
                    else PlayOn(c, true);
                    curId = want; curFile = false;
                }
            }
            // 판이 끝나면(승리 연출) 음악을 줄임
            var g = Game.I;
            float wantDuck = g != null && g.started && g.IsGameOver ? 0.35f : 1f;
            duck = Mathf.MoveTowards(duck, wantDuck, Time.unscaledDeltaTime * 0.8f);
            float vol = Opt.MusicVol * Gain * duck;
            for (int i = 0; i < 2; i++)
            {
                fade[i] = Mathf.MoveTowards(fade[i], i == cur ? 1f : 0f, Time.unscaledDeltaTime / Fade);
                // 소리 크기는 귀에 맞게 (제곱 곡선)
                src[i].volume = fade[i] * fade[i] * vol;
                if (i != cur && fade[i] <= 0f && src[i].isPlaying) src[i].Stop();
            }
        }
    }

    public partial class Game
    {
        public bool IsGameOver { get { return gameOver; } }
        // 탈락 후 관전할 때 음악은 보고 있는 사람 기준
        public Miner MusicSubject { get { return me != null && me.dead ? CamTarget() : me; } }
    }
}
