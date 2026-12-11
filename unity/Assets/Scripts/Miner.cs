using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    public class BaseSite
    {
        public int idx;
        public Vector3 pos;
        public Transform tr;
        public string design;              // 꾸미기 기지 디자인 (null = 아직 안 입힘)
        public Transform cos;              // 디자인 모양 (기본 돔이면 null)
        public System.Action<float> anim;  // 디자인 움직임 (깃발/날개/꼬리…)
    }

    public class BotAI
    {
        public string s;
        public float tx, tz, wait, stuck;
        public Spot spot;
        public object node;
        public bool metChecked;
        // 건물 안 일(팔기/뽑기/발사/베팅/슬롯): 문 발판까지 걸어가서 들어감 (Bots.cs BotRoomStep)
        public Room room;
        public bool stSet;
        // 길 막힘 감지 (Bots.cs BotWalk)
        public float bestD = 1e9f, noProg, detourT, dtx, dtz, lgx = 1e9f, lgz = 1e9f;
        public int fails;
    }

    // 플레이어 / 봇 공용 데이터
    public partial class Miner
    {
        public RaceDef race;
        public bool isBot;
        public string name;
        public int coins = Cfg.StartCoins;
        public readonly Dictionary<string, int> bag = new Dictionary<string, int>();
        public int cap;
        public int baseHP = Cfg.BaseHP;
        public bool dead;           // 기지가 부서져 탈락
        public float deadAt, lastRepair = -99f;
        public string betOn; public int betAmt, betMul; // 우승자 베팅
        public BaseSite site;
        public Room room; // 건물 안에 있으면 그 방
        public bool remote;  // 온라인: 다른 컴퓨터가 움직이는 캐릭터
        public ulong steamId; // 온라인: 그 사람 스팀 ID (프로필 8번째 칸, 없으면 0). 음성 음소거/신고에 씀
        public bool running; // 달리는 중 (온라인 불꽃 자국용)
        public Miner killer; // 내 기지를 부순 사람

        public Transform tr;
        public CharVisual vis;
        public Vector3 pos;
        public float yaw, vy, moving, trailAcc;
        public bool onGround = true;
        public float o2 = 100f, stun, boost;

        public Dictionary<string, float> slotW = new Dictionary<string, float>
        {
            { "cu", 44 }, { "ag", 26 }, { "au", 14 }, { "sap", 8 }, { "eme", 5 }, { "dia", 3 }
        };
        public int charges = 5, maxCh = 5;
        public float chTime = 4f, chAcc;
        public bool scanner;
        public int roundEarn;
        public BotAI ai;
        public bool chargeMsg;
        public float lastMissile = -99f;
        public int gachas;

        public bool Is(string raceId) { return race.id == raceId; }

        public int BagCount()
        {
            int s = 0;
            foreach (var kv in bag) s += kv.Value;
            return s;
        }

        public int Get(string k)
        {
            int v;
            return bag.TryGetValue(k, out v) ? v : 0;
        }

        public int AddOre(string k, int n)
        {
            int take = Mathf.Max(0, Mathf.Min(n, cap - BagCount()));
            if (take > 0) bag[k] = Get(k) + take;
            return take;
        }

        public void Remove(string k, int n) { bag[k] = Mathf.Max(0, Get(k) - n); }

        public int Score { get { return coins + baseHP * Cfg.ScoreHpMul; } }
        public bool SeesMeteor { get { return scanner || Is("shroom"); } }
        public bool gliding; // 솜털족 활공 중
        public float slideSide = 1f; // 건물에 정면으로 부딪쳤을 때 돌아 나갈 방향 (+1/-1)

        // 종족 능력이 반영된 걷기 속도 배수 (유령 빠름, 젤리는 짐 많으면 느림)
        public float RaceSpeed
        {
            get
            {
                float k = Is("ghost") ? Abil.GhostSpeed : 1f;
                if (Is("jelly") && cap > 0) k *= 1f - Abil.JellySlowMax * Mathf.Clamp01((BagCount() / (float)cap - 0.5f) / 0.5f);
                return k;
            }
        }
    }

    public class Spot
    {
        public string id, name;
        public float a, d, x, z, cd;
        public Spot(string id, string name, float a, float d)
        {
            this.id = id; this.name = name; this.a = a; this.d = d;
            x = Mathf.Cos(a) * d; z = Mathf.Sin(a) * d;
        }
    }

    public class Market
    {
        public class Entry
        {
            public float price, pressure, trend, nextTrend;
            public float boost = 1f; // 시세 폭등 배수 (Luck.cs)
            public readonly List<float> hist = new List<float>();
        }

        public readonly Dictionary<string, Entry> m = new Dictionary<string, Entry>();
        float acc, histAcc;
        public bool remote; // 온라인 참가자: 시세는 방장이 정해서 보내 줌
        public static System.Action<Miner, string, int> OnSold; // 온라인: 판 양을 방장에게 알림

        public Market()
        {
            foreach (var o in DB.Ores) m[o.id] = new Entry { price = o.basePrice, nextTrend = 0f };
        }

        float Target(string k, float pressure, float trend)
        {
            float b = DB.Ore(k).basePrice;
            return Mathf.Max(b * 0.25f, b * (1f - pressure + trend)) * m[k].boost;
        }

        public void Update(float dt)
        {
            acc += dt; histAcc += dt;
            if (remote) acc = 0f;
            while (acc >= 1f)
            {
                acc -= 1f;
                foreach (var kv in m)
                {
                    var e = kv.Value;
                    e.pressure *= 0.986f; // 안 팔리면 서서히 회복
                    e.trend = e.nextTrend;
                    e.nextTrend = Mathf.Clamp(e.trend * 0.85f + U.R(-0.035f, 0.035f), -0.2f, 0.2f);
                    float tgt = Target(kv.Key, e.pressure, e.trend);
                    e.price += (tgt - e.price) * 0.15f; // 판 뒤 '서서히' 떨어짐
                }
            }
            if (histAcc >= 2f)
            {
                histAcc = 0f;
                foreach (var e in m.Values) { e.hist.Add(e.price); if (e.hist.Count > 40) e.hist.RemoveAt(0); }
            }
        }

        // 기계족: 다음 움직임 예측 (+ 오름, - 내림)
        public float Predict(string k)
        {
            var e = m[k];
            return (Target(k, e.pressure * 0.986f, e.nextTrend) - e.price) * 0.15f;
        }

        public int Price(string k) { return Mathf.RoundToInt(m[k].price); }

        // 전량 현재가로 판매 → 판 만큼 압력 증가
        public int Sell(Miner p, string k, int n)
        {
            n = Mathf.Min(n, p.Get(k));
            if (n <= 0) return 0;
            int got = Mathf.RoundToInt(n * m[k].price * (1f + p.SellBonus)); // 상인 연구원 보너스
            p.Remove(k, n);
            p.coins += got;
            p.roundEarn += got;
            m[k].pressure += n * 0.025f * (p.Is("shell") ? 0.5f : 1f);
            if (OnSold != null) OnSold(p, k, n);
            Ach.Sold(p, got);
            return got;
        }
    }
}
