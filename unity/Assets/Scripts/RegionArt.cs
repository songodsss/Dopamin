using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 지역 테마 소품 (제미나이 그림 /mnt/project-files/map/region_refs/ 기준) ----------
    // 퀄리티 + 가벼움:
    //  - 소품은 코드로 만든 모양(각진 크리스탈, 울퉁불퉁 바위, 반구 갓, 원뿔, 도넛…)을 쓰고
    //  - 지역마다 전부 한 메시로 합쳐서 그림 (정점색 = 소품 색, 정점 알파 = 빛남). 지역 하나가 그리기 1~2번
    //  - 움직이는 것(포자 주머니, 유사 소용돌이)과 캐는 것(파밍거리)만 따로
    public static class PropMesh
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static Mesh Get(string k)
        {
            Mesh m;
            if (cache.TryGetValue(k, out m) && m != null) return m;
            switch (k)
            {
                case "cube": m = Prim(PrimitiveType.Cube); break;
                case "sphere": m = Ball(12, 7, 0f); break;    // 기본 구(768면)보다 가벼운 구
                case "cyl": m = Prim(PrimitiveType.Cylinder); break;
                case "capsule": m = Ball(10, 8, 0.5f); break; // 가벼운 캡슐 (높이 2, 반지름 0.5)
                case "crys": m = Crystal(6); break;
                case "crys4": m = Crystal(4); break;
                case "dome": m = Dome(14, 6); break;
                case "cone": m = Cone(16, 0.2f); break;
                case "spike": m = Cone(8, 0f); break;
                case "hex": m = Cone(6, 0.5f); break;          // 육각 기둥 (현무암)
                case "torus": m = Torus(18, 8, 0.36f, 0.14f); break;
                default:
                    if (k.StartsWith("rock")) { int seed; int.TryParse(k.Substring(4), out seed); m = Rock(seed); }
                    else m = Prim(PrimitiveType.Cube);
                    break;
            }
            cache[k] = m;
            return m;
        }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(g);
            return m;
        }

        // 면마다 따로 정점 (각진 느낌)
        static Mesh Flat(List<Vector3> tri)
        {
            var v = new Vector3[tri.Count]; var n = new Vector3[tri.Count]; var t = new int[tri.Count];
            for (int i = 0; i < tri.Count; i += 3)
            {
                Vector3 a = tri[i], b = tri[i + 1], c = tri[i + 2], nn = Vector3.Cross(b - a, c - a).normalized;
                v[i] = a; v[i + 1] = b; v[i + 2] = c; n[i] = n[i + 1] = n[i + 2] = nn; t[i] = i; t[i + 1] = i + 1; t[i + 2] = i + 2;
            }
            var m = new Mesh { vertices = v, normals = n, triangles = t };
            m.RecalculateBounds();
            return m;
        }

        // 크리스탈: 각기둥(바닥 y=0, 반지름 0.5) + 뾰족 머리(높이 1)
        static Mesh Crystal(int sides)
        {
            var L = new List<Vector3>();
            float body = 0.72f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f), b1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                Vector3 t0 = b0 * 1.06f + Vector3.up * body, t1 = b1 * 1.06f + Vector3.up * body, tip = Vector3.up;
                L.Add(b0); L.Add(t0); L.Add(t1); L.Add(b0); L.Add(t1); L.Add(b1);
                L.Add(t0); L.Add(tip); L.Add(t1);
                L.Add(b1); L.Add(Vector3.zero); L.Add(b0);
            }
            return Flat(L);
        }

        // 울퉁불퉁한 바위 (각진 이십면체를 비틈). 지름 약 1, 가운데 기준
        static Mesh Rock(int seed)
        {
            var rnd = new System.Random(seed * 7919 + 13);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < p.Count; i++)
            {
                float r = 0.5f * (0.78f + (float)rnd.NextDouble() * 0.4f);
                Vector3 q = p[i].normalized * r;
                q.y = Mathf.Max(q.y, -0.3f) * (q.y > 0 ? 0.85f : 1f); // 바닥은 평평하게
                p[i] = q;
            }
            var L = new List<Vector3>();
            for (int i = 0; i < f.Length; i += 3) { L.Add(p[f[i]]); L.Add(p[f[i + 1]]); L.Add(p[f[i + 2]]); }
            return Flat(L);
        }

        // 구 / 캡슐 (stretch: 위아래로 늘리는 길이)
        static Mesh Ball(int seg, int rings, float stretch)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = -Mathf.PI / 2f + Mathf.PI * r / rings;
                for (int s = 0; s <= seg; s++)
                {
                    float th = s / (float)seg * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(th) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(th) * Mathf.Cos(phi));
                    v.Add(d * 0.5f + Vector3.up * (d.y >= 0f ? stretch : -stretch)); n.Add(d);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = r * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // 반구 (바닥 y=0, 반지름 0.5) + 바닥 뚜껑
        static Mesh Dome(int seg, int rings)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = r / (float)rings * Mathf.PI * 0.5f;
                for (int s = 0; s <= seg; s++)
                {
                    float th = s / (float)seg * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(th) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(th) * Mathf.Cos(phi));
                    v.Add(d * 0.5f); n.Add(d);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = r * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
            int ci = v.Count; v.Add(Vector3.zero); n.Add(Vector3.down);
            for (int s = 0; s <= seg; s++) { float th = s / (float)seg * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(th) * 0.5f, 0, Mathf.Sin(th) * 0.5f)); n.Add(Vector3.down); }
            for (int s = 0; s < seg; s++) { t.Add(ci); t.Add(ci + 1 + s); t.Add(ci + 2 + s); }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        // 원뿔 (바닥 y=0 반지름 0.5, 꼭대기 y=1 반지름 top)
        static Mesh Cone(int seg, float top)
        {
            var L = new List<Vector3>();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f), b1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * top, 1, Mathf.Sin(a0) * top), t1 = new Vector3(Mathf.Cos(a1) * top, 1, Mathf.Sin(a1) * top);
                L.Add(b0); L.Add(t0); L.Add(t1); if (top > 0f) { L.Add(b0); L.Add(t1); L.Add(b1); L.Add(t0); L.Add(Vector3.up); L.Add(t1); } else { L[L.Count - 1] = b1; }
                L.Add(b1); L.Add(Vector3.zero); L.Add(b0);
            }
            return Flat(L);
        }

        static Mesh Torus(int seg, int side, float R, float r)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; Vector3 c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= side; j++)
                {
                    float b = j / (float)side * Mathf.PI * 2f; Vector3 d = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c * R + d * r); n.Add(d);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = a + 1, c = a + side + 1, d = c + 1;
                    t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }

    // 여러 소품을 한 메시로 합침 (정점색 + 빛남=정점 알파)
    public class PropBatch
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();
        public int Count { get { return v.Count; } }

        public void Add(string mesh, Vector3 pos, Quaternion rot, Vector3 scale, Color col, float glow = 0f)
        {
            var m = PropMesh.Get(mesh);
            var M = Matrix4x4.TRS(pos, rot, scale);
            var MN = M.inverse.transpose;
            var mv = m.vertices; var mn = m.normals; var mt = m.triangles;
            int b = v.Count;
            col.a = 1f - Mathf.Clamp01(glow);
            for (int i = 0; i < mv.Length; i++) { v.Add(M.MultiplyPoint3x4(mv[i])); n.Add(MN.MultiplyVector(mn[i]).normalized); c.Add(col); }
            for (int i = 0; i < mt.Length; i++) t.Add(b + mt[i]);
        }
        public void Add(string mesh, Vector3 pos, Vector3 euler, Vector3 scale, Color col, float glow = 0f) { Add(mesh, pos, Quaternion.Euler(euler), scale, col, glow); }

        public GameObject Build(Transform parent, string name, float outline = 0.035f, bool shadows = true)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            if (v.Count == 0) return g;
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Toon.Mat(Color.white, outline, null, true);
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
    }

    public partial class Game
    {
        Color RHex(uint c) { return DB.Hex(c); }
        static readonly Color SnowC = new Color(0.98f, 0.98f, 1f), CreamC = new Color(0.95f, 0.92f, 0.83f);

        // 지역 안 아무 데나 (가운데 탐사지점 소품, 웅덩이, 용암, 부딪힘 원은 피해서)
        bool RegPoint(RegionDef g, float minW, out float x, out float z, bool seeded, float minD = 0.12f, float maxD = 0.98f)
        {
            for (int i = 0; i < 50; i++)
            {
                float a = seeded ? RR(0, Mathf.PI * 2f) : U.R(0, Mathf.PI * 2f), d = (seeded ? RR(minD, maxD) : U.R(minD, maxD)) * g.r;
                x = g.x + Mathf.Cos(a) * d; z = g.z + Mathf.Sin(a) * d;
                if (Region.W(g, x, z) < minW) continue;
                float rr = Mathf.Sqrt(x * x + z * z);
                if (rr < Cfg.VillageR + 10f || rr > Cfg.WorldR - 18f) continue; // 마을 안, 바깥 산맥 비탈은 빼고
                bool bad = false;
                foreach (var s in spots) if (U.DistXZ(new Vector3(x, 0, z), new Vector3(s.x, 0, s.z)) < (s.id == "ruin" ? 14f : s.id == "ice" ? 12f : 10f)) bad = true;
                if (bad) continue;
                if (Region.CircAt(x, z) != null || Region.LavaDist(x, z) < 1.8f) continue;
                foreach (var c in colls) { float dx = x - c.x, dz = z - c.y; if (dx * dx + dz * dz < (c.z + 1.4f) * (c.z + 1.4f)) { bad = true; break; } }
                if (bad) continue;
                return true;
            }
            x = g.x; z = g.z;
            return false;
        }

        Vector3 G(float x, float z, float up = 0f) { return U.OnGround(x, z, up); }
        static Quaternion Yaw(float d) { return Quaternion.Euler(0, d, 0); }

        // ---------- 소품 조각 ----------
        // 크리스탈 무리: 큰 것 하나 + 바깥으로 기운 작은 것들
        void PCrystals(PropBatch B, Vector3 at, float s, Color c, float glow, int n, System.Func<float, float, float> R, string mesh = "crys")
        {
            float yaw0 = R(0, 360);
            B.Add(mesh, at, Quaternion.Euler(R(-6, 6), yaw0, R(-6, 6)), new Vector3(s * 0.55f, s * 1.7f, s * 0.55f), c, glow);
            for (int i = 1; i < n; i++)
            {
                float a = yaw0 + i * 360f / (n - 1) + R(-20, 20), hh = s * R(0.6f, 1.15f), tilt = R(18, 38);
                Vector3 off = Yaw(a) * new Vector3(0, 0, s * 0.32f);
                Color cc = Color.Lerp(c, Color.white, R(0f, 0.18f));
                B.Add(mesh, at + off - Vector3.up * 0.05f, Yaw(a) * Quaternion.Euler(tilt, 0, 0), new Vector3(s * 0.38f, hh, s * 0.38f), cc, glow);
            }
        }

        // 각진 바위 (+ 눈 모자 + 고드름)
        void PRock(PropBatch B, Vector3 at, Vector3 size, Color c, System.Func<float, float, float> R, bool snow = false, bool icicles = false)
        {
            string rk = "rock" + (int)R(0, 6);
            float yaw = R(0, 360);
            B.Add(rk, at + Vector3.up * size.y * 0.32f, Quaternion.Euler(R(-6, 6), yaw, R(-6, 6)), size, c);
            if (snow)
            {
                B.Add("dome", at + Vector3.up * size.y * 0.62f, Yaw(yaw + R(-20, 20)), new Vector3(size.x * 1.02f, size.y * 0.42f, size.z * 1.02f), SnowC);
                B.Add("sphere", at + Vector3.up * size.y * 0.66f, Yaw(yaw), new Vector3(size.x * 0.96f, size.y * 0.12f, size.z * 0.96f), SnowC);
            }
            if (icicles)
                for (int i = 0; i < 5; i++)
                {
                    float a = yaw + i * 72f + R(-15, 15), l = R(0.35f, 0.8f) * size.y;
                    Vector3 o = Yaw(a) * new Vector3(0, 0, size.z * 0.46f);
                    B.Add("spike", at + o + Vector3.up * (size.y * 0.66f), Quaternion.Euler(180, 0, 0), new Vector3(0.28f, l, 0.28f), RHex(0xd8f4ff), 0.15f);
                }
        }

        void PMushroom(PropBatch B, Vector3 at, float h, Color cap, Color dot, System.Func<float, float, float> R)
        {
            float cr = h * R(0.75f, 0.95f), sr = h * 0.13f, lean = R(-5, 5);
            B.Add("cyl", at + Vector3.up * h * 0.5f, Quaternion.Euler(lean, 0, R(-5, 5)), new Vector3(sr * 2f, h * 0.5f, sr * 2f), RHex(0xf6ead2));
            B.Add("cyl", at + Vector3.up * h * 0.12f, Quaternion.identity, new Vector3(sr * 2.6f, h * 0.12f, sr * 2.6f), RHex(0xf0e0c4)); // 밑동
            B.Add("cyl", at + Vector3.up * (h - 0.05f), Quaternion.identity, new Vector3(cr * 0.92f, 0.05f, cr * 0.92f), RHex(0xf8dcb0), 0.25f); // 갓 아래 주름 (살짝 빛)
            B.Add("dome", at + Vector3.up * (h - 0.1f), Yaw(R(0, 360)), new Vector3(cr, cr * 0.58f, cr), cap, 0.08f);
            int nd = 7;
            for (int i = 0; i < nd; i++)
            {
                float a = i * 360f / nd + R(-15, 15), rr = i == 0 ? 0f : R(0.22f, 0.36f) * cr;
                float y = Mathf.Sqrt(Mathf.Max(0.02f, 0.25f - (rr / cr) * (rr / cr))) * cr * 0.58f * 2f;
                Vector3 p = at + Vector3.up * (h - 0.1f + y * 0.98f) + Yaw(a) * new Vector3(0, 0, rr);
                B.Add("sphere", p, Quaternion.identity, new Vector3(cr * 0.16f, cr * 0.05f, cr * 0.16f), dot, 0.15f);
            }
        }

        void PGlowShroom(PropBatch B, Vector3 at, float s)
        {
            B.Add("cyl", at + Vector3.up * s * 0.45f, Quaternion.identity, new Vector3(s * 0.28f, s * 0.45f, s * 0.28f), RHex(0xf2f0c8), 0.2f);
            B.Add("dome", at + Vector3.up * s * 0.85f, Quaternion.identity, new Vector3(s * 1.1f, s * 0.7f, s * 1.1f), RHex(0x9dff6a), 0.65f);
        }

        void PPillar(PropBatch B, Vector3 at, float h, float yaw, bool broken, System.Func<float, float, float> R)
        {
            Color st = RHex(0xf0dcc0), st2 = RHex(0xe2c9a6);
            B.Add("cube", at + Vector3.up * 0.3f, Yaw(yaw), new Vector3(2.0f, 0.6f, 2.0f), st2);
            B.Add("cube", at + Vector3.up * (h * 0.5f + 0.3f), Yaw(yaw), new Vector3(1.5f, h, 1.5f), st);
            if (broken) { B.Add("rock" + (int)R(0, 6), at + Yaw(yaw) * new Vector3(1.6f, 0.4f, 0.8f), Yaw(R(0, 360)), new Vector3(1.4f, 0.9f, 1.2f), st2); return; }
            B.Add("cube", at + Vector3.up * (h + 0.55f), Yaw(yaw), new Vector3(2.1f, 0.55f, 2.1f), st2);
            // 파란 띠 + 금 마름모 (네 면)
            B.Add("cube", at + Vector3.up * (h * 0.62f), Yaw(yaw), new Vector3(1.56f, h * 0.38f, 1.56f), RHex(0x9aa8e8));
            for (int i = 0; i < 4; i++)
            {
                var q = Yaw(yaw + i * 90f);
                B.Add("cube", at + Vector3.up * (h * 0.62f) + q * new Vector3(0, 0, 0.79f), q * Quaternion.Euler(0, 0, 45), new Vector3(0.42f, 0.42f, 0.06f), RHex(0xffd84a), 0.35f);
            }
        }

        void PArch(PropBatch B, Vector3 at, float yaw, float w, float h)
        {
            Color st = RHex(0xf0dcc0);
            var q = Yaw(yaw);
            for (int s = -1; s <= 1; s += 2) B.Add("cube", at + q * new Vector3(s * w * 0.5f, h * 0.35f, 0), q, new Vector3(1.3f, h * 0.7f, 1.4f), st);
            int n = 7;
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI;
                Vector3 p = new Vector3(Mathf.Cos(a) * w * 0.5f, h * 0.7f + Mathf.Sin(a) * w * 0.42f, 0);
                B.Add("cube", at + q * p, q * Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f), new Vector3(1.2f, 1.0f, 1.4f), i % 2 == 0 ? st : RHex(0xe6d0b0));
            }
        }

        void PScrapPile(PropBatch B, Vector3 at, float s, System.Func<float, float, float> R)
        {
            uint[] cs = { 0xffc93c, 0x6a9ae8, 0xe8708a, 0xb8bccb, 0xf0f0f4, 0x9a9fae };
            B.Add("rock" + (int)R(0, 6), at + Vector3.up * 0.15f * s, Yaw(R(0, 360)), new Vector3(2.6f, 0.7f, 2.3f) * s, RHex(0x8a7a80));
            for (int i = 0; i < 7; i++)
            {
                float a = R(0, 360), d = R(0, 0.9f) * s, ss = R(0.45f, 0.85f) * s;
                Vector3 p = at + Yaw(a) * new Vector3(0, 0, d) + Vector3.up * (ss * 0.45f + (0.9f * s - d) * 0.35f);
                B.Add(R(0, 1) < 0.75f ? "cube" : "cyl", p, Quaternion.Euler(R(-25, 25), R(0, 90), R(-25, 25)), new Vector3(ss, ss * R(0.6f, 1f), ss), RHex(cs[(int)R(0, cs.Length - 0.01f)]));
            }
            B.Add("torus", at + Yaw(R(0, 360)) * new Vector3(0, 0, s * 0.9f) + Vector3.up * 0.45f * s, Quaternion.Euler(R(55, 80), R(0, 360), 0), Vector3.one * 1.3f * s, RHex(0x8a8f9e)); // 톱니/타이어
        }

        void PVent(PropBatch B, Vector3 at, float s, Color body, Color rim, Color top, float topGlow)
        {
            B.Add("cone", at - Vector3.up * 0.1f, Quaternion.identity, new Vector3(2.4f * s, 1.3f * s, 2.4f * s), body);
            B.Add("cyl", at + Vector3.up * (1.18f * s), Quaternion.identity, new Vector3(1.0f * s, 0.06f, 1.0f * s), rim);
            B.Add("cyl", at + Vector3.up * (1.22f * s), Quaternion.identity, new Vector3(0.7f * s, 0.05f, 0.7f * s), top, topGlow);
        }

        void PPool(PropBatch B, Region.Circ c)
        {
            Vector3 at = G(c.x, c.z);
            B.Add("cyl", at + Vector3.up * 0.04f, Quaternion.identity, new Vector3(c.r * 2f + 2.2f, 0.12f, c.r * 2f + 2.2f), CreamC);
            B.Add("torus", at + Vector3.up * 0.2f, Quaternion.identity, new Vector3(c.r * 2.75f, 1.2f, c.r * 2.75f), RHex(0xf6efdc));
            B.Add("torus", at + Vector3.up * 0.12f, Quaternion.identity, new Vector3(c.r * 2.9f, 0.9f, c.r * 2.9f), RHex(0xe8c860));
            B.Add("cyl", at + Vector3.up * 0.18f, Quaternion.identity, new Vector3(c.r * 2f, 0.04f, c.r * 2f), RHex(0x52e0d6), 0.3f);
            B.Add("cyl", at + Vector3.up * 0.2f, Quaternion.identity, new Vector3(c.r * 1.1f, 0.04f, c.r * 1.1f), RHex(0x8ff4ea), 0.35f); // 가운데 밝은 물
        }

        // ---------- 파밍거리 모양 ----------
        Transform RegNodeModel(string reg, string k, Vector3 pos)
        {
            var t = new GameObject("RegNode_" + reg).transform;
            t.SetParent(world, false);
            t.position = pos;
            t.rotation = Yaw(U.R(0, 360));
            var B = new PropBatch();
            System.Func<float, float, float> R = U.R;
            Vector3 o = Vector3.zero;
            switch (reg)
            {
                case "ice": PCrystals(B, o, 1.15f, RHex(0x8fe8ff), 0.35f, 5, R); B.Add("sphere", o, Quaternion.identity, new Vector3(2.4f, 0.45f, 2.4f), SnowC); break;
                case "geyser": PCrystals(B, o, 1.0f, RHex(0xffd84a), 0.35f, 5, R); B.Add("sphere", o, Quaternion.identity, new Vector3(2.3f, 0.4f, 2.3f), RHex(0xe8c860)); break;
                case "shroomf":
                    PGlowShroom(B, o, 1.25f); PGlowShroom(B, new Vector3(0.75f, 0, 0.3f), 0.7f); PGlowShroom(B, new Vector3(-0.5f, 0, -0.6f), 0.55f);
                    B.Add("sphere", o, Quaternion.identity, new Vector3(2.2f, 0.35f, 2.2f), RHex(0xa47ce6)); break;
                case "wreck": PScrapPile(B, o, 0.85f, R); break;
                case "ruin":
                    B.Add("sphere", new Vector3(0, 0.62f, 0), Quaternion.identity, new Vector3(1.15f, 1.2f, 1.15f), RHex(0xe0703a));
                    B.Add("cyl", new Vector3(0, 0.66f, 0), Quaternion.identity, new Vector3(1.19f, 0.13f, 1.19f), RHex(0x8ab0e8));
                    for (int i = 0; i < 8; i++) { var q = Yaw(i * 45f); B.Add("cube", new Vector3(0, 0.66f, 0) + q * new Vector3(0, 0, 0.6f), q * Quaternion.Euler(0, 0, 45), new Vector3(0.16f, 0.16f, 0.04f), RHex(0xf6e6c8)); }
                    B.Add("cyl", new Vector3(0, 0.95f, 0), Quaternion.identity, new Vector3(1.0f, 0.05f, 1.0f), RHex(0xf6e6c8));
                    B.Add("cyl", new Vector3(0, 1.26f, 0), Quaternion.identity, new Vector3(0.66f, 0.1f, 0.66f), RHex(0xc85a2a));
                    B.Add("cyl", new Vector3(0, 1.36f, 0), Quaternion.identity, new Vector3(0.46f, 0.02f, 0.46f), RHex(0x3a1a10));
                    break;
                case "vein":
                    PCrystals(B, o, 1.2f, RHex(0xffcf3a), 0.3f, 4, R);
                    B.Add("rock1", new Vector3(0.8f, 0.3f, 0.4f), Quaternion.identity, new Vector3(1.0f, 0.8f, 0.9f), RHex(0xffe066), 0.25f);
                    PCrystals(B, new Vector3(-0.7f, 0, -0.5f), 0.6f, RHex(0x3fe08a), 0.25f, 3, R);
                    break;
                case "lava":
                    PCrystals(B, o, 1.05f, RHex(0x4a2a6e), 0.1f, 5, R);
                    B.Add("rock2", new Vector3(0, 0.05f, 0), Quaternion.identity, new Vector3(2.4f, 0.5f, 2.2f), RHex(0x3a3040));
                    break;
                default:
                    {
                        // 반쯤 묻힌 보물 상자 + 쏟아진 동전
                        var q = Quaternion.Euler(-12, 0, 6);
                        B.Add("cube", q * new Vector3(0, 0.3f, 0), q, new Vector3(1.4f, 0.8f, 0.95f), RHex(0x6a5a8a));
                        B.Add("cyl", q * new Vector3(0, 0.72f, 0), q * Quaternion.Euler(0, 0, 90), new Vector3(0.95f, 0.7f, 0.95f), RHex(0x7a6a9a));
                        for (int s = -1; s <= 1; s += 2) B.Add("cube", q * new Vector3(s * 0.45f, 0.5f, 0), q, new Vector3(0.12f, 1.0f, 1.0f), RHex(0xffc93c), 0.2f);
                        B.Add("cube", q * new Vector3(0, 0.55f, 0.5f), q, new Vector3(0.22f, 0.3f, 0.06f), RHex(0xffe066), 0.3f);
                        for (int i = 0; i < 6; i++) B.Add("cyl", new Vector3(0.9f + U.R(-0.3f, 0.4f), 0.08f + i * 0.02f, U.R(-0.4f, 0.4f)), Quaternion.Euler(U.R(-15, 15), 0, U.R(-15, 15)), new Vector3(0.4f, 0.04f, 0.4f), RHex(0xffd23c), 0.35f);
                        B.Add("sphere", Vector3.zero, Quaternion.identity, new Vector3(2.6f, 0.6f, 2.2f), RHex(0xf5c070));
                        break;
                    }
            }
            var g = B.Build(t, "Mesh");
            g.transform.localPosition = Vector3.zero;
            if (reg == "dunes") { var gt = t; anim.Add(tt => { if (gt != null && gt.gameObject.activeSelf && Mathf.Repeat(tt + pos.x, 2.2f) < 0.04f && me != null && U.DistXZ(me.pos, pos) < 60f) Vfx("star", pos + Vector3.up * 1.3f, Vector3.zero, RHex(0xfff2a0), 0.8f, 0.5f, U.R(0, 360)); }); } // 반짝
            return t;
        }

        void RespawnRegNode(Node n)
        {
            var g = Region.Get(n.reg);
            float x, z;
            RegPoint(g, 0.45f, out x, out z, false);
            if (n.t != null) Destroy(n.t.gameObject);
            n.k = U.WPick(RegLoot(n.reg));
            n.t = RegNodeModel(n.reg, n.k, U.OnGround(x, z));
            n.alive = true; n.respawn = 0f;
        }

        // ---------- 만들기 (BuildWorld 에서 황무지 광석 다음에) ----------
        void BuildRegions()
        {
            pods.Clear(); vents.Clear(); blobs.Clear(); regSeen.Clear(); hasPad = false;
            regRnd = new System.Random(5150);
            foreach (var g in Region.All)
            {
                var t = NewGroup("Region_" + g.id);
                var B = new PropBatch();
                switch (g.id)
                {
                    case "ice": BuildIceField(t, g, B); break;
                    case "geyser": BuildHotSprings(t, g, B); break;
                    case "shroomf": BuildShroomWoods(t, g, B); break;
                    case "wreck": BuildScrapField(t, g, B); break;
                    case "ruin": BuildRuinField(t, g, B); break;
                    case "vein": BuildVeinField(t, g, B); break;
                    case "lava": BuildLavaField(t, g, B); break;
                    default: BuildDunes(t, g, B); break;
                }
                B.Build(t, "Props");
                // 파밍거리 (황무지 광석 목록 뒤에 붙임 → 인덱스가 모두 같음)
                int cnt; RegCfg.Nodes.TryGetValue(g.id, out cnt);
                for (int i = 0; i < cnt; i++) { var n = new Node { reg = g.id }; nodes.Add(n); RespawnRegNode(n); }
                if (g.id == "lava" || g.id == "dunes") { var gg = g; labels.Add(new Label { pos = () => U.OnGround(gg.x, gg.z, 14f), text = () => gg.name, maxD = 400f }); }
            }
        }

        // 빙원: 눈 덮인 바위 언덕이 둘러싸고, 청록·연보라 크리스탈 무리, 눈 무더기
        void BuildIceField(Transform t, RegionDef g, PropBatch B)
        {
            float x, z;
            System.Func<float, float, float> R = RR;
            // 바깥 테두리: 커다란 눈 바위 (그림처럼 빙 둘러쌈)
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f * Mathf.PI * 2f + RR(-0.1f, 0.1f), d = g.r * RR(0.72f, 0.95f);
                x = g.x + Mathf.Cos(a) * d; z = g.z + Mathf.Sin(a) * d;
                float rr0 = Mathf.Sqrt(x * x + z * z);
                if (rr0 < Cfg.VillageR + 14f || rr0 > Cfg.WorldR - 16f) continue;
                if (U.DistXZ(new Vector3(x, 0, z), new Vector3(g.x, 0, g.z) * 0.85f) < 6f) continue; // 마을 쪽 입구는 비움
                float s = RR(2.4f, 4.4f);
                PRock(B, G(x, z, -0.4f), new Vector3(s * RR(1.2f, 1.7f), s, s * RR(1.0f, 1.4f)), Color.Lerp(RHex(0x9a94b8), RHex(0x8486a8), RR(0, 1)), R, true, RR(0, 1) < 0.6f);
                if (RR(0, 1) < 0.65f) PCrystals(B, G(x + RR(-2, 2), z + RR(-2, 2)), RR(2.0f, 3.4f), RR(0, 1) < 0.35f ? RHex(0xc7a6f5) : RHex(0x72dcff), 0.3f, 5, R);
                colls.Add(new Vector3(x, z, s * 0.7f));
            }
            // 안쪽: 크리스탈 무리 + 작은 눈 바위
            for (int i = 0; i < 16; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), RR(1.4f, 2.8f), i % 3 == 0 ? RHex(0xc7a6f5) : RHex(0x7fe0ff), 0.35f, 5, R);
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.25f, out x, out z, true)) { float s = RR(0.8f, 1.5f); PRock(B, G(x, z), new Vector3(s * 1.3f, s, s * 1.1f), RHex(0x9a94b8), R, true); }
            for (int i = 0; i < 18; i++) if (RegPoint(g, 0.15f, out x, out z, true)) B.Add("dome", G(x, z, -0.1f), Yaw(RR(0, 180)), new Vector3(RR(2f, 4.5f), RR(0.5f, 1.0f), RR(1.6f, 3.4f)), SnowC); // 눈 더미
            for (int i = 0; i < 24; i++) if (RegPoint(g, 0.2f, out x, out z, true)) B.Add("rock" + (int)RR(0, 6), G(x, z, 0.1f), Yaw(RR(0, 360)), Vector3.one * RR(0.4f, 0.8f), RHex(0x8a86a8)); // 자갈
        }

        // 온천 분지: 계단 위 청록 온천, 크림색 테두리와 노란 광물, 작은 증기 화구
        void BuildHotSprings(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            foreach (var c in Region.Circs) if (c.kind == "pool") PPool(B, c);
            float x, z;
            for (int i = 0; i < 9; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    Vector3 p = G(x, z);
                    PVent(B, p, RR(1.1f, 1.6f), RHex(0xb09aa6), RHex(0xe8c860), RHex(0x4a3a40), 0f);
                    for (int k = 0; k < 3; k++) B.Add("rock" + (int)RR(0, 6), p + Yaw(RR(0, 360)) * new Vector3(0, 0.2f, 1.3f), Quaternion.identity, Vector3.one * RR(0.35f, 0.6f), RHex(0xffd84a), 0.25f); // 노란 광물
                    vents.Add(new Vent { p = p + Vector3.up * 1.3f, ph = RR(0, 7f) });
                }
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), RR(1.3f, 2.4f), RHex(0xffe066), 0.35f, 5, R);
            for (int i = 0; i < 12; i++) if (RegPoint(g, 0.2f, out x, out z, true)) { float s = RR(1.2f, 2.6f); B.Add("rock" + (int)RR(0, 6), G(x, z, s * 0.15f), Yaw(RR(0, 360)), new Vector3(s * 1.4f, s * 0.6f, s * 1.2f), Color.Lerp(CreamC, RHex(0xd8c8b0), RR(0, 1))); } // 크림색 광물 바위
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.1f, out x, out z, true, 0.75f, 1.1f)) { float s = RR(2f, 3.5f); B.Add("rock" + (int)RR(0, 6), G(x, z, s * 0.2f), Yaw(RR(0, 360)), new Vector3(s * 1.5f, s * 0.8f, s * 1.3f), RHex(0xc89a8a)); } // 바깥 바위
        }

        // 버섯 숲: 분홍 큰 버섯, 빛나는 초록 버섯, 파란 포자 주머니, 보라 덤불, 이끼 낀 바위 단
        void BuildShroomWoods(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            float x, z;
            for (int i = 0; i < 11; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    float h = RR(4f, 9f);
                    PMushroom(B, G(x, z), h, RR(0, 1) < 0.75f ? RHex(0xff6eae) : RHex(0xff8ac0), RHex(0xffe0ec), R);
                    colls.Add(new Vector3(x, z, h * 0.13f + 0.2f));
                }
            for (int i = 0; i < 14; i++) if (RegPoint(g, 0.25f, out x, out z, true)) PMushroom(B, G(x, z), RR(1.0f, 2.0f), RHex(0xff7eb6), RHex(0xffe0ec), R); // 작은 분홍 버섯
            for (int i = 0; i < 26; i++) if (RegPoint(g, 0.2f, out x, out z, true)) PGlowShroom(B, G(x, z), RR(0.4f, 0.9f));
            for (int i = 0; i < 16; i++)
                if (RegPoint(g, 0.2f, out x, out z, true))
                {
                    // 보라 덤불: 잎 몇 장
                    Vector3 p = G(x, z); float s = RR(0.7f, 1.3f);
                    for (int k = 0; k < 5; k++) B.Add("sphere", p + Yaw(k * 72f + RR(-10, 10)) * new Vector3(0, s * 0.25f, s * 0.35f), Yaw(k * 72f) * Quaternion.Euler(35, 0, 0), new Vector3(s * 0.55f, s * 0.18f, s * 0.9f), k % 2 == 0 ? RHex(0x9a6ae0) : RHex(0xc070d8));
                }
            for (int i = 0; i < 7; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    // 이끼 낀 바위 단
                    float s = RR(2.4f, 4f); Vector3 p = G(x, z);
                    B.Add("cube", p + Vector3.up * s * 0.3f, Quaternion.Euler(RR(-4, 4), RR(0, 90), RR(-4, 4)), new Vector3(s * 1.5f, s * 0.75f, s * 1.3f), RHex(0xc8906a));
                    B.Add("cube", p + Vector3.up * (s * 0.68f), Quaternion.Euler(0, RR(0, 90), 0), new Vector3(s * 1.45f, 0.25f, s * 1.25f), RHex(0xa47ce6));
                    colls.Add(new Vector3(x, z, s * 0.6f));
                }
            for (int i = 0; i < 7; i++)
                if (RegPoint(g, 0.35f, out x, out z, true))
                {
                    // 파란 포자 주머니: 닿으면 산소 (따로 움직임)
                    var pt = new GameObject("Pod").transform; pt.SetParent(t, false); pt.position = G(x, z, 0.95f);
                    var PB = new PropBatch();
                    PB.Add("sphere", Vector3.zero, Quaternion.identity, Vector3.one * 1.7f, RHex(0x8fd8ff), 0.45f);
                    for (int k = 0; k < 10; k++) { var q = Quaternion.Euler(RR(-70, 70), k * 36f, 0); PB.Add("sphere", q * new Vector3(0, 0, 0.85f), Quaternion.identity, Vector3.one * 0.32f, RHex(0xd0f4ff), 0.5f); }
                    PB.Build(pt, "Mesh", 0.03f, false);
                    pods.Add(new Pod { t = pt, p = pt.position });
                }
        }

        // 고철 지대: 알록달록 고철 더미, 금속 판, 톱니·타이어, 충전 발판
        void BuildScrapField(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            float x, z;
            for (int i = 0; i < 9; i++) if (RegPoint(g, 0.3f, out x, out z, true)) { float s = RR(1.8f, 2.8f); PScrapPile(B, G(x, z), s, R); colls.Add(new Vector3(x, z, s * 0.9f)); }
            for (int i = 0; i < 18; i++)
                if (RegPoint(g, 0.2f, out x, out z, true))
                {
                    // 금속 판 + 볼트
                    float s = RR(1.4f, 2.6f), yaw = RR(0, 180); var q = Quaternion.Euler(RR(-5, 5), yaw, RR(-5, 5)); Vector3 p = G(x, z, 0.08f);
                    B.Add("cube", p, q, new Vector3(s * 1.3f, 0.14f, s), RHex(0xb8bccb));
                    B.Add("cube", p + Vector3.up * 0.08f, q, new Vector3(s * 1.1f, 0.04f, s * 0.8f), RHex(0x9aa0b0));
                    for (int k = 0; k < 4; k++) B.Add("cyl", p + q * new Vector3((k % 2 - 0.5f) * s * 1.1f, 0.1f, (k / 2 - 0.5f) * s * 0.78f), q, new Vector3(0.16f, 0.04f, 0.16f), RHex(0x6a6f7e));
                }
            for (int i = 0; i < 8; i++) if (RegPoint(g, 0.2f, out x, out z, true)) B.Add("torus", G(x, z, 0.5f), Quaternion.Euler(RR(55, 88), RR(0, 180), 0), Vector3.one * RR(1.8f, 2.6f), RHex(0x7a7f8e)); // 굴러다니는 톱니/타이어
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.1f, out x, out z, true, 0.7f, 1.1f)) { float s = RR(3f, 5f); B.Add("rock" + (int)RR(0, 6), G(x, z, s * 0.15f), Yaw(RR(0, 360)), new Vector3(s * 1.7f, s * 0.8f, s * 1.4f), Color.Lerp(RHex(0xd88a66), RHex(0xc07a62), RR(0, 1))); colls.Add(new Vector3(x, z, s * 0.75f)); } // 바깥 바위 단
            // 충전 발판
            if (RegPoint(g, 0.5f, out x, out z, true))
            {
                Vector3 p = G(x, z);
                chargePad = p; hasPad = true;
                B.Add("cyl", p + Vector3.up * 0.15f, Quaternion.identity, new Vector3(5.4f, 0.15f, 5.4f), RHex(0x9aa0b5));
                B.Add("torus", p + Vector3.up * 0.32f, Quaternion.identity, new Vector3(9f, 0.6f, 9f), RHex(0x6ae8ff), 0.75f);
                B.Add("cyl", p + Vector3.up * 0.3f, Quaternion.identity, new Vector3(2.8f, 0.04f, 2.8f), RHex(0x7a8090));
                for (int k = 0; k < 8; k++) { var q = Yaw(k * 45f + 22f); B.Add("cube", p + Vector3.up * 0.3f + q * new Vector3(0, 0, 2.5f), q, new Vector3(0.7f, 0.16f, 0.32f), k % 2 == 0 ? RHex(0xffc93c) : RHex(0x2a2a33)); }
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = p + new Vector3(s * 0.7f, 0, 0);
                    B.Add("cube", c + Vector3.up * 1.0f, Quaternion.identity, new Vector3(0.7f, 1.6f, 0.6f), RHex(0xd8dce8));
                    B.Add("cube", c + new Vector3(0, 1.3f, 0.31f), Quaternion.identity, new Vector3(0.45f, 0.55f, 0.04f), RHex(0x6ae8ff), 0.7f);
                }
                colls.Add(new Vector3(x, z, 1.2f));
                labels.Add(new Label { pos = () => chargePad + Vector3.up * 3f, text = () => "탈것 충전 발판", maxD = 40f });
            }
        }

        // 고대 유적: 파란 띠 돌기둥, 아치, 무너진 돌, 노란 크리스탈
        void BuildRuinField(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            float x, z;
            for (int i = 0; i < 11; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    bool broken = i % 4 == 3;
                    PPillar(B, G(x, z, -0.1f), broken ? RR(1.5f, 2.5f) : RR(4.5f, 7f), RR(0, 90), broken, R);
                    colls.Add(new Vector3(x, z, 1.1f));
                }
            for (int i = 0; i < 3; i++)
                if (RegPoint(g, 0.4f, out x, out z, true))
                {
                    float yaw = RR(0, 180), w = RR(4.5f, 6f);
                    PArch(B, G(x, z, -0.1f), yaw, w, RR(3.5f, 4.5f));
                    var q = Yaw(yaw);
                    for (int s = -1; s <= 1; s += 2) { Vector3 c = new Vector3(x, 0, z) + q * new Vector3(s * w * 0.5f, 0, 0); colls.Add(new Vector3(c.x, c.z, 0.9f)); }
                }
            for (int i = 0; i < 16; i++) if (RegPoint(g, 0.2f, out x, out z, true)) { float s = RR(0.6f, 1.4f); B.Add("cube", G(x, z, s * 0.3f), Quaternion.Euler(RR(-12, 12), RR(0, 90), RR(-12, 12)), new Vector3(s * 1.5f, s * 0.8f, s), Color.Lerp(RHex(0xf0dcc0), RHex(0xdcc4a2), RR(0, 1))); } // 무너진 돌
            for (int i = 0; i < 9; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), RR(1.2f, 2.2f), RHex(0xffe066), 0.35f, 5, R);
            // 깨진 돌판 바닥 (바닥 색으로 줄을 긋는 대신 진짜 돌판을 깔아 모서리가 또렷하게)
            for (int i = 0; i < 7; i++)
                if (RegPoint(g, 0.45f, out x, out z, true))
                    for (int a = -2; a <= 1; a++)
                        for (int b = -1; b <= 1; b++)
                        {
                            if (RR(0, 1) < (a == -2 || a == 1 ? 0.4f : 0.1f)) continue; // 가장자리 돌판은 빠진 곳이 많게
                            float px = x + a * 2.5f + RR(-0.08f, 0.08f), pz = z + b * 1.95f + RR(-0.08f, 0.08f);
                            if (Region.W(g, px, pz) < 0.35f) continue;
                            float dx = U.H(px + 1f, pz) - U.H(px - 1f, pz), dz = U.H(px, pz + 1f) - U.H(px, pz - 1f);
                            var q = Quaternion.Euler(-Mathf.Atan(dz * 0.5f) * Mathf.Rad2Deg, 0, Mathf.Atan(dx * 0.5f) * Mathf.Rad2Deg) * Yaw(RR(-3, 3));
                            Color sc = Color.Lerp(RHex(0xe2caa8), RHex(0xc9ad8a), RR(0, 1));
                            if (RR(0, 1) < 0.08f) sc = Color.Lerp(sc, RHex(0xe0a8e8), 0.45f); // 가끔 분홍 문양 돌
                            B.Add("cube", G(px, pz, -0.02f), q, new Vector3(2.36f, 0.2f, 1.8f), sc);
                        }
            for (int i = 0; i < 8; i++) if (RegPoint(g, 0.1f, out x, out z, true, 0.7f, 1.1f)) { float s = RR(2.5f, 4f); B.Add("cube", G(x, z, s * 0.3f), Quaternion.Euler(0, RR(0, 90), 0), new Vector3(s * 1.5f, s, s * 1.2f), RHex(0xe8cfb0)); colls.Add(new Vector3(x, z, s * 0.65f)); } // 바깥 돌 블록
        }

        // 노천 광맥: 금 줄기 바위, 금 조각, 에메랄드, 레일과 광차, 랜턴, 나무 울타리
        void BuildVeinField(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            float x, z;
            Color rock = RHex(0xb48478), wood = RHex(0x9a6a44);
            for (int i = 0; i < 12; i++)
                if (RegPoint(g, 0.2f, out x, out z, true))
                {
                    float s = RR(2.6f, 4.6f), yaw = RR(0, 360); Vector3 p = G(x, z);
                    B.Add("rock" + (int)RR(0, 6), p + Vector3.up * s * 0.3f, Yaw(yaw), new Vector3(s * 1.4f, s, s * 1.2f), Color.Lerp(rock, RHex(0x9a6a62), RR(0, 1)));
                    // 바위를 타고 흐르는 금 줄기
                    for (int k = 0; k < 3; k++) B.Add("rock" + (int)RR(0, 6), p + Yaw(yaw + k * 40f) * new Vector3(0, s * (0.25f + k * 0.12f), s * 0.55f), Yaw(RR(0, 360)), new Vector3(s * 0.45f, s * 0.22f, s * 0.3f), RHex(0xffcf3a), 0.35f);
                    if (s > 2.4f) colls.Add(new Vector3(x, z, s * 0.6f));
                }
            for (int i = 0; i < 22; i++) if (RegPoint(g, 0.2f, out x, out z, true)) B.Add("rock" + (int)RR(0, 6), G(x, z, 0.2f), Yaw(RR(0, 360)), Vector3.one * RR(0.5f, 1.1f), RHex(0xffd84a), 0.3f); // 굴러다니는 금 조각
            for (int i = 0; i < 9; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), RR(1.2f, 2.2f), RHex(0x3fe08a), 0.35f, 5, R);
            for (int i = 0; i < 5; i++) if (RegPoint(g, 0.35f, out x, out z, true)) PCrystals(B, G(x, z), RR(1.4f, 2.4f), RHex(0xffd23a), 0.4f, 5, R); // 큰 금빛 결정
            // 절벽을 타고 흘러내리는 금 줄기 (가파른 곳을 찾아 아래쪽으로 금덩이를 이어 붙임)
            for (int i = 0, made = 0; i < 400 && made < 7; i++)
            {
                if (!RegPoint(g, 0.3f, out x, out z, true)) continue;
                float gx = U.H(x + 0.5f, z) - U.H(x - 0.5f, z), gz = U.H(x, z + 0.5f) - U.H(x, z - 0.5f);
                if (gx * gx + gz * gz < 0.5f) continue; // 경사 0.7 이상만
                made++;
                for (int k = 0; k < 18; k++)
                {
                    gx = U.H(x + 0.5f, z) - U.H(x - 0.5f, z); gz = U.H(x, z + 0.5f) - U.H(x, z - 0.5f);
                    float l = Mathf.Sqrt(gx * gx + gz * gz); if (l < 0.15f) break;
                    float s = RR(0.75f, 1.15f) * (1f - k / 30f);
                    float px = -gz / l, pz = gx / l; // 줄기 옆 방향
                    for (int j = -1; j <= 1; j++)
                    {
                        if (j != 0 && RR(0, 1) < 0.35f) continue;
                        float ox = x + px * j * s * 0.9f, oz = z + pz * j * s * 0.9f, ss = j == 0 ? s : s * 0.7f;
                        B.Add("rock" + (int)RR(0, 6), G(ox, oz, 0f), Quaternion.Euler(RR(-20, 20), RR(0, 360), RR(-20, 20)), new Vector3(ss * 1.3f, ss * 0.9f, ss * 1.3f), Color.Lerp(RHex(0xf2b52a), RHex(0xffd85a), RR(0, 1)), 0.22f);
                    }
                    x -= gx / l * 0.5f + RR(-0.2f, 0.2f); z -= gz / l * 0.5f + RR(-0.2f, 0.2f);
                }
            }
            for (int i = 0; i < 10; i++)
                if (RegPoint(g, 0.25f, out x, out z, true))
                {
                    Vector3 p = G(x, z); // 금 부스러기 더미
                    for (int k = 0; k < 6; k++) B.Add("rock" + (int)RR(0, 6), p + Yaw(RR(0, 360)) * new Vector3(0, 0.08f, RR(0, 1.1f)), Yaw(RR(0, 360)), Vector3.one * RR(0.22f, 0.45f), RHex(0xffd84a), 0.3f);
                }
            // 레일 한 줄 + 광차
            if (RegPoint(g, 0.45f, out x, out z, true))
            {
                float yaw = RR(0, 180); var q = Yaw(yaw);
                for (int k = -5; k <= 5; k++)
                {
                    Vector3 c = new Vector3(x, 0, z) + q * new Vector3(0, 0, k * 1.5f); c = G(c.x, c.z, 0.05f);
                    B.Add("cube", c, q, new Vector3(2.1f, 0.1f, 0.35f), wood);
                    for (int s = -1; s <= 1; s += 2) B.Add("cube", c + q * new Vector3(s * 0.7f, 0.1f, 0), q, new Vector3(0.14f, 0.12f, 1.55f), RHex(0x9aa0b5));
                }
                Vector3 cp = G(x, z, 0.8f);
                B.Add("cube", cp, q, new Vector3(1.8f, 1.0f, 1.3f), wood);
                B.Add("cube", cp + Vector3.up * 0.1f, q, new Vector3(1.86f, 0.12f, 1.36f), RHex(0x6b6f7d));
                for (int k = 0; k < 5; k++) B.Add("rock" + k, cp + q * new Vector3(RR(-0.5f, 0.5f), 0.55f, RR(-0.35f, 0.35f)), Quaternion.identity, Vector3.one * RR(0.5f, 0.75f), RHex(0xffd84a), 0.3f);
                for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) B.Add("cyl", cp + q * new Vector3(s * 0.95f, -0.45f, f * 0.45f), q * Quaternion.Euler(0, 0, 90), new Vector3(0.45f, 0.08f, 0.45f), RHex(0x3a3a44));
                colls.Add(new Vector3(x, z, 1.0f));
            }
            // 랜턴 기둥 + 나무 울타리
            for (int i = 0; i < 4; i++)
                if (RegPoint(g, 0.35f, out x, out z, true))
                {
                    Vector3 p = G(x, z); float yaw = RR(0, 360); var q = Yaw(yaw);
                    B.Add("cube", p + Vector3.up * 1.6f, q, new Vector3(0.3f, 3.2f, 0.3f), wood);
                    B.Add("cube", p + q * new Vector3(0.5f, 3.1f, 0), q, new Vector3(1.2f, 0.2f, 0.2f), wood);
                    B.Add("cube", p + q * new Vector3(0.95f, 2.6f, 0), q, new Vector3(0.42f, 0.55f, 0.42f), RHex(0xffe066), 0.8f);
                    B.Add("cube", p + q * new Vector3(0.95f, 2.92f, 0), q, new Vector3(0.5f, 0.1f, 0.5f), RHex(0x3a2a20));
                    for (int k = 1; k <= 3; k++)
                    {
                        Vector3 f = p + q * new Vector3(0, 0, k * 1.8f); f = G(f.x, f.z);
                        B.Add("cube", f + Vector3.up * 0.6f, q, new Vector3(0.22f, 1.2f, 0.22f), wood);
                        B.Add("cube", f + Vector3.up * 0.85f + q * new Vector3(0, 0, -0.9f), q, new Vector3(0.12f, 0.14f, 1.9f), wood);
                    }
                }
        }

        // 용암 균열대: 작은 화산과 용암 줄기, 연기 나는 화구, 흑요석
        void BuildLavaField(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            float cy = U.H(g.x, g.z);
            B.Add("cyl", new Vector3(g.x, cy + 0.3f, g.z), Quaternion.identity, new Vector3(5.2f, 0.08f, 5.2f), RHex(0xffa030), 0.7f); // 꼭대기 용암
            for (int k = 0; k < 8; k++) B.Add("rock" + (k % 6), new Vector3(g.x, cy, g.z) + Yaw(k * 45f) * new Vector3(0, 0.5f, 3.2f), Yaw(RR(0, 360)), new Vector3(1.6f, 1.2f, 1.4f), RHex(0x5a4e60)); // 화구 테두리
            vents.Add(new Vent { p = new Vector3(g.x, cy + 0.6f, g.z), ph = 0f, lava = true });
            // 용암 줄기: 땅을 따라 굽이치는 매끈한 띠 (가운데 밝은 노랑 → 가장자리 진한 주황)
            LavaRibbon(t);
            float x, z;
            // 줄기 둑에 굳은 용암 돌
            foreach (var path in Region.LavaPaths)
                for (int i = 3; i < path.Count - 1; i += 3)
                {
                    Vector2 d = (path[i + 1] - path[i - 1]).normalized; float sd = RR(0, 1) < 0.5f ? -1f : 1f;
                    Vector2 q = path[i] + new Vector2(-d.y, d.x) * sd * (Region.LavaW + RR(0.9f, 1.6f));
                    if (RR(0, 1) < 0.7f) B.Add("rock" + (int)RR(0, 6), G(q.x, q.y, 0.05f), Yaw(RR(0, 360)), new Vector3(RR(0.5f, 0.9f), RR(0.3f, 0.5f), RR(0.5f, 0.9f)), RHex(0x4e4458));
                }
            // 현무암 육각 기둥 무리 (그림의 계단 바위)
            for (int i = 0; i < 14; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    int n = 3 + (int)RR(0, 4); float yaw = RR(0, 60);
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * 60f + yaw, rr = k == 0 ? 0f : 1.05f, hh = RR(0.5f, 1.9f) * (k == 0 ? 1.3f : 1f);
                        Vector3 p = G(x, z) + Yaw(a) * new Vector3(0, 0, rr);
                        p.y = U.H(p.x, p.z) - 0.3f;
                        B.Add("hex", p, Yaw(yaw), new Vector3(1.15f, hh + 0.3f, 1.15f), Color.Lerp(RHex(0x6e6278), RHex(0x857a8e), RR(0, 1)));
                    }
                    colls.Add(new Vector3(x, z, 1.4f));
                }
            for (int i = 0; i < 7; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    Vector3 p = G(x, z);
                    PVent(B, p, RR(0.9f, 1.3f), RHex(0x5a4e60), RHex(0xff8a20), RHex(0xffa030), 0.85f);
                    vents.Add(new Vent { p = p + Vector3.up * 1.4f, ph = RR(0, 6.5f), lava = true });
                    colls.Add(new Vector3(x, z, 1.0f));
                }
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), RR(1.3f, 2.4f), RHex(0x5a2a8a), 0.12f, 5, R);
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.1f, out x, out z, true, 0.7f, 1.1f)) { float s = RR(2.5f, 4.2f); B.Add("cube", G(x, z, s * 0.2f), Quaternion.Euler(RR(-4, 4), RR(0, 60), RR(-4, 4)), new Vector3(s * 1.7f, s * 0.8f, s * 1.4f), RHex(0x6a5e72)); colls.Add(new Vector3(x, z, s * 0.7f)); } // 바깥 현무암 단
            for (int i = 0; i < 16; i++) if (RegPoint(g, 0.2f, out x, out z, true)) B.Add("rock" + (int)RR(0, 6), G(x, z, 0.1f), Yaw(RR(0, 360)), Vector3.one * RR(0.4f, 0.9f), RHex(0x4e4458)); // 돌 부스러기
        }

        // 용암 띠 메시 (외곽선·그림자 없음, 정점 알파 = 빛남)
        void LavaRibbon(Transform t)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            float[] off = { -1.25f, -0.85f, -0.4f, 0f, 0.4f, 0.85f, 1.25f };
            Color edge = RHex(0xd8501e), mid = RHex(0xff7a14), hot = RHex(0xffb22e), core = RHex(0xffe27a);
            Color[] col = { edge, mid, hot, core, hot, mid, edge };
            float[] glow = { 0.35f, 0.62f, 0.78f, 0.9f, 0.78f, 0.62f, 0.35f };
            int pi = 0;
            foreach (var path in Region.LavaPaths)
            {
                pi++;
                for (int i = 0; i < path.Count; i++)
                {
                    Vector2 d = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized, side = new Vector2(-d.y, d.x);
                    float wob = 0.8f + 0.4f * Mathf.PerlinNoise(i * 0.35f, pi * 7.3f);           // 폭이 조금씩 달라짐
                    float tip = Mathf.Clamp01((path.Count - 1 - i) / 6f);                          // 끝은 가늘어짐
                    float w = Region.LavaW * wob * Mathf.Lerp(0.25f, 1f, tip);
                    float yc = U.H(path[i].x, path[i].y);
                    for (int k = 0; k < off.Length; k++)
                    {
                        Vector2 q = path[i] + side * off[k] * w;
                        float y = Mathf.Max(U.H(q.x, q.y), yc) + 0.22f - Mathf.Abs(off[k]) * 0.05f; // 지형 격자보다 살짝 위
                        v.Add(new Vector3(q.x, y, q.y)); n.Add(Vector3.up);
                        Color cc = col[k]; cc.a = 1f - glow[k]; c.Add(cc);
                    }
                    if (i == 0) continue;
                    int b = v.Count - off.Length * 2;
                    for (int k = 0; k < off.Length - 1; k++)
                    {
                        int a0 = b + k, a1 = b + k + 1, b0 = a0 + off.Length, b1 = a1 + off.Length;
                        tr.Add(a0); tr.Add(a1); tr.Add(b0); tr.Add(a1); tr.Add(b1); tr.Add(b0); // 위에서 보면 시계 방향 (Unity 앞면)
                    }
                }
            }
            if (v.Count == 0) return;
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateBounds();
            var go = new GameObject("LavaStreams"); go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Toon.Mat(Color.white, 0f, null, true);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 모래 사구: 커다란 뼈, 묻힌 돌기둥과 아치, 새긴 돌판, 선인장, 유사 소용돌이
        void BuildDunes(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            foreach (var c in Region.Circs)
            {
                if (c.kind != "sand") continue;
                Vector3 p = G(c.x, c.z);
                B.Add("cyl", p + Vector3.up * 0.03f, Quaternion.identity, new Vector3(c.r * 2f, 0.04f, c.r * 2f), RHex(0xdc9c52));
                var sw = new GameObject("Swirl").transform; sw.SetParent(t, false); sw.position = p + Vector3.up * 0.07f;
                var SB = new PropBatch();
                for (int k = 0; k < 4; k++) { float a = k * 90f; SB.Add("cube", Yaw(a) * new Vector3(c.r * 0.45f, 0, 0), Yaw(a + 60f), new Vector3(c.r * 0.85f, 0.03f, 0.35f), RHex(0xbf7e3c)); }
                SB.Add("cyl", Vector3.zero, Quaternion.identity, new Vector3(1.0f, 0.03f, 1.0f), RHex(0xa86a30));
                SB.Build(sw, "Mesh", 0f, false);
                anim.Add(tt => { if (sw != null) sw.localRotation = Quaternion.Euler(0, tt * 30f, 0); });
            }
            float x, z;
            Color bone = RHex(0xf6eedc);
            // 커다란 갈비뼈 + 해골
            if (RegPoint(g, 0.45f, out x, out z, true))
            {
                Vector3 p = G(x, z); var q = Yaw(RR(0, 360));
                for (int k = 0; k < 5; k++) for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 b = p + q * new Vector3(s * 1.1f, 0, k * 1.4f - 2f);
                        B.Add("capsule", b + q * new Vector3(s * 0.35f, 1.3f, 0), q * Quaternion.Euler(0, 0, s * -28f), new Vector3(0.48f, 1.4f, 0.48f), bone);
                        B.Add("capsule", b + q * new Vector3(-s * 0.5f, 2.6f, 0), q * Quaternion.Euler(0, 0, s * 60f), new Vector3(0.42f, 0.8f, 0.42f), bone);
                    }
                B.Add("capsule", p + q * new Vector3(0, 0.45f, 0.8f), q * Quaternion.Euler(90, 0, 0), new Vector3(0.55f, 4.5f, 0.55f), RHex(0xeee4cc));
                Vector3 sk = p + q * new Vector3(0, 0.9f, -3.6f);
                B.Add("sphere", sk, q, new Vector3(2.4f, 1.9f, 2.7f), bone);
                B.Add("cube", sk + q * new Vector3(0, -0.4f, -1.2f), q, new Vector3(1.6f, 0.7f, 1.0f), bone);
                for (int s = -1; s <= 1; s += 2) B.Add("sphere", sk + q * new Vector3(s * 0.55f, 0.25f, -1.12f), q, new Vector3(0.6f, 0.62f, 0.4f), RHex(0x4a3434));
                colls.Add(new Vector3(x, z, 1.6f)); Vector3 skw = sk; colls.Add(new Vector3(skw.x, skw.z, 1.3f));
            }
            // 묻힌 아치 + 돌기둥
            if (RegPoint(g, 0.35f, out x, out z, true)) { float yaw = RR(0, 180); PArch(B, G(x, z, -0.8f), yaw, 5f, 3.6f); var q = Yaw(yaw); for (int s = -1; s <= 1; s += 2) { Vector3 c = new Vector3(x, 0, z) + q * new Vector3(s * 2.5f, 0, 0); colls.Add(new Vector3(c.x, c.z, 0.9f)); } }
            for (int i = 0; i < 4; i++) if (RegPoint(g, 0.3f, out x, out z, true)) { PPillar(B, G(x, z, -0.6f), RR(1.5f, 3.2f), RR(0, 90), i % 2 == 0, R); colls.Add(new Vector3(x, z, 1.0f)); }
            // 새긴 돌판
            for (int i = 0; i < 2; i++)
                if (RegPoint(g, 0.3f, out x, out z, true))
                {
                    Vector3 p = G(x, z); var q = Quaternion.Euler(RR(-25, -10), RR(0, 360), RR(-10, 10));
                    B.Add("cube", p + Vector3.up * 1.2f, q, new Vector3(2.6f, 2.6f, 0.9f), RHex(0xf0dcc0));
                    B.Add("cube", p + Vector3.up * 1.2f + q * new Vector3(0, 0, -0.46f), q * Quaternion.Euler(0, 0, 45), new Vector3(1.1f, 1.1f, 0.05f), RHex(0xd6bf9c));
                    colls.Add(new Vector3(x, z, 1.2f));
                }
            for (int i = 0; i < 10; i++) if (RegPoint(g, 0.2f, out x, out z, true)) B.Add("capsule", G(x, z, 0.4f), Quaternion.Euler(RR(15, 50), RR(0, 360), 0), new Vector3(0.38f, 1.0f, 0.38f), bone); // 삐죽 뼈
            for (int i = 0; i < 10; i++)
                if (RegPoint(g, 0.15f, out x, out z, true))
                {
                    // 동글동글 선인장
                    Vector3 p = G(x, z); float s = RR(0.7f, 1.2f);
                    B.Add("capsule", p + Vector3.up * 0.5f * s, Quaternion.identity, new Vector3(0.55f, 0.55f, 0.55f) * s, RHex(0x7aa878));
                    B.Add("capsule", p + new Vector3(0.38f, 0.6f, 0) * s, Quaternion.Euler(0, 0, -40), new Vector3(0.32f, 0.32f, 0.32f) * s, RHex(0x86b484));
                    B.Add("capsule", p + new Vector3(-0.3f, 0.45f, 0.1f) * s, Quaternion.Euler(0, 0, 45), new Vector3(0.28f, 0.28f, 0.28f) * s, RHex(0x86b484));
                }
            for (int i = 0; i < 12; i++) if (RegPoint(g, 0.2f, out x, out z, true)) B.Add("rock" + (int)RR(0, 6), G(x, z, 0.1f), Yaw(RR(0, 360)), new Vector3(RR(0.8f, 1.6f), RR(0.5f, 0.9f), RR(0.7f, 1.3f)), RHex(0xd88a6a)); // 붉은 돌
        }
    }
}
