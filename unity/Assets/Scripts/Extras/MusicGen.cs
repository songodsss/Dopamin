using System;
using System.Collections.Generic;

namespace Dopamin
{
    // ---------- 배경음악 작곡기 (코드로 합성) ----------
    // 음원 파일 없이 코드로 곡을 만들어서 저작권 걱정이 없음.
    // 곡마다 4~16마디짜리 반복 구간을 만들고, 끝 → 처음이 자연스럽게 이어지게(잔향도 처음으로 감김) 만듦.
    // Unity API 를 안 쓰는 순수 계산이라 백그라운드 스레드에서 돌림 (게임이 안 멈춤). Music.cs 가 재생.
    //
    // 곡 목록: home(홈) town(마을) waste(황무지) lounge(베팅 라운지) tension(기지 위험)
    //          mine / shop / lab / launch (건물 안)
    public static class MusicGen
    {
        public const int Rate = 22050;
        public static readonly string[] Ids = { "home", "town", "waste", "lounge", "tension", "mine", "shop", "lab", "launch" };

        // 악기
        const int PLUCK = 0, BASS = 1, PAD = 2, BELL = 3, EP = 4, LEAD = 5, VIBE = 6, SUB = 7;
        const int KICK = 10, SNARE = 11, HAT = 12, SHAKER = 13, RIM = 14, CLINK = 15;
        // 박진감용 (2026-12-09): 신스 스탭/리드/아르페지오, 박수, 심벌, 탐, 상승음
        const int STAB = 20, SAWLEAD = 21, ARP = 22, CLAP = 23, CRASH = 24, TOM = 25, RISER = 26, OHAT = 27;
        // 일렉기타 (2026-12-10 유저: "일렉기타 나오는 것도 가능한가"): 줄 튕김(카플러스-스트롱) → 기타 버스에서 한꺼번에 찌그러뜨림(디스토션) + 앰프 스피커 느낌 필터
        const int GTR = 28, GMUTE = 29;
        static bool IsDrum(int ins) { return (ins >= KICK && ins <= RIM) || ins == CLAP || ins == CRASH || ins == TOM || ins == RISER || ins == OHAT; }

        class Song
        {
            public float[] dry, wet, drm, duck, gtr;
            public int n;
            public float pump;
            public float drive = 14f, gtrVol = 1f; // 기타 찌그러짐 정도 / 크기       // 킥이 칠 때 나머지 소리가 쑥 눌렸다 올라오는 양 (펌핑) 0~1
            public double beat;      // 1박 길이(초)
            public Random rnd;
            public Song(double bpm, int bars, int seed)
            {
                beat = 60.0 / bpm;
                n = (int)(bars * 4 * beat * Rate);
                dry = new float[n]; wet = new float[n]; drm = new float[n]; duck = new float[n]; gtr = new float[n];
                for (int i = 0; i < n; i++) duck[i] = 1f;
                rnd = new Random(seed);
            }
            public double R() { return rnd.NextDouble(); }
        }

        static double Mf(double midi) { return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0); }
        const double TAU = Math.PI * 2.0;

