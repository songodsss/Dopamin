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
        const float CerBtnAt = 1.6f;                                   // 결과 보기 버튼이 나오는 때

        class CerChar { public Miner p; public CharVisual v; public int rank; public Vector3 at; public float yaw, seed; }

        Transform cerRoot;
        readonly List<CerChar> cerChars = new List<CerChar>();
        readonly List<Renderer> cerBulbs = new List<Renderer>();
        Light cerSpot;
        float cerT = -1f, cerFogS, cerFogE, cerConfetti;
        bool cerFogSaved;
        public bool CeremonyOn { get { return cerT >= 0f && cerRoot != null; } }

        // 단상: 순위별 x 위치, 높이, 윗면 색
        static readonly float[] CerX = { 0f, -2.7f, 2.7f };
        static readonly float[] CerH = { 1.55f, 1.05f, 0.65f };
        static readonly Color[] CerTop = { DB.Hex(0xffcf4a), DB.Hex(0xd6def0), DB.Hex(0xe3a066) };
        static readonly Color[] CerSide = { DB.Hex(0xff8fbf), DB.Hex(0x8fd0ff), DB.Hex(0xa8e890) };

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
                    c.yaw = i == 1 ? 14f : i == 2 ? -14f : 0f; // 2·3등은 살짝 가운데 쪽으로
                }
                else
                {
                    // 4등부터: 단상 앞 바닥에 나란히 누움
                    int n = standings.Count - 3, j = i - 3;
                    float x = (j - (n - 1) / 2f) * 2.1f;
                    c.at = new Vector3(x, 0f, 2.9f + (j % 2) * 0.35f);
                    c.yaw = (j % 2 == 0 ? 1f : -1f) * 20f;
                }
                c.v.root.localPosition = c.at;
                c.v.root.localRotation = Quaternion.Euler(0f, c.yaw, 0f);
                cerChars.Add(c);
            }

            if (!cerFogSaved) { cerFogS = RenderSettings.fogStartDistance; cerFogE = RenderSettings.fogEndDistance; cerFogSaved = true; }
            RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 200f;
            cerT = 0f; cerConfetti = 0f;
            snapCam = true;
            Snd.Fanfare();
            StartCoroutine(Fireworks(CerPos + new Vector3(0f, -12f, -10f)));
        }

        void EndCeremony(bool toResult = true)
        {
            if (cerRoot != null) Destroy(cerRoot.gameObject);
            cerRoot = null; cerChars.Clear(); cerBulbs.Clear(); cerSpot = null;
            if (cerFogSaved) { RenderSettings.fogStartDistance = cerFogS; RenderSettings.fogEndDistance = cerFogE; cerFogSaved = false; }
            if (cerT >= 0f && toResult) { snapCam = true; Sfx.Tick(); }
            cerT = -1f;
        }

        // ---------- 무대 ----------
        void BuildCerStage(Transform R)
        {
            // 바닥: 둥근 무대 + 가운데 빨간 카펫
            Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(0f, -0.05f, 0.5f), new Vector3(16f, 0.1f, 12f), DB.Hex(0x5a3f8f), 0.002f);
            Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(0f, 0.01f, 0.5f), new Vector3(13f, 0.04f, 9.5f), DB.Hex(0x7a5ab8), 0.002f);
            Toon.Prim(PrimitiveType.Cube, R, new Vector3(0f, 0.04f, 4.5f), new Vector3(2.2f, 0.04f, 7f), DB.Hex(0xd9465f), 0.002f);
            // 아래 넓은 바깥 바닥 (카메라 아래쪽이 비지 않게)
            Toon.Prim(PrimitiveType.Cube, R, new Vector3(0f, -0.2f, 6f), new Vector3(60f, 0.2f, 40f), DB.Hex(0x3a2a5e), 0f);

            // 뒤 배경: 반원으로 세운 커튼 판 (진보라/보라 번갈아)
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-1.25f, 1.25f, i / 12f);
                Vector3 pos = new Vector3(Mathf.Sin(a) * 9.5f, 4.5f, -Mathf.Cos(a) * 9.5f + 2f);
                var g = Toon.Prim(PrimitiveType.Cube, R, pos, new Vector3(2.5f, 10f, 0.4f), i % 2 == 0 ? DB.Hex(0x2e1f5c) : DB.Hex(0x452f82), 0f);
                g.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            // 위 간판 (분홍) + 가장자리 전구
            var sign = Toon.Prim(PrimitiveType.Cube, R, new Vector3(0f, 6.4f, -6.6f), new Vector3(9f, 1.8f, 0.4f), DB.Hex(0xff6fae), 0.02f);
            sign.name = "cer_sign";
            for (int i = 0; i < 18; i++)
            {
                float x = Mathf.Lerp(-4.3f, 4.3f, i / 17f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var b = Toon.Prim(PrimitiveType.Sphere, R, new Vector3(x, 6.4f + s * 1.0f, -6.35f), Vector3.one * 0.22f, DB.Hex(0xfff3a0), 0f, DB.Hex(0xffd84a));
                    cerBulbs.Add(b.GetComponent<Renderer>());
                }
            }
            // 반짝이 별 장식
            for (int i = 0; i < 14; i++)
            {
                float a = Mathf.Lerp(-1.1f, 1.1f, Mathf.Repeat(i * 0.618f, 1f));
                Vector3 pos = new Vector3(Mathf.Sin(a) * 8.6f, U.R(2.5f, 8.5f), -Mathf.Cos(a) * 8.6f + 2f);
                Toon.Prim(PrimitiveType.Sphere, R, pos, Vector3.one * U.R(0.18f, 0.35f), Color.white, 0f, DB.Hex(0xfff0b0));
            }

            // 단상 1·2·3
            for (int i = 0; i < 3; i++)
            {
                float h = CerH[i];
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(CerX[i], h / 2f - 0.06f, 0f), new Vector3(2.5f, h - 0.12f, 2.3f), CerSide[i], 0.03f);
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(CerX[i], h - 0.06f, 0f), new Vector3(2.65f, 0.14f, 2.45f), CerTop[i], 0.03f, CerTop[i] * 0.25f);
                // 앞면 숫자 자리 동그라미 (숫자는 글씨로 위에 그림)
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(CerX[i], h * 0.5f, 1.16f), new Vector3(0.95f, 0.02f, 0.95f), Color.white, 0f)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            // 1등 위 조명
            var lg = new GameObject("cer_spot");
            lg.transform.SetParent(R, false);
            lg.transform.localPosition = new Vector3(0f, 6f, 3f);
            cerSpot = lg.AddComponent<Light>();
            cerSpot.type = LightType.Point;
            cerSpot.color = DB.Hex(0xffe2a0);
            cerSpot.range = 14f;
            cerSpot.intensity = 2.2f;
            var l2 = new GameObject("cer_fill").AddComponent<Light>();
            l2.transform.SetParent(R, false);
            l2.transform.localPosition = new Vector3(0f, 3f, 7f);
            l2.type = LightType.Point; l2.color = DB.Hex(0xc8b8ff); l2.range = 16f; l2.intensity = 1.2f;
        }

        // ---------- 매 프레임 ----------
        void UpdateCeremony(float dt)
        {
            if (!CeremonyOn) return;
            cerT += dt;
            if (cerT > CerBtnAt && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) { EndCeremony(); return; }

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
                    // 바닥에 픽 쓰러져 옆으로 누움 (얼굴은 카메라 쪽) + 느린 숨쉬기 + 가끔 움찔 + 한숨 구름
                    v.Animate(t * 0.3f, 0f, false);
                    float breath = 1f + Mathf.Sin(t * 1.8f) * 0.04f;
                    float twitch = Mathf.Repeat(t, 3.7f) < 0.18f ? Mathf.Sin(Mathf.Repeat(t, 3.7f) / 0.18f * Mathf.PI) * 6f : 0f;
                    Vector3 pivot = Vector3.up * 0.75f;
                    float side = c.rank % 2 == 0 ? 1f : -1f;
                    float fall = U.Sstep(0.2f, 0.75f, cerT - (c.rank - 3) * 0.12f); // 처음에 서 있다가 픽 쓰러짐
                    Quaternion R = Quaternion.Euler(-10f * fall + Mathf.Sin(t * 0.6f) * 4f, 0f, side * (84f * fall + twitch));
                    v.body.localRotation = R;
                    v.body.localScale = new Vector3(1f, breath, 1f);
                    v.body.localPosition = pivot - R * pivot + Vector3.down * 0.12f * fall;
                    if (fall >= 1f && U.Chance(dt * 0.6f))
                        fx.Puff(v.root.position + Vector3.up * 0.9f + v.root.forward * 0.4f, DB.Hex(0xd8d4e8), 0.22f, 1.4f, new Vector3(U.R(-0.2f, 0.2f), 0.7f, 0.2f), 1.2f);
                }
            }

            // 꽃가루
            cerConfetti += dt * 40f;
            Color[] cc = { DB.Hex(0xffc93c), DB.Hex(0xff7eb6), DB.Hex(0x6fd6ff), DB.Hex(0x7dffa8), DB.Hex(0xb9a6ff), Color.white };
            while (cerConfetti >= 1f)
            {
                cerConfetti -= 1f;
                Vector3 p = CerPos + new Vector3(U.R(-7f, 7f), U.R(7f, 9f), U.R(-3f, 5f));
                fx.Puff(p, U.Pick(cc), U.R(0.1f, 0.18f), U.R(2.5f, 3.5f), new Vector3(U.R(-0.6f, 0.6f), U.R(-3.2f, -2.2f), U.R(-0.3f, 0.3f)), 0f);
            }
            // 전구 깜빡 + 조명 살짝 일렁
            for (int i = 0; i < cerBulbs.Count; i++)
                if (cerBulbs[i] != null) cerBulbs[i].enabled = ((i + Mathf.FloorToInt(cerT * 4f)) % 3) != 0;
            if (cerSpot != null) cerSpot.intensity = 2.2f + Mathf.Sin(cerT * 2.3f) * 0.3f;
        }

        // Game.LateUpdate 에서: 시상식 중이면 카메라를 놓고 true
        bool CeremonyCamera()
        {
            if (!CeremonyOn || cam == null) return false;
            // 처음엔 1등 가까이서 시작해 천천히 뒤로 물러나 전체 구도 (테일즈런너식 정면 시상대)
            float e = U.Sstep(0.3f, 2.6f, cerT);
            Vector3 near = new Vector3(0f, 3.4f, 5.4f), far = new Vector3(0f, 3.1f, 11.2f);
            Vector3 lkN = new Vector3(0f, 2.7f, 0f), lkF = new Vector3(0f, 1.6f, 0.6f);
            Vector3 sway = new Vector3(Mathf.Sin(cerT * 0.35f) * 0.6f, Mathf.Sin(cerT * 0.5f) * 0.12f, 0f);
            cam.transform.position = CerPos + Vector3.Lerp(near, far, e) + sway * e;
            cam.transform.LookAt(CerPos + Vector3.Lerp(lkN, lkF, e));
            return true;
        }

        // ---------- 글씨 ----------
        void DrawCeremony()
        {
            if (!CeremonyOn || cam == null) return;
            float inA = Mathf.Clamp01(cerT / 0.5f);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, inA);

            // 위: 시상식 제목 + 우승자
            var stT = new GUIStyle(sHuge) { fontSize = 58, richText = true };
            var stS = new GUIStyle(sCenter) { fontSize = 24, richText = true };
            UiFonts.ShadowLabel(new Rect(0, 26, VW, 70), "<color=#ffd34d>★ 시상식 ★</color>", stT, 3f);
            if (winner != null)
                UiFonts.ShadowLabel(new Rect(0, 96, VW, 36), "<color=" + Hx(winner.race.col) + ">" + winner.name + "</color> 우승!" + (winner == me ? "  <color=#ffd34d>(나)</color>" : ""), stS);

            // 단상 숫자 + 이름표
            var stNum = new GUIStyle(sHuge) { fontSize = 40 };
            var stName = new GUIStyle(sCenter) { fontSize = 19, richText = true };
            var stLose = new GUIStyle(sCenter) { fontSize = 15, richText = true };
            for (int i = 0; i < 3; i++)
            {
                Vector2 s;
                if (CerScreen(CerPos + new Vector3(CerX[i], CerH[i] * 0.5f, 1.2f), out s))
                    UiFonts.ShadowLabel(new Rect(s.x - 40, s.y - 26, 80, 52), "<color=" + Hx(i == 0 ? DB.Hex(0xe0a020) : i == 1 ? DB.Hex(0x7a8aa8) : DB.Hex(0xb06a30)) + ">" + (i + 1) + "</color>", stNum, 1.5f, 0.35f);
            }
            foreach (var c in cerChars)
            {
                if (c.v == null || c.v.root == null) continue;
                Vector2 s;
                bool top = c.rank < 3;
                Vector3 wp = c.v.root.position + (top ? Vector3.up * 2.5f : Vector3.down * 0.15f + Vector3.forward * 0.9f);
                if (!CerScreen(wp, out s)) continue;
                string nm = (c.p == me ? "<color=#ffd34d>" + c.p.name + "</color>" : "<color=" + Hx(Color.Lerp(c.p.race.col, Color.white, 0.35f)) + ">" + c.p.name + "</color>");
                if (top)
                {
                    string head = c.rank == 0 ? "<color=#ffd34d>우승</color>  " : "";
                    UiFonts.ShadowLabel(new Rect(s.x - 130, s.y - 30, 260, 30), head + nm, stName);
                }
                else UiFonts.ShadowLabel(new Rect(s.x - 100, s.y, 200, 24), (c.rank + 1) + "등  " + nm, stLose);
            }
            GUI.color = old;

            // 아래: 결과 보기
            if (cerT > CerBtnAt)
            {
                float a = Mathf.Clamp01((cerT - CerBtnAt) / 0.4f);
                GUI.color = new Color(1f, 1f, 1f, a);
                var bp = new GUIStyle(sBtnPri) { fontSize = 22 };
                if (GUI.Button(new Rect(VW / 2 - 140, VH - 92, 280, 58), "결과 보기  ▶", bp)) EndCeremony();
                GUI.Label(new Rect(0, VH - 30, VW, 22), "<color=#d9d2f5>Space / Enter</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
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
