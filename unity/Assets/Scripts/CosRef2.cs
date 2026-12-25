using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 꾸미기 2차 추가분 (유저 제미나이 그림 2026-12-11 기준): 모자 12 / 총 모양 드릴 8
    //  그림: /mnt/project-files/cosmetics/ref2/hats2_gemini_ref.png, drills2_gemini_ref.png
    // 모자 좌표는 CosRef 와 같음: 머리 폭 1, y=0 이 정수리 바로 아래, +z 가 얼굴 앞
    public static partial class CosRef2
    {
        static Color H(uint h) { return DB.Hex(h); }
        static GameObject P(PrimitiveType t, Transform p, Vector3 pos, Vector3 s, Color c, Color? em = null, float ol = 0.02f) { return Toon.Prim(t, p, pos, s, c, ol, em); }
        static GameObject Sp(Transform p, Vector3 pos, Vector3 s, Color c, Color? em = null, float ol = 0.012f) { return Toon.Prim(PrimitiveType.Sphere, p, pos, s, c, ol, em); }
        static GameObject O(Mesh m, Transform p, Vector3 pos, Vector3 eu, Color c, float ol = 0.012f, Color? em = null) { return Geo.Obj(m, p, pos, eu, Vector3.one, c, ol, em); }
        static GameObject Os(Mesh m, Transform p, Vector3 pos, Vector3 eu, Vector3 sc, Color c, float ol = 0.012f, Color? em = null) { return Geo.Obj(m, p, pos, eu, sc, c, ol, em); }
        static GameObject Rot(GameObject g, float x, float y, float z) { g.transform.localRotation = Quaternion.Euler(x, y, z); return g; }

        // 앞(+Z)쪽에 얼굴 구멍이 뚫린 둥근 껍데기 (개구리 후드, 기사 투구)
        //  r: 반지름, yTop/yBot: 위·아래 각도(도, 0=적도), hole: 구멍 반각(도), squashY: 세로 비율
        static Mesh HoodShell(string key, float r, float latTop, float latBot, float holeX, float holeY, float holeYc, float sy = 1f, float thick = 0.03f)
        {
            int nu = 48, nv = 24;
            var v = new List<Vector3>(); var t = new List<int>();
            var keep = new bool[(nu + 1) * (nv + 1)];
            for (int layer = 0; layer < 2; layer++)
            {
                float rr = layer == 0 ? r : r - thick;
                for (int j = 0; j <= nv; j++)
                {
                    float lat = Mathf.Lerp(latBot, latTop, j / (float)nv) * Mathf.Deg2Rad;
                    for (int i = 0; i <= nu; i++)
                    {
                        float lon = i / (float)nu * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                        v.Add(new Vector3(d.x * rr, d.y * rr * sy, d.z * rr));
                        if (layer == 0)
                        {
                            // 얼굴 구멍: +Z 방향 타원 안이면 뺌
                            float ax = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ay = Mathf.Asin(d.y) * Mathf.Rad2Deg - holeYc;
                            bool inHole = d.z > 0f && (ax * ax) / (holeX * holeX) + (ay * ay) / (holeY * holeY) < 1f;
                            keep[j * (nu + 1) + i] = !inHole;
                        }
                    }
                }
            }
            int L = (nu + 1) * (nv + 1);
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = j * (nu + 1) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                    if (!(keep[a] && keep[b] && keep[c] && keep[d])) continue;
                    t.AddRange(new[] { a, c, b, b, c, d });
                    t.AddRange(new[] { L + a, L + b, L + c, L + b, L + d, L + c });
                }
            return Geo.Make(key, v, t);
        }

        // 얼굴 구멍 테두리 길 (HoodShell 과 같은 타원)
        static Vector3[] HoleRim(float r, float holeX, float holeY, float holeYc, float sy, int n = 40)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float ax = Mathf.Cos(a) * holeX * Mathf.Deg2Rad, ay = (holeYc + Mathf.Sin(a) * holeY) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(ay) * Mathf.Sin(ax), Mathf.Sin(ay), Mathf.Cos(ay) * Mathf.Cos(ax));
                p[i] = new Vector3(d.x * r, d.y * r * sy, d.z * r);
            }
            return p;
        }

        static Vector3[] RingXZ(float R, int n = 32) { var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2f; p[i] = new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R); } return p; }

        static void Sparkles(Transform t, float rate, Color c, float r, float size)
        {
            var f = CosFx.On(t);
            f.sparkle = rate; f.sc = c; f.sparkR = r; f.sparkSize = size;
        }

        static List<Vector2> Bolt(float s)
        {
            return new List<Vector2> { new Vector2(0.02f, 0.2f) * s, new Vector2(0.09f, 0.2f) * s, new Vector2(0.04f, 0.06f) * s, new Vector2(0.1f, 0.06f) * s, new Vector2(-0.04f, -0.2f) * s, new Vector2(0.0f, -0.02f) * s, new Vector2(-0.06f, -0.02f) * s };
        }

        public static bool Hat(string id, Transform t, Color a, Color b)
        {
            switch (id)
            {
                case "hat_chef":
                    {
                        // 흰 띠 + 위로 부푼 구름 모양 윗부분 (주름 선)
                        Color w = H(0xfbfaf6), sh = H(0xe6e2dc);
                        O(Geo.Lathe("chef_band", new[] { new Vector2(0.41f, -0.04f), new Vector2(0.42f, 0.24f), new Vector2(0.4f, 0.26f) }, 40), t, Vector3.zero, Vector3.zero, w);
                        for (int i = 0; i < 12; i++)
                        {
                            float ang = i * 30f * Mathf.Deg2Rad;
                            Vector3 d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                            O(Geo.Tube("chef_pleat", new[] { new Vector3(0, -0.02f, 0), new Vector3(0, 0.22f, 0) }, k => 0.008f, 5), t, d * 0.418f, Vector3.zero, sh, 0f);
                        }
                        var top = Geo.Node(t, "puff", new Vector3(0, 0.26f, 0));
                        Sp(top, new Vector3(0, 0.17f, 0), new Vector3(0.62f, 0.4f, 0.6f), w, null, 0.014f);
                        for (int i = 0; i < 6; i++)
                        {
                            float ang = (i * 60f + 15f) * Mathf.Deg2Rad;
                            Vector3 d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                            Sp(top, d * 0.3f + Vector3.up * 0.12f, new Vector3(0.4f, 0.36f, 0.4f), w, null, 0.014f);
                        }
                        Sp(top, new Vector3(0.05f, 0.3f, 0.02f), new Vector3(0.36f, 0.26f, 0.34f), w, null, 0.014f);
                        Sp(top, new Vector3(0, 0.01f, 0), new Vector3(0.86f, 0.12f, 0.86f), sh, null, 0f);
                        return true;
                    }
                case "hat_frog":
                    {
                        // 몸 위쪽 절반을 감싸는 초록 후드 (얼굴 구멍) + 위에 큰 눈 두 개 + 웃는 입 + 볼터치
                        //  종족 몸은 모자 단위로 폭 약 1.7, 높이 1.5 → 단위 구를 늘려 씀
                        Color g = a, rim = Color.Lerp(a, Color.white, 0.25f);
                        var hd = Geo.Node(t, "hood", new Vector3(0, -0.68f, 0.0f));
                        hd.localScale = new Vector3(0.92f, 0.84f, 0.88f);
                        O(HoodShell("frog_hood2", 1f, 90f, -28f, 50f, 32f, -4f, 1f, 0.04f), hd, Vector3.zero, Vector3.zero, g, 0.012f);
                        O(Geo.Tube("frog_rim2", HoleRim(1f, 50f, 32f, -4f, 1f), k => 0.045f, 8, false, 1f, 1f, true), hd, Vector3.zero, Vector3.zero, rim, 0.01f);
                        O(Geo.Tube("frog_hem", RingXZ(Mathf.Cos(28f * Mathf.Deg2Rad) + 0.01f, 48), k => 0.035f, 8, false, 1f, 1f, true), hd, new Vector3(0, -Mathf.Sin(28f * Mathf.Deg2Rad), 0), Vector3.zero, rim, 0f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 e = new Vector3(s * 0.33f, 0.04f, 0.3f);
                            Sp(t, e, new Vector3(0.4f, 0.36f, 0.36f), g, null, 0.014f);
                            Sp(t, e + new Vector3(0, 0.01f, 0.12f), new Vector3(0.26f, 0.26f, 0.14f), Color.white, null, 0f);
                            Sp(t, e + new Vector3(0, 0.0f, 0.19f), new Vector3(0.14f, 0.16f, 0.06f), H(0x2a1a14), null, 0f);
                            Sp(t, e + new Vector3(-0.03f, 0.04f, 0.215f), new Vector3(0.05f, 0.05f, 0.02f), Color.white, Color.white * 0.6f, 0f);
                            Sp(t, new Vector3(s * 0.42f, -0.22f, 0.6f), new Vector3(0.14f, 0.07f, 0.04f), H(0xff9aaa), null, 0f);
                        }
                        var smile = new List<Vector3>();
                        for (int i = 0; i <= 10; i++) { float k = i / 10f * Mathf.PI; smile.Add(new Vector3(Mathf.Cos(k) * 0.13f, -0.14f - Mathf.Sin(k) * 0.05f, 0.7f)); }
                        O(Geo.Tube("frog_smile2", smile.ToArray(), k => 0.016f, 6), t, Vector3.zero, Vector3.zero, H(0x2a5a20), 0f);
                        return true;
                    }
                case "hat_straw":
                    {
                        // 넓은 밀짚 챙(살짝 물결) + 둥근 꼭대기 + 분홍 띠 + 분홍 꽃
                        Color straw = a, dark = Color.Lerp(a, H(0x8a5a2a), 0.35f);
                        O(Geo.Lathe("straw_brim", new[] { new Vector2(0.36f, -0.01f), new Vector2(0.76f, -0.06f), new Vector2(0.77f, -0.035f), new Vector2(0.36f, 0.03f) }, 64,
                            (ang, r, y) => { float k = Mathf.Clamp01((r - 0.38f) / 0.38f); return new Vector3(Mathf.Cos(ang) * r, y + 0.035f * Mathf.Sin(ang * 6f) * k - 0.05f * k * k, Mathf.Sin(ang) * r); }), t, Vector3.zero, Vector3.zero, straw);
                        O(Geo.Lathe("straw_crown", Geo.Dome(0.38f, 0.34f, 10, 0f), 40), t, Vector3.zero, Vector3.zero, straw);
                        for (int i = 1; i <= 3; i++) O(Geo.Lathe("straw_ring" + i, new[] { new Vector2(0.38f + i * 0.1f, -0.01f - i * 0.012f), new Vector2(0.385f + i * 0.1f, 0.0f - i * 0.012f) }, 64, null, false), t, Vector3.zero, Vector3.zero, dark, 0f);
                        O(Geo.Lathe("straw_band", new[] { new Vector2(0.386f, 0.02f), new Vector2(0.37f, 0.12f) }, 40, null, false), t, Vector3.zero, Vector3.zero, b, 0.008f);
                        var fl = Geo.Node(t, "flower", new Vector3(0.24f, 0.08f, 0.29f), new Vector3(-10f, 40f, 0f));
                        var petal = Geo.Slab("straw_petal", Geo.Ellipse(0.055f, 0.075f, 16), 0.025f);
                        for (int i = 0; i < 5; i++)
                        {
                            float ang = i * 72f;
                            O(petal, fl, Quaternion.Euler(0, 0, ang) * new Vector3(0, 0.065f, 0), new Vector3(0, 0, ang), H(0xff9ab8), 0.008f);
                        }
                        Sp(fl, new Vector3(0, 0, 0.018f), new Vector3(0.06f, 0.06f, 0.04f), H(0xffd23c), null, 0.006f);
                        var leaf = Geo.Slab("straw_leaf", Geo.Leaf(0.5f, 0.16f), 0.02f);
                        O(leaf, fl, new Vector3(-0.07f, -0.05f, -0.01f), new Vector3(0, 0, 130f), H(0x6ab84a), 0.006f);
                        O(leaf, fl, new Vector3(0.08f, -0.05f, -0.01f), new Vector3(0, 0, -140f), H(0x6ab84a), 0.006f);
                        return true;
                    }
                case "hat_knight":
                    {
                        // 은색 투구(몸 위쪽을 감쌈, 얼굴 구멍) + 이마 금색 면갑(세로 틈) + 가운데 볏 + 빨간 깃털
                        Color steel = H(0xc8ccd6), gold = a, red = b;
                        var hd = Geo.Node(t, "helm", new Vector3(0, -0.68f, 0));
                        hd.localScale = new Vector3(0.92f, 0.84f, 0.88f);
                        O(HoodShell("knight_shell2", 1f, 90f, -22f, 44f, 26f, -6f, 1f, 0.04f), hd, Vector3.zero, Vector3.zero, steel, 0.012f);
                        O(Geo.Tube("knight_rim2", HoleRim(1f, 44f, 26f, -6f, 1f), k => 0.035f, 8, false, 1f, 1f, true), hd, Vector3.zero, Vector3.zero, H(0x9aa0b0), 0.01f);
                        O(Geo.Tube("knight_hem", RingXZ(Mathf.Cos(22f * Mathf.Deg2Rad) + 0.01f, 48), k => 0.04f, 8, false, 1f, 1f, true), hd, new Vector3(0, -Mathf.Sin(22f * Mathf.Deg2Rad), 0), Vector3.zero, gold, 0.008f);
                        // 면갑: 얼굴 구멍 위 띠 (위도 30~52도)
                        float lat = 41f * Mathf.Deg2Rad, vr = Mathf.Cos(lat) + 0.02f, vy = Mathf.Sin(lat);
                        var vis = new List<Vector3>();
                        for (int i = 0; i <= 24; i++) { float k = Mathf.Lerp(-60f, 60f, i / 24f) * Mathf.Deg2Rad; vis.Add(new Vector3(Mathf.Sin(k) * vr, vy, Mathf.Cos(k) * vr)); }
                        var vn = Geo.Node(hd, "visor", Vector3.zero);
                        O(Geo.Tube("knight_visor2", vis.ToArray(), k => 0.2f, 8, true, 0.2f, 1f), vn, Vector3.zero, Vector3.zero, gold, 0.012f);
                        for (int i = -3; i <= 3; i++)
                        {
                            float k = i * 13f * Mathf.Deg2Rad;
                            var sl = P(PrimitiveType.Cube, vn, new Vector3(Mathf.Sin(k) * (vr + 0.04f), vy, Mathf.Cos(k) * (vr + 0.04f)), new Vector3(0.05f, 0.26f, 0.02f), H(0x3a3040), null, 0f);
                            sl.transform.localRotation = Quaternion.Euler(0, i * 13f, 0) * Quaternion.Euler(-lat * Mathf.Rad2Deg * 0.6f, 0, 0);
                        }
                        var ridge = new List<Vector3>();
                        for (int i = 0; i <= 20; i++) { float th = Mathf.Lerp(55f, 175f, i / 20f) * Mathf.Deg2Rad; ridge.Add(new Vector3(0, Mathf.Sin(th) * 1.01f, Mathf.Cos(th) * 1.01f)); }
                        O(Geo.Tube("knight_ridge2", ridge.ToArray(), k => 0.05f, 6, true, 0.6f, 1.3f), hd, Vector3.zero, Vector3.zero, gold, 0.01f);
                        // 깃털: 꼭대기에서 뒤로 휘는 빨간 잎 여러 장
                        var pl = Geo.Node(t, "plume", new Vector3(0, 0.15f, -0.05f));
                        Sp(pl, Vector3.zero, Vector3.one * 0.12f, gold, null, 0.008f);
                        var feather = Geo.Slab("knight_feather2", Geo.Leaf(0.34f, 0.55f), 0.05f);
                        for (int i = 0; i < 5; i++)
                            Os(feather, pl, new Vector3(0, 0.02f, -0.025f * i), new Vector3(-20f - i * 16f, 90f, 0), Vector3.one * (1f - i * 0.08f), Color.Lerp(red, H(0xff6a5a), i * 0.15f), 0.008f);
                        CosFx.On(pl).swing = 4f; CosFx.On(pl).swingAxis = Vector3.right; CosFx.On(pl).swingSpd = 2.5f;
                        return true;
                    }
                case "hat_astro":
                    {
                        // 몸 전체를 감싸는 투명 공기방울 헬멧 + 은색 목둘레(금 볼트) + 반짝 하이라이트
                        var hd = Geo.Node(t, "bubble", new Vector3(0, -0.66f, 0.0f));
                        hd.localScale = new Vector3(1.04f, 0.96f, 1.0f);
                        var bp = new List<Vector2>();
                        for (int i = 0; i <= 18; i++) { float k = Mathf.Lerp(-55f, 90f, i / 18f) * Mathf.Deg2Rad; bp.Add(new Vector2(Mathf.Cos(k), Mathf.Sin(k))); }
                        bp[18] = new Vector2(0f, 1f);
                        GlassPart(hd, Geo.Lathe("astro_bubble2", bp.ToArray(), 48, null, false), Vector3.zero, new Color(0.75f, 0.9f, 1f, 0.2f));
                        float cy = -Mathf.Sin(55f * Mathf.Deg2Rad), cr = Mathf.Cos(55f * Mathf.Deg2Rad);
                        O(Geo.Tube("astro_collar3", RingXZ(cr + 0.03f, 48), k => 0.09f, 10, false, 1f, 0.7f, true), hd, new Vector3(0, cy, 0), Vector3.zero, H(0xd8dce6), 0.012f);
                        O(Geo.Tube("astro_collar4", RingXZ(cr + 0.06f, 48), k => 0.04f, 8, false, 1f, 1f, true), hd, new Vector3(0, cy + 0.08f, 0), Vector3.zero, H(0x9aa2b8), 0f);
                        for (int i = 0; i < 8; i++) { float ang = i * 45f * Mathf.Deg2Rad; Sp(hd, new Vector3(Mathf.Cos(ang) * (cr + 0.1f), cy, Mathf.Sin(ang) * (cr + 0.1f)), Vector3.one * 0.05f, H(0xffc93c), H(0x604010), 0f); }
                        var hl = new List<Vector3>();
                        for (int i = 0; i <= 12; i++) { float k = Mathf.Lerp(20f, 60f, i / 12f) * Mathf.Deg2Rad; hl.Add(new Vector3(-Mathf.Cos(k) * 0.55f, Mathf.Sin(k) * 0.98f * 0.95f, Mathf.Cos(k) * 0.78f)); }
                        O(Geo.Tube("astro_hl2", hl.ToArray(), k => 0.035f * Mathf.Sin(k * Mathf.PI) + 0.006f, 6), hd, Vector3.zero, Vector3.zero, Color.white, 0f, Color.white * 0.7f);
                        return true;
                    }
                case "hat_berry":
                    {
                        // 딸기: 빨간 둥근 모자 + 노란 씨 + 초록 꼭지 잎 + 줄기
                        var c = Geo.Node(t, "berry", Vector3.zero);
                        O(Geo.Lathe("berry_cap", new[] { new Vector2(0.5f, -0.12f), new Vector2(0.53f, 0.02f), new Vector2(0.5f, 0.17f), new Vector2(0.42f, 0.3f), new Vector2(0.28f, 0.39f), new Vector2(0.0f, 0.43f) }, 40), c, Vector3.zero, Vector3.zero, a);
                        for (int i = 0; i < 26; i++)
                        {
                            float ang = i * 137.5f * Mathf.Deg2Rad, y = Mathf.Lerp(-0.06f, 0.3f, (i % 7) / 6f);
                            float r = y < 0.0f ? 0.53f : y < 0.17f ? 0.52f : y < 0.3f ? 0.44f : 0.3f;
                            if (Mathf.Sin(ang) < -0.2f && y < 0.05f) continue;
                            var sd = Sp(c, new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r), new Vector3(0.035f, 0.05f, 0.02f), H(0xffe27a), null, 0f);
                            sd.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(ang), 0.2f, Mathf.Sin(ang)));
                        }
                        var leaf = Geo.Slab("berry_leaf", Geo.Leaf(0.42f, 0.26f), 0.03f);
                        for (int i = 0; i < 7; i++)
                        {
                            float ang = i * (360f / 7f);
                            var lf = Geo.Node(c, "leaf", new Vector3(0, 0.41f, 0), new Vector3(0, ang, 0));
                            O(leaf, lf, Vector3.zero, new Vector3(-70f, 0, 0), b, 0.008f);
                        }
                        O(Geo.Tube("berry_stem", Geo.Spline(new[] { new Vector3(0, 0.4f, 0), new Vector3(0.01f, 0.5f, 0), new Vector3(0.04f, 0.56f, 0) }, 4), k => Mathf.Lerp(0.028f, 0.02f, k), 6), c, Vector3.zero, Vector3.zero, Color.Lerp(b, Color.black, 0.15f), 0.008f);
                        return true;
                    }
                case "hat_grad":
                    {
                        // 학사모: 둥근 모자 몸통 + 납작한 네모 판 + 단추 + 금색 술
                        O(Geo.Lathe("grad_cap", new[] { new Vector2(0.42f, -0.03f), new Vector2(0.43f, 0.12f), new Vector2(0.37f, 0.2f), new Vector2(0.0f, 0.21f) }, 40), t, Vector3.zero, Vector3.zero, a);
                        var board = P(PrimitiveType.Cube, t, new Vector3(0, 0.23f, 0), new Vector3(0.92f, 0.05f, 0.92f), a, null, 0.012f);
                        board.transform.localRotation = Quaternion.Euler(-6f, 45f, 0);
                        P(PrimitiveType.Cylinder, t, new Vector3(0, 0.265f, 0), new Vector3(0.08f, 0.015f, 0.08f), b, b * 0.2f, 0.006f);
                        var cord = Geo.Spline(new[] { new Vector3(0, 0.27f, 0), new Vector3(0.25f, 0.27f, 0.1f), new Vector3(0.44f, 0.23f, 0.18f), new Vector3(0.47f, 0.05f, 0.2f) }, 5);
                        O(Geo.Tube("grad_cord", cord, k => 0.013f, 6), t, Vector3.zero, Vector3.zero, b, 0.006f, b * 0.15f);
                        Sp(t, new Vector3(0.47f, 0.04f, 0.2f), Vector3.one * 0.05f, b, b * 0.15f, 0.006f);
                        O(Geo.Lathe("grad_tassel", new[] { new Vector2(0.025f, 0f), new Vector2(0.045f, -0.1f), new Vector2(0.05f, -0.16f), new Vector2(0.0f, -0.17f) }, 12), t, new Vector3(0.47f, 0.03f, 0.2f), Vector3.zero, b, 0.008f, b * 0.15f);
                        return true;
                    }
                case "hat_bunny":
                    {
                        // 흰 머리띠 + 긴 토끼 귀 두 개(분홍 안쪽, 오른쪽 귀는 바깥으로 살짝 꺾임)
                        var band = Geo.Arc(new Vector3(0, -0.32f, 0), 0.47f, 8f, 172f, 28);
                        O(Geo.Tube("bun_band", band, k => 0.035f, 8, true, 1f, 1.5f), t, new Vector3(0, 0, 0.02f), Vector3.zero, a, 0.01f);
                        var ear = Geo.Slab("bun_ear2", Geo.Leaf(0.34f, 0.62f), 0.07f);
                        var inner = Geo.Slab("bun_ear2_in", Geo.Leaf(0.18f, 0.46f), 0.075f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float ra = (90f - s * 26f) * Mathf.Deg2Rad;
                            Vector3 at = new Vector3(0, -0.32f, 0) + new Vector3(Mathf.Cos(ra), Mathf.Sin(ra), 0) * 0.47f;
                            var e = Geo.Node(t, "ear", at + new Vector3(0, -0.06f, 0.02f), new Vector3(s > 0 ? -8f : 0f, 0, -s * (s > 0 ? 30f : 10f)));
                            O(ear, e, Vector3.zero, Vector3.zero, a);
                            O(inner, e, new Vector3(0, 0.1f, 0.01f), Vector3.zero, b, 0f);
                            if (s > 0) { CosFx.On(e).swing = 6f; CosFx.On(e).swingAxis = Vector3.forward; CosFx.On(e).swingSpd = 2.2f; }
                        }
                        return true;
                    }
                case "hat_pumpkin":
                    {
                        // 골이 진 주황 호박 (잭오랜턴 얼굴이 노랗게 빛남) + 꼬불 줄기 + 잎
                        O(Geo.Lathe("pump_body", new[] { new Vector2(0.44f, -0.06f), new Vector2(0.53f, 0.04f), new Vector2(0.55f, 0.16f), new Vector2(0.5f, 0.3f), new Vector2(0.36f, 0.4f), new Vector2(0.1f, 0.43f), new Vector2(0.0f, 0.42f) }, 64,
                            (ang, r, y) => { float k = 1f - 0.07f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 4f)), 0.5f) * Mathf.Clamp01(r / 0.2f); return new Vector3(Mathf.Cos(ang) * r * k, y, Mathf.Sin(ang) * r * k); }), t, Vector3.zero, Vector3.zero, a, 0.014f);
                        Color glow = H(0xffd84a);
                        var face = Geo.Node(t, "jack", new Vector3(0, 0.15f, 0.535f), new Vector3(8f, 0, 0));
                        var eye = Geo.Slab("pump_eye", new List<Vector2> { new Vector2(-0.07f, -0.04f), new Vector2(0.07f, -0.04f), new Vector2(0f, 0.07f) }, 0.04f);
                        O(eye, face, new Vector3(-0.15f, 0.06f, 0), new Vector3(0, 0, -8f), glow, 0f, glow * 0.8f);
                        O(eye, face, new Vector3(0.15f, 0.06f, 0), new Vector3(0, 0, 8f), glow, 0f, glow * 0.8f);
                        var mouth = new List<Vector2>();
                        for (int i = 0; i <= 12; i++) { float x = Mathf.Lerp(-0.2f, 0.2f, i / 12f); mouth.Add(new Vector2(x, -0.05f - 0.06f * Mathf.Cos(x / 0.2f * Mathf.PI / 2f) + (i % 4 == 2 ? 0.035f : 0f))); }
                        for (int i = 12; i >= 0; i--) { float x = Mathf.Lerp(-0.2f, 0.2f, i / 12f); mouth.Add(new Vector2(x, -0.03f - 0.02f * Mathf.Cos(x / 0.2f * Mathf.PI / 2f) - (i % 4 == 0 && i > 0 && i < 12 ? 0.03f : 0f))); }
                        O(Geo.Slab("pump_mouth", mouth, 0.04f), face, new Vector3(0, -0.02f, 0), Vector3.zero, glow, 0f, glow * 0.8f);
                        var stem = Geo.Spline(new[] { new Vector3(0, 0.38f, 0), new Vector3(0.01f, 0.5f, 0), new Vector3(0.06f, 0.58f, 0), new Vector3(0.13f, 0.6f, 0.0f) }, 5);
                        O(Geo.Tube("pump_stem", stem, k => Mathf.Lerp(0.05f, 0.03f, k), 7), t, Vector3.zero, Vector3.zero, b, 0.01f);
                        var curl = Geo.Helix(0.03f, 0.08f, 1.6f);
                        O(Geo.Tube("pump_curl", curl, k => 0.008f, 5), t, new Vector3(0.12f, 0.5f, 0.03f), new Vector3(0, 0, 70f), b, 0f);
                        O(Geo.Slab("pump_leaf", Geo.Leaf(0.5f, 0.2f), 0.025f), t, new Vector3(-0.04f, 0.47f, 0.02f), new Vector3(-20f, 20f, 115f), Color.Lerp(b, Color.white, 0.15f), 0.008f);
                        return true;
                    }
                case "hat_snowman":
                    {
                        // 머리 위 작은 눈사람 머리 (숯 눈, 당근 코, 미소) + 작은 실크햇 + 나뭇가지 팔
                        var s = Geo.Node(t, "snow", new Vector3(0, 0.02f, 0.02f));
                        Sp(s, new Vector3(0, 0.2f, 0), new Vector3(0.48f, 0.44f, 0.46f), H(0xfbfdff), null, 0.014f);
                        for (int k = -1; k <= 1; k += 2) Sp(s, new Vector3(k * 0.08f, 0.26f, 0.2f), new Vector3(0.05f, 0.06f, 0.03f), H(0x1a1a22), null, 0f);
                        Rot(O(Geo.Lathe("snow_nose", new[] { new Vector2(0.035f, 0f), new Vector2(0.0f, 0.16f) }, 10), s, new Vector3(0, 0.2f, 0.21f), Vector3.zero, H(0xff8a2a), 0.006f), 80f, 0, 0);
                        for (int k = 0; k < 5; k++) { float x = Mathf.Lerp(-0.08f, 0.08f, k / 4f); Sp(s, new Vector3(x, 0.12f - 0.03f * Mathf.Cos(x / 0.08f * 1.2f), 0.2f), Vector3.one * 0.022f, H(0x1a1a22), null, 0f); }
                        // 실크햇
                        var hat = Geo.Node(s, "tophat", new Vector3(0.02f, 0.4f, 0), new Vector3(0, 0, -8f));
                        P(PrimitiveType.Cylinder, hat, Vector3.zero, new Vector3(0.3f, 0.012f, 0.3f), H(0x22202a), null, 0.008f);
                        P(PrimitiveType.Cylinder, hat, new Vector3(0, 0.09f, 0), new Vector3(0.19f, 0.09f, 0.19f), H(0x22202a), null, 0.008f);
                        P(PrimitiveType.Cylinder, hat, new Vector3(0, 0.03f, 0), new Vector3(0.195f, 0.025f, 0.195f), H(0xd8303a), null, 0f);
                        // 나뭇가지 팔
                        for (int k = -1; k <= 1; k += 2)
                        {
                            var br = Geo.Node(s, "twig", new Vector3(k * 0.2f, 0.17f, 0), new Vector3(0, 0, k * -20f));
                            O(Geo.Tube("snow_twig", new[] { Vector3.zero, new Vector3(0.12f, 0.03f, 0), new Vector3(0.24f, 0.08f, 0) }, q => Mathf.Lerp(0.016f, 0.01f, q), 5), br, Vector3.zero, new Vector3(0, k < 0 ? 180f : 0f, 0), H(0x6a4a2a), 0.005f);
                            O(Geo.Tube("snow_twig2", new[] { Vector3.zero, new Vector3(0.05f, 0.07f, 0) }, q => 0.009f, 5), br, new Vector3(k * 0.15f, 0.04f, 0), new Vector3(0, k < 0 ? 180f : 0f, 0), H(0x6a4a2a), 0.004f);
                        }
                        return true;
                    }
                case "hat_cloud":
                    {
                        // 머리 위에 둥실 뜬 먹구름 + 아래로 번쩍이는 번개 + 빗방울
                        var c = Geo.Node(t, "cloud", new Vector3(0, 0.42f, 0));
                        CosFx.On(c).swing = 5f; CosFx.On(c).swingAxis = Vector3.forward; CosFx.On(c).swingSpd = 1.6f;
                        Color cl = a, cd = Color.Lerp(a, Color.black, 0.18f);
                        Vector3[] puffs = { new Vector3(0, 0.1f, 0), new Vector3(-0.24f, 0.02f, 0.02f), new Vector3(0.25f, 0.03f, 0), new Vector3(-0.12f, 0.15f, -0.06f), new Vector3(0.13f, 0.17f, 0.02f), new Vector3(0.38f, -0.03f, -0.02f), new Vector3(-0.37f, -0.04f, 0f) };
                        float[] rs = { 0.36f, 0.28f, 0.3f, 0.28f, 0.26f, 0.2f, 0.2f };
                        for (int i = 0; i < puffs.Length; i++) Sp(c, puffs[i], new Vector3(rs[i], rs[i] * 0.88f, rs[i] * 0.9f), i < 5 ? cl : cd, null, 0.014f);
                        Sp(c, new Vector3(0, -0.06f, 0), new Vector3(0.82f, 0.18f, 0.42f), cd, null, 0.012f);
                        var bolt = Geo.Slab("cloud_bolt", Bolt(0.9f), 0.04f);
                        O(bolt, c, new Vector3(0.12f, -0.26f, 0.12f), new Vector3(0, 0, 8f), b, 0.006f, b * 0.9f);
                        O(bolt, c, new Vector3(-0.16f, -0.24f, 0.08f), new Vector3(0, 0, -12f), b, 0.006f, b * 0.9f);
                        var drop = Geo.Slab("cloud_drop", Geo.Leaf(0.06f, 0.09f), 0.03f);
                        Vector3[] dp = { new Vector3(-0.3f, -0.22f, 0.06f), new Vector3(0.32f, -0.2f, 0.04f), new Vector3(-0.02f, -0.3f, 0.1f) };
                        foreach (var d in dp) O(drop, c, d, new Vector3(0, 0, 180f), H(0xffe86a), 0f, H(0x806010));
                        Sparkles(c, 3f, b, 0.4f, 0.06f);
                        return true;
                    }
                case "hat_coins":
                    {
                        // 금관 + 꼭대기 금화 탑 + 반짝 별
                        var c = Geo.Node(t, "crown", Vector3.zero, Vector3.zero, 1.05f);
                        System.Func<float, float> Hgt = ang =>
                        {
                            float u = Mathf.Repeat(5f * (ang - Mathf.PI / 2f) / (Mathf.PI * 2f), 1f);
                            float tri = 1f - Mathf.Abs(u * 2f - 1f);
                            return 0.12f + 0.16f * Mathf.Pow(1f - tri, 1.5f);
                        };
                        Geo.LatheFn outer = (ang, r, y) => new Vector3(Mathf.Cos(ang) * r, y * Hgt(ang), Mathf.Sin(ang) * r);
                        O(Geo.Lathe("coinc_out", new[] { new Vector2(0.36f, 0f), new Vector2(0.4f, 1f) }, 80, outer, false), c, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("coinc_in", new[] { new Vector2(0.39f, 1f), new Vector2(0.35f, 0f) }, 80, outer, false, true), c, Vector3.zero, Vector3.zero, a * 0.78f, 0f);
                        O(Geo.Lathe("coinc_rim", new[] { new Vector2(0.36f, -0.01f), new Vector2(0.39f, -0.01f), new Vector2(0.395f, 0.05f), new Vector2(0.37f, 0.055f) }, 48, null, false), c, Vector3.zero, Vector3.zero, a * 0.9f, 0.008f);
                        for (int i = 0; i < 5; i++)
                        {
                            float ang = Mathf.PI / 2f + i * Mathf.PI * 2f / 5f;
                            Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                            Sp(c, dir * 0.4f + Vector3.up * 0.29f, Vector3.one * 0.065f, Color.Lerp(a, Color.white, 0.25f), null, 0.008f);
                            var star = O(Geo.Slab("coinc_star", Geo.StarPts(4, 0.06f, 0.022f), 0.025f), c, dir * 0.4f + Vector3.up * 0.11f, Vector3.zero, Color.Lerp(a, Color.white, 0.5f), 0.006f, a * 0.3f);
                            star.transform.localRotation = Quaternion.LookRotation(dir);
                        }
                        // 금화 탑 (살짝 비뚤게 쌓임)
                        var stack = Geo.Node(c, "stack", new Vector3(0, 0.1f, 0));
                        for (int i = 0; i < 6; i++)
                        {
                            float off = Mathf.Sin(i * 1.7f) * 0.025f;
                            P(PrimitiveType.Cylinder, stack, new Vector3(off, i * 0.052f, Mathf.Cos(i * 2.1f) * 0.02f), new Vector3(0.24f, 0.024f, 0.24f), b, b * 0.15f, 0.006f);
                        }
                        var top = Geo.Node(stack, "topcoin", new Vector3(0.03f, 0.36f, 0.02f), new Vector3(60f, 0, 20f));
                        P(PrimitiveType.Cylinder, top, Vector3.zero, new Vector3(0.24f, 0.024f, 0.24f), b, b * 0.15f, 0.006f);
                        P(PrimitiveType.Cylinder, top, new Vector3(0, 0.026f, 0), new Vector3(0.15f, 0.004f, 0.15f), Color.Lerp(b, Color.white, 0.3f), null, 0f);
                        var sp = Geo.Slab("coinc_spark", Geo.StarPts(4, 0.08f, 0.02f), 0.02f);
                        O(sp, c, new Vector3(-0.5f, 0.35f, 0.1f), Vector3.zero, H(0xfff38a), 0f, H(0xa08020));
                        O(sp, c, new Vector3(0.52f, 0.48f, 0.0f), Vector3.zero, H(0xfff38a), 0f, H(0xa08020));
                        Sparkles(c, 4f, H(0xfff38a), 0.55f, 0.06f);
                        return true;
                    }
            }
            return false;
        }

        // 투명 유리 (우주 헬멧): BaseBuild 유리와 같은 반투명 셰이더
        static Material glassMat;
        static GameObject GlassPart(Transform p, Mesh src, Vector3 pos, Color tint)
        {
            var m = Object.Instantiate(src);
            var cols = new Color[m.vertexCount];
            for (int i = 0; i < cols.Length; i++) cols[i] = tint;
            m.colors = cols;
            if (glassMat == null)
            {
                var sh = Resources.Load<Shader>("DopaminFx");
                if (sh == null) sh = Shader.Find("Dopamin/Fx");
                glassMat = new Material(sh);
                glassMat.SetFloat("_SrcBlend", 5f);
                glassMat.SetFloat("_DstBlend", 10f);
                glassMat.SetFloat("_Boost", 1f);
                glassMat.renderQueue = 3000;
            }
            var g = new GameObject("glass_" + src.name);
            g.transform.SetParent(p, false);
            g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var rd = g.AddComponent<MeshRenderer>();
            rd.sharedMaterial = glassMat;
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
    }
}
