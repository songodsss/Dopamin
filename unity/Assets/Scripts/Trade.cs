using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dopamin
{
    // ---------- 플레이어끼리 거래 ----------
    // 가까운 광부에게 [Y] → 상대가 [Y]로 수락 → 거래 창이 열림.
    // 둘 다 코인/광석을 올리고, 둘 다 "수락"을 누르면 그 순간 바뀜. 내용이 바뀌면 수락은 풀림.
    // 봇과 거래할 땐 봇 쪽 칸도 내가 골라서 "이거 주면 이거 줄게" 제안 → 봇이 시세로 따져 수락/거절.
    //
    // 판정은 한 곳에서만 함 (혼자 하기 = 내 컴퓨터, 온라인 = 방장). 참가자는 C_TRADE 로 요청만 보내고
    // 방장이 H_TRADE 로 결과를 알려 줌. 서로 줄 것은 각자 자기 컴퓨터에서 빼고 받음.
    public static class TradeCfg
    {
        public const float Range = 7f;       // 이 거리 안의 광부에게 거래 신청
        public const float KeepRange = 22f;  // 거래 중 이만큼 멀어지면 취소
        public const float AskTime = 12f;    // 신청에 답할 시간
        public const float BotThink = 0.9f;  // 봇이 제안 보고 답하는 시간
        // 봇이 받는 값어치 ≥ 주는 값어치 × 이것 이면 수락 (쉬움은 조금 손해도 봐줌, 어려움은 이득을 원함)
        public static readonly float[] BotGreed = { 0.85f, 1.0f, 1.15f };
    }

    // 거래에 올린 연구원 (올릴 때의 등급/레벨/종족)
    public class ResSnap
    {
        public int grade, lv = 1;
        public string race;
    }

    public class TradeOff
    {
        public int coins;
        public readonly Dictionary<string, int> ores = new Dictionary<string, int>();
        public readonly Dictionary<string, ResSnap> res = new Dictionary<string, ResSnap>(); // 연구원 id → 정보

        public int Get(string k) { int v; return ores.TryGetValue(k, out v) ? v : 0; }
        public void Set(string k, int n) { if (n <= 0) ores.Remove(k); else ores[k] = n; }
        public int OreCount() { int s = 0; foreach (var kv in ores) s += kv.Value; return s; }
        public bool Empty { get { return coins <= 0 && OreCount() == 0 && res.Count == 0; } }

        // 봇이 따지는 연구원 값어치 (봇 종족과 같으면 더 쳐줌)
        public int ResWorth(Miner viewer)
        {
            int v = 0;
            foreach (var kv in res) v += ResCfg.Worth(kv.Value.grade, kv.Value.lv, kv.Value.race, viewer);
            return v;
        }

        public int Value(Market m)
        {
            int v = coins;
            foreach (var kv in ores) v += kv.Value * m.Price(kv.Key);
            return v;
        }

        // "코인;cu:3,ag:1;mine:2:3:rock,o2:0:1:jelly"
        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append(coins).Append(';');
            foreach (var kv in ores) sb.Append(kv.Key).Append(':').Append(kv.Value).Append(',');
            sb.Append(';');
            foreach (var kv in res) sb.Append(kv.Key).Append(':').Append(kv.Value.grade).Append(':').Append(kv.Value.lv).Append(':').Append(kv.Value.race).Append(',');
            return sb.ToString();
        }

        public static TradeOff Parse(string s)
        {
            var o = new TradeOff();
            if (string.IsNullOrEmpty(s)) return o;
            var p = s.Split(';');
            int.TryParse(p[0], out o.coins);
            o.coins = Mathf.Max(0, o.coins);
            if (p.Length > 1)
                foreach (var e in p[1].Split(','))
                {
                    var f = e.Split(':');
                    int n;
                    if (f.Length == 2 && int.TryParse(f[1], out n) && n > 0 && DB.Ore(f[0]) != null) o.ores[f[0]] = n;
                }
            if (p.Length > 2)
                foreach (var e in p[2].Split(','))
                {
                    var f = e.Split(':');
                    int g, lv;
                    if (f.Length == 4 && Game.ResDefOf(f[0]) != null && int.TryParse(f[1], out g) && int.TryParse(f[2], out lv))
                        o.res[f[0]] = new ResSnap { grade = Mathf.Clamp(g, 0, 2), lv = Mathf.Clamp(lv, 1, ResCfg.MaxLv), race = f[3] };
                }
            return o;
        }

        // 가진 만큼만
        public void ClampTo(Miner p)
        {
            coins = Mathf.Clamp(coins, 0, p.coins);
            foreach (var k in new List<string>(ores.Keys)) Set(k, Mathf.Min(ores[k], p.Get(k)));
            // 연구원: 지금 가진 것만, 정보는 실제 값으로
            foreach (var k in new List<string>(res.Keys))
            {
                var r = p.R(k);
                if (r == null) res.Remove(k);
                else res[k] = Snap(r);
            }
        }

        public static ResSnap Snap(Researcher r) { return new ResSnap { grade = r.grade, lv = r.lv, race = r.race }; }

        public static TradeOff Holdings(Miner p)
        {
            var o = new TradeOff { coins = p.coins };
            foreach (var kv in p.bag) if (kv.Value > 0) o.ores[kv.Key] = kv.Value;
            foreach (var kv in p.res) o.res[kv.Key] = Snap(kv.Value);
            return o;
        }
    }

    public partial class Game
    {
        // ===== 판정하는 쪽 (혼자 하기 / 방장) =====
        class TradeSess
        {
            public int[] who = new int[2];
            public TradeOff[] off = { new TradeOff(), new TradeOff() };
            public bool[] ready = new bool[2];
            public int ver = 1;
            public float botT = -1f;
            public string botNote = "";
        }
        class TradeAsk { public int from, to; public float t; }
        readonly List<TradeSess> tSess = new List<TradeSess>();
        readonly List<TradeAsk> tAsks = new List<TradeAsk>();

        // ===== 내 화면 쪽 =====
        int tWith = -1, tVer, tAskFrom = -1;
        float tAskT, tCool, tClampT;
        TradeOff tMine = new TradeOff(), tTheirs = new TradeOff(), tBotHave;
        bool tMyReady, tTheirReady;
        string tNote = "";

        int MyIdx { get { return players.IndexOf(me); } }
        bool LocalBot(int i) { return i >= 0 && i < players.Count && players[i].isBot && !players[i].remote; }
        bool BotTrading(Miner p) { int i = players.IndexOf(p); return SessOf(i) != null; }
        TradeSess SessOf(int i) { foreach (var s in tSess) if (s.who[0] == i || s.who[1] == i) return s; return null; }

        // 내 행동 → 판정하는 곳으로
        void TradeAct(string msg)
        {
            if (Net.IsClientOnly) Net.I.SendTrade(msg);
            else TradeHandle(MyIdx, msg);
        }

        // 판정 결과 → 그 사람에게
        void TradeTell(int to, string msg)
        {
            if (to < 0 || to >= players.Count) return;
            if (players[to] == me) TradeOnEvent(msg);
            else if (LocalBot(to)) return; // 봇은 판정하는 쪽에서 바로 처리
            else if (Net.IsHost) Net.I.SendTradeTo(to, msg);
        }

        // ---------- 판정 ----------
        public void TradeHandle(int from, string msg)
        {
            if (from < 0 || from >= players.Count || string.IsNullOrEmpty(msg)) return;
            var a = msg.Split('|');
            var me_ = players[from];
            switch (a[0])
            {
                case "req":
                    {
                        int to;
                        if (a.Length < 2 || !int.TryParse(a[1], out to) || to == from || to < 0 || to >= players.Count) return;
                        var q = players[to];
                        if (me_.dead || q.dead || SessOf(from) != null) return;
                        if (SessOf(to) != null) { TradeTell(from, "note|" + q.name + L.T("님은 다른 광부와 거래 중이에요")); return; }
                        if (U.DistXZ(me_.pos, q.pos) > TradeCfg.Range + 4f || me_.room != q.room) return;
                        if (LocalBot(to)) { TradeStart(from, to); return; }
                        tAsks.RemoveAll(x => x.from == from);
                        tAsks.Add(new TradeAsk { from = from, to = to, t = TradeCfg.AskTime });
                        TradeTell(to, "ask|" + from);
                        TradeTell(from, "note|" + q.name + L.T("님에게 거래를 신청했어요"));
                        break;
                    }
                case "yes":
                case "no":
                    {
                        int asker;
                        if (a.Length < 2 || !int.TryParse(a[1], out asker)) return;
                        var ask = tAsks.Find(x => x.from == asker && x.to == from);
                        if (ask == null) return;
                        tAsks.Remove(ask);
                        if (a[0] == "no") { TradeTell(asker, "note|" + me_.name + L.T("님이 거래를 거절했어요")); return; }
                        if (SessOf(asker) != null || SessOf(from) != null || players[asker].dead || me_.dead) { TradeTell(from, L.T("note|지금은 거래할 수 없어요")); return; }
                        TradeStart(asker, from);
                        break;
                    }
                case "off":
                    {
                        var s = SessOf(from);
                        int side;
                        if (s == null || a.Length < 3 || !int.TryParse(a[1], out side)) return;
                        int mine = s.who[0] == from ? 0 : 1;
                        int idx = side == 0 ? mine : 1 - mine;
                        if (idx != mine && !LocalBot(s.who[idx])) return; // 상대 칸은 봇일 때만 고를 수 있음
                        var o = TradeOff.Parse(a[2]);
                        if (LocalBot(s.who[idx]) || players[s.who[idx]] == me) o.ClampTo(players[s.who[idx]]);
                        s.off[idx] = o;
                        s.ready[0] = s.ready[1] = false;
                        s.ver++;
                        s.botNote = "";
                        if (LocalBot(s.who[0]) || LocalBot(s.who[1])) s.botT = TradeCfg.BotThink;
                        TradeSendState(s);
                        break;
                    }
                case "rdy":
                    {
                        var s = SessOf(from);
                        int v;
                        if (s == null || a.Length < 3 || !int.TryParse(a[1], out v) || v != s.ver) return;
                        s.ready[s.who[0] == from ? 0 : 1] = a[2] == "1";
                        TradeSendState(s);
                        TradeTryFinish(s);
                        break;
                    }
                case "x":
                    {
                        var s = SessOf(from);
                        if (s != null) TradeEnd(s, me_.name + L.T("님이 거래를 취소했어요"), from);
                        break;
                    }
            }
        }

        void TradeStart(int a, int b)
        {
            tAsks.RemoveAll(x => x.from == a || x.from == b || x.to == a || x.to == b);
            var s = new TradeSess();
            s.who[0] = a; s.who[1] = b;
            tSess.Add(s);
            if (LocalBot(b)) s.botNote = L.T("뭘 바꿀래요? 내 쪽 칸도 골라서 제안해 봐요");
            TradeTell(a, "open|" + b);
            TradeTell(b, "open|" + a);
            TradeSendState(s);
        }

        void TradeSendState(TradeSess s)
        {
            for (int i = 0; i < 2; i++)
            {
                int other = s.who[1 - i];
                string have = LocalBot(other) ? TradeOff.Holdings(players[other]).ToString() : "";
                TradeTell(s.who[i], "st|" + s.ver + "|" + s.off[i] + "|" + s.off[1 - i] + "|" + (s.ready[i] ? 1 : 0) + "|" + (s.ready[1 - i] ? 1 : 0) + "|" + have + "|" + s.botNote.Replace("|", " "));
            }
        }

        void TradeTryFinish(TradeSess s)
        {
            if (!s.ready[0] || !s.ready[1]) return;
            tSess.Remove(s);
            for (int i = 0; i < 2; i++)
            {
                if (LocalBot(s.who[i])) TradeApply(players[s.who[i]], s.off[i], s.off[1 - i]);
                else TradeTell(s.who[i], "done|" + s.off[i] + "|" + s.off[1 - i] + "|" + players[s.who[1 - i]].name);
            }
        }

        void TradeEnd(TradeSess s, string why, int except = -1)
        {
            tSess.Remove(s);
            for (int i = 0; i < 2; i++) TradeTell(s.who[i], "end|" + (s.who[i] == except ? "" : why));
        }

        // 서로 줄 것 빼고 받기 (가진 만큼만 빠짐). 연구원은 넘기면 내 쪽에서 빠지고, 받은 쪽에 같은 연구원이 있으면 합쳐짐
        void TradeApply(Miner p, TradeOff give, TradeOff get)
        {
            p.coins -= Mathf.Min(give.coins, p.coins);
            foreach (var kv in give.ores) { int n = Mathf.Min(kv.Value, p.Get(kv.Key)); if (n > 0) p.bag[kv.Key] = p.Get(kv.Key) - n; }
            foreach (var kv in give.res) RemoveResearcher(p, kv.Key);
            p.coins += get.coins;
            foreach (var kv in get.ores) p.bag[kv.Key] = p.Get(kv.Key) + kv.Value;
            foreach (var kv in get.res)
            {
                bool had = p.R(kv.Key) != null;
                var r = GiveResearcher(p, kv.Key, kv.Value.grade, kv.Value.lv, kv.Value.race);
                if (p == me && r != null) Toast(r.def.name + (had ? L.T(" 합쳐짐 → ") : L.T(" 합류! ")) + new string('★', r.grade + 1) + " Lv" + r.lv + (me.Kin(r) ? L.T(" (동족 보너스)") : ""), 2);
            }
        }

        // 판정하는 쪽: 신청 만료, 멀어짐/탈락 취소, 봇 답변
        void TradeTickArbiter(float dt)
        {
            for (int i = tAsks.Count - 1; i >= 0; i--)
            {
                var k = tAsks[i];
                k.t -= dt;
                if (k.t <= 0f || k.to >= players.Count) { tAsks.RemoveAt(i); TradeTell(k.from, L.T("note|거래 신청에 답이 없어요")); }
            }
            for (int i = tSess.Count - 1; i >= 0; i--)
            {
                var s = tSess[i];
                if (s.who[0] >= players.Count || s.who[1] >= players.Count) { tSess.RemoveAt(i); continue; }
                Miner p0 = players[s.who[0]], p1 = players[s.who[1]];
                if (p0.dead || p1.dead || p0.room != p1.room || U.DistXZ(p0.pos, p1.pos) > TradeCfg.KeepRange) { TradeEnd(s, L.T("거리가 멀어져서 거래가 취소됐어요")); continue; }
                if (s.botT > 0f)
                {
                    s.botT -= dt;
                    if (s.botT <= 0f) TradeBotDecide(s);
                }
            }
        }

        void TradeBotDecide(TradeSess s)
        {
            int b = LocalBot(s.who[1]) ? 1 : 0;
            var bot = players[s.who[b]];
            s.off[b].ClampTo(bot);
            int give = s.off[b].Value(market) + s.off[b].ResWorth(bot), get = s.off[1 - b].Value(market) + s.off[1 - b].ResWorth(bot);
            if (s.off[b].Empty && s.off[1 - b].Empty) { s.ready[b] = false; s.botNote = L.T("뭘 바꿀래요?"); }
            else if (s.off[b].Empty) { s.ready[b] = true; s.botNote = L.T("선물이에요? 고마워요!"); }
            else if (get >= give * TradeCfg.BotGreed[BotLv])
            {
                s.ready[b] = true;
                s.botNote = get > give * 1.3f ? L.T("오, 좋은 거래네요! 수락!") : L.T("좋아요, 수락할게요");
            }
            else
            {
                s.ready[b] = false;
                int more = Mathf.CeilToInt(give * TradeCfg.BotGreed[BotLv]) - get;
                s.botNote = get * 2 < give ? L.T("에이, 그건 너무 손해예요") : L.T("음… 시세로 ") + Mathf.Max(10, (more + 9) / 10 * 10) + L.T("코인어치 정도 더 주면 생각해 볼게요");
            }
            TradeSendState(s);
            TradeTryFinish(s);
        }

        // ---------- 내 화면 ----------
        public void TradeOnEvent(string msg)
        {
            var a = msg.Split('|');
            int iv;
            switch (a[0])
            {
                case "ask":
                    if (a.Length < 2 || !int.TryParse(a[1], out iv) || iv < 0 || iv >= players.Count) return;
                    tAskFrom = iv; tAskT = TradeCfg.AskTime;
                    Sfx.Tick();
                    break;
                case "open":
                    if (a.Length < 2 || !int.TryParse(a[1], out iv) || iv < 0 || iv >= players.Count) return;
                    tWith = iv; tAskFrom = -1;
                    tMine = new TradeOff(); tTheirs = new TradeOff(); tBotHave = null;
                    tMyReady = tTheirReady = false; tNote = ""; tVer = 0;
                    if (panelOpen) ClosePanel(true);
                    OpenPanel(PanelType.Trade, true);
                    Sfx.Tick();
                    break;
                case "st":
                    if (a.Length < 8 || tWith < 0) return;
                    int.TryParse(a[1], out tVer);
                    tMine = TradeOff.Parse(a[2]); tTheirs = TradeOff.Parse(a[3]);
                    tMyReady = a[4] == "1"; tTheirReady = a[5] == "1";
                    tBotHave = a[6].Length > 0 ? TradeOff.Parse(a[6]) : null;
                    tNote = a[7];
                    break;
                case "done":
                    {
                        if (a.Length < 4) return;
                        var give = TradeOff.Parse(a[1]); var get = TradeOff.Parse(a[2]);
                        int gv = give.Value(market), rv = get.Value(market);
                        TradeApply(me, give, get);
                        tWith = -1;
                        if (panel == PanelType.Trade) ClosePanel(true);
                        Sfx.Coin(); Sfx.Win();
                        Toast(a[3] + L.T("님과 거래 완료!"), 2);
                        Ach.Traded(gv, rv);
                        break;
                    }
                case "end":
                    tWith = -1;
                    if (panel == PanelType.Trade) ClosePanel(true);
                    if (a.Length > 1 && a[1].Length > 0) Toast(a[1], 1);
                    break;
                case "note":
                    if (a.Length > 1) Toast(a[1]);
                    break;
            }
        }

        int NearestTradeable()
        {
            int best = -1; float bd = TradeCfg.Range;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == me || p.dead || p.room != me.room) continue;
                float d = U.DistXZ(p.pos, me.pos);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        void UpdateTrade(float dt)
        {
            if (!Net.IsClientOnly) TradeTickArbiter(dt);
            if (me == null) return;
            tCool -= dt;
            if (tAskFrom >= 0) { tAskT -= dt; if (tAskT <= 0f || me.dead) tAskFrom = -1; }
            // 창을 닫으면 (Esc, ×, E) 거래 취소
            if (tWith >= 0 && panel != PanelType.Trade) { tWith = -1; TradeAct("x"); }
            if (tWith >= 0)
            {
                // 그새 가진 게 줄었으면 (팔림/자동 소모) 내 칸도 줄임
                tClampT -= dt;
                var c = TradeOff.Parse(tMine.ToString());
                c.ClampTo(me);
                if (tClampT <= 0f && c.ToString() != tMine.ToString()) { tClampT = 0.5f; TradeSendOffer(0, c); }
                return;
            }
            bool free = !panelOpen && !menuOpen && !keyMenuOpen && !bigMap && !me.dead && me.stun <= 0f;
            if (!free || !Keys.Down("trade") || tCool > 0f) return;
            tCool = 1.5f;
            if (tAskFrom >= 0) { TradeAct("yes|" + tAskFrom); tAskFrom = -1; return; }
            int n = NearestTradeable();
            if (n >= 0) TradeAct("req|" + n);
            else Toast(L.T("가까이에 거래할 광부가 없어요"));
        }

        void TradeSendOffer(int side, TradeOff o)
        {
            if (side == 0) tMine = o; else tTheirs = o;
            tMyReady = tTheirReady = false;
            TradeAct("off|" + side + "|" + o);
        }

        // ---------- 화면 ----------
        void DrawTradeHUD()
        {
            if (me == null || me.dead || panelOpen || bigMap) return;
            string line = null;
            if (tAskFrom >= 0 && tAskFrom < players.Count)
            {
                line = "<b>" + players[tAskFrom].name + L.T("</b>님이 거래를 원해요  <color=") + Hx(CAccent) + "><b>[" + Keys.Name("trade") + L.T("]</b></color> 수락 · ") + Mathf.CeilToInt(tAskT) + L.T("초");
                Vector2 sz = sCenter.CalcSize(new GUIContent(line));
                Rect r = new Rect(VW / 2 - sz.x / 2 - 24, TopY(3), sz.x + 48 + 70, 46);
                Box(r);
                GUI.Label(new Rect(r.x, r.y, r.width - 70, r.height), line, sCenter);
                if (GUI.Button(new Rect(r.xMax - 66, r.y + 8, 56, 30), L.T("거절"), UiBtn)) { Sfx.Tick(); TradeAct("no|" + tAskFrom); tAskFrom = -1; }
                return;
            }
            if (nearInter != null || tWith >= 0) return;
            int n = NearestTradeable();
            if (n < 0) return;
            line = "<color=" + Hx(CAccent) + "><b>[" + Keys.Name("trade") + "]</b></color> " + players[n].name + L.T("에게 거래 신청");
            Vector2 s2 = sCenter.CalcSize(new GUIContent(line));
            Rect pr = new Rect(VW / 2 - s2.x / 2 - 20, VH - 200, s2.x + 40, 44);
            Box(pr);
            GUI.Label(pr, line, sCenter);
        }

        void DrawTrade()
        {
            if (tWith < 0 || tWith >= players.Count) { GUILayout.Label(L.T("거래 준비 중…"), sCenter); return; }
            var them = players[tWith];
            bool vsBot = tBotHave != null;
            Header(L.T("거래 · ") + them.name, L.T("코인·광석·연구원을 가진 만큼만 올릴 수 있어요. 연구원은 받는 쪽에 같은 게 있으면 합쳐져요(높은 등급 + Lv+1). 둘 다 수락하면 바로 바뀌고, 내용이 바뀌면 수락이 풀려요.") + (vsBot ? L.T(" 봇과는 오른쪽 칸도 골라서 제안해요.") : L.T(" 조건은 음성으로 흥정!")));

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(350));
            GUILayout.Label(L.T("<b>내가 줄 것</b>"), sLabel);
            var mineEdit = TradeEditor(tMine, TradeOff.Holdings(me), true);
            if (mineEdit != null) TradeSendOffer(0, mineEdit);
            GUILayout.Label(L.T("시세로 약 <b>") + tMine.Value(market) + L.T("</b>코인어치") + (tMine.res.Count > 0 ? L.T(" + 연구원 ") + tMine.res.Count + L.T("명") : ""), sSmall);
            GUILayout.EndVertical();
            GUILayout.Space(16);
            GUILayout.BeginVertical(GUILayout.Width(350));
            GUILayout.Label("<b>" + them.name + L.T("이(가) 줄 것</b>"), sLabel);
            if (vsBot)
            {
                var e = TradeEditor(tTheirs, tBotHave, true);
                if (e != null) TradeSendOffer(1, e);
            }
            else TradeEditor(tTheirs, null, false);
            GUILayout.Label(L.T("시세로 약 <b>") + tTheirs.Value(market) + L.T("</b>코인어치") + (tTheirs.res.Count > 0 ? L.T(" + 연구원 ") + tTheirs.res.Count + L.T("명") : ""), sSmall);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            if (tNote.Length > 0) GUILayout.Label("<color=" + Hx(CAccent) + ">" + them.name + ": \"" + tNote + "\"</color>", sCenter);
            int after = me.BagCount() - tMine.OreCount() + tTheirs.OreCount();
            bool overflow = after > me.cap;
            bool empty = tMine.Empty && tTheirs.Empty;
            string st = L.T("나: ") + (tMyReady ? "<color=" + Hx(CGood) + L.T(">수락 ✓</color>") : L.T("고민 중")) + "    " + them.name + ": " + (tTheirReady ? "<color=" + Hx(CGood) + L.T(">수락 ✓</color>") : L.T("고민 중"));
            if (overflow) st += "    <color=" + Hx(CBad) + L.T(">가방이 넘쳐요 (") + after + "/" + me.cap + ")</color>";
            GUILayout.Label(st, sCenter);
            GUILayout.Space(6);
            GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (Btn(tMyReady ? L.T("수락 취소") : L.T("수락"), !empty && !overflow, !tMyReady, GUILayout.Width(170), GUILayout.Height(44)))
            {
                tMyReady = !tMyReady;
                TradeAct("rdy|" + tVer + "|" + (tMyReady ? 1 : 0));
            }
            GUILayout.Space(12);
            if (Btn(L.T("거래 그만두기"), true, false, GUILayout.Width(150), GUILayout.Height(44))) ClosePanel(true);
            GUILayout.FlexibleSpace(); GUILayout.EndHorizontal();
        }

        // 한쪽 칸 그리기. have 가 null 이면 보기만. 바뀌면 새 제안을 돌려줌
        TradeOff TradeEditor(TradeOff cur, TradeOff have, bool edit)
        {
            TradeOff res = null;
            System.Func<TradeOff> copy = () => TradeOff.Parse(cur.ToString());
            GUILayout.BeginHorizontal(GUILayout.Height(34));
            GUILayout.Label("<color=" + Hx(CAccent) + L.T(">●</color> 코인 <b>") + cur.coins + "</b>" + (have != null ? " <size=12><color=" + Hx(CDim) + ">/ " + have.coins + "</color></size>" : ""), sLabel, GUILayout.Width(150));
            if (edit && have != null)
            {
                int[] steps = { -100, -10, 10, 100 };
                foreach (int d in steps)
                {
                    int nv = Mathf.Clamp(cur.coins + d, 0, have.coins);
                    if (Btn((d > 0 ? "+" : "") + d, nv != cur.coins, false, GUILayout.Width(46))) { res = copy(); res.coins = nv; }
                }
            }
            GUILayout.EndHorizontal();
            foreach (var o in DB.Ores)
            {
                int n = cur.Get(o.id), h = have != null ? have.Get(o.id) : 0;
                if (n == 0 && (!edit || h == 0)) continue;
                GUILayout.BeginHorizontal(GUILayout.Height(32));
                GUILayout.Label("<color=" + Hx(o.col) + ">◆</color> " + o.name + " <b>" + n + "</b>" + (have != null ? " <size=12><color=" + Hx(CDim) + ">/ " + h + "</color></size>" : ""), sLabel, GUILayout.Width(150));
                if (edit && have != null)
                {
                    if (Btn("-", n > 0, false, GUILayout.Width(40))) { res = copy(); res.Set(o.id, n - 1); }
                    if (Btn("+", n < h, false, GUILayout.Width(40))) { res = copy(); res.Set(o.id, n + 1); }
                    if (Btn(L.T("전부"), n < h, false, GUILayout.Width(60))) { res = copy(); res.Set(o.id, h); }
                }
                GUILayout.EndHorizontal();
            }
            foreach (var d in ResDefs)
            {
                ResSnap rs; cur.res.TryGetValue(d.id, out rs);
                ResSnap hs = null; if (have != null) have.res.TryGetValue(d.id, out hs);
                if (rs == null && (!edit || hs == null)) continue;
                var show = rs ?? hs;
                var rc = DB.Race(show.race);
                GUILayout.BeginHorizontal(GUILayout.Height(30));
                GUILayout.Label((rs != null ? "" : "<color=" + Hx(CDim) + ">") + "<color=" + Hx(ResCfg.GradeCol[show.grade]) + ">" + new string('★', show.grade + 1) + "</color> " + d.name.Replace(" 연구원", "") + L.T(" 연구원 Lv") + show.lv + " <color=" + Hx(rc.col) + ">" + rc.name + "</color>" + (rs != null ? "" : "</color>"), St(sLabel, size: 13), GUILayout.Width(230));
                if (edit && have != null)
                {
                    if (rs == null) { if (Btn(L.T("올리기"), true, false, GUILayout.Width(70))) { res = copy(); res.res[d.id] = hs; } }
                    else if (Btn(L.T("빼기"), true, false, GUILayout.Width(L.En ? 88 : 70))) { res = copy(); res.res.Remove(d.id); }
                }
                GUILayout.EndHorizontal();
            }
            if (cur.Empty && !edit) GUILayout.Label("<color=" + Hx(CDim) + L.T(">아직 아무것도 안 올렸어요</color>"), sSmall);
            return res;
        }
    }
}