        // 음표 하나 (시작 박, 길이 박, 음높이 midi, 볼륨, 악기, 잔향 보내기 양)
        static void Note(Song s, double b0, double len, double midi, float vol, int ins, float send = 0.2f)
        {
            double f = Mf(midi), dur = len * s.beat;
            double rel; double tail;
            switch (ins)
            {
                case PAD: rel = 0.9; break;
                case BELL: case VIBE: rel = 0.6; break;
                case KICK: case SNARE: case HAT: case SHAKER: case RIM: case CLINK: case CLAP: case CRASH: case TOM: case RISER: case OHAT: rel = 0.05; break;
                case STAB: rel = 0.08; break;
                case GTR: rel = 0.12; break;
                case GMUTE: rel = 0.03; break;
                default: rel = 0.12; break;
            }
            tail = dur + rel * 5.0;
            if (ins == BELL) tail = Math.Max(tail, 3.0);
            if (ins == VIBE || ins == EP || ins == PLUCK) tail = Math.Max(tail, 1.6);
            if (ins == KICK) tail = 0.45; if (ins == SNARE) tail = 0.3; if (ins == HAT) tail = 0.12; if (ins == SHAKER) tail = 0.15; if (ins == RIM) tail = 0.08; if (ins == CLINK) tail = 0.5;
            if (ins == CLAP) tail = 0.35; if (ins == CRASH) tail = 2.0; if (ins == TOM) tail = 0.5; if (ins == RISER) tail = dur; if (ins == OHAT) tail = 0.4;
            if (ins == GMUTE) tail = Math.Min(tail, 0.35);
            int len_ = (int)(tail * Rate), s0 = (int)(b0 * s.beat * Rate);
            double ph = 0, ph2 = 0, ph3 = 0; float lp = 0f, lp2 = 0f, prevN = 0f;
            var nr = new Random((int)(b0 * 1000) ^ (int)(midi * 7919) ^ ins);
            float[] ks = null; int ksN = 0, ksI = 0;
            if (ins == GTR || ins == GMUTE)
            {
                ksN = Math.Max(2, (int)Math.Round(Rate / f));
                ks = new float[ksN];
                float l = 0f;
                for (int k = 0; k < ksN; k++) { l += ((float)(nr.NextDouble() * 2 - 1) - l) * (ins == GMUTE ? 0.35f : 0.7f); ks[k] = l; }
            }
            for (int i = 0; i < len_; i++)
            {
                double t = (double)i / Rate;
                double relEnv = t > dur ? Math.Exp(-(t - dur) / rel) : 1.0;
                double v;
                switch (ins)
                {
                    case PLUCK:
                        ph += f / Rate;
                        v = (Math.Sin(TAU * ph) + 0.45 * Math.Sin(TAU * 2 * ph) * Math.Exp(-t * 6) + 0.2 * Math.Sin(TAU * 3 * ph) * Math.Exp(-t * 10))
                            * Math.Exp(-t * 4.0) * Math.Min(1.0, t / 0.003) * relEnv;
                        break;
                    case BASS:
                        ph += f / Rate;
                        {
                            double x = ph - Math.Floor(ph);
                            double tri = 1.0 - 4.0 * Math.Abs(x - 0.5);
                            v = (0.55 * Math.Sin(TAU * ph) + 0.35 * tri + 0.15 * Math.Sin(TAU * 2 * ph) * Math.Exp(-t * 8))
                                * Math.Min(1.0, t / 0.006) * (0.6 + 0.4 * Math.Exp(-t * 3)) * relEnv;
                        }
                        break;
                    case SUB:
                        ph += f / Rate;
                        v = Math.Sin(TAU * ph) * Math.Min(1.0, t / 0.4) * relEnv;
                        break;
                    case PAD:
                        {
                            double vib = 1.0 + 0.002 * Math.Sin(TAU * 4.5 * t);
                            ph += f * vib / Rate; ph2 += f * 1.006 / Rate;
                            double a = 0;
                            for (int k = 1; k <= 6; k++) a += (Math.Sin(TAU * k * ph) + Math.Sin(TAU * k * ph2)) / (k * 1.3);
                            double raw = a * 0.35 * Math.Min(1.0, t / 0.45) * relEnv;
                            lp += (float)((raw - lp) * 0.18); // 부드럽게
                            v = lp;
                        }
                        break;
                    case BELL:
                        ph += f / Rate;
                        v = Math.Sin(TAU * ph + 2.2 * Math.Exp(-t * 3.0) * Math.Sin(TAU * 3.5 * ph)) * Math.Exp(-t * 1.7) * Math.Min(1.0, t / 0.002);
                        break;
                    case VIBE:
                        ph += f / Rate;
                        v = Math.Sin(TAU * ph + 0.7 * Math.Exp(-t * 6.0) * Math.Sin(TAU * 4.0 * ph)) * Math.Exp(-t * 1.6) * (1.0 + 0.25 * Math.Sin(TAU * 5.5 * t)) * Math.Min(1.0, t / 0.003) * relEnv;
                        break;
                    case EP:
                        ph += f / Rate;
                        v = Math.Sin(TAU * ph + 1.4 * Math.Exp(-t * 3.5) * Math.Sin(TAU * ph)) * Math.Exp(-t * 1.3) * Math.Min(1.0, t / 0.004) * relEnv;
                        break;
                    case LEAD:
                        {
                            double vib = 1.0 + (t > 0.18 ? 0.006 * Math.Sin(TAU * 5.5 * t) : 0.0);
                            ph += f * vib / Rate;
                            double a = Math.Sin(TAU * ph) + Math.Sin(TAU * 3 * ph) / 3.0 * 0.7 + Math.Sin(TAU * 5 * ph) / 5.0 * 0.5;
                            double raw = a * Math.Min(1.0, t / 0.015) * (0.75 + 0.25 * Math.Exp(-t * 4)) * relEnv;
                            lp += (float)((raw - lp) * 0.35);
                            v = lp;
                        }
                        break;
                    case KICK:
                        ph += (48.0 + 110.0 * Math.Exp(-t * 28.0)) / Rate;
                        v = Math.Sin(TAU * ph) * Math.Exp(-t * 9.0) * 1.2;
                        break;
                    case SNARE:
                        {
                            float nz = (float)(nr.NextDouble() * 2 - 1);
                            lp += (nz - lp) * 0.5f;
                            ph += 185.0 / Rate;
                            v = lp * Math.Exp(-t * 16.0) * 0.8 + Math.Sin(TAU * ph) * Math.Exp(-t * 25.0) * 0.4;
                        }
                        break;
                    case HAT: case SHAKER:
                        {
                            float nz = (float)(nr.NextDouble() * 2 - 1);
                            float hp = nz - prevN; prevN = nz; // 고음만
                            v = hp * Math.Exp(-t * (ins == HAT ? 55.0 : 30.0)) * (ins == SHAKER ? Math.Min(1.0, t / 0.015) : 1.0) * 0.3;
                        }
                        break;
                    case RIM:
                        ph += 1700.0 / Rate;
                        v = Math.Sin(TAU * ph) * Math.Exp(-t * 60.0);
                        break;
                    case STAB: // 톱니 3겹 + 필터가 닫히는 '짠' 소리
                    case SAWLEAD: // 톱니 3겹 리드 (길게)
                        {
                            double vib = ins == SAWLEAD && t > 0.15 ? 1.0 + 0.005 * Math.Sin(TAU * 5.8 * t) : 1.0;
                            ph += f * vib / Rate; ph2 += f * vib * 1.0071 / Rate; ph3 += f * vib * 0.9932 / Rate;
                            double a = (ph - Math.Floor(ph)) + (ph2 - Math.Floor(ph2)) + (ph3 - Math.Floor(ph3)) - 1.5;
                            double cut = ins == STAB ? 0.06 + 0.5 * Math.Exp(-t * 9.0) : 0.22 + 0.18 * Math.Exp(-t * 3.0);
                            lp += (float)((a - lp) * cut); lp2 += (lp - lp2) * (float)cut;
                            double env = ins == STAB ? Math.Exp(-t * 3.0) : (0.8 + 0.2 * Math.Exp(-t * 5));
                            v = lp2 * 0.8 * env * Math.Min(1.0, t / 0.004) * relEnv;
                        }
                        break;
                    case ARP: // 네모파 짧게 '띡띡'
                        {
                            ph += f / Rate;
                            double sq = (ph - Math.Floor(ph)) < 0.5 ? 1.0 : -1.0;
                            lp += (float)((sq - lp) * (0.12 + 0.4 * Math.Exp(-t * 14.0)));
                            v = lp * 0.6 * Math.Exp(-t * 7.0) * Math.Min(1.0, t / 0.002) * relEnv;
                        }
                        break;
                    case CLAP:
                        {
                            float nz = (float)(nr.NextDouble() * 2 - 1);
                            lp += (nz - lp) * 0.45f; float bp = lp - lp2; lp2 += (lp - lp2) * 0.08f;
                            double env = t < 0.03 ? Math.Exp(-((t % 0.01) * 300.0)) : Math.Exp(-(t - 0.03) * 18.0);
                            v = bp * env * 1.6;
                        }
                        break;
                    case CRASH:
                        {
                            float nz = (float)(nr.NextDouble() * 2 - 1);
                            float hp = nz - prevN; prevN = nz;
                            lp += (hp - lp) * 0.6f;
                            v = lp * Math.Exp(-t * 2.2) * 0.32;
                        }
                        break;
                    case OHAT:
                        {
                            float nz = (float)(nr.NextDouble() * 2 - 1);
                            float hp = nz - prevN; prevN = nz;
                            v = hp * Math.Exp(-t * 12.0) * 0.25;
                        }
                        break;
                    case TOM:
                        ph += (f + f * 1.2 * Math.Exp(-t * 20.0)) / Rate;
                        v = Math.Sin(TAU * ph) * Math.Exp(-t * 8.0);
                        break;
                    case RISER: // 쉬이익 올라가는 소리 (다음 구간 직전)
                        {
                            float nz = (float)(nr.NextDouble() * 2 - 1);
                            double k = Math.Min(1.0, t / Math.Max(0.01, dur));
                            lp += (float)((nz - lp) * (0.02 + 0.55 * k * k));
                            float hp = lp - lp2; lp2 += (lp - lp2) * 0.05f;
                            v = hp * k * k * 0.7;
                        }
                        break;
                    case GTR: case GMUTE:
                        {
                            int j = ksI, j2 = (ksI + 1) % ksN;
                            float y = ks[j];
                            float damp = ins == GMUTE ? 0.985f : 0.9985f;
                            ks[j] = (ks[j] * 0.5f + ks[j2] * 0.5f) * damp;
                            ksI = j2;
                            v = y * Math.Min(1.0, t / 0.002) * relEnv;
                        }
                        break;
                    default: // CLINK: 금속 쨍 (광산)
                        ph += f / Rate;
                        v = (Math.Sin(TAU * ph) + 0.6 * Math.Sin(TAU * 2.76 * ph) + 0.4 * Math.Sin(TAU * 5.4 * ph)) * Math.Exp(-t * 9.0) * 0.5;
                        break;
                }
                int idx = (s0 + i) % s.n;
                float o = (float)v * vol;
                if (ins == GTR || ins == GMUTE) { s.gtr[idx] += o; continue; } // 리버브는 기타 버스 처리 뒤에 따로
                if (IsDrum(ins)) s.drm[idx] += o; else s.dry[idx] += o;
                s.wet[idx] += o * send;
            }
            // 킥 → 펌핑 (나머지 소리를 잠깐 눌렀다 놓음)
            if (ins == KICK && s.pump > 0f)
            {
                int dn = (int)(Math.Min(0.6, s.beat * 0.95) * Rate);
                for (int i = 0; i < dn; i++)
                {
                    double t = (double)i / Rate;
                    double g = t < 0.006 ? t / 0.006 : 1.0;
                    float d = 1f - s.pump * (float)(g * Math.Pow(1.0 - (double)i / dn, 2.2));
                    int idx = (s0 + i) % s.n;
                    if (d < s.duck[idx]) s.duck[idx] = d;
                }
            }
        }

