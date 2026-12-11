using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 미사일 테마 8종 모양 (유저 제미나이 그림 missiles2_gemini_ref.png, 2026-12-11)
    // 기존 미사일과 같은 틀: 코가 +Y (날아가는 쪽), 뒤(-Y)에 로켓 불꽃, 얼굴은 +Z, 크기 약 폭 1.2 x 길이 2.4
    public static partial class CosRef2
    {
        public static List<Vector2> HeartPts(float s, int n = 28)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                o.Add(new Vector2(x, y) * (s / 32f));
            }
            return o;
        }

        // 꽁무니 로켓 불꽃 (깜빡임)
        static void Flame(Transform t, float y, float r = 0.35f, float len = 0.8f)
        {
            var f = O(Geo.Lathe("m2_flame" + r + len, new[] { new Vector2(r, 0f), new Vector2(r * 0.8f, -len * 0.35f), new Vector2(0f, -len) }, 16), t, new Vector3(0, y, 0), Vector3.zero, H(0xffe45c), 0f, H(0xffa020));
            var ff = CosFx.On(f); ff.pulse = 25f; ff.pulseAmp = 0.15f;
            O(Geo.Lathe("m2_flame_in" + r + len, new[] { new Vector2(r * 0.55f, 0f), new Vector2(0f, -len * 0.6f) }, 12), t, new Vector3(0, y - 0.02f, 0), Vector3.zero, Color.white, 0f, H(0xfff6c0));
        }

        static void MEyesM(Transform t, Vector3 c, float sc, bool crazy = false)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 e = c + new Vector3(s * 0.2f * sc, 0, 0);
                Sp(t, e, new Vector3(0.22f, 0.26f, 0.1f) * sc, Color.white, null, 0.006f);
                Vector3 pupil = crazy ? new Vector3(s * 0.03f, s * 0.04f, 0.04f) : new Vector3(0, -0.01f, 0.04f);
                Sp(t, e + pupil * sc, new Vector3(0.12f, 0.15f, 0.06f) * sc, H(0x3a2416), null, 0f);
                Sp(t, e + new Vector3(0.03f, 0.05f, 0.07f) * sc, Vector3.one * 0.05f * sc, Color.white, Color.white * 0.6f, 0f);
            }
        }

        public static bool Missile(string id, Transform t, Color a, Color b)
        {
            switch (id)
            {
                case "trail_chicken":
                    {
                        // 고무 닭: 노란 길쭉한 몸, 빨간 볏, 주황 부리, 놀란 눈, 펄럭이는 날개
                        Color y = a, beak = H(0xff9a2a), comb = H(0xe8303a);
                        Sp(t, new Vector3(0, -0.15f, 0), new Vector3(0.95f, 1.6f, 0.9f), y, null, 0.03f);
                        Sp(t, new Vector3(0, 0.82f, 0.05f), new Vector3(0.62f, 0.66f, 0.6f), y, null, 0.03f);
                        Rot(Sp(t, new Vector3(0, 0.55f, 0.02f), new Vector3(0.36f, 0.5f, 0.36f), y, null, 0.02f), 0, 0, 0);
                        for (int i = 0; i < 3; i++) Sp(t, new Vector3(0, 1.12f + i * 0.02f, 0.18f - i * 0.16f), new Vector3(0.1f, 0.18f, 0.15f), comb, null, 0.01f);
                        Sp(t, new Vector3(0, 0.66f, 0.36f), new Vector3(0.12f, 0.2f, 0.08f), comb, null, 0.008f); // 턱볏
                        Rot(O(Geo.Lathe("chick_beak", new[] { new Vector2(0.11f, 0f), new Vector2(0.0f, 0.3f) }, 12), t, new Vector3(0, 0.82f, 0.3f), Vector3.zero, beak, 0.008f), 80f, 0, 0);
                        MEyesM(t, new Vector3(0, 0.95f, 0.3f), 0.8f, true);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var w = Geo.Node(t, "wing", new Vector3(s * 0.42f, 0.0f, 0f), new Vector3(0, 0, s * -15f));
                            Sp(w, new Vector3(s * 0.12f, -0.1f, 0), new Vector3(0.22f, 0.7f, 0.5f), Color.Lerp(y, H(0xffb020), 0.3f), null, 0.012f);
                            var wf = CosFx.On(w); wf.swing = 30f; wf.swingAxis = Vector3.up; wf.swingSpd = 22f;
                            // 다리 (뒤로 쭉)
                            O(Geo.Tube("chick_leg", new[] { new Vector3(0, 0, 0), new Vector3(0, -0.5f, 0) }, k => 0.04f, 6), t, new Vector3(s * 0.15f, -0.85f, -0.05f), Vector3.zero, beak, 0.006f);
                            for (int k = -1; k <= 1; k++) Rot(P(PrimitiveType.Capsule, t, new Vector3(s * 0.15f + k * 0.05f, -1.38f, -0.05f), new Vector3(0.04f, 0.08f, 0.04f), beak, null, 0f), 0, 0, k * 25f);
                        }
                        Flame(t, -0.95f, 0.3f, 0.7f);
                        break;
                    }
                case "trail_donut":
                    {
                        // 큰 도넛: 빵 고리 + 분홍 크림(물결 가장자리) + 스프링클. 바퀴처럼 굴러감
                        var d = Geo.Node(t, "donut", Vector3.zero, new Vector3(90f, 0, 0));
                        var dough = new List<Vector3>(); for (int i = 0; i < 40; i++) { float ag = i / 40f * Mathf.PI * 2f; dough.Add(new Vector3(Mathf.Cos(ag) * 0.62f, 0, Mathf.Sin(ag) * 0.62f)); }
                        O(Geo.Tube("donut_dough", dough.ToArray(), k => 0.36f, 16, false, 1f, 0.85f, true), d, Vector3.zero, Vector3.zero, H(0xe8b070), 0.03f);
                        // 크림: 위쪽 절반을 덮는 납작한 고리 (가장자리 물결)
                        O(Geo.Lathe("donut_icing", new[] { new Vector2(0.3f, 0.2f), new Vector2(0.45f, 0.3f), new Vector2(0.62f, 0.33f), new Vector2(0.8f, 0.3f), new Vector2(0.97f, 0.12f) }, 48,
                            (ag, r, yy) => { float wob = r > 0.9f ? 0.06f * Mathf.Sin(ag * 9f) : 0f; return new Vector3(Mathf.Cos(ag) * r, yy + wob, Mathf.Sin(ag) * r); }, false), d, Vector3.zero, Vector3.zero, a, 0.02f);
                        for (int i = 0; i < 9; i++) { float ag = (i * 40f + 15f) * Mathf.Deg2Rad; Sp(d, new Vector3(Mathf.Cos(ag) * 0.94f, 0.04f, Mathf.Sin(ag) * 0.94f), new Vector3(0.12f, 0.22f, 0.12f), a, null, 0.01f); }
                        Color[] spr = { H(0xff4d6d), H(0x5ab0ff), H(0xffd23c), H(0x6ee36a), H(0xffffff), H(0xb27aff) };
                        for (int i = 0; i < 30; i++)
                        {
                            float ag = i * 2.4f, r = 0.4f + (i % 5) * 0.1f;
                            Rot(P(PrimitiveType.Capsule, d, new Vector3(Mathf.Cos(ag) * r, 0.34f, Mathf.Sin(ag) * r), new Vector3(0.04f, 0.07f, 0.04f), spr[i % spr.Length], null, 0f), 90f, i * 47f, 0);
                        }
                        Flame(t, -1.0f, 0.28f, 0.7f);
                        break;
                    }
                case "trail_lantern":
                    {
                        // 빨간 종이 등불: 골진 공 + 금 뚜껑 + 아래 금 술. 안에서 빛남
                        O(Geo.Lathe("lant_body", new[] { new Vector2(0.3f, -0.75f), new Vector2(0.62f, -0.5f), new Vector2(0.74f, 0f), new Vector2(0.62f, 0.5f), new Vector2(0.3f, 0.75f) }, 48,
                            (ag, r, yy) => { float k = 1f - 0.06f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ag * 6f)), 0.5f); return new Vector3(Mathf.Cos(ag) * r * k, yy, Mathf.Sin(ag) * r * k); }), t, Vector3.zero, Vector3.zero, a, 0.03f, a * 0.35f);
                        for (int i = 0; i < 12; i++)
                        {
                            float ag = i * 30f * Mathf.Deg2Rad;
                            var path = new List<Vector3>();
                            for (int j = 0; j <= 10; j++) { float yy = Mathf.Lerp(-0.72f, 0.72f, j / 10f); float r = Mathf.Lerp(0.3f, 0.74f, 1f - Mathf.Pow(yy / 0.75f, 2f)) + 0.005f; path.Add(new Vector3(Mathf.Cos(ag) * r, yy, Mathf.Sin(ag) * r)); }
                            O(Geo.Tube("lant_rib" + i, path.ToArray(), k => 0.018f, 4), t, Vector3.zero, Vector3.zero, Color.Lerp(a, Color.black, 0.25f), 0f);
                        }
                        for (int s = -1; s <= 1; s += 2)
                        {
                            P(PrimitiveType.Cylinder, t, new Vector3(0, s * 0.8f, 0), new Vector3(0.66f, 0.07f, 0.66f), b, b * 0.2f, 0.012f);
                            P(PrimitiveType.Cylinder, t, new Vector3(0, s * 0.9f, 0), new Vector3(0.4f, 0.05f, 0.4f), b, b * 0.2f, 0.01f);
                        }
                        O(Geo.Tube("lant_loop", Geo.Circle(0.12f, 16), k => 0.03f, 6, false, 1f, 1f, true), t, new Vector3(0, 1.05f, 0), Vector3.zero, b, 0.006f);
                        // 술 (뒤로 흩날림)
                        var ts = Geo.Node(t, "tassel", new Vector3(0, -0.95f, 0));
                        Sp(ts, Vector3.zero, Vector3.one * 0.16f, b, b * 0.2f, 0.008f);
                        for (int i = 0; i < 9; i++) { float ag = i * 40f * Mathf.Deg2Rad; O(Geo.Tube("lant_str", new[] { Vector3.zero, new Vector3(0, -0.45f, 0) }, k => 0.02f, 4), ts, new Vector3(Mathf.Cos(ag) * 0.06f, -0.05f, Mathf.Sin(ag) * 0.06f), new Vector3(Mathf.Sin(ag) * 10f, 0, Mathf.Cos(ag) * 10f), H(0xe8303a), 0f); }
                        var tf = CosFx.On(ts); tf.swing = 18f; tf.swingAxis = Vector3.right; tf.swingSpd = 8f;
                        Sparkles(t, 10f, H(0xffd84a), 0.9f, 0.12f);
                        break;
                    }
                case "trail_snow":
                    {
                        // 눈덩이: 울퉁불퉁한 흰 공 + 하늘빛 그늘 + 얼음 조각 박힘
                        var s = Geo.Node(t, "snow", Vector3.zero);
                        Sp(s, Vector3.zero, Vector3.one * 1.3f, a, null, 0.03f);
                        Vector3[] lumps = { new Vector3(0.4f, 0.3f, 0.3f), new Vector3(-0.4f, 0.2f, 0.25f), new Vector3(0.1f, 0.5f, -0.3f), new Vector3(-0.2f, -0.4f, 0.35f), new Vector3(0.35f, -0.3f, -0.3f), new Vector3(-0.35f, 0.1f, -0.4f), new Vector3(0, 0.55f, 0.2f) };
                        foreach (var l in lumps) Sp(s, l, Vector3.one * 0.55f, Color.Lerp(a, b, 0.15f), null, 0.02f);
                        for (int i = 0; i < 5; i++) { var g = O(Geo.Lathe("snow_shard", new[] { new Vector2(0.07f, 0f), new Vector2(0f, 0.22f) }, 5), s, Random.onUnitSphere * 0.62f, Vector3.zero, b, 0.008f, b * 0.3f); g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, g.transform.localPosition); }
                        MEyesM(t, new Vector3(0, 0.12f, 0.62f), 0.8f);
                        break;
                    }
                case "trail_popcorn":
                    {
                        // 빨강·하양 줄무늬 팝콘통 + 위로 넘치는 팝콘 + 아래 로켓 2개
                        int n = 12;
                        for (int i = 0; i < n; i++)
                        {
                            float a0 = i / (float)n * 360f;
                            var seg = Geo.Lathe("pop_seg", new[] { new Vector2(0.48f, -0.7f), new Vector2(0.62f, 0.5f) }, 4, (ag, r, yy) => { float aa = (ag / (Mathf.PI * 2f)) * (360f / n) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(aa) * r, yy, Mathf.Sin(aa) * r); }, false);
                            O(seg, t, Vector3.zero, new Vector3(0, -a0, 0), i % 2 == 0 ? a : Color.white, 0f);
                        }
                        O(Geo.Lathe("pop_shell", new[] { new Vector2(0.48f, -0.7f), new Vector2(0.62f, 0.5f) }, 32), t, Vector3.zero, Vector3.zero, Vector3.one * 0.99f == Vector3.one ? a : a, 0.025f);
                        O(Geo.Tube("pop_lip", RingXZ(0.63f, 32), k => 0.05f, 8, false, 1f, 1f, true), t, new Vector3(0, 0.5f, 0), Vector3.zero, Color.white, 0.01f);
                        for (int i = 0; i < 22; i++)
                        {
                            float ag = i * 2.4f, r = (i % 4) * 0.15f; float yy = 0.55f + (i % 3) * 0.12f + (r < 0.2f ? 0.18f : 0f);
                            var k = Geo.Node(t, "kernel", new Vector3(Mathf.Cos(ag) * r, yy, Mathf.Sin(ag) * r));
                            Sp(k, Vector3.zero, Vector3.one * 0.24f, b, null, 0.008f);
                            Sp(k, new Vector3(0.08f, 0.06f, 0.02f), Vector3.one * 0.16f, b, null, 0.006f);
                            Sp(k, new Vector3(-0.05f, 0.07f, -0.05f), Vector3.one * 0.15f, Color.Lerp(b, H(0xffd23c), 0.4f), null, 0.006f);
                        }
                        for (int s = -1; s <= 1; s += 2)
                        {
                            P(PrimitiveType.Cylinder, t, new Vector3(s * 0.28f, -0.82f, 0), new Vector3(0.22f, 0.14f, 0.22f), H(0xb8bccb), null, 0.01f);
                            Flame(Geo.Node(t, "jet", new Vector3(s * 0.28f, 0, 0)), -0.95f, 0.12f, 0.5f);
                        }
                        break;
                    }
                case "trail_piggy":
                    {
                        // 분홍 돼지 저금통: 코가 앞(+Y), 등에 동전 구멍 + 동전, 꼬불 꼬리
                        Color pink = a;
                        Sp(t, new Vector3(0, -0.1f, 0), new Vector3(1.15f, 1.5f, 1.1f), pink, null, 0.03f);
                        P(PrimitiveType.Cylinder, t, new Vector3(0, 0.66f, 0.05f), new Vector3(0.42f, 0.1f, 0.34f), Color.Lerp(pink, H(0xff7aa0), 0.4f), null, 0.012f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(t, new Vector3(s * 0.08f, 0.76f, 0.05f), new Vector3(0.07f, 0.03f, 0.09f), H(0xc8507a), null, 0f);
                            var ear = Geo.Node(t, "ear", new Vector3(s * 0.32f, 0.38f, 0.38f), new Vector3(-30f, s * 20f, s * 25f));
                            O(Geo.Slab("pig_ear", new List<Vector2> { new Vector2(-0.14f, 0f), new Vector2(0.14f, 0f), new Vector2(0f, 0.24f) }, 0.06f), ear, Vector3.zero, Vector3.zero, pink, 0.008f);
                            for (int k = -1; k <= 1; k += 2) P(PrimitiveType.Capsule, t, new Vector3(s * 0.28f, -0.1f + k * 0.4f, -0.42f), new Vector3(0.18f, 0.12f, 0.18f), pink, null, 0.01f).transform.localRotation = Quaternion.Euler(90f, 0, 0);
                        }
                        MEyesM(t, new Vector3(0, 0.4f, 0.5f), 0.7f);
                        Sp(t, new Vector3(0.3f, 0.2f, 0.45f), new Vector3(0.12f, 0.07f, 0.04f), H(0xff9aaa), null, 0f);
                        Sp(t, new Vector3(-0.3f, 0.2f, 0.45f), new Vector3(0.12f, 0.07f, 0.04f), H(0xff9aaa), null, 0f);
                        // 등(-Z)에 동전 구멍 + 꽂힌 금화
                        P(PrimitiveType.Cube, t, new Vector3(0, -0.05f, -0.55f), new Vector3(0.07f, 0.4f, 0.05f), H(0x7a2a4a), null, 0f);
                        var coin = Geo.Node(t, "coin", new Vector3(0, -0.02f, -0.66f), new Vector3(0, 90f, 90f));
                        P(PrimitiveType.Cylinder, coin, Vector3.zero, new Vector3(0.3f, 0.03f, 0.3f), b, b * 0.2f, 0.008f);
                        var tail = Geo.Helix(0.07f, 0.2f, 2f);
                        O(Geo.Tube("pig_tail", tail, k => 0.03f, 6), t, new Vector3(0, -0.92f, 0.1f), new Vector3(180f, 0, 0), pink, 0.006f);
                        Flame(t, -0.95f, 0.26f, 0.7f);
                        break;
                    }
                case "trail_teddy":
                    {
                        // 흰 로켓 + 둥근 창 + 빨간 코 + 로켓 위에 탄 갈색 곰 인형
                        Color body = H(0xf4f4f8), red = H(0xe8404a);
                        O(Geo.Lathe("ted_rocket", new[] { new Vector2(0.38f, -0.85f), new Vector2(0.45f, -0.3f), new Vector2(0.45f, 0.3f), new Vector2(0.36f, 0.7f) }, 32), t, Vector3.zero, Vector3.zero, body, 0.03f);
                        O(Geo.Lathe("ted_nose", new[] { new Vector2(0.36f, 0f), new Vector2(0.24f, 0.25f), new Vector2(0f, 0.45f) }, 32), t, new Vector3(0, 0.7f, 0), Vector3.zero, red, 0.025f);
                        var win = Geo.Node(t, "win", new Vector3(0, 0.25f, 0.44f), new Vector3(90f, 0, 0));
                        O(Geo.Tube("ted_winr", RingXZ(0.16f, 24), k => 0.045f, 8, false, 1f, 1f, true), win, Vector3.zero, Vector3.zero, H(0xb8bccb), 0.008f);
                        P(PrimitiveType.Cylinder, win, Vector3.zero, new Vector3(0.3f, 0.02f, 0.3f), H(0x7ac8ff), H(0x204050), 0f);
                        for (int i = 0; i < 3; i++)
                        {
                            var fin = Geo.Node(t, "fin", Vector3.zero, new Vector3(0, i * 120f + 60f, 0));
                            O(Geo.Slab("ted_fin", new List<Vector2> { new Vector2(0.38f, -0.3f), new Vector2(0.78f, -0.85f), new Vector2(0.78f, -1.0f), new Vector2(0.36f, -0.82f) }, 0.06f), fin, new Vector3(0, 0, 0.0f), new Vector3(0, 90f, 0), red, 0.01f);
                        }
                        // 곰 (로켓 앞면에 매달려 탐)
                        Color bear = a, muz = H(0xf0d0a0);
                        var br = Geo.Node(t, "bear", new Vector3(0, -0.15f, 0.48f), new Vector3(-10f, 0, 0));
                        Sp(br, new Vector3(0, -0.05f, 0.1f), new Vector3(0.48f, 0.5f, 0.4f), bear, null, 0.015f);
                        Sp(br, new Vector3(0, 0.38f, 0.16f), new Vector3(0.5f, 0.46f, 0.44f), bear, null, 0.015f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(br, new Vector3(s * 0.2f, 0.58f, 0.12f), Vector3.one * 0.17f, bear, null, 0.01f);
                            Sp(br, new Vector3(s * 0.2f, 0.58f, 0.18f), new Vector3(0.09f, 0.09f, 0.05f), muz, null, 0f);
                            Sp(br, new Vector3(s * 0.25f, 0.05f, 0.18f), new Vector3(0.15f, 0.24f, 0.15f), bear, null, 0.01f); // 팔
                            Sp(br, new Vector3(s * 0.14f, -0.3f, 0.22f), new Vector3(0.17f, 0.15f, 0.2f), bear, null, 0.01f); // 다리
                            Sp(br, new Vector3(s * 0.09f, 0.43f, 0.37f), new Vector3(0.06f, 0.07f, 0.03f), H(0x2a1a14), null, 0f);
                        }
                        Sp(br, new Vector3(0, 0.33f, 0.37f), new Vector3(0.2f, 0.15f, 0.1f), muz, null, 0.006f);
                        Sp(br, new Vector3(0, 0.36f, 0.42f), new Vector3(0.07f, 0.05f, 0.04f), H(0x3a2420), null, 0f);
                        Sp(br, new Vector3(0, -0.02f, 0.3f), new Vector3(0.22f, 0.24f, 0.06f), muz, null, 0f);
                        Flame(t, -0.88f, 0.3f, 0.75f);
                        break;
                    }
                case "trail_trophy":
                    {
                        // 황금 트로피: 컵(위) + 손잡이 2개 + 줄기 + 받침, 반짝반짝
                        Color g = a, ge = H(0x604010);
                        O(Geo.Lathe("tro_cup", new[] { new Vector2(0.08f, -0.05f), new Vector2(0.38f, 0.1f), new Vector2(0.55f, 0.45f), new Vector2(0.6f, 0.85f), new Vector2(0.54f, 0.88f), new Vector2(0.48f, 0.5f), new Vector2(0.0f, 0.4f) }, 40), t, new Vector3(0, 0.1f, 0), Vector3.zero, g, 0.03f, ge);
                        O(Geo.Tube("tro_rim", RingXZ(0.58f, 40), k => 0.04f, 8, false, 1f, 1f, true), t, new Vector3(0, 0.97f, 0), Vector3.zero, Color.Lerp(g, Color.white, 0.3f), 0.01f, ge);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var hp = new List<Vector3>();
                            for (int i = 0; i <= 14; i++) { float k = Mathf.Lerp(-80f, 120f, i / 14f) * Mathf.Deg2Rad; hp.Add(new Vector3(s * (0.55f + Mathf.Cos(k) * 0.24f), 0.62f + Mathf.Sin(k) * 0.22f, 0)); }
                            O(Geo.Tube("tro_handle" + s, hp.ToArray(), k => 0.055f, 8), t, Vector3.zero, Vector3.zero, g, 0.012f, ge);
                        }
                        P(PrimitiveType.Cylinder, t, new Vector3(0, -0.15f, 0), new Vector3(0.14f, 0.2f, 0.14f), g, ge, 0.012f);
                        Sp(t, new Vector3(0, -0.3f, 0), new Vector3(0.3f, 0.14f, 0.3f), g, ge, 0.012f);
                        O(Geo.Lathe("tro_base", new[] { new Vector2(0.22f, -0.35f), new Vector2(0.42f, -0.55f), new Vector2(0.42f, -0.68f), new Vector2(0.0f, -0.68f) }, 32), t, Vector3.zero, Vector3.zero, Color.Lerp(g, H(0x8a5a1a), 0.3f), 0.02f);
                        O(Geo.Slab("tro_star", Geo.StarPts(5, 0.2f, 0.09f), 0.06f), t, new Vector3(0, 0.6f, 0.56f), new Vector3(-10f, 0, 0), H(0xfff6c0), 0.008f, H(0xa08020));
                        Flame(t, -0.7f, 0.3f, 0.8f);
                        Sparkles(t, 14f, H(0xfff38a), 1.1f, 0.14f);
                        break;
                    }
                default: return false;
            }
            return true;
        }
    }
}
