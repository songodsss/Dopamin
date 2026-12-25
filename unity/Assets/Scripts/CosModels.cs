using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 꾸미기 장식 움직임: 돌기 / 흔들기 / 맥박 / 반짝이 (업적 단계가 높은 아이템일수록 많이 씀)
    public class CosFx : MonoBehaviour
    {
        public Vector3 spin;                 // 초당 회전 (도)
        public Vector3 swingAxis; public float swing, swingSpd = 6f, phase; // 왕복 흔들기
        public float pulse, pulseAmp;        // 크기 맥박
        public float sparkle; public Color sc = Color.white; public float sparkR = 0.5f, sparkSize = 0.1f; // 초당 반짝이 수
        public Color sc2 = Color.clear;
        Vector3 s0; Quaternion r0; bool init;

        void Update()
        {
            if (!init) { s0 = transform.localScale; r0 = transform.localRotation; init = true; }
            float dt = Time.deltaTime, tt = Time.time + phase;
            if (spin != Vector3.zero) transform.localRotation *= Quaternion.Euler(spin * dt);
            else if (swing > 0f) transform.localRotation = r0 * Quaternion.AngleAxis(Mathf.Sin(tt * swingSpd) * swing, swingAxis);
            if (pulseAmp > 0f) transform.localScale = s0 * (1f + Mathf.Sin(tt * pulse) * pulseAmp);
            if (sparkle > 0f && Random.value < dt * sparkle)
            {
                var g = Game.I;
                if (g == null || g.fx == null) return;
                Vector3 p = transform.position;
                var cam = Camera.main;
                if (p.x < 4000f && cam != null && (cam.transform.position - p).sqrMagnitude > 3600f) return; // 멀면 안 함 (꾸미기 무대는 항상)
                float sz = transform.lossyScale.x;
                Color c = sc2.a > 0f && Random.value < 0.5f ? sc2 : sc;
                g.fx.Puff(p + Random.insideUnitSphere * sparkR * sz, c, sparkSize * sz, Random.Range(0.4f, 0.9f), Vector3.up * 0.5f * sz, 0.2f);
            }
        }

        public static CosFx On(GameObject g) { return g.GetComponent<CosFx>() ?? g.AddComponent<CosFx>(); }
        public static CosFx On(Transform t) { return On(t.gameObject); }
    }

    public static partial class CosBuild
    {
        static GameObject Sp(Transform p, Vector3 pos, Vector3 sc, Color c, Color? em = null, float ol = 0.03f) { return Toon.Prim(PrimitiveType.Sphere, p, pos, sc, c, ol, em); }
        static GameObject Cu(Transform p, Vector3 pos, Vector3 sc, Color c, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Cube, p, pos, sc, c, ol, em); }
        static GameObject Cy(Transform p, Vector3 pos, Vector3 sc, Color c, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Cylinder, p, pos, sc, c, ol, em); }
        static GameObject Rot(GameObject g, float x, float y, float z) { g.transform.localRotation = Quaternion.Euler(x, y, z); return g; }
        static Transform Node(Transform p, string name, Vector3 pos, Vector3? euler = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(p, false); t.localPosition = pos;
            if (euler.HasValue) t.localRotation = Quaternion.Euler(euler.Value);
            return t;
        }
        static Color H(uint c) { return DB.Hex(c); }

        // 캐릭터들과 같은 눈: 흰자 + 갈색 눈동자 + 하이라이트 + 볼터치 (+Z 를 봄)
        public static void MEyes(Transform par, Vector3 c, float sc)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 e = c + new Vector3(s * 0.22f * sc, 0, 0);
                Sp(par, e, new Vector3(0.2f, 0.24f, 0.08f) * sc, Color.white, null, 0f);
                Sp(par, e + new Vector3(0, -0.01f, 0.03f) * sc, new Vector3(0.14f, 0.18f, 0.06f) * sc, H(0x3a2416), null, 0f);
                Sp(par, e + new Vector3(0.03f, 0.04f, 0.06f) * sc, Vector3.one * 0.05f * sc, Color.white, Color.white * 0.6f, 0f);
                Sp(par, e + new Vector3(s * 0.1f, -0.16f, -0.01f) * sc, new Vector3(0.12f, 0.07f, 0.04f) * sc, H(0xff9aaa), null, 0f);
            }
        }

        // 제미나이 시트 얼굴: 까만 점 눈 + 하이라이트 + 웃는 입 + 볼터치 (+Z 를 봄)
        public static void DotFace(Transform par, Vector3 c, float sc, bool smile)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 e = c + new Vector3(s * 0.2f * sc, 0.04f * sc, 0);
                Sp(par, e, new Vector3(0.1f, 0.14f, 0.05f) * sc, H(0x1e1424), null, 0f);
                Sp(par, e + new Vector3(0.02f, 0.035f, 0.025f) * sc, Vector3.one * 0.035f * sc, Color.white, Color.white * 0.6f, 0f);
                Sp(par, c + new Vector3(s * 0.33f * sc, -0.1f * sc, -0.01f), new Vector3(0.14f, 0.07f, 0.04f) * sc, H(0xff9aaa), null, 0f);
            }
            if (!smile) return;
            for (int i = 0; i < 5; i++)
            {
                float ag = Mathf.Lerp(-0.9f, 0.9f, i / 4f);
                Sp(par, c + new Vector3(Mathf.Sin(ag) * 0.09f * sc, (-0.1f - Mathf.Cos(ag) * 0.05f) * sc, 0.01f), Vector3.one * 0.035f * sc, H(0x4a1a22), null, 0f);
            }
        }

        static void Sparkle(Transform t, float rate, Color c, float r, float size, Color? c2 = null)
        {
            var f = CosFx.On(t);
            f.sparkle = rate; f.sc = c; f.sparkR = r; f.sparkSize = size;
            if (c2.HasValue) f.sc2 = c2.Value;
        }

        // ================= 모자 (업적) =================
        static void HatX(string id, Transform t, Color a, Color b)
        {
            switch (id)
            {
                case "hat_chick":
                    {
                        var c = Node(t, "chick", new Vector3(0, 0, 0.02f));
                        CosFx.On(c).swing = 6f; CosFx.On(c).swingAxis = Vector3.forward; CosFx.On(c).swingSpd = 3f;
                        Sp(c, new Vector3(0, 0.17f, 0), new Vector3(0.46f, 0.38f, 0.44f), a);
                        Sp(c, new Vector3(0, 0.43f, 0.05f), Vector3.one * 0.32f, a);
                        Rot(MeshObj(Cone(0.06f, 0f, 0.12f, 10), c, new Vector3(0, 0.42f, 0.2f), Vector3.zero, Vector3.one, b).gameObject, 90, 0, 0);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(c, new Vector3(s * 0.075f, 0.47f, 0.18f), new Vector3(0.05f, 0.065f, 0.03f), H(0x2a1a14), null, 0f);
                            Sp(c, new Vector3(s * 0.12f, 0.4f, 0.17f), new Vector3(0.06f, 0.035f, 0.02f), H(0xff9aaa), null, 0f);
                            Rot(Sp(c, new Vector3(s * 0.22f, 0.18f, 0f), new Vector3(0.1f, 0.22f, 0.26f), a * 0.95f), 0, 0, s * 25f);
                        }
                        Rot(MeshObj(Cone(0.04f, 0f, 0.12f, 6), c, new Vector3(0, 0.57f, 0.03f), Vector3.zero, Vector3.one, a).gameObject, -15, 0, 0);
                        Rot(MeshObj(Cone(0.03f, 0f, 0.1f, 6), c, new Vector3(0.03f, 0.57f, 0.02f), Vector3.zero, Vector3.one, a).gameObject, -5, 0, -30);
                        break;
                    }
                case "hat_propeller":
                    {
                        Sp(t, new Vector3(0, 0.02f, 0), new Vector3(0.74f, 0.5f, 0.74f), a);
                        for (int i = 0; i < 4; i++) Rot(Cu(t, new Vector3(0, 0.2f, 0), new Vector3(0.02f, 0.06f, 0.72f), b, null, 0f), 0, i * 45f, 0).transform.localScale = new Vector3(0.025f, 0.38f, 0.74f);
                        Sp(t, new Vector3(0, 0.02f, 0.32f), new Vector3(0.42f, 0.05f, 0.3f), b);
                        Cy(t, new Vector3(0, 0.3f, 0), new Vector3(0.04f, 0.05f, 0.04f), H(0xb8bccb));
                        var pr = Node(t, "prop", new Vector3(0, 0.36f, 0));
                        CosFx.On(pr).spin = new Vector3(0, 900f, 0);
                        Sp(pr, Vector3.zero, Vector3.one * 0.08f, H(0xffd23c));
                        Rot(Cu(pr, new Vector3(0.17f, 0, 0), new Vector3(0.3f, 0.015f, 0.09f), H(0xffd23c), null, 0.01f), 12, 0, 0);
                        Rot(Cu(pr, new Vector3(-0.17f, 0, 0), new Vector3(0.3f, 0.015f, 0.09f), H(0xff4d6d), null, 0.01f), -12, 0, 0);
                        break;
                    }
                case "hat_viking":
                    {
                        Sp(t, new Vector3(0, 0.02f, 0), new Vector3(0.8f, 0.62f, 0.8f), a);
                        MeshObj(Torus(0.39f, 0.05f), t, new Vector3(0, 0.04f, 0), Vector3.zero, Vector3.one, H(0x8a6a4a));
                        Cu(t, new Vector3(0, 0.15f, 0.2f), new Vector3(0.06f, 0.3f, 0.42f), H(0x8a6a4a), null, 0f).transform.localRotation = Quaternion.Euler(-30, 0, 0);
                        for (int i = 0; i < 10; i++) { float ag = i * 36f * Mathf.Deg2Rad; Sp(t, new Vector3(Mathf.Cos(ag) * 0.41f, 0.04f, Mathf.Sin(ag) * 0.41f), Vector3.one * 0.05f, H(0xd8dce8), null, 0f); }
                        Cu(t, new Vector3(0, -0.06f, 0.39f), new Vector3(0.06f, 0.22f, 0.04f), a);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 p0 = new Vector3(s * 0.32f, 0.14f, 0);
                            Quaternion q1 = Quaternion.Euler(0, 0, -s * 72f), q2 = Quaternion.Euler(0, 0, -s * 25f), q3 = Quaternion.Euler(0, 0, s * 15f);
                            MeshObj(Cone(0.09f, 0.075f, 0.18f, 14), t, p0, q1.eulerAngles, Vector3.one, b);
                            Vector3 p1 = p0 + q1 * new Vector3(0, 0.17f, 0);
                            MeshObj(Cone(0.075f, 0.05f, 0.17f, 14), t, p1, q2.eulerAngles, Vector3.one, b);
                            Vector3 p2 = p1 + q2 * new Vector3(0, 0.16f, 0);
                            MeshObj(Cone(0.05f, 0f, 0.16f, 14), t, p2, q3.eulerAngles, Vector3.one, b);
                        }
                        break;
                    }
                case "hat_pirate":
                    {
                        Sp(t, new Vector3(0, 0.06f, 0), new Vector3(0.68f, 0.5f, 0.68f), a);
                        MeshObj(Cone(0.62f, 0.5f, 0.2f, 3, false), t, new Vector3(0, 0.02f, 0), new Vector3(0, 30f, 0), Vector3.one, a);
                        MeshObj(Cone(0.63f, 0.63f, 0.035f, 3, false), t, new Vector3(0, 0.2f, 0), new Vector3(0, 30f, 0), Vector3.one, b, 0f, b * 0.2f);
                        var sk = Node(t, "skull", new Vector3(0, 0.2f, 0.36f), new Vector3(-12, 0, 0));
                        Sp(sk, Vector3.zero, new Vector3(0.15f, 0.14f, 0.04f), Color.white, null, 0.01f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(sk, new Vector3(s * 0.03f, 0.01f, 0.02f), new Vector3(0.035f, 0.04f, 0.02f), H(0x1a1626), null, 0f);
                            Rot(Cu(sk, new Vector3(0, -0.08f, 0), new Vector3(0.2f, 0.03f, 0.02f), Color.white, null, 0f), 0, 0, s * 35f);
                        }
                        var fe = Node(t, "feather", new Vector3(0.24f, 0.22f, -0.1f), new Vector3(0, 0, -35));
                        CosFx.On(fe).swing = 8f; CosFx.On(fe).swingAxis = Vector3.forward; CosFx.On(fe).swingSpd = 2.5f;
                        Sp(fe, new Vector3(0, 0.18f, 0), new Vector3(0.08f, 0.38f, 0.03f), H(0xff4d6d));
                        break;
                    }
                case "hat_flame":
                    {
                        Color gold = H(0xffc93c);
                        MeshObj(Cone(0.31f, 0.34f, 0.15f, 24, false), t, Vector3.zero, Vector3.zero, Vector3.one, gold, 0.02f, gold * 0.25f);
                        MeshObj(Torus(0.33f, 0.025f), t, new Vector3(0, 0.15f, 0), Vector3.zero, Vector3.one, H(0xfff2a0), 0f, H(0x806010));
                        for (int i = 0; i < 6; i++)
                        {
                            float ag = i / 6f * Mathf.PI * 2f;
                            Vector3 rp = new Vector3(Mathf.Cos(ag) * 0.3f, 0.12f, Mathf.Sin(ag) * 0.3f);
                            var fl = Node(t, "flame", rp);
                            var fx = CosFx.On(fl); fx.pulse = 9f + i * 1.7f; fx.pulseAmp = 0.18f; fx.phase = i;
                            Sp(fl, new Vector3(0, 0.07f, 0), new Vector3(0.14f, 0.2f, 0.14f), a, a * 0.9f, 0f);
                            MeshObj(Cone(0.06f, 0f, 0.2f, 10), fl, new Vector3(0, 0.12f, 0), Vector3.zero, Vector3.one, a, 0f, a * 0.9f);
                            Sp(fl, new Vector3(0, 0.08f, 0), new Vector3(0.07f, 0.12f, 0.07f), b, b, 0f);
                        }
                        var big = Node(t, "flame", new Vector3(0, 0.12f, 0));
                        var bf = CosFx.On(big); bf.pulse = 7f; bf.pulseAmp = 0.12f;
                        Sp(big, new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.34f, 0.26f), a, a * 0.9f, 0f);
                        MeshObj(Cone(0.11f, 0f, 0.34f, 12), big, new Vector3(0, 0.22f, 0), Vector3.zero, Vector3.one, a, 0f, a * 0.9f);
                        Sp(big, new Vector3(0, 0.15f, 0.02f), new Vector3(0.14f, 0.2f, 0.14f), b, b, 0f);
                        Sp(t, new Vector3(0, 0.07f, 0.33f), Vector3.one * 0.08f, H(0xff3a5a), H(0x500a14), 0f);
                        Sparkle(t, 7f, H(0xffb03a), 0.4f, 0.07f, H(0xffe45c));
                        break;
                    }
                case "hat_unicorn":
                    {
                        var hn = Node(t, "horn", new Vector3(0, 0.02f, 0.14f), new Vector3(18, 0, 0));
                        var hf = CosFx.On(hn); hf.pulse = 3f; hf.pulseAmp = 0.04f;
                        MeshObj(Cone(0.1f, 0f, 0.52f, 18), hn, Vector3.zero, Vector3.zero, Vector3.one, a, 0.02f, H(0x403040));
                        Color[] rb = { H(0xff8ab0), H(0xffd27a), H(0x8affc0), H(0x8ad0ff), H(0xc89aff) };
                        for (int i = 0; i < 5; i++) MeshObj(Torus(0.09f * (1f - i * 0.18f), 0.014f), hn, new Vector3(0, 0.05f + i * 0.085f, 0), new Vector3(14, 0, 0), Vector3.one, rb[i], 0f, rb[i] * 0.5f);
                        Sp(hn, new Vector3(0, 0.53f, 0), Vector3.one * 0.05f, Color.white, Color.white, 0f);
                        for (int i = 0; i < 5; i++) Sp(t, new Vector3(-0.06f + Mathf.Sin(i) * 0.06f, 0.06f + i * 0.02f, -0.06f - i * 0.07f), new Vector3(0.16f, 0.13f, 0.14f), rb[i]);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var ear = MeshObj(Cone(0.08f, 0f, 0.18f, 6), t, new Vector3(s * 0.22f, 0.02f, 0.02f), new Vector3(0, 0, s * -22f), Vector3.one, H(0xfff0ff));
                            MeshObj(Cone(0.045f, 0f, 0.12f, 6), ear.transform, new Vector3(0, 0.01f, 0.03f), Vector3.zero, Vector3.one, H(0xff9ac0), 0f);
                        }
                        Sparkle(t, 8f, H(0xfff0ff), 0.45f, 0.06f, b);
                        break;
                    }
                case "hat_saucer":
                    {
                        var u = Node(t, "bob", new Vector3(0, 0.32f, 0));
                        var sub = Node(u, "ufo", new Vector3(0, 0.12f, 0), new Vector3(8, 0, 0));
                        Sp(sub, Vector3.zero, new Vector3(0.66f, 0.15f, 0.66f), a);
                        MeshObj(Torus(0.32f, 0.03f), sub, Vector3.zero, Vector3.zero, Vector3.one, H(0x5a6080), 0f);
                        Sp(sub, new Vector3(0, 0.07f, 0), new Vector3(0.3f, 0.24f, 0.3f), H(0xbff4ff), H(0x204050), 0.01f);
                        Sp(sub, new Vector3(0, 0.08f, 0), Vector3.one * 0.14f, H(0x7dff8a), H(0x103010), 0f);
                        for (int s = -1; s <= 1; s += 2) Sp(sub, new Vector3(s * 0.03f, 0.1f, 0.06f), new Vector3(0.03f, 0.04f, 0.02f), H(0x1a1626), null, 0f);
                        var lights = Node(sub, "lights", Vector3.zero);
                        CosFx.On(lights).spin = new Vector3(0, 220f, 0);
                        for (int i = 0; i < 8; i++)
                        {
                            float ag = i / 8f * Mathf.PI * 2f;
                            Color lc = i % 2 == 0 ? b : H(0xffe45c);
                            Sp(lights, new Vector3(Mathf.Cos(ag) * 0.3f, -0.01f, Mathf.Sin(ag) * 0.3f), Vector3.one * 0.05f, lc, lc, 0f);
                        }
                        Sp(sub, new Vector3(0, -0.06f, 0), new Vector3(0.2f, 0.04f, 0.2f), b, b * 0.8f, 0f);
                        Sparkle(sub, 6f, b, 0.15f, 0.06f);
                        break;
                    }
                case "hat_jackpot":
                    {
                        Color gold = H(0xffc93c);
                        var m = Node(t, "slot", new Vector3(0, 0.02f, 0));
                        Cu(m, new Vector3(0, 0.2f, 0), new Vector3(0.52f, 0.38f, 0.32f), a, null, 0.02f);
                        Rot(Cy(m, new Vector3(0, 0.39f, 0), new Vector3(0.52f, 0.16f, 0.3f), a), 90, 0, 0).transform.localScale = new Vector3(0.52f, 0.16f, 0.24f);
                        Cu(m, new Vector3(0, 0.22f, 0.162f), new Vector3(0.44f, 0.2f, 0.02f), gold, gold * 0.3f, 0f);
                        Cu(m, new Vector3(0, 0.22f, 0.168f), new Vector3(0.38f, 0.15f, 0.02f), H(0x1a1626), null, 0f);
                        for (int i = 0; i < 3; i++)
                        {
                            var reel = Node(m, "reel", new Vector3(-0.12f + i * 0.12f, 0.22f, 0.12f), new Vector3(0, 0, 90));
                            CosFx.On(reel).spin = new Vector3(0, 500f + i * 170f, 0);
                            Cy(reel, Vector3.zero, new Vector3(0.11f, 0.045f, 0.11f), Color.white, null, 0f);
                            for (int k = 0; k < 4; k++)
                            {
                                float ag = k * 90f;
                                Rot(Cu(reel, Quaternion.Euler(0, ag, 0) * new Vector3(0, 0, 0.056f), new Vector3(0.05f, 0.07f, 0.01f), k % 2 == 0 ? H(0xe8304a) : gold, null, 0f), 0, ag, 0);
                            }
                        }
                        for (int i = 0; i < 5; i++)
                        {
                            float ag = Mathf.PI * (0.1f + i * 0.2f);
                            var bulb = Sp(m, new Vector3(Mathf.Cos(ag) * 0.24f, 0.42f + Mathf.Sin(ag) * 0.1f, 0.13f), Vector3.one * 0.06f, H(0xfff38a), H(0xffe45c), 0f);
                            var bf = CosFx.On(bulb); bf.pulse = 12f; bf.pulseAmp = 0.3f; bf.phase = i * 0.5f;
                        }
                        MeshObj(Star(5, 0.09f, 0.04f, 0.04f), m, new Vector3(0, 0.56f, 0.02f), Vector3.zero, Vector3.one, gold, 0.01f, gold * 0.6f);
                        Cy(m, new Vector3(0.3f, 0.25f, 0), new Vector3(0.03f, 0.12f, 0.03f), H(0xb8bccb), null, 0f);
                        var ball = Sp(m, new Vector3(0.3f, 0.39f, 0), Vector3.one * 0.08f, H(0xe8304a), null, 0.01f);
                        Cu(m, new Vector3(0, 0.04f, 0.15f), new Vector3(0.4f, 0.05f, 0.08f), gold, gold * 0.3f, 0f);
                        Sparkle(m, 12f, gold, 0.4f, 0.07f, Color.white);
                        break;
                    }
                case "hat_galaxy":
                    {
                        MeshObj(Cone(0.3f, 0.33f, 0.13f, 24, false), t, Vector3.zero, Vector3.zero, Vector3.one, a, 0.02f, a * 0.35f);
                        for (int i = 0; i < 5; i++)
                        {
                            float ag = i / 5f * 360f;
                            Vector3 rp = Quaternion.Euler(0, ag, 0) * new Vector3(0, 0.2f, 0.32f);
                            var st = MeshObj(Star(5, 0.09f, 0.04f, 0.03f), t, rp, new Vector3(0, ag, 0), Vector3.one, b, 0.01f, b * 0.8f);
                            var sf = CosFx.On(st); sf.pulse = 4f; sf.pulseAmp = 0.15f; sf.phase = i;
                        }
                        for (int i = 0; i < 8; i++) { float ag = i / 8f * Mathf.PI * 2f + 0.3f; Sp(t, new Vector3(Mathf.Cos(ag) * 0.33f, 0.06f, Mathf.Sin(ag) * 0.33f), Vector3.one * 0.035f, Color.white, Color.white, 0f); }
                        var tilt = Node(t, "tilt", new Vector3(0, 0.3f, 0), new Vector3(16, 0, 10));
                        MeshObj(Torus(0.55f, 0.008f), tilt, Vector3.zero, Vector3.zero, Vector3.one, H(0xd8c8ff), 0f, H(0x6a5aa0));
                        var orb = Node(tilt, "orbit", Vector3.zero);
                        CosFx.On(orb).spin = new Vector3(0, 70f, 0);
                        Color[] pc = { H(0xff8a5a), H(0x5ab0ff), H(0x8affc0) };
                        for (int i = 0; i < 3; i++)
                        {
                            float ag = i / 3f * Mathf.PI * 2f;
                            var pl = Sp(orb, new Vector3(Mathf.Cos(ag) * 0.55f, 0, Mathf.Sin(ag) * 0.55f), Vector3.one * (0.1f + i * 0.025f), pc[i], pc[i] * 0.35f, 0.01f);
                            if (i == 1) MeshObj(Torus(0.1f, 0.012f), pl.transform, Vector3.zero, new Vector3(20, 0, 0), Vector3.one * 8f, H(0xffe8a0), 0f, H(0x605020));
                        }
                        Sparkle(t, 14f, Color.white, 0.6f, 0.06f, b);
                        break;
                    }
            }
        }

        // ================= 얼굴 (업적) =================
        static void FaceX(string id, Transform t, Color a, Color b, float[] eyesX, float lr, int eyes, float eyeX)
        {
            System.Action<Color> Bridge = col =>
            {
                if (eyes == 2) Cu(t, new Vector3(0, 0.02f, 0), new Vector3(eyeX * 2f - lr * 2f + 0.02f, 0.03f, 0.03f), col, null, 0f);
            };
            switch (id)
            {
                case "face_heart":
                    foreach (var x in eyesX)
                    {
                        MeshObj(Heart(lr * 2.9f, 0.03f), t, new Vector3(x, 0, 0), Vector3.zero, Vector3.one, a, 0f);
                        MeshObj(Heart(lr * 2.1f, 0.035f), t, new Vector3(x, 0.01f, 0.006f), Vector3.zero, Vector3.one, b, 0f, b * 0.25f);
                        Sp(t, new Vector3(x + lr * 0.35f, lr * 0.35f, 0.03f), Vector3.one * lr * 0.35f, Color.white, Color.white * 0.6f, 0f);
                    }
                    Bridge(a);
                    break;
                case "face_3d":
                    {
                        float span = eyes == 2 ? eyeX * 2f + lr * 2.6f : lr * 2.8f;
                        Cu(t, new Vector3(0, 0, -0.01f), new Vector3(span, lr * 2.3f, 0.03f), a, null, 0.01f);
                        for (int i = 0; i < eyesX.Length; i++)
                        {
                            Color lc = eyes == 1 ? b : (i == 0 ? H(0xff4d5a) : H(0x4d9aff));
                            Cu(t, new Vector3(eyesX[i], 0, 0.01f), new Vector3(lr * 2f, lr * 1.6f, 0.02f), lc, lc * 0.25f, 0f);
                        }
                        break;
                    }
                case "face_visor":
                    {
                        float span = eyes == 2 ? eyeX * 2f + lr * 3f : lr * 3.2f;
                        Cu(t, new Vector3(0, 0, -0.01f), new Vector3(span, lr * 1.5f, 0.06f), a, null, 0.01f);
                        var strip = Cu(t, new Vector3(0, 0, 0.025f), new Vector3(span * 0.88f, lr * 0.5f, 0.02f), b, b, 0f);
                        var f = CosFx.On(strip); f.pulse = 5f; f.pulseAmp = 0.08f;
                        for (int s = -1; s <= 1; s += 2) Sp(t, new Vector3(s * span * 0.5f, 0, -0.02f), Vector3.one * lr * 0.6f, H(0x4a4458), null, 0f);
                        break;
                    }
                case "face_laser":
                    foreach (var x in eyesX)
                    {
                        MeshObj(Cone(lr * 1.18f, lr * 1.05f, 0.09f), t, new Vector3(x, 0, -0.06f), new Vector3(90, 0, 0), Vector3.one, a, 0f);
                        var lens = MeshObj(Cone(lr * 0.9f, lr * 0.9f, 0.012f), t, new Vector3(x, 0, 0.03f), new Vector3(90, 0, 0), Vector3.one, b, 0f, b);
                        var f = CosFx.On(lens); f.pulse = 14f; f.pulseAmp = 0.12f;
                        Sp(t, new Vector3(x, 0, 0.04f), Vector3.one * lr * 0.45f, H(0xffd0d0), H(0xffa0a0), 0f);
                    }
                    Bridge(a);
                    Sparkle(t, 4f, b, 0.15f, 0.05f);
                    break;
                case "face_diamond":
                    foreach (var x in eyesX)
                    {
                        MeshObj(Cone(lr, lr, 0.01f), t, new Vector3(x, 0, -0.005f), new Vector3(90, 0, 0), Vector3.one, H(0xdff8ff), 0f, H(0x203840));
                        for (int k = 0; k < 8; k++)
                        {
                            float ag = k / 8f * Mathf.PI * 2f;
                            MeshObj(Gem(lr * 0.28f, lr * 0.36f), t, new Vector3(x + Mathf.Cos(ag) * lr * 1.1f, Mathf.Sin(ag) * lr * 1.1f, 0.01f), new Vector3(90, 0, ag * Mathf.Rad2Deg), Vector3.one, k % 2 == 0 ? a : b, 0.005f, H(0x306070));
                        }
                    }
                    Bridge(a);
                    MeshObj(Gem(lr * 0.4f, lr * 0.6f), t, new Vector3(0, lr * 0.5f, 0.02f), Vector3.zero, Vector3.one, a, 0.005f, H(0x306070));
                    Sparkle(t, 6f, Color.white, 0.2f, 0.05f, a);
                    break;
                case "face_cosmic":
                    foreach (var x in eyesX)
                    {
                        MeshObj(Torus(lr * 1.08f, 0.03f), t, new Vector3(x, 0, 0), new Vector3(90, 0, 0), Vector3.one, a, 0f, a * 0.6f);
                        MeshObj(Cone(lr * 1.05f, lr * 1.05f, 0.012f), t, new Vector3(x, 0, -0.005f), new Vector3(90, 0, 0), Vector3.one, H(0x1a0a3a), 0f, H(0x1a0a3a));
                        var sw = Node(t, "swirl", new Vector3(x, 0, 0.015f));
                        CosFx.On(sw).spin = new Vector3(0, 0, -160f);
                        MeshObj(Star(4, lr * 0.85f, lr * 0.18f, 0.008f), sw, Vector3.zero, Vector3.zero, Vector3.one, b, 0f, b);
                        for (int k = 0; k < 3; k++) { float ag = k * 2.1f; Sp(sw, new Vector3(Mathf.Cos(ag) * lr * 0.6f, Mathf.Sin(ag) * lr * 0.6f, 0.01f), Vector3.one * lr * 0.16f, Color.white, Color.white, 0f); }
                    }
                    Bridge(a);
                    Sparkle(t, 12f, b, 0.25f, 0.05f, H(0xd8c8ff));
                    break;
            }
        }

        // ================= 드릴 색 (업적) =================
        static void DrillPal(string id, ref Color body, ref Color grip, ref Color acc, ref Color? accEm, ref Color bitC, ref Color? bitEm, ref Color lamp, ref Color metal)
        {
            switch (id)
            {
                case "drill_bee": body = H(0xffd23c); grip = H(0x2a2438); acc = H(0x2a2438); bitC = H(0xffb03a); lamp = H(0xfff6c0); break;
                case "drill_shark": body = H(0x6a8ab8); grip = H(0x3a4a6a); acc = H(0xf4f8ff); bitC = H(0xe6fbff); lamp = H(0x5ab8ff); break;
                case "drill_steam": body = H(0xc8903a); grip = H(0x5a3a2a); acc = H(0x8a5a2a); bitC = H(0xd8b070); metal = H(0xe0b870); lamp = H(0xff6a3a); break;
                case "drill_plasma": body = H(0x1e1a2e); grip = H(0x2a2440); acc = H(0xc06aff); accEm = acc; bitC = H(0xe8c0ff); bitEm = H(0x8a3ad0); lamp = H(0x5cfff0); break;
                case "drill_crystal": body = H(0xd8f4ff); grip = H(0x8ab8e8); acc = H(0xff9ae8); accEm = H(0x602050); bitC = H(0xffd0f4); bitEm = H(0x803870); metal = H(0xe8f8ff); lamp = H(0x9ff4ff); break;
                case "drill_dragon": body = H(0xc02a3a); grip = H(0x3a1a1a); acc = H(0xffc93c); accEm = H(0x403010); bitC = H(0xffb03a); bitEm = H(0xff5a1a); metal = H(0x5a3a3a); lamp = H(0xffe45c); break;
                case "drill_galaxy": body = H(0x2a1a5a); grip = H(0x1a1036); acc = H(0xffc93c); accEm = H(0x604010); bitC = H(0xfff38a); bitEm = H(0xa07a20); metal = H(0x8a7ad0); lamp = H(0xff8ad8); break;
            }
        }

        // ================= 드릴 날 모양 (스킨마다 다름) =================
        // bit 은 돌아가는 부분. y=0 이 척, 아래(-y)로 뻗음. 끝은 대략 y=-0.4
        // 만들었으면 true (기본 나선 날 대신 씀)
        public static bool DrillBitX(string id, Transform bit, Color bitC, Color? bitEm, Color metal)
        {
            switch (id)
            {
                case "drill_candy": // 빨강 하양 줄무늬 사탕 지팡이 날 + 막대사탕 끝
                    Cy(bit, new Vector3(0, -0.17f, 0), new Vector3(0.07f, 0.17f, 0.07f), Color.white, null, 0.01f);
                    MeshObj(Helix(0.32f, 0.034f, 0.05f, 3f), bit, new Vector3(0, -0.34f, 0), Vector3.zero, Vector3.one, H(0xff4d6d), 0f);
                    Sp(bit, new Vector3(0, -0.38f, 0), Vector3.one * 0.12f, H(0xff8fb0), H(0x502030), 0.01f);
                    MeshObj(Torus(0.045f, 0.012f), bit, new Vector3(0, -0.38f, 0), new Vector3(90, 0, 0), Vector3.one, Color.white, 0f);
                    return true;
                case "drill_neon": // 빛나는 세 갈래 레이저 갈퀴 + 끝 링
                    Cy(bit, new Vector3(0, -0.1f, 0), new Vector3(0.05f, 0.1f, 0.05f), metal, null, 0f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f;
                        var pr = Cy(bit, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.24f, 0.045f), new Vector3(0.022f, 0.16f, 0.022f), bitC, bitEm ?? bitC, 0f);
                        pr.transform.localRotation = Quaternion.Euler(0, a, 0) * Quaternion.Euler(-8f, 0, 0);
                    }
                    MeshObj(Torus(0.06f, 0.012f), bit, new Vector3(0, -0.36f, 0), new Vector3(90, 0, 0), Vector3.one, H(0xff5af0), 0f, H(0xff5af0));
                    Sp(bit, new Vector3(0, -0.4f, 0), Vector3.one * 0.05f, Color.white, Color.white, 0f);
                    return true;
                case "drill_ice": // 커다란 고드름 + 작은 고드름들
                    MeshObj(Gem(0.075f, 0.22f), bit, new Vector3(0, -0.2f, 0), Vector3.zero, new Vector3(1f, 1f, 1f), bitC, 0.01f, bitEm);
                    for (int i = 0; i < 3; i++) { float a = i * 120f + 30f; MeshObj(Gem(0.03f, 0.09f), bit, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.1f, 0.07f), new Vector3(0, a, 15f), Vector3.one, H(0xbfe8ff), 0.01f, H(0x2a4a5a)); }
                    return true;
                case "drill_rainbow": // 무지개 팽이: 색 원뿔이 층층이
                    {
                        uint[] rb = { 0xff5a5a, 0xffb84d, 0xffe45c, 0x6ee36a, 0x5ab0ff, 0x9a6aff };
                        for (int i = 0; i < rb.Length; i++)
                        {
                            float y = -0.04f - i * 0.058f, r0 = 0.1f - i * 0.014f;
                            MeshObj(Cone(r0, r0 * 0.55f, 0.06f, 16), bit, new Vector3(0, y, 0), new Vector3(180, 0, 0), Vector3.one, H(rb[i]), 0.01f);
                        }
                        MeshObj(Cone(0.025f, 0f, 0.06f, 10), bit, new Vector3(0, -0.39f, 0), new Vector3(180, 0, 0), Vector3.one, Color.white, 0f);
                        return true;
                    }
                case "drill_bee": // 줄무늬 벌침
                    MeshObj(Cone(0.07f, 0.02f, 0.32f, 16), bit, new Vector3(0, -0.02f, 0), new Vector3(180, 0, 0), Vector3.one, H(0xffd23c), 0.01f);
                    for (int i = 0; i < 3; i++) MeshObj(Torus(0.06f - i * 0.013f, 0.012f), bit, new Vector3(0, -0.08f - i * 0.08f, 0), new Vector3(90, 0, 0), Vector3.one, H(0x2a2438), 0f);
                    MeshObj(Cone(0.02f, 0f, 0.09f, 8), bit, new Vector3(0, -0.33f, 0), new Vector3(180, 0, 0), Vector3.one, H(0x2a2438), 0f);
                    return true;
                case "drill_gold": // 굵은 황금 나선 + 루비 끝
                    Cy(bit, new Vector3(0, -0.15f, 0), new Vector3(0.05f, 0.15f, 0.05f), metal, null, 0f);
                    MeshObj(Helix(0.28f, 0.03f, 0.09f, 2f), bit, new Vector3(0, -0.32f, 0), Vector3.zero, Vector3.one, bitC, 0f, bitEm);
                    MeshObj(Gem(0.045f, 0.06f), bit, new Vector3(0, -0.36f, 0), Vector3.zero, Vector3.one, H(0xff3a5a), 0.01f, H(0x500a14));
                    return true;
                case "drill_shark": // 이빨이 줄줄이 박힌 원뿔
                    MeshObj(Cone(0.08f, 0.015f, 0.34f, 16), bit, new Vector3(0, -0.02f, 0), new Vector3(180, 0, 0), Vector3.one, H(0x6a8ab8), 0.01f);
                    for (int i = 0; i < 12; i++)
                    {
                        float k = i / 12f, a = i * 95f, r = 0.075f - k * 0.055f;
                        MeshObj(Cone(0.022f, 0f, 0.05f, 4), bit, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.05f - k * 0.28f, r), new Vector3(90, a, 0), Vector3.one, Color.white, 0f);
                    }
                    return true;
                case "drill_steam": // 황동 피스톤 + 십자 날
                    Cy(bit, new Vector3(0, -0.12f, 0), new Vector3(0.08f, 0.12f, 0.08f), metal, null, 0.01f);
                    for (int i = 0; i < 3; i++) MeshObj(Torus(0.042f, 0.01f), bit, new Vector3(0, -0.05f - i * 0.07f, 0), new Vector3(90, 0, 0), Vector3.one, H(0x8a5a2a), 0f);
                    for (int i = 0; i < 2; i++) { var bl = Cu(bit, new Vector3(0, -0.32f, 0), new Vector3(0.16f, 0.12f, 0.025f), H(0xd8b070), null, 0.01f); bl.transform.localRotation = Quaternion.Euler(0, i * 90f, 0); }
                    MeshObj(Cone(0.04f, 0f, 0.06f, 4), bit, new Vector3(0, -0.38f, 0), new Vector3(180, 0, 0), Vector3.one, H(0xd8b070), 0f);
                    return true;
                case "drill_plasma": // 짧은 막대 끝의 에너지 구슬 + 도는 고리
                    Cy(bit, new Vector3(0, -0.12f, 0), new Vector3(0.035f, 0.12f, 0.035f), metal, null, 0f);
                    Sp(bit, new Vector3(0, -0.32f, 0), Vector3.one * 0.15f, H(0xe8c0ff), H(0xc06aff), 0f);
                    Sp(bit, new Vector3(0, -0.32f, 0), Vector3.one * 0.08f, Color.white, Color.white, 0f);
                    MeshObj(Torus(0.11f, 0.008f), bit, new Vector3(0, -0.32f, 0), new Vector3(60, 0, 0), Vector3.one, H(0x5cfff0), 0f, H(0x5cfff0));
                    MeshObj(Torus(0.11f, 0.008f), bit, new Vector3(0, -0.32f, 0), new Vector3(-60, 0, 0), Vector3.one, H(0xc06aff), 0f, H(0xc06aff));
                    return true;
                case "drill_crystal": // 길쭉한 결정 다발
                    MeshObj(Gem(0.06f, 0.2f), bit, new Vector3(0, -0.2f, 0), Vector3.zero, Vector3.one, bitC, 0.01f, bitEm);
                    for (int i = 0; i < 4; i++) { float a = i * 90f + 45f; MeshObj(Gem(0.035f, 0.12f), bit, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.16f, 0.05f), new Vector3(-14f, a, 0), Vector3.one, i % 2 == 0 ? H(0x9ff4ff) : H(0xff9ae8), 0.01f, i % 2 == 0 ? H(0x205060) : H(0x602050)); }
                    return true;
                case "drill_dragon": // 세 갈래 용 발톱 + 가운데 불꽃
                    Cy(bit, new Vector3(0, -0.08f, 0), new Vector3(0.06f, 0.08f, 0.06f), metal, null, 0.01f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f;
                        MeshObj(Cone(0.035f, 0f, 0.26f, 10), bit, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.12f, 0.05f), new Vector3(0, a, 0) + new Vector3(160f, 0, 0), Vector3.one, H(0xfff2d8), 0.01f);
                    }
                    MeshObj(Cone(0.045f, 0f, 0.2f, 10), bit, new Vector3(0, -0.14f, 0), new Vector3(180, 0, 0), Vector3.one, H(0xffb03a), 0f, H(0xff5a1a));
                    return true;
                case "drill_galaxy": // 별이 달린 지팡이 + 작은 고리
                    Cy(bit, new Vector3(0, -0.16f, 0), new Vector3(0.03f, 0.16f, 0.03f), metal, null, 0f);
                    MeshObj(Star(5, 0.1f, 0.045f, 0.03f), bit, new Vector3(0, -0.36f, 0), Vector3.zero, Vector3.one, bitC, 0.01f, bitEm);
                    MeshObj(Star(5, 0.1f, 0.045f, 0.03f), bit, new Vector3(0, -0.36f, 0), new Vector3(0, 90, 0), Vector3.one, bitC, 0.01f, bitEm);
                    MeshObj(Torus(0.14f, 0.006f), bit, new Vector3(0, -0.36f, 0), new Vector3(70, 0, 0), Vector3.one, H(0xd8c8ff), 0f, H(0x6a5aa0));
                    return true;
            }
            return false;
        }

        // ================= 드릴 장식 (업적) =================
        static void DrillX(string id, Transform root, Transform bit, Color acc)
        {
            switch (id)
            {
                case "drill_bee":
                    for (int i = 0; i < 3; i++) MeshObj(Torus(0.153f, 0.022f), root, new Vector3(0, 0.15f + i * 0.06f, 0), Vector3.zero, Vector3.one, H(0x2a2438), 0f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var w = Node(root, "wing", new Vector3(s * 0.08f, 0.3f, -0.12f), new Vector3(0, 0, s * -30f));
                        var f = CosFx.On(w); f.swing = 25f; f.swingAxis = Vector3.forward; f.swingSpd = 30f;
                        Sp(w, new Vector3(s * 0.1f, 0.06f, 0), new Vector3(0.2f, 0.12f, 0.02f), H(0xe8f8ff), H(0x304050), 0.01f);
                        Sp(w, new Vector3(s * 0.08f, -0.03f, 0), new Vector3(0.14f, 0.08f, 0.02f), H(0xe8f8ff), H(0x304050), 0.01f);
                        Rot(Cy(root, new Vector3(s * 0.05f, 0.42f, 0.08f), new Vector3(0.012f, 0.07f, 0.012f), H(0x2a2438), null, 0f), 20, 0, s * -20f);
                        Sp(root, new Vector3(s * 0.08f, 0.49f, 0.11f), Vector3.one * 0.04f, H(0x2a2438), null, 0f);
                    }
                    break;
                case "drill_shark":
                    Sp(root, new Vector3(0, 0.2f, 0.09f), new Vector3(0.22f, 0.26f, 0.14f), H(0xf4f8ff), null, 0f);
                    MeshObj(Cone(0.1f, 0f, 0.2f, 4), root, new Vector3(0, 0.24f, -0.13f), new Vector3(-110, 0, 0), new Vector3(0.35f, 1f, 1f), H(0x6a8ab8));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Sp(root, new Vector3(s * 0.11f, 0.29f, 0.09f), new Vector3(0.03f, 0.035f, 0.02f), H(0x1a1626), null, 0f);
                        for (int g = 0; g < 3; g++) Cu(root, new Vector3(s * 0.15f, 0.2f - g * 0.03f, 0.02f), new Vector3(0.01f, 0.018f, 0.05f), H(0x3a4a6a), null, 0f);
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        float ag = i * 36f;
                        MeshObj(Cone(0.02f, 0f, 0.05f, 4), root, Quaternion.Euler(0, ag, 0) * new Vector3(0, 0.03f, 0.13f), new Vector3(180, ag, 0), Vector3.one, Color.white, 0f);
                    }
                    break;
                case "drill_steam":
                    Rot(Cy(root, new Vector3(-0.13f, 0.22f, -0.06f), new Vector3(0.03f, 0.13f, 0.03f), H(0xe0b870)), 0, 0, 8);
                    MeshObj(Torus(0.06f, 0.015f), root, new Vector3(-0.08f, 0.35f, -0.06f), new Vector3(90, 0, 0), Vector3.one, H(0xe0b870), 0f);
                    var chim = Cy(root, new Vector3(-0.06f, 0.42f, -0.08f), new Vector3(0.05f, 0.06f, 0.05f), H(0x5a3a2a));
                    Sparkle(chim.transform, 5f, H(0xf4f2ff), 0.4f, 1.6f, H(0xc8c0d8));
                    Rot(Cy(root, new Vector3(0, 0.22f, 0.15f), new Vector3(0.1f, 0.01f, 0.1f), Color.white, null, 0.01f), 90, 0, 0);
                    MeshObj(Torus(0.05f, 0.01f), root, new Vector3(0, 0.22f, 0.155f), new Vector3(90, 0, 0), Vector3.one, H(0xe0b870), 0f);
                    {
                        var needle = Node(root, "needle", new Vector3(0, 0.22f, 0.162f));
                        var nf = CosFx.On(needle); nf.swing = 50f; nf.swingAxis = Vector3.forward; nf.swingSpd = 3f;
                        Cu(needle, new Vector3(0.018f, 0, 0), new Vector3(0.036f, 0.006f, 0.004f), H(0xe8304a), null, 0f);
                    }
                    for (int i = 0; i < 8; i++) { float ag = i * 45f; Sp(root, Quaternion.Euler(0, ag, 0) * new Vector3(0, 0.3f, 0.155f), Vector3.one * 0.02f, H(0xe0b870), null, 0f); }
                    break;
                case "drill_plasma":
                    for (int k = 0; k < 2; k++)
                    {
                        var tilt = Node(root, "tilt", new Vector3(0, 0.2f, 0), new Vector3(k == 0 ? 25 : -25, 0, k == 0 ? 15 : -15));
                        var ring = Node(tilt, "ring", Vector3.zero);
                        CosFx.On(ring).spin = new Vector3(0, k == 0 ? 260f : -320f, 0);
                        MeshObj(Torus(0.24f, 0.01f), ring, Vector3.zero, Vector3.zero, Vector3.one, acc, 0f, acc);
                        Sp(ring, new Vector3(0.24f, 0, 0), Vector3.one * 0.04f, Color.white, Color.white, 0f);
                    }
                    Sparkle(bit, 9f, acc, 0.2f, 0.05f, H(0x9ff4ff));
                    break;
                case "drill_crystal":
                    for (int i = 0; i < 7; i++)
                    {
                        float ag = i * 51f;
                        MeshObj(Gem(0.035f, 0.08f), root, Quaternion.Euler(0, ag, 0) * new Vector3(0, 0.15f + (i % 3) * 0.06f, 0.15f), new Vector3(70, ag, 0), Vector3.one, i % 2 == 0 ? H(0xff9ae8) : H(0x9ff4ff), 0.005f, i % 2 == 0 ? H(0x602050) : H(0x205060));
                    }
                    MeshObj(Gem(0.06f, 0.13f), root, new Vector3(0.02f, 0.44f, 0), new Vector3(0, 0, -10), Vector3.one, H(0xd8f4ff), 0.01f, H(0x406070));
                    MeshObj(Gem(0.04f, 0.09f), root, new Vector3(-0.07f, 0.41f, 0.03f), new Vector3(0, 0, 25), Vector3.one, H(0xff9ae8), 0.01f, H(0x602050));
                    Sparkle(root, 7f, Color.white, 0.25f, 0.05f, H(0xff9ae8));
                    break;
                case "drill_dragon":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MeshObj(Cone(0.035f, 0f, 0.16f, 10), root, new Vector3(s * 0.1f, 0.36f, -0.02f), new Vector3(-20, 0, s * -35f), Vector3.one, H(0xfff2d8));
                        Sp(root, new Vector3(s * 0.065f, 0.25f, 0.13f), new Vector3(0.05f, 0.04f, 0.02f), H(0xffe45c), H(0xffb03a), 0f);
                        Sp(root, new Vector3(s * 0.065f, 0.25f, 0.14f), new Vector3(0.015f, 0.035f, 0.01f), H(0x1a0a0a), null, 0f);
                    }
                    for (int i = 0; i < 4; i++) MeshObj(Cone(0.03f, 0f, 0.07f, 4), root, new Vector3(0, 0.12f + i * 0.07f, -0.15f), new Vector3(-90, 0, 0), new Vector3(0.5f, 1, 1), H(0xffc93c), 0f, H(0x403010));
                    for (int i = 0; i < 10; i++) { float ag = i * 36f + (i % 2) * 18f; Sp(root, Quaternion.Euler(0, ag, 0) * new Vector3(0, 0.15f + (i % 2) * 0.06f, 0.15f), new Vector3(0.04f, 0.03f, 0.015f), H(0x8a1a2a), null, 0f).transform.localRotation = Quaternion.Euler(0, ag, 0); }
                    {
                        var bf = CosFx.On(bit.gameObject); bf.pulse = 8f; bf.pulseAmp = 0.05f;
                    }
                    Sparkle(bit, 16f, H(0xffb03a), 0.18f, 0.06f, H(0xff5a1a));
                    break;
                case "drill_galaxy":
                    for (int i = 0; i < 12; i++)
                    {
                        float ag = i * 137.5f, y = 0.12f + (i * 0.37f % 1f) * 0.2f;
                        Sp(root, Quaternion.Euler(0, ag, 0) * new Vector3(0, y, 0.15f), Vector3.one * (i % 3 == 0 ? 0.028f : 0.016f), Color.white, Color.white, 0f);
                    }
                    MeshObj(Star(5, 0.05f, 0.022f, 0.02f), root, new Vector3(0, 0.22f, 0.152f), Vector3.zero, Vector3.one, H(0xfff38a), 0f, H(0xfff38a));
                    {
                        var tilt = Node(root, "tilt", new Vector3(0, 0.22f, 0), new Vector3(18, 0, -12));
                        MeshObj(Torus(0.26f, 0.005f), tilt, Vector3.zero, Vector3.zero, Vector3.one, H(0xd8c8ff), 0f, H(0x6a5aa0));
                        var orb = Node(tilt, "orbit", Vector3.zero);
                        CosFx.On(orb).spin = new Vector3(0, 120f, 0);
                        Sp(orb, new Vector3(0.26f, 0, 0), Vector3.one * 0.06f, H(0xff8a5a), H(0x502010), 0.005f);
                        var sat = Sp(orb, new Vector3(-0.26f, 0, 0), Vector3.one * 0.05f, H(0x5ab0ff), H(0x103050), 0.005f);
                        MeshObj(Torus(0.06f, 0.008f), sat.transform, Vector3.zero, new Vector3(25, 0, 0), Vector3.one * 20f, H(0xffe8a0), 0f, H(0x605020));
                    }
                    Sparkle(root, 14f, Color.white, 0.3f, 0.05f, H(0xfff38a));
                    Sparkle(bit, 8f, H(0xfff38a), 0.18f, 0.05f);
                    break;
            }
        }

        // ================= 미사일 (업적) : 앞 = +Y =================
        static void MissileX(string id, Transform t, Color a, Color b)
        {
            if (CosRef2.Missile(id, t, a, b)) return; // 2차 추가 8종
            switch (id)
            {
                case "trail_toy":
                    {
                        Cy(t, Vector3.zero, new Vector3(1f, 1f, 1f), a, null, 0.04f);
                        MeshObj(Torus(0.505f, 0.07f), t, new Vector3(0, 0.55f, 0), Vector3.zero, Vector3.one, Color.white, 0f);
                        MeshObj(Torus(0.505f, 0.07f), t, new Vector3(0, -0.55f, 0), Vector3.zero, Vector3.one, Color.white, 0f);
                        MeshObj(Cone(0.5f, 0f, 0.95f, 20), t, new Vector3(0, 1f, 0), Vector3.zero, Vector3.one, b);
                        Sp(t, new Vector3(0, 1.85f, 0), Vector3.one * 0.18f, H(0xffd23c), null, 0.02f);
                        Sp(t, new Vector3(0, 0.15f, 0.42f), new Vector3(0.6f, 0.6f, 0.2f), H(0xbff4ff), H(0x204050), 0f);
                        MeshObj(Torus(0.3f, 0.06f), t, new Vector3(0, 0.15f, 0.48f), new Vector3(90, 0, 0), Vector3.one, H(0xb8bccb), 0.01f);
                        MEyes(t, new Vector3(0, 0.2f, 0.55f), 0.55f);
                        for (int i = 0; i < 6; i++) { float ag = i * 60f; Sp(t, Quaternion.Euler(0, ag + 30f, 0) * new Vector3(0, -0.35f, 0.5f), Vector3.one * 0.07f, H(0xb8bccb), null, 0f); }
                        for (int i = 0; i < 3; i++) Cu(t, Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, -0.8f, 0.62f), new Vector3(0.08f, 0.7f, 0.5f), H(0xffd23c), null, 0.02f).transform.localRotation = Quaternion.Euler(0, i * 120f, 0);
                        var key = Node(t, "key", new Vector3(0, 0, -0.55f));
                        CosFx.On(key).spin = new Vector3(0, 0, 360f);
                        Rot(Cy(key, new Vector3(0, 0, -0.1f), new Vector3(0.1f, 0.12f, 0.1f), H(0xb8bccb)), 90, 0, 0);
                        for (int s = -1; s <= 1; s += 2) MeshObj(Torus(0.16f, 0.05f), key, new Vector3(s * 0.18f, 0, -0.24f), new Vector3(90, 0, 0), Vector3.one, H(0xd8dce8));
                        var fl = MeshObj(Cone(0.35f, 0f, 0.7f, 14), t, new Vector3(0, -1f, 0), new Vector3(180, 0, 0), Vector3.one, H(0xffe45c), 0f, H(0xffa020));
                        var ff = CosFx.On(fl); ff.pulse = 25f; ff.pulseAmp = 0.15f;
                        break;
                    }
                case "trail_banana":
                    {
                        var bn = Node(t, "banana", Vector3.zero);
                        for (int i = 0; i <= 10; i++)
                        {
                            float k = i / 10f, th = Mathf.Lerp(-0.95f, 0.95f, k);
                            Vector3 p = new Vector3(1.7f - 1.7f * Mathf.Cos(th) - 0.5f, 1.7f * Mathf.Sin(th), 0);
                            float r = 0.18f + 0.55f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.08f, 0.92f, k));
                            bool tip = i == 0 || i == 10;
                            Sp(bn, p, Vector3.one * r * (tip ? 0.6f : 1f) * 1.25f, tip ? b : a, null, 0.04f);
                        }
                        Rot(Cy(bn, new Vector3(0.36f, 1.49f, 0), new Vector3(0.14f, 0.18f, 0.14f), H(0x8a6a2a)), 0, 0, -50); // 꼭지: 위 끝에 붙임
                        for (int i = 0; i < 3; i++) Sp(bn, new Vector3(0.05f + i * 0.06f, -0.6f + i * 0.55f, 0.32f), new Vector3(0.12f, 0.05f, 0.04f), H(0xc8a030), null, 0f);
                        MEyes(bn, new Vector3(-0.05f, 0.25f, 0.42f), 0.75f);
                        Sp(bn, new Vector3(-0.05f, 0.02f, 0.47f), new Vector3(0.14f, 0.08f, 0.04f), H(0x6e1a22), null, 0f);
                        break;
                    }
                case "trail_clover":
                    {
                        var cl = Node(t, "clover", Vector3.zero);
                        for (int i = 0; i < 4; i++)
                        {
                            float ph = i * 90f + 45f;
                            Vector3 d = Quaternion.Euler(0, 0, ph) * Vector3.right;
                            MeshObj(Heart(1.05f, 0.22f), cl, d * 0.68f, new Vector3(0, 0, ph - 90f + 180f), Vector3.one, a, 0.03f);
                            MeshObj(Heart(0.5f, 0.24f), cl, d * 0.74f + new Vector3(0, 0, 0.03f), new Vector3(0, 0, ph - 90f + 180f), Vector3.one, Color.Lerp(a, Color.white, 0.45f), 0f);
                            Cu(cl, d * 0.42f + new Vector3(0, 0, 0.12f), new Vector3(0.5f, 0.04f, 0.02f), H(0x3fb04a), null, 0f).transform.localRotation = Quaternion.Euler(0, 0, ph);
                        }
                        Sp(cl, Vector3.zero, Vector3.one * 0.42f, H(0x3fb04a), null, 0.02f);
                        MEyes(cl, new Vector3(0, 0.02f, 0.2f), 0.5f);
                        Rot(Cy(cl, new Vector3(0.15f, -1.2f, 0), new Vector3(0.12f, 0.6f, 0.12f), H(0x3f9a45)), 0, 0, 12);
                        var st = MeshObj(Star(4, 0.3f, 0.08f, 0.05f), cl, new Vector3(0.55f, 0.7f, 0.2f), Vector3.zero, Vector3.one, b, 0f, b);
                        var sf = CosFx.On(st); sf.pulse = 6f; sf.pulseAmp = 0.3f;
                        break;
                    }
                case "trail_ufo":
                    {
                        var u = Node(t, "ufo", Vector3.zero, new Vector3(55, 0, 0));
                        Sp(u, Vector3.zero, new Vector3(2.3f, 0.5f, 2.3f), a, null, 0.04f);
                        MeshObj(Torus(1.12f, 0.1f), u, Vector3.zero, Vector3.zero, Vector3.one, H(0x5a6080), 0.02f);
                        var lights = Node(u, "lights", Vector3.zero);
                        CosFx.On(lights).spin = new Vector3(0, 260f, 0);
                        for (int i = 0; i < 10; i++)
                        {
                            float ag = i / 10f * Mathf.PI * 2f;
                            Color lc = i % 2 == 0 ? b : H(0xffe45c);
                            Sp(lights, new Vector3(Mathf.Cos(ag) * 1.0f, -0.05f, Mathf.Sin(ag) * 1.0f), Vector3.one * 0.18f, lc, lc, 0f);
                        }
                        Sp(u, new Vector3(0, 0.25f, 0), new Vector3(1.05f, 0.95f, 1.05f), H(0xbff4ff), H(0x203848), 0.02f);
                        Sp(u, new Vector3(0, 0.32f, 0), Vector3.one * 0.55f, H(0x7dff8a), H(0x103010), 0.02f);
                        MEyes(u, new Vector3(0, 0.38f, 0.25f), 0.5f);
                        Cy(u, new Vector3(0, 0.82f, 0), new Vector3(0.04f, 0.12f, 0.04f), H(0x5a6080), null, 0f);
                        var bl = Sp(u, new Vector3(0, 0.98f, 0), Vector3.one * 0.12f, H(0xff4d6d), H(0xff4d6d), 0f);
                        var bf = CosFx.On(bl); bf.pulse = 10f; bf.pulseAmp = 0.4f;
                        Sp(u, new Vector3(0, -0.25f, 0), new Vector3(0.85f, 0.15f, 0.85f), b, b * 0.8f, 0f);
                        break;
                    }
                case "trail_storm":
                    {
                        Color dk = Color.Lerp(a, H(0x6a6a88), 0.5f);
                        Sp(t, new Vector3(0, 0.1f, 0), new Vector3(1.6f, 1.4f, 1.4f), a, null, 0.04f);
                        Sp(t, new Vector3(0.75f, -0.1f, 0), Vector3.one * 1.05f, a, null, 0.04f);
                        Sp(t, new Vector3(-0.75f, -0.05f, 0), Vector3.one * 1.1f, a, null, 0.04f);
                        Sp(t, new Vector3(0.3f, 0.75f, -0.1f), Vector3.one * 0.9f, a, null, 0.04f);
                        Sp(t, new Vector3(-0.35f, 0.65f, 0), Vector3.one * 0.8f, a, null, 0.04f);
                        Sp(t, new Vector3(0, -0.45f, -0.2f), new Vector3(1.8f, 0.6f, 1.0f), dk, null, 0.03f);
                        MEyes(t, new Vector3(0, 0.15f, 0.68f), 0.9f);
                        for (int s = -1; s <= 1; s += 2) Rot(Cu(t, new Vector3(s * 0.2f, 0.42f, 0.7f), new Vector3(0.26f, 0.06f, 0.04f), H(0x3a3448), null, 0f), 0, 0, s * -22f);
                        Sp(t, new Vector3(0, -0.12f, 0.72f), new Vector3(0.24f, 0.08f, 0.04f), H(0x3a1a22), null, 0f);
                        for (int i = 0; i < 3; i++)
                        {
                            var bo = MeshObj(Bolt(1.1f - i * 0.2f, 0.18f), t, new Vector3(-0.6f + i * 0.6f, 0.9f + (i % 2) * 0.25f, 0.2f), new Vector3(0, 0, 180f + (i - 1) * 20f), Vector3.one, b, 0.02f, b * 0.9f);
                            var bf = CosFx.On(bo); bf.pulse = 20f + i * 7f; bf.pulseAmp = 0.18f;
                        }
                        break;
                    }
                case "trail_dice":
                    {
                        DieBody(t, 1.5f, a, H(0x1a1626), b);
                        var orb = Node(t, "orbit", Vector3.zero);
                        CosFx.On(orb).spin = new Vector3(0, 320f, 0);
                        var d2 = Node(orb, "d2", new Vector3(1.45f, 0.2f, 0), new Vector3(30, 20, 10));
                        CosFx.On(d2).spin = new Vector3(200f, 0, 150f);
                        DieBody(d2, 0.65f, b, Color.white, Color.white);
                        break;
                    }
                case "trail_shark":
                    {
                        Sp(t, Vector3.zero, new Vector3(1.25f, 2.7f, 1.15f), a, null, 0.04f);
                        Sp(t, new Vector3(0, 0.1f, 0.24f), new Vector3(0.95f, 2.3f, 0.75f), b, null, 0.02f);
                        Rot(MeshObj(Cone(0.5f, 0f, 0.95f, 4), t, new Vector3(0, 0.1f, -0.45f), Vector3.zero, new Vector3(0.3f, 1f, 1f), a).gameObject, -115, 0, 0);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Rot(MeshObj(Cone(0.36f, 0f, 0.75f, 4), t, new Vector3(s * 0.5f, 0.15f, 0.12f), Vector3.zero, new Vector3(1f, 1f, 0.3f), a).gameObject, 0, 0, -s * 115f);
                            for (int g = 0; g < 3; g++) Cu(t, new Vector3(s * 0.6f, 0.65f - g * 0.15f, 0.05f), new Vector3(0.03f, 0.05f, 0.25f), Color.Lerp(a, Color.black, 0.3f), null, 0f);
                        }
                        var tail = Node(t, "tail", new Vector3(0, -1.2f, 0));
                        var tf = CosFx.On(tail); tf.swing = 18f; tf.swingAxis = Vector3.right; tf.swingSpd = 9f;
                        Rot(MeshObj(Cone(0.32f, 0f, 0.95f, 4), tail, Vector3.zero, Vector3.zero, new Vector3(0.3f, 1f, 1f), a).gameObject, 155, 0, 0);
                        Rot(MeshObj(Cone(0.32f, 0f, 0.8f, 4), tail, Vector3.zero, Vector3.zero, new Vector3(0.3f, 1f, 1f), a).gameObject, -155, 0, 0);
                        MEyes(t, new Vector3(0, 0.82f, 0.5f), 0.7f);
                        Sp(t, new Vector3(0, 0.98f, 0.5f), new Vector3(0.5f, 0.14f, 0.12f), H(0x8a1a2a), null, 0f).transform.localPosition = new Vector3(0, 0.45f, 0.55f);
                        for (int i = 0; i < 5; i++) MeshObj(Cone(0.045f, 0f, 0.1f, 4), t, new Vector3(-0.16f + i * 0.08f, 0.49f, 0.6f), new Vector3(180, 0, 0), Vector3.one, Color.white, 0f);
                        break;
                    }
                case "trail_cat":
                    {
                        Sp(t, new Vector3(0, -0.45f, 0), new Vector3(1.4f, 1.45f, 1.3f), a, null, 0.04f);
                        Sp(t, new Vector3(0, 0.6f, 0), new Vector3(1.35f, 1.15f, 1.2f), a, null, 0.04f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var ear = MeshObj(Cone(0.24f, 0f, 0.4f, 4), t, new Vector3(s * 0.38f, 1.02f, 0), new Vector3(0, 45, s * -20f), Vector3.one, a);
                            MeshObj(Cone(0.14f, 0f, 0.26f, 4), ear.transform, new Vector3(0, 0.03f, 0.06f), Vector3.zero, Vector3.one, H(0xff9ac0), 0f);
                            for (int w = 0; w < 2; w++) Rot(Cu(t, new Vector3(s * 0.5f, 0.42f - w * 0.08f, 0.5f), new Vector3(0.35f, 0.015f, 0.015f), H(0x3a2a2a), null, 0f), 0, 0, s * (w == 0 ? 8f : -8f));
                        }
                        Sp(t, new Vector3(-0.32f, 0.92f, 0.25f), new Vector3(0.38f, 0.3f, 0.3f), H(0xff9a3a), null, 0f);
                        Sp(t, new Vector3(0.36f, 0.85f, 0.1f), new Vector3(0.32f, 0.28f, 0.3f), H(0x3a2a2a), null, 0f);
                        MEyes(t, new Vector3(0, 0.62f, 0.56f), 0.7f);
                        Sp(t, new Vector3(0, 0.46f, 0.6f), new Vector3(0.1f, 0.07f, 0.05f), H(0xff7a9a), null, 0f);
                        MeshObj(Torus(0.52f, 0.08f), t, new Vector3(0, 0.08f, 0), new Vector3(-10, 0, 0), Vector3.one, b, 0.02f);
                        Sp(t, new Vector3(0, -0.02f, 0.58f), Vector3.one * 0.26f, H(0xffc93c), H(0x604010), 0.02f);
                        var paw = Node(t, "paw", new Vector3(0.55f, 0.15f, 0.2f));
                        var pf = CosFx.On(paw); pf.swing = 25f; pf.swingAxis = Vector3.right; pf.swingSpd = 7f;
                        Sp(paw, new Vector3(0, 0.35f, 0), new Vector3(0.36f, 0.6f, 0.36f), a, null, 0.03f);
                        Sp(paw, new Vector3(0, 0.6f, 0.12f), new Vector3(0.16f, 0.12f, 0.06f), H(0xff9ac0), null, 0f);
                        var coin = Rot(Cy(t, new Vector3(-0.1f, -0.45f, 0.7f), new Vector3(0.8f, 0.04f, 0.8f), H(0xffc93c), H(0x604010), 0.02f), 90, 0, 0);
                        MeshObj(Star(5, 0.2f, 0.09f, 0.04f), t, new Vector3(-0.1f, -0.45f, 0.75f), Vector3.zero, Vector3.one, H(0xfff2a0), 0f, H(0x605010));
                        break;
                    }
                case "trail_dragon":
                    {
                        Sp(t, new Vector3(0, -0.1f, 0), new Vector3(1.2f, 1.75f, 1.2f), a, null, 0.04f);
                        Sp(t, new Vector3(0, -0.12f, 0.33f), new Vector3(0.85f, 1.4f, 0.6f), H(0xfff0a0), null, 0.02f);
                        for (int i = 0; i < 4; i++) Cu(t, new Vector3(0, -0.55f + i * 0.28f, 0.62f), new Vector3(0.5f, 0.03f, 0.03f), H(0xe8c870), null, 0f);
                        Sp(t, new Vector3(0, 1.0f, 0.05f), new Vector3(1.15f, 1.0f, 1.05f), a, null, 0.04f);
                        Sp(t, new Vector3(0, 0.88f, 0.5f), new Vector3(0.72f, 0.5f, 0.6f), Color.Lerp(a, Color.white, 0.25f), null, 0.03f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(t, new Vector3(s * 0.13f, 0.95f, 0.8f), new Vector3(0.07f, 0.05f, 0.03f), H(0x1a3a22), null, 0f);
                            MeshObj(Cone(0.12f, 0f, 0.45f, 10), t, new Vector3(s * 0.3f, 1.4f, -0.15f), new Vector3(-35, 0, s * -22f), Vector3.one, H(0xfff2d8));
                            var w = Node(t, "wing", new Vector3(s * 0.5f, 0.15f, -0.35f), new Vector3(0, s * 20f, 0));
                            var wf = CosFx.On(w); wf.swing = 28f; wf.swingAxis = Vector3.up; wf.swingSpd = 10f; wf.phase = s > 0 ? 0f : Mathf.PI / 10f;
                            Rot(Sp(w, new Vector3(s * 0.55f, 0.1f, 0), new Vector3(1.1f, 0.85f, 0.1f), Color.Lerp(a, H(0x2a8a5a), 0.4f), null, 0.03f), 0, 0, s * -20f);
                            Rot(Cy(w, new Vector3(s * 0.55f, 0.45f, 0), new Vector3(0.08f, 0.55f, 0.08f), a), 0, 0, s * -70f);
                        }
                        MEyes(t, new Vector3(0, 1.22f, 0.48f), 0.65f);
                        for (int i = 0; i < 4; i++) Rot(MeshObj(Cone(0.12f, 0f, 0.28f, 4), t, new Vector3(0, 0.55f - i * 0.35f, -0.55f), Vector3.zero, new Vector3(0.4f, 1, 1), b).gameObject, -100, 0, 0);
                        var tail = Node(t, "tail", new Vector3(0, -0.8f, -0.1f));
                        var tf = CosFx.On(tail); tf.swing = 20f; tf.swingAxis = Vector3.forward; tf.swingSpd = 6f;
                        MeshObj(Cone(0.38f, 0.05f, 1.0f, 12), tail, Vector3.zero, new Vector3(180, 0, 0), Vector3.one, a);
                        MeshObj(Cone(0.2f, 0f, 0.35f, 4), tail, new Vector3(0, -1.0f, 0), new Vector3(180, 0, 0), new Vector3(1, 1, 0.3f), b);
                        var fire = MeshObj(Cone(0.12f, 0.45f, 0.9f, 14), t, new Vector3(0, 0.9f, 0.8f), new Vector3(90, 0, 0), Vector3.one, H(0xffb03a), 0f, H(0xff6a1a));
                        var ff = CosFx.On(fire); ff.pulse = 22f; ff.pulseAmp = 0.15f;
                        break;
                    }
                case "trail_blackhole":
                    {
                        Sp(t, Vector3.zero, Vector3.one * 1.4f, H(0x0a0612), null, 0.03f);
                        var pr = MeshObj(Torus(0.72f, 0.06f), t, Vector3.zero, new Vector3(90, 0, 0), Vector3.one, Color.white, 0f, H(0xffe0ff));
                        var pf = CosFx.On(pr); pf.pulse = 6f; pf.pulseAmp = 0.06f;
                        var tilt = Node(t, "tilt", Vector3.zero, new Vector3(22, 0, 28));
                        var disk = Node(tilt, "disk", Vector3.zero);
                        CosFx.On(disk).spin = new Vector3(0, 420f, 0);
                        MeshObj(Torus(1.25f, 0.3f), disk, Vector3.zero, Vector3.zero, new Vector3(1f, 0.3f, 1f), H(0xffa040), 0f, H(0xff7a20));
                        MeshObj(Torus(1.75f, 0.14f), disk, Vector3.zero, Vector3.zero, new Vector3(1f, 0.4f, 1f), b, 0f, b * 0.9f);
                        MeshObj(Torus(2.15f, 0.05f), disk, Vector3.zero, Vector3.zero, Vector3.one, H(0x6a4ad6), 0f, H(0x6a4ad6));
                        for (int i = 0; i < 6; i++)
                        {
                            float ag = i / 6f * Mathf.PI * 2f;
                            Sp(disk, new Vector3(Mathf.Cos(ag) * 2.4f, 0, Mathf.Sin(ag) * 2.4f), Vector3.one * (0.18f + (i % 3) * 0.08f), H(0x6a6070), null, 0.02f);
                        }
                        break;
                    }
                case "trail_angel":
                    {
                        Sp(t, Vector3.zero, Vector3.one * 1.35f, a, null, 0.04f);
                        Sp(t, new Vector3(0, -0.55f, 0), new Vector3(1.1f, 0.6f, 1.1f), a, null, 0.03f);
                        MEyes(t, new Vector3(0, 0.08f, 0.62f), 0.8f);
                        Sp(t, new Vector3(0, -0.15f, 0.65f), new Vector3(0.16f, 0.1f, 0.04f), H(0x6e1a22), null, 0f);
                        var halo = MeshObj(Torus(0.5f, 0.09f), t, new Vector3(0, 1.05f, 0), new Vector3(10, 0, 0), Vector3.one, b, 0f, b);
                        var hf = CosFx.On(halo); hf.pulse = 4f; hf.pulseAmp = 0.08f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var w = Node(t, "wing", new Vector3(s * 0.55f, 0.15f, -0.3f));
                            var wf = CosFx.On(w); wf.swing = 22f; wf.swingAxis = Vector3.up; wf.swingSpd = 8f; wf.phase = s > 0 ? 0f : Mathf.PI / 8f;
                            for (int j = 0; j < 4; j++)
                                Rot(Toon.Prim(PrimitiveType.Capsule, w, new Vector3(s * (0.35f + j * 0.22f), 0.2f - j * 0.12f, 0), new Vector3(0.28f, 0.5f - j * 0.04f, 0.14f), Color.white, 0.03f, H(0x302820)), 0, 0, -s * (35f + j * 18f));
                        }
                        Sp(t, Vector3.zero, Vector3.one * 2.0f, H(0xfff6c0), H(0xfff6c0) * 0.3f, 0f).name = "glow";
                        break;
                    }
                case "trail_lava":
                    {
                        Sp(t, Vector3.zero, Vector3.one * 1.7f, a, null, 0.04f);
                        Vector3[] lumps = { new Vector3(0.55f, 0.4f, 0.3f), new Vector3(-0.55f, -0.3f, 0.4f), new Vector3(0.3f, -0.55f, -0.5f), new Vector3(-0.4f, 0.5f, -0.45f), new Vector3(0, 0.75f, 0.2f) };
                        for (int i = 0; i < lumps.Length; i++) Sp(t, lumps[i], Vector3.one * (0.8f + (i % 2) * 0.2f), Color.Lerp(a, H(0x5a3a32), (i % 3) * 0.3f), null, 0.03f);
                        for (int i = 0; i < 14; i++)
                        {
                            float y = 1f - (i + 0.5f) / 14f * 2f, r = Mathf.Sqrt(1f - y * y), ag = i * 2.4f;
                            Vector3 d = new Vector3(Mathf.Cos(ag) * r, y, Mathf.Sin(ag) * r);
                            var cr = Sp(t, d * 0.86f, new Vector3(0.38f, 0.1f, 0.18f), b, b * 0.95f, 0f);
                            cr.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0, ag * 40f, 0);
                        }
                        var core = MeshObj(Cone(0.55f, 0f, 1.0f, 16), t, new Vector3(0, -0.75f, 0), new Vector3(180, 0, 0), Vector3.one, H(0xff8a1a), 0f, H(0xff4a1a));
                        var cf = CosFx.On(core); cf.pulse = 18f; cf.pulseAmp = 0.12f;
                        MEyes(t, new Vector3(0, 0.15f, 0.82f), 0.75f);
                        for (int s = -1; s <= 1; s += 2) Rot(Cu(t, new Vector3(s * 0.18f, 0.38f, 0.84f), new Vector3(0.24f, 0.05f, 0.04f), H(0x1a0a0a), null, 0f), 0, 0, s * -20f);
                        break;
                    }
                case "trail_phoenix":
                    {
                        Sp(t, Vector3.zero, new Vector3(0.95f, 1.45f, 0.95f), a, a * 0.4f, 0.04f);
                        Sp(t, new Vector3(0, 0.05f, 0.25f), new Vector3(0.65f, 1.1f, 0.5f), b, b * 0.5f, 0.02f);
                        Sp(t, new Vector3(0, 0.95f, 0.1f), Vector3.one * 0.78f, H(0xff8a3a), H(0x803010), 0.03f);
                        Rot(MeshObj(Cone(0.12f, 0f, 0.32f, 10), t, new Vector3(0, 0.88f, 0.45f), Vector3.zero, Vector3.one, H(0xffc93c)).gameObject, 80, 0, 0);
                        MEyes(t, new Vector3(0, 1.05f, 0.38f), 0.55f);
                        for (int i = 0; i < 3; i++) MeshObj(Cone(0.08f, 0f, 0.5f - i * 0.08f, 8), t, new Vector3((i - 1) * 0.12f, 1.25f, -0.05f), new Vector3(-40, 0, (i - 1) * -20f), Vector3.one, b, 0f, b * 0.9f);
                        Color[] fc = { H(0xff3a2a), H(0xff6a1a), H(0xffa030), H(0xffd040), H(0xfff080) };
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var w = Node(t, "wing", new Vector3(s * 0.35f, 0.25f, -0.1f));
                            var wf = CosFx.On(w); wf.swing = 30f; wf.swingAxis = Vector3.up; wf.swingSpd = 9f; wf.phase = s > 0 ? 0f : Mathf.PI / 9f;
                            for (int j = 0; j < 5; j++) MeshObj(Cone(0.16f, 0f, 1.4f - j * 0.1f, 8), w, Vector3.zero, new Vector3(0, 0, -s * (35f + j * 17f)), new Vector3(1f, 1f, 0.4f), fc[j], 0.02f, fc[j] * 0.8f);
                        }
                        for (int j = 0; j < 5; j++) MeshObj(Cone(0.14f, 0f, 1.9f - Mathf.Abs(j - 2) * 0.25f, 8), t, new Vector3(0, -0.55f, -0.1f), new Vector3(0, 0, 180f + (j - 2) * 13f), new Vector3(1f, 1f, 0.4f), fc[4 - j], 0.02f, fc[4 - j] * 0.8f);
                        Sparkle(t, 30f, H(0xffb03a), 1.2f, 0.25f, H(0xffe45c));
                        break;
                    }
                case "trail_slot":
                    {
                        Color gold = H(0xffc93c);
                        Cu(t, new Vector3(0, -0.1f, 0), new Vector3(1.5f, 1.7f, 1.0f), a, null, 0.04f);
                        Rot(Cy(t, new Vector3(0, 0.75f, 0), new Vector3(1.5f, 0.5f, 1.2f), a, null, 0.04f), 90, 0, 0);
                        Cu(t, new Vector3(0, 0.25f, 0.5f), new Vector3(1.3f, 0.66f, 0.04f), gold, gold * 0.3f, 0f);
                        Cu(t, new Vector3(0, 0.25f, 0.51f), new Vector3(1.16f, 0.52f, 0.04f), H(0x1a1626), null, 0f);
                        for (int i = 0; i < 3; i++)
                        {
                            var reel = Node(t, "reel", new Vector3(-0.38f + i * 0.38f, 0.25f, 0.36f), new Vector3(0, 0, 90));
                            CosFx.On(reel).spin = new Vector3(0, 700f + i * 230f, 0);
                            Cy(reel, Vector3.zero, new Vector3(0.36f, 0.16f, 0.36f), Color.white, null, 0f);
                            for (int k = 0; k < 5; k++)
                            {
                                float ag = k * 72f;
                                Rot(Cu(reel, Quaternion.Euler(0, ag, 0) * new Vector3(0, 0, 0.18f), new Vector3(0.18f, 0.24f, 0.02f), k % 2 == 0 ? H(0xe8304a) : (k == 1 ? gold : H(0x5ab0ff)), null, 0f), 0, ag, 0);
                            }
                        }
                        for (int i = 0; i < 7; i++)
                        {
                            float ag = Mathf.PI * (i / 6f);
                            var bulb = Sp(t, new Vector3(Mathf.Cos(ag) * 0.72f, 0.75f + Mathf.Sin(ag) * 0.45f, 0.45f), Vector3.one * 0.17f, H(0xfff38a), H(0xffe45c), 0f);
                            var bf = CosFx.On(bulb); bf.pulse = 14f; bf.pulseAmp = 0.35f; bf.phase = i * 0.4f;
                        }
                        MeshObj(Star(5, 0.3f, 0.13f, 0.1f), t, new Vector3(0, 0.9f, 0.5f), Vector3.zero, Vector3.one, gold, 0.02f, gold * 0.7f);
                        Cy(t, new Vector3(0.88f, 0.25f, 0), new Vector3(0.1f, 0.45f, 0.1f), H(0xb8bccb), null, 0.02f);
                        Sp(t, new Vector3(0.88f, 0.75f, 0), Vector3.one * 0.32f, H(0xe8304a), null, 0.02f);
                        Cu(t, new Vector3(0, -0.75f, 0.52f), new Vector3(1.1f, 0.2f, 0.25f), gold, gold * 0.3f, 0.02f);
                        for (int i = 0; i < 5; i++) Rot(Cy(t, new Vector3(-0.4f + i * 0.2f, -0.62f, 0.55f), new Vector3(0.22f, 0.02f, 0.22f), gold, gold * 0.4f, 0f), 60, i * 30f, 0);
                        Sparkle(t, 30f, gold, 1.3f, 0.22f, Color.white);
                        break;
                    }
                case "trail_planet":
                    {
                        Sp(t, Vector3.zero, Vector3.one * 2.0f, a, a * 0.15f, 0.04f);
                        Vector3[] land = { new Vector3(0.5f, 0.5f, 0.6f), new Vector3(-0.7f, 0.1f, 0.6f), new Vector3(0.2f, -0.6f, 0.7f), new Vector3(-0.3f, 0.7f, -0.6f), new Vector3(0.8f, -0.2f, -0.5f), new Vector3(-0.6f, -0.6f, -0.4f) };
                        foreach (var l in land) { var d = l.normalized; var g = Sp(t, d * 0.92f, new Vector3(0.7f, 0.2f, 0.55f), H(0x6ee36a), null, 0f); g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d); }
                        for (int i = 0; i < 4; i++) { var d = new Vector3(Mathf.Cos(i * 1.7f), Mathf.Sin(i * 2.3f), Mathf.Sin(i * 1.7f + 1f)).normalized; Sp(t, d * 1.0f, new Vector3(0.45f, 0.12f, 0.3f), Color.white, Color.white * 0.2f, 0f).transform.localRotation = Quaternion.FromToRotation(Vector3.up, d); }
                        MEyes(t, new Vector3(0, 0.12f, 0.98f), 0.85f);
                        var tilt = Node(t, "tilt", Vector3.zero, new Vector3(25, 0, 18));
                        var ring = Node(tilt, "ring", Vector3.zero);
                        CosFx.On(ring).spin = new Vector3(0, 80f, 0);
                        MeshObj(Torus(1.55f, 0.18f), ring, Vector3.zero, Vector3.zero, new Vector3(1f, 0.22f, 1f), b, 0f, b * 0.5f);
                        MeshObj(Torus(1.95f, 0.1f), ring, Vector3.zero, Vector3.zero, new Vector3(1f, 0.22f, 1f), Color.Lerp(b, H(0xff8a5a), 0.4f), 0f, b * 0.4f);
                        var orb = Node(t, "orbit", Vector3.zero, new Vector3(-30, 0, 0));
                        var oo = Node(orb, "spin", Vector3.zero);
                        CosFx.On(oo).spin = new Vector3(0, -150f, 0);
                        var moon = Sp(oo, new Vector3(2.5f, 0, 0), Vector3.one * 0.5f, H(0xc8c4d8), H(0x302c40), 0.02f);
                        for (int i = 0; i < 3; i++) Sp(moon.transform, new Vector3(Mathf.Cos(i * 2f) * 0.3f, Mathf.Sin(i * 2f) * 0.3f, 0.38f), Vector3.one * 0.25f, H(0x9a96aa), null, 0f);
                        Sparkle(t, 30f, b, 1.6f, 0.25f, H(0x9ff4ff));
                        break;
                    }
                case "trail_whale":
                    {
                        Sp(t, Vector3.zero, new Vector3(1.6f, 2.8f, 1.45f), a, a * 0.35f, 0.04f);
                        Sp(t, new Vector3(0, 0.15f, 0.38f), new Vector3(1.15f, 2.2f, 0.8f), b, b * 0.3f, 0.02f);
                        for (int i = 0; i < 5; i++) Cu(t, new Vector3(0, -0.5f + i * 0.22f, 0.76f), new Vector3(0.6f, 0.03f, 0.03f), Color.Lerp(b, a, 0.4f), null, 0f);
                        MEyes(t, new Vector3(0, 0.95f, 0.55f), 0.7f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var fin = Node(t, "fin", new Vector3(s * 0.75f, 0.2f, 0.2f), new Vector3(0, 0, s * -40f));
                            var ff = CosFx.On(fin); ff.swing = 18f; ff.swingAxis = Vector3.up; ff.swingSpd = 4f;
                            Sp(fin, new Vector3(s * 0.25f, 0, 0), new Vector3(0.7f, 0.3f, 0.12f), a, a * 0.35f, 0.02f);
                        }
                        var tail = Node(t, "tail", new Vector3(0, -1.2f, 0));
                        var tf = CosFx.On(tail); tf.swing = 18f; tf.swingAxis = Vector3.right; tf.swingSpd = 4f;
                        MeshObj(Cone(0.45f, 0.15f, 0.6f, 14), tail, Vector3.zero, new Vector3(180, 0, 0), Vector3.one, a, 0.03f, a * 0.35f);
                        for (int s = -1; s <= 1; s += 2) Rot(Sp(tail, new Vector3(s * 0.45f, -0.7f, 0), new Vector3(0.95f, 0.32f, 0.12f), a, a * 0.35f, 0.03f), 0, 0, s * 25f);
                        for (int i = 0; i < 16; i++)
                        {
                            float y = -1f + (i * 0.61f % 1f) * 2.2f, ag = Mathf.PI * (0.55f + (i * 0.37f % 1f) * 0.9f);
                            Vector3 p = new Vector3(Mathf.Cos(ag) * 0.78f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - y * y / 2f)), y, -Mathf.Abs(Mathf.Sin(ag)) * 0.7f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - y * y / 2f)));
                            if (i % 4 == 0) MeshObj(Star(4, 0.15f, 0.05f, 0.04f), t, p, Vector3.zero, Vector3.one, Color.white, 0f, Color.white);
                            else Sp(t, p, Vector3.one * 0.07f, Color.white, Color.white, 0f);
                        }
                        var sp = Node(t, "spout", new Vector3(0, 0.9f, -0.7f));
                        var spf = CosFx.On(sp); spf.pulse = 8f; spf.pulseAmp = 0.25f;
                        for (int i = 0; i < 5; i++) Sp(sp, new Vector3(Mathf.Cos(i * 1.26f) * 0.2f, i % 2 * 0.1f, -0.25f - (i % 3) * 0.1f), Vector3.one * 0.2f, b, b, 0f);
                        Sparkle(t, 30f, b, 1.5f, 0.25f, Color.white);
                        break;
                    }
            }
        }

        // 주사위 몸통 (크기 s): 앞 1, 뒤 6, 오른쪽 3, 왼쪽 4, 위 5, 아래 2
        static void DieBody(Transform t, float s, Color body, Color pip, Color one)
        {
            Cu(t, Vector3.zero, Vector3.one * s, body, null, 0.04f);
            for (int e = 0; e < 12; e++) // 둥근 모서리 느낌
            {
                int ax = e / 4; float u = (e % 2 == 0 ? 1 : -1) * s * 0.5f, v = (e % 4 < 2 ? 1 : -1) * s * 0.5f;
                Vector3 p = ax == 0 ? new Vector3(0, u, v) : ax == 1 ? new Vector3(u, 0, v) : new Vector3(u, v, 0);
                Vector3 sc = ax == 0 ? new Vector3(s, s * 0.12f, s * 0.12f) : ax == 1 ? new Vector3(s * 0.12f, s, s * 0.12f) : new Vector3(s * 0.12f, s * 0.12f, s);
                Cu(t, p * 0.97f, sc, body, null, 0f).transform.localScale = sc;
            }
            float o = s * 0.27f, ps = s * 0.18f;
            System.Action<Vector3, Vector3, Vector3, Vector2[], Color> Face = (n, u, v, pts, c) =>
            {
                foreach (var pt in pts)
                {
                    var g = Sp(t, n * s * 0.5f + u * pt.x * o + v * pt.y * o, new Vector3(ps, ps, ps * 0.3f), c, null, 0f);
                    g.transform.localRotation = Quaternion.LookRotation(n);
                }
            };
            Face(Vector3.forward, Vector3.right, Vector3.up, new[] { Vector2.zero }, one);
            Face(Vector3.back, Vector3.right, Vector3.up, new[] { new Vector2(-1, -1), new Vector2(-1, 0), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 0), new Vector2(1, 1) }, pip);
            Face(Vector3.right, Vector3.forward, Vector3.up, new[] { new Vector2(-1, -1), Vector2.zero, new Vector2(1, 1) }, pip);
            Face(Vector3.left, Vector3.forward, Vector3.up, new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) }, pip);
            Face(Vector3.up, Vector3.right, Vector3.forward, new[] { new Vector2(-1, -1), new Vector2(-1, 1), Vector2.zero, new Vector2(1, -1), new Vector2(1, 1) }, pip);
            Face(Vector3.down, Vector3.right, Vector3.forward, new[] { new Vector2(-1, -1), new Vector2(1, 1) }, pip);
        }

        // 업적 단계 장식 (미사일): 금 = 빙글 도는 별 3개, 전설 = 별 6개 + 반대로 도는 고리 + 빛
        static void MissileTier(Transform t, int tier, Color a, Color b)
        {
            if (tier < 3) return;
            var orb = Node(t, "tier_orbit", Vector3.zero);
            CosFx.On(orb).spin = new Vector3(0, 300f, 0);
            int n = tier >= 4 ? 6 : 3;
            for (int i = 0; i < n; i++)
            {
                float ag = i / (float)n * Mathf.PI * 2f;
                Color c = i % 2 == 0 ? b : Color.white;
                var st = MeshObj(Star(4, 0.35f, 0.09f, 0.06f), orb, new Vector3(Mathf.Cos(ag) * 1.9f, (i % 2) * 0.6f - 0.3f, Mathf.Sin(ag) * 1.9f), Vector3.zero, Vector3.one, c, 0f, c);
                var sf = CosFx.On(st); sf.pulse = 8f; sf.pulseAmp = 0.3f; sf.phase = i;
            }
            if (tier >= 4)
            {
                var tilt = Node(t, "tier_tilt", Vector3.zero, new Vector3(70, 0, 0));
                var r2 = Node(tilt, "tier_ring", Vector3.zero);
                CosFx.On(r2).spin = new Vector3(0, -240f, 0);
                MeshObj(Torus(2.3f, 0.05f), r2, Vector3.zero, Vector3.zero, Vector3.one, a, 0f, a);
                for (int i = 0; i < 4; i++) { float ag = i * Mathf.PI / 2f; Sp(r2, new Vector3(Mathf.Cos(ag) * 2.3f, 0, Mathf.Sin(ag) * 2.3f), Vector3.one * 0.22f, Color.white, Color.white, 0f); }
            }
        }

        // 업적 단계 장식 (모자/얼굴/드릴): 금 이상은 은은한 반짝이가 없으면 붙여 줌
        static void TierSparkle(Transform t, CosItem it)
        {
            if (it == null || it.Tier < 3 || t.GetComponent<CosFx>() != null) return;
            Sparkle(t, it.Tier >= 4 ? 10f : 4f, it.c2, 0.4f, 0.06f, it.c1);
        }
    }
}
