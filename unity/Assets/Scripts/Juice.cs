using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 효과음 (코드로 합성: 노이즈 폭발음, 사이렌, 잭팟 팡파레 등) ----------
    public static class Snd
    {
        static AudioSource src;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        const int Rate = 44100;

        public static void Init(GameObject host)
        {
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.volume = 0.6f;
        }

        static AudioClip Gen(string key, float dur, System.Func<int, float, float> f)
        {
            AudioClip c;
            if (clips.TryGetValue(key, out c)) return c;
            int n = Mathf.Max(1, (int)(Rate * dur));
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i, (float)i / Rate), -1f, 1f);
            c = AudioClip.Create(key, n, 1, Rate, false);
            c.SetData(d, 0);
            clips[key] = c;
            return c;
        }

        static void Play(AudioClip c, float vol) { Opt.PlaySfx(src, c, vol); } // 효과음 볼륨 + 겹침 정리 (Extras/Opt.cs)

        // 0 sine 1 square 2 saw 3 triangle
        static float Wave(int type, double ph)
        {
            float x = (float)(ph - System.Math.Floor(ph));
            switch (type)
            {
                case 1: return x < 0.5f ? 1f : -1f;
                case 2: return x * 2f - 1f;
                case 3: return 1f - 4f * Mathf.Abs(x - 0.5f);
                default: return Mathf.Sin(x * Mathf.PI * 2f);
            }
        }

        public static void Tone(float f, float dur, int type, float vol = 0.5f, float slide = 0f)
        {
            f = Mathf.Round(f / 25f) * 25f; // 캐시가 너무 늘지 않게 음 높이를 25Hz 단위로
            string key = "t" + Mathf.RoundToInt(f) + "_" + dur + "_" + type + "_" + slide;
            double ph = 0;
            Play(Gen(key, dur, (i, t) =>
            {
                float k = t / dur;
                ph += (f + slide * k) / Rate;
                return Wave(type, ph) * Mathf.Pow(1f - k, 1.6f) * 0.3f;
            }), vol);
        }

        // 노이즈 폭발: 저역 통과 노이즈 + 낮은 사인 쿵
        static AudioClip BoomClip(string key, float dur, float sub, float bright)
        {
            var rnd = new System.Random(key.GetHashCode());
            float lp = 0f, lp2 = 0f; double ph = 0;
            return Gen(key, dur, (i, t) =>
            {
                float k = t / dur;
                float env = Mathf.Exp(-t * (4.5f / dur)) * Mathf.Min(1f, t * 400f);
                float cut = Mathf.Lerp(bright, 0.01f, Mathf.Sqrt(k));
                float nz = (float)rnd.NextDouble() * 2f - 1f;
                lp += (nz - lp) * cut; lp2 += (lp - lp2) * cut;
                ph += Mathf.Lerp(sub, sub * 0.45f, k) / Rate;
                float crackle = rnd.NextDouble() < 0.002 * (1 - k) ? (float)(rnd.NextDouble() - 0.5) * 1.5f : 0f;
                return (lp2 * 2.2f + Mathf.Sin((float)ph * Mathf.PI * 2f) * 0.8f * Mathf.Exp(-t * 3f)) * env + crackle * env;
            });
        }

        public static void Boom(float vol = 1f) { Play(BoomClip("boom", 1.3f, 70f, 0.35f), vol); }
        public static void BigBoom(float vol = 1f) { Play(BoomClip("bigboom", 2.6f, 48f, 0.5f), vol); }
        public static void SmallBoom(float vol = 1f) { Play(BoomClip("smallboom", 0.7f, 110f, 0.25f), vol); }

        // 미사일 발사: 점점 높아지는 쉬익
        public static void Whoosh(float vol = 1f)
        {
            var rnd = new System.Random(7);
            float lp = 0f; double ph = 0;
            Play(Gen("whoosh", 1.6f, (i, t) =>
            {
                float k = t / 1.6f;
                float env = Mathf.Sin(Mathf.Min(1f, k * 1.3f) * Mathf.PI) * (1f - k * 0.3f);
                float nz = (float)rnd.NextDouble() * 2f - 1f;
                lp += (nz - lp) * Mathf.Lerp(0.04f, 0.35f, k);
                ph += (90f + k * 260f) / Rate;
                return (lp * 1.6f + Wave(2, ph) * 0.15f) * env;
            }), vol);
        }

        // 내 기지로 미사일 접근 경보
        public static void Siren(float vol = 0.7f)
        {
            double ph = 0;
            Play(Gen("siren", 0.6f, (i, t) =>
            {
                float f = t < 0.3f ? 880f : 660f;
                ph += f / Rate;
                return Wave(1, ph) * 0.18f * Mathf.Min(1f, (0.6f - t) * 20f);
            }), vol);
        }

        // 요격: 찌릿 + 펑
        public static void Zap(float vol = 1f)
        {
            var rnd = new System.Random(3);
            double ph = 0;
            Play(Gen("zap", 0.5f, (i, t) =>
            {
                float k = t / 0.5f;
                ph += Mathf.Lerp(2400f, 200f, Mathf.Sqrt(k)) / Rate;
                return (Wave(2, ph) * 0.35f + ((float)rnd.NextDouble() - 0.5f) * 0.5f * (1 - k)) * (1f - k);
            }), vol);
        }

        static AudioClip Notes(string key, float[] fs, float step, float tail, int type, float vol)
        {
            float dur = fs.Length * step + tail;
            var phs = new double[fs.Length];
            return Gen(key, dur, (i, t) =>
            {
                float s = 0f;
                for (int n = 0; n < fs.Length; n++)
                {
                    float t0 = n * step;
                    if (t < t0) break;
                    float lt = t - t0, len = (n == fs.Length - 1 ? tail + step : step * 2.2f);
                    if (lt > len) continue;
                    phs[n] += fs[n] * (1f + 0.004f * Mathf.Sin(lt * 30f)) / Rate;
                    s += (Wave(type, phs[n]) * 0.6f + Wave(0, phs[n] * 2) * 0.25f) * Mathf.Pow(1f - lt / len, 1.4f) * Mathf.Min(1f, lt * 300f);
                }
                return s * vol;
            });
        }

        // 반짝이 (높은 음 랜덤 핑)
        static AudioClip Sparkle(string key, float dur, int count)
        {
            var rnd = new System.Random(key.GetHashCode());
            var at = new float[count]; var fr = new float[count];
            for (int i = 0; i < count; i++) { at[i] = (float)rnd.NextDouble() * dur * 0.8f; fr[i] = 1800f + (float)rnd.NextDouble() * 2400f; }
            return Gen(key, dur, (i, t) =>
            {
                float s = 0f;
                for (int n = 0; n < count; n++)
                {
                    float lt = t - at[n];
                    if (lt < 0f || lt > 0.18f) continue;
                    s += Mathf.Sin(lt * fr[n] * Mathf.PI * 2f) * (1f - lt / 0.18f) * 0.12f;
                }
                return s;
            });
        }

        public static void Jackpot()
        {
            Play(Notes("jp1", new[] { 523f, 659f, 784f, 1047f, 1319f, 1568f, 2093f }, 0.075f, 0.9f, 1, 0.16f), 1f);
            Play(Notes("jp2", new[] { 262f, 330f, 392f, 523f }, 0.13f, 1.0f, 3, 0.25f), 0.8f);
            Play(Sparkle("jps", 1.8f, 30), 0.9f);
        }
        public static void Pair() { Play(Notes("pair", new[] { 784f, 1175f }, 0.08f, 0.25f, 1, 0.16f), 0.8f); }
        public static void ReelStop(int i) { Tone(220f - i * 25f, 0.09f, 3, 0.9f, -120f); Tone(1400f, 0.015f, 1, 0.15f); }
        // ---------- 슬롯 연출용 (SlotFx.cs) ----------
        public static void Lever() { Tone(175f, 0.16f, 2, 0.55f, -70f); Tone(1200f, 0.02f, 1, 0.2f); }
        public static void BigStop() { Tone(100f, 0.28f, 3, 1f, -40f); SmallBoom(0.35f); }
        public static void Reach()
        {
            Play(Notes("reach", new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.06f, 0.5f, 2, 0.11f), 0.9f);
            Play(Sparkle("reachs", 0.8f, 10), 0.6f);
        }
        public static void NearMiss() { Play(Notes("nearmiss", new[] { 392f, 370f, 349f, 311f }, 0.15f, 0.45f, 3, 0.28f), 0.85f); }
        static float Thump(float t, float at)
        {
            float lt = t - at;
            if (lt < 0f || lt > 0.18f) return 0f;
            return Mathf.Sin(lt * Mathf.PI * 2f * (66f - lt * 110f)) * Mathf.Exp(-lt * 20f) * Mathf.Min(1f, lt * 400f) * 0.9f;
        }
        public static void Heartbeat(float vol = 1f) { Play(Gen("heart", 0.45f, (i, t) => Thump(t, 0f) + Thump(t, 0.17f) * 0.7f), vol); } // 두근
        public static void Collect() { Play(Notes("collect", new[] { 988f, 1175f, 1319f, 1568f }, 0.05f, 0.15f, 1, 0.12f), 0.7f); }
        public static void Reveal(int grade)
        {
            if (grade == 0) Play(Notes("rv0", new[] { 659f, 988f }, 0.09f, 0.3f, 1, 0.15f), 0.8f);
            else if (grade == 1) { Play(Notes("rv1", new[] { 523f, 784f, 1047f, 1319f }, 0.08f, 0.5f, 1, 0.15f), 0.9f); Play(Sparkle("rv1s", 0.9f, 10), 0.7f); }
            else { Jackpot(); Play(Notes("rv2", new[] { 392f, 392f, 523f }, 0.16f, 1.2f, 2, 0.12f), 0.7f); }
        }
        public static void Fanfare()
        {
            Play(Notes("fan", new[] { 523f, 523f, 523f, 659f, 784f, 659f, 784f, 1047f }, 0.13f, 1.2f, 1, 0.15f), 1f);
            Play(Sparkle("fans", 2.5f, 40), 0.8f);
        }
        public static void Crumble(float vol = 1f)
        {
            var rnd = new System.Random(11);
            float lp = 0f;
            Play(Gen("crumble", 2.2f, (i, t) =>
            {
                float k = t / 2.2f;
                float nz = (float)rnd.NextDouble() * 2f - 1f;
                lp += (nz - lp) * 0.04f;
                float grit = rnd.NextDouble() < 0.01 * (1 - k) ? (float)(rnd.NextDouble() - 0.5) : 0f;
                return (lp * 2.5f + grit * 0.6f) * (1f - k) * Mathf.Min(1f, t * 10f);
            }), vol);
        }
    }

    // ---------- 연출 ----------
    public partial class Game
    {
        // 3D 효과: 충격파 고리, 파편, 번쩍이는 빛, 연기 기둥
        class Ring { public Transform t; public float life, max, rad; }
        class Debris { public Transform t; public Vector3 vel, spin; public float life, floor; public bool bounced; }
        class FlashLight { public Light l; public float life, max, peak; }
        readonly List<Ring> rings = new List<Ring>();
        readonly List<Debris> debris = new List<Debris>();
        readonly List<FlashLight> flashes = new List<FlashLight>();
        readonly List<Miner> ruins = new List<Miner>();
        float smokeAcc, sirenAcc;

        void Shockwave(Vector3 pos, Color col, float rad, float life = 0.6f)
        {
            var g = Toon.Prim(PrimitiveType.Cylinder, transform, pos, new Vector3(0.1f, 0.05f, 0.1f), col, 0f, col * 0.8f);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rings.Add(new Ring { t = g.transform, life = life, max = life, rad = rad });
        }

        void Shards(Vector3 pos, int n, Color[] cols, float speed, float size, float floorY = float.NaN)
        {
            for (int i = 0; i < n && debris.Count < 220; i++)
            {
                float s = size * U.R(0.5f, 1.3f);
                var g = Toon.Prim(PrimitiveType.Cube, transform, pos, Vector3.one * s, U.Pick(cols), 0.02f);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.transform.rotation = Random.rotation;
                Vector3 v = new Vector3(U.R(-1, 1), U.R(0.6f, 1.6f), U.R(-1, 1)) * speed;
                debris.Add(new Debris { t = g.transform, vel = v, spin = Random.insideUnitSphere * 600f, life = U.R(1.6f, 2.6f), floor = floorY });
            }
        }

        void LightFlash(Vector3 pos, Color col, float intensity, float range, float life = 0.35f)
        {
            if (flashes.Count > 8) return;
            var g = new GameObject("Flash");
            g.transform.SetParent(transform, false);
            g.transform.position = pos;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = col; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            flashes.Add(new FlashLight { l = l, life = life, max = life, peak = intensity });
        }

        // 거리에 따라 소리 크기
        float VolAt(Vector3 pos, float maxD = 160f)
        {
            if (cam == null) return 1f;
            float d = Vector3.Distance(cam.transform.position, pos);
            return Mathf.Clamp01(1f - d / maxD) * 0.85f + 0.15f;
        }

        // Boom() 에서 부름: 빛 + 충격파 + 파편 조금
        void BoomExtras(Vector3 pos, float big)
        {
            LightFlash(pos + Vector3.up, DB.Hex(0xffb050), 6f * big, 22f * big);
            float gy = U.H(pos.x, pos.z);
            Shockwave(new Vector3(pos.x, gy + 0.3f, pos.z), DB.Hex(0xffe0a0), 7f * big);
            Shards(pos, (int)(6 * big), new[] { DB.Hex(0x5a3a3a), DB.Hex(0x8a5a4a), DB.Hex(0xffb050) }, 9f * big, 0.35f, gy);
        }

        void UpdateJuice(float dt)
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i]; r.life -= dt;
                if (r.life <= 0f) { Destroy(r.t.gameObject); rings.RemoveAt(i); continue; }
                float k = 1f - r.life / r.max, e = 1f - (1f - k) * (1f - k);
                float d = r.rad * 2f * e;
                r.t.localScale = new Vector3(d, 0.05f + 0.25f * (1f - k), d);
            }
            for (int i = debris.Count - 1; i >= 0; i--)
            {
                var b = debris[i]; b.life -= dt;
                if (b.life <= 0f) { Destroy(b.t.gameObject); debris.RemoveAt(i); continue; }
                b.vel.y -= 26f * dt;
                Vector3 p = b.t.position + b.vel * dt;
                float fy = float.IsNaN(b.floor) ? U.H(p.x, p.z) : b.floor;
                if (p.y < fy + 0.1f && b.vel.y < 0f)
                {
                    p.y = fy + 0.1f;
                    if (!b.bounced) { b.vel = new Vector3(b.vel.x * 0.5f, -b.vel.y * 0.35f, b.vel.z * 0.5f); b.bounced = true; }
                    else { b.vel = Vector3.zero; b.spin = Vector3.zero; }
                }
                b.t.position = p;
                b.t.Rotate(b.spin * dt);
                if (b.life < 0.5f) b.t.localScale *= Mathf.Max(0f, 1f - dt * 3f);
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i]; f.life -= dt;
                if (f.life <= 0f) { Destroy(f.l.gameObject); flashes.RemoveAt(i); continue; }
                f.l.intensity = f.peak * (f.life / f.max);
            }
            // 무너진 기지에서 연기가 계속 피어오름
            smokeAcc += dt;
            if (smokeAcc > 0.18f)
            {
                smokeAcc = 0f;
                foreach (var p in ruins)
                {
                    Vector3 sp = p.site.pos + new Vector3(U.R(-2, 2), 2f, U.R(-2, 2));
                    fx.Puff(sp, U.Chance(0.3f) ? DB.Hex(0x5a4a5a) : DB.Hex(0x3a3040), U.R(1f, 2f), 3.5f, new Vector3(U.R(-0.5f, 0.5f), U.R(2.5f, 4f), U.R(-0.5f, 0.5f)), 3f);
                    if (U.Chance(0.35f)) fx.Puff(p.site.pos + new Vector3(U.R(-2.5f, 2.5f), 0.8f, U.R(-2.5f, 2.5f)), DB.Hex(0xff7a2e), 0.5f, 0.5f, Vector3.up * 2f, 1f);
                }
            }
            // 내 기지로 미사일이 오고 있으면 경보
            incomingToMe = 0;
            if (me != null && !me.dead && !gameOver)
                foreach (var ms in missiles) if (ms.target == me && !ms.intercepted) incomingToMe++;
            if (incomingToMe > 0) { sirenAcc -= dt; if (sirenAcc <= 0f) { sirenAcc = 0.7f; Snd.Siren(); } }
            else sirenAcc = 0f;
            // 화면 효과
            if (flashT > 0f) flashT -= Time.unscaledDeltaTime;
            if (bannerT > 0f) bannerT -= Time.unscaledDeltaTime;
            for (int i = rain.Count - 1; i >= 0; i--)
            {
                var c = rain[i];
                c.vy += 900f * Time.unscaledDeltaTime;
                c.p += new Vector2(c.vx, c.vy) * Time.unscaledDeltaTime;
                c.rot += Time.unscaledDeltaTime * c.spin;
                if (c.p.y > VH + 40f) rain.RemoveAt(i);
            }
        }
        public int incomingToMe;

        // ---------- 화면 연출 (IMGUI) ----------
        Color flashCol; float flashT, flashMax;
        string bannerText; Color bannerCol; float bannerT, bannerMax;
        class Coin2D { public Vector2 p; public float vx, vy, rot, spin, size; public Color col; }
        readonly List<Coin2D> rain = new List<Coin2D>();

        public void Flash(Color c, float strength) { flashCol = new Color(c.r, c.g, c.b, strength); flashT = flashMax = 0.45f; }
        void Banner(string text, Color c, float dur = 2f) { bannerText = text; bannerCol = c; bannerT = bannerMax = dur; }
        void CoinRain(int n, Color c)
        {
            for (int i = 0; i < n && rain.Count < 160; i++)
                rain.Add(new Coin2D { p = new Vector2(U.R(0, VW), U.R(-300, -20)), vx = U.R(-60, 60), vy = U.R(-200, 100), spin = U.R(3, 9), size = U.R(16, 30), col = Color.Lerp(c, Color.white, U.R(0, 0.3f)) });
        }

        void DrawJuiceOverlay()
        {
            // 미사일 경보: 화면 가장자리가 빨갛게 깜빡임
            if (incomingToMe > 0)
            {
                float a = 0.18f + 0.18f * Mathf.Abs(Mathf.Sin(T * 7f));
                Color rc = new Color(1f, 0.15f, 0.2f, a);
                float th = 26f;
                Fill(new Rect(0, 0, VW, th), rc); Fill(new Rect(0, VH - th, VW, th), rc);
                Fill(new Rect(0, 0, th, VH), rc); Fill(new Rect(VW - th, 0, th, VH), rc);
                string w = L.T("⚠ 내 기지로 미사일 접근!") + (incomingToMe > 1 ? " ×" + incomingToMe : "") + (me.GuardChance > 0f ? L.T("  (방어 연구원 요격 ") + Mathf.RoundToInt(me.GuardChance * 100) + "%)" : "");
                var st = St(sCenter, size: 22);
                Vector2 sz = st.CalcSize(Tmp(w));
                Rect r = new Rect(VW / 2 - sz.x / 2 - 18, TopY(2), sz.x + 36, 40);
                Fill(r, new Color(0.6f, 0.05f, 0.1f, 0.85f), 20f);
                GUI.Label(r, w, st);
            }
            foreach (var c in rain)
            {
                float w = c.size * Mathf.Abs(Mathf.Cos(c.rot));
                Fill(new Rect(c.p.x - w / 2 - 1.5f, c.p.y - c.size / 2 - 1.5f, w + 3f, c.size + 3f), DB.Hex(0x8a5a00), c.size / 2);
                Fill(new Rect(c.p.x - w / 2, c.p.y - c.size / 2, w, c.size), c.col, c.size / 2);
                if (w > c.size * 0.4f) Fill(new Rect(c.p.x - w * 0.2f, c.p.y - c.size * 0.3f, w * 0.25f, c.size * 0.25f), new Color(1, 1, 1, 0.7f), c.size * 0.1f);
            }
            if (bannerT > 0f && bannerText != null)
            {
                float k = 1f - bannerT / bannerMax;
                float pop = k < 0.12f ? Mathf.Lerp(2.2f, 1f, k / 0.12f) : 1f + Mathf.Sin(T * 10f) * 0.04f;
                float a = Mathf.Clamp01(bannerT / 0.35f);
                var st = St(sHuge, size: Mathf.RoundToInt(70 * pop));
                Rect r = new Rect(0, VH * 0.3f - 60, VW, 120);
                Color old = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.6f * a);
                GUI.Label(new Rect(r.x + 4, r.y + 5, r.width, r.height), bannerText, st);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(r, bannerText, St(st, col: Color.Lerp(bannerCol, Color.white, Mathf.Repeat(T * 5f, 1f) < 0.5f ? 0.35f : 0f)));
                GUI.color = old;
            }
            if (flashT > 0f)
                Fill(new Rect(0, 0, VW, VH), new Color(flashCol.r, flashCol.g, flashCol.b, flashCol.a * (flashT / flashMax)));
        }

        // ---------- 슬롯 ----------
        void JackpotFX(string ore)
        {
            Color c = DB.Ore(ore).col;
            Snd.Jackpot();
            Flash(DB.Hex(0xffe066), 0.7f);
            Banner(L.T("잭팟!"), DB.Hex(0xffc93c), 2.2f);
            CoinRain(70, DB.Hex(0xffc93c));
            shake = Mathf.Max(shake, 0.45f);
            // 내 캐릭터 주위로 광석 분수
            float floor = me.room != null ? me.room.c.y : U.H(me.pos.x, me.pos.z);
            Shards(me.pos + Vector3.up * 1.5f, 18, new[] { c, Color.Lerp(c, Color.white, 0.4f), DB.Hex(0xffe066) }, 8f, 0.3f, floor);
            for (int i = 0; i < 24; i++) fx.Puff(me.pos + Vector3.up, U.Pick(new[] { c, DB.Hex(0xffe066), Color.white }), U.R(0.2f, 0.45f), U.R(0.8f, 1.4f), new Vector3(U.R(-5, 5), U.R(5, 11), U.R(-5, 5)), 1f);
            LightFlash(me.pos + Vector3.up * 2f, DB.Hex(0xffe066), 5f, 14f, 0.6f);
        }

        void PairFX(string ore)
        {
            Snd.Pair();
            for (int i = 0; i < 10; i++) fx.Puff(me.pos + Vector3.up, DB.Ore(ore).col, 0.25f, 0.8f, new Vector3(U.R(-3, 3), U.R(3, 6), U.R(-3, 3)), 1f);
        }

        // ---------- 미사일 요격 ----------
        void InterceptFX(Vector3 p, Miner target)
        {
            Snd.Zap(VolAt(p)); Snd.SmallBoom(VolAt(p) * 0.8f);
            // 기지에서 위로 쏘는 레이저 줄
            Vector3 from = target.site.pos + Vector3.up * 5f;
            for (int i = 0; i <= 14; i++) fx.Puff(Vector3.Lerp(from, p, i / 14f), DB.Hex(0x6fd6ff), 0.35f, 0.4f, null, 0.5f);
            for (int i = 0; i < 18; i++) fx.Puff(p, U.Pick(new[] { DB.Hex(0x6fd6ff), DB.Hex(0xe6fbff), DB.Hex(0xffc04d) }), U.R(0.5f, 1.2f), U.R(0.5f, 1f), Random.insideUnitSphere * 9f, 2f);
            LightFlash(p, DB.Hex(0x6fd6ff), 6f, 30f);
            Shards(p, 10, new[] { DB.Hex(0xf4f0ff), DB.Hex(0xe8505b) }, 7f, 0.3f);
            Toast((target == me ? L.T("내") : target.name) + L.T(" 방어 연구원이 미사일 요격!"), target == me ? 2 : 0);
            if (target == me) Banner(L.T("요격 성공!"), DB.Hex(0x6fd6ff), 1.4f);
        }

        // ---------- 기지 파괴 ----------
        // delay: 마지막 미사일 스킨 터짐이 먼저 다 보이도록 기다리는 시간(게임 시간). theme: 그 미사일 스킨 id (색을 맞춤)
        System.Collections.IEnumerator BaseDestroyFX(Miner p, float delay = 0f, string theme = null)
        {
            for (float w = 0f; w < delay; w += Time.deltaTime) yield return null;
            Vector3 c = p.site.pos;
            bool mine = p == me;
            Color[] tc = SkinnedTrail(theme) ? SkinCols(theme) : null; // 스킨 색 (기본 미사일이면 null → 주황 불꽃)
            ThemedBoom(c + Vector3.up * 3f, 2.5f, tc);
            for (int i = 0; i < 25; i++) fx.Puff(c + Vector3.up * 2f, DB.Hex(0x3a3040), U.R(1.5f, 3f), U.R(3, 6), new Vector3(U.R(-2, 2), U.R(3, 8), U.R(-2, 2)), 4f);
            if (p.site.tr != null) foreach (var r in p.site.tr.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color")) r.material.color = r.material.color * 0.35f; // 유리(반투명) 재질은 건너뜀
            // 슬로모션·카메라는 KillCam.cs가 모두에게 똑같이 (이 연출은 게임 시간 기준이라 같이 느려짐)
            Flash(mine ? DB.Hex(0xff3a3a) : tc != null ? Color.Lerp(tc[0], Color.white, 0.5f) : DB.Hex(0xfff2c0), mine ? 0.8f : 0.45f);
            Snd.BigBoom(Mathf.Max(0.6f, VolAt(c, 260f)));
            Snd.Crumble(VolAt(c, 220f));
            Shockwave(new Vector3(c.x, U.H(c.x, c.z) + 0.3f, c.z), tc != null ? tc[Mathf.Min(1, tc.Length - 1)] : DB.Hex(0xffe0a0), 22f, 1.1f);
            LightFlash(c + Vector3.up * 4f, tc != null ? tc[0] : DB.Hex(0xff9040), 10f, 50f, 1.2f);
            var cols = tc != null ? new[] { p.race.col, DB.Hex(0x6a6e7c), tc[0], tc[tc.Length - 1] } : new[] { p.race.col, DB.Hex(0xf4f0ff), DB.Hex(0x6a6e7c), DB.Hex(0xffb050) };
            Shards(c + Vector3.up * 3f, 40, cols, 14f, 0.6f);
            Transform tr = p.site.tr;
            Vector3 p0 = tr != null ? tr.position : c; Quaternion r0 = tr != null ? tr.rotation : Quaternion.identity;
            float tiltDir = U.R(0, 360);
            float t = 0f; int stage = 0;
            float[] at = { 0.25f, 0.5f, 0.8f, 1.15f };
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                // 연쇄 폭발
                if (stage < at.Length && t >= at[stage])
                {
                    Vector3 o = c + new Vector3(U.R(-3, 3), U.R(1, 5), U.R(-3, 3));
                    ThemedBoom(o, stage == at.Length - 1 ? 2f : 1.1f, tc);
                    Shards(o, 10, cols, 10f, 0.45f);
                    stage++;
                }
                // 기지가 기울며 가라앉음
                if (tr != null)
                {
                    float k = U.Sstep(0f, 1.4f, t);
                    tr.position = p0 + Vector3.down * 1.6f * k + Random.insideUnitSphere * 0.15f * (1f - k);
                    tr.rotation = Quaternion.AngleAxis(13f * k, Quaternion.Euler(0, tiltDir, 0) * Vector3.right) * r0;
                }
                yield return null;
            }
            // 버섯구름
            for (int i = 0; i < 30; i++) fx.Puff(c + new Vector3(U.R(-2, 2), U.R(2, 6), U.R(-2, 2)), U.Pick(new[] { DB.Hex(0x5a4a5a), DB.Hex(0x7a5a5a), tc != null ? tc[0] : DB.Hex(0xff9040) }), U.R(2f, 3.5f), U.R(2.5f, 4.5f), new Vector3(U.R(-1.5f, 1.5f), U.R(5, 10), U.R(-1.5f, 1.5f)), 2.5f);
            Shockwave(new Vector3(c.x, U.H(c.x, c.z) + 0.3f, c.z), DB.Hex(0x7a5a5a), 14f, 0.9f);
            if (!ruins.Contains(p)) ruins.Add(p);
        }

        void WinFX()
        {
            Snd.Fanfare();
            Banner(winner == me ? L.T("적응 성공!") : winner.name + L.T(" 적응 성공"), winner == me ? DB.Hex(0xffc93c) : winner.race.col, 3f);
            if (winner == me) CoinRain(120, DB.Hex(0xffc93c));
            StartCoroutine(Fireworks(winner.site.pos));
        }

        System.Collections.IEnumerator Fireworks(Vector3 c)
        {
            for (int n = 0; n < 8; n++)
            {
                Vector3 p = c + new Vector3(U.R(-12, 12), U.R(14, 24), U.R(-12, 12));
                Color col = U.Pick(new[] { DB.Hex(0xffc93c), DB.Hex(0xff7eb6), DB.Hex(0x6fd6ff), DB.Hex(0x7dffa8), DB.Hex(0xb9a6ff) });
                for (int i = 0; i < 26; i++) fx.Puff(p, col, U.R(0.3f, 0.6f), U.R(0.9f, 1.5f), Random.onUnitSphere * U.R(8f, 12f), 0.5f);
                LightFlash(p, col, 4f, 40f, 0.5f);
                Snd.SmallBoom(0.5f);
                yield return new WaitForSecondsRealtime(U.R(0.25f, 0.5f));
            }
        }
    }
}
