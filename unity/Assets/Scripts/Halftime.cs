using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 하프타임 미니게임 (유저 결정 2026-12-07) ----------
    // 전반(15분)이 끝나면 미사일 피해가 ×2 되기 직전에 다 같이 미니게임 한 판.
    // 흐름: 자동 텔레포트 → 설명 카드 → 모두 "준비 완료"(봇은 알아서, 30초 지나면 자동 시작) → 3초 카운트다운 → 경기 → 결과 → 원래 자리로
    // 하프타임 동안: 시간(gameT)이 멈춤 → 유성/시세 폭등/원석도 멈춤, 산소 안 닳음, 미사일 못 쏨, 탈것 못 탐
    // 게임 4가지 (랜덤 하나): 유성 받기(황무지 랜덤 지점) / 슬롯 대결(광산) / 얼음판 밀어내기(얼음 동굴 안) / 달리기 경주(마을 둘레)
    // 져도 잃는 건 없음 (가혹한 것 싫어함). 순위대로 코인, 1등은 미사일 1개 덤
    // 온라인: 방장이 다 정함. Luck 채널(H_LUCK/C_LUCK)에 "ht|…" 문자열로 보냄
    public static class HtCfg
    {
        public const float At = Cfg.Overheat1 - 0.5f; // 전반 끝 (끝나고 돌아오면 곧바로 15분 → 피해 ×2)
        // 유저(2026-12-11): 미니게임 횟수 늘리기 → 7분 / 15분(전반 끝) / 23분, 판이 더 길어지면 8분마다 한 번 더
        public static readonly float[] Times = { 420f, At, 1380f };
        public const float Every = 480f;
        // last = 마지막 미니게임이 열린 gameT (-1 = 아직). 그 다음에 열릴 때
        public static float NextAt(float last)
        {
            foreach (var t in Times) if (t > last + 1f) return t;
            float n = Times[Times.Length - 1];
            while (n <= last + 1f) n += Every;
            return n;
        }
        public const float ReadyMax = 30f;   // 한 명이 자리를 비워도 이 시간이 지나면 자동 시작
        public const float Countdown = 3f;
        public const float ResultT = 7f;     // 결과 창 보여 주는 시간
        public static readonly int[] Prize = { 3000, 1500, 800 }; // 1·2·3등 코인
        public const int PrizeRest = 400;    // 나머지 참가상
        public const int PrizeMissile = 1;   // 1등 덤: 보통 미사일

        // 유성 받기
        public const float MeteorDur = 45f, MeteorAreaR = 17.5f, MeteorFall = 1.5f, MeteorLife = 6f;
        public const float MeteorWallR = 20f; // 울타리 반지름 (유저 2026-12-12: 범위가 눈에 보이게, 밖으로는 안 떨어지게). 광석은 MeteorAreaR 안에만 떨어짐
        public const float MeteorEveryMin = 0.25f, MeteorEveryMax = 0.45f;
        public const float RockChance = 0.2f, RockStun = 1.2f, RockR = 2.4f, PickR = 1.8f;

        // 슬롯 대결
        public const int SlotRounds = 3;
        public const float SlotPull = 4f, SlotReveal = 2.8f;

        // 얼음판 밀어내기
        // 얼음판 = 동심원 고리 3개 (유저 제미나이 그림 2026-12-07). 바깥 고리부터 깨져서 떨어짐
        public const float IceDur = 80f;
        public static readonly float[] IceRingIn = { 0f, 9.8f, 17.8f }, IceRingOut = { 9f, 17f, 25f }; // 안/가운데/바깥 고리. 유저: 떨어지는 곳이 코앞이었음 → 지름 26m → 50m
        public const float IceDrop1 = 30f, IceDrop2 = 55f, IceWarn = 3f; // 바깥 고리가 깨지는 때, 가운데 고리가 깨지는 때, 미리 흔들리는 시간
        public const float IceLedgeR = 26.2f; // 구경석(눈 덮인 턱) 시작
        // 유저 피드백(2026-12-07): 너무 쉽게 끝남 → 목숨 2개 + 덜 미끄럽게 + 박치기 약하게 + 봇이 가장자리 조심
        // 유저(2026-12-08): 처음(PR #33)은 너무 셌고 PR #37은 부딪혀도 안 밀림 → 그 중간. 세게 맞으면 잠깐 휘청(IceStagger) 동안 버티기 힘듦
        public const float IceAccel = 16f, IceDrag = 0.72f, IceMax = 10.5f, IceDash = 10f, IceDashCd = 1.8f, IceBounce = 1.45f, IceStagger = 0.4f;
        public const int IceLives = 2;          // 두 번 떨어지면 탈락
        public const float IceSafe = 1.5f;      // 다시 올라온 뒤 잠깐 안 밀림

        // 달리기 경주
        // 맵 외우기 겸: 마을 건물 3곳 + 황무지 탐사지점 3곳을 번갈아 찍고 광장으로 (유저 요청 2026-12-07)
        public const float RaceDur = 150f, RaceCpR = 7f;
        public const int RaceTown = 3, RaceWaste = 3;
        public const float RaceBoost = 2.5f, RaceBoostCd = 6f; // 호버 위 달리기(Shift) = 부스트 2.5초, 끝나면 6초 쿨 (유저 요청 2026-12-07)
        public const float RaceHover = 1.45f; // 모두 똑같은 경주용 호버보드 (배터리 무한, 끝나면 사라짐). 내 탈것은 못 탐
        public const int RaceCps = RaceTown + RaceWaste + 1; // 마지막 = 광장 결승

        public static readonly string[] Games = { "meteor", "slot", "ice", "race", "crown", "paint", "redlight", "potato" }; // 뒤 4개 = HalftimeMore.cs (2026-12-11)
        public const bool TestKey = true; // 테스트용: 혼자 할 때 F8 = 지금 바로 하프타임 (누를 때마다 다음 게임). 출시 전에 false

        public static string Name(string g)
        {
            switch (g) { case "meteor": return L.T("유성 받기"); case "slot": return L.T("슬롯 대결"); case "ice": return L.T("얼음판 밀어내기"); case "race": return L.T("달리기 경주"); default: return HtCfg2.Name(g); }
        }
        public static string Place(string g)
        {
            switch (g) { case "meteor": return L.T("황무지 어딘가"); case "slot": return L.T("광산"); case "ice": return L.T("얼음 동굴 안 경기장"); case "race": return L.T("광장 출발 · 맵 곳곳"); default: return HtCfg2.Place(g); }
        }
        public static string[] Rules(string g)
        {
            switch (g)
            {
                case "meteor": return new[] { L.T("하늘에서 광석이 쏟아져요. 떨어진 광석 위로 지나가면 주워요"), L.T("노란 울타리 안에서만 움직여요. 광석도 전부 울타리 안에 떨어져요"), L.T("좋은 광석일수록 점수가 커요 (구리 1 ~ 다이아 10점)"), L.T("회색 돌덩이는 피하세요! 맞으면 잠깐 기절"), L.T("주운 광석은 그대로 내 가방에 들어가요"), (int)MeteorDur + L.T("초 동안 점수가 제일 높은 사람이 1등") };
                case "slot": return new[] { L.T("다 같이 동시에 슬롯을 ") + SlotRounds + L.T("번 돌려요"), Keys.Name("interact") + L.T(" 키로 레버를 당겨요 (안 당기면 알아서 돌아가요)"), L.T("3개 같으면 대박 30점+, 2개 같으면 10점+, 비싼 광석일수록 더 큼"), L.T("나온 광석은 보통 슬롯처럼 그대로 가방에! 합계 점수가 제일 높은 사람이 1등") };
                case "ice": return new[] { L.T("미끄러운 얼음판 위에서 서로 밀어 떨어뜨려요"), Keys.Name("run") + L.T(" 키로 몸통 박치기 (잠깐 쉬었다 다시 쓸 수 있음)"), L.T("얼음판은 고리 3개! ") + (int)IceDrop1 + L.T("초에 바깥 고리, ") + (int)IceDrop2 + L.T("초에 가운데 고리가 깨져서 떨어져요"), L.T("목숨 ") + IceLives + L.T("개! 떨어지면 한 번은 다시 올라와요. 마지막까지 남은 사람이 1등") };
                case "race": return new[] { L.T("광장에서 출발! 마을 건물과 황무지 탐사지점 ") + (RaceTown + RaceWaste) + L.T("곳을 번갈아 찍고 광장으로 돌아와요"), L.T("찍을 곳은 판마다 달라요. 다음 장소 이름이 화면 위에 나와요 (길을 알면 유리!)"), L.T("모두 똑같은 경주용 호버보드를 타요. ") + Keys.Name("run") + L.T(" 부스트는 ") + RaceBoost + L.T("초, 쓰고 나면 ") + RaceBoostCd + L.T("초 쉬어야 해요"), L.T("장소 앞 깃발 문을 지나면 찍혀요. 종족 능력은 써도 돼요. 먼저 광장에 돌아온 사람이 1등") };
                default: return HtCfg2.Rules(g);
            }
        }

        // 유성 받기 광석 점수
        public static int Pts(string k)
        {
            switch (k) { case "cu": return 1; case "ag": return 2; case "au": return 3; case "sap": return 5; case "eme": return 7; case "dia": return 10; default: return 0; }
        }
    }

    public partial class Miner
    {
        public Transform htHover; // 하프타임 경주용 호버보드 (있으면 속도 HtCfg.RaceHover)
        public float htBoostT, htBoostCd; // 호버 부스트 남은 시간 / 쿨
    }

    public partial class Game
    {
        // ===== 상태 =====
        public int htPhase;     // 0 없음, 1 설명/준비, 2 카운트다운, 3 경기, 4 결과
        public string htGame;
        float htLastAt = -1f;   // 마지막 미니게임이 열린 gameT (-1 = 아직, HtCfg.NextAt)
        bool htHalf;            // 이번 미니게임이 15분(전반 끝) 것인가 (글씨만 다름)
        readonly List<string> htPlayed = new List<string>(); // 이번 판에 한 게임 (다 돌 때까지 안 겹치게)
        float htT;              // 지금 단계 시작 후 시간
        int htMask, htReadyMask;
        const int HtMax = 8;
        readonly float[] htBotReady = new float[HtMax];
        readonly int[] htScore = new int[HtMax];
        readonly List<int> htRank = new List<int>();
        Vector3 htCenter;
        float htWallToastAt;
        // 원래 자리 (내가 움직이는 사람만)
        readonly Vector3[] htSavePos = new Vector3[HtMax];
        readonly Room[] htSaveRoom = new Room[HtMax];
        readonly float[] htSaveO2 = new float[HtMax];
        readonly bool[] htSaved = new bool[HtMax];
        // 얼음판
        Room iceRoom; readonly Transform[] iceRings = new Transform[3]; readonly List<Renderer> iceCrackR = new List<Renderer>();
        readonly Vector2[] htVel = new Vector2[HtMax];
        readonly float[] htFall = new float[HtMax], htDashCd = new float[HtMax], htStag = new float[HtMax];
        readonly bool[] htOut = new bool[HtMax];
        readonly int[] htLives = new int[HtMax];
        readonly float[] htSafe = new float[HtMax];
        readonly Vector3[] htPrev = new Vector3[HtMax];
        readonly Vector2[] htRemoteVel = new Vector2[HtMax];
        readonly List<int> htOutOrder = new List<int>();
        // 달리기
        readonly int[] htCp = new int[HtMax];
        readonly List<int> htFinish = new List<int>();
        Vector3[] raceCps; string[] raceNames; Transform raceGroup; float raceA0; string raceOrder = "";
        readonly List<Renderer> raceGateRends = new List<Renderer>();
        // 슬롯 대결
        int htRound; float htRoundT, htRevealAt = -99f; bool htPulled; string htSlotWinMsg;
        readonly string[][] htReels = new string[HtMax][];
        readonly int[] htRoundPts = new int[HtMax];
        // 유성 받기
        class HtDrop { public int id; public string k; public Vector3 p; public float t; public Transform tr, shadow; public bool rock, landed; public float reqAt = -9f; }
        readonly List<HtDrop> htDrops = new List<HtDrop>();
        int htDropSeq; float htDropAt;
        readonly float[] htBotThink = new float[HtMax];
        readonly Vector3[] htBotGoal = new Vector3[HtMax];
        readonly float[] htBotRunT = new float[HtMax];

        int Slot(Miner p) { return players.IndexOf(p); }
        bool HtIn(int s) { return s >= 0 && s < HtMax && ((htMask >> s) & 1) != 0; }
        bool HtIn(Miner p) { return htPhase > 0 && HtIn(Slot(p)); }
        bool HtReady(int s) { return ((htReadyMask >> s) & 1) != 0; }
        int HtCount() { int n = 0; for (int i = 0; i < players.Count; i++) if (HtIn(i)) n++; return n; }

        // 커서: 설명/결과 창, 슬롯 대결 중엔 마우스가 풀림 (GameControls.WantMouseLook)
        public bool HtCursorFree { get { return htPhase == 1 || htPhase == 4 || (htPhase == 3 && htGame == "slot"); } }

        // 이 사람이 지금 못 움직이나 (Step 의 canMove)
        bool HtFrozen(Miner p)
        {
            if (!HtIn(p)) return false;
            if (htPhase != 3) return true;
            int s = Slot(p);
            return htGame == "slot" || (htGame == "ice" && htOut[s]) || HtMoreFrozen(s);
        }

        void HtBegin()
        {
            htPhase = 0; htLastAt = -1f; htPlayed.Clear(); htGame = null; htMask = 0; htReadyMask = 0;
            HtClearDrops(); HtMoreClear();
            if (raceGroup != null) { Destroy(raceGroup.gameObject); raceGroup = null; }
        }

        // ===== 시작 (방장/혼자) =====
        int htTestIdx;
        void HtTryStart()
        {
            string force = null;
            if (HtCfg.TestKey && !Net.Online && htPhase == 0 && !gameOver && Input.GetKeyDown(KeyCode.F8)) { force = HtCfg.Games[htTestIdx++ % HtCfg.Games.Length]; }
            if (htPhase != 0 || Net.IsClientOnly || gameOver || KillCamOn || (!Rules.Minigames && force == null) || (gameT < HtCfg.NextAt(htLastAt) && force == null)) return;
            var alive = Alive();
            if (alive.Count < 2) { htLastAt = gameT; return; }
            string g = force ?? HtPickGame();
            int mask = 0;
            for (int i = 0; i < players.Count && i < HtMax; i++) if (!players[i].dead) mask |= 1 << i;
            Vector3 c = g == "meteor" || g == "redlight" ? HtMeteorSpot() : Vector3.zero;
            float a = U.R(0f, Mathf.PI * 2f);
            string order = g == "race" ? HtPickRaceOrder() : "";
            HtStart(g, mask, c.x, c.z, a, order);
            LuckSend("ht|start|" + g + "|" + mask + "|" + F(c.x) + "|" + F(c.z) + "|" + F(a) + "|" + order);
        }

        // 이번 판에 아직 안 한 게임 중 랜덤 (다 했으면 처음부터 다시)
        string HtPickGame()
        {
            var left = new List<string>();
            foreach (var g in HtCfg.Games) if (!htPlayed.Contains(g)) left.Add(g);
            if (left.Count == 0) { htPlayed.Clear(); left.AddRange(HtCfg.Games); }
            return left[Random.Range(0, left.Count)];
        }

        // 황무지 랜덤 지점. 후보 여러 곳 중 땅이 제일 평평한 곳 (언덕에 가려 울타리가 안 보이는 일 줄이기, 2026-12-12)
        Vector3 HtMeteorSpot()
        {
            Vector3 best = new Vector3(0f, 0f, Cfg.VillageR + 60f); float bestBump = float.MaxValue; int found = 0;
            for (int tries = 0; tries < 60 && found < 8; tries++)
            {
                float a = U.R(0f, Mathf.PI * 2f), d = U.R(Cfg.VillageR + 35f, Cfg.WorldR - 35f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                bool ok = true;
                foreach (var sp in spots) if (new Vector2(sp.x - x, sp.z - z).magnitude < 32f) ok = false;
                if (!ok) continue;
                found++;
                float h0 = U.H(x, z), bump = 0f;
                for (int k = 0; k < 12; k++)
                {
                    float b = k / 12f * Mathf.PI * 2f;
                    bump += Mathf.Abs(U.H(x + Mathf.Cos(b) * HtCfg.MeteorWallR, z + Mathf.Sin(b) * HtCfg.MeteorWallR) - h0);
                    bump += Mathf.Abs(U.H(x + Mathf.Cos(b) * HtCfg.MeteorWallR * 0.5f, z + Mathf.Sin(b) * HtCfg.MeteorWallR * 0.5f) - h0);
                }
                if (bump < bestBump) { bestBump = bump; best = new Vector3(x, 0f, z); }
            }
            return best;
        }

        // 유성 받기 울타리: 땅에 빛나는 노란 선 + 말뚝 + 줄 (htMore 묶음에 넣어서 끝나면 HtMoreClear 가 지움)
        Vector3 FenceAt(int i, int n, float r, float up) { float a = i / (float)n * Mathf.PI * 2f; return U.OnGround(htCenter.x + Mathf.Sin(a) * r, htCenter.z + Mathf.Cos(a) * r, up); }

        void BuildMeteorFence()
        {
            if (htMore != null) Destroy(htMore.gameObject);
            htMore = NewGroup("Ht_MeteorFence");
            float R = HtCfg.MeteorWallR;
            const int N = 64, PostEvery = 4;
            Color line = DB.Hex(0xffd23c), dark = DB.Hex(0x2a2a3a), post = DB.Hex(0xe8ecf5), lamp = DB.Hex(0xff9a2a);
            for (int i = 0; i < N; i++)
            {
                // 땅 위 빛나는 선 (조각조각, 땅을 따라감)
                Vector3 a = FenceAt(i, N, R, 0.06f), b = FenceAt(i + 1, N, R, 0.06f);
                var g = Toon.Prim(PrimitiveType.Cube, htMore, (a + b) * 0.5f, new Vector3(0.6f, 0.1f, (b - a).magnitude + 0.15f), line, 0f, line * 0.6f);
                g.transform.rotation = Quaternion.LookRotation(b - a);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (i % PostEvery != 0) continue;
                // 말뚝 + 꼭대기 불빛
                Toon.Prim(PrimitiveType.Cylinder, htMore, FenceAt(i, N, R, 0.8f), new Vector3(0.28f, 0.8f, 0.28f), post, 0.03f);
                var l = Toon.Prim(PrimitiveType.Sphere, htMore, FenceAt(i, N, R, 1.75f), Vector3.one * 0.42f, lamp, 0.02f, lamp);
                l.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // 말뚝 사이 줄 (노랑/검정 줄무늬)
                for (int k = 0; k < PostEvery; k++)
                {
                    Vector3 c = FenceAt(i + k, N, R, 1.1f), e = FenceAt(i + k + 1, N, R, 1.1f);
                    Color col = k % 2 == 0 ? line : dark;
                    var r = Toon.Prim(PrimitiveType.Cube, htMore, (c + e) * 0.5f, new Vector3(0.12f, 0.12f, (e - c).magnitude + 0.05f), col, 0f, k % 2 == 0 ? (Color?)(line * 0.4f) : null);
                    r.transform.rotation = Quaternion.LookRotation(e - c);
                    r.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            // 가운데 바닥 표시 (은은한 원)
            var mid = Toon.Prim(PrimitiveType.Cylinder, htMore, U.OnGround(htCenter.x, htCenter.z, 0.03f), new Vector3(3f, 0.02f, 3f), line, 0f, line * 0.3f);
            mid.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 모두: 하프타임 시작
        void HtStart(string g, int mask, float cx, float cz, float a, string order = "")
        {
            bool half = htHalf = Mathf.Abs(gameT - HtCfg.At) < 2f; // 15분 = 전반 끝
            htLastAt = gameT; if (!htPlayed.Contains(g)) htPlayed.Add(g);
            htGame = g; htMask = mask; htPhase = 1; htT = 0f; htReadyMask = 0;
            htRank.Clear(); htOutOrder.Clear(); htFinish.Clear(); HtClearDrops();
            for (int i = 0; i < HtMax; i++)
            {
                htLives[i] = HtCfg.IceLives; htSafe[i] = 0f;
                htScore[i] = 0; htOut[i] = false; htFall[i] = 0f; htVel[i] = Vector2.zero; htDashCd[i] = 0f; htStag[i] = 0f; htCp[i] = 0;
                htReels[i] = null; htRoundPts[i] = 0; htSaved[i] = false; htBotReady[i] = U.R(1.5f, 4.5f); htBotThink[i] = 0f;
            }
            htRound = 0; htRoundT = 0f; htRevealAt = -99f; htPulled = false; htDropSeq = 0; htDropAt = 0f;
            htCenter = U.OnGround(cx, cz);
            raceA0 = a; raceOrder = order ?? "";
            ClosePanel(true); bagOpen = false; bigMap = false;
            // 꾸밈(코스/호버/고리)에서 문제가 나도 텔레포트는 꼭 되게 따로 감쌈 (유저: 광산 안에서 경주가 시작돼 못 나옴)
            try { if (g == "race") BuildRaceCourse(); } catch (System.Exception e) { Debug.LogException(e); }
            try { if (g == "race") foreach (var p in players) if (HtIn(Slot(p)) && !p.dead) HtGiveHover(p); } catch (System.Exception e) { Debug.LogException(e); } // 모두 같은 호버 (화면에 보이는 건 모든 컴퓨터가 각자 붙임)
            try { if (HtIsMore(g)) HtMoreStart(g); else HtMoreClear(); } catch (System.Exception e) { Debug.LogException(e); }
            try { if (g == "meteor") BuildMeteorFence(); } catch (System.Exception e) { Debug.LogException(e); }
            for (int i = 0; i < 3; i++) if (iceRings[i] != null) { iceRings[i].gameObject.SetActive(true); iceRings[i].localPosition = Vector3.zero; iceRings[i].localRotation = Quaternion.identity; }
            for (int s = 0; s < players.Count; s++)
            {
                var p = players[s];
                if (!HtIn(s) || p.remote) continue; // 내가 움직이는 사람만 옮김 (다른 사람은 그 컴퓨터가)
                if (p.riding) Dismount(p); // 탈것은 원래 자리에 두고 감
                htSavePos[s] = p.pos; htSaveRoom[s] = p.room; htSaveO2[s] = p.o2; htSaved[s] = true;
                p.drilling = false; p.stun = 0f; p.ai = null;
                try { HtPlace(p, s); } catch (System.Exception e) { Debug.LogException(e); p.room = null; p.pos = U.OnGround(0f, 8f); }
            }
            fadeText = (half ? L.T("전반전 끝! 하프타임 미니게임\n") : L.T("미니게임 시간!\n")) + HtCfg.Name(g); fadeT = 1.4f;
            Toast((half ? L.T("전반전 끝! 하프타임: ") : L.T("미니게임 시간: ")) + HtCfg.Name(g) + " (" + HtCfg.Place(g) + ")", 2);
            Sfx.Win(); Snd.Siren(0.5f);
            if (!HtIn(me)) Toast(L.T("탈락해서 이번 미니게임은 구경만 해요"), 0);
        }

        // 미니게임 장소로 텔레포트
        void HtPlace(Miner p, int s)
        {
            int k = 0, n = 0;
            for (int i = 0; i < players.Count; i++) if (HtIn(i)) { if (i < s) k++; n++; }
            float ang = (k + 0.5f) / Mathf.Max(1, n) * Mathf.PI * 2f, cy = 0f;
            switch (htGame)
            {
                case "meteor":
                    p.room = null;
                    p.pos = U.OnGround(htCenter.x + Mathf.Sin(ang) * 8f, htCenter.z + Mathf.Cos(ang) * 8f);
                    p.yaw = Mathf.Atan2(-Mathf.Sin(ang), -Mathf.Cos(ang)) * Mathf.Rad2Deg; cy = ang;
                    break;
                case "slot":
                    {
                        var R = rooms[0];
                        p.room = R;
                        p.pos = R.c + new Vector3((k - (n - 1) / 2f) * 3.2f, 0f, -1.5f);
                        p.yaw = 0f; cy = Mathf.PI;
                        break;
                    }
                case "ice":
                    p.room = iceRoom;
                    p.pos = iceRoom.c + new Vector3(Mathf.Sin(ang) * 12f, 0f, Mathf.Cos(ang) * 12f); // 가장자리에서 13m 떨어진 곳에서 시작
                    p.yaw = Mathf.Atan2(-Mathf.Sin(ang), -Mathf.Cos(ang)) * Mathf.Rad2Deg; cy = ang;
                    htPrev[s] = p.pos; htRemoteVel[s] = Vector2.zero;
                    break;
                case "crown": case "potato": case "paint": case "redlight": HtMorePlace(p, s, k, n, ang, ref cy); break;
                default:
                    {
                        p.room = null;
                        // 광장 둘레에 둥글게 서서 첫 장소 쪽을 봄
                        Vector3 q = new Vector3(Mathf.Sin(ang) * 6.5f, 0f, Mathf.Cos(ang) * 6.5f);
                        p.pos = U.OnGround(q.x, q.z);
                        Vector3 fw = raceCps != null && raceCps.Length > 0 ? raceCps[0] - p.pos : -q;
                        fw.y = 0f; fw = fw.sqrMagnitude > 0.01f ? fw.normalized : Vector3.forward;
                        p.yaw = Mathf.Atan2(fw.x, fw.z) * Mathf.Rad2Deg; cy = Mathf.Atan2(-fw.x, -fw.z);
                        break;
                    }
            }
            p.vy = 0f; p.onGround = true; p.moving = 0f;
            if (p == me) { camYaw = cy; camPitch = Mathf.Max(camPitch, 0.38f); snapCam = true; }
        }

        // ===== 매 프레임 (Step 에서) =====
        void UpdateHalftime(float dt)
        {
            HtTryStart();
            if (htPhase == 0) return;
            if (gameOver) { HtClearDrops(); HtMoreClear(); foreach (var p in players) HtTakeHover(p); htPhase = 0; return; }
            if (htPhase <= 3) HtFixPlaces(); // 하프타임 중 판이 끝남
            htT += dt;
            if (htPhase == 1)
            {
                if (HtIn(me) && !HtReady(Slot(me)) && Keys.Down("interact")) HtReadyMe();
                if (!Net.IsClientOnly)
                {
                    for (int s = 0; s < players.Count; s++)
                        if (HtIn(s) && players[s].isBot && !HtReady(s) && htT >= htBotReady[s]) HtSetReady(s);
                    for (int s = 0; s < players.Count; s++) if (HtIn(s) && players[s].dead && !HtReady(s)) HtSetReady(s); // 그 사이 탈락한 사람
                    if ((htReadyMask & htMask) == htMask || htT >= HtCfg.ReadyMax) { HtGo(); LuckSend("ht|go"); }
                }
                else if (htT > HtCfg.ReadyMax + 15f) HtGo(); // 방장 소식이 없으면 그냥 진행
            }
            else if (htPhase == 2)
            {
                int before = Mathf.CeilToInt(HtCfg.Countdown - (htT - dt)), now = Mathf.CeilToInt(HtCfg.Countdown - htT);
                if (now != before && now > 0) Snd.Tone(660f, 0.12f, 1, 0.5f);
                if (htT >= HtCfg.Countdown) { htPhase = 3; htT = 0f; Snd.Tone(990f, 0.3f, 1, 0.6f); Sfx.Win(); HtPlayBegin(); }
            }
            else if (htPhase == 3)
            {
                switch (htGame)
                {
                    case "meteor": UpdateHtMeteor(dt); break;
                    case "slot": UpdateHtSlot(dt); break;
                    case "ice": UpdateHtIce(dt); break;
                    case "race": UpdateHtRace(dt); break;
                    default: UpdateHtMore(dt); break;
                }
                // 방장 소식이 끊겨도 끝나게
                if (Net.IsClientOnly && htT > HtLimit() + 25f) HtShowResult(new List<int>());
            }
            else if (htPhase == 4)
            {
                if (htT >= HtCfg.ResultT) HtReturn();
            }
        }

        // 미니게임 장소가 아닌 곳(건물 안 등)에 있으면 다시 데려옴 (내가 움직이는 사람만)
        void HtFixPlaces()
        {
            for (int s = 0; s < players.Count; s++)
            {
                var p = players[s];
                if (!HtIn(s) || p.remote || p.dead) continue;
                bool wrong;
                switch (htGame)
                {
                    case "slot": wrong = p.room != rooms[0]; break;
                    case "ice": wrong = p.room != iceRoom; break;
                    default: wrong = HtIsMore(htGame) ? HtMoreWrongPlace(p) : p.room != null; break;
                }
                if (!wrong) continue;
                if (!htSaved[s]) { htSavePos[s] = p.pos; htSaveRoom[s] = p.room; htSaveO2[s] = p.o2; htSaved[s] = true; }
                p.ai = null;
                HtPlace(p, s);
                if (htGame == "ice" && htOut[s]) HtToLedge(p, s);
            }
        }

        float HtLimit()
        {
            switch (htGame) { case "meteor": return HtCfg.MeteorDur; case "slot": return HtCfg.SlotRounds * (HtCfg.SlotPull + HtCfg.SlotReveal); case "ice": return HtCfg.IceDur; case "race": return HtCfg.RaceDur; default: return HtMoreLimit(); }
        }

        void HtReadyMe()
        {
            int s = Slot(me);
            if (htPhase != 1 || HtReady(s)) return;
            Sfx.Tick();
            if (Net.IsClientOnly) { htReadyMask |= 1 << s; Net.I.SendLuckReq("ht|rdy"); }
            else HtSetReady(s);
        }

        void HtSetReady(int s)
        {
            if (HtReady(s)) return;
            htReadyMask |= 1 << s;
            LuckSend("ht|rm|" + htReadyMask);
        }

        void HtGo()
        {
            if (htPhase != 1) return;
            htPhase = 2; htT = 0f;
        }

        void HtPlayBegin()
        {
            if (htGame == "slot") { htRound = 0; htRoundT = 0f; htPulled = false; Toast(Keys.Name("interact") + L.T(" 키로 레버 당기기!"), 2); }
            if (htGame == "ice") Toast(Keys.Name("run") + L.T(" 키로 몸통 박치기!"), 2);
            if (htGame == "race") Toast(L.T("출발! 첫 장소: ") + (raceNames != null ? raceNames[0] : ""), 2);
            if (htGame == "meteor") Toast(L.T("광석을 주워요! 회색 돌덩이는 피하기"), 2);
            if (HtIsMore(htGame)) HtMoreBegin();
        }

        // 방장/혼자: 순위가 정해짐
        void HtEnd(List<int> rank)
        {
            if (htPhase != 3) return;
            var sc = new List<string>();
            for (int i = 0; i < HtMax; i++) sc.Add(htScore[i].ToString());
            LuckSend("ht|end|" + string.Join(",", rank.ConvertAll(x => x.ToString()).ToArray()) + "|" + string.Join(",", sc.ToArray()));
            HtShowResult(rank);
        }

        // 모두: 결과 + 상품 (상품은 그 사람을 움직이는 컴퓨터가 넣음)
        void HtShowResult(List<int> rank)
        {
            if (htPhase == 4) return;
            htPhase = 4; htT = 0f;
            htRank.Clear(); htRank.AddRange(rank);
            HtClearDrops();
            for (int place = 0; place < htRank.Count; place++)
            {
                int s = htRank[place];
                if (s < 0 || s >= players.Count) continue;
                var p = players[s];
                int coins = HtPrize(place);
                if (LuckOwns(p))
                {
                    p.coins += coins; p.roundEarn += coins;
                    if (place == 0) p.missiles += HtCfg.PrizeMissile;
                }
                if (p == me)
                {
                    if (place == 0) { Sfx.Win(); Snd.Fanfare(); Toast(L.T("미니게임 1등! +") + coins + L.T(" 코인 + 미사일 ") + HtCfg.PrizeMissile + L.T("개"), 2); }
                    else { Sfx.Coin(); Toast(L.T("미니게임 ") + (place + 1) + L.T("등! +") + coins + L.T(" 코인"), 2); }
                }
            }
            if (htRank.Count > 0 && htRank[0] < players.Count && players[htRank[0]] != me) Toast(players[htRank[0]].name + L.T(" 미니게임 1등!"), 1);
            foreach (var p in players) if (HtIn(p) && !p.remote)
                    for (int i = 0; i < 24; i++) if (htRank.Count > 0 && Slot(p) == htRank[0]) fx.Puff(p.pos + Vector3.up, U.Pick(new[] { DB.Hex(0xffd23c), DB.Hex(0xfff2a0) }), U.R(0.3f, 0.7f), U.R(0.8f, 1.4f), new Vector3(U.R(-5, 5), U.R(4, 10), U.R(-5, 5)), 1.3f);
        }

        static int HtPrize(int place) { return place < HtCfg.Prize.Length ? HtCfg.Prize[place] : HtCfg.PrizeRest; }

        // 모두: 원래 자리로 (내가 움직이는 사람만)
        void HtReturn()
        {
            for (int s = 0; s < players.Count; s++)
            {
                var p = players[s];
                if (!htSaved[s] || p.remote) continue;
                htSaved[s] = false;
                if (p.dead) continue;
                p.room = htSaveRoom[s]; p.pos = htSavePos[s]; p.o2 = htSaveO2[s];
                p.vy = 0f; p.onGround = true; p.stun = 0f; p.ai = null; p.moving = 0f;
                if (p == me) snapCam = true;
            }
            htPhase = 0; htMask = 0;
            foreach (var p in players) HtTakeHover(p);
            if (raceGroup != null) { Destroy(raceGroup.gameObject); raceGroup = null; }
            raceGateRends.Clear();
            HtMoreClear();
            fadeText = htHalf ? L.T("후반전 시작!") : L.T("다시 채굴 시작!"); fadeT = 1f; // 곧바로 15분 → "미사일 피해 ×2" 알림 (Game.Step)
        }

        void HtGiveHover(Miner p)
        {
            if (p.htHover != null || p.tr == null) return;
            var t = new GameObject("race_hover").transform;
            t.SetParent(p.tr, false);
            RideShape(p.look != null ? p.look.ride : null, p.race.col, t);
            p.htHover = t; p.htBoostT = 0f; p.htBoostCd = 0f;
            if (p.vis != null && p.vis.root != null) p.vis.root.localPosition = new Vector3(0, RideLift(p, "hover"), 0);
        }

        // MovePlayer 에서: 경주용 호버 위에선 달리기 = 부스트 (쿨 있음)
        bool HtHoverRun(Miner p, bool run, float dt)
        {
            if (p.htBoostT > 0f)
            {
                p.htBoostT -= dt;
                if (p.htBoostT <= 0f) { p.htBoostT = 0f; p.htBoostCd = HtCfg.RaceBoostCd; }
                if (U.Chance(dt * 20f)) fx.Puff(p.pos + Vector3.up * 0.3f, DB.Hex(0x6fd6ff), U.R(0.2f, 0.4f), 0.4f, Vector3.up, 0.6f);
                return true;
            }
            if (p.htBoostCd > 0f) { p.htBoostCd = Mathf.Max(0f, p.htBoostCd - dt); return false; }
            if (run && htPhase == 3)
            {
                p.htBoostT = HtCfg.RaceBoost;
                if (p == me) Snd.Whoosh(0.6f);
                return true;
            }
            return false;
        }

        void HtTakeHover(Miner p)
        {
            if (p.htHover == null) return;
            Destroy(p.htHover.gameObject); p.htHover = null;
            if (p.vis != null && p.vis.root != null && !p.riding) p.vis.root.localPosition = Vector3.zero;
        }

        // ===== 내 이동 (Step 에서): 얼음판 경기 중이면 여기서 움직이고 true =====
        bool HtMove(Miner p, float dx, float dz, bool run, float dt)
        {
            if (htPhase == 3 && HtIn(p) && HtMoreMove(p, dx, dz, run, dt)) return true;
            if (htPhase != 3 || htGame != "ice" || !HtIn(p) || htOut[Slot(p)]) return false;
            HtIceMove(p, dx, dz, Keys.Down("run") && p.stun <= 0f, dt);
            return true;
        }

        // ===== 봇 (Step 에서): 하프타임이면 여기서 처리하고 true =====
        bool HtBot(Miner p, float dt)
        {
            if (!HtIn(p)) return false;
            int s = Slot(p);
            if (htPhase != 3 || p.stun > 0f) { if (!(htGame == "ice" && htPhase == 3 && !htOut[s])) MovePlayer(p, 0f, 0f, false, false, dt); else HtIceMove(p, 0f, 0f, false, dt); return true; }
            switch (htGame)
            {
                case "meteor": HtBotMeteor(p, s, dt); break;
                case "ice": if (!htOut[s]) HtBotIce(p, s, dt); else MovePlayer(p, 0f, 0f, false, false, dt); break;
                case "race": HtBotRace(p, s, dt); break;
                case "crown": case "potato": case "paint": case "redlight": HtBotMore(p, s, dt); break;
                default: MovePlayer(p, 0f, 0f, false, false, dt); break;
            }
            return true;
        }

        // 봇이 목표 쪽으로 (건물/돌 피하기 포함)
        void HtBotGo(Miner p, Vector3 goal, bool run, float dt, float reach = 0.6f)
        {
            float dx = goal.x - p.pos.x, dz = goal.z - p.pos.z, d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d < reach) { MovePlayer(p, 0f, 0f, false, false, dt); return; }
            float mx = dx / d, mz = dz / d;
            if (p.room == null) BotSteer(p, ref mx, ref mz, d);
            MovePlayer(p, mx, mz, run, false, dt);
        }

        // 봇 달리기: 쉬움은 가끔, 보통은 자주, 어려움은 항상
        readonly bool[] htBotRun = new bool[HtMax];
        bool HtBotRuns(int s, float dt)
        {
            float share = BotLv == 0 ? 0.45f : BotLv == 1 ? 0.75f : 1f;
            htBotRunT[s] -= dt;
            if (htBotRunT[s] <= 0f) { htBotRunT[s] = U.R(1f, 3f); htBotRun[s] = U.Chance(share); }
            return htBotRun[s];
        }

        // ===================================================================
        // 1) 유성 받기 (황무지 랜덤 지점)
        // ===================================================================
        void UpdateHtMeteor(float dt)
        {
            if (!Net.IsClientOnly)
            {
                if (htT < HtCfg.MeteorDur - HtCfg.MeteorFall && htT >= htDropAt)
                {
                    htDropAt = htT + U.R(HtCfg.MeteorEveryMin, HtCfg.MeteorEveryMax) * (HtCount() <= 2 ? 1.3f : 1f);
                    bool rock = U.Chance(HtCfg.RockChance);
                    string k = rock ? "rock" : U.WPick(new Dictionary<string, float> { { "cu", 38 }, { "ag", 28 }, { "au", 18 }, { "sap", 9 }, { "eme", 5 }, { "dia", 2 } });
                    Vector2 r = Random.insideUnitCircle * HtCfg.MeteorAreaR;
                    var d = HtDropSpawn(++htDropSeq, k, htCenter.x + r.x, htCenter.z + r.y);
                    LuckSend("ht|drop|" + d.id + "|" + k + "|" + F(d.p.x) + "|" + F(d.p.z));
                }
                if (htT >= HtCfg.MeteorDur) { HtEnd(HtRankByScore()); return; }
            }
            // 떨어지는 중 / 땅에 있는 광석
            for (int i = htDrops.Count - 1; i >= 0; i--)
            {
                var d = htDrops[i];
                d.t += dt;
                float f = Mathf.Clamp01(d.t / HtCfg.MeteorFall);
                if (!d.landed)
                {
                    if (d.tr != null) d.tr.position = d.p + Vector3.up * (0.6f + (1f - f * f) * 38f);
                    if (d.shadow != null) { float s = Mathf.Lerp(0.6f, d.rock ? HtCfg.RockR * 2f : 1.6f, f); d.shadow.localScale = new Vector3(s, 0.02f, s); }
                    if (f >= 1f) HtDropLand(d);
                    continue;
                }
                if (d.tr != null) d.tr.position = d.p + Vector3.up * (0.7f + Mathf.Sin(T * 3f + d.id) * 0.15f);
                if (d.tr != null) d.tr.rotation = Quaternion.Euler(0f, T * 90f + d.id * 30f, 0f);
                if (d.t > HtCfg.MeteorFall + HtCfg.MeteorLife) { HtDropKill(d); continue; }
                // 줍기: 내가 움직이는 사람만 판단
                foreach (var p in players)
                {
                    if (p.remote || p.dead || !HtIn(p) || p.stun > 0f || (Net.IsClientOnly && T < d.reqAt + 0.4f)) continue; // 방장이 안 받아 줬으면 다시 요청
                    if (U.DistXZ(p.pos, d.p) > HtCfg.PickR) continue;
                    if (Net.IsClientOnly) { d.reqAt = T; Net.I.SendLuckReq("ht|pick|" + d.id); }
                    else { int s = Slot(p); HtGot(d.id, s); LuckSend("ht|got|" + d.id + "|" + s); }
                    break;
                }
            }
            // 구역 밖으로 못 나감
            foreach (var p in players)
            {
                if (p.remote || !HtIn(p)) continue;
                Vector3 off = p.pos - htCenter; off.y = 0f;
                float lim = HtCfg.MeteorWallR - 0.8f; // 울타리 바로 안쪽까지
                if (off.magnitude > lim)
                {
                    off = off.normalized * lim; p.pos = U.OnGround(htCenter.x + off.x, htCenter.z + off.z);
                    if (p == me && T > htWallToastAt) { htWallToastAt = T + 4f; Toast(L.T("울타리 밖으로는 못 나가요"), 1); }
                }
            }
        }

        HtDrop HtDropSpawn(int id, string k, float x, float z)
        {
            var d = new HtDrop { id = id, k = k, rock = k == "rock", p = U.OnGround(x, z) };
            if (d.rock)
            {
                var g = Toon.Prim(PrimitiveType.Sphere, world, d.p + Vector3.up * 38f, new Vector3(1.9f, 1.6f, 1.8f), DB.Hex(0x6a625c), 0.05f, DB.Hex(0x3a1a10));
                d.tr = g.transform;
            }
            else d.tr = OreModel(k, world, d.p + Vector3.up * 38f, 0.9f);
            var sh = Toon.Prim(PrimitiveType.Cylinder, world, d.p + Vector3.up * 0.06f, new Vector3(0.6f, 0.02f, 0.6f), d.rock ? DB.Hex(0xff4a3a) : DB.Hex(0xffe08a), 0f, d.rock ? DB.Hex(0x801010) : DB.Hex(0x806020));
            sh.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            d.shadow = sh.transform;
            htDrops.Add(d);
            return d;
        }

        void HtDropLand(HtDrop d)
        {
            d.landed = true;
            if (d.shadow != null) { Destroy(d.shadow.gameObject); d.shadow = null; }
            if (d.rock)
            {
                Boom(d.p + Vector3.up * 0.5f, 0.6f);
                Shockwave(d.p + Vector3.up * 0.2f, DB.Hex(0xc8b8a8), HtCfg.RockR * 1.6f, 0.45f);
                foreach (var p in players)
                {
                    if (p.remote || p.dead || !HtIn(p) || U.DistXZ(p.pos, d.p) > HtCfg.RockR) continue;
                    p.stun = Mathf.Max(p.stun, HtCfg.RockStun); p.luckStunUntil = gameT + HtCfg.RockStun;
                    if (p == me) { Sfx.Bad(); shake = Mathf.Max(shake, 0.5f); Toast(L.T("돌덩이에 맞았어요! 잠깐 기절"), 1); }
                }
                HtDropKill(d);
                return;
            }
            for (int i = 0; i < 8; i++) fx.Puff(d.p + Vector3.up * 0.4f, DB.Ore(d.k).col, U.R(0.2f, 0.5f), U.R(0.5f, 0.9f), new Vector3(U.R(-3, 3), U.R(2, 5), U.R(-3, 3)), 1f);
            if (U.DistXZ(me.pos, d.p) < 30f) Snd.Tone(500f + HtCfg.Pts(d.k) * 60f, 0.05f, 0, 0.25f);
        }

        void HtDropKill(HtDrop d)
        {
            if (d.tr != null) Destroy(d.tr.gameObject);
            if (d.shadow != null) Destroy(d.shadow.gameObject);
            htDrops.Remove(d);
        }

        void HtClearDrops()
        {
            foreach (var d in htDrops) { if (d.tr != null) Destroy(d.tr.gameObject); if (d.shadow != null) Destroy(d.shadow.gameObject); }
            htDrops.Clear();
        }

        // 모두: 누가 주웠음
        void HtGot(int id, int s)
        {
            var d = htDrops.Find(x => x.id == id);
            if (d == null || d.rock || s < 0 || s >= players.Count) return;
            var p = players[s];
            htScore[s] += HtCfg.Pts(d.k);
            HtDropKill(d);
            if (LuckOwns(p))
            {
                int got = p.AddOre(d.k, 1);
                if (got < 1) { int cash = Mathf.RoundToInt(market.m[d.k].price); p.coins += cash; p.roundEarn += cash; }
            }
            if (p == me) { Sfx.Pick(); Snd.Collect(); Toast("+" + HtCfg.Pts(d.k) + L.T("점 ") + DB.Ore(d.k).name); }
        }

        void HtBotMeteor(Miner p, int s, float dt)
        {
            htBotThink[s] -= dt;
            if (htBotThink[s] <= 0f)
            {
                htBotThink[s] = BotLv == 0 ? 0.7f : BotLv == 1 ? 0.45f : 0.25f;
                HtDrop best = null; float bv = -1f;
                foreach (var d in htDrops)
                {
                    if (d.rock) continue;
                    float dist = U.DistXZ(p.pos, d.p);
                    float v = (HtCfg.Pts(d.k) + 2f) / (dist + 4f) * (d.landed ? 1.2f : 1f);
                    if (v > bv) { bv = v; best = d; }
                }
                htBotGoal[s] = best != null ? best.p : htCenter;
                // 떨어지는 돌덩이 그림자 위면 비킴
                foreach (var d in htDrops)
                    if (d.rock && !d.landed && U.DistXZ(p.pos, d.p) < HtCfg.RockR + 0.8f && BotLv > 0)
                    {
                        Vector3 away = (p.pos - d.p); away.y = 0f;
                        htBotGoal[s] = p.pos + (away.sqrMagnitude < 0.01f ? Vector3.right : away.normalized) * 5f;
                    }
            }
            HtBotGo(p, htBotGoal[s], HtBotRuns(s, dt), dt, 0.3f);
        }

        List<int> HtRankByScore()
        {
            var l = new List<int>();
            for (int i = 0; i < players.Count; i++) if (HtIn(i)) l.Add(i);
            var tie = new Dictionary<int, float>();
            foreach (var i in l) tie[i] = U.R(0f, 0.5f); // 동점은 랜덤
            l.Sort((a, b) => (htScore[b] + tie[b]).CompareTo(htScore[a] + tie[a]));
            return l;
        }

        // ===================================================================
        // 2) 슬롯 대결 (광산)
        // ===================================================================
        void UpdateHtSlot(float dt)
        {
            htRoundT += dt;
            // 릴 멈추는 소리 + 내 결과 소리
            if (htRevealAt >= 0f)
                for (int i = 0; i < 3; i++)
                {
                    float at = 0.5f + i * 0.55f, now = T - htRevealAt;
                    if (now >= at && now - dt < at)
                    {
                        Snd.ReelStop(i);
                        var mr = HtIn(me) ? htReels[Slot(me)] : null;
                        if (i == 2 && mr != null) { string lb = SlotDuelLabel(mr); if (lb == L.T("대박!")) Snd.Jackpot(); else if (lb == L.T("2개 일치")) Snd.Pair(); }
                        if (i == 2 && htSlotWinMsg != null) { Toast(htSlotWinMsg); Sfx.Coin(); htSlotWinMsg = null; }
                    }
                }
            if (htRoundT < HtCfg.SlotPull && !htPulled && HtIn(me) && Keys.Down("interact")) { htPulled = true; Snd.Tone(300f, 0.15f, 3, 0.6f, -100f); Sfx.Tick(); }
            if (Net.IsClientOnly) return;
            if (htRound < HtCfg.SlotRounds && htRoundT >= HtCfg.SlotPull && htRevealAt < 0f)
            {
                // 모두 동시에 굴림 (완전 운: 강화·종족 영향 없음)
                var parts = new List<string>();
                for (int s = 0; s < players.Count; s++)
                {
                    if (!HtIn(s)) continue;
                    var res = new string[3];
                    for (int i = 0; i < 3; i++) res[i] = U.Pick(DB.SlotSyms);
                    parts.Add(s + ":" + string.Join(",", res));
                }
                string data = string.Join(";", parts.ToArray());
                HtSlotResult(htRound, data);
                LuckSend("ht|sr|" + htRound + "|" + data);
            }
            if (htRevealAt >= 0f && htRoundT >= HtCfg.SlotPull + HtCfg.SlotReveal)
            {
                htRound++; htRoundT = 0f; htRevealAt = -1f; htPulled = false;
                if (htRound >= HtCfg.SlotRounds) { HtEnd(HtRankByScore()); return; }
                LuckSend("ht|sn|" + htRound);
            }
        }

        // 모두: 이번 판 결과
        void HtSlotResult(int round, string data)
        {
            htRound = round; htRoundT = HtCfg.SlotPull; htRevealAt = T;
            foreach (var part in data.Split(';'))
            {
                var kv = part.Split(':');
                if (kv.Length < 2) continue;
                int s = PI(kv[0]);
                var res = kv[1].Split(',');
                if (s < 0 || s >= HtMax || res.Length < 3) continue;
                htReels[s] = res;
                htRoundPts[s] = SlotDuelPts(res);
                htScore[s] += htRoundPts[s];
                // 보통 슬롯처럼 나온 광석은 그대로 가방에 (유저 피드백 2026-12-07)
                if (s < players.Count && LuckOwns(players[s]))
                {
                    var pl = players[s];
                    int mx;
                    var parts = new List<string>();
                    foreach (var w in SlotPayout(res, out mx))
                    {
                        int got = pl.AddOre(w.Key, w.Value), rest = w.Value - got;
                        if (rest > 0) { int cash = Mathf.RoundToInt(rest * market.m[w.Key].price); pl.coins += cash; pl.roundEarn += cash; }
                        parts.Add(DB.Ore(w.Key).name + " " + w.Value);
                    }
                    if (pl == me) htSlotWinMsg = L.T("광석 받음: ") + string.Join(", ", parts.ToArray());
                }
            }
            Snd.Whoosh(0.4f);
        }

        // 3개 같으면 30+, 2개 같으면 10+, 다 다르면 제일 비싼 것 1~6점
        static int SlotDuelPts(string[] res)
        {
            int max; string best = null; int bi = -1;
            var cnt = new Dictionary<string, int>();
            foreach (var k in res) { int v; cnt.TryGetValue(k, out v); cnt[k] = v + 1; }
            max = 0;
            foreach (var kv in cnt) if (kv.Value > max || (kv.Value == max && System.Array.IndexOf(DB.SlotSyms, kv.Key) > bi)) { max = kv.Value; best = kv.Key; bi = System.Array.IndexOf(DB.SlotSyms, kv.Key); }
            if (max == 3) return 30 + bi * 5;
            if (max == 2) return 10 + bi * 2;
            int hi = 0; foreach (var k in res) hi = Mathf.Max(hi, System.Array.IndexOf(DB.SlotSyms, k));
            return hi + 1;
        }

        static string SlotDuelLabel(string[] res)
        {
            if (res == null) return "";
            if (res[0] == res[1] && res[1] == res[2]) return L.T("대박!");
            if (res[0] == res[1] || res[1] == res[2] || res[0] == res[2]) return L.T("2개 일치");
            return L.T("꽝");
        }

        // ===================================================================
        // 3) 얼음판 밀어내기 (얼음 동굴 안 경기장)
        // ===================================================================
        float HtIceR()
        {
            if (htPhase != 3 || htT < HtCfg.IceDrop1) return HtCfg.IceRingOut[2];
            return htT < HtCfg.IceDrop2 ? HtCfg.IceRingOut[1] : HtCfg.IceRingOut[0];
        }

        // 고리 깨지기 연출: 미리 흔들림 → 떨어짐 (모든 컴퓨터가 각자 시간으로)
        void HtIceRingFx(int ring, float dropAt, float dt)
        {
            var t = iceRings[ring];
            if (t == null || !t.gameObject.activeSelf) return;
            float k = htT - dropAt;
            if (k < -HtCfg.IceWarn) return;
            if (k - dt < -HtCfg.IceWarn) { Toast(ring == 2 ? L.T("바깥 얼음 고리가 깨지려 해요! 안쪽으로!") : L.T("가운데 고리도 깨져요! 한가운데로!"), 1); Snd.Tone(140f, 0.4f, 3, 0.5f, -40f); }
            if (k < 0f)
            {
                float j = 0.04f + (k + HtCfg.IceWarn) / HtCfg.IceWarn * 0.1f;
                t.localPosition = new Vector3(U.R(-j, j), 0f, U.R(-j, j));
                if (U.Chance(dt * 6f)) Snd.Tone(U.R(900f, 1400f), 0.03f, 3, 0.15f);
                return;
            }
            if (k - dt < 0f)
            {
                Snd.Crumble(0.8f); shake = Mathf.Max(shake, 0.5f);
                for (int i = 0; i < 30; i++)
                {
                    float a = U.R(0f, Mathf.PI * 2f), r = U.R(HtCfg.IceRingIn[ring], HtCfg.IceRingOut[ring]);
                    fx.Puff(iceRoom.c + new Vector3(Mathf.Sin(a) * r, 0.2f, Mathf.Cos(a) * r), DB.Hex(0xe6fbff), U.R(0.3f, 0.7f), U.R(0.6f, 1.2f), new Vector3(U.R(-2, 2), U.R(1, 4), U.R(-2, 2)), 1f);
                }
            }
            t.localPosition = new Vector3(0f, -0.5f * 22f * k * k, 0f);
            t.localRotation = Quaternion.Euler(k * 9f, 0f, k * 5f);
            if (k > 3f) t.gameObject.SetActive(false);
        }

        void UpdateHtIce(float dt)
        {
            HtIceRingFx(2, HtCfg.IceDrop1, dt);
            HtIceRingFx(1, HtCfg.IceDrop2, dt);
            for (int s = 0; s < players.Count && s < HtMax; s++) { htDashCd[s] = Mathf.Max(0f, htDashCd[s] - dt); htStag[s] = Mathf.Max(0f, htStag[s] - dt); htSafe[s] = Mathf.Max(0f, htSafe[s] - dt); }
            if (!Net.IsClientOnly)
            {
                for (int s = 0; s < players.Count; s++) if (HtIn(s) && players[s].dead && !htOut[s]) HtOutHost(s);
                if (htPhase == 3 && htT >= HtCfg.IceDur) HtIceFinish();
            }
            // 다른 컴퓨터가 움직이는 사람의 속도 추정 (지난 프레임과 비교)
            for (int s = 0; s < players.Count && s < HtMax; s++)
            {
                if (!players[s].remote) continue;
                Vector3 d = players[s].pos - htPrev[s];
                htRemoteVel[s] = d.sqrMagnitude > 25f ? Vector2.zero : new Vector2(d.x, d.z) / Mathf.Max(dt, 0.001f);
                htPrev[s] = players[s].pos;
            }
        }

        void HtIceMove(Miner p, float ix, float iz, bool dash, float dt)
        {
            int s = Slot(p);
            var R = iceRoom;
            Vector2 v = htVel[s];
            if (htFall[s] > 0f)
            {
                // 떨어지는 중
                htFall[s] += dt;
                p.vy -= 30f * dt;
                p.pos += new Vector3(v.x * 0.6f, p.vy, v.y * 0.6f) * dt;
                ClampRoom(R, ref p.pos, 0.7f);
                if (htFall[s] > 0.9f && !htOut[s])
                {
                    htLives[s]--;
                    if (htLives[s] > 0)
                    {
                        // 목숨이 남았으면 얼음판 가운데 쪽으로 다시 올라옴
                        float ra = U.R(0f, Mathf.PI * 2f), rr = U.R(0f, Mathf.Min(3f, HtIceR() * 0.5f));
                        p.pos = R.c + new Vector3(Mathf.Sin(ra) * rr, 0f, Mathf.Cos(ra) * rr);
                        p.vy = 0f; htVel[s] = Vector2.zero; htFall[s] = 0f; htSafe[s] = HtCfg.IceSafe;
                        for (int i = 0; i < 12; i++) fx.Puff(p.pos + Vector3.up, DB.Hex(0xbff6ff), U.R(0.3f, 0.6f), 0.7f, new Vector3(U.R(-2, 2), U.R(2, 5), U.R(-2, 2)), 1f);
                        if (p == me) { Toast(L.T("다시 올라왔어요! 목숨 ") + htLives[s] + L.T("개 남음"), 1); Snd.Tone(660f, 0.15f, 1, 0.5f, 300f); }
                        else Toast(p.name + L.T(" 떨어졌다가 다시 올라옴 (목숨 ") + htLives[s] + ")");
                        if (Net.IsClientOnly) Net.I.SendLuckReq("ht|life|" + htLives[s]);
                        else LuckSend("ht|lv|" + s + "|" + htLives[s]);
                        return;
                    }
                    htOut[s] = true;
                    HtToLedge(p, s);
                    if (Net.IsClientOnly) Net.I.SendLuckReq("ht|fall");
                    else HtOutHost(s);
                }
                return;
            }
            if (htPhase == 3)
            {
                v += new Vector2(ix, iz) * HtCfg.IceAccel * dt * (htStag[s] > 0f ? 0.25f : 1f); // 휘청이는 동안은 거의 못 버팀
                if (dash && htDashCd[s] <= 0f)
                {
                    Vector2 f = new Vector2(ix, iz);
                    if (f.sqrMagnitude < 0.01f) f = new Vector2(Mathf.Sin(p.yaw * Mathf.Deg2Rad), Mathf.Cos(p.yaw * Mathf.Deg2Rad));
                    v += f.normalized * HtCfg.IceDash;
                    htDashCd[s] = HtCfg.IceDashCd;
                    for (int i = 0; i < 8; i++) fx.Puff(p.pos + Vector3.up * 0.3f, DB.Hex(0xe6fbff), U.R(0.2f, 0.45f), 0.5f, new Vector3(-f.x * 3f + U.R(-1, 1), U.R(0.5f, 2f), -f.y * 3f + U.R(-1, 1)), 0.7f);
                    if (p == me || U.DistXZ(p.pos, me.pos) < 20f) Snd.Whoosh(p == me ? 0.6f : 0.25f);
                }
            }
            v *= Mathf.Exp(-HtCfg.IceDrag * dt);
            float mag = v.magnitude;
            if (mag > HtCfg.IceMax + HtCfg.IceDash) v = v / mag * (HtCfg.IceMax + HtCfg.IceDash);
            // 부딪히기: 서로 속도(밀어붙이는 방향 성분)를 주고받음 + 조금 더 튕김
            for (int q = 0; q < players.Count; q++)
            {
                if (q == s || !HtIn(q) || htOut[q] || htFall[q] > 0f || players[q].dead) continue;
                if (htSafe[s] > 0f || htSafe[q] > 0f) continue; // 막 올라온 사람은 잠깐 안 밀림
                var o = players[q];
                float dx = p.pos.x - o.pos.x, dz = p.pos.z - o.pos.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > 1.5f || d < 1e-4f) continue;
                Vector2 n = new Vector2(dx / d, dz / d);
                Vector2 ov = o.remote ? htRemoteVel[q] : htVel[q];
                if (ov.magnitude > 30f) ov = Vector2.zero; // 텔레포트 튐 방지
                float rel = Vector2.Dot(v - ov, n);
                if (rel < 0f)
                {
                    bool pushed = ov.magnitude > v.magnitude; // 상대가 더 빨리 달려들었으면 내가 밀린 쪽
                    v -= n * rel * HtCfg.IceBounce;
                    if (pushed && -rel > 5f) htStag[s] = HtCfg.IceStagger; // 세게 밀리면 잠깐 휘청
                    if ((p == me || o == me) && -rel > 4f) { Snd.Tone(180f, 0.08f, 3, 0.6f, -60f); shake = Mathf.Max(shake, 0.25f); }
                }
                p.pos.x += n.x * (1.5f - d) * 0.5f; p.pos.z += n.y * (1.5f - d) * 0.5f;
            }
            htVel[s] = v;
            p.pos.x += v.x * dt; p.pos.z += v.y * dt;
            ClampRoom(R, ref p.pos, 0.7f);
            p.pos.y = R.c.y; p.onGround = true; p.vy = 0f;
            if (v.sqrMagnitude > 0.5f) p.yaw = Mathf.LerpAngle(p.yaw, Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg, Mathf.Min(1f, dt * 8f));
            p.moving = Mathf.Clamp01(new Vector2(ix, iz).magnitude + v.magnitude / 10f);
            // 얼음판 밖이면 떨어짐
            if (htPhase == 3 && U.DistXZ(p.pos, R.c) > HtIceR() + 0.3f)
            {
                htFall[s] = 0.001f; p.vy = 0f;
                if (p == me) { Sfx.Bad(); Toast(L.T("으앗, 떨어졌어요!"), 1); }
            }
        }

        // 떨어진 사람은 가장자리 구경석으로
        void HtToLedge(Miner p, int s)
        {
            var R = iceRoom;
            float a = Mathf.Atan2(p.pos.x - R.c.x, p.pos.z - R.c.z);
            p.pos = R.c + new Vector3(Mathf.Sin(a) * (HtCfg.IceLedgeR + 2.3f), 0f, Mathf.Cos(a) * (HtCfg.IceLedgeR + 2.3f));
            ClampRoom(R, ref p.pos, 0.8f);
            p.vy = 0f; p.onGround = true; htVel[s] = Vector2.zero; htFall[s] = 0f;
            p.yaw = Mathf.Atan2(-Mathf.Sin(a), -Mathf.Cos(a)) * Mathf.Rad2Deg;
        }

        // 방장: 누가 떨어짐
        void HtOutHost(int s)
        {
            if (htOutOrder.Contains(s)) return;
            htOut[s] = true; htOutOrder.Add(s);
            LuckSend("ht|out|" + s);
            HtOutToast(s);
            int left = 0;
            for (int i = 0; i < players.Count; i++) if (HtIn(i) && !htOut[i]) left++;
            if (left <= 1) HtIceFinish();
        }

        void HtOutToast(int s)
        {
            if (s < 0 || s >= players.Count || players[s] == me) return;
            Toast(players[s].name + L.T(" 탈락! 얼음판 밖으로"), 0);
        }

        void HtIceFinish()
        {
            var alive = new List<int>();
            for (int i = 0; i < players.Count; i++) if (HtIn(i) && !htOut[i]) alive.Add(i);
            alive.Sort((a, b) => htLives[a] != htLives[b] ? htLives[b].CompareTo(htLives[a]) : U.DistXZ(players[a].pos, iceRoom.c).CompareTo(U.DistXZ(players[b].pos, iceRoom.c))); // 남은 사람: 목숨 많은 순, 같으면 가운데 가까운 순
            var rank = new List<int>(alive);
            for (int i = htOutOrder.Count - 1; i >= 0; i--) rank.Add(htOutOrder[i]); // 늦게 떨어진 사람이 위
            for (int i = 0; i < players.Count; i++) if (HtIn(i) && !rank.Contains(i)) rank.Add(i);
            // 점수 칸: 남은 시간 대신 순위 표시용
            for (int i = 0; i < rank.Count; i++) htScore[rank[i]] = rank.Count - i;
            HtEnd(rank);
        }

        void HtBotIce(Miner p, int s, float dt)
        {
            var R = iceRoom;
            float rad = HtIceR();
            Vector3 toC = R.c - p.pos; toC.y = 0f;
            float dc = toC.magnitude;
            // 가장 가까운 상대
            Miner tgt = null; float td = 1e9f;
            for (int q = 0; q < players.Count; q++)
            {
                if (q == s || !HtIn(q) || htOut[q] || htFall[q] > 0f || players[q].dead) continue;
                float d = U.DistXZ(p.pos, players[q].pos);
                if (d < td) { td = d; tgt = players[q]; }
            }
            Vector2 want = Vector2.zero;
            float edge = BotLv == 0 ? 2.2f : BotLv == 1 ? 3f : 3.6f;
            // 지금 미끄러지는 속도로 조금 뒤에 어디 있을지 보고 가장자리면 가운데로 (브레이크)
            Vector2 v = htVel[s];
            Vector3 future = p.pos + new Vector3(v.x, 0f, v.y) * (BotLv == 0 ? 0.45f : 0.7f);
            float fdc = U.DistXZ(future, R.c);
            if (dc > rad - edge || fdc > rad - edge * 0.6f)
            {
                Vector2 c2 = new Vector2(toC.x, toC.z).normalized;
                want = (c2 * 1.6f - (v.sqrMagnitude > 0.01f ? v.normalized : Vector2.zero)).normalized; // 가운데로 + 미끄러지는 쪽 반대로
            }
            else if (tgt != null)
            {
                Vector3 toT = tgt.pos - p.pos; toT.y = 0f;
                // 상대를 바깥쪽으로 밀도록 상대 뒤(가운데 쪽)에서 들이받기
                Vector3 behind = tgt.pos + (tgt.pos - R.c).normalized * -1.2f;
                Vector3 go = (td > 3f ? behind : tgt.pos) - p.pos; go.y = 0f;
                want = new Vector2(go.x, go.z).normalized;
                // 박치기: 상대가 나보다 바깥쪽에 있을 때만 (같이 떨어지지 않게)
                bool outward = U.DistXZ(tgt.pos, R.c) > dc;
                bool dashOk = outward && td < 3.4f && htDashCd[s] <= 0f && U.Chance(dt * (BotLv == 0 ? 0.8f : BotLv == 1 ? 1.8f : 3f));
                HtIceMove(p, want.x, want.y, dashOk, dt);
                return;
            }
            HtIceMove(p, want.x, want.y, false, dt);
        }

        // ===================================================================
        // 4) 달리기 경주 (마을 둘레)
        // ===================================================================
        // 찍을 수 있는 장소: 0~4 건물 문 앞, 5 통신탑, 6~11 탐사지점 6곳. 결승 = 광장
        void HtLandmark(int id, out string name, out Vector3 pos)
        {
            if (id < 5 && id < rooms.Count) { name = rooms[id].name; pos = rooms[id].door; return; }
            if (id == 5) { name = L.T("통신탑"); pos = new Vector3(-10f, 0f, -40f) + new Vector3(10f, 0f, 40f).normalized * 6f; return; }
            int k = id - 6;
            if (k >= 0 && k < spots.Count)
            {
                var sp = spots[k];
                Vector3 c = new Vector3(sp.x, 0f, sp.z);
                name = sp.name; pos = c - c.normalized * 9f; // 지점 한가운데는 돌/언덕이라 마을 쪽 앞에
                return;
            }
            name = L.T("광장"); pos = Vector3.zero;
        }

        // 방장: 이번 코스 (마을/황무지 번갈아). "3,8,1,10,…"
        string HtPickRaceOrder()
        {
            var town = new List<int> { 0, 1, 2, 3, 4, 5 };
            var waste = new List<int>();
            for (int i = 0; i < spots.Count; i++) waste.Add(6 + i);
            var o = new List<string>();
            for (int i = 0; i < Mathf.Max(HtCfg.RaceTown, HtCfg.RaceWaste); i++)
            {
                if (i < HtCfg.RaceTown && town.Count > 0) { int t = U.Pick(town); town.Remove(t); o.Add(t.ToString()); }
                if (i < HtCfg.RaceWaste && waste.Count > 0)
                {
                    // 바로 전 황무지 지점과 너무 멀지 않은 곳을 조금 더 자주 (맵 반대편만 왔다 갔다 하지 않게)
                    int w = U.Pick(waste); waste.Remove(w); o.Add(w.ToString());
                }
            }
            return string.Join(",", o.ToArray());
        }

        void BuildRaceCourse()
        {
            if (raceGroup != null) Destroy(raceGroup.gameObject);
            raceGateRends.Clear();
            raceGroup = NewGroup("HalftimeRace");
            var ids = new List<int>();
            foreach (var x in raceOrder.Split(',')) if (x.Length > 0) ids.Add(PI(x));
            while (ids.Count < HtCfg.RaceCps - 1) ids.Add(ids.Count % 2 == 0 ? ids.Count / 2 : 6 + ids.Count / 2); // 혹시 못 받았을 때
            ids.Add(-1); // 결승 = 광장
            int N = HtCfg.RaceCps;
            raceCps = new Vector3[N];
            raceNames = new string[N];
            for (int i = 0; i < N; i++)
            {
                string nm; Vector3 lp;
                HtLandmark(ids[i], out nm, out lp);
                raceNames[i] = nm;
                raceCps[i] = U.OnGround(lp.x, lp.z);
            }
            for (int i = 0; i < N; i++)
            {
                Vector3 prev = i == 0 ? Vector3.zero : raceCps[i - 1];
                Vector3 fw = raceCps[i] - prev; fw.y = 0f;
                if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward;
                fw.Normalize();
                // 깃발 문: 기둥 둘 + 위 현수막. 가는 방향을 바라보게
                var g = new GameObject("gate" + i).transform;
                g.SetParent(raceGroup, false);
                g.position = raceCps[i];
                g.rotation = Quaternion.LookRotation(fw);
                bool fin = i == N - 1;
                Color c = fin ? DB.Hex(0xffffff) : DB.Hex(0xffb84d);
                float w = HtCfg.RaceCpR;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Toon.Prim(PrimitiveType.Cylinder, g, new Vector3(sd * w, 3f, 0f), new Vector3(0.5f, 3f, 0.5f), DB.Hex(0x4a3a6a), 0.03f);
                    var ball = Toon.Prim(PrimitiveType.Sphere, g, new Vector3(sd * w, 6.3f, 0f), Vector3.one * 0.9f, c, 0f, c * 0.8f);
                    raceGateRends.Add(ball.GetComponent<Renderer>());
                }
                var ban = Toon.Prim(PrimitiveType.Cube, g, new Vector3(0f, 5.6f, 0f), new Vector3(w * 2f, 0.9f, 0.2f), fin ? DB.Hex(0x2a2a2a) : DB.Hex(0xff5a6a), 0.03f);
                raceGateRends.Add(ban.GetComponent<Renderer>());
                if (fin) for (int k = 0; k < 8; k++) Toon.Prim(PrimitiveType.Cube, g, new Vector3(-w + (k + 0.5f) * w * 2f / 8f, 5.6f + (k % 2 == 0 ? 0.22f : -0.22f), -0.12f), new Vector3(w * 2f / 8f, 0.44f, 0.05f), DB.Hex(0xffffff), 0f);
                var pad = Toon.Prim(PrimitiveType.Cylinder, g, new Vector3(0f, 0.08f, 0f), new Vector3(w * 2f, 0.03f, 2f), c, 0f, c * 0.6f);
                pad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                int ii = i;
                labels.Add(new Label { pos = () => raceCps != null && ii < raceCps.Length ? raceCps[ii] + Vector3.up * 7.6f : Vector3.zero, text = () => htPhase > 0 && htGame == "race" && raceGroup != null ? (ii == N - 1 ? L.T("결승 · 광장") : (ii + 1) + ". " + raceNames[ii]) : null, maxD = 120f });
            }
        }

        void UpdateHtRace(float dt)
        {
            int N = HtCfg.RaceCps;
            // 다음 문 반짝이기 (내 기준)
            int mine = HtIn(me) ? htCp[Slot(me)] : -1;
            for (int i = 0; i < raceGateRends.Count; i++)
            {
                var r = raceGateRends[i];
                if (r == null) continue;
                int gi = i / 3;
                float on = gi == mine ? 0.7f + 0.3f * Mathf.Sin(T * 8f) : gi < mine ? 0.15f : 0.45f;
                Color e = (gi == N - 1 ? Color.white : DB.Hex(0xffb84d)) * on;
                var m = r.material; // 처음 한 번 복사본이 생기고 그다음부턴 그걸 씀
                if (m.HasProperty("_Emission")) m.SetColor("_Emission", e);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
            }
            // 통과 판정: 내가 움직이는 사람만
            for (int s = 0; s < players.Count; s++)
            {
                var p = players[s];
                if (p.remote || !HtIn(s) || p.dead || htCp[s] >= N) continue;
                if (U.DistXZ(p.pos, raceCps[htCp[s]]) > HtCfg.RaceCpR) continue;
                int n = htCp[s] + 1;
                if (p == me) { Snd.Tone(700f + n * 40f, 0.08f, 1, 0.5f); if (n >= N) { Sfx.Win(); Toast(L.T("결승!"), 2); } }
                if (Net.IsClientOnly) { htCp[s] = n; Net.I.SendLuckReq("ht|cp|" + n); }
                else HtCpHost(s, n);
            }
            if (!Net.IsClientOnly && htPhase == 3)
            {
                bool all = true;
                for (int s = 0; s < players.Count; s++) if (HtIn(s) && !players[s].dead && htCp[s] < N) all = false;
                if (all || htT >= HtCfg.RaceDur) HtRaceFinish();
            }
        }

        void HtCpHost(int s, int n)
        {
            if (n <= htCp[s] && !(n >= HtCfg.RaceCps && !htFinish.Contains(s))) return;
            htCp[s] = Mathf.Min(n, HtCfg.RaceCps);
            htScore[s] = htCp[s];
            if (htCp[s] >= HtCfg.RaceCps && !htFinish.Contains(s))
            {
                htFinish.Add(s);
                if (players[s] != me) Toast(players[s].name + L.T(" 결승 ") + htFinish.Count + L.T("등!"), htFinish.Count == 1 ? 1 : 0);
            }
            LuckSend("ht|cp|" + s + "|" + htCp[s]);
        }

        void HtRaceFinish()
        {
            var rank = new List<int>(htFinish);
            var rest = new List<int>();
            for (int i = 0; i < players.Count; i++) if (HtIn(i) && !rank.Contains(i)) rest.Add(i);
            rest.Sort((a, b) =>
            {
                if (htCp[a] != htCp[b]) return htCp[b].CompareTo(htCp[a]);
                float da = htCp[a] < raceCps.Length ? U.DistXZ(players[a].pos, raceCps[htCp[a]]) : 0f;
                float db = htCp[b] < raceCps.Length ? U.DistXZ(players[b].pos, raceCps[htCp[b]]) : 0f;
                return da.CompareTo(db);
            });
            rank.AddRange(rest);
            HtEnd(rank);
        }

        void HtBotRace(Miner p, int s, float dt)
        {
            if (htCp[s] >= HtCfg.RaceCps || raceCps == null) { MovePlayer(p, 0f, 0f, false, false, dt); return; }
            Vector3 g = raceCps[htCp[s]];
            HtBotGo(p, g, HtBotRuns(s, dt), dt, 0.5f);
        }

        // ===================================================================
        // 얼음 동굴 경기장 (BuildWorld 에서 한 번 만듦. 문 없음: 하프타임 때만 텔레포트로 들어감)
        // ===================================================================
        // 고리 모양 (안 반지름 rIn, 바깥 rOut, 두께 h, 위 y=0). rIn=0이면 원판
        static Mesh IceRingMesh(string key, float rIn, float rOut, float h, int seg = 64)
        {
            var pr = new List<Vector2>();
            pr.Add(new Vector2(rOut - 0.25f, -h));
            pr.Add(new Vector2(rOut, -h * 0.35f));
            pr.Add(new Vector2(rOut, -0.12f));
            pr.Add(new Vector2(rOut - 0.12f, 0f));
            if (rIn > 0.01f)
            {
                pr.Add(new Vector2(rIn + 0.12f, 0f));
                pr.Add(new Vector2(rIn, -0.12f));
                pr.Add(new Vector2(rIn, -h * 0.6f));
                pr.Add(new Vector2(rIn + 0.25f, -h));
                pr.Add(pr[0]);
                return Geo.Lathe(key, pr.ToArray(), seg, null, false);
            }
            // 원판: 아래 → 옆 → 위 가운데 (아래 뚜껑은 Lathe 가 덮음)
            var disc = new List<Vector2> { new Vector2(rOut - 0.25f, -h), new Vector2(rOut, -h * 0.35f), new Vector2(rOut, -0.12f), new Vector2(rOut - 0.12f, 0f), new Vector2(0f, 0f) };
            return Geo.Lathe(key, disc.ToArray(), seg, null, true);
        }

        // 얼음 동굴 경기장 (유저 제미나이 그림: /mnt/project-files/models/building_refs/ice_arena_ref.png)
        // 별이 보이는 깊은 구덩이 위에 금 간 얼음 고리 3개, 둘레는 눈 덮인 구경석 + 하늘색·연보라 결정 + 고드름 + 등불 + 깃발 줄 + 구경하는 주민들
        void BuildIceArena()
        {
            float hw = 34f, hd = 34f, h = 17f;
            var R = new Room { name = Dopamin.L.T("얼음 동굴 경기장"), c = new Vector3(1000f + 5 * 90f, 0f, 1000f), hw = hw, hd = hd, h = h };
            R.inside = R.c; R.outside = R.c; R.site = new Vector3(spots[1].x, 0f, spots[1].z); R.door = R.site;
            rooms.Add(R); // 방 번호 5 (온라인에서 방 번호로 위치를 맞춤 → 모두 같은 순서로 만듦)
            iceRoom = R;
            var t = NewGroup("Room_IceArena");
            t.position = R.c;
            Color snow = DB.Hex(0xf2f8ff), iceTop = DB.Hex(0xcdeeff), iceSide = DB.Hex(0x8fd0f0), iceDeep = DB.Hex(0x5aa8d8);
            Color cyan = DB.Hex(0x8ff0ff), lav = DB.Hex(0xd8b8ff), wall = DB.Hex(0xb8e4f8);
            System.Func<PrimitiveType, Vector3, Vector3, Color, Color?, float, GameObject> P = (pt, pos, sc, col, em, ol) => Toon.Prim(pt, t, pos, sc, col, ol, em);
            System.Action<GameObject> NoSh = g => { var r = g.GetComponent<Renderer>(); if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; };
            // 결정 하나 (각진 육각 기둥 끝): 하늘색/연보라
            System.Action<Vector3, float, float, float, bool> Crystal = (pos, height, width, tilt, purple) =>
            {
                Color c = purple ? lav : cyan, e = purple ? DB.Hex(0x5a3a8a) : DB.Hex(0x2a8ab0);
                var g = CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.5f, 0.5f)), t, pos, new Vector3(tilt, pos.x * 13f + pos.z * 7f, tilt * 0.6f), new Vector3(width, height, width), c, 0.02f, e);
                NoSh(g);
            };
            int hs = 1; System.Func<float> Hh = () => { hs = (hs * 1103515245 + 12345) & 0x7fffffff; return (hs % 10000) / 10000f; }; // 고정 무작위 (온라인 모두 같은 모양)

            // ---- 아래: 별이 보이는 깊은 구덩이 ----
            var abyss = P(PrimitiveType.Cube, new Vector3(0, -28f, 0), new Vector3(hw * 2f + 1f, 0.5f, hd * 2f + 1f), DB.Hex(0x0a0c2e), DB.Hex(0x070820), 0f); NoSh(abyss);
            for (int i = 0; i < 150; i++)
            {
                float a = Hh() * Mathf.PI * 2f, r = Hh() * 25.5f, y = -27f + Hh() * 18f;
                var st = P(PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), Vector3.one * (0.08f + Hh() * 0.14f), Color.white, (Color?)(i % 4 == 0 ? cyan : Color.white), 0f); NoSh(st);
            }
            for (int i = 0; i < 9; i++) // 아래에서 솟은 빛나는 결정
            {
                float a = i / 9f * Mathf.PI * 2f + 0.3f, r = 19f + Hh() * 5f;
                Crystal(new Vector3(Mathf.Sin(a) * r, -16f - Hh() * 6f, Mathf.Cos(a) * r), 4f + Hh() * 4f, 1.2f + Hh(), Hh() * 30f - 15f, i % 3 == 0);
            }

            // ---- 얼음 고리 3개 (안 → 가운데 → 바깥). 바깥 고리부터 깨져서 떨어짐 ----
            for (int ri = 0; ri < 3; ri++)
            {
                var ring = new GameObject("ice_ring" + ri).transform;
                ring.SetParent(t, false);
                iceRings[ri] = ring;
                float rIn = HtCfg.IceRingIn[ri], rOut = HtCfg.IceRingOut[ri], th = 1.6f + ri * 0.5f;
                NoSh(Geo.Obj(IceRingMesh("ht_ring" + ri, rIn, rOut, th), ring, Vector3.zero, iceTop, 0.03f, DB.Hex(0x3a7a9a)));
                // 아래 얼음 덩어리 (뾰족하게 매달린 얼음)
                NoSh(Geo.Obj(IceRingMesh("ht_ringb" + ri, Mathf.Max(0f, rIn + 0.4f), rOut - 0.5f, th + 1.4f), ring, new Vector3(0, -th + 0.2f, 0), iceSide, 0.02f, DB.Hex(0x1a4a6a)));
                // 바깥 가장자리 눈 쌓임
                NoSh(Geo.Obj(Geo.Lathe("ht_snowrim" + ri, new[] { new Vector2(rOut + 0.05f, -0.15f), new Vector2(rOut + 0.12f, 0.08f), new Vector2(rOut - 0.25f, 0.2f), new Vector2(rOut - 0.6f, 0.04f) }, 64, null, false), ring, Vector3.zero, snow, 0.02f));
                // 금 (위에 얇은 짙은 줄)
                int nc = 8 + ri * 6;
                for (int k = 0; k < nc; k++)
                {
                    float a = (k + Hh() * 0.6f) / nc * 360f, len = (rOut - rIn) * (0.4f + Hh() * 0.5f);
                    float mid = rIn + (rOut - rIn) * (0.3f + Hh() * 0.4f);
                    var cr = Toon.Prim(PrimitiveType.Cube, ring, Vector3.zero, new Vector3(0.07f, 0.02f, len), DB.Hex(0x6ab0d8), 0f, DB.Hex(0x2a6a9a));
                    cr.transform.localRotation = Quaternion.Euler(0, a + Hh() * 20f - 10f, 0);
                    cr.transform.localPosition = cr.transform.localRotation * new Vector3(0, 0.015f, mid);
                    NoSh(cr);
                    iceCrackR.Add(cr.GetComponent<Renderer>());
                }
                // 고드름 (고리 아래 가장자리)
                int ni = 16 + ri * 10;
                for (int k = 0; k < ni; k++)
                {
                    float a = (k + 0.5f) / ni * Mathf.PI * 2f, rr = rOut - 0.5f - Hh() * 0.6f, l = 0.6f + Hh() * 1.4f;
                    NoSh(Toon.Prim(PrimitiveType.Capsule, ring, new Vector3(Mathf.Sin(a) * rr, -th - 0.3f - l * 0.5f, Mathf.Cos(a) * rr), new Vector3(0.3f, l * 0.6f, 0.3f), iceSide, 0.02f, DB.Hex(0x1a4a6a)));
                }
            }

            // ---- 구경석: 눈 덮인 턱 (구덩이 둘레) + 얼음 절벽 ----
            float L = HtCfg.IceLedgeR;
            NoSh(Geo.Obj(Geo.Lathe("ht_ledge", new[] { new Vector2(L + 0.6f, -4f), new Vector2(50f, -4f), new Vector2(50f, 0.2f), new Vector2(L + 0.9f, 0.25f), new Vector2(L + 0.1f, 0.1f), new Vector2(L, -1.2f), new Vector2(L + 0.6f, -4f) }, 72, null, false), t, Vector3.zero, snow, 0.02f));
            NoSh(Geo.Obj(Geo.Lathe("ht_cliff", new[] { new Vector2(L + 1.6f, -14f), new Vector2(50f, -14f), new Vector2(50f, -4f), new Vector2(L + 0.3f, -4f), new Vector2(L + 0.8f, -9f), new Vector2(L + 1.6f, -14f) }, 48, null, false), t, Vector3.zero, iceDeep, 0.02f, DB.Hex(0x10304a)));
            for (int k = 0; k < 44; k++) // 절벽에 매달린 고드름
            {
                float a = (k + Hh()) / 44f * Mathf.PI * 2f, l = 1f + Hh() * 2.2f;
                NoSh(P(PrimitiveType.Capsule, new Vector3(Mathf.Sin(a) * (L + 0.5f), -4f - l * 0.5f, Mathf.Cos(a) * (L + 0.5f)), new Vector3(0.4f, l * 0.6f, 0.4f), iceSide, null, 0.02f));
            }
            // 눈 더미
            for (int k = 0; k < 14; k++)
            {
                float a = (k + 0.3f) / 14f * Mathf.PI * 2f, r = 29.5f + Hh() * 2f, s = 1.6f + Hh() * 1.4f;
                var sd = P(PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * r, 0.1f, Mathf.Cos(a) * r), new Vector3(s * 1.6f, s * 0.7f, s * 1.3f), snow, null, 0.03f); NoSh(sd);
                NoSh(P(PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * r + 0.6f, 0.2f, Mathf.Cos(a) * r - 0.4f), new Vector3(s, s * 0.55f, s), snow, null, 0.03f));
            }

            // ---- 벽·천장 (얼음 바위) + 큰 결정 + 고드름 ----
            P(PrimitiveType.Cube, new Vector3(0, h + 0.25f, 0), new Vector3(hw * 2f + 1f, 0.5f, hd * 2f + 1f), DB.Hex(0x6aa8d0), null, 0f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                P(PrimitiveType.Cube, new Vector3(0, h / 2f - 8f, sd * (hd + 0.25f)), new Vector3(hw * 2f + 1f, h + 16f, 0.5f), wall, null, 0f);
                P(PrimitiveType.Cube, new Vector3(sd * (hw + 0.25f), h / 2f - 8f, 0), new Vector3(0.5f, h + 16f, hd * 2f + 1f), wall * 0.93f, null, 0f);
            }
            for (int i = 0; i < 64; i++) // 벽을 따라 큰 결정 무리
            {
                int side = i % 4;
                float u = ((i / 4) + Hh() * 0.6f) / 16f * 2f - 1f;
                Vector3 pos = side == 0 ? new Vector3(u * hw, 0f, hd - 1f) : side == 1 ? new Vector3(u * hw, 0f, -hd + 1f) : side == 2 ? new Vector3(hw - 1f, 0f, u * hd) : new Vector3(-hw + 1f, 0f, u * hd);
                float ht = 3f + Hh() * 7f;
                pos.y = ht * 0.42f;
                Crystal(pos, ht, 1.4f + Hh() * 1.4f, Hh() * 24f - 12f, Hh() < 0.35f);
                if (Hh() < 0.5f) Crystal(pos + new Vector3(Hh() * 2f - 1f, -ht * 0.2f, Hh() * 2f - 1f), ht * 0.5f, 0.9f, Hh() * 40f - 20f, Hh() < 0.4f);
            }
            for (int i = 0; i < 120; i++) // 천장 고드름
            {
                float a = i * 2.39996f, r = 2f + (i * 37 % 31);
                float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r, l = 1f + (i * 53 % 23) / 10f;
                if (Mathf.Abs(x) > hw - 0.8f || Mathf.Abs(z) > hd - 0.8f) continue;
                NoSh(P(PrimitiveType.Capsule, new Vector3(x, h - l * 0.5f, z), new Vector3(0.45f, l * 0.6f, 0.45f), i % 3 == 0 ? cyan : DB.Hex(0xd8f4ff), DB.Hex(0x1a4a6a), 0.02f));
            }

            // ---- 등불 + 깃발 줄 ----
            int nl = 12;
            var lamps = new Vector3[nl];
            for (int k = 0; k < nl; k++)
            {
                float a = (k + 0.5f) / nl * Mathf.PI * 2f, r = 28.4f;
                Vector3 b = new Vector3(Mathf.Sin(a) * r, 0.2f, Mathf.Cos(a) * r);
                P(PrimitiveType.Cylinder, b + new Vector3(0, 1.4f, 0), new Vector3(0.18f, 1.4f, 0.18f), DB.Hex(0x4a3a5a), null, 0.03f);
                P(PrimitiveType.Cube, b + new Vector3(0, 3.1f, 0), new Vector3(0.7f, 0.12f, 0.7f), DB.Hex(0x5a4a6a), null, 0.03f);
                var bulb = P(PrimitiveType.Sphere, b + new Vector3(0, 2.75f, 0), new Vector3(0.6f, 0.75f, 0.6f), DB.Hex(0xffe08a), DB.Hex(0xffb840), 0.02f); NoSh(bulb);
                lamps[k] = b + new Vector3(0, 3f, 0);
                var lg = new GameObject("lamp_light").transform; lg.SetParent(t, false); lg.localPosition = b + new Vector3(0, 2.8f, 0);
                var li = lg.gameObject.AddComponent<Light>(); li.type = LightType.Point; li.color = DB.Hex(0xffd08a); li.range = 7f; li.intensity = 0.8f; li.shadows = LightShadows.None;
            }
            Color[] flags = { DB.Hex(0xff8fb0), DB.Hex(0x7de08a), DB.Hex(0xffd84d), DB.Hex(0x7ab8ff), DB.Hex(0xc8a0ff) };
            for (int k = 0; k < nl; k++)
            {
                Vector3 a0 = lamps[k], a1 = lamps[(k + 1) % nl];
                int nf = 9;
                for (int f = 1; f < nf; f++)
                {
                    float u = f / (float)nf;
                    Vector3 q = Vector3.Lerp(a0, a1, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 1.1f;
                    var fl = P(PrimitiveType.Cube, q + Vector3.down * 0.22f, new Vector3(0.38f, 0.38f, 0.04f), flags[(k + f) % flags.Length], null, 0.01f);
                    Vector3 dir = a1 - a0; dir.y = 0f;
                    fl.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(dir.normalized, Vector3.up)) * Quaternion.Euler(0, 0, 45f);
                    NoSh(fl);
                }
            }

            // ---- 구경하는 주민들 (뒤쪽 턱 위, 12종족 색 동글이) ----
            for (int k = 0; k < 20; k++)
            {
                float a = Mathf.PI + (k - 9.5f) * 0.065f, r = 30.5f + (k % 2) * 1f;
                var rc = DB.Races[k % DB.Races.Length];
                Vector3 b = new Vector3(Mathf.Sin(a) * r, 0.25f + (k % 2) * 0.35f, Mathf.Cos(a) * r);
                var body = P(PrimitiveType.Sphere, b + Vector3.up * 0.55f, Vector3.one * 1.1f, rc.col, null, 0.04f);
                Vector3 face = -new Vector3(b.x, 0f, b.z).normalized;
                body.transform.localRotation = Quaternion.LookRotation(face);
                var bt = body.transform;
                for (int e = -1; e <= 1; e += 2)
                {
                    var eye = Toon.Prim(PrimitiveType.Sphere, bt, new Vector3(e * 0.18f, 0.1f, 0.44f), new Vector3(0.12f, 0.16f, 0.08f), DB.Hex(0x3a2418), 0f);
                    NoSh(eye);
                }
                float ph = k * 0.7f;
                anim.Add(T2 => { if (bt != null) bt.localPosition = b + Vector3.up * (0.55f + Mathf.Abs(Mathf.Sin(T2 * 3f + ph)) * (htPhase == 3 ? 0.35f : 0.08f)); });
                if (k % 3 == 0) // 응원 막대
                    NoSh(Toon.Prim(PrimitiveType.Capsule, bt, new Vector3(0.5f, 0.5f, 0.1f), new Vector3(0.1f, 0.35f, 0.1f), flags[k % flags.Length], 0f, flags[k % flags.Length]));
            }
            // 천장 빛 (시원한 하늘색)
            var cl = new GameObject("arena_light").transform; cl.SetParent(t, false); cl.localPosition = new Vector3(0, h - 2f, 0);
            var cli = cl.gameObject.AddComponent<Light>(); cli.type = LightType.Point; cli.color = DB.Hex(0xbff6ff); cli.range = 45f; cli.intensity = 0.9f; cli.shadows = LightShadows.None;
            AddLabel(Dopamin.L.T("얼음 동굴 경기장"), R.c + new Vector3(0, 11f, hd - 2f), 70f);
        }

        // ===================================================================
        // 전송 받기
        // ===================================================================
        // 방장 → 모두
        void HtFromHost(string[] f)
        {
            if (f.Length < 2) return;
            switch (f[1])
            {
                case "start": if (f.Length >= 7) HtStart(f[2], PI(f[3]), PF(f[4]), PF(f[5]), PF(f[6]), f.Length >= 8 ? f[7] : ""); break;
                case "rm": if (f.Length >= 3) htReadyMask = PI(f[2]) | (htReadyMask & (1 << Slot(me))); break;
                case "go": HtGo(); break;
                case "lv": if (f.Length >= 4) { int s = PI(f[2]); if (s >= 0 && s < players.Count && s < HtMax && players[s].remote) { htLives[s] = PI(f[3]); Toast(players[s].name + L.T(" 떨어졌다가 다시 올라옴 (목숨 ") + htLives[s] + ")"); } } break;
                case "drop": if (f.Length >= 6 && htPhase == 3 && htDrops.Find(x => x.id == PI(f[2])) == null) HtDropSpawn(PI(f[2]), f[3], PF(f[4]), PF(f[5])); break;
                case "got": if (f.Length >= 4) HtGot(PI(f[2]), PI(f[3])); break;
                case "sr": if (f.Length >= 4) HtSlotResult(PI(f[2]), f[3]); break;
                case "sn": if (f.Length >= 3) { htRound = PI(f[2]); htRoundT = 0f; htRevealAt = -1f; htPulled = false; } break;
                case "out":
                    if (f.Length >= 3) { int s = PI(f[2]); if (s >= 0 && s < HtMax) { htOut[s] = true; if (!htOutOrder.Contains(s)) { htOutOrder.Add(s); HtOutToast(s); } } }
                    break;
                case "cp":
                    if (f.Length >= 4)
                    {
                        int s = PI(f[2]), n = PI(f[3]);
                        if (s < 0 || s >= HtMax) break;
                        htCp[s] = Mathf.Max(htCp[s], n); htScore[s] = htCp[s];
                        if (n >= HtCfg.RaceCps && !htFinish.Contains(s)) { htFinish.Add(s); if (s < players.Count && players[s] != me) Toast(players[s].name + L.T(" 결승 ") + htFinish.Count + L.T("등!")); }
                    }
                    break;
                case "car": case "boom": case "lt": case "rf": case "pt": HtMoreFromHost(f); break;
                case "end":
                    if (f.Length >= 4)
                    {
                        var rank = new List<int>();
                        foreach (var x in f[2].Split(',')) if (x.Length > 0) rank.Add(PI(x));
                        var sc = f[3].Split(',');
                        for (int i = 0; i < sc.Length && i < HtMax; i++) htScore[i] = PI(sc[i]);
                        if (htPhase == 3 || htPhase == 2 || htPhase == 1) { htPhase = 3; HtShowResult(rank); }
                    }
                    break;
            }
        }

        // 참가자 → 방장
        void HtFromClient(int slot, string[] f)
        {
            if (f.Length < 2 || !HtIn(slot)) return;
            switch (f[1])
            {
                case "rdy": if (htPhase == 1) HtSetReady(slot); break;
                case "pick":
                    {
                        if (f.Length < 3 || htPhase != 3 || htGame != "meteor") break;
                        var d = htDrops.Find(x => x.id == PI(f[2]));
                        if (d == null || !d.landed || d.rock || U.DistXZ(players[slot].pos, d.p) > HtCfg.PickR + 3f) break;
                        HtGot(d.id, slot); LuckSend("ht|got|" + d.id + "|" + slot);
                        break;
                    }
                case "fall": if (htPhase == 3 && htGame == "ice") HtOutHost(slot); break;
                case "life": if (f.Length >= 3 && htPhase == 3 && htGame == "ice") { htLives[slot] = PI(f[2]); LuckSend("ht|lv|" + slot + "|" + htLives[slot]); } break;
                case "cp": if (f.Length >= 3 && htPhase == 3 && htGame == "race") HtCpHost(slot, Mathf.Min(PI(f[2]), htCp[slot] + 1)); break;
                case "rf": HtMoreFromClient(slot, f); break;
            }
        }

        // ===================================================================
        // 화면
        // ===================================================================
        void DrawHalftime()
        {
            if (htPhase == 0 || me == null) return;
            if (htPhase == 1) { DrawHtIntro(); return; }
            if (htPhase == 2)
            {
                int n = Mathf.CeilToInt(HtCfg.Countdown - htT);
                float k = 1f - Mathf.Repeat(htT, 1f);
                var st = St(sHuge, size: Mathf.RoundToInt(90 + k * 50));
                UiFonts.ShadowLabel(new Rect(0, VH / 2 - 120, VW, 160), n > 0 ? n.ToString() : L.T("시작!"), st);
                UiFonts.ShadowLabel(new Rect(0, VH / 2 + 30, VW, 40), HtCfg.Name(htGame), sCenter);
                return;
            }
            if (htPhase == 4) { DrawHtResult(); return; }
            // 경기 중: 위쪽 띠 + 오른쪽 점수판
            float left = Mathf.Max(0f, HtLimit() - htT);
            string head = L.T("<b>미니게임 · ") + HtCfg.Name(htGame) + "</b>";
            if (htGame == "slot") head += "  ·  " + Mathf.Min(htRound + 1, HtCfg.SlotRounds) + " / " + HtCfg.SlotRounds + L.T("판");
            else if (htGame == "ice")
            {
                head += "  ·  " + Mathf.CeilToInt(left) + L.T("초");
                if (htT < HtCfg.IceDrop1) head += L.T(" · 바깥 고리 깨지기까지 ") + Mathf.CeilToInt(HtCfg.IceDrop1 - htT) + L.T("초");
                else if (htT < HtCfg.IceDrop2) head += L.T(" · 가운데 고리 깨지기까지 ") + Mathf.CeilToInt(HtCfg.IceDrop2 - htT) + L.T("초");
                else head += L.T(" · 마지막 고리!");
            }
            else if (HtIsMore(htGame)) head += HtMoreHead();
            else head += "  ·  " + Mathf.CeilToInt(left) + L.T("초");
            var hs = St(sCenter, size: 19, rich: true);
            Vector2 hz = hs.CalcSize(new GUIContent(head));
            Rect hr = new Rect(VW / 2 - hz.x / 2 - 24, 84, hz.x + 48, 38);
            Fill(hr, new Color(0.43f, 0.84f, 1f, 0.9f), 19f);
            Fill(new Rect(hr.x + 2, hr.y + 2, hr.width - 4, hr.height - 4), new Color(0.05f, 0.1f, 0.2f, 0.94f), 17f);
            GUI.Label(hr, head, hs);
            DrawHtBoard();
            if (htGame == "slot") DrawHtSlot();
            if (HtIsMore(htGame)) DrawHtMoreHud();
            if (htGame == "race" && HtIn(me) && raceCps != null && htCp[Slot(me)] < raceCps.Length)
            {
                int c = htCp[Slot(me)];
                EdgeMarker(raceCps[c] + Vector3.up * 4f, raceNames[c] + " " + Mathf.RoundToInt(U.DistXZ(raceCps[c], me.pos)) + "m", DB.Hex(0xffb84d), DB.Hex(0x2a1700));
                // 다음 장소 이름 크게 (어디 있는지 알면 빨리 감)
                string nx = c == raceCps.Length - 1 ? L.T("결승! 광장으로") : L.T("다음: ") + raceNames[c] + "  (" + (c + 1) + " / " + (raceCps.Length - 1) + ")";
                if (c + 1 < raceCps.Length - 1) nx += L.T("   그다음: ") + raceNames[c + 1];
                UiFonts.ShadowLabel(new Rect(0, 128, VW, 36), nx, St(sCenter, size: 24));
                string bt = me.htBoostT > 0f ? L.T("부스트 중! ") + me.htBoostT.ToString("0.0") + L.T("초") : me.htBoostCd > 0f ? L.T("부스트 충전 ") + me.htBoostCd.ToString("0.0") + L.T("초") : Keys.Name("run") + L.T(" 부스트 준비!");
                UiFonts.ShadowLabel(new Rect(0, VH - 150, VW, 30), bt, St(sCenter, size: 18));
            }
            if (htGame == "ice" && HtIn(me) && !htOut[Slot(me)])
            {
                float cd = htDashCd[Slot(me)];
                string t = cd > 0f ? L.T("몸통 박치기 ") + cd.ToString("0.0") + L.T("초") : Keys.Name("run") + L.T(" 몸통 박치기 준비!");
                UiFonts.ShadowLabel(new Rect(0, VH - 150, VW, 30), t, St(sCenter, size: 18));
            }
            if (htGame == "ice" && HtIn(me) && htOut[Slot(me)])
                UiFonts.ShadowLabel(new Rect(0, VH - 150, VW, 30), L.T("떨어졌어요. 끝날 때까지 구경해요"), St(sCenter, size: 18));
        }

        string HtStatus(int s)
        {
            switch (htGame)
            {
                case "meteor": return htScore[s] + L.T("점");
                case "slot": return htScore[s] + L.T("점");
                case "ice": return htOut[s] ? L.T("탈락 ") + (htOutOrder.IndexOf(s) + 1) + L.T("번째") : L.T("목숨 ") + htLives[s];
                case "race": return htCp[s] >= HtCfg.RaceCps ? L.T("결승 ") + (htFinish.IndexOf(s) + 1) + L.T("등") : htCp[s] + " / " + HtCfg.RaceCps + L.T("곳");
                default: return HtMoreStatus(s);
            }
        }

        void DrawHtBoard()
        {
            var list = new List<int>();
            for (int i = 0; i < players.Count; i++) if (HtIn(i)) list.Add(i);
            if (htGame == "meteor" || htGame == "slot") list.Sort((a, b) => htScore[b].CompareTo(htScore[a]));
            else if (htGame == "race") list.Sort((a, b) => htCp[b] != htCp[a] ? htCp[b].CompareTo(htCp[a]) : htFinish.IndexOf(a).CompareTo(htFinish.IndexOf(b)));
            else if (HtIsMore(htGame)) HtMoreSortBoard(list);
            else list.Sort((a, b) => htOut[a].CompareTo(htOut[b]));
            float w = 230f, h = 34f + list.Count * 26f;
            // 기지 체력판이 길면(5~6명, 정보 연구원) 그 아래로
            Rect r = new Rect(VW - w - 14, Mathf.Max(230f, 14f + 30f + players.Count * (me.HasIntel ? 52f : 40f) + 12f), w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 12, r.y + 6, w - 20, 22), L.T("미니게임 순위"), sSmall);
            for (int i = 0; i < list.Count; i++)
            {
                var p = players[list[i]];
                string nm = (i + 1) + ". <color=" + Hx(p.race.col) + ">●</color> " + (p == me ? "<b>" + p.name + "</b>" : p.name);
                GUI.Label(new Rect(r.x + 12, r.y + 30 + i * 26, 140, 24), nm, St(sLabel, size: 14, wrap: false, rich: true));
                GUI.Label(new Rect(r.x + 120, r.y + 30 + i * 26, w - 132, 24), HtStatus(list[i]), St(sLabel, size: 14, align: TextAnchor.UpperRight));
            }
        }

        // 슬롯 대결: 가운데에 모두의 릴
        void DrawHtSlot()
        {
            var list = new List<int>();
            for (int i = 0; i < players.Count; i++) if (HtIn(i)) list.Add(i);
            float rowH = 54f, w = 560f, h = 70f + list.Count * rowH + 40f;
            Rect r = new Rect(VW / 2 - w / 2, Mathf.Max(130f, VH / 2 - h / 2 + 30), w, h);
            Box(r);
            bool reveal = htRevealAt >= 0f;
            string top = reveal ? L.T("결과!") : (HtIn(me) && !htPulled ? Keys.Name("interact") + L.T(" 키로 레버 당기기!  (") + Mathf.CeilToInt(Mathf.Max(0f, HtCfg.SlotPull - htRoundT)) + L.T("초)") : L.T("다른 사람 기다리는 중… ") + Mathf.CeilToInt(Mathf.Max(0f, HtCfg.SlotPull - htRoundT)) + L.T("초"));
            GUI.Label(new Rect(r.x, r.y + 12, w, 30), top, St(sCenter, size: 20));
            for (int li = 0; li < list.Count; li++)
            {
                int s = list[li];
                var p = players[s];
                float y = r.y + 54 + li * rowH;
                if (p == me) Fill(new Rect(r.x + 8, y - 2, w - 16, rowH - 4), new Color(1f, 0.7f, 0.3f, 0.15f), 10f);
                GUI.Label(new Rect(r.x + 18, y + 12, 140, 26), "<color=" + Hx(p.race.col) + ">●</color> " + p.name, St(sLabel, size: 15, wrap: false));
                bool spinning = !reveal && (p != me || htPulled);
                for (int i = 0; i < 3; i++)
                {
                    Rect cell = new Rect(r.x + 170 + i * 66, y + 2, 58, 44);
                    Fill(cell, new Color(0, 0, 0, 0.45f), 8f);
                    string k = null;
                    bool stopped = reveal && T - htRevealAt > 0.5f + i * 0.55f;
                    if (stopped && htReels[s] != null) k = htReels[s][i];
                    else if (spinning || reveal) k = DB.SlotSyms[(int)(T * 14f + i * 2 + s) % DB.SlotSyms.Length];
                    if (k != null)
                    {
                        var o = DB.Ore(k);
                        float sz = stopped ? 34f : 28f, jit = stopped ? 0f : Mathf.Sin(T * 60f + i) * 3f;
                        DrawIcon(new Rect(cell.center.x - sz / 2f, cell.y + 3 + jit + (stopped ? 0f : 3f), sz, sz), OreIcon(k), o.col, o.name.Substring(0, 1)); // 가방과 같은 광석 그림
                        GUI.Label(new Rect(cell.x, cell.y + 34, cell.width, 12), stopped ? o.name : "", St(sSmall, align: TextAnchor.MiddleCenter, size: 10));
                    }
                }
                bool done = reveal && T - htRevealAt > 0.5f + 2 * 0.55f;
                string res = done && htReels[s] != null ? SlotDuelLabel(htReels[s]) + " +" + htRoundPts[s] : "";
                GUI.Label(new Rect(r.x + 380, y + 12, 90, 26), res, St(sLabel, size: 15, wrap: false));
                GUI.Label(new Rect(r.x + 460, y + 12, 86, 26), "<b>" + htScore[s] + L.T("</b>점"), St(sLabel, size: 16, align: TextAnchor.UpperRight));
            }
            if (HtIn(me) && !reveal && !htPulled)
            {
                GUILayout.BeginArea(new Rect(r.x + w / 2 - 110, r.y + h - 46, 220, 42));
                if (Btn(L.T("레버 당기기 (") + Keys.Name("interact") + ")", true, true, GUILayout.Height(36))) { htPulled = true; Snd.Tone(300f, 0.15f, 3, 0.6f, -100f); }
                GUILayout.EndArea();
            }
        }

        void DrawHtIntro()
        {
            float w = 600f, h = 520f;
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUILayout.BeginArea(new Rect(r.x + 26, r.y + 18, w - 52, h - 30));
            GUILayout.Label("<color=" + Hx(CO2) + (htHalf ? L.T(">전반전 끝! 하프타임 미니게임</color>") : L.T(">미니게임 시간!</color>")), sLabel);
            GUILayout.Label(HtCfg.Name(htGame), sTitle);
            GUILayout.Label(L.T("장소: ") + HtCfg.Place(htGame) + L.T("  ·  하는 동안 산소 안 닳고 미사일도 멈춰요"), sSmall);
            GUILayout.Space(10);
            foreach (var line in HtCfg.Rules(htGame)) GUILayout.Label("•  " + line, St(sLabel, size: 15));
            GUILayout.Space(8);
            GUILayout.Label("<color=" + Hx(CAccent) + L.T(">상품</color>  1등 ") + HtCfg.Prize[0] + L.T("코인 + 미사일 ") + HtCfg.PrizeMissile + L.T("개 · 2등 ") + HtCfg.Prize[1] + L.T(" · 3등 ") + HtCfg.Prize[2] + L.T(" · 나머지 ") + HtCfg.PrizeRest + L.T("  (잃는 건 없어요)"), St(sLabel, size: 14));
            GUILayout.Space(10);
            var names = new List<string>();
            for (int i = 0; i < players.Count; i++)
                if (HtIn(i)) names.Add((HtReady(i) ? "<color=" + Hx(CGood) + ">✔</color> " : "<color=" + Hx(CDim) + ">…</color> ") + players[i].name);
            GUILayout.Label(string.Join("    ", names.ToArray()), St(sLabel, size: 15));
            GUILayout.FlexibleSpace();
            int wait = Mathf.CeilToInt(Mathf.Max(0f, HtCfg.ReadyMax - htT));
            GUILayout.BeginHorizontal();
            GUILayout.Label(wait + L.T("초 뒤 자동 시작"), sSmall, GUILayout.Width(200));
            GUILayout.FlexibleSpace();
            if (HtIn(me))
            {
                bool rd = HtReady(Slot(me));
                if (Btn(rd ? L.T("준비 완료! 기다리는 중…") : L.T("준비 완료 (") + Keys.Name("interact") + ")", !rd, true, GUILayout.Width(250), GUILayout.Height(44))) HtReadyMe();
            }
            else GUILayout.Label(L.T("탈락해서 구경만 해요"), sSmall);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        // 결과 창에 보여 줄 각자 기록 (유저: 광석 줍기 결과에 각자 몇 점인지)
        string HtResultStat(int s)
        {
            switch (htGame)
            {
                case "meteor": case "slot": return "<b>" + htScore[s] + L.T("</b>점");
                case "ice": return htOut[s] ? (htOutOrder.IndexOf(s) + 1) + L.T("번째 탈락") : L.T("끝까지 생존");
                case "race": return htCp[s] >= HtCfg.RaceCps ? L.T("결승 ") + (htFinish.IndexOf(s) + 1) + L.T("등") : htCp[s] + " / " + HtCfg.RaceCps + L.T("곳");
                default: return HtMoreResultStat(s);
            }
        }

        void DrawHtResult()
        {
            float w = 560f, h = 120f + htRank.Count * 34f;
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2, w, h);
            Box(r);
            GUI.Label(new Rect(r.x, r.y + 14, w, 36), L.T("미니게임 결과 · ") + HtCfg.Name(htGame), St(sCenter, size: 22));
            for (int i = 0; i < htRank.Count; i++)
            {
                int s = htRank[i];
                if (s < 0 || s >= players.Count) continue;
                var p = players[s];
                float y = r.y + 60 + i * 34;
                if (p == me) Fill(new Rect(r.x + 10, y - 3, w - 20, 30), new Color(1f, 0.7f, 0.3f, 0.18f), 8f);
                string medal = i == 0 ? L.T("<color=#ffd23c>1등</color>") : i == 1 ? L.T("<color=#d8e0ea>2등</color>") : i == 2 ? L.T("<color=#e09a5a>3등</color>") : (i + 1) + L.T("등");
                GUI.Label(new Rect(r.x + 22, y, 260, 26), medal + "  <color=" + Hx(p.race.col) + ">●</color> " + p.name, St(sLabel, size: 16, wrap: false));
                GUI.Label(new Rect(r.x + 236, y, 110, 26), HtResultStat(s), St(sLabel, size: 15, align: TextAnchor.UpperCenter, wrap: false));
                GUI.Label(new Rect(r.x + 346, y, w - 368, 26), "+" + HtPrize(i) + (i == 0 ? L.T(" + 미사일") : ""), St(sLabel, size: 15, align: TextAnchor.UpperRight, wrap: false));
            }
            GUI.Label(new Rect(r.x, r.y + h - 36, w, 24), Mathf.CeilToInt(Mathf.Max(0f, HtCfg.ResultT - htT)) + L.T("초 뒤 원래 자리로 돌아가요"), St(sSmall, align: TextAnchor.MiddleCenter));
        }
    }
}
