using UnityEngine;

namespace Dopamin
{
    // 홈 화면 그림(home_bg.png)에 살아 있는 느낌 (유저 2026-12-09: 그림이 꿀렁이는 건 싫음)
    //  - 그림은 그대로 두고 그 위에 그림: 별똥별 여러 개, 반짝이는 별, 고리 행성 둘레를 도는 달, 하늘을 천천히 지나가는 작은 행성
    //  - 종족들 표정: 가끔 눈 깜빡, 가끔 웃는 눈(^ ^) + 하트/음표가 머리 위로 뿅
    //  - 불꽃족 둘레 불꽃이 일렁이고 불티가 올라감
    // 좌표는 그림 원본(1672x941) 픽셀. 화면에 그릴 땐 HP() 로 바꿈
    public partial class Game
    {
        Texture2D homeBg;
        Rect homeR;            // 그림이 그려진 화면 자리 (넘치는 쪽은 화면 밖)
        static Texture2D texDot, texFlame, texPlanetA, texPlanetB, texMoon;

        const float HomeImgW = 1672f, HomeImgH = 941f;
        Vector2 HP(float px, float py) { return new Vector2(homeR.x + px / HomeImgW * homeR.width, homeR.y + py / HomeImgH * homeR.height); }
        float HS { get { return homeR.width / HomeImgW; } }

        // 눈: 가운데 x, y, 눈동자 폭, 높이 (그림에서 잰 값) + 눈 둘레 피부색
        struct HomeFace { public Vector4 l, r; public Color skin; public Vector2 head; }
        static HomeFace HF(float lx, float ly, float lw, float lh, float rx, float ry, float rw, float rh, uint skin, float hx, float hy)
        {
            return new HomeFace { l = new Vector4(lx, ly, lw, lh), r = new Vector4(rx, ry, rw, rh), skin = DB.Hex(skin), head = new Vector2(hx, hy) };
        }
        static readonly HomeFace[] HomeFaces =
        {
            HF(310, 569, 24, 20, 368, 557, 23, 19, 0xca9294, 330, 450),   // 바위
            HF(498, 575, 25, 22, 572, 570, 23, 20, 0x6fe55c, 530, 488),   // 젤리
            HF(886, 586, 21, 17, 942, 590, 22, 18, 0xfde8c0, 916, 462),   // 버섯
            HF(1075, 595, 23, 20, 1134, 598, 22, 20, 0xa3eafd, 1110, 466),// 소라
            HF(1279, 569, 23, 19, 1332, 572, 23, 18, 0xfeebe4, 1300, 462),// 솜털
            HF(486, 431, 21, 19, 534, 428, 18, 17, 0xfdea41, 496, 338),   // 별
            HF(640, 429, 20, 18, 686, 426, 18, 16, 0x72df56, 660, 338),   // 선인장
            HF(797, 435, 18, 15, 844, 437, 18, 15, 0xfdea38, 820, 322),   // 불꽃
            HF(966, 413, 17, 15, 1009, 417, 17, 15, 0x6a9efd, 984, 350),  // 행성
            HF(1118, 425, 18, 16, 1163, 431, 20, 18, 0xfdeecb, 1156, 362),// 부엉이
            HF(1298, 425, 15, 15, 1348, 429, 15, 15, 0xf1d6f9, 1326, 358),// 유령
        };
        static readonly Color EyeLine = new Color(0.23f, 0.13f, 0.08f, 1f);

        void DrawHomeAlive()
        {
            EnsureHomeTex();
            float aspect = homeBg.width / (float)Mathf.Max(1, homeBg.height);
            float iw = VW, ih = VW / aspect;
            if (ih < VH) { ih = VH; iw = VH * aspect; }
            homeR = new Rect((VW - iw) * 0.5f, (VH - ih) * 0.5f, iw, ih);
            GUI.DrawTexture(homeR, homeBg, ScaleMode.StretchToFill, false);

            DrawHomeStars();
            DrawHomePlanets();
            DrawHomeShooting();
            DrawHomeFlame();
            for (int i = 0; i < HomeFaces.Length; i++) DrawHomeFace(i);
            DrawHomeRobot();
        }