        static void Chord(Song s, double b0, double len, int[] notes, float vol, int ins, float send = 0.3f, double strum = 0)
        {
            for (int i = 0; i < notes.Length; i++) Note(s, b0 + i * strum, len, notes[i], vol, ins, send);
        }

        static int[] C(int root, params int[] iv)
        {
            var r = new int[iv.Length];
            for (int i = 0; i < iv.Length; i++) r[i] = root + iv[i];
            return r;
        }
        static readonly int[] MAJ7 = { 0, 4, 7, 11 }, MIN7 = { 0, 3, 7, 10 }, DOM7 = { 0, 4, 7, 10 }, MAJ = { 0, 4, 7 }, MIN = { 0, 3, 7 }, SIX = { 0, 4, 7, 9 }, SUS = { 0, 5, 7, 10 };

        static int Pick(Song s, int[] a) { return a[s.rnd.Next(a.Length)]; }

        // 가까운 음계 음으로
        static int Snap(int m, int[] scale)
        {
            int best = m, bd = 99;
            for (int o = -2; o <= 8; o++)
                foreach (var d in scale)
                {
                    int c = o * 12 + d, dd = Math.Abs(c - m);
                    if (dd < bd) { bd = dd; best = c; }
                }
            return best;
        }

        // 멜로디: 박마다 화음 음 위주, 그 사이는 음계로 걷기
        static void Melody(Song s, int bar0, int bars, Func<int, int[]> chordAt, int[] scale, int center, int ins, float vol, float send, double[][] rhythms, bool swing = false)
        {
            int cur = center;
            for (int b = bar0; b < bar0 + bars; b++)
            {
                var rh = rhythms[s.rnd.Next(rhythms.Length)];
                var ch = chordAt(b);
                for (int i = 0; i < rh.Length; i += 2)
                {
                    double pos = rh[i], len = rh[i + 1];
                    bool strong = Math.Abs(pos - Math.Round(pos)) < 0.01 && ((int)Math.Round(pos)) % 2 == 0;
                    if (strong)
                    {
                        // 화음 음 중 가까운 것
                        int best = cur, bd = 99;
                        foreach (var c in ch) for (int o = -2; o <= 3; o++) { int m = c % 12 + o * 12 + 12 * (center / 12); int dd = Math.Abs(m - cur); if (dd < bd && Math.Abs(m - center) <= 9) { bd = dd; best = m; } }
                        cur = best;
                    }
                    else
                    {
                        int step = s.rnd.Next(5) - 2; if (step == 0) step = s.R() < 0.5 ? 1 : -1;
                        cur = Snap(cur + step * 2, scale);
                        if (cur > center + 9) cur -= 5; if (cur < center - 7) cur += 5;
                        cur = Snap(cur, scale);
                    }
                    double p = pos;
                    if (swing && Math.Abs(p - Math.Floor(p) - 0.5) < 0.01) p = Math.Floor(p) + 0.66;
                    Note(s, b * 4 + p, len, cur, vol * (float)(0.85 + 0.3 * s.R()), ins, send);
                }
            }
        }

