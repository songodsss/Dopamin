using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 지형 높이 공식. 시드가 고정이라 누가 돌려도 같은 지형이 나옴 (멀티플레이용).
    // 마을은 거의 평평, 황무지로 갈수록 언덕/능선이 커지고, 운석 구덩이와 탐사지점별 지형(분지, 고원, 얼음 언덕…)이 얹힘.
    public static class Land
    {
        // ---------- 노이즈 ----------
        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + 1013904223);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        // 그레이디언트(펄린) 노이즈: 네모난 자국 없이 둥글둥글한 언덕
        static float Grad(int x, int y, float fx, float fy)
        {
            float ang = Hash(x, y) * 6.2831853f;
            return Mathf.Cos(ang) * fx + Mathf.Sin(ang) * fy;
        }

        static float VNoise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            float u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            float v = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Grad(xi, yi, fx, fy), b = Grad(xi + 1, yi, fx - 1f, fy);
            float c = Grad(xi, yi + 1, fx, fy - 1f), d = Grad(xi + 1, yi + 1, fx - 1f, fy - 1f);
            float n = Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v); // 약 -0.7~0.7
            return Mathf.Clamp01(n * 0.75f + 0.5f); // 0~1
        }

        static float Fbm(float x, float y, int oct)
        {
            float s = 0f, amp = 1f, norm = 0f;
            for (int i = 0; i < oct; i++)
            {
                s += (VNoise(x, y) * 2f - 1f) * amp;
                norm += amp; amp *= 0.5f;
                // 옥타브마다 살짝 돌려서 격자 무늬 안 보이게
                float nx = x * 1.6f - y * 1.2f + 17.3f, ny = x * 1.2f + y * 1.6f - 9.1f;
                x = nx; y = ny;
            }
            return s / norm; // 대략 -1~1
        }

        static float Ridge(float x, float y)
        {
            float n = 1f - Mathf.Abs(VNoise(x, y) * 2f - 1f);
            float n2 = 1f - Mathf.Abs(VNoise(x * 2.1f + 5f, y * 2.1f - 3f) * 2f - 1f);
            return n * n * 0.75f + n * n2 * 0.25f; // 0~1, 날카로운 능선
        }

        // ---------- 지형 요소 ----------
        public enum Kind { Crater, Basin, Mesa, Mound, Pad, Trench }
        public class Feature
        {
            public Kind kind;
            public float x, z, r, h, rim; // Trench: (x,z)→(x2,z2), r=폭
            public float x2, z2, target;
        }

        static readonly List<Feature> feats = new List<Feature>();

        // 언덕/능선만 있는 기본 지형
        public static float Base(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float w = U.Sstep(Cfg.VillageR - 4f, Cfg.VillageR + 38f, r);
            // 마을: 아주 살짝만 울퉁불퉁
            float hv = 0.35f * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.06f);
            if (w <= 0f) return hv;
            float far = 0.55f + 0.45f * U.Sstep(Cfg.VillageR + 20f, Cfg.WorldR - 30f, r); // 멀수록 험하게
            // 살짝 비틀어서 자연스러운 모양
            float wx = x + Fbm(x * 0.01f + 40f, z * 0.01f, 2) * 18f, wz = z + Fbm(x * 0.01f, z * 0.01f - 40f, 2) * 18f;
            float big = Fbm(wx * 0.011f + 3.1f, wz * 0.011f - 7.4f, 4) * 26f;            // 크게 출렁이는 언덕
            float ridgeMask = U.Sstep(-0.15f, 0.35f, Fbm(x * 0.007f - 11f, z * 0.007f + 4f, 2));
            float ridge = Ridge(wx * 0.016f + 2.3f, wz * 0.016f + 8.8f) * 15f * ridgeMask; // 날카로운 능선
            float detail = Fbm(x * 0.07f, z * 0.07f, 2) * 0.9f;
            float hw = (big + ridge + 4f) * far + detail;
            return Mathf.Lerp(hv, hw, w);
        }

        static float Apply(float x, float z, float h, bool pads)
        {
            for (int i = 0; i < feats.Count; i++)
            {
                var f = feats[i];
                if (f.kind == Kind.Pad && !pads) continue;
                if (f.kind == Kind.Trench)
                {
                    float ex = f.x2 - f.x, ez = f.z2 - f.z, len2 = ex * ex + ez * ez;
                    float t = Mathf.Clamp01(((x - f.x) * ex + (z - f.z) * ez) / len2);
                    float px = f.x + ex * t - x, pz = f.z + ez * t - z;
                    float dd = Mathf.Sqrt(px * px + pz * pz) / f.r;
                    if (dd < 1.6f) h -= f.h * (1f - t * 0.7f) * Mathf.Exp(-dd * dd * 2.2f) - f.rim * Mathf.Exp(-(dd - 1.1f) * (dd - 1.1f) * 8f) * (1f - t);
                    continue;
                }
                float dx = x - f.x, dz = z - f.z;
                float d2 = dx * dx + dz * dz, lim = f.r * 1.9f;
                if (d2 > lim * lim) continue;
                float d = Mathf.Sqrt(d2) / f.r; // 0=가운데, 1=가장자리
                switch (f.kind)
                {
                    case Kind.Crater:
                        if (d < 1f) h -= f.h * (1f - d * d) * (1f - d * d);
                        h += f.rim * Mathf.Exp(-(d - 0.95f) * (d - 0.95f) * 14f);
                        break;
                    case Kind.Basin:
                        h = Mathf.Lerp(h, f.target, 1f - U.Sstep(0.55f, 1.15f, d));
                        break;
                    case Kind.Mesa:
                        h = Mathf.Lerp(h, f.target, 1f - U.Sstep(0.78f, 1.25f, d));
                        break;
                    case Kind.Mound:
                        h += f.h * Mathf.Exp(-d * d * 2.6f);
                        break;
                    case Kind.Pad:
                        h = Mathf.Lerp(h, f.target, 1f - U.Sstep(0.6f, 1.5f, d));
                        break;
                }
            }
            return h;
        }

        public static float H(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float h = Apply(x, z, B(x, z), true);
            h = Region.Post(x, z, h); // 지역별 마무리 모양 (광맥 계단 절벽)
            h += U.Sstep(Cfg.WorldR - 15f, Cfg.WorldR + 25f, r) * 35f; // 바깥 벽 산맥
            return h;
        }

        // 경사(0=평지). 지형 색칠/이동에 씀
        public static float Slope(float x, float z)
        {
            float e = 1f;
            float gx = H(x + e, z) - H(x - e, z), gz = H(x, z + e) - H(x, z - e);
            return Mathf.Sqrt(gx * gx + gz * gz) / (2f * e);
        }

        // ---------- 지형 짜기 ----------
        static Feature Add(Kind k, float x, float z, float r, float h = 0f, float rim = 0f)
        {
            var f = new Feature { kind = k, x = x, z = z, r = r, h = h, rim = rim };
            feats.Add(f);
            return f;
        }

        // 지금까지 얹은 지형 기준으로 (x,z) 높이 (평평하게 다지는 높이 계산용)
        static float Cur(float x, float z) { return Apply(x, z, B(x, z), true); }

        // 기본 지형 + 지역 모양(사구 물결, 용암·온천 계단 바위: Regions.cs)
        static float B(float x, float z) { return Region.Shape(x, z, Base(x, z)); }

        public static void Setup(IList<Spot> spots)
        {
            feats.Clear();
            Region.Setup(spots); // 지역 테마 (Regions.cs)
            // 고정 운석 구덩이 (탐사지점과 겹치지 않게)
            var rnd = new System.Random(4242);
            int made = 0;
            for (int tries = 0; tries < 200 && made < 9; tries++)
            {
                float a = (float)(rnd.NextDouble() * Mathf.PI * 2.0), d = Cfg.VillageR + 30f + (float)rnd.NextDouble() * (Cfg.WorldR - Cfg.VillageR - 55f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, cr = 7f + (float)rnd.NextDouble() * 9f;
                bool ok = true;
                foreach (var s in spots) if (Dist(x, z, s.x, s.z) < cr + 34f) ok = false;
                foreach (var g in Region.All) if (Dist(x, z, g.x, g.z) < cr + g.r + 4f) ok = false;
                foreach (var f in feats) if (Dist(x, z, f.x, f.z) < cr + f.r + 8f) ok = false;
                if (!ok) continue;
                Add(Kind.Crater, x, z, cr, cr * 0.32f, cr * 0.16f);
                made++;
            }
            // 탐사지점마다 어울리는 지형
            foreach (var s in spots)
            {
                float ox = Mathf.Cos(s.a), oz = Mathf.Sin(s.a); // 바깥 방향
                switch (s.id)
                {
                    case "wreck": // 추락 구덩이 + 미끄러진 자국
                        {
                            var tr = Add(Kind.Trench, s.x, s.z, 3.2f, 2.2f, 0.8f);
                            float sx = -oz, sz = ox; // 옆 방향에서 미끄러져 들어옴
                            tr.x2 = s.x + sx * 42f + ox * 8f; tr.z2 = s.z + sz * 42f + oz * 8f;
                            Add(Kind.Crater, s.x, s.z, 17f, 5f, 3f);
                            break;
                        }
                    case "ice": // 뒤쪽에 큰 얼음 언덕, 동굴 입구는 마을 쪽
                        Add(Kind.Mound, s.x + ox * 16f, s.z + oz * 16f, 20f, 17f);
                        Add(Kind.Mound, s.x + ox * 10f - oz * 14f, s.z + oz * 10f + ox * 14f, 11f, 8f);
                        break;
                    case "ruin": // 평평한 고원 위 유적
                        {
                            float t = Cur(s.x, s.z) + 6.5f;
                            Add(Kind.Mesa, s.x, s.z, 20f).target = t;
                            break;
                        }
                    case "geyser": // 움푹 꺼진 분지
                        {
                            float t = Cur(s.x, s.z) - 4.5f;
                            Add(Kind.Basin, s.x, s.z, 19f).target = t;
                            break;
                        }
                    case "vein": // 뒤쪽 절벽 능선에 광맥이 드러남
                        Add(Kind.Mound, s.x + ox * 13f, s.z + oz * 13f, 14f, 19f);
                        Add(Kind.Mound, s.x + ox * 12f + oz * 12f, s.z + oz * 12f - ox * 12f, 10f, 10f);
                        break;
                    default: // 버섯 숲: 낮은 골짜기
                        {
                            float t = Cur(s.x, s.z) - 3f;
                            Add(Kind.Basin, s.x, s.z, 28f).target = t;
                            break;
                        }
                }
                // 소품이 놓일 자리는 평평하게
                var pad = Add(Kind.Pad, s.x, s.z, s.id == "ruin" ? 13f : s.id == "geyser" ? 10f : 9f);
                pad.target = Apply(s.x, s.z, B(s.x, s.z), false);
            }
            // 새 지역: 용암 균열대 가운데 작은 화산
            var lv = Region.Get("lava");
            if (lv != null) { Add(Kind.Mound, lv.x, lv.z, 9f, 9f); Add(Kind.Crater, lv.x, lv.z, 3.2f, 2.2f, 0.5f); }
            // 온천 웅덩이 / 유사 자리는 살짝 파서 평평하게
            foreach (var c in Region.Circs)
            {
                float t = Cur(c.x, c.z) - (c.kind == "pool" ? 0.35f : 0.25f);
                Add(Kind.Basin, c.x, c.z, c.r + 1.2f).target = t;
            }
        }

        static float Dist(float ax, float az, float bx, float bz) { float dx = ax - bx, dz = az - bz; return Mathf.Sqrt(dx * dx + dz * dz); }

        public static List<Feature> Features { get { return feats; } }
    }
}
