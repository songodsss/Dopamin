using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Dopamin
{
    // ---------- 운빨 이벤트 4가지 (유저 결정 2026-12-07) ----------
    // 1. 미사일 대박: 가끔 2배 피해 (불발은 없음. 막히는 운은 방어 연구원 요격 하나뿐)
    // 2. 시세 폭등: 가끔 광석 하나가 잠깐 3배. 폭등이 끝나는 순간 다음 폭등 광석이 정해지고 기계족만 그걸 바로 앎
    // 3. 황금 유성: 아주 가끔 유성이 황금색. 가운데 황금 덩이를 마지막으로 깬 사람이 코인 대박
    // 4. 정체불명 원석: 황무지에 이상한 원석이 생김. 드릴로 깨면 코인/보석/공짜 미사일/돌멩이, 또는 가벼운 패널티(독가스 산소↓, 작은 폭발 기절)
    // 온라인: 방장이 다 정함. 방장 → 모두 H_LUCK, 참가자 → 방장 C_LUCK (문자열 한 줄, Net 아래쪽)
    public static class Luck
    {
        // 1) 미사일 대박
        public const float CritChance = 0.15f;  // 쏠 때마다 이 확률로 대박 (요격되는 미사일은 대박 안 남)
        public const int CritMul = 2;

        // 2) 시세 폭등
        public const float SpikeFirst = 150f;   // 첫 폭등: 판 시작 후 이 시간쯤 (± SpikeJitter)
        public const float SpikeGapMin = 140f;  // 폭등이 끝나고 다음 폭등까지 (초)
        public const float SpikeGapMax = 200f;
        public const float SpikeDur = 40f;      // 폭등 지속 (초)
        public const float SpikeMul = 3f;       // 몇 배
        public static readonly string[] SpikeOres = { "cu", "ag", "au", "sap", "eme", "dia", "met" };

        // 3) 황금 유성
        public const float GoldChance = 0.15f;  // 유성마다 이 확률로 황금 (첫 유성은 보통)
        public const int GoldHits = 5;          // 황금 덩이는 드릴로 5번 캐야 깨짐. 마지막 한 번을 캔 사람이 다 가져감
        public const int GoldCoins = 4000;      // 대박 코인

        // 4) 정체불명 원석
        public const int OddMax = 3;            // 황무지에 한 번에 최대 몇 개
        public const float OddEveryMin = 45f;   // 새로 생기는 간격 (초)
        public const float OddEveryMax = 75f;
        public const int OddHits = 3;           // 드릴로 3번 캐야 깨짐
        public const float OddSeeR = 60f;       // 미니맵에 보이는 거리 (부엉이는 Abil.OwlRadar)
        public const float GasO2 = 25f;         // 독가스: 산소 이만큼 줄어듦 (5 밑으로는 안 내려감)
        public const float BlastStun = 3f;      // 작은 폭발: 이 시간(초) 기절
        // 결과 확률 (합 100). 광석·코인을 잃는 결과는 없음
        public const float PCoins = 30, PGem = 18, PMissile = 12, PStone = 14, PGas = 14, PBlast = 12;
    }

    public partial class Miner
    {
        public float luckStunUntil;   // 원석 폭발 기절 (HUD에 "산소 패널티" 대신 "기절"로 보이게)
    }

    public partial class Game
    {
        // ===== 공통 =====
        bool LuckOwns(Miner p) { return !Net.Online || p == me || (p.isBot && !p.remote); } // 코인/가방을 이 컴퓨터가 갖고 있나
        void LuckSend(string s) { if (Net.IsHost) Net.I.SendLuck(s); }
        static string Nm(string k) { var o = DB.Ore(k); return o != null ? o.name : k; }
        static int PI(string s) { int v; int.TryParse(s, out v); return v; }
        static float PF(string s) { float v; float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v); return v; }
        static string F(float v) { return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

        void LuckBegin()
        {
            spikeOre = null; spikeNext = null; spikeLeft = 0f;
            foreach (var e in market.m.Values) e.boost = 1f;
            foreach (var o in odds) if (o.t != null) Destroy(o.t.gameObject);
            odds.Clear();
            oddAt = U.R(25f, 40f);
            JpBegin(); // 누적 잭팟 상금통 (SlotPot.cs)
            if (!Net.IsClientOnly) { spikeNext = U.Pick(Luck.SpikeOres); spikeAt = Luck.SpikeFirst + U.R(-20f, 20f); SpikeNextToast(); }
        }

        void UpdateLuck(float dt)
        {
            UpdateSpike(dt);
            UpdateOdds(dt);
        }

        public void LuckBecameHost()
        {
            foreach (var o in odds) oddSeq = Mathf.Max(oddSeq, o.id);
            if (spikeOre == null && spikeNext == null) spikeNext = U.Pick(Luck.SpikeOres);
            if (spikeOre == null && spikeAt <= gameT) spikeAt = gameT + 30f;
            SendSpike();
        }

        // ===== 1) 미사일 대박 =====
        int forceCrit = -1; // 온라인 참가자: 방장이 정해서 보내 줌

        void LuckRollCrit(Missile ms)
        {
            ms.crit = forceCrit >= 0 ? forceCrit == 1 : (!ms.guard && U.Chance(Luck.CritChance));
        }

        int MissileDmgFor(Missile ms)
        {
            int d = MissileDmgOf(ms.big) * (ms.crit ? Luck.CritMul : 1);
            if (ms.from != null && ms.from.Is("flame")) d += Mathf.RoundToInt(d * Abil.FlameMissile); // 불꽃족: 불붙은 미사일
            return d;
        }

        void LuckCritFx(Missile ms)
        {
            Vector3 c = ms.b;
            float gy = U.H(c.x, c.z) + 0.3f;
            Shockwave(new Vector3(c.x, gy, c.z), DB.Hex(0xffd23c), ms.big ? 34f : 20f, 1.1f);
            Shockwave(new Vector3(c.x, gy + 0.2f, c.z), DB.Hex(0xfff2a0), ms.big ? 22f : 12f, 0.7f);
            LightFlash(c + Vector3.up * 3f, DB.Hex(0xffd23c), 10f, 60f, 0.7f);
            for (int i = 0; i < 40; i++)
                fx.Puff(c + Vector3.up, U.Pick(new[] { DB.Hex(0xffd23c), DB.Hex(0xfff2a0), DB.Hex(0xff9a2a) }), U.R(0.5f, 1.2f), U.R(0.8f, 1.6f), new Vector3(U.R(-12, 12), U.R(6, 20), U.R(-12, 12)), 1.5f);
            Snd.BigBoom(VolAt(c, 260f));
            Sfx.Win();
            if (U.DistXZ(me.pos, c) < 90f) shake = Mathf.Max(shake, 1.4f);
        }

        // ===== 2) 시세 폭등 =====
        public string spikeOre;   // 지금 폭등 중인 광석 (없으면 null)
        public string spikeNext;  // 다음 폭등 광석 (기계족만 볼 수 있음)
        public float spikeLeft;   // 폭등 남은 시간
        float spikeAt;            // 다음 폭등 시작 (gameT, 방장만 씀)
        float spikeNextIn;        // 참가자: 다음 폭등까지 남은 시간 (화면 표시용)

        float spikeSendAcc;
        void UpdateSpike(float dt)
        {
            // 방장: 늦게 준비된 참가자도 받게 5초마다 다시 보냄
            if (Net.IsHost) { spikeSendAcc += dt; if (spikeSendAcc >= 5f) { spikeSendAcc = 0f; SendSpike(); } }
            if (spikeOre != null)
            {
                spikeLeft -= dt;
                if (spikeLeft <= 0f && !Net.IsClientOnly) EndSpike();
            }
            else if (Net.IsClientOnly) spikeNextIn = Mathf.Max(0f, spikeNextIn - dt);
            else if (spikeNext != null && gameT >= spikeAt) StartSpike(spikeNext);
        }

        void StartSpike(string k)
        {
            ApplySpike(k, Luck.SpikeDur);
            spikeNext = null;
            SendSpike();
            BotSpikeStart(k);
        }

        void EndSpike()
        {
            string was = spikeOre;
            ClearSpike(was);
            // 끝나자마자 다음 폭등 광석을 정함 → 기계족은 바로 앎 (유저 결정 2026-12-07)
            spikeNext = U.Pick(Luck.SpikeOres);
            if (spikeNext == was && U.Chance(0.7f)) spikeNext = U.Pick(Luck.SpikeOres); // 같은 게 연달아 나오는 건 드물게
            spikeAt = gameT + U.R(Luck.SpikeGapMin, Luck.SpikeGapMax);
            SpikeNextToast();
            SendSpike();
        }

        void ApplySpike(string k, float left)
        {
            Market.Entry e;
            if (k == null || !market.m.TryGetValue(k, out e)) return;
            bool fresh = spikeOre != k;
            if (spikeOre != null && spikeOre != k) ClearSpike(spikeOre);
            spikeOre = k; spikeLeft = left;
            if (fresh)
            {
                e.boost = Luck.SpikeMul;
                if (!Net.IsClientOnly) e.price *= Luck.SpikeMul; // 바로 뜀 (참가자는 방장이 보내 주는 시세를 씀)
                Toast(L.T("시세 폭등! ") + Nm(k) + L.T(" 값이 ") + (int)Luck.SpikeMul + L.T("배! (") + (int)left + L.T("초 동안)"), 2);
                Sfx.Win(); Snd.Siren(0.5f);
                if (me.Get(k) > 0) Toast(L.T("내 가방에 ") + Nm(k) + " " + me.Get(k) + L.T("개! 상인에게 달려가요"), 2);
            }
        }

        void ClearSpike(string k)
        {
            Market.Entry e;
            if (k != null && market.m.TryGetValue(k, out e)) e.boost = 1f; // 이후 서서히 원래 값으로 (시세 규칙 그대로)
            if (k != null && spikeOre == k) { Toast(Nm(k) + L.T(" 폭등 끝! 값이 다시 내려가요")); spikeOre = null; spikeLeft = 0f; }
        }

        void SpikeNextToast()
        {
            if (me != null && me.Is("robot") && spikeNext != null && !me.dead)
            {
                Toast(L.T("시세 분석: 다음 폭등은 ") + Nm(spikeNext) + L.T("! (기계족만 알아요)"), 2);
                Sfx.Coin();
            }
        }

        // 방장 → 모두: 폭등 상태 (시작/끝 때)
        void SendSpike()
        {
            if (!Net.IsHost) return;
            float nextIn = spikeOre == null ? Mathf.Max(0f, spikeAt - gameT) : 0f;
            LuckSend("spk|" + (spikeOre ?? "") + "|" + F(spikeLeft) + "|" + (spikeNext ?? "") + "|" + F(nextIn));
        }

        void ReadSpike(string[] f)
        {
            if (f.Length < 5) return;
            string on = f[1].Length > 0 ? f[1] : null, nx = f[3].Length > 0 ? f[3] : null;
            if (on != null) ApplySpike(on, PF(f[2]));
            else if (spikeOre != null) ClearSpike(spikeOre);
            bool newNext = nx != null && nx != spikeNext;
            spikeNext = nx; spikeNextIn = PF(f[4]);
            spikeAt = gameT + spikeNextIn; // 방장 넘기기로 내가 방장이 되면 이걸 이어 씀
            if (newNext && on == null) SpikeNextToast();
        }

        // 기계족 봇: 다음 폭등 광석은 안 팔고 모아 둠
        bool BotHoldsForSpike(Miner p, string k) { return p.isBot && p.Is("robot") && BotLv > 0 && spikeNext == k && spikeOre == null; }

        // 폭등 시작: 그 광석을 가진 봇은 팔러 감
        void BotSpikeStart(string k)
        {
            foreach (var p in players)
                if (p.isBot && !p.remote && !p.dead && p.Get(k) > 0 && U.Chance(BotLv == 0 ? 0.4f : 0.85f)) p.ai = BotRoomTask("sell", 1);
        }

        // ===== 3) 황금 유성 =====
        bool goldFalling;   // 지금 떨어지는 유성이 황금색
        int meteorCount;

        bool LuckRollGold() { meteorCount++; return meteorCount > 1 && U.Chance(Luck.GoldChance); }

        void GoldMeteorLook(Transform g)
        {
            var core = Toon.Prim(PrimitiveType.Sphere, g, Vector3.zero, Vector3.one * 9.5f, DB.Hex(0xffd23c), 0f, DB.Hex(0xffc020));
            core.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 황금 덩이 모양: 금빛 각진 바위 + 하늘로 솟는 빛기둥 (멀리서도 보임)
        void GoldChunkLook(Transform root)
        {
            Color gold = DB.Hex(0xffc93c);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.6f, 0.5f)), root, Vector3.zero, new Vector3(12, 25, 10), new Vector3(1f, 0.9f, 1f) * 2.6f, gold, 0.035f, gold * 0.45f);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.4f, 0.36f)), root, new Vector3(0.8f, 0.5f, -0.3f), new Vector3(-30, 60, 20), Vector3.one * 2.2f, DB.Hex(0xfff2a0), 0.03f, gold * 0.5f);
            var beam = Toon.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 40f, 0), new Vector3(1.2f, 40f, 1.2f), DB.Hex(0xfff2a0), 0f, DB.Hex(0xffd23c));
            beam.name = "beam";
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = beam.GetComponent<Collider>(); if (col != null) Destroy(col);
        }

        void SpawnGoldChunk(Vector3 c)
        {
            var root = new GameObject("meteor_gold").transform;
            root.SetParent(world, false);
            root.position = U.OnGround(c.x, c.z, 1.2f);
            GoldChunkLook(root);
            chunks.Add(new Chunk { t = root, n = Luck.GoldHits, big = true, gold = true });
        }

        // 황금 덩이를 한 번 캠 (방장/혼자). 마지막 한 번이면 대박
        void GoldHit(Miner p, Chunk ck)
        {
            ck.n--;
            if (ck.n > 0)
            {
                if (p == me) { Sfx.Pick(); Toast(L.T("황금 덩이 금 가는 중… (") + ck.n + L.T("번 남음)"), 2); }
                ck.t.localScale = Vector3.one * (0.7f + 0.3f * ck.n / Luck.GoldHits);
                return;
            }
            Destroy(ck.t.gameObject); chunks.Remove(ck);
            int slot = players.IndexOf(p);
            GoldWon(slot);
            LuckSend("gold|" + slot);
        }

        void GoldWon(int slot)
        {
            if (slot < 0 || slot >= players.Count) return;
            var p = players[slot];
            if (LuckOwns(p)) { p.coins += Luck.GoldCoins; p.roundEarn += Luck.GoldCoins; }
            LightFlash(p.pos + Vector3.up * 3f, DB.Hex(0xffd23c), 10f, 50f, 0.8f);
            for (int i = 0; i < 40; i++) fx.Puff(p.pos + Vector3.up, U.Pick(new[] { DB.Hex(0xffd23c), DB.Hex(0xfff2a0) }), U.R(0.4f, 0.9f), U.R(0.8f, 1.6f), new Vector3(U.R(-6, 6), U.R(5, 14), U.R(-6, 6)), 1.4f);
            if (p == me) { Sfx.Win(); Sfx.Coin(); Toast(L.T("황금 유성 대박! +") + Luck.GoldCoins + L.T(" 코인"), 2); }
            else Toast(p.name + L.T("이(가) 황금 유성을 깼어요! +") + Luck.GoldCoins + L.T(" 코인"), 1);
        }

        Chunk GoldChunk() { foreach (var c in chunks) if (c.gold) return c; return null; }

        // ===== 4) 정체불명 원석 =====
        public class OddRock { public int id; public Transform t; public Vector3 p; public int hits; public float warnT; }
        public readonly List<OddRock> odds = new List<OddRock>();
        int oddSeq; float oddAt;

        void UpdateOdds(float dt)
        {
            foreach (var o in odds)
            {
                if (o.t == null) continue;
                o.warnT -= dt;
                o.t.localRotation = Quaternion.Euler(0f, T * 25f + o.id * 40f, Mathf.Sin(T * 1.7f + o.id) * 4f);
                if (U.Chance(dt * 1.5f)) fx.Puff(o.p + Vector3.up * U.R(0.5f, 1.6f), U.Pick(new[] { DB.Hex(0x9a5cff), DB.Hex(0x5cfff0) }), 0.2f, 1.4f, Vector3.up * 1.5f);
            }
            if (Net.IsClientOnly || gameOver) return;
            if (gameT >= oddAt)
            {
                oddAt = gameT + U.R(Luck.OddEveryMin, Luck.OddEveryMax);
                if (odds.Count < Luck.OddMax)
                {
                    float a = U.R(0, Mathf.PI * 2f), d = U.R(Cfg.VillageR + 18f, Cfg.WorldR - 16f);
                    var o = SpawnOdd(++oddSeq, Mathf.Cos(a) * d, Mathf.Sin(a) * d);
                    LuckSend("odds|" + o.id + "|" + F(o.p.x) + "|" + F(o.p.z));
                }
            }
        }

        OddRock SpawnOdd(int id, float x, float z)
        {
            var o = new OddRock { id = id, p = U.OnGround(x, z, 0.9f), hits = Luck.OddHits };
            var root = new GameObject("odd_rock").transform;
            root.SetParent(world, false);
            root.position = o.p;
            // 보라색 각진 바위 + 하늘색으로 빛나는 금 + 위에 둥둥 뜬 물음표 빛
            Color rock = DB.Hex(0x3e2a5a), glow = DB.Hex(0x5cfff0);
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.6f, 0.55f)), root, Vector3.zero, new Vector3(10, 20, 8), new Vector3(1f, 0.95f, 1f) * 2f, rock, 0.035f, DB.Hex(0x1a0a30));
            CosBuild.MeshObj(CosBuild.Facet(CosBuild.Gem(0.38f, 0.34f)), root, new Vector3(0.7f, 0.3f, -0.2f), new Vector3(-25, 70, 15), Vector3.one * 1.6f, rock * 1.2f, 0.03f);
            Vector3[] cr = { new Vector3(0.4f, 0.4f, 0.75f), new Vector3(-0.45f, 0.1f, 0.78f), new Vector3(0.05f, -0.3f, 0.8f), new Vector3(0.75f, 0f, 0.4f), new Vector3(-0.3f, 0.65f, 0.35f), new Vector3(-0.5f, 0.1f, -0.7f) };
            for (int i = 0; i < cr.Length; i++) Toon.Prim(PrimitiveType.Sphere, root, cr[i], new Vector3(0.22f, 0.12f, 0.1f), glow, 0f, glow);
            var q = Toon.Prim(PrimitiveType.Sphere, root, new Vector3(0, 2.6f, 0), Vector3.one * 0.55f, DB.Hex(0xc8a0ff), 0f, DB.Hex(0x9a5cff));
            q.name = "orb";
            foreach (var r in root.GetComponentsInChildren<Collider>()) Destroy(r);
            o.t = root;
            odds.Add(o);
            var oo = o;
            labels.Add(new Label { pos = () => oo.p + Vector3.up * 3.6f, text = () => oo.t == null ? null : L.T("정체불명 원석 ?"), maxD = 70f });
            if (U.DistXZ(me.pos, o.p) < Luck.OddSeeR) Toast(L.T("근처에 정체불명 원석이 나타났어요! 드릴로 깨 볼까요?"));
            return o;
        }

        // 드릴로 한 번 캠 (참가자는 방장에게 요청)
        void OddHit(Miner p, OddRock o)
        {
            if (Net.IsClientOnly)
            {
                if (p != me) return;
                if (o.hits > 1) { o.hits--; Sfx.Pick(); Toast(L.T("원석에 금이 갔어요… (") + o.hits + L.T("번 남음)")); }
                Net.I.SendLuckReq("hit|" + o.id);
                return;
            }
            OddHitHost(p, o);
        }

        void OddHitHost(Miner p, OddRock o)
        {
            o.hits--;
            if (o.hits > 0)
            {
                if (p == me) { Sfx.Pick(); Toast(L.T("원석에 금이 갔어요… (") + o.hits + L.T("번 남음)")); }
                if (o.t != null) o.t.localScale = Vector3.one * (0.75f + 0.25f * o.hits / Luck.OddHits);
                return;
            }
            // 결과 정하기
            string kind = U.WPick(new Dictionary<string, float> { { "coin", Luck.PCoins }, { "gem", Luck.PGem }, { "missile", Luck.PMissile }, { "stone", Luck.PStone }, { "gas", Luck.PGas }, { "blast", Luck.PBlast } });
            int amt = 0; string ore = "";
            switch (kind)
            {
                case "coin": amt = U.RI(40, 150) * 10; break;
                case "gem": ore = U.Pick(new[] { "sap", "eme", "dia", "rare" }); amt = ore == "rare" ? 1 : U.RI(2, 3); break;
                case "missile": amt = 1; break;
                case "stone": ore = "stone"; amt = 3; break;
            }
            int slot = players.IndexOf(p);
            OddOpened(o.id, slot, kind, amt, ore);
            LuckSend("oddx|" + o.id + "|" + slot + "|" + kind + "|" + amt + "|" + ore);
        }

        // 모두: 원석이 깨짐. 깬 사람 컴퓨터가 결과를 받음
        void OddOpened(int id, int slot, string kind, int amt, string ore)
        {
            var o = odds.Find(x => x.id == id);
            Vector3 at = o != null ? o.p : (slot >= 0 && slot < players.Count ? players[slot].pos : Vector3.zero);
            if (o != null) { if (o.t != null) Destroy(o.t.gameObject); o.t = null; odds.Remove(o); }
            if (slot < 0 || slot >= players.Count) return;
            var p = players[slot];
            bool bad = kind == "gas" || kind == "blast";
            // 효과 (모두 보임)
            if (kind == "gas")
                for (int i = 0; i < 30; i++) fx.Puff(at + new Vector3(U.R(-1.5f, 1.5f), U.R(0.3f, 1.5f), U.R(-1.5f, 1.5f)), U.Pick(new[] { DB.Hex(0x8ae05a), DB.Hex(0x5aa040), DB.Hex(0xc0f080) }), U.R(1f, 2.2f), U.R(1.5f, 3f), new Vector3(U.R(-1.5f, 1.5f), U.R(0.5f, 2f), U.R(-1.5f, 1.5f)), 2.5f);
            else if (kind == "blast") { Boom(at + Vector3.up * 0.8f, 0.8f); Shockwave(new Vector3(at.x, U.H(at.x, at.z) + 0.3f, at.z), DB.Hex(0xc8a0ff), 8f, 0.5f); }
            else
            {
                LightFlash(at + Vector3.up * 2f, DB.Hex(0x9a5cff), 6f, 30f, 0.5f);
                for (int i = 0; i < 24; i++) fx.Puff(at + Vector3.up, U.Pick(new[] { DB.Hex(0x9a5cff), DB.Hex(0x5cfff0), DB.Hex(0xffffff) }), U.R(0.3f, 0.7f), U.R(0.6f, 1.2f), new Vector3(U.R(-5, 5), U.R(4, 10), U.R(-5, 5)), 1.2f);
            }
            if (!LuckOwns(p)) { if (U.DistXZ(me.pos, at) < 50f) Toast(p.name + L.T("이(가) 정체불명 원석을 깼어요") + (bad ? L.T("… 앗!") : "")); return; }
            string msg = null;
            switch (kind)
            {
                case "coin": p.coins += amt; p.roundEarn += amt; msg = L.T("원석 안에 코인이! +") + amt + L.T(" 코인"); break;
                case "gem":
                    {
                        int got = p.AddOre(ore, amt), rest = amt - got;
                        int cash = rest > 0 ? Mathf.RoundToInt(rest * market.m[ore].price) : 0;
                        if (cash > 0) { p.coins += cash; p.roundEarn += cash; }
                        msg = L.T("원석 안에 보석! ") + Nm(ore) + " +" + amt + (cash > 0 ? L.T(" (가방이 차서 ") + cash + L.T("코인으로)") : "");
                        break;
                    }
                case "missile": p.missiles += amt; msg = L.T("원석 안에 미사일이! 가방에 넣었어요. 발사 관제실에서 쏠 수 있어요"); break;
                case "stone": p.AddOre("stone", amt); msg = L.T("꽝… 그냥 돌멩이였어요"); break;
                case "gas": p.o2 = Mathf.Max(5f, p.o2 - Luck.GasO2); msg = L.T("독가스! 산소 -") + (int)Luck.GasO2; break;
                case "blast": p.stun = Mathf.Max(p.stun, Luck.BlastStun); p.luckStunUntil = gameT + Luck.BlastStun; p.drilling = false; msg = L.T("쾅! 원석이 터져서 ") + (int)Luck.BlastStun + L.T("초 기절"); break;
            }
            if (p == me && msg != null)
            {
                Toast(msg, bad ? 1 : 2);
                if (bad) Sfx.Bad(); else if (kind == "stone") Sfx.Stop(); else { Sfx.Coin(); Sfx.Win(); }
                if (bad) shake = Mathf.Max(shake, 0.6f);
            }
        }

        OddRock NearOdd(Vector3 pos, float r) { OddRock b = null; float bd = r; foreach (var o in odds) { if (o.t == null) continue; float d = U.DistXZ(pos, o.p); if (d < bd) { bd = d; b = o; } } return b; }

        // 참가자 → 방장
        public void LuckFromClient(int slot, string s)
        {
            var f = s.Split('|');
            if (f.Length < 2 || slot < 0 || slot >= players.Count) return;
            if (f[0] == "shd") { ShieldFromClient(slot, f); return; }
            if (f[0] == "jp") { JpFromClient(slot, f); return; } // 누적 잭팟 (SlotPot.cs)
            if (f[0] == "ht") { HtFromClient(slot, f); return; } // 하프타임 (Halftime.cs) // 방어막 (MissileShop.cs)
            if (f[0] == "hit")
            {
                var o = odds.Find(x => x.id == PI(f[1]));
                if (o == null || o.t == null || U.DistXZ(players[slot].pos, o.p) > 6f) return;
                OddHitHost(players[slot], o);
            }
        }

        // 방장 → 모두
        public void LuckFromHost(string s)
        {
            var f = s.Split('|');
            if (f.Length < 1) return;
            switch (f[0])
            {
                case "spk": ReadSpike(f); break;
                case "jp": JpFromHost(f); break; // 누적 잭팟 (SlotPot.cs)
                case "ht": HtFromHost(f); break; // 하프타임 (Halftime.cs)
                case "shd": ShieldFromHost(f); break; // 방어막 (MissileShop.cs)
                case "mrf": if (f.Length >= 2) MissileRefund(PI(f[1])); break; // 못 쏜 미사일 돌려받기 (GameNet.cs)
                case "gold": if (f.Length >= 2) GoldWon(PI(f[1])); break;
                case "odds": if (f.Length >= 4 && odds.Find(x => x.id == PI(f[1])) == null) SpawnOdd(PI(f[1]), PF(f[2]), PF(f[3])); break;
                case "oddx": if (f.Length >= 6) OddOpened(PI(f[1]), PI(f[2]), f[3], PI(f[4]), f[5]); break;
            }
        }

        // ===== 봇 =====
        // BotThink 에서 산소 다음에 부름: 황금 덩이 / 폭등 광석 팔기 / 정체불명 원석
        BotAI BotLuckThink(Miner p)
        {
            var gc = GoldChunk();
            if (gc != null && p.o2 > O2Trip(p, gc.t.position.x, gc.t.position.z)) return new BotAI { s = "meteor", tx = gc.t.position.x, tz = gc.t.position.z };
            if (spikeOre != null && spikeLeft > 10f && p.Get(spikeOre) > 0) return BotRoomTask("sell", 1);
            if (odds.Count > 0 && p.coins < 6000 && U.Chance(BotLv == 0 ? 0.25f : 0.5f))
            {
                var o = NearOdd(BotOut(p), p.Is("owl") ? Abil.OwlRadar : 50f);
                if (o != null && p.o2 > O2Trip(p, o.p.x, o.p.z)) return new BotAI { s = "odd", tx = o.p.x, tz = o.p.z, node = o };
            }
            return null;
        }

        // ===== 화면 =====
        void DrawLuckHUD()
        {
            if (me == null) return;
            // 폭등 중: 화면 위 가운데 띠 (모두)
            if (spikeOre != null)
            {
                var o = DB.Ore(spikeOre);
                string t = L.T("<b>시세 폭등!</b>  <color=") + Hx(o.col) + ">◆</color> " + o.name + " ×" + (int)Luck.SpikeMul + "  ·  " + Mathf.CeilToInt(Mathf.Max(0f, spikeLeft)) + L.T("초 · 지금 ") + market.Price(spikeOre) + L.T("코인");
                var st = St(sCenter, size: 18, rich: true);
                Vector2 sz = st.CalcSize(new GUIContent(t));
                float pulse = 0.75f + 0.25f * Mathf.Sin(T * 6f);
                Rect r = new Rect(VW / 2 - sz.x / 2 - 22, 108 + toasts.Count * 38, sz.x + 44, 36);
                Fill(r, new Color(1f, 0.82f, 0.24f, pulse), 18f);
                Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.12f, 0.08f, 0.02f, 0.94f), 16f);
                GUI.Label(r, t, st);
            }
            // 기계족: 다음 폭등 광석 (끝나자마자 앎)
            if (me.Is("robot") && !me.dead && spikeOre == null && spikeNext != null)
            {
                var o = DB.Ore(spikeNext);
                float left = Net.IsClientOnly ? spikeNextIn : Mathf.Max(0f, spikeAt - gameT);
                string t = "<color=" + Hx(CAccent) + L.T(">다음 폭등 예측</color>  <color=") + Hx(o.col) + ">◆</color> <b>" + o.name + "</b> ×" + (int)Luck.SpikeMul + L.T(" · 약 ") + Mathf.CeilToInt(left / 10f) * 10 + L.T("초 뒤");
                Rect r = new Rect(14, VH - 240, 300, 30);
                Box(r);
                GUI.Label(new Rect(r.x + 12, r.y + 5, r.width - 20, 22), t, St(sSmall, rich: true, wrap: false));
            }
        }

        void LuckMapMarks(System.Func<float, float, Vector2> P, System.Action<Vector2, float, Color> Dot, float k)
        {
            if (me == null) return;
            var gc = GoldChunk();
            if (gc != null)
            {
                Vector2 m = P(gc.t.position.x, gc.t.position.z);
                float pulse = 1f + Mathf.Repeat(T * 2f, 1f) * 0.7f;
                Dot(m, 5.5f * k * pulse, new Color(1f, 0.82f, 0.24f, 0.45f));
                Dot(m, 4f * k, DB.Hex(0xffd23c));
            }
            float see = me.Is("owl") ? Mathf.Max(Luck.OddSeeR, Abil.OwlRadar) : Luck.OddSeeR;
            foreach (var o in odds)
                if (o.t != null && U.DistXZ(me.pos, o.p) < see) Dot(P(o.p.x, o.p.z), 3.2f * k, DB.Hex(0x9a5cff));
        }

        void LuckEdgeMarkers()
        {
            var gc = GoldChunk();
            if (gc != null) EdgeMarker(gc.t.position + Vector3.up * 3f, L.T("황금 유성 ") + Mathf.RoundToInt(U.DistXZ(gc.t.position, me.pos)) + L.T("m · 먼저 깨면 +") + Luck.GoldCoins, DB.Hex(0xffc93c), DB.Hex(0x2a1700));
            else if (goldFalling && meteorObj != null) EdgeMarker(meteorTo + Vector3.up * 2f, L.T("황금 유성 낙하 중! ") + Mathf.RoundToInt(U.DistXZ(meteorTo, me.pos)) + "m", DB.Hex(0xffc93c), DB.Hex(0x2a1700));
        }
    }

    // ---------- 전송 ----------
    public partial class Net
    {
        const byte C_LUCK = 13, H_LUCK = 34;

        public void SendLuck(string s)
        {
            if (!CanSend) return;
            var w = W(512);
            try { w.WriteByteSafe(H_LUCK); w.WriteValueSafe(s, false); ToClients(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }

        public void SendLuckReq(string s)
        {
            if (!CanSend) return;
            var w = W(512);
            try { w.WriteByteSafe(C_LUCK); w.WriteValueSafe(s, false); ToHost(ref w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }
    }
}
