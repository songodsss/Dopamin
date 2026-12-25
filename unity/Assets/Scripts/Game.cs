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
        public float gameT, meteorAt = 40f; // 판 시작 후 지난 시간 (시간제한 없음)
        public bool gameOver;
        int specIdx; // 탈락 후 관전 중인 사람

        // 카메라가 따라갈 사람: 탈락하면 살아 있는 사람을 관전
        Miner CamTarget()
        {
            if (gameOver && winner != null && !winner.dead) return winner; // 판 끝: 우승자 승리 춤 보기
            if (me == null || !me.dead) return me;
            var alive = Alive();
            if (alive.Count == 0) return me;
            specIdx = (specIdx % alive.Count + alive.Count) % alive.Count;
            return alive[specIdx];
        }

        // 카메라
        Camera cam;
        Transform skyDome;
        float camYaw = Mathf.PI, camPitch = 0.38f, camDist = 15f, shake;
        Vector3 lastMouse, camFollow;
        float camLift;
        bool dragging;
        public bool bigMap, menuOpen, atHome = true;
        float T;
        GameObject sunObj;

        // 처음부터 다시: 만든 것 전부 지우고 새로 시작
        // keepNet: 온라인 판을 시작할 때만 true (그 외엔 홈으로 가면서 방에서 나감)
        public void Restart(bool keepNet = false)
        {
            if (!keepNet && Net.I != null) Net.I.Leave();
            Time.timeScale = 1f;
            DestroyLobby(); // 모선 대기실 창 화면(RenderTexture) 정리
            if (world != null) Destroy(world.gameObject);
            shieldBubbles.Clear();
            if (sunObj != null) Destroy(sunObj);
            foreach (var p in players) if (p.tr != null) Destroy(p.tr.gameObject);
            I = null;
            Destroy(gameObject);
            new GameObject("Game").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            // 온라인: 모두 같은 씨앗으로 맵(돌, 장식, 기지)을 똑같이 만듦
            int netSeed;
            bool online = Net.TakeStart(out netSeed);
            if (online) Random.InitState(netSeed);
            market = new Market(); // Random 은 생성자(필드 초기화)에서 못 씀 → 여기서 만듦
            Application.targetFrameRate = 120;
            Sfx.Init(gameObject);
            Snd.Init(gameObject);
            fx = new FX(transform);
            SetupCameraAndLights();
            BuildWorld();
            PickStartRaces();
            if (online) StartOnline();
            else if (Net.TakeLobbyReturn()) { atHome = true; netLobby = true; } // 판 끝나고 같은 방으로 돌아옴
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
            RoomCulling(T); // 카메라가 있는 건물 내부만 켬 (GameRooms.cs)
            Keys.Typing = bugOpen; // 신고 글 쓰는 동안 게임 키 막기
            bool wasCapturing = Keys.Capturing;
            Keys.CaptureUpdate(); // 키 설정에서 새 키를 기다리는 중이면 여기서 받음
            UpdatePhoto(); // 사진 모드 (PhotoMode.cs)
            UpdateBugReport(); // 버그 신고 화면 찍기 (BugReport.cs)
            if (bugOpen && Input.GetKeyDown(KeyCode.Escape)) { bugOpen = false; phEscFrame = Time.frameCount; } // 신고 창만 닫고 메뉴는 그대로
            if (keyMenuOpen && !wasCapturing && Keys.EscDown(true)) keyMenuOpen = false;
            else if (settingsOpen && !wasCapturing && Keys.EscDown(true)) settingsOpen = false; // 설정 창 (GameSettings.cs)
            else if (started && !LaunchOn && !panelOpen && !keyMenuOpen && !wasCapturing && !photoOn && !PhotoAteEsc && Keys.EscDown(menuOpen || bigMap)) // 패드: Menu, 메뉴/지도가 열려 있으면 B 로도 닫기
            {
                if (bigMap) bigMap = false; else menuOpen = !menuOpen;
            }
            if (started && !LaunchOn && !menuOpen && Keys.Down("map")) bigMap = !bigMap;
            if (started && me != null && me.dead && Keys.Down("spectate")) specIdx++;
            for (int i = 0; i < homeChars.Count; i++) homeChars[i].Animate(T + i * 0.37f, Mathf.Repeat(T * 0.25f + i * 0.21f, 1f) < 0.35f ? 1f : 0f, false);
            UpdateQuickChat(); // 빠른 채팅 휠 (QuickChat.cs)
            HandleCameraInput();
            UpdateRacePick(Time.unscaledDeltaTime);
            UpdateLobby(dt); // 모선 대기실 (MothershipLobby.cs)
            UpdateLaunch(dt); // 출발 장면: 그동안은 게임이 멈춤 (LaunchSeq.cs)
            if (started && !paused && !LaunchOn && ((!menuOpen && !keyMenuOpen) || Net.Online)) Step(dt); // 온라인은 메뉴를 열어도 게임이 계속 돎
            if (started && !paused && !LaunchOn) UpdateHotbar(dt);
            if (started && !paused && !LaunchOn) UpdateTrade(dt); // 플레이어끼리 거래 (Trade.cs)
            TutUpdate(dt); // 첫 판 튜토리얼 (Tutorial.cs)
            UpdatePanels(dt);
            foreach (var p in players) if (!p.dead) PlaceChar(p);
            fx.Update(dt);
            UpdateJuice(dt);
            UpdateCos(dt); // 꾸미기 (GameCos.cs)
            UpdateKillCam(); // 탈락 연출 (KillCam.cs)
            UpdateWinCam(); // 우승자 기지 비추기 → 시상식 (KillCam.cs)
            UpdateCeremony(Time.unscaledDeltaTime); // 판 끝 시상식 (Ceremony.cs)
        }

        void LateUpdate()
        {
            Vector3 tgt;
            if (me == null && LobbyCamera()) { } // 모선 대기실 (MothershipLobby.cs)
            else if (me == null)
            {
                // 홈 화면: 광장의 종족들 주위를 천천히 돎
                float hr = atHome ? 19f : 90f, hy = atHome ? 7f : 45f;
                cam.transform.position = new Vector3(Mathf.Sin(T * 0.08f) * hr, hy, Mathf.Cos(T * 0.08f) * hr);
                cam.transform.LookAt(new Vector3(0f, atHome ? 2.2f : 0f, 0f));
            }
            else if (LaunchCamera()) { } // 출발 장면 (LaunchSeq.cs)
            else if (CeremonyCamera()) { } // 판 끝 시상식 무대 (Ceremony.cs)
            else if (WinCamCamera()) { } // 마지막 폭발 뒤 우승자 기지 비추기 (KillCam.cs)
            else if (KillCamCamera()) { } // 기지 파괴 연출 중: 모두의 카메라가 그 기지를 봄 (KillCam.cs)
            else if (PhotoCamera()) { } // 사진 모드 (PhotoMode.cs)
            else
            {
                var ct = CamTarget();
                Vector3 want = ct.pos + Vector3.up * 1.6f;
                if (snapCam || (camFollow - want).sqrMagnitude > 400f) camFollow = want;
                else
                {
                    // 옆으로는 빠르게, 위아래(점프/언덕)는 조금 느긋하게 따라감 → 흔들리지 않음
                    float kx = Mathf.Min(1f, Time.deltaTime * 16f), ky = Mathf.Min(1f, Time.deltaTime * 7f);
                    camFollow = new Vector3(Mathf.Lerp(camFollow.x, want.x, kx), Mathf.Lerp(camFollow.y, want.y, ky), Mathf.Lerp(camFollow.z, want.z, kx));
                }
                tgt = camFollow;
                var room = ct.room;
                float pitch = room != null ? Mathf.Max(camPitch, 0.35f) : camPitch;
                float dist = room != null ? Mathf.Min(camDist, 9f) : camDist;
                Vector3 off = new Vector3(Mathf.Sin(camYaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(camYaw) * Mathf.Cos(pitch)) * dist;
                // 건물이 가리면 카메라를 당기지 않고 그 건물을 반투명하게 함 (GameControls.cs UpdateOccluders)
                Vector3 cp = tgt + off;
                if (room != null)
                {
                    ClampRoom(room, ref cp, 0.6f);
                    cp.y = Mathf.Clamp(cp.y, room.c.y + 1.2f, room.c.y + room.h - 0.8f);
                }
                else
                {
                    cp.y = Mathf.Max(cp.y, U.H(cp.x, cp.z) + 1.2f);
                    // 언덕이 캐릭터를 가리면 카메라를 그만큼 위로
                    float lift = 0f;
                    for (int k = 1; k < 8; k++)
                    {
                        float sk = k / 8f;
                        Vector3 q = Vector3.Lerp(tgt, cp, sk);
                        float need = U.H(q.x, q.z) + 0.9f - q.y;
                        if (need > 0f) lift = Mathf.Max(lift, need / sk);
                    }
                    // 들어 올릴 땐 빨리, 내릴 땐 천천히 (언덕을 지날 때 카메라가 출렁이지 않게)
                    camLift = lift > camLift || snapCam ? lift : Mathf.Lerp(camLift, lift, Mathf.Min(1f, Time.deltaTime * 3f));
                    cp.y += camLift;
                }
                // 마우스로 돌릴 땐 바로 따라가야 답답하지 않음 → 위치는 따라가는 점(tgt) 기준으로 바로 놓음
                cam.transform.position = cp;
                snapCam = false;
                if (shake > 0f)
                {
                    cam.transform.position += Random.insideUnitSphere * shake * 0.5f;
                    shake = Mathf.Max(0f, shake - Time.deltaTime * 1.5f);
                }
                cam.transform.LookAt(tgt);
                UpdateOccluders(cam.transform.position, ct.pos, room, Time.deltaTime);

                // 안개: 황무지는 시야 좁음, 부엉이는 넓음
                float w = room != null ? 0f : U.Sstep(Cfg.VillageR, Cfg.VillageR + 40f, new Vector2(ct.pos.x, ct.pos.z).magnitude);
                float far = me.Is("owl") ? 260f : 230f - w * 110f, near = me.Is("owl") ? 80f : 70f - w * 45f;
                RenderSettings.fogEndDistance += (far - RenderSettings.fogEndDistance) * Time.deltaTime * 2f;
                RenderSettings.fogStartDistance += (near - RenderSettings.fogStartDistance) * Time.deltaTime * 2f;
            }
            if (skyDome != null) skyDome.position = cam.transform.position;
        }

        void HandleCameraInput()
        {
            bool look = UpdateCursorLock(); // 마우스 시점 중이면 커서 숨김 (GameControls.cs)
            if (!started || panelOpen || menuOpen || keyMenuOpen || settingsOpen || qcOpen || photoOn) { dragging = false; return; } // 빠른 채팅 휠 여는 동안은 마우스로 고름
            float ms = Opt.MouseSens; // 설정: 마우스 감도 / 위아래 반전
            float inv = Opt.InvertY ? -1f : 1f;
            if (look)
            {
                // 마우스만 움직여도 시점이 돎 (보통 3D 액션 게임 방식)
                dragging = false;
                float mx = Input.GetAxisRaw("Mouse X"), my = Input.GetAxisRaw("Mouse Y");
                camYaw += mx * 0.045f * ms;
                camPitch = Mathf.Clamp(camPitch - my * 0.03f * ms * inv, 0.05f, 1.2f);
            }
            // 패드 오른스틱 시점 (커서가 잠겼든 아니든)
            Vector2 pl = Pad.Look;
            if (pl != Vector2.zero && (look || !Cursor.visible || Cursor.lockState == CursorLockMode.Locked || !Opt.MouseLook))
            {
                float ps = Opt.PadSens * Time.unscaledDeltaTime;
                camYaw += pl.x * 2.6f * ps;
                camPitch = Mathf.Clamp(camPitch - pl.y * 1.5f * ps * (Opt.PadInvertY ? -1f : 1f), 0.05f, 1.2f);
            }
            else
            {
                if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) { dragging = true; lastMouse = Input.mousePosition; }
                if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) dragging = false;
                if (dragging && GUIUtility.hotControl == 0)
                {
                    Vector3 d = Input.mousePosition - lastMouse;
                    lastMouse = Input.mousePosition;
                    camYaw += d.x * 0.006f * ms;
                    camPitch = Mathf.Clamp(camPitch - d.y * 0.004f * ms * inv, 0.05f, 1.2f);
                }
            }
            if (!bigMap) camDist = Mathf.Clamp(camDist - Input.mouseScrollDelta.y * 1.2f, 7f, 40f);
        }

        int heatSaid; // 미사일 ×2/×3 안내를 어디까지 했는지 (온라인에선 gameT 를 방장이 맞춰 줘서 시간 차이로 재면 놓침)
        void Step(float dt)
        {
            if (htPhase == 0) gameT += dt; // 하프타임 동안은 시간이 멈춤 (Halftime.cs)
            UpdateHalftime(dt);
            // 유성: 1분 반~2분마다 하나씩
            if (!Net.IsClientOnly && gameT >= meteorAt) { meteorAt += U.R(85f, 125f); StartMeteor(); }
            if (heatSaid < 1 && gameT >= Cfg.Overheat1) { heatSaid = 1; Toast(L.T("15분 경과! 이제 미사일 피해 ×2"), 1); Sfx.Bad(); }
            if (heatSaid < 2 && gameT >= Cfg.Overheat2) { heatSaid = 2; Toast(L.T("25분 경과! 이제 미사일 피해 ×3"), 1); Sfx.Bad(); }
            market.Update(dt);
            foreach (var sp in spots) sp.cd = Mathf.Max(0f, sp.cd - dt);

            // 내 이동 (카메라 기준)
            float dx = 0f, dz = 0f;
            bool canMove = !panelOpen && !menuOpen && !keyMenuOpen && me.stun <= 0f && !me.dead && !KillCamOn && !HtFrozen(me) && !NetReconnecting; // 다시 연결 중엔 AI가 방장 컴퓨터에서 움직임 (NetAi.cs)
            if (canMove)
            {
                float f, r; Keys.Move(out f, out r); // 키보드 + 패드 왼스틱 (Keys.cs)
                // W/S = 카메라가 보는 쪽 앞뒤, A/D = 옆으로. 캐릭터는 가는 쪽을 바라봄
                float fx_ = -Mathf.Sin(camYaw), fz = -Mathf.Cos(camYaw);
                float rx = fz, rz = -fx_;
                dx = fx_ * f + rx * r; dz = fz * f + rz * r;
            }
            bool running = canMove && Keys.Held("run") && (dx != 0f || dz != 0f);
            bool jump = canMove && Keys.Held("jump");
            if (!me.dead && !HtMove(me, dx, dz, running, dt)) MovePlayer(me, dx, dz, running, jump, dt); // 얼음판 경기는 HtMove 가 움직임

            foreach (var p in players)
            {
                if (p.dead) continue;
                if (p.stun > 0f) p.stun = Mathf.Max(0f, p.stun - dt);
                p.boost = Mathf.Max(0f, p.boost - dt);
                if (p.charges < p.maxCh) { p.chAcc += dt; if (p.chAcc >= p.ChargeTime) { p.chAcc = 0f; p.charges++; } } else p.chAcc = 0f;
                p.TickWar(dt); // 전투 슬롯 충전 (WarSlot.cs)
                if (p.isBot && !p.remote) { if (HtBot(p, dt)) { } else if (BotTrading(p)) MovePlayer(p, 0f, 0f, false, false, dt); else UpdateBot(p, dt); if (htPhase == 0) UpdateO2(p, dt, p.ai != null && p.ai.s == "meteor"); }
            }
            bool atBase = !me.dead && htPhase == 0 && !NetReconnecting && UpdateO2(me, dt, running);
            if (atBase && me.o2 < 100f && !me.chargeMsg) { me.chargeMsg = true; Toast(L.T("기지에서 산소 충전 중")); }
            if (!atBase) me.chargeMsg = false;

            UpdateTrails(dt); UpdateNodes(dt); UpdateSpots(dt); UpdateRegions(dt); UpdateMeteor(dt); UpdateChunks(dt); UpdateDrilling(dt); UpdateMissiles(dt); UpdateShieldBubbles(); UpdateResearchers(dt); UpdateVehicles(dt); UpdateLuck(dt);

            // 상호작용
            nearInter = null;
            float bd = 1e9f;
            if (!me.dead) foreach (var it in inters)
            {
                float d = U.DistXZ(me.pos, it.p);
                if (d < it.r && d < bd) { bd = d; nearInter = it; }
            }
            if (htPhase == 0 && !panelOpen && !menuOpen && !keyMenuOpen && me.stun <= 0f && nearInter != null && Keys.Down("interact")) nearInter.act();
        }

        // ---------- 이동 ----------
        public void PushOut(ref Vector3 pos, float rad = 0.7f, Room room = null)
        {
            // 원끼리 붙어 있는 곳(건물 사이, 돌 옆)에서 한 번만 밀면 서로 밀어 넣어서 끼임 → 몇 번 반복
            for (int it = 0; it < 4; it++)
            {
                bool any = false;
                foreach (var c in colls)
                {
                    float dx = pos.x - c.x, dz = pos.z - c.y, m = c.z + rad;
                    float d2 = dx * dx + dz * dz;
                    if (d2 >= m * m) continue;
                    float d = Mathf.Sqrt(d2);
                    if (d < 0.0001f) { dx = 1f; dz = 0f; d = 1f; }
                    pos.x = c.x + dx / d * (m + 0.001f); pos.z = c.y + dz / d * (m + 0.001f);
                    any = true;
                }
                if (!any) break;
            }
            if (room != null) { ClampRoom(room, ref pos, rad); return; }
            float r = new Vector2(pos.x, pos.z).magnitude;
            if (r > Cfg.WorldR - 8f) { pos.x *= (Cfg.WorldR - 8f) / r; pos.z *= (Cfg.WorldR - 8f) / r; }
        }

        // 건물(원)에 막히면 표면을 따라 미끄러져 돌아 나감. 정면으로 박아도 멈추지 않고 옆으로 비켜 감
        void SlideMove(Miner p, float mx, float mz)
        {
            Vector3 from = p.pos;
            float want = Mathf.Sqrt(mx * mx + mz * mz);
            if (want < 1e-5f) return;
            p.pos.x += mx; p.pos.z += mz;
            PushOut(ref p.pos, 0.7f, p.room);
            float gx = p.pos.x - from.x, gz = p.pos.z - from.z;
            float along = (gx * mx + gz * mz) / want;
            if (along > want * 0.45f) return; // 잘 가고 있음
            // 가장 가까이 막고 있는 원 찾기
            float best = 1e9f; Vector3 bc = Vector3.zero; bool found = false;
            foreach (var c in colls)
            {
                float ddx = from.x - c.x, ddz = from.z - c.y;
                float gap = Mathf.Sqrt(ddx * ddx + ddz * ddz) - c.z - 0.7f;
                if (gap < 0.25f && gap < best) { best = gap; bc = c; found = true; }
            }
            if (!found) return;
            float nx = from.x - bc.x, nz = from.z - bc.y, nl = Mathf.Sqrt(nx * nx + nz * nz);
            if (nl < 1e-4f) return;
            nx /= nl; nz /= nl;
            float tx = nz, tz = -nx; // 원 둘레 방향
            float side = (mx * tx + mz * tz) / want;
            if (Mathf.Abs(side) > 0.12f) p.slideSide = Mathf.Sign(side); // 조금이라도 비스듬하면 그쪽으로
            float into = -(mx * nx + mz * nz) / want; // 원 안쪽으로 미는 정도 (1 = 정면)
            if (into <= 0.05f) return;
            float k = want * Mathf.Lerp(0.55f, 0.9f, into);
            p.pos = from;
            p.pos.x += tx * p.slideSide * k; p.pos.z += tz * p.slideSide * k;
            PushOut(ref p.pos, 0.7f, p.room);
        }

        public void MovePlayer(Miner p, float dx, float dz, bool run, bool jump, float dt)
        {
            float len = Mathf.Sqrt(dx * dx + dz * dz);
            if (p.htHover != null && !p.remote) run = HtHoverRun(p, run && len > 0.01f, dt); // 하프타임 경주 호버: 부스트 쿨 (Halftime.cs)
            p.running = run && len > 0.01f; // 온라인: 불꽃 자국을 다른 화면에도 그리려고
            float spd = 9f * p.RaceSpeed * (run ? 1.65f * (p.Is("flame") ? Abil.FlameRun : 1f) : 1f) * (p.gliding ? Abil.FluffGlideSpeed : 1f) * (p.boost > 0f ? 1.45f : 1f) * p.RideSpeed * RegSpeed(p); // 탈것, 지역(모래/돌바닥/잠김: Regions.cs)
            if (len > 0.01f)
            {
                dx /= len; dz /= len;
                float ahead = Ground(p, p.pos.x + dx, p.pos.z + dz) - Ground(p, p.pos.x, p.pos.z);
                spd *= Mathf.Clamp(1f - ahead * 0.25f, 0.55f, 1.25f); // 오르막은 느리게
                Vector3 before = p.pos;
                Vector2 mv = RegMove(p, dx * spd, dz * spd, dt); // 얼음 위는 관성 (Regions.cs)
                SlideMove(p, mv.x * dt, mv.y * dt);
                RegAfterMove(p, before, dt);
                if (p.riding) VehDrain(p, U.DistXZ(before, p.pos), run); // 탈것 배터리 (Vehicles.cs)
                float ty = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                p.yaw = Mathf.LerpAngle(p.yaw, ty, Mathf.Min(1f, dt * 12f));
                p.moving = Mathf.Min(1f, p.moving + dt * 5f);
            }
            else
            {
                p.moving = Mathf.Max(0f, p.moving - dt * 5f);
                Vector2 mv = RegMove(p, 0f, 0f, dt); // 얼음 위에선 손 떼도 미끄러짐
                if (mv.sqrMagnitude > 0.04f) { Vector3 before = p.pos; SlideMove(p, mv.x * dt, mv.y * dt); RegAfterMove(p, before, dt); }
            }
            PushOut(ref p.pos, 0.7f, p.room);
            float gy = Ground(p, p.pos.x, p.pos.z);
            if (jump && p.onGround && !(p.riding && p.rideId == "rover")) { p.vy = (p.Is("fluff") ? Abil.FluffJump : 11f) * RegJump(p); p.onGround = false; p.sink = 0f; if (p == me) Sfx.Jump(); }
            JetThrust(p, jump, dt); // 제트팩
            if (!p.onGround)
            {
                p.vy -= 32f * dt;
                // 솜털족: 떨어지는 중에 점프 키를 누르고 있으면 활공
                p.gliding = p.Is("fluff") && jump && p.vy < 0f && !p.riding;
                if (p.gliding) p.vy = Mathf.Max(p.vy, -Abil.FluffGlideFall);
                p.pos.y += p.vy * dt;
                if (p.pos.y <= gy) { p.pos.y = gy; p.onGround = true; p.vy = 0f; p.gliding = false; }
            }
            else { p.pos.y = gy; p.gliding = false; }
            if (p.Is("flame") && run && len > 0.01f) { p.trailAcc += dt; if (p.trailAcc > 0.12f) { p.trailAcc = 0f; AddTrail(p.pos); } }
        }

        void PlaceChar(Miner p)
        {
            p.tr.position = p.pos + Vector3.down * p.sink; // 온천물/유사에 잠김 (Regions.cs)
            p.tr.rotation = Quaternion.Euler(0f, p.yaw, 0f);
            p.vis.Animate(T, p.moving, p.stun > 0f);
            CosPlace(p); // 춤, 모자 장식
        }

        // ---------- 산소 ----------
        bool UpdateO2(Miner p, float dt, bool running)
        {
            bool atBase = U.DistXZ(p.pos, p.site.pos) < 8f;
            if (atBase) { p.o2 = Mathf.Min(100f, p.o2 + Cfg.O2Charge * dt); return true; }
            if (SpotO2(p, dt)) return false; // 얼음 동굴 입구 안
            float drain = p.room == null && U.IsWaste(p.pos.x, p.pos.z) ? Cfg.O2Waste : Cfg.O2Village;
            if (running) drain += Cfg.O2Run * (p.Is("flame") ? Abil.FlameRunO2 : 1f);
            if (p.Is("cactus")) drain *= Abil.CactusO2;
            drain *= RegO2(p); // 온천 분지는 덜, 용암 균열대는 더 (Regions.cs)
            drain *= 1f - p.O2Cut; // 산소 연구원
            drain *= 1f - p.RideO2Cut; // 로버 안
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
                fadeText = L.T("산소 부족! 기지로 텔레포트…");
                fadeT = 1.4f;
                p.stun = 99f; // 연출 중 이동 금지
                StartCoroutine(TeleportLater(p, 0.9f));
            }
            else
            {
                Teleport(p);
                Toast(p.name + L.T(" 산소 바닥 → 기지로 텔레포트"));
            }
        }

        System.Collections.IEnumerator TeleportLater(Miner p, float wait)
        {
            yield return new WaitForSeconds(wait);
            if (htPhase > 0) { if (p.stun > 50f) p.stun = 0f; yield break; } // 그 사이 미니게임이 시작됨 → 경기장에서 끌어내지 않음
            Teleport(p);
            Toast(L.T("산소 바닥 패널티: ") + (int)Cfg.O2Penalty + L.T("초 동안 못 움직여요"), 1);
        }

        void Teleport(Miner p)
        {
            p.room = null;
            if (p == me) snapCam = true;
            p.pos = HomeSpot(p, 7f);
            p.vy = 0f; p.onGround = true;
            p.stun = Cfg.O2Penalty;
            p.o2 = 0f;
        }
    }
}
