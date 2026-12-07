using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 기지 디자인 (꾸미기 "기지" 탭) ----------
    // 유저 요청(2026-12-07): 기지 색 고르기 창을 빼고, 기지 모양 자체를 고르게.
    // 색은 늘 그 판 종족 색(한 판에 종족이 안 겹치니까 누구 기지인지 색으로 구분됨).
    //  - 이름이 "pc_" 로 시작하는 부분 = 종족 색으로 칠함 (지붕/띠/깃발 등)
    //  - 크기는 기본 돔 glb 와 같은 칸: 반지름 약 3.3, 높이 6.5 이하, 앞(문) = +Z, 바닥 y=0
    //  - Make 가 돌려주는 anim(t) 를 매 프레임 부르면 깃발/날개/꼬리/불빛이 움직임
    public static class BaseBuild
    {
        public const string Default = "base_dome";
        const float Y0 = 0.45f; // 흙 받침 위

        static Color H(uint c) { return DB.Hex(c); }

        // id 모양을 parent 아래에 만듦. base_dome 은 glb (없으면 간단한 돔)
        public static Transform Make(string id, Transform parent, Color pc, out System.Action<float> anim, int seed = 0)
        {
            anim = null;
            var root = new GameObject("cos_base").transform;
            root.SetParent(parent, false);
            var acts = new List<System.Action<float>>();
            float ph = seed * 1.7f;
            switch (id)
            {
                case "base_mush": Mush(root, pc, acts, ph); break;
                case "base_igloo": Igloo(root, pc, acts, ph); break;
                case "base_cake": Cake(root, pc, acts, ph); break;
                case "base_rocket": Rocket(root, pc, acts, ph); break;
                case "base_cat": Cat(root, pc, acts, ph); break;
                case "base_mill": Mill(root, pc, acts, ph); break;
                case "base_ufo": Ufo(root, pc, acts, ph); break;
                case "base_castle": Castle(root, pc, acts, ph); break;
                default: Dome(root, pc, acts, ph); break;
            }
            Tint(root, pc);
            if (acts.Count > 0) anim = t => { foreach (var a in acts) a(t); };
            return root;
        }

        // pc_ 부분을 종족 색으로 (외곽선 두께는 그대로)
        public static void Tint(Transform root, Color pc)
        {
            foreach (var rd in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!rd.name.StartsWith("pc_")) continue;
                var m = rd.sharedMaterial;
                float ol = m != null && m.HasProperty("_Outline") ? m.GetFloat("_Outline") : 0f;
                rd.sharedMaterial = Toon.Mat(pc, ol, null);
            }
        }

        // ---------- 공통 조각 ----------
        static GameObject P(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Color c, float ol = 0.04f, Color? em = null, string name = null)
        {
            var g = Toon.Prim(t, p, pos, sc, c, ol, em);
            if (name != null) g.name = name;
            return g;
        }
        static GameObject O(Mesh m, Transform p, Vector3 pos, Vector3 eul, Color c, float ol = 0.03f, Color? em = null, string name = null, Vector3? sc = null)
        {
            var g = Geo.Obj(m, p, pos, eul, sc ?? Vector3.one, c, ol, em);
            if (name != null) g.name = name;
            return g;
        }
        static void Pc(GameObject g) { if (!g.name.StartsWith("pc_")) g.name = "pc_" + g.name; }

        static void Ground(Transform r, float R = 3.3f)
        {
            var pts = new[] { new Vector2(R - 0.25f, 0f), new Vector2(R - 0.05f, 0.1f), new Vector2(R, Y0 - 0.3f), new Vector2(R - 0.1f, Y0 - 0.08f), new Vector2(R - 0.35f, Y0), new Vector2(0f, Y0) };
            O(Geo.Lathe("bd_ground" + R, pts, 40), r, Vector3.zero, Vector3.zero, H(0xe8693c), 0.02f, null, "ground");
            var rnd = new System.Random(71);
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (0.6f + (float)rnd.NextDouble() * 0.28f) * R, s = 0.4f + (float)rnd.NextDouble() * 0.3f;
                P(PrimitiveType.Sphere, r, new Vector3(Mathf.Cos(a) * d, Y0 - 0.05f, Mathf.Sin(a) * d), new Vector3(s * 2.8f, s * 0.7f, s * 2f), i % 3 == 0 ? H(0xc9502f) : H(0xf0834c), 0.02f, null, "lump");
            }
        }

        // 아치 문 윤곽 (XY, 바닥 0)
        static List<Vector2> Arch(float w, float h, int n = 10)
        {
            var o = new List<Vector2> { new Vector2(w, 0f) };
            for (int i = 0; i <= n; i++) { float a = Mathf.PI * i / n; o.Add(new Vector2(Mathf.Cos(a) * w, h - w + Mathf.Sin(a) * w)); }
            o.Add(new Vector2(-w, 0f));
            return o;
        }

        // 문: 종족 색 문틀 + 나무/색 문짝 + 손잡이. pos = 문 바닥 가운데, rotY = 바라보는 방향
        static void Door(Transform r, Vector3 pos, float rotY, float w, float h, Color leaf, bool pcFrame = true)
        {
            var d = Geo.Node(r, "door", pos, new Vector3(0, rotY, 0));
            var fr = O(Geo.Slab("bd_doorF" + w + h, Arch(w + 0.18f, h + 0.18f), 0.22f), d, Vector3.zero, Vector3.zero, pcFrame ? Color.white : H(0x8a5a3a), 0.03f, null, "door_frame");
            if (pcFrame) Pc(fr);
            O(Geo.Slab("bd_door" + w + h, Arch(w, h), 0.14f), d, new Vector3(0, 0.02f, 0.06f), Vector3.zero, leaf, 0.02f, null, "door_leaf");
            P(PrimitiveType.Sphere, d, new Vector3(w * 0.55f, h * 0.42f, 0.16f), Vector3.one * 0.16f, H(0xffd25a), 0.01f, null, "door_knob");
        }

        // 둥근 창 (불 켜진 유리 + 테두리). pos/rot 은 창이 바라보는 쪽 기준
        static void Window(Transform r, Vector3 pos, Vector3 eul, float rad, Color rim, Color glass)
        {
            var w = Geo.Node(r, "window", pos, eul);
            O(Geo.Tube("bd_winR" + rad, Geo.Circle(rad, 20), k => 0.07f + rad * 0.08f, 6, false, 1f, 1f, true), w, Vector3.zero, Vector3.zero, rim, 0.015f, null, "win_rim");
            O(Geo.Slab("bd_winG" + rad, Geo.Ellipse(rad, rad, 20), 0.06f), w, new Vector3(0, 0, -0.02f), Vector3.zero, glass, 0.01f, glass * 0.55f, "win_glass");
            O(Geo.Slab("bd_winH" + rad, Geo.Ellipse(rad * 0.22f, rad * 0.32f, 10), 0.03f), w, new Vector3(-rad * 0.35f, rad * 0.3f, 0.03f), Vector3.zero, Color.white, 0f, Color.white * 0.5f, "win_shine");
        }

        // 깃대 + 흔들리는 종족색 깃발 (흰 줄)
        static void Flag(Transform r, Vector3 basePos, float pole, List<System.Action<float>> acts, float ph, float size = 1f)
        {
            P(PrimitiveType.Cylinder, r, basePos + Vector3.up * pole * 0.5f, new Vector3(0.14f, pole * 0.5f, 0.14f), H(0xa8adb8), 0.02f, null, "flag_pole");
            P(PrimitiveType.Sphere, r, basePos + Vector3.up * (pole + 0.1f), Vector3.one * 0.32f, H(0xffd25a), 0.02f, null, "flag_ball");
            var fp = Geo.Node(r, "flag_pivot", basePos + Vector3.up * (pole - 0.55f * size));
            Pc(P(PrimitiveType.Cube, fp, new Vector3(0.8f * size, 0, 0), new Vector3(1.6f * size, 1f * size, 0.06f), Color.white, 0.02f, null, "pc_flag"));
            P(PrimitiveType.Cube, fp, new Vector3(0.8f * size, 0.05f * size, 0), new Vector3(1.6f * size, 0.28f * size, 0.08f), Color.white, 0f, null, "flag_stripe");
            var q = fp.localRotation;
            acts.Add(t => { if (fp != null) fp.localRotation = q * Quaternion.Euler(0, Mathf.Sin(t * 3f + ph) * 18f, 0); });
        }

        // 옆모습 prof 에서 높이 y 의 반지름 (선형)
        static float RAt(Vector2[] prof, float y)
        {
            for (int i = 0; i < prof.Length - 1; i++)
                if (y >= prof[i].y && y <= prof[i + 1].y)
                    return Mathf.Lerp(prof[i].x, prof[i + 1].x, Mathf.InverseLerp(prof[i].y, prof[i + 1].y, y));
            return prof[prof.Length - 1].x;
        }

        // 표면에 붙이는 납작한 장식: 각도 a(도, 0=앞), 높이 y 에서 바깥을 보게
        static Vector3 OnSurf(Vector2[] prof, float y0, float a, float y, float push = 0f)
        {
            float rr = RAt(prof, y) + push, rad = a * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad) * rr, y0 + y, Mathf.Cos(rad) * rr);
        }
        // 표면 바깥 법선 방향 (납작한 장식의 +Z 가 바깥을 보게)
        static Quaternion Normal(Vector2[] prof, float a, float y)
        {
            float dy = 0.05f, dr = RAt(prof, Mathf.Max(0f, y - dy)) - RAt(prof, y + dy);
            Vector3 n2 = new Vector3(2f * dy, dr, 0f).normalized; // (바깥, 위)
            float rad = a * Mathf.Deg2Rad;
            Vector3 n = new Vector3(Mathf.Sin(rad) * n2.x, n2.y, Mathf.Cos(rad) * n2.x);
            return Quaternion.LookRotation(n, Vector3.up);
        }

        // ---------- 0. 기본 돔 (원래 glb) ----------
        static void Dome(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            var g = ModelLib.Spawn("base_p1");
            if (g != null)
            {
                g.transform.SetParent(r, false);
                Transform fp = null;
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                {
                    var rd = t.GetComponent<Renderer>();
                    if (rd != null && t.name.StartsWith("pc_")) rd.sharedMaterial = Toon.Mat(pc, 0f, null);
                    if (t.name == "flag_pivot") fp = t;
                }
                if (fp != null) { var q = fp.localRotation; acts.Add(t => { if (fp != null) fp.localRotation = q * Quaternion.Euler(0, Mathf.Sin(t * 3f + ph) * 18f, 0); }); }
                return;
            }
            Ground(r);
            var prof = new[] { new Vector2(2.6f, 0f), new Vector2(2.65f, 0.9f), new Vector2(2.4f, 2.2f), new Vector2(1.7f, 3.2f), new Vector2(0.8f, 3.7f), new Vector2(0f, 3.85f) };
            O(Geo.Lathe("bd_dome", prof, 40), r, new Vector3(0, Y0 + 0.9f, 0), Vector3.zero, H(0xebe8f8));
            Pc(O(Geo.Lathe("bd_domeband", new[] { new Vector2(2.9f, 0f), new Vector2(2.95f, 0.5f), new Vector2(2.85f, 0.95f), new Vector2(0f, 0.95f) }, 40), r, new Vector3(0, Y0, 0), Vector3.zero, Color.white, 0.03f, null, "band"));
            Door(r, new Vector3(0, Y0, 2.97f), 0f, 0.8f, 2.1f, H(0xf6f4fc));
            Flag(r, new Vector3(-1.3f, Y0 + 3.2f, -1.2f), 2.8f, acts, ph);
        }

        // ---------- 1. 버섯 집 ----------
        static void Mush(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color cream = H(0xfff0d8), gill = H(0xf2d2b0);
            var stem = new[] { new Vector2(2.05f, 0f), new Vector2(2.15f, 0.3f), new Vector2(2.05f, 1.4f), new Vector2(1.85f, 2.4f), new Vector2(1.7f, 2.5f), new Vector2(0f, 2.5f) };
            O(Geo.Lathe("bd_mush_stem", stem, 36), r, new Vector3(0, Y0, 0), Vector3.zero, cream, 0.03f, null, "stem");
            float cy = Y0 + 2.2f;
            var cap = new[] { new Vector2(3.35f, 0f), new Vector2(3.45f, 0.25f), new Vector2(3.15f, 1.05f), new Vector2(2.4f, 1.85f), new Vector2(1.25f, 2.35f), new Vector2(0f, 2.5f) };
            O(Geo.Lathe("bd_mush_cap", cap, 44), r, new Vector3(0, cy, 0), Vector3.zero, Color.white, 0.035f, null, "pc_cap");
            O(Geo.Lathe("bd_mush_gill", new[] { new Vector2(3.3f, 0.02f), new Vector2(2.2f, -0.18f), new Vector2(0f, -0.22f) }, 44), r, new Vector3(0, cy, 0), Vector3.zero, gill, 0.02f, null, "gills");
            // 흰 점박이
            float[][] spots = { new[] { 0f, 1.0f, 0.75f }, new[] { 70f, 0.6f, 0.6f }, new[] { -65f, 0.7f, 0.65f }, new[] { 140f, 0.9f, 0.7f }, new[] { -140f, 0.5f, 0.55f }, new[] { 30f, 1.85f, 0.55f }, new[] { -40f, 1.75f, 0.5f }, new[] { 180f, 1.8f, 0.6f }, new[] { 100f, 1.7f, 0.5f } };
            foreach (var s in spots)
            {
                var g = O(Geo.Slab("bd_mush_spot", Geo.Ellipse(0.5f, 0.5f, 16), 0.1f), r, OnSurf(cap, cy, s[0], s[1], 0.02f), Vector3.zero, H(0xfffaf2), 0.015f, null, "spot", Vector3.one * s[2] * 1.6f);
                g.transform.localRotation = Normal(cap, s[0], s[1]);
            }
            Door(r, new Vector3(0, Y0, 2.14f), 0f, 0.62f, 1.75f, H(0xb8784a), false);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * 52f;
                Window(r, OnSurf(stem, Y0, a, 1.45f, 0.02f), new Vector3(0, a, 0), 0.38f, H(0x8a5a3a), H(0xffe98a));
            }
            // 문 옆 꼬마 버섯 두 개
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 b = new Vector3(s * 1.55f, Y0 - 0.02f, 2.35f);
                float k = s < 0 ? 1f : 0.7f;
                P(PrimitiveType.Cylinder, r, b + Vector3.up * 0.3f * k, new Vector3(0.28f, 0.3f, 0.28f) * k, cream, 0.02f, null, "mini_stem");
                O(Geo.Lathe("bd_mush_mini", Geo.Dome(0.42f, 0.36f, 8), 20), r, b + Vector3.up * 0.58f * k, Vector3.zero, Color.white, 0.02f, null, "pc_minicap", Vector3.one * k);
            }
            // 굴뚝 + 꼭대기 깃발
            Flag(r, new Vector3(0, cy + 2.45f, 0), 1.2f, acts, ph, 0.85f);
        }

        // ---------- 2. 얼음 이글루 ----------
        static void Igloo(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color ice = H(0xe8f6ff), line = H(0xb4d8f2);
            var dome = Geo.Dome(2.9f, 2.75f, 14);
            O(Geo.Lathe("bd_igloo", dome, 44), r, new Vector3(0, Y0, 0), Vector3.zero, ice, 0.03f, null, "dome");
            // 얼음 벽돌 줄 (가로)
            float[] rows = { 0.7f, 1.4f, 2.05f, 2.5f };
            foreach (float y in rows)
            {
                float rr = RAt(dome, y) + 0.015f;
                O(Geo.Tube("bd_igloo_row" + y, Geo.Circle(rr, 40), k => 0.045f, 5, false, 1f, 1f, true), r, new Vector3(0, Y0 + y, 0), new Vector3(90, 0, 0), line, 0f, null, "brick_row");
            }
            // 세로 줄 (줄마다 엇갈림)
            for (int row = 0; row < 3; row++)
            {
                float y0 = row == 0 ? 0.05f : rows[row - 1], y1 = rows[row];
                int n = 10 - row * 2;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + (row % 2) * 0.5f) * 360f / n;
                    if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 26f) continue; // 입구 쪽은 비움
                    var a0 = OnSurf(dome, Y0, a, y0 + 0.04f, 0.015f); var a1 = OnSurf(dome, Y0, a, y1 - 0.04f, 0.015f);
                    O(Geo.Tube("bd_igloo_v" + row, new[] { Vector3.zero, Vector3.forward * Vector3.Distance(a0, a1) }, k => 0.04f, 5, true), r, a0, Quaternion.LookRotation(a1 - a0).eulerAngles, line, 0f, null, "brick_col");
                }
            }
            // 종족색 띠 + 꼭대기 방울
            Pc(O(Geo.Tube("bd_igloo_band", Geo.Circle(2.95f, 44), k => 0.2f, 8, false, 1f, 0.8f, true), r, new Vector3(0, Y0 + 0.16f, 0), new Vector3(90, 0, 0), Color.white, 0.02f, null, "band"));
            Pc(P(PrimitiveType.Sphere, r, new Vector3(0, Y0 + 2.85f, 0), Vector3.one * 0.7f, Color.white, 0.03f, null, "pompom"));
            // 입구 터널
            var tunnel = new[] { new Vector2(1.25f, 0f), new Vector2(1.25f, 0.5f), new Vector2(1.1f, 1.2f), new Vector2(0.75f, 1.6f), new Vector2(0f, 1.75f) };
            var tg = O(Geo.Lathe("bd_igloo_tun", tunnel, 28), r, new Vector3(0, Y0 - 0.1f, 2.3f), Vector3.zero, ice, 0.03f, null, "tunnel", new Vector3(1f, 1f, 1.1f));
            O(Geo.Slab("bd_igloo_hole", Arch(0.72f, 1.45f), 0.1f), r, new Vector3(0, Y0 - 0.05f, 3.74f), Vector3.zero, H(0x2a3a6a), 0.01f, null, "entrance");
            Pc(O(Geo.Tube("bd_igloo_arch", Geo.Arc(new Vector3(0, 0.73f, 0), 0.86f, -8f, 188f, 22), k => 0.12f, 6, true), r, new Vector3(0, Y0 - 0.05f, 3.74f), Vector3.zero, Color.white, 0.02f, null, "arch"));
            // 눈꽃 장식 (천천히 돎)
            var flake = O(Geo.Slab("bd_igloo_flake", Geo.StarPts(6, 0.55f, 0.16f), 0.08f), r, OnSurf(dome, Y0, 0f, 2.05f, 0.08f), Vector3.zero, H(0x9ae4ff), 0.015f, H(0x4ab0e0), "snowflake").transform;
            var fq = Normal(dome, 0f, 2.05f);
            acts.Add(t => { if (flake != null) flake.localRotation = fq * Quaternion.Euler(0, 0, t * 25f); });
            // 옆 얼음 창 + 눈 무더기
            Window(r, OnSurf(dome, Y0, 65f, 1.05f, 0.02f), Normal(dome, 65f, 1.05f).eulerAngles, 0.4f, line, H(0x8af0ff));
            Window(r, OnSurf(dome, Y0, -65f, 1.05f, 0.02f), Normal(dome, -65f, 1.05f).eulerAngles, 0.4f, line, H(0x8af0ff));
            float[] piles = { 40f, -35f, 120f, -120f, 175f };
            foreach (float a in piles)
            {
                float rad = a * Mathf.Deg2Rad;
                P(PrimitiveType.Sphere, r, new Vector3(Mathf.Sin(rad) * 3.0f, Y0, Mathf.Cos(rad) * 3.0f), new Vector3(1.1f, 0.5f, 0.9f), Color.white, 0.02f, null, "snow");
            }
            Flag(r, OnSurf(dome, Y0, -140f, 1.6f, -0.1f), 2.6f, acts, ph);
        }

        // ---------- 3. 케이크 기지 ----------
        static void Cake(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color sponge = H(0xffe2b4), jam = H(0xff8aa8), cream = H(0xfffaf2), choco = H(0x7a4a32);
            float[] rad = { 2.95f, 2.1f, 1.3f }, hgt = { 1.55f, 1.3f, 1.0f };
            float y = Y0;
            for (int i = 0; i < 3; i++)
            {
                float R = rad[i], h = hgt[i];
                O(Geo.Lathe("bd_cake_t" + i, new[] { new Vector2(R - 0.05f, 0f), new Vector2(R, 0.1f), new Vector2(R, h - 0.1f), new Vector2(R - 0.05f, h), new Vector2(0f, h) }, 40), r, new Vector3(0, y, 0), Vector3.zero, sponge, 0.03f, null, "sponge");
                if (i == 0) P(PrimitiveType.Cylinder, r, new Vector3(0, y + h * 0.42f, 0), new Vector3(R * 2f + 0.06f, 0.09f, R * 2f + 0.06f), jam, 0.01f, null, "jam");
                // 종족색 크림 + 흘러내림
                Pc(O(Geo.Lathe("bd_cake_ic" + i, new[] { new Vector2(R + 0.08f, -0.28f), new Vector2(R + 0.12f, 0f), new Vector2(R + 0.02f, 0.12f), new Vector2(0f, 0.14f) }, 40), r, new Vector3(0, y + h, 0), Vector3.zero, Color.white, 0.025f, null, "icing"));
                int nd = 9 + i * -2;
                for (int k = 0; k < nd; k++)
                {
                    float a = (k + 0.3f * i) * Mathf.PI * 2f / nd, len = 0.35f + ((k * 37 + i * 11) % 5) * 0.09f;
                    Pc(P(PrimitiveType.Capsule, r, new Vector3(Mathf.Sin(a) * (R + 0.06f), y + h - 0.2f - len * 0.5f, Mathf.Cos(a) * (R + 0.06f)), new Vector3(0.24f, len * 0.5f + 0.12f, 0.24f), Color.white, 0.015f, null, "drip"));
                }
                // 크림 방울 테두리
                int nc = 12 - i * 3;
                for (int k = 0; k < nc; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI * 2f / nc, cr = R - 0.25f;
                    P(PrimitiveType.Sphere, r, new Vector3(Mathf.Sin(a) * cr, y + h + 0.18f, Mathf.Cos(a) * cr), new Vector3(0.36f, 0.3f, 0.36f), cream, 0.015f, null, "whip");
                }
                y += h + 0.12f;
            }
            // 맨 위: 딸기 + 촛불 3개 (불꽃이 일렁임)
            for (int k = 0; k < 3; k++)
            {
                float a = (k * 120f + 60f) * Mathf.Deg2Rad;
                Vector3 b = new Vector3(Mathf.Sin(a) * 0.6f, y, Mathf.Cos(a) * 0.6f);
                P(PrimitiveType.Cylinder, r, b + Vector3.up * 0.45f, new Vector3(0.16f, 0.45f, 0.16f), k == 1 ? H(0x8ad8ff) : H(0xfff38a), 0.015f, null, "candle");
                var fl = O(Geo.Slab("bd_cake_fl", Geo.Leaf(0.5f, 0.55f, 16), 0.12f), r, b + Vector3.up * 0.92f, new Vector3(180f, 0, 0), H(0xffb03a), 0f, H(0xff8a1a), "flame").transform;
                fl.localRotation = Quaternion.Euler(0, 0, 180f);
                fl.localPosition = b + Vector3.up * 1.5f;
                float off = k * 1.3f + ph;
                acts.Add(t => { if (fl != null) fl.localScale = new Vector3(1f + Mathf.Sin(t * 13f + off) * 0.12f, 1f + Mathf.Sin(t * 9f + off * 2f) * 0.18f, 1f); });
            }
            var straw = new GameObject("strawberry").transform; straw.SetParent(r, false); straw.localPosition = new Vector3(0, y + 0.3f, 0);
            P(PrimitiveType.Sphere, straw, Vector3.zero, new Vector3(0.62f, 0.7f, 0.62f), H(0xff3a5a), 0.02f, null, "berry");
            O(Geo.Slab("bd_cake_leaf", Geo.StarPts(5, 0.3f, 0.12f), 0.05f), straw, new Vector3(0, 0.33f, 0), new Vector3(90, 0, 0), H(0x5ac850), 0.01f, null, "berry_leaf");
            // 문 (초콜릿) + 2층 창
            Door(r, new Vector3(0, Y0, 2.92f), 0f, 0.62f, 1.3f, choco);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * 40f, ar = a * Mathf.Deg2Rad;
                Window(r, new Vector3(Mathf.Sin(ar) * 2.12f, Y0 + 1.67f + 0.6f, Mathf.Cos(ar) * 2.12f), new Vector3(0, a, 0), 0.3f, choco, H(0xffe98a));
            }
            Flag(r, new Vector3(-1.45f, Y0 + 1.67f, -1.05f), 2.6f, acts, ph);
        }

        // ---------- 4. 로켓 기지 ----------
        static void Rocket(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color white = H(0xf4f2ff), metal = H(0x9aa0b5), dark = H(0x4a4e5c);
            P(PrimitiveType.Cylinder, r, new Vector3(0, Y0 + 0.08f, 0), new Vector3(4.2f, 0.08f, 4.2f), dark, 0.02f, null, "pad");
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                var st = P(PrimitiveType.Cube, r, new Vector3(Mathf.Sin(a) * 1.85f, Y0 + 0.17f, Mathf.Cos(a) * 1.85f), new Vector3(0.5f, 0.04f, 0.22f), H(0xffd23c), 0.01f, null, "hazard");
                st.transform.localRotation = Quaternion.Euler(0, k * 45f + 90f, 0);
            }
            var body = new[] { new Vector2(1.35f, 0f), new Vector2(1.55f, 0.35f), new Vector2(1.65f, 1.5f), new Vector2(1.6f, 2.8f), new Vector2(1.35f, 3.7f), new Vector2(0f, 3.7f) };
            float by = Y0 + 0.2f;
            O(Geo.Lathe("bd_rk_body", body, 40), r, new Vector3(0, by, 0), Vector3.zero, white, 0.03f, null, "body");
            var nose = new[] { new Vector2(1.38f, 0f), new Vector2(1.25f, 0.55f), new Vector2(0.9f, 1.1f), new Vector2(0.45f, 1.5f), new Vector2(0f, 1.7f) };
            Pc(O(Geo.Lathe("bd_rk_nose", nose, 40), r, new Vector3(0, by + 3.66f, 0), Vector3.zero, Color.white, 0.03f, null, "nose"));
            float[] bands = { 0.35f, 2.7f };
            foreach (float b in bands) Pc(O(Geo.Tube("bd_rk_band" + b, Geo.Circle(RAt(body, b) + 0.04f, 40), k => 0.13f, 6, false, 1f, 1f, true), r, new Vector3(0, by + b, 0), new Vector3(90, 0, 0), Color.white, 0.02f, null, "band"));
            // 날개 4개 (앞은 문 자리라 45도씩 돌림)
            var fin = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1.35f, -0.35f), new Vector2(1.1f, 1.0f), new Vector2(0f, 2.3f) };
            for (int k = 0; k < 4; k++)
            {
                float a = 45f + k * 90f, ar = a * Mathf.Deg2Rad;
                var f = O(Geo.Slab("bd_rk_fin", fin, 0.22f), r, new Vector3(Mathf.Sin(ar) * 1.45f, by + 0.05f, Mathf.Cos(ar) * 1.45f), Vector3.zero, Color.white, 0.025f, null, "pc_fin");
                f.transform.localRotation = Quaternion.Euler(0, a - 90f, 0);
            }
            // 창 2개 + 문
            Window(r, new Vector3(0, by + 2.0f, RAt(body, 2.0f) + 0.02f), Vector3.zero, 0.42f, metal, H(0x8af0ff));
            Window(r, new Vector3(0, by + 3.25f, RAt(body, 3.25f) + 0.02f), new Vector3(-12f, 0, 0), 0.3f, metal, H(0x8af0ff));
            Door(r, new Vector3(0, by + 0.05f, 1.55f), 0f, 0.55f, 1.35f, H(0xdcd8ec));
            // 꼭대기 안테나 불빛 (깜빡)
            P(PrimitiveType.Cylinder, r, new Vector3(0, by + 5.45f, 0), new Vector3(0.06f, 0.15f, 0.06f), metal, 0.01f, null, "antenna");
            var lamp = P(PrimitiveType.Sphere, r, new Vector3(0, by + 5.65f, 0), Vector3.one * 0.22f, H(0xff4d5a), 0.01f, H(0xff2a3a), "lamp").transform;
            acts.Add(t => { if (lamp != null) lamp.localScale = Vector3.one * (Mathf.Repeat(t + ph, 1.2f) < 0.6f ? 0.26f : 0.12f); });
            // 옆 연료 탱크 + 깃발
            P(PrimitiveType.Capsule, r, new Vector3(2.3f, Y0 + 0.9f, -0.9f), new Vector3(0.75f, 0.75f, 0.75f), H(0xdcecff), 0.03f, null, "tank");
            Pc(P(PrimitiveType.Cylinder, r, new Vector3(2.3f, Y0 + 1.0f, -0.9f), new Vector3(0.8f, 0.1f, 0.8f), Color.white, 0.02f, null, "tank_band"));
            Flag(r, new Vector3(-2.2f, Y0, -1.2f), 4.2f, acts, ph);
        }

        // ---------- 5. 고양이 집 ----------
        static void Cat(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color fur = H(0xfff4ea), pink = H(0xffb0c4), dark = H(0x2a2440);
            var prof = new[] { new Vector2(2.7f, 0f), new Vector2(2.85f, 0.7f), new Vector2(2.75f, 1.7f), new Vector2(2.25f, 2.7f), new Vector2(1.3f, 3.35f), new Vector2(0f, 3.55f) };
            O(Geo.Lathe("bd_cat_body", prof, 44), r, new Vector3(0, Y0, 0), Vector3.zero, fur, 0.035f, null, "body");
            // 귀 (종족색 겉 + 분홍 속)
            var ear = new List<Vector2> { new Vector2(-0.85f, 0f), new Vector2(0.85f, 0f), new Vector2(0.25f, 1.25f), new Vector2(0f, 1.35f), new Vector2(-0.25f, 1.25f) };
            var earIn = new List<Vector2> { new Vector2(-0.5f, 0.12f), new Vector2(0.5f, 0.12f), new Vector2(0.12f, 0.95f), new Vector2(0f, 1.0f), new Vector2(-0.12f, 0.95f) };
            for (int s = -1; s <= 1; s += 2)
            {
                var e = Geo.Node(r, "ear", new Vector3(s * 1.35f, Y0 + 2.85f, 0.35f), new Vector3(-8f, s * 12f, -s * 24f));
                Pc(O(Geo.Slab("bd_cat_ear", ear, 0.4f), e, Vector3.zero, Vector3.zero, Color.white, 0.03f, null, "ear_out"));
                O(Geo.Slab("bd_cat_earin", earIn, 0.1f), e, new Vector3(0, 0, 0.22f), Vector3.zero, pink, 0.01f, null, "ear_in");
            }
            // 눈 (창문처럼 반짝)
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * 24f;
                var eye = Geo.Node(r, "eye", OnSurf(prof, Y0, a, 2.15f, 0.03f), Normal(prof, a, 2.15f).eulerAngles);
                O(Geo.Slab("bd_cat_eye", Geo.Ellipse(0.36f, 0.48f, 18), 0.08f), eye, Vector3.zero, Vector3.zero, dark, 0.01f, null, "eye");
                O(Geo.Slab("bd_cat_eyeh", Geo.Ellipse(0.12f, 0.16f, 10), 0.04f), eye, new Vector3(-0.1f, 0.16f, 0.05f), Vector3.zero, Color.white, 0f, Color.white * 0.6f, "eye_shine");
            }
            // 코, 입, 볼, 수염
            var nose = Geo.Node(r, "nose", OnSurf(prof, Y0, 0f, 1.82f, 0.04f), Normal(prof, 0f, 1.82f).eulerAngles);
            O(Geo.Slab("bd_cat_nose", new List<Vector2> { new Vector2(-0.2f, 0.08f), new Vector2(0.2f, 0.08f), new Vector2(0f, -0.14f) }, 0.08f), nose, Vector3.zero, Vector3.zero, H(0xff7a9a), 0.01f, null, "nose");
            O(Geo.Tube("bd_cat_mouth", Geo.Spline(new[] { new Vector3(-0.34f, -0.18f, 0), new Vector3(-0.17f, -0.3f, 0), new Vector3(0f, -0.16f, 0), new Vector3(0.17f, -0.3f, 0), new Vector3(0.34f, -0.18f, 0) }, 5), k => 0.035f, 5, true), nose, Vector3.zero, Vector3.zero, dark, 0f, null, "mouth");
            for (int s = -1; s <= 1; s += 2)
            {
                O(Geo.Slab("bd_cat_blush", Geo.Ellipse(0.26f, 0.15f, 12), 0.04f), nose, new Vector3(s * 0.85f, -0.05f, -0.08f), new Vector3(0, -s * 14f, 0), pink, 0f, null, "blush");
                for (int w = -1; w <= 1; w++)
                    O(Geo.Tube("bd_cat_whisk", new[] { Vector3.zero, new Vector3(0.75f, 0f, 0f) }, k => 0.025f, 4, true), nose, new Vector3(s * 0.45f, -0.05f + w * 0.1f, 0.02f), new Vector3(0, s > 0 ? 0 : 180, w * -10f * s), dark, 0f, null, "whisker");
            }
            // 종족색 목걸이 + 방울
            Pc(O(Geo.Tube("bd_cat_collar", Geo.Circle(2.86f, 44), k => 0.17f, 8, false, 1f, 1.2f, true), r, new Vector3(0, Y0 + 1.0f, 0), new Vector3(90, 0, 0), Color.white, 0.02f, null, "collar"));
            P(PrimitiveType.Sphere, r, new Vector3(0, Y0 + 0.78f, 3.02f), Vector3.one * 0.42f, H(0xffd25a), 0.02f, null, "bell");
            // 문은 방울 아래 쪽 옆으로 (앞 발 사이)
            Door(r, new Vector3(1.25f, Y0, 2.5f), 28f, 0.48f, 0.95f, H(0xb8784a));
            for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Sphere, r, new Vector3(s * 0.75f - 0.4f, Y0 + 0.2f, 2.8f), new Vector3(0.8f, 0.5f, 0.75f), fur, 0.025f, null, "paw");
            // 꼬리 (뒤에서 위로 말림, 살랑살랑, 끝은 종족색)
            var tp = Geo.Node(r, "tail_pivot", new Vector3(0, Y0 + 0.6f, -2.65f));
            var path = Geo.Spline(new[] { Vector3.zero, new Vector3(0.1f, 0.3f, -0.75f), new Vector3(0.25f, 1.2f, -1.15f), new Vector3(0.3f, 2.1f, -1.2f), new Vector3(0.15f, 2.6f, -1.55f), new Vector3(-0.15f, 2.65f, -1.9f) }, 6);
            O(Geo.Tube("bd_cat_tail", path, k => 0.3f - k * 0.06f, 10, true), tp, Vector3.zero, Vector3.zero, fur, 0.025f, null, "tail");
            Pc(P(PrimitiveType.Sphere, tp, path[path.Length - 1], Vector3.one * 0.55f, Color.white, 0.02f, null, "tail_tip"));
            acts.Add(t => { if (tp != null) tp.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.2f + ph) * 14f); });
            Flag(r, OnSurf(prof, Y0, 140f, 1.5f, -0.1f), 2.6f, acts, ph, 0.85f);
        }

        // ---------- 6. 풍차 오두막 ----------
        static void Mill(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color wall = H(0xf6ecdc), wood = H(0xa8683e), sail = H(0xfff8ee), stone = H(0xd8c8b4);
            var tower = new[] { new Vector2(2.35f, 0f), new Vector2(2.25f, 1.5f), new Vector2(2.05f, 3.0f), new Vector2(0f, 3.0f) };
            O(Geo.Lathe("bd_mill_tower", tower, 36), r, new Vector3(0, Y0, 0), Vector3.zero, wall, 0.03f, null, "tower");
            Pc(O(Geo.Lathe("bd_mill_roof", new[] { new Vector2(2.55f, 0f), new Vector2(2.45f, 0.25f), new Vector2(1.6f, 1.15f), new Vector2(0.7f, 1.8f), new Vector2(0f, 2.05f) }, 36), r, new Vector3(0, Y0 + 2.95f, 0), Vector3.zero, Color.white, 0.03f, null, "roof"));
            // 돌 받침 띠
            O(Geo.Tube("bd_mill_stone", Geo.Circle(2.36f, 36), k => 0.22f, 6, false, 1f, 1f, true), r, new Vector3(0, Y0 + 0.15f, 0), new Vector3(90, 0, 0), stone, 0.02f, null, "stone");
            Door(r, new Vector3(0, Y0, 2.45f), 0f, 0.58f, 1.55f, wood);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * 55f;
                Window(r, OnSurf(tower, Y0, a, 1.5f, 0.02f), new Vector3(0, a, 0), 0.34f, wood, H(0xffe98a));
                // 꽃 상자
                float ar = a * Mathf.Deg2Rad;
                var box = P(PrimitiveType.Cube, r, OnSurf(tower, Y0, a, 0.98f, 0.18f), new Vector3(0.8f, 0.22f, 0.3f), wood, 0.015f, null, "flowerbox");
                box.transform.localRotation = Quaternion.Euler(0, a, 0);
                for (int f = -1; f <= 1; f++)
                {
                    Vector3 fp = box.transform.localPosition + box.transform.localRotation * new Vector3(f * 0.25f, 0.18f, 0f);
                    P(PrimitiveType.Sphere, r, fp, Vector3.one * 0.2f, f == 0 ? H(0xffd23c) : H(0xff7aa8), 0.01f, null, "flower");
                }
            }
            // 날개 (돌아감)
            var hub = Geo.Node(r, "mill_hub", new Vector3(0, Y0 + 3.5f, 2.8f));
            P(PrimitiveType.Cylinder, hub, new Vector3(0, 0, -0.45f), new Vector3(0.45f, 0.5f, 0.45f), wood, 0.02f, null, "axle").transform.localRotation = Quaternion.Euler(90, 0, 0);
            var rot = Geo.Node(hub, "blades", Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                var arm = Geo.Node(rot, "arm", Vector3.zero, new Vector3(0, 0, k * 90f + 45f));
                P(PrimitiveType.Cube, arm, new Vector3(0, 1.3f, 0.12f), new Vector3(0.16f, 2.6f, 0.1f), wood, 0.015f, null, "spar");
                P(PrimitiveType.Cube, arm, new Vector3(0.36f, 1.55f, 0.14f), new Vector3(0.62f, 1.9f, 0.05f), sail, 0.015f, null, "sail");
                Pc(P(PrimitiveType.Cube, arm, new Vector3(0.36f, 2.42f, 0.16f), new Vector3(0.64f, 0.2f, 0.06f), Color.white, 0.01f, null, "sail_tip"));
            }
            Pc(P(PrimitiveType.Sphere, hub, new Vector3(0, 0, 0.22f), Vector3.one * 0.42f, Color.white, 0.02f, null, "hub_cap"));
            acts.Add(t => { if (rot != null) rot.localRotation = Quaternion.Euler(0, 0, -(t + ph) * 40f); });
            Flag(r, new Vector3(0, Y0 + 4.95f, 0), 1.0f, acts, ph, 0.75f);
        }

        // ---------- 7. UFO 기지 (금 업적) ----------
        static void Ufo(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color silver = H(0xc8cee0), metal = H(0x8a90a5), glass = H(0x8af0ff), beam = H(0x7dff8a);
            float sy = Y0 + 1.55f;
            // 다리 3개
            for (int k = 0; k < 3; k++)
            {
                float a = (k * 120f + 180f) * Mathf.Deg2Rad;
                Vector3 top = new Vector3(Mathf.Sin(a) * 1.9f, sy + 0.3f, Mathf.Cos(a) * 1.9f), foot = new Vector3(Mathf.Sin(a) * 2.75f, Y0 + 0.05f, Mathf.Cos(a) * 2.75f);
                O(Geo.Tube("bd_ufo_leg", new[] { Vector3.zero, Vector3.forward * Vector3.Distance(top, foot) }, k2 => 0.12f, 6, true), r, top, Quaternion.LookRotation(foot - top).eulerAngles, metal, 0.015f, null, "leg");
                P(PrimitiveType.Cylinder, r, foot, new Vector3(0.6f, 0.06f, 0.6f), metal, 0.015f, null, "foot");
            }
            // 바닥 빛 (착륙 빛)
            P(PrimitiveType.Cylinder, r, new Vector3(0, Y0 + 0.03f, 0), new Vector3(2.6f, 0.03f, 2.6f), beam, 0f, beam * 0.6f, "beam_pad");
            // 접시
            var dish = new[] { new Vector2(0f, 0f), new Vector2(1.3f, 0.05f), new Vector2(2.9f, 0.5f), new Vector2(3.3f, 0.8f), new Vector2(3.15f, 1.02f), new Vector2(2.0f, 1.3f), new Vector2(0f, 1.38f) };
            O(Geo.Lathe("bd_ufo_dish", dish, 48), r, new Vector3(0, sy, 0), Vector3.zero, silver, 0.035f, null, "dish");
            P(PrimitiveType.Cylinder, r, new Vector3(0, sy + 0.02f, 0), new Vector3(1.4f, 0.04f, 1.4f), beam, 0f, beam * 0.8f, "under_light");
            Pc(O(Geo.Tube("bd_ufo_rim", Geo.Circle(3.3f, 48), k => 0.12f, 6, false, 1f, 1f, true), r, new Vector3(0, sy + 0.8f, 0), new Vector3(90, 0, 0), Color.white, 0.02f, null, "rim"));
            Pc(O(Geo.Lathe("bd_ufo_ring2", new[] { new Vector2(2.05f, 0f), new Vector2(2.05f, 0.18f), new Vector2(0f, 0.18f) }, 40), r, new Vector3(0, sy + 1.28f, 0), Vector3.zero, Color.white, 0.02f, null, "top_ring"));
            // 유리 돔 + 꼭대기 안테나
            O(Geo.Lathe("bd_ufo_glass", Geo.Dome(1.75f, 1.55f, 12), 40), r, new Vector3(0, sy + 1.42f, 0), Vector3.zero, glass, 0.025f, glass * 0.35f, "glass");
            P(PrimitiveType.Cylinder, r, new Vector3(0, sy + 3.15f, 0), new Vector3(0.07f, 0.25f, 0.07f), metal, 0.01f, null, "antenna");
            Pc(P(PrimitiveType.Sphere, r, new Vector3(0, sy + 3.45f, 0), Vector3.one * 0.32f, Color.white, 0.01f, null, "antenna_ball"));
            // 테두리 불빛 (돌아감)
            var ring = Geo.Node(r, "lights", new Vector3(0, sy + 0.8f, 0));
            Color[] lc = { H(0xfff38a), H(0xff7ac0), H(0x7dff8a), H(0x5ab8ff) };
            for (int k = 0; k < 12; k++)
            {
                float a = k * 30f * Mathf.Deg2Rad;
                Color c = lc[k % lc.Length];
                P(PrimitiveType.Sphere, ring, new Vector3(Mathf.Sin(a) * 3.0f, -0.12f, Mathf.Cos(a) * 3.0f), Vector3.one * 0.26f, c, 0.01f, c * 0.8f, "light");
            }
            acts.Add(t => { if (ring != null) ring.localRotation = Quaternion.Euler(0, (t + ph) * 50f, 0); });
            // 앞 경사로
            var ramp = P(PrimitiveType.Cube, r, new Vector3(0, Y0 + 0.85f, 2.35f), new Vector3(1.2f, 0.12f, 2.1f), metal, 0.02f, null, "ramp");
            ramp.transform.localRotation = Quaternion.Euler(38f, 0, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                var rail = P(PrimitiveType.Cube, r, new Vector3(s * 0.62f, Y0 + 0.95f, 2.35f), new Vector3(0.1f, 0.2f, 2.1f), Color.white, 0.01f, null, "pc_ramp_rail");
                rail.transform.localRotation = Quaternion.Euler(38f, 0, 0);
            }
            // 유리 안에 귀여운 외계 화분
            P(PrimitiveType.Sphere, r, new Vector3(0, sy + 1.8f, 0), new Vector3(0.7f, 0.6f, 0.7f), H(0x9ae86a), 0.015f, null, "plant");
            for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Sphere, r, new Vector3(s * 0.15f, sy + 1.88f, 0.31f), Vector3.one * 0.1f, H(0x2a2440), 0f, null, "plant_eye");
        }

        // ---------- 8. 꼬마 성 (전설 업적) ----------
        static void Castle(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r, 3.4f);
            Color stone = H(0xf6ecd8), stoneD = H(0xd8c8ae), gold = H(0xffc93c), wood = H(0x8a5636);
            float w = 4.0f, d = 3.4f, h = 2.3f;
            P(PrimitiveType.Cube, r, new Vector3(0, Y0 + h / 2f, 0), new Vector3(w, h, d), stone, 0.03f, null, "keep");
            // 성가퀴 (톱니)
            var bl = new Geo.BoxList();
            for (int i = 0; i < 6; i++)
            {
                float x = -w / 2f + 0.3f + i * (w - 0.6f) / 5f;
                bl.Add(new Vector3(x, 0, d / 2f - 0.2f), new Vector3(0.42f, 0.42f, 0.4f));
                bl.Add(new Vector3(x, 0, -d / 2f + 0.2f), new Vector3(0.42f, 0.42f, 0.4f));
            }
            for (int i = 1; i < 4; i++)
            {
                float z = -d / 2f + i * d / 4f;
                bl.Add(new Vector3(w / 2f - 0.2f, 0, z), new Vector3(0.4f, 0.42f, 0.42f));
                bl.Add(new Vector3(-w / 2f + 0.2f, 0, z), new Vector3(0.4f, 0.42f, 0.42f));
            }
            O(Geo.Boxes("bd_castle_crenel", bl), r, new Vector3(0, Y0 + h + 0.2f, 0), Vector3.zero, stoneD, 0.02f, null, "crenels");
            Pc(P(PrimitiveType.Cube, r, new Vector3(0, Y0 + h - 0.1f, 0), new Vector3(w + 0.1f, 0.18f, d + 0.1f), Color.white, 0.02f, null, "trim"));
            // 모서리 탑 4개: 종족색 고깔 지붕 + 금 꼭지
            var cone = new[] { new Vector2(0.95f, 0f), new Vector2(0.88f, 0.15f), new Vector2(0.5f, 0.8f), new Vector2(0.15f, 1.3f), new Vector2(0f, 1.45f) };
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * w / 2f, z = (i < 2 ? -1 : 1) * d / 2f, th = 2.9f;
                O(Geo.Lathe("bd_castle_tw", new[] { new Vector2(0.72f, 0f), new Vector2(0.72f, th), new Vector2(0f, th) }, 24), r, new Vector3(x, Y0, z), Vector3.zero, stone, 0.03f, null, "tower");
                Pc(O(Geo.Lathe("bd_castle_cone", cone, 24), r, new Vector3(x, Y0 + th - 0.05f, z), Vector3.zero, Color.white, 0.025f, null, "cone"));
                P(PrimitiveType.Sphere, r, new Vector3(x, Y0 + th + 1.45f, z), Vector3.one * 0.2f, gold, 0.01f, gold * 0.2f, "finial");
                Window(r, new Vector3(x, Y0 + 1.9f, z + 0.72f), Vector3.zero, 0.2f, stoneD, H(0xffe98a));
            }
            // 가운데 큰 탑
            float cth = 3.3f;
            O(Geo.Lathe("bd_castle_main", new[] { new Vector2(1.05f, 0f), new Vector2(1.05f, cth), new Vector2(0f, cth) }, 28), r, new Vector3(0, Y0 + 0.5f, -0.3f), Vector3.zero, stone, 0.03f, null, "main_tower");
            Pc(O(Geo.Lathe("bd_castle_mcone", new[] { new Vector2(1.35f, 0f), new Vector2(1.25f, 0.2f), new Vector2(0.7f, 1.1f), new Vector2(0.2f, 1.75f), new Vector2(0f, 1.9f) }, 28), r, new Vector3(0, Y0 + 0.5f + cth - 0.05f, -0.3f), Vector3.zero, Color.white, 0.03f, null, "main_cone"));
            Window(r, new Vector3(0, Y0 + 3.0f, 0.77f), Vector3.zero, 0.32f, gold, H(0xffe98a));
            // 성문 (금테 + 나무 문 + 쇠창살 느낌)
            Door(r, new Vector3(0, Y0, 1.72f), 0f, 0.62f, 1.55f, wood);
            O(Geo.Tube("bd_castle_gate", Geo.Arc(new Vector3(0, 0.95f, 0), 0.85f, -5f, 185f, 20), k => 0.09f, 6, true), r, new Vector3(0, Y0, 1.92f), Vector3.zero, gold, 0.01f, gold * 0.2f, "gate_trim");
            // 깃발 (가운데 탑 꼭대기)
            Flag(r, new Vector3(0, Y0 + 0.5f + cth + 1.85f, -0.3f), 0.95f, acts, ph, 0.8f);
        }
    }
}
