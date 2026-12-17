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
        public class Node { public Transform t; public string k; public bool alive; public float respawn, warnT; public string reg; public float gx = 1e9f, gz, gy; } // gx/gz/gy: 땅 높이 기억 (최적화: 안 움직이면 다시 안 잼) // reg: 지역 파밍거리 (Regions.cs)
        readonly List<Node> nodes = new List<Node>();

        void SpawnNode(Node n)
        {
            if (n != null && n.reg != null) { RespawnRegNode(n); return; } // 지역 파밍거리는 그 지역 안에서
            float a = U.R(0, Mathf.PI * 2f), d = U.R(Cfg.VillageR + 12f, Cfg.WorldR - 14f);
            float far = U.Sstep(Cfg.VillageR + 12f, Cfg.WorldR - 14f, d); // 멀리 갈수록 좋은 광석
            string k = U.WPick(new Dictionary<string, float> { { "cu", 45 * (1f - 0.6f * far) }, { "ag", 30 }, { "au", 15 * (1f + far) }, { "sap", 6 * (1f + 1.5f * far) }, { "eme", 3 * (1f + 2f * far) }, { "dia", 1 * (1f + 3f * far) } });
            if (n == null)
            {
                n = new Node();
                nodes.Add(n);
            }
            if (n.t != null) Destroy(n.t.gameObject);
            n.t = OreModel(k, world, Vector3.zero, 0.8f); // 아이콘과 같은 모양 (ItemIcons.cs)
            n.t.position = U.OnGround(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.8f);
            n.k = k; n.alive = true; n.respawn = 0f;
        }

        void UpdateNodes(float dt)
        {
            foreach (var n in nodes)
            {
                if (!n.alive) { if (Net.IsClientOnly) continue; n.respawn -= dt; if (n.respawn <= 0f) { SpawnNode(n); NetPickSync(0, nodes.IndexOf(n)); } continue; } // 온라인: 방장이 되살리고 알려 줌
                n.warnT -= dt;
                if (n.reg != null) continue; // 지역 파밍거리는 땅에 박혀 있음 (안 돎, 안 끌려옴)
                Vector3 np = n.t.position;
                n.t.rotation = Quaternion.Euler(Mathf.Sin(T * 1.3f + np.x) * 8f, T * 40f, 0f); // 빙글빙글 + 살짝 끄덕
                // 줍기는 이제 드릴로 직접 캐야 함 (DrillMine.cs). 여기선 행성족 끌어당김만
                if (!Net.IsClientOnly)
                    foreach (var p in players)
                    {
                        if (p.remote || p.dead) continue;
                        float dx = p.pos.x - np.x, dz = p.pos.z - np.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (p.Is("planet") && d < Abil.PlanetR && d > 1.6f) { np.x += dx / d * 6f * dt; np.z += dz / d * 6f * dt; }
                    }
                if (Mathf.Abs(np.x - n.gx) > 0.05f || Mathf.Abs(np.z - n.gz) > 0.05f) { n.gx = np.x; n.gz = np.z; n.gy = U.H(np.x, np.z); }
                np.y = n.gy + 0.8f + Mathf.Sin(T * 2f + np.x) * 0.15f;
                if (n.alive) n.t.position = np;
            }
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
        public class Chunk { public Transform t; public int n; public bool big, gold; public float warnT; public int id; } // gold = 황금 유성 덩이 (Luck.cs)
        public readonly List<Chunk> chunks = new List<Chunk>();
        Transform meteorObj;
        Vector3 meteorFrom, meteorTo;
        float meteorT = -1f;
        const float MeteorDur = 6f;

        public void StartMeteor()
        {
            Vector2 nt = PeekMeteor(); // 고대 유적에서 미리 알 수 있음
            hasNextMeteor = false;
            float tx = nt.x, tz = nt.y;
            PlanetBend(ref tx, ref tz); // 행성족: 가까이 있으면 착지점이 그쪽으로 휨
            Vector3 from = new Vector3(tx + U.R(-120, 120), 260f, tz + U.R(-120, 120)), to = U.OnGround(tx, tz);
            bool gold = LuckRollGold(); // 아주 가끔 황금 유성 (Luck.cs)
            StartMeteorAt(from, to, gold);
            if (Net.IsHost) Net.I.SendMeteor(from, to, gold);
        }

        // 행성족 유성 끌어오기 (2026-12-08): 착지점에서 Abil.PlanetMeteorR 안에 행성족이 있으면, 가장 가까운 행성족 쪽으로 Abil.PlanetBend 만큼 휨
        Miner planetPuller;
        void PlanetBend(ref float tx, ref float tz)
        {
            planetPuller = null;
            float best = Abil.PlanetMeteorR;
            foreach (var p in players)
            {
                if (p.dead || !p.Is("planet")) continue;
                Vector3 pp = BotOut(p);
                float d = Vector2.Distance(new Vector2(tx, tz), new Vector2(pp.x, pp.z));
                if (d < best) { best = d; planetPuller = p; }
            }
            if (planetPuller == null) return;
            Vector3 q = BotOut(planetPuller);
            float nx = Mathf.Lerp(tx, q.x, Abil.PlanetBend), nz = Mathf.Lerp(tz, q.z, Abil.PlanetBend);
            float r = Mathf.Sqrt(nx * nx + nz * nz), minR = Cfg.VillageR + 15f; // 마을 건물엔 안 떨어지게
            if (r < minR) { float s = minR / Mathf.Max(0.01f, r); nx *= s; nz *= s; }
            tx = nx; tz = nz;
        }

        public void StartMeteorAt(Vector3 from, Vector3 to, bool gold = false)
        {
            if (meteorObj != null) Destroy(meteorObj.gameObject);
            meteorIntel = false;
            goldFalling = gold;
            var g = new GameObject("Meteor").transform;
            g.SetParent(world, false);
            MeteorRock(g, 6f, true); // 덩이와 같은 울퉁불퉁 바위 + 빛나는 금
            var glow = Toon.Prim(PrimitiveType.Sphere, g, Vector3.zero, Vector3.one * 8.5f, DB.Hex(0xff8a3a), 0f, DB.Hex(0xff6a1a));
            glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (gold) { glow.SetActive(false); GoldMeteorLook(g); }
            meteorFrom = from;
            meteorTo = to;
            g.position = meteorFrom;
            meteorObj = g;
            meteorT = 0f;
            if (gold) { Toast(L.T("황금 유성 낙하!! 가운데 황금 덩이를 먼저 깨면 +") + Luck.GoldCoins + L.T(" 코인"), 2); Snd.Siren(0.6f); }
            else Toast(L.T("유성 낙하! 하늘을 봐요"), 2);
            foreach (var p in players) // 행성족이 끌어당긴 유성이면 알려 줌 (온라인 참가자도 착지점 근처 행성족으로 판단)
                if (!p.dead && p.Is("planet") && U.DistXZ(BotOut(p), to) < Abil.PlanetMeteorR * (1f - Abil.PlanetBend) + 4f)
                {
                    Toast(p == me ? L.T("행성족 중력! 유성이 내 쪽으로 끌려와요") : p.name + L.T("의 중력에 유성이 끌려가요!"), 1);
                    break;
                }
            Sfx.Bad();
            BotMeteorStart(to); // 버섯족 봇은 착지 지점으로 미리 출발 (Bots.cs)
        }

        void UpdateMeteor(float dt)
        {
            if (meteorObj == null) return;
            meteorT += dt;
            float k = Mathf.Min(1f, meteorT / MeteorDur), e = k * k;
            meteorObj.position = Vector3.Lerp(meteorFrom, meteorTo, e);
            meteorObj.Rotate(dt * 120f, 0, dt * 80f);
            fx.Puff(meteorObj.position, goldFalling ? U.Pick(new[] { DB.Hex(0xffd23c), DB.Hex(0xfff2a0), DB.Hex(0xffffff) }) : U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xff6a1a), DB.Hex(0xffe9b0) }), U.R(1.5f, 3f), 1.6f, Random.insideUnitSphere, 1.2f);
            if (k < 1f) return;
            Vector3 c = meteorTo;
            Destroy(meteorObj.gameObject); meteorObj = null;
            Boom(c + Vector3.up, 2.2f);
            for (int i = 0; i < 20; i++) fx.Puff(c + new Vector3(U.R(-3, 3), 1, U.R(-3, 3)), DB.Hex(0x6a4a4a), U.R(1.5f, 3f), U.R(3, 6), new Vector3(U.R(-1, 1), U.R(4, 9), U.R(-1, 1)), 3f);
            if (Net.IsClientOnly) { Toast(goldFalling ? L.T("황금 유성 착지! 빛기둥으로 가요") : me.SeesMeteor ? L.T("유성 착지! 위치가 지도에 표시됐어요") : L.T("유성 착지! 어디 떨어졌는지 기억나요?"), 2); return; } // 파편은 방장이 보내 줌
            // 큰 덩이 3개 + 작은 덩이 7개, 빈 돌 없음
            for (int i = 0; i < 10; i++)
            {
                bool big = i < 3;
                float a = U.R(0, Mathf.PI * 2f), d = big ? U.R(0, 4) : U.R(3, 10);
                float x = c.x + Mathf.Cos(a) * d, z = c.z + Mathf.Sin(a) * d;
                var m = MeteorChunk(U.OnGround(x, z, big ? 1f : 0.5f), big);
                chunks.Add(new Chunk { t = m, n = big ? 4 : 1, big = big });
            }
            bool gold = goldFalling;
            if (gold) SpawnGoldChunk(c); // 황금 덩이 (Luck.cs)
            Toast(gold ? L.T("황금 유성 착지! 빛기둥으로 가요") : me.SeesMeteor ? L.T("유성 착지! 위치가 지도에 표시됐어요") : L.T("유성 착지! 어디 떨어졌는지 기억나요?"), 2);
            foreach (var p in players)
                if (p.isBot && !p.dead && !p.remote && U.Chance(BotMeteorChance(p) + (gold ? 0.5f : 0f))) p.ai = new BotAI { s = "meteor", tx = c.x + U.R(-3, 3), tz = c.z + U.R(-3, 3) };
        }

        // 유성 덩이 하나 (온라인 참가자도 이걸로 만듦: GameNet.cs)
        Transform MeteorChunk(Vector3 pos, bool big)
        {
            var root = new GameObject(big ? "meteor_big" : "meteor_small").transform;
            root.SetParent(world, false);
            root.position = pos;
            var inner = new GameObject("shape").transform; inner.SetParent(root, false);
            inner.localScale = Vector3.one * (big ? 1.8f : 0.85f) * 1.4f;
            inner.localRotation = Quaternion.Euler(0, U.R(0, 360), U.R(-20, 20));
            MeteorRock(inner, 1f, true);
            return root;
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
                // 캐기는 드릴로 (DrillMine.cs). 여기선 행성족이 작은 덩이 끌어당김만
                if (!Net.IsClientOnly && !ck.big)
                    foreach (var p in players)
                    {
                        if (p.remote || p.dead) continue;
                        float dx = p.pos.x - cp.x, dz = p.pos.z - cp.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                        if (p.Is("planet") && d < Abil.PlanetR && d > 1.7f) { cp.x += dx / d * 7f * dt; cp.z += dz / d * 7f * dt; }
                    }
                ck.t.position = cp;
            }
        }

        public void Boom(Vector3 pos, float big = 1f)
        {
            if (big >= 2f) Snd.BigBoom(VolAt(pos, 220f)); else Snd.Boom(VolAt(pos));
            BoomExtras(pos, big);
            for (int i = 0; i < (int)(18 * big); i++)
                fx.Puff(pos, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xff6a1a), DB.Hex(0xffe066), DB.Hex(0x5a3a4a) }), U.R(0.6f, 1.4f) * big, U.R(0.5f, 1.2f), new Vector3(U.R(-8, 8), U.R(2, 12), U.R(-8, 8)) * big * 0.8f, 2f);
            fx.Puff(pos, DB.Hex(0xfff2c0), 2f * big, 0.4f, null, 4f);
            float d = Vector3.Distance(pos, me.pos);
            if (d < 80f) shake = Mathf.Max(shake, (1f - d / 80f) * 1.2f * big);
        }

        // ---------- 미사일 ----------
        class Missile { public Transform t; public Vector3 a, b, c; public float time; public Miner from, target; public bool guard, intercepted, big, crit; } // crit = 대박 2배 (Luck.cs)
        readonly List<Missile> missiles = new List<Missile>();
        bool spawnBig; // SpawnMissile 에 넘김: 큰 미사일인지 (LaunchMissile/NetMissile 이 잠깐 켬)
        int MissileDmgOf(bool big) { return Cfg.Dmg(gameT) * (big ? Cfg.BigMissileMul : 1); }
        void SpawnMissile(Miner from, Miner target) // 쏘기는 LaunchMissile (GameNet.cs)
        {
            bool big = spawnBig;
            var g = new GameObject("Missile").transform;
            g.SetParent(world, false);
            Toon.Prim(PrimitiveType.Cylinder, g, new Vector3(0, 0, 0), new Vector3(1, 1.5f, 1), DB.Hex(0xf4f0ff), 0.04f);
            Toon.Prim(PrimitiveType.Sphere, g, new Vector3(0, 1.6f, 0), new Vector3(1, 1.4f, 1), DB.Hex(0xe8505b), 0.04f);
            CosMissileModel(from, g); // 꾸미기: 미사일 테마 모양
            Vector3 a = padPos + Vector3.up * 2f, b = target.site.pos + Vector3.up * 2f;
            Vector3 c = (a + b) / 2f + Vector3.up * 70f;
            g.position = a;
            if (big) g.localScale = Vector3.one * 1.9f; // 큰 미사일: 같은 스킨을 크게
            missiles.Add(new Missile { t = g, a = a, b = b, c = c, from = from, target = target, big = big, guard = forceGuard >= 0 ? forceGuard == 1 : U.Chance(target.GuardChance) }); // 방어 연구원 요격 여부는 발사 때 정해짐. 방어막과 상관없이 먼저 굴림 (요격되면 방어막은 안 닳음)
            LuckRollCrit(missiles[missiles.Count - 1]); // 가끔 대박 (맞을 때 공개)
            SpyTrace(from, target); // 정보 연구원
            for (int i = 0; i < 20; i++) fx.Puff(a, DB.Hex(0xd8d0e0), U.R(1, 2), U.R(1, 2), new Vector3(U.R(-5, 5), U.R(0, 3), U.R(-5, 5)), 2.5f);
            string who = target == me ? L.T("내 기지") : target.name + L.T(" 기지");
            Toast((from == me ? L.T("내가") : from.name + L.T("이(가)")) + (big ? L.T(" 큰 미사일") : L.T(" 미사일")) + L.T(" 발사 → ") + who, target == me || big ? 1 : 0);
            Sfx.Launch();
            Snd.Whoosh(VolAt(a));
            LightFlash(a, DB.Hex(0xffb050), big ? 9f : 5f, big ? 45f : 25f, 0.5f);
            KillCamOnLaunch(missiles[missiles.Count - 1]); // 이걸로 기지가 끝나면 발사부터 모두가 따라봄 (KillCam.cs)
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
                if (!CosTrail(ms.from, p, dir, ms.t)) // 꾸미기: 미사일 테마 꼬리
                {
                    fx.Puff(p, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xdcd4e8) }), 0.6f, 1f, null, 2f);
                    if (U.Chance(0.5f)) fx.Puff(p - dir.normalized * 0.8f, DB.Hex(0xff6a1a), 0.35f, 0.3f, null, 0.5f);
                }
                // 방어 연구원: 기지 위에서 요격
                if (ms.guard && k >= 0.78f && !ms.target.dead)
                {
                    ms.intercepted = true;
                    Destroy(ms.t.gameObject); missiles.RemoveAt(i);
                    InterceptFX(p, ms.target);
                    continue;
                }
                if (k < 1f) continue;
                Destroy(ms.t.gameObject); missiles.RemoveAt(i);
                // 스킨 미사일이면 주황 불덩이(Boom) 없이 스킨 터짐이 주인공. 마지막 한 방·큰 미사일은 스킨 터짐을 더 크게 (KillCam.cs)
                string trail = ms.from != null ? ms.from.look.trail : null;
                bool skin = SkinnedTrail(trail), finale = ms == kcMissile;
                if (skin) SkinHitBoom(ms.b, ms.big ? 2.4f : 1.2f);
                else Boom(ms.b, (ms.big ? 2.4f : 1.2f) * (finale ? 1.3f : 1f));
                CosImpact(ms.from, ms.b, Mathf.Min(1.8f, (ms.big ? 1.35f : 1f) * (finale ? 1.35f : 1f)));
                if (ms.big) { Shockwave(new Vector3(ms.b.x, U.H(ms.b.x, ms.b.z) + 0.3f, ms.b.z), skin ? SkinCols(trail)[0] : DB.Hex(0xffe0a0), 26f, 1f); Snd.BigBoom(VolAt(ms.b, 260f)); }
                KcNoteHit(ms);
                if (ms.target.dead || gameOver) continue;
                ms.from.cosHits++; // 판 끝 별조각
                int dmg = MissileDmgFor(ms);
                if (ms.crit) { LuckCritFx(ms); Toast(L.T("대박 미사일! 피해 ") + Luck.CritMul + L.T("배"), 2); }
                dmg = ShieldHit(ms.target, dmg); // 방어막: 요격 안 된 미사일만 여기까지 옴 → 피해 절반 + 방어막 닳음 (MissileShop.cs)
                dmg = ms.target.ArmorDmg(dmg); // 운빨 강화 "기지 장갑" (Enhance.cs)
                if (ms.target.Is("jelly")) // 젤리족 말랑 기지: 피해 감소 + 초록 젤리 튕김
                {
                    dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * Abil.JellyBaseDmg));
                    for (int j = 0; j < 12; j++) fx.Puff(ms.b + Vector3.up * U.R(0.5f, 2f), U.Chance(0.5f) ? DB.Hex(0x6ee36a) : DB.Hex(0xb8ffb0), U.R(0.5f, 1f), 0.9f, new Vector3(U.R(-5, 5), U.R(4, 9), U.R(-5, 5)), 1.5f);
                }
                if (Net.IsClientOnly) { Toast((ms.target == me ? L.T("내 기지") : ms.target.name + L.T(" 기지")) + L.T(" 피격 -") + dmg, ms.target == me ? 1 : 0); continue; } // 체력은 방장이 정함
                ms.target.baseHP = Mathf.Max(0, ms.target.baseHP - dmg);
                BotOnHit(ms.target, ms.from); // 봇 복수용 (Bots.cs)
                Toast((ms.target == me ? L.T("내 기지") : ms.target.name + L.T(" 기지")) + L.T(" 체력 -") + dmg + L.T(" (남은 ") + ms.target.baseHP + ")", ms.target == me ? 1 : 0);
                if (ms.target.baseHP <= 0) Eliminate(ms.target, ms.from);
            }
        }

        // 봇이 상인 가게에서 사기: 미사일(돈 많으면 큰/지정) · 스캐너 · 방어막
        void BotShop(Miner p)
        {
            int lv = BotLv;
            // 미사일 먼저 (예전엔 스캐너·탈것을 먼저 사서 미사일 살 돈이 모자랐음)
            if (Alive(p).Count > 0 && gameT >= BotCfg.Grace[lv] * 0.6f && !(tutOn && gameT < BotCfg.TutorialHold))
                for (int n = 0; n < 2 && p.MissileStock < 2; n++)
                {
                    // 보통 미사일은 가게에서 안 팜 → 전투 슬롯 (WarSlot.cs). 가게에선 큰·지정 미사일
                    if (p.coins >= p.BigMissileCost + (lv == 2 ? 1500 : 300) && U.Chance(lv == 0 ? 0.3f : 0.6f)) BuyMissile(p, 1);
                    else if (lv > 0 && p.coins >= p.TMissileCost + 300 && U.Chance(BotCfg.Aimed[lv])) BuyMissile(p, 2); // 지정 미사일: 1등 견제·마무리 (Bots.cs BotTarget)
                    else break;
                    BotSay(p, L.T("미사일을 샀어요"));
                }
            if (lv > 0 && !p.shield && p.coins >= p.ShieldCost + 1500 && (p.baseHP < Cfg.BaseHP * 0.7f || (lv == 2 && gameT >= Cfg.Overheat1))) BuyShield(p); // 어려움: 미사일 세지는 15분부턴 미리
            while (p.o2packs < BotCfg.O2Packs[lv] && p.coins >= p.O2PackCost + p.MissileCost) { if (!BuyO2Pack(p)) break; } // 산소팩 (Bots.cs BotUseO2Pack)
            if (BotCfg.Scanner[lv] && !p.SeesMeteor && p.coins >= p.ScannerCost + 300) { p.coins -= p.ScannerCost; p.scanner = true; }
            // 탈것 (상점에서 삼): 하나 없으면 호버보드/로버, 돈 많으면 가끔 등급 업. 광산 붙박이 봇(보통·어려움)은 돈 넉넉할 때만
            if (p.veh.Count == 0 && p.coins >= (BotCfg.CampMine[lv] ? BotCfg.Rich[lv] + 1500 : 2200) && U.Chance(0.5f)) BuyVehicle(p, U.Chance(0.6f) ? "hover" : "rover");
            else if (p.rideId != null && p.coins > BotCfg.Rich[lv] && U.Chance(0.25f)) BuyVehicle(p, p.rideId);
        }

        // 근처(같은 방이거나 50m 안)에 있을 때만 봇이 뭘 했는지 작게 알림 → 봇이 일하는 게 보이게
        void BotSay(Miner p, string what)
        {
            if (me == null || p == me) return;
            if ((p.room != null && me.room == p.room) || (p.room == null && me.room == null && U.DistXZ(me.pos, p.pos) < 50f)) Toast(p.name + ": " + what);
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
        // 건물 안 방은 맵 멀리(x=1000~)에 있어서 p.pos 로 거리를 재면 1400m 떨어진 황무지로 계산됨
        // → 방에 들어가자마자 "산소 모자라 집에 가야 해"가 돼서 봇이 팔기·사기·발사·뽑기를 하나도 못 했음 (2026-12-07 고침)
        // 그래서 거리/산소 계산은 방 안이면 그 건물 문 앞에 서 있는 걸로 침
        static Vector3 BotOut(Miner p) { return p.room != null ? p.room.outside : p.pos; }
        static float DxzO(Miner p, float x, float z) { Vector3 o = BotOut(p); float dx = o.x - x, dz = o.z - z; return Mathf.Sqrt(dx * dx + dz * dz); }
        static bool BotInWaste(Miner p) { Vector3 o = BotOut(p); return p.room == null && U.IsWaste(o.x, o.z); }
        static float BotSpd(Miner p) { return 9f * p.RaceSpeed; }
        static float O2Rate(Miner p, bool waste) { return (waste ? Cfg.O2Waste : Cfg.O2Village) * (p.Is("cactus") ? Abil.CactusO2 : 1f); }
        static float O2Trip(Miner p, float x, float z)
        {
            float d1 = DxzO(p, x, z), d2 = Mathf.Sqrt((x - p.site.pos.x) * (x - p.site.pos.x) + (z - p.site.pos.z) * (z - p.site.pos.z));
            return (d1 + d2) / BotSpd(p) * O2Rate(p, U.IsWaste(x, z) || BotInWaste(p)) + 12f;
        }
        static float O2Home(Miner p) { return DxzO(p, p.site.pos.x, p.site.pos.z) / BotSpd(p) * O2Rate(p, BotInWaste(p)) + 10f; }

        bool GoodPrice(Miner p, string k)
        {
            float ratio = market.m[k].price / DB.Ore(k).basePrice;
            if (p.Is("robot") && market.Predict(k) > 0.4f && ratio < 1.15f) return false; // 기계족: 오를 것 같으면 기다림
            if (BotHoldsForSpike(p, k)) return false; // 기계족: 다음 폭등 광석은 모아 둠 (Luck.cs)
            return ratio >= BotSellRatio(p); // 난이도별 (Bots.cs)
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
            if (p.o2 < O2Home(p) + 8f && BotUseO2Pack(p)) { } // 멀리 있으면 산소팩 (Bots.cs)
            if (p.o2 < O2Home(p) + 8f || (p.o2 < 45f && DxzO(p, p.site.pos.x, p.site.pos.z) < 25f)) return new BotAI { s = "home", tx = p.site.pos.x, tz = p.site.pos.z };
            // 1.5) 운빨 이벤트: 황금 덩이 / 폭등 광석 팔기 / 정체불명 원석 (Luck.cs)
            var lk = BotLuckThink(p);
            if (lk != null) return lk;
            // 2) 유성 파편
            if (chunks.Count > 0 && !full)
            {
                Chunk best = null; float bv = -1f;
                foreach (var c in chunks)
                {
                    float x = c.t.position.x, z = c.t.position.z;
                    if (p.o2 < O2Trip(p, x, z)) continue;
                    float v = c.n / (DxzO(p, x, z) + 20f);
                    if (v > bv) { bv = v; best = c; }
                }
                if (best != null) return new BotAI { s = "meteor", tx = best.t.position.x, tz = best.t.position.z };
            }
            // 3) 팔기
            bool anyGood = false;
            foreach (var o in DB.Ores) if (p.Get(o.id) > 0 && GoodPrice(p, o.id)) anyGood = true;
            if (full || (bc >= p.cap * 0.7f && anyGood) || (BagValue(p) > 2500f && anyGood)) return BotRoomTask("sell", 1);
            // 4) 코인 쓰기
            // 코인 넉넉하면 미사일 (이게 이기는 길). 기지 수리는 없음
            int lv = BotLv;
            // 미사일은 발사 관제실 전투 슬롯에서 나옴 (WarSlot.cs) → 거기서 바로 쏨. 지정 미사일만 상인 가게에서 삼(보통·어려움)
            bool coolOk = gameT - p.lastMissile > Cfg.MissileCool - 6f && Alive(p).Count > 0;
            if ((p.MissileStock > 0 || p.warCh >= WarCfg.MaxCharges) && coolOk && BotMayFire(p)) return BotRoomTask("launch", 3);
            bool canBuy = p.MissileStock == 0 && Alive(p).Count > 0 && (p.coins >= p.BigMissileCost + 300 || (lv > 0 && p.coins >= p.TMissileCost + 300));
            if (canBuy && BotMayFire(p)) return BotRoomTask("buy", 1);
            bool canFire = p.MissileStock > 0 || canBuy;
            if (BotCfg.Scanner[lv] && !p.scanner && !p.SeesMeteor && p.coins >= p.ScannerCost + 500) return BotRoomTask("buy", 1); // 상인에서 스캐너 삼
            if (p.coins >= ResCfg.Cost + 300 && (lv == 0 || p.gachas < 3 || p.coins >= p.MissileCost + ResCfg.Cost) && (p.gachas < BotGachaMax(p) || (p.enhTries < 6 && p.coins >= 1500)) && U.Chance(BotCfg.GachaChance[lv])) return BotRoomTask("gacha", 2);
            if (p.coins > 1500 && U.Chance(0.08f) && U.Chance(BotCfg.BetChance[lv])) return BotRoomTask("bet", 4); // 가끔 룰렛 (우승자 베팅은 없앰)
            // 너무 많이 쌓였으면 뭐라도 씀 (예전엔 기지 수리용으로 아끼던 버릇 때문에 쌓이기만 했음)
            if (p.coins > BotCfg.Rich[lv])
            {
                if (canFire && gameT >= BotCfg.Grace[lv] && !(tutOn && gameT < BotCfg.TutorialHold)) return BotRoomTask(p.MissileStock > 0 ? "launch" : "buy", p.MissileStock > 0 ? 3 : 1);
                if (lv > 0 && !p.shield && p.coins >= p.ShieldCost + 1500 && p.baseHP < Cfg.BaseHP * 0.7f) return BotRoomTask("buy", 1); // 방어막
                if (U.Chance(0.7f)) return BotRoomTask("gacha", 2);
                return BotRoomTask("bet", 4);
            }
            // 4.5) 채굴 연구원 기지 창고가 쌓였으면 가지러 감 (보통·어려움)
            if (p.StoreCount() >= BotCfg.StoreGo[lv] && bc < p.cap * 0.6f) return new BotAI { s = "home", tx = p.site.pos.x, tz = p.site.pos.z };
            // 5) 드릴 충전돼 있으면 광산. 보통·어려움은 광산에 눌러앉아 충전되는 대로 돌림 (가끔만 탐사)
            if (BotCfg.CampMine[lv] && !U.Chance(BotCfg.ExploreCamp[lv])) return BotRoomTask("mine", 0);
            if (p.charges >= 2) return BotRoomTask("mine", 0);
            // 6) 충전 기다리는 동안 탐사 / 황무지 광석
            Spot bestSpot = null; float sd = 1e9f;
            foreach (var sp in spots) { if (sp.cd > 0f || p.o2 < O2Trip(p, sp.x, sp.z)) continue; float d = DxzO(p, sp.x, sp.z); if (d < sd) { sd = d; bestSpot = sp; } }
            if (bestSpot != null && U.Chance(0.55f)) return new BotAI { s = "explore", tx = bestSpot.x, tz = bestSpot.z, spot = bestSpot };
            Node node = null; float nd = 1e9f;
            foreach (var n in nodes)
            {
                if (!n.alive) continue;
                float d = DxzO(p, n.t.position.x, n.t.position.z);
                if (d < BotNodeRange(p) && d < nd && p.o2 > O2Trip(p, n.t.position.x, n.t.position.z)) { nd = d; node = n; }
            }
            if (node != null) return new BotAI { s = "node", tx = node.t.position.x, tz = node.t.position.z, node = node };
            return BotRoomTask("mine", 0);
        }

        void BotSlot(Miner p)
        {
            p.charges--;
            var res = RollSlot(p);
            int mx;
            foreach (var kv in SlotPayout(res, out mx)) p.AddOre(kv.Key, kv.Value);
            if (p.Is("rock") && U.Chance(Abil.RockRare)) p.AddOre("rare", 1);
            JpSpin(p, res, mx); // 봇도 누적 잭팟에 쌓고, 터지면 가져감 (SlotPot.cs)
        }

        void UpdateBot(Miner p, float dt)
        {
            if (p.stun > 0f) return;
            if (p.ai == null)
            {
                if (BotNapping(p, dt)) return; // 난이도: 일 사이에 쉬는 시간 (Bots.cs)
                p.ai = BotThink(p);
                BotNapSet(p);
            }
            var ai = p.ai;
            // 가는 중에도 산소가 위험하면 바로 귀환
            if (ai.s != "home" && p.o2 < O2Home(p) + 4f && !BotUseO2Pack(p)) ai = p.ai = new BotAI { s = "home", tx = p.site.pos.x, tz = p.site.pos.z };
            // 유성 떨어지면 판단 다시 (팔기/귀환 중 제외)
            if (chunks.Count > 0 && ai.s != "meteor" && ai.s != "home" && ai.s != "sell" && !ai.metChecked)
            {
                ai.metChecked = true;
                var n = BotThink(p);
                if (n.s == "meteor") ai = p.ai = n;
            }
            if (ai.s == "meteor")
            {
                if (chunks.Count == 0 || (p.BagCount() >= p.cap && GoldChunk() == null)) { p.ai = null; return; }
                Chunk best = null; float bd = 1e9f;
                foreach (var c in chunks) { float d = Dxz(p, c.t.position.x, c.t.position.z); if (d < bd) { bd = d; best = c; } }
                ai.tx = best.t.position.x; ai.tz = best.t.position.z;
            }
            if (ai.s == "meteorWait")
            {
                // 버섯족: 착지 지점 근처에서 기다리다가 파편이 생기면 줍기
                if (chunks.Count > 0) { ai = p.ai = new BotAI { s = "meteor", tx = ai.tx, tz = ai.tz }; }
                else if (meteorObj == null && ai.wait > 12f) { p.ai = null; return; }
            }
            if (ai.s == "odd")
            {
                var od = ai.node as OddRock;
                if (od == null || od.t == null) { p.ai = null; return; }
            }
            if (ai.s == "node")
            {
                var nd = (Node)ai.node;
                if (nd == null || !nd.alive) { p.ai = null; return; }
                ai.tx = nd.t.position.x; ai.tz = nd.t.position.z;
            }
            // 건물 안 일이면 문으로 들어가고, 다른 일이면 방에서 먼저 나옴 (Bots.cs)
            if (BotRoomStep(p, ai, dt)) return;
            float reach = (ai.s == "meteor" || ai.s == "node") ? 0.8f : ai.s == "odd" ? 2.2f : (ai.s == "home" || ai.s == "repair") ? 6f : 2.2f; // 기지는 건물에 막히니 근처면 도착
            if (!BotWalk(p, ai, ai.tx, ai.tz, reach, dt)) return;
            MovePlayer(p, 0, 0, false, false, dt);
            ai.wait += dt;
            switch (ai.s)
            {
                case "home": if (p.o2 >= 95f && (p.StoreCount() == 0 || p.BagCount() >= p.cap || ai.wait > 4f)) p.ai = null; return;
                case "mine":
                    if (ai.wait < 1.3f) return;
                    ai.wait = 0f;
                    if (p.charges > 0 && p.BagCount() < p.cap) BotSlot(p);
                    ai.stuck += 1.3f; // 광산에 있은 시간
                    if (p.BagCount() >= p.cap * 0.8f) { p.ai = null; return; }
                    // 쉬움: 충전 다 쓰면 나감 / 보통·어려움: 광산에서 충전 기다리며 계속 (가끔 다시 생각: 코인 쓰기·운빨 이벤트)
                    if (p.charges <= 0 && (!BotCfg.CampMine[BotLv] || ai.stuck >= BotCfg.CampStay[BotLv])) p.ai = null; // 오래 있었으면 다시 생각 (대개 또 광산)
                    else if (BotCfg.CampMine[BotLv] && p.warCh >= WarCfg.MaxCharges && gameT >= BotCfg.Grace[BotLv]) p.ai = null; // 전투 슬롯 충전 꽉 참 → 발사 관제실 갈지 다시 생각
                    return;
                case "node": // 도착하면 드릴로 캘 때까지 서 있기 (DrillMine.cs 가 캠)
                    {
                        var nd2 = (Node)ai.node;
                        if (nd2 == null || !nd2.alive || p.BagCount() >= p.cap || ai.wait > 5f) p.ai = null;
                        return;
                    }
                case "meteor": // 덩이 옆에서 드릴로 다 캘 때까지
                    if ((p.BagCount() >= p.cap && GoldChunk() == null) || ai.wait > 9f || DrillTargetFor(p) == null) p.ai = null;
                    return;
                case "meteorWait": return; // 도착 후 파편 기다림 (위에서 처리)
                case "odd": // 정체불명 원석: 깨질 때까지 드릴 (Luck.cs)
                    {
                        var od2 = ai.node as OddRock;
                        if (od2 == null || od2.t == null || ai.wait > 10f || p.stun > 0f) p.ai = null;
                        return;
                    }
            }
            if (ai.wait < 1.5f) return;
            switch (ai.s)
            {
                case "sell":
                    {
                        bool nearFull = p.BagCount() >= p.cap * 0.95f;
                        int tot = 0;
                        if (BotCfg.SmartSell[BotLv]) tot = BotSmartSell(p, false); // 좋은 시세부터, 가방 반은 비움 (Bots.cs)
                        else
                        foreach (var o in DB.Ores)
                            if (p.Get(o.id) > 0 && (GoodPrice(p, o.id) || nearFull || o.id == "stone")) tot += market.Sell(p, o.id, p.Get(o.id));
                        if (tot > 0 && (U.DistXZ(me.pos, p.pos) < 50f || me.room == p.room)) Toast(p.name + L.T("이(가) 광석을 팔았어요 (+") + tot + ")");
                        BotShop(p); // 온 김에 살 것 사기
                        break;
                    }
                case "buy": // 상인 가게에서 물건 사기 (BotShop)
                    {
                        int tot = 0;
                        foreach (var o in DB.Ores)
                            if (p.Get(o.id) > 0 && GoodPrice(p, o.id)) tot += market.Sell(p, o.id, p.Get(o.id));
                        BotShop(p);
                        break;
                    }
                case "launch":
                    BotWarSpin(p); // 전투 슬롯 먼저 (WarSlot.cs)
                    if (p.MissileStock > 0 && gameT - p.lastMissile <= Cfg.MissileCool) { ai.wait = 1.4f; return; } // 콘솔 앞에서 재장전 기다림
                    if (p.MissileStock > 0)
                    {
                        var opp = Alive(p);
                        if (opp.Count == 0) break;
                        // 가진 것 중: 큰 미사일 > 지정 미사일(원하는 상대) > 정보 연구원 반격 > 보통(랜덤)
                        if (p.bigMissiles > 0) FireOwnedMissile(p, U.Pick(opp), 1);
                        else if (p.tMissiles > 0) FireOwnedMissile(p, BotTarget(p, opp), 2); // 난이도별: 복수/마무리/1등 견제 (Bots.cs)
                        else if (p.revenge != null && !p.revenge.dead) { if (FireOwnedMissile(p, p.revenge, 0)) p.revenge = null; }
                        else FireOwnedMissile(p, U.Pick(opp), 0);
                    }
                    break;
                case "gacha":
                    // 코인이 많이 쌓였으면 한 번 들어가서 여러 번 뽑음
                    for (int pull = 0, pulls = p.coins > BotCfg.Rich[BotLv] ? 3 : 1; pull < pulls; pull++)
                    {
                        if (p.gachas >= BotGachaMax(p)) break;
                        if (p.coins >= ResCfg.Cost && (p.res.Count < 2 || U.Chance(0.55f)))
                        {
                            // 연구원 뽑기 (채굴 연구원이 나오면 기지 옆에서 자동 채굴)
                            p.coins -= ResCfg.Cost; p.gachas++;
                            PullResearcher(p);
                        }
                    }
                    BotEnhance(p); // 운빨 강화도 가끔 (Enhance.cs)
                    break;
                case "bet":
                    {
                        // 가끔 룰렛 한 판 (사람처럼)
                        int stake = p.coins > BotCfg.Rich[BotLv] ? 300 : 100;
                        if (U.Chance(BotCfg.Roulette[BotLv]) && p.coins > 600) { if (U.Chance(0.48f)) { p.coins += stake; p.roundEarn += stake; } else p.coins -= stake; }
                        break;
                    }
                case "explore": Explore(p, ai.spot); break;
            }
            p.ai = null;
        }

        // ---------- 탈락 / 승리 ----------
        public List<Miner> Alive(Miner except = null) { return players.FindAll(q => !q.dead && q != except); }
        static Miner Weakest(List<Miner> l) { Miner b = l[0]; foreach (var q in l) if (q.baseHP < b.baseHP) b = q; return b; }
        static Miner Strongest(List<Miner> l) { Miner b = l[0]; foreach (var q in l) if (q.baseHP > b.baseHP) b = q; return b; }

        void BotBet(Miner p)
        {
            var alive = Alive();
            if (alive.Count < 2 || p.coins < 200) return;
            var pick = U.Chance(0.6f) ? Strongest(alive) : U.Pick(alive);
            PlaceBet(p, pick, Mathf.Min(p.coins / 2, 800));
        }

        // 우승자 베팅: 한 사람당 한 번. 배당 = 걸 때 살아 있는 기지 수
        public void PlaceBet(Miner who, Miner on, int amt)
        {
            if (who.betOn != null || amt <= 0 || on.dead) return;
            amt = Mathf.Min(amt, who.coins);
            who.coins -= amt; who.betOn = on.name; who.betAmt = amt; who.betMul = Mathf.Max(2, Alive().Count);
            if (who == me) { Sfx.Coin(); Toast(on.name + L.T("에게 ") + amt + L.T("코인 걸었어요 (맞히면 ×") + who.betMul + ")", 2); }
            else if (who.dead) Toast(L.T("탈락한 ") + who.name + L.T("이(가) 우승자 베팅을 했어요"));
        }

        void Eliminate(Miner p, Miner by)
        {
            p.dead = true; p.deadAt = gameT; p.ai = null; p.room = null; p.killer = by;
            // 미사일로 끝났으면 스킨 터짐을 먼저 다 보여 주고, 잠깐 뒤에 기지가 (그 스킨 색으로) 무너짐 (KillCam.cs)
            float delay; string theme;
            KcCollapseDelay(p, out delay, out theme);
            if (Alive().Count > 1) delay *= 0.6f; // 중간 탈락은 짧게 (KillCam.cs)
            StartCoroutine(BaseDestroyFX(p, delay, theme)); // 큰 폭발 + 연쇄 폭발 + 무너짐 + 연기 (기지 어두워짐도 여기서)
            StartKillCam(p, by, delay); // 모두의 카메라가 그 기지로 가서 슬로모션 (KillCam.cs)
            p.tr.gameObject.SetActive(false);
            Toast((p == me ? L.T("내 기지") : p.name + L.T(" 기지")) + L.T(" 파괴! ") + (by == me ? L.T("내가") : by.name + L.T("이(가)")) + L.T(" 탈락시켰어요"), p == me ? 1 : 2);
            if (p == me)
            {
                ClosePanel(true); // 탈락 안내는 연출 자막으로 (KillCam.cs)
                Sfx.Bad();
                specIdx = 0;
            }
            CosOnEliminated(p); // 탈락하면 그 자리에서 별조각 정산
            if (Alive().Count <= 1) GameOver();
        }

        public Miner winner;
        public List<Miner> standings = new List<Miner>();
        public List<string> betLines = new List<string>();

        void GameOver()
        {
            gameOver = true; paused = true;
            ClosePanel(true);
            var alive = Alive();
            winner = alive.Count > 0 ? alive[0] : players[0];
            standings = new List<Miner>(players);
            standings.Sort((a, b) => a == winner ? -1 : b == winner ? 1 : b.deadAt.CompareTo(a.deadAt));
            betLines.Clear();
            foreach (var p in players)
            {
                if (p.betOn == null) continue;
                bool win = p.betOn == winner.name;
                if (win) p.coins += p.betAmt * p.betMul;
                betLines.Add(p.name + ": " + p.betOn + L.T("에게 ") + p.betAmt + " → " + (win ? "+" + p.betAmt * p.betMul : L.T("꽝")));
            }
            // 마지막 기지가 터지는 연출(KillCam.cs)을 다 본 다음에 승리 화면
            winPending = true;
            if (!KillCamOn) ShowVictory();
        }

        bool winPending;
        void ShowVictory()
        {
            if (!winPending) return;
            winPending = false;
            // 우승자를 자기 기지 앞으로 텔레포트해서 거기서 승리 춤
            if (winner != null && !winner.dead && winner.site != null)
            {
                if (winner.riding) Dismount(winner);
                winner.room = null;
                winner.pos = HomeSpot(winner, 7f);
                winner.vy = 0f; winner.onGround = true; winner.stun = 0f;
                if (winner.ai != null) winner.ai = null;
                snapCam = true;
            }
            OpenPanel(PanelType.RoundEnd, true);
            WinFX();
            CosOnGameOver(); // 별조각 정산 + 우승자 승리 춤
            StartWinCam(); // 우승자 기지를 잠깐 비춘 뒤 1·2·3등 시상식 (KillCam.cs → Ceremony.cs)
        }
    }
}