        // 잔향 (Freeverb 축소판). 반복 구간을 두 번 돌려서 끝의 잔향이 처음으로 이어지게
        static float[] Reverb(float[] x, float room, float damp)
        {
            int n = x.Length;
            int[] cd = { 1116, 1188, 1277, 1356 }; int[] ad = { 556, 441 };
            var y = new float[n];
            var cb = new float[4][]; var ci = new int[4]; var cl = new float[4];
            for (int k = 0; k < 4; k++) cb[k] = new float[cd[k] / 2];
            var ab = new float[2][]; var ai = new int[2];
            for (int k = 0; k < 2; k++) ab[k] = new float[ad[k] / 2];
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    float inp = x[i] * 0.25f, o = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float b = cb[k][ci[k]];
                        cl[k] = b * (1 - damp) + cl[k] * damp;
                        cb[k][ci[k]] = inp + cl[k] * room;
                        ci[k] = (ci[k] + 1) % cb[k].Length;
                        o += b;
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float b = ab[k][ai[k]];
                        float v = -o + b;
                        ab[k][ai[k]] = o + b * 0.5f;
                        ai[k] = (ai[k] + 1) % ab[k].Length;
                        o = v;
                    }
                    if (pass == 1) y[i] = o;
                }
            return y;
        }

        // 기타 버스: 낮은 웅웅 깎기 → 세게 찌그러뜨리기 → 앰프 스피커처럼 높은 치찰음 깎기 → 노래에 섞기
        static void GuitarBus(Song s)
        {
            bool any = false;
            for (int i = 0; i < s.n; i += 64) if (s.gtr[i] != 0f) { any = true; break; }
            if (!any) return;
            float hpX = 0f, hpY = 0f, l1 = 0f, l2 = 0f, l3 = 0f;
            for (int pass = 0; pass < 2; pass++) // 두 바퀴: 이음새에서 필터가 끊기지 않게
                for (int i = 0; i < s.n; i++)
                {
                    float x = s.gtr[i];
                    hpY = 0.985f * (hpY + x - hpX); hpX = x;                   // 저음 깎기 (약 50Hz)
                    float d = (float)Math.Tanh(hpY * s.drive);                  // 디스토션
                    d = 0.75f * d + 0.25f * (float)Math.Tanh(d * 3f);
                    l1 += (d - l1) * 0.42f; l2 += (l1 - l2) * 0.42f; l3 += (l2 - l3) * 0.6f; // 스피커 (약 3~4kHz 위 깎기)
                    float y = l3 * 0.21f * s.gtrVol;
                    if (pass == 1) { s.dry[i] += y; s.wet[i] += y * 0.12f; }
                }
        }

        static float[] Mix(Song s, float wetAmt, float room = 0.84f)
        {
            GuitarBus(s);
            var rv = Reverb(s.wet, room, 0.3f);
            var o = new float[s.n];
            double sum = 0;
            for (int i = 0; i < s.n; i++) { o[i] = (s.dry[i] + rv[i] * wetAmt) * s.duck[i] + s.drm[i]; sum += o[i] * o[i]; }
            // 곡마다 비슷한 크기로 맞춤 (RMS) + 부드럽게 눌러서 찢어지지 않게
            double rms = Math.Sqrt(sum / s.n);
            float g = rms > 1e-6 ? (float)(0.15 / rms) : 1f;
            for (int i = 0; i < s.n; i++) o[i] = (float)Math.Tanh(o[i] * g * 1.1) * 0.92f;
            return o;
        }

        public static float[] Render(string id)
        {
            switch (id)
            {
                case "home": return Home();
                case "town": return Town();
                case "waste": return Waste();
                case "lounge": return Lounge();
                case "tension": return Tension();
                case "mine": return Interior(3, 45, false, 0, 86);
                case "shop": return Interior(4, 48, false, 1, 92);
                case "lab": return Interior(5, 53, false, 2, 96);
                case "launch": return Interior(6, 50, true, 3, 104);
            }
            return Town();
        }

        // ===== 박진감 공통 부품 (2026-12-09: "브금이 너무 박진감이 없어" → 전부 빠르고 꽉 차게) =====

        // 음계 위에서 steps 칸 이동
        static int Step(int m, int steps, int[] scale)
        {
            int cur = Snap(m, scale);
            int dir = steps > 0 ? 1 : -1;
            for (int k = 0; k < Math.Abs(steps); k++)
            {
                int x = cur + dir;
                while (Snap(x, scale) != x) x += dir;
                cur = x;
            }
            return cur;
        }

        static int Near(int[] ch, int center)
        {
            int best = center, bd = 99;
            foreach (var c in ch) for (int o = -3; o <= 4; o++) { int m = c % 12 + o * 12; int dd = Math.Abs(m - center); if (dd < bd) { bd = dd; best = m; } }
            return best;
        }

        static readonly double[][] HookRhy =
        {
            new double[] { 0, 0.5, 0.5, 0.5, 1, 0.5, 1.5, 1, 2.5, 0.5, 3, 1 },
            new double[] { 0, 0.75, 0.75, 0.75, 1.5, 0.5, 2, 0.5, 2.5, 1.5 },
            new double[] { 0, 0.5, 0.75, 0.25, 1, 0.5, 1.5, 0.5, 2, 1, 3, 0.5, 3.5, 0.5 },
            new double[] { 0.5, 0.5, 1, 0.5, 1.5, 0.5, 2, 0.75, 2.75, 1.25 },
        };

        // 귀에 남는 멜로디: 1마디짜리 동기(A/B)를 만들어 A A B A' 로 반복하고, 화음 따라 높이를 옮김
        static void Hook(Song s, int bar0, int bars, Func<int, int[]> chordAt, int[] scale, int center, int ins, float vol, float send, int seed)
        {
            var r = new Random(seed);
            Func<double[][]> mk = () =>
            {
                var rh = HookRhy[r.Next(HookRhy.Length)];
                int cnt = rh.Length / 2;
                var notes = new double[cnt][];
                int deg = 0;
                for (int i = 0; i < cnt; i++)
                {
                    notes[i] = new double[] { rh[i * 2], rh[i * 2 + 1], deg };
                    int mv = r.Next(5) - 2; if (mv == 0) mv = r.NextDouble() < 0.5 ? 2 : -1;
                    deg = Math.Max(-2, Math.Min(5, deg + mv));
                }
                return notes;
            };
            var A = mk(); var B = mk();
            for (int k = 0; k < bars; k++)
            {
                int b = bar0 + k;
                var ch = chordAt(b);
                int bse = Near(ch, center);
                int ph = k % 4;
                var m = ph == 2 ? B : A;
                for (int i = 0; i < m.Length; i++)
                {
                    double pos = m[i][0], len = m[i][1];
                    int deg = (int)m[i][2];
                    if (ph == 3 && i == m.Length - 1) { Note(s, b * 4 + pos, Math.Max(len, 1.0), Near(ch, center + 4), vol, ins, send); continue; }
                    Note(s, b * 4 + pos, len * 0.92, Step(bse, deg, scale), vol * (i == 0 ? 1.1f : 0.95f), ins, send);
                }
            }
        }

        // 쿵쿵쿵쿵 + 박수 + 하이햇 (한 마디)
        static void Beat(Song s, int b, float k, bool clap, bool ohat, bool hat16)
        {
            for (int q = 0; q < 4; q++) Note(s, b * 4 + q, 0.4, 0, k, KICK, 0f);
            if (clap) { Note(s, b * 4 + 1, 0.3, 0, k * 0.55f, CLAP, 0.25f); Note(s, b * 4 + 3, 0.3, 0, k * 0.55f, CLAP, 0.25f); }
            if (ohat) for (int q = 0; q < 4; q++) Note(s, b * 4 + q + 0.5, 0.2, 0, 0.16f, OHAT, 0.05f);
            if (hat16) for (int x = 0; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.1, 0, x % 2 == 1 ? 0.07f : 0.04f, HAT, 0f);
        }

        // 다음 구간 직전 '두두두두 쉬이익' + 다음 마디 첫 박 '챙'
        static void Fill(Song s, int b, float vol, bool riser = true)
        {
            for (int x = 8; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.2, 0, vol * (0.45f + 0.55f * (x - 8) / 7f), SNARE, 0.2f);
            if (riser) Note(s, b * 4, 4, 0, vol * 0.9f, RISER, 0.3f);
            Note(s, b * 4 + 4, 1, 0, vol * 1.1f, CRASH, 0.35f);
        }

        // 통통 튀는 엇박 베이스 (EDM 식: 엇박에 세게)
        static void OffBass(Song s, int b, int r, float vol)
        {
            for (int q = 0; q < 4; q++)
            {
                Note(s, b * 4 + q + 0.5, 0.42, r, vol, BASS, 0f);
                Note(s, b * 4 + q + 0.75, 0.2, r + 12, vol * 0.45f, BASS, 0f);
            }
        }

        static void Arp16(Song s, int b, int[] ch, int up, float vol, int[] pat)
        {
            for (int x = 0; x < 16; x++)
            {
                int p = pat[x % pat.Length];
                Note(s, b * 4 + x * 0.25, 0.22, ch[p % ch.Length] + up + (p >= ch.Length ? 12 : 0), vol * (x % 4 == 0 ? 1.15f : 0.9f), ARP, 0.3f);
            }
        }

        static void Stabs(Song s, int b, int[] ch, int up, float vol, double[] at)
        {
            foreach (var p in at) Chord(s, b * 4 + p, 0.35, C(up, ch), vol, STAB, 0.3f);
        }

        // 파워코드 (근음 + 5도 + 옥타브), 살짝 긁듯이
        static void Power(Song s, double b0, double len, int root, float vol, bool mute)
        {
            int ins = mute ? GMUTE : GTR;
            Note(s, b0, len, root, vol, ins);
            Note(s, b0 + 0.012, len, root + 7, vol * 0.85f, ins);
            if (!mute) Note(s, b0 + 0.024, len, root + 12, vol * 0.6f, ins);
        }
        static int GRoot(int[] ch) { int r = ch[0] % 12 + 40; if (r > 47) r -= 12; return r; } // 기타 저음 줄 (E2~B2)

        // 기타 리프 한 마디. style 0: 8분 칙칙 + 박마다 쾅 / 1: 16분 칙칙칙칙 (빠른 메탈) / 2: 쾅—쾅 길게 (넓은 느낌)
        static void Riff(Song s, int b, int[] ch, int style, float vol)
        {
            int r = GRoot(ch);
            if (style == 0)
            {
                Power(s, b * 4, 0.7, r, vol, false);
                for (int e = 2; e < 8; e++) if (e != 5) Power(s, b * 4 + e * 0.5, 0.25, r, vol * 0.8f, true);
                Power(s, b * 4 + 2.5, 0.5, r, vol, false);
            }
            else if (style == 1)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool acc = x == 0 || x == 6 || x == 12;
                    if (acc) Power(s, b * 4 + x * 0.25, 0.45, r, vol, false);
                    else if (x != 7 && x != 13) Power(s, b * 4 + x * 0.25, 0.15, r, vol * 0.75f, true);
                }
            }
            else
            {
                Power(s, b * 4, 1.9, r, vol, false);
                Power(s, b * 4 + 2.5, 1.4, r, vol * 0.9f, false);
            }
        }

        // ---- 홈: 두근두근 설레는 곡 (112 BPM, C장조) ----
        static float[] Home()
        {
            var s = new Song(112, 16, 101); s.pump = 0.3f;
            int[][] prog = { C(48, MAJ7), C(43, SIX), C(45, MIN7), C(41, MAJ7), C(48, MAJ7), C(43, SIX), C(41, MAJ7), C(43, SUS),
                             C(45, MIN7), C(41, MAJ7), C(48, MAJ), C(43, MAJ), C(45, MIN7), C(41, MAJ7), C(38, MIN7), C(43, DOM7) };
            int[] penta = { 0, 2, 4, 7, 9 };
            int[] pat = { 0, 1, 2, 3, 4, 3, 2, 1 };
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b]; int r = ch[0] % 12 + 36;
                Chord(s, b * 4, 4, C(12, ch), 0.06f, PAD, 0.55f);
                Arp16(s, b, ch, 24, 0.045f, pat);
                if (b < 4) { Note(s, b * 4, 4, r, 0.25f, BASS, 0.05f); continue; }
                Beat(s, b, 0.42f, true, b >= 8, b >= 8);
                OffBass(s, b, r, 0.26f);
                if (b >= 8) Stabs(s, b, ch, 12, 0.04f, new[] { 0.0, 0.75, 1.5, 2.5 });
            }
            Note(s, 0, 1, 0, 0.35f, CRASH, 0.4f);
            Fill(s, 3, 0.25f); Fill(s, 7, 0.3f); Fill(s, 15, 0.25f, false);
            Hook(s, 4, 4, b => prog[b], penta, 72, BELL, 0.07f, 0.45f, 11);
            Hook(s, 8, 8, b => prog[b], penta, 74, SAWLEAD, 0.08f, 0.3f, 12);
            return Mix(s, 0.45f, 0.84f);
        }

        // ---- 마을: 신나고 꽉 찬 댄스곡 (128 BPM, F장조) ----
        static float[] Town()
        {
            var s = new Song(128, 16, 202); s.pump = 0.45f;
            int[][] prog = { C(53, MAJ), C(48, MAJ), C(50, MIN), C(46, MAJ), C(53, MAJ), C(48, MAJ), C(46, MAJ), C(48, MAJ),
                             C(50, MIN), C(46, MAJ), C(53, MAJ), C(48, MAJ), C(50, MIN), C(46, MAJ), C(48, MAJ), C(48, DOM7) };
            int[] scale = { 5, 7, 9, 10, 0, 2, 4 }; // F 장조
            int[] pat = { 0, 1, 2, 1, 3, 2, 1, 2 };
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b]; int r = ch[0] % 12 + 36;
                bool drop = b >= 8;
                Beat(s, b, 0.5f, true, true, drop || b >= 4);
                OffBass(s, b, r, 0.3f);
                Arp16(s, b, ch, 24, drop ? 0.05f : 0.06f, pat);
                if (drop) { Stabs(s, b, ch, 12, 0.04f, new[] { 0.0, 0.75, 1.5, 2.5, 3.0 }); Chord(s, b * 4, 4, C(12, ch), 0.03f, PAD, 0.4f); Riff(s, b, ch, 0, 0.5f); }
                else if (b % 2 == 0) Chord(s, b * 4, 2, C(24, ch), 0.04f, BELL, 0.5f, 0.05);
            }
            Note(s, 0, 1, 0, 0.45f, CRASH, 0.4f);
            Fill(s, 7, 0.32f); Fill(s, 15, 0.28f);
            Hook(s, 0, 8, b => prog[b], scale, 72, PLUCK, 0.15f, 0.25f, 21);
            Hook(s, 8, 8, b => prog[b], scale, 77, SAWLEAD, 0.1f, 0.3f, 22);
            Hook(s, 8, 8, b => prog[b], scale, 65, PLUCK, 0.06f, 0.2f, 22); // 아래 옥타브로 받쳐서 두껍게
            return Mix(s, 0.35f, 0.8f);
        }

        // ---- 황무지: 달려 나가는 모험곡 (124 BPM, D단조) ----
        static float[] Waste()
        {
            var s = new Song(124, 16, 303); s.pump = 0.35f;
            int[][] prog = { C(50, MIN), C(46, MAJ), C(53, MAJ), C(48, MAJ), C(50, MIN), C(46, MAJ), C(43, MIN), C(45, MAJ),
                             C(50, MIN), C(46, MAJ), C(53, MAJ), C(48, MAJ), C(43, MIN), C(46, MAJ), C(45, MAJ), C(45, DOM7) };
            int[] scale = { 2, 4, 5, 7, 9, 10, 0 }; // D 단조
            int[] roll = { 0, 0, 12, 0, 0, 7, 0, 12 };
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b]; int r = ch[0] % 12 + 36;
                bool drop = b >= 8;
                // 굴러가는 16분 베이스
                for (int x = 0; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.2, r + roll[x % 8], x % 4 == 0 ? 0.3f : 0.2f, BASS, 0f);
                // 북 소리 (쿵 · 쿵쿵 + 탐)
                Note(s, b * 4, 0.4, 0, 0.5f, KICK, 0f); Note(s, b * 4 + 1.5, 0.4, 0, 0.4f, KICK, 0f); Note(s, b * 4 + 2, 0.4, 0, 0.5f, KICK, 0f);
                if (drop) Note(s, b * 4 + 3, 0.4, 0, 0.45f, KICK, 0f);
                Note(s, b * 4 + 2.75, 0.3, 45, 0.22f, TOM, 0.3f); Note(s, b * 4 + 3.5, 0.3, 40, 0.24f, TOM, 0.3f);
                Note(s, b * 4 + 1, 0.3, 0, drop ? 0.32f : 0.22f, SNARE, 0.25f); Note(s, b * 4 + 3, 0.3, 0, drop ? 0.32f : 0.22f, SNARE, 0.25f);
                if (drop) { Note(s, b * 4 + 1, 0.3, 0, 0.2f, CLAP, 0.25f); Note(s, b * 4 + 3, 0.3, 0, 0.2f, CLAP, 0.25f); }
                for (int x = 0; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.1, 0, x % 2 == 1 ? 0.06f : 0.035f, SHAKER, 0f);
                Chord(s, b * 4, 4, C(12, ch), 0.045f, PAD, 0.6f);
                if (b >= 4) Arp16(s, b, ch, 24, 0.04f, new[] { 0, 2, 1, 2, 0, 2, 3, 2 });
                if (drop) { Stabs(s, b, ch, 12, 0.03f, new[] { 0.0, 1.5, 2.5 }); Riff(s, b, ch, 0, 0.5f); }
                else if (b >= 4) Riff(s, b, ch, 2, 0.4f);
            }
            Note(s, 0, 1, 0, 0.4f, CRASH, 0.5f);
            Fill(s, 7, 0.3f); Fill(s, 15, 0.26f);
            Hook(s, 4, 4, b => prog[b], scale, 72, BELL, 0.06f, 0.6f, 31);
            Hook(s, 8, 8, b => prog[b], scale, 74, SAWLEAD, 0.1f, 0.4f, 32);
            // 바람 (살짝만)
            var nr = new Random(7); float lp = 0, lp2 = 0;
            for (int i = 0; i < s.n; i++)
            {
                float nz = (float)(nr.NextDouble() * 2 - 1);
                double ph = (double)i / s.n;
                float cut = (float)(0.02 + 0.03 * (0.5 + 0.5 * Math.Sin(TAU * ph * 3)));
                lp += (nz - lp) * cut; lp2 += (lp - lp2) * cut;
                float amp = (float)(0.5 + 0.5 * Math.Sin(TAU * ph * 2 + 1.0));
                s.dry[i] += lp2 * 0.35f * amp; s.wet[i] += lp2 * 0.15f * amp;
            }
            return Mix(s, 0.45f, 0.86f);
        }

        // ---- 베팅 라운지: 카지노 스윙 하우스 (124 BPM, C장조) ----
        static float[] Lounge()
        {
            var s = new Song(124, 16, 404); s.pump = 0.25f;
            int[][] prog = { C(50, MIN7), C(43, DOM7), C(48, MAJ7), C(45, DOM7), C(50, MIN7), C(43, DOM7), C(52, MIN7), C(45, DOM7),
                             C(41, MAJ7), C(41, 0, 3, 7, 9), C(52, MIN7), C(45, DOM7), C(50, MIN7), C(43, DOM7), C(48, SIX), C(43, DOM7) };
            int[] scale = { 0, 2, 4, 5, 7, 9, 11 };
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b]; int root = ch[0] % 12 + 36;
                int nextRoot = prog[(b + 1) % 16][0] % 12 + 36;
                int third = root + (ch[1] - ch[0]), fifth = root + 7;
                // 워킹 베이스 (8분 꾸밈 섞어서 더 굴러가게)
                int[] walk = { root, third, fifth, nextRoot + (s.R() < 0.5 ? 1 : -1) };
                for (int q = 0; q < 4; q++) { Note(s, b * 4 + q, 0.6, walk[q], 0.3f, BASS, 0.05f); if (q == 1 || q == 3) Note(s, b * 4 + q + 0.66, 0.25, walk[q] + 12, 0.12f, BASS, 0f); }
                var vo = new List<int>();
                for (int i = 1; i < ch.Length; i++) { int m = ch[i]; while (m < 58) m += 12; while (m > 74) m -= 12; vo.Add(m); }
                var voice = vo.ToArray();
                Chord(s, b * 4 + 0.66, 0.4, voice, 0.065f, EP, 0.3f, 0.008); Chord(s, b * 4 + 2.66, 0.4, voice, 0.06f, EP, 0.3f, 0.008);
                // 금관 '빠밤!' (마디 끝 당겨치기)
                if (b % 2 == 1) Chord(s, b * 4 + 3.66, 0.3, C(12, prog[(b + 1) % 16]), 0.045f, STAB, 0.35f);
                for (int q = 0; q < 4; q++) Note(s, b * 4 + q, 0.4, 0, 0.42f, KICK, 0f);
                Note(s, b * 4 + 1, 0.3, 0, 0.22f, CLAP, 0.3f); Note(s, b * 4 + 3, 0.3, 0, 0.22f, CLAP, 0.3f);
                for (int q = 0; q < 4; q++) { Note(s, b * 4 + q, 0.1, 0, 0.05f, HAT, 0f); Note(s, b * 4 + q + 0.66, 0.2, 0, 0.12f, OHAT, 0f); }
                if (b % 4 == 0) Note(s, b * 4, 1, 0, 0.3f, CRASH, 0.4f);
            }
            Fill(s, 15, 0.22f, false);
            var swingR = new double[][]
            {
                new double[] { 0, 0.5, 0.5, 0.5, 1, 1, 2.5, 1.5 },
                new double[] { 0.5, 0.5, 1, 0.5, 1.5, 0.5, 2, 1.5 },
                new double[] { 1, 0.5, 1.5, 0.5, 2, 0.5, 2.5, 0.5, 3, 1 },
            };
            Melody(s, 0, 8, b => prog[b], scale, 74, VIBE, 0.13f, 0.4f, swingR, true);
            Hook(s, 8, 8, b => prog[b], scale, 76, SAWLEAD, 0.07f, 0.35f, 41);
            return Mix(s, 0.35f, 0.78f);
        }

        // ---- 기지 위험: 심장이 쿵쾅거리는 곡 (150 BPM, A단조) ----
        static float[] Tension()
        {
            var s = new Song(150, 8, 505); s.pump = 0.5f;
            int[][] prog = { C(57, MIN), C(53, MAJ), C(55, MAJ), C(52, MAJ), C(57, MIN), C(53, MAJ), C(50, MIN), C(52, 0, 4, 7, 10) };
            int[] scale = { 9, 11, 0, 2, 4, 5, 8 }; // A 화성단음계 (긴장감)
            for (int b = 0; b < 8; b++)
            {
                var ch = prog[b]; int r = ch[0] % 12 + 33;
                for (int x = 0; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.2, r + (x % 4 == 3 ? 12 : 0), x % 4 == 0 ? 0.32f : 0.22f, BASS, 0f);
                Beat(s, b, 0.55f, true, true, true);
                Note(s, b * 4 + 3.75, 0.2, 0, 0.35f, KICK, 0f);
                Note(s, b * 4 + 1, 0.3, 0, 0.3f, SNARE, 0.2f); Note(s, b * 4 + 3, 0.3, 0, 0.3f, SNARE, 0.2f);
                Stabs(s, b, ch, 12, 0.035f, new[] { 0.0, 0.75, 1.5, 2.25, 3.0 });
                Chord(s, b * 4, 4, C(0, ch), 0.04f, PAD, 0.4f);
                Riff(s, b, ch, 1, 0.55f);
                // 경보음 (반음 오르내림)
                if (b < 4) for (int q = 0; q < 4; q++) Note(s, b * 4 + q, 0.45, 81 + (q % 2), 0.05f, SAWLEAD, 0.3f);
            }
            Note(s, 0, 1, 0, 0.45f, CRASH, 0.4f); Note(s, 16, 1, 0, 0.35f, CRASH, 0.4f);
            Fill(s, 7, 0.32f);
            Hook(s, 4, 4, b => prog[b], scale, 76, SAWLEAD, 0.1f, 0.3f, 51);
            return Mix(s, 0.3f, 0.75f);
        }

        // ---- 건물 안: 통통 튀는 그루브 (건물마다 조·악기 다르게) ----
        // style 0 광산(금속 쨍 + 탐), 1 상인(피아노+비브라폰 디스코), 2 연구소(삐빅 아르페지오), 3 발사 관제실(단조, 신스 스탭)
        static float[] Interior(int seed, int root, bool minor, int style, double bpm)
        {
            var s = new Song(bpm + 22, 8, 600 + seed); s.pump = 0.38f;
            int[][] prog = minor
                ? new[] { C(root, MIN7), C(root - 4, MAJ7), C(root - 9 + 12, MAJ7), C(root - 2, DOM7) }
                : new[] { C(root, MAJ7), C(root - 3, MIN7), C(root - 7, MAJ7), C(root - 5, SUS) };
            int[] scale = minor ? new[] { 0, 2, 3, 5, 7, 8, 10 } : new[] { 0, 2, 4, 5, 7, 9, 11 };
            for (int i = 0; i < scale.Length; i++) scale[i] = (scale[i] + root) % 12;
            for (int b = 0; b < 8; b++)
            {
                var ch = prog[b % 4]; int r = ch[0] % 12 + 36;
                bool drop = b >= 4;
                Beat(s, b, 0.48f, true, true, drop);
                OffBass(s, b, r, 0.28f);
                if (style == 0)
                {
                    // 곡괭이 '깡 깡' 리듬 + 탐
                    double[] hit = { 0.75, 1.5, 2.75, 3.5 };
                    for (int k = 0; k < hit.Length; k++) Note(s, b * 4 + hit[k], 0.3, 84 + (k % 2) * 3 + (b % 2) * 2, 0.06f, CLINK, 0.35f);
                    Note(s, b * 4 + 3.25, 0.3, 43, 0.2f, TOM, 0.3f); Note(s, b * 4 + 3.75, 0.3, 38, 0.22f, TOM, 0.3f);
                    Stabs(s, b, ch, 12, 0.035f, new[] { 0.0, 1.5 });
                }
                else if (style == 1)
                {
                    Chord(s, b * 4 + 0.5, 0.35, C(12, ch), 0.06f, EP, 0.3f, 0.01); Chord(s, b * 4 + 1.5, 0.35, C(12, ch), 0.05f, EP, 0.3f, 0.01);
                    Chord(s, b * 4 + 2.5, 0.35, C(12, ch), 0.06f, EP, 0.3f, 0.01); Chord(s, b * 4 + 3.5, 0.35, C(12, ch), 0.05f, EP, 0.3f, 0.01);
                    for (int q = 0; q < 4; q++) Note(s, b * 4 + q + 0.5, 0.2, 0, 0.07f, SHAKER, 0f);
                }
                else if (style == 2)
                {
                    Chord(s, b * 4, 4, C(12, ch), 0.04f, PAD, 0.5f);
                    Arp16(s, b, ch, 24, 0.05f, new[] { 0, 2, 1, 3, 2, 1, 3, 4 });
                    if (b % 2 == 1) Note(s, b * 4 + 3.5, 0.2, 96, 0.03f, BELL, 0.6f);
                }
                else
                {
                    Stabs(s, b, ch, 12, 0.035f, new[] { 0.0, 0.75, 1.5, 2.5, 3.25 });
                    Chord(s, b * 4, 4, C(0, ch), 0.035f, PAD, 0.4f);
                    Riff(s, b, ch, drop ? 0 : 2, 0.5f);
                    if (b % 2 == 0) Note(s, b * 4, 0.15, 96, 0.03f, BELL, 0.6f); // 레이더 삑
                }
            }
            Note(s, 0, 1, 0, 0.38f, CRASH, 0.4f);
            Fill(s, 3, 0.26f, style == 3); Fill(s, 7, 0.26f);
            int ins = style == 0 ? PLUCK : style == 1 ? VIBE : style == 2 ? BELL : SAWLEAD;
            float vol = style == 2 ? 0.07f : style == 3 ? 0.09f : 0.13f;
            Hook(s, 4, 4, b => prog[b % 4], scale, root + 24, ins, vol, 0.35f, 60 + seed);
            return Mix(s, 0.35f, 0.8f);
        }
    }
}
