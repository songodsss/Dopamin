using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 기지 디자인 2차 8종 (유저 제미나이 그림 models/base_design_refs/<id>_ref.png, 2026-12-11)
    // 나무 위 오두막 / 호박 / 잠수함 / 로봇 머리 / 벌집 / 선물 상자 / 천문대 / 금고(돔형, 업적)
    // 공통 규칙은 BaseDesigns.cs 와 같음: 반지름 3.3 안, 높이 6.5 이하, 앞(문) = +Z, pc_ = 종족 색
    public static partial class BaseBuild
    {
        static Color Wood { get { return H(0xb8784a); } }

        // 수평 고리 (XZ)
        static Vector3[] RingXZ(float rad, int n = 32)
        {
            var o = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; o[i] = new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad); }
            return o;
        }

        // 빛나는 초록 띠 (기본 돔 그림의 아래 띠 불빛)
        static void GlowRing(Transform r, float rad, float y)
        {
            Color g = H(0x7dff8a);
            O(Geo.Tube("bd2_glow" + rad.ToString("0.00"), RingXZ(rad, 40), k => 0.05f, 5, false, 1f, 1f, true), r, new Vector3(0, y, 0), Vector3.zero, g, 0f, g * 0.9f, "glow_ring");
        }

        // 리벳(작은 공) 줄
        static void Rivets(Transform r, Vector2[] prof, float y0, float y, float a0, float a1, int n, Color c, float size = 0.11f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0, a1, n == 1 ? 0.5f : i / (float)(n - 1));
                P(PrimitiveType.Sphere, r, OnSurf(prof, y0, a, y, 0.01f), Vector3.one * size, c, 0.005f, null, "rivet");
            }
        }

        // ---------- 16. 나무 위 오두막 ----------
        static void Tree(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color bark = H(0x8a5a3a), barkD = H(0x6a4028), leaf = H(0x5aa84a), leafL = H(0x7cc85a), wood = Wood, woodD = H(0x8a5634);
            // 줄기 + 뿌리
            var trunk = new[] { new Vector2(1.05f, 0f), new Vector2(0.8f, 0.35f), new Vector2(0.62f, 1.1f), new Vector2(0.6f, 2.2f), new Vector2(0.85f, 2.7f), new Vector2(0f, 2.7f) };
            O(Geo.Lathe("bd2_tree_trunk", trunk, 20), r, new Vector3(0, Y0 - 0.05f, 0), Vector3.zero, bark, 0.03f, null, "trunk");
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f + 20f, rad = a * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
                var path = Geo.Spline(new[] { d * 0.6f + Vector3.up * (Y0 + 0.5f), d * 1.1f + Vector3.up * (Y0 + 0.2f), d * 1.6f + Vector3.up * Y0 }, 4);
                O(Geo.Tube("bd2_tree_root", path, k => Mathf.Lerp(0.2f, 0.07f, k), 6), r, Vector3.zero, Vector3.zero, barkD, 0.02f, null, "root");
            }
            // 받침 판
            float py = Y0 + 2.55f;
            P(PrimitiveType.Cylinder, r, new Vector3(0, py, 0.1f), new Vector3(3.2f, 0.12f, 3.0f), woodD, 0.02f, null, "deck");
            // 통나무 오두막 (살짝 배부른 통)
            var cab = new[] { new Vector2(1.25f, 0f), new Vector2(1.38f, 0.7f), new Vector2(1.3f, 1.5f), new Vector2(0f, 1.5f) };
            float cy = py + 0.12f;
            O(Geo.Lathe("bd2_tree_cab", cab, 28), r, new Vector3(0, cy, 0.1f), Vector3.zero, wood, 0.03f, null, "cabin");
            foreach (float y in new[] { 0.38f, 0.75f, 1.12f })
                O(Geo.Tube("bd2_tree_plank" + y, RingXZ(RAt(cab, y) + 0.01f, 28), k => 0.03f, 4, false, 1f, 1f, true), r, new Vector3(0, cy + y, 0.1f), Vector3.zero, woodD, 0f, null, "plank");
            // 지붕 (종족 색) + 처마
            float ry = cy + 1.45f;
            Pc(O(Geo.Lathe("bd2_tree_roof", new[] { new Vector2(1.75f, 0f), new Vector2(1.8f, 0.12f), new Vector2(0.9f, 0.7f), new Vector2(0.15f, 1.05f), new Vector2(0f, 1.08f) }, 28), r, new Vector3(0, ry, 0.1f), Vector3.zero, Color.white, 0.03f, null, "roof"));
            // 나뭇잎 덩어리 (지붕 뒤·위)
            float[][] blobs = { new[] { 0f, 5.3f, -1.0f, 1.25f }, new[] { -1.55f, 4.75f, -0.6f, 1.05f }, new[] { 1.55f, 4.8f, -0.7f, 1.05f }, new[] { -0.9f, 5.55f, 0.1f, 0.85f }, new[] { 0.95f, 5.5f, 0.15f, 0.85f }, new[] { 0f, 4.5f, -1.9f, 1.0f }, new[] { -2.2f, 4.1f, 0.3f, 0.7f }, new[] { 2.2f, 4.15f, 0.2f, 0.7f } };
            for (int i = 0; i < blobs.Length; i++)
            {
                var b = blobs[i];
                var g = P(PrimitiveType.Sphere, r, new Vector3(b[0], b[1], b[2]), new Vector3(b[3] * 2.1f, b[3] * 1.75f, b[3] * 2f), i % 3 == 1 ? leafL : leaf, 0.035f, null, "leaves");
                var q = g.transform.localScale; float k0 = i * 1.3f;
                var tr = g.transform;
                acts.Add(t => { if (tr != null) tr.localScale = q * (1f + Mathf.Sin(t * 1.4f + ph + k0) * 0.02f); });
            }
            // 가지 (등불 매다는)
            for (int s = -1; s <= 1; s += 2)
            {
                var br = Geo.Spline(new[] { new Vector3(s * 0.4f, Y0 + 2.2f, -0.2f), new Vector3(s * 1.3f, Y0 + 3.0f, 0.1f), new Vector3(s * 2.15f, Y0 + 3.35f, 0.55f) }, 4);
                O(Geo.Tube("bd2_tree_branch" + s, br, k => Mathf.Lerp(0.16f, 0.06f, k), 6), r, Vector3.zero, Vector3.zero, bark, 0.02f, null, "branch");
                var lp = Geo.Node(r, "lantern", new Vector3(s * 2.15f, Y0 + 3.3f, 0.55f));
                P(PrimitiveType.Cylinder, lp, new Vector3(0, -0.2f, 0), new Vector3(0.02f, 0.2f, 0.02f), H(0x4a3a2a), 0f, null, "lantern_cord");
                P(PrimitiveType.Cube, lp, new Vector3(0, -0.55f, 0), new Vector3(0.26f, 0.34f, 0.26f), H(0xfff2a0), 0.012f, H(0xffd060), "lantern_glow");
                P(PrimitiveType.Cylinder, lp, new Vector3(0, -0.36f, 0), new Vector3(0.32f, 0.04f, 0.32f), H(0x4a3a2a), 0.01f, null, "lantern_cap");
                float k1 = s;
                acts.Add(t => { if (lp != null) lp.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.8f + ph + k1) * 8f, 0, Mathf.Cos(t * 1.5f + ph) * 6f); });
            }
            // 문 + 창
            Door(r, new Vector3(0, cy, 0.1f + RAt(cab, 0.5f) - 0.06f), 0f, 0.42f, 1.05f, H(0xa86a3e), true);
            Window(r, OnSurf(cab, cy, 58f, 0.9f, 0.02f) + new Vector3(0, 0, 0.1f), new Vector3(0, 58f, 0), 0.26f, woodD, H(0xffe98a), true);
            Window(r, OnSurf(cab, cy, -58f, 0.9f, 0.02f) + new Vector3(0, 0, 0.1f), new Vector3(0, -58f, 0), 0.26f, woodD, H(0xffe98a), true);
            // 줄사다리 (땅 → 받침)
            Vector3 top = new Vector3(0, py, 1.62f), bot = new Vector3(0, Y0 - 0.02f, 2.55f);
            for (int s = -1; s <= 1; s += 2)
                O(Geo.Tube("bd2_tree_rail" + s, new[] { bot + Vector3.right * s * 0.32f, top + Vector3.right * s * 0.32f }, k => 0.05f, 5), r, Vector3.zero, Vector3.zero, woodD, 0.01f, null, "ladder_rail");
            for (int i = 1; i < 7; i++)
            {
                Vector3 c = Vector3.Lerp(bot, top, i / 7f);
                P(PrimitiveType.Cube, r, c, new Vector3(0.64f, 0.07f, 0.12f), wood, 0.008f, null, "ladder_rung");
            }
            Tanks(r, -2.35f, -0.65f, 1.0f, 2.35f, 0.65f);
        }

        // ---------- 17. 호박 집 ----------
        static void Pumpkin(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color org = H(0xf28a2a), orgD = H(0xd8661a), green = H(0x4a9a3a), greenD = H(0x2f7a2c);
            // 골이 10개 파인 납작 호박 (LatheFn 으로 각도마다 반지름을 줄임)
            var prof = new[] { new Vector2(0.4f, 0f), new Vector2(2.3f, 0.1f), new Vector2(2.7f, 0.6f), new Vector2(2.8f, 1.55f), new Vector2(2.55f, 2.4f), new Vector2(1.6f, 3.0f), new Vector2(0.45f, 3.12f), new Vector2(0f, 3.0f) };
            Geo.LatheFn rib = (a, rr, y) =>
            {
                float k = 1f - 0.11f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 5f)), 3f);
                float m = rr * (1f - (1f - k) * Mathf.Clamp01(rr / 1.2f));
                return new Vector3(Mathf.Cos(a) * m, y, Mathf.Sin(a) * m);
            };
            // 골은 36°마다 → 앞(+Z, 90°)은 볼록한 면이라 문이 잘 붙음
            O(Geo.Lathe("bd2_pumpkin", prof, 80, rib), r, new Vector3(0, Y0 - 0.05f, 0), Vector3.zero, org, 0.035f, null, "pumpkin");
            // 꼭지 (구불)
            var stem = Geo.Spline(new[] { new Vector3(0, Y0 + 2.9f, 0), new Vector3(0.05f, Y0 + 3.6f, -0.1f), new Vector3(0.4f, Y0 + 4.2f, -0.2f), new Vector3(0.95f, Y0 + 4.3f, -0.1f) }, 5);
            O(Geo.Tube("bd2_pumpkin_stem", stem, k => Mathf.Lerp(0.3f, 0.13f, k), 8), r, Vector3.zero, Vector3.zero, greenD, 0.025f, null, "stem");
            O(Geo.Tube("bd2_pumpkin_curl", Geo.Helix(0.22f, 0.5f, 1.5f, 12), k => 0.035f, 5), r, new Vector3(0.6f, Y0 + 3.45f, -0.4f), new Vector3(0, 0, 80f), green, 0.01f, null, "tendril");
            // 덩굴 잎
            float[][] lv = { new[] { -2.3f, 1.9f, 40f }, new[] { 2.25f, 1.8f, -30f }, new[] { -2.9f, -0.2f, 120f }, new[] { 1.4f, -2.6f, 200f } };
            foreach (var l in lv)
            {
                var g = O(Geo.Slab("bd2_pumpkin_leaf", Geo.Leaf(0.55f, 0.9f), 0.05f), r, new Vector3(l[0], Y0 + 0.04f, l[1]), new Vector3(90f, l[2], 0), green, 0.012f, null, "leaf");
            }
            var vine = Geo.Spline(new[] { new Vector3(-2.6f, Y0 + 0.05f, 1.2f), new Vector3(-2.2f, Y0 + 0.4f, 1.9f), new Vector3(-1.5f, Y0 + 0.1f, 2.4f), new Vector3(-1.0f, Y0 + 0.3f, 2.75f) }, 5);
            O(Geo.Tube("bd2_pumpkin_vine", vine, k => 0.045f, 5), r, Vector3.zero, Vector3.zero, greenD, 0.008f, null, "vine");
            // 문 + 창 (앞 볼록한 면)
            Door(r, new Vector3(0, Y0 - 0.02f, 2.55f), 0f, 0.58f, 1.6f, H(0x9a6438), true);
            Window(r, OnSurf(prof, Y0 - 0.05f, 0f, 2.3f, 0.03f), Normal(prof, 0f, 2.3f).eulerAngles, 0.36f, H(0x8a4a1a), H(0xffe98a), true);
            Window(r, OnSurf(prof, Y0 - 0.05f, -45f, 1.5f, 0.03f), Normal(prof, -45f, 1.5f).eulerAngles, 0.3f, H(0x8a4a1a), H(0xffe98a), true);
            // 안에서 불빛이 일렁 (창 밝기)
            Tanks(r, -2.95f, -2.4f, 1.3f, 2.95f, 2.45f);
            Flag(r, new Vector3(-0.6f, Y0 + 3.0f, -0.5f), 1.4f, acts, ph, 0.7f);
        }

        // ---------- 18. 노란 잠수함 ----------
        static void Sub(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color yel = H(0xf2c23a), yelD = H(0xd89a20), brass = H(0xc8963a), steel = H(0x8a8f9c);
            float cy = Y0 + 2.15f;
            // 몸통: 옆으로 누운 알 (길이 = X축). Lathe 의 Y 축을 X 로 돌림
            var body = new[] { new Vector2(0f, -2.55f), new Vector2(0.9f, -2.35f), new Vector2(1.55f, -1.7f), new Vector2(1.8f, -0.6f), new Vector2(1.8f, 0.6f), new Vector2(1.6f, 1.6f), new Vector2(1.0f, 2.3f), new Vector2(0f, 2.5f) };
            var bn = Geo.Node(r, "sub_body", new Vector3(0, cy, 0), new Vector3(0, 0, -90f));
            O(Geo.Lathe("bd2_sub_body", body, 40), bn, Vector3.zero, Vector3.zero, yel, 0.035f, null, "hull");
            // 종족색 띠 두 줄
            foreach (float x in new[] { -1.2f, 1.25f })
            {
                float rr = RAt(new[] { new Vector2(0.9f, -2.35f), new Vector2(1.55f, -1.7f), new Vector2(1.8f, -0.6f), new Vector2(1.8f, 0.6f), new Vector2(1.6f, 1.6f), new Vector2(1.0f, 2.3f) }, x) + 0.02f;
                Pc(O(Geo.Tube("bd2_sub_band" + x, RingXZ(rr, 40), k => 0.09f, 6, false, 1f, 1f, true), r, new Vector3(x, cy, 0), new Vector3(0, 0, 90f), Color.white, 0.01f, null, "band"));
            }
            // 리벳 (앞면 가로줄)
            for (int i = 0; i < 9; i++) P(PrimitiveType.Sphere, r, new Vector3(-2.0f + i * 0.5f, cy + 1.05f, Mathf.Sqrt(Mathf.Max(0.1f, 1.8f * 1.8f - 1.05f * 1.05f)) * (1f - Mathf.Pow(Mathf.Abs(-2.0f + i * 0.5f) / 2.6f, 4f)) + 0.02f), Vector3.one * 0.1f, yelD, 0.004f, null, "rivet");
            // 다리 4개
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 a = new Vector3(sx * 1.1f, cy - 1.2f, sz * 0.8f), b = new Vector3(sx * 1.4f, Y0 + 0.08f, sz * 1.15f);
                    O(Geo.Tube("bd2_sub_leg", new[] { Vector3.zero, Vector3.forward * Vector3.Distance(a, b) }, k => 0.09f, 6), r, a, Quaternion.LookRotation(b - a).eulerAngles, steel, 0.01f, null, "leg");
                    P(PrimitiveType.Cylinder, r, b, new Vector3(0.36f, 0.05f, 0.36f), steel, 0.01f, null, "foot");
                }
            // 잠망경
            var peri = Geo.Spline(new[] { new Vector3(0.3f, cy + 1.6f, -0.2f), new Vector3(0.3f, cy + 2.7f, -0.2f), new Vector3(0.38f, cy + 3.0f, -0.2f), new Vector3(0.8f, cy + 3.05f, -0.2f) }, 5);
            O(Geo.Tube("bd2_sub_peri", peri, k => 0.17f, 8), r, Vector3.zero, Vector3.zero, brass, 0.02f, null, "periscope");
            P(PrimitiveType.Cylinder, r, new Vector3(0.3f, cy + 1.75f, -0.2f), new Vector3(0.55f, 0.12f, 0.55f), brass, 0.015f, null, "peri_base");
            var lens = P(PrimitiveType.Cylinder, r, new Vector3(0.88f, cy + 3.05f, -0.2f), new Vector3(0.3f, 0.06f, 0.3f), H(0x8ae4ff), 0.01f, H(0x3a8ab0), "peri_lens");
            lens.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            // 둥근 창 (앞)
            Window(r, new Vector3(1.3f, cy + 0.45f, 1.55f), new Vector3(0, 25f, 0), 0.38f, brass, H(0xffe98a), true);
            Window(r, new Vector3(-1.45f, cy + 0.35f, 1.6f), new Vector3(0, -28f, 0), 0.3f, brass, H(0xffe98a), true);
            // 둥근 해치 문 (앞 가운데) + 발판 계단
            var hatch = Geo.Node(r, "hatch", new Vector3(0, cy - 0.3f, 1.78f), new Vector3(-10f, 0, 0));
            O(Geo.Tube("bd2_sub_hatchR", Geo.Circle(0.68f, 24), k => 0.1f, 6, false, 1f, 1f, true), hatch, Vector3.zero, Vector3.zero, brass, 0.01f, null, "hatch_rim");
            P(PrimitiveType.Cylinder, hatch, Vector3.zero, new Vector3(1.3f, 0.06f, 1.3f), H(0xe8b030), 0.015f, null, "hatch").transform.localRotation = Quaternion.Euler(90f, 0, 0);
            O(Geo.Tube("bd2_sub_hatchW", Geo.Circle(0.3f, 18), k => 0.04f, 5, false, 1f, 1f, true), hatch, new Vector3(0, 0, 0.08f), Vector3.zero, steel, 0.006f, null, "hatch_wheel");
            for (int i = 0; i < 2; i++) P(PrimitiveType.Cube, hatch, new Vector3(0, 0, 0.08f), new Vector3(0.6f, 0.05f, 0.04f), steel, 0f, null, "hatch_spoke").transform.localRotation = Quaternion.Euler(0, 0, 45f + i * 90f);
            for (int i = 0; i < 3; i++) P(PrimitiveType.Cube, r, new Vector3(0, Y0 + 0.15f + i * 0.4f, 2.2f - i * 0.18f), new Vector3(0.9f, 0.1f, 0.4f), steel, 0.01f, null, "step");
            // 꼬리 프로펠러 (-X), 빙글빙글
            P(PrimitiveType.Cylinder, r, new Vector3(-2.7f, cy, 0), new Vector3(0.18f, 0.25f, 0.18f), steel, 0.01f, null, "prop_shaft").transform.localRotation = Quaternion.Euler(0, 0, 90f);
            var prop = Geo.Node(r, "prop", new Vector3(-2.95f, cy, 0));
            for (int i = 0; i < 3; i++)
            {
                var bl = P(PrimitiveType.Sphere, prop, Quaternion.Euler(i * 120f, 0, 0) * new Vector3(0, 0.42f, 0), new Vector3(0.08f, 0.8f, 0.34f), brass, 0.01f, null, "prop_blade");
                bl.transform.localRotation = Quaternion.Euler(i * 120f, 0, 0) * Quaternion.Euler(0, 25f, 0);
            }
            acts.Add(t => { if (prop != null) prop.localRotation = Quaternion.Euler((t + ph) * 240f, 0, 0); });
            // 뒤 산소통
            Tanks(r, -2.4f, -1.55f, 1.6f);
        }

        // ---------- 19. 로봇 머리 ----------
        static void Robot(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color sil = H(0xc8cee0), silD = H(0x9aa2b8), dark = H(0x2a3046), cyan = H(0x5cf0ff);
            // 아래 띠 (종족색) + 불빛 줄
            var band = new[] { new Vector2(2.75f, 0f), new Vector2(2.8f, 0.55f), new Vector2(2.7f, 0.75f), new Vector2(0f, 0.75f) };
            Pc(O(Geo.Lathe("bd2_robot_band", band, 40), r, new Vector3(0, Y0, 0), Vector3.zero, Color.white, 0.03f, null, "band"));
            GlowRing(r, 2.82f, Y0 + 0.3f);
            // 머리 돔
            var head = new[] { new Vector2(2.5f, 0f), new Vector2(2.55f, 1.3f), new Vector2(2.35f, 2.4f), new Vector2(1.7f, 3.3f), new Vector2(0.8f, 3.75f), new Vector2(0f, 3.85f) };
            float hy = Y0 + 0.7f;
            O(Geo.Lathe("bd2_robot_head", head, 44), r, new Vector3(0, hy, 0), Vector3.zero, sil, 0.035f, null, "head");
            // 판 이음선
            foreach (float a in new[] { 40f, 140f, -40f, -140f })
            {
                var pts = new List<Vector3>();
                for (int i = 0; i <= 8; i++) pts.Add(OnSurf(head, hy, a, 0.1f + i * 0.42f, 0.01f));
                O(Geo.Tube("bd2_robot_seam" + a, pts.ToArray(), k => 0.03f, 4), r, Vector3.zero, Vector3.zero, silD, 0f, null, "seam");
            }
            Rivets(r, head, hy, 0.25f, -150f, 150f, 14, silD, 0.1f);
            // 얼굴 화면 (짙은 남색) + 눈 둘 (깜빡)
            var face = Geo.Node(r, "face", OnSurf(head, hy, 0f, 1.85f, 0.02f), Normal(head, 0f, 1.85f).eulerAngles);
            O(Geo.Slab("bd2_robot_visor", Geo.RoundRect(2.4f, 1.1f, 0.5f, 5), 0.6f), face, Vector3.zero, Vector3.zero, dark, 0.02f, null, "visor");
            var eyes = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
                eyes.Add(O(Geo.Slab("bd2_robot_eye", Geo.RoundRect(0.5f, 0.62f, 0.22f, 4), 0.06f), face, new Vector3(s * 0.55f, 0, 0.32f), Vector3.zero, cyan, 0f, cyan * 0.9f, "eye").transform);
            acts.Add(t =>
            {
                float u = Mathf.Repeat(t + ph, 3.5f);
                float sy = u > 3.3f ? 0.15f : 1f;
                foreach (var e in eyes) if (e != null) e.localScale = new Vector3(1f, sy, 1f);
            });
            // 귀 (양옆 볼트)
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = P(PrimitiveType.Cylinder, r, new Vector3(s * 2.55f, hy + 1.7f, -0.1f), new Vector3(0.95f, 0.22f, 0.95f), silD, 0.02f, null, "ear");
                ear.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var e2 = P(PrimitiveType.Cylinder, r, new Vector3(s * 2.78f, hy + 1.7f, -0.1f), new Vector3(0.55f, 0.06f, 0.55f), sil, 0.01f, null, "ear_cap");
                e2.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            // 안테나 + 빨간 불 (깜빡)
            P(PrimitiveType.Cylinder, r, new Vector3(0, hy + 3.85f, 0), new Vector3(0.36f, 0.1f, 0.36f), silD, 0.015f, null, "ant_base");
            P(PrimitiveType.Cylinder, r, new Vector3(0, hy + 4.4f, 0), new Vector3(0.07f, 0.55f, 0.07f), silD, 0.01f, null, "antenna");
            var bulb = P(PrimitiveType.Sphere, r, new Vector3(0, hy + 5.0f, 0), Vector3.one * 0.3f, H(0xff4a4a), 0.01f, H(0xff2a2a), "ant_light").transform;
            acts.Add(t => { if (bulb != null) bulb.localScale = Vector3.one * (Mathf.Repeat(t + ph, 1.2f) < 0.6f ? 0.32f : 0.2f); });
            // 차고 셔터 문 + 창
            Door(r, new Vector3(0, Y0 + 0.02f, 2.52f), 0f, 0.72f, 1.55f, H(0xb8bccb), false, H(0x7a8094));
            for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, r, new Vector3(0, Y0 + 0.3f + i * 0.28f, 2.68f), new Vector3(1.2f, 0.04f, 0.03f), H(0x8a90a4), 0f, null, "shutter_line");
            Window(r, OnSurf(head, hy, 40f, 2.9f, 0.02f), Normal(head, 40f, 2.9f).eulerAngles, 0.3f, silD, H(0xffe98a), true);
            Tanks(r, -2.6f, -2.3f, 1.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                // 옆 산소통 (귀 아래)
                Tanks1(r, new Vector3(s * 2.95f, Y0, 0.9f), new Vector3(s * 2.45f, Y0 + 1.4f, 0.9f), new Vector3(s, 0, 0));
            }
        }

        // 산소통 하나만 (Tanks 의 한 개짜리)
        static void Tanks1(Transform r, Vector3 at, Vector3 wall, Vector3 face)
        {
            Color body = H(0xdcecff), label = H(0x5b8fd8), hose = H(0x9aa0b0), valve = H(0x8a8f9c);
            var tank = new[] { new Vector2(0f, 0f), new Vector2(0.38f, 0f), new Vector2(0.42f, 0.2f), new Vector2(0.42f, 1.15f), new Vector2(0.3f, 1.4f), new Vector2(0f, 1.45f) };
            O(Geo.Lathe("bd_tank", tank, 16), r, at, Vector3.zero, body, 0.02f, null, "o2_tank");
            P(PrimitiveType.Cylinder, r, at + Vector3.up * 1.52f, new Vector3(0.22f, 0.1f, 0.22f), valve, 0.01f, null, "o2_valve");
            var lb = P(PrimitiveType.Cube, r, at + Vector3.up * 0.75f + face * 0.42f, new Vector3(0.5f, 0.3f, 0.04f), label, 0f, null, "o2_label");
            lb.transform.localRotation = Quaternion.LookRotation(face);
            Vector3 a = at + Vector3.up * 1.6f;
            var path = Geo.Spline(new[] { a, a + Vector3.up * 0.4f, (a + wall) * 0.5f + Vector3.up * 0.55f, wall }, 5);
            O(Geo.Tube("bd2_hose" + at.x.ToString("0.0") + at.z.ToString("0.0") + wall.y.ToString("0.0"), path, k => 0.09f, 6, true), r, Vector3.zero, Vector3.zero, hose, 0.01f, null, "o2_hose");
        }

        // ---------- 20. 벌집 ----------
        static void Hive(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color honey = H(0xf2b83a), honeyD = H(0xd8962a), drip = H(0xffb020);
            // 볼록볼록 쌓은 줄 (스켑 벌통)
            var prof = new List<Vector2> { new Vector2(0f, 0f) };
            int rows = 7; float hTot = 3.9f;
            for (int i = 0; i <= rows * 4; i++)
            {
                float u = i / (float)(rows * 4), y = u * hTot;
                float baseR = 2.65f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(u, 2.2f))) + 0.05f;
                float bump = 0.13f * Mathf.Sin(Mathf.PI * Mathf.Repeat(u * rows, 1f));
                prof.Add(new Vector2(Mathf.Max(0.02f, baseR + bump * (1f - u * 0.6f)), y));
            }
            prof[0] = new Vector2(2.5f, 0f);
            prof.Add(new Vector2(0f, hTot + 0.02f));
            var pa = prof.ToArray();
            O(Geo.Lathe("bd2_hive", pa, 44), r, new Vector3(0, Y0 - 0.02f, 0), Vector3.zero, honey, 0.035f, null, "hive");
            // 꼭대기 꿀 + 흘러내림
            float topY = Y0 + hTot * 0.78f;
            O(Geo.Lathe("bd2_hive_honey", Geo.Dome(RAt(pa, hTot * 0.78f) + 0.12f, hTot * 0.24f, 8), 36), r, new Vector3(0, topY, 0), Vector3.zero, drip, 0.025f, drip * 0.2f, "honey");
            float[] da = { 15f, 60f, 110f, -30f, -80f, 150f, -140f };
            for (int i = 0; i < da.Length; i++)
            {
                float a = da[i], len = 0.5f + (i % 3) * 0.3f;
                Vector3 top = OnSurf(pa, Y0, a, hTot * 0.79f, 0.08f);
                Vector3 bot = OnSurf(pa, Y0, a, hTot * 0.79f - len, 0.08f);
                O(Geo.Tube("bd2_hive_drip" + i, new[] { top, (top + bot) / 2f, bot }, k => Mathf.Lerp(0.14f, 0.1f, k), 6), r, Vector3.zero, Vector3.zero, drip, 0.012f, drip * 0.2f, "drip");
                P(PrimitiveType.Sphere, r, bot, Vector3.one * 0.26f, drip, 0.01f, drip * 0.2f, "drop");
            }
            // 문 + 창
            Door(r, new Vector3(0, Y0 - 0.02f, RAt(pa, 0.8f) - 0.05f), 0f, 0.6f, 1.55f, H(0xa86a3e), true);
            Window(r, OnSurf(pa, Y0, 0f, 2.25f, 0.06f), Normal(pa, 0f, 2.25f).eulerAngles, 0.33f, honeyD, H(0xfff2a0), true);
            // 꿀벌 두 마리가 빙빙
            for (int b = 0; b < 2; b++)
            {
                var bee = Geo.Node(r, "bee", Vector3.zero);
                var body = Geo.Node(bee, "bee_body", Vector3.zero);
                P(PrimitiveType.Sphere, body, Vector3.zero, new Vector3(0.32f, 0.28f, 0.42f), H(0xffd23c), 0.012f, null, "bee_b");
                for (int k = -1; k <= 1; k += 2) P(PrimitiveType.Cylinder, body, new Vector3(0, 0, k * 0.07f), new Vector3(0.3f, 0.025f, 0.3f), H(0x3a2a20), 0f, null, "bee_stripe").transform.localRotation = Quaternion.Euler(90f, 0, 0);
                P(PrimitiveType.Sphere, body, new Vector3(0, 0.02f, 0.2f), Vector3.one * 0.2f, H(0x3a2a20), 0.008f, null, "bee_head");
                var wings = new List<Transform>();
                for (int s = -1; s <= 1; s += 2)
                    wings.Add(P(PrimitiveType.Sphere, body, new Vector3(s * 0.15f, 0.17f, -0.02f), new Vector3(0.25f, 0.04f, 0.18f), H(0xeaf8ff), 0.006f, null, "bee_wing").transform);
                float rad = 2.9f + b * 0.4f, hgt = Y0 + 3.4f + b * 0.9f, sp = b == 0 ? 0.9f : -0.7f, off = b * 2.6f;
                acts.Add(t =>
                {
                    if (bee == null) return;
                    float a = (t + ph) * sp + off;
                    bee.localPosition = new Vector3(Mathf.Cos(a) * rad, hgt + Mathf.Sin(t * 3.1f + off) * 0.25f, Mathf.Sin(a) * rad);
                    bee.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a) * sp, 0, Mathf.Cos(a) * sp));
                    for (int w = 0; w < wings.Count; w++) if (wings[w] != null) wings[w].localRotation = Quaternion.Euler(0, 0, (w == 0 ? 1 : -1) * Mathf.Sin(t * 40f) * 25f);
                });
            }
            Tanks(r, -2.75f, -2.3f, 1.2f, 2.85f, 2.35f);
            Flag(r, new Vector3(0, Y0 + hTot - 0.05f, 0), 1.1f, acts, ph, 0.7f);
        }

        // ---------- 21. 선물 상자 ----------
        static void Gift(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color dot = H(0xfffaf2), rib = H(0x9ae8e0), ribD = H(0x6ac8c0);
            float w = 3.7f, h = 2.85f, by = Y0 + 0.15f;
            // 상자 (종족색) + 흰 물방울
            Pc(P(PrimitiveType.Cube, r, new Vector3(0, by + h / 2f, 0), new Vector3(w, h, w), Color.white, 0.04f, null, "box"));
            var rnd = new System.Random(5);
            for (int f = 0; f < 4; f++)
            {
                Quaternion q = Quaternion.Euler(0, f * 90f, 0);
                for (int i = 0; i < 7; i++)
                {
                    float x = -1.45f + (float)rnd.NextDouble() * 2.9f, y = 0.35f + (float)rnd.NextDouble() * (h - 0.7f);
                    if (f == 0 && Mathf.Abs(x) < 0.95f) continue; // 문 자리 비움
                    var g = O(Geo.Slab("bd2_gift_dot", Geo.Ellipse(0.19f, 0.19f, 14), 0.03f), r, q * new Vector3(x, 0, w / 2f + 0.005f) + Vector3.up * (by + y), q.eulerAngles, dot, 0f, null, "dot");
                }
            }
            // 뚜껑 (조금 크게, 살짝 비뚤)
            var lid = Geo.Node(r, "lid", new Vector3(0, by + h + 0.25f, 0), new Vector3(0, 0, 3f));
            Pc(P(PrimitiveType.Cube, lid, Vector3.zero, new Vector3(w + 0.35f, 0.55f, w + 0.35f), Color.white, 0.035f, null, "lid"));
            P(PrimitiveType.Cube, lid, Vector3.zero, new Vector3(0.6f, 0.58f, w + 0.4f), rib, 0.012f, null, "ribbon");
            P(PrimitiveType.Cube, lid, Vector3.zero, new Vector3(w + 0.4f, 0.58f, 0.6f), rib, 0.012f, null, "ribbon");
            // 리본 매듭 (고리 둘 + 꼬리 둘), 살짝 통통
            var bow = Geo.Node(lid, "bow", new Vector3(0, 0.3f, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                var loop = O(Geo.Tube("bd2_gift_loop", Geo.Circle(0.55f, 20, 0.4f), k => 0.16f, 8, false, 1f, 1f, true), bow, new Vector3(s * 0.6f, 0.42f, 0), new Vector3(0, 0, s * -25f), rib, 0.015f, null, "bow_loop");
                var tail = Geo.Spline(new[] { Vector3.zero, new Vector3(s * 0.35f, -0.1f, 0.45f), new Vector3(s * 0.55f, -0.25f, 0.95f) }, 4);
                O(Geo.Tube("bd2_gift_tail" + s, tail, k => 0.13f, 6, true, 1.6f, 0.4f), bow, new Vector3(0, 0.1f, 0.15f), Vector3.zero, ribD, 0.012f, null, "bow_tail");
            }
            P(PrimitiveType.Sphere, bow, new Vector3(0, 0.3f, 0), new Vector3(0.48f, 0.4f, 0.4f), rib, 0.015f, null, "bow_knot");
            acts.Add(t => { if (bow != null) bow.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.2f + ph) * 0.04f); });
            // 아래 초록 불빛 줄
            P(PrimitiveType.Cube, r, new Vector3(0, by + 0.22f, 0), new Vector3(w + 0.06f, 0.08f, w + 0.06f), H(0x7dff8a), 0f, H(0x7dff8a) * 0.9f, "glow_strip");
            // 문 + 창
            Door(r, new Vector3(0, by, w / 2f + 0.02f), 0f, 0.55f, 1.5f, H(0xa86a3e), false, H(0xfff6e8));
            Window(r, new Vector3(0, by + 2.2f, w / 2f + 0.05f), Vector3.zero, 0.33f, H(0xfff6e8), H(0xffe98a), true);
            Tanks(r, -2.55f, -1.85f, 1.3f, 2.55f, 1.85f);
        }

        // ---------- 22. 천문대 ----------
        static void Observ(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color wall = H(0xeef0fa), wallD = H(0xc8cce0), navy = H(0x2a3270), navyD = H(0x1a2050), gold = H(0xffd23c), brass = H(0xd8a040);
            float R = 2.35f, h = 2.3f;
            // 아래 띠 (종족색) + 불빛
            Pc(O(Geo.Lathe("bd2_obs_band", new[] { new Vector2(R + 0.22f, 0f), new Vector2(R + 0.25f, 0.6f), new Vector2(R + 0.15f, 0.72f), new Vector2(0f, 0.72f) }, 40), r, new Vector3(0, Y0, 0), Vector3.zero, Color.white, 0.03f, null, "band"));
            GlowRing(r, R + 0.27f, Y0 + 0.32f);
            // 흰 원통 벽 + 이음선
            O(Geo.Lathe("bd2_obs_wall", new[] { new Vector2(R, 0f), new Vector2(R, h), new Vector2(0f, h) }, 40), r, new Vector3(0, Y0 + 0.7f, 0), Vector3.zero, wall, 0.035f, null, "wall");
            O(Geo.Tube("bd2_obs_seam", RingXZ(R + 0.01f, 40), k => 0.03f, 4, false, 1f, 1f, true), r, new Vector3(0, Y0 + 0.7f + h * 0.55f, 0), Vector3.zero, wallD, 0f, null, "seam");
            // 돔 받침 테 (종족색 아님, 남색)
            float dy = Y0 + 0.7f + h;
            P(PrimitiveType.Cylinder, r, new Vector3(0, dy + 0.08f, 0), new Vector3(R * 2f + 0.35f, 0.12f, R * 2f + 0.35f), navyD, 0.02f, null, "dome_ring");
            // 별 그려진 돔 (천천히 좌우로 돌아봄)
            var dome = Geo.Node(r, "dome", new Vector3(0, dy + 0.15f, 0));
            O(Geo.Lathe("bd2_obs_dome", Geo.Dome(R + 0.05f, R * 0.95f, 12), 40), dome, Vector3.zero, Vector3.zero, navy, 0.035f, null, "dome");
            var dp = Geo.Dome(R + 0.05f, R * 0.95f, 12);
            float[][] st = { new[] { 70f, 0.6f }, new[] { 120f, 1.2f }, new[] { -60f, 0.5f }, new[] { -110f, 1.3f }, new[] { 170f, 0.7f }, new[] { -170f, 1.6f }, new[] { 95f, 1.8f }, new[] { -85f, 1.9f }, new[] { 140f, 0.35f }, new[] { -140f, 0.4f } };
            foreach (var s in st)
            {
                var g = O(Geo.Slab("bd2_obs_star", Geo.StarPts(5, 0.16f, 0.07f), 0.03f), dome, OnSurf(dp, 0f, s[0], s[1], 0.01f), Vector3.zero, gold, 0f, gold * 0.4f, "star");
                g.transform.localRotation = Normal(dp, s[0], s[1]);
            }
            // 열린 틈 (앞쪽 위로) + 망원경
            var slit = O(Geo.Slab("bd2_obs_slit", Geo.RoundRect(0.95f, 1.5f, 0.2f, 3), 0.2f), dome, OnSurf(dp, 0f, 0f, 1.35f, 0.02f), Vector3.zero, H(0x0e1230), 0.01f, null, "slit");
            slit.transform.localRotation = Normal(dp, 0f, 1.35f);
            var scope = Geo.Node(dome, "scope", new Vector3(0, 1.3f, 0.6f), new Vector3(-38f, 0, 0));
            O(Geo.Lathe("bd2_obs_scope", new[] { new Vector2(0.28f, 0f), new Vector2(0.3f, 1.4f), new Vector2(0.4f, 1.5f), new Vector2(0.42f, 2.3f), new Vector2(0f, 2.3f) }, 20), scope, Vector3.zero, new Vector3(90f, 0, 0), brass, 0.02f, null, "scope");
            O(Geo.Tube("bd2_obs_scoperim", Geo.Circle(0.42f, 20), k => 0.06f, 5, false, 1f, 1f, true), scope, new Vector3(0, 0, 2.3f), Vector3.zero, H(0xa87028), 0.008f, null, "scope_rim");
            O(Geo.Slab("bd2_obs_lens", Geo.Ellipse(0.36f, 0.36f, 18), 0.04f), scope, new Vector3(0, 0, 2.3f), Vector3.zero, H(0x8ae4ff), 0f, H(0x5ab8e0), "lens");
            acts.Add(t => { if (dome != null) dome.localRotation = Quaternion.Euler(0, Mathf.Sin((t + ph) * 0.35f) * 35f, 0); });
            // 안테나
            P(PrimitiveType.Cylinder, r, new Vector3(-1.2f, dy + 2.2f, -0.6f), new Vector3(0.06f, 0.7f, 0.06f), wallD, 0.01f, null, "antenna");
            P(PrimitiveType.Sphere, r, new Vector3(-1.2f, dy + 2.95f, -0.6f), Vector3.one * 0.16f, wallD, 0.01f, null, "antenna_tip");
            // 문 + 창
            Door(r, new Vector3(0, Y0 + 0.05f, R + 0.18f), 0f, 0.62f, 1.75f, H(0xf4f4fc), true);
            Window(r, new Vector3(-1.55f, Y0 + 1.95f, Mathf.Sqrt(R * R - 1.55f * 1.55f) + 0.04f), new Vector3(0, -41f, 0), 0.34f, H(0x4a5280), H(0xffe98a), true);
            Tanks(r, -2.65f, -2.3f, 1.4f, 2.75f, 2.4f);
        }

        // ---------- 23. 황금 금고 (돔형, 업적) ----------
        static void Vault(Transform r, Color pc, List<System.Action<float>> acts, float ph)
        {
            Ground(r);
            Color gold = H(0xf2c040), goldD = H(0xc8962a), goldL = H(0xffe27a), steel = H(0x9aa0b0);
            Color gEm = gold * 0.12f;
            // 아래 띠 (종족색)
            Pc(O(Geo.Lathe("bd2_vault_band", new[] { new Vector2(2.75f, 0f), new Vector2(2.8f, 0.45f), new Vector2(2.7f, 0.6f), new Vector2(0f, 0.6f) }, 44), r, new Vector3(0, Y0, 0), Vector3.zero, Color.white, 0.03f, null, "band"));
            // 종 모양 금 돔
            var prof = new[] { new Vector2(2.55f, 0f), new Vector2(2.6f, 1.4f), new Vector2(2.4f, 2.7f), new Vector2(1.75f, 3.65f), new Vector2(0.75f, 4.1f), new Vector2(0f, 4.18f) };
            float vy = Y0 + 0.55f;
            O(Geo.Lathe("bd2_vault", prof, 48), r, new Vector3(0, vy, 0), Vector3.zero, gold, 0.035f, gEm, "vault");
            // 세로 띠 + 리벳
            for (int i = 0; i < 8; i++)
            {
                float a = 22.5f + i * 45f;
                var pts = new List<Vector3>();
                for (int k = 0; k <= 9; k++) pts.Add(OnSurf(prof, vy, a, 0.05f + k * 0.41f, 0.02f));
                O(Geo.Tube("bd2_vault_rib" + i, pts.ToArray(), k => 0.07f, 5), r, Vector3.zero, Vector3.zero, goldD, 0.006f, null, "rib");
                for (int k = 1; k < 9; k += 2) P(PrimitiveType.Sphere, r, OnSurf(prof, vy, a, 0.05f + k * 0.41f, 0.08f), Vector3.one * 0.12f, goldL, 0.004f, null, "rivet");
            }
            foreach (float y in new[] { 1.2f, 2.6f })
                O(Geo.Tube("bd2_vault_ring" + y, RingXZ(RAt(prof, y) + 0.02f, 44), k => 0.06f, 5, false, 1f, 1f, true), r, new Vector3(0, vy + y, 0), Vector3.zero, goldD, 0.006f, null, "ring");
            // 꼭대기 손잡이
            P(PrimitiveType.Cylinder, r, new Vector3(0, vy + 4.25f, 0), new Vector3(0.3f, 0.15f, 0.3f), goldD, 0.01f, null, "knob_base");
            P(PrimitiveType.Sphere, r, new Vector3(0, vy + 4.55f, 0), Vector3.one * 0.35f, goldL, 0.01f, goldL * 0.3f, "knob");
            // 금고 문 (둥근 두꺼운 문 + 경첩 + 돌아가는 손잡이 바퀴)
            float fz = RAt(prof, 1.0f);
            var door = Geo.Node(r, "vault_door", new Vector3(0, vy + 1.05f, fz - 0.05f));
            P(PrimitiveType.Cylinder, door, Vector3.zero, new Vector3(2.1f, 0.12f, 2.1f), goldD, 0.02f, null, "door_rim").transform.localRotation = Quaternion.Euler(90f, 0, 0);
            P(PrimitiveType.Cylinder, door, new Vector3(0, 0, 0.12f), new Vector3(1.8f, 0.1f, 1.8f), gold, 0.02f, gEm, "door_face").transform.localRotation = Quaternion.Euler(90f, 0, 0);
            O(Geo.Tube("bd2_vault_dring", Geo.Circle(0.62f, 28), k => 0.05f, 5, false, 1f, 1f, true), door, new Vector3(0, 0, 0.23f), Vector3.zero, goldD, 0.005f, null, "door_ring");
            for (int i = 0; i < 8; i++) { float a = i * 45f * Mathf.Deg2Rad; P(PrimitiveType.Sphere, door, new Vector3(Mathf.Cos(a) * 0.8f, Mathf.Sin(a) * 0.8f, 0.2f), Vector3.one * 0.1f, goldL, 0.004f, null, "door_bolt"); }
            for (int k = -1; k <= 1; k += 2) P(PrimitiveType.Cube, door, new Vector3(-1.02f, k * 0.45f, 0.08f), new Vector3(0.22f, 0.3f, 0.2f), steel, 0.01f, null, "hinge");
            var wheel = Geo.Node(door, "wheel", new Vector3(0, 0, 0.3f));
            O(Geo.Tube("bd2_vault_wheel", Geo.Circle(0.38f, 24), k => 0.05f, 6, false, 1f, 1f, true), wheel, Vector3.zero, Vector3.zero, steel, 0.008f, null, "wheel_rim");
            for (int i = 0; i < 3; i++)
            {
                var sp = P(PrimitiveType.Cube, wheel, Vector3.zero, new Vector3(0.9f, 0.07f, 0.07f), steel, 0.005f, null, "wheel_spoke");
                sp.transform.localRotation = Quaternion.Euler(0, 0, i * 60f);
            }
            P(PrimitiveType.Sphere, wheel, Vector3.zero, Vector3.one * 0.2f, goldL, 0.005f, null, "wheel_hub");
            acts.Add(t => { if (wheel != null) wheel.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((t + ph) * 0.8f) * 120f); });
            // 둥근 창 (문 위)
            Window(r, OnSurf(prof, vy, 0f, 2.75f, 0.03f), Normal(prof, 0f, 2.75f).eulerAngles, 0.34f, goldD, H(0xfff2a0), true);
            // 바닥 금화 더미 + 보석
            Color[] gems = { H(0x5ce8f0), H(0xff4d6d), H(0x6ee36a), H(0xb27aff) };
            var rnd = new System.Random(11);
            float[][] piles = { new[] { -1.55f, 2.45f, 1f }, new[] { 1.6f, 2.4f, 0.85f }, new[] { 2.4f, 1.3f, 0.6f }, new[] { -2.45f, 1.15f, 0.55f } };
            foreach (var pl in piles)
            {
                int n = (int)(14 * pl[2]);
                for (int i = 0; i < n; i++)
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * 0.45f * pl[2];
                    float y = (1f - d / (0.45f * pl[2] + 0.01f)) * 0.32f * pl[2];
                    var c = P(PrimitiveType.Cylinder, r, new Vector3(pl[0] + Mathf.Cos(ang) * d, Y0 + 0.03f + y, pl[1] + Mathf.Sin(ang) * d), new Vector3(0.26f, 0.03f, 0.26f), gold, 0.004f, gEm * 2f, "coin");
                    c.transform.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 30f - 15f, 0, (float)rnd.NextDouble() * 30f - 15f);
                }
                for (int i = 0; i < 2; i++)
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f;
                    var gm = P(PrimitiveType.Cube, r, new Vector3(pl[0] + Mathf.Cos(ang) * 0.3f, Y0 + 0.15f, pl[1] + Mathf.Sin(ang) * 0.3f), Vector3.one * 0.17f, gems[(int)(rnd.NextDouble() * gems.Length)], 0.006f, null, "gem");
                    gm.transform.localRotation = Quaternion.Euler(45f, (float)rnd.NextDouble() * 90f, 35f);
                }
            }
            // 반짝이 (몇 개가 깜빡)
            var sparks = new List<Transform>();
            Vector3[] sp2 = { new Vector3(-2.3f, Y0 + 3.6f, 0.8f), new Vector3(2.4f, Y0 + 3.0f, 0.6f), new Vector3(1.2f, Y0 + 4.6f, 1.0f), new Vector3(-1.0f, Y0 + 1.0f, 2.8f) };
            foreach (var s in sp2) sparks.Add(O(Geo.Slab("bd2_vault_spark", Geo.StarPts(4, 0.2f, 0.05f), 0.02f), r, s, Vector3.zero, goldL, 0f, goldL * 0.9f, "sparkle").transform);
            acts.Add(t => { for (int i = 0; i < sparks.Count; i++) if (sparks[i] != null) sparks[i].localScale = Vector3.one * Mathf.Max(0f, Mathf.Sin((t + ph) * 2.4f + i * 1.7f)); });
            Tanks(r, -2.75f, -2.35f, 1.3f, 2.9f, 2.45f);
        }
    }
}
