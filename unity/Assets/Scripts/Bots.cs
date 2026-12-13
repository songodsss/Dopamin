using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 봇 난이도 + 더 똑똑한 판단 ----------
    // 봇 기본 움직임은 GameSystems.cs 의 BotThink / UpdateBot. 여기는 "얼마나 잘하나"만 정함.
    //  쉬움: 생각이 느리고(멍때림), 미사일을 늦게·가끔 쏘고, 아무나 노림. 유성도 자주 놓침
    //  보통: 지금까지의 봇 + 복수(나를 친 사람을 다시 노림)·종족 능력 활용
    //  어려움: 바로바로 판단, 시세 좋을 때만 팔기, 약한 기지 마무리·1등 견제·복수
    // 숫자는 BotCfg 에서만 바꾸면 됨
    public static class BotCfg
    {
        public static readonly string[] Names = { L.T("쉬움"), L.T("보통"), L.T("어려움") };
        public static readonly string[] Descs =
        {
            L.T("천천히 생각하고 미사일을 늦게·가끔 쏴요. 처음 하는 사람에게 추천"),
            L.T("광산에서 꾸준히 벌고, 맞으면 복수해요. 종족 능력도 써요"),
            L.T("쉬지 않고 벌고 시세를 봐서 팔아요. 지정 미사일로 1등을 견제하고 약한 기지를 마무리해요"),
        };
        public static readonly float[] NapMin = { 1.6f, 0.3f, 0f };     // 일 하나 끝내고 멍때리는 시간(초)
        public static readonly float[] NapMax = { 4.0f, 1.0f, 0.25f };
        public static readonly float[] Grace = { 240f, 120f, 60f };      // 판 시작 후 이 시간 전엔 미사일 안 쏨(초). 돈만 쌓고 안 쓴다고 해서 줄임 (2026-12-07)
        public static readonly float[] FireChance = { 0.5f, 0.85f, 1f }; // 코인 모이면 미사일 쏠 확률
        public static readonly float[] MeteorChance = { 0.3f, 0.55f, 0.85f }; // 유성 떨어지면 주우러 갈 확률
        public static readonly float[] SellRatio = { 0.75f, 0.93f, 1.0f };  // 시세가 기본값의 이 배 이상이면 "팔 만함"
        public static readonly float[] Revenge = { 0f, 0.5f, 0.8f };        // 나를 친 사람에게 되갚을 확률
        public static readonly float[] DrillSpeed = { 0.7f, 0.9f, 1f };      // 봇 드릴 캐는 속도 (DrillMine.cs)
        public static readonly float[] GachaChance = { 0.35f, 0.6f, 0.75f }; // 코인 있으면 연구소 뽑기 갈 확률
        public static readonly int[] Rich = { 3500, 3000, 2600 };           // 이보다 많으면 뭐라도 씀 (미사일 > 뽑기 > 베팅). 미사일 1500·큰 미사일 5000 기준
        public static readonly bool[] Scanner = { false, true, true };      // 상인에서 유성 스캐너 살지
        // ---- 2026-12-12 봇 강화 ("운빨 미사일 아니면 다 이기기 쉽고, 돈도 잘 못 범") ----
        // 예전 봇: 드릴 충전(5칸)을 다 쓰면 광산을 나가서 황무지를 돌아다님 → 그동안 충전이 꽉 차서 놀고, 사람보다 수입이 훨씬 적었음
        public static readonly bool[] CampMine = { false, true, true };     // 광산에 눌러앉아 충전되는 대로 계속 돌림
        public static readonly float[] CampStay = { 0f, 18f, 30f };         // 충전 기다리며 광산에 머무는 최대 시간(초). 지나면 다시 생각
        public static readonly float[] ExploreCamp = { 0.55f, 0.15f, 0.1f }; // 광산에 있다가 탐사 지점 갈 확률 (다시 생각할 때마다)
        public static readonly bool[] SmartSell = { false, true, true };    // 시세 나쁜 광석은 들고 있다가 오르면 팔기 (가방 반은 비워 둠)
        public static readonly float[] Roulette = { 0.35f, 0.15f, 0f };     // 라운지에서 룰렛 돌릴 확률 (코인만 새어 나감)
        public static readonly float[] BetChance = { 0.3f, 0.12f, 0.08f };  // 라운지 갈 확률
        public static readonly float[] Aimed = { 0f, 0.5f, 0.85f };         // 미사일 살 때 지정 미사일(상대 고름)을 고를 확률
        public static readonly int[] O2Packs = { 0, 1, 2 };                 // 산소팩 들고 다니는 수 (멀리서 산소 떨어지면 바로 씀)
        public static readonly int[] StoreGo = { 999, 14, 8 };              // 채굴 연구원 기지 창고가 이만큼 쌓이면 가지러 감
        public static readonly float[] Threat = { 0f, 1.2f, 2.2f };         // 지정 미사일: 많이 번 사람(1등)을 노리는 정도
        public const float TutorialHold = 480f; // 튜토리얼 중엔 봇이 이 시간(초) 전엔 미사일 안 쏨
    }

    public partial class Miner
    {
        public float botNap;       // 봇: 다음 판단까지 쉬는 시간
        public Miner lastHitBy;    // 마지막으로 내 기지를 때린 사람 (봇 복수용)
        public float lastHitAt = -99f;
    }

    public partial class Game
    {
        // 0 쉬움, 1 보통, 2 어려움. 혼자 하기는 종족 선택 화면, 온라인은 방장 로비에서 고름
        public static int BotLv
        {
            get { return NetBotLv >= 0 ? NetBotLv : Mathf.Clamp(Prefs.GetInt("bot_lv", 1), 0, 2); }
            set { Prefs.SetInt("bot_lv", Mathf.Clamp(value, 0, 2)); Prefs.Save(); }
        }

        // 난이도 고르기 버튼 줄 (종족 선택 화면 / 온라인 로비에서 같이 씀)
        void BotLvButtons(float h)
        {
            GUILayout.Label(L.T("봇 난이도"), sLabel, GUILayout.Width(76), GUILayout.Height(h));
            for (int i = 0; i < 3; i++)
                if (Btn(BotCfg.Names[i], true, BotLv == i, GUILayout.Width(74), GUILayout.Height(h))) { BotLv = i; Sfx.Tick(); }
        }

        // 일 하나 끝내고 쉬는 동안이면 true (서 있음)
        bool BotNapping(Miner p, float dt)
        {
            if (p.botNap <= 0f) return false;
            p.botNap -= dt;
            MovePlayer(p, 0, 0, false, false, dt);
            return true;
        }
        void BotNapSet(Miner p) { int lv = BotLv; p.botNap = U.R(BotCfg.NapMin[lv], BotCfg.NapMax[lv]); }

        bool BotMayFire(Miner p)
        {
            int lv = BotLv;
            if (gameT < BotCfg.Grace[lv]) return false;
            if (tutOn && gameT < BotCfg.TutorialHold) return false; // 튜토리얼 하는 동안은 봐줌
            return U.Chance(BotCfg.FireChance[lv]);
        }

        float BotMeteorChance(Miner p)
        {
            float c = BotCfg.MeteorChance[BotLv];
            if (p.Is("ghost") || p.Is("planet") || p.Is("shroom")) c += 0.2f; // 유성에 강한 종족은 더 자주
            if (p.BagCount() >= p.cap) c = 0f;
            return Mathf.Clamp01(c);
        }

        float BotSellRatio(Miner p) { return BotCfg.SellRatio[BotLv]; }

        // 황무지 광석 찾는 거리: 부엉이(밤눈)는 미니맵에 보이는 만큼 멀리
        float BotNodeRange(Miner p) { return p.Is("owl") && BotLv > 0 ? Abil.OwlRadar * 0.8f : 45f; }

        // 뽑기를 몇 번까지 할지: 별족(행운)은 더 많이
        int BotGachaMax(Miner p) { return 3 + (int)(gameT / 120f) + (p.Is("star") && BotLv > 0 ? 3 : 0); }

        // 달릴지: 유성 쫓을 때 (불꽃족 질주는 2026-12-08 불붙은 미사일로 바뀜)
        bool BotRun(Miner p, BotAI ai, float dist)
        {
            if (p.o2 <= O2Home(p) + 25f) return false;
            if (ai.s == "meteor") return true;
            return BotLv == 2 && dist > 40f && p.o2 > 60f;
        }

        // 유성이 떨어지기 시작할 때: 버섯족 봇은 착지 지점을 알고 미리 출발
        void BotMeteorStart(Vector3 to)
        {
            if (Net.IsClientOnly || BotLv == 0) return;
            foreach (var p in players)
                if (p.isBot && !p.remote && !p.dead && p.Is("shroom") && p.BagCount() < p.cap && p.o2 > O2Trip(p, to.x, to.z))
                    p.ai = new BotAI { s = "meteorWait", tx = to.x + U.R(-6, 6), tz = to.z + U.R(-6, 6) };
        }

        // 미사일 대상 고르기 (지정 미사일·정보 연구원 반격에 씀. 보통/큰 미사일은 규칙대로 랜덤)
        // 쉬움: 아무나. 보통/어려움: 상대마다 점수를 매겨 뽑음
        //  - 많이 번 사람(경제 1등)일수록 ↑ → 잘하는 사람이 견제받음 (사람이든 봇이든 똑같이)
        //  - 한두 방이면 끝나는 기지 ↑ (마무리)
        //  - 최근 2분 안에 나를 친 사람 ↑ (복수)
        //  - 방어막 켜진 기지 ↓
        Miner BotTarget(Miner p, List<Miner> opp)
        {
            int lv = BotLv;
            if (lv == 0) return U.Pick(opp);
            int dmg = Cfg.Dmg(gameT);
            float maxEarn = 1f; foreach (var q in opp) maxEarn = Mathf.Max(maxEarn, q.roundEarn + q.coins * 0.5f);
            var w = new Dictionary<Miner, float>();
            foreach (var q in opp)
            {
                float v = 1f;
                v += BotCfg.Threat[lv] * (q.roundEarn + q.coins * 0.5f) / maxEarn;            // 경제 1등 견제
                if (q.baseHP <= dmg * 2) v += lv == 2 ? 3f : 1.2f;                         // 마무리
                else v += (1f - q.baseHP / (float)Cfg.BaseHP) * (lv == 2 ? 1.2f : 0.6f);   // 많이 깎인 기지
                if (q == p.lastHitBy && gameT - p.lastHitAt < 120f) v += BotCfg.Revenge[lv] * 3f; // 복수
                if (q.shield) v *= 0.5f;
                w[q] = v * v; // 차이를 더 뚜렷하게
            }
            float tot = 0f; foreach (var kv in w) tot += kv.Value;
            float r = U.R(0f, tot);
            foreach (var kv in w) { r -= kv.Value; if (r <= 0f) return kv.Key; }
            return opp[opp.Count - 1];
        }

        // 봇 산소팩: 멀리서 산소가 모자라면 집에 가는 대신 씀 (보통·어려움)
        bool BotUseO2Pack(Miner p)
        {
            if (p.o2packs <= 0 || BotLv == 0) return false;
            if (DxzO(p, p.site.pos.x, p.site.pos.z) < 30f) return false; // 집 가까우면 그냥 집으로
            UseO2Pack(p);
            return true;
        }

        // 봇 똑똑하게 팔기: 시세 좋은 것부터 팔고, 나쁜 건 들고 있다가 오르면 팖. 단, 가방 반은 비워서 계속 캘 수 있게
        int BotSmartSell(Miner p, bool all)
        {
            int tot = 0;
            var ks = new List<string>();
            foreach (var o in DB.Ores) if (p.Get(o.id) > 0) ks.Add(o.id);
            ks.Sort((a, b) => (market.m[b].price / DB.Ore(b).basePrice).CompareTo(market.m[a].price / DB.Ore(a).basePrice));
            foreach (var k in ks)
            {
                bool keep = !all && k != "stone" && !GoodPrice(p, k) && p.BagCount() <= p.cap * 0.5f;
                if (keep) continue;
                tot += market.Sell(p, k, p.Get(k));
            }
            return tot;
        }

        // 기지 맞았을 때 (방장/혼자 쪽에서 부름)
        void BotOnHit(Miner target, Miner from)
        {
            if (target == null || from == null || target == from) return;
            target.lastHitBy = from; target.lastHitAt = gameT;
            if (U.Chance(QcCfg.BotHitChance)) QcBot(target, 4); // "나 쏘지 마!" (QuickChat.cs)
        }

        // ---------- 길 찾기: 건물 문으로 드나들기 + 막힘 풀기 ----------
        // 건물 안 일: 목표는 문 발판. 들어가면 안쪽 기계 앞이 목표가 됨
        BotAI BotRoomTask(string s, int idx)
        {
            var ai = new BotAI { s = s };
            if (idx >= 0 && idx < rooms.Count) { ai.room = rooms[idx]; ai.tx = ai.room.door.x; ai.tz = ai.room.door.z; }
            else { var st = Sites[idx]; ai.tx = st.x; ai.tz = st.z; }
            return ai;
        }

        // 방 드나들기를 처리했으면 true (이번 프레임 이동 끝)
        bool BotRoomStep(Miner p, BotAI ai, float dt)
        {
            Room want = ai.room;
            // 1) 다른 일인데 방 안에 있음 → 출구 발판으로 걸어가서 나감
            if (p.room != null && p.room != want)
            {
                Vector3 ex = p.room.ExitPad;
                if (Dxz(p, ex.x, ex.z) < 1.4f || BotWalk(p, ai, ex.x, ex.z, 1.4f, dt)) BotExitRoom(p);
                return true;
            }
            // 2) 방 안 일인데 밖에 있음 → 문 발판으로 걸어가서 들어감
            if (want != null && p.room == null)
            {
                Vector3 d = want.door;
                if (Dxz(p, d.x, d.z) < 2f || BotWalk(p, ai, d.x, d.z, 2f, dt)) BotEnterRoom(p, want);
                return true;
            }
            // 3) 방 안 → 기계 앞으로 (서는 곳 한 번만 고름)
            if (want != null && !ai.stSet)
            {
                ai.stSet = true;
                Vector3 st = want.stations.Count > 0 ? want.stations[Random.Range(0, want.stations.Count)] : want.c;
                ai.tx = st.x + U.R(-0.8f, 0.8f); ai.tz = st.z + U.R(-0.5f, 0.5f);
                ai.bestD = 1e9f; ai.noProg = 0f; ai.fails = 0; ai.detourT = 0f;
            }
            return false;
        }

        void BotEnterRoom(Miner p, Room R)
        {
            if (p.riding) Dismount(p); // 탈것은 문 앞에 세워 둠 (Vehicles.cs)
            p.room = R;
            p.pos = R.inside + new Vector3(U.R(-1.5f, 1.5f), 0f, U.R(-0.5f, 0.5f));
            p.vy = 0f; p.onGround = true; p.yaw = 0f;
            PushOut(ref p.pos, 0.7f, R);
            if (p.ai != null) { p.ai.bestD = 1e9f; p.ai.noProg = 0f; p.ai.fails = 0; p.ai.detourT = 0f; }
        }

        void BotExitRoom(Miner p)
        {
            Room R = p.room;
            p.room = null;
            if (R == null) return;
            p.pos = R.outside + new Vector3(U.R(-1f, 1f), 0f, U.R(-1f, 1f));
            p.vy = 0f; p.onGround = true;
            p.yaw = Mathf.Atan2(R.outside.x - R.site.x, R.outside.z - R.site.z) * Mathf.Rad2Deg;
            PushOut(ref p.pos, 0.7f, null);
            p.pos.y = U.H(p.pos.x, p.pos.z);
            if (p.ai != null) { p.ai.bestD = 1e9f; p.ai.noProg = 0f; p.ai.fails = 0; p.ai.detourT = 0f; }
        }

        // 목표 쪽으로 걷기. 도착하면 true.
        // 앞에 건물(원)이 있으면 가까운 쪽으로 비켜 돌고, 2초 동안 가까워지지 않으면 옆으로 우회/반대쪽으로 돌기.
        // 목표가 건물 안쪽에 박혀 있어서 못 가면(근처까지 왔는데 막힘) 도착한 걸로 침. 계속 안 되면 일을 포기하고 다시 생각.
        bool BotWalk(Miner p, BotAI ai, float gx, float gz, float reach, float dt)
        {
            if ((gx - ai.lgx) * (gx - ai.lgx) + (gz - ai.lgz) * (gz - ai.lgz) > 9f) { ai.lgx = gx; ai.lgz = gz; ai.bestD = 1e9f; ai.noProg = 0f; ai.fails = 0; ai.detourT = 0f; }
            float dist = Dxz(p, gx, gz);
            if (dist <= reach) return true;
            if (dist < ai.bestD - 0.35f) { ai.bestD = dist; ai.noProg = 0f; }
            else ai.noProg += dt;
            if (ai.noProg > 1.4f && dist < reach + 3.5f) return true; // 목표가 막힌 곳 → 거의 왔으면 도착
            bool jump = false;
            if (ai.detourT <= 0f && ai.noProg > 2f)
            {
                ai.fails++; ai.noProg = 0f; ai.bestD = dist;
                if (ai.fails >= 6) { p.ai = null; MovePlayer(p, 0, 0, false, false, dt); return false; } // 포기 → 다른 일
                p.slideSide = -p.slideSide;
                float ux = (gx - p.pos.x) / dist, uz = (gz - p.pos.z) / dist, sd = (ai.fails % 2 == 0) ? 1f : -1f;
                float len = 5f + ai.fails * 1.5f;
                ai.dtx = p.pos.x - ux * 2f - uz * sd * len; ai.dtz = p.pos.z - uz * 2f + ux * sd * len;
                ai.detourT = 1.2f + ai.fails * 0.3f;
                jump = true;
            }
            float tx = gx, tz = gz;
            if (ai.detourT > 0f) { ai.detourT -= dt; tx = ai.dtx; tz = ai.dtz; }
            float dx = tx - p.pos.x, dz = tz - p.pos.z, dl = Mathf.Sqrt(dx * dx + dz * dz);
            if (dl < 0.3f) { ai.detourT = 0f; dx = gx - p.pos.x; dz = gz - p.pos.z; dl = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dz * dz)); }
            float mx = dx / dl, mz = dz / dl;
            BotSteer(p, ref mx, ref mz, dl);
            MovePlayer(p, mx, mz, BotRun(p, ai, dist), jump, dt); // 달리기: 유성·불꽃족 등
            return false;
        }

        // 가는 길 위에 있는 원(건물/돌)을 피해서 방향을 살짝 꺾음. 원 중심이 길 왼쪽이면 오른쪽으로, 오른쪽이면 왼쪽으로 (가까운 쪽)
        void BotSteer(Miner p, ref float mx, ref float mz, float dist)
        {
            float nx = -mz, nz = mx; // 길의 왼쪽 방향
            float ax = 0f, az = 0f;
            foreach (var c in colls)
            {
                float ox = c.x - p.pos.x, oz = c.y - p.pos.z;
                float along = ox * mx + oz * mz;
                if (along <= 0f || along > dist + c.z) continue; // 뒤에 있거나 목표보다 멀리
                float gap = Mathf.Sqrt(ox * ox + oz * oz) - c.z;
                if (gap > 7f) continue;
                float lat = ox * nx + oz * nz;
                float clear = c.z + 0.7f + 0.9f;
                if (Mathf.Abs(lat) >= clear) continue; // 길에서 비켜 있음
                float w = (1f - Mathf.Abs(lat) / clear) * Mathf.Clamp01(1.3f - gap / 7f);
                float side = lat >= 0f ? -1f : 1f;
                ax += nx * side * w; az += nz * side * w;
            }
            if (ax == 0f && az == 0f) return;
            mx += ax * 1.6f; mz += az * 1.6f;
            float l = Mathf.Sqrt(mx * mx + mz * mz);
            if (l > 1e-4f) { mx /= l; mz /= l; }
        }
    }
}
