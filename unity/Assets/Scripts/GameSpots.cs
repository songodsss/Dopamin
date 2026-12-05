using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 황무지 탐사지점 6곳: 모양 + 지점마다 다른 기능
    //  우주선 잔해: 코인/타겟 심볼        얼음 동굴: 입구 안에 있으면 산소 충전
    //  고대 유적: 희귀 광석 + 다음 유성 위치 예언   간헐천: 분출 때 올라서면 산소 가득 + 높이 날아감
    //  노천 광맥: 주변 광석을 그냥 주움(되살아남)   버섯 숲: 작은 버섯 트램펄린
    public partial class Game
    {
        public const float GeyserCycle = 20f, GeyserBurst = 3.5f;
        const float IceZoneR = 8f, IceO2Rate = 5f;

        static string SpotHint(string id)
        {
            switch (id)
            {
                case "wreck": return "코인, 가끔 타겟 심볼";
                case "ice": return "사파이어 · 입구 안에선 산소 충전";
                case "ruin": return "희귀 광석 + 다음 유성 위치 예언";
                case "geyser": return "은 · 분출 때 올라서면 산소 가득";
                case "vein": return "금/에메랄드 · 주변 광석은 그냥 주움";
                default: return "광석/산소 포자 · 작은 버섯은 트램펄린";
            }
        }

        // ---------- 유성 예언 ----------
        bool hasNextMeteor;
        Vector2 nextMeteor;
        public bool meteorIntel; // 내가 다음 유성 위치를 알고 있음

        public Vector2 PeekMeteor()
        {
            if (!hasNextMeteor)
            {
                float a = U.R(0, Mathf.PI * 2f), d = U.R(75, 165);
                nextMeteor = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
                hasNextMeteor = true;
            }
            return nextMeteor;
        }

        static string Dir8(float x, float z)
        {
            string[] n = { "동쪽", "북동쪽", "북쪽", "북서쪽", "서쪽", "남서쪽", "남쪽", "남동쪽" };
            int i = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(z, x), Mathf.PI * 2f) / (Mathf.PI / 4f)) % 8;
            return n[i];
        }

        // ---------- 상태 ----------
        class Gem { public Transform t; public Vector3 p; public string k; public bool alive; public float respawn; }
        class Bouncer { public Transform cap; public Vector3 p; public float squash; }
        readonly List<Gem> gems = new List<Gem>();
        readonly List<Bouncer> bouncers = new List<Bouncer>();
        Spot geyserSpot, iceSpot, wreckSpot, shroomSpot;
        Vector3 wreckSmoke;
        bool wasErupting, meLaunched;
        float spotFxAcc;

        public bool Erupting { get { return Mathf.Repeat(gameT, GeyserCycle) > GeyserCycle - GeyserBurst; } }
        public float GeyserIn { get { return GeyserCycle - GeyserBurst - Mathf.Repeat(gameT, GeyserCycle); } }

        // ---------- 만들기 도우미 ----------
        static GameObject Pc(Transform t, PrimitiveType k, Vector3 pos, Vector3 sc, Color c, Vector3 rot, float outline = 0.05f, Color? em = null)
        {
            var g = Toon.Prim(k, t, pos, sc, c, outline, em);
            g.transform.localRotation = Quaternion.Euler(rot);
            return g;
        }

        // 그룹 기준 (lx, lz) 지점의 땅 높이 (그룹 로컬 y)
        static float GY(Transform t, float lx, float lz)
        {
            Vector3 w = t.TransformPoint(new Vector3(lx, 0f, lz));
            return U.H(w.x, w.z) - t.position.y;
        }

        void AddCollLocal(Transform t, float lx, float lz, float r)
        {
            Vector3 w = t.TransformPoint(new Vector3(lx, 0f, lz));
            colls.Add(new Vector3(w.x, w.z, r));
        }

        void BuildSpots()
        {
            gems.Clear(); bouncers.Clear();
            foreach (var sp in spots)
            {
                var t = NewGroup("Spot_" + sp.id);
                t.position = U.OnGround(sp.x, sp.z);
                t.rotation = Quaternion.Euler(0, FaceCenter(sp.x, sp.z), 0); // +Z = 마을 쪽
                switch (sp.id)
                {
                    case "wreck": BuildWreck(t); wreckSpot = sp; break;
                    case "ice": BuildIce(t); iceSpot = sp; break;
                    case "ruin": BuildRuin(t); break;
                    case "geyser": BuildGeyser(t); geyserSpot = sp; break;
                    case "vein": BuildVein(t); break;
                    default: BuildShroom(t); shroomSpot = sp; break;
                }
                var spot = sp;
                System.Func<string> label = () => spot.name;
                if (sp.id == "geyser") label = () => Erupting ? "간헐천 · 분출 중!" : "간헐천 · 분출까지 " + Mathf.CeilToInt(GeyserIn) + "초";
                if (sp.id == "ice") label = () => "얼음 동굴 · 산소 충전";
                labels.Add(new Label { pos = () => U.OnGround(spot.x, spot.z, 11f), text = label, maxD = 400f });
                string hint = SpotHint(sp.id);
                AddInter(new Vector3(sp.x, 0, sp.z), 9f, () => spot.cd > 0f ? spot.name + " — 다시 탐사 가능까지 " + Mathf.CeilToInt(spot.cd) + "초" : spot.name + " 탐사하기  (" + hint + ")", () => StartExplore(spot)); // 시간이 걸림, 탐사 삽을 들면 빠름
            }
        }

        // 우주선 잔해: 구덩이에 처박힌 우주선, 떨어진 날개, 깜빡이는 안테나, 연기
        void BuildWreck(Transform t)
        {
            Color hull = DB.Hex(0xc9cfdd), dark = DB.Hex(0x4a4f60), red = DB.Hex(0xe8505b);
            var body = new GameObject("Ship").transform;
            body.SetParent(t, false);
            body.localPosition = new Vector3(0, 1.2f, 0);
            body.localRotation = Quaternion.Euler(0, 20, -9); // 앞이 땅에 박힘
            Pc(body, PrimitiveType.Capsule, Vector3.zero, new Vector3(3.4f, 6.8f, 3.4f), hull, new Vector3(0, 0, 90));
            Pc(body, PrimitiveType.Cylinder, new Vector3(1.6f, 0, 0), new Vector3(3.5f, 0.45f, 3.5f), red, new Vector3(0, 0, 90), 0.03f);
            Pc(body, PrimitiveType.Cylinder, new Vector3(-1.4f, 0, 0), new Vector3(3.5f, 0.2f, 3.5f), red, new Vector3(0, 0, 90), 0.02f);
            Pc(body, PrimitiveType.Sphere, new Vector3(-4.6f, 0.9f, 0), new Vector3(2.6f, 1.9f, 2.4f), DB.Hex(0x6fd6ff), Vector3.zero, 0.04f, DB.Hex(0x0f3a4a));
            // 꼬리 날개
            Pc(body, PrimitiveType.Cube, new Vector3(5.4f, 2.0f, 0), new Vector3(2.4f, 2.6f, 0.3f), hull, new Vector3(0, 0, -25));
            Pc(body, PrimitiveType.Cube, new Vector3(5.2f, -0.3f, 2.2f), new Vector3(2.2f, 0.3f, 2.4f), hull, new Vector3(-12, 0, 0));
            Pc(body, PrimitiveType.Cube, new Vector3(5.6f, 2.9f, 0), new Vector3(1.0f, 0.4f, 0.32f), red, Vector3.zero, 0.02f);
            // 엔진
            Pc(body, PrimitiveType.Cylinder, new Vector3(7.0f, 0, 0), new Vector3(1.9f, 0.7f, 1.9f), dark, new Vector3(0, 0, 90));
            var glow = Pc(body, PrimitiveType.Sphere, new Vector3(7.6f, 0, 0), new Vector3(1.3f, 1.3f, 1.3f), DB.Hex(0xffa040), Vector3.zero, 0f, DB.Hex(0xff6a10));
            var gt = glow.transform;
            anim.Add(tt => { if (gt != null) gt.localScale = Vector3.one * (1.0f + Mathf.PerlinNoise(tt * 3f, 0.5f) * 0.6f); });
            // 안테나 + 깜빡이 불빛
            Pc(body, PrimitiveType.Cylinder, new Vector3(1.0f, 2.4f, 0), new Vector3(0.12f, 1.0f, 0.12f), DB.Hex(0xcccccc), new Vector3(0, 0, 10), 0.01f);
            var blink = Pc(body, PrimitiveType.Sphere, new Vector3(1.2f, 3.5f, 0), Vector3.one * 0.45f, red, Vector3.zero, 0f, red);
            var bt = blink.transform;
            anim.Add(tt => { if (bt != null) bt.localScale = Vector3.one * (Mathf.Repeat(tt, 1.2f) < 0.25f ? 0.6f : 0.25f); });
            wreckSmoke = body.TransformPoint(new Vector3(7.6f, 0.5f, 0));
            // 떨어져 나간 날개 + 파편 + 화물 상자
            float wy = GY(t, -3f, 7.5f);
            Pc(t, PrimitiveType.Cube, new Vector3(-3f, wy + 0.3f, 7.5f), new Vector3(5.5f, 0.35f, 2.3f), hull, new Vector3(10, 35, -8));
            Pc(t, PrimitiveType.Cube, new Vector3(-1.2f, wy + 0.55f, 7.9f), new Vector3(1.3f, 0.38f, 1.0f), red, new Vector3(10, 35, -8), 0.02f);
            for (int i = 0; i < 10; i++)
            {
                float a = U.R(0, Mathf.PI * 2f), d = U.R(4.5f, 13f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, s = U.R(0.4f, 1.2f);
                Pc(t, PrimitiveType.Cube, new Vector3(x, GY(t, x, z) + s * 0.2f, z), new Vector3(s * 1.4f, s * 0.3f, s), U.Chance(0.7f) ? hull : dark, new Vector3(U.R(-20, 20), U.R(0, 360), U.R(-20, 20)), 0.03f);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = 3.5f + i * 1.3f, z = 4.5f + (i % 2) * 1.2f, s = i == 1 ? 0.8f : 1.1f;
                Pc(t, PrimitiveType.Cube, new Vector3(x, GY(t, x, z) + s * 0.5f, z), Vector3.one * s, DB.Hex(0xffc93c), new Vector3(0, U.R(0, 60), 0), 0.04f);
                Pc(t, PrimitiveType.Cube, new Vector3(x, GY(t, x, z) + s * 0.5f, z), new Vector3(s * 1.02f, s * 0.18f, s * 1.02f), dark, new Vector3(0, 0, 0), 0.01f);
            }
            AddCollLocal(t, -3.5f, -1.2f, 2.6f);
            AddCollLocal(t, 2.5f, 0.9f, 2.6f);
        }

        // 얼음 동굴: 뒤쪽 하얀 언덕에 파인 동굴 입구, 얼음 결정 아치, 떠 있는 산소 결정
        void BuildIce(Transform t)
        {
            Color ice = DB.Hex(0xbff6ff), ice2 = DB.Hex(0x8fe3ff), deep = DB.Hex(0x10304a);
            float my = GY(t, 0, -6.5f);
            Pc(t, PrimitiveType.Sphere, new Vector3(0, my + 2.2f, -6.8f), new Vector3(8.5f, 7f, 3.2f), deep, Vector3.zero, 0f, DB.Hex(0x06202e));
            Pc(t, PrimitiveType.Sphere, new Vector3(0, my + 2.0f, -6.0f), new Vector3(6.2f, 5.0f, 1.5f), DB.Hex(0x1e5a7a), Vector3.zero, 0f, DB.Hex(0x0c3a50));
            // 입구 아치
            for (int i = 0; i <= 10; i++)
            {
                float a = i / 10f * Mathf.PI, x = Mathf.Cos(a) * 4.8f, y = Mathf.Sin(a) * 4.6f;
                float s = U.R(1.1f, 1.8f);
                Pc(t, PrimitiveType.Cube, new Vector3(x, my + y + 0.3f, -5.4f), new Vector3(s, s * U.R(1.6f, 2.4f), s), i % 2 == 0 ? ice : ice2, new Vector3(U.R(-10, 10), U.R(0, 90), a * Mathf.Rad2Deg - 90f + U.R(-15, 15)), 0.05f, DB.Hex(0x1a4a5a));
            }
            // 고드름
            for (int i = 0; i < 7; i++)
            {
                float x = -3f + i, l = U.R(0.8f, 1.8f);
                Pc(t, PrimitiveType.Capsule, new Vector3(x, my + 4.1f - l * 0.5f, -5.1f), new Vector3(0.25f, l * 0.5f, 0.25f), ice, Vector3.zero, 0.02f);
            }
            // 언덕 위 얼음 결정 무리
            for (int i = 0; i < 22; i++)
            {
                float x = U.R(-17, 17), z = U.R(-28, -8), hh = U.R(2.5f, 8f);
                if (Mathf.Abs(x) < 6f && z > -12f) continue;
                Pc(t, PrimitiveType.Cube, new Vector3(x, GY(t, x, z) + hh * 0.35f, z), new Vector3(U.R(0.9f, 1.8f), hh, U.R(0.9f, 1.8f)), U.Chance(0.5f) ? ice : ice2, new Vector3(U.R(-25, 25), U.R(0, 90), U.R(-25, 25)), 0.05f, U.Chance(0.3f) ? DB.Hex(0x2a7aa0) : DB.Hex(0x1a4a5a));
            }
            // 입구 앞 얼음 바닥 + 떠 있는 산소 결정
            Pc(t, PrimitiveType.Cylinder, new Vector3(0, 0.04f, -1f), new Vector3(9f, 0.04f, 7f), DB.Hex(0xe6fbff), Vector3.zero, 0f, DB.Hex(0x2a4a5a));
            var core = Pc(t, PrimitiveType.Cube, new Vector3(0, 2.6f, -2.5f), Vector3.one * 1.2f, DB.Hex(0x6fd6ff), Vector3.zero, 0.03f, DB.Hex(0x2aa0d0));
            var ct = core.transform;
            anim.Add(tt => { if (ct != null) { ct.localRotation = Quaternion.Euler(45, tt * 50f, 45); ct.localPosition = new Vector3(0, 2.6f + Mathf.Sin(tt * 1.6f) * 0.35f, -2.5f); } });
        }

        // 고대 유적: 고원 위 돌기둥 원, 정문 아치, 제단 위에서 도는 보석, 고원으로 오르는 계단
        void BuildRuin(Transform t)
        {
            Color stone = DB.Hex(0xd9c4a0), stone2 = DB.Hex(0xb8a48a), glyph = DB.Hex(0xff8cf0);
            for (int i = 0; i < 9; i++)
            {
                float a = (i + 0.5f) / 9f * Mathf.PI * 2f + Mathf.PI / 2f;
                float x = Mathf.Cos(a) * 9.5f, z = Mathf.Sin(a) * 9.5f;
                if (z > 7f) continue; // 앞쪽은 정문 자리
                bool broken = i % 3 == 1;
                float hh = broken ? U.R(1.5f, 3.2f) : U.R(5.5f, 7f);
                Pc(t, PrimitiveType.Cylinder, new Vector3(x, hh / 2f, z), new Vector3(1.4f, hh / 2f, 1.4f), i % 2 == 0 ? stone : stone2, Vector3.zero);
                if (!broken) Pc(t, PrimitiveType.Cube, new Vector3(x, hh + 0.3f, z), new Vector3(2f, 0.6f, 2f), stone, new Vector3(0, a * Mathf.Rad2Deg, 0));
                else Pc(t, PrimitiveType.Cylinder, new Vector3(x + 1.6f, 0.6f, z + 0.8f), new Vector3(1.3f, 1.2f, 1.3f), stone2, new Vector3(90, U.R(0, 360), 0));
                AddCollLocal(t, x, z, 1.0f);
            }
            // 정문
            Pc(t, PrimitiveType.Cube, new Vector3(-3f, 3.2f, 10f), new Vector3(1.6f, 6.4f, 1.6f), stone, Vector3.zero);
            Pc(t, PrimitiveType.Cube, new Vector3(3f, 3.2f, 10f), new Vector3(1.6f, 6.4f, 1.6f), stone, Vector3.zero);
            Pc(t, PrimitiveType.Cube, new Vector3(0, 6.8f, 10f), new Vector3(8.2f, 1.1f, 1.9f), stone2, Vector3.zero);
            Pc(t, PrimitiveType.Cube, new Vector3(0, 6.8f, 10.95f), new Vector3(1.0f, 0.5f, 0.1f), glyph, Vector3.zero, 0f, glyph * 0.8f);
            AddCollLocal(t, -3f, 10f, 1.0f);
            AddCollLocal(t, 3f, 10f, 1.0f);
            // 고원 아래로 내려가는 계단 (언덕 모양 따라감)
            for (int i = 0; i < 8; i++)
            {
                float z = 12.5f + i * 1.5f, y = GY(t, 0, z);
                Pc(t, PrimitiveType.Cube, new Vector3(0, y - 0.25f, z), new Vector3(4.2f, 1.0f, 1.6f), i % 2 == 0 ? stone : stone2, Vector3.zero, 0.03f);
            }
            // 제단 + 문양 + 떠 있는 보석
            Pc(t, PrimitiveType.Cube, new Vector3(0, 0.2f, 0), new Vector3(5f, 0.4f, 5f), stone2, Vector3.zero);
            Pc(t, PrimitiveType.Cube, new Vector3(0, 0.9f, 0), new Vector3(3f, 1.2f, 3f), stone, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                var gq = Quaternion.Euler(0, i * 90f, 0);
                Pc(t, PrimitiveType.Cube, gq * new Vector3(0, 0.9f, 1.52f), new Vector3(1.2f, 0.4f, 0.06f), glyph, new Vector3(0, i * 90f, 0), 0f, glyph * 0.7f);
            }
            var core = Pc(t, PrimitiveType.Cube, new Vector3(0, 3.4f, 0), Vector3.one * 1.5f, glyph, Vector3.zero, 0.03f, DB.Hex(0x6a1a5a));
            var ct = core.transform;
            var orb = new Transform[3];
            for (int i = 0; i < 3; i++) orb[i] = Pc(t, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.4f, DB.Hex(0xffe066), Vector3.zero, 0.02f, DB.Hex(0x7a5a00)).transform;
            anim.Add(tt =>
            {
                if (ct == null) return;
                ct.localRotation = Quaternion.Euler(45, tt * 60f, 45);
                ct.localPosition = new Vector3(0, 3.4f + Mathf.Sin(tt * 2f) * 0.4f, 0);
                for (int i = 0; i < 3; i++)
                {
                    float a = tt * 1.5f + i * 2.094f;
                    orb[i].localPosition = new Vector3(Mathf.Cos(a) * 2f, 3.4f + Mathf.Sin(a * 2f) * 0.5f, Mathf.Sin(a) * 2f);
                    orb[i].localRotation = Quaternion.Euler(tt * 90f, tt * 120f, 0);
                }
            });
            AddCollLocal(t, 0, 0, 1.9f);
        }

        // 간헐천: 분지 가운데 광물 계단 + 물웅덩이 + 분출구. 일정 시간마다 물기둥이 솟음
        void BuildGeyser(Transform t)
        {
            Pc(t, PrimitiveType.Cylinder, new Vector3(0, 0.06f, 0), new Vector3(13f, 0.06f, 13f), DB.Hex(0xe8e2cc), Vector3.zero, 0f);
            Pc(t, PrimitiveType.Cylinder, new Vector3(0, 0.16f, 0), new Vector3(10f, 0.12f, 10f), DB.Hex(0xbfe8df), Vector3.zero, 0.02f);
            Pc(t, PrimitiveType.Cylinder, new Vector3(0, 0.28f, 0), new Vector3(7f, 0.1f, 7f), DB.Hex(0x6fd6ff), Vector3.zero, 0f, DB.Hex(0x205060));
            Pc(t, PrimitiveType.Cylinder, new Vector3(0, 0.5f, 0), new Vector3(2.4f, 0.35f, 2.4f), DB.Hex(0xd9d2c0), Vector3.zero, 0.03f);
            Pc(t, PrimitiveType.Cylinder, new Vector3(0, 0.86f, 0), new Vector3(1.3f, 0.02f, 1.3f), DB.Hex(0x0e3a4a), Vector3.zero, 0f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f + U.R(-0.2f, 0.2f), d = U.R(7.5f, 11f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, s = U.R(0.6f, 1.6f);
                Pc(t, PrimitiveType.Sphere, new Vector3(x, GY(t, x, z) + s * 0.25f, z), new Vector3(s * 1.4f, s, s * 1.2f), DB.Hex(0x5a4048), new Vector3(0, U.R(0, 360), 0), 0.04f);
            }
            var jet = Pc(t, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.4f, 0.1f, 1.4f), DB.Hex(0xe6fbff), Vector3.zero, 0f, DB.Hex(0x8090a0));
            var cap = Pc(t, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.6f, DB.Hex(0xf4ffff), Vector3.zero, 0f, DB.Hex(0x90a0b0));
            Transform jt = jet.transform, cpt = cap.transform;
            anim.Add(tt =>
            {
                if (jt == null) return;
                float ph = Mathf.Repeat(gameT, GeyserCycle) - (GeyserCycle - GeyserBurst);
                float k = ph > 0f ? Mathf.Sin(Mathf.Clamp01(ph / GeyserBurst) * Mathf.PI) : 0f;
                float wob = 1f + Mathf.Sin(tt * 30f) * 0.08f * k;
                float hgt = 0.1f + k * 9f;
                jt.localScale = new Vector3(1.4f * wob, hgt, 1.4f * wob);
                jt.localPosition = new Vector3(0, 0.8f + hgt, 0);
                cpt.localScale = Vector3.one * (k * 3.2f * wob);
                cpt.localPosition = new Vector3(0, 0.8f + hgt * 2f, 0);
            });
        }

        // 노천 광맥: 뒤쪽 절벽에 드러난 보석 덩어리, 갱도 버팀목, 레일과 광차, 주워 가는 광석
        void BuildVein(Transform t)
        {
            Color[] cs = { DB.Hex(0xffcf3a), DB.Hex(0x2ee07a), DB.Hex(0x3a6bff) };
            for (int i = 0; i < 18; i++)
            {
                float x = U.R(-13, 13), z = U.R(-16, -5);
                Color c = cs[i % 3];
                float y = GY(t, x, z);
                for (int k = 0; k < 3; k++)
                {
                    float s = U.R(0.7f, 1.6f);
                    Pc(t, PrimitiveType.Cube, new Vector3(x + U.R(-0.8f, 0.8f), y + s * 0.3f, z + U.R(-0.8f, 0.8f)), new Vector3(s * 0.7f, s * 1.6f, s * 0.7f), c, new Vector3(U.R(-30, 30), U.R(0, 90), U.R(-30, 30)), 0.04f, c * 0.25f);
                }
            }
            // 갱도 입구 버팀목
            Color wood = DB.Hex(0x8a5a3a);
            float py = GY(t, 0, -6f);
            Pc(t, PrimitiveType.Sphere, new Vector3(0, py + 1.6f, -6.6f), new Vector3(4.2f, 4f, 1.4f), DB.Hex(0x1a0e14), Vector3.zero, 0f);
            Pc(t, PrimitiveType.Cube, new Vector3(-2.2f, py + 1.8f, -5.6f), new Vector3(0.5f, 3.6f, 0.5f), wood, Vector3.zero, 0.03f);
            Pc(t, PrimitiveType.Cube, new Vector3(2.2f, py + 1.8f, -5.6f), new Vector3(0.5f, 3.6f, 0.5f), wood, Vector3.zero, 0.03f);
            Pc(t, PrimitiveType.Cube, new Vector3(0, py + 3.7f, -5.6f), new Vector3(5.2f, 0.55f, 0.6f), wood, Vector3.zero, 0.03f);
            var lamp = Pc(t, PrimitiveType.Sphere, new Vector3(1.6f, py + 3.2f, -5.2f), Vector3.one * 0.45f, DB.Hex(0xffe066), Vector3.zero, 0f, DB.Hex(0xffb020));
            // 레일 + 광차
            for (int s = -1; s <= 1; s += 2)
                Pc(t, PrimitiveType.Cube, new Vector3(s * 0.7f, 0.08f, 0.5f), new Vector3(0.15f, 0.12f, 11f), DB.Hex(0x9aa0b5), Vector3.zero, 0.01f);
            for (int i = 0; i < 7; i++)
                Pc(t, PrimitiveType.Cube, new Vector3(0, 0.04f, -4.5f + i * 1.6f), new Vector3(2.0f, 0.08f, 0.35f), wood, Vector3.zero, 0.01f);
            Pc(t, PrimitiveType.Cube, new Vector3(0, 0.9f, 2.5f), new Vector3(1.9f, 1.0f, 1.4f), DB.Hex(0x6b6f7d), Vector3.zero, 0.04f);
            for (int k = 0; k < 4; k++)
                Pc(t, PrimitiveType.Sphere, new Vector3(U.R(-0.5f, 0.5f), 1.5f, 2.5f + U.R(-0.3f, 0.3f)), Vector3.one * U.R(0.5f, 0.8f), cs[k % 3], Vector3.zero, 0.03f, cs[k % 3] * 0.2f);
            for (int s = -1; s <= 1; s += 2)
                for (int f = -1; f <= 1; f += 2)
                    Pc(t, PrimitiveType.Cylinder, new Vector3(s * 0.85f, 0.35f, 2.5f + f * 0.5f), new Vector3(0.5f, 0.08f, 0.5f), DB.Hex(0x2a2a33), new Vector3(0, 0, 90), 0.01f);
            AddCollLocal(t, 0, 2.5f, 1.2f);
            // 그냥 주워 가는 광석 (50초 뒤 다시 생김)
            for (int i = 0; i < 6; i++)
            {
                float a = -Mathf.PI * 0.1f + i / 5f * Mathf.PI * 1.2f, d = U.R(5.5f, 8.5f);
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d * 0.8f + 1f;
                var g = new Gem { p = t.TransformPoint(new Vector3(x, 0, z)) };
                g.p.y = U.H(g.p.x, g.p.z) + 0.8f;
                RespawnGem(g);
                gems.Add(g);
            }
        }

        void RespawnGem(Gem g, string kind = null) // kind: 온라인 참가자는 방장이 정한 광석
        {
            if (g.t != null) Destroy(g.t.gameObject);
            g.k = kind ?? U.WPick(new Dictionary<string, float> { { "au", 50 }, { "sap", 30 }, { "eme", 20 } });
            var c = DB.Ore(g.k).col;
            g.t = Toon.Prim(PrimitiveType.Cube, world, g.p, Vector3.one * 0.75f, c, 0.04f, c * 0.4f).transform;
            g.alive = true; g.respawn = 0f;
        }

        // 버섯 숲: 커다란 버섯 나무 + 밟으면 튕겨 주는 작은 버섯
        void BuildShroom(Transform t)
        {
            Color[] caps = { DB.Hex(0x9b6bff), DB.Hex(0x3fb8a8), DB.Hex(0xe8505b), DB.Hex(0xff7eb6) };
            Color stem = DB.Hex(0xf3e3c3);
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f + U.R(-0.2f, 0.2f), d = U.R(8f, 21f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                float y = GY(t, x, z), hh = U.R(6f, 13f), sr = U.R(0.9f, 1.6f), cr = hh * U.R(0.65f, 0.85f);
                Color cc = caps[i % caps.Length];
                Pc(t, PrimitiveType.Cylinder, new Vector3(x, y + hh / 2f, z), new Vector3(sr, hh / 2f, sr), stem, new Vector3(U.R(-6, 6), 0, U.R(-6, 6)));
                Pc(t, PrimitiveType.Cylinder, new Vector3(x, y + hh - 0.1f, z), new Vector3(cr * 0.9f, 0.12f, cr * 0.9f), cc * 0.55f, Vector3.zero, 0.02f);
                Pc(t, PrimitiveType.Sphere, new Vector3(x, y + hh, z), new Vector3(cr, cr * 0.42f, cr), cc, Vector3.zero, 0.06f, cc * 0.12f);
                for (int k = 0; k < 5; k++)
                {
                    float sa = U.R(0, Mathf.PI * 2f), sd = U.R(0.1f, 0.33f) * cr;
                    float sy = Mathf.Sqrt(Mathf.Max(0f, 1f - (sd / (cr * 0.5f)) * (sd / (cr * 0.5f)))) * cr * 0.21f;
                    Pc(t, PrimitiveType.Sphere, new Vector3(x + Mathf.Cos(sa) * sd, y + hh + sy, z + Mathf.Sin(sa) * sd), new Vector3(cr * 0.14f, cr * 0.06f, cr * 0.14f), DB.Hex(0xfff6e0), Vector3.zero, 0f, DB.Hex(0x50483a));
                }
                AddCollLocal(t, x, z, sr * 0.6f);
            }
            // 트램펄린 버섯
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.4f, d = i % 2 == 0 ? 4.5f : 7f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                float y = GY(t, x, z);
                Pc(t, PrimitiveType.Cylinder, new Vector3(x, y + 0.4f, z), new Vector3(0.6f, 0.4f, 0.6f), stem, Vector3.zero, 0.03f);
                var cap = Pc(t, PrimitiveType.Sphere, new Vector3(x, y + 0.9f, z), new Vector3(2.6f, 1.0f, 2.6f), DB.Hex(0xff7eb6), Vector3.zero, 0.04f, DB.Hex(0x40102a));
                Pc(cap.transform, PrimitiveType.Sphere, new Vector3(0.18f, 0.35f, 0.1f), new Vector3(0.22f, 0.3f, 0.22f), DB.Hex(0xfff6e0), Vector3.zero, 0f);
                Pc(cap.transform, PrimitiveType.Sphere, new Vector3(-0.2f, 0.33f, -0.15f), new Vector3(0.18f, 0.28f, 0.18f), DB.Hex(0xfff6e0), Vector3.zero, 0f);
                bouncers.Add(new Bouncer { cap = cap.transform, p = t.TransformPoint(new Vector3(x, 0, z)) });
            }
            // 바닥의 작은 버섯들
            for (int i = 0; i < 24; i++)
            {
                float a = U.R(0, Mathf.PI * 2f), d = U.R(3f, 24f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, s = U.R(0.3f, 0.7f);
                float y = GY(t, x, z);
                Pc(t, PrimitiveType.Cylinder, new Vector3(x, y + s * 0.5f, z), new Vector3(s * 0.25f, s * 0.5f, s * 0.25f), stem, Vector3.zero, 0.02f);
                Color cc = caps[i % caps.Length];
                Pc(t, PrimitiveType.Sphere, new Vector3(x, y + s, z), new Vector3(s, s * 0.5f, s), cc, Vector3.zero, 0.02f, cc * 0.3f);
            }
        }

        // ---------- 매 프레임 ----------
        void UpdateSpots(float dt)
        {
            // 간헐천 분출: 위에 있는 사람은 날아오르고 산소 가득
            bool er = Erupting;
            if (geyserSpot != null)
            {
                if (er && !wasErupting && me != null && U.DistXZ(me.pos, new Vector3(geyserSpot.x, 0, geyserSpot.z)) < 60f) Sfx.Launch();
                if (er)
                    foreach (var p in players)
                    {
                        if (p.dead || p.room != null) continue;
                        if (U.DistXZ(p.pos, new Vector3(geyserSpot.x, 0, geyserSpot.z)) < 3.6f && p.onGround)
                        {
                            p.vy = 26f; p.onGround = false; p.o2 = 100f;
                            if (p == me) { Sfx.Jump(); if (!meLaunched) Toast("간헐천 분출! 산소 가득", 2); meLaunched = true; }
                        }
                    }
            }
            wasErupting = er;
            if (!er) meLaunched = false;

            // 노천 광맥 광석 줍기
            foreach (var g in gems)
            {
                if (!g.alive) { if (Net.IsClientOnly) continue; g.respawn -= dt; if (g.respawn <= 0f) { RespawnGem(g); NetPickSync(1, gems.IndexOf(g)); } continue; } // 온라인: 방장이 되살리고 알려 줌
                g.t.rotation = Quaternion.Euler(45, T * 90f, 45);
                g.t.position = g.p + Vector3.up * Mathf.Sin(T * 2f + g.p.x) * 0.15f;
                foreach (var p in players)
                {
                    if (p.remote || p.dead || p.room != null || U.DistXZ(p.pos, g.p) > 1.7f) continue;
                    if (Net.IsClientOnly) { if (p == me) { float w = 0f; ClaimPick(1, gems.IndexOf(g), g.k, ref w); } continue; }
                    if (p.AddOre(g.k, 1) > 0)
                    {
                        g.alive = false; g.respawn = 50f; g.t.gameObject.SetActive(false);
                        NetPickSync(1, gems.IndexOf(g));
                        if (p == me) { Sfx.Pick(); Toast("+1 " + DB.Ore(g.k).name + " (노천 광맥)"); }
                        break;
                    }
                }
            }

            // 트램펄린 버섯
            foreach (var b in bouncers)
            {
                b.squash = Mathf.Max(0f, b.squash - dt * 3f);
                b.cap.localScale = new Vector3(2.6f * (1f + b.squash * 0.25f), 1.0f * (1f - b.squash * 0.45f), 2.6f * (1f + b.squash * 0.25f));
                foreach (var p in players)
                {
                    if (p.dead || p.room != null || p.vy > 0f) continue;
                    if (U.DistXZ(p.pos, b.p) < 1.5f && p.pos.y < U.H(b.p.x, b.p.z) + 1.6f)
                    {
                        p.vy = 21f; p.onGround = false; b.squash = 1f;
                        if (p == me) Sfx.Jump();
                    }
                }
            }

            // 연기 / 포자 / 김 (가까이 있을 때만)
            spotFxAcc += dt;
            if (spotFxAcc >= 0.3f && me != null)
            {
                spotFxAcc = 0f;
                if (wreckSpot != null && U.DistXZ(me.pos, wreckSmoke) < 140f)
                    fx.Puff(wreckSmoke + new Vector3(U.R(-0.4f, 0.4f), 0, U.R(-0.4f, 0.4f)), U.Chance(0.5f) ? DB.Hex(0x5a5560) : DB.Hex(0x3a3540), U.R(0.8f, 1.4f), 2.4f, new Vector3(U.R(-0.5f, 0.5f), U.R(2.5f, 3.5f), U.R(-0.5f, 0.5f)), 2.5f);
                if (geyserSpot != null && U.DistXZ(me.pos, new Vector3(geyserSpot.x, 0, geyserSpot.z)) < 140f)
                {
                    Vector3 gp = U.OnGround(geyserSpot.x, geyserSpot.z, 1f);
                    int n = er ? 4 : 1;
                    for (int i = 0; i < n; i++)
                        fx.Puff(gp + new Vector3(U.R(-1.2f, 1.2f), er ? U.R(2f, 12f) : 0f, U.R(-1.2f, 1.2f)), DB.Hex(0xf0fbff), U.R(0.6f, 1.2f), er ? 1.4f : 2f, new Vector3(U.R(-1, 1), er ? U.R(4, 9) : U.R(1, 2), U.R(-1, 1)), 2f);
                }
                if (shroomSpot != null && U.DistXZ(me.pos, new Vector3(shroomSpot.x, 0, shroomSpot.z)) < 120f)
                {
                    float a = U.R(0, Mathf.PI * 2f), d = U.R(2f, 18f);
                    fx.Puff(U.OnGround(shroomSpot.x + Mathf.Cos(a) * d, shroomSpot.z + Mathf.Sin(a) * d, U.R(0.5f, 4f)), U.Chance(0.5f) ? DB.Hex(0xc9a0ff) : DB.Hex(0x9ff0e0), 0.25f, 3f, new Vector3(U.R(-0.3f, 0.3f), U.R(0.6f, 1.2f), U.R(-0.3f, 0.3f)), 1.2f);
                }
            }
        }

        // 얼음 동굴 입구 안: 산소가 닳지 않고 천천히 참. 맞으면 true
        bool SpotO2(Miner p, float dt)
        {
            if (iceSpot == null || p.room != null) return false;
            if (U.DistXZ(p.pos, new Vector3(iceSpot.x, 0, iceSpot.z)) > IceZoneR) return false;
            p.o2 = Mathf.Min(100f, p.o2 + IceO2Rate * dt);
            return true;
        }

        // ---------- 탐사 (E) ----------
        public void Explore(Miner p, Spot sp)
        {
            if (sp.cd > 0f) { if (p == me) Toast(sp.name + ": 누가 이미 뒤졌어요. " + Mathf.CeilToInt(sp.cd) + "초 뒤 다시", 1); return; }
            sp.cd = Cfg.SpotCooldown;
            if (p == me && Net.IsClientOnly) Net.I.SendExplore(spots.IndexOf(sp)); // 방장 쪽 쿨타임도 걸기
            var got = new List<string>();
            System.Action<string, int> give = (k, n) => { int t = p.AddOre(k, n); if (t > 0) got.Add(DB.Ore(k).name + " " + t); };
            string extra = null;
            switch (sp.id)
            {
                case "wreck":
                    {
                        int c = U.RI(15, 35) * 10; p.coins += c; p.roundEarn += c; got.Add(c + "코인");
                        if (U.Chance(0.35f)) { p.targets++; got.Add("타겟 심볼"); }
                        break;
                    }
                case "ice": give("sap", U.RI(1, 3)); give("ag", U.RI(1, 2)); break;
                case "ruin":
                    if (U.Chance(0.5f)) give("rare", 1);
                    if (U.Chance(0.3f)) give("dia", 1);
                    give("au", U.RI(1, 2));
                    if (p == me)
                    {
                        meteorIntel = true;
                        Vector2 m = PeekMeteor();
                        extra = "예언: 다음 유성은 마을에서 " + Dir8(m.x, m.y) + " 약 " + Mathf.RoundToInt(m.magnitude) + "m (지도에 표시, 나만 보임)";
                    }
                    break;
                case "geyser": give("ag", U.RI(1, 3)); if (U.Chance(0.25f)) give("sap", 1); break;
                case "vein": give("au", U.RI(2, 4)); give("eme", U.RI(0, 2)); break;
                default:
                    give(U.Pick(new[] { "cu", "ag", "au", "sap" }), U.RI(2, 4));
                    if (U.Chance(0.4f)) { p.o2 = Mathf.Min(100f, p.o2 + 40f); got.Add("산소 +40"); }
                    break;
            }
            ExploreBonus(p, got);
            if (p == me)
            {
                Sfx.Win();
                Toast(sp.name + " 탐사: " + (got.Count > 0 ? string.Join(", ", got) : "가방이 꽉 차서 못 담음"), 2);
                if (extra != null) Toast(extra, 2);
            }
            for (int i = 0; i < 10; i++) fx.Puff(U.OnGround(sp.x, sp.z, 2f), DB.Hex(0xffe066), 0.4f, 1f, new Vector3(U.R(-4, 4), U.R(3, 8), U.R(-4, 4)));
        }
    }
}
