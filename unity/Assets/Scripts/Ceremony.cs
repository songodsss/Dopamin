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
        readonly List<Transform> cerStars = new List<Transform>();
        Light cerSpot;
        float cerT = -1f, cerFogS, cerFogE, cerConfetti;
        bool cerFogSaved;
        public bool CeremonyOn { get { return cerT >= 0f && cerRoot != null; } }

        // 단상: 순위별 x 위치, 높이, 윗면 색
        static readonly float[] CerX = { 0f, -2.7f, 2.7f };
        static readonly float[] CerH = { 1.6f, 1.1f, 0.85f };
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
                    c.yaw = i == 1 ? 14f : i == 2 ? -14f : 0f; // 2·3등은 살짝 가운데 쪽으로
                }
                else
                {
                    // 4등부터: 단상 앞 바닥에 나란히 누움
                    int n = standings.Count - 3, j = i - 3;
                    float x = (j - (n - 1) / 2f) * 2.0f;
                    c.at = new Vector3(x, 0f, 2.7f + (j % 2) * 0.3f);
                    c.yaw = (j % 2 == 0 ? 1f : -1f) * 10f;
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
            StartCoroutine(Fireworks(CerPos + new Vector3(0f, -11f, -5f)));
        }

        void EndCeremony(bool toResult = true)
        {
            if (cerRoot != null) Destroy(cerRoot.gameObject);
            cerRoot = null; cerChars.Clear(); cerBulbs.Clear(); cerStars.Clear(); cerSpot = null;
            if (cerFogSaved) { RenderSettings.fogStartDistance = cerFogS; RenderSettings.fogEndDistance = cerFogE; cerFogSaved = false; }
            if (cerT >= 0f && toResult) { snapCam = true; Sfx.Tick(); }
            cerT = -1f;
        }

        // ---------- 무대 ----------
        void BuildCerStage(Transform R)
        {
            // 유저가 준 제미나이 그림(/mnt/project-files/ui/ref/ceremony_gemini_ref.png) 기준:
            // 노을빛 분홍·주황 하늘, 모래 바닥, 체크무늬 현수막 + 기둥 위 금별, 양옆 조명, 빛나는 노란 수정, 1(금)/2(은)/3(동) 단상
            // 바닥: 모래색 넓은 땅 + 단상 앞 살짝 밝은 원
            Toon.Prim(PrimitiveType.Cube, R, new Vector3(0f, -0.2f, 4f), new Vector3(70f, 0.2f, 50f), DB.Hex(0xe0a070), 0f);
            Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(0f, -0.06f, 1.2f), new Vector3(15f, 0.1f, 9f), DB.Hex(0xf0b888), 0.002f);
            // 바닥에 굴러다니는 작은 돌
            for (int i = 0; i < 18; i++)
            {
                Vector3 p = new Vector3(U.R(-9f, 9f), 0.02f, U.R(-2f, 6f));
                if (Mathf.Abs(p.x) < 4.6f && p.z < 1.6f) continue;
                Toon.Prim(PrimitiveType.Sphere, R, p, new Vector3(U.R(0.2f, 0.5f), U.R(0.12f, 0.25f), U.R(0.2f, 0.45f)), DB.Hex(0x8a6a74), 0.02f);
            }

            // 뒤 하늘: 아래 주황 → 분홍 → 위 보라 가로 띠 (먼 벽)
            Color[] sky = { DB.Hex(0xffc08a), DB.Hex(0xffa48e), DB.Hex(0xf590a8), DB.Hex(0xe07fb8), DB.Hex(0xc07ac8), DB.Hex(0xa070c8) };
            for (int i = 0; i < sky.Length; i++)
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(0f, 1.5f + i * 2.6f, -14f), new Vector3(60f, 2.7f, 0.3f), sky[i], 0f, sky[i] * 0.55f);
            // 먼 산·기지 실루엣
            for (int i = 0; i < 9; i++)
            {
                float x = -16f + i * 4f + U.R(-1f, 1f);
                var m = Toon.Prim(PrimitiveType.Cube, R, new Vector3(x, 0.8f, -11.5f), new Vector3(U.R(3f, 5f), U.R(2f, 4.5f), 1f), DB.Hex(0xc0787e), 0f, DB.Hex(0x3a1a20));
                m.transform.localRotation = Quaternion.Euler(0f, 0f, U.R(-25f, 25f));
            }
            for (int s = -1; s <= 1; s += 2) // 양옆 둥근 기지 건물
            {
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(s * 9.5f, 1.2f, -4f), new Vector3(5f, 1.2f, 5f), DB.Hex(0xb8a8c8), 0.02f);
                Toon.Prim(PrimitiveType.Sphere, R, new Vector3(s * 9.5f, 2.4f, -4f), new Vector3(4.6f, 2.4f, 4.6f), DB.Hex(0xd0c4dc), 0.02f);
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(s * 8.2f, 1.4f, -1.9f), new Vector3(1.4f, 0.5f, 0.1f), DB.Hex(0x6ae0f0), 0f, DB.Hex(0x2a8090));
            }

            // 체크무늬 현수막 + 기둥 + 기둥 위 금별
            for (int s = -1; s <= 1; s += 2)
            {
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(s * 4.6f, 3f, -1.6f), new Vector3(0.28f, 3f, 0.28f), DB.Hex(0x7a5a5a), 0.02f);
                var star = Toon.Prim(PrimitiveType.Sphere, R, new Vector3(s * 4.6f, 6.3f, -1.6f), new Vector3(0.9f, 0.9f, 0.35f), DB.Hex(0xffd24a), 0.03f, DB.Hex(0x806010));
                cerStars.Add(star.transform);
            }
            for (int i = 0; i < 14; i++)
                for (int r = 0; r < 2; r++)
                {
                    float x = Mathf.Lerp(-4.2f, 4.2f, (i + 0.5f) / 14f);
                    float sag = -Mathf.Cos((x / 4.6f) * Mathf.PI * 0.5f) * 0.45f; // 가운데가 살짝 처짐
                    Color c = (i + r) % 2 == 0 ? DB.Hex(0xf47a7a) : DB.Hex(0xffe0c8);
                    Toon.Prim(PrimitiveType.Cube, R, new Vector3(x, 5.75f - r * 0.6f + sag, -1.6f), new Vector3(0.6f, 0.6f, 0.06f), c, 0f, c * 0.3f);
                }
            // 양옆 조명 기둥 (불빛은 노란 원판)
            for (int s = -1; s <= 1; s += 2)
            {
                Toon.Prim(PrimitiveType.Cylinder, R, new Vector3(s * 7.4f, 3.5f, -3f), new Vector3(0.22f, 3.5f, 0.22f), DB.Hex(0x4a3a4a), 0.02f);
                var head = Toon.Prim(PrimitiveType.Cube, R, new Vector3(s * 7.1f, 7.1f, -2.8f), new Vector3(1f, 0.9f, 1f), DB.Hex(0x3a2e3a), 0.03f);
                head.transform.localRotation = Quaternion.Euler(25f, -s * 30f, 0f);
                Toon.Prim(PrimitiveType.Sphere, R, new Vector3(s * 6.8f, 6.85f, -2.35f), Vector3.one * 0.6f, DB.Hex(0xfff6d0), 0f, DB.Hex(0xffe8a0));
            }
            // 양옆 빛나는 노란 수정 + 보라 보석
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 5; k++)
                {
                    bool gold = k < 3;
                    float h = gold ? U.R(1f, 2f) : U.R(0.5f, 0.8f);
                    Vector3 p = new Vector3(s * U.R(5.6f, 7.4f), h * 0.4f, U.R(-0.8f, 1.4f));
                    Color c = gold ? DB.Hex(0xffd84a) : DB.Hex(0xa070ff);
                    var g = Toon.Prim(PrimitiveType.Cube, R, p, new Vector3(h * 0.35f, h, h * 0.35f), c, 0.02f, c * 0.45f);
                    g.transform.localRotation = Quaternion.Euler(U.R(-15f, 15f), U.R(0f, 90f), U.R(-20f, 20f));
                }

            // 단상 1·2·3 (금/은/동, 옆면 같은 색 조금 어둡게)
            for (int i = 0; i < 3; i++)
            {
                float h = CerH[i];
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(CerX[i], -0.02f, 0f), new Vector3(2.85f, 0.12f, 2.65f), Color.Lerp(CerTop[i], new Color(0.4f, 0.3f, 0.35f), 0.45f), 0.02f);
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(CerX[i], h / 2f - 0.06f, 0f), new Vector3(2.6f, h - 0.12f, 2.4f), CerSide[i], 0.03f);
                Toon.Prim(PrimitiveType.Cube, R, new Vector3(CerX[i], h - 0.06f, 0f), new Vector3(2.7f, 0.14f, 2.5f), CerTop[i], 0.03f, CerTop[i] * 0.25f);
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
            l2.type = LightType.Point; l2.color = DB.Hex(0xffc8b0); l2.range = 16f; l2.intensity = 1.2f;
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
                    // 그림처럼: 바닥에 납작하게 퍼져 엎어짐 (얼굴은 카메라 쪽으로 살짝 숙임) + 머리 위로 별이 빙글빙글 (어질어질)
                    v.Animate(t * 0.3f, 0f, false);
                    float fall = U.Sstep(0.2f, 0.6f, cerT - (c.rank - 3) * 0.12f); // 처음엔 서 있다가 털썩
                    float wob = Mathf.Sin(t * 1.6f) * 0.03f;
                    float twitch = Mathf.Repeat(t, 3.7f) < 0.2f ? Mathf.Sin(Mathf.Repeat(t, 3.7f) / 0.2f * Mathf.PI) * 0.08f : 0f;
                    float sq = Mathf.Lerp(1f, 0.58f, fall) + wob + twitch;    // 납작
                    float wide = Mathf.Lerp(1f, 1.28f, fall);                // 옆으로 퍼짐
                    Quaternion R = Quaternion.Euler(22f * fall, 0f, Mathf.Sin(t * 0.7f + c.seed) * 5f * fall);
                    v.body.localRotation = R;
                    v.body.localScale = new Vector3(wide, sq, wide);
                    v.body.localPosition = Vector3.zero;
                    if (fall >= 1f)
                        for (int k = 0; k < 3; k++) // 어질어질 별 3개
                        {
                            float a = t * 3f + k * 2.094f;
                            if (U.Chance(dt * 9f))
                                fx.Puff(v.root.position + new Vector3(Mathf.Cos(a) * 0.55f, 1.35f, Mathf.Sin(a) * 0.55f), DB.Hex(0xffe45c), 0.12f, 0.35f, Vector3.zero, 0f);
                        }
                }
            }

            // 꽃가루
            cerConfetti += dt * 40f;
            Color[] cc = { DB.Hex(0xffc93c), DB.Hex(0xffc93c), DB.Hex(0xff7eb6), DB.Hex(0x6fd6ff), DB.Hex(0xb070ff), Color.white };
            while (cerConfetti >= 1f)
            {
                cerConfetti -= 1f;
                Vector3 p = CerPos + new Vector3(U.R(-7f, 7f), U.R(7f, 9f), U.R(-3f, 5f));
                fx.Puff(p, U.Pick(cc), U.R(0.1f, 0.18f), U.R(2.5f, 3.5f), new Vector3(U.R(-0.6f, 0.6f), U.R(-3.2f, -2.2f), U.R(-0.3f, 0.3f)), 0f);
            }
            // 전구 깜빡 + 조명 살짝 일렁
            for (int i = 0; i < cerBulbs.Count; i++)
                if (cerBulbs[i] != null) cerBulbs[i].enabled = ((i + Mathf.FloorToInt(cerT * 4f)) % 3) != 0;
            for (int i = 0; i < cerStars.Count; i++) if (cerStars[i] != null) cerStars[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cerT * 2f + i) * 12f);
            if (cerSpot != null) cerSpot.intensity = 2.2f + Mathf.Sin(cerT * 2.3f) * 0.3f;
        }

        // Game.LateUpdate 에서: 시상식 중이면 카메라를 놓고 true
        bool CeremonyCamera()
        {
            if (!CeremonyOn || cam == null) return false;
            // 처음엔 1등 가까이서 시작해 천천히 뒤로 물러나 전체 구도 (테일즈런너식 정면 시상대)
            float e = U.Sstep(0.3f, 2.6f, cerT);
            // 유저(2026-12-08): 시상대가 더 앞으로, 크게 → 가까이서 살짝 내려다보는 정면
            Vector3 near = new Vector3(0f, 3.3f, 4.6f), far = new Vector3(0f, 2.6f, 8.4f);
            Vector3 lkN = new Vector3(0f, 2.8f, 0f), lkF = new Vector3(0f, 1.75f, 0.9f);
            Vector3 sway = new Vector3(Mathf.Sin(cerT * 0.35f) * 0.35f, Mathf.Sin(cerT * 0.5f) * 0.12f, 0f);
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
            UiFonts.ShadowLabel(new Rect(0, 26, VW, 70), "<color=#ffd34d>★ 정착민 선정식 ★</color>", stT, 3f);
            if (winner != null)
                UiFonts.ShadowLabel(new Rect(0, 96, VW, 36), "<color=" + Hx(winner.race.col) + ">" + winner.name + "</color> 정착 확정!" + (winner == me ? "  <color=#ffd34d>(나)</color>" : ""), stS);

            // 단상 숫자 + 이름표
            var stNum = new GUIStyle(sHuge) { fontSize = 64, richText = true };
            var stName = new GUIStyle(sCenter) { fontSize = 19, richText = true };
            var stLose = new GUIStyle(sCenter) { fontSize = 15, richText = true };
            for (int i = 0; i < 3; i++)
            {
                Vector2 s;
                if (CerScreen(CerPos + new Vector3(CerX[i], CerH[i] * 0.5f, 1.25f), out s))
                    UiFonts.ShadowLabel(new Rect(s.x - 60, s.y - 40, 120, 80), "<color=#fff8ee>" + (i + 1) + "</color>", stNum, 4f, 0.85f); // 그림처럼 흰 숫자 + 진한 그림자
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
                    string head = c.rank == 0 ? "<color=#ffd34d>정착민</color>  " : "";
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
