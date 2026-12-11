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
    public static partial class BaseBuild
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
                case "base_shell": Shell(root, pc, acts, ph); break;
                case "base_light": Lighthouse(root, pc, acts, ph); break;
                case "base_teapot": Teapot(root, pc, acts, ph); break;
                case "base_balloon": Balloon(root, pc, acts, ph); break;
                case "base_crystal": Crystal(root, pc, acts, ph); break;
                case "base_slot": Slot(root, pc, acts, ph); break;
                case "base_tree": Tree(root, pc, acts, ph); break;
                case "base_pumpkin": Pumpkin(root, pc, acts, ph); break;
                case "base_sub": Sub(root, pc, acts, ph); break;
                case "base_robot": Robot(root, pc, acts, ph); break;
                case "base_hive": Hive(root, pc, acts, ph); break;
                case "base_gift": Gift(root, pc, acts, ph); break;
                case "base_observ": Observ(root, pc, acts, ph); break;
                case "base_vault": Vault(root, pc, acts, ph); break;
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

        // 문: 종족 색 문틀(또는 frame 색) + 나무/색 문짝 + 손잡이. pos = 문 바닥 가운데, rotY = 바라보는 방향
        static Transform Door(Transform r, Vector3 pos, float rotY, float w, float h, Color leaf, bool pcFrame = true, Color? frame = null)
        {
            var d = Geo.Node(r, "door", pos, new Vector3(0, rotY, 0));
            var fr = O(Geo.Slab("bd_doorF" + w + h, Arch(w + 0.18f, h + 0.18f), 0.22f), d, Vector3.zero, Vector3.zero, frame ?? (pcFrame ? Color.white : H(0x8a5a3a)), 0.03f, null, "door_frame");
            if (pcFrame && frame == null) Pc(fr);
            O(Geo.Slab("bd_door" + w + h, Arch(w, h), 0.14f), d, new Vector3(0, 0.02f, 0.06f), Vector3.zero, leaf, 0.02f, null, "door_leaf");
            // 나무 판자 줄
            for (int k = -1; k <= 1; k += 2) P(PrimitiveType.Cube, d, new Vector3(k * w * 0.33f, h * 0.45f, 0.14f), new Vector3(0.04f, h * 0.8f, 0.02f), leaf * 0.75f, 0f, null, "door_plank");
            P(PrimitiveType.Sphere, d, new Vector3(w * 0.55f, h * 0.42f, 0.16f), Vector3.one * 0.16f, H(0xffd25a), 0.01f, null, "door_knob");
            return d;
        }

        // 둥근 창 (불 켜진 유리 + 테두리, cross = 십자 창살). pos/rot 은 창이 바라보는 쪽 기준
        static void Window(Transform r, Vector3 pos, Vector3 eul, float rad, Color rim, Color glass, bool cross = false)
        {
            var w = Geo.Node(r, "window", pos, eul);
            O(Geo.Tube("bd_winR" + rad, Geo.Circle(rad, 20), k => 0.07f + rad * 0.08f, 6, false, 1f, 1f, true), w, Vector3.zero, Vector3.zero, rim, 0.015f, null, "win_rim");
            O(Geo.Slab("bd_winG" + rad, Geo.Ellipse(rad, rad, 20), 0.06f), w, new Vector3(0, 0, -0.02f), Vector3.zero, glass, 0.01f, glass * 0.55f, "win_glass");
            if (cross)
            {
                P(PrimitiveType.Cube, w, new Vector3(0, 0, 0.03f), new Vector3(rad * 2f, 0.07f, 0.04f), rim, 0f, null, "win_bar");
                P(PrimitiveType.Cube, w, new Vector3(0, 0, 0.03f), new Vector3(0.07f, rad * 2f, 0.04f), rim, 0f, null, "win_bar");
            }
            else O(Geo.Slab("bd_winH" + rad, Geo.Ellipse(rad * 0.22f, rad * 0.32f, 10), 0.03f), w, new Vector3(-rad * 0.35f, rad * 0.3f, 0.03f), Vector3.zero, Color.white, 0f, Color.white * 0.5f, "win_shine");
        }

        // 산소통: 기본 돔처럼 뒤에 두 개 (+ 옆에 하나). 호스가 몸통으로 들어감
        //  back = 뒤 통 z(음수), wallZ = 호스가 들어가는 몸통 뒷면 z, hoseY = 들어가는 높이, sideX = 옆 통 x (0 이면 없음)
        static void Tanks(Transform r, float back, float wallZ, float hoseY, float sideX = 0f, float sideWall = 0f)
        {
            Color body = H(0xdcecff), label = H(0x5b8fd8), hose = H(0x9aa0b0), valve = H(0x8a8f9c);
            var tank = new[] { new Vector2(0f, 0f), new Vector2(0.38f, 0f), new Vector2(0.42f, 0.2f), new Vector2(0.42f, 1.15f), new Vector2(0.3f, 1.4f), new Vector2(0f, 1.45f) };
            System.Action<Vector3, Vector3, Vector3> one = (at, wall, face) =>
            {
                O(Geo.Lathe("bd_tank", tank, 16), r, at, Vector3.zero, body, 0.02f, null, "o2_tank");
                P(PrimitiveType.Cylinder, r, at + Vector3.up * 1.52f, new Vector3(0.22f, 0.1f, 0.22f), valve, 0.01f, null, "o2_valve");
                var lb = P(PrimitiveType.Cube, r, at + Vector3.up * 0.75f + face * 0.42f, new Vector3(0.5f, 0.3f, 0.04f), label, 0f, null, "o2_label");
                lb.transform.localRotation = Quaternion.LookRotation(face);
                Vector3 a = at + Vector3.up * 1.6f, b = wall;
                var path = Geo.Spline(new[] { a, a + Vector3.up * 0.45f, (a + b) * 0.5f + Vector3.up * 0.6f, b }, 5);
                O(Geo.Tube("bd_hose" + at.x.ToString("0.0") + at.z.ToString("0.0") + wall.y.ToString("0.0"), path, k => 0.09f, 6, true), r, Vector3.zero, Vector3.zero, hose, 0.01f, null, "o2_hose");
            };
            for (int s = -1; s <= 1; s += 2) one(new Vector3(s * 0.5f, Y0, back), new Vector3(s * 0.2f, Y0 + hoseY, wallZ), Vector3.back);
            if (sideX != 0f) one(new Vector3(sideX, Y0, 0.4f), new Vector3(sideWall, Y0 + hoseY, 0.4f), new Vector3(Mathf.Sign(sideX), 0, 0));
        }

        // 투명 유리 (UFO 돔): 파티클 셰이더 반투명 + 정점색 알파
        static Material glassMat;
        static Material GlassMat()
        {
            if (glassMat != null) return glassMat;
            var sh = Resources.Load<Shader>("DopaminFx");
            if (sh == null) sh = Shader.Find("Dopamin/Fx");
            glassMat = new Material(sh);
            glassMat.SetFloat("_SrcBlend", 5f);
            glassMat.SetFloat("_DstBlend", 10f);
            glassMat.SetFloat("_Boost", 1f);
            glassMat.renderQueue = 3000;
            return glassMat;
        }
        static GameObject Glass(Transform p, Mesh m, Vector3 pos, Color tint)
        {
            var cols = new Color[m.vertexCount];
            for (int i = 0; i < cols.Length; i++) cols[i] = tint;
            m.colors = cols;
            var g = new GameObject("glass_dome");
            g.transform.SetParent(p, false);
            g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var rd = g.AddComponent<MeshRenderer>();
            rd.sharedMaterial = GlassMat();
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        // 깃대 + 흔들리는 종족색 깃발 (흰 줄)
        static void Flag(Transform r, Vector3 basePos, float pole, List<System.Action<float>> acts, float ph, float size = 1f)
        {
            P(PrimitiveType.Cylinder, r, basePos + Vector3.up * pole * 0.5f, new Vector3(0.14f, pole * 0.5f, 0.14f), H(0xa8adb8), 0.02f, null, "flag_pole");
            P(PrimitiveType.Sphere, r, basePos + Vector3.up * (pole + 0.1f), Vector3.one * 0.32f, H(0x9aa0b0), 0.02f, null, "flag_ball");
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
                Window(r, OnSurf(stem, Y0, a, 1.45f, 0.02f), new Vector3(0, a, 0), 0.4f, H(0x5a4a6a), H(0xffe98a), true);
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
            Tanks(r, -2.45f, -1.95f, 1.6f, -2.45f, -1.95f);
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
            Pc(O(Geo.Lathe("bd_igloo_band2", new[] { new Vector2(3.05f, 0f), new Vector2(3.08f, 0.1f), new Vector2(3.0f, 0.75f), new Vector2(2.92f, 0.82f), new Vector2(0f, 0.82f) }, 44), r, new Vector3(0, Y0, 0), Vector3.zero, Color.white, 0.03f, null, "band"));
            Pc(P(PrimitiveType.Sphere, r, new Vector3(0, Y0 + 2.85f, 0), Vector3.one * 0.7f, Color.white, 0.03f, null, "pompom"));
            // 입구 터널
            var tunnel = new[] { new Vector2(1.25f, 0f), new Vector2(1.25f, 0.5f), new Vector2(1.1f, 1.2f), new Vector2(0.75f, 1.6f), new Vector2(0f, 1.75f) };
            var tg = O(Geo.Lathe("bd_igloo_tun", tunnel, 28), r, new Vector3(0, Y0 - 0.1f, 2.4f), Vector3.zero, Color.white, 0.03f, null, "pc_tunnel", new Vector3(1f, 1f, 1.1f));
            O(Geo.Slab("bd_igloo_hole", Arch(0.72f, 1.45f), 0.1f), r, new Vector3(0, Y0 - 0.05f, 3.84f), Vector3.zero, H(0x2a2040), 0.01f, null, "entrance");
            Pc(O(Geo.Tube("bd_igloo_arch", Geo.Arc(new Vector3(0, 0.73f, 0), 0.9f, -8f, 188f, 22), k => 0.16f, 6, true), r, new Vector3(0, Y0 - 0.05f, 3.8f), Vector3.zero, Color.white, 0.02f, null, "arch"));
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
            Tanks(r, -3.15f, -2.6f, 1.2f, -3.2f, -2.6f);
            Flag(r, new Vector3(-0.55f, Y0 + 2.55f, -0.3f), 1.4f, acts, ph, 0.85f);
        }

        // ---------- 3. 케이크 기지 ----------
        static void Cake(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color sponge = H(0xffe9a8), jam = H(0xd8506a), cream = H(0xfffaf2), choco = H(0x5a3a2a);
            float[] rad = { 2.95f, 2.15f, 1.4f }, hgt = { 1.5f, 1.25f, 1.1f };
            float y = Y0;
            for (int i = 0; i < 3; i++)
            {
                float R = rad[i], h = hgt[i];
                O(Geo.Lathe("bd_cake_t" + i, new[] { new Vector2(R - 0.05f, 0f), new Vector2(R, 0.1f), new Vector2(R, h - 0.1f), new Vector2(R - 0.05f, h), new Vector2(0f, h) }, 40), r, new Vector3(0, y, 0), Vector3.zero, sponge, 0.03f, null, "sponge");
                P(PrimitiveType.Cylinder, r, new Vector3(0, y + h * 0.3f, 0), new Vector3(R * 2f + 0.06f, 0.1f, R * 2f + 0.06f), jam, 0.01f, null, "jam");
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
            Door(r, new Vector3(0, Y0, 2.92f), 0f, 0.62f, 1.25f, choco, false, choco * 0.7f);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * 24f, ar = a * Mathf.Deg2Rad;
                Window(r, new Vector3(Mathf.Sin(ar) * 2.17f, Y0 + 1.62f + 0.62f, Mathf.Cos(ar) * 2.17f), new Vector3(0, a, 0), 0.32f, choco, H(0xfff08a));
            }
            Tanks(r, -3.25f, -2.9f, 0.9f, -3.3f, -2.95f);
            // 꼭대기 양옆 깃발 두 개 (그림처럼)
            Flag(r, new Vector3(-1.0f, y, -0.2f), 1.5f, acts, ph, 0.7f);
            Flag(r, new Vector3(1.0f, y, -0.2f), 1.5f, acts, ph + 1.3f, 0.7f);
        }

        // ---------- 4. 로켓 기지 ----------
        static void Rocket(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color white = H(0xf2f0fa), metal = H(0x8a90a5), dark = H(0x3a3e4a);
            P(PrimitiveType.Cylinder, r, new Vector3(0, Y0 + 0.08f, 0), new Vector3(5.0f, 0.08f, 5.0f), dark, 0.02f, null, "pad");
            for (int k = 0; k < 10; k++)
            {
                float a = (k * 36f + 18f) * Mathf.Deg2Rad;
                var st = P(PrimitiveType.Cube, r, new Vector3(Mathf.Sin(a) * 2.2f, Y0 + 0.17f, Mathf.Cos(a) * 2.2f), new Vector3(0.5f, 0.04f, 0.2f), H(0xffd23c), 0.01f, null, "hazard");
                st.transform.localRotation = Quaternion.Euler(0, k * 36f + 18f + 90f, 0);
            }
            // 달걀 모양 몸통 + 종족색 코 + 가운데 띠
            float by = Y0 + 0.2f;
            var body = new[] { new Vector2(1.5f, 0f), new Vector2(1.85f, 0.55f), new Vector2(2.0f, 1.6f), new Vector2(1.9f, 2.75f), new Vector2(1.6f, 3.5f), new Vector2(0f, 3.5f) };
            O(Geo.Lathe("bd_rk2_body", body, 40), r, new Vector3(0, by, 0), Vector3.zero, white, 0.035f, null, "body");
            var nose = new[] { new Vector2(1.63f, 0f), new Vector2(1.4f, 0.55f), new Vector2(0.95f, 1.05f), new Vector2(0.42f, 1.35f), new Vector2(0f, 1.42f) };
            Pc(O(Geo.Lathe("bd_rk2_nose", nose, 40), r, new Vector3(0, by + 3.45f, 0), Vector3.zero, Color.white, 0.035f, null, "nose"));
            Pc(O(Geo.Lathe("bd_rk2_band", new[] { new Vector2(2.08f, 0f), new Vector2(2.12f, 0.15f), new Vector2(2.06f, 0.4f), new Vector2(0f, 0.4f) }, 40), r, new Vector3(0, by + 1.75f, 0), Vector3.zero, Color.white, 0.02f, null, "band"));
            // 동글동글한 날개 4개 (앞 문 자리 비움)
            float[] fa = { 55f, 125f, 235f, 305f };
            foreach (float a in fa)
            {
                float ar = a * Mathf.Deg2Rad;
                var f = P(PrimitiveType.Sphere, r, new Vector3(Mathf.Sin(ar) * 1.85f, by + 0.75f, Mathf.Cos(ar) * 1.85f), new Vector3(0.75f, 1.8f, 1.1f), Color.white, 0.03f, null, "pc_fin");
                f.transform.localRotation = Quaternion.Euler(0, a + 90f, -12f);
            }
            // 창 (앞 큰 창 + 양옆)
            Window(r, OnSurf(body, by, 0f, 2.7f, 0.02f), Normal(body, 0f, 2.7f).eulerAngles, 0.5f, metal, H(0x45e8e0));
            for (int s = -1; s <= 1; s += 2) Window(r, OnSurf(body, by, s * 90f, 2.7f, 0.02f), Normal(body, s * 90f, 2.7f).eulerAngles, 0.38f, metal, H(0x45e8e0));
            Door(r, new Vector3(0, by + 0.05f, 1.95f), 0f, 0.5f, 1.2f, H(0x3a3044));
            // 꼭대기 안테나 불빛 (깜빡)
            P(PrimitiveType.Cylinder, r, new Vector3(0, by + 5.0f, 0), new Vector3(0.08f, 0.18f, 0.08f), metal, 0.01f, null, "antenna");
            var lamp = P(PrimitiveType.Sphere, r, new Vector3(0, by + 5.25f, 0), Vector3.one * 0.24f, H(0xff4d5a), 0.01f, H(0xff2a3a), "lamp").transform;
            acts.Add(t => { if (lamp != null) lamp.localScale = Vector3.one * (Mathf.Repeat(t + ph, 1.2f) < 0.6f ? 0.28f : 0.14f); });
            Tanks(r, -2.75f, -1.95f, 1.2f, -2.5f, -1.95f);
            Flag(r, new Vector3(-2.75f, Y0, 1.2f), 3.2f, acts, ph, 0.75f);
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
            Tanks(r, -2.95f, -2.4f, 1.3f, -3.0f, -2.5f);
            Flag(r, new Vector3(0, Y0 + 3.5f, 0.1f), 1.3f, acts, ph, 0.8f);
        }

        // ---------- 6. 풍차 오두막 ----------
        static void Mill(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color wall = H(0xf6ecdc), wood = H(0xa8683e), sail = H(0xfff8ee), stone = H(0xd8c8b4);
            var tower = new[] { new Vector2(2.35f, 0f), new Vector2(2.25f, 1.5f), new Vector2(2.05f, 3.0f), new Vector2(0f, 3.0f) };
            O(Geo.Lathe("bd_mill_tower", tower, 36), r, new Vector3(0, Y0, 0), Vector3.zero, wall, 0.03f, null, "tower");
            Pc(O(Geo.Lathe("bd_mill_roof", new[] { new Vector2(2.6f, 0f), new Vector2(2.5f, 0.22f), new Vector2(1.5f, 1.15f), new Vector2(0.55f, 2.0f), new Vector2(0f, 2.4f) }, 36), r, new Vector3(0, Y0 + 2.95f, 0), Vector3.zero, Color.white, 0.03f, null, "roof"));
            // 돌 받침 띠
            O(Geo.Tube("bd_mill_stone", Geo.Circle(2.36f, 36), k => 0.22f, 6, false, 1f, 1f, true), r, new Vector3(0, Y0 + 0.15f, 0), new Vector3(90, 0, 0), stone, 0.02f, null, "stone");
            Door(r, new Vector3(0, Y0, 2.45f), 0f, 0.58f, 1.55f, wood);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s * 55f;
                Window(r, OnSurf(tower, Y0, a, 1.5f, 0.02f), new Vector3(0, a, 0), 0.36f, wood, H(0xffe98a), true);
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
                P(PrimitiveType.Cube, arm, new Vector3(0.38f, 1.55f, 0.14f), new Vector3(0.62f, 1.85f, 0.05f), sail, 0.015f, null, "sail");
                P(PrimitiveType.Cube, arm, new Vector3(0.72f, 1.55f, 0.16f), new Vector3(0.09f, 1.95f, 0.08f), wood, 0.01f, null, "sail_frame");
                for (int b = 0; b < 4; b++) P(PrimitiveType.Cube, arm, new Vector3(0.38f, 0.75f + b * 0.55f, 0.17f), new Vector3(0.7f, 0.07f, 0.06f), wood, 0f, null, "sail_slat");
                Pc(P(PrimitiveType.Cube, arm, new Vector3(0.38f, 2.55f, 0.16f), new Vector3(0.8f, 0.3f, 0.1f), Color.white, 0.01f, null, "sail_tip"));
            }
            Pc(P(PrimitiveType.Sphere, hub, new Vector3(0, 0, 0.22f), Vector3.one * 0.42f, Color.white, 0.02f, null, "hub_cap"));
            acts.Add(t => { if (rot != null) rot.localRotation = Quaternion.Euler(0, 0, -(t + ph) * 40f); });
            Tanks(r, -2.75f, -2.2f, 1.1f, -2.75f, -2.25f);
            Flag(r, new Vector3(0, Y0 + 5.3f, 0), 0.9f, acts, ph, 0.7f);
        }

        // ---------- 7. UFO 기지 (금 업적) ----------
        static void Ufo(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color silver = H(0xcdd2e2), metal = H(0x9aa0b5), beam = H(0x7dff8a), green = H(0x8ee070);
            // 바닥 초록 착륙 고리
            O(Geo.Tube("bd_ufo2_ring", Geo.Circle(2.3f, 40), k => 0.09f, 6, false, 1f, 1f, true), r, new Vector3(0, Y0 + 0.05f, 0), new Vector3(90, 0, 0), beam, 0f, beam * 0.7f, "landing_ring");
            float sy = Y0 + 0.75f;
            // 짧고 동그란 다리 4개
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                var leg = P(PrimitiveType.Capsule, r, new Vector3(Mathf.Sin(a) * 1.55f, Y0 + 0.5f, Mathf.Cos(a) * 1.55f), new Vector3(0.6f, 0.5f, 0.6f), silver, 0.03f, null, "leg");
                leg.transform.localRotation = Quaternion.Euler(0, k * 90f + 45f, 0) * Quaternion.Euler(-14f, 0, 0);
            }
            // 둥근 은색 몸통 (그릇 모양)
            var dish = new[] { new Vector2(0f, 0f), new Vector2(1.0f, 0.05f), new Vector2(1.9f, 0.35f), new Vector2(2.5f, 0.9f), new Vector2(2.72f, 1.45f), new Vector2(2.6f, 1.85f), new Vector2(2.0f, 2.1f), new Vector2(0f, 2.15f) };
            O(Geo.Lathe("bd_ufo2_body", dish, 48), r, new Vector3(0, sy, 0), Vector3.zero, silver, 0.035f, null, "body");
            // 종족색 두꺼운 띠 + 띠 위 불빛 (돌아감)
            float ry = sy + 1.4f;
            Pc(O(Geo.Tube("bd_ufo2_band", Geo.Circle(2.78f, 48), k => 0.3f, 10, false, 1f, 1f, true), r, new Vector3(0, ry, 0), new Vector3(90, 0, 0), Color.white, 0.025f, null, "band"));
            var ring = Geo.Node(r, "lights", new Vector3(0, ry, 0));
            Color[] lc = { H(0xfff38a), H(0x7af0ff) };
            for (int k = 0; k < 16; k++)
            {
                float a = k * 22.5f * Mathf.Deg2Rad;
                Color c = lc[k % 2];
                P(PrimitiveType.Sphere, ring, new Vector3(Mathf.Sin(a) * 3.07f, 0f, Mathf.Cos(a) * 3.07f), Vector3.one * 0.2f, c, 0.01f, c * 0.8f, "light");
            }
            acts.Add(t => { if (ring != null) ring.localRotation = Quaternion.Euler(0, (t + ph) * 40f, 0); });
            // 유리 돔 (투명) 안에 손 흔드는 새싹 외계인
            float gy = sy + 2.05f;
            O(Geo.Lathe("bd_ufo2_rim", new[] { new Vector2(1.85f, 0f), new Vector2(1.88f, 0.12f), new Vector2(1.6f, 0.22f), new Vector2(0f, 0.22f) }, 40), r, new Vector3(0, gy - 0.1f, 0), Vector3.zero, metal, 0.02f, null, "dome_rim");
            var alien = Geo.Node(r, "alien", new Vector3(0, gy + 0.1f, 0.2f));
            P(PrimitiveType.Sphere, alien, new Vector3(0, 0.55f, 0), new Vector3(0.95f, 1.1f, 0.9f), green, 0.02f, null, "alien_body");
            for (int s = -1; s <= 1; s += 2)
            {
                P(PrimitiveType.Sphere, alien, new Vector3(s * 0.17f, 0.72f, 0.42f), new Vector3(0.12f, 0.15f, 0.08f), H(0x2a2440), 0f, null, "alien_eye");
                var leaf = O(Geo.Slab("bd_ufo2_leaf", Geo.Leaf(0.42f, 0.55f, 14), 0.06f), alien, new Vector3(s * 0.05f, 1.05f, 0), new Vector3(0, 0, -s * 50f), H(0x5ac850), 0.01f, null, "alien_leaf");
            }
            O(Geo.Tube("bd_ufo2_smile", Geo.Arc(new Vector3(0, 0.62f, 0.45f), 0.12f, 200f, 340f, 8), k => 0.025f, 4, true), alien, Vector3.zero, Vector3.zero, H(0x2a2440), 0f, null, "alien_smile");
            var arm = Geo.Node(alien, "alien_arm", new Vector3(-0.42f, 0.5f, 0.1f));
            P(PrimitiveType.Capsule, arm, new Vector3(0, 0.22f, 0), new Vector3(0.18f, 0.22f, 0.18f), green, 0.01f, null, "arm");
            acts.Add(t => { if (arm != null) arm.localRotation = Quaternion.Euler(0, 0, 30f + Mathf.Sin((t + ph) * 6f) * 25f); });
            var gm = Geo.Lathe("bd_ufo2_glass" + (glassN++), Geo.Dome(1.75f, 1.6f, 12), 36);
            Glass(r, gm, new Vector3(0, gy, 0), new Color(0.55f, 0.95f, 1f, 0.35f));
            // 안테나 공 + 깃발
            P(PrimitiveType.Cylinder, r, new Vector3(0, gy + 1.75f, 0), new Vector3(0.07f, 0.2f, 0.07f), metal, 0.01f, null, "antenna");
            Pc(P(PrimitiveType.Sphere, r, new Vector3(0, gy + 2.0f, 0), Vector3.one * 0.36f, Color.white, 0.01f, null, "antenna_ball"));
            Flag(r, new Vector3(0.6f, gy + 1.3f, -0.4f), 1.1f, acts, ph, 0.7f);
            // 앞 경사로 (종족색 난간)
            var ramp = Geo.Node(r, "ramp", new Vector3(0, Y0 + 0.75f, 2.35f), new Vector3(30f, 0, 0));
            P(PrimitiveType.Cube, ramp, Vector3.zero, new Vector3(1.1f, 0.1f, 1.9f), metal, 0.02f, null, "ramp_plate");
            for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Cube, ramp, new Vector3(s * 0.6f, 0.25f, 0), new Vector3(0.1f, 0.1f, 1.9f), Color.white, 0.01f, null, "pc_ramp_rail");
            P(PrimitiveType.Cube, r, new Vector3(0, sy + 0.65f, 2.2f), new Vector3(1.0f, 0.8f, 0.3f), H(0x3a3044), 0.01f, null, "hatch");
            Tanks(r, -2.85f, -2.3f, 1.6f);
        }
        static int glassN;
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // ---------- 8. 꼬마 성 (전설 업적) ----------
        static void Castle(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r, 3.4f);
            Color stone = H(0xf6ead0), stoneD = H(0xdcc8a4), gold = H(0xffc93c), wood = H(0x8a5636), glow = H(0xffe98a);
            // 둥근 성벽 + 성가퀴 + 종족색 띠
            float wr = 2.35f, wh = 1.9f;
            O(Geo.Lathe("bd_cs2_wall", new[] { new Vector2(wr, 0f), new Vector2(wr, wh), new Vector2(0f, wh) }, 40), r, new Vector3(0, Y0, 0), Vector3.zero, stone, 0.03f, null, "wall");
            var bl = new Geo.BoxList();
            for (int i = 0; i < 18; i++) { float a = i * 20f; bl.Add(new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * (wr - 0.15f), 0, Mathf.Cos(a * Mathf.Deg2Rad) * (wr - 0.15f)), new Vector3(0.45f, 0.42f, 0.35f), a); }
            O(Geo.Boxes("bd_cs2_cren", bl), r, new Vector3(0, Y0 + wh + 0.2f, 0), Vector3.zero, stone, 0.02f, null, "crenels");
            Pc(O(Geo.Tube("bd_cs2_band", Geo.Circle(wr + 0.03f, 40), k => 0.1f, 6, false, 1f, 1f, true), r, new Vector3(0, Y0 + wh - 0.25f, 0), new Vector3(90, 0, 0), Color.white, 0.015f, null, "band"));
            O(Geo.Tube("bd_cs2_gold", Geo.Circle(wr + 0.03f, 40), k => 0.07f, 6, false, 1f, 1f, true), r, new Vector3(0, Y0 + 0.25f, 0), new Vector3(90, 0, 0), gold, 0.01f, gold * 0.15f, "gold_band");
            // 탑: 종족색 고깔 + 금 꼭지 + 띠
            System.Action<Vector3, float, float, float> Tower = (at, rad, th, coneH) =>
            {
                O(Geo.Lathe("bd_cs2_tw" + rad + th, new[] { new Vector2(rad, 0f), new Vector2(rad, th), new Vector2(0f, th) }, 24), r, at, Vector3.zero, stone, 0.03f, null, "tower");
                Pc(O(Geo.Tube("bd_cs2_twb" + rad, Geo.Circle(rad + 0.03f, 24), k => 0.08f, 6, false, 1f, 1f, true), r, at + Vector3.up * 0.4f, new Vector3(90, 0, 0), Color.white, 0.01f, null, "tower_band"));
                Pc(O(Geo.Tube("bd_cs2_twb" + rad, Geo.Circle(rad + 0.03f, 24), k => 0.08f, 6, false, 1f, 1f, true), r, at + Vector3.up * (th - 0.35f), new Vector3(90, 0, 0), Color.white, 0.01f, null, "tower_band"));
                var cone = new[] { new Vector2(rad + 0.25f, 0f), new Vector2(rad + 0.15f, 0.15f), new Vector2(rad * 0.6f, coneH * 0.55f), new Vector2(0.18f, coneH * 0.9f), new Vector2(0f, coneH) };
                Pc(O(Geo.Lathe("bd_cs2_cone" + rad + coneH, cone, 24), r, at + Vector3.up * (th - 0.05f), Vector3.zero, Color.white, 0.025f, null, "cone"));
                O(Geo.Lathe("bd_cs2_tip", new[] { new Vector2(0.17f, 0f), new Vector2(0.1f, 0.25f), new Vector2(0f, 0.42f) }, 12), r, at + Vector3.up * (th + coneH - 0.15f), Vector3.zero, gold, 0.01f, gold * 0.25f, "gold_tip");
            };
            float[] ta = { 55f, -55f, 140f, -140f };
            foreach (float a in ta)
            {
                float ar = a * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Sin(ar) * 2.25f, Y0, Mathf.Cos(ar) * 2.25f);
                Tower(at, 0.68f, 2.55f, 1.3f);
                Window(r, at + new Vector3(Mathf.Sin(ar) * 0.69f, 1.55f, Mathf.Cos(ar) * 0.69f), new Vector3(0, a, 0), 0.2f, stoneD, glow);
            }
            Tower(new Vector3(0, Y0, -0.3f), 1.0f, 3.5f, 1.75f);
            Window(r, new Vector3(0, Y0 + 2.8f, 0.71f), Vector3.zero, 0.3f, gold, glow);
            // 금테 성문
            Door(r, new Vector3(0, Y0, wr - 0.02f), 0f, 0.62f, 1.45f, wood, false, gold);
            Tanks(r, -3.0f, -2.3f, 1.0f, -3.05f, -2.3f);
            Flag(r, new Vector3(0, Y0 + 3.45f + 1.65f, -0.3f), 0.9f, acts, ph, 0.75f);
        }

        // ---------- 9. 소라 껍데기 집 ----------
        static void Shell(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color peach = H(0xffdcc0), pearl = H(0xfbe4f0), metal = H(0x8a8f9c);
            // 층층이 부푼 나선 껍데기
            var prof = new[] { new Vector2(2.55f, 0f), new Vector2(2.85f, 0.7f), new Vector2(2.75f, 1.55f), new Vector2(2.25f, 2.15f), new Vector2(2.05f, 2.3f), new Vector2(1.95f, 2.65f), new Vector2(1.5f, 3.15f), new Vector2(1.35f, 3.3f), new Vector2(1.25f, 3.6f), new Vector2(0.85f, 3.95f), new Vector2(0.72f, 4.1f), new Vector2(0.55f, 4.35f), new Vector2(0.2f, 4.7f), new Vector2(0f, 4.75f) };
            O(Geo.Lathe("bd_sh2_body", prof, 40), r, new Vector3(0, Y0, 0), Vector3.zero, peach, 0.035f, null, "body");
            // 종족색 사선 줄무늬
            for (int k = 0; k < 8; k++)
            {
                var sp = new List<Vector3>();
                for (int i = 0; i <= 24; i++)
                {
                    float t = i / 24f, y = 0.15f + t * 4.4f, a = k * 45f + t * 140f;
                    sp.Add(OnSurf(prof, Y0, a, y, 0.015f));
                }
                Pc(O(Geo.Tube("bd_sh2_stripe" + k, sp.ToArray(), kk => 0.2f * (1f - kk * 0.6f), 6, true), r, Vector3.zero, Vector3.zero, Color.white, 0.01f, null, "stripe"));
            }
            // 진주빛 말굽 아치 + 나무 문
            float dz = RAt(prof, 0.9f);
            var arch = new List<Vector3> { new Vector3(0.95f, 0f, 0) };
            for (int i = 0; i <= 14; i++) { float a = Mathf.PI * i / 14f; arch.Add(new Vector3(Mathf.Cos(a) * 0.95f, 1.2f + Mathf.Sin(a) * 0.95f, 0)); }
            arch.Add(new Vector3(-0.95f, 0f, 0));
            O(Geo.Tube("bd_sh2_arch", arch.ToArray(), k => 0.26f, 10, true), r, new Vector3(0, Y0, dz + 0.05f), Vector3.zero, pearl, 0.025f, null, "pearl_arch");
            Door(r, new Vector3(0, Y0, dz - 0.05f), 0f, 0.66f, 1.95f, H(0xb8784a), false, H(0xf0c8d8));
            // 동그란 창 (노란 불빛)
            Window(r, OnSurf(prof, Y0, 55f, 1.5f, 0.02f), Normal(prof, 55f, 1.5f).eulerAngles, 0.36f, metal, H(0xfff08a));
            Window(r, OnSurf(prof, Y0, -20f, 3.2f, 0.02f), Normal(prof, -20f, 3.2f).eulerAngles, 0.28f, metal, H(0xfff08a));
            Window(r, OnSurf(prof, Y0, -75f, 1.6f, 0.02f), Normal(prof, -75f, 1.6f).eulerAngles, 0.32f, metal, H(0xfff08a));
            // 불가사리 + 조약돌
            O(Geo.Slab("bd_shell_star", Geo.StarPts(5, 0.5f, 0.22f), 0.14f), r, new Vector3(1.9f, Y0 + 0.08f, 2.25f), new Vector3(90, 0, 20), H(0xff8a6a), 0.015f, null, "starfish");
            O(Geo.Slab("bd_shell_star", Geo.StarPts(5, 0.5f, 0.22f), 0.14f), r, new Vector3(-2.3f, Y0 + 0.08f, 1.6f), new Vector3(90, 0, -30), H(0xff8a6a), 0.015f, null, "starfish", Vector3.one * 0.7f);
            P(PrimitiveType.Sphere, r, new Vector3(-1.5f, Y0 + 0.05f, 2.55f), new Vector3(0.55f, 0.32f, 0.45f), H(0xc8c0d8), 0.015f, null, "pebble");
            P(PrimitiveType.Sphere, r, new Vector3(1.2f, Y0 + 0.05f, 2.75f), new Vector3(0.4f, 0.25f, 0.35f), H(0xb8a8a0), 0.015f, null, "pebble");
            Tanks(r, -3.1f, -2.6f, 1.1f, -3.15f, -2.65f);
            Flag(r, new Vector3(0, Y0 + 4.65f, 0), 1.1f, acts, ph, 0.8f);
        }

        // ---------- 10. 등대 ----------
        static void Lighthouse(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color white = H(0xf2f0fa), rail = H(0x4a4060), glow = H(0xfff08a), cream = H(0xfff2d8);
            var prof = new[] { new Vector2(1.75f, 0f), new Vector2(1.15f, 3.4f) };
            float[] cuts = { 0f, 0.65f, 1.3f, 1.95f, 2.6f, 3.4f };
            for (int i = 0; i < cuts.Length - 1; i++)
            {
                float y0 = cuts[i], y1 = cuts[i + 1], r0 = RAt(prof, y0), r1 = RAt(prof, y1);
                O(Geo.Lathe("bd_lh2_seg" + i, new[] { new Vector2(r0, 0f), new Vector2(r1, y1 - y0), new Vector2(0f, y1 - y0) }, 32), r, new Vector3(0, Y0 + y0, 0), Vector3.zero, i % 2 == 0 ? white : Color.white, 0.03f, null, i % 2 == 0 ? "stripe_w" : "pc_stripe");
            }
            float ty = Y0 + 3.4f;
            // 발코니 (종족색) + 난간
            Pc(O(Geo.Lathe("bd_lh2_balc", new[] { new Vector2(1.45f, 0f), new Vector2(1.5f, 0.12f), new Vector2(1.45f, 0.24f), new Vector2(0f, 0.24f) }, 32), r, new Vector3(0, ty - 0.05f, 0), Vector3.zero, Color.white, 0.02f, null, "balcony"));
            O(Geo.Tube("bd_lh2_rail", Geo.Circle(1.35f, 32), k => 0.06f, 5, false, 1f, 1f, true), r, new Vector3(0, ty + 0.65f, 0), new Vector3(90, 0, 0), rail, 0.01f, null, "rail");
            for (int k = 0; k < 14; k++) { float a = k * (360f / 14f) * Mathf.Deg2Rad; P(PrimitiveType.Cylinder, r, new Vector3(Mathf.Sin(a) * 1.35f, ty + 0.42f, Mathf.Cos(a) * 1.35f), new Vector3(0.06f, 0.24f, 0.06f), rail, 0f, null, "rail_post"); }
            // 등불 방: 빛나는 유리 + 창살 + 종족색 테
            P(PrimitiveType.Cylinder, r, new Vector3(0, ty + 0.65f, 0), new Vector3(1.5f, 0.45f, 1.5f), glow, 0.01f, glow * 0.75f, "lantern_glass");
            for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; P(PrimitiveType.Cylinder, r, new Vector3(Mathf.Sin(a) * 0.76f, ty + 0.65f, Mathf.Cos(a) * 0.76f), new Vector3(0.08f, 0.45f, 0.08f), rail, 0f, null, "mullion"); }
            Pc(O(Geo.Lathe("bd_lh2_lrim", new[] { new Vector2(1.0f, 0f), new Vector2(1.0f, 0.2f), new Vector2(0f, 0.2f) }, 28), r, new Vector3(0, ty + 1.1f, 0), Vector3.zero, Color.white, 0.02f, null, "lantern_rim"));
            Pc(O(Geo.Lathe("bd_lh2_cap", Geo.Dome(0.95f, 0.8f, 8), 28), r, new Vector3(0, ty + 1.3f, 0), Vector3.zero, Color.white, 0.025f, null, "cap"));
            P(PrimitiveType.Sphere, r, new Vector3(0, ty + 2.15f, 0), Vector3.one * 0.26f, H(0xffc93c), 0.01f, H(0x5a4010), "tip");
            var glassT = r.Find("lantern_glass");
            acts.Add(t => { if (glassT != null) { float k = 0.9f + Mathf.Sin((t + ph) * 3f) * 0.1f; glassT.localScale = new Vector3(1.5f * k, 0.45f, 1.5f * k); } });
            // 앞 오두막 (문은 여기)
            var hut = Geo.Node(r, "hut", new Vector3(0, Y0, 1.75f));
            P(PrimitiveType.Cube, hut, new Vector3(0, 0.6f, 0), new Vector3(1.5f, 1.2f, 1.1f), cream, 0.03f, null, "hut_wall");
            O(Geo.Slab("bd_lh_roof", new List<Vector2> { new Vector2(-1.0f, 0f), new Vector2(1.0f, 0f), new Vector2(0f, 0.9f) }, 1.3f), hut, new Vector3(0, 1.18f, 0), Vector3.zero, Color.white, 0.03f, null, "pc_hut_roof");
            Door(hut, new Vector3(0, 0.02f, 0.56f), 0f, 0.36f, 0.85f, H(0xc8905a), false, H(0x8a5a3a));
            Window(r, new Vector3(0, Y0 + 2.4f, RAt(prof, 2.4f) + 0.02f), new Vector3(-10f, 0, 0), 0.26f, rail, glow);
            float[][] rocks = { new[] { -1.9f, 1.8f, 0.9f }, new[] { 2.0f, 1.5f, 0.7f }, new[] { -2.4f, 0.2f, 0.6f }, new[] { 1.4f, 2.6f, 0.5f } };
            foreach (var k in rocks) P(PrimitiveType.Sphere, r, new Vector3(k[0], Y0 + 0.05f, k[1]), new Vector3(k[2] * 1.2f, k[2] * 0.7f, k[2]), H(0xb89a7a), 0.02f, null, "rock");
            Tanks(r, -2.6f, -1.6f, 1.0f, -2.55f, -1.65f);
            Flag(r, new Vector3(0, ty + 2.25f, 0), 0.9f, acts, ph, 0.7f);
        }

        // ---------- 11. 찻주전자 집 ----------
        static void Teapot(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color china = H(0xfbf8ff), gold = H(0xffd25a);
            var prof = new[] { new Vector2(1.7f, 0f), new Vector2(2.45f, 0.45f), new Vector2(2.75f, 1.45f), new Vector2(2.5f, 2.45f), new Vector2(1.75f, 3.05f), new Vector2(0f, 3.1f) };
            O(Geo.Lathe("bd_tp_body", prof, 44), r, new Vector3(0, Y0, 0), Vector3.zero, china, 0.035f, null, "body");
            foreach (float by in new[] { 2.12f, 2.62f })
                Pc(O(Geo.Tube("bd_tp_band" + by, Geo.Circle(RAt(prof, by) + 0.02f, 44), k => 0.06f, 5, false, 1f, 1f, true), r, new Vector3(0, Y0 + by, 0), new Vector3(90, 0, 0), Color.white, 0.01f, null, "band"));
            for (int k = 0; k < 4; k++) { float a = k * 90f + 45f, ar = a * Mathf.Deg2Rad; P(PrimitiveType.Cylinder, r, new Vector3(Mathf.Sin(ar) * 1.55f, Y0 + 0.1f, Mathf.Cos(ar) * 1.55f), new Vector3(0.3f, 0.2f, 0.3f), H(0x9aa0b0), 0.01f, null, "leg"); }
            for (int k = 0; k < 16; k++)
            {
                float a = k * 22.5f;
                var fl = O(Geo.Slab("bd_tp_flower", Geo.StarPts(5, 0.2f, 0.11f), 0.06f), r, OnSurf(prof, Y0, a, 2.37f, 0.03f), Vector3.zero, Color.white, 0.01f, null, "pc_flower");
                fl.transform.localRotation = Normal(prof, a, 2.37f);
            }
            // 뚜껑 + 손잡이 꼭지
            Pc(O(Geo.Lathe("bd_tp_lid", new[] { new Vector2(1.85f, 0f), new Vector2(1.7f, 0.25f), new Vector2(1.1f, 0.6f), new Vector2(0f, 0.7f) }, 36), r, new Vector3(0, Y0 + 3.0f, 0), Vector3.zero, Color.white, 0.03f, null, "lid"));
            P(PrimitiveType.Sphere, r, new Vector3(0, Y0 + 3.85f, 0), Vector3.one * 0.5f, gold, 0.015f, null, "knob");
            // 주둥이 (+X) + 김
            var spout = Geo.Spline(new[] { new Vector3(2.4f, 1.0f, 0), new Vector3(3.2f, 1.4f, 0), new Vector3(3.55f, 2.3f, 0), new Vector3(3.85f, 2.85f, 0) }, 6);
            O(Geo.Tube("bd_tp_spout", spout, k => 0.5f - k * 0.27f, 12, true), r, new Vector3(0, Y0, 0), Vector3.zero, china, 0.025f, null, "spout");
            Vector3 tip = new Vector3(3.9f, Y0 + 2.95f, 0);
            var puffs = new List<Transform>();
            for (int k = 0; k < 3; k++) puffs.Add(P(PrimitiveType.Sphere, r, tip, Vector3.one * 0.3f, Color.white, 0.01f, H(0x404050), "steam").transform);
            acts.Add(t =>
            {
                for (int k = 0; k < puffs.Count; k++)
                {
                    if (puffs[k] == null) continue;
                    float u = Mathf.Repeat((t + ph) * 0.5f + k / 3f, 1f);
                    puffs[k].localPosition = tip + new Vector3(0.25f * u + Mathf.Sin(u * 6f) * 0.1f, 1.2f * u, 0);
                    puffs[k].localScale = Vector3.one * (0.25f + 0.45f * Mathf.Sin(u * Mathf.PI));
                }
            });
            // 손잡이 (-X)
            O(Geo.Tube("bd_tp_handle", Geo.Arc(new Vector3(-2.6f, 1.75f, 0), 0.95f, 75f, 285f, 18), k => 0.2f, 8, true), r, new Vector3(0, Y0, 0), Vector3.zero, Color.white, 0.025f, null, "pc_handle");
            Door(r, new Vector3(0, Y0 + 0.05f, RAt(prof, 0.6f) - 0.02f), 0f, 0.55f, 1.25f, H(0xb8784a), false, H(0x5a4a7a));
            for (int s = -1; s <= 1; s += 2)
                Window(r, OnSurf(prof, Y0, s * 36f, 1.45f, 0.02f), Normal(prof, s * 36f, 1.45f).eulerAngles, 0.38f, H(0x5a4a7a), H(0xfff08a), true);
            // 옆 찻잔 창고
            var cup = Geo.Node(r, "cup", new Vector3(-1.75f, Y0, 2.25f));
            O(Geo.Lathe("bd_tp_saucer", new[] { new Vector2(0.9f, 0f), new Vector2(0.95f, 0.08f), new Vector2(0f, 0.1f) }, 24), cup, Vector3.zero, Vector3.zero, china, 0.015f, null, "saucer");
            O(Geo.Lathe("bd_tp_cup", new[] { new Vector2(0.4f, 0.08f), new Vector2(0.62f, 0.4f), new Vector2(0.68f, 0.75f), new Vector2(0f, 0.75f) }, 24), cup, Vector3.zero, Vector3.zero, china, 0.015f, null, "cup");
            Pc(O(Geo.Tube("bd_tp_cupband", Geo.Circle(0.66f, 24), k => 0.05f, 5, false, 1f, 1f, true), cup, new Vector3(0, 0.6f, 0), new Vector3(90, 0, 0), Color.white, 0f, null, "cup_band"));
            P(PrimitiveType.Cylinder, cup, new Vector3(0, 0.74f, 0), new Vector3(1.15f, 0.02f, 1.15f), H(0xc8844a), 0f, null, "tea");
            Tanks(r, -3.05f, -2.55f, 1.2f);
            Flag(r, new Vector3(0, Y0 + 4.05f, 0), 1.0f, acts, ph, 0.7f);
        }

        // ---------- 12. 열기구 기지 ----------
        static void Balloon(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color wicker = H(0xc8945a), wickD = H(0x9a6a3a), cream = H(0xfff2dc), rope = H(0x9a7a50);
            // 작은 바구니 집
            float bh = 1.45f;
            O(Geo.Lathe("bd_bl2_basket", new[] { new Vector2(1.5f, 0f), new Vector2(1.68f, bh - 0.1f), new Vector2(1.82f, bh), new Vector2(1.76f, bh + 0.15f), new Vector2(0f, bh + 0.15f) }, 32), r, new Vector3(0, Y0, 0), Vector3.zero, wicker, 0.03f, null, "basket");
            for (int k = 0; k < 4; k++)
            {
                float y = 0.25f + k * 0.3f;
                O(Geo.Tube("bd_bl2_weave" + k, Geo.Circle(1.52f + y * 0.12f, 32), kk => 0.04f, 5, false, 1f, 1f, true), r, new Vector3(0, Y0 + y, 0), new Vector3(90, 0, 0), wickD, 0f, null, "weave");
            }
            Door(r, new Vector3(0, Y0, 1.58f), 0f, 0.42f, 1.05f, H(0x8a5636), false, wickD);
            Window(r, new Vector3(-1.2f, Y0 + 0.85f, 1.05f), new Vector3(0, -48f, 0), 0.24f, wickD, H(0xfff08a), true);
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                P(PrimitiveType.Sphere, r, new Vector3(Mathf.Sin(a) * 1.85f, Y0 + bh - 0.35f, Mathf.Cos(a) * 1.85f), new Vector3(0.38f, 0.5f, 0.38f), H(0xd8c49a), 0.015f, null, "sandbag");
            }
            // 큰 풍선 (살랑): 종족색/크림 세로 줄, 그물 띠, 깃발은 꼭대기
            var bp = Geo.Node(r, "balloon", new Vector3(0, Y0 + bh + 0.15f, 0));
            float by = 1.15f;
            var prof = new[] { new Vector2(0.6f, 0f), new Vector2(1.1f, 0.35f), new Vector2(1.9f, 1.1f), new Vector2(2.3f, 2.0f), new Vector2(2.2f, 2.75f), new Vector2(1.6f, 3.35f), new Vector2(0.7f, 3.6f), new Vector2(0f, 3.65f) };
            Pc(O(Geo.Lathe("bd_bl2_env", prof, 40), bp, new Vector3(0, by, 0), Vector3.zero, Color.white, 0.035f, null, "envelope"));
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f + 30f;
                var pts = new List<Vector3>();
                for (int i = 0; i <= 16; i++) { float y = 0.04f + i / 16f * 3.55f; pts.Add(OnSurf(prof, by, a, y, 0.02f)); }
                O(Geo.Tube("bd_bl2_strip" + k, pts.ToArray(), kk => 0.1f + Mathf.Sin(kk * Mathf.PI) * 0.55f, 6, true, 1f, 0.22f), bp, Vector3.zero, Vector3.zero, cream, 0.01f, null, "strip");
            }
            float ny = 1.2f;
            O(Geo.Tube("bd_bl2_net", Geo.Circle(RAt(prof, ny) + 0.05f, 40), kk => 0.06f, 5, false, 1f, 1f, true), bp, new Vector3(0, by + ny, 0), new Vector3(90, 0, 0), rope, 0f, null, "net");
            Color[] bc = { H(0x7af0ff), H(0xfff38a), H(0x9ae86a), H(0xff9ad0) };
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f, rr = RAt(prof, ny) + 0.08f, ar = a * Mathf.Deg2Rad;
                var tri = O(Geo.Slab("bd_bl2_bunt", new List<Vector2> { new Vector2(-0.14f, 0f), new Vector2(0.14f, 0f), new Vector2(0f, -0.25f) }, 0.03f), bp, new Vector3(Mathf.Sin(ar) * rr, by + ny - 0.04f, Mathf.Cos(ar) * rr), new Vector3(0, a, 0), bc[k % 4], 0f, null, "bunting");
            }
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f) * Mathf.Deg2Rad;
                Vector3 a0 = new Vector3(Mathf.Sin(a) * 1.65f, 0f, Mathf.Cos(a) * 1.65f), a1 = new Vector3(Mathf.Sin(a) * (RAt(prof, ny) - 0.1f), by + ny, Mathf.Cos(a) * (RAt(prof, ny) - 0.1f));
                O(Geo.Tube("bd_bl2_rope" + k, new[] { Vector3.zero, Vector3.forward * Vector3.Distance(a0, a1) }, kk => 0.05f, 4, true), bp, a0, Quaternion.LookRotation(a1 - a0).eulerAngles, rope, 0f, null, "rope");
            }
            P(PrimitiveType.Cylinder, bp, new Vector3(0, by - 0.15f, 0), new Vector3(0.7f, 0.15f, 0.7f), H(0x9aa0b0), 0.01f, null, "burner");
            var fl = O(Geo.Slab("bd_bl_flame", Geo.Leaf(0.45f, 0.6f, 16), 0.12f), bp, new Vector3(0, by + 0.45f, 0), new Vector3(0, 0, 180f), H(0xffb03a), 0f, H(0xff8a1a), "flame").transform;
            Flag(bp, new Vector3(0, by + 3.6f, 0), 0.9f, acts, ph, 0.7f);
            acts.Add(t =>
            {
                if (bp != null) bp.localRotation = Quaternion.Euler(Mathf.Sin((t + ph) * 0.9f) * 2.5f, 0, Mathf.Sin((t + ph) * 0.7f) * 3f);
                if (fl != null) fl.localScale = new Vector3(1f, 0.8f + Mathf.Abs(Mathf.Sin(t * 7f + ph)) * 0.4f, 1f);
            });
            Tanks(r, -2.3f, -1.6f, 0.9f, -2.3f, -1.62f);
        }

        // ---------- 13. 크리스탈 동굴 ----------
        static void Crystal(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color rock = H(0x8a82a6), rockD = H(0x6e6690), wood = H(0x9a6440), cyan = H(0x7af0ff);
            var prof = new[] { new Vector2(2.95f, 0f), new Vector2(3.05f, 0.6f), new Vector2(2.7f, 1.6f), new Vector2(1.9f, 2.5f), new Vector2(0.9f, 2.95f), new Vector2(0f, 3.05f) };
            O(Geo.Lathe("bd_cr_mound", prof, 36), r, new Vector3(0, Y0, 0), Vector3.zero, rock, 0.035f, null, "mound");
            float[][] lumps = { new[] { 60f, 1.2f, 1.1f }, new[] { -70f, 0.9f, 1.2f }, new[] { 150f, 1.4f, 1.3f }, new[] { -140f, 1.9f, 1.0f }, new[] { 100f, 2.3f, 0.9f }, new[] { -30f, 2.5f, 0.8f } };
            foreach (var l in lumps) P(PrimitiveType.Sphere, r, OnSurf(prof, Y0, l[0], l[1], -0.15f), new Vector3(l[2] * 1.3f, l[2], l[2] * 1.2f), rockD, 0.025f, null, "lump");
            // 갱도 입구: 어두운 아치 + 나무 기둥 + 종족색 문
            float fz = RAt(prof, 0.5f);
            O(Geo.Slab("bd_cr_hole", Arch(0.95f, 1.9f), 0.2f), r, new Vector3(0, Y0, fz - 0.1f), Vector3.zero, H(0x2a2038), 0.01f, null, "hole");
            var dr = Door(r, new Vector3(0, Y0, fz - 0.02f), 0f, 0.62f, 1.55f, Color.white);
            var leaf = dr.Find("door_leaf"); if (leaf != null) leaf.name = "pc_door_leaf";
            for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Cube, r, new Vector3(s * 1.0f, Y0 + 1.0f, fz + 0.12f), new Vector3(0.24f, 2.0f, 0.24f), wood, 0.015f, null, "beam");
            P(PrimitiveType.Cube, r, new Vector3(0, Y0 + 2.05f, fz + 0.12f), new Vector3(2.5f, 0.26f, 0.3f), wood, 0.015f, null, "lintel");
            var lamp = P(PrimitiveType.Sphere, r, new Vector3(0.85f, Y0 + 1.7f, fz + 0.4f), Vector3.one * 0.26f, H(0xfff08a), 0f, H(0xffd040), "lantern").transform;
            // 보석 결정 (종족색 + 하늘색 빛남)
            var cry = new[] { new Vector2(0.32f, 0f), new Vector2(0.34f, 1.0f), new Vector2(0f, 1.4f) };
            float[][] cs = { new[] { 0f, 2.95f, 0f, 1.3f, 0f }, new[] { 20f, 2.6f, 25f, 0.9f, 1f }, new[] { -35f, 2.5f, -20f, 1.0f, 0f }, new[] { 140f, 2.4f, 30f, 1.1f, 1f },
                new[] { -120f, 2.2f, -30f, 0.95f, 1f }, new[] { 75f, 1.5f, 50f, 0.8f, 0f }, new[] { -80f, 1.4f, -55f, 0.85f, 1f }, new[] { 175f, 1.7f, 40f, 0.9f, 0f }, new[] { 45f, 2.9f, -15f, 0.7f, 1f } };
            var glows = new List<Transform>(); var glowSc = new List<Vector3>();
            foreach (var c in cs)
            {
                Vector3 at = c[1] >= 2.9f ? new Vector3(Mathf.Sin(c[0] * Mathf.Deg2Rad) * 0.4f, Y0 + c[1] - 0.15f, Mathf.Cos(c[0] * Mathf.Deg2Rad) * 0.4f) : OnSurf(prof, Y0, c[0], c[1], -0.2f);
                bool isPc = c[4] < 0.5f;
                var g = O(Geo.Lathe("bd_cr_gem", cry, 6), r, at, Vector3.zero, isPc ? Color.white : cyan, 0.02f, isPc ? (Color?)null : cyan * 0.45f, isPc ? "pc_gem" : "gem", Vector3.one * c[3] * 1.35f);
                g.transform.localRotation = Quaternion.Euler(0, c[0], 0) * Quaternion.Euler(c[2], 0, 0);
                if (!isPc) { glows.Add(g.transform); glowSc.Add(g.transform.localScale); }
            }
            acts.Add(t =>
            {
                for (int k = 0; k < glows.Count; k++) if (glows[k] != null) glows[k].localScale = glowSc[k] * (1f + Mathf.Sin(t * 2.5f + k * 1.3f + ph) * 0.06f);
                if (lamp != null) lamp.localScale = Vector3.one * (0.24f + Mathf.Sin(t * 5f + ph) * 0.03f);
            });
            // 광차
            var cart = Geo.Node(r, "cart", new Vector3(1.85f, Y0, 2.2f), new Vector3(0, -30f, 0));
            P(PrimitiveType.Cube, cart, new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.55f, 0.7f), H(0x6a6f7c), 0.02f, null, "cart_body");
            for (int k = 0; k < 4; k++) P(PrimitiveType.Cylinder, cart, new Vector3(k < 2 ? -0.32f : 0.32f, 0.2f, k % 2 == 0 ? -0.38f : 0.38f), new Vector3(0.36f, 0.05f, 0.36f), H(0x3a3e4a), 0.01f, null, "wheel").transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int k = 0; k < 4; k++) P(PrimitiveType.Sphere, cart, new Vector3(-0.25f + (k % 2) * 0.5f, 0.88f, -0.12f + (k / 2) * 0.24f), Vector3.one * 0.32f, k == 1 ? cyan : H(0xffc93c), 0.01f, k == 1 ? cyan * 0.4f : (Color?)null, "ore");
            for (int s2 = -1; s2 <= 1; s2 += 2) P(PrimitiveType.Cube, cart, new Vector3(0, 0.04f, s2 * 0.38f), new Vector3(1.8f, 0.06f, 0.08f), H(0x6a6f7c), 0f, null, "rail");
            for (int k = 0; k < 4; k++) P(PrimitiveType.Cube, cart, new Vector3(-0.75f + k * 0.5f, 0.02f, 0), new Vector3(0.14f, 0.05f, 1.0f), wood, 0f, null, "tie");
            Tanks(r, -3.1f, -2.6f, 1.0f, -3.2f, -2.7f);
            Flag(r, new Vector3(-0.3f, Y0 + 2.85f, -0.3f), 1.3f, acts, ph, 0.8f);
        }

        // ---------- 14. 슬롯머신 기지 (금 업적) ----------
        static void Slot(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color gold = H(0xffc93c), dark = H(0x2a2440), white = H(0xfffaf2);
            float w = 3.5f, h = 4.0f, d = 2.6f, cy = Y0 + 0.15f + h / 2f;
            var rr = Geo.RoundRect(w, h, 0.85f, 5);
            Pc(O(Geo.Slab("bd_slot_body", rr, d), r, new Vector3(0, cy, 0), Vector3.zero, Color.white, 0.035f, null, "body"));
            var path = rr.ConvertAll(v => new Vector3(v.x, v.y, 0f)).ToArray();
            for (int s = -1; s <= 1; s += 2)
                O(Geo.Tube("bd_slot_trim", path, k => 0.11f, 6, false, 1f, 1f, true), r, new Vector3(0, cy, s * d / 2f), Vector3.zero, gold, 0.01f, gold * 0.15f, "trim");
            // 릴 창 + 릴 3개 (4초마다 돌다가 멈춤)
            float ry = cy + 0.35f, fz = d / 2f;
            O(Geo.Slab("bd_slot_win", Geo.RoundRect(2.75f, 1.3f, 0.3f, 4), 0.1f), r, new Vector3(0, ry, fz + 0.02f), Vector3.zero, dark, 0.01f, null, "reel_window");
            O(Geo.Tube("bd_slot_wintrim", Geo.RoundRect(2.85f, 1.4f, 0.32f, 4).ConvertAll(v => new Vector3(v.x, v.y, 0f)).ToArray(), k => 0.07f, 5, false, 1f, 1f, true), r, new Vector3(0, ry, fz + 0.06f), Vector3.zero, gold, 0.01f, gold * 0.15f, "window_trim");
            var reels = new List<Transform>();
            for (int k = 0; k < 3; k++)
            {
                var reel = Geo.Node(r, "reel", new Vector3((k - 1) * 0.86f, ry, fz - 0.35f));
                P(PrimitiveType.Cylinder, reel, Vector3.zero, new Vector3(1.0f, 0.38f, 1.0f), white, 0.01f, null, "drum").transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var sym = Geo.Node(reel, "sym", new Vector3(0, 0, 0.52f));
                if (k == 0)
                {
                    P(PrimitiveType.Sphere, sym, new Vector3(-0.1f, -0.06f, 0), Vector3.one * 0.22f, H(0xff3a4a), 0.005f, null, "cherry");
                    P(PrimitiveType.Sphere, sym, new Vector3(0.1f, -0.1f, 0), Vector3.one * 0.22f, H(0xff3a4a), 0.005f, null, "cherry");
                    O(Geo.Tube("bd_slot_stem", Geo.Arc(new Vector3(0.12f, -0.05f, 0), 0.2f, 160f, 60f, 6), kk => 0.02f, 4, true), sym, Vector3.zero, Vector3.zero, H(0x4aa040), 0f, null, "stem");
                }
                else if (k == 1) O(Geo.Slab("bd_slot_star", Geo.StarPts(5, 0.24f, 0.11f), 0.05f), sym, Vector3.zero, Vector3.zero, gold, 0.005f, gold * 0.2f, "star");
                else
                {
                    P(PrimitiveType.Cube, sym, new Vector3(0, 0.15f, 0), new Vector3(0.36f, 0.09f, 0.05f), H(0xff3a4a), 0.005f, null, "seven");
                    P(PrimitiveType.Cube, sym, new Vector3(-0.04f, -0.06f, 0), new Vector3(0.09f, 0.38f, 0.05f), H(0xff3a4a), 0.005f, null, "seven").transform.localRotation = Quaternion.Euler(0, 0, 22f);
                }
                reels.Add(reel);
            }
            // 위 전구 줄 (깜빡)
            var bulbs = new List<Transform>();
            for (int k = 0; k < 7; k++)
            {
                float x = (k - 3) * 0.42f;
                bulbs.Add(P(PrimitiveType.Sphere, r, new Vector3(x * 0.82f, cy + 1.28f, fz + 0.1f), Vector3.one * 0.3f, k % 2 == 0 ? H(0xfff38a) : H(0xff7ac0), 0.01f, k % 2 == 0 ? H(0xfff38a) * 0.8f : H(0xff7ac0) * 0.8f, "bulb").transform);
            }
            O(Geo.Slab("bd_slot_sign", Geo.RoundRect(2.75f, 0.55f, 0.25f, 4), 0.1f), r, new Vector3(0, cy + 1.28f, fz + 0.02f), Vector3.zero, gold, 0.01f, gold * 0.15f, "sign");
            // 레버 (+X)
            var lever = Geo.Node(r, "lever", new Vector3(-w / 2f - 0.15f, cy + 0.1f, 0.45f), new Vector3(0, 180f, 0));
            P(PrimitiveType.Cylinder, lever, Vector3.zero, new Vector3(0.36f, 0.12f, 0.36f), gold, 0.01f, null, "lever_base").transform.localRotation = Quaternion.Euler(0, 0, 90f);
            var arm = Geo.Node(lever, "arm", new Vector3(0.15f, 0, 0));
            P(PrimitiveType.Cylinder, arm, new Vector3(0, 0.75f, 0), new Vector3(0.1f, 0.75f, 0.1f), H(0xc8ccd8), 0.005f, null, "lever_rod");
            P(PrimitiveType.Sphere, arm, new Vector3(0, 1.55f, 0), Vector3.one * 0.42f, H(0xff3a4a), 0.01f, null, "lever_ball");
            // 아래 동전 받침
            P(PrimitiveType.Cube, r, new Vector3(0, Y0 + 0.55f, fz + 0.25f), new Vector3(1.8f, 0.3f, 0.6f), gold, 0.015f, null, "tray");
            for (int k = 0; k < 6; k++)
            {
                var c = P(PrimitiveType.Cylinder, r, new Vector3(-0.6f + k * 0.24f, Y0 + 0.75f + (k % 2) * 0.05f, fz + 0.3f + (k % 3) * 0.06f), new Vector3(0.3f, 0.03f, 0.3f), gold, 0.005f, gold * 0.2f, "coin");
                c.transform.localRotation = Quaternion.Euler(10f * (k - 3), 0, 15f * (k % 3 - 1));
            }
            Door(r, new Vector3(-w / 2f - 0.02f, Y0 + 0.15f, -0.55f), -90f, 0.45f, 1.25f, H(0xb8784a), false, H(0x6a6f7c));
            acts.Add(t =>
            {
                float u = Mathf.Repeat(t + ph, 4f);
                for (int k = 0; k < reels.Count; k++)
                    if (reels[k] != null) reels[k].localRotation = Quaternion.Euler(-720f * Smooth(0.3f, 1.3f + k * 0.35f, u), 0, 0);
                if (arm != null) arm.localRotation = Quaternion.Euler(0, 0, -50f * (Smooth(0f, 0.15f, u) - Smooth(0.25f, 0.6f, u)));
                for (int k = 0; k < bulbs.Count; k++) if (bulbs[k] != null) bulbs[k].localScale = Vector3.one * (((int)((t + ph) * 4f) + k) % 2 == 0 ? 0.32f : 0.22f);
            });
            Tanks(r, -1.9f, -1.3f, 1.4f);
            Flag(r, new Vector3(0, cy + h / 2f - 0.05f, -0.3f), 1.2f, acts, ph, 0.7f);
        }
    }
}
