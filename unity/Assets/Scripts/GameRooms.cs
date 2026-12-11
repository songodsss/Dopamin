using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 건물 내부: 맵 멀리(x=1000~) 떨어진 곳에 방을 만들어 두고 문으로 순간이동
    public class Room
    {
        public string name;
        public Vector3 c;        // 바닥 중심
        public float hw, hd, h;  // 반폭, 반깊이, 천장 높이
        public Vector3 inside;   // 들어왔을 때 서는 곳
        public Vector3 outside;  // 나갔을 때 서는 곳
        public float outYaw;     // 나갔을 때 카메라 방향
        public Vector3 site;     // 지도에 표시할 건물 위치
        public Vector3 door;     // 바깥 문 발판 (봇이 걸어가는 곳)
        public readonly List<Vector3> stations = new List<Vector3>(); // 안쪽 기계 앞 (봇이 서는 곳)
        public Vector3 ExitPad { get { return c + new Vector3(0f, 0f, -hd + 1.2f); } }
        // 최적화: 카메라가 이 방 안에 있을 때만 방 물건을 켜고 움직임 (RoomCulling)
        public Transform root;
        public readonly List<System.Action<float>> anim = new List<System.Action<float>>();
        public bool shown = true;
    }

    public partial class Game
    {
        public readonly List<Room> rooms = new List<Room>();
        bool snapCam;

        public static float Ground(Miner p, float x, float z) { return p.room != null ? p.room.c.y : U.H(x, z); }

        // 바깥 문 + 내부 방 만들기 (꾸밈은 RoomDecor.cs)
        RoomDecor.Ctx MakeRoom(int idx, string name, Vector3 site, Vector3 door, RoomDecor.Style style, Color trim, out Room room)
        {
            var R = new Room { name = name, c = new Vector3(1000f + idx * 90f, 0f, 1000f), hw = 13f, hd = 10f, h = 8f, site = site, door = door };
            Vector3 dirOut = new Vector3(door.x - site.x, 0f, door.z - site.z).normalized;
            R.outside = U.OnGround(door.x + dirOut.x * 1.5f, door.z + dirOut.z * 1.5f);
            R.outYaw = Mathf.Atan2(-dirOut.x, -dirOut.z);
            R.inside = R.c + new Vector3(0f, 0f, -R.hd + 4.5f);
            rooms.Add(R);
            room = R;

            var t = NewGroup("Room_" + name);
            t.position = R.c;
            R.root = t;
            var ctx = new RoomDecor.Ctx { t = t, hw = R.hw, hd = R.hd, h = R.h, anim = R.anim, trim = trim }; // 방 안 움직임은 방에 있을 때만 돎
            ctx.missile = (id, g) => CosBuild.Missile(id, g);
            RoomDecor.Shell(ctx, style);
            // 출구 문
            var door0 = Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 2f, -R.hd + 0.05f), new Vector3(3.2f, 4f, 0.2f), DB.Hex(0x2a2040), 0.02f);
            door0.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 4.15f, -R.hd + 0.1f), new Vector3(3.6f, 0.3f, 0.3f), trim, 0f, trim);
            for (int s = -1; s <= 1; s += 2) Toon.Prim(PrimitiveType.Cube, t, new Vector3(s * 1.75f, 2f, -R.hd + 0.1f), new Vector3(0.3f, 4.3f, 0.3f), trim * 0.8f, 0f, trim * 0.5f);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.08f, -R.hd + 1.2f), new Vector3(2.6f, 0.03f, 1.4f), DB.Hex(0x6fd6ff), 0f, DB.Hex(0x2a7a9a));
            var RR = R;
            AddInter(R.c + new Vector3(0, 0, -R.hd + 1.2f), 2.6f, () => L.T("밖으로 나가기"), () => ExitRoom(RR));

            // 바깥 입구 표시 (빛나는 발판)
            var mat = Toon.Prim(PrimitiveType.Cylinder, world, door + Vector3.up * 0.06f, new Vector3(3f, 0.04f, 3f), DB.Hex(0xffb84d), 0f, DB.Hex(0x8a5a10));
            mat.transform.position = U.OnGround(door.x, door.z, 0.06f);
            var mt = mat.transform;
            anim.Add(T => { if (mt != null) mt.localScale = new Vector3(3f + Mathf.Sin(T * 3f) * 0.2f, 0.04f, 3f + Mathf.Sin(T * 3f) * 0.2f); });
            AddInter(door, 4.5f, () => name + L.T(" 들어가기"), () => EnterRoom(RR));
            return ctx;
        }

        // 꾸밈이 만든 충돌/글자표를 방에 붙임
        void FinishRoom(Room R, RoomDecor.Ctx ctx)
        {
            foreach (var c in ctx.colls) if (c.z > 0.05f) RoomColl(R, c.x, c.y, c.z);
            foreach (var l in ctx.labels) AddLabel(l.Key, R.c + l.Value, 40f);
        }

        void Station(Room R, Vector3 local, float r, string text, System.Action act)
        {
            R.stations.Add(R.c + local);
            AddInter(R.c + local, r, () => text, act);
        }

        // 최적화: 건물 내부 5곳은 맵 멀리 있지만 서로는 90m 간격이라, 한 방에 들어가면 나머지 4곳(등불 포함)까지 그렸음.
        // 카메라가 있는 방만 켜고, 그 방 움직임(등불 깜빡임, 기계 돌기)만 돌림
        void RoomCulling(float t)
        {
            Vector3 cp = cam != null ? cam.transform.position : Vector3.zero;
            Room tr = null;
            if (me != null && started) { var ct = CamTarget(); if (ct != null) tr = ct.room; }
            foreach (var R in rooms)
            {
                bool near = Mathf.Abs(cp.x - R.c.x) < R.hw + 6f && Mathf.Abs(cp.z - R.c.z) < R.hd + 6f && cp.y < R.c.y + R.h + 12f;
                bool on = near || R == tr || (me != null && R == me.room);
                if (on != R.shown && R.root != null) { R.shown = on; R.root.gameObject.SetActive(on); }
                if (on) foreach (var a in R.anim) a(t);
            }
        }

        void RoomColl(Room R, float x, float z, float rad) { colls.Add(new Vector3(R.c.x + x, R.c.z + z, rad)); }

        void BuildInteriors(Vector3 mineDoor, Vector3 shopDoor, Vector3 labDoor, Vector3 padDoor, Vector3 loungeDoor)
        {
            Room R;
            // 광산: 슬롯 드릴 3대 (안쪽 벽 앞)
            var c0 = MakeRoom(0, L.T("광산"), Sites[0], mineDoor, RoomDecor.Style.Mine, DB.Hex(0xffb84d), out R);
            RoomDecor.Mine(c0); FinishRoom(R, c0);
            for (int i = 0; i < 3; i++) Station(R, new Vector3((i - 1) * 7.5f, 0, R.hd - 3.4f - 3.2f), 2.6f, L.T("슬롯 드릴 돌리기"), () => OpenPanel(PanelType.Slot));
            // 상인 가게: 계산대 앞
            var c1 = MakeRoom(1, L.T("상인 가게"), Sites[1], shopDoor, RoomDecor.Style.Shop, DB.Hex(0x3fb8a8), out R);
            RoomDecor.Shop(c1); FinishRoom(R, c1);
            Station(R, new Vector3(0, 0, 4.2f - 2.4f), 3.2f, L.T("상인에게 광석 팔기 · 물건 사기"), () => OpenPanel(PanelType.Merchant));
            // 연구소: 뽑기 기계 앞
            var c2 = MakeRoom(2, L.T("연구소"), Sites[2], labDoor, RoomDecor.Style.Lab, DB.Hex(0x6ff0ff), out R);
            RoomDecor.Lab(c2); FinishRoom(R, c2);
            Station(R, new Vector3(0, 0, 4f - 3.4f), 2.8f, L.T("연구원 뽑기 · 운빨 강화"), () => OpenPanel(PanelType.Gacha));
            // 발사 관제실: 원형 콘솔 앞
            var c3 = MakeRoom(3, L.T("발사 관제실"), Sites[3], padDoor, RoomDecor.Style.Launch, DB.Hex(0xff5a4a), out R);
            RoomDecor.Launch(c3); FinishRoom(R, c3);
            Station(R, new Vector3(0, 0, 2.6f - 3.9f), 3f, L.T("미사일 발사 (상인에게서 산 미사일)"), () => OpenPanel(PanelType.Launch));
            // 베팅 라운지
            var c4 = MakeRoom(4, L.T("베팅 라운지"), Sites[4], loungeDoor, RoomDecor.Style.Lounge, DB.Hex(0xffc93c), out R);
            RoomDecor.Lounge(c4); FinishRoom(R, c4);
            Station(R, new Vector3(-1.5f, 0, -0.6f - 3f), 2.6f, L.T("룰렛"), () => { OpenPanel(PanelType.Lounge); loungeTab = 0; });
            Station(R, new Vector3(7.8f, 0, 1.4f - 2.6f), 2.6f, L.T("주사위"), () => { OpenPanel(PanelType.Lounge); loungeTab = 1; });
            Station(R, new Vector3(4f, 0, R.hd - 2.2f), 2.8f, L.T("우승자 베팅"), () => { OpenPanel(PanelType.Lounge); loungeTab = 2; });
        }

        public void EnterRoom(Room R)
        {
            if (me.stun > 0f) return;
            me.room = R;
            me.pos = R.inside; me.vy = 0f; me.onGround = true; me.yaw = 0f;
            camYaw = Mathf.PI; camPitch = Mathf.Max(camPitch, 0.42f);
            snapCam = true;
            fadeText = R.name; fadeT = 0.6f;
            Sfx.Tick();
        }

        public void ExitRoom(Room R)
        {
            me.room = null;
            me.pos = R.outside; me.vy = 0f; me.onGround = true;
            camYaw = R.outYaw; me.yaw = Mathf.Atan2(-Mathf.Sin(camYaw), -Mathf.Cos(camYaw)) * Mathf.Rad2Deg;
            snapCam = true;
            fadeText = ""; fadeT = 0.4f;
            Sfx.Tick();
        }

        // 방 안에서 벽 밖으로 못 나가게
        static void ClampRoom(Room R, ref Vector3 p, float m)
        {
            p.x = Mathf.Clamp(p.x, R.c.x - R.hw + m, R.c.x + R.hw - m);
            p.z = Mathf.Clamp(p.z, R.c.z - R.hd + m, R.c.z + R.hd - m);
        }

        // ---------- 홈 화면: 광장에 12종족이 모여 있음 ----------
        readonly List<CharVisual> homeChars = new List<CharVisual>();
        Transform homeGroup;

        void BuildHomeShowcase()
        {
            homeGroup = NewGroup("HomeShowcase");
            int n = DB.Races.Length;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var tr = new GameObject("home_" + DB.Races[i].id).transform;
                tr.SetParent(homeGroup, false);
                float x = Mathf.Cos(a) * 8.5f, z = Mathf.Sin(a) * 8.5f;
                tr.position = U.OnGround(x, z);
                tr.rotation = Quaternion.Euler(0, Mathf.Atan2(x, z) * Mathf.Rad2Deg, 0);
                homeChars.Add(new CharVisual(DB.Races[i], tr));
            }
        }

        void ClearHomeShowcase()
        {
            if (homeGroup != null) Destroy(homeGroup.gameObject);
            homeChars.Clear();
        }
    }
}
