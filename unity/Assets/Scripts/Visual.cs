using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 툰 재질 / 기본 도형 / 모델 불러오기
    public static class Toon
    {
        static Shader toon, sky;
        public static Shader Shader
        {
            get
            {
                if (toon == null) toon = Resources.Load<Shader>("DopaminToon");
                if (toon == null) toon = Shader.Find("Dopamin/Toon");
                if (toon == null) toon = Shader.Find("Standard");
                return toon;
            }
        }
        public static Shader SkyShader
        {
            get
            {
                if (sky == null) sky = Resources.Load<Shader>("DopaminSky");
                if (sky == null) sky = Shader.Find("Dopamin/Sky");
                return sky;
            }
        }

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        // 빠른 캐시: 문자열을 안 만들고 찾음 (파티클·불꽃 자국처럼 게임 중에 자주 만드는 것도 쓰레기가 안 생김)
        struct MatKey : System.IEquatable<MatKey>
        {
            public Color32 c, e; public int ol; public bool v, uts;
            public bool Equals(MatKey o) { return c.r == o.c.r && c.g == o.c.g && c.b == o.c.b && e.r == o.e.r && e.g == o.e.g && e.b == o.e.b && ol == o.ol && v == o.v && uts == o.uts; }
            public override bool Equals(object o) { return o is MatKey && Equals((MatKey)o); }
            public override int GetHashCode() { unchecked { return ((((c.r * 31 + c.g) * 31 + c.b) * 31 + e.r) * 31 + e.g) * 31 + e.b + ol * 7919 + (v ? 1 : 0) * 104729 + (uts ? 1 : 0) * 1299709; } }
        }
        static readonly Dictionary<MatKey, Material> fast = new Dictionary<MatKey, Material>();

        // 외곽선 두께를 약 10% 단위로 맞춤 (눈으로는 차이 없음). 크기만 조금씩 다른 돌·소품이
        // 같은 재질을 쓰게 돼서 GPU 인스턴싱으로 한 번에 그려짐 (최적화)
        static float SnapOutline(float o)
        {
            if (o <= 0.0005f) return 0f;
            return Mathf.Exp(Mathf.Round(Mathf.Log(o) / 0.1f) * 0.1f);
        }

        public static Material Mat(Color c, float outline = 0.04f, Color? emission = null, bool vcol = false)
        {
            Color e = emission ?? Color.black;
            outline = SnapOutline(outline);
            var uts = vcol ? null : Gfx.UtsTemplate; // 설정에서 "Unity 툰 셰이더"를 켰을 때 (Extras/Gfx.cs)
            var fk = new MatKey { c = c, e = e, ol = Mathf.RoundToInt(outline * 100000f), v = vcol, uts = uts != null };
            Material m;
            if (fast.TryGetValue(fk, out m) && m != null) return m;
            string key = ColorUtility.ToHtmlStringRGB(c) + "_" + outline.ToString("0.0000") + "_" + ColorUtility.ToHtmlStringRGB(e) + (vcol ? "v" : "");
            if (uts != null) key += "_uts";
            if (cache.TryGetValue(key, out m) && m != null) { fast[fk] = m; return m; }
            if (uts != null) { m = Gfx.MakeUts(c, outline, e); if (m != null) m.enableInstancing = true; cache[key] = m; fast[fk] = m; return m; }
            m = new Material(Shader);
            m.SetColor("_Color", c);
            m.SetColor("_Emission", e);
            m.SetFloat("_Outline", outline);
            m.SetFloat("_VCol", vcol ? 1f : 0f);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e); // Standard 대체 시
            m.enableInstancing = true; // 같은 모양+같은 재질은 한 번에 그림 (최적화)
            cache[key] = m;
            fast[fk] = m;
            return m;
        }

        // glTF 재질의 색을 읽어 툰 재질로 교체
        public static void Toonify(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var src = ms[i];
                    Color c = Color.white, e = Color.black;
                    if (src != null)
                    {
                        if (src.HasProperty("baseColorFactor")) c = src.GetColor("baseColorFactor");
                        else if (src.HasProperty("_BaseColor")) c = src.GetColor("_BaseColor");
                        else if (src.HasProperty("_Color")) c = src.GetColor("_Color");
                        if (src.HasProperty("emissiveFactor")) e = src.GetColor("emissiveFactor");
                        else if (src.HasProperty("_EmissionColor")) e = src.GetColor("_EmissionColor");
                    }
                    c.a = 1f;
                    ms[i] = Mat(c, 0f, e);
                }
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        // 기본 도형 메쉬는 한 번만 꺼내서 같이 씀. CreatePrimitive 는 충돌체(Collider)까지 만들었다가
        // 바로 지우느라 물리 엔진이 매번 일을 해서, 게임 중 파티클을 만들 때마다 렉이 생겼음 (최적화)
        static readonly Dictionary<PrimitiveType, Mesh> primMesh = new Dictionary<PrimitiveType, Mesh>();
        public static Mesh PrimMesh(PrimitiveType t)
        {
            Mesh m;
            if (primMesh.TryGetValue(t, out m) && m != null) return m;
            var g = GameObject.CreatePrimitive(t);
            m = g.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(g);
            primMesh[t] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, float outline = 0.05f, Color? emission = null)
        {
            var g = new GameObject(t.ToString());
            g.AddComponent<MeshFilter>().sharedMesh = PrimMesh(t);
            var mr = g.AddComponent<MeshRenderer>();
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            float mx = Mathf.Max(0.01f, Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)));
            mr.sharedMaterial = Mat(c, outline / mx, emission);
            return g;
        }
    }

    public static class ModelLib
    {
        // Assets/Resources/Models/<name>.glb 를 불러와서 바닥에 맞춰 세움. 없으면 null
        public static GameObject Spawn(string name)
        {
            GameObject pf = null;
            try { pf = Resources.Load<GameObject>("Models/" + name); } catch { pf = null; }
            if (pf == null) return null;
            var inst = Object.Instantiate(pf);
            inst.name = name + "_model";
            var wrap = new GameObject(name);
            inst.transform.SetParent(wrap.transform, false);
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                inst.transform.localPosition = new Vector3(0f, -b.min.y, 0f);
            }
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var a in inst.GetComponentsInChildren<Animation>(true)) Object.Destroy(a);
            Toon.Toonify(inst);
            return wrap;
        }
    }

    // 캐릭터: glb 모델(있으면) + 코드 애니메이션 (통통 튀기, 찌그러짐, 기울기)
    public class CharVisual
    {
        public Transform root, body;
        public string race;
        float k;

        public CharVisual(RaceDef r, Transform parent)
        {
            race = r.id;
            k = Random.value * 3f;
            root = new GameObject("char_" + r.id).transform;
            root.SetParent(parent, false);
            body = new GameObject("body").transform;
            body.SetParent(root, false);
            var m = ModelLib.Spawn("race_" + r.id);
            if (m != null)
            {
                m.transform.SetParent(body, false);
            }
            else
            {
                // 모델이 없을 때 대체 모양
                Toon.Prim(PrimitiveType.Sphere, body, new Vector3(0, 0.75f, 0), new Vector3(1.4f, 1.3f, 1.4f), r.col);
                for (int s = -1; s <= 1; s += 2)
                {
                    Toon.Prim(PrimitiveType.Sphere, body, new Vector3(s * 0.25f, 0.95f, 0.6f), Vector3.one * 0.28f, Color.white, 0.03f);
                    Toon.Prim(PrimitiveType.Sphere, body, new Vector3(s * 0.25f, 0.95f, 0.72f), Vector3.one * 0.15f, new Color(0.08f, 0.06f, 0.12f), 0f);
                }
            }
            // 그림자 원
            var sh = Toon.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.02f, 0), new Vector3(1.4f, 0.01f, 1.4f), new Color(0.25f, 0.1f, 0.2f), 0f);
            sh.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // moving: 0~1, stunned: 기절 흔들림
        public void Animate(float t, float moving, bool stunned)
        {
            float tt = t * (1f + moving * 0.8f) + k;
            float y = 0f, sq = 1f;
            switch (race)
            {
                case "rock":
                case "fluff":
                    {
                        float sp = race == "rock" ? 0.55f : 0.9f, hh = race == "rock" ? 0.28f : 0.45f;
                        float p = Mathf.Repeat(tt * sp, 1f);
                        if (p < 0.35f) { y = Mathf.Sin(p / 0.35f * Mathf.PI) * hh; sq = 1f + y * 0.25f; }
                        else if (p < 0.47f) sq = 1f - Mathf.Sin((p - 0.35f) / 0.12f * Mathf.PI) * 0.16f;
                        break;
                    }
                case "jelly":
                    sq = 1f + Mathf.Sin(tt * 3.2f) * 0.09f; break;
                case "robot":
                case "planet":
                    y = 0.12f + Mathf.Sin(tt * 2.2f) * 0.07f; break;
                case "ghost":
                    y = 0.45f + Mathf.Sin(tt * 1.5f) * 0.15f; break;
                case "flame":
                    sq = 1f + Mathf.Sin(tt * 9f) * 0.04f + Mathf.Sin(tt * 13.7f) * 0.03f; break;
                default:
                    y = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(tt * 2.2f)), 8f) * 0.14f; break;
            }
            if (moving > 0.1f && race != "ghost" && race != "robot" && race != "planet")
                y += Mathf.Abs(Mathf.Sin(tt * 9f)) * 0.18f * moving;
            float inv = 1f / Mathf.Sqrt(sq);
            body.localPosition = new Vector3(0, y, 0);
            body.localScale = new Vector3(inv, sq, inv);
            float rz = stunned ? Mathf.Sin(t * 3f) * 18f : 0f;
            body.localRotation = Quaternion.Euler(moving * 10f, 0f, rz);
        }
    }

    // 아주 단순한 효과음 (코드로 만든 삑삑)
    public static class Sfx
    {
        static AudioSource src;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static void Init(GameObject host)
        {
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.volume = 0.5f;
        }

        // type: 0 sine, 1 square, 2 saw, 3 triangle
        static AudioClip Make(float f, float dur, int type, float slide)
        {
            string key = f + "_" + dur + "_" + type + "_" + slide;
            AudioClip c;
            if (clips.TryGetValue(key, out c)) return c;
            int rate = 44100, n = Mathf.Max(1, (int)(rate * dur));
            var data = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / n;
                double fr = f + slide * k;
                ph += fr / rate;
                float x = (float)(ph - System.Math.Floor(ph));
                float v;
                if (type == 0) v = Mathf.Sin(x * Mathf.PI * 2f);
                else if (type == 1) v = x < 0.5f ? 1f : -1f;
                else if (type == 2) v = x * 2f - 1f;
                else v = 1f - 4f * Mathf.Abs(x - 0.5f);
                data[i] = v * Mathf.Pow(1f - k, 2f) * 0.25f;
            }
            c = AudioClip.Create(key, n, 1, rate, false);
            c.SetData(data, 0);
            clips[key] = c;
            return c;
        }

        static void Play(float f, float dur, int type, float slide = 0f, float vol = 1f)
        {
            if (src == null) return;
            Opt.PlaySfx(src, Make(f, dur, type, slide), vol); // 효과음 볼륨 + 겹침 정리 (Extras/Opt.cs)
        }

        // Kenney 효과음(CC0)이 있으면 그걸로, 없거나 설정에서 끄면 코드 삑삑 (Extras/Gfx.cs)
        static bool K(string name, float vol)
        {
            var c = Gfx.Kenney(name);
            if (c == null || src == null) return false;
            Opt.PlaySfx(src, c, vol);
            return true;
        }

        public static void Tick() { Play(660, 0.03f, 1, 0, 0.4f); }
        public static void Stop() { Play(330, 0.08f, 3, 0, 1f); }
        public static void Coin() { if (K("coin", 0.7f)) return; Play(988, 0.07f, 1, 0, 0.5f); Play(1319, 0.14f, 1, 0, 0.4f); }
        public static void Win() { Play(523, 0.12f, 1); Play(784, 0.25f, 1, 300, 0.6f); }
        public static void Bad() { Play(200, 0.25f, 2, -80, 0.6f); }
        public static void Boom() { Play(90, 0.5f, 2, -60, 1f); }
        public static void Pick() { if (K("placement-a", 0.8f)) return; Play(880, 0.06f, 0, 300, 0.7f); }
        public static void Jump() { if (K("jump", 0.5f)) return; Play(520, 0.08f, 0, 300, 0.4f); }
        public static void Launch() { Play(150, 0.6f, 2, 400, 0.6f); }
    }

    // 간단한 파티클 (구가 커졌다 작아짐)
    // 다 쓴 구는 지우지 않고 꺼 뒀다가 다시 씀 (풀링). 예전엔 하나 뿜을 때마다 새로 만들고 지워서
    // 드릴·유성·미사일처럼 파티클이 많을 때 렉(가비지 컬렉션 끊김)이 생겼음
    public class FX
    {
        class P { public Transform t; public MeshRenderer r; public float life, max, size, grow; public Vector3 vel; }
        readonly List<P> list = new List<P>();
        readonly Stack<P> free = new Stack<P>();
        readonly Transform parent;
        public FX(Transform parent) { this.parent = parent; }

        public void Puff(Vector3 pos, Color col, float size = 0.5f, float life = 0.8f, Vector3? vel = null, float grow = 1.5f)
        {
            if (list.Count > 600) return;
            P p = null;
            while (free.Count > 0 && p == null) { p = free.Pop(); if (p.t == null) p = null; }
            if (p == null)
            {
                var g = Toon.Prim(PrimitiveType.Sphere, parent, pos, Vector3.one * size, col, 0f, col * 0.6f);
                var r = g.GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                p = new P { t = g.transform, r = r };
            }
            else
            {
                p.r.sharedMaterial = Toon.Mat(col, 0f, col * 0.6f);
                p.t.position = pos;
                p.t.localScale = Vector3.one * size;
                p.t.gameObject.SetActive(true);
            }
            p.life = life; p.max = life; p.size = size; p.grow = grow; p.vel = vel ?? Vector3.zero;
            list.Add(p);
        }

        public void Update(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                if (p.t == null) { list.RemoveAt(i); continue; }
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.t.gameObject.SetActive(false);
                    list[i] = list[list.Count - 1]; list.RemoveAt(list.Count - 1); // 순서 상관없음: 끝과 바꿔서 빠르게 빼기
                    if (free.Count < 300) free.Push(p); else Object.Destroy(p.t.gameObject);
                    continue;
                }
                float k = 1f - p.life / p.max;
                p.t.position += p.vel * dt;
                float s = p.size * (1f + k * p.grow) * (1f - k * k);
                p.t.localScale = Vector3.one * Mathf.Max(0.01f, s);
            }
        }
    }
}