        // ---------- 하늘 ----------
        void DrawHomeStars()
        {
            for (int i = 0; i < 46; i++)
            {
                float hx = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1f);
                float hy = Mathf.Repeat(Mathf.Sin(i * 78.233f) * 12543.21f, 1f);
                float tw = Mathf.Sin(T * (1.1f + (i % 5) * 0.37f) + i * 1.7f);
                float a = Mathf.Clamp01(tw * 0.9f - 0.15f);
                if (a <= 0.02f) continue;
                float sz = (i % 7 == 0 ? 4.5f : 2.5f) * (0.7f + a * 0.5f);
                Vector2 p = HP(hx * HomeImgW, hy * HomeImgH * 0.36f);
                if (InPaintedPlanet(p, 1.05f)) continue;
                Fill(new Rect(p.x - sz / 2, p.y - sz / 2, sz, sz), new Color(1f, 0.97f, 0.85f, a * 0.85f), sz / 2);
                if (i % 7 == 0)
                {
                    Fill(new Rect(p.x - sz * 1.6f, p.y - 0.6f, sz * 3.2f, 1.2f), new Color(1f, 0.95f, 0.8f, a * 0.5f));
                    Fill(new Rect(p.x - 0.6f, p.y - sz * 1.6f, 1.2f, sz * 3.2f), new Color(1f, 0.95f, 0.8f, a * 0.5f));
                }
            }
        }

        // 그림 속 고리 행성 (오른쪽 위)
        static readonly Vector2 PaintedPlanet = new Vector2(1382f, 118f);
        const float PaintedPlanetR = 122f;
        bool InPaintedPlanet(Vector2 screenP, float k)
        {
            Vector2 c = HP(PaintedPlanet.x, PaintedPlanet.y);
            return (screenP - c).magnitude < PaintedPlanetR * HS * k;
        }

        void DrawHomePlanets()
        {
            float s = HS;
            // 고리 행성 둘레를 도는 작은 달 (뒤로 돌 땐 행성에 가려짐)
            float ph = T * (2f * Mathf.PI / 16f);
            float ox = Mathf.Cos(ph) * 235f, oy = Mathf.Sin(ph) * 46f;
            float tilt = -14f * Mathf.Deg2Rad;
            Vector2 mp = PaintedPlanet + new Vector2(ox * Mathf.Cos(tilt) - oy * Mathf.Sin(tilt), ox * Mathf.Sin(tilt) + oy * Mathf.Cos(tilt));
            bool behind = Mathf.Sin(ph) < 0f && (mp - PaintedPlanet).magnitude < PaintedPlanetR;
            if (!behind)
            {
                float mr = (17f + Mathf.Sin(ph) * 3f) * s;
                Vector2 q = HP(mp.x, mp.y);
                GUI.DrawTexture(new Rect(q.x - mr * 2f, q.y - mr * 2f, mr * 4f, mr * 4f), texDot, ScaleMode.StretchToFill, true, 0f, new Color(0.85f, 0.85f, 1f, 0.22f), 0f, 0f);
                GUI.DrawTexture(new Rect(q.x - mr, q.y - mr, mr * 2f, mr * 2f), texMoon, ScaleMode.StretchToFill, true);
            }
            // 하늘을 천천히 가로지르는 작은 행성 둘 (그림 속 행성 앞을 지날 땐 뒤로 숨는 것처럼 흐려짐)
            DrawDriftPlanet(texPlanetA, 1f - Mathf.Repeat(T / 140f + 0.35f, 1f), 50f, 24f, 18f, true);
            DrawDriftPlanet(texPlanetB, Mathf.Repeat(T / 200f + 0.1f, 1f), 278f, 14f, -12f, false);
        }

