using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 판 끝 시상식 (유저 2026-12-08) ----------
    // 마지막 기지가 터지는 연출(KillCam.cs)이 끝나면 결과 창 대신 먼저 시상식 무대를 보여 줌.
    // 정면 구도: 가운데 높은 1등, 왼쪽 2등, 오른쪽 3등 단상 위에서 각자 낀 '승리 춤'(꾸미기)을 추고,
    // 4등부터는 단상 앞 바닥에 벌러덩 누워 있음. 꽃가루 + 불꽃놀이 + 조명.
    // - 무대는 맵에서 멀리 떨어진 곳(CerPos)에 새로 만들고, 끝나면 지움. 캐릭터도 새로 만든 모형이라 실제 판 상태는 안 건드림
    // - 각자 화면에서만 돌아감 (온라인도 순위는 모두 같으니 따로 맞출 것 없음)
    // - "결과 보기"(또는 Space/Enter) → 원래 결과 창(ResultScreen.cs). 결과 창에서 "시상식 다시 보기" 가능
    // - 유저가 제미나이 그림을 주면 무대 색/모양을 그 그림에 맞춰 다듬을 예정
    public partial class Game
    {
        static readonly Vector3 CerPos = new Vector3(0f, 0f, 2600f); // 방(x=1000~)·맵과 안 겹치는 먼 곳
        const float CerBtnAt = 1.6f;
        const float CerLoseK = 0.82f; // 누운 패배자 크기 (앞줄이라 카메라에 가까워서 조금 작게)                                   // 결과 보기 버튼이 나오는 때

        class CerChar { public Miner p; public CharVisual v; public int rank; public Vector3 at; public float yaw, seed; }

        Transform cerRoot;
        readonly List<CerChar> cerChars = new List<CerChar>();
        readonly List<Renderer> cerBulbs = new List<Renderer>();
        readonly List<Transform> cerStars = new List<Transform>();
        Light cerSpot;
        float cerT = -1f, cerFogS, cerFogE, cerConfetti;
        bool cerFogSaved;
        // 유저(2026-12-09): "엔딩화면 너무 밝고 안 보여" → 시상식 동안만 해·주변광을 낮추고 끝나면 되돌림
        float cerSunI; Color cerSunC, cerAmbS, cerAmbE, cerAmbG; bool cerLightSaved;
        GUIStyle cerStT, cerStS, cerStName, cerStLose, cerStHint, cerStBtn, cerStDark;
        public bool CeremonyOn { get { return cerT >= 0f && cerRoot != null; } }

        // 단상: 순위별 x 위치, 높이, 윗면 색
        // 카메라가 -Z 쪽을 보므로 화면 왼쪽 = +X. 그림처럼 2등 왼쪽, 3등 오른쪽 (2026-12-09 좌우 바로잡음)
        static readonly float[] CerX = { 0f, 2.7f, -2.7f };
        // 유저(2026-12-09): 단상 숫자 지우고 높이만으로 1·2·3등이 확실히 보이게 → 차이를 크게 (예전 1.6/1.1/0.85)
        static readonly float[] CerH = { 2.3f, 1.3f, 0.55f };
        static readonly Color[] CerTop = { DB.Hex(0xffd65a), DB.Hex(0xdcd8e2), DB.Hex(0xf0a066) };
        static readonly Color[] CerSide = { DB.Hex(0xf5b830), DB.Hex(0xb8b2c0), DB.Hex(0xe0844a) };

        void StartCeremony()
        {
            EndCeremony(false);
            if (standings == null || standings.Count == 0) return;
            cerRoot = new GameObject("Ceremony").transform;
            cerRoot.SetParent(transform, false);
            cerRoot.position = CerPos;
            BuildCerStage(cerRoot);

            for (int i = 0; i < standings.Count; i++)
            {
                var p = standings[i];
                var c = new CerChar { p = p, rank = i, seed = i * 1.37f };
                c.v = new CharVisual(p.race, cerRoot);
                CosBuild.Dress(c.v, p.look);
                if (i < 3)
                {
                    c.at = new Vector3(CerX[i], CerH[i], 0f);
                    c.yaw = i == 1 ? -14f : i == 2 ? 14f : 0f; // 2·3등은 살짝 가운데 쪽으로
                }
                else
                {
                    // 4등부터: 단상 앞 바닥에 나란히 누움
                    int n = standings.Count - 3, j = i - 3;
                    float x = (j - (n - 1) / 2f) * 2.1f;
                    c.at = new Vector3(x, 0f, 3.1f + (j % 2) * 0.25f); // 단상 앞 바닥
                    c.yaw = (j % 2 == 0 ? 1f : -1f) * 10f;
                }
                c.v.root.localPosition = c.at;
                c.v.root.localRotation = Quaternion.Euler(0f, c.yaw, 0f);
                cerChars.Add(c);
                if (i == 0) CerCrown(c);
                if (i >= 3)
                {
                    var sm = Geo.Slab("cer_dz_star", Geo.StarPts(5, 0.15f, 0.07f), 0.05f);
                    for (int k = 0; k < 3; k++)
                    {
                        var g = Geo.Obj(sm, cerRoot, c.at, DB.Hex(0xffe45c), 0.015f, DB.Hex(0x6a5000));
                        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        g.SetActive(false);
                        cerDizzy.Add(g.transform);
                    }
                }
            }

            if (!cerFogSaved) { cerFogS = RenderSettings.fogStartDistance; cerFogE = RenderSettings.fogEndDistance; cerFogSaved = true; }
            RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 200f;
            if (!cerLightSaved)
            {
                var sl = sunObj != null ? sunObj.GetComponent<Light>() : null;
                cerSunI = sl != null ? sl.intensity : 1f;
                cerAmbS = RenderSettings.ambientSkyColor; cerAmbE = RenderSettings.ambientEquatorColor; cerAmbG = RenderSettings.ambientGroundColor;
                cerLightSaved = true;
                if (sl != null) { cerSunC = sl.color; sl.intensity = 0.78f; sl.color = DB.Hex(0xffe2c4); }
                RenderSettings.ambientSkyColor = DB.Hex(0x7a66aa);
                RenderSettings.ambientEquatorColor = DB.Hex(0x7a5064);
                RenderSettings.ambientGroundColor = DB.Hex(0x3a2842);
            }
            cerT = 0f; cerConfetti = 0f;
            snapCam = true;
            Snd.Fanfare();
            StartCoroutine(Fireworks(CerPos + new Vector3(0f, -11f, -5f)));
        }

        void EndCeremony(bool toResult = true)
        {
            if (cerRoot != null) Destroy(cerRoot.gameObject);
            cerRoot = null; cerChars.Clear(); cerBulbs.Clear(); cerStars.Clear(); cerSpot = null;
            cerFloats.Clear(); cerConfs.Clear(); cerDizzy.Clear(); cerRays = null; cerCrown = null;
            foreach (var m in cerMeshes) if (m != null) Destroy(m);
            cerMeshes.Clear();
            if (cerFogSaved) { RenderSettings.fogStartDistance = cerFogS; RenderSettings.fogEndDistance = cerFogE; cerFogSaved = false; }
            if (cerLightSaved)
            {
                var sl = sunObj != null ? sunObj.GetComponent<Light>() : null;
                if (sl != null) { sl.intensity = cerSunI; sl.color = cerSunC; }
                RenderSettings.ambientSkyColor = cerAmbS; RenderSettings.ambientEquatorColor = cerAmbE; RenderSettings.ambientGroundColor = cerAmbG;
                cerLightSaved = false;
            }
            if (cerT >= 0f && toResult) { snapCam = true; Sfx.Tick(); }
            cerT = -1f;
        }

        // ---------- 무대 ----------
        // (2026-12-09) 유저: "엔딩화면 퀄이 떨어지네" → 제미나이 그림(/mnt/project-files/ui/ref/ceremony_gemini_ref.png) 기준으로 다시 만듦
        //  · 하늘: 띠 상자 → 부드러운 노을 그라데이션 휜 배경 + 구름 + 앞뒤 두 줄 산 실루엣
        //  · 단상: 네모 상자 → 모서리 깎인 팔각 단상(금/은/동) + 넓은 무대 받침
        //  · 기둥 위 진짜 별 모양, 현수막 줄, 양옆 조명에서 내려오는 빛줄기, 1등 뒤 회전하는 햇살
        //  · 육각 수정 덩어리, 떠다니는 코인·보석, 3D 꽃가루, 1등 왕관, 패배자 머리 위 도는 별
        class CerFloat { public Transform t; public Vector3 at; public float ph, spin; }
        class CerConf { public Transform t; public Vector3 vel, rotAx; public float rotSp; }
        readonly List<CerFloat> cerFloats = new List<CerFloat>();
        readonly List<CerConf> cerConfs = new List<CerConf>();
        readonly List<Transform> cerDizzy = new List<Transform>();   // 패배자마다 별 3개 (순서대로)
        Transform cerRays, cerCrown;
        static Material cerAddMat, cerSkyMat;

        static Material CerAddMat()
        {
            if (cerAddMat != null) return cerAddMat;
            var sh = Resources.Load<Shader>("DopaminFx");
            if (sh == null) sh = Shader.Find("Dopamin/Fx");
            cerAddMat = new Material(sh);
            cerAddMat.SetFloat("_SrcBlend", 5f); // SrcAlpha
            cerAddMat.SetFloat("_DstBlend", 1f); // One (더하기 빛)
            cerAddMat.SetFloat("_Boost", 1f);
            cerAddMat.renderQueue = 3100;
            return cerAddMat;
        }

        readonly List<Mesh> cerMeshes = new List<Mesh>(); // 시상식마다 새로 만든 빛/하늘 메쉬 (끝나면 지움)
        GameObject CerMeshObj(string name, Mesh m, Transform p, Vector3 pos, Quaternion rot, Material mat)
        {
            cerMeshes.Add(m);
            var g = new GameObject(name);
            g.transform.SetParent(p, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = rot;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        // 빛줄기 원뿔: 꼭짓점(0,0,0)에서 -Y 방향으로 len, 끝 반지름 r. 꼭짓점 쪽 진하고 끝으로 갈수록 사라짐
        static Mesh CerBeamMesh(float len, float r, Color c)
        {
            const int seg = 20, rings = 6;
            var v = new List<Vector3>(); var t = new List<int>(); var col = new List<Color>();
            for (int j = 0; j <= rings; j++)
            {
                float f = j / (float)rings;
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float rr = Mathf.Lerp(0.08f, r, f);
                    v.Add(new Vector3(Mathf.Cos(a) * rr, -len * f, Mathf.Sin(a) * rr));
                    col.Add(new Color(c.r, c.g, c.b, c.a * (1f - f) * (1f - f)));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * seg + i, b = j * seg + (i + 1) % seg, cc = a + seg, d = b + seg;
                    t.AddRange(new[] { a, cc, b, b, cc, d });
                }
            var m = new Mesh { name = "cer_beam" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(col); m.RecalculateBounds();
            return m;
        }

        // 1등 뒤 햇살: 가운데서 퍼지는 삼각형 n개 (XY 평면)
        static Mesh CerRaysMesh(int n, float r, Color c)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var col = new List<Color>();
            for (int i = 0; i < n; i++)
            {
                float a0 = (i - 0.22f) / n * Mathf.PI * 2f, a1 = (i + 0.22f) / n * Mathf.PI * 2f;
                int b = v.Count;
                v.Add(Vector3.zero); v.Add(new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0f)); v.Add(new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f));
                col.Add(c); col.Add(new Color(c.r, c.g, c.b, 0f)); col.Add(new Color(c.r, c.g, c.b, 0f));
                t.AddRange(new[] { b, b + 1, b + 2 });
            }
            var m = new Mesh { name = "cer_rays" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(col); m.RecalculateBounds();
            return m;
        }

        // 둥근 빛 번짐 (가운데 진하고 바깥으로 사라지는 원판, XY 평면)
        static Mesh CerGlowMesh(float r, Color c)
        {
            const int seg = 28;
            var v = new List<Vector3> { Vector3.zero }; var col = new List<Color> { c }; var t = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); col.Add(new Color(c.r, c.g, c.b, 0f));
                t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % seg });
            }
            var m = new Mesh { name = "cer_glow" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(col); m.RecalculateBounds();
            return m;
        }

        // 휜 하늘 배경: 카메라 쪽을 감싸는 원통 조각, 높이에 따라 노을 색 (조명/안개 없음)
        static Mesh CerSkyMesh()
        {
            Color[] key = { DB.Hex(0xf6a06a), DB.Hex(0xe8787a), DB.Hex(0xb85a92), DB.Hex(0x74428f), DB.Hex(0x3a2c6c), DB.Hex(0x221c4e) };
            float[] at = { 0f, 0.14f, 0.32f, 0.55f, 0.8f, 1f };
            const int cols = 40, rows = 24;
            const float R = 30f, H = 30f, a0 = -80f, a1 = 80f;
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int j = 0; j <= rows; j++)
            {
                float f = j / (float)rows;
                Color k = key[key.Length - 1];
                for (int q = 0; q < at.Length - 1; q++)
                    if (f <= at[q + 1]) { k = Color.Lerp(key[q], key[q + 1], Mathf.SmoothStep(0f, 1f, (f - at[q]) / (at[q + 1] - at[q]))); break; }
                for (int i = 0; i <= cols; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)cols) * Mathf.Deg2Rad;
                    v.Add(new Vector3(Mathf.Sin(a) * R, -2f + f * H, -Mathf.Cos(a) * R));
                    // 가운데(1등 뒤) 지평선 쪽이 살짝 더 밝게
                    float centre = Mathf.Exp(-Mathf.Pow(a / 0.6f, 2f)) * Mathf.Clamp01(1f - f * 2.2f);
                    c.Add(Color.Lerp(k, DB.Hex(0xffc890), centre * 0.45f));
                }
            }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int a = j * (cols + 1) + i, b = a + 1, cc = a + cols + 1, d = cc + 1;
                    t.AddRange(new[] { a, cc, b, b, cc, d }); // 하늘 셰이더는 앞면을 버림(Cull Front) → 면이 카메라 반대쪽을 보게
                }
            var m = new Mesh { name = "cer_sky" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(c); m.RecalculateBounds();
            return m;
        }

        void BuildCerStage(Transform R)
        {
            cerFloats.Clear(); cerConfs.Clear(); cerDizzy.Clear(); cerRays = null; cerCrown = null;

            // ---- 하늘 ----
            if (cerSkyMat == null)
            {
                cerSkyMat = new Material(Toon.SkyShader != null ? Toon.SkyShader : Toon.Shader);
                cerSkyMat.renderQueue = 1001; // 게임 하늘 돔보다 나중에 그려서 위에 덮음
            }
            CerMeshObj("cer_sky", CerSkyMesh(), R, new Vector3(0f, 0f, 6f), Quaternion.identity, cerSkyMat);
            // 지평선 근처 큰 해 번짐 + 구름
            CerMeshObj("cer_sunglow", CerGlowMesh(9f, new Color(1f, 0.78f, 0.5f, 0.35f)), R, new Vector3(0f, 1.5f, -18f), Quaternion.identity, CerAddMat());
            for (int i = 0; i < 7; i++)
            {
                float x = -20f + i * 6.5f + U.R(-1.5f, 1.5f), y = U.R(8f, 14f);
                Color cc = Color.Lerp(DB.Hex(0xf0a0b0), DB.Hex(0xb07ab8), Mathf.InverseLerp(8f, 14f, y));
                for (int k = 0; k < 3; k++)
                    Toon.Prim(PrimitiveType.Sphere, R, new Vector3(x + (k - 1) * U.R(1.3f, 1.9f), y + (k == 1 ? 0.35f : 0f), -17f), new Vector3(U.R(2.6f, 3.6f), U.R(1f, 1.5f), 1f), cc, 0f, cc * 0.55f);
            }
            // 산 실루엣 두 줄 (먼 줄은 흐리게, 가까운 줄은 진하게)
            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? -15f : -11f;
                Color mc = row == 0 ? DB.Hex(0xa45e7c) : DB.Hex(0x6c3a56);
                Color me = row == 0 ? DB.Hex(0x4a2038) : DB.Hex(0x220e1c);
                for (int i = 0; i < 8; i++)
                {
                    float w = U.R(4f, 7f), h = row == 0 ? U.R(3f, 5.5f) : U.R(2f, 3.8f);
                    var pts = new List<Vector2> { new Vector2(-w / 2f, 0f), new Vector2(w / 2f, 0f), new Vector2(w * 0.32f, h * 0.7f), new Vector2(w * 0.2f, h), new Vector2(-w * 0.15f, h * 0.95f), new Vector2(-w * 0.3f, h * 0.62f) };
                    var g = Geo.Obj(Geo.Slab("cer_mesa_" + row + "_" + i, pts, 1f), R, new Vector3(-24f + i * 6.8f + U.R(-1f, 1f), -0.1f, z), mc, 0f, me);
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            // ---- 바닥 ----
            Toon.Prim(PrimitiveType.Cube, R, new Vector3(0f, -0.2f, 2f), new Vector3(80f, 0.2f, 40f), DB.Hex(0xc8865e), 0f);
            for (int i = 0; i < 26; i++) // 얼룩 (살짝 진한 모래)
            {
                Vector3 p = new Vector3(U.R(-14f, 14f), -0.09f, U.R(-9f, 7f));
                if (Mathf.Abs(p.x) < 5.5f && Mathf.Abs(p.z) < 2.2f) continue;
                float s = U.R(1.2f, 3f);
                Toon.Prim(PrimitiveType.Cylinder, R, p, new Vector3(s, 0.02f, s * U.R(0.5f, 0.8f)), DB.Hex(0xb47454), 0f);
            }
            for (int i = 0; i < 22; i++) // 돌멩이
            {
                Vector3 p = new Vector3(U.R(-11f, 11f), 0.02f, U.R(-4f, 6.5f));
                if (Mathf.Abs(p.x) < 5.6f && p.z < 2.4f) continue;
                if (Mathf.Abs(p.x) < 6.5f && p.z > 1.8f && p.z < 4.2f) continue; // 누워 있는 자리 비우기
                Toon.Prim(PrimitiveType.Sphere, R, p, new Vector3(U.R(0.2f, 0.55f), U.R(0.14f, 0.28f), U.R(0.2f, 0.5f)), DB.Hex(0x7a5a6a), 0.03f);
            }

            // ---- 양옆 기지 건물 (둥근 돔 + 불 켜진 창 + 안테나) ----
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 b = new Vector3(s * 10.5f, 0f, -5f);
                Toon.Prim(PrimitiveType.Cylinder, R, b + new Vector3(0f, 1.1f, 0f), new Vector3(5.6f, 1.1f, 5.6f), DB.Hex(0x8e7ea6), 0.03f);
                Toon.Prim(PrimitiveType.Cylinder, R, b + new Vector3(0f, 2.25f, 0f), new Vector3(5.9f, 0.08f, 5.9f), DB.Hex(0x6a5a80), 0.02f);
                Toon.Prim(PrimitiveType.Sphere, R, b + new Vector3(0f, 2.3f, 0f), new Vector3(5f, 3.4f, 5f), DB.Hex(0xb2a4c8), 0.03f);
                for (int k = 0; k < 3; k++)
                {
                    float a = (-s * 35f + (k - 1) * 22f) * Mathf.Deg2Rad;
                    var w = Toon.Prim(PrimitiveType.Cube, R, b + new Vector3(Mathf.Sin(a) * 2.75f, 1.2f, Mathf.Cos(a) * 2.75f), new Vector3(0.9f, 0.45f, 0.08f), DB.Hex(0x7af0ff), 0.02f, DB.Hex(0x3ab0c8));
                    w.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                }
                Toon.Prim(PrimitiveType.Cylinder, R, b + new Vector3(-s * 0.8f, 4.6f, 0.4f), new Vector3(0.08f, 0.8f, 0.08f), DB.Hex(0x6a5a70), 0.02f);
                Toon.Prim(PrimitiveType.Sphere, R, b + new Vector3(-s * 0.8f, 5.45f, 0.4f), Vector3.one * 0.26f, DB.Hex(0xff6a7a), 0.02f, DB.Hex(0xc02a40));
            }

            // ---- 무대 받침 + 단상 1·2·3 (팔각, 윗모서리 깎임) ----
            var plat = Geo.Lathe("cer_plat", new[] { new Vector2(0f, 0f), new Vector2(5.4f, 0f), new Vector2(5.4f, 0.12f), new Vector2(5.2f, 0.22f), new Vector2(0f, 0.22f) }, 40);
            Geo.Obj(plat, R, new Vector3(0f, -0.1f, 0.3f), Vector3.zero, new Vector3(1f, 1f, 0.42f), DB.Hex(0x9a8aa6), 0.02f);
            for (int i = 0; i < 3; i++)
            {
                float h = CerH[i];
                var prof = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, h - 0.16f), new Vector2(0.9f, h), new Vector2(0f, h) };
                var m = Geo.Lathe("cer_pod_" + i, prof, 8);
                Geo.Obj(m, R, new Vector3(CerX[i], 0.12f, 0f), new Vector3(0f, 22.5f, 0f), new Vector3(1.42f, 1f, 1.3f), CerSide[i], 0.025f);
                // 윗면 테두리 (밝은 색) + 윗면 살짝 빛
                var cap = Geo.Lathe("cer_podcap", new[] { new Vector2(0f, 0f), new Vector2(0.92f, 0f), new Vector2(0.92f, 0.06f), new Vector2(0f, 0.06f) }, 8);
                Geo.Obj(cap, R, new Vector3(CerX[i], 0.12f + h - 0.02f, 0f), new Vector3(0f, 22.5f, 0f), new Vector3(1.42f, 1f, 1.3f), CerTop[i], 0.02f, CerTop[i] * 0.18f);
            }
            // 1등 뒤 회전 햇살 + 빛 번짐
            CerMeshObj("cer_glow1", CerGlowMesh(3.4f, new Color(1f, 0.85f, 0.45f, 0.5f)), R, new Vector3(0f, 3.6f, -0.9f), Quaternion.identity, CerAddMat());
            cerRays = CerMeshObj("cer_rays", CerRaysMesh(14, 6.5f, new Color(1f, 0.86f, 0.5f, 0.24f)), R, new Vector3(0f, 3.6f, -1f), Quaternion.identity, CerAddMat()).transform;

            // ---- 현수막 기둥 + 별 ----
            var starMesh = Geo.Slab("cer_star", Geo.StarPts(5, 0.78f, 0.36f), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(s * 4.7f, 2.7f, -1.6f), new Vector3(0.26f, 2.7f, 0.26f), DB.Hex(0x6e4c56), 0.025f);
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(s * 4.7f, 0.15f, -1.6f), new Vector3(0.6f, 0.15f, 0.6f), DB.Hex(0x5a3e48), 0.025f);
                var st = Geo.Obj(starMesh, R, new Vector3(s * 4.7f, 5.95f, -1.6f), DB.Hex(0xffc92e), 0.035f, DB.Hex(0x5a3a00));
                cerStars.Add(st.transform);
            }
            // 현수막: 처지는 체크무늬 두 줄 + 위아래 줄
            const int cols = 16;
                        for (int i = 0; i < cols; i++)
                for (int r = 0; r < 2; r++)
                {
                    float x = Mathf.Lerp(-4.4f, 4.4f, (i + 0.5f) / cols);
                    float sag = -Mathf.Cos((x / 4.7f) * Mathf.PI * 0.5f) * 0.5f;
                    Color c = (i + r) % 2 == 0 ? DB.Hex(0xf06a70) : DB.Hex(0xffe4d0);
                    var q = Toon.Prim(PrimitiveType.Cube, R, new Vector3(x, 5.3f - r * 0.55f + sag, -1.6f), new Vector3(8.8f / cols + 0.01f, 0.56f, 0.05f), c, 0f);
                    q.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin((x / 4.7f) * Mathf.PI * 0.5f) * 8f);
                }
            for (int r = 0; r < 2; r++)
            {
                var path = new Vector3[17];
                for (int i = 0; i < path.Length; i++)
                {
                    float x = Mathf.Lerp(-4.7f, 4.7f, i / 16f);
                    path[i] = new Vector3(x, 5.58f - r * 1.1f - Mathf.Cos((x / 4.7f) * Mathf.PI * 0.5f) * 0.5f, -1.6f);
                }
                Geo.Obj(Geo.Tube("cer_rope_" + r, path, u => 0.04f, 6), R, Vector3.zero, DB.Hex(0x6e4c56), 0f);
            }

            // ---- 양옆 조명 + 빛줄기 ----
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 top = new Vector3(s * 7.4f, 6.6f, -2.6f);
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(s * 7.4f, 3.3f, -2.6f), new Vector3(0.2f, 3.3f, 0.2f), DB.Hex(0x3e3248), 0.02f);
                Vector3 aim = new Vector3(CerX[0] + s * 1.2f, 1.2f, 0.4f);
                Quaternion q = Quaternion.FromToRotation(Vector3.down, (aim - top).normalized);
                var head = Toon.Prim(PrimitiveType.Cylinder, R, top, new Vector3(0.95f, 0.45f, 0.95f), DB.Hex(0x2e2638), 0.03f);
                head.transform.localRotation = q;
                var lens = Toon.Prim(PrimitiveType.Cylinder, R, top + q * Vector3.down * 0.47f, new Vector3(0.78f, 0.02f, 0.78f), DB.Hex(0xfff2c0), 0f, DB.Hex(0xffe6a0));
                lens.transform.localRotation = q;
                CerMeshObj("cer_beam", CerBeamMesh((aim - top).magnitude * 1.05f, 2.2f, new Color(1f, 0.88f, 0.62f, 0.26f)), R, top + q * Vector3.down * 0.5f, q, CerAddMat());
            }

            // ---- 수정 덩어리 (육각 뾰족) ----
            var crys = Geo.Lathe("cer_crys", new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0.02f), new Vector2(0.3f, 0.72f), new Vector2(0f, 1f) }, 6, null, true);
            for (int s = -1; s <= 1; s += 2)
                for (int cl = 0; cl < 2; cl++)
                {
                    Vector3 c0 = new Vector3(s * (cl == 0 ? 6.1f : 8.6f), 0f, cl == 0 ? 0.6f : -0.8f);
                    bool gold = cl == 0;
                    Color cc = gold ? DB.Hex(0xf0b830) : DB.Hex(0x9c6aff);
                    Color ce = gold ? DB.Hex(0x4a3000) : DB.Hex(0x34146e);
                    int n = gold ? 5 : 4;
                    for (int k = 0; k < n; k++)
                    {
                        float h = (k == 0 ? 2f : U.R(0.9f, 1.5f)) * (gold ? 1f : 0.75f);
                        Vector3 off = k == 0 ? Vector3.zero : new Vector3(U.R(-0.6f, 0.6f), 0f, U.R(-0.45f, 0.45f));
                        Geo.Obj(crys, R, c0 + off, new Vector3(U.R(-22f, 22f), U.R(0f, 60f), U.R(-22f, 22f)), new Vector3(h * 0.9f, h, h * 0.9f), cc, 0.03f, ce);
                    }
                    if (gold) CerMeshObj("cer_cglow", CerGlowMesh(1.8f, new Color(1f, 0.8f, 0.3f, 0.3f)), R, c0 + new Vector3(0f, 0.9f, 0.6f), Quaternion.identity, CerAddMat());
                }

            // ---- 떠다니는 코인·보석 ----
            var gem = Geo.Lathe("cer_gem", new[] { new Vector2(0f, 0f), new Vector2(0.32f, 0.38f), new Vector2(0.22f, 0.62f), new Vector2(0f, 0.7f) }, 6, null, true);
            Vector3[] fl = { new Vector3(-6.6f, 5.4f, -3f), new Vector3(6.4f, 5.2f, -3f), new Vector3(-3.2f, 4.3f, -1f), new Vector3(3.4f, 4.6f, -1f), new Vector3(-8.6f, 3.6f, -1.5f), new Vector3(8.8f, 3.9f, -1.5f), new Vector3(-1.8f, 6.8f, -2.6f), new Vector3(2.3f, 7f, -2.6f) };
            for (int i = 0; i < fl.Length; i++)
            {
                Transform t;
                if (i % 2 == 0)
                {
                    t = Geo.Node(R, "cer_coin", fl[i]);
                    var c = Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.62f, 0.05f, 0.62f), DB.Hex(0xffc93a), 0.04f, DB.Hex(0x4a3000));
                    c.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var d = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0f, 0.035f), new Vector3(0.38f, 0.02f, 0.38f), DB.Hex(0xf0a020), 0f);
                    d.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
                else
                {
                    t = Geo.Node(R, "cer_gem", fl[i]);
                    Geo.Obj(gem, t, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xa070ff), 0.03f, DB.Hex(0x3a1880));
                }
                cerFloats.Add(new CerFloat { t = t, at = fl[i], ph = i * 1.3f, spin = U.R(60f, 110f) * (i % 3 == 0 ? -1f : 1f) });
            }

            // ---- 3D 꽃가루 (네모 조각 + 리본) ----
            Color[] cc2 = { DB.Hex(0xffc93c), DB.Hex(0xff7eb6), DB.Hex(0x6fd6ff), DB.Hex(0xb070ff), DB.Hex(0x7dffa8), DB.Hex(0xfff2e0) };
            for (int i = 0; i < 70; i++)
            {
                Color c = cc2[i % cc2.Length];
                bool ribbon = i % 5 == 0;
                var g = Toon.Prim(PrimitiveType.Cube, R, new Vector3(U.R(-8f, 8f), U.R(0f, 9f), U.R(-3f, 4f)), ribbon ? new Vector3(0.05f, 0.42f, 0.02f) : new Vector3(0.16f, 0.1f, 0.012f), c, 0f, c * 0.35f);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cerConfs.Add(new CerConf { t = g.transform, vel = new Vector3(U.R(-0.4f, 0.4f), U.R(-1.6f, -0.9f), U.R(-0.2f, 0.2f)), rotAx = Random.onUnitSphere, rotSp = U.R(180f, 420f) });
            }

            // ---- 조명 ----
            var lg = new GameObject("cer_spot");
            lg.transform.SetParent(R, false);
            lg.transform.localPosition = new Vector3(0f, 5.5f, 3f);
            cerSpot = lg.AddComponent<Light>();
            cerSpot.type = LightType.Point;
            cerSpot.color = DB.Hex(0xffdc9a);
            cerSpot.range = 12f;
            cerSpot.intensity = 1.2f;
            var l2 = new GameObject("cer_rim").AddComponent<Light>();
            l2.transform.SetParent(R, false);
            l2.transform.localPosition = new Vector3(0f, 4f, -4f); // 뒤에서 비추는 분홍 테두리 빛
            l2.type = LightType.Point; l2.color = DB.Hex(0xff8ab0); l2.range = 9f; l2.intensity = 0.9f;
        }

        // 1등 왕관 (모자를 썼으면 모자 위에 둥둥)
        void CerCrown(CerChar c)
        {
            var f = CosBuild.FitOf(c.p.race.id);
            bool hat = c.p.look != null && c.p.look.hat != "hat_none";
            var t = Geo.Node(c.v.body, "cer_crown", new Vector3(0f, f.head - f.minY + (hat ? 0.62f : 0.02f) * f.w, f.hz), Vector3.zero, f.w * 0.9f);
            var band = Geo.Lathe("cer_crown_band", new[] { new Vector2(0.3f, 0f), new Vector2(0.34f, 0f), new Vector2(0.36f, 0.16f), new Vector2(0.32f, 0.16f), new Vector2(0.3f, 0f) }, 24, null, false);
            Geo.Obj(band, t, Vector3.zero, DB.Hex(0xffc92e), 0.03f, DB.Hex(0x5a3a00));
            var spike = Geo.Lathe("cer_crown_spike", new[] { new Vector2(0.07f, 0f), new Vector2(0f, 0.2f) }, 8, null, true);
            for (int k = 0; k < 5; k++)
            {
                float a = k / 5f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Sin(a) * 0.335f, 0.15f, Mathf.Cos(a) * 0.335f);
                Geo.Obj(spike, t, p, DB.Hex(0xffc92e), 0.03f, DB.Hex(0x5a3a00));
                Toon.Prim(PrimitiveType.Sphere, t, p + Vector3.up * 0.22f, Vector3.one * 0.07f, DB.Hex(0xfff0a0), 0.02f, DB.Hex(0x806020));
            }
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0f, 0.08f, 0.35f), Vector3.one * 0.1f, DB.Hex(0xff4a6a), 0.02f, DB.Hex(0x601020));
            cerCrown = t;
        }

        // ---------- 매 프레임 ----------
        void UpdateCeremony(float dt)
        {
            if (!CeremonyOn) return;
            cerT += dt;
            if (cerT > CerBtnAt && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Pad.Down(PadIn.A))) { EndCeremony(); return; }

            foreach (var c in cerChars)
            {
                var v = c.v;
                if (v == null || v.root == null) continue;
                float t = cerT + c.seed;
                if (c.rank < 3)
                {
                    // 단상 위: 처음 0.5초는 퐁 하고 떨어지며 등장, 그다음 각자 승리 춤 (2·3등은 조금 늦게 시작)
                    float drop = Mathf.Clamp01((cerT - c.rank * 0.25f) / 0.5f);
                    v.root.localPosition = c.at + Vector3.up * (1f - drop * drop) * 4f;
                    v.root.localRotation = Quaternion.Euler(0f, c.yaw, 0f);
                    v.Animate(t, 0f, false);
                    if (drop >= 1f)
                    {
                        float et = cerT - c.rank * 0.25f - 0.5f;
                        string emote = string.IsNullOrEmpty(c.p.look.emote) ? "emote_hop" : c.p.look.emote;
                        if (c.rank > 0) et *= 0.85f; // 2·3등은 조금 느긋하게
                        CosBuild.Emote(v, emote, et);
                        EmoteFx(emote, v.root.position, et, dt, 1f);
                    }
                    CosBuild.Bob(v, cerT);
                    if (c.rank == 0 && U.Chance(dt * 5f)) // 1등 주위 반짝이
                        fx.Puff(v.root.position + Vector3.up * 1f + Random.insideUnitSphere * 1.2f, DB.Hex(0xfff38a), 0.1f, 0.8f, Vector3.up * 0.6f, 0.4f);
                }
                else
                {
                    // 그림처럼: 바닥에 납작하게 퍼져 엎어짐 (얼굴은 카메라 쪽으로 살짝 숙임) + 머리 위로 별이 빙글빙글 (어질어질)
                    v.Animate(t * 0.3f, 0f, false);
                    float fall = U.Sstep(0.2f, 0.6f, cerT - (c.rank - 3) * 0.12f); // 처음엔 서 있다가 털썩
                    float wob = Mathf.Sin(t * 1.6f) * 0.03f;
                    float twitch = Mathf.Repeat(t, 3.7f) < 0.2f ? Mathf.Sin(Mathf.Repeat(t, 3.7f) / 0.2f * Mathf.PI) * 0.08f : 0f;
                    float sq = (Mathf.Lerp(1f, 0.58f, fall) + wob + twitch) * CerLoseK;    // 납작
                    float wide = Mathf.Lerp(1f, 1.28f, fall) * CerLoseK;                // 옆으로 퍼짐
                    Quaternion R = Quaternion.Euler(-10f * fall, 0f, Mathf.Sin(t * 0.7f + c.seed) * 5f * fall);
                    v.body.localRotation = R;
                    v.body.localScale = new Vector3(wide, sq, wide);
                    v.body.localPosition = Vector3.zero;
                    // 어질어질 별 3개가 머리 위를 빙글빙글 (3D 별)
                    int di = (c.rank - 3) * 3;
                    for (int k = 0; k < 3 && di + k < cerDizzy.Count; k++)
                    {
                        var dz = cerDizzy[di + k];
                        if (dz == null) continue;
                        dz.gameObject.SetActive(fall >= 1f);
                        float a = t * 2.6f + k * 2.094f;
                        dz.localPosition = c.at + new Vector3(Mathf.Cos(a) * 0.55f, 0.9f + Mathf.Sin(a * 2f) * 0.05f, Mathf.Sin(a) * 0.4f);
                        dz.localRotation = Quaternion.Euler(0f, 0f, t * 200f + k * 40f);
                    }
                }
            }

            // 3D 꽃가루: 빙글빙글 돌며 떨어지고, 바닥에 닿으면 위로 다시
            for (int i = 0; i < cerConfs.Count; i++)
            {
                var cf = cerConfs[i];
                if (cf.t == null) continue;
                Vector3 p = cf.t.localPosition + (cf.vel + new Vector3(Mathf.Sin(cerT * 2f + i) * 0.5f, 0f, 0f)) * dt;
                if (p.y < 0.05f) p = new Vector3(U.R(-8f, 8f), U.R(8.5f, 10f), U.R(-3f, 4f));
                cf.t.localPosition = p;
                cf.t.Rotate(cf.rotAx, cf.rotSp * dt, Space.Self);
            }
            // 떠다니는 코인·보석
            foreach (var f in cerFloats)
            {
                if (f.t == null) continue;
                f.t.localPosition = f.at + Vector3.up * Mathf.Sin(cerT * 1.3f + f.ph) * 0.2f;
                f.t.localRotation = Quaternion.Euler(0f, cerT * f.spin + f.ph * 40f, 0f);
            }
            if (cerRays != null) cerRays.localRotation = Quaternion.Euler(0f, 0f, cerT * 9f);
            if (cerCrown != null) cerCrown.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cerT * 3f) * 6f);
            // 전구 깜빡 + 조명 살짝 일렁
            for (int i = 0; i < cerBulbs.Count; i++)
                if (cerBulbs[i] != null) cerBulbs[i].enabled = ((i + Mathf.FloorToInt(cerT * 4f)) % 3) != 0;
            for (int i = 0; i < cerStars.Count; i++) if (cerStars[i] != null) cerStars[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cerT * 2f + i) * 12f);
            if (cerSpot != null) cerSpot.intensity = 1.2f + Mathf.Sin(cerT * 2.3f) * 0.15f;
        }

        // Game.LateUpdate 에서: 시상식 중이면 카메라를 놓고 true
        bool CeremonyCamera()
        {
            if (!CeremonyOn || cam == null) return false;
            // 처음엔 1등 가까이서 시작해 천천히 뒤로 물러나 전체 구도 (테일즈런너식 정면 시상대)
            float e = U.Sstep(0.3f, 2.6f, cerT);
            // 유저(2026-12-08): 시상대가 더 앞으로, 크게 → 가까이서 살짝 내려다보는 정면
            // 유저(2026-12-16): 화면 밑이 잘림(앞줄에 누운 4~6등과 이름표가 화면 아래 끝에 걸림)
            // → 마지막 구도를 조금 뒤·위로 빼고 시선을 낮춰, 누운 줄이 화면 아래에서 약 80% 높이에 오게 함
            Vector3 near = new Vector3(0f, 3.3f, 4.6f), far = new Vector3(0f, 3.9f, 10.4f);
            Vector3 lkN = new Vector3(0f, 3.4f, 0f), lkF = new Vector3(0f, 1.75f, 1.0f);
            Vector3 sway = new Vector3(Mathf.Sin(cerT * 0.35f) * 0.35f, Mathf.Sin(cerT * 0.5f) * 0.12f, 0f);
            cam.transform.position = CerPos + Vector3.Lerp(near, far, e) + sway * e;
            cam.transform.LookAt(CerPos + Vector3.Lerp(lkN, lkF, e));
            return true;
        }

        // ---------- 글씨 ----------
        // 유저(2026-12-09): 밝은 무대 위에서 글씨가 안 보임 → 위·아래에 어두운 띠, 이름표는 어두운 알약 바탕, 큰 글씨는 진한 테두리
        void InitCerStyles()
        {
            if (cerStT != null) return;
            cerStT = new GUIStyle(sHuge) { fontSize = 58, richText = true };
            cerStS = new GUIStyle(sCenter) { fontSize = 26, richText = true };
            cerStName = new GUIStyle(sCenter) { fontSize = 20, richText = true, wordWrap = false };
            cerStLose = new GUIStyle(sCenter) { fontSize = 16, richText = true, wordWrap = false };
            cerStHint = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = false, clipping = TextClipping.Overflow };
            cerStBtn = new GUIStyle(sBtnPri) { fontSize = 22 };
            cerStDark = new GUIStyle(sHuge) { richText = false };
        }

        static readonly GUIContent cerTmp = new GUIContent();
        static readonly System.Text.RegularExpressions.Regex CerRx = new System.Text.RegularExpressions.Regex("</?color[^>]*>");

        // 진한 테두리 글씨 (8방향으로 어두운 글씨를 깔고 위에 진짜 글씨)
        void CerOutline(Rect r, string text, GUIStyle st, float w, float a)
        {
            cerStDark.font = st.font; cerStDark.fontSize = st.fontSize; cerStDark.fontStyle = st.fontStyle;
            cerStDark.alignment = st.alignment; cerStDark.wordWrap = st.wordWrap; cerStDark.clipping = st.clipping; cerStDark.padding = st.padding;
            cerStDark.normal.textColor = new Color(0.08f, 0.03f, 0.14f, a);
            string plain = CerRx.Replace(text, "");
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(ang) * w, r.y + Mathf.Sin(ang) * w, r.width, r.height), plain, cerStDark);
            }
            GUI.Label(new Rect(r.x + w * 0.4f, r.y + w * 1.6f, r.width, r.height), plain, cerStDark); // 아래쪽 그림자
            GUI.Label(r, text, st);
        }

        // 글씨 폭에 맞춘 어두운 알약 바탕 + 글씨
        void CerTag(Vector2 c, float y, string text, GUIStyle st, float h)
        {
            cerTmp.text = text;
            float w = st.CalcSize(cerTmp).x + 26f;
            Rect r = new Rect(c.x - w / 2f, y, w, h);
            Fill(r, new Color(0.07f, 0.04f, 0.14f, 0.72f), h / 2f);
            GUI.Label(r, text, st);
        }

        void DrawCeremony()
        {
            if (!CeremonyOn || cam == null) return;
            InitCerStyles();
            float inA = Mathf.Clamp01(cerT / 0.5f);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, inA);

            // 위: 어두운 띠 (아래로 갈수록 옅게) + 시상식 제목 + 우승자
            for (int k = 0; k < 14; k++) // 위에서 아래로 옅어지는 띠 (무대를 너무 가리지 않게)
                Fill(new Rect(0, k * 10f, VW, 10f), new Color(0.06f, 0.03f, 0.12f, 0.62f * (1f - k / 14f)));
            CerOutline(new Rect(0, 18, VW, 70), L.T("<color=#ffd34d>★ 정착민 선정식 ★</color>"), cerStT, 3f, 0.95f);
            if (winner != null)
                CerOutline(new Rect(0, 88, VW, 38), "<color=" + Hx(Color.Lerp(winner.race.col, Color.white, 0.4f)) + ">" + winner.name + L.T("</color> 정착 확정!") + (winner == me ? L.T("  <color=#ffd34d>(나)</color>") : ""), cerStS, 2f, 0.95f);

            // (2026-12-09) 단상 숫자는 없앰: 단 높이로 등수가 보임
            // 이름표
            foreach (var c in cerChars)
            {
                if (c.v == null || c.v.root == null) continue;
                Vector2 s;
                bool top = c.rank < 3;
                Vector3 wp = c.v.root.position + (top ? Vector3.up * 2.5f : new Vector3(0f, -0.1f, 0.8f)); // 누운 사람은 몸 앞 바닥
                if (!CerScreen(wp, out s)) continue;
                string nm = (c.p == me ? "<color=#ffd34d>" + c.p.name + "</color>" : "<color=" + Hx(Color.Lerp(c.p.race.col, Color.white, 0.55f)) + ">" + c.p.name + "</color>");
                if (top)
                {
                    string head = c.rank == 0 ? L.T("<color=#ffd34d>정착민</color>  ") : "";
                    CerTag(s, s.y - 32, head + nm, cerStName, 32f);
                }
                else CerTag(s, s.y, nm, cerStLose, 26f); // 유저(2026-12-09): 4·5·6등은 등수 없이 이름만
            }
            GUI.color = old;

            // 아래: 결과 보기 (뒤에 어두운 띠)
            if (cerT > CerBtnAt)
            {
                float a = Mathf.Clamp01((cerT - CerBtnAt) / 0.4f);
                GUI.color = new Color(1f, 1f, 1f, a);
                // 오른쪽 아래 구석 (가운데는 누운 캐릭터들 자리)
                // 유저(2026-12-17): 아래 "Space / Enter" 글자가 잘림 → 화면 끝에서 더 올리고, 글자 크기에 맞춰 띠·칸 높이를 잼
                Rect br = new Rect(VW - 300, VH - 132, 270, 58);
                if (GUI.Button(br, L.T("결과 보기  ▶"), cerStBtn)) EndCeremony();
                string hint = "<color=#e6e0ff>Space / Enter</color>";
                Vector2 hs = cerStHint.CalcSize(Tmp(hint));
                float hh = Mathf.Max(26f, hs.y + 8f), hw = Mathf.Max(170f, hs.x + 28f);
                Rect hr = new Rect(br.center.x - hw / 2f, br.yMax + 8f, hw, hh);
                Fill(hr, new Color(0.07f, 0.04f, 0.14f, 0.72f), hh / 2f);
                GUI.Label(hr, hint, cerStHint);
                GUI.color = old;
            }
        }

        // 월드 → IMGUI 가상 좌표 (uiScale 반영). 카메라 뒤면 false
        bool CerScreen(Vector3 w, out Vector2 s)
        {
            Vector3 sp = cam.WorldToScreenPoint(w);
            s = new Vector2(sp.x / uiScale, (Screen.height - sp.y) / uiScale);
            return sp.z > 0f;
        }
    }
}
