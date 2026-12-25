using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 상점 모자 12개 + 얼굴 6개: 유저가 뽑아 온 제미나이 그림(2026-12-06) 모양대로 다시 만듦
    // 모자 좌표: 머리 폭 1 기준, y=0 이 정수리 바로 아래, +z 가 얼굴 앞
    // 얼굴 좌표: 원점이 두 눈 가운데 앞면, eyeX = 눈 좌우 간격, lr = 렌즈 반지름
    public static class CosRef
    {
        static Color H(uint h) { return DB.Hex(h); }
        static GameObject P(PrimitiveType t, Transform p, Vector3 pos, Vector3 s, Color c, Color? em = null, float ol = 0.02f) { return Toon.Prim(t, p, pos, s, c, ol, em); }
        static GameObject O(Mesh m, Transform p, Vector3 pos, Vector3 eu, Color c, float ol = 0.012f, Color? em = null) { return Geo.Obj(m, p, pos, eu, Vector3.one, c, ol, em); }

        // 털 방울 (작은 공 여러 개를 뭉침)
        static void Pom(Transform p, Vector3 at, float r, Color c)
        {
            P(PrimitiveType.Sphere, p, at, Vector3.one * r * 2f, c, null, 0.012f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f, y = (i % 3 - 1) * 0.5f;
                Vector3 d = new Vector3(Mathf.Cos(a), y, Mathf.Sin(a)).normalized * r * 0.62f;
                P(PrimitiveType.Sphere, p, at + d, Vector3.one * r * 1.05f, c, null, 0f);
            }
        }

        // 머리띠 (고양이 귀, 더듬이 공용)
        static readonly Vector3 BandC = new Vector3(0, -0.32f, 0);
        const float BandR = 0.47f;
        static Vector3 BandAt(float deg) { float a = deg * Mathf.Deg2Rad; return BandC + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * BandR; }
        static void Band(Transform t, Color c)
        {
            O(Geo.Tube("hband", Geo.Arc(BandC, BandR, 8f, 172f, 28), k => 0.032f, 8, true, 1f, 1.5f), t, new Vector3(0, 0, 0.02f), Vector3.zero, c, 0.01f);
        }

        // 2색 사선 줄무늬 원뿔 (파티 고깔)
        static void StripeCone(Transform p, float r0, float h, int bands, Color c1, Color c2)
        {
            float bh = h / bands;
            int seg = 40;
            for (int k = -2; k < bands; k++)
            {
                string key = "pcone" + r0 + "_" + h + "_" + bands + "_" + k;
                var v = new List<Vector3>(); var tr = new List<int>();
                bool any = false;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f, off = 2f * i / seg;
                    float y0 = Mathf.Clamp((k + off) * bh, 0f, h), y1 = Mathf.Clamp((k + 1 + off) * bh, 0f, h);
                    if (y1 - y0 > 0.0001f) any = true;
                    float ra = r0 * (1f - y0 / h), rb = r0 * (1f - y1 / h);
                    v.Add(new Vector3(Mathf.Cos(a) * ra, y0, Mathf.Sin(a) * ra));
                    v.Add(new Vector3(Mathf.Cos(a) * rb, y1, Mathf.Sin(a) * rb));
                }
                if (!any) continue;
                for (int i = 0; i < seg; i++) { int a = i * 2; tr.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
                var m = Geo.Make(key, v, tr);
                Geo.Obj(m, p, Vector3.zero, Vector3.zero, Vector3.one, ((k % 2) + 2) % 2 == 0 ? c1 : c2, 0f);
            }
            // 외곽선만 그리는 껍데기 (줄무늬 조각마다 선이 생기지 않게)
            Geo.Obj(Geo.Lathe("pcone_shell" + r0 + h, new[] { new Vector2(r0, 0f), new Vector2(0f, h) }, 32), p, Vector3.zero, Vector3.zero, Vector3.one * 0.995f, c1, 0.012f);
        }

        public static bool Hat(string id, Transform t, Color a, Color b)
        {
            switch (id)
            {
                case "hat_helmet":
                    {
                        // 노란 돔 + 가운데 등줄 + 앞챙 + 갈색 띠 + 빛나는 램프
                        O(Geo.Lathe("helm_dome", Geo.Dome(0.45f, 0.42f, 12), 36), t, Vector3.zero, Vector3.zero, a);
                        var ridge = new List<Vector3>();
                        for (int i = 0; i <= 16; i++) { float th = Mathf.Lerp(12f, 168f, i / 16f) * Mathf.Deg2Rad; ridge.Add(new Vector3(0, Mathf.Sin(th) * 0.43f, Mathf.Cos(th) * 0.46f)); }
                        O(Geo.Tube("helm_ridge", ridge.ToArray(), k => 0.04f, 8, true, 1.8f, 1f), t, Vector3.zero, Vector3.zero, Color.Lerp(a, Color.white, 0.12f), 0.01f);
                        O(Geo.Lathe("helm_brim", new[] { new Vector2(0.40f, -0.02f), new Vector2(0.56f, -0.04f), new Vector2(0.565f, -0.01f), new Vector2(0.42f, 0.02f) }, 40,
                            (ang, r, y) =>
                            {
                                float f = Mathf.Max(0f, Mathf.Sin(ang)); f *= f;
                                float rr = r > 0.45f ? 0.45f + (r - 0.45f) * (1f + 1.6f * f) : r;
                                return new Vector3(Mathf.Cos(ang) * rr, y - Mathf.Max(0f, rr - 0.45f) * 0.25f, Mathf.Sin(ang) * rr);
                            }), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("helm_band", new[] { new Vector2(0.452f, 0.0f), new Vector2(0.448f, 0.1f) }, 36, null, false), t, Vector3.zero, Vector3.zero, H(0x7a5a3a), 0.01f);
                        var lamp = Geo.Node(t, "lamp", new Vector3(0, 0.13f, 0.42f), new Vector3(80f, 0, 0));
                        O(Geo.Lathe("helm_lamp", new[] { new Vector2(0.08f, 0f), new Vector2(0.13f, 0.06f), new Vector2(0.135f, 0.11f), new Vector2(0.11f, 0.12f) }, 24), lamp, Vector3.zero, Vector3.zero, H(0x8c8c96));
                        P(PrimitiveType.Sphere, lamp, new Vector3(0, 0.12f, 0), new Vector3(0.2f, 0.06f, 0.2f), H(0xfff8d8), H(0xfff0b0), 0f);
                        P(PrimitiveType.Sphere, lamp, new Vector3(0, 0.13f, 0), new Vector3(0.32f, 0.02f, 0.32f), H(0xfff6c0), H(0xffe890), 0f);
                        return true;
                    }
                case "hat_party":
                    {
                        var c = Geo.Node(t, "cone", new Vector3(0.04f, -0.02f, 0), new Vector3(0, 0, -10f));
                        StripeCone(c, 0.27f, 0.64f, 5, Color.Lerp(a, Color.white, 0.3f), H(0xfff6fa));
                        Pom(c, new Vector3(0, 0.67f, 0), 0.075f, Color.Lerp(a, Color.white, 0.45f));
                        return true;
                    }
                case "hat_beanie":
                    {
                        O(Geo.Lathe("beanie_top", Geo.Dome(0.47f, 0.5f, 12, 0.08f), 48,
                            (ang, r, y) => { float k = 1f + 0.035f * Mathf.Abs(Mathf.Sin(ang * 8f)) * Mathf.Clamp01(r / 0.2f); return new Vector3(Mathf.Cos(ang) * r * k, y, Mathf.Sin(ang) * r * k); }), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("beanie_cuff", new[] { new Vector2(0.46f, -0.05f), new Vector2(0.5f, -0.04f), new Vector2(0.51f, 0.13f), new Vector2(0.47f, 0.16f) }, 64,
                            (ang, r, y) => { float k = r > 0.48f ? 1f + 0.03f * Mathf.Cos(ang * 36f) : 1f; return new Vector3(Mathf.Cos(ang) * r * k, y, Mathf.Sin(ang) * r * k); }), t, Vector3.zero, Vector3.zero, a * 0.9f);
                        Pom(t, new Vector3(0, 0.6f, 0), 0.13f, b);
                        return true;
                    }
                case "hat_sprout":
                    {
                        O(Geo.Lathe("sprout_dirt", Geo.Dome(0.13f, 0.07f, 6), 16), t, new Vector3(0, 0.02f, 0), Vector3.zero, H(0x7a4a2a));
                        P(PrimitiveType.Sphere, t, new Vector3(0.1f, 0.03f, 0.06f), Vector3.one * 0.05f, H(0x9a6a4a), null, 0f);
                        P(PrimitiveType.Sphere, t, new Vector3(-0.09f, 0.03f, -0.05f), Vector3.one * 0.04f, H(0x9a6a4a), null, 0f);
                        var stem = Geo.Spline(new[] { new Vector3(0, 0.05f, 0), new Vector3(0.03f, 0.16f, 0), new Vector3(-0.01f, 0.27f, 0), new Vector3(0, 0.32f, 0) }, 5);
                        O(Geo.Tube("sprout_stem", stem, k => Mathf.Lerp(0.028f, 0.02f, k), 8), t, Vector3.zero, Vector3.zero, H(0xb8d860), 0.008f);
                        var leaf = Geo.Slab("sprout_leaf", Geo.Leaf(0.55f, 0.26f), 0.03f);
                        O(leaf, t, new Vector3(0, 0.31f, 0), new Vector3(15f, 0, 68f), a);
                        O(leaf, t, new Vector3(0, 0.31f, 0), new Vector3(15f, 0, -62f), a);
                        var vein = Geo.Tube("sprout_vein", new[] { new Vector3(0, 0.02f, 0), new Vector3(0, 0.2f, 0) }, k => 0.006f, 5);
                        O(vein, t, new Vector3(0, 0.31f, 0.016f), new Vector3(15f, 0, 68f), b, 0f);
                        O(vein, t, new Vector3(0, 0.31f, 0.016f), new Vector3(15f, 0, -62f), b, 0f);
                        return true;
                    }
                case "hat_cat":
                    {
                        Band(t, a);
                        var ear = Geo.Slab("cat_ear", EarPts(0.3f, 0.3f), 0.07f);
                        var inner = Geo.Slab("cat_ear_in", EarPts(0.18f, 0.2f), 0.075f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 at = BandAt(90f - s * 34f);
                            var e = Geo.Node(t, "ear", at + new Vector3(0, -0.02f, 0.02f), new Vector3(0, 0, -s * 22f));
                            O(ear, e, Vector3.zero, Vector3.zero, a);
                            O(inner, e, new Vector3(0, 0.03f, 0.008f), Vector3.zero, b, 0f);
                            P(PrimitiveType.Sphere, e, new Vector3(-s * 0.02f, 0.08f, 0.045f), new Vector3(0.07f, 0.09f, 0.04f), H(0xfff6f8), null, 0f);
                            P(PrimitiveType.Sphere, e, new Vector3(s * 0.03f, 0.05f, 0.045f), new Vector3(0.05f, 0.06f, 0.03f), H(0xfff6f8), null, 0f);
                        }
                        return true;
                    }
                case "hat_bow":
                    {
                        var bow = Geo.Node(t, "bow", new Vector3(0, 0.14f, 0.1f), new Vector3(-18f, 0, 0));
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var loop = P(PrimitiveType.Sphere, bow, new Vector3(s * 0.19f, 0.04f, 0), new Vector3(0.34f, 0.24f, 0.13f), a, null, 0.015f);
                            loop.transform.localRotation = Quaternion.Euler(0, 0, s * -16f);
                            P(PrimitiveType.Sphere, bow, new Vector3(s * 0.13f, 0.035f, 0.055f), new Vector3(0.13f, 0.1f, 0.04f), a * 0.82f, null, 0f);
                            var tail = new List<Vector2> { new Vector2(-0.045f, 0f), new Vector2(0.045f, 0f), new Vector2(0.075f, -0.22f), new Vector2(0.03f, -0.18f), new Vector2(-0.01f, -0.24f) };
                            O(Geo.Slab("bow_tail", tail, 0.035f), bow, new Vector3(s * 0.03f, -0.02f, 0.02f), new Vector3(0, 0, s * 28f), a * 0.95f);
                        }
                        P(PrimitiveType.Sphere, bow, new Vector3(0, 0.03f, 0.03f), new Vector3(0.12f, 0.13f, 0.1f), Color.Lerp(a, b, 0.25f), null, 0.012f);
                        return true;
                    }
                case "hat_top":
                    {
                        O(Geo.Lathe("top_brim", new[] { new Vector2(0.3f, -0.01f), new Vector2(0.58f, -0.01f), new Vector2(0.6f, 0.015f), new Vector2(0.3f, 0.03f) }, 48,
                            (ang, r, y) => { float k = Mathf.Clamp01((r - 0.36f) / 0.24f); float c = Mathf.Cos(ang); return new Vector3(c * r, y + 0.09f * c * c * Mathf.Pow(k, 1.5f), Mathf.Sin(ang) * r * 0.94f); }), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("top_crown", new[] { new Vector2(0.31f, 0.0f), new Vector2(0.325f, 0.25f), new Vector2(0.34f, 0.52f), new Vector2(0.0f, 0.53f) }, 40,
                            (ang, r, y) => new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r * 0.94f)), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("top_band", new[] { new Vector2(0.318f, 0.03f), new Vector2(0.322f, 0.14f) }, 40,
                            (ang, r, y) => new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r * 0.94f), false), t, Vector3.zero, Vector3.zero, b, 0.008f);
                        return true;
                    }
                case "hat_cowboy":
                    {
                        O(Geo.Lathe("cb_brim", new[] { new Vector2(0.32f, -0.03f), new Vector2(0.72f, -0.03f), new Vector2(0.73f, -0.005f), new Vector2(0.32f, 0.015f) }, 56,
                            (ang, r, y) =>
                            {
                                float k = Mathf.Clamp01((r - 0.34f) / 0.38f), c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                                return new Vector3(c * r, y + 0.2f * c * c * k * k - 0.05f * s * s * k, s * r * 0.92f);
                            }), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("cb_crown", new[] { new Vector2(0.33f, 0.0f), new Vector2(0.325f, 0.18f), new Vector2(0.29f, 0.32f), new Vector2(0.2f, 0.37f), new Vector2(0.1f, 0.375f), new Vector2(0f, 0.37f) }, 40,
                            (ang, r, y) =>
                            {
                                float x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r * 1.08f;
                                float crease = 0.07f * Mathf.Exp(-(x * x) / 0.008f) * Mathf.Clamp01((y - 0.22f) / 0.14f);
                                return new Vector3(x, y - crease, z);
                            }), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("cb_band", new[] { new Vector2(0.335f, 0.03f), new Vector2(0.333f, 0.1f) }, 40, (ang, r, y) => new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r * 1.08f), false), t, Vector3.zero, Vector3.zero, b, 0.008f);
                        return true;
                    }
                case "hat_antenna":
                    {
                        Band(t, b);
                        var spring = Geo.Tube("ant_spring", Geo.Helix(0.03f, 0.27f, 5.5f), k => 0.011f, 6);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 at = BandAt(90f - s * 28f);
                            O(spring, t, at + new Vector3(0, 0, 0.02f), new Vector3(0, 0, -s * 20f), H(0xc8ccd8), 0.006f);
                            var bob = Geo.Node(t, "bob", new Vector3(s * 0.32f, 0.4f, 0.02f));
                            P(PrimitiveType.Sphere, bob, Vector3.zero, Vector3.one * 0.13f, a, a * 0.75f, 0.01f);
                            P(PrimitiveType.Sphere, bob, new Vector3(-0.02f, 0.025f, 0.04f), Vector3.one * 0.04f, Color.white, Color.white * 0.8f, 0f);
                        }
                        return true;
                    }
                case "hat_wizard":
                    {
                        O(Geo.Lathe("wiz_brim", new[] { new Vector2(0.3f, -0.015f), new Vector2(0.64f, -0.03f), new Vector2(0.65f, -0.005f), new Vector2(0.3f, 0.025f) }, 56,
                            (ang, r, y) => { float k = Mathf.Clamp01((r - 0.3f) / 0.34f); return new Vector3(Mathf.Cos(ang) * r, y + 0.03f * Mathf.Sin(ang * 5f + 0.6f) * k - 0.03f * k * k, Mathf.Sin(ang) * r); }), t, Vector3.zero, Vector3.zero, a);
                        var prof = new Vector2[13];
                        for (int i = 0; i <= 12; i++) { float k = i / 12f; prof[i] = new Vector2(0.34f * Mathf.Pow(1f - k, 1.05f), k * 0.95f); }
                        O(Geo.Lathe("wiz_cone", prof, 32,
                            (ang, r, y) =>
                            {
                                float k = y / 0.95f, bend = Mathf.Pow(k, 2.4f);
                                return new Vector3(Mathf.Cos(ang) * r + 0.12f * Mathf.Pow(k, 3f), y - 0.18f * Mathf.Pow(Mathf.Max(0f, k - 0.6f), 2f) * 6f, Mathf.Sin(ang) * r - 0.34f * bend);
                            }), t, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("wiz_band", new[] { new Vector2(0.335f, 0.03f), new Vector2(0.318f, 0.12f) }, 32, null, false), t, Vector3.zero, Vector3.zero, a * 0.72f, 0.008f);
                        O(Geo.Slab("wiz_star", Geo.StarPts(5, 0.075f, 0.034f), 0.03f), t, new Vector3(0, 0.075f, 0.335f), new Vector3(-5f, 0, 0), b, 0.008f, b * 0.35f);
                        return true;
                    }
                case "hat_crown":
                    {
                        var c = Geo.Node(t, "crown", new Vector3(0, 0f, 0), Vector3.zero, 0.85f);
                        System.Func<float, float> Hgt = ang =>
                        {
                            float u = Mathf.Repeat(5f * (ang - Mathf.PI / 2f) / (Mathf.PI * 2f), 1f);
                            float tri = 1f - Mathf.Abs(u * 2f - 1f);
                            return 0.1f + 0.15f * Mathf.Pow(1f - tri, 1.6f);
                        };
                        Geo.LatheFn outer = (ang, r, y) => new Vector3(Mathf.Cos(ang) * r, y * Hgt(ang), Mathf.Sin(ang) * r);
                        O(Geo.Lathe("crown_out", new[] { new Vector2(0.28f, 0f), new Vector2(0.3f, 1f) }, 80, outer, false), c, Vector3.zero, Vector3.zero, a);
                        O(Geo.Lathe("crown_in", new[] { new Vector2(0.285f, 1f), new Vector2(0.265f, 0f) }, 80, outer, false, true), c, Vector3.zero, Vector3.zero, a * 0.8f, 0f);
                        O(Geo.Lathe("crown_rim", new[] { new Vector2(0.285f, 0f), new Vector2(0.31f, 0.0f), new Vector2(0.312f, 0.04f), new Vector2(0.29f, 0.045f) }, 48, null, false), c, Vector3.zero, Vector3.zero, a * 0.9f, 0.008f);
                        for (int i = 0; i < 5; i++)
                        {
                            float ang = Mathf.PI / 2f + i * Mathf.PI * 2f / 5f + Mathf.PI / 5f;
                            Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                            P(PrimitiveType.Sphere, c, dir * 0.3f + Vector3.up * 0.255f, Vector3.one * 0.06f, Color.Lerp(a, Color.white, 0.2f), null, 0.01f);
                            float ga = ang - Mathf.PI / 5f;
                            Vector3 gd = new Vector3(Mathf.Cos(ga), 0, Mathf.Sin(ga));
                            var g = P(PrimitiveType.Sphere, c, gd * 0.302f + Vector3.up * 0.085f, new Vector3(0.055f, 0.075f, 0.025f), b, b * 0.25f, 0.008f);
                            g.transform.localRotation = Quaternion.LookRotation(gd) * Quaternion.Euler(0, 0, 45f);
                        }
                        return true;
                    }
                case "hat_halo":
                    {
                        var bob = Geo.Node(t, "bob", new Vector3(0, 0.32f, 0), new Vector3(90f + 8f, 0, 0));
                        O(Geo.Tube("halo_ring", Geo.Circle(0.3f, 40), k => 0.042f, 10, false, 1f, 1f, true), bob, Vector3.zero, Vector3.zero, a, 0f, a * 0.85f);
                        O(Geo.Tube("halo_glow", Geo.Circle(0.3f, 40), k => 0.07f, 10, false, 1f, 0.5f, true), bob, Vector3.zero, Vector3.zero, Color.Lerp(a, Color.white, 0.5f), 0f, a * 0.5f);
                        return true;
                    }
            }
            return false;
        }

        // 둥근 삼각형 귀
        static List<Vector2> EarPts(float w, float h)
        {
            var o = new List<Vector2>();
            int n = 10;
            for (int i = 0; i <= n; i++) { float k = i / (float)n; o.Add(new Vector2(w * 0.5f * Mathf.Pow(1f - k, 0.9f) * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)), h * k)); }
            for (int i = n - 1; i >= 1; i--) { float k = i / (float)n; o.Add(new Vector2(-w * 0.5f * Mathf.Pow(1f - k, 0.9f) * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)), h * k)); }
            return o;
        }

        // ---------- 얼굴 ----------
        // eyeZ: 머리 앞뒤 중심까지 거리 (고글 끈이 머리를 두르는 데 씀)
        public static bool Face(string id, Transform t, Color a, Color b, float[] eyesX, float lr, int eyes, float eyeX, float eyeZ, Vector3 mouth, float w)
        {
            System.Func<float, float> Yaw = x => x == 0f ? 0f : -Mathf.Sign(x) * 14f; // 얼굴이 둥그니까 바깥 렌즈를 살짝 돌림
            System.Action<Color, float> Temples = (col, rad) =>
            {
                if (eyes == 0) return;
                float ox = eyesX[eyesX.Length - 1] + lr;
                var path = Geo.Spline(new[] { new Vector3(0, 0, 0), new Vector3(0.03f, 0.005f, -0.08f), new Vector3(0.05f, 0, -eyeZ * 0.55f) }, 5);
                var m = Geo.Tube("temple" + eyeZ.ToString("0.00"), path, k => rad, 6);
                O(m, t, new Vector3(ox - 0.01f, 0.01f, -0.03f), Vector3.zero, col, 0.006f);
                O(m, t, new Vector3(-ox + 0.01f, 0.01f, -0.03f), new Vector3(0, 0, 0), col, 0.006f).transform.localScale = new Vector3(-1, 1, 1);
            };
            System.Action<Color, float> Bridge = (col, rad) =>
            {
                if (eyes < 2) return;
                float hs = Mathf.Max(0.02f, eyeX - lr * 0.95f);
                var pts = new Vector3[7];
                for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(-hs, hs, i / 6f); pts[i] = new Vector3(x, lr * 0.25f + 0.03f * (1f - (x / hs) * (x / hs)), 0.035f); }
                O(Geo.Tube("bridge" + hs.ToString("0.000") + lr.ToString("0.000"), pts, k => rad, 6), t, Vector3.zero, Vector3.zero, col, 0.006f);
            };
            switch (id)
            {
                case "face_round":
                    {
                        var ring = Geo.Tube("round_ring" + lr.ToString("0.000"), Geo.Circle(lr * 1.08f, 28), k => 0.014f, 6, false, 1f, 1f, true);
                        foreach (var x in eyesX)
                        {
                            var n = Geo.Node(t, "lens", new Vector3(x, 0, 0.03f), new Vector3(0, Yaw(x), 0));
                            O(ring, n, Vector3.zero, Vector3.zero, a, 0.006f);
                            P(PrimitiveType.Capsule, n, new Vector3(-lr * 0.35f, lr * 0.35f, 0.005f), new Vector3(0.012f, lr * 0.25f, 0.005f), Color.white, Color.white * 0.6f, 0f).transform.localRotation = Quaternion.Euler(0, 0, -40f);
                        }
                        Bridge(a, 0.012f); Temples(a, 0.011f);
                        return true;
                    }
                case "face_sun":
                    {
                        // 비행사 선글라스: 아래 바깥쪽이 처진 물방울 렌즈 + 은색 테 + 이중 다리
                        foreach (var x in eyesX)
                        {
                            float s = x < 0f ? -1f : 1f;
                            var o = new List<Vector2>();
                            for (int i = 0; i < 28; i++)
                            {
                                float th = i / 28f * Mathf.PI * 2f, cx = Mathf.Cos(th), sy = Mathf.Sin(th);
                                float px = lr * 1.4f * cx, py = lr * 1.05f * sy * (sy < 0f ? 1.15f : 0.8f);
                                if (sy < 0f) px += lr * 0.25f * (-sy) * (cx > 0 ? 1f : 0.2f);
                                o.Add(new Vector2(px, py + lr * 0.08f));
                            }
                            var n = Geo.Node(t, "lens", new Vector3(x, 0, 0.035f), new Vector3(0, Yaw(x), 0));
                            n.localScale = new Vector3(s, 1, 1);
                            O(Geo.Slab("avi_lens" + lr.ToString("0.000"), o, 0.02f), n, Vector3.zero, Vector3.zero, b, 0f, b * 0.15f);
                            var frame = new Vector3[o.Count]; for (int i = 0; i < o.Count; i++) frame[i] = new Vector3(o[i].x, o[i].y, 0f);
                            O(Geo.Tube("avi_rim" + lr.ToString("0.000"), frame, k => 0.012f, 6, false, 1f, 1f, true), n, Vector3.zero, Vector3.zero, a, 0.005f);
                            P(PrimitiveType.Capsule, n, new Vector3(-lr * 0.55f, lr * 0.35f, 0.013f), new Vector3(0.018f, lr * 0.35f, 0.004f), Color.white, Color.white * 0.7f, 0f).transform.localRotation = Quaternion.Euler(0, 0, -50f);
                            P(PrimitiveType.Capsule, n, new Vector3(-lr * 0.15f, lr * 0.1f, 0.013f), new Vector3(0.01f, lr * 0.25f, 0.004f), Color.white, Color.white * 0.5f, 0f).transform.localRotation = Quaternion.Euler(0, 0, -50f);
                        }
                        if (eyes == 2)
                        {
                            float hs = Mathf.Max(0.02f, eyeX - lr * 1.3f);
                            O(Geo.Tube("avi_top" + hs.ToString("0.000"), new[] { new Vector3(-hs - 0.02f, lr * 0.85f, 0.035f), new Vector3(hs + 0.02f, lr * 0.85f, 0.035f) }, k => 0.01f, 6), t, Vector3.zero, Vector3.zero, Color.Lerp(a, Color.white, 0.2f), 0.004f);
                        }
                        Bridge(Color.Lerp(a, Color.white, 0.2f), 0.011f); Temples(Color.Lerp(a, Color.white, 0.2f), 0.011f);
                        return true;
                    }
                case "face_star":
                    {
                        var frame = Geo.Frame("star_frame" + lr.ToString("0.000"), Geo.StarPts(5, lr * 1.65f, lr * 0.85f), Geo.StarPts(5, lr * 1.22f, lr * 0.6f), 0.04f);
                        foreach (var x in eyesX)
                        {
                            var n = Geo.Node(t, "lens", new Vector3(x, 0.01f, 0.04f), new Vector3(0, Yaw(x), 0));
                            O(frame, n, Vector3.zero, Vector3.zero, a, 0.008f, a * 0.22f);
                            for (int i = 0; i < 6; i++)
                            {
                                float ang = Mathf.PI / 2f + i * 1.1f, rr = lr * (i % 2 == 0 ? 1.15f : 0.95f);
                                P(PrimitiveType.Sphere, n, new Vector3(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr, 0.022f), Vector3.one * 0.018f, Color.white, Color.white * 0.9f, 0f);
                            }
                        }
                        Bridge(a, 0.014f); Temples(a, 0.012f);
                        return true;
                    }
                case "face_goggle":
                    {
                        // 이마 위로 올려 쓴 광부 고글 + 머리를 두르는 끈
                        float up = lr * 2.3f;
                        var g = Geo.Node(t, "goggle", new Vector3(0, up, -0.02f), new Vector3(-22f, 0, 0));
                        float R = eyeZ * 0.98f + 0.03f;
                        O(Geo.Lathe("gog_strap" + R.ToString("0.00"), new[] { new Vector2(R, -0.05f), new Vector2(R, 0.05f) }, 40, null, false), g, new Vector3(0, -0.02f, -eyeZ + 0.02f), Vector3.zero, H(0x3a3a2e), 0.01f);
                        var cup = Geo.Lathe("gog_cup" + lr.ToString("0.000"), new[] { new Vector2(lr * 1.05f, 0f), new Vector2(lr * 1.22f, 0.02f), new Vector2(lr * 1.25f, 0.09f), new Vector2(lr * 1.02f, 0.11f) }, 28);
                        var rim = Geo.Tube("gog_rim" + lr.ToString("0.000"), Geo.Circle(lr * 1.12f, 28), k => 0.024f, 8, false, 1f, 1f, true);
                        foreach (var x in eyesX)
                        {
                            float gx = eyes == 1 ? 0f : Mathf.Sign(x) * Mathf.Max(Mathf.Abs(x), lr * 1.3f);
                            var n = Geo.Node(g, "cup", new Vector3(gx, 0, 0), new Vector3(90f, Yaw(x) * 0.6f, 0));
                            O(cup, n, Vector3.zero, Vector3.zero, a);
                            var front = Geo.Node(n, "front", new Vector3(0, 0.11f, 0), new Vector3(-90f, 0, 0));
                            O(rim, front, Vector3.zero, Vector3.zero, Color.Lerp(a, H(0xd8a060), 0.5f), 0.008f);
                            P(PrimitiveType.Sphere, front, new Vector3(0, 0, -0.005f), new Vector3(lr * 2.05f, lr * 2.05f, 0.05f), b, b * 0.45f, 0f);
                            P(PrimitiveType.Sphere, front, new Vector3(-lr * 0.35f, lr * 0.35f, 0.02f), new Vector3(lr * 0.5f, lr * 0.3f, 0.01f), Color.white, Color.white * 0.8f, 0f);
                        }
                        if (eyes == 2)
                        {
                            float hs = Mathf.Max(lr * 1.3f, eyeX) - lr * 1.2f;
                            O(Geo.Tube("gog_bridge" + hs.ToString("0.000"), new[] { new Vector3(-hs - 0.02f, 0, 0.05f), new Vector3(0, 0.02f, 0.06f), new Vector3(hs + 0.02f, 0, 0.05f) }, k => 0.022f, 6), g, Vector3.zero, Vector3.zero, a * 0.8f, 0.006f);
                        }
                        return true;
                    }
                case "face_mono":
                    {
                        float x = eyesX[0];
                        var n = Geo.Node(t, "mono", new Vector3(x, 0, 0.035f), new Vector3(0, Yaw(x), 0));
                        O(Geo.Tube("mono_ring" + lr.ToString("0.000"), Geo.Circle(lr * 1.12f, 28), k => 0.022f, 8, false, 1f, 1f, true), n, Vector3.zero, Vector3.zero, a, 0.008f);
                        O(Geo.Tube("mono_ring2" + lr.ToString("0.000"), Geo.Circle(lr * 1.0f, 28), k => 0.008f, 6, false, 1f, 1f, true), n, new Vector3(0, 0, 0.01f), Vector3.zero, Color.Lerp(a, Color.white, 0.4f), 0f);
                        P(PrimitiveType.Capsule, n, new Vector3(-lr * 0.4f, lr * 0.4f, 0.01f), new Vector3(0.016f, lr * 0.28f, 0.004f), Color.white, Color.white * 0.7f, 0f).transform.localRotation = Quaternion.Euler(0, 0, -40f);
                        float sx = x < 0 ? -1f : 1f;
                        Vector3 st = new Vector3(sx * lr * 0.75f, -lr * 0.85f, 0f);
                        var chain = Geo.Spline(new[] { st, st + new Vector3(sx * 0.03f, -0.12f, -0.01f), st + new Vector3(sx * 0.02f, -0.26f, -0.04f), st + new Vector3(sx * 0.07f, -0.34f, -0.1f) }, 6);
                        O(Geo.Tube("mono_chain" + lr.ToString("0.000"), chain, k => 0.007f, 5), n, Vector3.zero, Vector3.zero, a, 0f);
                        for (int i = 1; i < chain.Length; i += 2) P(PrimitiveType.Sphere, n, chain[i], Vector3.one * 0.022f, a, null, 0f);
                        return true;
                    }
                case "face_stache":
                    {
                        // 끝이 말려 올라간 손잡이 콧수염
                        var m = Geo.Node(t, "stache", mouth + new Vector3(0, 0.06f, 0.06f), Vector3.zero, Mathf.Clamp(w, 0.75f, 1.1f));
                        var ctrl = new[] { new Vector3(0.0f, 0.0f, 0f), new Vector3(0.07f, -0.01f, 0f), new Vector3(0.15f, -0.035f, 0f), new Vector3(0.22f, -0.015f, 0f), new Vector3(0.255f, 0.03f, 0f), new Vector3(0.235f, 0.065f, 0f), new Vector3(0.205f, 0.05f, 0f) };
                        var path = Geo.Spline(ctrl, 5);
                        for (int i = 0; i < path.Length; i++) path[i].z = -1.1f * path[i].x * path[i].x;
                        var half = Geo.Tube("stache_half", path, k => Mathf.Lerp(0.05f, 0.011f, Mathf.Pow(k, 0.8f)), 10, true, 1f, 0.75f);
                        O(half, m, Vector3.zero, Vector3.zero, a, 0.008f);
                        O(half, m, Vector3.zero, Vector3.zero, a, 0.008f).transform.localScale = new Vector3(-1, 1, 1);
                        P(PrimitiveType.Sphere, m, new Vector3(0, -0.005f, 0.005f), new Vector3(0.1f, 0.075f, 0.06f), a, null, 0.008f);
                        return true;
                    }
            }
            return false;
        }
    }
}