        void DrawDriftPlanet(Texture2D tex, float u, float y, float r, float ringTilt, bool ring)
        {
            float px = Mathf.Lerp(-80f, HomeImgW + 80f, u);
            float py = y + Mathf.Sin(T * 0.25f + r) * 10f;
            Vector2 q = HP(px, py);
            float a = Mathf.Clamp01(((new Vector2(px, py) - PaintedPlanet).magnitude - PaintedPlanetR * 0.9f) / 60f);
            if (a <= 0.01f) return;
            float rr = r * HS;
            GUI.DrawTexture(new Rect(q.x - rr * 2.2f, q.y - rr * 2.2f, rr * 4.4f, rr * 4.4f), texDot, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.85f, 1f, 0.16f * a), 0f, 0f);
            GUI.DrawTexture(new Rect(q.x - rr, q.y - rr, rr * 2f, rr * 2f), tex, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, a), 0f, 0f);
            if (ring)
            {
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ringTilt, q);
                Color rc = new Color(1f, 0.9f, 0.75f, 0.75f * a);
                GUI.DrawTexture(new Rect(q.x - rr * 1.9f, q.y - rr * 0.32f, rr * 3.8f, rr * 0.64f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, rc, rr * 0.07f, rr * 0.32f);
                GUI.matrix = m;
                // 고리 앞쪽 반을 다시 덮지 않게, 행성 위쪽 반을 한 번 더 (고리가 뒤로 지나가는 것처럼)
                GUI.BeginClip(new Rect(q.x - rr, q.y - rr, rr * 2f, rr * (1f - ringTilt / 90f)));
                GUI.DrawTexture(new Rect(0, 0, rr * 2f, rr * 2f), tex, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, a), 0f, 0f);
                GUI.EndClip();
            }
        }

        // 별똥별: 세 갈래가 서로 다른 박자로 (그림 속 별똥별처럼 오른쪽 위 → 왼쪽 아래)
        void DrawHomeShooting()
        {
            float[] cyc = { 3.7f, 5.3f, 7.9f };
            for (int lane = 0; lane < 3; lane++)
            {
                float c = cyc[lane], dur = 1.0f + lane * 0.2f;
                float t = T + lane * 1.9f;
                float k = Mathf.Repeat(t, c) / dur;
                if (k >= 1f) continue;
                int n = Mathf.FloorToInt(t / c);
                float sx0 = HomeImgW * (0.18f + Mathf.Repeat(n * 0.37f + lane * 0.29f, 0.62f));
                float sy0 = HomeImgH * (0.01f + Mathf.Repeat(n * 0.23f + lane * 0.11f, 0.16f));
                Vector2 dir = new Vector2(-0.82f, 0.57f);
                float travel = HomeImgW * (0.2f + lane * 0.05f);
                Vector2 headI = new Vector2(sx0, sy0) + dir * travel * k;
                float fade = Mathf.Sin(k * Mathf.PI);
                float s = HS * (lane == 0 ? 1.25f : 1f);
                Vector2 head = HP(headI.x, headI.y);
                GUI.DrawTexture(new Rect(head.x - 10f * s, head.y - 10f * s, 20f * s, 20f * s), texDot, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.95f, 0.8f, fade * 0.7f), 0f, 0f);
                for (int j = 0; j < 18; j++)
                {
                    Vector2 q = head - dir * j * 10f * s;
                    float aa = fade * (1f - j / 18f);
                    float s2 = 5f * s * (1f - j / 20f);
                    Color col = Color.Lerp(new Color(1f, 0.97f, 0.85f), new Color(0.85f, 0.7f, 1f), j / 18f);
                    col.a = aa;
                    Fill(new Rect(q.x - s2 / 2, q.y - s2 / 2, s2, s2), col, s2 / 2);
                }
            }
        }

        // ---------- 불꽃족 둘레 불꽃 ----------
        static readonly Vector2 FlameC = new Vector2(818f, 398f);
        const float FlameR = 72f;
        void DrawHomeFlame()
        {
            float s = HS;
            Vector2 c = HP(FlameC.x, FlameC.y);
            float glow = 0.16f + 0.06f * Mathf.Sin(T * 3.1f) + 0.03f * Mathf.Sin(T * 7.7f);
            float gr = FlameR * 2.1f * s;
            GUI.DrawTexture(new Rect(c.x - gr, c.y - gr, gr * 2f, gr * 2f), texDot, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.6f, 0.15f, glow), 0f, 0f);
            Matrix4x4 m0 = GUI.matrix;
            for (int i = 0; i < 11; i++)
            {
                float ang = Mathf.Lerp(-100f, 100f, i / 10f) + Mathf.Sin(T * 2.3f + i * 1.3f) * 7f; // 0 = 위
                float rad = ang * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad));
                float side = Mathf.Abs(ang) / 100f;
                Vector2 b = c + dir * FlameR * (0.86f - side * 0.06f) * s;
                float h = FlameR * s * (0.62f - side * 0.25f) * (0.78f + 0.2f * Mathf.Sin(T * 9.3f + i * 1.7f) + 0.1f * Mathf.Sin(T * 21f + i * 2.9f));
                float w = h * 0.55f;
                GUIUtility.RotateAroundPivot(ang, b);
                GUI.DrawTexture(new Rect(b.x - w / 2, b.y - h, w, h * 1.08f), texFlame, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.82f), 0f, 0f);
                GUI.matrix = m0;
            }
            // 불티: 위로 흔들리며 올라가다 사라짐
            for (int i = 0; i < 12; i++)
            {
                float per = 1.6f + (i % 4) * 0.35f;
                float k = Mathf.Repeat(T / per + i * 0.137f, 1f);
                float x0 = (Mathf.Repeat(i * 0.618f, 1f) - 0.5f) * FlameR * 1.3f;
                Vector2 p = c + new Vector2(x0 + Mathf.Sin(T * 4f + i) * 6f * k, -FlameR * 0.8f - k * FlameR * 1.5f) * s;
                float a = Mathf.Sin(k * Mathf.PI) * 0.9f;
                float sz = (4.5f - k * 2.5f) * s;
                Fill(new Rect(p.x - sz / 2, p.y - sz / 2, sz, sz), new Color(1f, 0.8f - k * 0.4f, 0.3f, a), sz / 2);
            }
        }

        // ---------- 표정 ----------
        // 0 = 평소, 1 = 깜빡 (눈 감음), 2 = 웃는 눈 (^ ^)
        int HomeMood(int i, out float happyK)
        {
            happyK = -1f;
            float hp = 10.5f + (i % 5) * 1.9f;
            float ht = Mathf.Repeat(T + i * 2.9f + 3f, hp);
            if (ht < 1.5f) { happyK = ht / 1.5f; return 2; }
            float bp = 3.1f + Mathf.Repeat(i * 0.73f, 2.2f);
            float bt = Mathf.Repeat(T + i * 1.31f, bp);
            if (bt < 0.13f || (i % 3 == 0 && bt > 0.26f && bt < 0.37f)) return 1; // 몇몇은 두 번 깜빡
            return 0;
        }

        void DrawHomeFace(int i)
        {
            var f = HomeFaces[i];
            float hk;
            int mood = HomeMood(i, out hk);
            if (mood == 0) return;
            float s = HS;
            for (int e = 0; e < 2; e++)
            {
                Vector4 eye = e == 0 ? f.l : f.r;
                Vector2 c = HP(eye.x, eye.y);
                float w = eye.z * 1.85f * s, h = eye.w * 1.95f * s;
                // 눈 전체(흰자 포함)를 피부색으로 덮고 선을 그림
                Fill(new Rect(c.x - w / 2, c.y - h / 2, w, h), f.skin, Mathf.Min(w, h) / 2);
                EyeArc(c, w * 0.42f, h * (mood == 2 ? 0.26f : 0.16f), mood == 2, EyeLine, 3.2f * s);
            }
            if (mood == 2) DrawHomeEmote(i, f.head, hk);
        }

        // 눈 선: 감은 눈 = ‿, 웃는 눈 = ^ (점을 이어 그림)
        static void EyeArc(Vector2 c, float hw, float hh, bool up, Color col, float th)
        {
            const int N = 19;
            for (int k = 0; k < N; k++)
            {
                float x = Mathf.Lerp(-1f, 1f, k / (float)(N - 1));
                float y = up ? -(1f - x * x) * hh + hh * 0.3f : (1f - x * x) * hh * 0.6f;
                Fill(new Rect(c.x + x * hw - th / 2, c.y + y - th / 2, th, th), col, th / 2);
            }
        }

        // 웃을 때 머리 위로 하트(짝수) / 음표(홀수)가 뿅 올라감
        void DrawHomeEmote(int i, Vector2 headI, float k)
        {
            float s = HS;
            float pop = Mathf.Clamp01(k / 0.18f);
            float a = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;
            float sc = (0.6f + 0.4f * Mathf.Sin(pop * Mathf.PI * 0.5f) + (pop < 1f ? 0f : 0.04f * Mathf.Sin(T * 8f))) * s;
            Vector2 p = HP(headI.x + 28f, headI.y - 10f - k * 26f);
            if (i % 2 == 0)
            {
                Color hc = new Color(1f, 0.38f, 0.55f, a);
                float r = 9f * sc;
                Fill(new Rect(p.x - r * 2f, p.y - r, r * 2f, r * 2f), hc, r);
                Fill(new Rect(p.x, p.y - r, r * 2f, r * 2f), hc, r);
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f, p + new Vector2(0f, r * 0.55f));
                Fill(new Rect(p.x - r * 1.05f, p.y - r * 0.5f, r * 2.1f, r * 2.1f), hc, r * 0.25f);
                GUI.matrix = m;
                Fill(new Rect(p.x - r * 1.35f, p.y - r * 0.55f, r * 0.6f, r * 0.45f), new Color(1f, 1f, 1f, 0.7f * a), r * 0.22f);
            }
            else
            {
                Color nc = new Color(0.55f, 0.35f, 0.95f, a);
                float r = 7f * sc;
                Fill(new Rect(p.x - r, p.y + r * 1.2f, r * 2f, r * 1.6f), nc, r * 0.8f);
                Fill(new Rect(p.x + r * 0.55f, p.y - r * 1.6f, r * 0.5f, r * 3.4f), nc, r * 0.2f);
                Fill(new Rect(p.x + r * 0.55f, p.y - r * 1.6f, r * 1.6f, r * 0.6f), nc, r * 0.25f);
            }
        }

        // 기계족: 화면 속 하늘색 눈이 깜빡/웃음
        void DrawHomeRobot()
        {
            float hk;
            int mood = HomeMood(11, out hk);
            if (mood == 0) return;
            float s = HS;
            Color scr = DB.Hex(0x2d1b1e), cy = DB.Hex(0x7ff4ff);
            Vector2[] eyes = { new Vector2(706f, 548f), new Vector2(747f, 548f) };
            foreach (var e in eyes)
            {
                Vector2 c = HP(e.x, e.y);
                float w = 36f * s, h = 38f * s;
                Fill(new Rect(c.x - w / 2, c.y - h / 2, w, h), scr, w / 2);
                EyeArc(c, w * 0.36f, h * (mood == 2 ? 0.22f : 0.12f), mood == 2, cy, 3.4f * s);
            }
            if (mood == 2) DrawHomeEmote(11, new Vector2(726f, 430f), hk);
        }

        // ---------- 코드로 만든 작은 그림 ----------
        static void EnsureHomeTex()
        {
            if (texDot == null) texDot = MakeTex(64, 64, (u, v) => { float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f; float a = Mathf.Clamp01(1f - d); return new Color(1f, 1f, 1f, a * a); });
            if (texFlame == null) texFlame = MakeTex(48, 72, FlamePix);
            if (texPlanetA == null) texPlanetA = MakeTex(96, 96, (u, v) => PlanetPix(u, v, DB.Hex(0xff9ec8), DB.Hex(0xc66aa8), 7f, 0.3f));
            if (texPlanetB == null) texPlanetB = MakeTex(64, 64, (u, v) => PlanetPix(u, v, DB.Hex(0x8ff0e0), DB.Hex(0x3fa8c8), 4f, 1.7f));
            if (texMoon == null) texMoon = MakeTex(64, 64, MoonPix);
        }

        static Texture2D MakeTex(int w, int h, System.Func<float, float, Color> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "home_fx" };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h); // v: 0 = 아래
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        // 불꽃 한 갈래: 아래는 둥글고 위로 뾰족. 가운데 노랑 → 바깥 주황 → 끝 빨강
        static Color FlamePix(float u, float v)
        {
            float x = (u - 0.5f) * 2f;
            float wv = v < 0.25f ? Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.25f - v) / 0.25f, 2f))) : Mathf.Pow(Mathf.Clamp01((1f - v) / 0.75f), 0.85f);
            float d = wv <= 0.001f ? 9f : Mathf.Abs(x) / wv;
            float a = Mathf.Clamp01((1f - d) * 4f);
            if (a <= 0f) return new Color(1f, 0.6f, 0.1f, 0f);
            float core = Mathf.Clamp01(1f - d * 1.3f) * Mathf.Clamp01(1f - v * 1.2f);
            Color outer = Color.Lerp(DB.Hex(0xff8a1e), DB.Hex(0xff4a2a), v);
            Color c = Color.Lerp(outer, DB.Hex(0xfff3a0), core);
            c.a = a * Mathf.Clamp01(1.15f - v * 0.4f);
            return c;
        }

        // 둥근 행성: 왼쪽 위에서 빛, 가로 줄무늬
        static Color PlanetPix(float u, float v, Color a, Color b, float bands, float seed)
        {
            Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
            float r = p.magnitude;
            if (r > 1f) return new Color(0, 0, 0, 0);
            float z = Mathf.Sqrt(1f - r * r);
            float lit = Mathf.Clamp01(Vector3.Dot(new Vector3(p.x, p.y, z), new Vector3(-0.5f, 0.55f, 0.67f).normalized));
            float band = 0.5f + 0.5f * Mathf.Sin(p.y * bands + Mathf.Sin(p.x * 3f + seed) * 0.6f + seed);
            Color c = Color.Lerp(a, b, band * 0.75f);
            c *= 0.45f + 0.7f * lit;
            c = Color.Lerp(c, new Color(1f, 0.8f, 1f), Mathf.Pow(1f - z, 3f) * 0.35f); // 가장자리 빛
            c.a = Mathf.Clamp01((1f - r) * 40f);
            return c;
        }

        static Color MoonPix(float u, float v)
        {
            Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
            float r = p.magnitude;
            if (r > 1f) return new Color(0, 0, 0, 0);
            float z = Mathf.Sqrt(1f - r * r);
            float lit = Mathf.Clamp01(Vector3.Dot(new Vector3(p.x, p.y, z), new Vector3(-0.6f, 0.5f, 0.62f).normalized));
            Color c = DB.Hex(0xe8e2f4);
            Vector2[] cr = { new Vector2(0.3f, 0.2f), new Vector2(-0.35f, -0.3f), new Vector2(0.1f, -0.5f), new Vector2(-0.2f, 0.45f) };
            float[] rr = { 0.22f, 0.16f, 0.12f, 0.1f };
            for (int i = 0; i < cr.Length; i++) if ((p - cr[i]).magnitude < rr[i]) c = DB.Hex(0xbdb3d6);
            c *= 0.5f + 0.65f * lit;
            c.a = Mathf.Clamp01((1f - r) * 30f);
            return c;
        }
    }
}
