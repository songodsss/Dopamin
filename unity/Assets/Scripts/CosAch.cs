using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 꾸미기 업적 (난이도 4단계: 동 < 은 < 금 < 전설) ----------
    // 아이템의 unlock 이 "ach:키" 면 그 업적을 달성할 때 열림.
    // 단계가 높을수록 아이템이 화려함 (빛남, 움직임, 반짝이, 미사일은 터지는 연출이 커짐).
    // 옛 키 firstwin / wins10 / jackpot10 / hits30 / allraces 는 다른 코드(업적 보상)가 쓰니 이름 유지.
    public class CosAch
    {
        public string key, name, unit;
        public int tier, target;
        public System.Func<CosSave, int> stat;
    }

    public static partial class Cos
    {
        static CosAch A(string key, int tier, string name, string unit, int target, System.Func<CosSave, int> stat)
        {
            return new CosAch { key = key, tier = tier, name = name, unit = unit, target = target, stat = stat };
        }

        public static readonly CosAch[] Achs =
        {
            // 동
            A("firstwin", 1, "첫 승리", "승", 1, s => s.wins),
            A("games5", 1, "5판 하기", "판", 5, s => s.games),
            A("hits10", 1, "미사일 명중 10번", "명중", 10, s => s.hits),
            A("jackpot3", 1, "잭팟 3번", "잭팟", 3, s => s.jackpots),
            A("played4", 1, "종족 4개로 해보기", "종족", 4, s => s.played.Count),
            A("kills1", 1, "기지 처음 부수기", "기지", 1, s => s.kills),
            A("bets1", 1, "우승자 베팅 맞히기", "적중", 1, s => s.betsWon),
            // 은
            A("games25", 2, "25판 하기", "판", 25, s => s.games),
            A("wins5", 2, "5번 우승", "승", 5, s => s.wins),
            A("kills3", 2, "기지 3개 부수기", "기지", 3, s => s.kills),
            A("bets3", 2, "우승자 베팅 3번 맞히기", "적중", 3, s => s.betsWon),
            A("jackpot10", 2, "잭팟 10번", "잭팟", 10, s => s.jackpots),
            A("hits30", 2, "미사일 명중 30번", "명중", 30, s => s.hits),
            A("allraces", 2, "12종족 모두 해보기", "종족", 12, s => s.played.Count),
            // 금
            A("wins10", 3, "10번 우승", "승", 10, s => s.wins),
            A("kills25", 3, "기지 25개 부수기", "기지", 25, s => s.kills),
            A("flawless1", 3, "기지 체력 가득인 채로 우승", "번", 1, s => s.flawless),
            A("comeback1", 3, "기지 체력 30 이하에서 역전 우승", "번", 1, s => s.comebacks),
            A("games100", 3, "100판 하기", "판", 100, s => s.games),
            A("jackpot30", 3, "잭팟 30번", "잭팟", 30, s => s.jackpots),
            A("bets10", 3, "우승자 베팅 10번 맞히기", "적중", 10, s => s.betsWon),
            A("hits100", 3, "미사일 명중 100번", "명중", 100, s => s.hits),
            // 전설
            A("wonraces12", 4, "12종족 모두로 1번씩 우승", "종족", 12, s => s.wonRaces.Count),
            A("jackpot100", 4, "잭팟 100번", "잭팟", 100, s => s.jackpots),
            A("wins50", 4, "50번 우승", "승", 50, s => s.wins),
            A("hits300", 4, "미사일 명중 300번", "명중", 300, s => s.hits),
        };

        public static readonly string[] TierNames = { "", "동", "은", "금", "전설" };
        public static readonly Color[] TierCols = { Color.white, new Color(0.85f, 0.55f, 0.32f), new Color(0.8f, 0.85f, 0.95f), new Color(1f, 0.82f, 0.25f), new Color(1f, 0.45f, 0.85f) };

        public static CosAch Ach(string key) { foreach (var a in Achs) if (a.key == key) return a; return null; }

        public static CosAch AchOf(CosItem it)
        {
            return it != null && it.unlock.StartsWith("ach:") ? Ach(it.unlock.Substring(4)) : null;
        }

        public static int TierOf(string unlock)
        {
            if (unlock == null || !unlock.StartsWith("ach:")) return 0;
            var a = Ach(unlock.Substring(4));
            return a == null ? 1 : a.tier;
        }

        public static int Progress(CosAch a) { Load(); return Mathf.Min(a.stat(S), a.target); }
        public static bool Done(CosAch a) { Load(); return a.stat(S) >= a.target; }

        // 업적 확인 → 새로 열린 아이템 이름을 list 에 넣음
        public static void CheckAch(List<string> list)
        {
            Load();
            foreach (var a in Achs)
            {
                if (!Done(a)) continue;
                foreach (var it in Items)
                    if (it.unlock == "ach:" + a.key && !S.owned.Contains(it.id))
                    {
                        S.owned.Add(it.id);
                        if (list != null) list.Add("[" + TierNames[a.tier] + "] " + SlotName(it.slot) + " · " + it.name);
                    }
            }
        }

        // 판이 끝났을 때 우승자 베팅을 맞힘 (탈락해서 이미 정산한 뒤에도 부를 수 있음)
        public static List<string> BetWon()
        {
            Load();
            S.betsWon++;
            var list = new List<string>();
            CheckAch(list);
            Save();
            return list;
        }
    }
}
