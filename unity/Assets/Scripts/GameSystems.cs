using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    public partial class Game
    {
        // ---------- 토스트 ----------
        public class ToastMsg { public string text; public float t; public int kind; } // kind 0 보통, 1 경고, 2 금색
        public readonly List<ToastMsg> toasts = new List<ToastMsg>();
        public void Toast(string s, int kind = 0)
        {
            toasts.Add(new ToastMsg { text = s, t = 3.6f, kind = kind });
            while (toasts.Count > 5) toasts.RemoveAt(0);
        }

        // ---------- 황무지 광석 ----------
        public class Node { public Transform t; public string k; public bool alive; public float respawn, warnT; }
        readonly List<Node> nodes = new List<Node>();

        void SpawnNode(Node n)
        {
            float a = U.R(0, Mathf.PI * 2f), d = U.R(Cfg.VillageR + 12f, Cfg.WorldR - 14f);
            string k = U.WPick(new Dictionary<string, float> { { "cu", 45 }, { "ag", 30 }, { "au", 15 }, { "sap", 6 }, { "eme", 3 }, { "dia", 1 } });
            if (n == null)
            {
                n = new Node();
                nodes.Add(n);
            }
            if (n.t != null) Destroy(n.t.gameObject);
            var c = DB.Ore(k).col;
            n.t = Toon.Prim(PrimitiveType.Cube, world, Vector3.zero, Vector3.one * 0.7f, c, 0.04f, c * 0.35f).transform;
            n.t.position = U.OnGround(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.8f);
            n.k = k; n.alive = true; n.respawn = 0f;
        }

        void UpdateNodes(float dt)
        {
            foreach (var n in nodes)
            {
                if (!n.alive) { n.respawn -= dt; if (n.respawn <= 0f) SpawnNode(n); continue; }
                n.warnT -= dt;
                Vector3 np = n.t.position;
                n.t.rotation = Quaternion.Euler(45, T * 90f, 45);
                foreach (var p in players)
                {
                    float dx = p.pos.x - np.x, dz = p.pos.z - np.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (p.Is("planet") && d < 9f && d > 0.5f) { np.x += dx / d * 6f * dt; np.z += dz / d * 6f * dt; }
                    if (d < 1.6f)
                    {
                        if (p.AddOre(n.k, 1) > 0)
                        {
                            n.alive = false; n.respawn = 60f; n.t.gameObject.SetActive(false);
                            if (p == me) { Sfx.Pick(); Toast("+1 " + DB.Ore(n.k).name); }
                            break;
                        }
                        else if (p == me && n.warnT <= 0f) { n.warnT = 4f; Toast("가방이 꽉 찼어요. 상인에게 팔고 오세요", 1); }
                    }
                }
                np.y = U.H(np.x, np.z) + 0.8f + Mathf.Sin(T * 2f + np.x) * 0.15f;
                if (n.alive) n.t.position = np;
            }
        }

        // ---------- 탐사 ----------
        public void Explore(Miner p, Spot sp)
        {
            if (sp.cd > 0f) { if (p == me) Toast(sp.name + ": 누가 이미 뒤졌어요. " + Mathf.CeilToInt(sp.cd) + "초 뒤 다시", 1); return; }
            sp.cd = Cfg.SpotCooldown;
            var got = new List<string>();
            System.Action<string, int> give = (k, n) => { int t = p.AddOre(k, n); if (t > 0) got.Add(DB.Ore(k).name + " " + t); };
            switch (sp.id)
            {
                case "wreck":
                    {
                        int c = U.RI(15, 35) * 10; p.coins += c; p.roundEarn += c; got.Add(c + "코인");
                        if (U.Chance(0.35f)) { p.targets++; got.Add("타겟 심볼"); }
                        break;
                    }
                case "ice": give("sap", U.RI(1, 3)); give("ag", U.RI(1, 2)); break;
                case "ruin": if (U.Chance(0.5f)) give("rare", 1); if (U.Chance(0.3f)) give("dia", 1); give("au", U.RI(1, 2)); break;
                case "geyser": p.o2 = 100f; got.Add("산소 가득"); give("ag", U.RI(1, 3)); break;
                case "vein": give("au", U.RI(2, 4)); give("eme", U.RI(0, 2)); break;
                default:
                    give(U.Pick(new[] { "cu", "ag", "au", "sap" }), U.RI(2, 4));
                    if (U.Chance(0.3f)) { p.o2 = Mathf.Min(100f, p.o2 + 40f); got.Add("산소 +40"); }
                    break;
            }
            if (p == me) { Sfx.Win(); Toast(sp.name + " 탐사: " + (got.Count > 0 ? string.Join(", ", got) : "가방이 꽉 차서 못 담음"), 2); }
            for (int i = 0; i < 10; i++) fx.Puff(U.OnGround(sp.x, sp.z, 2f), DB.Hex(0xffe066), 0.4f, 1f, new Vector3(U.R(-4, 4), U.R(3, 8), U.R(-4, 4)));
        }

        // ---------- 불꽃 자국 ----------
        class Trail { public Transform t; public float life; }
        readonly List<Trail> trails = new List<Trail>();
        void AddTrail(Vector3 pos)
        {
            var g = Toon.Prim(PrimitiveType.Cylinder, world, U.OnGround(pos.x, pos.z, 0.08f), new Vector3(2.2f, 0.02f, 2.2f), DB.Hex(0xff7a2e), 0f, DB.Hex(0xff5a10));
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trails.Add(new Trail { t = g.transform, life = 4f });
            if (U.Chance(0.6f)) fx.Puff(pos + Vector3.up * 0.3f, DB.Hex(0xffc04d), 0.25f, 0.6f, Vector3.up * 3f);
        }
        void UpdateTrails(float dt)
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var tr = trails[i];
                tr.life -= dt;
                if (tr.life <= 0f) { Destroy(tr.t.gameObject); trails.RemoveAt(i); continue; }
                float s = 2.2f * Mathf.Min(1f, tr.life / 1.5f);
                tr.t.localScale = new Vector3(s, 0.02f, s);
                foreach (var p in players) if (p.onGround && U.DistXZ(p.pos, tr.t.position) < 1.4f) p.boost = 1.5f;
            }
        }

        // ---------- 유성 ----------
        public class Chunk { public Transform t; public int n; public bool big; public float warnT; }
        public readonly List<Chunk> chunks = new List<Chunk>();
        Transform meteorObj;
        Vector3 meteorFrom, meteorTo;
        float meteorT = -1f;
        const float MeteorDur = 6f;

        public void StartMeteor()
        {
            float a = U.R(0, Mathf.PI * 2f), d = U.R(75, 165);
            float tx = Mathf.Cos(a) * d, tz = Mathf.Sin(a) * d;
            var g = new GameObject("Meteor").transform;
            g.SetParent(world, false);
            Toon.Prim(PrimitiveType.Sphere, g, Vector3.zero, Vector3.one * 6f, DB.Hex(0x5a3a3a), 0.15f, DB.Hex(0x6a1a00));
            var glow = Toon.Prim(PrimitiveType.Sphere, g, Vector3.zero, Vector3.one * 8.5f, DB.Hex(0xff8a3a), 0f, DB.Hex(0xff6a1a));
            glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meteorFrom = new Vector3(tx + U.R(-120, 120), 260f, tz + U.R(-120, 120));
            meteorTo = U.OnGround(tx, tz);
            g.position = meteorFrom;
            meteorObj = g;
            meteorT = 0f;
            Toast("유성 낙하! 하늘을 봐요", 2);
            Sfx.Bad();
        }

        void UpdateMeteor(float dt)
        {
            if (meteorObj == null) return;
            meteorT += dt;
            float k = Mathf.Min(1f, meteorT / MeteorDur), e = k * k;
            meteorObj.position = Vector3.Lerp(meteorFrom, meteorTo, e);
            meteorObj.Rotate(dt * 120f, 0, dt * 80f);
            fx.Puff(meteorObj.position, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xff6a1a), DB.Hex(0xffe9b0) }), U.R(1.5f, 3f), 1.6f, Random.insideUnitSphere, 1.2f);
            if (k < 1f) return;
            Vector3 c = meteorTo;
            Destroy(meteorObj.gameObject); meteorObj = null;
            Boom(c + Vector3.up, 2.2f);
            for (int i = 0; i < 20; i++) fx.Puff(c + new Vector3(U.R(-3, 3), 1, U.R(-3, 3)), DB.Hex(0x6a4a4a), U.R(1.5f, 3f), U.R(3, 6), new Vector3(U.R(-1, 1), U.R(4, 9), U.R(-1, 1)), 3f);
            // 큰 덩이 3개 + 작은 덩이 7개, 빈 돌 없음
            for (int i = 0; i < 10; i++)
            {
                bool big = i < 3;
                float a = U.R(0, Mathf.PI * 2f), d = big ? U.R(0, 4) : U.R(3, 10);
                float x = c.x + Mathf.Cos(a) * d, z = c.z + Mathf.Sin(a) * d;
                var m = Toon.Prim(PrimitiveType.Cube, world, U.OnGround(x, z, big ? 1f : 0.5f), Vector3.one * (big ? 1.8f : 0.8f), DB.Hex(0xff5a2a), 0.06f, DB.Hex(0x7a1a00));
                m.transform.rotation = Random.rotation;
                chunks.Add(new Chunk { t = m.transform, n = big ? 4 : 1, big = big });
            }
            Toast(me.SeesMeteor ? "유성 착지! 위치가 지도에 표시됐어요" : "유성 착지! 어디 떨어졌는지 기억나요?", 2);
            foreach (var p in players)
                if (p.isBot && U.Chance(0.55f)) p.ai = new BotAI { s = "meteor", tx = c.x + U.R(-3, 3), tz = c.z + U.R(-3, 3) };
        }

        void UpdateChunks(float dt)
        {
            for (int i = chunks.Count - 1; i >= 0; i--)
            {
                var ck = chunks[i];
                ck.warnT -= dt;
                Vector3 cp = ck.t.position;
                cp.y = U.H(cp.x, cp.z) + (ck.big ? 1f : 0.5f) + Mathf.Sin(T * 3f + i) * 0.1f;
                if (U.Chance(dt * 2f)) fx.Puff(cp, DB.Hex(0xffa060), 0.2f, 1.2f, Vector3.up * 2f);
                bool removed = false;
                foreach (var p in players)
                {
                    float dx = p.pos.x - cp.x, dz = p.pos.z - cp.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (p.Is("planet") && !ck.big && d < 10f && d > 0.5f) { cp.x += dx / d * 7f * dt; cp.z += dz / d * 7f * dt; }
                    if (d < (ck.big ? 2.4f : 1.7f))
                    {
                        int got = p.AddOre("met", ck.n);
                        if (got > 0)
                        {
                            ck.n -= got;
                            if (p == me) { Sfx.Coin(); Toast("운석 " + got + "개 획득!", 2); }
                            else if (U.DistXZ(me.pos, p.pos) < 60f) Toast(p.name + "이(가) 운석을 주웠어요");
                            if (ck.n <= 0) { Destroy(ck.t.gameObject); chunks.RemoveAt(i); removed = true; break; }
                        }
                        else if (p == me && ck.warnT <= 0f) { ck.warnT = 4f; Toast("가방 꽉 참! 운석을 못 담아요", 1); }
                    }
                }
                if (!removed) ck.t.position = cp;
            }
        }

        public void Boom(Vector3 pos, float big = 1f)
        {
            Sfx.Boom();
            for (int i = 0; i < (int)(18 * big); i++)
                fx.Puff(pos, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xff6a1a), DB.Hex(0xffe066), DB.Hex(0x5a3a4a) }), U.R(0.6f, 1.4f) * big, U.R(0.5f, 1.2f), new Vector3(U.R(-8, 8), U.R(2, 12), U.R(-8, 8)) * big * 0.8f, 2f);
            fx.Puff(pos, DB.Hex(0xfff2c0), 2f * big, 0.4f, null, 4f);
            float d = Vector3.Distance(pos, me.pos);
            if (d < 80f) shake = Mathf.Max(shake, (1f - d / 80f) * 1.2f * big);
        }

        // ---------- 미사일 ----------
        class Missile { public Transform t; public Vector3 a, b, c; public float time; public Miner from, target; }
        readonly List<Missile> missiles = new List<Missile>();
        public void LaunchMissile(Miner from, Miner target)
        {
            var g = new GameObject("Missile").transform;
            g.SetParent(world, false);
            Toon.Prim(PrimitiveType.Cylinder, g, new Vector3(0, 0, 0), new Vector3(1, 1.5f, 1), DB.Hex(0xf4f0ff), 0.04f);
            Toon.Prim(PrimitiveType.Sphere, g, new Vector3(0, 1.6f, 0), new Vector3(1, 1.4f, 1), DB.Hex(0xe8505b), 0.04f);
            Vector3 a = padPos + Vector3.up * 2f, b = target.site.pos + Vector3.up * 2f;
            Vector3 c = (a + b) / 2f + Vector3.up * 70f;
            g.position = a;
            missiles.Add(new Missile { t = g, a = a, b = b, c = c, from = from, target = target });
            for (int i = 0; i < 20; i++) fx.Puff(a, DB.Hex(0xd8d0e0), U.R(1, 2), U.R(1, 2), new Vector3(U.R(-5, 5), U.R(0, 3), U.R(-5, 5)), 2.5f);
            string who = target == me ? "내 기지" : target.name + " 기지";
            Toast((from == me ? "내가" : from.name + "이(가)") + " 미사일 발사 → " + who, target == me ? 1 : 0);
            Sfx.Launch();
        }
        static Vector3 Bez(Vector3 a, Vector3 c, Vector3 b, float t) { float u = 1f - t; return a * u * u + c * 2f * u * t + b * t * t; }
        void UpdateMissiles(float dt)
        {
            for (int i = missiles.Count - 1; i >= 0; i--)
            {
                var ms = missiles[i];
                ms.time += dt;
                float k = Mathf.Min(1f, ms.time / 3.5f);
                Vector3 p = Bez(ms.a, ms.c, ms.b, k), p2 = Bez(ms.a, ms.c, ms.b, Mathf.Min(1f, k + 0.01f));
                ms.t.position = p;
                Vector3 dir = p2 - p;
                if (dir.sqrMagnitude > 0.0001f) ms.t.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                fx.Puff(p, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xdcd4e8) }), 0.6f, 1f, null, 2f);
                if (k < 1f) continue;
                Destroy(ms.t.gameObject); missiles.RemoveAt(i);
                Boom(ms.b, 1.2f);
                ms.target.baseHP = Mathf.Max(0, ms.target.baseHP - Cfg.MissileDmg);
                Toast((ms.target == me ? "내 기지" : ms.target.name + " 기지") + " 체력 -" + Cfg.MissileDmg, ms.target == me ? 1 : 0);
            }
        }

        // ---------- 슬롯 결과 (봇도 같이 씀) ----------
        // 3개 같으면 대박 9개, 2개 같으면 그 광석 2개, 다 다르면 꽝 → 돌멩이 2개
        public static Dictionary<string, int> SlotPayout(string[] res, out int max)
        {
            var cnt = new Dictionary<string, int>();
            foreach (var k in res) { int v; cnt.TryGetValue(k, out v); cnt[k] = v + 1; }
            max = 0; string best = null;
            foreach (var kv in cnt) if (kv.Value > max) { max = kv.Value; best = kv.Key; }
            var win = new Dictionary<string, int>();
            if (max == 3) win[best] = 9;
            else if (max == 2) win[best] = 2;
            else { win["stone"] = 2; max = 1; }
            return win;
        }

        // ---------- 봇 (똑똑하게) ----------
        // 판단: 산소(돌아올 만큼 남았나) → 유성(갈 만한가) → 시세(좋을 때 팔기) → 코인(미사일/가챠/베팅) → 드릴 충전(슬롯) → 탐사/황무지 광석
        static float Dxz(Miner p, float x, float z) { float dx = p.pos.x - x, dz = p.pos.z - z; return Mathf.Sqrt(dx * dx + dz * dz); }
        static float BotSpd(Miner p) { return 9f * (p.Is("ghost") ? 1.3f : 1f); }
        static float O2Rate(Miner p, bool waste) { return (waste ? Cfg.O2Waste : Cfg.O2Village) / (p.Is("cactus") ? 3f : 1f); }
        static float O2Trip(Miner p, float x, float z)
        {
            float d1 = Dxz(p, x, z), d2 = Mathf.Sqrt((x - p.site.pos.x) * (x - p.site.pos.x) + (z - p.site.pos.z) * (z - p.site.pos.z));
            return (d1 + d2) / BotSpd(p) * O2Rate(p, U.IsWaste(x, z) || U.IsWaste(p.pos.x, p.pos.z)) + 12f;
        }
        static float O2Home(Miner p) { return Dxz(p, p.site.pos.x, p.site.pos.z) / BotSpd(p) * O2Rate(p, U.IsWaste(p.pos.x, p.pos.z)) + 10f; }

        bool GoodPrice(Miner p, string k)
        {
            float ratio = market.m[k].price / DB.Ore(k).basePrice;
            if (p.Is("robot") && market.Predict(k) > 0.4f && ratio < 1.15f) return false; // 기계족: 오를 것 같으면 기다림
            return ratio >= 0.93f;
        }
        float BagValue(Miner p) { float v = 0; foreach (var o in DB.Ores) v += p.Get(o.id) * market.m[o.id].price; return v; }
        Miner Leader(Miner p)
        {
            Miner best = null;
            foreach (var q in players) if (q != p && (best == null || q.Score > best.Score)) best = q;
            return best;
        }

        BotAI BotThink(Miner p)
        {
            int bc = p.BagCount();
            bool full = bc >= p.cap;
            // 1) 산소
            if (p.o2 < O2Home(p) + 8f || (p.o2 < 45f && Dxz(p, p.site.pos.x, p.site.pos.z) < 25f)) return new BotAI { s = "home", tx = p.site.pos.x, tz = p.site.pos.z };
            // 2) 유성 파편
            if (chunks.Count > 0 && !full)
            {
                Chunk best = null; float bv = -1f;
                foreach (var c in chunks)
                {
                    float x = c.t.position.x, z = c.t.position.z;
                    if (p.o2 < O2Trip(p, x, z)) continue;
                    float v = c.n / (Dxz(p, x, z) + 20f);
                    if (v > bv) { bv = v; best = c; }
                }
                if (best != null) return new BotAI { s = "meteor", tx = best.t.position.x, tz = best.t.position.z };
            }
            // 3) 팔기
            bool anyGood = false;
            foreach (var o in DB.Ores) if (p.Get(o.id) > 0 && GoodPrice(p, o.id)) anyGood = true;
            if (full || (bc >= p.cap * 0.7f && anyGood) || (BagValue(p) > 2500f && anyGood)) { var s = Sites[1]; return new BotAI { s = "sell", tx = s.x + U.R(-3, 3), tz = s.z + 6f }; }
            // 4) 코인 쓰기
            var leader = Leader(p);
            int behind = leader != null ? leader.Score - p.Score : 0;
            if (p.coins >= Cfg.MissileCost + 300 && (behind > 600 || p.targets > 0) && T - p.lastMissile > 40f && U.Chance(0.6f)) { var s = Sites[3]; return new BotAI { s = "launch", tx = s.x + 7f, tz = s.z + 5f }; }
            if (round <= 3 && p.coins >= Cfg.GachaCost + 400 && p.gachas < 2 + round && U.Chance(0.5f)) { var s = Sites[2]; return new BotAI { s = "gacha", tx = s.x - 9f, tz = s.z + 4f }; }
            if (!roundBets.ContainsKey(p.name) && roundT < 45f && p.coins > 400) { var s = Sites[4]; return new BotAI { s = "bet", tx = s.x + U.R(-4, 4), tz = s.z - 8f }; }
            // 5) 드릴 충전돼 있으면 광산
            var m = Sites[0];
            if (p.charges >= 2) return new BotAI { s = "mine", tx = m.x + U.R(-6, 9), tz = m.z + U.R(10, 13) };
            // 6) 충전 기다리는 동안 탐사 / 황무지 광석
            Spot bestSpot = null; float sd = 1e9f;
            foreach (var sp in spots) { if (sp.cd > 0f || p.o2 < O2Trip(p, sp.x, sp.z)) continue; float d = Dxz(p, sp.x, sp.z); if (d < sd) { sd = d; bestSpot = sp; } }
            if (bestSpot != null && U.Chance(0.55f)) return new BotAI { s = "explore", tx = bestSpot.x, tz = bestSpot.z, spot = bestSpot };
            Node node = null; float nd = 1e9f;
            foreach (var n in nodes)
            {
                if (!n.alive) continue;
                float d = Dxz(p, n.t.position.x, n.t.position.z);
                if (d < 45f && d < nd && p.o2 > O2Trip(p, n.t.position.x, n.t.position.z)) { nd = d; node = n; }
            }
            if (node != null) return new BotAI { s = "node", tx = node.t.position.x, tz = node.t.position.z, node = node };
            return new BotAI { s = "mine", tx = m.x + U.R(-6, 9), tz = m.z + U.R(10, 13) };
        }

        void BotSlot(Miner p)
        {
            p.charges--;
            var res = new string[3];
            for (int i = 0; i < 3; i++) res[i] = U.WPick(p.slotW);
            int mx;
            foreach (var kv in SlotPayout(res, out mx)) p.AddOre(kv.Key, kv.Value);
            if (p.Is("rock") && U.Chance(0.15f)) p.AddOre("rare", 1);
        }

        void UpdateBot(Miner p, float dt)
        {
            if (p.stun > 0f) return;
            if (p.ai == null) p.ai = BotThink(p);
            var ai = p.ai;
            // 가는 중에도 산소가 위험하면 바로 귀환
            if (ai.s != "home" && p.o2 < O2Home(p) + 4f) ai = p.ai = new BotAI { s = "home", tx = p.site.pos.x, tz = p.site.pos.z };
            // 유성 떨어지면 판단 다시 (팔기/귀환 중 제외)
            if (chunks.Count > 0 && ai.s != "meteor" && ai.s != "home" && ai.s != "sell" && !ai.metChecked)
            {
                ai.metChecked = true;
                var n = BotThink(p);
                if (n.s == "meteor") ai = p.ai = n;
            }
            if (ai.s == "meteor")
            {
                if (chunks.Count == 0 || p.BagCount() >= p.cap) { p.ai = null; return; }
                Chunk best = null; float bd = 1e9f;
                foreach (var c in chunks) { float d = Dxz(p, c.t.position.x, c.t.position.z); if (d < bd) { bd = d; best = c; } }
                ai.tx = best.t.position.x; ai.tz = best.t.position.z;
            }
            if (ai.s == "node")
            {
                var nd = (Node)ai.node;
                if (nd == null || !nd.alive) { p.ai = null; return; }
                ai.tx = nd.t.position.x; ai.tz = nd.t.position.z;
            }
            float dx = ai.tx - p.pos.x, dz = ai.tz - p.pos.z, dist = Mathf.Sqrt(dx * dx + dz * dz);
            float reach = (ai.s == "meteor" || ai.s == "node") ? 0.8f : 2.2f;
            if (dist > reach)
            {
                float mx = dx / dist, mz = dz / dist;
                foreach (var c in colls)
                {
                    float ox = c.x - p.pos.x, oz = c.y - p.pos.z, od = Mathf.Sqrt(ox * ox + oz * oz);
                    if (od < c.z + 3f && od > 0.01f && (ox * mx + oz * mz) > 0f) { mx += -oz / od * 0.9f; mz += ox / od * 0.9f; }
                }
                Vector3 before = p.pos;
                MovePlayer(p, mx, mz, ai.s == "meteor" && p.o2 > O2Home(p) + 25f, false, dt);
                ai.stuck += (Vector3.Distance(before, p.pos) < 0.02f) ? dt : -dt * 0.5f;
                ai.stuck = Mathf.Max(0f, ai.stuck);
                if (ai.stuck > 1.5f) { ai.stuck = 0f; MovePlayer(p, 0, 0, false, true, dt); }
                return;
            }
            MovePlayer(p, 0, 0, false, false, dt);
            ai.wait += dt;
            switch (ai.s)
            {
                case "home": if (p.o2 >= 95f) p.ai = null; return;
                case "mine":
                    if (ai.wait < 1.3f) return;
                    ai.wait = 0f;
                    if (p.charges > 0 && p.BagCount() < p.cap) BotSlot(p);
                    if (p.charges <= 0 || p.BagCount() >= p.cap * 0.8f) p.ai = null;
                    return;
                case "meteor":
                case "node": p.ai = null; return;
            }
            if (ai.wait < 1.5f) return;
            switch (ai.s)
            {
                case "sell":
                    {
                        bool nearFull = p.BagCount() >= p.cap * 0.95f;
                        int tot = 0;
                        foreach (var o in DB.Ores)
                            if (p.Get(o.id) > 0 && (GoodPrice(p, o.id) || nearFull || o.id == "stone")) tot += market.Sell(p, o.id, p.Get(o.id));
                        if (tot > 0 && U.DistXZ(me.pos, p.pos) < 50f) Toast(p.name + "이(가) 광석을 팔았어요 (+" + tot + ")");
                        break;
                    }
                case "launch":
                    if (p.coins >= Cfg.MissileCost)
                    {
                        Miner target;
                        if (p.targets > 0) { p.targets--; target = Leader(p); } // 타겟 심볼 있으면 1등 저격
                        else target = U.Pick(players.FindAll(q => q != p));
                        p.coins -= Cfg.MissileCost; p.lastMissile = T;
                        LaunchMissile(p, target);
                    }
                    break;
                case "gacha":
                    if (p.coins >= Cfg.GachaCost)
                    {
                        p.coins -= Cfg.GachaCost; p.gachas++;
                        float r = Random.value;
                        if (r < 0.3f) { p.slotW["au"] += 8; p.slotW["cu"] = Mathf.Max(6, p.slotW["cu"] - 8); }
                        else if (r < 0.5f) { p.slotW["sap"] += 3; p.slotW["eme"] += 2; p.slotW["dia"] += 2; p.slotW["cu"] = Mathf.Max(6, p.slotW["cu"] - 7); }
                        else if (r < 0.65f) { p.chTime *= 0.75f; p.maxCh++; }
                        else if (r < 0.8f) p.cap += 8;
                        else if (r < 0.92f) p.targets++;
                        else p.coins += U.RI(15, 40) * 10;
                    }
                    break;
                case "bet":
                    {
                        // 라운드 우승 베팅: 지금 이번 라운드 수익 1등에게
                        if (!roundBets.ContainsKey(p.name))
                        {
                            Miner top = players[0];
                            foreach (var q in players) if (q.roundEarn > top.roundEarn) top = q;
                            int amt = Mathf.Min(p.coins - 300, 500);
                            if (amt > 0) { p.coins -= amt; roundBets[p.name] = new KeyValuePair<string, int>(top.name, amt); }
                        }
                        // 가끔 룰렛 한 판 (사람처럼)
                        if (U.Chance(0.25f) && p.coins > 600) { if (U.Chance(0.48f)) { p.coins += 100; p.roundEarn += 100; } else p.coins -= 100; }
                        break;
                    }
                case "explore": Explore(p, ai.spot); break;
            }
            p.ai = null;
        }

        // ---------- 라운드 ----------
        void NewRound()
        {
            roundT = Cfg.RoundSec;
            meteorAt = U.R(25, 75);
            meteorDone = false;
            roundBets.Clear();
            foreach (var p in players) p.roundEarn = 0;
            Toast("라운드 " + round + " 시작!", 2);
        }

        public string roundSummary;
        public List<Miner> standings = new List<Miner>();
        public List<string> betLines = new List<string>();

        void EndRound()
        {
            paused = true;
            ClosePanel(true);
            var ranked = new List<Miner>(players);
            ranked.Sort((a, b) => b.roundEarn.CompareTo(a.roundEarn));
            var top = ranked[0];
            betLines.Clear();
            foreach (var kv in roundBets)
            {
                var p = players.Find(q => q.name == kv.Key);
                if (p == null) continue;
                bool win = kv.Value.Key == top.name;
                if (win) p.coins += kv.Value.Value * 3;
                betLines.Add(kv.Key + ": " + kv.Value.Key + "에게 " + kv.Value.Value + " → " + (win ? "+" + kv.Value.Value * 3 : "꽝"));
            }
            standings = new List<Miner>(players);
            standings.Sort((a, b) => b.Score.CompareTo(a.Score));
            roundSummary = "이번 라운드 최고 수익: " + top.name + " (+" + top.roundEarn + ")";
            OpenPanel(PanelType.RoundEnd, true);
            if (round >= Cfg.Rounds) { if (standings[0] == me) Sfx.Win(); else Sfx.Bad(); }
        }

        public void NextRound()
        {
            round++;
            ClosePanel(true);
            NewRound();
            paused = false;
        }
    }
}
