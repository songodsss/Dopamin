using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 씬에 아무것도 없어도 Play 누르면 게임이 스스로 만들어짐
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Go()
        {
            if (Object.FindFirstObjectByType<Game>() != null) return;
            new GameObject("Game").AddComponent<Game>();
        }
    }

    public partial class Game : MonoBehaviour
    {
        public static Game I;

        // 상태
        public readonly List<Miner> players = new List<Miner>();
        public Miner me;
        public Market market;
        public FX fx;
        public bool started, paused = true;
        public int round = 1;
        public float roundT = Cfg.RoundSec, meteorAt;
        bool meteorDone;
        public readonly Dictionary<string, KeyValuePair<string, int>> roundBets = new Dictionary<string, KeyValuePair<string, int>>();

        // 카메라
        Camera cam;
        Transform skyDome;
        float camYaw = Mathf.PI, camPitch = 0.38f, camDist = 15f, shake;
        Vector3 lastMouse;
        bool dragging;
        float T;
        GameObject sunObj;

        // 처음부터 다시: 만든 것 전부 지우고 새로 시작
        public void Restart()
        {
            if (world != null) Destroy(world.gameObject);
            if (sunObj != null) Destroy(sunObj);
            foreach (var p in players) if (p.tr != null) Destroy(p.tr.gameObject);
            I = null;
            Destroy(gameObject);
            new GameObject("Game").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            market = new Market(); // Random 은 생성자(필드 초기화)에서 못 씀 → 여기서 만듦
            Application.targetFrameRate = 120;
            Sfx.Init(gameObject);
            fx = new FX(transform);
            SetupCameraAndLights();
            BuildWorld();
            PickStartRaces();
        }

        void SetupCameraAndLights()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            Color fogCol = DB.Hex(0xc8786c);
            cam.backgroundColor = fogCol;

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
            var lg = new GameObject("Sun");
            sunObj = lg;
            var sun = lg.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = DB.Hex(0xfff4e0);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.5f;
            lg.transform.rotation = Quaternion.LookRotation(new Vector3(60f, -90f, -50f));

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DB.Hex(0xb8a8ee);
            RenderSettings.ambientEquatorColor = DB.Hex(0xb07a8a);
            RenderSettings.ambientGroundColor = DB.Hex(0x5a3a6a);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 230f;
            QualitySettings.shadowDistance = 90f;
        }

        // ---------- 메인 루프 ----------
        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            T += dt;
            foreach (var a in anim) a(T);
            HandleCameraInput();
            if (started && !paused) Step(dt);
            UpdatePanels(dt);
            foreach (var p in players) PlaceChar(p);
            fx.Update(dt);
        }

        void LateUpdate()
        {
            Vector3 tgt;
            if (me == null)
            {
                cam.transform.position = new Vector3(Mathf.Sin(T * 0.05f) * 90f, 45f, Mathf.Cos(T * 0.05f) * 90f);
                cam.transform.LookAt(Vector3.zero);
            }
            else
            {
                tgt = me.pos + Vector3.up * 1.6f;
                Vector3 off = new Vector3(Mathf.Sin(camYaw) * Mathf.Cos(camPitch), Mathf.Sin(camPitch), Mathf.Cos(camYaw) * Mathf.Cos(camPitch)) * camDist;
                // 카메라가 건물 속에 들어가지 않게 당겨옴
                float cd = camDist;
                for (int i = 1; i <= 10; i++)
                {
                    Vector3 q = tgt + off * (i / 10f);
                    float gh = U.H(q.x, q.z);
                    bool hit = false;
                    foreach (var c in colls)
                        if (c.z > 2.5f && Mathf.Sqrt((q.x - c.x) * (q.x - c.x) + (q.z - c.y) * (q.z - c.y)) < c.z + 0.5f && q.y < gh + c.z * 0.9f) { hit = true; break; }
                    if (hit) { cd = Mathf.Max(3f, camDist * (i - 1) / 10f); break; }
                }
                Vector3 cp = tgt + off * (cd / camDist);
                cp.y = Mathf.Max(cp.y, U.H(cp.x, cp.z) + 1.2f);
                cam.transform.position = Vector3.Lerp(cam.transform.position, cp, Mathf.Min(1f, Time.deltaTime * 10f));
                if (shake > 0f)
                {
                    cam.transform.position += Random.insideUnitSphere * shake * 0.5f;
                    shake = Mathf.Max(0f, shake - Time.deltaTime * 1.5f);
                }
                cam.transform.LookAt(tgt);

                // 안개: 황무지는 시야 좁음, 부엉이는 넓음
                float w = U.Sstep(Cfg.VillageR, Cfg.VillageR + 40f, new Vector2(me.pos.x, me.pos.z).magnitude);
                float far = me.Is("owl") ? 260f : 230f - w * 110f, near = me.Is("owl") ? 80f : 70f - w * 45f;
                RenderSettings.fogEndDistance += (far - RenderSettings.fogEndDistance) * Time.deltaTime * 2f;
                RenderSettings.fogStartDistance += (near - RenderSettings.fogStartDistance) * Time.deltaTime * 2f;
            }
            if (skyDome != null) skyDome.position = cam.transform.position;
        }

        void HandleCameraInput()
        {
            if (!started || panelOpen) { dragging = false; return; }
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) { dragging = true; lastMouse = Input.mousePosition; }
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) dragging = false;
            if (dragging)
            {
                Vector3 d = Input.mousePosition - lastMouse;
                lastMouse = Input.mousePosition;
                camYaw += d.x * 0.006f;
                camPitch = Mathf.Clamp(camPitch - d.y * 0.004f, 0.05f, 1.2f);
            }
            camDist = Mathf.Clamp(camDist - Input.mouseScrollDelta.y * 1.2f, 7f, 40f);
        }

        void Step(float dt)
        {
            roundT -= dt;
            if (!meteorDone && Cfg.RoundSec - roundT >= meteorAt) { meteorDone = true; StartMeteor(); }
            if (roundT <= 0f) { EndRound(); return; }
            market.Update(dt);
            foreach (var sp in spots) sp.cd = Mathf.Max(0f, sp.cd - dt);

            // 내 이동 (카메라 기준)
            float dx = 0f, dz = 0f;
            bool canMove = !panelOpen && me.stun <= 0f;
            if (canMove)
            {
                float f = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                float r = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float fx_ = -Mathf.Sin(camYaw), fz = -Mathf.Cos(camYaw);
                float rx = -fz, rz = fx_;
                // 유니티는 왼손 좌표계라 오른쪽 방향 부호가 반대
                dx = fx_ * f - rx * r; dz = fz * f - rz * r;
            }
            bool running = canMove && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && (dx != 0f || dz != 0f);
            bool jump = canMove && Input.GetKey(KeyCode.Space);
            MovePlayer(me, dx, dz, running, jump, dt);

            foreach (var p in players)
            {
                if (p.stun > 0f) p.stun = Mathf.Max(0f, p.stun - dt);
                p.boost = Mathf.Max(0f, p.boost - dt);
                if (p.charges < p.maxCh) { p.chAcc += dt; if (p.chAcc >= p.chTime) { p.chAcc = 0f; p.charges++; } } else p.chAcc = 0f;
                if (p.isBot) { UpdateBot(p, dt); UpdateO2(p, dt, p.ai != null && p.ai.s == "meteor"); }
            }
            bool atBase = UpdateO2(me, dt, running);
            if (atBase && me.o2 < 100f && !me.chargeMsg) { me.chargeMsg = true; Toast("기지에서 산소 충전 중"); }
            if (!atBase) me.chargeMsg = false;

            UpdateTrails(dt); UpdateNodes(dt); UpdateMeteor(dt); UpdateChunks(dt); UpdateMissiles(dt);

            // 상호작용
            nearInter = null;
            float bd = 1e9f;
            foreach (var it in inters)
            {
                float d = U.DistXZ(me.pos, it.p);
                if (d < it.r && d < bd) { bd = d; nearInter = it; }
            }
            if (!panelOpen && me.stun <= 0f && nearInter != null && Input.GetKeyDown(KeyCode.E)) nearInter.act();
        }

        // ---------- 이동 ----------
        public void PushOut(ref Vector3 pos, float rad = 0.7f)
        {
            foreach (var c in colls)
            {
                float dx = pos.x - c.x, dz = pos.z - c.y, d = Mathf.Sqrt(dx * dx + dz * dz), m = c.z + rad;
                if (d < m && d > 0.0001f) { pos.x = c.x + dx / d * m; pos.z = c.y + dz / d * m; }
            }
            float r = new Vector2(pos.x, pos.z).magnitude;
            if (r > Cfg.WorldR - 8f) { pos.x *= (Cfg.WorldR - 8f) / r; pos.z *= (Cfg.WorldR - 8f) / r; }
        }

        public void MovePlayer(Miner p, float dx, float dz, bool run, bool jump, float dt)
        {
            float len = Mathf.Sqrt(dx * dx + dz * dz);
            float spd = 9f * (p.Is("ghost") ? 1.3f : 1f) * (run ? 1.65f : 1f) * (p.boost > 0f ? 1.45f : 1f);
            if (len > 0.01f)
            {
                dx /= len; dz /= len;
                float ahead = U.H(p.pos.x + dx, p.pos.z + dz) - U.H(p.pos.x, p.pos.z);
                spd *= Mathf.Clamp(1f - ahead * 0.25f, 0.55f, 1.25f); // 오르막은 느리게
                p.pos.x += dx * spd * dt; p.pos.z += dz * spd * dt;
                float ty = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                p.yaw = Mathf.LerpAngle(p.yaw, ty, Mathf.Min(1f, dt * 12f));
                p.moving = Mathf.Min(1f, p.moving + dt * 5f);
            }
            else p.moving = Mathf.Max(0f, p.moving - dt * 5f);
            PushOut(ref p.pos);
            float gy = U.H(p.pos.x, p.pos.z);
            if (jump && p.onGround) { p.vy = p.Is("fluff") ? 19f : 11f; p.onGround = false; if (p == me) Sfx.Jump(); }
            if (!p.onGround)
            {
                p.vy -= 32f * dt; p.pos.y += p.vy * dt;
                if (p.pos.y <= gy) { p.pos.y = gy; p.onGround = true; p.vy = 0f; }
            }
            else p.pos.y = gy;
            if (p.Is("flame") && run && len > 0.01f) { p.trailAcc += dt; if (p.trailAcc > 0.12f) { p.trailAcc = 0f; AddTrail(p.pos); } }
        }

        void PlaceChar(Miner p)
        {
            p.tr.position = p.pos;
            p.tr.rotation = Quaternion.Euler(0f, p.yaw, 0f);
            p.vis.Animate(T, p.moving, p.stun > 0f);
        }

        // ---------- 산소 ----------
        bool UpdateO2(Miner p, float dt, bool running)
        {
            bool atBase = U.DistXZ(p.pos, p.site.pos) < 8f;
            if (atBase) { p.o2 = Mathf.Min(100f, p.o2 + Cfg.O2Charge * dt); return true; }
            float drain = U.IsWaste(p.pos.x, p.pos.z) ? Cfg.O2Waste : Cfg.O2Village;
            if (running) drain += Cfg.O2Run;
            if (p.Is("cactus")) drain /= 3f;
            p.o2 = Mathf.Max(0f, p.o2 - drain * dt);
            if (p.o2 <= 0f && p.stun <= 0f) O2Out(p);
            return false;
        }

        Vector3 HomeSpot(Miner p, float inward)
        {
            Vector3 b = p.site.pos;
            Vector3 dir = new Vector3(b.x, 0f, b.z).normalized * -inward;
            return U.OnGround(b.x + dir.x, b.z + dir.z);
        }

        float fadeT; string fadeText;
        void O2Out(Miner p)
        {
            if (p == me)
            {
                ClosePanel(true);
                Sfx.Bad();
                fadeText = "산소 부족! 기지로 텔레포트…";
                fadeT = 1.4f;
                p.stun = 99f; // 연출 중 이동 금지
                StartCoroutine(TeleportLater(p, 0.9f));
            }
            else
            {
                Teleport(p);
                Toast(p.name + " 산소 바닥 → 기지로 텔레포트");
            }
        }

        System.Collections.IEnumerator TeleportLater(Miner p, float wait)
        {
            yield return new WaitForSeconds(wait);
            Teleport(p);
            Toast("산소 바닥 패널티: " + (int)Cfg.O2Penalty + "초 동안 못 움직여요", 1);
        }

        void Teleport(Miner p)
        {
            p.pos = HomeSpot(p, 7f);
            p.vy = 0f; p.onGround = true;
            p.stun = Cfg.O2Penalty;
            p.o2 = 0f;
        }
    }
}
