using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 건물 내부 5곳: 유저가 뽑아 온 제미나이 그림(2026-12-06) 분위기대로 다시 꾸밈
    //  광산: 바위 벽 + 나무 버팀목 + 등불 + 벽 속 보석 + 슬롯 드릴 3대 + 레일과 광차
    //  상인 가게: 돌벽돌 + 나무 바닥 + 진열장(보석 병, 금괴) + 계산대(저울, 동전 자루, 종) + 보라 상인 + 네온 시세판
    //  연구소: 금속 패널 + 하늘색 조명 줄 + 큰 뽑기 기계(유리 공 속 무지개 캡슐) + 등급 포스터 + 실험대 + 소환 발판
    //  베팅 라운지: 보라 네온 + 술병 바 + 룰렛 테이블 + 주사위 테이블 + 우승자 화면 + 벨벳 소파
    //  발사 관제실: 회색 패널 + 노랑검정 띠 + 원형 콘솔(큰 빨간 버튼) + 레이더 + 둥근 창 너머 로켓 + 미사일 진열대
    // 좌표: 방 바닥 가운데가 원점, 입구는 -z 벽, 안쪽 벽은 +z
    public static class RoomDecor
    {
        public class Ctx
        {
            public Transform t;
            public float hw, hd, h;
            public List<System.Action<float>> anim;
            public readonly List<Vector3> colls = new List<Vector3>();                       // x, z, 반지름
            public readonly List<KeyValuePair<string, Vector3>> labels = new List<KeyValuePair<string, Vector3>>();
            public System.Func<string, Transform, bool> missile;                              // 미사일 테마 모형 (없으면 기본 로켓)
            public Color trim;
        }

        static Color H(uint h) { return DB.Hex(h); }
        static GameObject B(Ctx c, Vector3 p, Vector3 s, Color col, Color? em = null, float ol = 0.02f, float rotY = 0f)
        {
            var g = Toon.Prim(PrimitiveType.Cube, c.t, p, s, col, ol, em);
            if (rotY != 0f) g.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            return g;
        }
        static GameObject B(Transform t, Vector3 p, Vector3 s, Color col, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Cube, t, p, s, col, ol, em); }
        static GameObject S(Transform t, Vector3 p, Vector3 s, Color col, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Sphere, t, p, s, col, ol, em); }
        static GameObject Cy(Transform t, Vector3 p, Vector3 s, Color col, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Cylinder, t, p, s, col, ol, em); }
        static GameObject Rot(GameObject g, float x, float y, float z) { g.transform.localRotation = Quaternion.Euler(x, y, z); return g; }
        static GameObject M(Mesh m, Transform t, Vector3 p, Vector3 eu, Color col, float ol = 0.02f, Color? em = null) { return Geo.Obj(m, t, p, eu, Vector3.one, col, ol, em); }
        static GameObject M(Mesh m, Transform t, Vector3 p, Vector3 eu, Vector3 sc, Color col, float ol = 0.02f, Color? em = null) { return Geo.Obj(m, t, p, eu, sc, col, ol, em); }
        static void NoShadow(GameObject g) { var r = g.GetComponent<Renderer>(); if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        static void Coll(Ctx c, float x, float z, float r) { c.colls.Add(new Vector3(x, z, r)); }

        static Light PointLight(Transform t, Vector3 p, Color col, float range, float inten, List<System.Action<float>> anim = null, float flicker = 0f)
        {
            var g = new GameObject("lamp_light");
            g.transform.SetParent(t, false);
            g.transform.localPosition = p;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.range = range;
            l.intensity = inten;
            l.shadows = LightShadows.None;
            if (anim != null && flicker > 0f)
            {
                float ph = p.x * 1.7f + p.z;
                anim.Add(T => { if (l != null) l.intensity = inten * (1f - flicker + flicker * (0.6f + 0.4f * Mathf.Sin(T * 7f + ph) * Mathf.Sin(T * 3.1f + ph * 2f))); });
            }
            return l;
        }

        // 투명 유리 (뽑기 기계 유리공, 보석 병, 버튼 덮개)
        static Material glassMat;
        static Material GlassMat()
        {
            if (glassMat != null) return glassMat;
            var sh = Resources.Load<Shader>("DopaminFx");
            if (sh == null) sh = Shader.Find("Dopamin/Fx");
            glassMat = new Material(sh);
            glassMat.SetFloat("_SrcBlend", 5f);  // SrcAlpha
            glassMat.SetFloat("_DstBlend", 10f); // OneMinusSrcAlpha
            glassMat.SetFloat("_Boost", 1f);
            glassMat.renderQueue = 3000;
            return glassMat;
        }
        static GameObject Glass(Transform t, string key, Mesh src, Vector3 p, Vector3 sc, Color tint)
        {
            string k = key + "_glass" + ColorUtility.ToHtmlStringRGBA(tint);
            var m = Object.Instantiate(src);
            m.name = k;
            var cols = new Color[m.vertexCount];
            var nrm = m.normals;
            for (int i = 0; i < cols.Length; i++)
            {
                // 가장자리가 더 진하게 (유리 느낌)
                float rim = nrm.Length == cols.Length ? 1f - Mathf.Abs(nrm[i].z) : 0.5f;
                cols[i] = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(tint.a + rim * 0.25f));
            }
            m.colors = cols;
            var g = new GameObject(k);
            g.transform.SetParent(t, false);
            g.transform.localPosition = p;
            g.transform.localScale = sc;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = GlassMat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        static Mesh unitSphere;
        static Mesh UnitSphere()
        {
            if (unitSphere != null) return unitSphere;
            var prof = new Vector2[17];
            for (int i = 0; i <= 16; i++) { float a = -Mathf.PI / 2f + i / 16f * Mathf.PI; prof[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
            prof[0].x = 0f; prof[16].x = 0f;
            unitSphere = Geo.Lathe("unit_sphere", prof, 28);
            return unitSphere;
        }

        // ---------- 공통 소품 ----------
        static float Hash(float x) { return Mathf.Repeat(Mathf.Sin(x * 127.1f + 311.7f) * 43758.5453f, 1f); }

        static Mesh Boulder(int seed)
        {
            var prof = new Vector2[6];
            for (int i = 0; i < 6; i++) { float a = -Mathf.PI / 2f + i / 5f * Mathf.PI; prof[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.45f); }
            prof[0].x = 0f; prof[5].x = 0f;
            return Geo.Lathe("boulder" + seed, prof, 7, (ang, r, y) =>
            {
                float k = 1f + 0.22f * (Hash(seed * 13f + Mathf.Round(ang * 10f) + y * 7f) - 0.5f);
                return new Vector3(Mathf.Cos(ang) * r * k, y * (1f + 0.15f * (Hash(seed + ang) - 0.5f)), Mathf.Sin(ang) * r * k);
            });
        }
        static GameObject Rock(Transform t, Vector3 p, Vector3 s, Color col, int seed, float ol = 0.03f)
        {
            return M(Boulder(seed % 5), t, p, new Vector3(0, seed * 47f, 0), s, col, ol);
        }

        static void Crystals(Transform t, Vector3 p, Vector3 facing, Color col, int n, float size, int seed)
        {
            var m = Geo.Lathe("crystal", new[] { new Vector2(0.11f, 0f), new Vector2(0.12f, 0.45f), new Vector2(0f, 0.68f) }, 6);
            var root = new GameObject("crystals").transform;
            root.SetParent(t, false);
            root.localPosition = p;
            root.localRotation = Quaternion.FromToRotation(Vector3.up, facing);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.3f + seed, tilt = i == 0 ? 0f : 28f + 12f * Hash(seed + i);
                var g = M(m, root, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (i == 0 ? 0f : 0.12f) * size, new Vector3(Mathf.Cos(a) * tilt, a * 30f, Mathf.Sin(a) * tilt),
                    Vector3.one * size * (i == 0 ? 1.15f : 0.6f + 0.3f * Hash(seed * 3f + i)), Color.Lerp(col, Color.white, 0.25f), 0.012f, col * 0.55f);
                NoShadow(g);
            }
        }

        static void Lantern(Ctx c, Vector3 p, bool bracket, Vector3 wallDir, bool light = true)
        {
            var t = new GameObject("lantern").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            Color brass = H(0x5a4636), glow = H(0xffd890);
            Cy(t, new Vector3(0, 0.42f, 0), new Vector3(0.42f, 0.06f, 0.42f), brass, null, 0.015f);
            M(Geo.Lathe("lantern_cap", Geo.Dome(0.24f, 0.18f, 5), 12), t, new Vector3(0, 0.46f, 0), Vector3.zero, brass, 0.015f);
            M(Geo.Tube("lantern_hook", Geo.Arc(Vector3.zero, 0.08f, 0f, 180f, 8), k => 0.02f, 5), t, new Vector3(0, 0.68f, 0), Vector3.zero, brass, 0.01f);
            Cy(t, Vector3.zero, new Vector3(0.36f, 0.36f, 0.36f), glow, H(0xffb850), 0.01f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                B(t, new Vector3(Mathf.Cos(a) * 0.19f, 0f, Mathf.Sin(a) * 0.19f), new Vector3(0.05f, 0.8f, 0.05f), brass, null, 0.01f);
            }
            Cy(t, new Vector3(0, -0.4f, 0), new Vector3(0.44f, 0.05f, 0.44f), brass, null, 0.015f);
            if (bracket)
            {
                // 벽에서 나온 나무 팔
                Vector3 w = wallDir.normalized;
                float len = 0.9f;
                var arm = B(t, new Vector3(0, 0.82f, 0) + w * len * 0.5f, new Vector3(0.12f, 0.12f, len), H(0x6a4428), null, 0.015f);
                arm.transform.localRotation = Quaternion.LookRotation(w);
                var brace = B(t, new Vector3(0, 0.5f, 0) + w * len * 0.75f, new Vector3(0.1f, 0.1f, 0.6f), H(0x6a4428), null, 0.015f);
                brace.transform.localRotation = Quaternion.LookRotation(w + Vector3.down);
            }
            if (light) PointLight(t, Vector3.zero, H(0xffb868), 9f, 1.6f, c.anim, 0.25f);
        }

        static Mesh crateFrame;
        static void Crate(Ctx c, Vector3 p, float size, float rotY, Color wood)
        {
            if (crateFrame == null)
            {
                var L = new Geo.BoxList();
                float e = 0.5f, w = 0.13f;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        L.Add(new Vector3(sx * e, 0, sz * e), new Vector3(w, 1.02f, w));
                        L.Add(new Vector3(sx * e, sz * e, 0), new Vector3(w, w, 1.02f));
                        L.Add(new Vector3(0, sx * e, sz * e), new Vector3(1.02f, w, w));
                    }
                for (int s = -1; s <= 1; s += 2)
                {
                    L.Add(new Vector3(0, 0, s * 0.51f), new Vector3(1.3f, 0.11f, 0.04f), new Vector3(0, 0, 45f));
                    L.Add(new Vector3(s * 0.51f, 0, 0), new Vector3(0.04f, 0.11f, 1.3f), new Vector3(45f, 0, 0));
                }
                crateFrame = Geo.Boxes("crate_frame", L);
            }
            var t = new GameObject("crate").transform;
            t.SetParent(c.t, false);
            t.localPosition = p + Vector3.up * size * 0.5f;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            t.localScale = Vector3.one * size;
            B(t, Vector3.zero, Vector3.one * 0.97f, wood, null, 0.02f);
            M(crateFrame, t, Vector3.zero, Vector3.zero, wood * 0.72f, 0.012f);
        }

        static void Barrel(Ctx c, Vector3 p, float s, Color wood)
        {
            var prof = new Vector2[7];
            for (int i = 0; i <= 6; i++) { float k = i / 6f; prof[i] = new Vector2(0.42f + 0.08f * Mathf.Sin(k * Mathf.PI), k * 1.2f); }
            var t = new GameObject("barrel").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            t.localScale = Vector3.one * s;
            M(Geo.Lathe("barrel", prof, 16), t, Vector3.zero, Vector3.zero, wood, 0.02f);
            var band = Geo.Lathe("barrel_band", new[] { new Vector2(0.475f, 0f), new Vector2(0.48f, 0.1f) }, 16, null, false);
            M(band, t, new Vector3(0, 0.2f, 0), Vector3.zero, H(0x4a4048), 0.01f);
            M(band, t, new Vector3(0, 0.9f, 0), Vector3.zero, H(0x4a4048), 0.01f);
            Cy(t, new Vector3(0, 1.2f, 0), new Vector3(0.8f, 0.02f, 0.8f), wood * 0.8f, null, 0f);
        }

        static void Pickaxe(Ctx c, Vector3 p, float rotY)
        {
            var t = new GameObject("pickaxe").transform;
            t.SetParent(c.t, false);
            t.localPosition = p + Vector3.up * 0.08f;
            t.localRotation = Quaternion.Euler(0, rotY, 90f);
            Cy(t, new Vector3(0, 0, 0), new Vector3(0.09f, 0.6f, 0.09f), H(0x8a5a32), null, 0.012f);
            M(Geo.Tube("pick_head", Geo.Arc(new Vector3(0, 0.25f, 0), 0.55f, 55f, 125f, 10), k => Mathf.Lerp(0.07f, 0.02f, Mathf.Abs(k - 0.5f) * 2f), 6), t, new Vector3(0, -0.2f, 0), Vector3.zero, H(0x8a8a96), 0.012f);
        }

        // ---------- 방 껍데기 (바닥/벽/천장) ----------
        public enum Style { Mine, Shop, Lab, Lounge, Launch }

        public static void Shell(Ctx c, Style st)
        {
            float hw = c.hw, hd = c.hd, h = c.h, W = hw * 2f, D = hd * 2f;
            Color floor, wall, ceil;
            switch (st)
            {
                case Style.Mine: floor = H(0x6a4630); wall = H(0x5c3c2a); ceil = H(0x2e1e16); break;
                case Style.Shop: floor = H(0x7a5232); wall = H(0x4e4038); ceil = H(0x3a2618); break;
                case Style.Lab: floor = H(0x4e4a5c); wall = H(0x7a7488); ceil = H(0x3a3648); break;
                case Style.Lounge: floor = H(0x32244e); wall = H(0x4a3068); ceil = H(0x1e1430); break;
                default: floor = H(0x5a5e68); wall = H(0x8a8478); ceil = H(0x34343c); break;
            }
            System.Action<Vector3, Vector3, Color> Wl = (p, s, col) => NoShadow(B(c, p, s, col, null, 0.02f));
            Wl(new Vector3(0, -0.25f, 0), new Vector3(W + 1, 0.5f, D + 1), floor);
            Wl(new Vector3(0, h + 0.25f, 0), new Vector3(W + 1, 0.5f, D + 1), ceil);
            Wl(new Vector3(0, h / 2, hd + 0.25f), new Vector3(W + 1, h, 0.5f), wall);
            Wl(new Vector3(-hw - 0.25f, h / 2, 0), new Vector3(0.5f, h, D + 1), wall * 0.92f);
            Wl(new Vector3(hw + 0.25f, h / 2, 0), new Vector3(0.5f, h, D + 1), wall * 0.92f);
            Wl(new Vector3(0, h / 2, -hd - 0.25f), new Vector3(W + 1, h, 0.5f), wall * 0.85f);

            switch (st)
            {
                case Style.Mine: MineShell(c, floor, wall); break;
                case Style.Shop: ShopShell(c, floor, wall); break;
                case Style.Lab: LabShell(c, floor, wall); break;
                case Style.Lounge: LoungeShell(c, floor, wall); break;
                default: LaunchShell(c, floor, wall); break;
            }
        }

        static void MineShell(Ctx c, Color floor, Color wall)
        {
            float hw = c.hw, hd = c.hd, h = c.h;
            // 흙바닥 얼룩, 자갈
            for (int i = 0; i < 9; i++)
                NoShadow(Cy(c.t, new Vector3(-10f + i * 2.6f, 0.01f, -6f + Hash(i) * 13f), new Vector3(3f + Hash(i + 3) * 2f, 0.01f, 2f + Hash(i + 7) * 2f), floor * (Hash(i + 1) > 0.5f ? 1.12f : 0.9f), null, 0f));
            for (int i = 0; i < 26; i++)
                Rock(c.t, new Vector3(-12f + Hash(i * 3) * 24f, 0.05f, -9f + Hash(i * 5 + 1) * 18f), Vector3.one * (0.15f + Hash(i) * 0.2f), floor * 1.25f, i, 0.01f);
            // 울퉁불퉁 바위 벽: 큰 돌덩이를 벽에 박음
            int k = 0;
            for (int side = 0; side < 3; side++)
                for (int i = 0; i < 9; i++)
                    for (int row = 0; row < 3; row++)
                    {
                        k++;
                        float u = (i + 0.5f) / 9f + (row % 2) * 0.05f, y = 1f + row * 2.6f + Hash(k) * 0.6f;
                        Vector3 p, s;
                        float sz = 2.6f + Hash(k * 7) * 1.2f;
                        if (side == 0) { p = new Vector3(-hw + u * hw * 2f, y, hd - 0.15f); s = new Vector3(sz, sz * 0.9f, 1.1f); }
                        else { float sx = side == 1 ? -1 : 1; p = new Vector3(sx * (hw - 0.15f), y, -hd + u * hd * 2f); s = new Vector3(1.1f, sz * 0.9f, sz); }
                        var g = Rock(c.t, p, s, wall * (0.85f + Hash(k * 3) * 0.3f), k, 0.02f);
                        NoShadow(g);
                    }
            // 나무 버팀목: 기둥 + 위 들보 + 천장 들보
            Color wood = H(0x7a4e2c), woodD = H(0x5a3620);
            float[] zs = { -6.5f, 0f, 6.5f };
            foreach (var z in zs)
                for (int s = -1; s <= 1; s += 2)
                {
                    B(c, new Vector3(s * (hw - 0.6f), h / 2f, z), new Vector3(0.6f, h, 0.6f), wood, null, 0.02f);
                    var br = B(c, new Vector3(s * (hw - 1.2f), h - 1.1f, z), new Vector3(0.3f, 1.6f, 0.3f), woodD, null, 0.015f);
                    br.transform.localRotation = Quaternion.Euler(0, 0, s * 45f);
                }
            foreach (var z in zs) B(c, new Vector3(0, h - 0.4f, z), new Vector3(hw * 2f, 0.6f, 0.6f), wood, null, 0.02f);
            for (int s = -1; s <= 1; s += 2) B(c, new Vector3(s * (hw - 0.6f), h - 0.4f, 0), new Vector3(0.6f, 0.55f, hd * 2f), woodD, null, 0.02f);
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                float x = i * 5.2f;
                B(c, new Vector3(x, h / 2f, hd - 0.7f), new Vector3(0.6f, h, 0.6f), wood, null, 0.02f);
            }
            B(c, new Vector3(0, h - 0.4f, hd - 0.7f), new Vector3(hw * 2f, 0.6f, 0.6f), woodD, null, 0.02f);
        }

        static void ShopShell(Ctx c, Color floor, Color wall)
        {
            float hw = c.hw, hd = c.hd, h = c.h;
            // 나무 판자 바닥 (두 가지 색 번갈아)
            var A = new Geo.BoxList(); var Bb = new Geo.BoxList();
            int row = 0;
            for (float z = -hd + 0.45f; z < hd; z += 0.9f, row++)
            {
                float x = -hw + (row % 3) * 1.4f - 2f;
                int n = 0;
                while (x < hw)
                {
                    float len = 3f + Hash(row * 7 + n) * 2.5f, x1 = Mathf.Min(hw, x + len), x0 = Mathf.Max(-hw, x);
                    if (x1 - x0 > 0.2f) ((n + row) % 2 == 0 ? A : Bb).Add(new Vector3((x0 + x1) / 2f, 0.02f, z), new Vector3(x1 - x0 - 0.06f, 0.06f, 0.84f));
                    x += len; n++;
                }
            }
            NoShadow(M(Geo.Boxes("shop_plankA", A), c.t, Vector3.zero, Vector3.zero, floor * 1.12f, 0f));
            NoShadow(M(Geo.Boxes("shop_plankB", Bb), c.t, Vector3.zero, Vector3.zero, floor * 0.96f, 0f));
            // 돌벽돌 벽
            var b1 = new Geo.BoxList(); var b2 = new Geo.BoxList();
            float bw = 1.5f, bh = 0.7f;
            for (int side = 0; side < 3; side++)
            {
                float len = side == 0 ? hw * 2f : hd * 2f;
                int r = 0;
                for (float y = bh / 2f; y < h; y += bh, r++)
                {
                    int n = 0;
                    for (float u = -len / 2f - (r % 2) * bw / 2f; u < len / 2f; u += bw, n++)
                    {
                        float u0 = Mathf.Max(-len / 2f, u), u1 = Mathf.Min(len / 2f, u + bw);
                        if (u1 - u0 < 0.15f) continue;
                        float m = (u0 + u1) / 2f, wdt = u1 - u0 - 0.08f;
                        Vector3 p, s;
                        if (side == 0) { p = new Vector3(m, y, hd - 0.06f); s = new Vector3(wdt, bh - 0.08f, 0.14f); }
                        else { float sx = side == 1 ? -1 : 1; p = new Vector3(sx * (hw - 0.06f), y, m); s = new Vector3(0.14f, bh - 0.08f, wdt); }
                        (Hash(side * 100 + r * 17 + n) > 0.45f ? b1 : b2).Add(p, s);
                    }
                }
            }
            NoShadow(M(Geo.Boxes("shop_brick1", b1), c.t, Vector3.zero, Vector3.zero, H(0x9a8670), 0f));
            NoShadow(M(Geo.Boxes("shop_brick2", b2), c.t, Vector3.zero, Vector3.zero, H(0x86735e), 0f));
            // 나무 기둥 + 위 들보
            Color wood = H(0x6e4426);
            float[] xs = { -hw + 0.4f, -4.5f, 4.5f, hw - 0.4f };
            foreach (var x in xs) B(c, new Vector3(x, h / 2f, hd - 0.4f), new Vector3(0.7f, h, 0.7f), wood, null, 0.02f);
            for (int s = -1; s <= 1; s += 2) { B(c, new Vector3(s * (hw - 0.4f), h / 2f, 0), new Vector3(0.7f, h, 0.7f), wood, null, 0.02f); B(c, new Vector3(s * (hw - 0.4f), h / 2f, -hd + 0.4f), new Vector3(0.7f, h, 0.7f), wood, null, 0.02f); }
            B(c, new Vector3(0, h - 0.35f, hd - 0.4f), new Vector3(hw * 2f, 0.6f, 0.75f), wood * 0.85f, null, 0.02f);
            for (int s = -1; s <= 1; s += 2) B(c, new Vector3(s * (hw - 0.4f), h - 0.35f, 0), new Vector3(0.75f, 0.6f, hd * 2f), wood * 0.85f, null, 0.02f);
            for (int i = -2; i <= 2; i++) B(c, new Vector3(i * 5.2f, h - 0.3f, 0), new Vector3(0.5f, 0.5f, hd * 2f), wood * 0.75f, null, 0.02f);
            // 바닥 아래 띠
            B(c, new Vector3(0, 0.3f, hd - 0.2f), new Vector3(hw * 2f, 0.6f, 0.25f), wood * 0.8f, null, 0.015f);
        }

        static void LabShell(Ctx c, Color floor, Color wall)
        {
            float hw = c.hw, hd = c.hd, h = c.h;
            Color cyan = H(0x6ff0ff);
            // 금속 타일 바닥 (틈이 어둡게)
            var A = new Geo.BoxList();
            float ts = 2.9f;
            for (float x = -hw + ts / 2f; x < hw; x += ts)
                for (float z = -hd + ts / 2f; z < hd; z += ts)
                    A.Add(new Vector3(x, 0.03f, z), new Vector3(ts - 0.12f, 0.06f, ts - 0.12f));
            NoShadow(M(Geo.Boxes("lab_tiles", A), c.t, Vector3.zero, Vector3.zero, floor * 1.25f, 0f));
            // 바닥 빛줄 (가장자리 + 기계 둘레)
            var L = new Geo.BoxList();
            for (int s = -1; s <= 1; s += 2)
            {
                L.Add(new Vector3(s * (hw - 1.2f), 0.07f, 0), new Vector3(0.12f, 0.03f, hd * 1.5f));
                L.Add(new Vector3(s * 3.4f, 0.07f, 4f), new Vector3(0.12f, 0.03f, 4.5f));
                L.Add(new Vector3(0, 0.07f, 4f + s * 3.4f), new Vector3(4.5f, 0.03f, 0.12f));
            }
            L.Add(new Vector3(0, 0.07f, -hd + 2.2f), new Vector3(hw * 1.2f, 0.03f, 0.12f));
            NoShadow(M(Geo.Boxes("lab_floor_lines", L), c.t, Vector3.zero, Vector3.zero, cyan, 0f, cyan * 0.9f));
            // 벽 패널 (밝은 판 + 어두운 틈) 과 위아래 빛줄
            var P = new Geo.BoxList();
            for (int side = 0; side < 3; side++)
            {
                float len = side == 0 ? hw * 2f : hd * 2f;
                for (float u = -len / 2f + 1.6f; u < len / 2f; u += 3.2f)
                    for (int r = 0; r < 2; r++)
                    {
                        float y = 1.9f + r * 3.6f;
                        if (side == 0) P.Add(new Vector3(u, y, hd - 0.06f), new Vector3(3f, 3.4f, 0.12f));
                        else { float sx = side == 1 ? -1 : 1; P.Add(new Vector3(sx * (hw - 0.06f), y, u), new Vector3(0.12f, 3.4f, 3f)); }
                    }
            }
            NoShadow(M(Geo.Boxes("lab_panels", P), c.t, Vector3.zero, Vector3.zero, wall * 1.15f, 0f));
            var S = new Geo.BoxList();
            S.Add(new Vector3(0, h - 0.6f, hd - 0.15f), new Vector3(hw * 2f, 0.12f, 0.1f));
            S.Add(new Vector3(0, 0.25f, hd - 0.15f), new Vector3(hw * 2f, 0.1f, 0.1f));
            for (int s = -1; s <= 1; s += 2) { S.Add(new Vector3(s * (hw - 0.15f), h - 0.6f, 0), new Vector3(0.1f, 0.12f, hd * 2f)); S.Add(new Vector3(s * (hw - 0.15f), 0.25f, 0), new Vector3(0.1f, 0.1f, hd * 2f)); }
            for (int i = -1; i <= 1; i++) S.Add(new Vector3(i * 7f, h - 0.05f, 0), new Vector3(0.5f, 0.1f, hd * 1.6f));
            NoShadow(M(Geo.Boxes("lab_strips", S), c.t, Vector3.zero, Vector3.zero, cyan, 0f, cyan * 0.85f));
            PointLight(c.t, new Vector3(-7f, h - 1.5f, 2f), H(0x8ff4ff), 12f, 1.1f);
            PointLight(c.t, new Vector3(7f, h - 1.5f, 2f), H(0x8ff4ff), 12f, 1.1f);
        }

        static void LoungeShell(Ctx c, Color floor, Color wall)
        {
            float hw = c.hw, hd = c.hd, h = c.h;
            Color pink = H(0xff7ae0);
            var A = new Geo.BoxList();
            float ts = 3.2f;
            for (float x = -hw + ts / 2f; x < hw; x += ts)
                for (float z = -hd + ts / 2f; z < hd; z += ts)
                    A.Add(new Vector3(x, 0.03f, z), new Vector3(ts - 0.14f, 0.06f, ts - 0.14f));
            NoShadow(M(Geo.Boxes("lounge_tiles", A), c.t, Vector3.zero, Vector3.zero, floor * 1.35f, 0f));
            // 바닥 네온 줄
            var L = new Geo.BoxList();
            for (int s = -1; s <= 1; s += 2) { L.Add(new Vector3(s * (hw - 0.8f), 0.08f, 0), new Vector3(0.14f, 0.03f, hd * 1.8f)); }
            L.Add(new Vector3(0, 0.08f, -hd + 0.8f), new Vector3(hw * 1.8f, 0.03f, 0.14f));
            L.Add(new Vector3(-4f, 0.08f, 3.6f), new Vector3(10f, 0.03f, 0.12f));
            L.Add(new Vector3(4.4f, 0.08f, -3.6f), new Vector3(9f, 0.03f, 0.12f));
            NoShadow(M(Geo.Boxes("lounge_neon_floor", L), c.t, Vector3.zero, Vector3.zero, pink, 0f, pink * 0.9f));
            // 푹신한 벽 판
            var P = new Geo.BoxList();
            for (int side = 0; side < 3; side++)
            {
                float len = side == 0 ? hw * 2f : hd * 2f;
                for (float u = -len / 2f + 1.4f; u < len / 2f; u += 2.8f)
                {
                    if (side == 0) P.Add(new Vector3(u, 3.2f, hd - 0.1f), new Vector3(2.5f, 5.4f, 0.2f));
                    else { float sx = side == 1 ? -1 : 1; P.Add(new Vector3(sx * (hw - 0.1f), 3.2f, u), new Vector3(0.2f, 5.4f, 2.5f)); }
                }
            }
            NoShadow(M(Geo.Boxes("lounge_panels", P), c.t, Vector3.zero, Vector3.zero, wall * 1.2f, 0.01f));
            var S = new Geo.BoxList();
            S.Add(new Vector3(0, 6.3f, hd - 0.2f), new Vector3(hw * 2f, 0.12f, 0.12f));
            for (int s = -1; s <= 1; s += 2) S.Add(new Vector3(s * (hw - 0.2f), 6.3f, 0), new Vector3(0.12f, 0.12f, hd * 2f));
            NoShadow(M(Geo.Boxes("lounge_neon_wall", S), c.t, Vector3.zero, Vector3.zero, H(0xd890ff), 0f, H(0xb070ff)));
            PointLight(c.t, new Vector3(-6f, 5.5f, 3f), H(0xff70d0), 13f, 1.3f);
            PointLight(c.t, new Vector3(6f, 5.5f, 1f), H(0xa070ff), 13f, 1.3f);
        }

        static void LaunchShell(Ctx c, Color floor, Color wall)
        {
            float hw = c.hw, hd = c.hd, h = c.h;
            // 큰 바닥 판 + 빛 줄
            var A = new Geo.BoxList(); var Lt = new Geo.BoxList();
            float ts = 4.2f;
            for (float x = -hw + ts / 2f + 0.6f; x < hw - 0.6f; x += ts)
                for (float z = -hd + ts / 2f + 0.6f; z < hd - 0.6f; z += ts)
                {
                    A.Add(new Vector3(x, 0.03f, z), new Vector3(ts - 0.16f, 0.06f, ts - 0.16f));
                    if (Hash(x * 3f + z) > 0.55f) Lt.Add(new Vector3(x, 0.07f, z + ts * 0.3f), new Vector3(ts * 0.5f, 0.03f, 0.14f));
                }
            NoShadow(M(Geo.Boxes("launch_tiles", A), c.t, Vector3.zero, Vector3.zero, floor * 1.18f, 0f));
            NoShadow(M(Geo.Boxes("launch_lights", Lt), c.t, Vector3.zero, Vector3.zero, H(0xeafff0), 0f, H(0xb0ffd0)));
            // 노랑검정 경고 띠
            var Y = new Geo.BoxList(); var K = new Geo.BoxList();
            int n = 0;
            for (float u = -hw; u < hw; u += 0.7f, n++)
            {
                (n % 2 == 0 ? Y : K).Add(new Vector3(u + 0.35f, 0.05f, hd - 0.3f), new Vector3(0.7f, 0.04f, 0.5f));
                (n % 2 == 0 ? Y : K).Add(new Vector3(u + 0.35f, 0.05f, -hd + 0.3f), new Vector3(0.7f, 0.04f, 0.5f));
            }
            n = 0;
            for (float u = -hd; u < hd; u += 0.7f, n++)
                for (int s = -1; s <= 1; s += 2) (n % 2 == 0 ? Y : K).Add(new Vector3(s * (hw - 0.3f), 0.05f, u + 0.35f), new Vector3(0.5f, 0.04f, 0.7f));
            NoShadow(M(Geo.Boxes("launch_hazY", Y), c.t, Vector3.zero, Vector3.zero, H(0xf2c230), 0f));
            NoShadow(M(Geo.Boxes("launch_hazK", K), c.t, Vector3.zero, Vector3.zero, H(0x2a2a30), 0f));
            // 벽: 아래는 어두운 판, 위는 베이지 판넬
            var P = new Geo.BoxList(); var Dk = new Geo.BoxList();
            for (int side = 0; side < 3; side++)
            {
                float len = side == 0 ? hw * 2f : hd * 2f;
                for (float u = -len / 2f + 1.75f; u < len / 2f; u += 3.5f)
                {
                    if (side == 0) { if (Mathf.Abs(u - 6.6f) > 3f) P.Add(new Vector3(u, 4.8f, hd - 0.08f), new Vector3(3.3f, 5.6f, 0.16f)); Dk.Add(new Vector3(u, 0.9f, hd - 0.1f), new Vector3(3.3f, 1.6f, 0.2f)); }
                    else
                    {
                        float sx = side == 1 ? -1 : 1;
                        P.Add(new Vector3(sx * (hw - 0.08f), 4.8f, u), new Vector3(0.16f, 5.6f, 3.3f));
                        Dk.Add(new Vector3(sx * (hw - 0.1f), 0.9f, u), new Vector3(0.2f, 1.6f, 3.3f));
                    }
                }
            }
            NoShadow(M(Geo.Boxes("launch_panels", P), c.t, Vector3.zero, Vector3.zero, wall * 1.1f, 0.01f));
            NoShadow(M(Geo.Boxes("launch_lower", Dk), c.t, Vector3.zero, Vector3.zero, H(0x6a5e52), 0.01f));
            PointLight(c.t, new Vector3(0, h - 1.2f, 0), H(0xf0f4ff), 16f, 0.9f);
        }

        // =====================================================================
        // 광산
        // =====================================================================
        static readonly Color[] SymCols = { H(0xd88a4a), H(0xdcdcec), H(0xffc93c), H(0x4a8aff), H(0x3ad87a), H(0xb0f4ff), H(0xff5a8a), H(0xb070ff) };

        public static void Mine(Ctx c)
        {
            float hw = c.hw, hd = c.hd;
            for (int i = 0; i < 3; i++) SlotDrill(c, new Vector3((i - 1) * 7.5f, 0, hd - 3.4f), i);
            c.labels.Add(new KeyValuePair<string, Vector3>(L.T("슬롯 드릴"), new Vector3(0, 6.6f, hd - 3.4f)));
            // 벽 속 보석
            Crystals(c.t, new Vector3(-10.5f, 5.2f, hd - 0.6f), Vector3.back + Vector3.up * 0.3f, H(0x4aa8ff), 5, 1.1f, 1);
            Crystals(c.t, new Vector3(-4.2f, 6.2f, hd - 0.6f), Vector3.back + Vector3.up * 0.4f, H(0x3ae07a), 4, 1f, 2);
            Crystals(c.t, new Vector3(3.8f, 6.6f, hd - 0.6f), Vector3.back + Vector3.right * 0.3f, H(0xeef2ff), 4, 0.9f, 3);
            Crystals(c.t, new Vector3(10.8f, 5.6f, hd - 0.6f), Vector3.back + Vector3.left * 0.3f, H(0xb05aff), 5, 1.1f, 4);
            Crystals(c.t, new Vector3(-hw + 0.6f, 3.4f, -2.6f), Vector3.right + Vector3.up * 0.3f, H(0x6ad8ff), 5, 1.2f, 5);
            Crystals(c.t, new Vector3(hw - 0.6f, 4.2f, 3f), Vector3.left + Vector3.up * 0.2f, H(0xffc83a), 5, 1.1f, 6);
            Crystals(c.t, new Vector3(hw - 0.6f, 2.4f, -4.5f), Vector3.left, H(0xff5a8a), 3, 0.9f, 7);
            // 등불 (벽 기둥에)
            for (int s = -1; s <= 1; s += 2)
            {
                Lantern(c, new Vector3(s * (hw - 1.6f), 4.3f, -3.2f), true, new Vector3(s, 0, 0));
                Lantern(c, new Vector3(s * (hw - 1.6f), 4.3f, 3.2f), true, new Vector3(s, 0, 0));
                Lantern(c, new Vector3(s * 3.75f, 5.6f, hd - 1.8f), true, Vector3.forward, true);
            }
            // 나무 상자, 통 (왼쪽 앞, 오른쪽 구석)
            Color wood = H(0x9a6a3e);
            Crate(c, new Vector3(-10.6f, 0, 1.6f), 1.6f, 8f, wood);
            Crate(c, new Vector3(-10.4f, 1.6f, 1.7f), 1.2f, -12f, wood * 1.05f);
            Crate(c, new Vector3(-8.6f, 0, 2.8f), 1.3f, 25f, wood * 0.95f);
            Crate(c, new Vector3(-10.9f, 0, -0.6f), 1.2f, -5f, wood);
            Barrel(c, new Vector3(-11.4f, 0, 4.4f), 1.2f, H(0x8a5a32));
            Barrel(c, new Vector3(-8.2f, 0, 4.9f), 1f, H(0x8a5a32));
            Barrel(c, new Vector3(-6.4f, 0, 5.6f), 0.85f, H(0x7a4e2a));
            Crate(c, new Vector3(10.8f, 0, -6.2f), 1.5f, 12f, wood);
            Crate(c, new Vector3(9.2f, 0, -7f), 1.1f, -20f, wood * 0.95f);
            Barrel(c, new Vector3(11.3f, 0, -3.8f), 1.1f, H(0x8a5a32));
            Coll(c, -10.4f, 1.8f, 1.6f); Coll(c, -8.6f, 2.8f, 1f); Coll(c, -10.9f, -0.6f, 0.9f); Coll(c, -11.4f, 4.4f, 0.8f); Coll(c, -8.2f, 4.9f, 0.7f);
            Coll(c, 10.6f, -6.4f, 1.4f); Coll(c, 11.3f, -3.8f, 0.8f);
            // 상자 위 광석 덩이
            for (int i = 0; i < 4; i++) S(c.t, new Vector3(-10.4f + (i % 2) * 0.35f - 0.15f, 2.95f, 1.6f + (i / 2) * 0.35f), Vector3.one * 0.3f, SymCols[i + 1], SymCols[i + 1] * 0.3f, 0.01f);
            Pickaxe(c, new Vector3(-6.5f, 0, -1.2f), 30f);
            Pickaxe(c, new Vector3(7.5f, 0, -6.4f), -60f);
            // 레일 + 광차 (천천히 왔다 갔다)
            var path = new List<Vector3>();
            for (float x = -hw + 0.8f; x <= hw - 0.8f; x += 0.8f) path.Add(new Vector3(x, 0.1f, RailZ(x)));
            for (int s = -1; s <= 1; s += 2)
            {
                var rp = new Vector3[path.Count];
                for (int i = 0; i < rp.Length; i++) rp[i] = path[i] + new Vector3(0, 0.08f, s * 0.5f);
                M(Geo.Tube("rail" + s, rp, k => 0.07f, 6, true, 1f, 1f), c.t, Vector3.zero, Vector3.zero, H(0x9a9aa8), 0.01f);
            }
            var ties = new Geo.BoxList();
            for (float x = -hw + 1f; x < hw - 0.8f; x += 0.9f)
            {
                float dz = (RailZ(x + 0.1f) - RailZ(x - 0.1f)) / 0.2f;
                ties.Add(new Vector3(x, 0.06f, RailZ(x)), new Vector3(0.28f, 0.1f, 1.5f), -Mathf.Atan(dz) * Mathf.Rad2Deg);
            }
            M(Geo.Boxes("rail_ties", ties), c.t, Vector3.zero, Vector3.zero, H(0x6a4428), 0.01f);
            var cart = new GameObject("minecart").transform;
            cart.SetParent(c.t, false);
            var bodyM = Geo.Wedge("cart_body", 1.5f, 0.9f, 1.0f, 1.3f);
            M(bodyM, cart, new Vector3(0, 0.38f, 0), new Vector3(0, 90f, 180f), new Vector3(1f, 1f, 1f), H(0x6a6a78), 0.015f).transform.localPosition = new Vector3(0, 1.28f, 0);
            B(cart, new Vector3(0, 1.3f, 0), new Vector3(1.75f, 0.12f, 1.5f), H(0x8a5a32), null, 0.012f);
            for (int i = 0; i < 6; i++) Rock(cart, new Vector3(-0.4f + (i % 3) * 0.4f, 1.3f + (i / 3) * 0.12f, -0.25f + (i / 3) * 0.4f), Vector3.one * 0.45f, H(0x5a4a44), i + 3, 0.01f);
            S(cart, new Vector3(0.2f, 1.6f, 0.1f), Vector3.one * 0.25f, SymCols[2], SymCols[2] * 0.35f, 0.01f);
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2)
                    Rot(Cy(cart, new Vector3(f * 0.55f, 0.3f, s * 0.5f), new Vector3(0.45f, 0.06f, 0.45f), H(0x3a3a44), null, 0.01f), 90, 0, 0);
            float cx0 = -7f, cx1 = 7f;
            c.anim.Add(T =>
            {
                if (cart == null) return;
                float u = Mathf.PingPong(T * 0.06f, 1f), s = Mathf.SmoothStep(0f, 1f, u), x = Mathf.Lerp(cx0, cx1, s);
                float dz = (RailZ(x + 0.1f) - RailZ(x - 0.1f)) / 0.2f;
                cart.localPosition = new Vector3(x, 0.05f, RailZ(x));
                cart.localRotation = Quaternion.Euler(0, -Mathf.Atan(dz) * Mathf.Rad2Deg, 0);
            });
            // 바닥 돌무더기
            Rock(c.t, new Vector3(2f, 0.4f, -8.6f), new Vector3(2.2f, 1.6f, 1.6f), H(0x6e5040), 2);
            Rock(c.t, new Vector3(3.2f, 0.25f, -8.2f), new Vector3(1.2f, 0.9f, 1f), H(0x7a5a48), 4);
            Rock(c.t, new Vector3(-4.5f, 0.3f, 5.8f), new Vector3(1.4f, 1.1f, 1.2f), H(0x6e5040), 1);
        }

        static float RailZ(float x) { return -2.4f + 1.1f * Mathf.Sin(x * 0.2f + 0.6f); }

        static void SlotDrill(Ctx c, Vector3 at, int idx)
        {
            var t = new GameObject("slot_drill").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            Color body = H(0xd2c8b4), side = H(0x9a9284), dark = H(0x4e4c56), metal = H(0xa0a2ae);
            B(t, new Vector3(0, 0.3f, 0.1f), new Vector3(3.5f, 0.6f, 2.6f), dark, null, 0.02f);
            B(t, new Vector3(0, 1.95f, 0.15f), new Vector3(3f, 2.7f, 2.2f), body, null, 0.02f);
            for (int s = -1; s <= 1; s += 2) B(t, new Vector3(s * 1.55f, 1.95f, 0.15f), new Vector3(0.18f, 2.8f, 2.3f), side, null, 0.015f);
            Rot(Cy(t, new Vector3(0, 3.3f, 0.15f), new Vector3(2.4f, 1.5f, 2.4f), body, null, 0.02f), 0, 0, 90);
            Rot(Cy(t, new Vector3(0, 3.3f, 0.15f), new Vector3(2.5f, 1.58f, 2.5f), side, null, 0f), 0, 0, 90).transform.localScale = new Vector3(2.5f, 1.42f, 2.5f);
            // 앞쪽 톱니 문장
            var emb = Rot(Cy(t, new Vector3(0, 3.65f, -0.98f), new Vector3(1.1f, 0.06f, 1.1f), H(0x3a3440), null, 0.01f), 90, 0, 0);
            M(Geo.Slab("gear8", Geo.StarPts(8, 0.42f, 0.32f), 0.08f), t, new Vector3(0, 3.65f, -1.03f), Vector3.zero, H(0xffb03a), 0.008f, H(0x8a5010));
            S(t, new Vector3(0, 3.65f, -1.08f), new Vector3(0.28f, 0.28f, 0.08f), H(0xffe08a), H(0xa07020), 0f);
            // 릴 창
            B(t, new Vector3(0, 2.3f, -0.98f), new Vector3(2.6f, 1.3f, 0.14f), H(0x3a3440), null, 0.012f);
            for (int r = 0; r < 3; r++)
            {
                var reel = new GameObject("reel").transform;
                reel.SetParent(t, false);
                reel.localPosition = new Vector3((r - 1) * 0.82f, 2.3f, -0.62f);
                Rot(Cy(reel, Vector3.zero, new Vector3(1.1f, 0.36f, 1.1f), H(0xfaf6ee), null, 0.01f), 0, 0, 90);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    var col = SymCols[(idx * 3 + r * 2 + k) % SymCols.Length];
                    var g = S(reel, new Vector3(0, Mathf.Sin(a) * 0.56f, -Mathf.Cos(a) * 0.56f), new Vector3(0.36f, 0.36f, 0.12f), col, col * 0.3f, 0.008f);
                    g.transform.localRotation = Quaternion.Euler(-a * Mathf.Rad2Deg, 0, 0);
                }
                float ph = idx * 1.3f + r * 0.7f;
                c.anim.Add(T =>
                {
                    if (reel == null) return;
                    // 가끔 돌고 멈춤 (칸에 딱 맞게)
                    float cyc = Mathf.Repeat(T * 0.25f + ph * 0.1f, 1f), ang = Mathf.Floor(T * 0.25f + ph * 0.1f) * 60f * (r + 2);
                    if (cyc < 0.3f) ang += Mathf.SmoothStep(0f, 1f, cyc / 0.3f) * 60f * (r + 2) - 60f * (r + 2);
                    reel.localRotation = Quaternion.Euler(ang, 0, 0);
                });
            }
            // 레버
            var lever = new GameObject("lever").transform;
            lever.SetParent(t, false);
            lever.localPosition = new Vector3(1.75f, 2.1f, -0.2f);
            Rot(Cy(t, new Vector3(1.72f, 2.1f, -0.2f), new Vector3(0.4f, 0.12f, 0.4f), dark, null, 0.01f), 0, 0, 90);
            Cy(lever, new Vector3(0.12f, 0.45f, 0), new Vector3(0.12f, 0.45f, 0.12f), metal, null, 0.01f);
            S(lever, new Vector3(0.12f, 0.95f, 0), Vector3.one * 0.4f, H(0xe0403a), H(0x401010), 0.012f);
            float lp = idx * 2.1f;
            c.anim.Add(T => { if (lever != null) { float u = Mathf.Repeat(T * 0.25f + lp * 0.1f, 1f); lever.localRotation = Quaternion.Euler(u < 0.08f ? Mathf.Sin(u / 0.08f * Mathf.PI) * 55f : 0f, 0, 0); } });
            // 작은 불빛
            for (int k = 0; k < 3; k++) S(t, new Vector3(-1.0f + k * 0.35f, 1.35f, -0.97f), Vector3.one * 0.16f, k == 0 ? H(0x7dff8a) : k == 1 ? H(0xffd23c) : H(0xff5a5a), (k == 0 ? H(0x7dff8a) : k == 1 ? H(0xffd23c) : H(0xff5a5a)) * 0.6f, 0f);
            // 아래 앞 드릴
            Rot(Cy(t, new Vector3(0, 0.95f, -1.05f), new Vector3(1.1f, 0.2f, 1.1f), metal, null, 0.015f), 90, 0, 0);
            Rot(Cy(t, new Vector3(0, 0.95f, -1.28f), new Vector3(0.9f, 0.08f, 0.9f), dark, null, 0.01f), 90, 0, 0);
            var bit = new GameObject("bit").transform;
            bit.SetParent(t, false);
            bit.localPosition = new Vector3(0, 0.95f, -1.32f);
            bit.localRotation = Quaternion.Euler(-90f, 0, 0);
            M(Geo.Lathe("sd_bit", new[] { new Vector2(0.38f, 0f), new Vector2(0.3f, 0.4f), new Vector2(0f, 1.15f) }, 16), bit, Vector3.zero, Vector3.zero, H(0xb8bac8), 0.012f);
            var hel = new List<Vector3>();
            for (int i = 0; i <= 40; i++) { float k = i / 40f, a = k * Mathf.PI * 2f * 3.2f, r = Mathf.Lerp(0.37f, 0.03f, Mathf.Pow(k, 0.9f)); hel.Add(new Vector3(Mathf.Cos(a) * r, k * 1.1f, Mathf.Sin(a) * r)); }
            M(Geo.Tube("sd_flute", hel.ToArray(), k => Mathf.Lerp(0.06f, 0.015f, k), 6), bit, Vector3.zero, Vector3.zero, H(0x8a8c9a), 0.01f);
            float bp = idx * 40f;
            c.anim.Add(T => { if (bit != null) bit.localRotation = Quaternion.Euler(-90f, T * 160f + bp, 0); });
            // 드릴 앞 돌무더기 + 보석 조각
            Rock(t, new Vector3(-0.3f, 0.3f, -2.7f), new Vector3(1.1f, 0.8f, 0.9f), H(0x7a6050), idx + 1);
            Rock(t, new Vector3(0.55f, 0.2f, -2.5f), new Vector3(0.7f, 0.5f, 0.6f), H(0x6a5244), idx + 2);
            Crystals(t, new Vector3(0.1f, 0.5f, -2.8f), Vector3.up + Vector3.back * 0.4f, SymCols[(idx * 2 + 3) % SymCols.Length], 3, 0.6f, idx + 9);
            Coll(c, at.x, at.z, 2.1f);
        }

        // =====================================================================
        // 상인 가게
        // =====================================================================
        public static void Shop(Ctx c)
        {
            float hw = c.hw, hd = c.hd;
            Color wood = H(0x8a5634), woodD = H(0x5e3a22), woodL = H(0xa8703e);
            float cz = 4.2f;
            // 계산대 + 오른쪽 낮은 칸
            B(c, new Vector3(0, 0.7f, cz), new Vector3(10f, 1.4f, 1.6f), wood, null, 0.02f);
            B(c, new Vector3(0, 1.47f, cz), new Vector3(10.4f, 0.16f, 1.9f), woodL, null, 0.015f);
            var pl = new Geo.BoxList();
            for (float x = -4.6f; x <= 4.7f; x += 0.95f) pl.Add(new Vector3(x, 0.7f, cz - 0.82f), new Vector3(0.1f, 1.3f, 0.06f));
            pl.Add(new Vector3(0, 0.12f, cz - 0.84f), new Vector3(10f, 0.18f, 0.08f));
            M(Geo.Boxes("shop_counter_planks", pl), c.t, Vector3.zero, Vector3.zero, woodD, 0f);
            B(c, new Vector3(6.6f, 0.55f, cz + 0.5f), new Vector3(3.2f, 1.1f, 2.4f), wood * 0.95f, null, 0.02f);
            B(c, new Vector3(6.6f, 1.15f, cz + 0.5f), new Vector3(3.4f, 0.14f, 2.6f), woodL, null, 0.015f);
            Coll(c, -3.5f, cz, 1.4f); Coll(c, 0f, cz, 1.4f); Coll(c, 3.5f, cz, 1.4f); Coll(c, 6.6f, cz + 0.4f, 1.6f);
            // 상인 (보라색 동글이, 멜빵바지)
            var npc = new GameObject("MerchantNPC").transform;
            npc.SetParent(c.t, false);
            npc.localPosition = new Vector3(0.5f, 0, cz + 2.1f);
            Color purple = H(0x8a6ad0);
            S(npc, new Vector3(0, 1.75f, 0), new Vector3(2.5f, 2.35f, 2.4f), purple, null, 0.03f);
            for (int i = 0; i < 7; i++)
            {
                float a = 0.6f + i * 0.75f, e = 0.3f + Hash(i) * 0.6f;
                Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), -Mathf.Sin(a) * Mathf.Cos(e) * 0.4f + 0.2f).normalized;
                if (d.z < -0.6f) continue;
                S(npc, new Vector3(0, 1.75f, 0) + Vector3.Scale(d, new Vector3(1.24f, 1.16f, 1.19f)), new Vector3(0.22f, 0.22f, 0.08f), purple * 0.82f, null, 0f).transform.localRotation = Quaternion.LookRotation(d);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                S(npc, new Vector3(s * 0.45f, 2.05f, -1.02f), new Vector3(0.62f, 0.66f, 0.3f), Color.white, null, 0.012f);
                S(npc, new Vector3(s * 0.45f, 2.02f, -1.14f), new Vector3(0.4f, 0.44f, 0.12f), H(0x6a3e1e), null, 0f);
                S(npc, new Vector3(s * 0.45f - 0.08f, 2.12f, -1.2f), Vector3.one * 0.12f, Color.white, Color.white * 0.6f, 0f);
                S(npc, new Vector3(s * 0.78f, 1.7f, -0.98f), new Vector3(0.32f, 0.18f, 0.08f), H(0xff9ab8), null, 0f);
            }
            M(Geo.Tube("npc_smile", Geo.Arc(new Vector3(0, 1.72f, 0), 0.26f, 210f, 330f, 10), k => 0.035f, 5), npc, new Vector3(0, 0, -1.1f), Vector3.zero, H(0x3a2040), 0f);
            Cy(npc, new Vector3(0, 0.95f, 0), new Vector3(2.3f, 0.5f, 2.25f), H(0x4a6aa8), null, 0.02f);
            B(npc, new Vector3(0, 1.45f, -1.02f), new Vector3(1.1f, 0.8f, 0.2f), H(0x4a6aa8), null, 0.015f);
            S(npc, new Vector3(0, 1.4f, -1.14f), new Vector3(0.36f, 0.24f, 0.06f), H(0x3a5690), null, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Rot(B(npc, new Vector3(s * 0.62f, 2.1f, -0.85f), new Vector3(0.16f, 1.1f, 0.12f), H(0x4a6aa8), null, 0.01f), -25f, 0, s * -12f);
                S(npc, new Vector3(s * 0.48f, 1.8f, -1.13f), Vector3.one * 0.12f, H(0xffd23c), null, 0f);
            }
            float nz = cz + 2.1f;
            c.anim.Add(T => { if (npc != null) { npc.localPosition = new Vector3(0.5f + Mathf.Sin(T * 0.5f) * 1.6f, Mathf.Abs(Mathf.Sin(T * 2.6f)) * 0.12f, nz); npc.localRotation = Quaternion.Euler(0, Mathf.Sin(T * 0.5f + 1.5f) * 12f, 0); } });
            // 저울
            var sc = new GameObject("scale").transform;
            sc.SetParent(c.t, false);
            sc.localPosition = new Vector3(3.3f, 1.55f, cz - 0.1f);
            Color gold = H(0xe0b048);
            Cy(sc, new Vector3(0, 0.08f, 0), new Vector3(0.9f, 0.08f, 0.7f), gold * 0.85f, null, 0.012f);
            Cy(sc, new Vector3(0, 0.75f, 0), new Vector3(0.12f, 0.65f, 0.12f), gold, null, 0.01f);
            S(sc, new Vector3(0, 1.45f, 0), Vector3.one * 0.2f, gold, null, 0.01f);
            var beam = new GameObject("beam").transform; beam.SetParent(sc, false); beam.localPosition = new Vector3(0, 1.35f, 0);
            B(beam, Vector3.zero, new Vector3(1.9f, 0.08f, 0.08f), gold, null, 0.01f);
            var dish = Geo.Lathe("scale_dish", new[] { new Vector2(0.05f, -0.06f), new Vector2(0.38f, 0.02f), new Vector2(0.4f, 0.05f) }, 16);
            var pans = new Transform[2];
            for (int s = -1; s <= 1; s += 2)
            {
                var pan = new GameObject("pan").transform; pan.SetParent(beam, false); pan.localPosition = new Vector3(s * 0.9f, 0, 0);
                for (int k = 0; k < 3; k++) { float a = k * 2.09f; Rot(Cy(pan, new Vector3(Mathf.Cos(a) * 0.17f, -0.32f, Mathf.Sin(a) * 0.17f), new Vector3(0.015f, 0.32f, 0.015f), H(0x7a6030), null, 0f), Mathf.Sin(a) * 25f, 0, -Mathf.Cos(a) * 25f); }
                M(dish, pan, new Vector3(0, -0.66f, 0), Vector3.zero, gold, 0.01f);
                pans[(s + 1) / 2] = pan;
            }
            S(pans[0], new Vector3(0, -0.56f, 0), new Vector3(0.22f, 0.16f, 0.22f), SymCols[3], SymCols[3] * 0.3f, 0.008f);
            c.anim.Add(T =>
            {
                if (beam == null) return;
                float a = Mathf.Sin(T * 1.1f) * 8f;
                beam.localRotation = Quaternion.Euler(0, 0, a);
                foreach (var p in pans) if (p != null) p.localRotation = Quaternion.Euler(0, 0, -a);
            });
            // 동전 자루 3개, 동전, 종
            var sack = new Vector2[8];
            for (int i = 0; i < 8; i++) { float k = i / 7f; sack[i] = new Vector2(k < 0.75f ? 0.42f * Mathf.Sin(Mathf.Lerp(0.35f, 2.5f, k / 0.75f)) + 0.08f : Mathf.Lerp(0.16f, 0.22f, (k - 0.75f) / 0.25f), k * 0.95f); }
            var sm = Geo.Lathe("coin_sack", sack, 14);
            float[] sx = { -3.8f, -3.0f, -3.45f }; float[] ss = { 1.15f, 0.85f, 0.7f }; float[] sz = { cz + 0.15f, cz - 0.05f, cz - 0.45f };
            for (int i = 0; i < 3; i++)
            {
                var g = M(sm, c.t, new Vector3(sx[i], 1.55f, sz[i]), new Vector3(0, i * 40f, 0), Vector3.one * ss[i], H(0xb48a58), 0.015f);
                M(Geo.Lathe("sack_tie", new[] { new Vector2(0.17f, 0f), new Vector2(0.17f, 0.06f) }, 10, null, false), g.transform, new Vector3(0, 0.74f, 0), Vector3.zero, H(0x6a4a2a), 0f);
                S(g.transform, new Vector3(0, 0.38f, -0.47f), new Vector3(0.28f, 0.28f, 0.04f), gold, gold * 0.25f, 0.006f);
            }
            for (int i = 0; i < 5; i++) Cy(c.t, new Vector3(5.9f + (i % 2) * 0.12f, 1.24f + i * 0.05f, cz + 0.2f), new Vector3(0.3f, 0.025f, 0.3f), gold, gold * 0.2f, 0.004f);
            var bell = M(Geo.Lathe("bell", new[] { new Vector2(0.3f, 0f), new Vector2(0.24f, 0.08f), new Vector2(0.17f, 0.28f), new Vector2(0.06f, 0.4f), new Vector2(0f, 0.42f) }, 16), c.t, new Vector3(7.2f, 1.23f, cz + 0.6f), Vector3.zero, gold, 0.012f);
            S(bell.transform, new Vector3(0, 0.46f, 0), Vector3.one * 0.1f, gold, null, 0.008f);
            Cy(c.t, new Vector3(7.2f, 1.22f, cz + 0.6f), new Vector3(0.7f, 0.02f, 0.7f), woodD, null, 0f);
            // 진열장 (왼쪽 벽, 안쪽 벽 왼편)
            Shelf(c, new Vector3(-hw + 0.9f, 0, -1.6f), 90f, 0);
            Shelf(c, new Vector3(-7.4f, 0, hd - 0.9f), 180f, 1);
            Coll(c, -hw + 0.9f, -3f, 1f); Coll(c, -hw + 0.9f, -0.2f, 1f); Coll(c, -8.8f, hd - 0.9f, 1f); Coll(c, -6f, hd - 0.9f, 1f);
            // 네온 시세판 (안쪽 벽 오른편)
            PriceBoard(c, new Vector3(5.2f, 4.9f, hd - 0.25f));
            c.labels.Add(new KeyValuePair<string, Vector3>(L.T("시세판은 상인과 대화하면 보여요"), new Vector3(5.2f, 7.1f, hd - 0.5f)));
            // 등불
            for (int s = -1; s <= 1; s += 2)
            {
                Lantern(c, new Vector3(s * (hw - 1.4f), 4.6f, -4.5f), true, new Vector3(s, 0, 0));
                Lantern(c, new Vector3(s * (hw - 1.4f), 4.6f, 4.5f), true, new Vector3(s, 0, 0));
            }
            Lantern(c, new Vector3(-1.5f, 6.2f, hd - 1.5f), true, Vector3.forward);
            // 앞쪽 구석 상자, 통
            Crate(c, new Vector3(10.6f, 0, -6.8f), 1.4f, 15f, H(0x9a6a3e));
            Barrel(c, new Vector3(9.0f, 0, -7.6f), 1f, H(0x8a5a32));
            Coll(c, 10.4f, -7f, 1.3f);
        }

        static void Shelf(Ctx c, Vector3 at, float rotY, int variant)
        {
            var t = new GameObject("shelf").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            Color wood = H(0x7a4a2a), back = H(0x5e3820);
            float w = 4.2f, d = 1.2f, hh = 5.2f;
            B(t, new Vector3(0, hh / 2f, d / 2f - 0.05f), new Vector3(w, hh, 0.1f), back, null, 0.01f);
            for (int s = -1; s <= 1; s += 2) B(t, new Vector3(s * w / 2f, hh / 2f, 0), new Vector3(0.18f, hh, d), wood, null, 0.015f);
            B(t, new Vector3(0, hh, 0), new Vector3(w + 0.3f, 0.2f, d + 0.15f), wood, null, 0.015f);
            var glass = UnitSphere();
            for (int r = 0; r < 4; r++)
            {
                float y = 0.15f + r * 1.25f;
                B(t, new Vector3(0, y, 0), new Vector3(w, 0.14f, d), wood * 1.08f, null, 0.012f);
                for (int k = 0; k < 4; k++)
                {
                    float x = -1.5f + k * 1f;
                    var col = SymCols[(r * 3 + k + variant * 2) % SymCols.Length];
                    int kind = (r + k + variant) % 3;
                    if (kind == 0)
                    {
                        // 보석 병: 투명 유리 + 안에 보석 조각
                        var jar = Geo.Lathe("jar", new[] { new Vector2(0.28f, 0f), new Vector2(0.3f, 0.5f), new Vector2(0.2f, 0.62f), new Vector2(0.2f, 0.7f) }, 14);
                        for (int g = 0; g < 4; g++) S(t, new Vector3(x - 0.1f + (g % 2) * 0.2f, y + 0.18f + (g / 2) * 0.14f, -0.05f + (g % 2) * 0.08f), new Vector3(0.18f, 0.15f, 0.16f), col, col * 0.3f, 0f);
                        Glass(t, "jar", jar, new Vector3(x, y + 0.07f, 0), Vector3.one, new Color(0.85f, 0.95f, 1f, 0.18f));
                        Cy(t, new Vector3(x, y + 0.8f, 0), new Vector3(0.44f, 0.06f, 0.44f), H(0x8a8a96), null, 0.008f);
                    }
                    else if (kind == 1)
                    {
                        var gem = M(Geo.Lathe("shelf_gem", new[] { new Vector2(0f, 0f), new Vector2(0.24f, 0.16f), new Vector2(0.16f, 0.26f), new Vector2(0f, 0.27f) }, 6), t, new Vector3(x, y + 0.08f, -0.1f), new Vector3(0, k * 20f, 0), col, 0.01f, col * 0.35f);
                        NoShadow(gem);
                    }
                    else
                    {
                        // 금괴 더미
                        var ing = Geo.Wedge("ingot", 0.5f, 0.18f, 0.3f, 0.2f);
                        Color ic = k % 2 == 0 ? H(0xf2c040) : (variant == 0 ? H(0xd0d4e0) : H(0xd84848));
                        M(ing, t, new Vector3(x - 0.15f, y + 0.08f, -0.05f), new Vector3(0, 90f, 0), ic, 0.008f, ic * 0.12f);
                        M(ing, t, new Vector3(x + 0.15f, y + 0.08f, -0.05f), new Vector3(0, 90f, 0), ic, 0.008f, ic * 0.12f);
                        M(ing, t, new Vector3(x, y + 0.26f, -0.05f), new Vector3(0, 90f, 0), ic, 0.008f, ic * 0.12f);
                    }
                }
            }
        }

        static void PriceBoard(Ctx c, Vector3 at)
        {
            var t = new GameObject("price_board").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            float w = 6.2f, h = 3.8f;
            B(t, Vector3.zero, new Vector3(w, h, 0.15f), H(0x182030), null, 0.01f);
            Color neon = H(0x8ff0ff);
            var fr = new Geo.BoxList();
            fr.Add(new Vector3(0, h / 2f, -0.06f), new Vector3(w + 0.1f, 0.12f, 0.12f)); fr.Add(new Vector3(0, -h / 2f, -0.06f), new Vector3(w + 0.1f, 0.12f, 0.12f));
            fr.Add(new Vector3(w / 2f, 0, -0.06f), new Vector3(0.12f, h, 0.12f)); fr.Add(new Vector3(-w / 2f, 0, -0.06f), new Vector3(0.12f, h, 0.12f));
            fr.Add(new Vector3(-w / 2f + 1.1f, 0, -0.09f), new Vector3(0.04f, h - 0.4f, 0.03f));
            for (int r = 1; r < 4; r++) fr.Add(new Vector3(0, h / 2f - r * h / 4f, -0.09f), new Vector3(w - 0.4f, 0.03f, 0.03f));
            NoShadow(M(Geo.Boxes("board_frame", fr), t, Vector3.zero, Vector3.zero, neon, 0f, neon * 0.85f));
            var up = Geo.Slab("arrow_up", new List<Vector2> { new Vector2(0f, 0.2f), new Vector2(-0.16f, 0f), new Vector2(-0.06f, 0f), new Vector2(-0.06f, -0.18f), new Vector2(0.06f, -0.18f), new Vector2(0.06f, 0f), new Vector2(0.16f, 0f) }, 0.05f);
            Color green = H(0x6aff8a), red = H(0xff5a5a);
            for (int r = 0; r < 4; r++)
            {
                float y = h / 2f - (r + 0.5f) * h / 4f;
                var col = SymCols[(r * 2 + 1) % SymCols.Length];
                S(t, new Vector3(-w / 2f + 0.55f, y, -0.12f), new Vector3(0.42f, 0.32f, 0.1f), col, col * 0.4f, 0f);
                bool upTrend = r % 3 != 1;
                float len = 1.2f + Hash(r * 5) * 1.8f;
                NoShadow(B(t, new Vector3(-w / 2f + 1.5f + len / 2f, y, -0.11f), new Vector3(len, 0.32f, 0.04f), upTrend ? green : red, (upTrend ? green : red) * 0.7f, 0f));
                var a1 = M(up, t, new Vector3(w / 2f - 1.2f, y, -0.12f), new Vector3(0, 0, 0), green, 0f, green * 0.8f);
                var a2 = M(up, t, new Vector3(w / 2f - 0.55f, y, -0.12f), new Vector3(0, 0, 180f), red, 0f, red * 0.8f);
                NoShadow(a1); NoShadow(a2);
                float ph = r * 1.7f;
                var tr = (upTrend ? a1 : a2).transform;
                c.anim.Add(T => { if (tr != null) tr.localScale = Vector3.one * (Mathf.Repeat(T + ph, 1.4f) < 0.7f ? 1.15f : 0.85f); });
            }
            PointLight(t, new Vector3(0, 0, -1.2f), H(0x8ff0ff), 6f, 0.7f);
        }

        // =====================================================================
        // 연구소
        // =====================================================================
        public static void Lab(Ctx c)
        {
            float hw = c.hw, hd = c.hd;
            Vector3 mc = new Vector3(0, 0, 4f);
            Gumball(c, mc);
            Coll(c, mc.x, mc.z, 2.6f);
            // 등급 포스터 (안쪽 벽 오른편)
            string[] names = { L.T("일반"), L.T("희귀"), L.T("전설") };
            Color[] bg = { H(0x5a4a44), H(0x4a5468), H(0x6a5430) }, star = { H(0xc88a5a), H(0xd8dce8), H(0xffd040) };
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = new Vector3(5.2f + i * 2.7f, 4.4f, hd - 0.2f);
                B(c, p, new Vector3(2.3f, 3.2f, 0.12f), H(0x2e2a36), null, 0.01f);
                B(c, p + new Vector3(0, 0, -0.07f), new Vector3(2f, 2.9f, 0.04f), bg[i], i == 2 ? bg[i] * 0.4f : (Color?)null, 0f);
                var s = M(Geo.Slab("poster_star", Geo.StarPts(5, 0.7f, 0.32f), 0.12f), c.t, p + new Vector3(0, 0.2f, -0.15f), Vector3.zero, star[i], 0.01f, star[i] * (i == 2 ? 0.55f : 0.2f));
                NoShadow(s);
                int n = i == 0 ? 2 : 3;
                for (int k = 0; k < n; k++)
                    NoShadow(M(Geo.Slab("poster_star_s", Geo.StarPts(5, 0.18f, 0.08f), 0.06f), c.t, p + new Vector3((k - (n - 1) / 2f) * 0.45f, -0.95f, -0.13f), Vector3.zero, star[i], 0.005f, star[i] * 0.3f));
                c.labels.Add(new KeyValuePair<string, Vector3>(names[i], p + new Vector3(0, 1.95f, -0.3f)));
                if (i == 2) { var st = s.transform; c.anim.Add(T => { if (st != null) st.localScale = Vector3.one * (1f + Mathf.Sin(T * 3f) * 0.06f); }); }
            }
            // 홀로그램 별자리 화면 (안쪽 벽 왼편)
            HoloScreen(c, new Vector3(-8.6f, 4.8f, hd - 0.3f), new Vector3(3.6f, 2.4f, 0), 1);
            HoloScreen(c, new Vector3(-4.4f, 5.4f, hd - 0.3f), new Vector3(3.2f, 2.2f, 0), 2);
            HoloScreen(c, new Vector3(-hw + 0.3f, 4.6f, 3f), new Vector3(3f, 2.2f, 90f), 3);
            // 벽 제어판
            WallPanel(c, new Vector3(-hw + 0.25f, 2.2f, -3.2f), 90f, H(0x5a5468));
            WallPanel(c, new Vector3(hw - 0.25f, 2.4f, -1.5f), -90f, H(0x5a5468));
            // 실험대 + 플라스크
            Bench(c, new Vector3(-9.6f, 0, 2.6f), 90f, 0);
            Bench(c, new Vector3(-6.2f, 0, -4.6f), 0f, 1);
            Coll(c, -9.6f, 1.2f, 1.2f); Coll(c, -9.6f, 4f, 1.2f); Coll(c, -7.4f, -4.6f, 1.1f); Coll(c, -5f, -4.6f, 1.1f);
            // 콘솔 책상 (오른쪽 앞, 오른쪽 안)
            Console(c, new Vector3(6.6f, 0, -4.6f), 0f);
            Console(c, new Vector3(5.2f, 0, 7.3f), 180f);
            Coll(c, 6.6f, -4.6f, 1.3f); Coll(c, 5.2f, 7.3f, 1.3f);
            // 소환 발판 (오른쪽)
            Vector3 tp = new Vector3(9f, 0, 2.2f);
            M(Geo.Lathe("tp_base", new[] { new Vector2(2.1f, 0f), new Vector2(2.1f, 0.25f), new Vector2(1.8f, 0.35f), new Vector2(0f, 0.36f) }, 32), c.t, tp, Vector3.zero, H(0x5a5664), 0.02f);
            M(Geo.Tube("tp_ring", Geo.Circle(1.75f, 40), k => 0.08f, 8, false, 1f, 1f, true), c.t, tp + new Vector3(0, 0.38f, 0), new Vector3(90f, 0, 0), H(0x8ff4ff), 0f, H(0x6fe0ff));
            NoShadow(Cy(c.t, tp + new Vector3(0, 0.37f, 0), new Vector3(3.3f, 0.01f, 3.3f), H(0x7a6ad8), H(0x4a3a9a), 0f));
            var sw = new GameObject("swirl").transform; sw.SetParent(c.t, false); sw.localPosition = tp + new Vector3(0, 0.4f, 0);
            for (int a = 0; a < 3; a++)
            {
                var sp = new List<Vector3>();
                for (int i = 0; i <= 20; i++) { float k = i / 20f, ang = a * 2.09f + k * 3.5f, r = Mathf.Lerp(0.2f, 1.5f, k); sp.Add(new Vector3(Mathf.Cos(ang) * r, 0, Mathf.Sin(ang) * r)); }
                NoShadow(M(Geo.Tube("tp_swirl" + a, sp.ToArray(), k => Mathf.Lerp(0.03f, 0.08f, k), 5), sw, Vector3.zero, Vector3.zero, H(0xd8c8ff), 0f, H(0x9a8aff)));
            }
            c.anim.Add(T => { if (sw != null) sw.localRotation = Quaternion.Euler(0, -T * 60f, 0); });
            var sparks = new Transform[8];
            for (int i = 0; i < sparks.Length; i++) sparks[i] = S(c.t, tp, Vector3.one * 0.1f, Color.white, H(0xc0b0ff), 0f).transform;
            c.anim.Add(T =>
            {
                for (int i = 0; i < sparks.Length; i++)
                {
                    if (sparks[i] == null) continue;
                    float u = Mathf.Repeat(T * 0.4f + i / (float)sparks.Length, 1f), a = i * 2.4f + T * 0.5f;
                    sparks[i].localPosition = tp + new Vector3(Mathf.Cos(a) * 1.2f * (1f - u * 0.5f), 0.4f + u * 2.6f, Mathf.Sin(a) * 1.2f * (1f - u * 0.5f));
                    sparks[i].localScale = Vector3.one * 0.12f * (1f - u);
                }
            });
            PointLight(c.t, tp + new Vector3(0, 1.2f, 0), H(0xa090ff), 6f, 1.2f);
            Coll(c, tp.x, tp.z, 0.01f);
        }

        static void Gumball(Ctx c, Vector3 at)
        {
            var t = new GameObject("gumball").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            Color metal = H(0x5c5866), body = H(0x8a7666), dark = H(0x3e3a46), cyan = H(0x6ff0ff);
            M(Geo.Lathe("gb_ped", new[] { new Vector2(2.7f, 0f), new Vector2(2.7f, 0.3f), new Vector2(2.4f, 0.45f), new Vector2(0f, 0.46f) }, 8), t, Vector3.zero, new Vector3(0, 22.5f, 0), metal, 0.02f);
            NoShadow(M(Geo.Lathe("gb_ped_ring", new[] { new Vector2(2.72f, 0.12f), new Vector2(2.72f, 0.2f) }, 8, null, false), t, Vector3.zero, new Vector3(0, 22.5f, 0), cyan, 0f, cyan * 0.8f));
            M(Geo.Lathe("gb_body", new[] { new Vector2(1.9f, 0.45f), new Vector2(2.1f, 1.1f), new Vector2(2.0f, 2.0f), new Vector2(1.7f, 2.7f), new Vector2(1.55f, 2.85f) }, 8), t, Vector3.zero, new Vector3(0, 22.5f, 0), body, 0.025f);
            // 배출구 + 받침
            B(t, new Vector3(0, 1.3f, -1.95f), new Vector3(0.9f, 0.9f, 0.4f), dark, null, 0.015f);
            B(t, new Vector3(0, 0.85f, -2.15f), new Vector3(1.1f, 0.12f, 0.6f), metal, null, 0.012f);
            for (int s = -1; s <= 1; s += 2)
            {
                B(t, new Vector3(s * 1.15f, 1.7f, -1.72f), new Vector3(0.7f, 1.2f, 0.12f), body * 0.85f, null, 0.01f);
                for (int k = 0; k < 4; k++) B(t, new Vector3(s * 1.15f, 1.3f + k * 0.25f, -1.79f), new Vector3(0.5f, 0.06f, 0.04f), dark, null, 0f);
            }
            M(Geo.Lathe("gb_collar", new[] { new Vector2(1.6f, 2.8f), new Vector2(1.7f, 2.95f), new Vector2(1.4f, 3.15f), new Vector2(1.2f, 3.2f) }, 24), t, Vector3.zero, Vector3.zero, dark, 0.02f);
            // 유리 공 + 안에 무지개 캡슐
            Vector3 gc = new Vector3(0, 4.75f, 0);
            float R = 1.85f;
            var balls = new List<Transform>();
            Color[] pastel = { H(0xffb0d8), H(0xb0e0ff), H(0xd0b8ff), H(0xb8ffd8), H(0xfff0a8), H(0xffc8a8) };
            int bi = 0;
            for (int ly = 0; ly < 4; ly++)
            {
                float y = -1.25f + ly * 0.6f, rr = Mathf.Sqrt(Mathf.Max(0.1f, (R - 0.38f) * (R - 0.38f) - y * y));
                int n = Mathf.Max(1, Mathf.RoundToInt(rr * 2f * Mathf.PI / 0.72f));
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f + ly * 0.4f;
                    var col = pastel[bi++ % pastel.Length];
                    var ball = new GameObject("capsule").transform;
                    ball.SetParent(t, false);
                    ball.localPosition = gc + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                    S(ball, Vector3.zero, Vector3.one * 0.66f, Color.Lerp(col, Color.white, 0.2f), col * 0.25f, 0.012f);
                    S(ball, new Vector3(0, -0.06f, 0), new Vector3(0.68f, 0.3f, 0.68f), col * 0.85f, null, 0f);
                    S(ball, new Vector3(-0.12f, 0.15f, -0.18f), Vector3.one * 0.14f, Color.white, Color.white * 0.7f, 0f);
                    balls.Add(ball);
                }
                if (ly == 1) { var mid = new GameObject("capsule").transform; mid.SetParent(t, false); mid.localPosition = gc + new Vector3(0, y, 0); S(mid, Vector3.zero, Vector3.one * 0.66f, pastel[2], pastel[2] * 0.25f, 0.012f); balls.Add(mid); }
            }
            var basePos = new Vector3[balls.Count];
            for (int i = 0; i < balls.Count; i++) basePos[i] = balls[i].localPosition;
            c.anim.Add(T =>
            {
                for (int i = 0; i < balls.Count; i++)
                    if (balls[i] != null) balls[i].localPosition = basePos[i] + new Vector3(Mathf.Sin(T * 2f + i) * 0.04f, Mathf.Abs(Mathf.Sin(T * 3.3f + i * 0.7f)) * 0.05f, Mathf.Cos(T * 1.7f + i) * 0.04f);
            });
            Glass(t, "gb_globe", UnitSphere(), gc, Vector3.one * R * 2f, new Color(0.82f, 0.95f, 1f, 0.12f));
            S(t, gc + new Vector3(-0.8f, 0.9f, -1.3f), new Vector3(0.5f, 0.3f, 0.1f), Color.white, Color.white * 0.8f, 0f).transform.localRotation = Quaternion.Euler(20f, 30f, -35f);
            // 위 뚜껑 + 손잡이, 천장 관
            M(Geo.Lathe("gb_cap", new[] { new Vector2(1.1f, 0f), new Vector2(1.0f, 0.3f), new Vector2(0.55f, 0.6f), new Vector2(0f, 0.65f) }, 24), t, gc + new Vector3(0, R - 0.2f, 0), Vector3.zero, body, 0.02f);
            S(t, gc + new Vector3(0, R + 0.55f, 0), Vector3.one * 0.4f, body * 1.1f, null, 0.015f);
            Cy(t, new Vector3(0, 7.5f, 0), new Vector3(1.6f, 0.5f, 1.6f), dark, null, 0.02f);
            NoShadow(Cy(t, new Vector3(0, 7.0f, 0), new Vector3(1.7f, 0.06f, 1.7f), cyan, cyan * 0.8f, 0f));
            // 오른쪽 손잡이 바퀴 (돌아감)
            var wheel = new GameObject("crank").transform;
            wheel.SetParent(t, false);
            wheel.localPosition = new Vector3(2.25f, 1.9f, -0.3f);
            wheel.localRotation = Quaternion.Euler(0, 0, 90f);
            Cy(t, new Vector3(2.05f, 1.9f, -0.3f), new Vector3(0.5f, 0.25f, 0.5f), dark, null, 0.012f).transform.localRotation = Quaternion.Euler(0, 0, 90f);
            var spin = new GameObject("spin").transform; spin.SetParent(wheel, false);
            M(Geo.Tube("crank_rim", Geo.Circle(0.95f, 36), k => 0.12f, 8, false, 1f, 1f, true), spin, Vector3.zero, new Vector3(90f, 0, 0), H(0x6a6672), 0.015f);
            for (int k = 0; k < 4; k++) Rot(B(spin, Vector3.zero, new Vector3(1.9f, 0.14f, 0.16f), H(0x5a5662), null, 0.01f), 0, k * 45f, 0);
            Cy(spin, new Vector3(0, -0.15f, 0), new Vector3(0.45f, 0.2f, 0.45f), H(0x7a7682), null, 0.012f);
            Cy(spin, new Vector3(0.75f, -0.4f, 0), new Vector3(0.18f, 0.3f, 0.18f), H(0x4a4652), null, 0.01f);
            c.anim.Add(T => { if (spin != null) spin.localRotation = Quaternion.Euler(0, T * 25f, 0); });
            PointLight(t, gc + new Vector3(0, 0, -2.5f), H(0xfff0e0), 7f, 0.8f);
        }

        static void HoloScreen(Ctx c, Vector3 p, Vector3 sizeRot, int seed)
        {
            var t = new GameObject("holo").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            t.localRotation = Quaternion.Euler(0, sizeRot.z, 0);
            float w = sizeRot.x, h = sizeRot.y;
            Color cy = H(0x5fd8ff);
            NoShadow(B(t, Vector3.zero, new Vector3(w, h, 0.06f), H(0x2a5a8a), H(0x1a4a7a), 0f));
            var fr = new Geo.BoxList();
            fr.Add(new Vector3(0, h / 2f, -0.04f), new Vector3(w, 0.06f, 0.04f)); fr.Add(new Vector3(0, -h / 2f, -0.04f), new Vector3(w, 0.06f, 0.04f));
            fr.Add(new Vector3(w / 2f, 0, -0.04f), new Vector3(0.06f, h, 0.04f)); fr.Add(new Vector3(-w / 2f, 0, -0.04f), new Vector3(0.06f, h, 0.04f));
            NoShadow(M(Geo.Boxes("holo_frame" + w + h, fr), t, Vector3.zero, Vector3.zero, cy, 0f, cy * 0.9f));
            // 별자리: 점 + 선
            var pts = new Vector3[6];
            for (int i = 0; i < 6; i++) pts[i] = new Vector3((Hash(seed * 11 + i) - 0.5f) * w * 0.8f, (Hash(seed * 7 + i * 3) - 0.5f) * h * 0.75f, -0.06f);
            for (int i = 0; i < 6; i++)
            {
                NoShadow(S(t, pts[i], Vector3.one * 0.1f, Color.white, Color.white * 0.9f, 0f));
                if (i > 0)
                {
                    Vector3 a = pts[i - 1], b = pts[i], m = (a + b) / 2f, d = b - a;
                    var l = B(t, m, new Vector3(d.magnitude, 0.02f, 0.01f), H(0xb8f0ff), H(0x8ad8ff), 0f);
                    l.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    NoShadow(l);
                }
            }
        }

        static void WallPanel(Ctx c, Vector3 p, float rotY, Color col)
        {
            var t = new GameObject("panel").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            B(t, Vector3.zero, new Vector3(2.2f, 1.6f, 0.3f), col, null, 0.015f);
            B(t, new Vector3(-0.35f, 0.25f, -0.16f), new Vector3(1.2f, 0.7f, 0.04f), H(0x1a2a3a), H(0x0a3a3a), 0f);
            for (int k = 0; k < 4; k++)
            {
                Color bc = k % 3 == 0 ? H(0xff5a5a) : k % 3 == 1 ? H(0x6aff8a) : H(0xffd23c);
                S(t, new Vector3(0.65f, 0.45f - k * 0.3f, -0.16f), new Vector3(0.18f, 0.18f, 0.08f), bc, bc * 0.6f, 0f);
            }
            for (int k = 0; k < 3; k++) B(t, new Vector3(-0.7f + k * 0.35f, -0.45f, -0.16f), new Vector3(0.18f, 0.3f, 0.06f), H(0x8a8a96), null, 0.008f);
        }

        static void Bench(Ctx c, Vector3 at, float rotY, int variant)
        {
            var t = new GameObject("bench").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            Color top = H(0x6a5a50), cab = H(0x4e4a58);
            B(t, new Vector3(0, 0.55f, 0), new Vector3(3.8f, 1.1f, 1.4f), cab, null, 0.02f);
            B(t, new Vector3(0, 1.15f, 0), new Vector3(4f, 0.12f, 1.6f), top, null, 0.015f);
            for (int k = -1; k <= 1; k++) B(t, new Vector3(k * 1.25f, 0.55f, -0.71f), new Vector3(1.1f, 0.85f, 0.04f), cab * 1.15f, null, 0.008f);
            Color[] liq = { H(0xb070ff), H(0x5aff9a), H(0x5ad8ff), H(0xff9a4a), H(0xff6ab8) };
            for (int k = 0; k < 4; k++)
            {
                float x = -1.4f + k * 0.95f;
                var col = liq[(k + variant * 2) % liq.Length];
                bool round = (k + variant) % 2 == 0;
                Mesh fl, lq;
                if (round)
                {
                    fl = Geo.Lathe("flask_round", new[] { new Vector2(0.12f, 0f), new Vector2(0.3f, 0.12f), new Vector2(0.32f, 0.3f), new Vector2(0.2f, 0.5f), new Vector2(0.08f, 0.58f), new Vector2(0.08f, 0.9f) }, 14);
                    lq = Geo.Lathe("flask_round_l", new[] { new Vector2(0.1f, 0.02f), new Vector2(0.27f, 0.13f), new Vector2(0.28f, 0.28f), new Vector2(0f, 0.3f) }, 14);
                }
                else
                {
                    fl = Geo.Lathe("flask_cone", new[] { new Vector2(0.3f, 0f), new Vector2(0.32f, 0.06f), new Vector2(0.12f, 0.55f), new Vector2(0.1f, 0.8f) }, 14);
                    lq = Geo.Lathe("flask_cone_l", new[] { new Vector2(0.27f, 0.02f), new Vector2(0.28f, 0.06f), new Vector2(0.18f, 0.32f), new Vector2(0f, 0.33f) }, 14);
                }
                M(lq, t, new Vector3(x, 1.22f, 0), Vector3.zero, col, 0f, col * 0.55f);
                Glass(t, round ? "flask_round" : "flask_cone", fl, new Vector3(x, 1.21f, 0), Vector3.one * 1.02f, new Color(0.85f, 0.95f, 1f, 0.2f));
                var bub = S(t, new Vector3(x, 1.6f, 0), Vector3.one * 0.07f, Color.Lerp(col, Color.white, 0.5f), col * 0.4f, 0f).transform;
                float ph = k * 0.8f + variant;
                c.anim.Add(T => { if (bub != null) { float u = Mathf.Repeat(T * 0.7f + ph, 1f); bub.localPosition = new Vector3(x + Mathf.Sin(T * 5f + ph) * 0.03f, 1.55f + u * 0.7f, 0); bub.localScale = Vector3.one * 0.08f * (1f - u * 0.6f); } });
            }
            // 거치대
            Cy(t, new Vector3(1.6f, 1.6f, 0.4f), new Vector3(0.05f, 0.45f, 0.05f), H(0x8a8a96), null, 0.006f);
            Rot(Cy(t, new Vector3(1.4f, 1.95f, 0.4f), new Vector3(0.04f, 0.25f, 0.04f), H(0x8a8a96), null, 0.006f), 0, 0, 90);
        }

        static void Console(Ctx c, Vector3 at, float rotY)
        {
            var t = new GameObject("console").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            M(Geo.Wedge("desk_wedge", 3f, 1.2f, 1.6f, 1.0f), t, Vector3.zero, Vector3.zero, H(0x4e4a58), 0.02f);
            NoShadow(B(t, new Vector3(0, 1.21f, 0.0f), new Vector3(2.4f, 0.04f, 0.5f), H(0x1a2a3a), H(0x0a3040), 0f));
            for (int k = 0; k < 5; k++)
            {
                Color bc = k % 3 == 0 ? H(0xff5a5a) : k % 3 == 1 ? H(0x6aff8a) : H(0x6ad8ff);
                S(t, new Vector3(-1f + k * 0.5f, 1.22f, 0.55f), new Vector3(0.16f, 0.08f, 0.16f), bc, bc * 0.6f, 0f);
            }
            B(t, new Vector3(0, 1.9f, 0.6f), new Vector3(1.8f, 1.1f, 0.1f), H(0x3a3644), null, 0.015f);
            NoShadow(B(t, new Vector3(0, 1.9f, 0.54f), new Vector3(1.6f, 0.9f, 0.04f), H(0x5fd8ff), H(0x1a6a8a), 0f));
            for (int k = 0; k < 3; k++) NoShadow(B(t, new Vector3(-0.4f + k * 0.35f, 1.75f + Hash(k + rotY) * 0.2f, 0.51f), new Vector3(0.2f, 0.15f + Hash(k) * 0.3f, 0.02f), H(0xffffff), H(0xa0f0ff), 0f));
        }

        // =====================================================================
        // 베팅 라운지
        // =====================================================================
        public static void Lounge(Ctx c)
        {
            float hw = c.hw, hd = c.hd;
            Color purple = H(0x5a3a7c), pink = H(0xff7ae0), gold = H(0xf2c040);
            // 술병 선반 (안쪽 벽 왼편) + 바 계산대
            var sh = new GameObject("bar_shelf").transform; sh.SetParent(c.t, false); sh.localPosition = new Vector3(-7f, 0, hd - 0.6f);
            B(sh, new Vector3(0, 3.6f, 0.2f), new Vector3(8.4f, 5.2f, 0.6f), H(0x3a2458), null, 0.015f);
            Color[] bottle = { H(0x5affd8), H(0xff9a4a), H(0xff6ad8), H(0xb07aff), H(0x6ad8ff), H(0xffe05a) };
            var bm = Geo.Lathe("bottle", new[] { new Vector2(0.17f, 0f), new Vector2(0.18f, 0.42f), new Vector2(0.08f, 0.6f), new Vector2(0.06f, 0.82f), new Vector2(0f, 0.83f) }, 10);
            for (int r = 0; r < 4; r++)
            {
                float y = 1.55f + r * 1.15f;
                B(sh, new Vector3(0, y - 0.06f, -0.15f), new Vector3(8f, 0.12f, 0.6f), H(0x4a3070), null, 0.01f);
                NoShadow(B(sh, new Vector3(0, y - 0.05f, -0.46f), new Vector3(8f, 0.05f, 0.04f), pink, pink * 0.8f, 0f));
                for (int k = 0; k < 11; k++)
                {
                    var col = bottle[(r * 5 + k) % bottle.Length];
                    NoShadow(M(bm, sh, new Vector3(-3.6f + k * 0.72f, y, -0.2f), Vector3.zero, Vector3.one * (0.9f + Hash(r * 11 + k) * 0.25f), col, 0.008f, col * 0.55f));
                }
            }
            // 네온 별 간판
            var starF = Geo.Frame("neon_star", Geo.StarPts(5, 0.9f, 0.4f), Geo.StarPts(5, 0.78f, 0.33f), 0.1f);
            var bigStar = M(starF, sh, new Vector3(0, 6.9f, -0.2f), Vector3.zero, H(0xffe070), 0f, H(0xffc040));
            NoShadow(bigStar);
            NoShadow(B(sh, new Vector3(0, 6.3f, -0.15f), new Vector3(8.6f, 0.4f, 0.5f), H(0x4a3070), null, 0.01f));
            NoShadow(B(sh, new Vector3(0, 6.1f, -0.42f), new Vector3(8.6f, 0.06f, 0.05f), H(0xd890ff), H(0xb070ff), 0f));
            // 계산대
            B(c, new Vector3(-7.5f, 0.65f, 5.8f), new Vector3(7.6f, 1.3f, 1.3f), purple, null, 0.02f);
            B(c, new Vector3(-7.5f, 1.36f, 5.8f), new Vector3(7.9f, 0.14f, 1.6f), H(0x7a5aa0), null, 0.015f);
            Cy(c.t, new Vector3(-3.5f, 0.65f, 5.8f), new Vector3(1.3f, 0.65f, 1.3f), purple, null, 0.02f);
            Cy(c.t, new Vector3(-3.5f, 1.36f, 5.8f), new Vector3(1.6f, 0.07f, 1.6f), H(0x7a5aa0), null, 0.015f);
            NoShadow(B(c, new Vector3(-7.5f, 1.15f, 5.13f), new Vector3(7.6f, 0.07f, 0.05f), pink, pink * 0.85f, 0f));
            NoShadow(B(c, new Vector3(-7.5f, 0.15f, 5.13f), new Vector3(7.6f, 0.06f, 0.05f), H(0xd890ff), H(0xb070ff), 0f));
            Coll(c, -9.5f, 5.8f, 1.2f); Coll(c, -7f, 5.8f, 1.2f); Coll(c, -4.4f, 5.8f, 1.2f);
            CoinStack(c.t, new Vector3(-9.6f, 1.43f, 5.7f), 6, gold);
            CoinStack(c.t, new Vector3(-9.2f, 1.43f, 5.9f), 9, gold);
            CoinStack(c.t, new Vector3(-8.8f, 1.43f, 5.6f), 4, gold);
            CoinStack(c.t, new Vector3(-3.4f, 1.43f, 5.7f), 10, gold);
            CoinStack(c.t, new Vector3(-3.7f, 1.43f, 6.0f), 7, gold);
            ChipStack(c.t, new Vector3(-6.2f, 1.43f, 5.8f), 5, H(0x4ac8ff));
            ChipStack(c.t, new Vector3(-5.8f, 1.43f, 5.6f), 3, H(0xff5a8a));
            // 룰렛 테이블 (가운데 앞)
            Vector3 rt = new Vector3(-1.5f, 0, -0.6f);
            var tb = new GameObject("roulette_table").transform; tb.SetParent(c.t, false); tb.localPosition = rt;
            Cy(tb, new Vector3(0, 0.5f, 0), new Vector3(1.2f, 0.5f, 1.2f), H(0x3a2458), null, 0.02f);
            Cy(tb, new Vector3(0, 1.08f, 0), new Vector3(6.4f, 0.12f, 3.9f), H(0x8a5a3a), null, 0.02f);
            Cy(tb, new Vector3(0, 1.16f, 0), new Vector3(6.0f, 0.06f, 3.5f), H(0x7a3aa8), null, 0f);
            var grid = new Geo.BoxList();
            for (int k = 0; k <= 6; k++) grid.Add(new Vector3(-2.3f + k * 0.4f, 1.2f, 0), new Vector3(0.025f, 0.01f, 1.8f));
            for (int k = 0; k <= 3; k++) grid.Add(new Vector3(-1.1f, 1.2f, -0.9f + k * 0.6f), new Vector3(2.4f, 0.01f, 0.025f));
            NoShadow(M(Geo.Boxes("roulette_grid", grid), tb, Vector3.zero, Vector3.zero, H(0xff9ae8), 0f, H(0xb05a9a)));
            var cells = new Geo.BoxList();
            for (int k = 0; k < 6; k++) for (int r = 0; r < 3; r++) if ((k + r) % 2 == 0) cells.Add(new Vector3(-2.1f + k * 0.4f, 1.195f, -0.6f + r * 0.6f), new Vector3(0.36f, 0.01f, 0.56f));
            NoShadow(M(Geo.Boxes("roulette_cells", cells), tb, Vector3.zero, Vector3.zero, H(0xd84a6a), 0f));
            // 회전판
            Vector3 wc = new Vector3(1.6f, 1.2f, 0.1f);
            M(Geo.Lathe("rl_bowl", new[] { new Vector2(1.1f, 0f), new Vector2(1.15f, 0.22f), new Vector2(1.0f, 0.26f), new Vector2(0.85f, 0.12f) }, 32, null, false), tb, wc, Vector3.zero, H(0x6a3a22), 0.015f);
            var wheel = new GameObject("rl_wheel").transform; wheel.SetParent(tb, false); wheel.localPosition = wc + new Vector3(0, 0.12f, 0);
            Cy(wheel, Vector3.zero, new Vector3(1.75f, 0.03f, 1.75f), H(0x3a2a1a), null, 0.01f);
            for (int k = 0; k < 16; k++)
            {
                float a = k / 16f * 360f;
                var seg = B(wheel, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.035f, 0.68f), new Vector3(0.24f, 0.02f, 0.28f), k == 0 ? H(0x3ad87a) : k % 2 == 0 ? H(0xd8303a) : H(0x1e1a24), null, 0f);
                seg.transform.localRotation = Quaternion.Euler(0, a, 0);
            }
            Cy(wheel, new Vector3(0, 0.06f, 0), new Vector3(0.8f, 0.04f, 0.8f), H(0x8a5a32), null, 0.008f);
            Cy(wheel, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.12f, 0.12f), gold, null, 0.008f);
            for (int k = 0; k < 4; k++) Rot(Cy(wheel, Quaternion.Euler(0, k * 90f, 0) * new Vector3(0, 0.24f, 0.18f), new Vector3(0.05f, 0.18f, 0.05f), gold, null, 0.006f), 90f, k * 90f, 0);
            var ball = S(tb, wc + new Vector3(0, 0.2f, 0.95f), Vector3.one * 0.12f, Color.white, Color.white * 0.4f, 0.006f).transform;
            c.anim.Add(T => { if (wheel != null) wheel.localRotation = Quaternion.Euler(0, T * 70f, 0); if (ball != null) ball.localPosition = wc + Quaternion.Euler(0, -T * 140f, 0) * new Vector3(0, 0.2f, 0.92f); });
            ChipStack(tb, new Vector3(-1.6f, 1.2f, 0.9f), 4, H(0xff5a8a)); ChipStack(tb, new Vector3(-1.2f, 1.2f, 1.1f), 6, H(0x4ac8ff));
            ChipStack(tb, new Vector3(-0.6f, 1.2f, -1.2f), 3, H(0x5aff9a)); ChipStack(tb, new Vector3(0.3f, 1.2f, 1.2f), 5, gold);
            Coll(c, rt.x - 1.6f, rt.z, 2f); Coll(c, rt.x + 1.6f, rt.z, 2f);
            // 의자 4개
            Vector3[] chairs = { new Vector3(-2.2f, 0, 2.6f), new Vector3(1.8f, 0, 2.5f), new Vector3(3.3f, 0, -1.6f), new Vector3(-4.6f, 0, -1.4f) };
            foreach (var cp in chairs) Chair(c, rt + cp, Mathf.Atan2(-cp.x, -cp.z) * Mathf.Rad2Deg, H(0xd888c8));
            // 주사위 테이블 (오른쪽)
            Vector3 dt = new Vector3(7.8f, 0, 1.4f);
            var dtt = new GameObject("dice_table").transform; dtt.SetParent(c.t, false); dtt.localPosition = dt;
            B(dtt, new Vector3(0, 0.55f, 0), new Vector3(4.2f, 1.1f, 2.8f), H(0x3a2a4a), null, 0.02f);
            B(dtt, new Vector3(0, 1.15f, 0), new Vector3(4.6f, 0.14f, 3.2f), H(0x5a4a6a), null, 0.015f);
            B(dtt, new Vector3(0, 1.23f, 0), new Vector3(4.1f, 0.03f, 2.7f), H(0x3e6a6a), null, 0f);
            NoShadow(B(dtt, new Vector3(0, 1.1f, -1.61f), new Vector3(4.6f, 0.06f, 0.04f), pink, pink * 0.85f, 0f));
            var d1 = Die(dtt, new Vector3(-0.6f, 1.75f, 0.1f), 0.9f);
            var d2 = Die(dtt, new Vector3(0.7f, 1.75f, -0.2f), 0.9f);
            c.anim.Add(T =>
            {
                if (d1 == null || d2 == null) return;
                float u = Mathf.Repeat(T * 0.3f, 1f), hop = u < 0.25f ? Mathf.Sin(u / 0.25f * Mathf.PI) * 0.6f : 0f;
                d1.localPosition = new Vector3(-0.6f, 1.72f + hop, 0.1f);
                d2.localPosition = new Vector3(0.7f, 1.72f + hop * 0.8f, -0.2f);
                float sp = u < 0.25f ? u / 0.25f : 1f, n = Mathf.Floor(T * 0.3f);
                d1.localRotation = Quaternion.Euler((n + sp) * 90f, 0, (n * 2 + sp) * 90f);
                d2.localRotation = Quaternion.Euler(0, (n + sp) * 90f, (n + sp) * 180f);
            });
            for (int k = 0; k < 6; k++) S(dtt, new Vector3(-1.6f + k * 0.5f, 1.27f, 1f), new Vector3(0.12f, 0.04f, 0.12f), Color.white, null, 0f);
            Coll(c, dt.x - 1f, dt.z, 1.6f); Coll(c, dt.x + 1f, dt.z, 1.6f);
            // 우승자 베팅 화면 (안쪽 벽 오른편)
            Vector3 sp0 = new Vector3(4f, 4.4f, hd - 0.25f);
            B(c, sp0, new Vector3(6.8f, 3.6f, 0.2f), gold, gold * 0.2f, 0.015f);
            NoShadow(B(c, sp0 + new Vector3(0, 0, -0.12f), new Vector3(6.4f, 3.2f, 0.04f), H(0x2a2440), H(0x100c20), 0f));
            Color[] race = { H(0x6ee36a), H(0xff9a3a), H(0xffc83a), H(0x9a6a4a) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 cp = sp0 + new Vector3(-2.4f + i * 1.6f, 0.2f, -0.16f);
                NoShadow(B(c, cp, new Vector3(1.3f, 2.2f, 0.03f), H(0x3a3458), H(0x1a1430), 0f));
                S(c.t, cp + new Vector3(0, 0.35f, -0.05f), new Vector3(0.8f, 0.8f, 0.2f), race[i], race[i] * 0.35f, 0.008f);
                S(c.t, cp + new Vector3(-0.14f, 0.42f, -0.15f), new Vector3(0.12f, 0.14f, 0.04f), H(0x2a1a14), null, 0f);
                S(c.t, cp + new Vector3(0.14f, 0.42f, -0.15f), new Vector3(0.12f, 0.14f, 0.04f), H(0x2a1a14), null, 0f);
                for (int k = 0; k < 3; k++) S(c.t, cp + new Vector3(-0.35f + k * 0.35f, -0.6f, -0.04f), new Vector3(0.18f, 0.18f, 0.04f), k == i % 3 ? H(0xff5a6a) : H(0x8a7aa8), k == i % 3 ? H(0x8a2030) : (Color?)null, 0f);
            }
            NoShadow(B(c, sp0 + new Vector3(-2.6f, 1.45f, -0.15f), new Vector3(0.9f, 0.18f, 0.03f), H(0x6aff8a), H(0x3aa04a), 0f));
            c.labels.Add(new KeyValuePair<string, Vector3>(L.T("우승자 베팅"), sp0 + new Vector3(0, 2.3f, -0.4f)));
            c.labels.Add(new KeyValuePair<string, Vector3>(L.T("룰렛"), rt + new Vector3(0, 3.2f, 0)));
            c.labels.Add(new KeyValuePair<string, Vector3>(L.T("주사위"), dt + new Vector3(0, 3.2f, 0)));
            // 네온 별 (오른쪽 벽)
            var smallStar = Geo.Frame("neon_star_s", Geo.StarPts(5, 0.55f, 0.24f), Geo.StarPts(5, 0.45f, 0.19f), 0.08f);
            Vector3[] ns = { new Vector3(hw - 0.25f, 5.2f, 5.5f), new Vector3(hw - 0.25f, 4.2f, 3.6f), new Vector3(hw - 0.25f, 5.8f, 2.2f), new Vector3(hw - 0.25f, 4.6f, 0.8f), new Vector3(hw - 0.25f, 3.3f, 7.4f) };
            for (int i = 0; i < ns.Length; i++)
            {
                Color nc = i % 2 == 0 ? H(0xd8a8ff) : H(0xffe070);
                var g = M(i == 0 ? starF : smallStar, c.t, ns[i], new Vector3(0, -90f, i * 12f), nc, 0f, nc * 0.85f);
                NoShadow(g);
                var gt = g.transform; float ph = i * 0.9f;
                c.anim.Add(T => { if (gt != null) gt.localScale = Vector3.one * (Mathf.Repeat(T * 0.8f + ph, 2f) < 0.15f ? 0.9f : 1f); });
            }
            for (int i = 0; i < 2; i++) NoShadow(M(smallStar, c.t, new Vector3(-0.5f + i * 1.6f, 5.6f - i * 0.8f, hd - 0.25f), new Vector3(0, 180f, 0), H(0xd8a8ff), 0f, H(0xb080ff)));
            // 벨벳 소파 (오른쪽 안 구석) + 작은 탁자
            Sofa(c, new Vector3(hw - 1.3f, 0, 6.4f), -90f, H(0x8a3a9a));
            Coll(c, hw - 1.3f, 5f, 1.3f); Coll(c, hw - 1.3f, 7.8f, 1.3f);
            Cy(c.t, new Vector3(8.6f, 0.45f, 6.8f), new Vector3(1.1f, 0.45f, 1.1f), H(0x6a3a7c), null, 0.015f);
            NoShadow(Cy(c.t, new Vector3(8.6f, 0.92f, 6.8f), new Vector3(1.2f, 0.03f, 1.2f), H(0xffe070), H(0x8a6a20), 0f));
            ChipStack(c.t, new Vector3(8.5f, 0.95f, 6.7f), 5, H(0xff5a8a)); ChipStack(c.t, new Vector3(8.8f, 0.95f, 6.9f), 3, H(0x4ac8ff));
            Coll(c, 8.6f, 6.8f, 0.7f);
            PointLight(c.t, rt + new Vector3(0, 4f, 0), H(0xffd0f0), 9f, 1f);
        }

        static void CoinStack(Transform t, Vector3 p, int n, Color gold)
        {
            for (int i = 0; i < n; i++) Cy(t, p + new Vector3(Mathf.Sin(i * 1.3f) * 0.02f, i * 0.06f, Mathf.Cos(i * 1.7f) * 0.02f), new Vector3(0.3f, 0.028f, 0.3f), gold, gold * 0.15f, 0.004f);
        }
        static void ChipStack(Transform t, Vector3 p, int n, Color col)
        {
            for (int i = 0; i < n; i++) Cy(t, p + new Vector3(0, i * 0.06f, 0), new Vector3(0.28f, 0.028f, 0.28f), i % 2 == 0 ? col : Color.white, null, 0.004f);
        }
        static Transform Die(Transform parent, Vector3 p, float s)
        {
            var t = new GameObject("die").transform;
            t.SetParent(parent, false);
            t.localPosition = p;
            B(t, Vector3.zero, Vector3.one * s, H(0xfaf6fa), null, 0.02f);
            float h = s / 2f + 0.005f, o = s * 0.25f, ps = s * 0.16f;
            Color pip = H(0x2a2440);
            System.Action<Vector3, Vector3, Vector3> Face = (n, u, v) =>
            {
                foreach (var q in new[] { Vector2.zero }) { }
            };
            Vector3[][] faces =
            {
                new[] { Vector3.up, Vector3.right, Vector3.forward }, new[] { Vector3.down, Vector3.right, Vector3.forward },
                new[] { Vector3.forward, Vector3.right, Vector3.up }, new[] { Vector3.back, Vector3.right, Vector3.up },
                new[] { Vector3.right, Vector3.up, Vector3.forward }, new[] { Vector3.left, Vector3.up, Vector3.forward },
            };
            int[] pips = { 1, 6, 2, 5, 3, 4 };
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = faces[f][0], u = faces[f][1], v = faces[f][2];
                var spots = new List<Vector2>();
                int k = pips[f];
                if (k % 2 == 1) spots.Add(Vector2.zero);
                if (k >= 2) { spots.Add(new Vector2(-1, -1)); spots.Add(new Vector2(1, 1)); }
                if (k >= 4) { spots.Add(new Vector2(-1, 1)); spots.Add(new Vector2(1, -1)); }
                if (k == 6) { spots.Add(new Vector2(-1, 0)); spots.Add(new Vector2(1, 0)); }
                foreach (var sp in spots)
                {
                    var g = S(t, n * h + u * sp.x * o + v * sp.y * o, new Vector3(ps, ps, ps), pip, null, 0f);
                    g.transform.localScale = Vector3.Scale(Vector3.one * ps, new Vector3(1f - Mathf.Abs(n.x) * 0.7f, 1f - Mathf.Abs(n.y) * 0.7f, 1f - Mathf.Abs(n.z) * 0.7f));
                }
            }
            return t;
        }
        static void Chair(Ctx c, Vector3 p, float rotY, Color col)
        {
            var t = new GameObject("chair").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            Cy(t, new Vector3(0, 0.3f, 0), new Vector3(0.12f, 0.3f, 0.12f), H(0x8a5a32), null, 0.008f);
            Cy(t, new Vector3(0, 0.03f, 0), new Vector3(0.7f, 0.03f, 0.7f), H(0x8a5a32), null, 0.008f);
            M(Geo.Lathe("chair_seat", new[] { new Vector2(0.5f, 0f), new Vector2(0.55f, 0.12f), new Vector2(0.5f, 0.24f), new Vector2(0f, 0.26f) }, 16), t, new Vector3(0, 0.6f, 0), Vector3.zero, col, 0.015f);
            S(t, new Vector3(0, 1.2f, 0.42f), new Vector3(1.0f, 0.9f, 0.3f), col, null, 0.015f);
        }
        static void Sofa(Ctx c, Vector3 p, float rotY, Color col)
        {
            var t = new GameObject("sofa").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            B(t, new Vector3(0, 0.4f, 0), new Vector3(4.4f, 0.8f, 1.6f), col * 0.85f, null, 0.02f);
            for (int k = -1; k <= 1; k++) S(t, new Vector3(k * 1.35f, 0.9f, -0.05f), new Vector3(1.4f, 0.4f, 1.4f), col, null, 0.015f);
            B(t, new Vector3(0, 1.3f, 0.6f), new Vector3(4.4f, 1.6f, 0.5f), col * 0.9f, null, 0.02f);
            for (int k = -1; k <= 1; k++)
            {
                S(t, new Vector3(k * 1.4f, 1.55f, 0.32f), new Vector3(1.35f, 1.2f, 0.35f), col * 1.05f, null, 0.012f);
                for (int j = 0; j < 2; j++) S(t, new Vector3(k * 1.4f + (j - 0.5f) * 0.5f, 1.55f, 0.15f), Vector3.one * 0.08f, col * 0.6f, null, 0f);
            }
            for (int s = -1; s <= 1; s += 2) Rot(Toon.Prim(PrimitiveType.Capsule, t, new Vector3(s * 2.25f, 0.85f, 0.05f), new Vector3(0.55f, 0.85f, 0.55f), col * 0.95f, 0.015f, null), 90f, 0, 0);
        }

        // =====================================================================
        // 발사 관제실
        // =====================================================================
        public static void Launch(Ctx c)
        {
            float hw = c.hw, hd = c.hd;
            Color grey = H(0x5a5e68), greyL = H(0x8a8e98), dark = H(0x2e3038);
            // 원형 콘솔 + 큰 빨간 버튼
            Vector3 cc = new Vector3(0, 0, 2.6f);
            var con = new GameObject("console_round").transform; con.SetParent(c.t, false); con.localPosition = cc;
            M(Geo.Lathe("con_round", new[] { new Vector2(2.6f, 0f), new Vector2(2.9f, 0.9f), new Vector2(3.0f, 1.0f), new Vector2(2.7f, 1.2f), new Vector2(1.3f, 1.45f), new Vector2(0f, 1.46f) }, 40), con, Vector3.zero, Vector3.zero, grey, 0.025f);
            NoShadow(M(Geo.Lathe("con_ring", new[] { new Vector2(2.98f, 0.92f), new Vector2(3.0f, 0.98f) }, 40, null, false), con, Vector3.zero, Vector3.zero, H(0xf2c230), 0f, H(0x6a5010)));
            Cy(con, new Vector3(0, 0.15f, 0), new Vector3(4.6f, 0.15f, 4.6f), dark, null, 0.015f);
            // 콘솔 위 버튼, 작은 화면
            for (int k = 0; k < 14; k++)
            {
                float a = (k / 14f) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 p = dir * 2.1f + Vector3.up * 1.38f;
                if (k % 3 == 0)
                {
                    var scr = B(con, p + Vector3.up * 0.05f, new Vector3(0.6f, 0.06f, 0.4f), H(0x1a2a2a), k % 2 == 0 ? H(0x1a6a4a) : H(0x1a4a7a), 0f);
                    scr.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-12f, 0, 0);
                }
                else
                {
                    Color bc = k % 4 == 1 ? H(0xff5a5a) : k % 4 == 2 ? H(0x6aff8a) : H(0xffd23c);
                    for (int j = 0; j < 3; j++) S(con, p + Quaternion.LookRotation(dir) * new Vector3((j - 1) * 0.18f, 0.04f, 0), new Vector3(0.12f, 0.07f, 0.12f), j == 1 ? H(0x6ad8ff) : bc, (j == 1 ? H(0x6ad8ff) : bc) * 0.6f, 0f);
                }
            }
            Cy(con, new Vector3(0, 1.65f, 0), new Vector3(1.6f, 0.2f, 1.6f), greyL, null, 0.015f);
            B(con, new Vector3(0, 1.88f, 0), new Vector3(1.3f, 0.12f, 1.3f), H(0x6a6e78), null, 0.012f);
            var btn = M(Geo.Lathe("big_btn", Geo.Dome(0.5f, 0.28f, 6), 24), con, new Vector3(0, 1.94f, 0), Vector3.zero, H(0xe8303a), 0.015f, H(0x6a1010));
            var bt = btn.transform;
            c.anim.Add(T => { if (bt != null) bt.localScale = new Vector3(1f, Mathf.Repeat(T, 1.2f) < 0.6f ? 1.1f : 0.9f, 1f); });
            // 열린 유리 덮개
            var lid = new GameObject("lid").transform; lid.SetParent(con, false); lid.localPosition = new Vector3(0, 1.94f, 0.65f); lid.localRotation = Quaternion.Euler(-70f, 0, 0);
            var box = Geo.Boxes("lid_box", LidBox());
            Glass(lid, "lid", box, new Vector3(0, 0, -0.65f), Vector3.one, new Color(0.85f, 0.95f, 1f, 0.2f));
            M(Geo.Boxes("lid_edge", LidEdge()), lid, new Vector3(0, 0, -0.65f), Vector3.zero, H(0xd8e8f0), 0.006f);
            PointLight(con, new Vector3(0, 2.6f, 0), H(0xff4040), 4f, 0.9f, c.anim, 0.5f);
            Coll(c, cc.x, cc.z, 3.1f);
            // 의자 3개
            Chair(c, cc + new Vector3(-2.9f, 0, -2.3f), 50f, H(0xd87a3a));
            Chair(c, cc + new Vector3(2.9f, 0, -2.3f), -50f, H(0xd87a3a));
            Chair(c, cc + new Vector3(3.6f, 0, 1.2f), -110f, H(0xd87a3a));
            // 레이더 모니터 (안쪽 왼편, 받침대)
            Vector3 rp = new Vector3(-3.6f, 0, 7.8f);
            Cy(c.t, rp + new Vector3(0, 0.08f, 0), new Vector3(1.6f, 0.08f, 1.2f), dark, null, 0.012f);
            Cy(c.t, rp + new Vector3(0, 1f, 0), new Vector3(0.3f, 0.9f, 0.3f), grey, null, 0.012f);
            B(c, rp + new Vector3(0, 2.7f, 0), new Vector3(3.4f, 2.3f, 0.4f), H(0x3a3e48), null, 0.02f);
            NoShadow(B(c, rp + new Vector3(0, 2.7f, -0.22f), new Vector3(3.0f, 1.95f, 0.04f), H(0x1a5a5a), H(0x0a3a3a), 0f));
            var rings = new Transform[3];
            for (int k = 1; k <= 3; k++) NoShadow(M(Geo.Tube("radar_r" + k, Geo.Arc(Vector3.zero, k * 0.4f, 0f, 180f, 16), q => 0.018f, 4), c.t, rp + new Vector3(0, 1.85f, -0.25f), Vector3.zero, H(0x7affd8), 0f, H(0x3aaa8a)));
            var sweep = new GameObject("sweep").transform; sweep.SetParent(c.t, false); sweep.localPosition = rp + new Vector3(0, 1.85f, -0.26f);
            NoShadow(B(sweep, new Vector3(0.6f, 0, 0), new Vector3(1.2f, 0.03f, 0.01f), H(0xb0ffe0), H(0x7affd0), 0f));
            c.anim.Add(T => { if (sweep != null) sweep.localRotation = Quaternion.Euler(0, 0, Mathf.PingPong(T * 90f, 180f)); });
            Color[] blip = { H(0x6aff8a), H(0x7ad8ff), H(0xffe05a) };
            for (int k = 0; k < 3; k++) NoShadow(S(c.t, rp + new Vector3(-0.6f + k * 0.55f, 2.2f + Hash(k) * 0.5f, -0.26f), new Vector3(0.16f, 0.16f, 0.02f), blip[k], blip[k] * 0.8f, 0f));
            NoShadow(M(Geo.Tube("radar_t", Geo.Circle(0.12f, 12), q => 0.015f, 4, false, 1f, 1f, true), c.t, rp + new Vector3(1.1f, 3.4f, -0.26f), Vector3.zero, H(0xff5a5a), 0f, H(0xaa2020)));
            Coll(c, rp.x, rp.z, 1.4f);
            // 둥근 창 + 밖에 서 있는 로켓 (안쪽 벽 오른편)
            Vector3 wp = new Vector3(6.6f, 4.3f, hd - 0.1f);
            NoShadow(Rot(Cy(c.t, wp + new Vector3(0, 0, 0.02f), new Vector3(5.6f, 0.05f, 5.6f), H(0xf0a868), H(0xc87840), 0f), 90f, 0, 0));
            NoShadow(Rot(Cy(c.t, wp + new Vector3(0, -1.6f, -0.02f), new Vector3(4.6f, 0.04f, 2.2f), H(0xe8905a), H(0xa8603a), 0f), 90f, 0, 0));
            for (int k = 0; k < 4; k++) NoShadow(Rot(S(c.t, wp + new Vector3(-1.8f + k * 1.1f + Hash(k) * 0.4f, -1.2f - Hash(k + 4) * 0.6f, -0.08f), new Vector3(0.45f, 0.22f, 0.05f), H(0xb86a48), H(0x6a3a28), 0f), 0, 0, 0));
            var rk = new GameObject("rocket").transform; rk.SetParent(c.t, false); rk.localPosition = wp + new Vector3(0.6f, -1.9f, -0.4f); rk.localScale = Vector3.one * 0.85f;
            B(rk, new Vector3(0, 0.15f, 0), new Vector3(2.2f, 0.3f, 0.6f), H(0xb8b0a8), H(0x5a5048), 0.012f);
            M(Geo.Lathe("rocket_body", new[] { new Vector2(0.45f, 0f), new Vector2(0.55f, 0.8f), new Vector2(0.5f, 2f), new Vector2(0.3f, 2.6f), new Vector2(0f, 2.9f) }, 20), rk, new Vector3(0, 0.3f, 0), Vector3.zero, H(0xfaf2e8), 0.015f, H(0x4a4038));
            M(Geo.Lathe("rocket_nose", new[] { new Vector2(0.42f, 0f), new Vector2(0.3f, 0.4f), new Vector2(0f, 0.72f) }, 20), rk, new Vector3(0, 2.5f, 0), Vector3.zero, H(0xe0603a), 0.012f, H(0x5a2010));
            S(rk, new Vector3(0, 1.8f, -0.48f), new Vector3(0.45f, 0.45f, 0.1f), H(0x6ad0e8), H(0x2a6a7a), 0.008f);
            for (int s = -1; s <= 1; s += 2) Rot(B(rk, new Vector3(s * 0.6f, 0.6f, 0), new Vector3(0.45f, 0.9f, 0.12f), H(0xe0603a), H(0x5a2010), 0.01f), 0, 0, s * 18f);
            var rimPath = Geo.Circle(2.85f, 48);
            M(Geo.Tube("porthole", rimPath, q => 0.38f, 10, false, 1f, 1f, true), c.t, wp + new Vector3(0, 0, -0.15f), Vector3.zero, H(0x7a7e88), 0.02f);
            for (int k = 0; k < 18; k++) { float a = k / 18f * Mathf.PI * 2f; S(c.t, wp + new Vector3(Mathf.Cos(a) * 2.85f, Mathf.Sin(a) * 2.85f, -0.5f), Vector3.one * 0.14f, H(0x9a9ea8), null, 0.006f); }
            PointLight(c.t, wp + new Vector3(0, 0, -2f), H(0xffc080), 9f, 1f);
            // 미사일 진열대 (왼쪽 벽)
            Vector3 mr = new Vector3(-hw + 1.1f, 0, 1.5f);
            var rack = new GameObject("missile_rack").transform; rack.SetParent(c.t, false); rack.localPosition = mr; rack.localRotation = Quaternion.Euler(0, 90f, 0);
            B(rack, new Vector3(0, 0.3f, 0), new Vector3(6.2f, 0.6f, 1.2f), dark, null, 0.015f);
            B(rack, new Vector3(0, 2.2f, 0.45f), new Vector3(6.2f, 0.12f, 0.15f), grey, null, 0.01f);
            for (int s = -1; s <= 1; s += 2) B(rack, new Vector3(s * 3f, 1.3f, 0.45f), new Vector3(0.15f, 2.2f, 0.15f), grey, null, 0.01f);
            string[] ids = { "trail_duck", "trail_firework", "trail_gift", "trail_plane", "trail_base" };
            for (int i = 0; i < ids.Length; i++)
            {
                var slot = new GameObject("m_" + ids[i]).transform;
                slot.SetParent(rack, false);
                slot.localPosition = new Vector3(-2.4f + i * 1.2f, 0.65f, 0f);
                Cy(rack, slot.localPosition + new Vector3(0, -0.02f, 0), new Vector3(0.7f, 0.04f, 0.7f), greyL, null, 0.008f);
                var inner = new GameObject("model").transform; inner.SetParent(slot, false); inner.localScale = Vector3.one * 0.55f; inner.localPosition = new Vector3(0, 0.6f, 0);
                if (c.missile == null || !c.missile(ids[i], inner)) FallbackMissile(inner, i);
            }
            Coll(c, mr.x, mr.z - 2f, 1.2f); Coll(c, mr.x, mr.z, 1.2f); Coll(c, mr.x, mr.z + 2f, 1.2f);
            // 벽 제어판들
            ControlPanel(c, new Vector3(-8.6f, 4.6f, hd - 0.25f), 0f, 3.4f, 2.4f, 1);
            ControlPanel(c, new Vector3(-0.6f, 5.4f, hd - 0.25f), 0f, 2.6f, 2f, 2);
            ControlPanel(c, new Vector3(-hw + 0.25f, 4.6f, -4.6f), -90f, 3f, 2.2f, 3);
            ControlPanel(c, new Vector3(hw - 0.25f, 4.4f, 3.2f), 90f, 2.4f, 2.8f, 4);
            DeskPanel(c, new Vector3(hw - 1.2f, 0, -1.8f), -90f);
            DeskPanel(c, new Vector3(-5.6f, 0, 7.8f), 180f);
            Coll(c, hw - 1.2f, -1.8f, 1.3f); Coll(c, -5.6f, 7.8f, 1f);
            // 천장 경고등 (빨강, 천천히 깜빡)
            var warn = S(c.t, new Vector3(0, c.h - 0.4f, 2.6f), new Vector3(0.6f, 0.4f, 0.6f), H(0xff5040), H(0x8a1a10), 0.01f);
            var wr = warn.GetComponent<Renderer>();
            Material on = Toon.Mat(H(0xff5040), 0.01f, H(0xff3020)), off = Toon.Mat(H(0xc04030), 0.01f, H(0x401008));
            c.anim.Add(T => { if (wr != null) wr.sharedMaterial = Mathf.Repeat(T, 1.6f) < 0.8f ? on : off; });
        }

        static Geo.BoxList LidBox()
        {
            var L = new Geo.BoxList();
            L.Add(new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.04f, 1.3f));
            L.Add(new Vector3(0, 0.22f, -0.65f), new Vector3(1.3f, 0.46f, 0.04f));
            L.Add(new Vector3(0.65f, 0.22f, 0), new Vector3(0.04f, 0.46f, 1.3f));
            L.Add(new Vector3(-0.65f, 0.22f, 0), new Vector3(0.04f, 0.46f, 1.3f));
            return L;
        }
        static Geo.BoxList LidEdge()
        {
            var L = new Geo.BoxList();
            L.Add(new Vector3(0, 0.47f, -0.65f), new Vector3(1.34f, 0.05f, 0.05f));
            L.Add(new Vector3(0.65f, 0.47f, 0), new Vector3(0.05f, 0.05f, 1.34f));
            L.Add(new Vector3(-0.65f, 0.47f, 0), new Vector3(0.05f, 0.05f, 1.34f));
            L.Add(new Vector3(0, 0.47f, 0.65f), new Vector3(1.34f, 0.05f, 0.05f));
            return L;
        }

        static void FallbackMissile(Transform t, int i)
        {
            Color body = i % 2 == 0 ? H(0xf4f0ff) : H(0xffd23c);
            M(Geo.Lathe("fb_missile", new[] { new Vector2(0.4f, 0f), new Vector2(0.45f, 1.2f), new Vector2(0.3f, 1.8f), new Vector2(0f, 2.2f) }, 16), t, Vector3.zero, Vector3.zero, body, 0.02f);
            for (int s = 0; s < 3; s++) Rot(B(t, Quaternion.Euler(0, s * 120f, 0) * new Vector3(0, 0.3f, 0.45f), new Vector3(0.08f, 0.6f, 0.4f), H(0xe8505b), null, 0.01f), 0, s * 120f, 0);
        }

        static void ControlPanel(Ctx c, Vector3 p, float rotY, float w, float h, int seed)
        {
            var t = new GameObject("ctrl_panel").transform;
            t.SetParent(c.t, false);
            t.localPosition = p;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            B(t, Vector3.zero, new Vector3(w, h, 0.25f), H(0x4a4e58), null, 0.015f);
            Color[] sc = { H(0x2a8a6a), H(0x2a6a9a), H(0x8a6a2a), H(0x6a2a4a) };
            Color[] ln = { H(0x7affb0), H(0x7ad8ff), H(0xffd060), H(0xff7aa0) };
            NoShadow(B(t, new Vector3(-w * 0.15f, h * 0.08f, -0.14f), new Vector3(w * 0.6f, h * 0.65f, 0.03f), H(0x1a2228), sc[seed % 4] * 0.4f, 0f));
            for (int k = 0; k < 4; k++)
            {
                float y = h * 0.3f - k * h * 0.14f, len = w * (0.2f + Hash(seed * 7 + k) * 0.35f);
                NoShadow(B(t, new Vector3(-w * 0.42f + len / 2f, y, -0.16f), new Vector3(len, 0.06f, 0.02f), ln[(seed + k) % 4], ln[(seed + k) % 4] * 0.8f, 0f));
            }
            NoShadow(M(Geo.Tube("cp_ring" + seed, Geo.Circle(0.22f, 14), q => 0.03f, 4, false, 1f, 1f, true), t, new Vector3(-w * 0.15f + w * 0.15f, -h * 0.05f, -0.17f), Vector3.zero, ln[(seed + 2) % 4], 0f, ln[(seed + 2) % 4] * 0.8f));
            for (int k = 0; k < 3; k++)
            {
                Color bc = k == 0 ? H(0xff5a5a) : k == 1 ? H(0x6aff8a) : H(0xffd23c);
                S(t, new Vector3(w * 0.36f, h * 0.3f - k * h * 0.22f, -0.15f), new Vector3(0.2f, 0.2f, 0.1f), bc, bc * 0.6f, 0f);
            }
            for (int k = 0; k < 4; k++) B(t, new Vector3(-w * 0.35f + k * w * 0.18f, -h * 0.38f, -0.15f), new Vector3(w * 0.1f, 0.12f, 0.05f), k == 1 ? H(0xff5a5a) : H(0xd8d0c0), null, 0.006f);
        }

        static void DeskPanel(Ctx c, Vector3 at, float rotY)
        {
            var t = new GameObject("desk_panel").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, rotY, 0);
            M(Geo.Wedge("dp_wedge", 2.4f, 2f, 1.4f, 0.6f), t, Vector3.zero, Vector3.zero, H(0x4a4e58), 0.02f);
            var sl = B(t, new Vector3(0, 1.5f, -0.35f), new Vector3(2.1f, 0.9f, 0.04f), H(0x1a2228), H(0x1a3a3a), 0f);
            sl.transform.localRotation = Quaternion.Euler(-48f, 0, 0);
            NoShadow(sl);
            for (int k = 0; k < 5; k++)
            {
                Color bc = k % 3 == 0 ? H(0xff5a5a) : k % 3 == 1 ? H(0x6aff8a) : H(0x6ad8ff);
                var b = S(t, new Vector3(-0.8f + k * 0.4f, 1.25f, -0.62f), new Vector3(0.15f, 0.15f, 0.08f), bc, bc * 0.6f, 0f);
                b.transform.localRotation = Quaternion.Euler(-48f, 0, 0);
            }
        }
    }
}
