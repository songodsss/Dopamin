using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 업적 ----------
    // 게임 안에 업적을 기록하고(내 컴퓨터에 저장), 스팀이 켜져 있으면 스팀 업적도 같이 열어 줌 (SteamHub.cs).
    // 스팀 쪽 이름(id)은 Steamworks 사이트의 "업적 API 이름"과 똑같이 등록해야 함 (목록: unity/ACHIEVEMENTS.md).
    //
    // 대부분은 게임 상태를 매 프레임 지켜보고 알아서 판단함 (게임 코드 수정 최소화).
    // 게임 코드에서 직접 부르는 곳은 슬롯 결과, 판매, 룰렛/주사위 결과 4군데뿐.
    public class AchDef
    {
        public string id, name, desc, group;
        public int goal;      // 1보다 크면 진행도형 (예: 잭팟 10번)
        public bool hidden;   // 열기 전엔 설명을 숨김
        public AchDef(string id, string group, string name, string desc, int goal = 1, bool hidden = false)
        { this.id = id; this.group = group; this.name = name; this.desc = desc; this.goal = goal; this.hidden = hidden; }
    }

    public class Ach : MonoBehaviour
    {
        public static Ach I;

        public static readonly AchDef[] Defs =
        {
            // 슬롯 드릴
            new AchDef("ACH_FIRST_JACKPOT", L.T("슬롯"), L.T("첫 잭팟"), L.T("슬롯 드릴에서 3개를 맞추기")),
            new AchDef("ACH_JACKPOT_10", L.T("슬롯"), L.T("잭팟 중독"), L.T("잭팟 누적 10번"), 10),
            new AchDef("ACH_DIAMOND_JACKPOT", L.T("슬롯"), L.T("다이아 비가 내려요"), L.T("다이아몬드 3개로 잭팟")),
            new AchDef("ACH_BAD_LUCK_5", L.T("슬롯"), L.T("오늘은 운이 없네"), L.T("꽝 5번 연속"), 1, true),
            new AchDef("ACH_SPINS_500", L.T("슬롯"), L.T("손목이 남아나질 않아"), L.T("슬롯 누적 500번 돌리기"), 500),
            // 장사
            new AchDef("ACH_SELL_10K", L.T("장사"), L.T("광물 재벌"), L.T("광석을 팔아 누적 10,000코인 벌기"), 10000),
            new AchDef("ACH_BIG_SALE", L.T("장사"), L.T("한 방에 팔아치우기"), L.T("한 번에 2,000코인어치 팔기")),
            new AchDef("ACH_RICH_5000", L.T("장사"), L.T("주머니가 두둑"), L.T("코인 5,000개를 한꺼번에 들고 있기")),
            new AchDef("ACH_METEOR", L.T("장사"), L.T("별똥별 사냥꾼"), L.T("떨어진 운석 줍기")),
            new AchDef("ACH_METEOR_30", L.T("장사"), L.T("운석 수집가"), L.T("운석 누적 30개 줍기"), 30),
            // 베팅 라운지
            new AchDef("ACH_ROULETTE_GREEN", L.T("베팅"), L.T("초록 0의 기적"), L.T("룰렛에서 초록(0)을 맞히기 (×20)")),
            new AchDef("ACH_DICE_SEVEN", L.T("베팅"), L.T("럭키 세븐"), L.T("주사위에서 합 7을 맞히기")),
            new AchDef("ACH_ORACLE", L.T("베팅"), L.T("예언자"), L.T("탈락한 뒤 우승자 베팅 맞히기")),
            new AchDef("ACH_BROKE", L.T("베팅"), L.T("탕진잼"), L.T("라운지에서 코인을 0개까지 날리기"), 1, true),
            // 연구소
            new AchDef("ACH_LEGEND", L.T("연구소"), L.T("전설의 등장"), L.T("전설 등급 연구원 뽑기 또는 탈것 전설 업그레이드")),
            new AchDef("ACH_RESEARCHER_MAX", L.T("연구소"), L.T("만렙 연구원"), L.T("연구원 하나를 최대 레벨까지 강화")),
            new AchDef("ACH_ALL_VEHICLES", L.T("연구소"), L.T("차고가 꽉 찼어요"), L.T("한 판에 탈것 4종 모두 모으기")),
            // 미사일
            new AchDef("ACH_FIRST_MISSILE", L.T("전투"), L.T("발사!"), L.T("미사일 처음 쏘기")),
            new AchDef("ACH_FIRST_KO", L.T("전투"), L.T("첫 격파"), L.T("내 미사일로 상대 기지 부수기")),
            new AchDef("ACH_TRIPLE_KO", L.T("전투"), L.T("철거 전문가"), L.T("한 판에 기지 3개 부수기")),
            new AchDef("ACH_BARRAGE_10", L.T("전투"), L.T("속사포"), L.T("한 판에 미사일 10번 쏘기")), // 기지 수리를 없애서 "수리 5번" 대신 (2026-12-07)
            new AchDef("ACH_HITS_30", L.T("전투"), L.T("명사수"), L.T("미사일 명중 누적 30번"), 30),
            // 생존 / 승리
            new AchDef("ACH_FIRST_WIN", L.T("승리"), L.T("마지막 생존자"), L.T("판에서 이기기")),
            new AchDef("ACH_FLAWLESS", L.T("승리"), L.T("흠집 하나 없이"), L.T("기지 체력이 가득 찬 채로 이기기")),
            new AchDef("ACH_CLUTCH", L.T("승리"), L.T("구사일생"), L.T("기지 체력 20 이하로 버텨서 이기기")),
            new AchDef("ACH_PACIFIST", L.T("승리"), L.T("평화주의자?"), L.T("미사일을 한 발도 안 쏘고 이기기"), 1, true),
            new AchDef("ACH_WIN_6P", L.T("승리"), L.T("대혼전의 왕"), L.T("6명 판에서 이기기")),
            new AchDef("ACH_WINS_10", L.T("승리"), L.T("광산의 전설"), L.T("누적 10번 이기기"), 10),
            new AchDef("ACH_OUT_OF_AIR", L.T("생존"), L.T("숨 참기 실패"), L.T("산소가 바닥나 기지로 끌려가기"), 1, true),
            // 종족
            new AchDef("ACH_ALL_RACES_PLAYED", L.T("종족"), L.T("12종족 체험단"), L.T("12종족으로 모두 한 판씩 하기"), 12),
            new AchDef("ACH_ALL_RACES_WON", L.T("종족"), L.T("종족 마스터"), L.T("12종족으로 모두 이기기"), 12),
            // 말빨 / 같이 하기
            new AchDef("ACH_RADIO", L.T("소통"), L.T("여기는 광부, 오버"), L.T("무전으로 한 명에게 말 걸기")),
            new AchDef("ACH_BROADCAST", L.T("소통"), L.T("전체 방송"), L.T("전체 방송으로 모두에게 말하기")),
            new AchDef("ACH_ONLINE_WIN", L.T("소통"), L.T("친구를 이겼다"), L.T("온라인 판에서 이기기")),
            new AchDef("ACH_INVITE", L.T("소통"), L.T("같이 하자"), L.T("스팀 친구 초대 창 열기")),
            // 거래 (Trade.cs)
            new AchDef("ACH_FIRST_TRADE", L.T("거래"), L.T("첫 거래"), L.T("다른 광부와 거래 성사시키기")),
            new AchDef("ACH_TRADES_20", L.T("거래"), L.T("단골 거래처"), L.T("거래 누적 20번"), 20),
            new AchDef("ACH_BIG_TRADE", L.T("거래"), L.T("큰손"), L.T("한 번 거래로 시세 3,000코인어치 이상 받기")),
            new AchDef("ACH_SHARP_DEAL", L.T("거래"), L.T("말빨의 달인"), L.T("준 것의 두 배 이상 값어치를 받아 내기 (300코인어치 이상 줬을 때)")),
            new AchDef("ACH_GIFT", L.T("거래"), L.T("산타 광부"), L.T("아무것도 안 받고 선물만 주기"), 1, true),
        };

        public static AchDef Def(string id) { foreach (var d in Defs) if (d.id == id) return d; return null; }

        // ---------- 저장 ----------
        public static bool Has(string id) { return Prefs.GetInt("ach_" + id, 0) == 1; }
        public static int Prog(string id) { return Prefs.GetInt("achp_" + id, 0); }
        public static int UnlockedCount() { int n = 0; foreach (var d in Defs) if (Has(d.id)) n++; return n; }

        public static void Unlock(string id)
        {
            if (Has(id) || Def(id) == null) return;
            Prefs.SetInt("ach_" + id, 1);
            Prefs.Save();
            SteamHub.Unlock(id);
            string reward = AchRewards.Give(id); // 별조각 + 꾸미기 아이템
            if (I != null) I.Show(Def(id), reward);
        }

        public static void AddProg(string id, int n)
        {
            var d = Def(id);
            if (d == null || Has(id) || n <= 0) return;
            int before = Prog(id), now = Mathf.Min(d.goal, before + n);
            Prefs.SetInt("achp_" + id, now);
            // 스팀 진행 알림은 25% 단위로만 (너무 자주 뜨지 않게)
            if (now < d.goal && (now * 4 / d.goal) > (before * 4 / d.goal)) SteamHub.Progress(id, now, d.goal);
            if (now >= d.goal) Unlock(id);
        }

        // 종족처럼 "서로 다른 것 N개 모으기"
        static void AddToSet(string id, string item)
        {
            string key = "achs_" + id;
            string cur = Prefs.GetString(key, "");
            var parts = new List<string>(cur.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries));
            if (parts.Contains(item)) return;
            parts.Add(item);
            Prefs.SetString(key, string.Join(",", parts.ToArray()));
            AddProg(id, 1);
        }

        // ---------- 게임 코드에서 부르는 곳 ----------
        static int badStreak, saleFrame = -1, saleAcc;

        // 슬롯 결과: max = 같은 그림 수(3 잭팟, 2 두 개, 1 꽝), sym = 첫 칸 광석
        public static void Slot(int max, string sym)
        {
            AddProg("ACH_SPINS_500", 1);
            Daily.Add("spin"); if (max == 3) Daily.Add("jackpot"); // 일일 미션 (Daily.cs)
            if (max == 3)
            {
                Unlock("ACH_FIRST_JACKPOT");
                AddProg("ACH_JACKPOT_10", 1);
                if (sym == "dia") Unlock("ACH_DIAMOND_JACKPOT");
                var g = Game.I;
                if (g != null && g.me != null && g.me.tr != null) Tw.Punch(g.me.tr, 0.45f, 0.6f); // 잭팟이면 캐릭터가 통통
            }
            badStreak = max <= 1 ? badStreak + 1 : 0;
            if (badStreak >= 5) Unlock("ACH_BAD_LUCK_5");
        }

        // 판매 (Market.Sell 에서 부름): 같은 프레임의 판매는 "한 번에 판 것"으로 합침
        public static void Sold(Miner p, int got)
        {
            var g = Game.I;
            if (g == null || p != g.me || got <= 0) return;
            AddProg("ACH_SELL_10K", got);
            Daily.Add("sell", got);
            if (saleFrame != Time.frameCount) { saleFrame = Time.frameCount; saleAcc = 0; }
            saleAcc += got;
            if (saleAcc >= 2000) Unlock("ACH_BIG_SALE");
        }

        public static void Roulette(bool win, string pick)
        {
            if (win && pick == "green") Unlock("ACH_ROULETTE_GREEN");
            CheckBroke();
        }

        public static void Dice(bool win, string pick)
        {
            if (win && pick == "seven") Unlock("ACH_DICE_SEVEN");
            CheckBroke();
        }

        static void CheckBroke()
        {
            var g = Game.I;
            if (g != null && g.me != null && g.me.coins <= 0) Unlock("ACH_BROKE");
        }

        public static void InviteOpened() { Unlock("ACH_INVITE"); }

        // 거래 성사 (Trade.cs): gave/got = 시세로 친 값어치
        public static void Traded(int gave, int got)
        {
            Unlock("ACH_FIRST_TRADE");
            AddProg("ACH_TRADES_20", 1);
            Daily.Add("trade");
            if (got >= 3000) Unlock("ACH_BIG_TRADE");
            if (gave >= 300 && got >= gave * 2) Unlock("ACH_SHARP_DEAL");
            if (gave > 0 && got == 0) Unlock("ACH_GIFT");
        }

        // ---------- 자동 시작 ----------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Achievements");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Ach>();
            AchRewards.CatchUp();
        }

        // ---------- 판마다 지켜보는 값 ----------
        Game seenGame;
        bool seenStart, overDone, o2Flag;
        int fired, kos, metPrev, hitsPrev;
        float lastMissile;
        readonly HashSet<Miner> koCounted = new HashSet<Miner>();

        void ResetMatch(Game g)
        {
            seenGame = g; seenStart = false; overDone = false; o2Flag = false;
            fired = kos = hitsPrev = 0; koCounted.Clear();
        }

        void Update()
        {
            var g = Game.I;
            if (g == null) return;
            if (g != seenGame) ResetMatch(g);
            var me = g.me;
            if (!g.started || me == null) return;

            if (!seenStart)
            {
                seenStart = true;
                lastMissile = me.lastMissile; metPrev = me.Get("met");
                AddToSet("ACH_ALL_RACES_PLAYED", me.race.id);
            }

            // 미사일 (마지막으로 한 시각이 바뀌면 = 했음)
            if (me.lastMissile != lastMissile) { lastMissile = me.lastMissile; fired++; Daily.Add("fire"); Unlock("ACH_FIRST_MISSILE"); if (fired >= 10) Unlock("ACH_BARRAGE_10"); }

            // 내가 부순 기지
            foreach (var p in g.players)
            {
                if (p == me || !p.dead || p.killer != me || koCounted.Contains(p)) continue;
                koCounted.Add(p); kos++; Daily.Add("ko");
                Unlock("ACH_FIRST_KO");
                if (kos >= 3) Unlock("ACH_TRIPLE_KO");
            }

            // 산소 바닥 (기지로 끌려가서 못 움직이는 중)
            if (me.o2 <= 0.01f && me.stun > 0f) { if (!o2Flag) { o2Flag = true; Unlock("ACH_OUT_OF_AIR"); } }
            else if (me.o2 > 10f) o2Flag = false;

            if (me.coins >= 5000) Unlock("ACH_RICH_5000");

            // 미사일 명중 (꾸미기 쪽이 세는 이번 판 명중 수가 늘어난 만큼)
            if (me.cosHits > hitsPrev) { AddProg("ACH_HITS_30", me.cosHits - hitsPrev); Daily.Add("hit", me.cosHits - hitsPrev); }
            hitsPrev = me.cosHits;

            // 운석: 가방의 운석 수가 늘어난 만큼
            int met = me.Get("met");
            if (met > metPrev) { Unlock("ACH_METEOR"); AddProg("ACH_METEOR_30", met - metPrev); Daily.Add("meteor", met - metPrev); }
            metPrev = met;

            // 연구원 / 탈것
            foreach (var kv in me.res)
            {
                if (kv.Value.grade == 2) Unlock("ACH_LEGEND");
                if (kv.Value.lv >= ResCfg.MaxLv) Unlock("ACH_RESEARCHER_MAX");
            }
            foreach (var kv in me.veh) if (kv.Value.grade == 2) Unlock("ACH_LEGEND");
            if (me.veh.Count >= Game.VehDefs.Length) Unlock("ACH_ALL_VEHICLES");

            // 음성: 무전 / 방송
            if (Voice.I != null)
            {
                if (Voice.I.TalkMode == 1) Unlock("ACH_RADIO");
                else if (Voice.I.TalkMode == 2) Unlock("ACH_BROADCAST");
            }

            // 판 끝
            if (g.gameOver && !overDone && g.winner != null)
            {
                overDone = true;
                Daily.Add("games");
                if (g.winner == me)
                {
                    Unlock("ACH_FIRST_WIN");
                    AddProg("ACH_WINS_10", 1);
                    if (me.baseHP >= Cfg.BaseHP) Unlock("ACH_FLAWLESS");
                    if (me.baseHP <= 20) Unlock("ACH_CLUTCH");
                    if (fired == 0) Unlock("ACH_PACIFIST");
                    if (g.players.Count >= 6) Unlock("ACH_WIN_6P");
                    if (Net.Online) Unlock("ACH_ONLINE_WIN");
                    AddToSet("ACH_ALL_RACES_WON", me.race.id);
                }
                else if (me.dead && me.betOn == g.winner.name) Unlock("ACH_ORACLE");
            }
        }

        // ---------- 알림 (화면 위에서 내려옴) ----------
        class Pop { public AchDef d; public string reward; public float y = -1f, life; }
        readonly List<Pop> queue = new List<Pop>();
        Pop cur;
        public bool listOpen;
        Vector2 scroll;

        void Show(AchDef d, string reward = null)
        {
            queue.Add(new Pop { d = d, reward = reward });
            Snd.Collect();
        }

        void LateUpdate()
        {
            if (cur == null && queue.Count > 0)
            {
                cur = queue[0]; queue.RemoveAt(0); cur.life = 3.6f;
                var c = cur;
                Tw.Float(-1f, 0f, 0.45f, v => c.y = v);
            }
            if (cur != null)
            {
                cur.life -= Time.unscaledDeltaTime;
                if (cur.life <= 0f)
                {
                    var c = cur; cur = null;
                    Tw.Float(0f, -1.2f, 0.3f, v => c.y = v, false);
                    fading = c; fadeT = 0.3f;
                }
            }
            if (fading != null) { fadeT -= Time.unscaledDeltaTime; if (fadeT <= 0f) fading = null; }
        }
        Pop fading; float fadeT;

        void OnGUI()
        {
            var g = Game.I;
            if (g == null || g.UiLabel == null || Game.HideAllUI) return;
            GUI.depth = -10;
            float sc = g.UiScale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
            float VW = Screen.width / sc, VH = Screen.height / sc;

            DrawPop(cur, VW); DrawPop(fading, VW);

            // 홈 화면 / 일시정지 메뉴 오른쪽 위: 업적 버튼
            if (g.HomeMenuVisible || g.PauseMenuVisible)
            {
                if (GUI.Button(new Rect(VW - 170, 16, 150, 44), L.T("업적 ") + UnlockedCount() + "/" + Defs.Length, g.UiBtn)) { Sfx.Tick(); listOpen = !listOpen; if (listOpen && Gfx.I != null) Gfx.I.open = false; }
            }
            else listOpen = false;
            if (listOpen) DrawList(g, VW, VH);
        }

        void DrawPop(Pop p, float VW)
        {
            if (p == null || p.y < -1.1f) return;
            var g = Game.I;
            float w = 380f, h = string.IsNullOrEmpty(p.reward) ? 74f : 96f;
            Rect r = new Rect(VW / 2 - w / 2, 14 + p.y * (h + 30), w, h);
            Game.UiBox(r);
            Game.UiFill(new Rect(r.x + 12, r.y + 12, 50, 50), Game.UiAccent, 25f);
            GUI.Label(new Rect(r.x + 12, r.y + 12, 50, 50), "<b>★</b>", new GUIStyle(g.UiBig) { alignment = TextAnchor.MiddleCenter, fontSize = 26 });
            GUI.Label(new Rect(r.x + 74, r.y + 10, w - 86, 26), "<color=#" + ColorUtility.ToHtmlStringRGB(Game.UiDim) + L.T(">업적 달성!</color>"), g.UiSmall);
            GUI.Label(new Rect(r.x + 74, r.y + 28, w - 86, 26), "<b>" + p.d.name + "</b>", g.UiBig);
            GUI.Label(new Rect(r.x + 74, r.y + 52, w - 86, 20), p.d.desc, g.UiSmall);
            if (!string.IsNullOrEmpty(p.reward)) GUI.Label(new Rect(r.x + 74, r.y + 72, w - 86, 20), L.T("<color=#fff38a>보상: ") + p.reward + "</color>", g.UiSmall);
        }

        void DrawList(Game g, float VW, float VH)
        {
            float w = Mathf.Min(560f, VW - 40f), h = Mathf.Min(560f, VH - 100f);
            Rect r = new Rect(VW - w - 20, 70, w, h);
            Game.UiBox(r);
            GUI.Label(new Rect(r.x + 20, r.y + 12, w - 40, 30), L.T("<b>업적</b>  ") + UnlockedCount() + " / " + Defs.Length + (SteamHub.Ready ? L.T("  <color=#7dffa8>· 스팀 연결됨</color>") : ""), g.UiBig);
            GUILayout.BeginArea(new Rect(r.x + 16, r.y + 50, w - 32, h - 62));
            scroll = GUILayout.BeginScrollView(scroll);
            string grp = null;
            foreach (var d in Defs)
            {
                if (d.group != grp) { grp = d.group; GUILayout.Label("<color=#" + ColorUtility.ToHtmlStringRGB(Game.UiAccent) + "><b>" + grp + "</b></color>", g.UiLabel); }
                bool has = Has(d.id);
                string desc = d.hidden && !has ? L.T("??? (숨은 업적)") : d.desc;
                string prog = d.goal > 1 && !has ? "  (" + Prog(d.id) + "/" + d.goal + ")" : "";
                string mark = has ? "<color=#7dffa8>✔</color> " : "<color=#666080>○</color> ";
                GUILayout.Label(mark + (has ? "<b>" + d.name + "</b>" : d.name) + " — <color=#" + ColorUtility.ToHtmlStringRGB(Game.UiDim) + ">" + desc + prog + "</color>", g.UiSmall);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
