using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 얼굴 장식 2차 12종 (유저 제미나이 그림 cosmetics/ref2/faces2_gemini_ref.png, 2026-12-14)
    // 좌표는 CosRef.Face 와 같음: 원점 = 두 눈 높이의 얼굴 앞면, +Z = 얼굴 바깥, eyesX = 눈 x, lr = 렌즈 반지름,
    // mouth = 입 위치(원점 기준), w = 머리 폭(종족마다), eyeZ = 머리 앞뒤 중심까지 거리
    public static partial class CosRef2
    {
        // 얼굴 곡면을 따라 휜 얇은 판 (마스크·천). 가운데 z=0, 옆으로 갈수록 bend*x² 만큼 뒤로
        static Mesh CurvedPatch(string key, float hw, float hTop, float hBot, float bend, float thick, float botRound = 0f)
        {
            var v = new List<Vector3>(); var tr = new List<int>();
            int nx = 16, ny = 6;
            for (int side = 0; side < 2; side++)
            {
                float dz = side == 0 ? thick * 0.5f : -thick * 0.5f;
                for (int j = 0; j <= ny; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float u = i / (float)nx * 2f - 1f, k = j / (float)ny;
                        float x = u * hw;
                        float y = Mathf.Lerp(-hBot, hTop, k);
                        if (k < 0.5f && botRound > 0f) y += botRound * u * u * (1f - k * 2f); // 아래 가장자리를 둥글게
                        v.Add(new Vector3(x, y, -bend * x * x + dz));
                    }
            }
            int row = nx + 1, off = row * (ny + 1);
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * row + i, b = a + 1, c = a + row, d = c + 1;
                    tr.AddRange(new[] { a, c, b, b, c, d });                                   // 앞
                    tr.AddRange(new[] { off + a, off + b, off + c, off + b, off + d, off + c }); // 뒤
                }
            // 가장자리 막기
            System.Action<int, int> Edge = (p, q) => { tr.AddRange(new[] { p, off + p, q, q, off + p, off + q }); };
            for (int i = 0; i < nx; i++) { Edge(i + 1, i); Edge(ny * row + i, ny * row + i + 1); }
            for (int j = 0; j < ny; j++) { Edge(j * row, (j + 1) * row); Edge((j + 1) * row + nx, j * row + nx); }
            Geo.FlipTris(tr); // 위에서 감은 순서가 안쪽을 봄 → 겉면이 앞을 보게
            return Geo.Make(key, v, tr);
        }

        // 머리를 두르는 끈 (뒤로 감김). y 높이, 앞 반폭 hw 부터 머리 뒤까지
        static void Strap(Transform t, string key, float hw, float y, float eyeZ, float w, float rad, Color c, float z0 = -0.02f)
        {
            float R = Mathf.Max(0.35f, w * 0.52f), back = eyeZ * 2f;
            for (int s = -1; s <= 1; s += 2)
            {
                var path = Geo.Spline(new[] { new Vector3(s * hw, y, z0), new Vector3(s * (hw + 0.05f), y, z0 - 0.1f), new Vector3(s * R, y, -back * 0.45f), new Vector3(s * R * 0.75f, y, -back * 0.85f) }, 5);
                O(Geo.Tube(key + s, path, k => rad, 6), t, Vector3.zero, Vector3.zero, c, 0.005f);
            }
        }

        // 2D 나선 (XY)
        static Vector3[] Spiral(float r, float turns, int n = 40)
        {
            var o = new Vector3[n];
            for (int i = 0; i < n; i++) { float k = i / (float)(n - 1), a = k * turns * Mathf.PI * 2f; o[i] = new Vector3(Mathf.Cos(a) * r * k, Mathf.Sin(a) * r * k, 0f); }
            return o;
        }

        // 나비 날개 반쪽 윤곽 (오른쪽, 안쪽 x=0)
        static List<Vector2> WingPts(float s)
        {
            var o = new List<Vector2>();
            Vector2[] c = { new Vector2(0.02f, 0.12f), new Vector2(0.18f, 0.3f), new Vector2(0.42f, 0.36f), new Vector2(0.55f, 0.22f), new Vector2(0.5f, 0.02f), new Vector2(0.38f, -0.12f), new Vector2(0.32f, -0.3f), new Vector2(0.16f, -0.3f), new Vector2(0.06f, -0.14f), new Vector2(0.0f, -0.04f) };
            foreach (var p in c) o.Add(p * s);
            return o;
        }

        public static bool Face(string id, Transform t, Color a, Color b, float[] eyesX, float lr, int eyes, float eyeX, float eyeZ, Vector3 mouth, float w)
        {
            float ex = eyesX[eyesX.Length - 1];
            string K = "_" + w.ToString("0.00") + "_" + eyeZ.ToString("0.00") + "_" + lr.ToString("0.000") + "_" + ex.ToString("0.00") + "_" + mouth.y.ToString("0.00");
            float hw = Mathf.Max(ex + lr * 1.35f, 0.22f); // 두 눈을 덮는 반폭
            float bendF = 1.1f / Mathf.Max(0.6f, w);        // 얼굴 휨 (머리가 좁을수록 많이)
            System.Func<float, float> Zs = x => -bendF * x * x; // 얼굴 앞면에서 x 만큼 옆이면 이만큼 뒤
            System.Func<float, float> Yaw = x => x == 0f ? 0f : -Mathf.Sign(x) * 14f;
            switch (id)
            {
                case "face_clown":
                    {
                        // 빨간 코 (반질반질)
                        float y = mouth.y * 0.45f;
                        Sp(t, new Vector3(0, y, 0.07f), Vector3.one * 0.19f, H(0xe8202a), H(0x300000), 0.01f);
                        Sp(t, new Vector3(-0.03f, y + 0.035f, 0.15f), new Vector3(0.05f, 0.035f, 0.02f), Color.white, Color.white * 0.8f, 0f);
                        return true;
                    }
                case "face_patch":
                    {
                        // 한쪽 눈 안대 + 비스듬한 끈
                        float x = eyesX[0];
                        var n = Geo.Node(t, "patch", new Vector3(x, 0.01f, 0.03f + Zs(x) * 0.3f), new Vector3(0, Yaw(x), -12f));
                        O(Geo.Slab("patch_m" + K + lr.ToString("0.000"), Geo.Ellipse(lr * 1.45f, lr * 1.2f, 22), 0.04f), n, Vector3.zero, Vector3.zero, H(0x2a2630), 0.008f);
                        Sp(n, new Vector3(-lr * 0.4f, lr * 0.45f, 0.022f), new Vector3(0.05f, 0.025f, 0.01f), H(0x6a6670), null, 0f);
                        // 끈: 안대 위 안쪽 → 이마 건너 반대편 위로, 안대 바깥 → 옆 아래로 (머리 뒤로 감김)
                        float s = x < 0 ? -1f : 1f, R = Mathf.Max(0.35f, w * 0.52f);
                        var up = Geo.Spline(new[] { new Vector3(x - s * lr * 0.9f, lr * 0.9f, 0.04f), new Vector3(-s * 0.05f, lr * 1.9f, 0.02f), new Vector3(-s * hw, lr * 2.6f, Zs(hw) + 0.01f), new Vector3(-s * R, lr * 3f, -eyeZ * 0.6f) }, 5);
                        O(Geo.Tube("patch_up" + K + s + hw.ToString("0.00"), up, k => 0.016f, 5), t, Vector3.zero, Vector3.zero, H(0x2a2630), 0.004f);
                        var dn = Geo.Spline(new[] { new Vector3(x + s * lr * 1.3f, -lr * 0.1f, 0.02f), new Vector3(s * (Mathf.Abs(x) + lr * 1.8f), -lr * 0.3f, Zs(Mathf.Abs(x) + lr * 1.8f)), new Vector3(s * R, -lr * 0.5f, -eyeZ * 0.6f) }, 5);
                        O(Geo.Tube("patch_dn" + K + s + hw.ToString("0.00"), dn, k => 0.016f, 5), t, Vector3.zero, Vector3.zero, H(0x2a2630), 0.004f);
                        return true;
                    }
                case "face_catmask":
                    {
                        // 하늘색 마스크 + 고양이 입(ω) + 수염 + 귀걸이 끈
                        float mw = hw * 1.05f, my = mouth.y + 0.01f, mz = Mathf.Max(0.02f, mouth.z + 0.04f);
                        var m = Geo.Node(t, "mask", new Vector3(0, my, mz));
                        Color sky = H(0xcfeaf6), line = H(0x9cc4d8), ink = H(0x3a4a5a);
                        O(CurvedPatch("catmask" + K + mw.ToString("0.00") + bendF.ToString("0.00"), mw, 0.15f, 0.13f, bendF, 0.025f, 0.04f), m, Vector3.zero, Vector3.zero, sky, 0.008f);
                        for (int i = -1; i <= 1; i++) // 주름 3줄
                            O(Geo.Tube("catmask_pl" + K + i + mw.ToString("0.00"), LineOnPatch(mw * 0.92f, i * 0.07f, bendF, 0.016f), k => 0.006f, 4), m, Vector3.zero, Vector3.zero, line, 0f);
                        // ω 입
                        var om = new List<Vector3>();
                        for (int i = 0; i <= 16; i++) { float k = i / 16f, xx = Mathf.Lerp(-0.07f, 0.07f, k); om.Add(new Vector3(xx, -0.035f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) - 0.02f, 0.02f + Zs(xx))); }
                        O(Geo.Tube("catmask_w" + K, om.ToArray(), k => 0.007f, 4), m, Vector3.zero, Vector3.zero, ink, 0f);
                        Sp(m, new Vector3(0, 0.02f, 0.025f), new Vector3(0.035f, 0.025f, 0.015f), ink, null, 0f);
                        for (int s = -1; s <= 1; s += 2)
                            for (int k2 = 0; k2 < 2; k2++)
                            {
                                float x0 = s * 0.12f, y0 = 0.0f - k2 * 0.035f;
                                O(Geo.Tube("catmask_wh" + K + s + k2, new[] { new Vector3(x0, y0, 0.02f + Zs(0.12f)), new Vector3(x0 + s * 0.09f, y0 + (k2 == 0 ? 0.015f : -0.01f), 0.02f + Zs(0.21f)) }, k => 0.005f, 4), m, Vector3.zero, Vector3.zero, ink, 0f);
                            }
                        // 귀걸이 끈 (마스크 양옆 → 뒤로)
                        for (int s = -1; s <= 1; s += 2)
                            foreach (float yy in new[] { 0.12f, -0.1f })
                                O(Geo.Tube("catmask_loop" + K + s + yy + mw.ToString("0.00"), Geo.Spline(new[] { new Vector3(s * mw, yy, Zs(mw)), new Vector3(s * (mw + 0.06f), yy * 0.6f, Zs(mw) - 0.08f), new Vector3(s * (mw + 0.05f), 0.04f, Zs(mw) - 0.2f) }, 4), k => 0.007f, 4), m, Vector3.zero, Vector3.zero, Color.white, 0.003f);
                        return true;
                    }
                case "face_swirl":
                    {
                        // 빙글빙글 뱅글이 안경 (두꺼운 검은 테 + 흰 렌즈 + 나선)
                        Color fr = H(0x2a2a30);
                        var ring = Geo.Tube("swirl_ring" + K + lr.ToString("0.000"), Geo.Circle(lr * 1.18f, 28), k => 0.026f, 8, false, 1f, 1f, true);
                        var spi = Geo.Tube("swirl_sp" + K + lr.ToString("0.000"), Spiral(lr * 1.05f, 2.6f), k => 0.011f, 4);
                        foreach (var x in eyesX)
                        {
                            var n = Geo.Node(t, "lens", new Vector3(x, 0, 0.04f), new Vector3(0, Yaw(x), 0));
                            O(ring, n, Vector3.zero, Vector3.zero, fr, 0.007f);
                            O(Geo.Slab("swirl_glass" + K + lr.ToString("0.000"), Geo.Ellipse(lr * 1.15f, lr * 1.15f, 24), 0.012f), n, new Vector3(0, 0, -0.004f), Vector3.zero, H(0xf4f6fa), 0f, H(0x404448));
                            var sp = O(spi, n, new Vector3(0, 0, 0.006f), Vector3.zero, fr, 0f);
                            CosFx.On(sp.transform).spin = new Vector3(0, 0, x < 0 ? 200f : -200f);
                        }
                        if (eyes == 2)
                        {
                            float hs = Mathf.Max(0.02f, ex - lr * 1.15f);
                            O(Geo.Tube("swirl_br" + K + hs.ToString("0.000"), new[] { new Vector3(-hs, 0.01f, 0.045f), new Vector3(0, 0.03f, 0.05f), new Vector3(hs, 0.01f, 0.045f) }, k => 0.018f, 6), t, Vector3.zero, Vector3.zero, fr, 0.005f);
                        }
                        Strap(t, "swirl_arm" + K + hw.ToString("0.00"), ex + lr * 1.15f, 0.02f, eyeZ, w, 0.014f, fr, Zs(ex + lr * 1.15f) + 0.04f);
                        return true;
                    }
                case "face_snorkel":
                    {
                        // 물안경(둥근 사각 테 + 투명 렌즈 + 코 주머니) + 머리끈 + 옆 스노클 (노란 끝)
                        Color blue = H(0x5aa8e0), glass = H(0xbfe8f8), yel = H(0xffc83a);
                        float gw = hw * 1.02f, gh = lr * 2.3f;
                        var n = Geo.Node(t, "snorkel", new Vector3(0, 0.0f, 0.05f));
                        O(Geo.Tube("snork_fr" + K, RimPath(gw * 0.86f, gh * 0.42f, gh * 0.4f, bendF, -0.04f, 0.02f), k => 0.045f, 8, false, 1f, 1f, true), n, Vector3.zero, Vector3.zero, blue, 0.009f);
                        GlassPart(n, CurvedPatch("snork_gl" + K + gw.ToString("0.00") + bendF.ToString("0.00"), gw * 0.84f, gh * 0.42f, gh * 0.4f, bendF, 0.02f, -0.04f), new Vector3(0, 0, 0.018f), new Color(0.75f, 0.93f, 1f, 0.3f)); // 눈이 비쳐 보이게 투명
                        P(PrimitiveType.Sphere, n, new Vector3(0, -gh * 0.55f, 0.02f), new Vector3(0.16f, 0.14f, 0.12f), blue, null, 0.008f); // 코 주머니
                        Sp(n, new Vector3(-gw * 0.45f, gh * 0.2f, 0.01f), new Vector3(0.06f, 0.025f, 0.01f), Color.white, Color.white * 0.7f, 0f);
                        Strap(t, "snork_strap" + K + gw.ToString("0.00"), gw + 0.01f, 0.0f, eyeZ, w, 0.026f, blue, Zs(gw + 0.01f) + 0.04f);
                        // 스노클 관: 오른쪽(-x) 옆으로 올라감
                        float sx = -(gw + 0.08f);
                        var tube = Geo.Spline(new[] { new Vector3(-0.06f, mouth.y, 0.03f), new Vector3(sx * 0.7f, mouth.y - 0.04f, Zs(gw) + 0.04f), new Vector3(sx, mouth.y + 0.1f, Zs(gw)), new Vector3(sx - 0.02f, 0.3f, Zs(gw) - 0.04f), new Vector3(sx - 0.02f, 0.55f, Zs(gw) - 0.06f) }, 5);
                        O(Geo.Tube("snork_tube" + K + gw.ToString("0.00"), tube, k => 0.032f, 8), t, Vector3.zero, Vector3.zero, H(0x7ab8e8), 0.006f);
                        P(PrimitiveType.Cylinder, t, new Vector3(sx - 0.02f, 0.6f, Zs(gw) - 0.06f), new Vector3(0.085f, 0.07f, 0.085f), yel, null, 0.006f);
                        P(PrimitiveType.Sphere, t, new Vector3(-0.03f, mouth.y, 0.05f), new Vector3(0.12f, 0.08f, 0.08f), H(0x7ab8e8), null, 0.006f); // 마우스피스
                        return true;
                    }
                case "face_ski":
                    {
                        // 스키 고글: 흰 테 + 주황 거울 렌즈 + 검은 끈
                        Color white = H(0xdfe3ec), lens = H(0xffa020), black = H(0x2a2a32);
                        float gw = hw * 1.06f, gh = lr * 1.9f;
                        var n = Geo.Node(t, "ski", new Vector3(0, 0.01f, 0.05f));
                        O(Geo.Tube("ski_fr" + K, RimPath(gw * 0.86f, gh * 0.4f, gh * 0.38f, bendF, -0.05f, 0.02f), k => 0.05f, 8, false, 1f, 1f, true), n, Vector3.zero, Vector3.zero, white, 0.009f);
                        GlassPart(n, CurvedPatch("ski_lens" + K + gw.ToString("0.00") + bendF.ToString("0.00"), gw * 0.86f, gh * 0.4f, gh * 0.38f, bendF, 0.02f, -0.05f), new Vector3(0, 0, 0.018f), new Color(1f, 0.6f, 0.1f, 0.6f)); // 주황 거울 렌즈 (눈이 살짝 비침)
                        Sp(n, new Vector3(-gw * 0.4f, gh * 0.15f, 0.04f), new Vector3(0.1f, 0.03f, 0.01f), H(0xfff2c0), H(0xfff2c0) * 0.6f, 0f).transform.localRotation = Quaternion.Euler(0, 0, 20f);
                        Sp(n, new Vector3(0, -gh * 0.45f, 0.03f), new Vector3(0.1f, 0.06f, 0.06f), white, null, 0.006f); // 코 받침
                        Strap(t, "ski_strap" + K + gw.ToString("0.00"), gw + 0.02f, 0.01f, eyeZ, w, 0.04f, black, Zs(gw + 0.02f) + 0.04f);
                        return true;
                    }
                case "face_bandage":
                    {
                        // 볼에 붙인 반창고 (오른쪽 볼, -x)
                        float x = -(ex + lr * 0.2f), y = mouth.y * 0.6f;
                        var n = Geo.Node(t, "bandage", new Vector3(x, y, Zs(Mathf.Abs(x)) + 0.03f), new Vector3(0, 18f, 30f));
                        Color tan = H(0xf0c08a), pad = H(0xe0a46a);
                        O(Geo.Slab("band_m" + K, Geo.RoundRect(0.3f, 0.11f, 0.05f, 4), 0.02f), n, Vector3.zero, Vector3.zero, tan, 0.005f);
                        O(Geo.Slab("band_p" + K, Geo.RoundRect(0.1f, 0.085f, 0.018f, 3), 0.026f), n, Vector3.zero, Vector3.zero, pad, 0f);
                        for (int s = -1; s <= 1; s += 2)
                            for (int k = 0; k < 2; k++)
                                Sp(n, new Vector3(s * 0.095f, (k - 0.5f) * 0.036f, 0.012f), Vector3.one * 0.013f, pad, null, 0f);
                        return true;
                    }
                case "face_groucho":
                    {
                        // 변장 안경: 검은 동그란 테 + 굵은 눈썹 + 큰 분홍 코 + 콧수염
                        Color blk = H(0x24222a), nose = H(0xf0a090);
                        var ring = Geo.Tube("grou_ring" + K + lr.ToString("0.000"), Geo.Circle(lr * 1.2f, 26), k => 0.026f, 8, false, 1f, 1f, true);
                        foreach (var x in eyesX)
                        {
                            var n = Geo.Node(t, "lens", new Vector3(x, 0, 0.045f), new Vector3(0, Yaw(x), 0));
                            O(ring, n, Vector3.zero, Vector3.zero, blk, 0.007f);
                            // 눈썹 (덥수룩, 공 여러 개)
                            for (int i = 0; i < 5; i++)
                            {
                                float k = i / 4f, xx = Mathf.Lerp(-lr * 1.1f, lr * 1.1f, k);
                                Sp(n, new Vector3(xx, lr * 1.55f + Mathf.Sin(k * Mathf.PI) * 0.03f, 0.0f), new Vector3(0.075f, 0.06f, 0.05f), blk, null, 0.004f);
                            }
                        }
                        if (eyes == 2)
                        {
                            float hs = Mathf.Max(0.02f, ex - lr * 1.2f);
                            O(Geo.Tube("grou_br" + K + hs.ToString("0.000"), new[] { new Vector3(-hs, 0.02f, 0.05f), new Vector3(hs, 0.02f, 0.05f) }, k => 0.016f, 6), t, Vector3.zero, Vector3.zero, blk, 0.004f);
                        }
                        Strap(t, "grou_arm" + K + hw.ToString("0.00"), ex + lr * 1.2f, 0.02f, eyeZ, w, 0.013f, blk, Zs(ex + lr * 1.2f) + 0.04f);
                        // 코 (아래로 길쭉) + 콧구멍
                        float ny = mouth.y * 0.5f;
                        Sp(t, new Vector3(0, ny + 0.02f, 0.09f), new Vector3(0.12f, 0.19f, 0.13f), nose, null, 0.008f);
                        Sp(t, new Vector3(0, ny - 0.06f, 0.13f), new Vector3(0.19f, 0.15f, 0.15f), nose, null, 0.008f);
                        // 콧수염 (코 아래 덥수룩)
                        for (int i = 0; i < 7; i++)
                        {
                            float k = i / 6f, xx = Mathf.Lerp(-0.17f, 0.17f, k);
                            Sp(t, new Vector3(xx, ny - 0.15f - Mathf.Abs(xx) * 0.25f, 0.08f + Zs(xx)), new Vector3(0.08f, 0.07f, 0.06f), blk, null, 0.004f);
                        }
                        return true;
                    }
                case "face_butterfly":
                    {
                        // 나비 가면: 라벤더-분홍 날개 + 금테 + 눈 구멍 + 금 더듬이 + 가운데 금 보석
                        Color pink = H(0xf2b0e0), lav = H(0xc8a8f0), gold = H(0xf2c040);
                        float sc = hw * 1.75f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var n = Geo.Node(t, "wing", new Vector3(0, 0.02f, 0.05f), new Vector3(0, s * -16f, 0));
                            n.localScale = new Vector3(s, 1, 1);
                            var outer = WingPts(sc);
                            var hole = Geo.Ellipse(lr * 0.95f, lr * 0.8f, 18).ConvertAll(p => p + new Vector2(ex, 0f));
                            O(Geo.Frame("bfly_w" + K + sc.ToString("0.00") + ex.ToString("0.00"), outer, hole, 0.03f), n, Vector3.zero, Vector3.zero, pink, 0.006f);
                            var rim = outer.ConvertAll(p => new Vector3(p.x, p.y, 0f)).ToArray();
                            O(Geo.Tube("bfly_rim" + K + sc.ToString("0.00"), rim, k => 0.012f, 5, false, 1f, 1f, true), n, new Vector3(0, 0, 0.01f), Vector3.zero, gold, 0.003f, gold * 0.15f);
                            O(Geo.Tube("bfly_hole" + K + lr.ToString("0.000") + ex.ToString("0.00"), hole.ConvertAll(p => new Vector3(p.x, p.y, 0f)).ToArray(), k => 0.01f, 5, false, 1f, 1f, true), n, new Vector3(0, 0, 0.012f), Vector3.zero, gold, 0.003f);
                            // 날개 끝 라벤더 무늬
                            Sp(n, new Vector3(sc * 0.42f, sc * 0.22f, 0.01f), new Vector3(sc * 0.18f, sc * 0.12f, 0.02f), lav, null, 0f);
                            Sp(n, new Vector3(sc * 0.26f, -sc * 0.2f, 0.01f), new Vector3(sc * 0.12f, sc * 0.1f, 0.02f), lav, null, 0f);
                            // 더듬이
                            var ant = Geo.Spline(new[] { new Vector3(0.01f, sc * 0.1f, 0.01f), new Vector3(0.04f, sc * 0.3f, 0.0f), new Vector3(0.1f, sc * 0.42f, -0.01f), new Vector3(0.13f, sc * 0.38f, -0.01f) }, 5);
                            O(Geo.Tube("bfly_ant" + K + sc.ToString("0.00"), ant, k => 0.008f, 4), n, Vector3.zero, Vector3.zero, gold, 0.003f);
                        }
                        O(Geo.Slab("bfly_gem" + K, Geo.StarPts(4, 0.05f, 0.03f), 0.03f), t, new Vector3(0, 0.03f, 0.075f), Vector3.zero, gold, 0.004f, gold * 0.3f);
                        return true;
                    }
                case "face_pixel":
                    {
                        // 픽셀 "딜 윗 잇" 선글라스: 검은 네모 픽셀 + 흰 픽셀 반사
                        float px = Mathf.Clamp(lr * 0.36f, 0.04f, 0.06f);
                        string[] rows = { "########", "#WW#####", "#W######", ".######.", "..####.." };
                        var n = Geo.Node(t, "pixel", new Vector3(0, lr * 0.4f, 0.06f));
                        foreach (var x in eyesX)
                        {
                            float cx = x - px * 4f;
                            for (int r = 0; r < rows.Length; r++)
                                for (int c = 0; c < rows[r].Length; c++)
                                {
                                    char ch = rows[r][c];
                                    if (ch == '.') continue;
                                    float xx = cx + (c + 0.5f) * px;
                                    P(PrimitiveType.Cube, n, new Vector3(xx, -r * px, Zs(xx) * 0.6f), new Vector3(px, px, px * 0.8f), ch == 'W' ? Color.white : H(0x101014), ch == 'W' ? Color.white * 0.4f : (Color?)null, 0f);
                                }
                        }
                        // 위 가로 막대 (두 렌즈 잇기)
                        float bw = ex * 2f + px * 8f;
                        for (int i = 0; i < Mathf.RoundToInt(bw / px); i++)
                        {
                            float xx = -bw / 2f + (i + 0.5f) * px;
                            P(PrimitiveType.Cube, n, new Vector3(xx, px, Zs(xx) * 0.6f), new Vector3(px, px, px * 0.8f), H(0x101014), null, 0f);
                        }
                        return true;
                    }
                case "face_ninja":
                    {
                        // 닌자 복면: 코 아래를 덮는 짙은 남색 천 + 옆 매듭
                        Color navy = H(0x2a2e48), navyD = H(0x1e2236);
                        float mw = hw * 1.25f, top = 0.0f - lr * 0.95f;
                        var m = Geo.Node(t, "ninja", new Vector3(0, top, 0.035f));
                        float bot = Mathf.Max(0.22f, -mouth.y + 0.16f) + top;
                        O(CurvedPatch("ninja_c" + K + mw.ToString("0.00") + bendF.ToString("0.00") + bot.ToString("0.00"), mw, 0.0f, Mathf.Abs(bot), bendF * 0.9f, 0.03f, 0.06f), m, Vector3.zero, Vector3.zero, navy, 0.009f);
                        O(Geo.Tube("ninja_top" + K + mw.ToString("0.00") + bendF.ToString("0.00"), LineOnPatch(mw, 0f, bendF * 0.9f, 0.02f), k => 0.018f, 5), m, Vector3.zero, Vector3.zero, navyD, 0.004f);
                        // 옆 매듭 + 꼬리 두 가닥
                        float kx = mw + 0.02f, kz = -bendF * 0.9f * mw * mw - 0.05f;
                        Sp(m, new Vector3(kx, -0.05f, kz), new Vector3(0.09f, 0.08f, 0.08f), navyD, null, 0.006f);
                        for (int i = 0; i < 2; i++)
                        {
                            var tail = Geo.Spline(new[] { new Vector3(kx, -0.05f, kz), new Vector3(kx + 0.06f, -0.1f - i * 0.04f, kz - 0.05f), new Vector3(kx + 0.1f, -0.2f - i * 0.05f, kz - 0.08f) }, 4);
                            var g = O(Geo.Tube("ninja_tail" + K + i + mw.ToString("0.00"), tail, k => Mathf.Lerp(0.03f, 0.018f, k), 6, true, 1.6f, 0.5f), m, Vector3.zero, Vector3.zero, navy, 0.004f);
                            var fx = CosFx.On(g.transform); fx.swingAxis = Vector3.forward; fx.swing = 8f; fx.swingSpd = 3f; fx.phase = i;
                        }
                        return true;
                    }
                case "face_money":
                    {
                        // 황금 $ 안경: 렌즈 자리에 큰 $ 모양 + 다리
                        Color gold = H(0xf2c040), goldE = H(0x504010);
                        float s = lr * 1.3f;
                        var Spath = new List<Vector3>();
                        for (int i = 0; i <= 24; i++)
                        {
                            float k = i / 24f;
                            // 위 반원(반대 방향)과 아래 반원을 이어 S 모양
                            Vector3 p = k < 0.5f
                                ? new Vector3(Mathf.Cos(Mathf.Lerp(0.1f, 1.5f, k * 2f) * Mathf.PI) * s * 0.55f, s * 0.42f + Mathf.Sin(Mathf.Lerp(0.1f, 1.5f, k * 2f) * Mathf.PI) * s * 0.42f, 0f)
                                : new Vector3(-Mathf.Cos(Mathf.Lerp(0.5f, 1.9f, (k - 0.5f) * 2f) * Mathf.PI) * s * 0.55f, -s * 0.42f + Mathf.Sin(Mathf.Lerp(0.5f, 1.9f, (k - 0.5f) * 2f) * Mathf.PI) * s * 0.42f, 0f);
                            Spath.Add(p);
                        }
                        var smesh = Geo.Tube("money_s" + K + s.ToString("0.000"), Spath.ToArray(), k => 0.032f, 8);
                        foreach (var x in eyesX)
                        {
                            var n = Geo.Node(t, "dollar", new Vector3(x, 0.01f, 0.06f), new Vector3(0, Yaw(x), 0));
                            O(smesh, n, Vector3.zero, Vector3.zero, gold, 0.007f, goldE);
                            P(PrimitiveType.Cylinder, n, Vector3.zero, new Vector3(0.035f, s * 1.15f, 0.035f), gold, goldE, 0.006f);
                            Sp(n, new Vector3(-s * 0.3f, s * 0.55f, 0.03f), new Vector3(0.04f, 0.02f, 0.01f), Color.white, Color.white * 0.8f, 0f);
                        }
                        if (eyes == 2)
                        {
                            float hs = Mathf.Max(0.02f, ex - s * 0.55f);
                            O(Geo.Tube("money_br" + K + hs.ToString("0.000"), new[] { new Vector3(-hs, 0.0f, 0.06f), new Vector3(0, 0.03f, 0.065f), new Vector3(hs, 0.0f, 0.06f) }, k => 0.016f, 6), t, Vector3.zero, Vector3.zero, gold, 0.004f, goldE);
                        }
                        Strap(t, "money_arm" + K + hw.ToString("0.00"), ex + s * 0.6f, 0.02f, eyeZ, w, 0.014f, gold, Zs(ex + s * 0.6f) + 0.04f);
                        Sparkles(t, 2f, H(0xfff38a), 0.3f, 0.05f);
                        return true;
                    }
            }
            return false;
        }

        // CurvedPatch 와 같은 모양의 가장자리 둘레 (테두리 관)
        static Vector3[] RimPath(float hw, float hTop, float hBot, float bend, float botRound, float dz)
        {
            var o = new List<Vector3>();
            int n = 14;
            System.Func<float, float, Vector3> At = (u, k) =>
            {
                float x = u * hw, y = Mathf.Lerp(-hBot, hTop, k);
                if (k < 0.5f && botRound != 0f) y += botRound * u * u * (1f - k * 2f);
                return new Vector3(x, y, -bend * x * x + dz);
            };
            for (int i = 0; i < n; i++) o.Add(At(-1f + 2f * i / n, 1f));      // 위: 왼→오
            for (int i = 0; i < 4; i++) o.Add(At(1f, 1f - i / 4f));            // 오른쪽: 위→아래
            for (int i = 0; i < n; i++) o.Add(At(1f - 2f * i / n, 0f));        // 아래: 오→왼
            for (int i = 0; i < 4; i++) o.Add(At(-1f, i / 4f));                // 왼쪽: 아래→위
            return o.ToArray();
        }

        // 휜 판 위 가로줄 (y 높이)
        static Vector3[] LineOnPatch(float hw, float y, float bend, float dz)
        {
            var o = new Vector3[13];
            for (int i = 0; i < 13; i++) { float x = Mathf.Lerp(-hw, hw, i / 12f); o[i] = new Vector3(x, y, -bend * x * x + dz); }
            return o;
        }
    }
}
