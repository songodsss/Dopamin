using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 봇 난이도 + 더 똑똑한 판단 ----------
    // 봇 기본 움직임은 GameSystems.cs 의 BotThink / UpdateBot. 여기는 "얼마나 잘하나"만 정함.
    //  쉬움: 생각이 느리고(멍때림), 미사일을 늦게·가끔 쏘고, 아무나 노림. 유성도 자주 놓침
    //  보통: 지금까지의 봇 + 복수(나를 친 사람을 다시 노림)·종족 능력 활용
    //  어려움: 바로바로 판단, 시세 좋을 때만 팔기, 약한 기지 마무리·1등 견제·복수, 미리 수리
    // 숫자는 BotCfg 에서만 바꾸면 됨
    public static class BotCfg
    {
        public static readonly string[] Names = { "쉬움", "보통", "어려움" };
        public static readonly string[] Descs =
        {
            "천천히 생각하고 미사일을 늦게·가끔 쏴요. 처음 하는 사람에게 추천",
            "적당히 잘해요. 맞으면 복수하고 종족 능력도 써요",
            "빠르고 계산적이에요. 약한 기지를 마무리하고 1등을 견제해요",
        };
        public static readonly float[] NapMin = { 1.6f, 0.3f, 0f };     // 일 하나 끝내고 멍때리는 시간(초)
        public static readonly float[] NapMax = { 4.0f, 1.0f, 0.25f };
        public static readonly float[] Grace = { 360f, 180f, 90f };      // 판 시작 후 이 시간 전엔 미사일 안 쏨(초)
        public static readonly float[] FireChance = { 0.35f, 0.75f, 0.95f }; // 코인 모이면 미사일 쏠 확률
        public static readonly float[] RepairAt = { 0.4f, 0.6f, 0.75f }; // 기지 체력이 이 비율 아래면 수리 생각
        public static readonly float[] RepairChance = { 0.4f, 0.7f, 1f };
        public static readonly float[] MeteorChance = { 0.3f, 0.55f, 0.85f }; // 유성 떨어지면 주우러 갈 확률
        public static readonly float[] SellRatio = { 0.75f, 0.93f, 1.0f };  // 시세가 기본값의 이 배 이상이면 "팔 만함"
        public static readonly float[] Revenge = { 0f, 0.4f, 0.5f };        // 나를 친 사람에게 되갚을 확률
        public static readonly float[] DrillSpeed = { 0.7f, 0.9f, 1f };      // 봇 드릴 캐는 속도 (DrillMine.cs)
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
            get { return NetBotLv >= 0 ? NetBotLv : Mathf.Clamp(PlayerPrefs.GetInt("bot_lv", 1), 0, 2); }
            set { PlayerPrefs.SetInt("bot_lv", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        // 난이도 고르기 버튼 줄 (종족 선택 화면 / 온라인 로비에서 같이 씀)
        void BotLvButtons(float h)
        {
            GUILayout.Label("봇 난이도", sLabel, GUILayout.Width(76), GUILayout.Height(h));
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
            // 어려움: 수리할 돈은 남겨 두고 쏨 (체력이 낮을 때)
            if (lv == 2 && p.baseHP < Cfg.BaseHP * 0.5f && p.coins < p.MissileCost + Cfg.RepairCost) return false;
            return U.Chance(BotCfg.FireChance[lv]);
        }

        bool BotWantsRepair(Miner p)
        {
            int lv = BotLv;
            if (p.baseHP >= Cfg.BaseHP || p.coins < Cfg.RepairCost + (lv == 2 ? 0 : 200) || gameT - p.lastRepair <= Cfg.RepairCool) return false;
            bool low = p.baseHP <= Cfg.BaseHP * BotCfg.RepairAt[lv];
            // 어려움: 미사일이 날아오는 중이면 미리 수리
            if (lv == 2 && !low && p.baseHP <= Cfg.BaseHP - Cfg.RepairHP) foreach (var m in missiles) if (m.target == p) { low = true; break; }
            return low && U.Chance(BotCfg.RepairChance[lv]);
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
        int BotGachaMax(Miner p) { return 2 + (int)(gameT / 180f) + (p.Is("star") && BotLv > 0 ? 3 : 0); }

        // 달릴지: 유성 쫓을 때 + 불꽃족(질주)은 멀리 갈 때 늘 달림
        bool BotRun(Miner p, BotAI ai, float dist)
        {
            if (p.o2 <= O2Home(p) + 25f) return false;
            if (ai.s == "meteor") return true;
            if (p.Is("flame") && BotLv > 0 && dist > 15f) return true;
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

        // 미사일 대상 고르기
        Miner BotTarget(Miner p, List<Miner> opp)
        {
            int lv = BotLv;
            if (lv == 0) return U.Pick(opp);
            int dmg = Cfg.Dmg(gameT);
            // 복수: 최근 2분 안에 나를 친 사람
            if (p.lastHitBy != null && !p.lastHitBy.dead && opp.Contains(p.lastHitBy) && gameT - p.lastHitAt < 120f && U.Chance(BotCfg.Revenge[lv])) return p.lastHitBy;
            if (lv == 2)
            {
                // 한두 방이면 끝나는 기지 마무리
                Miner low = Weakest(opp);
                if (low.baseHP <= dmg * 2) return low;
                // 1등 견제 (코인+체력 점수)
                if (U.Chance(0.45f)) { Miner lead = opp[0]; foreach (var q in opp) if (q.Score > lead.Score) lead = q; return lead; }
            }
            if (U.Chance(0.3f)) return Weakest(opp);
            return U.Pick(opp);
        }

        // 기지 맞았을 때 (방장/혼자 쪽에서 부름)
        void BotOnHit(Miner target, Miner from)
        {
            if (target == null || from == null || target == from) return;
            target.lastHitBy = from; target.lastHitAt = gameT;
        }
    }
}
