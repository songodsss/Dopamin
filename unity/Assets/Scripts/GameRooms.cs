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
    }

    public partial class Game
    {
        public readonly List<Room> rooms = new List<Room>();
        bool snapCam;

        public static float Ground(Miner p, float x, float z) { return p.room != null ? p.room.c.y : U.H(x, z); }

        // 바깥 문 + 내부 방 만들기
        Room MakeRoom(int idx, string name, Vector3 site, Vector3 door, Color floor, Color wall, Color trim)
        {
            var R = new Room { name = name, c = new Vector3(1000f + idx * 90f, 0f, 1000f), hw = 13f, hd = 10f, h = 8f, site = site };
            Vector3 dirOut = new Vector3(door.x - site.x, 0f, door.z - site.z).normalized;
            R.outside = U.OnGround(door.x + dirOut.x * 1.5f, door.z + dirOut.z * 1.5f);
            R.outYaw = Mathf.Atan2(-dirOut.x, -dirOut.z);
            R.inside = R.c + new Vector3(0f, 0f, -R.hd + 4.5f);
            rooms.Add(R);

            var t = NewGroup("Room_" + name);
            t.position = R.c;
            System.Func<Vector3, Vector3, Color, GameObject> Wall = (p, s, col) =>
            {
                var g = Toon.Prim(PrimitiveType.Cube, t, p, s, col, 0.02f);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return g;
            };
            float W = R.hw * 2f, D = R.hd * 2f;
            Wall(new Vector3(0, -0.25f, 0), new Vector3(W + 1, 0.5f, D + 1), floor);
            Wall(new Vector3(0, R.h + 0.25f, 0), new Vector3(W + 1, 0.5f, D + 1), wall * 0.7f);
            Wall(new Vector3(0, R.h / 2, R.hd + 0.25f), new Vector3(W + 1, R.h, 0.5f), wall);
            Wall(new Vector3(-R.hw - 0.25f, R.h / 2, 0), new Vector3(0.5f, R.h, D + 1), wall * 0.92f);
            Wall(new Vector3(R.hw + 0.25f, R.h / 2, 0), new Vector3(0.5f, R.h, D + 1), wall * 0.92f);
            Wall(new Vector3(0, R.h / 2, -R.hd - 0.25f), new Vector3(W + 1, R.h, 0.5f), wall);
            // 벽 아래 띠, 바닥 무늬
            Wall(new Vector3(0, 0.4f, R.hd - 0.05f), new Vector3(W, 0.8f, 0.2f), trim);
            Wall(new Vector3(0, 0.02f, 0), new Vector3(W * 0.6f, 0.04f, D * 0.6f), floor * 1.15f);
            // 천장 조명
            for (int i = -1; i <= 1; i++)
                Toon.Prim(PrimitiveType.Sphere, t, new Vector3(i * 7f, R.h - 0.4f, 0), new Vector3(1.6f, 0.5f, 1.6f), Color.white, 0f, DB.Hex(0xfff0c0));
            // 출구 문
            Wall(new Vector3(0, 2f, -R.hd + 0.05f), new Vector3(3.2f, 4f, 0.2f), DB.Hex(0x2a2040));
            Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 4.15f, -R.hd + 0.1f), new Vector3(3.6f, 0.3f, 0.3f), trim, 0f, trim);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.03f, -R.hd + 1.2f), new Vector3(2.6f, 0.03f, 1.4f), DB.Hex(0x6fd6ff), 0f, DB.Hex(0x2a7a9a));
            var RR = R;
            AddInter(R.c + new Vector3(0, 0, -R.hd + 1.2f), 2.6f, () => "밖으로 나가기", () => ExitRoom(RR));

            // 바깥 입구 표시 (빛나는 발판)
            var mat = Toon.Prim(PrimitiveType.Cylinder, world, door + Vector3.up * 0.06f, new Vector3(3f, 0.04f, 3f), DB.Hex(0xffb84d), 0f, DB.Hex(0x8a5a10));
            mat.transform.position = U.OnGround(door.x, door.z, 0.06f);
            var mt = mat.transform;
            anim.Add(T => { if (mt != null) mt.localScale = new Vector3(3f + Mathf.Sin(T * 3f) * 0.2f, 0.04f, 3f + Mathf.Sin(T * 3f) * 0.2f); });
            AddInter(door, 4.5f, () => name + " 들어가기", () => EnterRoom(RR));
            return R;
        }

        Transform RoomRoot(Room R) { return world.Find("Room_" + R.name); }

        void Station(Room R, Vector3 local, float r, string text, System.Action act)
        {
            AddInter(R.c + local, r, () => text, act);
        }

        void RoomColl(Room R, float x, float z, float rad) { colls.Add(new Vector3(R.c.x + x, R.c.z + z, rad)); }

        void BuildInteriors(Vector3 mineDoor, Vector3 shopDoor, Vector3 labDoor, Vector3 padDoor, Vector3 loungeDoor)
        {
            // 광산: 슬롯 드릴 3대
            {
                var R = MakeRoom(0, "광산", Sites[0], mineDoor, DB.Hex(0x5a3a32), DB.Hex(0x6e4a3e), DB.Hex(0xffb84d));
                var t = RoomRoot(R);
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * 7.5f, z = R.hd - 3f;
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(x, 1.8f, z), new Vector3(3.6f, 3.6f, 2f), DB.Hex(0xe8505b));
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(x, 2.4f, z - 1.05f), new Vector3(2.8f, 1.2f, 0.1f), DB.Hex(0x1a1426), 0f);
                    for (int k = 0; k < 3; k++)
                        Toon.Prim(PrimitiveType.Cube, t, new Vector3(x + (k - 1) * 0.85f, 2.4f, z - 1.12f), new Vector3(0.6f, 0.8f, 0.05f), DB.Ore(DB.SlotSyms[(i * 2 + k) % DB.SlotSyms.Length]).col, 0f, DB.Ore(DB.SlotSyms[(i * 2 + k) % DB.SlotSyms.Length]).col * 0.5f);
                    var drill = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(x, 5f, z), new Vector3(1f, 1.4f, 1f), DB.Hex(0x9aa0b5));
                    var dt_ = drill.transform; int ii = i;
                    anim.Add(T => { if (dt_ != null) dt_.localRotation = Quaternion.Euler(0, T * 200f + ii * 40f, 0); });
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(x + 2.2f, 2f, z - 0.6f), new Vector3(0.4f, 0.4f, 0.4f), DB.Hex(0xffc93c), 0f, DB.Hex(0xaa7a10));
                    RoomColl(R, x, z, 2.1f);
                    Station(R, new Vector3(x, 0, z - 3f), 2.6f, "슬롯 드릴 돌리기", () => OpenPanel(PanelType.Slot));
                }
                // 광석 더미와 바위
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 0.9f;
                    float x = (i % 2 == 0 ? -1 : 1) * (R.hw - 1.5f), z = -R.hd + 4f + (i / 2) * 2.2f;
                    var ore = DB.Ores[i % 6];
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(x, 0.4f, z), Vector3.one * (0.8f + (i % 3) * 0.3f), ore.col, 0.05f, ore.col * 0.25f).transform.localRotation = Quaternion.Euler(a * 30f, a * 50f, 0);
                }
                AddLabel("슬롯 드릴", R.c + new Vector3(0, 6.5f, R.hd - 3f), 40f);
            }
            // 상인 가게
            {
                var R = MakeRoom(1, "상인 가게", Sites[1], shopDoor, DB.Hex(0x7a5236), DB.Hex(0xd8b48a), DB.Hex(0x3fb8a8));
                var t = RoomRoot(R);
                float z = R.hd - 4.5f;
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.75f, z), new Vector3(10f, 1.5f, 1.6f), DB.Hex(0x9b6b4a));
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.55f, z), new Vector3(10.4f, 0.12f, 1.9f), DB.Hex(0x3fb8a8));
                // 상인 NPC
                var npc = new GameObject("MerchantNPC").transform;
                npc.SetParent(t, false); npc.localPosition = new Vector3(0, 0, z + 2f);
                Toon.Prim(PrimitiveType.Sphere, npc, new Vector3(0, 1.6f, 0), new Vector3(2.4f, 2.2f, 2.4f), DB.Hex(0xffd8a0));
                Toon.Prim(PrimitiveType.Sphere, npc, new Vector3(-0.4f, 1.9f, -1.05f), Vector3.one * 0.28f, DB.Hex(0x1a1426), 0f);
                Toon.Prim(PrimitiveType.Sphere, npc, new Vector3(0.4f, 1.9f, -1.05f), Vector3.one * 0.28f, DB.Hex(0x1a1426), 0f);
                Toon.Prim(PrimitiveType.Cylinder, npc, new Vector3(0, 2.95f, 0), new Vector3(2.2f, 0.12f, 2.2f), DB.Hex(0x3a2f70));
                Toon.Prim(PrimitiveType.Cylinder, npc, new Vector3(0, 3.4f, 0), new Vector3(1.3f, 0.45f, 1.3f), DB.Hex(0x3a2f70));
                anim.Add(T => { if (npc != null) npc.localPosition = new Vector3(Mathf.Sin(T * 0.6f) * 2f, Mathf.Abs(Mathf.Sin(T * 3f)) * 0.15f, z + 2f); });
                RoomColl(R, -3f, z, 2f); RoomColl(R, 0f, z, 2f); RoomColl(R, 3f, z, 2f);
                Station(R, new Vector3(0, 0, z - 2.6f), 3.2f, "상인에게 광석 팔기", () => OpenPanel(PanelType.Merchant));
                // 진열장 + 시세판
                for (int s = -1; s <= 1; s += 2)
                {
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(s * (R.hw - 1f), 2.5f, 0), new Vector3(1.4f, 5f, 8f), DB.Hex(0x7a5236));
                    for (int k = 0; k < 6; k++)
                    {
                        var o = DB.Ores[k];
                        Toon.Prim(PrimitiveType.Sphere, t, new Vector3(s * (R.hw - 1.9f), 1.2f + (k % 3) * 1.4f, -2.5f + (k / 3) * 5f), Vector3.one * 0.7f, o.col, 0.04f, o.col * 0.4f);
                    }
                    RoomColl(R, s * (R.hw - 1f), -2f, 1.5f); RoomColl(R, s * (R.hw - 1f), 2f, 1.5f);
                }
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 5.2f, R.hd - 0.2f), new Vector3(9f, 2.6f, 0.15f), DB.Hex(0x10201e), 0f, DB.Hex(0x0a3a30));
                AddLabel("시세판은 상인과 대화하면 보여요", R.c + new Vector3(0, 6.8f, R.hd - 0.5f), 40f);
            }
            // 연구소: 가챠 기계
            {
                var R = MakeRoom(2, "연구소", Sites[2], labDoor, DB.Hex(0xc8cde0), DB.Hex(0xeef0f8), DB.Hex(0xff7eb6));
                var t = RoomRoot(R);
                float z = R.hd - 4f;
                Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1f, z), new Vector3(3.4f, 1f, 3.4f), DB.Hex(0xff7eb6));
                Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 3.6f, z), Vector3.one * 3.6f, new Color(0.75f, 0.95f, 1f), 0.02f, DB.Hex(0x2a5a6a));
                for (int k = 0; k < 9; k++)
                {
                    var ball = Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 3f, z), Vector3.one * 0.7f, DB.Ores[k % 6].col, 0.03f);
                    var bt = ball.transform; float ph = k * 0.7f;
                    anim.Add(T => { if (bt != null) bt.localPosition = new Vector3(Mathf.Sin(T * 1.3f + ph) * 0.9f, 3.1f + Mathf.Abs(Mathf.Sin(T * 2.1f + ph)) * 0.9f, z + Mathf.Cos(T * 1.1f + ph) * 0.9f); });
                }
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.2f, z - 1.7f), new Vector3(0.8f, 0.8f, 0.3f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x8a6a10));
                RoomColl(R, 0, z, 2.2f);
                Station(R, new Vector3(0, 0, z - 3.6f), 2.8f, "연구원·부품 뽑기 (" + ResCfg.Cost + " / " + Cfg.GachaCost + "코인)", () => OpenPanel(PanelType.Gacha));
                for (int s = -1; s <= 1; s += 2)
                {
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(s * 8f, 0.9f, 0), new Vector3(3f, 1.8f, 6f), DB.Hex(0xd0d4e4));
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(s * 8f, 2.3f, -1.5f), new Vector3(0.6f, 0.5f, 0.6f), DB.Hex(0x7dffa8), 0.02f, DB.Hex(0x2a7a4a));
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(s * 8f, 2.3f, 1.2f), new Vector3(0.5f, 0.7f, 0.5f), DB.Hex(0x6fd6ff), 0.02f, DB.Hex(0x2a5a7a));
                    RoomColl(R, s * 8f, -1.8f, 1.8f); RoomColl(R, s * 8f, 1.8f, 1.8f);
                }
            }
            // 발사 관제실
            {
                var R = MakeRoom(3, "발사 관제실", Sites[3], padDoor, DB.Hex(0x4a4e5c), DB.Hex(0x6b6f7d), DB.Hex(0xff5a4a));
                var t = RoomRoot(R);
                float z = R.hd - 3f;
                // 큰 화면 (발사대 모습)
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 4.5f, R.hd - 0.2f), new Vector3(14f, 5f, 0.15f), DB.Hex(0x14112a), 0f, DB.Hex(0x1a1440));
                Toon.Prim(PrimitiveType.Capsule, t, new Vector3(0, 4.5f, R.hd - 0.35f), new Vector3(1f, 1.8f, 0.1f), DB.Hex(0xf4f0ff), 0f, DB.Hex(0x9a9ab0));
                // 콘솔
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.6f, z - 1f), new Vector3(9f, 1.2f, 1.8f), DB.Hex(0x3a3e4a));
                for (int k = 0; k < 7; k++)
                {
                    var b = Toon.Prim(PrimitiveType.Cube, t, new Vector3(-3.6f + k * 1.2f, 1.25f, z - 1.2f), new Vector3(0.5f, 0.12f, 0.5f), k == 3 ? DB.Hex(0xff3a3a) : DB.Hex(0x6fd6ff), 0f, k == 3 ? DB.Hex(0xaa1010) : DB.Hex(0x2a6a8a));
                    if (k == 3) { var bt = b.transform; anim.Add(T => { if (bt != null) bt.localScale = new Vector3(0.6f, 0.12f + (Mathf.Repeat(T, 1f) < 0.5f ? 0.1f : 0f), 0.6f); }); }
                }
                RoomColl(R, -3f, z - 1f, 1.6f); RoomColl(R, 0f, z - 1f, 1.6f); RoomColl(R, 3f, z - 1f, 1.6f);
                Station(R, new Vector3(0, 0, z - 3.2f), 3f, "미사일 발사 (" + Cfg.MissileCost + "코인)", () => OpenPanel(PanelType.Launch));
                for (int s = -1; s <= 1; s += 2)
                {
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(s * (R.hw - 1.2f), 1.5f, 1f), new Vector3(1.6f, 3f, 5f), DB.Hex(0x3a3e4a));
                    RoomColl(R, s * (R.hw - 1.2f), 1f, 2f);
                }
            }
            // 베팅 라운지
            {
                var R = MakeRoom(4, "베팅 라운지", Sites[4], loungeDoor, DB.Hex(0x2a1f50), DB.Hex(0x3a2f70), DB.Hex(0xffc93c));
                var t = RoomRoot(R);
                // 룰렛 테이블
                Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(-6f, 0.6f, 2f), new Vector3(4.4f, 0.6f, 4.4f), DB.Hex(0x1f6a3a));
                var wheel = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(-6f, 1.25f, 2f), new Vector3(2.4f, 0.08f, 2.4f), DB.Hex(0xe8505b), 0.02f);
                Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(-6f, 1.3f, 2f), new Vector3(1.2f, 0.08f, 1.2f), DB.Hex(0xffc93c), 0.02f);
                var wt = wheel.transform; anim.Add(T => { if (wt != null) wt.localRotation = Quaternion.Euler(0, T * 60f, 0); });
                RoomColl(R, -6f, 2f, 2.4f);
                Station(R, new Vector3(-6f, 0, -1.2f), 2.6f, "룰렛", () => { OpenPanel(PanelType.Lounge); loungeTab = 0; });
                // 주사위 테이블
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(6f, 0.6f, 2f), new Vector3(4.4f, 1.2f, 3f), DB.Hex(0x1f6a3a));
                var d1 = Toon.Prim(PrimitiveType.Cube, t, new Vector3(5.4f, 1.55f, 2f), Vector3.one * 0.6f, Color.white, 0.03f);
                var d2 = Toon.Prim(PrimitiveType.Cube, t, new Vector3(6.6f, 1.55f, 2.2f), Vector3.one * 0.6f, Color.white, 0.03f);
                var d1t = d1.transform; var d2t = d2.transform;
                anim.Add(T => { if (d1t != null) { d1t.localRotation = Quaternion.Euler(T * 40f, T * 25f, 0); d2t.localRotation = Quaternion.Euler(0, T * 35f, T * 50f); } });
                RoomColl(R, 6f, 2f, 2.3f);
                Station(R, new Vector3(6f, 0, -0.5f), 2.6f, "주사위", () => { OpenPanel(PanelType.Lounge); loungeTab = 1; });
                // 라운드 우승 베팅판
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 4f, R.hd - 0.2f), new Vector3(8f, 3.4f, 0.15f), DB.Hex(0x14112a), 0f, DB.Hex(0x3a2a10));
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 5.85f, R.hd - 0.25f), new Vector3(8.4f, 0.3f, 0.2f), DB.Hex(0xffc93c), 0f, DB.Hex(0xaa7a10));
                Station(R, new Vector3(0, 0, R.hd - 2f), 2.8f, "우승자 베팅", () => { OpenPanel(PanelType.Lounge); loungeTab = 2; });
                AddLabel("룰렛", R.c + new Vector3(-6f, 3.2f, 2f), 40f);
                AddLabel("주사위", R.c + new Vector3(6f, 3.2f, 2f), 40f);
                AddLabel("우승자 베팅", R.c + new Vector3(0, 6.6f, R.hd - 0.5f), 40f);
            }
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
