using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 게임식 파티클 (빛나는 불티 · 빛 번짐 · 별빛 · 연기 · 불꽃 · 눈송이 · 거품 · 충격파) ----------
    // 그림 파일 없이 코드로 파티클 텍스처를 만들고(라이선스 걱정 없음), Unity 파티클 시스템으로 그림.
    //  - 더하기 섞기(빛나는 것): 불티, 빛, 별빛, 불꽃, 링, 충격파
    //  - 반투명 섞기: 연기, 눈송이, 하트, 거품
    //  - 셰이더: Assets/Resources/DopaminFx.shader
    // 쓰는 법: Vfx("spark", 위치, 속도, 색, 크기, 수명)
    public partial class Game
    {
        class VLayer { public ParticleSystem ps; }
        readonly Dictionary<string, VLayer> vlayers = new Dictionary<string, VLayer>();
        static readonly Dictionary<string, Texture2D> vtex = new Dictionary<string, Texture2D>();
        static Shader fxShader;

        // 이름, 텍스처, 더하기?, 모양(0 빌보드 1 늘어남 2 바닥에 눕힘), 중력, 감속, 밝기, 크기 곡선(0 톡 1 줄어듦 2 커짐 3 연기)
        static readonly object[][] VDefs =
        {
            new object[] { "spark",  "dot",    true,  1,  1.6f, 1.0f, 1.8f, 1 },
            new object[] { "sparkF", "dot",    true,  1,  0f,   2.5f, 1.8f, 1 },
            new object[] { "ember",  "dot",    true,  1, -0.25f,1.2f, 2.0f, 1 },
            new object[] { "glow",   "glow",   true,  0,  0f,   0f,   1.0f, 0 },
            new object[] { "star",   "star",   true,  0,  0f,   2f,   1.6f, 0 },
            new object[] { "smoke",  "smoke",  false, 0, -0.06f,1.6f, 1.0f, 3 },
            new object[] { "flame",  "flame",  true,  0, -0.45f,1.0f, 1.6f, 1 },
            new object[] { "snow",   "snow",   false, 0,  0.06f,1.2f, 1.0f, 0 },
            new object[] { "heart",  "heart",  false, 0, -0.12f,1.0f, 1.0f, 0 },
            new object[] { "bubble", "bubble", false, 0, -0.22f,0.8f, 1.0f, 0 },
            new object[] { "shock",  "ring",   true,  2,  0f,   0f,   1.6f, 2 },
            new object[] { "ringV",  "ring",   true,  0,  0f,   0f,   1.8f, 2 },
        };

        public void Vfx(string layer, Vector3 pos, Vector3 vel, Color col, float size, float life, float rot = 0f, float angVel = 0f)
        {
            var L = VLayerOf(layer);
            if (L == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startColor = col, startSize = size, startLifetime = life,
                rotation = rot, angularVelocity = angVel, applyShapeToPosition = false
            };
            L.ps.Emit(ep, 1);
        }

        VLayer VLayerOf(string name)
        {
            VLayer L;
            if (vlayers.TryGetValue(name, out L)) return L;
            object[] def = null;
            foreach (var d in VDefs) if ((string)d[0] == name) def = d;
            if (def == null || world == null) return null;
            if (fxShader == null) fxShader = Shader.Find("Dopamin/Fx");
            if (fxShader == null) return null;
            var go = new GameObject("vfx_" + name);
            go.transform.SetParent(world, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200; main.gravityModifier = (float)def[4];
            main.startSpeed = 0f; main.startLifetime = 1f; main.startSize = 1f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            float drag = (float)def[5];
            if (drag > 0f) { var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 1000f; lim.drag = drag; lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = false; }
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            AnimationCurve c;
            switch ((int)def[7])
            {
                case 1: c = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)); break;
                case 2: c = new AnimationCurve(new Keyframe(0f, 0.15f, 0f, 3f), new Keyframe(1f, 1f, 0.3f, 0f)); break;
                case 3: c = new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.7f)); break;
                default: c = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.1f, 1.15f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)); break;
            }
            sol.size = new ParticleSystem.MinMaxCurve(1f, c);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(gr);
            var r = go.GetComponent<ParticleSystemRenderer>();
            int mode = (int)def[3];
            r.renderMode = mode == 1 ? ParticleSystemRenderMode.Stretch : mode == 2 ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            if (mode == 1) { r.velocityScale = 0.06f; r.lengthScale = 1.6f; }
            r.maxParticleSize = 3f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var m = new Material(fxShader);
            m.mainTexture = VTex((string)def[1]);
            bool add = (bool)def[2];
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", add ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Boost", (float)def[6]);
            m.renderQueue = add ? 3100 : 3000; // 빛은 연기 위에
            r.sharedMaterial = m;
            ps.Play();
            L = new VLayer { ps = ps };
            vlayers[name] = L;
            return L;
        }

        // ---------- 파티클 텍스처 (코드로 그림, 128x128 흰색 + 알파) ----------
        static Texture2D VTex(string kind)
        {
            Texture2D t;
            if (vtex.TryGetValue(kind, out t) && t != null) return t;
            const int S = 128;
            t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "fx_" + kind };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float a = Mathf.Clamp01(VAlpha(kind, u, v));
                    float w = kind == "bubble" || kind == "snow" || kind == "heart" ? 1f : Mathf.Lerp(0.85f, 1f, a); // 가운데가 더 하얗게
                    px[y * S + x] = new Color(w, w, w, a);
                }
            t.SetPixels32(px); t.Apply(true, true);
            vtex[kind] = t;
            return t;
        }

        static float VAlpha(string kind, float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            switch (kind)
            {
                case "dot": return Mathf.Exp(-r * r * 9f) + Mathf.Exp(-r * r * 60f) * 0.6f;
                case "glow": return Mathf.Exp(-r * r * 4.5f) * 0.9f * Mathf.Clamp01((1f - r) * 4f);
                case "star":
                    {
                        float core = Mathf.Exp(-r * r * 20f);
                        float rays = Mathf.Exp(-Mathf.Abs(u) * 28f) * Mathf.Exp(-Mathf.Abs(v) * 2.6f) + Mathf.Exp(-Mathf.Abs(v) * 28f) * Mathf.Exp(-Mathf.Abs(u) * 2.6f);
                        float d1 = Mathf.Abs(u - v) * 0.707f, d2 = Mathf.Abs(u + v) * 0.707f;
                        float diag = (Mathf.Exp(-d1 * 40f) + Mathf.Exp(-d2 * 40f)) * Mathf.Exp(-r * 5f) * 0.45f;
                        return (core + rays + diag + Mathf.Exp(-r * r * 6f) * 0.35f) * Mathf.Clamp01((1f - r) * 3f);
                    }
                case "smoke":
                    {
                        float n = Mathf.PerlinNoise(u * 2.6f + 11.3f, v * 2.6f + 4.1f) * 0.65f + Mathf.PerlinNoise(u * 6f + 2f, v * 6f + 7f) * 0.35f;
                        return Mathf.Clamp01(1f - r * (1.05f + (0.5f - n) * 0.9f)) * 0.85f * Mathf.SmoothStep(0.2f, 1f, n + 0.35f);
                    }
                case "flame":
                    {
                        float yy = (v + 1f) * 0.5f; // 0 아래 ~ 1 위(뾰족)
                        float wdt = Mathf.Lerp(0.62f, 0.02f, Mathf.Pow(yy, 1.3f));
                        float e = Mathf.Abs(u) / Mathf.Max(0.02f, wdt);
                        float body = Mathf.Clamp01(1f - e * e) * Mathf.Clamp01((yy - 0.02f) * 6f) * Mathf.Clamp01((1f - yy) * 3f);
                        return body * (0.75f + 0.25f * Mathf.Exp(-(u * u + (v + 0.35f) * (v + 0.35f)) * 8f));
                    }
                case "snow":
                    {
                        float a = 0f;
                        float ang = Mathf.Atan2(v, u);
                        for (int i = 0; i < 6; i++)
                        {
                            float th = i * Mathf.PI / 3f;
                            float along = u * Mathf.Cos(th) + v * Mathf.Sin(th), side = -u * Mathf.Sin(th) + v * Mathf.Cos(th);
                            if (along > 0f && along < 0.85f) a = Mathf.Max(a, Mathf.Exp(-side * side * 900f));
                            // 가지
                            for (int b = 1; b <= 2; b++)
                            {
                                float bp = 0.3f * b, bs = side, ba = along - bp;
                                float s1 = Mathf.Abs(bs - ba * 0.9f), s2 = Mathf.Abs(bs + ba * 0.9f);
                                if (ba > 0f && ba < 0.22f) a = Mathf.Max(a, Mathf.Max(Mathf.Exp(-s1 * s1 * 900f), Mathf.Exp(-s2 * s2 * 900f)));
                            }
                        }
                        return Mathf.Max(a, Mathf.Exp(-r * r * 60f)) * Mathf.Clamp01((0.95f - r) * 10f);
                    }
                case "heart":
                    {
                        float x = u * 1.25f, y = -v * 1.25f + 0.25f;
                        float f = Mathf.Pow(x * x + y * y - 1f, 3f) - x * x * y * y * y;
                        return Mathf.Clamp01(-f * 6f) * 0.95f;
                    }
                case "bubble":
                    {
                        float rim = Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.08f, 2f));
                        float fill = Mathf.Clamp01(0.86f - r) * 0.18f;
                        float hl = Mathf.Exp(-((u + 0.35f) * (u + 0.35f) + (v - 0.35f) * (v - 0.35f)) * 40f);
                        return rim * 0.9f + fill + hl;
                    }
                case "ring": return (Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.07f, 2f)) + Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.2f, 2f)) * 0.35f) * Mathf.Clamp01((1f - r) * 5f) * Mathf.Clamp01((r - 0.45f) * 4f); // 사각 테두리 안 보이게
            }
            return 0f;
        }
    }
}
