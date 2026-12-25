using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 탈것 ----------
    // 맵이 넓고 산소가 계속 닳으니 빨리 다니는 수단. 상인 가게 "탈것" 탭에서 골라서 삼 (옛 연구소 탈것 뽑기는 없앰).
    // 등급 일반/희귀/전설: 처음 사면 일반, 또 사면 등급 업. 판 끝나면 초기화.
    // 뽑은 탈것은 단축칸(1~9)에 들어감. 손에 들고 F = 설치(멀면 불러오기), 가까이서 E/F = 타기, 타는 중 F = 내리기
    public static class VehCfg
    {
        // 상인 가게 "탈것" 탭에서 정해진 값으로 삼 (유저 결정 2026-12-07: 연구소 탈것 뽑기는 어색함 → 상점)
        // 처음 사면 일반 등급. 또 사면 희귀 → 전설로 업그레이드 (값 ×1.5 / ×2.5)
        public static int Price(string id) { return id == "rover" ? 900 : id == "jet" ? 1100 : id == "beacon" ? 800 : 600; }
        public static readonly float[] UpMul = { 1f, 1.5f, 2.5f };
        // 다음에 낼 값 (0 = 이미 전설)
        public static int NextCost(Miner p, string id)
        {
            var v = p.V(id);
            int step = v == null ? 0 : v.grade + 1;
            if (step > 2) return 0;
            return Mathf.RoundToInt(Price(id) * UpMul[step] * p.ShopMul / 10f) * 10; // 소라족 할인
        }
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

        public float RideSpeed { get { if (htHover != null && room == null) return HtCfg.RaceHover; var v = Ride; return v == null || room != null ? 1f : SpeedOf(v.def.id, v.grade, v.lv); } } // htHover = 하프타임 경주용 (Halftime.cs)
        public float RideO2Cut { get { var v = Ride; return v != null && v.def.id == "rover" ? RoverO2(v.grade, v.lv) : 0f; } }
    }

    public partial class Game
    {
        public static readonly VehDef[] VehDefs =
        {
            new VehDef("hover", L.T("호버보드"), 34, L.T("빠르고 점프도 됨. 무난한 기본기")),
            new VehDef("rover", L.T("로버"), 24, L.T("제일 빠르고 안에서는 산소가 덜 닳음. 대신 점프 못 함")),
            new VehDef("jet", L.T("제트팩"), 24, L.T("점프 키 꾹 누르면 날아오름. 언덕·지름길")),
            new VehDef("beacon", L.T("귀환 비콘"), 18, L.T("들고 사용하면 어디서든 내 기지로 순간이동 (대기시간 있음)")),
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
                if (p == me) { Snd.Tone(300f, 0.25f, 1, 0.5f, -200f); Toast(v.def.name + L.T(" 배터리 방전! 내 기지 근처에 가면 충전돼요"), 1); }
            }
        }

        public static string VehEffect(string id, int g, int lv)
        {
            switch (id)
            {
                case "hover": return L.T("속도 ×") + Miner.SpeedOf(id, g, lv).ToString("0.00") + L.T(" · 배터리 ") + Mathf.RoundToInt(Miner.RangeOf(id, g, lv)) + "m";
                case "rover": return L.T("속도 ×") + Miner.SpeedOf(id, g, lv).ToString("0.00") + L.T(" · 배터리 ") + Mathf.RoundToInt(Miner.RangeOf(id, g, lv)) + L.T("m · 산소 ") + Mathf.RoundToInt(Miner.RoverO2(g, lv) * 100) + L.T("% 덜 닳음");
                case "jet": return L.T("속도 ×") + Miner.SpeedOf(id, g, lv).ToString("0.00") + L.T(" · 배터리 ") + Mathf.RoundToInt(Miner.RangeOf(id, g, lv)) + L.T("m · 비행 ") + Miner.JetTime(g, lv).ToString("0.0") + L.T("초");
                case "beacon": return L.T("귀환 대기 ") + Mathf.RoundToInt(Miner.BeaconCd(g, lv)) + L.T("초");
            }
            return "";
        }

        // 상점에서 탈것 사기 (사람·봇 공용). 없으면 일반 등급으로 받고, 있으면 한 등급 업
        public bool BuyVehicle(Miner p, string id)
        {
            VehDef def = null; foreach (var d in VehDefs) if (d.id == id) def = d;
            int cost = VehCfg.NextCost(p, id);
            if (def == null || cost <= 0 || p.coins < cost) return false;
            var have = p.V(id);
            if (have == null && !p.isBot && HotbarFull(p)) { if (p == me) Toast(L.T("단축칸이 꽉 찼어요"), 1); return false; }
            p.coins -= cost;
            if (have == null)
            {
                have = new Vehicle { def = def, grade = 0 };
                p.veh[id] = have;
                if (id != "beacon") have.model = BuildVehicleModel(p, have);
                if (p.isBot) { if (id != "beacon" && p.rideId == null) p.rideId = id; }
                else AddHotbar(p, "veh:" + id);
            }
            else have.grade++;
            if (p == me)
            {
                Snd.Reveal(have.grade);
                if (have.grade == 2) { Flash(ResCfg.GradeCol[2], 0.7f); CoinRain(30, ResCfg.GradeCol[2]); }
                Toast(have.grade == 0 ? def.name + L.T(" 샀어요! 단축칸에서 들고 ") + Keys.Name("use") : def.name + " → " + ResCfg.GradeName[have.grade] + L.T(" 등급!"), 2);
            }
            return true;
        }

        Transform BuildVehicleModel(Miner p, Vehicle v)
        {
            var t = new GameObject("veh_" + v.def.id).transform;
            t.SetParent(p.tr, false);
            if (v.def.id == "hover") RideShape(p.look != null ? p.look.ride : null, p.race.col, t);
            else BuildVehicleShape(v.def.id, p.race.col, t);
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
        static float RideLift(Miner p, string id) { return id == "hover" && p != null && p.look != null ? CosRef2.RideLift(p.look.ride) : RideLift(id); }

        // 호버보드 겉모습 = 꾸미기 "탈것" 스킨 (성능은 그대로)
        static void RideShape(string ride, Color pc, Transform t)
        {
            if (string.IsNullOrEmpty(ride) || ride == "ride_base" || !CosRef2.Ride(ride, t, pc)) BuildVehicleShape("hover", pc, t);
        }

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
                if (me.beaconCd > 0f) Toast(L.T("귀환 비콘 충전 중… ") + Mathf.CeilToInt(me.beaconCd) + L.T("초"), 1); else UseBeacon(me);
                return;
            }
            if (me.room != null) { Toast(L.T("건물 밖에서 써요"), 1); return; }
            if (me.riding) { bool same = me.rideId == id; Dismount(me); if (same) return; }
            if (id == "jet") { Mount(me, id); Toast(L.T("제트팩 착용! ") + Keys.Name("jump") + L.T(" 꾹 = 비행 · ") + Keys.Name("use") + L.T(" 벗기"), 2); return; }
            Vector3 front = me.pos + Quaternion.Euler(0, me.yaw, 0) * Vector3.forward * 2.6f;
            if (!v.placed || v.model == null || U.DistXZ(v.model.position, me.pos) > 8f)
            {
                PlaceVehicle(me, v, front);
                Snd.Tone(660f, 0.1f, 3, 0.6f, 200f);
                for (int i = 0; i < 10; i++) fx.Puff(front + Vector3.up * 0.5f, VehCol[id], 0.3f, 0.5f, new Vector3(U.R(-2, 2), U.R(1, 3), U.R(-2, 2)), 1f);
                Toast(v.def.name + L.T(" 설치! 가까이 가서 ") + Keys.Name("interact") + L.T(" 또는 ") + Keys.Name("use") + L.T("로 타요"), 2);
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
                v.inter = new Inter { p = at, r = 3.2f, text = () => vv.def.name + L.T(" 타기"), act = () => Mount(me, vv.def.id) };
                inters.Add(v.inter);
            }
        }

        void Mount(Miner p, string id)
        {
            var v = p.V(id);
            if (v == null || id == "beacon" || p.room != null) return;
            if (htPhase > 0) { if (p == me) Toast(L.T("미니게임 동안은 탈것을 못 타요"), 1); return; }
            if (v.bat <= 0.02f && !p.remote) { if (p == me) Toast(v.def.name + L.T(" 배터리가 없어요. 내 기지 근처에서 충전돼요"), 1); return; }
            if (p.riding) Dismount(p);
            p.rideId = id; p.riding = true; v.placed = false;
            if (v.model != null)
            {
                v.model.SetParent(p.tr, false);
                v.model.localPosition = Vector3.zero; v.model.localRotation = Quaternion.identity;
                v.model.gameObject.SetActive(true);
            }
            if (p.vis != null && p.vis.root != null) p.vis.root.localPosition = new Vector3(0, RideLift(p, id), 0);
            if (p == me) { Snd.Tone(880f, 0.08f, 0, 0.5f, 300f); Toast(v.def.name + L.T(" 탑승! (") + Keys.Name("use") + L.T(" 내리기)")); }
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
            if (b == null || p.room != null) { if (p == me && p.room != null) Toast(L.T("건물 밖에서 써요"), 1); return; }
            if (htPhase > 0) { if (p == me) Toast(L.T("미니게임 동안은 비콘을 못 써요"), 1); return; }
            if (p.riding) Dismount(p);
            p.beaconCd = Miner.BeaconCd(b.grade, b.lv);
            Vector3 from = p.pos;
            for (int i = 0; i < 20; i++) fx.Puff(from + Vector3.up, DB.Hex(0xb9a6ff), U.R(0.3f, 0.6f), 0.7f, new Vector3(U.R(-2, 2), U.R(3, 9), U.R(-2, 2)), 1f);
            p.pos = HomeSpot(p, 7f);
            p.vy = 0f; p.onGround = true;
            for (int i = 0; i < 20; i++) fx.Puff(p.pos + Vector3.up, DB.Hex(0xb9a6ff), U.R(0.3f, 0.6f), 0.7f, new Vector3(U.R(-3, 3), U.R(1, 5), U.R(-3, 3)), 1f);
            Shockwave(p.pos + Vector3.up * 0.2f, DB.Hex(0xb9a6ff), 4f, 0.5f);
            if (p == me) { snapCam = true; Flash(DB.Hex(0xb9a6ff), 0.5f); Snd.Zap(0.6f); Toast(L.T("귀환 비콘! 기지로 순간이동"), 2); }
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

        static readonly Dictionary<string, Color> VehCol = new Dictionary<string, Color>
        {
            { "hover", DB.Hex(0x6fd6ff) }, { "rover", DB.Hex(0xffb347) }, { "jet", DB.Hex(0xa4adbb) }, { "beacon", DB.Hex(0xb9a6ff) },
        };
        static readonly Dictionary<string, string> VehIcon = new Dictionary<string, string>
        {
            { "hover", "~" }, { "rover", "車" }, { "jet", "▲" }, { "beacon", "◎" },
        };
    }
}
