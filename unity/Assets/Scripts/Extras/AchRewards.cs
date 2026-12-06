using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 업적 → 꾸미기 보상 ----------
    // 업적(Ach.cs)을 따면 별조각을 주고, 꾸미기(Cosmetics.cs)의 "ach:키" 아이템을 열어 줌.
    // 한 업적의 보상은 한 번만 (PlayerPrefs "achr_업적id"). 꾸미기가 생기기 전에 딴 업적도 처음 켤 때 한 번 챙겨 줌.
    // 숫자는 Claude 기본안: 보통 업적 별조각 20, 숨은 업적 40.
    public static class AchRewards
    {
        public const int Shards = 20, HiddenShards = 40;

        // 업적 id → 꾸미기 아이템의 unlock 키 ("ach:" 뒤)
        static readonly Dictionary<string, string> CosKey = new Dictionary<string, string>
        {
            { "ACH_FIRST_WIN", "firstwin" },
            { "ACH_WINS_10", "wins10" },
            { "ACH_JACKPOT_10", "jackpot10" },
            { "ACH_HITS_30", "hits30" },
            { "ACH_ALL_RACES_PLAYED", "allraces" },
        };

        // 보상을 주고 화면에 보일 한 줄을 돌려줌 (이미 받았으면 null)
        public static string Give(string achId)
        {
            var d = Ach.Def(achId);
            if (d == null || PlayerPrefs.GetInt("achr_" + achId, 0) == 1) return null;
            PlayerPrefs.SetInt("achr_" + achId, 1);
            int n = d.hidden ? HiddenShards : Shards;
            Cos.AddShards(n, "업적 " + d.name);
            var got = new List<string> { "별조각 +" + n };
            string key;
            if (CosKey.TryGetValue(achId, out key))
                foreach (var it in Cos.Items)
                    if (it.unlock == "ach:" + key)
                    {
                        if (!Cos.Owns(it.id)) got.Add(Cos.SlotName(it.slot) + " " + it.name);
                        Cos.Unlock(it.id, "업적 " + d.name);
                    }
            PlayerPrefs.Save();
            return string.Join(" · ", got.ToArray());
        }

        // 예전에 딴 업적의 보상 챙기기 (게임 켤 때 한 번)
        public static void CatchUp()
        {
            foreach (var d in Ach.Defs) if (Ach.Has(d.id)) Give(d.id);
        }
    }
}
