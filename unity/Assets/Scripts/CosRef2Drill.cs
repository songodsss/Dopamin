using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 총 모양 드릴 8종 (유저 제미나이 그림 drills2_gemini_ref.png, 2026-12-11)
    // 기존 드릴과 같은 틀: 날("bit")이 아래(-Y)를 보고 돌아감, 손잡이는 뒤(-Z)로 뻗음, 장식 얼굴은 옆(+X)
    //  → 들고 캘 때(X축 -70도) 손잡이가 아래로 가서 권총처럼 겨눔
    public static partial class CosRef2
    {
        public static bool IsGunDrill(string id)
        {
            switch (id)
            {
                case "drill_melon": case "drill_block": case "drill_pirate": case "drill_icecream":
                case "drill_robot": case "drill_kitty": case "drill_cactus": case "drill_star": return true;
            }
            return false;
        }

        // 위 장식 자리 (상점 그림에서 위 = 로컬 +Z), 그 안에서 +Y 가 위
        static Transform Top(Transform root, float z = 0.19f, float y = 0.3f) { return Geo.Node(root, "top", new Vector3(0, y, z), new Vector3(90f, 0, 0)); }
        // 옆 얼굴 자리 (-X 면): 노드 +Z 가 바깥(-X), 노드 +Y 가 위(+Z)
        static Transform Side(Transform root, float x, float y) { var n = Geo.Node(root, "side", new Vector3(-x, y, 0)); n.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.forward); return n; }
        // 상점 그림에서 총처럼 보이게: 날 → 오른쪽, 손잡이 → 아래, 얼굴 → 카메라
        public static Quaternion GunThumbRot { get { return Quaternion.Euler(0, 0, -12f) * Quaternion.LookRotation(Vector3.up, Vector3.left); } }

                static Mesh Torus(string key, float R, float r) { return Geo.Tube("xz_" + key, RingXZ(R), k => r, 10, false, 1f, 1f, true); }
        static Mesh Cone(string key, float r0, float r1, float h, int seg = 24) { return Geo.Lathe(key, new[] { new Vector2(r0, 0f), new Vector2(r1, h) }, seg); }

        // 손잡이: 몸통 뒤에서 -Z 쪽으로 뻗고 살짝 위(+Y)로 기울어짐 (그림의 '아래로 뻗은 권총 손잡이')
        static Transform Grip(Transform root, Color c, float len = 0.2f, float w = 0.075f, Color? trig = null)
        {
            var g = Geo.Node(root, "grip", new Vector3(0, 0.33f, -0.1f), new Vector3(-72f, 0, 0));
            var cap = P(PrimitiveType.Capsule, g, new Vector3(0, len * 0.5f, 0), new Vector3(w * 1.25f, len * 0.5f + w * 0.3f, w), c, null, 0.02f);
            if (trig.HasValue)
            {
                // 방아쇠 (앞쪽 = 몸통 쪽 아래)
                Rot(P(PrimitiveType.Capsule, root, new Vector3(0, 0.24f, -0.17f), new Vector3(0.03f, 0.04f, 0.03f), trig.Value, null, 0.01f), -20f, 0, 0);
            }
            return g;
        }

        // 나선 원뿔 날: 원뿔 + 꼬인 날개 2줄
        static void SpiralBit(Transform bit, Color c, Color? em, float len, float r0, Color? groove = null)
        {
            O(Geo.Lathe("gd_cone" + len + r0, new[] { new Vector2(r0, 0f), new Vector2(r0 * 0.75f, -len * 0.35f), new Vector2(0f, -len) }, 28), bit, Vector3.zero, Vector3.zero, c, 0.012f, em);
            for (int f = 0; f < 2; f++)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 40; i++)
                {
                    float k = i / 40f, a = k * Mathf.PI * 2f * 2.2f + f * Mathf.PI;
                    float y = -k * len * 0.92f;
                    float rr = Mathf.Lerp(r0, 0.01f, Mathf.Pow(k, 0.9f)) + 0.012f;
                    path.Add(new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr));
                }
                O(Geo.Tube("gd_flute" + len + r0 + f, path.ToArray(), k => Mathf.Lerp(0.022f, 0.006f, k), 6, true, 1f, 0.5f), bit, Vector3.zero, Vector3.zero, groove ?? Color.Lerp(c, Color.white, 0.25f), 0f, em);
            }
        }

        public static bool Drill(string id, Transform t)
        {
            if (!IsGunDrill(id)) return false;
            var root = new GameObject("drill_model").transform;
            root.SetParent(t, false);
            root.localScale = Vector3.one * 1.25f;
            var bit = new GameObject("bit").transform;
            bit.SetParent(t, false);
            bit.localPosition = new Vector3(0, 0.02f * 1.25f, 0);
            bit.localScale = Vector3.one * 1.25f;
            switch (id)
            {
                case "drill_melon":
                    {
                        Color rind = H(0x4aa83a), dark = H(0x2a6a2a), flesh = H(0xf0424e), seed = H(0x2a1a1a), lite = H(0xb8e88a);
                        O(Geo.Lathe("melon_body", new[] { new Vector2(0.0f, 0.46f), new Vector2(0.1f, 0.45f), new Vector2(0.16f, 0.4f), new Vector2(0.18f, 0.28f), new Vector2(0.175f, 0.14f), new Vector2(0.165f, 0.06f) }, 36), root, Vector3.zero, Vector3.zero, rind, 0.02f);
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i * 40f * Mathf.Deg2Rad;
                            var path = new List<Vector3>();
                            for (int j = 0; j <= 10; j++) { float y = Mathf.Lerp(0.07f, 0.44f, j / 10f); float r = y > 0.4f ? Mathf.Lerp(0.16f, 0.1f, (y - 0.4f) / 0.05f) : y < 0.14f ? 0.17f : 0.181f; float w = Mathf.Sin(j * 1.3f + i) * 0.12f; path.Add(new Vector3(Mathf.Cos(a + w) * r, y, Mathf.Sin(a + w) * r)); }
                            O(Geo.Tube("melon_stripe" + i, path.ToArray(), k => 0.018f, 5, true, 1f, 0.5f), root, Vector3.zero, Vector3.zero, dark, 0f);
                        }
                        // 앞면: 빨간 속살 + 흰 테두리 + 씨
                        O(Geo.Lathe("melon_rimw", new[] { new Vector2(0.166f, 0.06f), new Vector2(0.15f, 0.045f) }, 36, null, false), root, Vector3.zero, Vector3.zero, lite, 0f);
                        P(PrimitiveType.Cylinder, root, new Vector3(0, 0.045f, 0), new Vector3(0.29f, 0.012f, 0.29f), flesh, null, 0.006f);
                        for (int i = 0; i < 7; i++) { float a = i * 51f * Mathf.Deg2Rad; Sp(root, new Vector3(Mathf.Cos(a) * 0.1f, 0.035f, Mathf.Sin(a) * 0.1f), new Vector3(0.022f, 0.012f, 0.03f), seed, null, 0f); }
                        // 위: 작은 수박 조각
                        var top = Top(root, 0.18f);
                        var sl = Geo.Node(top, "slice", new Vector3(0, 0.01f, 0), new Vector3(0, 90f, 0));
                        O(Geo.Slab("melon_slice", new List<Vector2> { new Vector2(-0.05f, 0f), new Vector2(0.05f, 0f), new Vector2(0f, 0.08f) }, 0.025f), sl, Vector3.zero, Vector3.zero, flesh, 0.006f);
                        O(Geo.Slab("melon_slice_r", new List<Vector2> { new Vector2(-0.055f, -0.012f), new Vector2(0.055f, -0.012f), new Vector2(0.05f, 0.002f), new Vector2(-0.05f, 0.002f) }, 0.028f), sl, Vector3.zero, Vector3.zero, rind, 0.006f);
                        // 꼭지 덩굴
                        O(Geo.Tube("melon_curl", Geo.Helix(0.02f, 0.05f, 1.5f), k => 0.006f, 5), root, new Vector3(0, 0.46f, 0.0f), Vector3.zero, dark, 0f);
                        var g = Grip(root, rind, 0.2f, 0.075f, H(0xff7a8a));
                        for (int i = 0; i < 3; i++) P(PrimitiveType.Cylinder, g, new Vector3(0, 0.05f + i * 0.06f, 0), new Vector3(0.1f, 0.008f, 0.08f), dark, null, 0f);
                        // 날: 빨간 속살 원뿔 + 검은 씨 (줄무늬 없이)
                        O(Geo.Lathe("melon_bit", new[] { new Vector2(0.13f, 0f), new Vector2(0.1f, -0.12f), new Vector2(0.0f, -0.34f) }, 28), bit, Vector3.zero, Vector3.zero, flesh, 0.012f);
                        for (int f = 0; f < 2; f++)
                        {
                            var path = new List<Vector3>();
                            for (int i = 0; i <= 30; i++) { float k = i / 30f, a = k * Mathf.PI * 4f + f * Mathf.PI; float r = Mathf.Lerp(0.13f, 0.01f, k) + 0.008f; path.Add(new Vector3(Mathf.Cos(a) * r, -k * 0.32f, Mathf.Sin(a) * r)); }
                            O(Geo.Tube("melon_bitf" + f, path.ToArray(), k => Mathf.Lerp(0.018f, 0.005f, k), 5, true, 1f, 0.6f), bit, Vector3.zero, Vector3.zero, H(0xff6a72), 0f);
                        }
                        for (int i = 0; i < 12; i++) { float k = (i + 0.5f) / 12f, a = i * 2.3f; float r = Mathf.Lerp(0.12f, 0.02f, k); Sp(bit, new Vector3(Mathf.Cos(a) * r, -k * 0.3f, Mathf.Sin(a) * r), new Vector3(0.018f, 0.028f, 0.012f), seed, null, 0f); }
                        Sp(top, new Vector3(0.0f, 0.1f, 0.0f), Vector3.one * 0.025f, H(0xff4d5a), H(0xff4d5a) * 0.6f, 0f);
                        break;
                    }
                case "drill_block":
                    {
                        Color R = H(0xe8343a), B = H(0x2a6ad8), Y = H(0xffd23c), G = H(0x3ab84a);
                        System.Action<Transform, Vector3, Vector3, Color, int, int> Brick = (p, pos, sz, c, sx, sz2) =>
                        {
                            P(PrimitiveType.Cube, p, pos, sz, c, null, 0.012f);
                            for (int i = 0; i < sx; i++) for (int j = 0; j < sz2; j++)
                                    P(PrimitiveType.Cylinder, p, pos + new Vector3((i - (sx - 1) * 0.5f) * sz.x / sx, sz.y * 0.5f + 0.01f, (j - (sz2 - 1) * 0.5f) * sz.z / sz2), new Vector3(sz.x / sx * 0.55f, 0.012f, sz.z / sz2 * 0.55f), c, null, 0.006f);
                        };
                        // 몸통: 2x2 큰 블록들 (위가 +Y = 뒤쪽)
                        Brick(root, new Vector3(-0.08f, 0.3f, 0.06f), new Vector3(0.16f, 0.16f, 0.16f), R, 2, 2);
                        Brick(root, new Vector3(0.08f, 0.3f, 0.06f), new Vector3(0.16f, 0.16f, 0.16f), B, 2, 2);
                        Brick(root, new Vector3(-0.08f, 0.3f, -0.1f), new Vector3(0.16f, 0.16f, 0.16f), Y, 2, 2);
                        Brick(root, new Vector3(0.08f, 0.3f, -0.1f), new Vector3(0.16f, 0.16f, 0.16f), R, 2, 2);
                        Brick(root, new Vector3(0, 0.14f, 0), new Vector3(0.3f, 0.16f, 0.3f), B, 3, 3);
                        Brick(Top(root, 0.18f, 0.32f), new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.1f, 0.1f), Y, 2, 1);
                        Brick(root, new Vector3(0.0f, 0.04f, 0), new Vector3(0.22f, 0.06f, 0.22f), Y, 2, 2);
                        // 손잡이: 파랑 + 빨강 블록
                        var g = Geo.Node(root, "grip", new Vector3(0, 0.33f, -0.18f), new Vector3(-72f, 0, 0));
                        P(PrimitiveType.Cube, g, new Vector3(0, 0.1f, 0), new Vector3(0.1f, 0.2f, 0.09f), B, null, 0.012f);
                        P(PrimitiveType.Cube, g, new Vector3(0, 0.1f, 0.05f), new Vector3(0.06f, 0.16f, 0.02f), R, null, 0.008f);
                        // 날: 계단식으로 작아지는 블록 (빨강/노랑/파랑/빨강)
                        Color[] cs = { R, Y, B, R, Y };
                        for (int i = 0; i < 5; i++)
                        {
                            float s = Mathf.Lerp(0.2f, 0.06f, i / 4f);
                            var bk = Geo.Node(bit, "blk", new Vector3(0, -0.035f - i * 0.065f, 0), new Vector3(0, i * 18f, 0));
                            Brick(bk, Vector3.zero, new Vector3(s, 0.06f, s), cs[i], i < 3 ? 2 : 1, i < 3 ? 2 : 1);
                        }
                        break;
                    }
                case "drill_pirate":
                    {
                        Color wood = H(0x9a5e34), woodD = H(0x6a3a1e), brass = H(0xd8a43a), brassD = H(0xa0782a);
                        O(Geo.Lathe("pir_barrel", new[] { new Vector2(0f, 0.47f), new Vector2(0.15f, 0.47f), new Vector2(0.19f, 0.36f), new Vector2(0.2f, 0.26f), new Vector2(0.19f, 0.16f), new Vector2(0.16f, 0.08f) }, 40), root, Vector3.zero, Vector3.zero, wood, 0.02f);
                        for (int i = 0; i < 14; i++)
                        {
                            float a = i / 14f * Mathf.PI * 2f;
                            var path = new List<Vector3>();
                            for (int j = 0; j <= 8; j++) { float y = Mathf.Lerp(0.09f, 0.46f, j / 8f); float r = 0.2f - Mathf.Pow((y - 0.26f) / 0.2f, 2f) * 0.045f + 0.003f; path.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); }
                            O(Geo.Tube("pir_stave" + i, path.ToArray(), k => 0.005f, 4), root, Vector3.zero, Vector3.zero, woodD, 0f);
                        }
                        O(Torus("pir_band1", 0.198f, 0.022f), root, new Vector3(0, 0.38f, 0), Vector3.zero, brass, 0.008f);
                        O(Torus("pir_band2", 0.19f, 0.022f), root, new Vector3(0, 0.14f, 0), Vector3.zero, brass, 0.008f);
                        for (int i = 0; i < 8; i++) { float a = i * 45f * Mathf.Deg2Rad; Sp(root, new Vector3(Mathf.Cos(a) * 0.22f, 0.38f, Mathf.Sin(a) * 0.22f), Vector3.one * 0.02f, brassD, null, 0f); }
                        // 옆 동그란 창 (+X)
                        var port = Geo.Node(root, "port", new Vector3(-0.2f, 0.27f, 0), new Vector3(0, 0, 90f));
                        O(Torus("pir_port", 0.05f, 0.016f), port, Vector3.zero, Vector3.zero, brass, 0.008f);
                        P(PrimitiveType.Cylinder, port, new Vector3(0, -0.005f, 0), new Vector3(0.08f, 0.005f, 0.08f), H(0x2a1a14), null, 0f);
                        // 앞 황동 깔때기 + 황동 날
                        O(Geo.Lathe("pir_mouth", new[] { new Vector2(0.17f, 0.09f), new Vector2(0.15f, 0.04f), new Vector2(0.12f, 0.02f) }, 32, null, false), root, Vector3.zero, Vector3.zero, brass, 0.01f);
                        SpiralBit(bit, brass, brass * 0.1f, 0.34f, 0.12f, H(0xffd86a));
                        // 위: 해골 + 뼈다귀
                        var ptop = Top(root, 0.2f, 0.3f);
                        var sk = Geo.Node(ptop, "skull", new Vector3(0, 0.07f, 0), new Vector3(0, -90f, 0));
                        Sp(sk, new Vector3(0, 0.02f, 0), new Vector3(0.07f, 0.065f, 0.06f), H(0xf4f0e6), null, 0.006f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(sk, new Vector3(s * 0.015f, 0.025f, 0.028f), Vector3.one * 0.016f, H(0x2a1a14), null, 0f);
                            Rot(P(PrimitiveType.Capsule, sk, new Vector3(0, -0.015f, -0.01f), new Vector3(0.016f, 0.05f, 0.016f), H(0xf4f0e6), null, 0.005f), 0, 0, s * 50f);
                        }
                        P(PrimitiveType.Cylinder, ptop, new Vector3(0, 0.01f, 0), new Vector3(0.05f, 0.03f, 0.05f), brass, null, 0.005f);
                        // 밧줄 감은 나무 손잡이
                        var g = Grip(root, wood, 0.2f, 0.075f, brass);
                        O(Geo.Tube("pir_rope", Geo.Helix(0.05f, 0.14f, 6f), k => 0.012f, 5), g, new Vector3(0, 0.03f, 0), Vector3.zero, H(0xd8b880), 0f);
                        break;
                    }
                case "drill_icecream":
                    {
                        Color cone = H(0xe8b06a), coneD = H(0xb8803a), pink = H(0xffb0c8), cream = H(0xfff4e8);
                        O(Geo.Lathe("ice_cone", new[] { new Vector2(0.06f, 0.5f), new Vector2(0.1f, 0.48f), new Vector2(0.17f, 0.3f), new Vector2(0.18f, 0.12f), new Vector2(0.17f, 0.06f) }, 36), root, Vector3.zero, Vector3.zero, cone, 0.02f);
                        // 와플 격자 (양방향 나선)
                        for (int d = -1; d <= 1; d += 2)
                            for (int i = 0; i < 8; i++)
                            {
                                var path = new List<Vector3>();
                                for (int j = 0; j <= 12; j++) { float k = j / 12f, y = Mathf.Lerp(0.07f, 0.47f, k); float r = Mathf.Lerp(0.177f, 0.1f, Mathf.Clamp01((y - 0.2f) / 0.28f)) + 0.004f; float a = i / 8f * Mathf.PI * 2f + d * k * 1.6f; path.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); }
                                O(Geo.Tube("ice_grid" + d + i, path.ToArray(), k => 0.006f, 4), root, Vector3.zero, Vector3.zero, coneD, 0f);
                            }
                        // 앞쪽 크림 덩어리 + 흘러내림
                        Sp(root, new Vector3(0, 0.06f, 0), new Vector3(0.38f, 0.14f, 0.38f), cream, null, 0.012f);
                        Sp(root, new Vector3(0.1f, 0.1f, 0.12f), new Vector3(0.1f, 0.12f, 0.08f), pink, null, 0.008f);
                        // 위: 분홍 크림 + 체리
                        var itop = Top(root, 0.15f, 0.36f);
                        Sp(itop, new Vector3(0, 0.0f, 0), new Vector3(0.16f, 0.08f, 0.16f), pink, null, 0.008f);
                        Sp(itop, new Vector3(-0.06f, -0.03f, 0.03f), new Vector3(0.05f, 0.08f, 0.05f), pink, null, 0.006f);
                        Sp(itop, new Vector3(0, 0.06f, 0), Vector3.one * 0.075f, H(0xd8202e), H(0x400008), 0.008f);
                        Sp(itop, new Vector3(-0.025f, 0.075f, 0.0f), Vector3.one * 0.02f, Color.white, Color.white * 0.6f, 0f);
                        O(Geo.Tube("ice_cstem", Geo.Spline(new[] { new Vector3(0, 0.09f, 0), new Vector3(0.01f, 0.14f, 0), new Vector3(0.04f, 0.17f, 0) }, 4), k => 0.006f, 5), itop, Vector3.zero, Vector3.zero, H(0x4a2a1a), 0f);
                        var g = Grip(root, cone, 0.19f, 0.075f, pink);
                        for (int d = -1; d <= 1; d += 2) for (int i = 0; i < 4; i++) O(Geo.Tube("ice_gg" + d + i, new[] { new Vector3(-0.05f, 0.03f + i * 0.04f, 0.04f), new Vector3(0.05f, 0.03f + i * 0.04f + d * 0.04f, 0.04f) }, k => 0.005f, 4), g, Vector3.zero, Vector3.zero, coneD, 0f);
                        // 날: 소프트아이스크림 소용돌이 (분홍 + 흰 줄)
                        O(Geo.Lathe("ice_core", new[] { new Vector2(0.11f, 0f), new Vector2(0.09f, -0.12f), new Vector2(0.0f, -0.32f) }, 24), bit, Vector3.zero, Vector3.zero, cream, 0.012f);
                        for (int f = 0; f < 2; f++)
                        {
                            var path = new List<Vector3>();
                            for (int i = 0; i <= 50; i++) { float k = i / 50f, a = k * Mathf.PI * 2f * 3f + f * Mathf.PI; float r = Mathf.Lerp(0.11f, 0.015f, Mathf.Pow(k, 0.9f)); path.Add(new Vector3(Mathf.Cos(a) * r, -k * 0.3f - 0.01f, Mathf.Sin(a) * r)); }
                            O(Geo.Tube("ice_swirl" + f, path.ToArray(), k => Mathf.Lerp(0.04f, 0.012f, k), 8, true, 1f, 0.8f), bit, Vector3.zero, Vector3.zero, f == 0 ? pink : cream, 0.008f);
                        }
                        Color[] spr = { H(0xff4d6d), H(0x5ab0ff), H(0xffd23c), H(0x6ee36a), H(0xb27aff) };
                        for (int i = 0; i < 12; i++) { float k = i / 12f, a = i * 2.4f; float r = Mathf.Lerp(0.13f, 0.03f, k); Rot(P(PrimitiveType.Capsule, bit, new Vector3(Mathf.Cos(a) * r, -k * 0.27f - 0.02f, Mathf.Sin(a) * r), new Vector3(0.008f, 0.014f, 0.008f), spr[i % 5], null, 0f), i * 40f, i * 70f, 0); }
                        break;
                    }
                case "drill_robot":
                    {
                        Color steel = H(0xd8dce6), steelD = H(0x9aa2b4), orange = H(0xff8a2a), screen = H(0x1a2a44), cyan = H(0x5cf0ff);
                        O(Geo.Lathe("robo_body", new[] { new Vector2(0f, 0.46f), new Vector2(0.12f, 0.46f), new Vector2(0.18f, 0.41f), new Vector2(0.19f, 0.28f), new Vector2(0.18f, 0.15f), new Vector2(0.15f, 0.1f) }, 40), root, Vector3.zero, Vector3.zero, steel, 0.02f);
                        O(Torus("robo_ring", 0.17f, 0.03f), root, new Vector3(0, 0.1f, 0), Vector3.zero, orange, 0.01f);
                        O(Torus("robo_ring2", 0.14f, 0.022f), root, new Vector3(0, 0.44f, 0), Vector3.zero, orange, 0.01f);
                        // 옆(+X) 화면 얼굴
                        var sc = Side(root, 0.175f, 0.28f);
                        O(Geo.Slab("robo_scr", Geo.RoundRect(0.2f, 0.15f, 0.04f), 0.03f), sc, Vector3.zero, Vector3.zero, steelD, 0.008f);
                        O(Geo.Slab("robo_scr_in", Geo.RoundRect(0.165f, 0.12f, 0.035f), 0.035f), sc, new Vector3(0, 0, 0.004f), Vector3.zero, screen, 0f);
                        for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Cube, sc, new Vector3(s * 0.035f, 0.02f, 0.022f), new Vector3(0.022f, 0.035f, 0.01f), cyan, cyan * 0.9f, 0f);
                        var sm = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float k = i / 8f * Mathf.PI; sm.Add(new Vector3(Mathf.Cos(k) * 0.025f, -0.02f - Mathf.Sin(k) * 0.015f, 0.022f)); }
                        O(Geo.Tube("robo_smile", sm.ToArray(), k => 0.005f, 4), sc, Vector3.zero, Vector3.zero, cyan, 0f, cyan * 0.9f);
                        // 볼트
                        for (int i = 0; i < 6; i++) { float a = (i * 60f + 30f) * Mathf.Deg2Rad; if (Mathf.Cos(a) < -0.7f) continue; Sp(root, new Vector3(Mathf.Cos(a) * 0.185f, 0.36f, Mathf.Sin(a) * 0.185f), Vector3.one * 0.025f, steelD, null, 0f); }
                        // 안테나
                        var rtop = Top(root, 0.18f, 0.34f);
                        P(PrimitiveType.Cylinder, rtop, new Vector3(0, 0.06f, 0), new Vector3(0.012f, 0.06f, 0.012f), steelD, null, 0.004f);
                        var tip = Sp(rtop, new Vector3(0, 0.13f, 0), Vector3.one * 0.05f, orange, orange * 0.6f, 0.006f);
                        CosFx.On(tip).pulse = 6f; CosFx.On(tip).pulseAmp = 0.2f;
                        var g = Grip(root, steelD, 0.2f, 0.075f, orange);
                        P(PrimitiveType.Cube, g, new Vector3(0, 0.1f, 0.03f), new Vector3(0.05f, 0.14f, 0.05f), orange, null, 0.006f);
                        // 날: 은색 원뿔 + 빛나는 하늘색 고리
                        SpiralBit(bit, H(0xc8ccd8), null, 0.33f, 0.11f, H(0xe8ecf4));
                        for (int i = 0; i < 3; i++) O(Torus("robo_bring" + i, Mathf.Lerp(0.12f, 0.06f, i / 2f), 0.01f), bit, new Vector3(0, -0.05f - i * 0.08f, 0), Vector3.zero, cyan, 0f, cyan);
                        break;
                    }
                case "drill_kitty":
                    {
                        Color fur = H(0xfff2f4), pink = H(0xffb4c6), pinkD = H(0xff8aa8), shell = H(0xffc8d6);
                        O(Geo.Lathe("kitty_body", new[] { new Vector2(0f, 0.46f), new Vector2(0.13f, 0.45f), new Vector2(0.19f, 0.38f), new Vector2(0.2f, 0.26f), new Vector2(0.18f, 0.13f), new Vector2(0.14f, 0.07f) }, 40), root, Vector3.zero, Vector3.zero, fur, 0.02f);
                        // 분홍 얼룩
                        Sp(root, new Vector3(0.0f, 0.4f, 0.1f), new Vector3(0.24f, 0.14f, 0.18f), pink, null, 0f);
                        // 옆(+X) 고양이 얼굴: 귀는 위(+Y)가 아니라 그림처럼 '머리 위' = +Z 쪽
                        var f = Side(root, 0.19f, 0.27f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(f, new Vector3(s * 0.065f, 0.0f, 0.03f), new Vector3(0.035f, 0.042f, 0.02f), H(0x3a2420), null, 0f);
                            Sp(f, new Vector3(s * 0.058f, 0.012f, 0.04f), Vector3.one * 0.012f, Color.white, Color.white * 0.6f, 0f);
                            Sp(f, new Vector3(s * 0.1f, -0.04f, 0.022f), new Vector3(0.04f, 0.02f, 0.01f), pinkD, null, 0f);
                            for (int w = -1; w <= 1; w += 2) O(Geo.Tube("kitty_wh", new[] { new Vector3(0, 0, 0), new Vector3(s * 0.06f, w * 0.012f, 0) }, k => 0.003f, 4), f, new Vector3(s * 0.11f, -0.025f + w * 0.01f, 0.02f), Vector3.zero, H(0xc89aa4), 0f);
                            // 귀 (머리 쪽 = 위)
                            var ear = Geo.Node(root, "ear", new Vector3(-0.05f, 0.27f + s * 0.09f, 0.16f));
                            ear.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.forward) * Quaternion.Euler(0, 0, -s * 18f);
                            O(Geo.Slab("kitty_ear", new List<Vector2> { new Vector2(-0.055f, 0f), new Vector2(0.055f, 0f), new Vector2(0f, 0.1f) }, 0.035f), ear, Vector3.zero, Vector3.zero, fur, 0.008f);
                            O(Geo.Slab("kitty_ear_in", new List<Vector2> { new Vector2(-0.03f, 0.01f), new Vector2(0.03f, 0.01f), new Vector2(0f, 0.065f) }, 0.04f), ear, new Vector3(0, 0, 0.002f), Vector3.zero, pink, 0f);
                        }
                        Sp(f, new Vector3(0, -0.025f, 0.035f), new Vector3(0.02f, 0.015f, 0.01f), pinkD, null, 0f);
                        var mo = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float k = Mathf.Lerp(-1f, 1f, i / 10f); mo.Add(new Vector3(k * 0.03f, -0.045f + Mathf.Abs(Mathf.Sin(k * Mathf.PI)) * -0.01f, 0.035f)); }
                        O(Geo.Tube("kitty_mouth", mo.ToArray(), k => 0.004f, 4), f, Vector3.zero, Vector3.zero, H(0x3a2420), 0f);
                        // 위: 발바닥 장식
                        var paw = Geo.Node(Top(root, 0.0f, 0.46f), "paw", Vector3.zero, new Vector3(-90f, 0, 0));
                        Sp(paw, Vector3.zero, new Vector3(0.09f, 0.04f, 0.09f), fur, null, 0.006f);
                        Sp(paw, new Vector3(0, 0.018f, -0.01f), new Vector3(0.04f, 0.015f, 0.035f), pinkD, null, 0f);
                        for (int i = -1; i <= 1; i++) Sp(paw, new Vector3(i * 0.022f, 0.018f, 0.025f - Mathf.Abs(i) * 0.008f), new Vector3(0.016f, 0.012f, 0.016f), pinkD, null, 0f);
                        var g = Grip(root, fur, 0.2f, 0.08f, pink);
                        Sp(g, new Vector3(0, 0.2f, 0.02f), new Vector3(0.06f, 0.03f, 0.04f), pinkD, null, 0f);
                        // 날: 분홍 소라 껍데기 나선
                        O(Geo.Lathe("kitty_shell", new[] { new Vector2(0.14f, 0f), new Vector2(0.12f, -0.1f), new Vector2(0.08f, -0.2f), new Vector2(0.0f, -0.34f) }, 32,
                            (ang, r, y) => { float k = -y / 0.34f; float bump = 1f + 0.12f * Mathf.Max(0f, Mathf.Sin(ang + k * 18f)); return new Vector3(Mathf.Cos(ang) * r * bump, y, Mathf.Sin(ang) * r * bump); }), bit, Vector3.zero, Vector3.zero, shell, 0.012f);
                        var sp = new List<Vector3>();
                        for (int i = 0; i <= 50; i++) { float k = i / 50f, a = k * 18f * 0.95f; float r = Mathf.Lerp(0.15f, 0.01f, Mathf.Pow(k, 0.9f)); sp.Add(new Vector3(Mathf.Cos(a) * r, -k * 0.33f, Mathf.Sin(a) * r)); }
                        O(Geo.Tube("kitty_sp", sp.ToArray(), k => Mathf.Lerp(0.012f, 0.004f, k), 5), bit, Vector3.zero, Vector3.zero, H(0xffe6ee), 0f);
                        break;
                    }
                case "drill_cactus":
                    {
                        Color green = H(0x4aa84a), greenD = H(0x2e7a34), spine = H(0xfff2c8), pot = H(0xc87a4a);
                        O(Geo.Lathe("cac_body", new[] { new Vector2(0f, 0.47f), new Vector2(0.12f, 0.46f), new Vector2(0.19f, 0.39f), new Vector2(0.2f, 0.26f), new Vector2(0.19f, 0.14f), new Vector2(0.16f, 0.08f) }, 64,
                            (ang, r, y) => { float k = 1f - 0.08f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 5f)), 0.6f); return new Vector3(Mathf.Cos(ang) * r * k, y, Mathf.Sin(ang) * r * k); }), root, Vector3.zero, Vector3.zero, green, 0.02f);
                        for (int i = 0; i < 10; i++)
                            for (int j = 0; j < 4; j++)
                            {
                                float a = (i * 36f + 18f) * Mathf.Deg2Rad, y = 0.13f + j * 0.09f; float r = (y > 0.39f ? 0.15f : 0.2f) + 0.005f;
                                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                                var s = O(Geo.Lathe("cac_spine", new[] { new Vector2(0.008f, 0f), new Vector2(0f, 0.04f) }, 6), root, d * r + Vector3.up * y, Vector3.zero, spine, 0f);
                                s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d + Vector3.up * 0.2f);
                            }
                        // 위 분홍 꽃
                        var fl = Geo.Node(Top(root, 0.19f, 0.3f), "flower", Vector3.zero, Vector3.zero, 0.65f);
                        var petal = Geo.Slab("cac_petal", Geo.Leaf(0.5f, 0.07f), 0.02f);
                        for (int i = 0; i < 8; i++) { var pn = Geo.Node(fl, "p", Vector3.zero, new Vector3(0, i * 45f, 0)); O(petal, pn, Vector3.zero, new Vector3(-28f, 0, 0), i % 2 == 0 ? H(0xff8ab0) : H(0xffb4cc), 0.005f); }
                        Sp(fl, new Vector3(0, 0.02f, 0), Vector3.one * 0.04f, H(0xffe27a), null, 0.004f);
                        // 앞 갈색 고리
                        O(Torus("cac_ring", 0.16f, 0.025f), root, new Vector3(0, 0.08f, 0), Vector3.zero, pot, 0.008f);
                        var g = Grip(root, pot, 0.2f, 0.08f, null);
                        for (int i = 0; i < 6; i++) Sp(g, new Vector3(Mathf.Sin(i * 2f) * 0.05f, 0.04f + i * 0.03f, Mathf.Cos(i * 2f) * 0.04f), Vector3.one * 0.015f, H(0xa05a34), null, 0f);
                        // 날: 꼬인 초록 원뿔 + 가시
                        O(Geo.Lathe("cac_bit", new[] { new Vector2(0.13f, 0f), new Vector2(0.1f, -0.12f), new Vector2(0.0f, -0.34f) }, 48,
                            (ang, r, y) => { float k = -y / 0.34f; float bump = 1f + 0.15f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 3f + k * 7f)), 0.7f); return new Vector3(Mathf.Cos(ang) * r * bump, y, Mathf.Sin(ang) * r * bump); }), bit, Vector3.zero, Vector3.zero, greenD, 0.012f);
                        for (int i = 0; i < 14; i++) { float k = (i + 0.5f) / 14f, a = i * 2.1f; float r = Mathf.Lerp(0.14f, 0.02f, k); Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = O(Geo.Lathe("cac_spine", new[] { new Vector2(0.008f, 0f), new Vector2(0f, 0.04f) }, 6), bit, d * r + Vector3.up * (-k * 0.3f), Vector3.zero, spine, 0f); s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d); }
                        break;
                    }
                case "drill_star":
                    {
                        Color navy = H(0x2a2470), purple = H(0x5a3ab8), gold = H(0xffc93c), goldE = H(0x604010);
                        O(Geo.Lathe("star_body", new[] { new Vector2(0f, 0.47f), new Vector2(0.13f, 0.46f), new Vector2(0.19f, 0.39f), new Vector2(0.2f, 0.26f), new Vector2(0.18f, 0.13f), new Vector2(0.15f, 0.08f) }, 40), root, Vector3.zero, Vector3.zero, navy, 0.02f);
                        O(Torus("star_band1", 0.2f, 0.025f), root, new Vector3(0, 0.26f, 0), Vector3.zero, gold, 0.008f, goldE);
                        O(Torus("star_band2", 0.155f, 0.025f), root, new Vector3(0, 0.08f, 0), Vector3.zero, gold, 0.008f, goldE);
                        O(Torus("star_band3", 0.14f, 0.02f), root, new Vector3(0, 0.45f, 0), Vector3.zero, gold, 0.008f, goldE);
                        // 금 소용돌이 장식 + 금별 (옆 양쪽)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var side = Geo.Node(root, "deco", new Vector3(s * 0.195f, 0.34f, 0), new Vector3(0, s * 90f, 0));
                            O(Geo.Slab("star_big", Geo.StarPts(5, 0.06f, 0.026f), 0.02f), side, new Vector3(0, 0, 0.0f), new Vector3(0, 0, 90f), gold, 0.006f, goldE);
                            var sw = new List<Vector3>();
                            for (int i = 0; i <= 20; i++) { float k = i / 20f, a = k * Mathf.PI * 2.2f; float r = Mathf.Lerp(0.06f, 0.015f, k); sw.Add(new Vector3(-0.07f + Mathf.Cos(a) * r * 0.6f, -0.02f + Mathf.Sin(a) * r, 0.0f)); }
                            O(Geo.Tube("star_swirl", sw.ToArray(), k => 0.006f, 4), side, Vector3.zero, new Vector3(0, 0, 90f), gold, 0f, goldE);
                            for (int i = 0; i < 4; i++) Sp(side, new Vector3(Mathf.Sin(i * 2.3f) * 0.08f, -0.12f + Mathf.Cos(i * 1.7f) * 0.03f, 0f), Vector3.one * 0.015f, H(0xfff6c0), H(0xfff6c0) * 0.8f, 0f);
                        }
                        var stop = Top(root, 0.19f, 0.32f);
                        P(PrimitiveType.Cylinder, stop, new Vector3(0, 0.02f, 0), new Vector3(0.06f, 0.03f, 0.06f), gold, goldE, 0.005f);
                        var st = Geo.Node(stop, "topstar", new Vector3(0, 0.12f, 0), new Vector3(0, 90f, 0));
                        O(Geo.Slab("star_top", Geo.StarPts(5, 0.08f, 0.035f), 0.035f), st, Vector3.zero, Vector3.zero, H(0xffd84a), 0.006f, H(0xa07a20));
                        CosFx.On(st).spin = new Vector3(0, 90f, 0);
                        var g = Grip(root, purple, 0.2f, 0.078f, gold);
                        O(Torus("star_gb", 0.045f, 0.012f), g, new Vector3(0, 0.03f, 0), Vector3.zero, gold, 0f, goldE);
                        O(Torus("star_gb2", 0.045f, 0.012f), g, new Vector3(0, 0.2f, 0), Vector3.zero, gold, 0f, goldE);
                        // 날: 빛나는 금 나선
                        SpiralBit(bit, H(0xffd84a), H(0x806010), 0.36f, 0.13f, H(0xfff2a0));
                        Sparkles(root, 6f, H(0xfff38a), 0.45f, 0.05f);
                        break;
                    }
            }
            return true;
        }
    }
}
