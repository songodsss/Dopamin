using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 미니게임 4종 추가 (유저 2026-12-11: 미니게임 횟수랑 종류 늘리기) ----------
    // 왕관 뺏기(광장) / 땅따먹기(얼음 동굴 경기장) / 얼음! 땡(황무지 직선 코스) / 뜨거운 운석 돌리기(광장)
    // 흐름·상품·네트워크 틀은 Halftime.cs 그대로. 여기엔 게임별 규칙·봇·화면만.
    // 온라인: 방장이 판정 (다른 사람 위치는 원래 위치 동기화로 받음). "ht|car/boom/pt/lt/rf" 방장 → 모두, "ht|rf" 참가자 → 방장
    public static class HtCfg2
    {
        // 왕관 뺏기
        public const float CrownDur = 60f, ArenaR = 13f, CrownSpawnR = 7f, TagR = 1.6f, CrownImm = 1.5f;
        // 뜨거운 운석 돌리기
        public const int PotRounds = 4;
        public const float PotFuseMin = 9f, PotFuseMax = 15f, PotImm = 1f, PotStun = 2.5f, PotGap = 2.5f;
        public const float PotDur = PotRounds * (PotFuseMax + PotGap) + 4f; // 넉넉히 (실제로는 마지막 폭발에서 끝)
        // 땅따먹기
        public const float PaintDur = 60f, PaintR = 24f, PaintCell = 2f;
        public const int PaintN = 24; // 24×24 칸 (원 안만 씀)
        // 얼음! 땡
        public const float RlDur = 75f, RlLen = 50f, RlHalfW = 9f, RlTurn = 0.6f, RlMoveTol = 0.35f;
        public const float RlGreenMin = 2.2f, RlGreenMax = 5.5f, RlRedMin = 1.8f, RlRedMax = 3.2f;

        public static string Name(string g)
        {
            switch (g) { case "crown": return L.T("왕관 뺏기"); case "paint": return L.T("땅따먹기"); case "redlight": return L.T("얼음! 땡"); case "potato": return L.T("뜨거운 운석 돌리기"); default: return g; }
        }
        public static string Place(string g)
        {
            switch (g) { case "crown": case "potato": return L.T("마을 광장"); case "paint": return L.T("얼음 동굴 안 경기장"); default: return L.T("황무지 어딘가"); }
        }
        public static string[] Rules(string g)
        {
            switch (g)
            {
                case "crown": return new[] { L.T("광장에 왕관이 하나 있어요. 먼저 주우면 내 머리 위에!"), L.T("왕관을 쓰고 있는 시간이 점수예요"), L.T("왕관 쓴 사람한테 부딪히면 왕관을 뺏어요 (뺏은 직후 잠깐은 안 뺏김)"), L.T("왕관을 쓰면 달리기를 못 해요. 다른 사람은 달릴 수 있어요"), (int)CrownDur + L.T("초 동안 왕관을 제일 오래 쓴 사람이 1등") };
                case "potato": return new[] { L.T("누군가 뜨거운 운석을 들고 시작해요. 곧 터져요!"), L.T("운석을 든 사람은 다른 사람한테 부딪혀서 넘겨요 (방금 준 사람한테는 바로 못 돌려줘요)"), L.T("운석을 든 사람만 달릴 수 있어요"), L.T("터지면 든 사람만 잠깐 기절해요. 그래도 게임은 계속!"), L.T("운석은 ") + PotRounds + L.T("번 터져요. 덜 터진 사람이 1등 (같으면 덜 들고 있던 사람)") };
                case "paint": return new[] { L.T("얼음판 바닥을 밟으면 내 색으로 칠해져요"), L.T("남이 칠한 칸도 밟으면 내 색으로 바뀌어요"), L.T("달리기 써도 돼요. 빈 곳을 찾아다니세요!"), (int)PaintDur + L.T("초가 끝났을 때 칸이 제일 많은 사람이 1등") };
                default: return new[] { L.T("출발선에서 결승선까지 가요. 결승선 너머에 모선 감시 로봇이 있어요"), L.T("로봇 눈이 초록이면 움직여요. 로봇이 돌아보고 눈이 빨개지면 멈춰요!"), L.T("빨간 눈일 때 움직이면 출발선으로 돌아가요"), L.T("먼저 결승선을 넘는 순서대로 등수. 시간이 끝나면 많이 간 순서") };
            }
        }
    }

    public partial class Game
    {
        // ===== 상태 =====
        Transform htMore;                // 이번 미니게임 꾸밈 (끝나면 통째로 지움)
        int htCar = -1, htCarPrev = -1;  // 왕관/운석 든 사람
        float htCarAt;                   // 마지막으로 넘어간 htT
        readonly float[] htHold = new float[HtMax];
        Transform htCrown, htPot, htPotGlow; Vector3 htCrownPos;
        int htPotRound; float htPotStart, htPotFuseAt, htPotNextAt = -1f;
        // 땅따먹기
        int[] htCells; Texture2D htPaintTex; readonly int[] htCellN = new int[HtMax];
        string htPaintBuf = ""; float htPaintSendT;
        // 얼음! 땡
        Vector3 rlStart, rlDir, rlRight; Transform rlRobot; Renderer rlEye; int rlState; float rlAt, rlNext;
        readonly Vector3[] rlHold = new Vector3[HtMax]; readonly bool[] rlHeld = new bool[HtMax], rlFinReq = new bool[HtMax]; float rlFinAt; // rlFinAt: 참가자가 도착을 다시 알릴 시각
        readonly float[] htBotDelay = new float[HtMax];

        static bool HtIsMore(string g) { return g == "crown" || g == "potato" || g == "paint" || g == "redlight"; }

        void HtMoreClear()
        {
            if (htMore != null) Destroy(htMore.gameObject);
            htMore = null; htCrown = null; htPot = null; htPotGlow = null; rlRobot = null; rlEye = null;
            if (htPaintTex != null) Destroy(htPaintTex);
            htPaintTex = null; htCells = null; htCar = -1; htCarPrev = -1;
        }

        // 모두: HtStart 에서 (꾸밈 + 상태 초기화)
        void HtMoreStart(string g)
        {
            HtMoreClear();
            for (int i = 0; i < HtMax; i++) { htHold[i] = 0f; htCellN[i] = 0; rlHeld[i] = false; rlFinReq[i] = false; htBotDelay[i] = 0f; }
            htPotRound = 0; htPotNextAt = -1f; htPaintBuf = ""; htPaintSendT = 0f; rlState = 0; rlAt = 0f; rlNext = 3f;
            htMore = NewGroup("Ht_More");
            if (g == "crown")
            {
                htCrownPos = U.OnGround(Mathf.Sin(raceA0) * HtCfg2.CrownSpawnR, Mathf.Cos(raceA0) * HtCfg2.CrownSpawnR);
                htCrown = BuildCrown(htMore);
                HtArenaRing(Vector3.zero, HtCfg2.ArenaR, DB.Hex(0xffd23c));
            }
            else if (g == "potato")
            {
                htPot = BuildHotRock(htMore);
                htPot.gameObject.SetActive(false);
                HtArenaRing(Vector3.zero, HtCfg2.ArenaR, DB.Hex(0xff6a3a));
            }
            else if (g == "paint") BuildPaintFloor();
            else if (g == "redlight") BuildRlCourse();
        }

        // 광장 경기장 둘레 (작은 말뚝 원)
        void HtArenaRing(Vector3 c, float r, Color col)
        {
            int n = 40;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                Vector3 q = U.OnGround(c.x + Mathf.Sin(a) * (r + 0.6f), c.z + Mathf.Cos(a) * (r + 0.6f));
                var g = Toon.Prim(PrimitiveType.Cylinder, htMore, q + Vector3.up * 0.35f, new Vector3(0.28f, 0.35f, 0.28f), col, 0.03f, col * 0.45f);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        Transform BuildCrown(Transform parent)
        {
            var t = new GameObject("ht_crown").transform; t.SetParent(parent, false);
            Color gold = DB.Hex(0xffd23c), goldE = DB.Hex(0x806010);
            Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.9f, 0.16f, 0.9f), gold, 0.04f, goldE);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                Vector3 q = new Vector3(Mathf.Sin(a) * 0.4f, 0.28f, Mathf.Cos(a) * 0.4f);
                Toon.Prim(PrimitiveType.Cube, t, q, new Vector3(0.18f, 0.36f, 0.18f), gold, 0.03f, goldE).transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 45f, 0);
                Toon.Prim(PrimitiveType.Sphere, t, q + Vector3.up * 0.24f, Vector3.one * 0.14f, DB.Hex(0xfff2a0), 0.02f, DB.Hex(0xffe060));
            }
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0.05f, 0.44f), Vector3.one * 0.2f, DB.Hex(0xff3a5a), 0.02f, DB.Hex(0x901030));
            return t;
        }

        Transform BuildHotRock(Transform parent)
        {
            var t = new GameObject("ht_hotrock").transform; t.SetParent(parent, false);
            Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.95f, 0.85f, 0.9f), DB.Hex(0x4a2a24), 0.05f, DB.Hex(0x2a0a04));
            for (int i = 0; i < 6; i++) // 갈라진 틈에서 빛
            {
                float a = i / 6f * Mathf.PI * 2f, y = (i % 3 - 1) * 0.22f;
                var c = Toon.Prim(PrimitiveType.Cube, t, new Vector3(Mathf.Sin(a) * 0.43f, y, Mathf.Cos(a) * 0.43f), new Vector3(0.08f, 0.32f, 0.05f), DB.Hex(0xffb040), 0f, DB.Hex(0xff7a20));
                c.transform.localRotation = Quaternion.Euler(20f * (i % 2 == 0 ? 1 : -1), a * Mathf.Rad2Deg, 30f);
            }
            var glow = Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 1.1f, DB.Hex(0xff5a20), 0f, DB.Hex(0xff3a00));
            glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            htPotGlow = glow.transform;
            return t;
        }

        // 미니게임 장소로 (HtPlace 에서)
        void HtMorePlace(Miner p, int s, int k, int n, float ang, ref float cy)
        {
            switch (htGame)
            {
                case "crown":
                case "potato":
                    {
                        p.room = null;
                        float r = 9.5f;
                        p.pos = U.OnGround(Mathf.Sin(ang) * r, Mathf.Cos(ang) * r);
                        p.yaw = Mathf.Atan2(-Mathf.Sin(ang), -Mathf.Cos(ang)) * Mathf.Rad2Deg; cy = ang;
                        break;
                    }
                case "paint":
                    p.room = iceRoom;
                    p.pos = iceRoom.c + new Vector3(Mathf.Sin(ang) * 12f, 0f, Mathf.Cos(ang) * 12f);
                    p.yaw = Mathf.Atan2(-Mathf.Sin(ang), -Mathf.Cos(ang)) * Mathf.Rad2Deg; cy = ang;
                    break;
                default:
                    {
                        p.room = null;
                        Vector3 q = rlStart + rlRight * ((k - (n - 1) / 2f) * 2.6f);
                        p.pos = U.OnGround(q.x, q.z);
                        p.yaw = Mathf.Atan2(rlDir.x, rlDir.z) * Mathf.Rad2Deg; cy = Mathf.Atan2(-rlDir.x, -rlDir.z);
                        break;
                    }
            }
        }

        bool HtMoreWrongPlace(Miner p)
        {
            return htGame == "paint" ? p.room != iceRoom : p.room != null;
        }

        float HtMoreLimit()
        {
            switch (htGame) { case "crown": return HtCfg2.CrownDur; case "potato": return HtCfg2.PotDur; case "paint": return HtCfg2.PaintDur; default: return HtCfg2.RlDur; }
        }

        void HtMoreBegin()
        {
            switch (htGame)
            {
                case "crown": Toast(L.T("왕관을 먼저 주워요!"), 2); break;
                case "potato": Toast(L.T("뜨거운 운석이 터지기 전에 넘겨요!"), 2); break;
                case "paint": Toast(L.T("바닥을 밟아서 내 색으로 칠해요!"), 2); break;
                default: Toast(L.T("로봇 눈이 초록일 때만 움직여요!"), 2); break;
            }
        }

        // 내 이동: 달리기 막기 (왕관 쓴 사람 / 운석 안 든 사람). 처리했으면 true
        bool HtMoreMove(Miner p, float dx, float dz, bool run, float dt)
        {
            if (!HtIsMore(htGame)) return false;
            MovePlayer(p, dx, dz, run && HtMoreCanRun(Slot(p)), false, dt);
            return true;
        }

        bool HtMoreCanRun(int s)
        {
            if (htGame == "crown") return htCar != s;
            if (htGame == "potato") return htCar == s;
            return true;
        }

        bool HtMoreFrozen(int s)
        {
            return htGame == "redlight" && htFinish.Contains(s);
        }

        // ===== 매 프레임 (경기 중) =====
        void UpdateHtMore(float dt)
        {
            switch (htGame)
            {
                case "crown": UpdateHtCrown(dt); break;
                case "potato": UpdateHtPot(dt); break;
                case "paint": UpdateHtPaint(dt); break;
                default: UpdateHtRl(dt); break;
            }
            // 구역 밖으로 못 나감 (내가 움직이는 사람만)
            foreach (var p in players)
            {
                if (p.remote || !HtIn(p) || p.dead) continue;
                if (htGame == "crown" || htGame == "potato") HtConfine(p, Vector3.zero, HtCfg2.ArenaR);
                else if (htGame == "paint") HtConfine(p, iceRoom.c, HtCfg2.PaintR);
                else
                {
                    Vector3 off = p.pos - rlStart; off.y = 0f;
                    float along = Vector3.Dot(off, rlDir), side = Vector3.Dot(off, rlRight);
                    float a2 = Mathf.Clamp(along, -2f, HtCfg2.RlLen + 3f), s2 = Mathf.Clamp(side, -HtCfg2.RlHalfW, HtCfg2.RlHalfW);
                    if (a2 != along || s2 != side) { Vector3 q = rlStart + rlDir * a2 + rlRight * s2; p.pos = U.OnGround(q.x, q.z); }
                }
            }
        }

        void HtConfine(Miner p, Vector3 c, float r)
        {
            Vector3 off = p.pos - c; off.y = 0f;
            if (off.magnitude <= r) return;
            off = off.normalized * r;
            if (p.room != null) p.pos = new Vector3(c.x + off.x, p.pos.y, c.z + off.z);
            else p.pos = U.OnGround(c.x + off.x, c.z + off.z);
        }

        // 머리 위 위치
        static Vector3 HtHead(Miner p) { return p.pos + Vector3.up * 2.5f; }

        // 방장/혼자: 든 사람한테 부딪힌 다른 사람 (없으면 -1)
        int HtTagTarget(int car, float imm, int noBack)
        {
            if (car < 0 || car >= players.Count || htT - htCarAt < imm) return -1;
            var c = players[car];
            int best = -1; float bd = HtCfg2.TagR;
            for (int i = 0; i < players.Count; i++)
            {
                if (i == car || !HtIn(i) || players[i].dead || players[i].stun > 0f) continue;
                if (i == noBack && htT - htCarAt < imm + 1.5f) continue; // 방금 준 사람한테 바로 못 돌려줌
                float d = U.DistXZ(players[i].pos, c.pos);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        // 모두: 왕관/운석이 s 한테 감 (newRound = 운석 새 판)
        void HtCarSet(int s, bool newRound)
        {
            int prev = htCar;
            htCarPrev = newRound ? -1 : prev;
            htCar = s; htCarAt = htT;
            if (newRound) { htPotStart = htT; htPotRound++; if (htPot != null) htPot.gameObject.SetActive(true); }
            if (s < 0 || s >= players.Count) return;
            var p = players[s];
            for (int i = 0; i < 10; i++) fx.Puff(HtHead(p), htGame == "crown" ? DB.Hex(0xffd23c) : DB.Hex(0xff7a30), U.R(0.2f, 0.45f), U.R(0.5f, 0.9f), new Vector3(U.R(-3, 3), U.R(2, 5), U.R(-3, 3)), 1f);
            if (htGame == "crown")
            {
                if (p == me) { Sfx.Win(); Toast(prev < 0 ? L.T("왕관을 주웠어요! 도망쳐요!") : L.T("왕관을 뺏었어요! 도망쳐요!"), 1); }
                else if (prev >= 0 && prev < players.Count && players[prev] == me) { Sfx.Bad(); Toast(p.name + L.T(" 한테 왕관을 뺏겼어요!"), 1); }
                else Snd.Tone(880f, 0.08f, 1, 0.3f);
            }
            else
            {
                if (p == me) { Sfx.Bad(); Toast(newRound ? L.T("뜨거운 운석이 나한테! 부딪혀서 넘겨요!") : L.T("운석을 받았어요! 얼른 넘겨요!"), 1); }
                else if (prev >= 0 && prev < players.Count && players[prev] == me) { Sfx.Coin(); Toast(L.T("운석을 넘겼어요!"), 1); }
                else Snd.Tone(520f, 0.06f, 1, 0.3f);
            }
        }

        // ---------- 왕관 뺏기 ----------
        void UpdateHtCrown(float dt)
        {
            if (htCar >= 0 && htCar < HtMax) htHold[htCar] += dt;
            if (!Net.IsClientOnly)
            {
                if (htCar < 0)
                {
                    for (int i = 0; i < players.Count; i++)
                        if (HtIn(i) && !players[i].dead && U.DistXZ(players[i].pos, htCrownPos) < HtCfg2.TagR) { HtCarSet(i, false); LuckSend("ht|car|" + i + "|0"); break; }
                }
                else
                {
                    int t = HtTagTarget(htCar, HtCfg2.CrownImm, -1);
                    if (t >= 0) { HtCarSet(t, false); LuckSend("ht|car|" + t + "|0"); }
                }
                if (htT >= HtCfg2.CrownDur)
                {
                    for (int i = 0; i < HtMax; i++) htScore[i] = Mathf.RoundToInt(htHold[i]);
                    var l = HtList();
                    l.Sort((a, b) => htHold[b].CompareTo(htHold[a]));
                    HtEnd(l); return;
                }
            }
            if (htCrown != null)
            {
                Vector3 at = htCar >= 0 && htCar < players.Count ? HtHead(players[htCar]) : htCrownPos + Vector3.up * (1f + Mathf.Sin(T * 3f) * 0.2f);
                htCrown.position = Vector3.Lerp(htCrown.position, at, htCrown.position.sqrMagnitude < 0.01f ? 1f : Mathf.Min(1f, dt * 18f));
                htCrown.rotation = Quaternion.Euler(0f, T * 60f, 0f);
                if (U.Chance(dt * 6f)) fx.Puff(htCrown.position + Vector3.up * 0.3f, DB.Hex(0xfff2a0), U.R(0.1f, 0.2f), 0.6f, Vector3.up * 1.5f, 0.5f);
            }
        }

        // ---------- 뜨거운 운석 돌리기 ----------
        void UpdateHtPot(float dt)
        {
            if (htCar >= 0 && htCar < HtMax) htHold[htCar] += dt;
            if (!Net.IsClientOnly)
            {
                if (htCar < 0 && htPotRound < HtCfg2.PotRounds && (htPotNextAt < 0f ? htT >= 0.5f : htT >= htPotNextAt))
                {
                    var l = new List<int>();
                    for (int i = 0; i < players.Count; i++) if (HtIn(i) && !players[i].dead && players[i].stun <= 0f) l.Add(i);
                    if (l.Count == 0) for (int i = 0; i < players.Count; i++) if (HtIn(i) && !players[i].dead) l.Add(i);
                    if (l.Count > 0)
                    {
                        int s = U.Pick(l);
                        htPotFuseAt = htT + U.R(HtCfg2.PotFuseMin, HtCfg2.PotFuseMax);
                        HtCarSet(s, true); LuckSend("ht|car|" + s + "|1");
                    }
                }
                else if (htCar >= 0)
                {
                    int t = HtTagTarget(htCar, HtCfg2.PotImm, htCarPrev);
                    if (t >= 0) { HtCarSet(t, false); LuckSend("ht|car|" + t + "|0"); }
                    else if (htT >= htPotFuseAt) { int s = htCar; HtPotBoom(s); LuckSend("ht|boom|" + s); }
                }
                if ((htCar < 0 && htPotRound >= HtCfg2.PotRounds && htT >= htPotNextAt) || htT >= HtCfg2.PotDur)
                {
                    var l = HtList();
                    l.Sort((a, b) => htScore[a] != htScore[b] ? htScore[a].CompareTo(htScore[b]) : htHold[a].CompareTo(htHold[b]));
                    HtEnd(l); return;
                }
            }
            if (htPot != null && htCar >= 0 && htCar < players.Count)
            {
                float age = htT - htPotStart;
                float rate = 2f + age * 0.9f; // 시간이 갈수록 빨리 깜빡
                htPot.position = Vector3.Lerp(htPot.position, HtHead(players[htCar]), Mathf.Min(1f, dt * 20f));
                htPot.rotation = Quaternion.Euler(Mathf.Sin(T * 9f) * 12f, T * 120f, 0f);
                float k = 0.5f + 0.5f * Mathf.Sin(T * rate * Mathf.PI * 2f);
                if (htPotGlow != null) htPotGlow.localScale = Vector3.one * (0.95f + k * 0.4f);
                if (U.Chance(dt * (8f + age))) fx.Puff(htPot.position + Vector3.up * 0.4f, DB.Hex(0xff9a40), U.R(0.15f, 0.3f), 0.5f, new Vector3(U.R(-1, 1), 3f, U.R(-1, 1)), 0.6f);
                int beat = Mathf.FloorToInt(htT * rate), beat0 = Mathf.FloorToInt((htT - dt) * rate);
                if (beat != beat0 && U.DistXZ(me.pos, htPot.position) < 25f) Snd.Tone(1200f, 0.03f, 1, 0.12f);
            }
        }

        // 모두: 운석 펑
        void HtPotBoom(int s)
        {
            if (s >= 0 && s < HtMax) htScore[s]++;
            htCar = -1; htCarPrev = -1; htPotNextAt = htT + HtCfg2.PotGap;
            if (htPot != null) htPot.gameObject.SetActive(false);
            if (s < 0 || s >= players.Count) return;
            var p = players[s];
            Boom(p.pos + Vector3.up, 0.5f);
            Shockwave(p.pos + Vector3.up * 0.2f, DB.Hex(0xff8a40), 3.5f, 0.45f);
            if (!p.remote) { p.stun = Mathf.Max(p.stun, HtCfg2.PotStun); p.luckStunUntil = gameT + HtCfg2.PotStun; }
            if (p == me) { shake = Mathf.Max(shake, 0.6f); Toast(L.T("펑! 운석이 터졌어요. 잠깐 어질어질"), 1); }
            else Toast(p.name + L.T(" 손에서 운석이 펑!"), 0);
        }

        // ---------- 땅따먹기 ----------
        void BuildPaintFloor()
        {
            int N = HtCfg2.PaintN;
            htCells = new int[N * N];
            htPaintTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int id = j * N + i;
                    htCells[id] = HtCellOk(i, j) ? -1 : -2; // -1 빈 칸, -2 원 밖
                    htPaintTex.SetPixel(i, j, htCells[id] == -1 ? new Color(1f, 1f, 1f, ((i + j) % 2 == 0) ? 0.10f : 0.18f) : new Color(0, 0, 0, 0));
                }
            htPaintTex.Apply();
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "ht_paint";
            q.transform.SetParent(htMore, false);
            q.transform.position = iceRoom.c + Vector3.up * 0.05f;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(N * HtCfg2.PaintCell, N * HtCfg2.PaintCell, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = Mothership.SpriteMat(htPaintTex);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        bool HtCellOk(int i, int j)
        {
            float h = HtCfg2.PaintN * HtCfg2.PaintCell * 0.5f;
            float x = -h + (i + 0.5f) * HtCfg2.PaintCell, z = -h + (j + 0.5f) * HtCfg2.PaintCell;
            return x * x + z * z <= HtCfg2.PaintR * HtCfg2.PaintR;
        }

        int HtCellAt(Vector3 pos)
        {
            if (htCells == null || iceRoom == null) return -1;
            float h = HtCfg2.PaintN * HtCfg2.PaintCell * 0.5f;
            int i = Mathf.FloorToInt((pos.x - iceRoom.c.x + h) / HtCfg2.PaintCell), j = Mathf.FloorToInt((pos.z - iceRoom.c.z + h) / HtCfg2.PaintCell);
            if (i < 0 || j < 0 || i >= HtCfg2.PaintN || j >= HtCfg2.PaintN) return -1;
            int id = j * HtCfg2.PaintN + i;
            return htCells[id] == -2 ? -1 : id;
        }

        // 모두: 칸 칠하기 (true = 바뀜)
        bool HtPaintCell(int id, int s)
        {
            if (htCells == null || id < 0 || id >= htCells.Length || htCells[id] == -2 || htCells[id] == s || s < 0 || s >= players.Count) return false;
            int old = htCells[id];
            if (old >= 0 && old < HtMax) htCellN[old]--;
            htCells[id] = s; htCellN[s]++; htScore[s] = htCellN[s];
            if (old >= 0 && old < HtMax) htScore[old] = htCellN[old];
            Color c = players[s].race.col; c.a = 0.82f;
            htPaintTex.SetPixel(id % HtCfg2.PaintN, id / HtCfg2.PaintN, c);
            return true;
        }

        void UpdateHtPaint(float dt)
        {
            bool dirty = false;
            for (int s = 0; s < players.Count; s++)
            {
                var p = players[s];
                if (!HtIn(s) || p.dead || U.DistXZ(p.pos, iceRoom.c) > HtCfg2.PaintR + 2f) continue;
                if (Net.IsClientOnly && p != me) continue; // 참가자는 내 칸만 미리 칠해 보임 (진짜 판정은 방장)
                int id = HtCellAt(p.pos);
                if (id < 0 || !HtPaintCell(id, s)) continue;
                dirty = true;
                if (p == me && U.Chance(0.5f)) Snd.Tone(700f + U.R(0f, 200f), 0.03f, 1, 0.12f);
                if (!Net.IsClientOnly) htPaintBuf += (htPaintBuf.Length > 0 ? "," : "") + id + "." + s;
            }
            if (dirty) htPaintTex.Apply();
            if (!Net.IsClientOnly)
            {
                htPaintSendT -= dt;
                if (htPaintSendT <= 0f && htPaintBuf.Length > 0) { LuckSend("ht|pt|" + htPaintBuf); htPaintBuf = ""; htPaintSendT = 0.2f; }
                if (htT >= HtCfg2.PaintDur)
                {
                    if (htPaintBuf.Length > 0) { LuckSend("ht|pt|" + htPaintBuf); htPaintBuf = ""; }
                    var tie = new Dictionary<int, float>();
                    var l = HtList();
                    foreach (var i in l) tie[i] = U.R(0f, 0.5f);
                    l.Sort((a, b) => (htCellN[b] + tie[b]).CompareTo(htCellN[a] + tie[a]));
                    HtEnd(l); return;
                }
            }
        }

        // ---------- 얼음! 땡 ----------
        void BuildRlCourse()
        {
            rlDir = new Vector3(Mathf.Sin(raceA0), 0f, Mathf.Cos(raceA0));
            rlRight = new Vector3(rlDir.z, 0f, -rlDir.x);
            rlStart = htCenter - rlDir * (HtCfg2.RlLen * 0.5f); rlStart.y = 0f;
            // 출발선 / 결승선 (땅을 따라 조각조각)
            for (int line = 0; line < 2; line++)
            {
                Vector3 b = rlStart + rlDir * (line == 0 ? 0f : HtCfg2.RlLen);
                int segs = 10;
                for (int i = 0; i < segs; i++)
                {
                    float side = -HtCfg2.RlHalfW + (i + 0.5f) * (HtCfg2.RlHalfW * 2f / segs);
                    Vector3 q = b + rlRight * side;
                    Color c = line == 0 ? Color.white : (i % 2 == 0 ? DB.Hex(0xffd23c) : DB.Hex(0x2a2a3a));
                    var g = Toon.Prim(PrimitiveType.Cube, htMore, U.OnGround(q.x, q.z) + Vector3.up * 0.04f, new Vector3(HtCfg2.RlHalfW * 2f / segs, 0.08f, 0.7f), c, 0f, line == 0 ? (Color?)null : c * 0.3f);
                    g.transform.rotation = Quaternion.LookRotation(rlDir);
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                // 양쪽 기둥
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 q = b + rlRight * (HtCfg2.RlHalfW + 0.6f) * sd;
                    Toon.Prim(PrimitiveType.Cylinder, htMore, U.OnGround(q.x, q.z) + Vector3.up * 1.4f, new Vector3(0.35f, 1.4f, 0.35f), line == 0 ? DB.Hex(0x6fd6ff) : DB.Hex(0xffd23c), 0.03f);
                }
            }
            // 양옆 경계 말뚝
            for (int i = 1; i < 10; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 q = rlStart + rlDir * (i * HtCfg2.RlLen / 10f) + rlRight * (HtCfg2.RlHalfW + 0.6f) * sd;
                    Toon.Prim(PrimitiveType.Cylinder, htMore, U.OnGround(q.x, q.z) + Vector3.up * 0.35f, new Vector3(0.25f, 0.35f, 0.25f), DB.Hex(0xc8d8f0), 0.03f);
                }
            // 모선 감시 로봇 (결승선 너머)
            Vector3 rp = rlStart + rlDir * (HtCfg2.RlLen + 6f);
            var rob = new GameObject("ht_robot").transform; rob.SetParent(htMore, false);
            rob.position = U.OnGround(rp.x, rp.z);
            Color body = DB.Hex(0xdfe8f5), dark = DB.Hex(0x4a5a78);
            Toon.Prim(PrimitiveType.Cylinder, rob, new Vector3(0, 1.2f, 0), new Vector3(1.4f, 1.2f, 1.4f), dark, 0.04f);
            var head = new GameObject("head").transform; head.SetParent(rob, false); head.localPosition = new Vector3(0, 4.2f, 0);
            Toon.Prim(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(3.6f, 3.2f, 3.6f), body, 0.05f);
            Toon.Prim(PrimitiveType.Cylinder, head, new Vector3(0, 1.9f, 0), new Vector3(0.12f, 0.5f, 0.12f), dark, 0.02f);
            Toon.Prim(PrimitiveType.Sphere, head, new Vector3(0, 2.5f, 0), Vector3.one * 0.4f, DB.Hex(0xff5a5a), 0.02f, DB.Hex(0xff2a2a));
            Toon.Prim(PrimitiveType.Cylinder, head, new Vector3(0, 0.1f, 1.55f), new Vector3(1.9f, 0.12f, 1.9f), dark, 0.02f).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var eye = Toon.Prim(PrimitiveType.Sphere, head, new Vector3(0, 0.1f, 1.62f), new Vector3(1.4f, 1.4f, 0.5f), DB.Hex(0x5aff8a), 0f, DB.Hex(0x2aff5a));
            rlEye = eye.GetComponent<Renderer>();
            rlRobot = head;
            head.rotation = Quaternion.LookRotation(rlDir); // 처음엔 등 돌림 (초록)
        }

        void HtRlSet(int st)
        {
            rlState = st; rlAt = htT;
            for (int i = 0; i < HtMax; i++) rlHeld[i] = false;
            if (rlEye != null) rlEye.sharedMaterial = Toon.Mat(st == 1 ? DB.Hex(0xff4a4a) : DB.Hex(0x5aff8a), 0f, st == 1 ? DB.Hex(0xff1a1a) : DB.Hex(0x2aff5a));
            if (st == 1) { Snd.Tone(300f, 0.25f, 3, 0.5f, -80f); for (int i = 0; i < HtMax; i++) htBotDelay[i] = BotLv == 0 ? U.R(0.3f, 0.95f) : BotLv == 1 ? U.R(0.15f, 0.7f) : U.R(0.05f, 0.45f); }
            else { Snd.Tone(880f, 0.12f, 1, 0.4f); for (int i = 0; i < HtMax; i++) htBotDelay[i] = U.R(0.15f, 0.5f); }
        }

        float HtRlProg(Miner p) { Vector3 off = p.pos - rlStart; off.y = 0f; return Mathf.Clamp(Vector3.Dot(off, rlDir), 0f, HtCfg2.RlLen); }

        void UpdateHtRl(float dt)
        {
            if (!Net.IsClientOnly)
            {
                if (htT >= rlNext)
                {
                    int st = rlState == 0 ? 1 : 0;
                    HtRlSet(st); LuckSend("ht|lt|" + st);
                    rlNext = htT + (st == 1 ? U.R(HtCfg2.RlRedMin, HtCfg2.RlRedMax) : U.R(HtCfg2.RlGreenMin, HtCfg2.RlGreenMax));
                }
                bool all = true;
                for (int i = 0; i < players.Count; i++) if (HtIn(i) && !players[i].dead && !htFinish.Contains(i)) all = false;
                if (all || htT >= HtCfg2.RlDur)
                {
                    for (int i = 0; i < players.Count && i < HtMax; i++) htScore[i] = Mathf.RoundToInt(HtRlProg(players[i]));
                    var l = HtList();
                    l.Sort((a, b) =>
                    {
                        int fa = htFinish.IndexOf(a), fb = htFinish.IndexOf(b);
                        if (fa >= 0 || fb >= 0) return (fa < 0 ? 99 : fa).CompareTo(fb < 0 ? 99 : fb);
                        return HtRlProg(players[b]).CompareTo(HtRlProg(players[a]));
                    });
                    HtEnd(l); return;
                }
            }
            for (int i = 0; i < players.Count && i < HtMax; i++) if (HtIn(i)) htScore[i] = Mathf.RoundToInt(HtRlProg(players[i]));
            // 로봇 돌아보기
            if (rlRobot != null)
            {
                Quaternion want = Quaternion.LookRotation(rlState == 1 ? -rlDir : rlDir);
                rlRobot.rotation = Quaternion.RotateTowards(rlRobot.rotation, want, dt * 180f / Mathf.Max(0.1f, HtCfg2.RlTurn) * 1.1f);
            }
            // 내가 움직이는 사람: 빨간불에 움직였나 / 결승
            bool check = rlState == 1 && htT - rlAt >= HtCfg2.RlTurn;
            for (int s = 0; s < players.Count; s++)
            {
                var p = players[s];
                if (p.remote || !HtIn(s) || p.dead || htFinish.Contains(s)) continue;
                if (check)
                {
                    if (!rlHeld[s]) { rlHeld[s] = true; rlHold[s] = p.pos; }
                    else if (U.DistXZ(p.pos, rlHold[s]) > HtCfg2.RlMoveTol)
                    {
                        // 걸림 → 출발선으로
                        Vector3 q = rlStart + rlRight * Mathf.Clamp(Vector3.Dot(p.pos - rlStart, rlRight), -HtCfg2.RlHalfW, HtCfg2.RlHalfW);
                        fx.Puff(p.pos + Vector3.up, DB.Hex(0xff4a4a), 0.5f, 0.6f, Vector3.up * 2f, 0.8f);
                        p.pos = U.OnGround(q.x, q.z); p.vy = 0f; p.moving = 0f;
                        rlHold[s] = p.pos;
                        if (p == me) { Sfx.Bad(); shake = Mathf.Max(shake, 0.4f); snapCam = true; Toast(L.T("움직였다! 출발선으로 돌아가요"), 1); }
                    }
                }
                // 참가자: 방장이 보는 내 위치는 조금 늦어서 도착을 못 받아 줄 수 있음 → 인정될 때까지 다시 알림
                if (HtRlProg(p) >= HtCfg2.RlLen - 0.3f && (!rlFinReq[s] || (Net.IsClientOnly && T >= rlFinAt)))
                {
                    rlFinReq[s] = true;
                    if (Net.IsClientOnly) { rlFinAt = T + 0.4f; Net.I.SendLuckReq("ht|rf"); }
                    else { HtRlFin(s); LuckSend("ht|rf|" + s); }
                }
            }
        }

        // 모두: 결승 도착
        void HtRlFin(int s)
        {
            if (s < 0 || s >= players.Count || htFinish.Contains(s)) return;
            htFinish.Add(s);
            var p = players[s];
            for (int i = 0; i < 14; i++) fx.Puff(p.pos + Vector3.up, U.Pick(new[] { DB.Hex(0xffd23c), DB.Hex(0x6fd6ff) }), U.R(0.2f, 0.5f), U.R(0.6f, 1f), new Vector3(U.R(-3, 3), U.R(3, 6), U.R(-3, 3)), 1f);
            if (p == me) { Sfx.Win(); Toast(L.T("도착! ") + htFinish.Count + L.T("등"), 2); }
            else Toast(p.name + L.T(" 도착 ") + htFinish.Count + L.T("등!"));
        }

        List<int> HtList()
        {
            var l = new List<int>();
            for (int i = 0; i < players.Count; i++) if (HtIn(i)) l.Add(i);
            return l;
        }

        // ===== 봇 =====
        void HtBotMore(Miner p, int s, float dt)
        {
            switch (htGame)
            {
                case "crown": HtBotCarry(p, s, dt, true); break;
                case "potato": HtBotCarry(p, s, dt, false); break;
                case "paint": HtBotPaint(p, s, dt); break;
                default: HtBotRl(p, s, dt); break;
            }
        }

        // 왕관: 없으면 주우러, 내가 쓰면 도망, 남이 쓰면 쫓기 / 운석: 내가 들면 쫓기, 아니면 도망
        void HtBotCarry(Miner p, int s, float dt, bool crown)
        {
            bool mine = htCar == s;
            bool chase = crown ? !mine : mine;
            if (crown && htCar < 0) { HtBotGo(p, htCrownPos, HtBotRuns(s, dt), dt, 0.2f); return; }
            if (!crown && htCar < 0) { HtBotWander(p, s, dt); return; }
            if (chase)
            {
                // 쫓을 사람: 왕관 = 쓴 사람, 운석 = 제일 가까운 사람 (방금 준 사람 빼고)
                Miner tg = null;
                if (crown) tg = htCar >= 0 && htCar < players.Count ? players[htCar] : null;
                else
                {
                    float bd = 999f;
                    for (int i = 0; i < players.Count; i++)
                    {
                        if (i == s || !HtIn(i) || players[i].dead || players[i].stun > 0f || (i == htCarPrev && htT - htCarAt < HtCfg2.PotImm + 1.5f)) continue;
                        float d = U.DistXZ(players[i].pos, p.pos);
                        if (d < bd) { bd = d; tg = players[i]; }
                    }
                }
                if (tg == null) { HtBotWander(p, s, dt); return; }
                // 어려움 봇은 상대가 보는 쪽으로 조금 앞질러 감
                float yr = tg.yaw * Mathf.Deg2Rad;
                Vector3 goal = tg.pos + (BotLv == 2 && tg.moving > 0.1f ? new Vector3(Mathf.Sin(yr), 0f, Mathf.Cos(yr)) * 1.5f : Vector3.zero);
                // 쉬움 봇은 가끔 멍때림
                if (BotLv == 0 && Mathf.Repeat(T * 0.5f + s, 3f) < 0.6f) { MovePlayer(p, 0f, 0f, false, false, dt); return; }
                HtBotGo(p, goal, HtMoreCanRun(s) && HtBotRuns(s, dt), dt, 0.1f);
            }
            else
            {
                // 도망: 가까운 위험에서 멀어지고, 벽에 붙으면 가운데 쪽으로 돌아 나감
                Vector3 away = Vector3.zero;
                for (int i = 0; i < players.Count; i++)
                {
                    if (i == s || !HtIn(i) || players[i].dead) continue;
                    if (!crown && i != htCar) continue; // 운석: 든 사람만 피함
                    Vector3 d = p.pos - players[i].pos; d.y = 0f;
                    float m = d.magnitude;
                    if (m < 9f) away += d.normalized * (9f - m);
                }
                Vector3 c = -p.pos; c.y = 0f;
                float edge = p.pos.magnitude / HtCfg2.ArenaR;
                if (edge > 0.7f) away += new Vector3(-c.z, 0f, c.x).normalized * 3f + c.normalized * (edge - 0.7f) * 12f;
                if (away.sqrMagnitude < 0.01f) { HtBotWander(p, s, dt); return; }
                HtBotGo(p, p.pos + away.normalized * 4f, HtMoreCanRun(s) && HtBotRuns(s, dt), dt, 0.1f);
            }
        }

        void HtBotWander(Miner p, int s, float dt)
        {
            htBotThink[s] -= dt;
            if (htBotThink[s] <= 0f || U.DistXZ(p.pos, htBotGoal[s]) < 1f)
            {
                htBotThink[s] = U.R(1.5f, 3f);
                Vector2 r = Random.insideUnitCircle * (HtCfg2.ArenaR - 2f);
                htBotGoal[s] = U.OnGround(r.x, r.y);
            }
            HtBotGo(p, htBotGoal[s], false, dt, 0.5f);
        }

        void HtBotPaint(Miner p, int s, float dt)
        {
            htBotThink[s] -= dt;
            if (htBotThink[s] <= 0f || U.DistXZ(p.pos, htBotGoal[s]) < 0.9f)
            {
                htBotThink[s] = BotLv == 0 ? U.R(2f, 3.5f) : U.R(1.2f, 2.5f);
                // 내 색이 아닌 칸 중 가까운 쪽 (어려움은 남의 칸을 더 좋아함)
                Vector3 best = iceRoom.c; float bv = -1f;
                for (int tries = 0; tries < 14; tries++)
                {
                    Vector2 r = Random.insideUnitCircle * (HtCfg2.PaintR - 1.5f);
                    Vector3 q = iceRoom.c + new Vector3(r.x, 0f, r.y);
                    int id = HtCellAt(q);
                    if (id < 0) continue;
                    int o = htCells[id];
                    float v = (o == s ? 0.1f : o < 0 ? 1f : (BotLv == 2 ? 1.4f : 0.9f)) / (U.DistXZ(p.pos, q) + 5f);
                    if (v > bv) { bv = v; best = q; }
                }
                htBotGoal[s] = best;
            }
            HtBotGo(p, htBotGoal[s], HtBotRuns(s, dt), dt, 0.3f);
        }

        void HtBotRl(Miner p, int s, float dt)
        {
            if (htFinish.Contains(s)) { MovePlayer(p, 0f, 0f, false, false, dt); return; }
            float since = htT - rlAt;
            bool go = rlState == 0 ? since >= htBotDelay[s] : since < htBotDelay[s];
            if (!go) { MovePlayer(p, 0f, 0f, false, false, dt); return; }
            Vector3 goal = p.pos + rlDir * 5f;
            HtBotGo(p, goal, HtBotRuns(s, dt), dt, 0.1f);
        }

        // ===== 전송 받기 =====
        void HtMoreFromHost(string[] f)
        {
            switch (f[1])
            {
                case "car": if (f.Length >= 4 && (htPhase == 2 || htPhase == 3)) HtCarSet(PI(f[2]), f[3] == "1"); break;
                case "boom": if (f.Length >= 3 && htPhase == 3) HtPotBoom(PI(f[2])); break;
                case "lt": if (f.Length >= 3 && (htPhase == 2 || htPhase == 3)) HtRlSet(PI(f[2])); break;
                case "rf": if (f.Length >= 3 && htPhase == 3) HtRlFin(PI(f[2])); break;
                case "pt":
                    if (f.Length >= 3 && (htPhase == 2 || htPhase == 3) && htCells != null)
                    {
                        bool dirty = false;
                        foreach (var e in f[2].Split(','))
                        {
                            int dot = e.IndexOf('.');
                            if (dot <= 0) continue;
                            int id = PI(e.Substring(0, dot)), s = PI(e.Substring(dot + 1));
                            if (HtPaintCell(id, s)) dirty = true;
                        }
                        if (dirty) htPaintTex.Apply();
                    }
                    break;
            }
        }

        void HtMoreFromClient(int slot, string[] f)
        {
            if (f[1] == "rf" && htPhase == 3 && htGame == "redlight" && slot < players.Count && HtRlProg(players[slot]) >= HtCfg2.RlLen - 3f)
            { HtRlFin(slot); LuckSend("ht|rf|" + slot); }
        }

        // ===== 화면 =====
        string HtMoreStatus(int s)
        {
            switch (htGame)
            {
                case "crown": return (htPhase == 4 ? htScore[s] : Mathf.FloorToInt(htHold[s])) + L.T("초") + (htCar == s && htPhase == 3 ? L.T(" (왕관)") : "");
                case "potato": return L.T("펑 ") + htScore[s] + L.T("번") + (htCar == s && htPhase == 3 ? L.T(" (운석)") : "");
                case "paint": return L.T("땅 ") + htScore[s];
                default: return htFinish.Contains(s) ? L.T("도착 ") + (htFinish.IndexOf(s) + 1) + L.T("등") : htScore[s] + " / " + (int)HtCfg2.RlLen + "m";
            }
        }

        void HtMoreSortBoard(List<int> list)
        {
            switch (htGame)
            {
                case "crown": list.Sort((a, b) => htHold[b].CompareTo(htHold[a])); break;
                case "potato": list.Sort((a, b) => htScore[a] != htScore[b] ? htScore[a].CompareTo(htScore[b]) : htHold[a].CompareTo(htHold[b])); break;
                case "paint": list.Sort((a, b) => htScore[b].CompareTo(htScore[a])); break;
                default:
                    list.Sort((a, b) =>
                    {
                        int fa = htFinish.IndexOf(a), fb = htFinish.IndexOf(b);
                        if (fa >= 0 || fb >= 0) return (fa < 0 ? 99 : fa).CompareTo(fb < 0 ? 99 : fb);
                        return htScore[b].CompareTo(htScore[a]);
                    });
                    break;
            }
        }

        string HtMoreHead()
        {
            if (htGame == "potato") return "  ·  " + L.T("운석 ") + Mathf.Min(HtCfg2.PotRounds, Mathf.Max(1, htPotRound)) + " / " + HtCfg2.PotRounds;
            return "  ·  " + Mathf.CeilToInt(Mathf.Max(0f, HtMoreLimit() - htT)) + L.T("초");
        }

        void DrawHtMoreHud()
        {
            if (!HtIn(me)) return;
            int s = Slot(me);
            string t = null; Color col = Color.white; int size = 20;
            switch (htGame)
            {
                case "crown":
                    if (htCar == s) { t = L.T("왕관을 쓰고 있어요! 도망쳐요 (달리기 못 함)"); col = DB.Hex(0xffd23c); }
                    else if (htCar < 0) { t = L.T("왕관을 주워요!"); EdgeMarker(htCrownPos + Vector3.up * 2f, L.T("왕관"), DB.Hex(0xffd23c), DB.Hex(0x2a1700)); }
                    else { t = L.T("왕관 쓴 사람한테 부딪혀요!"); if (htCar < players.Count) EdgeMarker(HtHead(players[htCar]) + Vector3.up, L.T("왕관"), DB.Hex(0xffd23c), DB.Hex(0x2a1700)); }
                    break;
                case "potato":
                    if (htCar == s) { t = L.T("운석이 터지기 전에 부딪혀서 넘겨요! (달리기 가능)"); col = DB.Hex(0xff7a40); size = 24; }
                    else if (htCar >= 0) t = L.T("운석 든 사람을 피해요!");
                    else if (htPotRound < HtCfg2.PotRounds) t = L.T("다음 운석 준비 중…");
                    break;
                case "paint":
                    t = L.T("내 칸 ") + htCellN[s] + L.T("개"); col = me.race.col;
                    break;
                default:
                    if (htFinish.Contains(s)) t = L.T("도착! 다른 사람 기다리는 중");
                    else if (rlState == 1) { t = L.T("빨간불! 멈춰!"); col = DB.Hex(0xff5a5a); size = 40; }
                    else { t = L.T("초록불! 가요!"); col = DB.Hex(0x5aff8a); size = 34; }
                    break;
            }
            if (t == null) return;
            UiFonts.ShadowLabel(new Rect(0, 128, VW, size + 16), "<color=" + Hx(col) + ">" + t + "</color>", St(sCenter, size: size, rich: true));
        }

        string HtMoreResultStat(int s)
        {
            switch (htGame)
            {
                case "crown": return "<b>" + htScore[s] + L.T("</b>초");
                case "potato": return L.T("펑 <b>") + htScore[s] + L.T("</b>번");
                case "paint": return "<b>" + htScore[s] + L.T("</b>칸");
                default: return htFinish.Contains(s) ? L.T("도착 ") + (htFinish.IndexOf(s) + 1) + L.T("등") : htScore[s] + "m";
            }
        }
    }
}
