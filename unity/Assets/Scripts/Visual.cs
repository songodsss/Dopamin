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

        public static Material Mat(Color c, float outline = 0.04f, Color? emission = null, bool vcol = false)
        {
            Color e = emission ?? Color.black;
            string key = ColorUtility.ToHtmlStringRGB(c) + "_" + outline.ToString("0.000") + "_" + ColorUtility.ToHtmlStringRGB(e) + (vcol ? "v" : "");
            var uts = vcol ? null : Gfx.UtsTemplate; // 설정에서 "Unity 툰 셰이더"를 켰을 때 (Extras/Gfx.cs)
            if (uts != null) key += "_uts";
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            if (uts != null) { m = Gfx.MakeUts(c, outline, e); cache[key] = m; return m; }
            m = new Material(Shader);
            m.SetColor("_Color", c);
            m.SetColor("_Emission", e);
            m.SetFloat("_Outline", outline);
            m.SetFloat("_VCol", vcol ? 1f : 0f);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e); // Standard 대체 시
            cache[key] = m;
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

        public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, float outline = 0.05f, Color? emission = null)
        {
            var g = GameObject.CreatePrimitive(t);
            var col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            float mx = Mathf.Max(0.01f, Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)));
            g.GetComponent<Renderer>().sharedMaterial = Mat(c, outline / mx, emission);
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
    public class FX
    {
        class P { public Transform t; public float life, max, size, grow; public Vector3 vel; }
        readonly List<P> list = new List<P>();
        readonly Transform parent;
        public FX(Transform parent) { this.parent = parent; }

        public void Puff(Vector3 pos, Color col, float size = 0.5f, float life = 0.8f, Vector3? vel = null, float grow = 1.5f)
        {
            if (list.Count > 600) return;
            var g = Toon.Prim(PrimitiveType.Sphere, parent, pos, Vector3.one * size, col, 0f, col * 0.6f);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            list.Add(new P { t = g.transform, life = life, max = life, size = size, grow = grow, vel = vel ?? Vector3.zero });
        }

        public void Update(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                p.life -= dt;
                if (p.life <= 0f) { Object.Destroy(p.t.gameObject); list.RemoveAt(i); continue; }
                float k = 1f - p.life / p.max;
                p.t.position += p.vel * dt;
                float s = p.size * (1f + k * p.grow) * (1f - k * k);
                p.t.localScale = Vector3.one * Mathf.Max(0.01f, s);
            }
        }
    }
}
