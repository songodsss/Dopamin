using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 온라인 대기실 = 행성 궤도의 큰 모선 안 (유저 아이디어 2026-12-08)
    //  - 발판 6개에 참가자가 서 있고, 뒤에 각자 고른 기지 디자인이 작은 우주선으로 도킹돼 있음
    //  - 큰 창 밖으로 진짜 플레이 행성(마을/황무지)이 보임: 창 앞에 둔 카메라가 RenderTexture 로 찍음
    //  - 왼쪽 꾸미기 부스(거울)를 누르면 꾸미기 방이 열림. 바꾸면 바로 모두에게 보임 (기지 우주선도 바로 바뀜)
    //  - 참가자는 "준비 완료", 모두 준비되면 방장이 "출발!" → 종족 고르기 → 기지 우주선 타고 행성으로 (LaunchSeq.cs)
    // 대기실의 캐릭터 모습은 "대기실 모습" 종족(◀ ▶로 바꿈). 진짜 종족은 출발을 누른 뒤 종족 고르기 화면에서 정함
    // 혼자 하기도 같은 대기실을 거침 (soloLobby): 컴퓨터(봇) 수/난이도 고르고 출발 → 종족 고르기 → 출발 장면 (유저 2026-12-08)
    // 대기실 안에서 WASD 로 돌아다님. 온라인이면 위치가 모두에게 보임 (Net.SetLobbyPos)
    public partial class Game
    {
        // 창 밖으로 행성이 잘 보이는 하늘 위치 (마을 쪽 = -z 를 바라봄). 출발 장면의 모선도 같은 자리
        static readonly Vector3 LobbyPos = new Vector3(0f, 80f, 312f);
        static readonly Vector3 LobbyCamLocal = new Vector3(0f, 6.4f, 13.5f), LobbyLookLocal = new Vector3(0f, 3.3f, -3f);

        // 창 밖 화면 카메라: 방과 따로, 마을이 창 아래쪽 가운데에 크게 보이는 자리 (모선 앞쪽 하늘)
        static readonly Vector3 WindowCamPos = new Vector3(0f, 42f, 112f);
        Mothership.Lobby lobby;
        Camera lobbyViewCam;
        RenderTexture lobbyRT;
        string lobbyRace;
        float lobbyViewAcc, lobbyShadowWas = -1f; // 창 밖 화면은 1초에 15번만 찍음 + 대기실에선 그림자 거리 짧게 (렉 줄이기, 유저 2026-12-09)
        bool lobbyReady, lobbyCosWas;
        public bool soloLobby;   // 홈 "게임 시작" → 혼자 하기 대기실
        bool InLobby { get { return netLobby || soloLobby; } }

        // 내가 걷는 자리 (방 기준 로컬 좌표)
        Vector3 myLPos; float myLYaw, myLHop, myLHopV, myLMove; bool myLPlaced;
        float lobOrbit; Vector3 lobFocus; bool lobFocusInit;
        static readonly Vector3 LobbyWalkC = new Vector3(0f, 0.2f, -1.2f); // 걷는 곳 가운데 (난간 고리 중심)
        public const float LobbyShipScale = 0.38f;

        class LPad
        {
            public bool occ, me, bot, ready, dressing, host;
            public string name, race, look, baseId;
            public CharVisual vis;
            public Mothership.Ship ship;
            public string visRace, visLook, shipKey;
            public float pop = 1f, shipPop = 1f, cheer = -1f, idle;
            public Vector3 cur; public float yaw; public bool placed;
            public Transform badge, warn;
        }
        readonly LPad[] lpads = { new LPad(), new LPad(), new LPad(), new LPad(), new LPad(), new LPad() };

        string LobbyRaceId
        {
            get
            {
                if (lobbyRace == null)
                {
                    lobbyRace = Prefs.GetString("dop_lobby_race", "");
                    if (!ValidRace(lobbyRace)) lobbyRace = DB.Races[Random.Range(0, DB.Races.Length)].id;
                }
                return lobbyRace;
            }
        }
        static bool ValidRace(string id) { if (string.IsNullOrEmpty(id)) return false; foreach (var r in DB.Races) if (r.id == id) return true; return false; }
        void SetLobbyRace(string id) { lobbyRace = id; Prefs.SetString("dop_lobby_race", id); }
        void StepLobbyRace(int d)
        {
            int i = 0; for (int k = 0; k < DB.Races.Length; k++) if (DB.Races[k].id == LobbyRaceId) i = k;
            i = (i + d + DB.Races.Length) % DB.Races.Length;
            SetLobbyRace(DB.Races[i].id);
            Sfx.Pick();
        }

        // ---------- 만들기 / 지우기 ----------
        void BuildLobby()
        {
            lobbyRT = new RenderTexture(1280, 400, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2, name = "LobbyWindow" };
            lobby = Mothership.BuildInterior(world, LobbyPos, lobbyRT);
            var cg = new GameObject("LobbyViewCam");
            cg.transform.SetParent(world, false);
            lobbyViewCam = cg.AddComponent<Camera>();
            // 창 바로 밖에서 마을 쪽을 살짝 내려다봄 (방은 뒤에 있어서 안 찍힘)
            Vector3 cp = WindowCamPos;
            lobbyViewCam.transform.position = cp;
            lobbyViewCam.transform.rotation = Quaternion.Euler(7f, 180f, 0f);
            lobbyViewCam.fieldOfView = 36f;
            lobbyViewCam.nearClipPlane = 1.5f;
            lobbyViewCam.farClipPlane = 1500f;
            lobbyViewCam.clearFlags = CameraClearFlags.SolidColor;
            lobbyViewCam.backgroundColor = DB.Hex(0xc8786c);
            lobbyViewCam.depth = -10;
            lobbyViewCam.targetTexture = lobbyRT;
            lobbyViewCam.enabled = false; // 직접 Render() (UpdateLobby)
            lobbyViewAcc = 1f;
            lobbyShadowWas = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = Mathf.Min(lobbyShadowWas, 28f); // 방 안만 그림자 (창 밖 카메라가 행성 전체 그림자를 찍지 않게)
            cam.farClipPlane = 90f; // 방 밖 행성은 창 화면(RenderTexture)으로만 보임
            Mothership.SkyDecor(lobby.root, cp, Vector3.back, lobby.anim);
            foreach (var p in lpads) { p.occ = false; p.vis = null; p.ship = null; p.visRace = p.visLook = p.shipKey = null; p.placed = false; p.badge = null; p.warn = null; }
            for (int i = 0; i < 6; i++) { lpads[i].badge = ReadyBadge(lobby.root); lpads[i].warn = WarnMark(lobby.root); }
            cam.fieldOfView = 50f;
            myLPlaced = false; lobFocusInit = false; lobOrbit = 0f;
        }

        void DestroyLobby()
        {
            if (lobby != null && lobby.root != null) Destroy(lobby.root.gameObject);
            if (lobbyViewCam != null) Destroy(lobbyViewCam.gameObject);
            if (lobbyRT != null) { lobbyRT.Release(); Destroy(lobbyRT); }
            lobby = null; lobbyViewCam = null; lobbyRT = null;
            foreach (var p in lpads) { p.vis = null; p.ship = null; p.occ = false; p.visRace = p.visLook = p.shipKey = null; p.badge = null; p.warn = null; }
            if (cam != null) { cam.fieldOfView = 55f; cam.farClipPlane = 900f; }
            if (lobbyShadowWas >= 0f) { QualitySettings.shadowDistance = lobbyShadowWas; lobbyShadowWas = -1f; }
            RenderSettings.fogStartDistance = 70f; RenderSettings.fogEndDistance = 230f;
        }

        // 준비 완료 배지: 초록 원 + 흰 체크 (카메라를 봄)
        static Transform ReadyBadge(Transform parent)
        {
            var t = new GameObject("ready_badge").transform;
            t.SetParent(parent, false);
            var disc = Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.62f, 0.05f, 0.62f), DB.Hex(0x3ccf5a), 0f, DB.Hex(0x20a040) * 0.6f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var rim = CosBuild.MeshObj(CosBuild.Torus(0.31f, 0.035f, 28, 6), t, Vector3.zero, new Vector3(90f, 0, 0), Vector3.one, Color.white, 0f, Color.white * 0.4f);
            var a = Toon.Prim(PrimitiveType.Cube, t, new Vector3(-0.07f, -0.03f, -0.05f), new Vector3(0.07f, 0.2f, 0.04f), Color.white, 0f, Color.white * 0.5f);
            a.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            var b = Toon.Prim(PrimitiveType.Cube, t, new Vector3(0.06f, 0.03f, -0.05f), new Vector3(0.07f, 0.34f, 0.04f), Color.white, 0f, Color.white * 0.5f);
            b.transform.localRotation = Quaternion.Euler(0, 0, -38f);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.gameObject.SetActive(false);
            return t;
        }

        // 아직 준비 안 함: 노란 느낌표
        static Transform WarnMark(Transform parent)
        {
            var t = new GameObject("warn_mark").transform;
            t.SetParent(parent, false);
            Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.1f, 0), new Vector3(0.09f, 0.28f, 0.06f), DB.Hex(0xffd23a), 0.02f, DB.Hex(0xffa000) * 0.5f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.12f, 0), Vector3.one * 0.09f, DB.Hex(0xffd23a), 0.02f, DB.Hex(0xffa000) * 0.5f);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.gameObject.SetActive(false);
            return t;
        }

        // ---------- 매 프레임 (Update 에서) ----------
        void UpdateLobby(float dt)
        {
            // 혼자 하기 종족 고르기 중에도 뒤에 모선 대기실이 보이게 (유저 2026-12-09: 뒤가 바깥 행성이었음)
            bool want = !started && InLobby && (atHome || (soloLobby && pickLeft >= 0f));
            if (!want) { if (lobby != null) DestroyLobby(); return; }
            if (lobby == null) BuildLobby();
            RenderSettings.fogStartDistance = 220f; RenderSettings.fogEndDistance = 560f;
            foreach (var a in lobby.anim) a(T);
            lobbyViewAcc += dt;
            if (lobbyViewAcc >= 1f / 15f && lobbyViewCam != null) { lobbyViewAcc = 0f; lobbyViewCam.Render(); }

            // 꾸미기 방을 닫으면 거기서 보던 종족을 대기실 모습으로
            if (lobbyCosWas && !cosOpen) SetLobbyRace(CosRace);
            lobbyCosWas = cosOpen;

            CosLook myLook = Cos.LookFor(LobbyRaceId);
            string myLookStr = myLook.ToNet();
            UpdateLobbyWalk(dt);

            // 혼자 하기: 나 + 컴퓨터(봇)
            if (soloLobby && !netLobby)
            {
                int ns = 0;
                Occupy(lpads[ns++], L.T("나"), LobbyRaceId, myLookStr, true, cosOpen, true, false, true);
                var usedS = new List<string> { LobbyRaceId };
                for (int b = 0; b < botCount && ns < 6; b++) Occupy(lpads[ns++], L.T("컴퓨터 ") + (b + 1), BotLobbyRace(b, usedS), "", true, false, false, true, false);
                for (int i = ns; i < 6; i++) lpads[i].occ = false;
                for (int i = 0; i < 6; i++) UpdatePad(i, lpads[i], dt, null);
                return;
            }

            var net = Net.Ensure();
            bool host = net.InSession && net.AmHost;
            net.SetLobbyMe(LobbyRaceId, myLookStr, lobbyReady, cosOpen);
            net.SetLobbyPos(myLPos, myLYaw);

            // 누가 어느 발판에: 참가자 순서 (방장 먼저) → 봇
            var used = new List<string>();
            var who = new NetMember[6];
            int n = 0;
            if (!net.InSession || net.members.Count == 0)
            {
                Occupy(lpads[n++], L.T("나"), LobbyRaceId, myLookStr, lobbyReady, cosOpen, true, false, true);
            }
            else
            {
                for (int i = 0; i < net.members.Count && n < 6; i++)
                {
                    var m = net.members[i];
                    bool mine = net.IsMe(m);
                    string race = mine ? LobbyRaceId : (ValidRace(m.race) ? m.race : DB.Races[(i * 5 + 3) % DB.Races.Length].id);
                    used.Add(race);
                    if (!mine) who[n] = m;
                    if (mine) Occupy(lpads[n++], m.name, race, myLookStr, i == 0 || lobbyReady, cosOpen, true, false, i == 0);
                    else Occupy(lpads[n++], m.name, race, m.look, i == 0 || m.ready, m.dressing, false, false, i == 0);
                }
                for (int b = 0; b < net.botCount && n < 6; b++)
                    Occupy(lpads[n++], L.T("봇 ") + (b + 1), BotLobbyRace(b, used), "", true, false, false, true, false);
            }
            for (int i = n; i < 6; i++) lpads[i].occ = false;
            if (!host && !net.InSession) lobbyReady = false;

            for (int i = 0; i < 6; i++) UpdatePad(i, lpads[i], dt, who[i]);
        }

        static string BotLobbyRace(int b, List<string> used)
        {
            string race = null;
            for (int k = 0; k < DB.Races.Length && race == null; k++) { var id = DB.Races[(k * 7 + b * 3 + 5) % DB.Races.Length].id; if (!used.Contains(id)) race = id; }
            if (race == null) race = DB.Races[b % DB.Races.Length].id;
            used.Add(race);
            return race;
        }

        // ---------- 대기실 안 걸어 다니기 (WASD + Shift 달리기 + Space 점프, 카메라 기준) ----------
        bool LobbyKeysFree { get { return atHome && !OnlinePicking && !cosOpen && !settingsOpen && !keyMenuOpen && GUIUtility.keyboardControl == 0 && !Keys.Capturing; } }

        void UpdateLobbyWalk(float dt)
        {
            int mi = -1; for (int i = 0; i < 6; i++) if (lpads[i].occ && lpads[i].me) mi = i;
            if (!myLPlaced)
            {
                myLPos = lobby.pads[mi >= 0 ? mi : 0]; myLYaw = 0f; myLHop = 0f; myLHopV = 0f;
                myLPlaced = mi >= 0;
            }
            myLMove = 0f;
            if (mi >= 0 && lpads[mi].dressing) return; // 꾸미는 중엔 거울 앞으로 저절로 걸어감 (UpdatePad)
            Vector2 inp = Vector2.zero;
            if (LobbyKeysFree)
            {
                if (Keys.Held("forward")) inp.y += 1f;
                if (Keys.Held("back")) inp.y -= 1f;
                if (Keys.Held("turnRight")) inp.x += 1f;
                if (Keys.Held("turnLeft")) inp.x -= 1f;
                if (Keys.Down("jump") && myLHop <= 0.001f) { myLHopV = 6.2f; Sfx.Tick(); }
                if (Keys.Down("interact") && NearMirror) { Sfx.Tick(); OpenLobbyCos(); }
            }
            // 점프
            if (myLHop > 0f || myLHopV > 0f)
            {
                myLHopV -= 18f * dt;
                myLHop += myLHopV * dt;
                if (myLHop <= 0f) { myLHop = 0f; myLHopV = 0f; }
            }
            if (inp.sqrMagnitude < 0.01f) return;
            inp = inp.normalized;
            // 카메라가 보는 방향 기준 (방 로컬)
            Vector3 f = lobby.root.InverseTransformDirection(cam.transform.forward); f.y = 0f;
            if (f.sqrMagnitude < 0.001f) f = Vector3.back;
            f.Normalize();
            Vector3 r = new Vector3(f.z, 0f, -f.x); // 화면 오른쪽 = Cross(위, 앞) (유저: 좌우가 반대로 움직였음)
            Vector3 mv = f * inp.y + r * inp.x;
            float spd = Keys.Held("run") ? 8.5f : 5.2f;
            myLPos += mv * spd * dt;
            myLPos = ClampLobbyWalk(myLPos);
            myLYaw = Mathf.LerpAngle(myLYaw, Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg, dt * 12f);
            myLMove = Keys.Held("run") ? 1f : 0.75f;
        }

        // 걷는 곳: 가운데 둥근 바닥 안 (앞쪽은 난간 안쪽까지, 앞 가운데 계단 쪽은 조금 더), 뒤는 도킹 선반 앞까지
        static Vector3 ClampLobbyWalk(Vector3 p)
        {
            Vector3 d = p - LobbyWalkC; d.y = 0f;
            float ang = Mathf.Atan2(d.z, Mathf.Abs(d.x)) * Mathf.Rad2Deg; // 옆 = 0, 앞 = 90
            float rMax = Mathf.Lerp(11.0f, 9.7f, Mathf.InverseLerp(8f, 20f, ang));
            if (ang > 64f) rMax = Mathf.Lerp(9.7f, 10.6f, Mathf.InverseLerp(64f, 80f, ang)); // 난간 사이 열린 곳
            if (d.magnitude > rMax) d = d.normalized * rMax;
            p = LobbyWalkC + d;
            p.z = Mathf.Max(p.z, -4.25f);
            p.y = 0.2f;
            return p;
        }

        bool NearMirror
        {
            get
            {
                if (lobby == null) return false;
                Vector3 d = myLPos - lobby.mirrorSpot; d.y = 0f;
                return d.magnitude < 2.6f;
            }
        }

        static void Occupy(LPad p, string name, string race, string look, bool ready, bool dressing, bool me, bool bot, bool isHost)
        {
            if (!p.occ) { p.pop = 0f; p.placed = false; }
            p.occ = true; p.name = name; p.race = race; p.look = look ?? ""; p.dressing = dressing; p.me = me; p.bot = bot; p.host = isHost;
            if (ready && !p.ready) p.cheer = 0f;
            p.ready = ready;
        }

        void UpdatePad(int i, LPad p, float dt, NetMember nmb)
        {
            var root = lobby.root;
            Vector3 padL = lobby.pads[i];
            // 빈 자리: 다 치움
            if (!p.occ)
            {
                if (p.vis != null) { Destroy(p.vis.root.gameObject); p.vis = null; p.visRace = null; p.visLook = null; }
                if (p.ship != null) { Destroy(p.ship.root.gameObject); p.ship = null; p.shipKey = null; }
                p.ready = false;
                if (p.badge != null) p.badge.gameObject.SetActive(false);
                if (p.warn != null) p.warn.gameObject.SetActive(false);
                if (lobby.rings[i] != null) lobby.rings[i].sharedMaterial = Toon.Mat(DB.Hex(0x8a82aa), 0f, DB.Hex(0x302a48));
                if (lobby.bayRings[i] != null) lobby.bayRings[i].sharedMaterial = Toon.Mat(DB.Hex(0x6a6490), 0f, DB.Hex(0x202040));
                return;
            }
            var rd = DB.Race(p.race);
            CosLook L = p.bot || string.IsNullOrEmpty(p.look) ? new CosLook { hat = p.bot ? "hat_helmet" : "hat_none" } : (CosLook.FromNet(p.look) ?? new CosLook());
            // 캐릭터
            if (p.vis == null || p.visRace != p.race)
            {
                Vector3 keep = p.vis != null ? p.cur : padL;
                if (p.vis != null) Destroy(p.vis.root.gameObject);
                p.vis = new CharVisual(rd, root);
                p.visRace = p.race; p.visLook = null;
                p.cur = keep; p.pop = 0f;
                fx.Puff(root.TransformPoint(keep + Vector3.up * 0.8f), Color.Lerp(rd.col, Color.white, 0.4f), 0.7f, 0.6f, null, 2f);
            }
            string lk = L.VisKey();
            if (lk != p.visLook)
            {
                bool first = p.visLook == null;
                CosBuild.Dress(p.vis, L);
                p.visLook = lk;
                if (!first) { for (int k = 0; k < 8; k++) fx.Puff(p.vis.root.position + Vector3.up * 1.2f + Random.insideUnitSphere * 0.7f, U.Pick(new[] { DB.Hex(0xfff38a), DB.Hex(0xffb0d8), DB.Hex(0x9ff0ff) }), 0.14f, 0.7f, Vector3.up * 0.8f, 1f); Sfx.Pick(); }
            }
            // 기지 우주선 (기지 디자인 + 종족 색)
            string bid = L.baseId; var bit = Cos.Item(bid);
            if (bit == null || bit.slot != "base") bid = BaseBuild.Default;
            string sk = bid + "|" + p.race;
            if (sk != p.shipKey)
            {
                bool first = p.shipKey == null;
                if (p.ship != null) Destroy(p.ship.root.gameObject);
                p.ship = Mothership.MakeShip(root, bid, rd.col, LobbyShipScale, i);
                p.ship.root.localPosition = lobby.bays[i];
                p.shipKey = sk; p.shipPop = 0f;
                if (!first)
                {
                    Vector3 w = root.TransformPoint(lobby.bays[i] + Vector3.up * 1.2f);
                    for (int k = 0; k < 12; k++) fx.Puff(w + Random.insideUnitSphere * 1.1f, k % 2 == 0 ? Color.white : Color.Lerp(rd.col, Color.white, 0.3f), 0.35f, 0.7f, Random.insideUnitSphere * 1.5f, 1.6f);
                    Sfx.Coin();
                }
            }
            p.shipPop = Mathf.Min(1f, p.shipPop + dt / 0.45f);
            float sp = EaseBack(p.shipPop);
            p.ship.root.localPosition = lobby.bays[i] + Vector3.up * (Mathf.Sin(T * 1.4f + i) * 0.1f);
            p.ship.root.localRotation = Quaternion.Euler(Mathf.Sin(T * 0.9f + i) * 2f, Mathf.Sin(T * 0.5f + i * 2f) * 6f, Mathf.Sin(T * 1.1f + i) * 2f);
            p.ship.root.localScale = Vector3.one * Mathf.Max(0.01f, sp);
            if (p.ship.anim != null) p.ship.anim(T);
            if (p.ship.flames != null) p.ship.flames.localScale = new Vector3(1f, 0.55f + 0.25f * Mathf.Sin(T * 23f + i), 1f);
            if (lobby.bayRings[i] != null) lobby.bayRings[i].sharedMaterial = Toon.Mat(Color.Lerp(rd.col, Color.white, 0.25f), 0f, rd.col * 0.8f);

            // 위치: 꾸미는 중이면 거울 앞으로 걸어감. 나는 내가 걷는 자리, 다른 사람은 받은 자리 (없으면 발판)
            Vector3 target = padL;
            bool hasNetPos = nmb != null && nmb.lhas;
            if (hasNetPos) target = ClampLobbyWalk(nmb.lpos);
            if (p.dressing)
            {
                int k = 0; for (int j = 0; j < i; j++) if (lpads[j].occ && lpads[j].dressing) k++;
                target = lobby.mirrorSpot + new Vector3(-k * 0.9f, 0f, k * 0.7f);
            }
            if (!p.placed) { p.cur = p.me && myLPlaced ? myLPos : padL; p.placed = true; }
            float moving = 0f;
            if (p.me && !p.dressing)
            {
                p.cur = myLPos;
                p.yaw = myLYaw;
                moving = myLMove;
            }
            else
            {
                Vector3 d = target - p.cur; d.y = 0f;
                if (d.magnitude > 0.05f)
                {
                    float spd = hasNetPos && !p.dressing ? Mathf.Max(5.2f, d.magnitude * 7f) : 6f;
                    p.cur += d.normalized * Mathf.Min(d.magnitude, dt * spd);
                    p.yaw = Mathf.LerpAngle(p.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 10f);
                    moving = Mathf.Clamp01(d.magnitude * 3f);
                }
                else
                {
                    float face = 0f; // 카메라 쪽(+z)
                    if (p.dressing) { Vector3 f = lobby.mirrorLook - p.cur; face = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
                    else if (hasNetPos) face = nmb.lyaw;
                    else face = Mathf.Atan2(-padL.x * 0.12f, 1f) * Mathf.Rad2Deg; // 살짝 가운데를 향함
                    p.yaw = Mathf.LerpAngle(p.yaw, face, dt * 6f);
                }
                if (p.me) { myLPos = p.cur; myLYaw = p.yaw; } // 꾸미기 끝나면 거울 앞에서 이어서 걸음
            }
            // 준비하면 만세 점프
            float hop = 0f;
            if (p.cheer >= 0f)
            {
                p.cheer += dt;
                hop = Mathf.Sin(Mathf.Clamp01(p.cheer / 0.5f) * Mathf.PI) * 0.7f;
                if (p.cheer > 0.5f) p.cheer = -1f;
                if (p.cheer > 0f && p.cheer < dt * 1.5f)
                    for (int k = 0; k < 10; k++) fx.Puff(root.TransformPoint(p.cur + Vector3.up * 1.4f), U.Pick(new[] { DB.Hex(0x7dffa8), DB.Hex(0xfff38a), DB.Hex(0xffffff) }), 0.16f, 0.7f, Random.insideUnitSphere * 2.5f + Vector3.up * 1.5f, 1f);
            }
            else if (p.ready && !p.dressing && !p.me && moving < 0.1f && Mathf.Repeat(T * 0.45f + i * 0.31f, 1f) < 0.12f) hop = Mathf.Sin(Mathf.Repeat(T * 0.45f + i * 0.31f, 1f) / 0.12f * Mathf.PI) * 0.3f;
            if (p.me) hop += myLHop;
            p.pop = Mathf.Min(1f, p.pop + dt / 0.35f);
            var vr = p.vis.root;
            vr.localPosition = p.cur + Vector3.up * hop;
            vr.localRotation = Quaternion.Euler(0, p.yaw, 0);
            vr.localScale = Vector3.one * Mathf.Max(0.01f, EaseBack(p.pop));
            p.vis.Animate(T + i * 0.4f, moving, false);
            CosBuild.Bob(p.vis, T);

            // 발판 고리: 준비 = 초록, 아니면 노랑
            if (lobby.rings[i] != null)
                lobby.rings[i].sharedMaterial = p.ready ? Toon.Mat(DB.Hex(0x7dffa8), 0f, DB.Hex(0x30d060)) : Toon.Mat(DB.Hex(0xffd04a), 0f, DB.Hex(0xffb020) * 0.9f);

            // 머리 위: 준비 배지 / 느낌표
            float headY = 2.3f + (p.race == "ghost" ? 0.5f : 0f);
            bool showBadge = p.ready && !p.dressing && Net.I != null && Net.I.InSession;
            if (p.badge != null)
            {
                p.badge.gameObject.SetActive(showBadge);
                if (showBadge)
                {
                    p.badge.position = root.TransformPoint(p.cur + Vector3.up * (headY + hop + Mathf.Sin(T * 2.4f + i) * 0.06f));
                    p.badge.rotation = Quaternion.LookRotation(p.badge.position - cam.transform.position);
                }
            }
            bool showWarn = !p.ready && !p.dressing && Net.I != null && Net.I.InSession;
            if (p.warn != null)
            {
                p.warn.gameObject.SetActive(showWarn);
                if (showWarn)
                {
                    p.warn.position = root.TransformPoint(p.cur + new Vector3(0.75f, headY - 0.5f + Mathf.Abs(Mathf.Sin(T * 3f + i)) * 0.12f, 0.2f));
                    p.warn.rotation = Quaternion.LookRotation(p.warn.position - cam.transform.position) * Quaternion.Euler(0, 0, 14f);
                }
            }
        }

        static float EaseBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        // ---------- 카메라 (LateUpdate 에서) ----------
        bool LobbyCamera()
        {
            if (lobby == null || lobby.root == null) return false;
            // 나를 따라가는 카메라 (방이 넓게 보이게 반쯤만 따라감). 오른쪽 마우스 끌기로 좌우로 돌려 보기
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool hasMe = false; for (int i = 0; i < 6; i++) if (lpads[i].occ && lpads[i].me) hasMe = true;
            Vector3 want = hasMe ? new Vector3(myLPos.x * 0.62f, 0f, Mathf.Clamp(myLPos.z, -4f, 8f) * 0.55f + 0.4f) : Vector3.zero;
            if (!lobFocusInit) { lobFocus = want; lobFocusInit = true; }
            lobFocus = Vector3.Lerp(lobFocus, want, 1f - Mathf.Exp(-dt * 3.5f));
            if (!cosOpen && Input.GetMouseButton(1)) lobOrbit = Mathf.Clamp(lobOrbit + Input.GetAxis("Mouse X") * 3.2f, -40f, 40f);
            else if (!Input.GetMouseButton(1)) lobOrbit = Mathf.Lerp(lobOrbit, 0f, 1f - Mathf.Exp(-dt * 0.6f));
            Vector3 look = lobFocus + (LobbyLookLocal - Vector3.zero);
            Vector3 off = Quaternion.Euler(0f, lobOrbit, 0f) * (LobbyCamLocal - LobbyLookLocal);
            Vector3 cp = look + off + new Vector3(0f, Mathf.Sin(T * 0.3f) * 0.08f, 0f);
            cam.transform.position = lobby.root.TransformPoint(cp);
            cam.transform.LookAt(lobby.root.TransformPoint(look));
            return true;
        }

        bool ToGui(Vector3 w, out Vector2 g)
        {
            var s = cam.WorldToScreenPoint(w);
            g = new Vector2(s.x / uiScale, (Screen.height - s.y) / uiScale);
            return s.z > 0f;
        }

        // ---------- 화면 ----------
        void DrawNetLobby()
        {
            if (soloLobby && !netLobby) { DrawSoloLobby(); return; }
            var net = Net.Ensure();
            if (nameInput == null) nameInput = net.myName;
            // 위 아래 살짝 어둡게 (글씨 잘 보이게)
            for (int i = 0; i < 6; i++) Fill(new Rect(0, i * 14f, VW, 14f), new Color(0.06f, 0.05f, 0.13f, 0.36f - i * 0.06f));
            for (int i = 0; i < 8; i++) Fill(new Rect(0, VH - (i + 1) * 18f, VW, 18f), new Color(0.06f, 0.05f, 0.13f, 0.5f - i * 0.06f));

            // 제목
            var title = new GUIStyle(sTitle) { fontSize = 30 };
            UiFonts.ShadowLabel(new Rect(22, 14, 500, 40), L.T("모선 대기실"), title);
            GUI.Label(new Rect(24, 50, 640, 22), "<color=" + Hx(CDim) + L.T(">행성 궤도 위 · 창밖이 우리가 적응 테스트할 새 행성이에요</color>"), sSmall);

            if (lobby != null) DrawLobbyTags(net.InSession);
            DrawLobbyWalkHint(net.InSession ? 128f : 84f);

            if (!net.InSession) { DrawLobbyConnect(net); return; }

            // 방 코드 (오른쪽 위)
            Rect cr = new Rect(VW - 330, 16, 310, 92);
            Box(cr);
            GUI.Label(new Rect(cr.x + 16, cr.y + 8, 200, 20), L.T("방 코드"), sSmall);
            // 방송에 방 코드가 나가지 않게 기본은 가림 (유저 2026-12-13). 보기 = 잠깐 보기, 복사는 가린 채로도 됨
            bool showCode = Prefs.GetInt("show_code", 0) == 1;
            string codeTxt = net.code.Length == 0 ? "…" : showCode ? net.code : new string('●', net.code.Length);
            GUI.Label(new Rect(cr.x + 16, cr.y + 26, 150, 44), "<b><color=" + Hx(CAccent) + ">" + codeTxt + "</color></b>", new GUIStyle(sTitle) { fontSize = showCode ? 32 : 20 });
            GUI.enabled = net.code.Length > 0;
            if (GUI.Button(new Rect(cr.xMax - 168, cr.y + 30, 72, 36), showCode ? L.T("가리기") : L.T("보기"), sBtn)) { Sfx.Tick(); Prefs.SetInt("show_code", showCode ? 0 : 1); Prefs.Save(); }
            if (GUI.Button(new Rect(cr.xMax - 90, cr.y + 30, 74, 36), L.T("복사"), sBtn)) { Sfx.Tick(); GUIUtility.systemCopyBuffer = net.code; Toast(L.T("방 코드를 복사했어요")); }
            GUI.enabled = true;
            GUI.Label(new Rect(cr.x + 16, cr.y + 68, cr.width - 30, 20), L.T("친구에게 보내면 '코드로 참가'로 들어와요"), new GUIStyle(sSmall) { fontSize = 12 });

            // 아래 조작판
            bool host = net.AmHost;
            int humans = net.members.Count, total = humans + net.botCount, readyN = 0, need = 0;
            for (int i = 0; i < net.members.Count; i++) { if (i == 0) continue; need++; if (net.members[i].ready) readyN++; }
            float W = Mathf.Min(880f, VW - 40f), H = host ? 150f : 112f;
            Rect br = new Rect(VW / 2 - W / 2, VH - H - 16, W, H);
            Box(br);
            GUILayout.BeginArea(new Rect(br.x + 18, br.y + 12, br.width - 36, br.height - 20));
            GUILayout.BeginHorizontal();
            // 대기실 모습 종족
            if (Btn("◀", true, false, GUILayout.Width(44), GUILayout.Height(46))) StepLobbyRace(-1);
            var rd = DB.Race(LobbyRaceId);
            GUILayout.Label("<size=12><color=" + Hx(CDim) + L.T(">대기실 모습</color></size>\n<b><color=") + Hx(Color.Lerp(rd.col, Color.white, 0.35f)) + ">" + rd.name + "</color></b>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = false }, GUILayout.Width(110), GUILayout.Height(46));
            if (Btn("▶", true, false, GUILayout.Width(44), GUILayout.Height(46))) StepLobbyRace(1);
            GUILayout.Space(12);
            if (Btn(L.T("꾸미기 (거울)"), true, false, GUILayout.Width(L.En ? 178 : 150), GUILayout.Height(46))) OpenLobbyCos();
            GUILayout.FlexibleSpace();
            if (host)
            {
                bool ok = total >= 2 && readyN >= need;
                string label = total < 2 ? L.T("2명 이상이어야 출발 (봇 추가 가능)") : readyN < need ? L.T("모두 준비하면 출발 (") + readyN + "/" + need + ")" : L.T("출발!");
                if (Btn(FitText(label, sBtnPri, 300f), ok, true, GUILayout.Width(300), GUILayout.Height(50))) net.StartMatch();
            }
            else
            {
                if (Btn(lobbyReady ? L.T("준비 취소") : L.T("준비 완료!"), !net.busy, !lobbyReady, GUILayout.Width(220), GUILayout.Height(50))) lobbyReady = !lobbyReady;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            if (host)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(L.T("봇 추가"), sLabel, GUILayout.Width(62), GUILayout.Height(32));
                int maxB = Net.MaxPlayers - net.members.Count;
                for (int b = 0; b <= maxB; b++) if (Btn(b.ToString(), true, net.botCount == b, GUILayout.Width(40), GUILayout.Height(32))) net.SetBots(b);
                GUILayout.Space(16);
                if (net.botCount > 0) BotLvButtons(32); // 봇 난이도 (방장 컴퓨터가 봇을 움직임, Bots.cs)
                GUILayout.Space(12);
                RulesButton(32); // 방 규칙 (Rules.cs)
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            string info = host
                ? L.T("참가 ") + humans + L.T("명 + 봇 ") + net.botCount + L.T(" · 출발하면 모두 이번 판 변신 DNA를 골라요 (") + (int)Abil.PickTime + L.T("초, 겹치기 없음)")
                : net.members.Count == 0 ? L.T("방장 컴퓨터에 연결 중…") : (lobbyReady ? L.T("준비 완료! 방장이 출발하길 기다리는 중…") : L.T("준비 완료를 누르면 방장이 출발할 수 있어요")) + L.T(" · 준비 ") + readyN + "/" + need;
            GUILayout.Label("<color=" + Hx(CDim) + ">" + info + "</color>", new GUIStyle(sSmall) { wordWrap = false });
            GUILayout.EndArea();

            // 방 나가기 (왼쪽 아래)
            if (GUI.Button(new Rect(20, br.x < 170f ? br.y - 52 : VH - 62, 140, 44), L.T("방 나가기"), sBtn)) { Sfx.Tick(); net.Leave(); net.error = ""; lobbyReady = false; }
            float sy = br.y - 26;
            if (net.status.Length > 0) { GUI.Label(new Rect(br.x, sy, br.width, 22), "<color=" + Hx(CDim) + ">" + net.status + "</color>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter }); sy -= 22; }
            if (net.error.Length > 0) GUI.Label(new Rect(br.x, sy, br.width, 22), "<color=" + Hx(CBad) + ">" + net.error + "</color>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter });
        }

        void OpenLobbyCos()
        {
            OpenCos();
            for (int k = 0; k < DB.Races.Length; k++) if (DB.Races[k].id == LobbyRaceId) cosRaceIdx = k;
            lobbyCosWas = true;
        }

        // 발판 아래 이름표, 꾸미는 중 말풍선, 꾸미기 부스 안내
        void DrawLobbyTags(bool inSession)
        {
            var root = lobby.root;
            var tag = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = 15 };
            for (int i = 0; i < 6; i++)
            {
                var p = lpads[i];
                Vector2 g;
                Vector3 at = p.occ && p.vis != null ? p.cur : lobby.pads[i];
                if (!ToGui(root.TransformPoint(at + new Vector3(0, 0f, 1.25f)), out g)) continue;
                if (!p.occ)
                {
                    if (inSession) GUI.Label(new Rect(g.x - 60, g.y - 2, 120, 24), L.T("<color=#ffffff55>빈 자리</color>"), tag);
                    continue;
                }
                var rd = DB.Race(p.race);
                string nm = p.name + (p.me ? L.T(" (나)") : "");
                float w = Mathf.Max(90f, tag.CalcSize(new GUIContent(nm)).x + 40f);
                Rect r = new Rect(g.x - w / 2, g.y - 2, w, 26);
                Fill(r, new Color(0.08f, 0.06f, 0.16f, 0.78f), 13f);
                if (p.me) { Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(CAccent.r, CAccent.g, CAccent.b, 0.55f), 15f); Fill(r, new Color(0.08f, 0.06f, 0.16f, 0.9f), 13f); }
                Fill(new Rect(r.x + 8, r.y + 7, 12, 12), rd.col, 6f);
                GUI.Label(new Rect(r.x + 16, r.y, r.width - 18, r.height), nm, tag);
                string sub = p.host ? L.T("<color=#fff38a>방장</color>") : p.bot ? "<color=" + Hx(CDim) + L.T(">봇</color>") : p.ready ? "<color=" + Hx(CGood) + L.T(">준비 완료</color>") : L.T("<color=#ffd23a>준비 중</color>");
                if (inSession) GUI.Label(new Rect(g.x - 60, r.yMax, 120, 18), sub, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = 12 });
                if (p.dressing && p.vis != null && ToGui(p.vis.root.position + Vector3.up * 2.6f, out g))
                {
                    Rect b = new Rect(g.x - 58, g.y - 30, 116, 28);
                    Fill(b, new Color(1f, 1f, 1f, 0.92f), 14f);
                    GUI.Label(b, L.T("<color=#3a2a5a>꾸미는 중") + new string('.', 1 + (int)(T * 2f) % 3) + "</color>", tag);
                }
            }
            // 꾸미기 부스: 거울 위 안내 + 부스를 누르면 열림
            Vector2 bg;
            if (!cosOpen && ToGui(root.TransformPoint(lobby.boothTop), out bg))
            {
                Rect lr = new Rect(bg.x - 80, bg.y - 6, 160, 30);
                bool hov = lr.Contains(Event.current.mousePosition);
                Fill(lr, hov ? new Color(1f, 0.75f, 0.4f, 0.95f) : new Color(0.08f, 0.06f, 0.16f, 0.8f), 15f);
                GUI.Label(lr, hov ? L.T("<color=#2a1700><b>꾸미기 부스</b></color>") : L.T("<color=#ffd890><b>꾸미기 부스</b></color> <size=12>클릭</size>"), tag);
                Vector2 b0, b1;
                bool a0 = ToGui(root.TransformPoint(lobby.boothTop + new Vector3(3.4f, -8f, 2f)), out b0);
                bool a1 = ToGui(root.TransformPoint(lobby.boothTop + new Vector3(-3f, -1f, -1f)), out b1);
                Rect area = a0 && a1 ? Rect.MinMaxRect(Mathf.Min(b0.x, b1.x), Mathf.Min(b0.y, b1.y), Mathf.Max(b0.x, b1.x), Mathf.Max(b0.y, b1.y)) : lr;
                if (GUI.Button(lr, GUIContent.none, GUIStyle.none) || GUI.Button(area, GUIContent.none, GUIStyle.none)) { Sfx.Tick(); OpenLobbyCos(); }
            }
            // 거울 가까이 가면: E 꾸미기
            Vector2 mg;
            if (!cosOpen && NearMirror && ToGui(root.TransformPoint(myLPos + Vector3.up * 2.9f), out mg))
            {
                Rect er = new Rect(mg.x - 70, mg.y - 34, 140, 30);
                Fill(er, new Color(1f, 1f, 1f, 0.94f), 15f);
                GUI.Label(er, "<color=#3a2a5a><b>" + Keys.Name("interact") + L.T("</b>  꾸미기</color>"), tag);
            }
        }

        // 왼쪽 위: 걸어 다니는 법
        void DrawLobbyWalkHint(float y)
        {
            if (cosOpen) return;
            string t = "<color=" + Hx(CDim) + ">" + Keys.Name("forward") + Keys.Name("turnLeft") + Keys.Name("back") + Keys.Name("turnRight") + L.T(" 걷기 · ") + Keys.Name("run") + L.T(" 달리기 · ") + Keys.Name("jump") + L.T(" 점프 · 오른쪽 마우스 끌기 = 둘러보기 · 거울 앞에서 ") + Keys.Name("interact") + L.T(" = 꾸미기</color>");
            GUI.Label(new Rect(24, y, 820, 22), t, new GUIStyle(sSmall) { wordWrap = false, fontSize = 13 });
        }

        // ---------- 혼자 하기 대기실 (홈 "게임 시작") ----------
        void DrawSoloLobby()
        {
            for (int i = 0; i < 6; i++) Fill(new Rect(0, i * 14f, VW, 14f), new Color(0.06f, 0.05f, 0.13f, 0.36f - i * 0.06f));
            for (int i = 0; i < 8; i++) Fill(new Rect(0, VH - (i + 1) * 18f, VW, 18f), new Color(0.06f, 0.05f, 0.13f, 0.5f - i * 0.06f));
            UiFonts.ShadowLabel(new Rect(22, 14, 500, 40), L.T("모선 대기실"), new GUIStyle(sTitle) { fontSize = 30 });
            GUI.Label(new Rect(24, 50, 640, 22), "<color=" + Hx(CDim) + L.T(">혼자 하기 · 컴퓨터 이주민과 함께 출발해요. 창밖이 우리가 갈 새 행성!</color>"), sSmall);
            if (lobby != null) DrawLobbyTags(false);
            DrawLobbyWalkHint(84f);

            float W = Mathf.Min(880f, VW - 40f), H = 150f;
            Rect br = new Rect(VW / 2 - W / 2, VH - H - 16, W, H);
            Box(br);
            GUILayout.BeginArea(new Rect(br.x + 18, br.y + 12, br.width - 36, br.height - 20));
            GUILayout.BeginHorizontal();
            if (Btn("◀", true, false, GUILayout.Width(44), GUILayout.Height(46))) StepLobbyRace(-1);
            var rd = DB.Race(LobbyRaceId);
            GUILayout.Label("<size=12><color=" + Hx(CDim) + L.T(">대기실 모습</color></size>\n<b><color=") + Hx(Color.Lerp(rd.col, Color.white, 0.35f)) + ">" + rd.name + "</color></b>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = false }, GUILayout.Width(110), GUILayout.Height(46));
            if (Btn("▶", true, false, GUILayout.Width(44), GUILayout.Height(46))) StepLobbyRace(1);
            GUILayout.Space(12);
            if (Btn(L.T("꾸미기 (거울)"), true, false, GUILayout.Width(L.En ? 178 : 150), GUILayout.Height(46))) OpenLobbyCos();
            GUILayout.FlexibleSpace();
            if (Btn(L.T("출발!"), true, true, GUILayout.Width(260), GUILayout.Height(50))) { Sfx.Tick(); tutForce = false; OpenSoloPick(); }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label(L.T("컴퓨터"), sLabel, GUILayout.Width(62), GUILayout.Height(32));
            for (int b = 1; b <= 5; b++) if (Btn(b.ToString(), true, botCount == b, GUILayout.Width(40), GUILayout.Height(32))) { botCount = b; Sfx.Tick(); }
            GUILayout.Space(16);
            BotLvButtons(32); // 봇 난이도 (Bots.cs)
            GUILayout.Space(12);
            RulesButton(32); // 방 규칙 (Rules.cs)
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Label("<color=" + Hx(CDim) + L.T(">나 + 컴퓨터 ") + botCount + L.T("명 · ") + BotCfg.Descs[BotLv] + L.T(" · 출발하면 이번 판 변신 DNA를 골라요 (") + (int)Abil.PickTime + L.T("초)</color>"), new GUIStyle(sSmall) { wordWrap = false });
            GUILayout.EndArea();

            if (GUI.Button(new Rect(20, br.x < 170f ? br.y - 52 : VH - 62, 140, 44), L.T("← 홈으로"), sBtn)) { Sfx.Tick(); soloLobby = false; }
        }

        // 방에 들어가기 전: 이름 + 방 만들기 / 코드로 참가 (오른쪽 판)
        void DrawLobbyConnect(Net net)
        {
            float w = Mathf.Min(430f, VW - 40f), h = 470f;
            Rect r = new Rect(VW - w - 24, Mathf.Max(90f, VH / 2 - h / 2), w, h);
            Box(r);
            var field = new GUIStyle(GUI.skin.textField) { font = font, fontSize = 20, padding = new RectOffset(10, 10, 8, 8) };
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 18, r.width - 48, r.height - 32));
            GUILayout.Label(L.T("친구와 온라인"), sTitle);
            GUILayout.Space(6);
            GUILayout.Label(L.T("내 이름"), sSmall);
            nameInput = GUILayout.TextField(nameInput ?? "", 10, field, GUILayout.Width(260), GUILayout.Height(42));
            GUILayout.Space(12);
            GUILayout.Label(L.T("<b>방 만들기</b> · 코드를 친구에게 보내 주세요 (최대 ") + Net.MaxPlayers + L.T("명)"), sLabel);
            if (Btn(net.busy ? L.T("기다리는 중…") : L.T("방 만들기"), !net.busy, true, GUILayout.Width(220), GUILayout.Height(50))) { net.SetName(nameInput); net.Host(); }
            GUILayout.Space(14);
            GUILayout.Label(L.T("<b>코드로 참가</b>"), sLabel);
            GUILayout.BeginHorizontal();
            joinInput = GUILayout.TextField(joinInput ?? "", 12, field, GUILayout.Width(200), GUILayout.Height(46));
            if (Btn(L.T("참가"), !net.busy, true, GUILayout.Width(110), GUILayout.Height(46))) { net.SetName(nameInput); net.Join(joinInput); }
            GUILayout.EndHorizontal();
            if (net.status.Length > 0) GUILayout.Label("<color=" + Hx(CDim) + ">" + net.status + "</color>", sLabel);
            if (net.error.Length > 0) GUILayout.Label("<color=" + Hx(CBad) + ">" + net.error + "</color>", sLabel);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (Btn(L.T("← 홈으로"), !net.busy, false, GUILayout.Width(150))) { netLobby = false; net.error = ""; }
            GUILayout.FlexibleSpace();
            if (Btn(L.T("꾸미기"), true, false, GUILayout.Width(120))) OpenLobbyCos();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            // 대기실 모습 종족 (왼쪽 아래)
            Rect rr = new Rect(20, VH - 74, 300, 56);
            Box(rr);
            GUILayout.BeginArea(new Rect(rr.x + 8, rr.y + 5, rr.width - 16, rr.height - 10));
            GUILayout.BeginHorizontal();
            if (Btn("◀", true, false, GUILayout.Width(40), GUILayout.Height(40))) StepLobbyRace(-1);
            var rd = DB.Race(LobbyRaceId);
            GUILayout.Label("<size=12><color=" + Hx(CDim) + L.T(">대기실 모습</color></size>  <b><color=") + Hx(Color.Lerp(rd.col, Color.white, 0.35f)) + ">" + rd.name + "</color></b>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = false }, GUILayout.Height(40));
            if (Btn("▶", true, false, GUILayout.Width(40), GUILayout.Height(40))) StepLobbyRace(1);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
