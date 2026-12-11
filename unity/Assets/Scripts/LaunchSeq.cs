using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 출발 장면 (판 시작 직후, 온라인/혼자 하기 모두): 모선 격납고에서 각자 고른 기지 우주선이 캐릭터를 태우고 줄줄이 나와
    // 행성으로 내려가고, 자기 기지 자리에 착륙하면서 커져서 그대로 그 사람의 기지가 됨
    // (유저 제미나이 그림 ui/ref/launch_gemini_ref.png). 9초쯤, Space/Enter/클릭으로 건너뛰기
    // 컴퓨터마다 따로 재생 (같은 길이). 그동안 게임 시간은 멈춰 있고 아무도 못 움직임
    public partial class Game
    {
        class LShip
        {
            public Miner p;
            public Transform root;
            public Mothership.Ship ship;
            public CharVisual vis;
            public Vector3 p0, p1, p2, p3, vel, prev, charTop;
            public float start, puffAcc;
            public bool done;
            public TrailRenderer trail;
        }

        readonly List<LShip> lships = new List<LShip>();
        Mothership.Outside msOut;
        float launchT = -1f;
        Vector3 lCamPos, lCamLook;
        bool lCamInit;
        const float LIntro = 0.6f, LGap = 0.32f, LFly = 5.0f, LLand = 1.4f;
        static Material launchTrailMat;

        public bool LaunchOn { get { return launchT >= 0f; } }
        static readonly Vector3 LaunchPos = new Vector3(0f, 90f, 150f); // 출발 장면 모선: 맵 위 하늘 (내려다보면 땅이 보이게)

        void LaunchBegin()
        {
            if (me == null || players.Count == 0) return;
            msOut = Mothership.BuildExterior(world, LaunchPos);
            Mothership.CloudRing(msOut.root, Cfg.WorldR + 75f); // 높은 곳에서 보이는 땅 끝을 구름으로 가림 (모선과 같이 지워짐)
            Vector3 fwd = msOut.root.forward, right = msOut.root.right;
            int n = players.Count;
            for (int i = 0; i < n; i++)
            {
                var p = players[i];
                if (p.site == null || p.site.tr == null) continue;
                p.tr.gameObject.SetActive(false);
                p.site.tr.gameObject.SetActive(false);
                var ls = new LShip { p = p };
                ls.root = new GameObject("launch_ship_" + i).transform;
                ls.root.SetParent(world, false);
                string bid = p.look != null ? p.look.baseId : BaseBuild.Default;
                var it = Cos.Item(bid);
                if (it == null || it.slot != "base") bid = BaseBuild.Default;
                ls.ship = Mothership.MakeShip(ls.root, bid, p.race.col, LobbyShipScale, p.site.idx);
                ls.vis = new CharVisual(p.race, ls.root);
                if (p.look != null) CosBuild.Dress(ls.vis, p.look);
                ls.charTop = new Vector3(0f, ls.ship.top - 0.15f, 0f);
                ls.vis.root.localPosition = ls.charTop;
                ls.vis.root.localScale = Vector3.one * 0.8f;
                // 길: 격납고 안 → 입구 앞으로 쭉 → 기지 위 높은 곳 → 기지 바로 위
                ls.p0 = msOut.starts[i % msOut.starts.Length];
                ls.p1 = msOut.mouth + fwd * 48f + Vector3.down * 10f + right * ((i - (n - 1) * 0.5f) * 7f);
                ls.p3 = p.site.pos + Vector3.up * 11f;
                Vector3 back = ls.p1 - ls.p3; back.y = 0f;
                ls.p2 = ls.p3 + Vector3.up * 34f + back.normalized * 36f;
                ls.start = LIntro + i * LGap;
                ls.root.position = ls.p0; ls.prev = ls.p0;
                ls.root.rotation = Quaternion.LookRotation(fwd);
                ls.trail = AddLaunchTrail(ls.root, p.race.col);
                lships.Add(ls);
            }
            launchT = 0f;
            lCamInit = false;
            Sfx.Launch();
        }

        static TrailRenderer AddLaunchTrail(Transform host, Color c)
        {
            if (launchTrailMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) return null;
                launchTrailMat = new Material(sh);
            }
            var tr = host.gameObject.AddComponent<TrailRenderer>();
            tr.sharedMaterial = launchTrailMat;
            tr.time = 1.3f;
            tr.minVertexDistance = 0.4f;
            tr.widthMultiplier = 2.2f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.75f), new Keyframe(1f, 0f));
            tr.numCapVertices = 4;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            var g = new Gradient();
            Color lt = Color.Lerp(c, Color.white, 0.45f);
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(lt, 0.25f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.emitting = false;
            return tr;
        }

        static Vector3 Bez3(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return a * (u * u * u) + b * (3f * u * u * t) + c * (3f * u * t * t) + d * (t * t * t);
        }

        // Update 에서 부름
        void UpdateLaunch(float dt)
        {
            if (!LaunchOn) return;
            launchT += dt;
            if (msOut != null) foreach (var a in msOut.anim) a(T);
            RenderSettings.fogStartDistance = 160f; RenderSettings.fogEndDistance = 480f;
            bool skip = launchT > 0.8f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0) || Pad.Down(PadIn.A));
            bool all = true;
            for (int i = 0; i < lships.Count; i++)
            {
                var ls = lships[i];
                if (ls.done) continue;
                if (skip) { LandShip(ls, true); continue; }
                all = false;
                float k = launchT - ls.start;
                var thr = ls.ship.root.Find("thrusters");
                if (k < 0f)
                {
                    // 격납고 안에서 대기 (살짝 떠서 흔들)
                    ls.root.position = ls.p0 + Vector3.up * Mathf.Sin(T * 3f + i) * 0.1f;
                }
                else if (k < LFly)
                {
                    float t = k / LFly;
                    float e = t * t * (3f - 2f * t);
                    e = Mathf.Lerp(t, e, 0.7f);
                    Vector3 pos = Bez3(ls.p0, ls.p1, ls.p2, ls.p3, e);
                    ls.vel = (pos - ls.prev) / Mathf.Max(dt, 0.0001f);
                    ls.prev = pos;
                    ls.root.position = pos;
                    if (ls.vel.sqrMagnitude > 0.5f)
                    {
                        Vector3 hv = ls.vel; float pitch = Mathf.Clamp(-Mathf.Atan2(hv.y, new Vector2(hv.x, hv.z).magnitude) * Mathf.Rad2Deg * 0.35f, -20f, 20f);
                        hv.y = 0f;
                        if (hv.sqrMagnitude > 0.01f)
                        {
                            var want = Quaternion.LookRotation(hv) * Quaternion.Euler(pitch, 0f, Mathf.Sin(T * 2f + i) * 8f);
                            ls.root.rotation = Quaternion.Slerp(ls.root.rotation, want, dt * 4f);
                        }
                    }
                    if (ls.trail != null) ls.trail.emitting = k > 0.3f;
                    // 무지개빛 구름 꼬리 (그림처럼 몽글몽글)
                    ls.puffAcc += dt;
                    if (ls.puffAcc > 0.035f && k > 0.25f)
                    {
                        ls.puffAcc = 0f;
                        Color c = U.Chance(0.5f) ? Color.Lerp(ls.p.race.col, Color.white, U.R(0.1f, 0.5f)) : Color.white;
                        fx.Puff(pos - ls.vel.normalized * 1.2f + Random.insideUnitSphere * 0.4f, c, U.R(0.6f, 1.1f), 1.1f, -ls.vel * 0.05f, 2.2f);
                    }
                    if (ls.ship.flames != null) ls.ship.flames.localScale = new Vector3(1f, 1.1f + 0.35f * Mathf.Sin(T * 30f + i), 1f);
                }
                else
                {
                    float t = Mathf.Clamp01((k - LFly) / LLand);
                    float e = t * t * (3f - 2f * t);
                    if (ls.trail != null) ls.trail.emitting = false;
                    Vector3 sitePos = ls.p.site.pos;
                    ls.root.position = Vector3.Lerp(ls.p3, sitePos, e);
                    ls.root.rotation = Quaternion.Slerp(ls.root.rotation, ls.p.site.tr.rotation, dt * 6f);
                    // 내려앉으면서 진짜 기지 크기로 커짐
                    ls.ship.model.localScale = Vector3.one * Mathf.Lerp(LobbyShipScale, 1f, EaseBack(Mathf.Clamp01((t - 0.35f) / 0.65f)));
                    if (thr != null) thr.localScale = Vector3.one * Mathf.Max(0.01f, 1f - e);
                    // 캐릭터: 지붕에서 폴짝 뛰어 내 자리로
                    Vector3 from = ls.root.TransformPoint(ls.charTop);
                    Vector3 to = ls.p.pos;
                    float jt = Mathf.Clamp01((t - 0.25f) / 0.75f);
                    Vector3 cp = Vector3.Lerp(from, to, jt) + Vector3.up * Mathf.Sin(jt * Mathf.PI) * 4f;
                    ls.vis.root.position = jt > 0f ? cp : from;
                    ls.vis.root.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, jt) / Mathf.Max(0.01f, ls.root.lossyScale.x);
                    if (t >= 1f) LandShip(ls, false);
                }
                if (!ls.done)
                {
                    if (ls.ship.anim != null) ls.ship.anim(T);
                    ls.vis.Animate(T + i, 0f, false);
                }
            }
            if (skip || (all && lships.TrueForAll(l => l.done) && launchT > 0.5f)) LaunchEnd();
        }

        void LandShip(LShip ls, bool quiet)
        {
            ls.done = true;
            var p = ls.p;
            if (ls.root != null) Destroy(ls.root.gameObject);
            if (p.site != null && p.site.tr != null) p.site.tr.gameObject.SetActive(true);
            if (p.tr != null) p.tr.gameObject.SetActive(true);
            if (quiet) return;
            Vector3 c = p.site.pos;
            for (int k = 0; k < 16; k++)
            {
                float a = k / 16f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                fx.Puff(c + d * 3.4f + Vector3.up * 0.4f, k % 2 == 0 ? DB.Hex(0xe8b890) : DB.Hex(0xfff0e0), 1.1f, 0.9f, d * 5f + Vector3.up, 1.8f);
            }
            for (int k = 0; k < 8; k++) fx.Puff(p.pos + Vector3.up * 1f, U.Pick(new[] { p.race.col, DB.Hex(0xfff38a), Color.white }), 0.25f, 0.8f, Random.insideUnitSphere * 3f + Vector3.up * 2f, 1f);
            if (p == me) { shake = Mathf.Max(shake, 0.5f); Sfx.Boom(); }
        }

        void LaunchEnd()
        {
            foreach (var ls in lships) if (!ls.done) LandShip(ls, true);
            lships.Clear();
            if (msOut != null && msOut.root != null) Destroy(msOut.root.gameObject);
            msOut = null;
            launchT = -1f;
            snapCam = true;
            camYaw = Mathf.Atan2(me.pos.x, me.pos.z);
            Toast(L.T("착륙 완료! 여기가 내 기지예요. 끝까지 버티면 정착권 획득!"), 2);
            Sfx.Win();
        }

        // LateUpdate 에서: 출발 장면 카메라
        bool LaunchCamera()
        {
            if (!LaunchOn || msOut == null) return false;
            var root = msOut.root;
            float t = launchT;
            // 1) 격납고 입구를 비스듬히 보는 첫 장면 (천천히 다가감)
            float d0 = Mathf.Clamp01(t / 3f);
            Vector3 introPos = root.TransformPoint(Vector3.Lerp(new Vector3(30f, 7f, 64f), new Vector3(25f, 4f, 74f), d0));
            Vector3 introLook = root.TransformPoint(new Vector3(0f, -13f, 40f)); // 격납고 입구 + 아래 행성이 같이 보이게 내려다봄
            // 2) 내 우주선 뒤를 따라감
            LShip my = lships.Find(l => l.p == me);
            Vector3 cp = introPos, look = introLook;
            if (my != null && !my.done)
            {
                Vector3 sp = my.root.position;
                Vector3 dir = my.vel.sqrMagnitude > 1f ? my.vel.normalized : root.forward;
                Vector3 hd = new Vector3(dir.x, 0f, dir.z); if (hd.sqrMagnitude < 0.01f) hd = root.forward; hd.Normalize();
                Vector3 chasePos = sp - hd * 15f + Vector3.up * 6.5f + Vector3.Cross(Vector3.up, hd) * 3f;
                Vector3 chaseLook = sp + dir * 8f + Vector3.down * 1.5f;
                float k1 = Mathf.Clamp01((t - my.start - 1.0f) / 1.6f); k1 = k1 * k1 * (3f - 2f * k1);
                cp = Vector3.Lerp(introPos, chasePos, k1);
                look = Vector3.Lerp(introLook, chaseLook, k1);
                // 3) 착륙: 평소 게임 카메라 자리로
                float k2 = Mathf.Clamp01((t - my.start - LFly + 0.4f) / (LLand + 0.6f)); k2 = k2 * k2 * (3f - 2f * k2);
                Vector3 tgt = me.pos + Vector3.up * 1.6f;
                Vector3 off = new Vector3(Mathf.Sin(camYaw) * Mathf.Cos(camPitch), Mathf.Sin(camPitch), Mathf.Cos(camYaw) * Mathf.Cos(camPitch)) * camDist;
                cp = Vector3.Lerp(cp, tgt + off, k2);
                look = Vector3.Lerp(look, tgt, k2);
            }
            if (!lCamInit) { lCamPos = cp; lCamLook = look; lCamInit = true; }
            float s = 1f - Mathf.Exp(-Time.deltaTime * 7f);
            lCamPos = Vector3.Lerp(lCamPos, cp, s);
            lCamLook = Vector3.Lerp(lCamLook, look, s);
            cam.transform.position = lCamPos + (shake > 0f ? Random.insideUnitSphere * shake * 0.4f : Vector3.zero);
            if (shake > 0f) shake = Mathf.Max(0f, shake - Time.deltaTime * 1.5f);
            cam.transform.LookAt(lCamLook);
            camFollow = me.pos + Vector3.up * 1.6f;
            return true;
        }

        // OnGUI: 영화처럼 위아래 검은 띠 + 글씨
        void DrawLaunchSeq()
        {
            float bar = VH * 0.085f;
            Fill(new Rect(0, 0, VW, bar), new Color(0, 0, 0, 0.85f));
            Fill(new Rect(0, VH - bar, VW, bar), new Color(0, 0, 0, 0.85f));
            float t = launchT;
            float a = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((4.2f - t) / 0.6f);
            if (a > 0.01f)
            {
                var st = new GUIStyle(sHuge) { fontSize = 58 };
                Color old = GUI.color; GUI.color = new Color(1f, 1f, 1f, a);
                UiFonts.ShadowLabel(new Rect(0, bar + 26, VW, 80), L.T("<color=#ffd890>행성으로 출발!</color>"), st);
                UiFonts.ShadowLabel(new Rect(0, bar + 100, VW, 30), L.T("변신 완료! 기지 우주선을 타고 새 행성으로"), new GUIStyle(sCenter) { fontSize = 20 });
                GUI.color = old;
            }
            LShip my = lships.Find(l => l.p == me);
            if (my != null && t > my.start + LFly - 0.2f)
            {
                float b = Mathf.Clamp01((t - my.start - LFly + 0.2f) / 0.4f);
                Color old = GUI.color; GUI.color = new Color(1f, 1f, 1f, b);
                UiFonts.ShadowLabel(new Rect(0, bar + 30, VW, 70), L.T("<color=#9ff0b0>착륙!</color>"), new GUIStyle(sHuge) { fontSize = 52 });
                GUI.color = old;
            }
            if (t > 0.8f) GUI.Label(new Rect(VW - 300, VH - bar + bar / 2 - 12, 280, 24), L.T("<color=#ffffffaa>Space · 클릭: 건너뛰기</color>"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight, fontSize = 14 });
            // 아래 띠: 누가 어떤 기지로
            float x = 24f;
            foreach (var ls in lships)
            {
                if (ls.done || x > VW - 360f) continue;
                string nm = ls.p == me ? L.T("나") : ls.p.name;
                GUI.Label(new Rect(x, VH - bar + bar / 2 - 12, 160, 24), "<color=" + Hx(Color.Lerp(ls.p.race.col, Color.white, 0.3f)) + ">●</color> " + nm, new GUIStyle(sSmall) { wordWrap = false, fontSize = 14, normal = { textColor = Color.white } });
                x += 140f;
            }
        }
    }
}
