using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 탈것 뽑기 ----------
    // 맵이 넓고 산소가 계속 닳으니 빨리 다니는 수단. 연구소 "탈것 뽑기" 탭에서 뽑음.
    // 등급 일반/희귀/전설 (연구원과 같은 확률), 중복이면 등급 업 또는 Lv+1. 판 끝나면 초기화.
    // 뽑은 탈것은 단축칸(1~9)에 들어감. 손에 들고 F = 설치(멀면 불러오기), 가까이서 E/F = 타기, 타는 중 F = 내리기
    public static class VehCfg
    {
        public const int Cost = 350;
    }

    public class VehDef
    {
        public string id, name, desc; public float weight;
        public VehDef(string id, string name, float weight, string desc) { this.id = id; this.name = name; this.weight = weight; this.desc = desc; }
    }

    public class Vehicle
    {
        public VehDef def;
        public int grade, lv = 1;
        public Transform model;
        public bool placed;
        public Inter inter;
        public float bat = 1f; // 배터리 (0~1). 타고 움직이면 닳고, 내 기지 근처에서 충전
    }

    public partial class Miner
    {
        public readonly Dictionary<string, Vehicle> veh = new Dictionary<string, Vehicle>();
        public string rideId;        // 지금 고른 탈것
        public bool riding;
        public float jetFuel = 1f, beaconCd;
        public Vector3 lastOut;

        public Vehicle V(string id) { Vehicle v; return veh.TryGetValue(id, out v) ? v : null; }
        public Vehicle Ride { get { return riding && rideId != null ? V(rideId) : null; } }

        public static float SpeedOf(string id, int g, int lv)
        {
            float[] b;
            switch (id)
            {
                case "hover": b = new[] { 1.35f, 1.45f, 1.6f }; break;
                case "rover": b = new[] { 1.5f, 1.65f, 1.85f }; break;
                case "jet": b = new[] { 1.2f, 1.3f, 1.45f }; break;
                default: return 1f;
            }
            return b[g] + 0.03f * (lv - 1);
        }
        public static float RoverO2(int g, int lv) { return Mathf.Min(0.6f, new[] { 0.2f, 0.3f, 0.4f }[g] + 0.04f * (lv - 1)); } // 로버 안에서는 산소 덜 닳음
        public static float JetTime(int g, int lv) { return new[] { 1.2f, 1.8f, 2.6f }[g] + 0.2f * (lv - 1); }               // 제트팩 연료(초)
        public static float BeaconCd(int g, int lv) { return Mathf.Max(20f, new[] { 90f, 60f, 40f }[g] - 5f * (lv - 1)); }     // 귀환 비콘 대기(초)

        // 배터리로 갈 수 있는 거리(m). 보통 속도로 탈 때 기준, 달리면(빠르게) 2배로 닳음. 운빨 강화 "탈것 배터리"로 늘어남
        public static float RangeOf(string id, int g, int lv)
        {
            float b = id == "rover" ? 520f : id == "jet" ? 320f : 420f;
            return b * (1f + 0.15f * g) * (1f + 0.05f * (lv - 1));
        }
        public float VehRange(Vehicle v) { return RangeOf(v.def.id, v.grade, v.lv) * EnhCfg.VehRange(E("veh")); }

        public float RideSpeed { get { var v = Ride; return v == null || room != null ? 1f : SpeedOf(v.def.id, v.grade, v.lv); } }
        public float RideO2Cut { get { var v = Ride; return v != null && v.def.id == "rover" ? RoverO2(v.grade, v.lv) : 0f; } }
    }

    public partial class Game
    {
        public static readonly VehDef[] VehDefs =
        {
            new VehDef("hover", "호버보드", 34, "빠르고 점프도 됨. 무난한 기본기"),
            new VehDef("rover", "로버", 24, "제일 빠르고 안에서는 산소가 덜 닳음. 대신 점프 못 함"),
            new VehDef("jet", "제트팩", 24, "점프 키 꾹 누르면 날아오름. 언덕·지름길"),
            new VehDef("beacon", "귀환 비콘", 18, "들고 사용하면 어디서든 내 기지로 순간이동 (대기시간 있음)"),
        };
        public const float VehRunDrain = 2f;   // 달리면서(빠르게) 타면 배터리가 2배로 닳음
        public const float VehChargeTime = 8f; // 내 기지 근처에서 0 → 가득까지 (초)
        public const float VehChargeR = 14f;

        // MovePlayer 에서 부름: 탈것 타고 움직인 거리만큼 배터리 닳음. 다 닳으면 내림
        void VehDrain(Miner p, float moved, bool run)
        {
            var v = p.Ride;
            if (v == null || v.def.id == "beacon" || p.remote || moved <= 0f) return;
            v.bat = Mathf.Max(0f, v.bat - moved * (run ? VehRunDrain : 1f) / p.VehRange(v));
            if (v.bat <= 0f)
            {
                Dismount(p);
                if (p == me) { Snd.Tone(300f, 0.25f, 1, 0.5f, -200f); Toast(v.def.name + " 배터리 방전! 내 기지 근처에 가면 충전돼요", 1); }
            }
        }

        public static string VehEffect(string id, int g, int lv)
        {
            switch (id)
            {
                case "hover": return "속도 ×" + Miner.SpeedOf(id, g, lv).ToString("0.00") + " · 배터리 " + Mathf.RoundToInt(Miner.RangeOf(id, g, lv)) + "m";
                case "rover": return "속도 ×" + Miner.SpeedOf(id, g, lv).ToString("0.00") + " · 배터리 " + Mathf.RoundToInt(Miner.RangeOf(id, g, lv)) + "m · 산소 " + Mathf.RoundToInt(Miner.RoverO2(g, lv) * 100) + "% 덜 닳음";
                case "jet": return "속도 ×" + Miner.SpeedOf(id, g, lv).ToString("0.00") + " · 배터리 " + Mathf.RoundToInt(Miner.RangeOf(id, g, lv)) + "m · 비행 " + Miner.JetTime(g, lv).ToString("0.0") + "초";
                case "beacon": return "귀환 대기 " + Mathf.RoundToInt(Miner.BeaconCd(g, lv)) + "초";
            }
            return "";
        }

        public class VehPull { public VehDef def; public int grade; public string kind; public Vehicle v; }

        public VehPull PullVehicle(Miner p)
        {
            var tw = new Dictionary<string, float>();
            foreach (var d in VehDefs) tw[d.id] = d.weight;
            string id = U.WPick(tw);
            VehDef def = null; foreach (var d in VehDefs) if (d.id == id) def = d;
            var gw = p.Is("star") ? ResCfg.GradeWStar : ResCfg.GradeW;
            int g = U.WPick(new Dictionary<string, float> { { "0", gw[0] }, { "1", gw[1] }, { "2", gw[2] } })[0] - '0';
            var r = new VehPull { def = def, grade = g };
            var have = p.V(id);
            if (have == null)
            {
                have = new Vehicle { def = def, grade = g };
                p.veh[id] = have;
                r.kind = "new";
                if (id != "beacon") have.model = BuildVehicleModel(p, have);
                if (p.isBot) { if (id != "beacon" && p.rideId == null) p.rideId = id; }
                else AddHotbar(p, "veh:" + id);
            }
            else if (g > have.grade) { have.grade = g; r.kind = "gradeup"; }
            else if (have.lv < ResCfg.MaxLv) { have.lv++; r.kind = "lvup"; }
            else { p.coins += ResCfg.MaxedRefund; r.kind = "refund"; }
            r.v = have;
            if (p.isBot && g == 2 && me != null) Toast(p.name + "이(가) 전설 " + def.name + "을(를) 뽑았어요!", 2);
            return r;
        }

        Transform BuildVehicleModel(Miner p, Vehicle v)
        {
            var t = new GameObject("veh_" + v.def.id).transform;
            t.SetParent(p.tr, false);
            BuildVehicleShape(v.def.id, p.race.col, t);
            t.gameObject.SetActive(false);
            return t;
        }

        // 탈것 모양 (가방·단축칸 그림도 이걸로 찍음: ItemIcons.cs)
        static void BuildVehicleShape(string id, Color pc, Transform t)
        {
            switch (id)
            {
                case "hover":
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.12f, 0), new Vector3(1.9f, 0.08f, 2.6f), DB.Hex(0xf4f0ff), 0.03f);
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.17f, 0), new Vector3(1.5f, 0.03f, 2.1f), pc, 0f);
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.03f, 0), new Vector3(1.3f, 0.03f, 1.8f), DB.Hex(0x6fd6ff), 0f, DB.Hex(0x3ab0ff));
                    break;
                case "rover":
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.6f, 0), new Vector3(2.2f, 0.5f, 2.8f), pc, 0.03f);
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.95f, 1.1f), new Vector3(1.8f, 0.3f, 0.4f), DB.Hex(0xf4f0ff), 0.02f);
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0.7f, 0.8f, 1.42f), Vector3.one * 0.3f, DB.Hex(0xffe066), 0f, DB.Hex(0xffc040));
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(-0.7f, 0.8f, 1.42f), Vector3.one * 0.3f, DB.Hex(0xffe066), 0f, DB.Hex(0xffc040));
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            var w = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(sx * 1.2f, 0.4f, sz * 0.95f), new Vector3(0.8f, 0.15f, 0.8f), DB.Hex(0x2a2430), 0.02f);
                            w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                            w.name = "wheel";
                        }
                    // 산소통
                    Toon.Prim(PrimitiveType.Capsule, t, new Vector3(0, 1.0f, -1.2f), new Vector3(0.45f, 0.5f, 0.45f), DB.Hex(0x6fd6ff), 0.02f);
                    break;
                case "jet":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Toon.Prim(PrimitiveType.Capsule, t, new Vector3(s * 0.32f, 1.1f, -0.8f), new Vector3(0.38f, 0.45f, 0.38f), DB.Hex(0xa4adbb), 0.02f);
                        Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(s * 0.32f, 0.6f, -0.8f), new Vector3(0.28f, 0.1f, 0.28f), DB.Hex(0x4a4e5c), 0.02f);
                    }
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.2f, -0.72f), new Vector3(0.4f, 0.5f, 0.15f), pc, 0.02f);
                    break;
            }
        }

        // 몸이 올라탈 높이 (모델 위에 서 있게)
        static float RideLift(string id) { return id == "hover" ? 0.25f : id == "rover" ? 0.85f : 0f; }

        void UpdateVehicles(float dt)
        {
            foreach (var p in players)
            {
                if (p.dead) { if (p.riding) Dismount(p); continue; }
                p.beaconCd = Mathf.Max(0f, p.beaconCd - dt);
                if (p.room == null && U.DistXZ(p.pos, p.site.pos) < VehChargeR)
                    foreach (var kv in p.veh) kv.Value.bat = Mathf.Min(1f, kv.Value.bat + dt / VehChargeTime); // 기지에서 충전
                if (p.room == null) p.lastOut = p.pos;
                else if (p.riding) Dismount(p); // 건물 안은 걸어서. 탈것은 문 앞에 세워 둠
                if (p.isBot)
                {
                    // 봇: 밖이면 늘 탐 (설치 과정 생략)
                    if (!p.riding && p.room == null && p.rideId != null && p.stun <= 0f && p.V(p.rideId) != null && p.V(p.rideId).bat > 0.3f) Mount(p, p.rideId); // 방전되면 기지에서 충전될 때까지 걸음
                    if (p.V("beacon") != null && p.beaconCd <= 0f && p.ai != null && p.ai.s == "home" && U.DistXZ(p.pos, p.site.pos) > 60f) UseBeacon(p);
                }
                var v = p.Ride;
                if (v == null) { p.jetFuel = Mathf.Min(1f, p.jetFuel + dt / 1.5f); continue; }
                if (v.model != null)
                {
                    if (v.def.id == "hover")
                    {
                        v.model.localPosition = new Vector3(0, 0.15f + Mathf.Sin(T * 4f) * 0.06f, 0);
                        if (p.moving > 0.2f && U.Chance(dt * 12f)) fx.Puff(p.pos + Vector3.up * 0.1f, DB.Hex(0x6fd6ff), 0.25f, 0.4f, Vector3.up, 1f);
                    }
                    else if (v.def.id == "rover")
                    {
                        foreach (Transform w in v.model) if (w.name == "wheel") w.localRotation = Quaternion.Euler(T * 600f * p.moving, 0, 90);
                        if (p.moving > 0.3f && p.onGround && U.Chance(dt * 10f)) fx.Puff(p.pos + Vector3.up * 0.2f - p.tr.forward * 1.5f, DB.Hex(0xb07a6a), 0.5f, 0.7f, Vector3.up * 1.5f, 1.5f);
                    }
                }
                if (v.def.id == "jet" && p.vy > 0f && !p.onGround) VehDrain(p, 9f * dt, false); // 날아오를 때도 닳음
                if (v.def.id == "jet" && p.onGround) p.jetFuel = Mathf.Min(1f, p.jetFuel + dt / 1.5f);
            }
            // 세워 둔 탈것: 살짝 떠 있는 연출 + E 상호작용 위치 갱신
            if (me != null)
                foreach (var kv in me.veh)
                {
                    var v = kv.Value;
                    if (v.inter == null) continue;
                    if (v.placed && v.model != null)
                    {
                        v.inter.p = v.model.position; v.inter.r = 3.2f;
                        if (kv.Key == "hover") v.model.position = new Vector3(v.model.position.x, U.H(v.model.position.x, v.model.position.z) + 0.15f + Mathf.Sin(T * 3f) * 0.08f, v.model.position.z);
                    }
                    else v.inter.r = 0f;
                }
        }

        // 손에 든 탈것으로 F: 설치 / 멀리 있으면 불러오기 / 가까우면 타기. 제트팩은 바로 착용/해제
        void UseVehicleItem(string id)
        {
            var v = me.V(id);
            if (v == null) return;
            if (id == "beacon")
            {
                if (me.beaconCd > 0f) Toast("귀환 비콘 충전 중… " + Mathf.CeilToInt(me.beaconCd) + "초", 1); else UseBeacon(me);
                return;
            }
            if (me.room != null) { Toast("건물 밖에서 써요", 1); return; }
            if (me.riding) { bool same = me.rideId == id; Dismount(me); if (same) return; }
            if (id == "jet") { Mount(me, id); Toast("제트팩 착용! " + Keys.Name("jump") + " 꾹 = 비행 · " + Keys.Name("use") + " 벗기", 2); return; }
            Vector3 front = me.pos + Quaternion.Euler(0, me.yaw, 0) * Vector3.forward * 2.6f;
            if (!v.placed || v.model == null || U.DistXZ(v.model.position, me.pos) > 8f)
            {
                PlaceVehicle(me, v, front);
                Snd.Tone(660f, 0.1f, 3, 0.6f, 200f);
                for (int i = 0; i < 10; i++) fx.Puff(front + Vector3.up * 0.5f, VehCol[id], 0.3f, 0.5f, new Vector3(U.R(-2, 2), U.R(1, 3), U.R(-2, 2)), 1f);
                Toast(v.def.name + " 설치! 가까이 가서 " + Keys.Name("interact") + " 또는 " + Keys.Name("use") + "로 타요", 2);
            }
            else Mount(me, id);
        }

        void PlaceVehicle(Miner p, Vehicle v, Vector3 at)
        {
            if (v.model == null) return;
            v.model.SetParent(world, true);
            v.model.position = U.OnGround(at.x, at.z, v.def.id == "hover" ? 0.15f : 0f);
            v.model.rotation = Quaternion.Euler(0, p.yaw, 0);
            v.model.gameObject.SetActive(true);
            v.placed = true;
            if (p == me && v.inter == null)
            {
                var vv = v;
                v.inter = new Inter { p = at, r = 3.2f, text = () => vv.def.name + " 타기", act = () => Mount(me, vv.def.id) };
                inters.Add(v.inter);
            }
        }

        void Mount(Miner p, string id)
        {
            var v = p.V(id);
            if (v == null || id == "beacon" || p.room != null) return;
            if (v.bat <= 0.02f && !p.remote) { if (p == me) Toast(v.def.name + " 배터리가 없어요. 내 기지 근처에서 충전돼요", 1); return; }
            if (p.riding) Dismount(p);
            p.rideId = id; p.riding = true; v.placed = false;
            if (v.model != null)
            {
                v.model.SetParent(p.tr, false);
                v.model.localPosition = Vector3.zero; v.model.localRotation = Quaternion.identity;
                v.model.gameObject.SetActive(true);
            }
            if (p.vis != null && p.vis.root != null) p.vis.root.localPosition = new Vector3(0, RideLift(id), 0);
            if (p == me) { Snd.Tone(880f, 0.08f, 0, 0.5f, 300f); Toast(v.def.name + " 탑승! (" + Keys.Name("use") + " 내리기)"); }
        }

        void Dismount(Miner p)
        {
            var v = p.Ride;
            p.riding = false;
            if (p.vis != null && p.vis.root != null) p.vis.root.localPosition = Vector3.zero;
            if (v == null || v.model == null) return;
            if (v.def.id == "jet" || p.isBot) { v.model.gameObject.SetActive(false); return; } // 제트팩은 벗어서 가방으로
            // 그 자리에 세워 두고 사람은 옆으로 내림
            Vector3 at = p.room == null ? p.pos : p.lastOut;
            PlaceVehicle(p, v, at);
            if (p.room == null)
            {
                p.pos += Quaternion.Euler(0, p.yaw, 0) * Vector3.right * 2.2f;
                PushOut(ref p.pos, 0.7f, null);
                p.pos.y = U.H(p.pos.x, p.pos.z);
            }
            if (p == me) Snd.Tone(520f, 0.08f, 0, 0.5f, -200f);
        }

        void UseBeacon(Miner p)
        {
            var b = p.V("beacon");
            if (b == null || p.room != null) { if (p == me && p.room != null) Toast("건물 밖에서 써요", 1); return; }
            if (p.riding) Dismount(p);
            p.beaconCd = Miner.BeaconCd(b.grade, b.lv);
            Vector3 from = p.pos;
            for (int i = 0; i < 20; i++) fx.Puff(from + Vector3.up, DB.Hex(0xb9a6ff), U.R(0.3f, 0.6f), 0.7f, new Vector3(U.R(-2, 2), U.R(3, 9), U.R(-2, 2)), 1f);
            p.pos = HomeSpot(p, 7f);
            p.vy = 0f; p.onGround = true;
            for (int i = 0; i < 20; i++) fx.Puff(p.pos + Vector3.up, DB.Hex(0xb9a6ff), U.R(0.3f, 0.6f), 0.7f, new Vector3(U.R(-3, 3), U.R(1, 5), U.R(-3, 3)), 1f);
            Shockwave(p.pos + Vector3.up * 0.2f, DB.Hex(0xb9a6ff), 4f, 0.5f);
            if (p == me) { snapCam = true; Flash(DB.Hex(0xb9a6ff), 0.5f); Snd.Zap(0.6f); Toast("귀환 비콘! 기지로 순간이동", 2); }
        }

        // MovePlayer 에서 부름: 제트팩 비행
        void JetThrust(Miner p, bool jumpHeld, float dt)
        {
            var v = p.Ride;
            if (v == null || v.def.id != "jet" || !jumpHeld || p.jetFuel <= 0f) return;
            p.jetFuel = Mathf.Max(0f, p.jetFuel - dt / Miner.JetTime(v.grade, v.lv));
            p.vy = Mathf.Max(p.vy, 0f) + 60f * dt;
            p.vy = Mathf.Min(p.vy, 9f);
            p.onGround = false;
            if (U.Chance(dt * 30f)) for (int s = -1; s <= 1; s += 2)
                    fx.Puff(p.tr.TransformPoint(new Vector3(s * 0.32f, 0.5f, -0.8f)), U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xff6a1a) }), 0.3f, 0.35f, Vector3.down * 6f, 0.5f);
        }

        // =====================================================================
        // 연구소 UI: 탈것 뽑기 탭
        // =====================================================================
        bool vehSpin; float vehT, vehRevealT = -1f; VehPull vehLast;

        void DoVehiclePull()
        {
            if (vehSpin || me.coins < VehCfg.Cost) return;
            me.coins -= VehCfg.Cost;
            vehSpin = true; vehT = 0f; vehRevealT = -1f;
            vehLast = PullVehicle(me);
        }

        void UpdateVehiclePanel(float dt)
        {
            if (vehRevealT >= 0f) vehRevealT += dt;
            if (!vehSpin) return;
            vehT += dt;
            float iv = Mathf.Lerp(0.16f, 0.04f, vehT / ResSpinDur);
            if (Mathf.Repeat(vehT, iv) < dt) Snd.Tone(500f + vehT * 500f, 0.03f, 1, 0.25f);
            if (vehT >= ResSpinDur)
            {
                vehSpin = false; vehRevealT = 0f;
                Snd.Reveal(vehLast.grade);
                if (vehLast.grade == 2) { Flash(ResCfg.GradeCol[2], 0.9f); shake = Mathf.Max(shake, 0.5f); CoinRain(40, ResCfg.GradeCol[2]); }
                else if (vehLast.grade == 1) Flash(ResCfg.GradeCol[1], 0.45f);
                if (vehLast.kind == "new") Toast(vehLast.def.name + " → 단축칸에 넣었어요. 숫자키로 들고 " + Keys.Name("use"), 2);
            }
        }

        static readonly Dictionary<string, Color> VehCol = new Dictionary<string, Color>
        {
            { "hover", DB.Hex(0x6fd6ff) }, { "rover", DB.Hex(0xffb347) }, { "jet", DB.Hex(0xa4adbb) }, { "beacon", DB.Hex(0xb9a6ff) },
        };
        static readonly Dictionary<string, string> VehIcon = new Dictionary<string, string>
        {
            { "hover", "~" }, { "rover", "車" }, { "jet", "▲" }, { "beacon", "◎" },
        };

        void DrawVehicleTab()
        {
            GUILayout.Label("탈것 뽑기", sTitle, GUILayout.Height(38));
            GUILayout.Label("맵이 넓으니 빨리 다니는 수단. 등급 확률은 연구원과 같아요. 같은 탈것이 또 나오면 강화. 단축칸에 들어가요: 손에 들고 <b>F</b> 설치 → <b>E</b> 타기 → <b>F</b> 내리기. <b>배터리</b>만큼만 갈 수 있고(달리면 2배로 닳음), 내 기지 근처에서 충전. 운빨 강화 '탈것 배터리'로 늘어나요", sSmall);
            Rect row = GUILayoutUtility.GetRect(10, 150);
            Vector2 c = new Vector2(row.center.x, row.y + 75);
            if (vehSpin)
            {
                float k = vehT / ResSpinDur;
                float jx = Mathf.Sin(T * (30f + k * 50f)) * (4f + k * 14f);
                DrawCapsule(new Vector2(c.x + jx, c.y), 1f + k * 0.15f, Color.Lerp(DB.Hex(0x6fd6ff), Color.white, Mathf.Repeat(T * 6f, 1f) < 0.5f ? k * 0.5f : 0f));
            }
            else if (vehLast != null && vehRevealT >= 0f)
            {
                Color gc = ResCfg.GradeCol[vehLast.grade];
                int n = vehLast.grade == 2 ? 18 : vehLast.grade == 1 ? 12 : 6;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n + T * (vehLast.grade == 2 ? 1.6f : 0.8f);
                    float rad = 78f + Mathf.Sin(T * 4f + i) * 8f + vehLast.grade * 6f, sz = 6f + vehLast.grade * 3f;
                    Fill(new Rect(c.x + Mathf.Cos(a) * rad - sz / 2, c.y + Mathf.Sin(a) * rad * 0.8f - sz / 2, sz, sz), new Color(gc.r, gc.g, gc.b, 0.85f), sz / 2);
                }
                float pop = Mathf.Min(1f, vehRevealT / 0.25f);
                float R0 = 54f * (1f + Mathf.Sin(pop * Mathf.PI) * 0.25f) * pop;
                Fill(new Rect(c.x - R0 - 4, c.y - R0 - 4, (R0 + 4) * 2, (R0 + 4) * 2), gc, R0 + 4);
                Fill(new Rect(c.x - R0, c.y - R0, R0 * 2, R0 * 2), VehCol[vehLast.def.id], R0);
                var vtex = ItemIcon("veh:" + vehLast.def.id);
                if (vtex != null) { Fill(new Rect(c.x - R0 + 5, c.y - R0 + 5, R0 * 2 - 10, R0 * 2 - 10), DB.Hex(0x14112a), R0 - 5); GUI.DrawTexture(new Rect(c.x - R0 * 0.82f, c.y - R0 * 0.82f, R0 * 1.64f, R0 * 1.64f), vtex, ScaleMode.ScaleToFit, true); }
                else GUI.Label(new Rect(c.x - R0, c.y - R0, R0 * 2, R0 * 2), VehIcon[vehLast.def.id], new GUIStyle(sHuge) { fontSize = Mathf.Max(1, Mathf.RoundToInt(50 * pop)) });
                GUI.Label(new Rect(c.x - 100, c.y + R0 - 6, 200, 30), "<color=" + Hx(gc) + "><b>" + new string('★', vehLast.grade + 1) + "</b></color>", sCenter);
            }
            else DrawCapsule(c, 1f, DB.Hex(0x6fd6ff));

            string msg = "";
            if (!vehSpin && vehLast != null && vehRevealT >= 0f)
            {
                var gc = Hx(ResCfg.GradeCol[vehLast.grade]);
                switch (vehLast.kind)
                {
                    case "new": msg = "<color=" + gc + ">[" + ResCfg.GradeName[vehLast.grade] + "]</color> " + vehLast.def.name + " 획득!"; break;
                    case "gradeup": msg = vehLast.def.name + " 등급 업 → <color=" + gc + ">" + ResCfg.GradeName[vehLast.grade] + "</color>!"; break;
                    case "lvup": msg = vehLast.def.name + " 중복 → <b>Lv" + vehLast.v.lv + "</b> 강화!"; break;
                    default: msg = vehLast.def.name + " 이미 최고라 " + ResCfg.MaxedRefund + "코인으로 돌려받음"; break;
                }
            }
            GUILayout.Label(msg, sCenter, GUILayout.Height(32));
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn("탈것 뽑기 (" + VehCfg.Cost + "코인)", me.coins >= VehCfg.Cost && !vehSpin, true, GUILayout.Width(240))) DoVehiclePull();
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
            GUILayout.Space(6);
            foreach (var d in VehDefs)
            {
                var v = me.V(d.id);
                GUILayout.BeginHorizontal(GUILayout.Height(26));
                if (v == null) GUILayout.Label("<color=" + Hx(CDim) + ">· " + d.name + " — " + d.desc + "</color>", sSmall);
                else
                {
                    GUILayout.Label("<color=" + Hx(ResCfg.GradeCol[v.grade]) + "><b>" + new string('★', v.grade + 1) + " " + d.name + "</b></color> Lv" + v.lv + "  <color=" + Hx(CDim) + ">" + VehEffect(d.id, v.grade, v.lv) + "</color>", new GUIStyle(sLabel) { fontSize = 13 });
                }
                GUILayout.EndHorizontal();
            }
        }

    }
}
