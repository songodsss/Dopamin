using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    public class Inter
    {
        public Vector3 p;
        public float r;
        public System.Func<string> text;
        public System.Action act;
    }

    public class Label
    {
        public System.Func<Vector3> pos;
        public System.Func<string> text;
        public float maxD;
        public bool me;
        public System.Func<float> hp; // 0~100, 기지 체력바
    }

    public partial class Game
    {
        public readonly List<Vector3> colls = new List<Vector3>(); // (x, z, 반지름)
        public readonly List<Inter> inters = new List<Inter>();
        public readonly List<Label> labels = new List<Label>();
        public readonly List<System.Action<float>> anim = new List<System.Action<float>>();
        public Inter nearInter;
        Transform world;

        public static readonly Vector3[] Sites =
        {
            new Vector3(0, 0, -30),  // 광산
            new Vector3(17, 0, -24), // 상인
            new Vector3(30, 0, 4),   // 연구소
            new Vector3(-30, 0, 4),  // 발사대
            new Vector3(0, 0, 30),   // 베팅 라운지
        };
        public Vector3 padPos;

        static readonly Vector2[] BasePos = { new Vector2(33, 26), new Vector2(-33, 26), new Vector2(-33, -22), new Vector2(33, -16), new Vector2(18, 40), new Vector2(-18, 40) };
        // 판마다 기지 자리 섞기 (유저 2026-12-12: 혼자 하면 매번 같은 자리). BuildWorld 에서 섞음 → 온라인은 같은 씨앗이라 모두 똑같이 섞임
        int[] baseSlot = { 0, 1, 2, 3, 4, 5 };

        public readonly List<Spot> spots = new List<Spot>
        {
            new Spot("wreck", L.T("우주선 잔해"), 0.4f, 110),
            new Spot("ice", L.T("얼음 동굴"), 1.5f, 150),
            new Spot("ruin", L.T("고대 유적"), 2.6f, 120),
            new Spot("geyser", L.T("간헐천"), 3.6f, 95),
            new Spot("vein", L.T("노천 광맥"), 4.6f, 140),
            new Spot("shroomf", L.T("버섯 숲"), 5.6f, 115),
        };

        static float FaceCenter(float x, float z) { return Mathf.Atan2(-x, -z) * Mathf.Rad2Deg; }

        Transform Place(GameObject g, float x, float z, float rotY)
        {
            g.transform.SetParent(world, false);
            g.transform.position = U.OnGround(x, z);
            g.transform.rotation = Quaternion.Euler(0, rotY, 0);
            return g.transform;
        }

        Transform NewGroup(string n) { var g = new GameObject(n); g.transform.SetParent(world, false); return g.transform; }

        // 건물 앞쪽(+Z)으로 dist 만큼 떨어진 지점
        static Vector3 Front(Vector3 site, float rotY, float dist)
        {
            Vector3 f = Quaternion.Euler(0, rotY, 0) * Vector3.forward * dist;
            return new Vector3(site.x + f.x, 0, site.z + f.z);
        }

        void AddInter(Vector3 p, float r, System.Func<string> text, System.Action act)
        {
            inters.Add(new Inter { p = p, r = r, text = text, act = act });
        }

        void AddLabel(string text, Vector3 pos, float maxD = 140f)
        {
            labels.Add(new Label { pos = () => pos, text = () => text, maxD = maxD });
        }

        void BuildWorld()
        {
            world = new GameObject("World").transform;
            U.Shuffle(baseSlot); // 맨 먼저 (온라인: 씨앗 바로 다음이라 모든 컴퓨터가 같은 결과)
            Land.Setup(spots);
            BuildSky();
            BuildTerrain();
            BuildBuildings();
            BuildSpots();
            BuildRocks();
            for (int i = 0; i < 45; i++) SpawnNode(null);
            BuildRegions(); // 지역 테마 소품 + 지역 파밍거리 (Regions.cs)
            BuildHomeShowcase();
            TrimSmallShadows();
        }

        // 최적화: 아주 작은 소품(조약돌, 버섯 점, 보석 조각, 볼트…)은 그림자가 거의 안 보이는데
        // 그림자 지도에 하나하나 다시 그려야 해서 그림자를 끔. 50cm 넘는 건 그대로
        void TrimSmallShadows()
        {
            foreach (var r in world.GetComponentsInChildren<MeshRenderer>(false))
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On && r.bounds.size.magnitude < 0.5f)
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildSky()
        {
            var mesh = new Mesh();
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            var v = src.vertices;
            var cols = new Color[v.Length];
            Color top = DB.Hex(0x14112a), mid = DB.Hex(0x3b2a6b), hor = DB.Hex(0xc8786c);
            for (int i = 0; i < v.Length; i++)
            {
                float y = v[i].y / 0.5f;
                cols[i] = y > 0.25f ? Color.Lerp(mid, top, Mathf.Clamp01((y - 0.25f) / 0.6f)) : Color.Lerp(hor, mid, Mathf.Clamp01((y + 0.02f) / 0.27f));
            }
            mesh.vertices = v; mesh.triangles = src.triangles; mesh.colors = cols;
            var g = new GameObject("Sky");
            g.transform.SetParent(world, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(Toon.SkyShader != null ? Toon.SkyShader : Toon.Shader);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            g.transform.localScale = Vector3.one * 1400f;
            skyDome = g.transform;
            // 하늘의 큰 행성
            var pl = Toon.Prim(PrimitiveType.Sphere, world, new Vector3(-260, 260, -480), Vector3.one * 140f, DB.Hex(0x7a8cff), 0f, DB.Hex(0x3a3a80));
            pl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildTerrain()
        {
            const float SZ = 460f;
            const int N = 480; // 지역 바닥 무늬(얼음 판, 돌판, 용암 판)가 계단처럼 안 보이게 300 → 480
            var verts = new Vector3[(N + 1) * (N + 1)];
            var cols = new Color[verts.Length];
            Color lo = DB.Hex(0x6e3a3e), hi = DB.Hex(0xd98f5c), plaza = DB.Hex(0x9c6a62);
            Color rock = DB.Hex(0x5a3036), sand = DB.Hex(0xe8a86c), pit = DB.Hex(0x4e2a34);
            const float cell = SZ / N;
            var hs = new float[verts.Length];
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                    hs[j * (N + 1) + i] = U.H(-SZ / 2 + cell * i, -SZ / 2 + cell * j);
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float x = -SZ / 2 + cell * i, z = -SZ / 2 + cell * j;
                    int idx = j * (N + 1) + i;
                    float h = hs[idx], r = Mathf.Sqrt(x * x + z * z);
                    float gx = hs[j * (N + 1) + Mathf.Min(N, i + 1)] - hs[j * (N + 1) + Mathf.Max(0, i - 1)];
                    float gz = hs[Mathf.Min(N, j + 1) * (N + 1) + i] - hs[Mathf.Max(0, j - 1) * (N + 1) + i];
                    float sl = Mathf.Sqrt(gx * gx + gz * gz) / (2f * cell); // 경사
                    verts[idx] = new Vector3(x, h, z);
                    Color c = Color.Lerp(lo, hi, Mathf.Clamp01((h + 8f) / 38f));
                    c = Color.Lerp(c, sand, (1f - U.Sstep(0.08f, 0.3f, sl)) * U.Sstep(8f, 22f, h) * 0.5f); // 평평한 언덕 꼭대기는 모래빛
                    c = Color.Lerp(c, rock, U.Sstep(0.5f, 1.25f, sl) * 0.85f);                            // 가파른 비탈은 바위색
                    c *= 1f + Mathf.Sin(x * 0.9f) * Mathf.Sin(z * 0.8f) * 0.04f;
                    c = TerrainTint(x, z, c, pit);
                    c = RegionTint(x, z, h, sl, c); // 지역 테마 바닥 (Regions.cs)
                    c = Color.Lerp(c, plaza, 1f - U.Sstep(Cfg.VillageR - 10f, Cfg.VillageR + 4f, r));
                    c.a = Region.Glow(x, z); // 용암 틈/줄기는 빛남 (정점 알파 → DopaminToon)
                    cols[idx] = c;
                }
            // 땅을 8×8 조각으로 나눠 만듦 (최적화). 한 덩어리(16만 정점)면 화면에 조금만 보여도 통째로 그리고,
            // 그림자·드릴 불빛이 닿을 때마다 또 통째로 그렸음. 조각이면 보이는/닿는 조각만 그림.
            // 법선은 전체 높이로 한 번에 계산해서 조각 사이 이음매가 안 보이게 함
            var nrm = new Vector3[verts.Length];
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float hx = hs[j * (N + 1) + Mathf.Min(N, i + 1)] - hs[j * (N + 1) + Mathf.Max(0, i - 1)];
                    float hz = hs[Mathf.Min(N, j + 1) * (N + 1) + i] - hs[Mathf.Max(0, j - 1) * (N + 1) + i];
                    float sx = (Mathf.Min(N, i + 1) - Mathf.Max(0, i - 1)) * cell, sz = (Mathf.Min(N, j + 1) - Mathf.Max(0, j - 1)) * cell;
                    nrm[j * (N + 1) + i] = new Vector3(-hx / sx, 1f, -hz / sz).normalized;
                }
            const int CH = 8, CN = N / CH; // 조각 하나 = 50×50 칸
            var root = new GameObject("Terrain");
            root.transform.SetParent(world, false);
            var tmat = Toon.Mat(Color.white, 0f, null, true);
            for (int cj = 0; cj < CH; cj++)
                for (int ci = 0; ci < CH; ci++)
                {
                    var cv = new Vector3[(CN + 1) * (CN + 1)];
                    var cc = new Color[cv.Length];
                    var cnm = new Vector3[cv.Length];
                    for (int j = 0; j <= CN; j++)
                        for (int i = 0; i <= CN; i++)
                        {
                            int src = (cj * CN + j) * (N + 1) + ci * CN + i, dst = j * (CN + 1) + i;
                            cv[dst] = verts[src]; cc[dst] = cols[src]; cnm[dst] = nrm[src];
                        }
                    var ct = new int[CN * CN * 6];
                    int t = 0;
                    for (int j = 0; j < CN; j++)
                        for (int i = 0; i < CN; i++)
                        {
                            int a = j * (CN + 1) + i, b = a + 1, c = a + CN + 1, d = c + 1;
                            ct[t++] = a; ct[t++] = c; ct[t++] = b;
                            ct[t++] = b; ct[t++] = c; ct[t++] = d;
                        }
                    var mesh = new Mesh { name = "Terrain_" + ci + "_" + cj };
                    mesh.vertices = cv; mesh.colors = cc; mesh.normals = cnm; mesh.triangles = ct;
                    mesh.RecalculateBounds();
                    var g = new GameObject(mesh.name);
                    g.transform.SetParent(root.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = g.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = tmat;
                    mr.receiveShadows = true;
                }
        }

        // 운석 구덩이 바닥은 어둡게 (탐사지점 주변 지역 색은 Regions.cs RegionTint)
        Color TerrainTint(float x, float z, Color c, Color pit)
        {
            foreach (var f in Land.Features)
            {
                if (f.kind != Land.Kind.Crater) continue;
                float d = Mathf.Sqrt((x - f.x) * (x - f.x) + (z - f.z) * (z - f.z)) / f.r;
                if (d < 1.3f) c = Color.Lerp(c, pit, (1f - U.Sstep(0.3f, 0.95f, d)) * 0.7f);
            }
            return c;
        }

        // ---------- 건물: glb가 있으면 쓰고, 없으면 기본 도형 ----------
        GameObject ModelOr(string model, System.Action<Transform> fallback, string name)
        {
            var g = ModelLib.Spawn(model);
            if (g != null) return g;
            var t = new GameObject(name).transform;
            fallback(t);
            return t.gameObject;
        }

        void BuildBuildings()
        {
            var doors = new Vector3[5];
            // 광산 (슬롯 드릴)
            {
                var s = Sites[0];
                var g = ModelOr("mine_slot_drills", t =>
                {
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0, -5), new Vector3(24, 12, 16), DB.Hex(0x8a5a4a));
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(3.5f, 1.8f, 5.5f), new Vector3(3.2f, 3.6f, 1.6f), DB.Hex(0xe8505b));
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(-6, 4, 3), new Vector3(1, 4, 1), DB.Hex(0x9aa0b5));
                }, "Mine");
                Place(g, s.x, s.z, 0);
                colls.Add(new Vector3(s.x, s.z, 11.5f)); AddOccluder(g);
                doors[0] = new Vector3(s.x, 0, s.z + 13f);
                AddLabel(L.T("광산"), U.OnGround(s.x, s.z, 12f));
            }
            // 상인
            {
                var s = Sites[1]; float rot = FaceCenter(s.x, s.z);
                var g = ModelOr("merchant", t =>
                {
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.8f, 0), new Vector3(6, 1.6f, 2.2f), DB.Hex(0x9b6b4a));
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 4.3f, 0), new Vector3(6.4f, 0.2f, 3), DB.Hex(0x3fb8a8));
                    Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.8f, -1.5f), Vector3.one * 1.8f, DB.Hex(0xffe0a0));
                }, "Merchant");
                Place(g, s.x, s.z, rot);
                colls.Add(new Vector3(s.x, s.z, 4f)); AddOccluder(g);
                doors[1] = Front(s, rot, 5f);
                AddLabel(L.T("상인 · 모선 보급관"), U.OnGround(s.x, s.z, 12.5f));
            }
            // 연구소 (가챠)
            {
                var s = Sites[2]; float rot = FaceCenter(s.x, s.z);
                var g = ModelOr("lab_gacha", t =>
                {
                    Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(12, 10, 12), DB.Hex(0xe6e9f5));
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(3.5f, 0.8f, 6.5f), new Vector3(2, 0.8f, 2), DB.Hex(0xff7eb6));
                }, "Lab");
                Place(g, s.x, s.z, rot);
                colls.Add(new Vector3(s.x, s.z, 6.2f)); AddOccluder(g);
                doors[2] = Front(s, rot, 8.5f);
                AddLabel(L.T("연구소 · 모선 과학팀"), U.OnGround(s.x, s.z, 14f));
            }
            // 발사대
            {
                var s = Sites[3]; float rot = FaceCenter(s.x, s.z);
                var g = ModelOr("launch_pad", t =>
                {
                    Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.4f, 0), new Vector3(10, 0.4f, 10), DB.Hex(0x6b6f7d));
                    Toon.Prim(PrimitiveType.Capsule, t, new Vector3(0, 3, 0), new Vector3(1.2f, 2.5f, 1.2f), DB.Hex(0xf4f0ff));
                }, "LaunchPad");
                Place(g, s.x, s.z, rot);
                padPos = U.OnGround(s.x, s.z, 2f);
                colls.Add(new Vector3(s.x, s.z, 5.6f)); AddOccluder(g);
                doors[3] = Front(s, rot, 8.5f);
                AddLabel(L.T("발사대"), U.OnGround(s.x, s.z, 14.5f));
            }
            // 베팅 라운지
            {
                var s = Sites[4]; float rot = FaceCenter(s.x, s.z);
                var g = ModelOr("betting_lounge", t =>
                {
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.5f, 0), new Vector3(11, 5, 7), DB.Hex(0x3a2f70));
                    Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 5.3f, 0), new Vector3(12, 0.6f, 8), DB.Hex(0xffc93c));
                }, "Lounge");
                Place(g, s.x, s.z, rot);
                colls.Add(new Vector3(s.x, s.z, 5.8f)); AddOccluder(g);
                doors[4] = Front(s, rot, 6.5f);
                AddLabel(L.T("베팅 라운지"), U.OnGround(s.x, s.z, 12f));
            }
            // 장식: 광장, 통신탑
            var plaza = ModelLib.Spawn("spawn_plaza");
            if (plaza != null) { Place(plaza, 0, 0, 0); colls.Add(new Vector3(0, 0, 3f)); AddOccluder(plaza); }
            var tower = ModelLib.Spawn("comm_tower");
            if (tower != null) { Place(tower, -10, -40, 30); colls.Add(new Vector3(-10, -40, 2.5f)); AddOccluder(tower); }
            BuildInteriors(doors[0], doors[1], doors[2], doors[3], doors[4]);
            BuildIceArena(); // 하프타임 얼음판 경기장 = 방 번호 5 (Halftime.cs)
        }

        BaseSite BuildBase(int i, Color color)
        {
            Vector2 bp = BasePos[baseSlot[i]];
            float rot = FaceCenter(bp.x, bp.y);
            var g = ModelOr("base_p" + (i + 1), t =>
            {
                Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(6.8f, 6.8f, 6.8f), DB.Hex(0xf4f0ff));
                Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.35f, 0), new Vector3(7, 0.35f, 7), color);
                Toon.Prim(PrimitiveType.Capsule, t, new Vector3(3.8f, 1.3f, 1f), new Vector3(1.6f, 1.6f, 1.6f), DB.Hex(0x6fd6ff));
            }, "Base" + i);
            var tr = Place(g, bp.x, bp.y, rot);
            // 모델의 "pc_" 부분(띠, 지붕, 문틀, 깃발)을 이 플레이어 색으로 칠함
            Transform flagPivot = null;
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("pc_"))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = Toon.Mat(color, 0f, null);
                }
                if (t.name == "flag_pivot") flagPivot = t;
            }
            if (flagPivot != null)
            {
                var fp = flagPivot;
                var baseRot = fp.localRotation;
                anim.Add(tt => fp.localRotation = baseRot * Quaternion.Euler(0, Mathf.Sin(tt * 3f + i) * 18f, 0));
            }
            else
            {
                // 모델이 없을 때: 내 색 깃발
                Toon.Prim(PrimitiveType.Cylinder, tr, new Vector3(-2.8f, 2.6f, -1.5f), new Vector3(0.14f, 2.6f, 0.14f), DB.Hex(0xcccccc), 0.02f);
                var flag = Toon.Prim(PrimitiveType.Cube, tr, new Vector3(-2f, 4.6f, -1.5f), new Vector3(1.6f, 1f, 0.05f), color, 0.02f);
                anim.Add(tt => flag.transform.localRotation = Quaternion.Euler(0, Mathf.Sin(tt * 3f + i) * 18f, 0));
            }
            colls.Add(new Vector3(bp.x, bp.y, 3.6f));
            AddOccluder(g);
            var site = new BaseSite { idx = i, pos = tr.position, tr = tr };
            anim.Add(tt => { if (site.anim != null && site.cos != null) site.anim(tt); }); // 꾸미기 기지 디자인 움직임
            return site;
        }

        void BuildRocks()
        {
            var t = NewGroup("Rocks");
            Color a = DB.Hex(0xa86a4a), b = DB.Hex(0x8a5a4a);
            for (int i = 0; i < 170; i++)
            {
                float ang = U.R(0, Mathf.PI * 2f);
                float d = i < 25 ? U.R(Cfg.VillageR - 6f, Cfg.VillageR + 6f) : U.R(Cfg.VillageR + 10f, Cfg.WorldR - 8f);
                float x = Mathf.Cos(ang) * d, z = Mathf.Sin(ang) * d;
                bool nearSpot = false;
                foreach (var s in spots) if (Mathf.Sqrt((s.x - x) * (s.x - x) + (s.z - z) * (s.z - z)) < 14f) nearSpot = true;
                if (nearSpot) continue;
                float sc = U.Chance(0.15f) ? U.R(2, 4) : U.R(0.3f, 1.4f);
                var r = Toon.Prim(PrimitiveType.Cube, t, U.OnGround(x, z, sc * 0.2f), new Vector3(sc * 1.6f, sc * 1.2f, sc * 1.4f), U.Chance(0.5f) ? a : b, 0.06f);
                r.transform.rotation = Quaternion.Euler(U.R(0, 60), U.R(0, 360), U.R(0, 60));
                if (sc > 1.5f) { colls.Add(new Vector3(x, z, sc * 0.9f)); AddOccluder(r); }
            }
        }

        // ---------- 시작 ----------
        public string[] pickIds;
        public bool rerolled;
        public int botCount = 3; // 시작 화면에서 1~5

        void PickStartRaces()
        {
            var ids = new List<string>();
            foreach (var r in DB.Races) ids.Add(r.id);
            U.Shuffle(ids);
            pickIds = new[] { ids[0], ids[1] };
        }

        public void Reroll()
        {
            if (rerolled) return;
            rerolled = true;
            var ids = new List<string>();
            foreach (var r in DB.Races) if (r.id != pickIds[0] && r.id != pickIds[1]) ids.Add(r.id);
            U.Shuffle(ids);
            pickIds = new[] { ids[0], ids[1] };
        }

        Miner MakePlayer(string raceId, bool isBot, int baseIdx)
        {
            var race = DB.Race(raceId);
            var p = new Miner { race = race, isBot = isBot, name = isBot ? race.name : L.T("나") };
            p.cap = Cfg.BagCap;
            if (raceId == "jelly") p.cap = Mathf.RoundToInt(p.cap * Abil.JellyBag);
            if (raceId == "ghost") p.cap = Mathf.RoundToInt(p.cap * Abil.GhostBag);
            p.site = BuildBase(baseIdx, race.col);
            p.tr = new GameObject(p.name).transform;
            p.vis = new CharVisual(race, p.tr);
            p.pos = HomeSpot(p, 16f);
            var pp = p;
            labels.Add(new Label { pos = () => pp.pos + Vector3.up * 2.6f, text = () => pp.dead ? null : CosName(pp), maxD = 160f, me = !isBot });
            labels.Add(new Label { pos = () => pp.site.pos + Vector3.up * 6f, text = () => (pp == me ? L.T("내 기지") : pp.name + L.T(" 기지")) + (pp.dead ? L.T(" (파괴됨)") : " " + pp.baseHP), maxD = 140f, hp = () => pp.baseHP * 100f / Cfg.BaseHP });
            players.Add(p);
            return p;
        }

        public void StartGame(string raceId)
        {
            ClearHomeShowcase();
            me = MakePlayer(raceId, false, 0);
            var others = new List<string>();
            foreach (var r in DB.Races) if (r.id != raceId) others.Add(r.id);
            U.Shuffle(others);
            for (int i = 0; i < botCount; i++) MakePlayer(others[i], true, i + 1);
            BeginMatch();
            LaunchBegin(); // 혼자 하기도 모선에서 기지 우주선 타고 출발 (LaunchSeq.cs)
        }

        // 혼자/온라인 공통: 판 시작
        void BeginMatch()
        {
            camYaw = Mathf.Atan2(me.pos.x, me.pos.z);
            started = true; paused = false;
            meteorAt = U.R(30f, 60f);
            CosSetupMatch(); // 꾸미기: 모자/얼굴/스킨/기지 색/깃발
            Toast(L.T("적응 테스트 시작! 상대 기지를 전부 부수고 끝까지 버티면 정착권 획득"), 2);
            var rsum = Rules.Summary(); if (rsum != null) Toast(rsum, 0); // 방 규칙이 기본이 아니면 알려 줌 (Rules.cs)
            Sfx.Win();
            Toast(me.race.name + L.T("으로 변신 완료! 능력: ") + me.race.abil, 2);
            Toast(L.T("광산에서 슬롯을 돌려 광석을 캐 보세요 (E)"));
            HtBegin(); // 하프타임 (Halftime.cs)
            LuckBegin(); // 운빨 이벤트 (Luck.cs). 방장만 쓰는 Random 이 있어서 맨 끝에
        }
    }
}
