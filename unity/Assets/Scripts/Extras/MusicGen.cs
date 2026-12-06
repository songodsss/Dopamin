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

        class Song
        {
            public float[] dry, wet;
            public int n;
            public double beat;      // 1박 길이(초)
            public Random rnd;
            public Song(double bpm, int bars, int seed)
            {
                beat = 60.0 / bpm;
                n = (int)(bars * 4 * beat * Rate);
                dry = new float[n]; wet = new float[n];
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
                case KICK: case SNARE: case HAT: case SHAKER: case RIM: case CLINK: rel = 0.05; break;
                default: rel = 0.12; break;
            }
            tail = dur + rel * 5.0;
            if (ins == BELL) tail = Math.Max(tail, 3.0);
            if (ins == VIBE || ins == EP || ins == PLUCK) tail = Math.Max(tail, 1.6);
            if (ins == KICK) tail = 0.45; if (ins == SNARE) tail = 0.3; if (ins == HAT) tail = 0.12; if (ins == SHAKER) tail = 0.15; if (ins == RIM) tail = 0.08; if (ins == CLINK) tail = 0.5;
            int len_ = (int)(tail * Rate), s0 = (int)(b0 * s.beat * Rate);
            double ph = 0, ph2 = 0; float lp = 0f, prevN = 0f;
            var nr = new Random((int)(b0 * 1000) ^ (int)(midi * 7919) ^ ins);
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
                    default: // CLINK: 금속 쨍 (광산)
                        ph += f / Rate;
                        v = (Math.Sin(TAU * ph) + 0.6 * Math.Sin(TAU * 2.76 * ph) + 0.4 * Math.Sin(TAU * 5.4 * ph)) * Math.Exp(-t * 9.0) * 0.5;
                        break;
                }
                int idx = (s0 + i) % s.n;
                float o = (float)v * vol;
                s.dry[idx] += o;
                s.wet[idx] += o * send;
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

        static float[] Mix(Song s, float wetAmt, float room = 0.84f)
        {
            var rv = Reverb(s.wet, room, 0.3f);
            var o = new float[s.n];
            double sum = 0;
            for (int i = 0; i < s.n; i++) { o[i] = s.dry[i] + rv[i] * wetAmt; sum += o[i] * o[i]; }
            // 곡마다 비슷한 크기로 맞춤 (RMS) + 부드럽게 눌러서 찢어지지 않게
            double rms = Math.Sqrt(sum / s.n);
            float g = rms > 1e-6 ? (float)(0.14 / rms) : 1f;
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

        static readonly double[][] RhySimple =
        {
            new double[] { 0, 1.5, 1.5, 0.5, 2, 2 },
            new double[] { 0, 1, 1, 1, 2, 1.5, 3.5, 0.5 },
            new double[] { 0.5, 0.5, 1, 1, 2, 2 },
            new double[] { 0, 3 },
            new double[] { 0, 0.5, 0.5, 0.5, 1, 1, 2, 0.5, 2.5, 0.5, 3, 1 },
        };
        static readonly double[][] RhySparse =
        {
            new double[] { 0, 2, 2.5, 1.5 },
            new double[] { 0, 4 },
            new double[] { 1, 1, 2, 2 },
            new double[] { 0, 1, 1.5, 2.5 },
        };

        // ---- 홈: 몽글몽글한 꿈 같은 곡 (84 BPM, C장조) ----
        static float[] Home()
        {
            var s = new Song(84, 16, 101);
            int[][] prog = { C(48, MAJ7), C(45, MIN7), C(41, MAJ7), C(43, SIX), C(48, MAJ7), C(45, MIN7), C(41, MAJ7), C(43, SUS),
                             C(40, MIN7), C(45, MIN7), C(38, MIN7), C(43, DOM7), C(41, MAJ7), C(40, MIN7), C(38, MIN7), C(43, SUS) };
            int[] penta = { 0, 2, 4, 7, 9 };
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b];
                Chord(s, b * 4, 4, C(12, ch), 0.07f, PAD, 0.6f);
                Note(s, b * 4, 2.5, ch[0] - 12, 0.32f, BASS, 0.05f);
                Note(s, b * 4 + 2.5, 1.5, ch[0] - 12 + (b % 2 == 1 ? 7 : 0), 0.26f, BASS, 0.05f);
                if (b >= 4)
                {
                    int[] pat = { 0, 1, 2, 3, 2, 1, 2, 3 };
                    for (int e = 0; e < 8; e++) Note(s, b * 4 + e * 0.5, 0.5, ch[pat[e] % ch.Length] + 24 + (pat[e] >= ch.Length ? 12 : 0), 0.05f + (e == 0 ? 0.02f : 0f), BELL, 0.55f);
                    for (int e = 0; e < 8; e++) Note(s, b * 4 + e * 0.5, 0.1, 0, e % 2 == 0 ? 0.035f : 0.02f, SHAKER, 0f);
                }
                if (b >= 8) { Note(s, b * 4, 0.5, 0, 0.3f, KICK, 0f); Note(s, b * 4 + 2.5, 0.5, 0, 0.18f, KICK, 0f); Note(s, b * 4 + 1, 0.2, 0, 0.12f, RIM, 0.2f); Note(s, b * 4 + 3, 0.2, 0, 0.12f, RIM, 0.2f); }
            }
            Melody(s, 8, 8, b => prog[b], penta, 72, VIBE, 0.13f, 0.5f, RhySparse);
            return Mix(s, 0.55f, 0.86f);
        }

        // ---- 마을: 통통 튀는 신나는 곡 (112 BPM, F장조) ----
        static float[] Town()
        {
            var s = new Song(112, 16, 202);
            int[][] prog = { C(53, MAJ), C(48, MAJ), C(50, MIN), C(46, MAJ), C(53, MAJ), C(48, MAJ), C(50, MIN), C(46, MAJ),
                             C(46, MAJ), C(48, MAJ), C(45, MIN), C(50, MIN), C(46, MAJ), C(48, MAJ), C(53, MAJ), C(48, DOM7) };
            int[] scale = { 5, 7, 9, 0, 2 }; // F 펜타토닉 (F G A C D)
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b]; int r = ch[0] - 24; if (r < 26) r += 12;
                Note(s, b * 4, 0.45, r, 0.34f, BASS, 0f);
                Note(s, b * 4 + 1.5, 0.4, r + 12, 0.22f, BASS, 0f);
                Note(s, b * 4 + 2, 0.45, r + 7, 0.3f, BASS, 0f);
                Note(s, b * 4 + 3.5, 0.3, r + 12, 0.2f, BASS, 0f);
                for (int k = 0; k < 4; k++) Chord(s, b * 4 + k + 0.5, 0.25, C(12, ch), 0.05f, PLUCK, 0.25f, 0.008);
                Note(s, b * 4, 0.5, 0, 0.5f, KICK, 0f); Note(s, b * 4 + 2, 0.5, 0, 0.5f, KICK, 0f);
                if (b % 4 == 3) Note(s, b * 4 + 2.75, 0.5, 0, 0.32f, KICK, 0f);
                Note(s, b * 4 + 1, 0.3, 0, 0.32f, SNARE, 0.15f); Note(s, b * 4 + 3, 0.3, 0, 0.32f, SNARE, 0.15f);
                for (int e = 0; e < 8; e++) Note(s, b * 4 + e * 0.5, 0.1, 0, e % 2 == 1 ? 0.12f : 0.06f, HAT, 0f);
                if (b % 8 == 0) Chord(s, b * 4, 2, C(36, ch), 0.05f, BELL, 0.5f, 0.06);
            }
            Melody(s, 4, 4, b => prog[b], scale, 72, LEAD, 0.11f, 0.3f, RhySimple);
            Melody(s, 8, 8, b => prog[b], scale, 76, PLUCK, 0.16f, 0.3f, RhySimple);
            Melody(s, 12, 4, b => prog[b], scale, 84, BELL, 0.05f, 0.5f, RhySparse);
            return Mix(s, 0.4f, 0.8f);
        }

        // ---- 황무지: 넓고 쓸쓸한 분위기 (66 BPM, D단조) ----
        static float[] Waste()
        {
            var s = new Song(66, 16, 303);
            int[][] prog = { C(50, 0, 7, 12, 15), C(46, 0, 7, 12, 16), C(43, 0, 7, 10, 15), C(45, 0, 7, 12, 16) };
            int[] scale = { 2, 5, 7, 9, 0 }; // D 단조 펜타토닉
            for (int sec = 0; sec < 4; sec++)
            {
                var ch = prog[sec];
                Chord(s, sec * 16, 16, ch, 0.06f, PAD, 0.75f);
                Note(s, sec * 16, 16, ch[0] - 24, 0.14f, SUB, 0.1f);
            }
            for (int b = 0; b < 16; b++)
            {
                int cnt = 1 + (s.R() < 0.4 ? 1 : 0);
                for (int k = 0; k < cnt; k++)
                {
                    double pos = b * 4 + Math.Floor(s.R() * 8) * 0.5;
                    int m = Snap(62 + (int)(s.R() * 17), scale);
                    Note(s, pos, 1, m, 0.07f, BELL, 0.85f);
                    Note(s, pos + 0.75, 1, m, 0.025f, BELL, 0.85f); // 메아리
                }
                if (b % 2 == 0) Note(s, b * 4, 0.5, 0, 0.12f, KICK, 0.3f); // 멀리서 쿵
            }
            // 바람 (반복 구간 길이에 맞춰 세기가 오르내림 → 이음새 없음)
            var nr = new Random(7); float lp = 0, lp2 = 0;
            for (int i = 0; i < s.n; i++)
            {
                float nz = (float)(nr.NextDouble() * 2 - 1);
                double ph = (double)i / s.n;
                float cut = (float)(0.02 + 0.03 * (0.5 + 0.5 * Math.Sin(TAU * ph * 3)));
                lp += (nz - lp) * cut; lp2 += (lp - lp2) * cut;
                float amp = (float)(0.5 + 0.5 * Math.Sin(TAU * ph * 2 + 1.0));
                s.dry[i] += lp2 * 0.9f * amp; s.wet[i] += lp2 * 0.3f * amp;
            }
            return Mix(s, 0.7f, 0.9f);
        }

        // ---- 베팅 라운지: 스윙 재즈 (100 BPM, C장조) ----
        static float[] Lounge()
        {
            var s = new Song(100, 16, 404);
            int[][] prog = { C(50, 0, 3, 7, 10, 14), C(43, 0, 4, 10, 14, 21), C(48, 0, 4, 7, 11, 14), C(45, MIN7), C(50, MIN7), C(43, DOM7), C(52, MIN7), C(45, DOM7),
                             C(41, MAJ7), C(41, 0, 3, 7, 9), C(52, MIN7), C(45, DOM7), C(50, MIN7), C(43, DOM7), C(48, SIX), C(43, DOM7) };
            int[] scale = { 0, 2, 4, 5, 7, 9, 11 };
            for (int b = 0; b < 16; b++)
            {
                var ch = prog[b]; int root = ch[0] % 12 + 36;
                int nextRoot = prog[(b + 1) % 16][0] % 12 + 36;
                // 워킹 베이스
                int third = root + (ch[1] - ch[0]), fifth = root + 7;
                int[] walk = { root, s.R() < 0.5 ? third : root + 12, fifth, nextRoot + (s.R() < 0.5 ? 1 : -1) };
                for (int q = 0; q < 4; q++) Note(s, b * 4 + q, 0.9, walk[q], 0.3f, BASS, 0.05f);
                // 일렉 피아노 (3·7음 위주)
                var vo = new List<int>();
                for (int i = 1; i < ch.Length; i++) { int m = ch[i]; while (m < 58) m += 12; while (m > 74) m -= 12; vo.Add(m); }
                var voice = vo.ToArray();
                if (b % 2 == 0) { Chord(s, b * 4, 0.6, voice, 0.07f, EP, 0.35f, 0.01); Chord(s, b * 4 + 1.66, 0.3, voice, 0.06f, EP, 0.35f, 0.01); }
                else { Chord(s, b * 4 + 0.66, 0.5, voice, 0.065f, EP, 0.35f, 0.01); Chord(s, b * 4 + 2.66, 1.2, voice, 0.065f, EP, 0.35f, 0.01); }
                // 브러시 드럼
                for (int q = 0; q < 4; q++) { Note(s, b * 4 + q, 0.2, 0, 0.05f, SHAKER, 0.1f); Note(s, b * 4 + q + 0.66, 0.1, 0, 0.03f, SHAKER, 0.1f); }
                Note(s, b * 4 + 1, 0.2, 0, 0.09f, RIM, 0.2f); Note(s, b * 4 + 3, 0.2, 0, 0.09f, RIM, 0.2f);
                Note(s, b * 4, 0.4, 0, 0.16f, KICK, 0f);
            }
            var swingR = new double[][]
            {
                new double[] { 0, 0.5, 0.5, 0.5, 1, 1, 2.5, 1.5 },
                new double[] { 0.5, 0.5, 1, 0.5, 1.5, 0.5, 2, 1.5 },
                new double[] { 0, 2, 2.5, 0.5, 3, 1 },
                new double[] { 1, 0.5, 1.5, 0.5, 2, 0.5, 2.5, 0.5, 3, 1 },
            };
            Melody(s, 4, 8, b => prog[b], scale, 74, VIBE, 0.12f, 0.4f, swingR, true);
            return Mix(s, 0.4f, 0.78f);
        }

        // ---- 기지 위험: 빠르고 긴장되는 곡 (132 BPM, A단조) ----
        static float[] Tension()
        {
            var s = new Song(132, 8, 505);
            int[][] prog = { C(57, MIN), C(53, MAJ), C(55, MAJ), C(52, MAJ), C(57, MIN), C(53, MAJ), C(50, MIN), C(52, 0, 4, 7, 10) };
            for (int b = 0; b < 8; b++)
            {
                var ch = prog[b]; int r = ch[0] - 24;
                for (int e = 0; e < 8; e++) Note(s, b * 4 + e * 0.5, 0.35, r + (e == 7 ? 12 : 0), e % 2 == 0 ? 0.3f : 0.22f, BASS, 0f);
                Chord(s, b * 4, 4, C(0, ch), 0.05f, PAD, 0.5f);
                for (int q = 0; q < 4; q++) Note(s, b * 4 + q, 0.4, 0, 0.5f, KICK, 0f);
                Note(s, b * 4 + 1, 0.3, 0, 0.35f, SNARE, 0.2f); Note(s, b * 4 + 3, 0.3, 0, 0.35f, SNARE, 0.2f);
                for (int x = 0; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.1, 0, x % 4 == 2 ? 0.1f : 0.045f, HAT, 0f);
                int[] pat = { 0, 1, 2, 1 };
                for (int x = 0; x < 16; x++) Note(s, b * 4 + x * 0.25, 0.25, ch[pat[x % 4] % ch.Length] + 12, 0.035f, BELL, 0.35f);
                if (b >= 4) Note(s, b * 4, 2, ch[0] + 12 - (b - 4), 0.1f, LEAD, 0.3f);
            }
            return Mix(s, 0.35f, 0.75f);
        }

        // ---- 건물 안: 잔잔한 로파이 (건물마다 조·악기 다르게) ----
        // style 0 광산(금속 쨍), 1 상인(따뜻한 피아노+비브라폰), 2 연구소(삐빅 벨 아르페지오), 3 발사 관제실(단조, 맥박 베이스)
        static float[] Interior(int seed, int root, bool minor, int style, double bpm)
        {
            var s = new Song(bpm, 8, 600 + seed);
            int[][] prog = minor
                ? new[] { C(root, MIN7), C(root - 4, MAJ7), C(root - 9 + 12, MAJ7), C(root - 2, DOM7) }
                : new[] { C(root, MAJ7), C(root - 3, MIN7), C(root - 7, MAJ7), C(root - 5, SUS) };
            int[] scale = minor ? new[] { 0, 3, 5, 7, 10 } : new[] { 0, 2, 4, 7, 9 };
            for (int i = 0; i < scale.Length; i++) scale[i] = (scale[i] + root) % 12;
            for (int b = 0; b < 8; b++)
            {
                var ch = prog[b % 4]; int r = ch[0] % 12 + 36;
                // 화음
                if (style == 2) Chord(s, b * 4, 4, C(12, ch), 0.05f, PAD, 0.5f);
                else { Chord(s, b * 4, 1.8, C(12, ch), 0.06f, EP, 0.3f, 0.015); Chord(s, b * 4 + 2.5, 1.4, C(12, ch), 0.05f, EP, 0.3f, 0.015); }
                // 베이스
                if (style == 3) for (int e = 0; e < 8; e++) Note(s, b * 4 + e * 0.5, 0.3, r, e % 2 == 0 ? 0.28f : 0.18f, BASS, 0f);
                else { Note(s, b * 4, 1.8, r, 0.3f, BASS, 0.03f); Note(s, b * 4 + 2.5, 1.2, r + (b % 2 == 0 ? 7 : 12), 0.24f, BASS, 0.03f); }
                // 드럼 (살살)
                Note(s, b * 4, 0.4, 0, 0.35f, KICK, 0f); Note(s, b * 4 + 2.5, 0.4, 0, 0.25f, KICK, 0f);
                Note(s, b * 4 + 1, 0.3, 0, 0.18f, SNARE, 0.25f); Note(s, b * 4 + 3, 0.3, 0, 0.18f, SNARE, 0.25f);
                for (int e = 0; e < 8; e++) Note(s, b * 4 + e * 0.5 + (e % 2 == 1 ? 0.08 : 0), 0.1, 0, e % 2 == 0 ? 0.06f : 0.035f, HAT, 0f);
                if (style == 0) { Note(s, b * 4 + 1.5, 0.5, 84 + (b % 3) * 2, 0.07f, CLINK, 0.5f); if (b % 2 == 1) Note(s, b * 4 + 3.75, 0.5, 91, 0.05f, CLINK, 0.5f); }
                if (style == 2) { int[] pat = { 0, 2, 1, 3, 2, 1, 3, 2 }; for (int e = 0; e < 16; e++) Note(s, b * 4 + e * 0.25, 0.2, ch[pat[e % 8] % ch.Length] + 24, 0.03f, BELL, 0.45f); }
                if (style == 3 && b % 2 == 0) Note(s, b * 4, 0.15, 96, 0.03f, BELL, 0.6f); // 레이더 삑
            }
            int ins = style == 0 ? PLUCK : style == 1 ? VIBE : style == 2 ? BELL : LEAD;
            float vol = style == 2 ? 0.06f : style == 3 ? 0.08f : 0.12f;
            Melody(s, 4, 4, b => prog[b % 4], scale, root + 24, ins, vol, 0.4f, style == 3 ? RhySimple : RhySparse);
            return Mix(s, 0.4f, 0.8f);
        }
    }
}
