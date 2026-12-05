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

        public readonly List<Spot> spots = new List<Spot>
        {
            new Spot("wreck", "우주선 잔해", 0.4f, 110),
            new Spot("ice", "얼음 동굴", 1.5f, 150),
            new Spot("ruin", "고대 유적", 2.6f, 120),
            new Spot("geyser", "간헐천", 3.6f, 95),
            new Spot("vein", "노천 광맥", 4.6f, 140),
            new Spot("shroomf", "버섯 숲", 5.6f, 115),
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
            BuildSky();
            BuildTerrain();
            BuildBuildings();
            BuildSpots();
            BuildRocks();
            for (int i = 0; i < 45; i++) SpawnNode(null);
            BuildHomeShowcase();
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
            const int N = 230;
            var verts = new Vector3[(N + 1) * (N + 1)];
            var cols = new Color[verts.Length];
            var tris = new int[N * N * 6];
            Color lo = DB.Hex(0x6e3a3e), hi = DB.Hex(0xd98f5c), plaza = DB.Hex(0x9c6a62);
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float x = -SZ / 2 + SZ * i / N, z = -SZ / 2 + SZ * j / N;
                    float h = U.H(x, z), r = Mathf.Sqrt(x * x + z * z);
                    int idx = j * (N + 1) + i;
                    verts[idx] = new Vector3(x, h, z);
                    Color c = Color.Lerp(lo, hi, Mathf.Clamp01((h + 6f) / 22f));
                    c *= 1f + Mathf.Sin(x * 0.9f) * Mathf.Sin(z * 0.8f) * 0.04f;
                    c = Color.Lerp(c, plaza, 1f - U.Sstep(Cfg.VillageR - 10f, Cfg.VillageR + 4f, r));
                    c.a = 1f;
                    cols[idx] = c;
                }
            int t = 0;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * (N + 1) + i, b = a + 1, c = a + N + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts; mesh.colors = cols; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject("Terrain");
            g.transform.SetParent(world, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Toon.Mat(Color.white, 0f, null, true);
            mr.receiveShadows = true;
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
                colls.Add(new Vector3(s.x, s.z, 11.5f));
                doors[0] = new Vector3(s.x, 0, s.z + 13f);
                AddLabel("광산", U.OnGround(s.x, s.z, 12f));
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
                colls.Add(new Vector3(s.x, s.z, 4f));
                doors[1] = Front(s, rot, 5f);
                AddLabel("상인", U.OnGround(s.x, s.z, 12.5f));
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
                colls.Add(new Vector3(s.x, s.z, 6.2f));
                doors[2] = Front(s, rot, 8.5f);
                AddLabel("연구소", U.OnGround(s.x, s.z, 14f));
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
                colls.Add(new Vector3(s.x, s.z, 5.6f));
                doors[3] = Front(s, rot, 8.5f);
                AddLabel("발사대", U.OnGround(s.x, s.z, 14.5f));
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
                colls.Add(new Vector3(s.x, s.z, 5.8f));
                doors[4] = Front(s, rot, 6.5f);
                AddLabel("베팅 라운지", U.OnGround(s.x, s.z, 12f));
            }
            // 장식: 광장, 통신탑
            var plaza = ModelLib.Spawn("spawn_plaza");
            if (plaza != null) { Place(plaza, 0, 0, 0); colls.Add(new Vector3(0, 0, 3f)); }
            var tower = ModelLib.Spawn("comm_tower");
            if (tower != null) { Place(tower, -10, -40, 30); colls.Add(new Vector3(-10, -40, 2.5f)); }
            BuildInteriors(doors[0], doors[1], doors[2], doors[3], doors[4]);
        }

        BaseSite BuildBase(int i, Color color)
        {
            Vector2 bp = BasePos[i];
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
            return new BaseSite { idx = i, pos = tr.position, tr = tr };
        }

        void BuildSpots()
        {
            foreach (var sp in spots)
            {
                var t = NewGroup("Spot_" + sp.id);
                switch (sp.id)
                {
                    case "wreck":
                        { var h = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 2, 0), new Vector3(5, 7, 5), DB.Hex(0x9aa0b5)); h.transform.localRotation = Quaternion.Euler(10, 0, 75); }
                        Toon.Prim(PrimitiveType.Sphere, t, new Vector3(7.5f, 3.2f, 0), new Vector3(4, 4, 4), DB.Hex(0xe8505b));
                        break;
                    case "ice":
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i / 9f * Mathf.PI * 2f, hh = U.R(4, 10);
                            var c = Toon.Prim(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 5f, hh / 2f, Mathf.Sin(a) * 5f), new Vector3(U.R(1, 2), hh, U.R(1, 2)), DB.Hex(0xbff6ff), 0.05f, DB.Hex(0x1a4a5a));
                            c.transform.localRotation = Quaternion.Euler(U.R(-15, 15), U.R(0, 90), U.R(-15, 15));
                        }
                        break;
                    case "ruin":
                        for (int i = 0; i < 7; i++)
                        {
                            float a = i / 7f * Mathf.PI * 2f, hh = U.R(3, 8);
                            Toon.Prim(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 6f, hh / 2f, Mathf.Sin(a) * 6f), new Vector3(1.4f, hh, 1.4f), DB.Hex(0xb8a48a));
                        }
                        {
                            var core = Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 3, 0), Vector3.one * 1.6f, DB.Hex(0xff8cf0), 0.03f, DB.Hex(0x6a1a5a));
                            anim.Add(tt => { core.transform.localRotation = Quaternion.Euler(45, tt * 60f, 45); core.transform.localPosition = new Vector3(0, 3 + Mathf.Sin(tt * 2f) * 0.4f, 0); });
                        }
                        break;
                    case "geyser":
                        {
                            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.1f, 0), new Vector3(8, 0.1f, 8), DB.Hex(0x6fd6ff), 0f, DB.Hex(0x205060));
                            var jet = Toon.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(1.4f, 1, 1.4f), DB.Hex(0xe6fbff), 0f, DB.Hex(0x8090a0));
                            anim.Add(tt => { float k = Mathf.Max(0f, Mathf.Sin(tt * 0.8f)); float hgt = 0.1f + k * 7f; jet.transform.localScale = new Vector3(1.4f, hgt, 1.4f); jet.transform.localPosition = new Vector3(0, hgt, 0); });
                        }
                        break;
                    case "vein":
                        Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0, -5), new Vector3(8, 6, 7), DB.Hex(0x7a4a3a));
                        for (int i = 0; i < 10; i++)
                        {
                            var o = Toon.Prim(PrimitiveType.Cube, t, new Vector3(U.R(-5, 5), U.R(0.3f, 2), U.R(-5, 5)), Vector3.one * U.R(0.7f, 1.6f), U.Pick(new[] { DB.Hex(0xffcf3a), DB.Hex(0x2ee07a), DB.Hex(0x3a6bff) }), 0.04f, DB.Hex(0x332200));
                            o.transform.localRotation = Quaternion.Euler(U.R(0, 90), U.R(0, 90), 45);
                        }
                        break;
                    default:
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i / 8f * Mathf.PI * 2f, hh = U.R(2, 6), d = U.R(3, 7), cr = U.R(3, 6);
                            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(Mathf.Cos(a) * d, hh / 2f, Mathf.Sin(a) * d), new Vector3(0.9f, hh / 2f, 0.9f), DB.Hex(0xf3e3c3));
                            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * d, hh, Mathf.Sin(a) * d), new Vector3(cr, cr * 0.5f, cr), U.Pick(new[] { DB.Hex(0xe8505b), DB.Hex(0x9b6bff), DB.Hex(0x3fb8a8) }));
                        }
                        break;
                }
                t.position = U.OnGround(sp.x, sp.z);
                t.rotation = Quaternion.Euler(0, U.R(0, 360), 0);
                colls.Add(new Vector3(sp.x, sp.z, sp.id == "wreck" ? 4f : 3f));
                var spot = sp;
                labels.Add(new Label { pos = () => U.OnGround(spot.x, spot.z, 11f), text = () => spot.name, maxD = 400f });
                AddInter(new Vector3(sp.x, 0, sp.z), 9f, () => spot.cd > 0f ? spot.name + " — 다시 탐사 가능까지 " + Mathf.CeilToInt(spot.cd) + "초" : spot.name + " 탐사하기", () => StartExplore(spot)); // 시간이 걸림, 탐사 삽을 들면 빠름
            }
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
                if (sc > 1.5f) colls.Add(new Vector3(x, z, sc * 0.9f));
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
            var p = new Miner { race = race, isBot = isBot, name = isBot ? race.name : "나" };
            p.cap = Cfg.BagCap;
            if (raceId == "jelly") p.cap = Mathf.RoundToInt(p.cap * 1.5f);
            if (raceId == "ghost") p.cap = Mathf.RoundToInt(p.cap * 0.7f);
            p.site = BuildBase(baseIdx, race.col);
            p.tr = new GameObject(p.name).transform;
            p.vis = new CharVisual(race, p.tr);
            p.pos = HomeSpot(p, 16f);
            var pp = p;
            labels.Add(new Label { pos = () => pp.pos + Vector3.up * 2.6f, text = () => pp.dead ? null : CosName(pp), maxD = 160f, me = !isBot });
            labels.Add(new Label { pos = () => pp.site.pos + Vector3.up * 6f, text = () => (pp == me ? "내 기지" : pp.name + " 기지") + (pp.dead ? " (파괴됨)" : " " + pp.baseHP), maxD = 140f, hp = () => pp.baseHP * 100f / Cfg.BaseHP });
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
        }

        // 혼자/온라인 공통: 판 시작
        void BeginMatch()
        {
            camYaw = Mathf.Atan2(me.pos.x, me.pos.z);
            started = true; paused = false;
            meteorAt = U.R(30f, 60f);
            CosSetupMatch(); // 꾸미기: 모자/얼굴/스킨/기지 색/깃발
            // 내 기지 수리
            AddInter(HomeSpot(me, 5f), 4f, () => me.baseHP >= Cfg.BaseHP ? "기지 체력 가득 (" + me.baseHP + ")" : gameT - me.lastRepair < Cfg.RepairCool ? "수리 준비 중… " + Mathf.CeilToInt(Cfg.RepairCool - (gameT - me.lastRepair)) + "초" : "기지 수리 (" + Cfg.RepairCost + "코인, 체력 +" + Cfg.RepairHP + ")", () => { if (!TryRepair(me) && me.coins < Cfg.RepairCost) Toast("코인이 모자라요", 1); });
            Toast("상대 기지를 미사일로 전부 부수면 승리! 시간제한 없음", 2);
            Sfx.Win();
            Toast(me.race.name + "로 시작! 능력: " + me.race.abil, 2);
            Toast("광산에서 슬롯을 돌려 광석을 캐 보세요 (E)");
        }
    }
}
