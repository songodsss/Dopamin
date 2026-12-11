using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 모선: 온라인 대기실(안쪽)과 출발 장면(바깥쪽) 모양
    //  유저 제미나이 그림 기준 (2026-12-08, ui/ref/lobby_mothership_gemini_ref.png, launch_gemini_ref.png)
    //  안쪽: 라벤더 금속 벽 + 주황 띠 + 따뜻한 천장 조명, 가운데 큰 창(진짜 플레이 행성이 보임), 창 아래 도킹 칸 6개(각자 기지 우주선),
    //        둥근 바닥 + 발판 6개(준비하면 초록), 왼쪽 꾸미기 부스(거울/모자/안경 진열장), 오른쪽 홀로 화면/콘솔/선인장, 앞쪽 난간/화분/상자
    //  바깥: 흰 선체 + 주황 띠 + 앞쪽 격납고 입구(안이 환하게 빛남) + 뒤 엔진
    // 좌표(안쪽): 바닥 가운데가 원점, 창 벽은 -z (z = -9), 카메라는 +z 쪽에서 창을 봄
    public static class Mothership
    {
        public class Lobby
        {
            public Transform root;
            public readonly Vector3[] pads = new Vector3[6];      // 발판 (로컬)
            public readonly Vector3[] bays = new Vector3[6];      // 도킹한 우주선 자리 (로컬)
            public readonly Renderer[] rings = new Renderer[6];   // 발판 빛 고리
            public readonly Renderer[] bayRings = new Renderer[6];
            public Vector3 mirrorSpot, mirrorLook, boothTop, screenTop;
            public Transform window;                              // 창 유리 (행성 화면)
            public readonly List<System.Action<float>> anim = new List<System.Action<float>>();
        }

        public const float WindowW = 23f, WindowH = 7.2f, WindowY = 7.5f, WallZ = -9f;

        static Color H(uint c) { return DB.Hex(c); }
        static readonly Color Wall = H(0x8d82b4), WallLt = H(0xb6aad2), WallDk = H(0x6a5f92), Trim = H(0xf5a04a), TrimDk = H(0xd27a2c);
        static readonly Color Warm = H(0xffd27a), Floor = H(0xbaa3c0), FloorDk = H(0x9581a8), Cream = H(0xf2e8da);

        static GameObject B(Transform t, Vector3 p, Vector3 s, Color c, Color? em = null, float ol = 0.02f, float ry = 0f)
        {
            var g = Toon.Prim(PrimitiveType.Cube, t, p, s, c, ol, em);
            if (ry != 0f) g.transform.localRotation = Quaternion.Euler(0, ry, 0);
            return g;
        }
        static GameObject S(Transform t, Vector3 p, Vector3 s, Color c, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Sphere, t, p, s, c, ol, em); }
        static GameObject Cy(Transform t, Vector3 p, Vector3 s, Color c, Color? em = null, float ol = 0.02f) { return Toon.Prim(PrimitiveType.Cylinder, t, p, s, c, ol, em); }
        static GameObject M(Mesh m, Transform t, Vector3 p, Vector3 eu, Vector3 sc, Color c, float ol = 0.02f, Color? em = null) { return Geo.Obj(m, t, p, eu, sc, c, ol, em); }
        static GameObject Ring(Transform t, Vector3 p, float R, float r, Color c, Color? em = null) { return CosBuild.MeshObj(CosBuild.Torus(R, r, 40, 8), t, p, Vector3.zero, Vector3.one, c, 0f, em); }
        static Transform N(Transform t, string n, Vector3 p, float ry = 0f) { return Geo.Node(t, n, p, new Vector3(0, ry, 0)); }

        static Light Lamp(Transform t, Vector3 p, Color c, float range, float inten)
        {
            var g = new GameObject("lobby_light");
            g.transform.SetParent(t, false);
            g.transform.localPosition = p;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = inten; l.shadows = LightShadows.None;
            return l;
        }

        static Material spriteMat;
        public static Material SpriteMat(Texture tex)
        {
            var sh = Shader.Find("Sprites/Default");
            var m = new Material(sh != null ? sh : Toon.Shader);
            if (tex != null) m.mainTexture = tex;
            return m;
        }
        static Material GlassTint()
        {
            if (spriteMat == null) { spriteMat = SpriteMat(null); spriteMat.color = new Color(1f, 1f, 1f, 0.07f); }
            return spriteMat;
        }

        // 바닥에 비치는 그림자/조명 탓에 어둡지 않게: 방 껍데기는 그림자를 안 드리움 (해가 위에서 비춤)
        static void NoShadows(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ================================================================
        // 대기실 (안쪽)
        // ================================================================
        public static Lobby BuildInterior(Transform parent, Vector3 pos, Texture windowTex)
        {
            var L = new Lobby();
            var t = new GameObject("MothershipLobby").transform;
            t.SetParent(parent, false);
            t.position = pos;
            L.root = t;
            var shell = N(t, "shell", Vector3.zero);
            Floors(shell, L);
            WindowWall(shell, L, windowTex);
            SideWalls(shell, L);
            Booth(N(t, "booth", new Vector3(11.4f, 0f, -4.6f), -38f), L); // 화면 왼쪽 (카메라가 -z 를 보니 +x 가 왼쪽)
            Screens(N(t, "screens", new Vector3(-11.6f, 0f, -4.4f), 38f), L);
            FrontProps(shell, L);
            NoShadows(shell);
            NoShadows(t.Find("booth")); NoShadows(t.Find("screens"));
            // 조명: 천장 따뜻한 빛 + 부스 + 화면 하늘빛 + 창가 보랏빛
            Lamp(t, new Vector3(0, 9.5f, 0f), H(0xffe2b0), 24f, 0.5f);
            Lamp(t, new Vector3(9.5f, 4.5f, -1.5f), H(0xffc890), 8f, 0.85f);
            Lamp(t, new Vector3(-10f, 4.8f, -2f), H(0x8fe8ff), 8f, 0.85f);
            Lamp(t, new Vector3(0, 5.5f, -6.5f), H(0xc0a8ff), 16f, 0.5f);
            // (앞쪽 채움 등은 뺌: 점 조명마다 모든 물건을 한 번 더 그려서 렉, 유저 2026-12-09)
            return L;
        }

        static void Floors(Transform t, Lobby L)
        {
            B(t, new Vector3(0, -0.25f, 1f), new Vector3(40f, 0.5f, 32f), FloorDk, null, 0f);
            // 가운데 둥근 바닥 (분홍빛 라벤더) + 주황 테
            Cy(t, new Vector3(0, 0.04f, -0.5f), new Vector3(23f, 0.04f, 23f), Floor, null, 0f);
            Ring(t, new Vector3(0, 0.09f, -0.5f), 11.5f, 0.14f, Trim, Trim * 0.35f);
            Ring(t, new Vector3(0, 0.09f, -0.5f), 6.6f, 0.05f, FloorDk);
            // 바닥 판 이음새 (부채꼴 줄)
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * 360f;
                var g = B(t, Vector3.zero, new Vector3(0.05f, 0.02f, 4.8f), FloorDk, null, 0f);
                g.transform.localRotation = Quaternion.Euler(0, a, 0);
                g.transform.localPosition = new Vector3(0, 0.09f, -0.5f) + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 9f);
            }
            // 앞쪽 가운데 큰 엠블럼: 보라 원 + 고리 행성
            var em = N(t, "emblem", new Vector3(0, 0.1f, 5.6f));
            Cy(em, Vector3.zero, new Vector3(6.8f, 0.03f, 6.8f), H(0x7d68b8), null, 0f);
            Ring(em, new Vector3(0, 0.04f, 0), 3.45f, 0.16f, Trim, Trim * 0.3f);
            Ring(em, new Vector3(0, 0.04f, 0), 3.0f, 0.05f, H(0xb3a0e8));
            Cy(em, new Vector3(0, 0.05f, 0), new Vector3(1.9f, 0.02f, 1.9f), H(0x9a86d6), null, 0f);
            var pr = CosBuild.MeshObj(CosBuild.Torus(1.55f, 0.11f, 36, 6), em, new Vector3(0, 0.07f, 0), Vector3.zero, new Vector3(1f, 1f, 0.42f), H(0xb8a8f0), 0f);
            pr.transform.localRotation = Quaternion.Euler(0, -18f, 0);
            // 발판 6개 (가운데는 뒤로, 양 끝은 앞으로 휘어진 줄) + 뒤쪽 도킹 칸
            for (int i = 0; i < 6; i++)
            {
                float x = 8.5f - i * 3.4f; // 0번이 화면 왼쪽
                float z = -2.9f + (x / 8.5f) * (x / 8.5f) * 1.9f;
                L.pads[i] = new Vector3(x, 0.2f, z);
                var p = N(t, "pad" + i, new Vector3(x, 0f, z));
                Cy(p, new Vector3(0, 0.08f, 0), new Vector3(2.5f, 0.08f, 2.5f), H(0x8d84ae), null, 0.01f);
                Cy(p, new Vector3(0, 0.12f, 0), new Vector3(2.1f, 0.08f, 2.1f), H(0xe9e2f2), null, 0f);
                var ring = Ring(p, new Vector3(0, 0.2f, 0), 1.08f, 0.08f, H(0xffd04a), H(0xffb020) * 0.9f);
                L.rings[i] = ring.GetComponent<Renderer>();
                Cy(p, new Vector3(0, 0.17f, 0), new Vector3(1.7f, 0.02f, 1.7f), H(0xfff3c8), H(0xffe08a) * 0.35f, 0f);
                L.bays[i] = new Vector3(x, 1.3f, -6.4f);
            }
            // 도킹 선반 (창 아래, 우주선이 떠 있는 곳)
            B(t, new Vector3(0, 0.3f, -6.9f), new Vector3(23.5f, 0.6f, 4.2f), WallDk, null, 0.01f);
            B(t, new Vector3(0, 0.62f, -6.9f), new Vector3(23.3f, 0.06f, 4.0f), H(0x847aa8), null, 0f);
            B(t, new Vector3(0, 0.45f, -4.78f), new Vector3(23.5f, 0.32f, 0.08f), Trim, Trim * 0.4f, 0f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 b = L.bays[i];
                var br = Ring(t, new Vector3(b.x, 0.68f, b.z), 1.25f, 0.06f, H(0x6ff0ff), H(0x3ad0ff) * 0.8f);
                L.bayRings[i] = br.GetComponent<Renderer>();
                // 노랑/검정 경고 띠 + 도킹 팔 (벽에서 나옴)
                for (int k = 0; k < 5; k++) B(t, new Vector3(b.x - 1f + k * 0.5f, 0.66f, -5.15f), new Vector3(0.25f, 0.02f, 0.28f), k % 2 == 0 ? H(0xffc93c) : H(0x2e2a40), null, 0f, 35f);
                B(t, new Vector3(b.x, 1.7f, -8.3f), new Vector3(0.5f, 0.35f, 1.6f), H(0xb0a8cc), null, 0.01f);
                B(t, new Vector3(b.x, 1.7f, -7.45f), new Vector3(0.75f, 0.55f, 0.22f), Trim, null, 0.01f);
            }
        }

        static void WindowWall(Transform t, Lobby L, Texture tex)
        {
            var w = N(t, "window_wall", new Vector3(0, 0, WallZ));
            // 벽 (큰 구멍 = 창)
            var outer = Geo.RoundRect(38f, 14f, 0.4f, 4);
            var inner = Geo.RoundRect(WindowW, WindowH, 1.7f, 4);
            for (int i = 0; i < inner.Count; i++) { inner[i] += new Vector2(0, WindowY - 7f); }
            M(Geo.Frame("lobby_wall", outer, inner, 0.8f), w, new Vector3(0, 7f, 0), Vector3.zero, Vector3.one, Wall, 0.01f);
            // 창틀 두 겹 (밝은 라벤더 + 주황)
            var in1 = Geo.RoundRect(WindowW + 1.4f, WindowH + 1.4f, 2.3f, 4);
            var in0 = Geo.RoundRect(WindowW, WindowH, 1.7f, 4);
            M(Geo.Frame("lobby_win_trim", in1, in0, 1.3f), w, new Vector3(0, WindowY, 0.35f), Vector3.zero, Vector3.one, WallLt, 0.015f);
            var in2 = Geo.RoundRect(WindowW + 2.1f, WindowH + 2.1f, 2.6f, 4);
            M(Geo.Frame("lobby_win_trim2", in2, in1, 0.9f), w, new Vector3(0, WindowY, 0.2f), Vector3.zero, Vector3.one, Trim, 0.015f);
            // 창 유리 = 진짜 행성 화면 (RenderTexture). Sprites/Default 는 양면이라 x 를 뒤집어 거울상 방지
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "window_view";
            q.transform.SetParent(w, false);
            q.transform.localPosition = new Vector3(0, WindowY, -0.45f);
            q.transform.localScale = new Vector3(-(WindowW + 0.4f), WindowH + 0.4f, 1f);
            var qr = q.GetComponent<Renderer>();
            qr.sharedMaterial = SpriteMat(tex);
            qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            L.window = q.transform;
            // 유리 반짝임 (사선 줄 몇 개)
            for (int i = 0; i < 3; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(w, false);
                g.transform.localPosition = new Vector3(-7f + i * 1.3f + (i == 2 ? 9f : 0f), WindowY + 0.4f, -0.2f);
                g.transform.localRotation = Quaternion.Euler(0, 0, -32f);
                g.transform.localScale = new Vector3(i == 1 ? 0.35f : 0.9f, 6.5f, 1f);
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = GlassTint(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // 창 아래 벽: 패널 + 통풍구 줄
            for (int i = -2; i <= 2; i++)
            {
                B(w, new Vector3(i * 4.6f, 2.35f, 0.45f), new Vector3(4.2f, 2.6f, 0.12f), H(0x8a80b2), null, 0.01f);
                for (int k = 0; k < 4; k++) B(w, new Vector3(i * 4.6f, 3.2f - k * 0.32f, 0.53f), new Vector3(2.4f, 0.09f, 0.05f), WallDk, null, 0f);
            }
            // 창 양옆 기둥 + 주황 등
            for (int s = -1; s <= 1; s += 2)
            {
                B(w, new Vector3(s * 13.6f, 6f, 0.6f), new Vector3(1.6f, 12f, 0.9f), WallLt, null, 0.012f);
                B(w, new Vector3(s * 13.6f, 7.8f, 1.08f), new Vector3(0.5f, 2.8f, 0.1f), Warm, Warm * 0.9f, 0f);
                B(w, new Vector3(s * 13.6f, 3.2f, 1.08f), new Vector3(1.0f, 0.5f, 0.12f), Trim, null, 0f);
            }
            // 천장 띠 + 사각 조명 (그림처럼 위쪽에 따뜻한 등이 줄지어)
            B(w, new Vector3(0, 12.5f, 1.2f), new Vector3(38f, 1.6f, 2.6f), WallLt, null, 0.01f);
            B(w, new Vector3(0, 11.65f, 2.0f), new Vector3(38f, 0.16f, 1.0f), Trim, null, 0f);
            for (int i = -3; i <= 3; i++)
            {
                B(w, new Vector3(i * 4.2f, 12.3f, 2.52f), new Vector3(2.3f, 0.6f, 0.08f), WallDk, null, 0f);
                B(w, new Vector3(i * 4.2f, 12.3f, 2.58f), new Vector3(2.0f, 0.4f, 0.06f), Warm, Warm, 0f);
            }
            // 천장 (위를 보면 막혀 있게)
            B(t, new Vector3(0, 13.4f, 2f), new Vector3(40f, 0.4f, 24f), WallDk, null, 0f);
            for (int i = -2; i <= 2; i++) B(t, new Vector3(i * 6f, 13.1f, 0f), new Vector3(2.4f, 0.12f, 1.2f), Warm, Warm, 0f);
            // 오른쪽 위 주황 파이프
            var pipe = Geo.Tube("lobby_pipe", Geo.Spline(new[] { new Vector3(-9f, 11.2f, -8.3f), new Vector3(-13.5f, 11.2f, -8.3f), new Vector3(-15f, 10.2f, -6.5f), new Vector3(-15.2f, 9.5f, -2f) }, 6), k => 0.24f, 10);
            M(pipe, t, Vector3.zero, Vector3.zero, Vector3.one, Trim, 0.015f);
            for (int i = 0; i < 3; i++) Cy(t, new Vector3(-10f - i * 1.6f, 11.2f, -8.3f), new Vector3(0.62f, 0.12f, 0.62f), WallDk, null, 0f).transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        static void SideWalls(Transform t, Lobby L)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var w = N(t, s < 0 ? "wall_l" : "wall_r", new Vector3(s * 16.2f, 0f, -0.5f), s * -14f);
                B(w, new Vector3(0, 6.5f, 0), new Vector3(0.8f, 13f, 20f), Wall, null, 0.01f);
                // 벽 패널 + 주황 줄 + 벽등
                for (int k = -2; k <= 2; k++)
                {
                    B(w, new Vector3(-s * 0.45f, 5.2f, k * 3.8f), new Vector3(0.12f, 7f, 3.2f), H(0x8a80b2), null, 0.01f);
                    B(w, new Vector3(-s * 0.52f, 9.4f, k * 3.8f), new Vector3(0.08f, 0.5f, 1.8f), Warm, Warm * 0.8f, 0f);
                }
                B(w, new Vector3(-s * 0.5f, 1.0f, 0), new Vector3(0.1f, 0.3f, 20f), Trim, null, 0f);
                B(w, new Vector3(-s * 0.5f, 11.2f, 0), new Vector3(0.1f, 0.2f, 20f), Trim, null, 0f);
            }
        }

        // ---------- 왼쪽: 꾸미기 부스 (거울 + 모자/안경 진열장 + 별) ----------
        static void Booth(Transform t, Lobby L)
        {
            Color wood = H(0xeaa966), woodDk = H(0xc9813f), woodLt = H(0xf7c98a);
            // 진열장
            B(t, new Vector3(0, 3.2f, -0.9f), new Vector3(4.8f, 6.4f, 0.5f), woodDk, null, 0.015f);
            B(t, new Vector3(0, 3.2f, -0.62f), new Vector3(4.3f, 5.9f, 0.08f), H(0xfbe3c2), null, 0f);
            for (int s = -1; s <= 1; s += 2) B(t, new Vector3(s * 2.3f, 3.2f, -0.4f), new Vector3(0.3f, 6.4f, 1.2f), wood, null, 0.015f);
            float[] ys = { 1.6f, 3.0f, 4.4f };
            foreach (float y in ys)
            {
                B(t, new Vector3(0, y, -0.35f), new Vector3(4.3f, 0.16f, 1.1f), wood, null, 0.012f);
                B(t, new Vector3(0, y - 0.13f, 0.2f), new Vector3(4.3f, 0.1f, 0.04f), Warm, Warm * 0.8f, 0f); // 선반 아래 조명 줄
            }
            B(t, new Vector3(0, 6.45f, -0.35f), new Vector3(5.2f, 0.3f, 1.4f), wood, null, 0.012f);
            B(t, new Vector3(0, 6.3f, 0.36f), new Vector3(4.6f, 0.14f, 0.06f), Warm, Warm, 0f);
            B(t, new Vector3(0, 0.3f, -0.3f), new Vector3(4.8f, 0.6f, 1.4f), woodDk, null, 0.012f);
            // 꼭대기 큰 별
            var star = M(CosBuild.Star(5, 0.75f, 0.34f, 0.3f), t, new Vector3(-0.6f, 7.3f, -0.3f), new Vector3(0, 0, -8f), Vector3.one, H(0xffd84a), 0.02f, H(0xffb020) * 0.5f);
            var st = star.transform;
            L.anim.Add(T => { if (st != null) st.localRotation = Quaternion.Euler(0, Mathf.Sin(T * 0.8f) * 14f, -8f); });
            // 맨 위 칸: 모자 (진짜 꾸미기 모자 모양)
            string[] hats = { "hat_wizard", "hat_cowboy", "hat_crown" };
            for (int i = 0; i < hats.Length; i++)
            {
                var it = Cos.Item(hats[i]);
                var h = N(t, "shelf_" + hats[i], new Vector3(-1.4f + i * 1.4f, ys[2] + 0.08f, -0.35f), -10f + i * 10f);
                h.localScale = Vector3.one * 0.95f;
                if (it == null || !(CosRef.Hat(hats[i], h, it.c1, it.c2) || CosRef2.Hat(hats[i], h, it.c1, it.c2))) S(h, new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.6f, 0.8f), H(0x7a58b0));
            }
            // 가운데 칸: 별 안경 / 하트 안경
            for (int i = 0; i < 2; i++)
            {
                var g = N(t, "glasses" + i, new Vector3(-0.9f + i * 1.9f, ys[1] + 0.42f, -0.2f));
                Color c = i == 0 ? H(0xffd23a) : H(0xff5aa8);
                for (int s = -1; s <= 1; s += 2)
                {
                    var lens = i == 0 ? CosBuild.Star(5, 0.3f, 0.14f, 0.07f) : CosBuild.Heart(0.48f, 0.07f);
                    M(lens, g, new Vector3(s * 0.33f, 0, 0), Vector3.zero, Vector3.one, c, 0.015f, c * 0.25f);
                }
                B(g, new Vector3(0, 0.04f, 0), new Vector3(0.22f, 0.05f, 0.05f), c, null, 0f);
                B(g, new Vector3(0, -0.36f, 0), new Vector3(0.9f, 0.08f, 0.4f), woodLt, null, 0.01f);
            }
            // 아래 칸: 개어 둔 옷 + 작은 마네킹
            Color[] cloth = { H(0x8fd8ff), H(0xffb0d0), H(0xb8f08a), H(0xfff08a) };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.6f + i * 1.05f;
                B(t, new Vector3(x, ys[0] + 0.2f, -0.3f), new Vector3(0.8f, 0.22f, 0.6f), cloth[i], null, 0.012f);
                B(t, new Vector3(x, ys[0] + 0.42f, -0.3f), new Vector3(0.7f, 0.2f, 0.55f), cloth[(i + 2) % 4], null, 0.012f);
            }
            // 거울 (주황 틀 + 전구) — 진열장 왼쪽, 가운데를 보게
            var mir = N(t, "mirror", new Vector3(3.6f, 0f, 0.6f), -22f);
            var fo = Geo.RoundRect(2.1f, 3.6f, 0.9f, 5);
            var fi = Geo.RoundRect(1.7f, 3.2f, 0.75f, 5);
            M(Geo.Frame("mirror_frame", fo, fi, 0.25f), mir, new Vector3(0, 2.45f, 0), Vector3.zero, Vector3.one, wood, 0.015f);
            M(Geo.Slab("mirror_glass", fi, 0.08f), mir, new Vector3(0, 2.45f, -0.04f), Vector3.zero, Vector3.one, H(0xd8e4ff), 0f, H(0x8aa0e0) * 0.45f);
            // 거울 반짝 사선
            B(mir, new Vector3(-0.3f, 2.9f, 0.02f), new Vector3(0.18f, 1.6f, 0.02f), Color.white, Color.white * 0.6f, 0f).transform.localRotation = Quaternion.Euler(0, 0, -25f);
            for (int i = 0; i < 16; i++)
            {
                Vector2 p = fo[(i * fo.Count) / 16] * 0.92f;
                var bulb = S(mir, new Vector3(p.x, 2.45f + p.y, 0.14f), Vector3.one * 0.16f, H(0xfff2c0), H(0xffd060), 0f);
                var br = bulb.GetComponent<Renderer>();
                int ii = i;
                Material on = Toon.Mat(H(0xfff2c0), 0f, H(0xffd060)), off = Toon.Mat(H(0xf0d8a0), 0f, H(0x806020));
                L.anim.Add(T => { if (br != null) br.sharedMaterial = Mathf.Repeat(T * 2f + ii * 0.25f, 4f) < 0.25f ? off : on; });
            }
            B(mir, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.6f, 0.6f), woodDk, null, 0.012f);
            // 의자
            Cy(t, new Vector3(2.0f, 0.55f, 1.9f), new Vector3(0.9f, 0.08f, 0.9f), H(0xb39fd2), null, 0.015f);
            Cy(t, new Vector3(2.0f, 0.28f, 1.9f), new Vector3(0.18f, 0.27f, 0.18f), WallDk, null, 0.01f);
            L.mirrorSpot = t.localPosition + Quaternion.Euler(0, t.localEulerAngles.y, 0) * new Vector3(0.7f, 0.2f, 1.7f);
            L.mirrorLook = t.localPosition + Quaternion.Euler(0, t.localEulerAngles.y, 0) * new Vector3(3.6f, 0f, 0.6f);
            L.boothTop = t.localPosition + new Vector3(0, 8.1f, 0);
        }

        // ---------- 오른쪽: 홀로 화면 + 콘솔 + 선인장 화분 ----------
        static void Screens(Transform t, Lobby L)
        {
            B(t, new Vector3(0, 4f, -0.9f), new Vector3(5f, 8f, 0.5f), Wall, null, 0.012f);
            B(t, new Vector3(0, 4f, -0.62f), new Vector3(5.3f, 0.2f, 0.2f), Trim, null, 0f);
            // 큰 화면 (테두리 주황) + 고리 행성 홀로그램
            B(t, new Vector3(0, 5.7f, -0.55f), new Vector3(4.2f, 2.9f, 0.3f), Trim, null, 0.015f);
            B(t, new Vector3(0, 5.7f, -0.38f), new Vector3(3.8f, 2.5f, 0.05f), H(0x1d3d6a), H(0x1a5a9a) * 0.9f, 0f);
            for (int i = 0; i < 4; i++) B(t, new Vector3(0, 4.7f + i * 0.65f, -0.34f), new Vector3(3.6f, 0.025f, 0.02f), H(0x6fd8ff), H(0x3ab8ff) * 0.6f, 0f);
            for (int i = 0; i < 5; i++) B(t, new Vector3(-1.6f + i * 0.8f, 5.7f, -0.34f), new Vector3(0.025f, 2.3f, 0.02f), H(0x6fd8ff), H(0x3ab8ff) * 0.6f, 0f);
            var holo = N(t, "holo", new Vector3(0.2f, 5.7f, -0.15f));
            S(holo, Vector3.zero, Vector3.one * 0.9f, H(0x9ff0ff), H(0x5ad8ff), 0f);
            var hr = CosBuild.MeshObj(CosBuild.Torus(0.85f, 0.05f, 36, 6), holo, Vector3.zero, new Vector3(18f, 0, 14f), Vector3.one, H(0xd0f8ff), 0f, H(0x8ff0ff));
            L.anim.Add(T => { if (holo != null) holo.localRotation = Quaternion.Euler(0, T * 25f, 0); });
            B(t, new Vector3(1.4f, 6.7f, -0.33f), new Vector3(0.6f, 0.35f, 0.02f), H(0x9ff0ff), H(0x5ad8ff) * 0.8f, 0f);
            // 콘솔 (비스듬한 판 + 빛나는 버튼)
            B(t, new Vector3(0, 0.75f, 0.1f), new Vector3(4.2f, 1.5f, 1.2f), H(0xb4abd2), null, 0.015f);
            var top = B(t, new Vector3(0, 1.6f, 0.05f), new Vector3(4.2f, 0.2f, 1.3f), H(0x8a80b2), null, 0.012f);
            top.transform.localRotation = Quaternion.Euler(-22f, 0, 0);
            Color[] bc = { H(0xff5a6a), H(0x7dff8a), H(0x5ab8ff), H(0xffd84a) };
            for (int i = 0; i < 8; i++)
            {
                var b = B(t, new Vector3(-1.6f + (i % 4) * 0.5f, 1.74f + (i / 4) * 0.12f, 0.25f - (i / 4) * 0.32f), new Vector3(0.28f, 0.1f, 0.22f), bc[i % 4], bc[i % 4] * 0.7f, 0f);
                b.transform.localRotation = Quaternion.Euler(-22f, 0, 0);
            }
            var ms = B(t, new Vector3(0.9f, 1.82f, 0.0f), new Vector3(1.6f, 0.06f, 0.8f), H(0x2a5a8a), H(0x3a9ad8) * 0.8f, 0f);
            ms.transform.localRotation = Quaternion.Euler(-22f, 0, 0);
            // 빛나는 액체 관
            Cy(t, new Vector3(-2.9f, 3.4f, -0.4f), new Vector3(0.5f, 1.6f, 0.5f), H(0x8ff4e8), H(0x40d8c8) * 0.8f, 0f);
            Cy(t, new Vector3(-2.9f, 5.1f, -0.4f), new Vector3(0.7f, 0.15f, 0.7f), WallDk, null, 0.01f);
            Cy(t, new Vector3(-2.9f, 1.7f, -0.4f), new Vector3(0.7f, 0.15f, 0.7f), WallDk, null, 0.01f);
            // 선인장 화분 (콘솔 위 왼쪽)
            var cac = N(t, "cactus", new Vector3(2.6f, 1.5f, 0.3f));
            Cy(cac, new Vector3(0, 0.3f, 0), new Vector3(0.75f, 0.3f, 0.75f), H(0xe08a50), null, 0.02f);
            Cy(cac, new Vector3(0, 0.62f, 0), new Vector3(0.82f, 0.05f, 0.82f), H(0xc86a38), null, 0.01f);
            Toon.Prim(PrimitiveType.Capsule, cac, new Vector3(0, 1.05f, 0), new Vector3(0.42f, 0.5f, 0.42f), H(0x6cc35a), 0.02f);
            Toon.Prim(PrimitiveType.Capsule, cac, new Vector3(0.28f, 1.15f, 0), new Vector3(0.2f, 0.22f, 0.2f), H(0x6cc35a), 0.02f).transform.localRotation = Quaternion.Euler(0, 0, -50f);
            Toon.Prim(PrimitiveType.Capsule, cac, new Vector3(-0.26f, 0.95f, 0), new Vector3(0.18f, 0.2f, 0.18f), H(0x6cc35a), 0.02f).transform.localRotation = Quaternion.Euler(0, 0, 50f);
            S(cac, new Vector3(0, 1.58f, 0), Vector3.one * 0.16f, H(0xff7ab0), null, 0.01f);
            // 바닥 홀로 발판
            Cy(t, new Vector3(0.3f, 0.06f, 3.2f), new Vector3(1.8f, 0.05f, 1.8f), H(0x9ff0ff), H(0x5ad8ff) * 0.8f, 0f);
            L.screenTop = t.localPosition + new Vector3(0, 8.2f, 0);
        }

        static void FrontProps(Transform t, Lobby L)
        {
            // 앞쪽 난간 (가운데는 계단처럼 비움)
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new List<Vector3>();
                for (int i = 0; i <= 10; i++)
                {
                    float a = Mathf.Lerp(18f, 66f, i / 10f) * Mathf.Deg2Rad;
                    pts.Add(new Vector3(s * Mathf.Cos(a) * 10.4f, 1.15f, -1.2f + Mathf.Sin(a) * 10.4f));
                }
                M(Geo.Tube("lobby_rail" + s, pts.ToArray(), k => 0.11f, 8), t, Vector3.zero, Vector3.zero, Vector3.one, WallLt, 0.02f);
                var low = new List<Vector3>();
                foreach (var p in pts) low.Add(new Vector3(p.x, 0.45f, p.z));
                M(Geo.Tube("lobby_rail_lo" + s, low.ToArray(), k => 0.32f, 8, true, 1f, 1f), t, Vector3.zero, Vector3.zero, Vector3.one, Wall, 0.015f);
                for (int i = 0; i <= 10; i += 2)
                {
                    var p = pts[i];
                    Cy(t, new Vector3(p.x, 0.6f, p.z), new Vector3(0.22f, 0.55f, 0.22f), WallLt, null, 0.015f);
                    Cy(t, new Vector3(p.x, 1.22f, p.z), new Vector3(0.32f, 0.08f, 0.32f), Trim, null, 0.01f);
                }
            }
            // 화분 2개 + 상자
            Plant(t, new Vector3(12.6f, 0f, 4.8f), 1.2f);
            Plant(t, new Vector3(-13.2f, 0f, 4.4f), 1.1f);
            Plant(t, new Vector3(-10.6f, 0f, 7.6f), 0.7f);
            Crate(t, new Vector3(12.4f, 0f, 8.2f), -18f, H(0xf5a04a));
            Crate(t, new Vector3(-13.6f, 0f, 8.6f), 12f, H(0xf5a04a));
            Crate(t, new Vector3(10.6f, 0f, 9.4f), -5f, H(0x9a90bf));
        }

        static void Plant(Transform t, Vector3 p, float sc)
        {
            var g = N(t, "plant", p);
            g.localScale = Vector3.one * sc;
            B(g, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.6f), Cream, null, 0.015f);
            B(g, new Vector3(0, 0.95f, 0), new Vector3(1.66f, 0.2f, 1.66f), Trim, null, 0.01f);
            B(g, new Vector3(0, 1.2f, 0), new Vector3(1.4f, 0.08f, 1.4f), H(0x6a4a3a), null, 0f);
            var leaf = Geo.Slab("lobby_leaf", Geo.Leaf(0.55f, 1.6f), 0.06f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + (i % 2) * 17f;
                float tilt = 30f + (i % 3) * 14f;
                M(leaf, g, new Vector3(0, 1.2f, 0), new Vector3(-tilt, a, 0), Vector3.one * (0.85f + (i % 3) * 0.12f), i % 2 == 0 ? H(0x5cbf5a) : H(0x48a84a), 0.015f);
            }
        }

        static void Crate(Transform t, Vector3 p, float ry, Color c)
        {
            var g = N(t, "crate", p, ry);
            B(g, new Vector3(0, 0.7f, 0), new Vector3(2.2f, 1.4f, 1.6f), c, null, 0.015f);
            B(g, new Vector3(0, 0.7f, 0), new Vector3(2.26f, 0.3f, 1.66f), WallDk, null, 0f);
            for (int s = -1; s <= 1; s += 2) B(g, new Vector3(s * 0.95f, 0.7f, 0), new Vector3(0.2f, 1.46f, 1.66f), Cream, null, 0f);
        }

        // ================================================================
        // 기지 우주선: 고른 기지 디자인을 작게 + 아래 추진기 받침
        // ================================================================
        public class Ship { public Transform root, model, flames; public System.Action<float> anim; public float top; }

        public static Ship MakeShip(Transform parent, string baseId, Color raceCol, float scale, int seed)
        {
            var sh = new Ship();
            sh.root = new GameObject("ship_" + baseId).transform;
            sh.root.SetParent(parent, false);
            var holder = new GameObject("model").transform;
            holder.SetParent(sh.root, false);
            System.Action<float> an;
            BaseBuild.Make(baseId, holder, raceCol, out an, seed);
            sh.anim = an;
            // 크기 재기 (아직 원점/1배)
            float top = 6.5f;
            var rs = holder.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Vector3 o = holder.position;
                float mx = -1e9f;
                foreach (var r in rs) mx = Mathf.Max(mx, r.bounds.max.y - o.y);
                if (mx > 0.5f && mx < 20f) top = mx;
            }
            holder.localScale = Vector3.one * scale;
            sh.model = holder;
            sh.top = top * scale;
            // 추진기 받침: 아래 납작한 원반 + 노즐 3개 + 불꽃
            var thr = new GameObject("thrusters").transform;
            thr.SetParent(sh.root, false);
            float R = 3.0f * scale;
            Cy(thr, new Vector3(0, 0.05f, 0), new Vector3(R * 2.1f, 0.12f, R * 2.1f), H(0xd8d2e8), null, 0.02f);
            CosBuild.MeshObj(CosBuild.Torus(R * 1.05f, 0.09f, 36, 6), thr, new Vector3(0, 0.05f, 0), Vector3.zero, Vector3.one, raceCol, 0f, raceCol * 0.6f);
            sh.flames = new GameObject("flames").transform;
            sh.flames.SetParent(thr, false);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Vector3 np = new Vector3(Mathf.Cos(a) * R * 0.6f, -0.12f, Mathf.Sin(a) * R * 0.6f);
                Cy(thr, np, new Vector3(0.42f, 0.14f, 0.42f), H(0x6a6488), null, 0.015f);
                var f = CosBuild.MeshObj(CosBuild.Cone(0.2f, 0.02f, 0.9f, 12), sh.flames, np + new Vector3(0, -0.18f, 0), new Vector3(180f, 0, 0), Vector3.one, H(0xfff0a0), 0f, H(0xffb030));
                f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return sh;
        }

        // ================================================================
        // 바깥 (출발 장면): 앞(+z 로컬) 격납고 입구. 부모에서 -z(마을 쪽)를 보게 돌려서 씀
        // ================================================================
        public class Outside { public Transform root; public Vector3 mouth; public readonly Vector3[] starts = new Vector3[6]; public readonly List<System.Action<float>> anim = new List<System.Action<float>>(); }

        public static Outside BuildExterior(Transform parent, Vector3 pos)
        {
            var O = new Outside();
            var t = new GameObject("MothershipOutside").transform;
            t.SetParent(parent, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, 180f, 0); // 로컬 +z = 월드 -z (마을 쪽)
            O.root = t;
            Color hull = H(0xe2ddee), hullDk = H(0xb9b2d0), hullLt = H(0xf4f1fa);
            // 선체
            S(t, new Vector3(0, 4f, -16f), new Vector3(64f, 20f, 84f), hull, null, 0.25f);
            S(t, new Vector3(0, 12f, -22f), new Vector3(38f, 14f, 48f), hullLt, null, 0.2f);
            S(t, new Vector3(0, 18.5f, -20f), new Vector3(14f, 6f, 16f), H(0x8fd8ff), H(0x3a8ac0) * 0.5f, 0.1f); // 함교 유리
            // 주황 띠 + 창문 줄
            for (int s = -1; s <= 1; s += 2)
            {
                var band = B(t, new Vector3(s * 30.5f, 4.5f, -16f), new Vector3(1.6f, 2.2f, 60f), Trim, null, 0.05f);
                band.transform.localRotation = Quaternion.Euler(0, s * 4f, 0);
                for (int i = 0; i < 12; i++) B(t, new Vector3(s * 30.8f, 8.4f, -40f + i * 4.4f), new Vector3(0.6f, 1.1f, 2.2f), Warm, Warm * 0.9f, 0f);
                // 옆 엔진 통
                var eng = Cy(t, new Vector3(s * 31f, -1f, -34f), new Vector3(10f, 18f, 10f), hullDk, null, 0.15f);
                eng.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var noz = Cy(t, new Vector3(s * 31f, -1f, -52.5f), new Vector3(8f, 0.6f, 8f), H(0x8ff0ff), H(0x3ad0ff), 0f);
                noz.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                B(t, new Vector3(s * 31f, -1f, -26f), new Vector3(10.4f, 1.2f, 2f), Trim, null, 0.05f);
                // 날개
                var wing = B(t, new Vector3(s * 40f, -3f, -30f), new Vector3(16f, 1.4f, 18f), hullDk, null, 0.1f);
                wing.transform.localRotation = Quaternion.Euler(0, s * -20f, s * -8f);
            }
            // 안테나 + 깜빡이 등
            Cy(t, new Vector3(6f, 25f, -24f), new Vector3(0.5f, 5f, 0.5f), hullDk, null, 0.02f);
            var blink = S(t, new Vector3(6f, 30.3f, -24f), Vector3.one * 1.1f, H(0xff4a5a), H(0xff2030), 0f).GetComponent<Renderer>();
            Material bOn = Toon.Mat(H(0xff4a5a), 0f, H(0xff2030)), bOff = Toon.Mat(H(0x802030), 0f, H(0x200008));
            O.anim.Add(T => { if (blink != null) blink.sharedMaterial = Mathf.Repeat(T, 1.2f) < 0.3f ? bOn : bOff; });
            // 격납고 블록 (앞쪽 아래)
            float mz = 26f;
            var outer = Geo.RoundRect(40f, 15f, 3f, 4);
            var inner = Geo.RoundRect(26f, 9f, 1.4f, 4);
            M(Geo.Frame("ms_hangar_face", outer, inner, 4f), t, new Vector3(0, 0f, mz), Vector3.zero, Vector3.one, hull, 0.08f);
            var trimO = Geo.RoundRect(28.4f, 11.4f, 2f, 4);
            M(Geo.Frame("ms_hangar_trim", trimO, inner, 4.6f), t, new Vector3(0, 0f, mz + 0.3f), Vector3.zero, Vector3.one, Trim, 0.06f);
            // 격납고 블록 몸통 (선체와 이어짐)
            B(t, new Vector3(0, 0f, mz - 12f), new Vector3(40f, 15f, 20f), hull, null, 0.12f);
            for (int s = -1; s <= 1; s += 2) B(t, new Vector3(s * 20.2f, 0f, mz - 10f), new Vector3(0.8f, 2f, 22f), Trim, null, 0.03f);
            // 격납고 안 (속이 빈 상자: 바닥/천장/옆/뒤) + 천장 등 줄
            Color inC = H(0x4f4778), inLt = H(0x6c6396);
            B(t, new Vector3(0, -4.7f, mz - 9f), new Vector3(26f, 0.6f, 18f), inLt, null, 0.02f);
            B(t, new Vector3(0, 4.7f, mz - 9f), new Vector3(26f, 0.6f, 18f), inC, null, 0.02f);
            for (int s = -1; s <= 1; s += 2) B(t, new Vector3(s * 13.2f, 0f, mz - 9f), new Vector3(0.6f, 10f, 18f), inC, null, 0.02f);
            B(t, new Vector3(0, 0f, mz - 18.2f), new Vector3(26f, 10f, 0.6f), H(0x3c3560), null, 0.02f);
            for (int r = 0; r < 4; r++)
                for (int c = -2; c <= 2; c++)
                    B(t, new Vector3(c * 4.6f, 4.3f, mz - 3f - r * 4f), new Vector3(2.2f, 0.15f, 0.9f), Warm, Warm, 0f);
            for (int s = -1; s <= 1; s += 2)
                for (int r = 0; r < 4; r++) B(t, new Vector3(s * 12.8f, 1.5f, mz - 3f - r * 4f), new Vector3(0.12f, 0.8f, 2.4f), Warm, Warm * 0.8f, 0f);
            for (int r = 0; r < 5; r++) B(t, new Vector3(0, -4.35f, mz - 1.5f - r * 3.4f), new Vector3(1.2f, 0.06f, 1.6f), H(0xffc93c), H(0xffa020) * 0.4f, 0f);
            Lamp(t, new Vector3(0, 2f, mz - 6f), H(0xffd8a0), 22f, 1.4f);
            O.mouth = t.TransformPoint(new Vector3(0, -1f, mz + 2f));
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                O.starts[i] = t.TransformPoint(new Vector3((col - 1) * 7f, -2.6f, mz - 6f - row * 6f));
            }
            NoShadows(t);
            return O;
        }

        // 맵 끝을 가리는 구름 띠 (출발 장면: 높은 데서 보면 땅 끝이 보여서)
        public static void CloudRing(Transform parent, float R, int n = 26)
        {
            var t = new GameObject("CloudRing").transform;
            t.SetParent(parent, true);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f, rr = R + Mathf.Sin(i * 2.3f) * 18f;
                var c = new GameObject("cloud").transform;
                c.SetParent(t, true);
                c.position = new Vector3(Mathf.Cos(a) * rr, 6f + Mathf.Sin(i * 1.7f) * 6f, Mathf.Sin(a) * rr);
                c.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                for (int j = 0; j < 6; j++)
                {
                    var g = S(c, new Vector3((j % 2) * 10f - 5f, Mathf.Sin(j * 1.9f) * 5f + (j == 2 ? 8f : 0f), (j - 2.5f) * 13f), new Vector3(26f, 18f, 24f) * (j == 2 || j == 3 ? 1.35f : 1f), H(0xfff0f4), H(0x806070) * 0.4f, 0f);
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        // 하늘 장식 (창 밖): 고리 행성 + 떠다니는 소행성 + 구름. 카메라 기준 방향으로 놓음
        public static void SkyDecor(Transform parent, Vector3 camPos, Vector3 fwd, List<System.Action<float>> anim)
        {
            var t = new GameObject("SkyDecor").transform;
            t.SetParent(parent, false);
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            System.Func<float, float, float, Vector3> At = (yaw, elev, dist) =>
            {
                Vector3 d = Quaternion.AngleAxis(yaw, Vector3.up) * (fwd * Mathf.Cos(elev * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(elev * Mathf.Deg2Rad));
                return camPos + d * dist;
            };
            // 고리 행성 (창 오른쪽 위, 그림처럼)
            var pl = new GameObject("ringed_planet").transform;
            pl.SetParent(t, false);
            pl.position = At(24f, 6f, 175f); // 화면 오른쪽 (yaw +면 -x 쪽 = 오른쪽)
            S(pl, Vector3.zero, Vector3.one * 30f, H(0xb39ae8), H(0x5a3a9a) * 0.35f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var band = S(pl, new Vector3(0, -5f + i * 5f, 0), new Vector3(30.4f, 2.8f, 30.4f), i == 1 ? H(0xe6a8d8) : H(0x9a80d8), null, 0f);
                band.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var ring = CosBuild.MeshObj(CosBuild.Torus(26f, 1.4f, 64, 6), pl, Vector3.zero, Vector3.zero, new Vector3(1f, 0.25f, 1f), H(0xd8c8ff), 0f, H(0x6a5aa0) * 0.4f);
            ring.transform.localRotation = Quaternion.Euler(68f, 0, -20f);
            var ring2 = CosBuild.MeshObj(CosBuild.Torus(21.5f, 0.6f, 64, 6), pl, Vector3.zero, Vector3.zero, new Vector3(1f, 0.25f, 1f), H(0xf0c0e8), 0f, H(0x6a5aa0) * 0.3f);
            ring2.transform.localRotation = Quaternion.Euler(68f, 0, -20f);
            anim.Add(T => { if (pl != null) pl.localRotation = Quaternion.Euler(0, T * 2f, 0); });
            // 소행성 (창 위쪽에 둥실)
            for (int i = 0; i < 9; i++)
            {
                float u = (i * 0.618f) % 1f, v = (i * 0.37f + 0.2f) % 1f;
                Vector3 ap = At(Mathf.Lerp(-38f, 38f, u), Mathf.Lerp(-2f, 7f, v), 55f + i * 9f);
                var a = S(t, ap, new Vector3(2.4f, 2f, 2.2f) * (1.0f + (i % 3) * 0.5f), i % 2 == 0 ? H(0x8a5a5a) : H(0xa06a5a), null, 0.04f);
                var at = a.transform;
                float ph = i * 1.3f;
                Vector3 basePos = ap;
                anim.Add(T => { if (at != null) { at.position = basePos + Vector3.up * Mathf.Sin(T * 0.4f + ph) * 0.8f; at.rotation = Quaternion.Euler(T * 12f + ph * 30f, T * 9f, 0); } });
            }
            // 구름 (지평선 양옆, 땅 끝을 가려 줌)
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float k = i / 2;
                Vector3 cp = camPos + fwd * (190f + k * 40f) + right * side * (120f + k * 22f) + Vector3.down * (55f - k * 4f);
                var c = N(t, "cloud", Vector3.zero);
                c.position = cp;
                for (int j = 0; j < 5; j++)
                {
                    var g = S(c, new Vector3((j - 2) * 9f, Mathf.Sin(j * 1.7f) * 3f + (j == 2 ? 4f : 0f), (j % 2) * 4f), new Vector3(16f, 11f, 12f) * (j == 2 ? 1.3f : 1f), H(0xfff0f4), H(0x806070) * 0.4f, 0f);
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
    }
}
