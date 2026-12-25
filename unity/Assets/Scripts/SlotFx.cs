using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 광산 슬롯 화면 연출 (유저 2026-12-12: "돌아가는 화면이 밋밋해서 잭팟이 기대가 안 됨") ----------
    //  · 릴이 진짜 띠처럼 위→아래로 굴러감 (위아래 칸이 살짝 보이고, 빠를 땐 잔상)
    //  · 시작: 레버 소리 + 살짝 뒤로 감았다가 가속. 멈출 땐 살짝 지나쳤다 "툭" 돌아옴
    //  · 리치: 앞 두 칸이 같으면 화면이 어두워지고 "잭팟 찬스!", 심장 소리, 마지막 릴이 점점 느려지며 질질 끌림
    //          짝 그림이 지나가는 게 보이고, 꽝이면 한 칸 모자라거나 한 칸 지나쳐서 멈춤 (아깝다!)
    //  · 꽝일 때도 가끔 바로 위/아래 칸에 짝 그림이 보임 (아깝다 느낌)
    //  · 결과: 잭팟이면 빛줄기·반짝이 폭발·창 흔들림·전구 무지개, 2개면 금빛 깜빡임
    //  · 도는 중에 돌리기 키를 한 번 더 누르면 빨리 멈춤 (리치는 못 건너뜀)
    //  결과 자체(RollSlot)는 돌리기 누를 때 이미 정해짐. 연출은 그 결과에 맞춰 띠 그림을 바꿔 끼움
    public static class SlotCfg
    {
        public const int StripN = 32;          // 릴 띠 칸 수
        public const float VMax = 24f;         // 최고 속도 (칸/초)
        public const float Accel = 90f;        // 가속
        public const float Windup = 0.12f;     // 시작할 때 살짝 뒤로 감는 시간
        public static readonly float[] StopAt = { 0.55f, 0.85f, 1.15f }; // 각 릴 멈추기 시작하는 때
        public const float Back = 0.9f;        // 멈출 때 살짝 지나쳤다 돌아오는 정도
        public const float ReachDur = 1.7f;    // 리치 때 마지막 릴 끄는 시간 (구리 리치)
        public const float ReachPer = 0.3f;    // 비싼 광석 리치일수록 이만큼씩 더 끌어서 두근두근 (다이아 = 3.2초)
        public const float ReachPow = 3f;      // 클수록 끝에서 더 천천히 기어감
        public const float NearPair = 0.4f;    // 꽝일 때 바로 옆 칸에 짝 그림이 보일 확률
    }

    public partial class Game
    {
        string[][] slStrip;
        readonly float[] slPos = new float[3], slVel = new float[3];
        readonly int[] slPh = new int[3]; // 0 멈춤 · 1 도는 중 · 2 멈추는 중
        readonly float[] slT0 = new float[3], slDur = new float[3], slFrom = new float[3], slTo = new float[3];
        readonly bool[] slReachMode = new bool[3];
        readonly float[] slLand = { -9f, -9f, -9f };
        bool slReach, slHurry, slNear;
        float slHurryT, slReachT0 = -9f, slResultT = -9f, slShake, slBeat;
        int slMax;
        class SlSpark { public Vector2 p, v; public float life, max, size; public Color col; }
        readonly List<SlSpark> slSparks = new List<SlSpark>();

        void SlotInit()
        {
            if (slStrip != null) return;
            slStrip = new string[3][];
            for (int i = 0; i < 3; i++)
            {
                slStrip[i] = new string[SlotCfg.StripN];
                for (int k = 0; k < SlotCfg.StripN; k++) slStrip[i][k] = U.Pick(DB.SlotSyms);
                slPos[i] = U.RI(0, SlotCfg.StripN - 1);
            }
        }

        static int SlIdx(int k) { int n = SlotCfg.StripN; return ((k % n) + n) % n; }
        string SlSym(int i, int k) { return slStrip[i][SlIdx(k)]; }
        void SlSet(int i, int k, string s) { slStrip[i][SlIdx(k)] = s; }
        static string SlNot(string a, string b = null)
        {
            for (int n = 0; n < 20; n++) { var s = U.Pick(DB.SlotSyms); if (s != a && s != b) return s; }
            return a == "cu" ? "ag" : "cu";
        }

        // 돌리기 시작 (DoSpin 이 부름)
        void SlotStart()
        {
            SlotInit();
            slHurry = false; slReach = false; slNear = false; slReachT0 = -9f; slResultT = -9f; slMax = 0; slBeat = 0f;
            for (int i = 0; i < 3; i++)
            {
                slPh[i] = 1; slVel[i] = 0f; slReachMode[i] = false; slLand[i] = -9f;
                int c = Mathf.RoundToInt(slPos[i]);
                for (int k = 3; k < SlotCfg.StripN - 3; k++) SlSet(i, c + k, U.Pick(DB.SlotSyms)); // 지금 보이는 칸 말고 새로 섞음
            }
            Snd.Lever(); slLeverT = T;
        }

        // 창이 강제로 닫힘 (판 끝 등): 릴 상태만 정리
        void SlotAbort() { slReach = false; for (int i = 0; i < 3; i++) { slPh[i] = 0; slVel[i] = 0f; slPos[i] = Mathf.Round(slPos[i]); if (slotRes != null) SlSet(i, Mathf.RoundToInt(slPos[i]), slotRes[i]); } }

        // 도는 중에 한 번 더 누르면 빨리 멈춤
        void SlotHurry() { if (!slHurry && !slReach) { slHurry = true; slHurryT = slotT; } }

        static float SlBackEase(float u) { float s = SlotCfg.Back, x = u - 1f; return 1f + (s + 1f) * x * x * x + s * x * x; }
        static float SlReachEase(float u) { return 1f - Mathf.Pow(1f - u, SlotCfg.ReachPow); }

        void SlBeginStop(int i, bool reach)
        {
            float v = Mathf.Max(slVel[i], 6f), p0 = slPos[i];
            float k = reach ? SlotCfg.ReachPow : 3f + SlotCfg.Back; // 시작 순간 속도가 지금 속도와 같게
            float d = reach ? v * SlReachDur() / k : v * 0.55f / k;
            int target = Mathf.CeilToInt(p0 + Mathf.Max(d, 4.2f)); // 지금 보이는 칸(±3)은 안 건드림
            slFrom[i] = p0; slTo[i] = target; slT0[i] = slotT; slDur[i] = (target - p0) * k / v;
            slReachMode[i] = reach; slPh[i] = 2;
            string res = slotRes[i];
            SlSet(i, target, res);
            if (reach)
            {
                string want = slotRes[0];
                for (int j = -8; j <= 2; j++) if (j != 0) SlSet(i, target + j, SlNot(want));
                SlSet(i, target - 3, want); SlSet(i, target - 6, want); // 짝 그림이 지나가는 게 보임 (두근)
                if (res != want)
                {
                    if (U.Chance(0.5f)) SlSet(i, target + 1, want); // 한 칸 모자라서 멈춤
                    else SlSet(i, target - 1, want);                 // 한 칸 지나쳐서 멈춤
                }
            }
            else if (i == 1 && res != slotRes[0] && U.Chance(SlotCfg.NearPair))
                SlSet(i, target + (U.Chance(0.5f) ? 1 : -1), slotRes[0]);
            else if (i == 2 && res != slotRes[0] && res != slotRes[1] && U.Chance(SlotCfg.NearPair))
                SlSet(i, target + (U.Chance(0.5f) ? 1 : -1), U.Chance(0.5f) ? slotRes[0] : slotRes[1]);
        }

        float SlReachDur() { return SlotCfg.ReachDur + SlotCfg.ReachPer * Mathf.Max(0, System.Array.IndexOf(DB.SlotSyms, slotRes[0])); }

        void SlLanded(int i)
        {
            slLand[i] = T; reelPop[i] = T;
            Snd.ReelStop(i);
            if (slReachMode[i]) { Snd.BigStop(); slShake = Mathf.Max(slShake, 6f); }
            if (i == 1 && slotRes[0] == slotRes[1])
            {
                slReach = true; slReachT0 = T; slBeat = 0.25f;
                Snd.Reach(); slShake = Mathf.Max(slShake, 4f);
            }
            if (slReachMode[i] && slotRes[2] != slotRes[0]) { slNear = true; Snd.NearMiss(); }
            reelsStopped = 0;
            for (int j = 0; j < 3; j++) if (slPh[j] == 0) reelsStopped++;
            if (reelsStopped == 3) { slReach = false; FinishSpin(); }
        }

        void UpdateSlotReels(float dt)
        {
            UpdateSlotFx(dt);
            if (!slotSpinning || slotRes == null) return;
            slotT += dt;
            bool tease = slotRes[0] == slotRes[1];
            int tick = -1;
            for (int i = 0; i < 3; i++)
            {
                float before = slPos[i];
                if (slPh[i] == 1)
                {
                    float st = slotT - i * 0.05f;
                    if (st < 0f) continue;
                    if (st < SlotCfg.Windup) slVel[i] = -3f;
                    else slVel[i] = Mathf.MoveTowards(Mathf.Max(0f, slVel[i]), SlotCfg.VMax, SlotCfg.Accel * dt);
                    slPos[i] += slVel[i] * dt;
                    bool go;
                    if (i == 2 && tease) go = slPh[0] == 0 && slPh[1] == 0; // 리치: 두 번째가 멈춰야 시작
                    else
                    {
                        float at = SlotCfg.StopAt[i];
                        if (slHurry) at = Mathf.Min(at, slHurryT + i * 0.12f);
                        go = slotT >= at && (i == 0 || slPh[i - 1] != 1);
                    }
                    if (go && slVel[i] > SlotCfg.VMax * 0.5f) SlBeginStop(i, i == 2 && tease);
                }
                else if (slPh[i] == 2)
                {
                    float u = Mathf.Clamp01((slotT - slT0[i]) / slDur[i]);
                    slPos[i] = slFrom[i] + (slTo[i] - slFrom[i]) * (slReachMode[i] ? SlReachEase(u) : SlBackEase(u));
                    if (dt > 0f) slVel[i] = (slPos[i] - before) / dt;
                    if (u >= 1f) { slPos[i] = slTo[i]; slVel[i] = 0f; slPh[i] = 0; SlLanded(i); if (!slotSpinning) return; }
                }
                if (slPh[i] != 0 && Mathf.Floor(slPos[i]) != Mathf.Floor(before)) tick = i;
            }
            if (tick >= 0)
            {
                if (slReachMode[tick] && slPh[tick] == 2)
                {
                    float u = Mathf.Clamp01((slotT - slT0[tick]) / slDur[tick]);
                    Snd.Tone(500f + u * 900f, 0.05f, 1, 0.22f); // 끌릴수록 높아지는 띠링
                }
                else Sfx.Tick();
            }
            // 리치: 심장 소리가 점점 빨라짐
            if (slReach && slPh[2] != 0)
            {
                slBeat -= dt;
                if (slBeat <= 0f)
                {
                    float u = slPh[2] == 2 ? Mathf.Clamp01((slotT - slT0[2]) / slDur[2]) : 0f;
                    slBeat = Mathf.Lerp(0.6f, 0.32f, u);
                    Snd.Heartbeat();
                }
            }
        }

        void UpdateSlotFx(float dt)
        {
            slShake = Mathf.MoveTowards(slShake, 0f, dt * 22f);
            for (int i = slSparks.Count - 1; i >= 0; i--)
            {
                var s = slSparks[i];
                s.life -= dt;
                if (s.life <= 0f) { slSparks.RemoveAt(i); continue; }
                s.v.y += 520f * dt; s.v *= 1f - 0.6f * dt;
                s.p += s.v * dt;
            }
        }

        void SlBurst(int n, Color c, float spd)
        {
            for (int i = 0; i < n && slSparks.Count < 220; i++)
            {
                float a = U.R(0f, Mathf.PI * 2f), v = U.R(spd * 0.35f, spd);
                Color col = U.Chance(0.4f) ? DB.Hex(0xffe066) : U.Chance(0.5f) ? Color.white : c;
                float life = U.R(0.7f, 1.5f);
                slSparks.Add(new SlSpark { p = new Vector2(U.R(-160f, 160f), U.R(-30f, 30f)), v = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v - 180f), life = life, max = life, size = U.R(4f, 11f), col = col });
            }
        }

        // FinishSpin 이 결과를 알려 줌
        void SlotResultFx(int max)
        {
            slMax = max; slResultT = T;
            if (max == 3) { slShake = 16f; SlBurst(90, DB.Ore(slotRes[0]).col, 520f); }
            else if (max == 2) { slShake = Mathf.Max(slShake, 5f); SlBurst(18, DB.Ore(slotRes[slotRes[0] == slotRes[2] ? 0 : 1]).col, 300f); }
        }

        // 창 흔들림 (DrawPanel 이 창 위치에 더함)
        Vector2 SlotShakeOfs()
        {
            if (slShake <= 0.01f) return Vector2.zero;
            return new Vector2((Mathf.PerlinNoise(T * 31f, 0.3f) - 0.5f) * 2f, (Mathf.PerlinNoise(0.7f, T * 29f) - 0.5f) * 2f) * slShake;
        }
        bool SlotDim { get { return panel == PanelType.Slot && slReach && slPh[2] != 0; } }

        // ---------- 그리기 ----------
        void DrawSlotMachine(Rect row)
        {
            SlotInit();
            if (Event.current.type != EventType.Repaint) return;
            const float rw = 128f, gap = 12f, rh = 176f, cell = 66f;
            float totalW = rw * 3 + gap * 2;
            Rect cab = new Rect(row.center.x - totalW / 2f - 22f, row.y + 8f, totalW + 44f, rh + 22f);
            float since = T - slResultT;
            bool jack = slMax == 3 && since < 4f, win2 = slMax == 2 && since < 1.6f;
            bool reachNow = slReach && slPh[2] != 0;

            // 잭팟 빛줄기
            if (jack) DrawSlotRays(cab.center, 420f, since);
            // 리치: 뒤에서 붉은 후광이 두근두근
            if (reachNow)
            {
                float pl = 0.5f + 0.5f * Mathf.Sin(T * 9f);
                Fill(new Rect(cab.x - 14, cab.y - 14, cab.width + 28, cab.height + 28), new Color(1f, 0.25f, 0.2f, 0.18f + 0.2f * pl), 30f);
            }
            // 기계 몸통
            Color rim = jack ? Color.HSVToRGB(Mathf.Repeat(T * 1.2f, 1f), 0.55f, 1f) : reachNow ? Color.Lerp(DB.Hex(0xff4a4a), DB.Hex(0xffd23c), Mathf.Repeat(T * 6f, 1f) < 0.5f ? 0f : 1f) : DB.Hex(0xffc93c);
            Fill(cab, rim, 22f);
            Fill(new Rect(cab.x + 4, cab.y + 4, cab.width - 8, cab.height - 8), DB.Hex(0x2a1640), 19f);
            DrawSlotBulbs(cab, jack, win2, reachNow);

            for (int i = 0; i < 3; i++)
            {
                Rect rr = new Rect(cab.x + 22f + i * (rw + gap), cab.y + 11f, rw, rh);
                DrawSlotReel(i, rr, cell, reachNow);
            }

            // 가운데 줄 (당첨선)
            float py = cab.y + 11f + rh / 2f;
            Color lc = reachNow ? new Color(1f, 0.35f, 0.3f, 0.75f) : new Color(1f, 0.82f, 0.3f, 0.55f);
            Fill(new Rect(cab.x + 16, py - 1.5f, cab.width - 32, 3f), lc);
            var arrow = St(sCenter, size: 22, col: rim);
            GUI.Label(new Rect(cab.x - 18, py - 15, 26, 30), "▶", arrow);
            GUI.Label(new Rect(cab.xMax - 8, py - 15, 26, 30), "◀", arrow);

            // 리치 / 아깝다 / 잭팟 글씨
            if (reachNow)
            {
                float pop = 1f + 0.08f * Mathf.Sin(T * 12f) + Mathf.Max(0f, 0.6f - (T - slReachT0)) * 1.2f;
                DrawSlotTag(new Vector2(cab.center.x, cab.y - 2f), DB.Ore(slotRes[0]).name + " " + L.T("잭팟 찬스!"), Mathf.Repeat(T * 5f, 1f) < 0.5f ? DB.Hex(0xff4a4a) : DB.Hex(0xffd23c), pop);
            }
            else if (slNear && since < 1.8f)
                DrawSlotTag(new Vector2(cab.center.x, cab.y - 2f), L.T("아깝다!"), DB.Hex(0x9ab0ff), 1f + Mathf.Max(0f, 0.3f - since) * 2f);
            else if (jack)
                DrawSlotTag(new Vector2(cab.center.x, cab.y - 2f), L.T("잭팟!") + " " + DB.Ore(slotRes[0]).name + " ×9", DB.Hex(0xffd23c), 1.15f + 0.08f * Mathf.Sin(T * 10f) + Mathf.Max(0f, 0.4f - since) * 3f);

            // 반짝이
            Vector2 c0 = cab.center;
            foreach (var s in slSparks)
            {
                float a = Mathf.Clamp01(s.life / s.max * 1.5f), sz = s.size * (0.5f + 0.5f * a);
                Fill(new Rect(c0.x + s.p.x - sz / 2f, c0.y + s.p.y - sz / 2f, sz, sz), new Color(s.col.r, s.col.g, s.col.b, a), sz / 2f);
            }
        }

        void DrawSlotReel(int i, Rect rr, float cell, bool reachNow)
        {
            bool lit = reelWin[i] && !slotSpinning;
            float fast = Mathf.Repeat(T * 6f, 1f) < 0.5f ? 0f : 1f;
            Color edge = DB.Hex(0x6a4a8a);
            if (lit) edge = Color.Lerp(CAccent, Color.white, 0.5f + 0.5f * Mathf.Sin(T * 10f));
            else if (reachNow && i < 2) edge = Color.Lerp(DB.Hex(0xffc93c), Color.white, 0.5f + 0.5f * Mathf.Sin(T * 8f));
            else if (reachNow && i == 2) edge = Color.Lerp(DB.Hex(0xff4a4a), DB.Hex(0xffd23c), fast);
            float th = lit || reachNow ? 4f : 3f;
            Fill(rr, edge, 12f);
            Rect inner = new Rect(rr.x + th, rr.y + th, rr.width - th * 2f, rr.height - th * 2f);
            Fill(inner, DB.Hex(0xfbf3df), 10f);

            GUI.BeginGroup(inner);
            float w = inner.width, h = inner.height, cy = h / 2f;
            // 당첨 칸 뒤에 빛
            if (lit) Fill(new Rect(6, cy - 34, w - 12, 68), new Color(1f, 0.8f, 0.25f, 0.35f + 0.25f * Mathf.Sin(T * 10f)), 14f);
            if (reachNow && i < 2) Fill(new Rect(6, cy - 34, w - 12, 68), new Color(1f, 0.8f, 0.25f, 0.3f), 14f);
            float pos = slPos[i], vel = slPh[i] == 0 ? 0f : Mathf.Abs(slVel[i]);
            float blur = Mathf.Clamp01((vel - 6f) / 14f);
            int k0 = Mathf.FloorToInt(pos) - 2;
            Color old = GUI.color;
            for (int k = k0; k <= k0 + 5; k++)
            {
                float y = cy + (pos - k) * cell;
                float off = (y - cy) / (h / 2f);
                if (Mathf.Abs(off) > 1.35f) continue;
                float sc = 1f - 0.22f * off * off, a = 1f - 0.5f * Mathf.Abs(off);
                string s = SlSym(i, k);
                var o = DB.Ore(s);
                var tex = OreIcon(s);
                float sz = 58f * sc;
                if (blur > 0.01f)
                    for (int g = 1; g <= 2; g++)
                    {
                        GUI.color = new Color(1f, 1f, 1f, a * 0.28f * blur / g);
                        DrawIcon(new Rect(w / 2f - sz / 2f, y - sz / 2f - g * vel * 0.011f * cell, sz, sz), tex, o.col, null);
                    }
                // 방금 멈춘 칸은 살짝 커졌다 돌아옴
                float pk = T - slLand[i];
                if (Mathf.Abs(off) < 0.3f && pk >= 0f && pk < 0.25f) sz *= 1f + 0.18f * Mathf.Sin(pk / 0.25f * Mathf.PI);
                if (lit && Mathf.Abs(off) < 0.3f) sz *= 1f + 0.06f * Mathf.Sin(T * 10f);
                GUI.color = new Color(1f, 1f, 1f, a * (1f - 0.35f * blur));
                DrawIcon(new Rect(w / 2f - sz / 2f, y - sz / 2f, sz, sz), tex, o.col, o.name.Substring(0, 1));
            }
            GUI.color = old;
            // 위아래 그늘 (둥근 통 느낌)
            for (int b = 0; b < 6; b++)
            {
                float al = 0.34f * (1f - b / 6f);
                Fill(new Rect(0, b * 7f, w, 7f), new Color(0.1f, 0.05f, 0.15f, al));
                Fill(new Rect(0, h - (b + 1) * 7f, w, 7f), new Color(0.1f, 0.05f, 0.15f, al));
            }
            // 방금 멈춤: 하얗게 번쩍
            float lk = T - slLand[i];
            if (lk >= 0f && lk < 0.2f) Fill(new Rect(0, 0, w, h), new Color(1f, 1f, 1f, 0.45f * (1f - lk / 0.2f)));
            GUI.EndGroup();

            // 멈추면 아래에 이름
            if (slPh[i] == 0)
            {
                var o = DB.Ore(SlSym(i, Mathf.RoundToInt(pos)));
                GUI.Label(new Rect(rr.x, rr.yMax + 4f, rr.width, 22f), o.name, St(sSmall, size: 15, align: TextAnchor.MiddleCenter, col: lit ? CAccent : (Color?)null));
            }
        }

        void DrawSlotBulbs(Rect cab, bool jack, bool win2, bool reach)
        {
            const int nx = 13, ny = 4;
            int total = (nx + ny) * 2, j = 0;
            for (int side = 0; side < 4; side++)
            {
                int n = side % 2 == 0 ? nx : ny;
                for (int q = 0; q < n; q++, j++)
                {
                    float f = (q + 0.5f) / n;
                    Vector2 p;
                    if (side == 0) p = new Vector2(Mathf.Lerp(cab.x + 16, cab.xMax - 16, f), cab.y + 1);
                    else if (side == 1) p = new Vector2(cab.xMax - 1, Mathf.Lerp(cab.y + 20, cab.yMax - 20, f));
                    else if (side == 2) p = new Vector2(Mathf.Lerp(cab.xMax - 16, cab.x + 16, f), cab.yMax - 1);
                    else p = new Vector2(cab.x + 1, Mathf.Lerp(cab.yMax - 20, cab.y + 20, f));
                    bool on; Color c;
                    if (jack) { on = true; c = Color.HSVToRGB(Mathf.Repeat(j / (float)total * 2f + T * 1.5f, 1f), 0.6f, 1f); }
                    else if (reach) { on = ((int)(T * 10f) + j) % 2 == 0; c = j % 2 == 0 ? DB.Hex(0xff4a4a) : DB.Hex(0xffd23c); }
                    else if (win2) { on = (int)(T * 7f) % 2 == 0; c = DB.Hex(0xffe066); }
                    else if (slotSpinning) { on = (j + (int)(T * 16f)) % 3 == 0; c = DB.Hex(0xfff0a8); }
                    else { on = (j + (int)(T * 4f)) % 4 == 0; c = DB.Hex(0xfff0a8); }
                    if (on) Fill(new Rect(p.x - 8, p.y - 8, 16, 16), new Color(c.r, c.g, c.b, 0.3f), 8f);
                    Fill(new Rect(p.x - 4.5f, p.y - 4.5f, 9, 9), on ? c : new Color(0.35f, 0.25f, 0.2f, 1f), 4.5f);
                }
            }
        }

        void DrawSlotRays(Vector2 c, float len, float t)
        {
            float a = Mathf.Clamp01(1.3f - t / 4f) * Mathf.Clamp01(t * 6f);
            Matrix4x4 m = GUI.matrix;
            for (int j = 0; j < 12; j++)
            {
                GUIUtility.RotateAroundPivot(j * 30f + T * 35f, c);
                Fill(new Rect(c.x - 16f, c.y - len, 32f, len), new Color(1f, 0.85f, 0.3f, (j % 2 == 0 ? 0.26f : 0.14f) * a));
                GUI.matrix = m;
            }
        }

        void DrawSlotTag(Vector2 c, string text, Color col, float scale)
        {
            var st = St(sTitle, size: Mathf.RoundToInt(26 * scale), align: TextAnchor.MiddleCenter, col: col);
            Vector2 sz = st.CalcSize(Tmp(text));
            Rect r = new Rect(c.x - sz.x / 2f - 18f, c.y - sz.y / 2f - 2f, sz.x + 36f, sz.y + 4f);
            Fill(r, new Color(0.08f, 0.03f, 0.12f, 0.92f), r.height / 2f);
            GUI.Label(r, text, st);
        }
    }
}
