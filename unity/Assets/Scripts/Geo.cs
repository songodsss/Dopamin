using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 코드로 만드는 메쉬 도우미 (꾸미기 모자/안경, 건물 내부 소품이 같이 씀)
    //  Lathe: 옆모습을 Y축으로 돌려 만든 모양 (모자, 통, 램프)
    //  Tube : 길을 따라 굴린 관 (머리띠, 용수철, 콧수염, 사슬, 레일)
    //  Slab : 2D 윤곽을 두께만큼 민 판 (별, 잎, 귀, 리본 꼬리)
    //  Frame: 구멍 뚫린 판 (별 안경테)
    public static class Geo
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        public delegate Vector3 LatheFn(float ang, float r, float y);

        static bool Get(string key, out Mesh m) { return cache.TryGetValue(key, out m) && m != null; }

        public static Mesh Make(string key, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = key };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            cache[key] = m;
            return m;
        }

        // 옆모습 prof (x=반지름, y=높이) 를 돌림. 이음매 없이 감아서 외곽선이 안 끊김
        public static Mesh Lathe(string key, Vector2[] prof, int seg = 32, LatheFn fn = null, bool caps = true, bool inner = false)
        {
            Mesh m;
            if (Get(key, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            int n = prof.Length;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float r = prof[j].x, y = prof[j].y;
                    v.Add(fn != null ? fn(a, r, y) : new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                }
            // 옆모습을 위에서 아래로 적어도 겉면이 바깥을 보게 (예전엔 안팎이 뒤집혀서 검게 보였음: 수박/해적/로봇 드릴, 오리 탈것 등)
            float vol = 0f;
            for (int j = 0; j < n - 1; j++) vol += (prof[j].x * prof[j].x + prof[j].x * prof[j + 1].x + prof[j + 1].x * prof[j + 1].x) * (prof[j + 1].y - prof[j].y);
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * seg + i, b = j * seg + (i + 1) % seg, c = a + seg, d = b + seg;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            // 끝이 열려 있으면 뚜껑
            if (caps && prof[0].x > 0.0001f) Cap(v, t, 0, seg, false);
            if (caps && prof[n - 1].x > 0.0001f) Cap(v, t, (n - 1) * seg, seg, true);
            if (inner ? vol > 0f : vol < -1e-6f) FlipTris(t); // inner: 왕관 안쪽 벽처럼 안을 보는 면
            return Make(key, v, t);
        }

        // 면이 보는 방향 뒤집기
        public static void FlipTris(List<int> t) { for (int i = 0; i + 2 < t.Count; i += 3) { int k = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = k; } }

        static void Cap(List<Vector3> v, List<int> t, int start, int seg, bool top)
        {
            Vector3 c = Vector3.zero;
            for (int i = 0; i < seg; i++) c += v[start + i];
            c /= seg;
            int ci = v.Count; v.Add(c);
            int b0 = v.Count;
            for (int i = 0; i < seg; i++) v.Add(v[start + i]);
            for (int i = 0; i < seg; i++)
            {
                int a = b0 + i, b = b0 + (i + 1) % seg;
                if (top) t.AddRange(new[] { ci, b, a }); else t.AddRange(new[] { ci, a, b });
            }
        }

        // 타원 반구/돔: 반지름 r, 높이 h, 아래 y0
        public static Vector2[] Dome(float r, float h, int steps = 10, float y0 = 0f)
        {
            var p = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = i / (float)steps * Mathf.PI / 2f;
                p[i] = new Vector2(Mathf.Cos(a) * r, y0 + Mathf.Sin(a) * h);
            }
            p[steps].x = 0f;
            return p;
        }

        // 관: 길(path)을 따라 반지름 rad(t) 로 굴림. rw/rh 로 단면을 납작하게
        public static Mesh Tube(string key, Vector3[] path, System.Func<float, float> rad, int side = 8, bool caps = true, float rw = 1f, float rh = 1f, bool closed = false)
        {
            Mesh m;
            if (Get(key, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            int n = path.Length;
            Vector3 prevN = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 tan;
                if (closed) tan = path[(i + 1) % n] - path[(i - 1 + n) % n];
                else tan = i == 0 ? path[1] - path[0] : i == n - 1 ? path[n - 1] - path[n - 2] : path[i + 1] - path[i - 1];
                tan.Normalize();
                Vector3 nn;
                if (i == 0)
                {
                    nn = Vector3.Cross(tan, Mathf.Abs(tan.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                }
                else nn = (prevN - tan * Vector3.Dot(prevN, tan)).normalized; // 평행 이동 (비틀림 없음)
                prevN = nn;
                Vector3 bn = Vector3.Cross(tan, nn);
                float r = rad(n == 1 ? 0f : i / (float)(n - 1));
                for (int s = 0; s < side; s++)
                {
                    float a = s / (float)side * Mathf.PI * 2f;
                    v.Add(path[i] + (nn * Mathf.Cos(a) * rw + bn * Mathf.Sin(a) * rh) * r);
                }
            }
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
                for (int s = 0; s < side; s++)
                {
                    int i2 = (i + 1) % n;
                    int a = i * side + s, b = i * side + (s + 1) % side, c = i2 * side + s, d = i2 * side + (s + 1) % side;
                    t.AddRange(new[] { a, b, c, b, d, c });
                }
            if (caps && !closed)
            {
                Cap(v, t, 0, side, true);
                Cap(v, t, (n - 1) * side, side, false);
            }
            return Make(key, v, t);
        }

        public static float Const(float r, float _) { return r; }

        // 원호 길 (XY 평면, 중심 c, 반지름 r, 각도 a0→a1 도)
        public static Vector3[] Arc(Vector3 c, float r, float a0, float a1, int n = 20)
        {
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                p[i] = c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            return p;
        }

        // 부드러운 곡선 (Catmull-Rom): 점들을 지나가는 매끈한 길
        public static Vector3[] Spline(Vector3[] c, int per = 6)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < c.Length - 1; i++)
            {
                Vector3 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Length - 1, i + 2)];
                for (int k = 0; k < per; k++)
                {
                    float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(c[c.Length - 1]);
            return o.ToArray();
        }

        // 원 (XY 평면) 닫힌 길
        public static Vector3[] Circle(float r, int n = 24, float ry = -1f)
        {
            if (ry < 0f) ry = r;
            var p = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2f; p[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * ry, 0f); }
            return p;
        }

        // 용수철 (Y로 올라감)
        public static Vector3[] Helix(float r, float h, float turns, int perTurn = 14)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(turns * perTurn));
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, a = k * turns * Mathf.PI * 2f;
                p[i] = new Vector3(Mathf.Cos(a) * r, k * h, Mathf.Sin(a) * r);
            }
            return p;
        }

        // 2D 윤곽 판 (XY, 두께 Z). 볼록하거나 중심에서 다 보이는 모양만
        public static Mesh Slab(string key, List<Vector2> o, float depth)
        {
            Mesh m;
            if (Get(key, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            float hz = depth / 2f;
            int n = o.Count;
            Vector2 c = Vector2.zero; foreach (var p in o) c += p; c /= n;
            float area = 0f; for (int i = 0; i < n; i++) { Vector2 q0 = o[i], q1 = o[(i + 1) % n]; area += q0.x * q1.y - q1.x * q0.y; }
            bool ccw = area > 0f;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -hz : hz;
                int cb = v.Count;
                v.Add(new Vector3(c.x, c.y, z));
                foreach (var p in o) v.Add(new Vector3(p.x, p.y, z));
                for (int i = 0; i < n; i++)
                {
                    int a = cb + 1 + i, b = cb + 1 + (i + 1) % n;
                    if ((side == 0) == ccw) t.AddRange(new[] { cb, b, a }); else t.AddRange(new[] { cb, a, b });
                }
            }
            Rim(v, t, o, o, hz, ccw, true);
            return Make(key, v, t);
        }

        // 구멍 뚫린 판: 바깥 윤곽과 안 윤곽(점 개수 같게)
        public static Mesh Frame(string key, List<Vector2> outer, List<Vector2> inner, float depth)
        {
            Mesh m;
            if (Get(key, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            float hz = depth / 2f;
            int n = outer.Count;
            float area = 0f; for (int i = 0; i < n; i++) { Vector2 q0 = outer[i], q1 = outer[(i + 1) % n]; area += q0.x * q1.y - q1.x * q0.y; }
            bool ccw = area > 0f;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -hz : hz;
                int b = v.Count;
                for (int i = 0; i < n; i++) { v.Add(new Vector3(outer[i].x, outer[i].y, z)); v.Add(new Vector3(inner[i].x, inner[i].y, z)); }
                for (int i = 0; i < n; i++)
                {
                    int o0 = b + i * 2, i0 = o0 + 1, o1 = b + ((i + 1) % n) * 2, i1 = o1 + 1;
                    bool flip = (side == 0) != ccw;
                    if (flip) t.AddRange(new[] { o0, o1, i0, i0, o1, i1 }); else t.AddRange(new[] { o0, i0, o1, i0, i1, o1 });
                }
            }
            Rim(v, t, outer, outer, hz, ccw, true);
            Rim(v, t, inner, inner, hz, ccw, false);
            return Make(key, v, t);
        }

        static void Rim(List<Vector3> v, List<int> t, List<Vector2> o, List<Vector2> _, float hz, bool ccw, bool outward)
        {
            int n = o.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = o[i], p1 = o[(i + 1) % n];
                int b = v.Count;
                v.AddRange(new[] { new Vector3(p0.x, p0.y, hz), new Vector3(p1.x, p1.y, hz), new Vector3(p0.x, p0.y, -hz), new Vector3(p1.x, p1.y, -hz) });
                if (ccw == outward) t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                else t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });
            }
        }

        // 자주 쓰는 윤곽
        public static List<Vector2> StarPts(int pts, float ro, float ri)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < pts * 2; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / pts, r = i % 2 == 0 ? ro : ri;
                o.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            return o;
        }
        public static List<Vector2> Ellipse(float rx, float ry, int n = 24)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2f; o.Add(new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)); }
            return o;
        }
        // 잎/눈물 모양 (아래 뾰족, 위 둥글) 길이 1
        public static List<Vector2> Leaf(float w, float len, int n = 20)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float y = (1f - Mathf.Cos(a)) * 0.5f;            // 0..1
                float x = Mathf.Sin(a) * Mathf.Sin(Mathf.PI * Mathf.Pow(y, 0.8f)) * 0.5f * w;
                o.Add(new Vector2(x, y * len));
            }
            return o;
        }
        public static List<Vector2> RoundRect(float w, float h, float r, int perCorner = 4)
        {
            var o = new List<Vector2>();
            float hw = w / 2f - r, hh = h / 2f - r;
            Vector2[] cs = { new Vector2(hw, hh), new Vector2(-hw, hh), new Vector2(-hw, -hh), new Vector2(hw, -hh) };
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= perCorner; i++)
                {
                    float a = (c * 90f + i * 90f / perCorner) * Mathf.Deg2Rad;
                    o.Add(cs[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            return o;
        }

        // 간단 상자 (둥근 모서리 없이 각진, 각 면이 따로 = 깔끔한 툰 면)
        public static Mesh Wedge(string key, float w, float h, float d, float topD)
        {
            // 앞이 비스듬한 콘솔/책상 (윗면 깊이 topD, 아랫면 깊이 d)
            Mesh m;
            if (Get(key, out m)) return m;
            float x = w / 2f;
            Vector3[] p =
            {
                new Vector3(-x, 0, -d / 2), new Vector3(x, 0, -d / 2), new Vector3(x, 0, d / 2), new Vector3(-x, 0, d / 2),
                new Vector3(-x, h, d / 2 - topD), new Vector3(x, h, d / 2 - topD), new Vector3(x, h, d / 2), new Vector3(-x, h, d / 2),
            };
            int[][] faces = { new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 }, new[] { 4, 5, 6, 7 }, new[] { 3, 2, 1, 0 } };
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var f in faces)
            {
                int b = v.Count;
                foreach (var i in f) v.Add(p[i]);
                t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            return Make(key, v, t);
        }

        // 상자 여러 개를 한 메쉬로 (벽돌, 판자, 타일처럼 많은 것: 오브젝트 하나로 그림)
        public class BoxList
        {
            public readonly List<Vector3> c = new List<Vector3>(), s = new List<Vector3>(), e = new List<Vector3>();
            public void Add(Vector3 center, Vector3 size, float rotY = 0f) { c.Add(center); s.Add(size); e.Add(new Vector3(0, rotY, 0)); }
            public void Add(Vector3 center, Vector3 size, Vector3 euler) { c.Add(center); s.Add(size); e.Add(euler); }
        }
        public static Mesh Boxes(string key, BoxList L)
        {
            Mesh m;
            if (Get(key, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int b = 0; b < L.c.Count; b++)
            {
                var q = Quaternion.Euler(L.e[b]);
                Vector3 hs = L.s[b] * 0.5f;
                foreach (var f in n)
                {
                    Vector3 u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 w = Vector3.Cross(f, u);
                    int i0 = v.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        float su = (k == 0 || k == 3) ? -1f : 1f, sw = k < 2 ? -1f : 1f;
                        Vector3 lp = f + u * su + w * sw;
                        v.Add(L.c[b] + q * Vector3.Scale(lp, hs));
                    }
                    t.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
                }
            }
            return Make(key, v, t);
        }

        public static GameObject Obj(Mesh mesh, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Color c, float outline = 0.02f, Color? emission = null)
        {
            var g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Toon.Mat(c, outline, emission);
            return g;
        }
        public static GameObject Obj(Mesh mesh, Transform parent, Vector3 pos, Color c, float outline = 0.02f, Color? emission = null)
        {
            return Obj(mesh, parent, pos, Vector3.zero, Vector3.one, c, outline, emission);
        }

        public static Transform Node(Transform parent, string name, Vector3 pos, Vector3 euler = default(Vector3), float scale = 1f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = Vector3.one * scale;
            return t;
        }

        public static Color H(uint hex) { return DB.Hex(hex); }
    }
}
