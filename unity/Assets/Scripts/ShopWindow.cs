using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 상인 가게 창 (유저가 준 제미나이 그림대로: /mnt/project-files/ui/ref/shop_*_gemini_ref.webp) ----------
    //  남색 둥근 창 + 굵은 외곽선 + 반짝이 별, 위에 상인(보라 털뭉치 외계인)이 걸터앉은 노란 제목판
    //  알약 탭 2개(광석 팔기 / 물건 사기), 오른쪽 위 코인
    //  팔기: 광석 줄(아이콘·보유·시세▲▼·흐름 그래프·초록 팔기 버튼) + 아래 노란 "전부 팔기"
    //  사기: 3×2 카드(큰 아이콘·이름·가격 알약·민트 사기 버튼), 마우스 올린 카드 설명은 아래 줄
    public partial class Game
    {
        static readonly Color SOut = DB.Hex(0x12101f), SBg = DB.Hex(0x272b52), SRow = DB.Hex(0x1d2146), SRowEdge = DB.Hex(0x3a4280);
        static readonly Color SYellow = DB.Hex(0xffd45c), SMint = DB.Hex(0x7cf0b0), SGreen = DB.Hex(0x6ee07a), SGrey = DB.Hex(0x4a4f72);
        Vector2 sellScroll;
        string shopHover;

        void DrawMerchantWindow()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.45f));
            float w = Mathf.Min(780f, VW - 32f), h = Mathf.Min(660f, VH - 120f);
            Rect r = new Rect((VW - w) / 2f, (VH - h) / 2f + 40f, w, h);
            // 창: 굵은 외곽선 + 남색 + 반짝이
            Fill(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), SOut, 30f);
            Fill(r, SBg, 26f);
            Fill(new Rect(r.x + 6, r.y + 6, r.width - 12, 3), new Color(1, 1, 1, 0.06f), 1.5f);
            DrawSparkles(r);

            // 상인 + 제목판
            Rect title = new Rect(r.center.x - 140, r.y - 34, 280, 62);
            var keeper = Thumb(IconPre + "shopkeeper");
            if (keeper != null) GUI.DrawTexture(new Rect(r.center.x - 62, title.y - 92, 124, 124), keeper, ScaleMode.ScaleToFit, true);
            Fill(new Rect(title.x - 4, title.y - 4, title.width + 8, title.height + 8), SOut, 16f);
            Fill(title, SYellow, 13f);
            Fill(new Rect(title.x + 6, title.y + 5, title.width - 12, 8), new Color(1, 1, 1, 0.35f), 4f);
            GUI.Label(title, L.T("<color=#2a1a08>상인 가게</color>"), St(sTitle, align: TextAnchor.MiddleCenter, size: 34));

            // 닫기
            Rect cx = new Rect(r.xMax - 26, r.y - 22, 46, 46);
            Fill(new Rect(cx.x - 3, cx.y - 3, cx.width + 6, cx.height + 6), SOut, 26f);
            Fill(cx, DB.Hex(0x3a3f6a), 23f);
            GUI.Label(cx, "<color=#ffffff>×</color>", St(sBig, align: TextAnchor.MiddleCenter, size: 30));
            if (GUI.Button(cx, GUIContent.none, GUIStyle.none)) { Sfx.Tick(); ClosePanel(); return; }

            // 코인
            CoinPill(new Rect(r.xMax - 176, r.y + 40, 150, 38), me.coins.ToString("N0"));

            // 탭
            float tw = Mathf.Min(190f, (r.width - 220f) / 3f), ty = r.y + 88f;
            float tx0 = r.center.x - tw * 1.5f - 14f;
            if (ShopTab(new Rect(tx0, ty, tw, 50), L.T("광석 팔기"), merchTab == 0)) merchTab = 0;
            if (ShopTab(new Rect(tx0 + tw + 14f, ty, tw, 50), L.T("물건 사기"), merchTab == 1)) merchTab = 1;
            if (ShopTab(new Rect(tx0 + (tw + 14f) * 2f, ty, tw, 50), L.T("탈것"), merchTab == 2)) merchTab = 2;

            Rect body = new Rect(r.x + 24, ty + 66, r.width - 48, r.yMax - (ty + 66) - 92);
            if (merchTab == 0) DrawSellList(body, r);
            else if (merchTab == 1) DrawBuyGrid(body, r, ShopItems(), L.T("산 물건은 가방(") + Keys.Name("bag") + L.T(")에 들어가요 · 미사일은 <b>발사 관제실</b>에서 쏴요") + (me.Is("shell") ? " · <color=" + Hx(CGood) + L.T(">소라족 단골 할인 ") + Mathf.RoundToInt((1f - Abil.ShellShop) * 100) + "%</color>" : "") + (me.R("gun") != null ? " · <color=" + Hx(CGood) + L.T(">포병 연구원 할인 중</color>") : ""));
            else DrawBuyGrid(body, r, VehShopItems(), L.T("탈것은 단축칸에 들어가요 · <b>배터리</b>만큼 달릴 수 있고(빠르게 달리면 2배로 닳음) 내 기지 근처에서 충전 · 또 사면 등급 업"));
        }

        void DrawSparkles(Rect r)
        {
            for (int i = 0; i < 14; i++)
            {
                float hx = Mathf.Repeat(i * 0.6180339f + 0.13f, 1f), hy = Mathf.Repeat(i * 0.4142135f + 0.07f, 1f);
                // 가장자리 띠(위쪽·양옆)에만
                float x = r.x + 20 + hx * (r.width - 40), y = r.y + 14 + hy * 120f;
                if (i % 3 == 2) { x = i % 2 == 0 ? r.x + 14 + hx * 18 : r.xMax - 32 + hx * 18; y = r.y + 140 + hy * (r.height - 200); }
                float tw = 0.5f + 0.5f * Mathf.Sin(T * 2.2f + i * 1.7f);
                Color c = i % 2 == 0 ? new Color(1f, 0.85f, 0.45f, 0.35f + 0.5f * tw) : new Color(0.75f, 0.8f, 1f, 0.25f + 0.4f * tw);
                GUI.Label(new Rect(x - 12, y - 12, 24, 24), "<color=#" + ColorUtility.ToHtmlStringRGBA(c) + ">✦</color>", St(sLabel, size: 10 + (i * 7) % 9, align: TextAnchor.MiddleCenter, wrap: false));
            }
        }

        void CoinIcon(Rect r)
        {
            Fill(r, DB.Hex(0xb07a10), r.width / 2);
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), DB.Hex(0xffc83c), r.width / 2 - 2);
            Fill(new Rect(r.x + r.width * 0.3f, r.y + r.height * 0.3f, r.width * 0.4f, r.height * 0.4f), DB.Hex(0xffe58a), r.width * 0.2f);
        }

        void CoinPill(Rect r, string text)
        {
            Fill(r, SOut, r.height / 2);
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), DB.Hex(0x161a38), r.height / 2 - 2);
            CoinIcon(new Rect(r.x + 6, r.y + 5, r.height - 10, r.height - 10));
            GUI.Label(new Rect(r.x + r.height, r.y, r.width - r.height - 10, r.height), "<color=#ffffff>" + text + "</color>", St(sBig, align: TextAnchor.MiddleCenter, size: 20));
        }

        bool ShopTab(Rect r, string text, bool on)
        {
            bool hov = r.Contains(Event.current.mousePosition);
            if (on)
            {
                Fill(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), new Color(1f, 0.85f, 0.35f, 0.9f), (r.height + 10) / 2);
                Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), SOut, (r.height + 4) / 2);
                Fill(r, SMint, r.height / 2);
                Fill(new Rect(r.x + 10, r.y + 5, r.width - 20, r.height * 0.3f), new Color(1, 1, 1, 0.3f), r.height * 0.15f);
            }
            else Fill(r, hov ? DB.Hex(0x4a4f78) : DB.Hex(0x3a3e62), r.height / 2);
            GUI.Label(r, "<color=" + (on ? "#123a28" : "#9a9cc0") + ">" + text + "</color>", St(sBig, align: TextAnchor.MiddleCenter, size: 23));
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (clicked && !on) Sfx.Tick();
            return clicked;
        }

        // 알약 버튼: 굵은 외곽선 + 위 하이라이트
        bool PillBtn(Rect r, string text, Color fill, bool enabled, string textHex = "#123a1c", int size = 18)
        {
            bool hov = enabled && r.Contains(Event.current.mousePosition);
            Color c = enabled ? (hov ? Color.Lerp(fill, Color.white, 0.18f) : fill) : SGrey;
            Fill(new Rect(r.x - 2.5f, r.y - 2.5f, r.width + 5, r.height + 5), SOut, (r.height + 5) / 2);
            Fill(r, c, r.height / 2);
            Fill(new Rect(r.x + 8, r.y + 3, r.width - 16, r.height * 0.32f), new Color(1, 1, 1, enabled ? 0.32f : 0.08f), r.height * 0.16f);
            GUI.Label(r, "<color=" + (enabled ? textHex : "#8a8cab") + ">" + text + "</color>", St(sBig, align: TextAnchor.MiddleCenter, size: size));
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none) && enabled;
            if (clicked) Sfx.Tick();
            return clicked;
        }

        // ---------- 팔기 ----------
        void DrawSellList(Rect body, Rect win)
        {
            bool isBot = me.Is("robot");
            float rowH = 50f, gap = 6f;
            Fill(body, DB.Hex(0x181c3c), 16f);
            Rect inner = new Rect(body.x + 8, body.y + 8, body.width - 16, body.height - 16);
            float contentH = DB.Ores.Length * (rowH + gap);
            Rect content = new Rect(0, 0, inner.width - (contentH > inner.height ? 16 : 0), contentH);
            sellScroll = GUI.BeginScrollView(inner, sellScroll, content);
            var nameSt = St(sBig, size: 21, align: TextAnchor.MiddleLeft);
            var midSt = St(sLabel, size: 16, align: TextAnchor.MiddleLeft, wrap: false);
            float y = 0f, W = content.width;
            foreach (var o in DB.Ores)
            {
                var e = market.m[o.id];
                int n = me.Get(o.id), price = market.Price(o.id);
                Rect row = new Rect(0, y, W, rowH);
                Fill(row, SRowEdge, 12f);
                Fill(new Rect(row.x + 2, row.y + 2, row.width - 4, row.height - 4), SRow, 10f);
                var tex = OreIcon(o.id);
                Rect ic = new Rect(row.x + 14, row.y + 5, 40, 40);
                if (tex != null) GUI.DrawTexture(ic, tex, ScaleMode.ScaleToFit, true); else Fill(new Rect(ic.x + 8, ic.y + 8, 24, 24), o.col, 7f);
                GUI.Label(new Rect(row.x + 66, row.y, 150, rowH), "<color=#ffffff>" + o.name + "</color>", nameSt);
                float cx0 = row.x + W * 0.36f;
                GUI.Label(new Rect(cx0, row.y, 90, rowH), "<color=#c9b48a>▣</color> <color=#ffffff>" + n + L.T("개</color>"), midSt);
                bool up = e.hist.Count >= 2 ? e.hist[e.hist.Count - 1] >= e.hist[Mathf.Max(0, e.hist.Count - 4)] : price >= o.basePrice;
                string pc = Hx(up ? CGood : CBad);
                string pred = "";
                if (isBot)
                {
                    float v = market.Predict(o.id);
                    pred = Mathf.Abs(v) < 0.4f ? "" : " <size=12><color=" + Hx(CAccent) + L.T(">예측") + (v > 0 ? "▲" : "▼") + "</color></size>";
                }
                GUI.Label(new Rect(cx0 + 92, row.y, 120, rowH), "<color=" + pc + "><b>" + (up ? "▲ " : "▼ ") + price + "</b></color>" + pred, midSt);
                Rect sr = new Rect(cx0 + 214, row.y + 12, Mathf.Max(60f, W - (cx0 + 214) - 168), rowH - 24);
                DrawSparkLine(sr, e.hist, up ? CGood : CBad);
                Rect sb = new Rect(row.xMax - 150, row.y + 8, 138, rowH - 16);
                int got = Mathf.RoundToInt(n * e.price * (1f + me.SellBonus));
                if (PillBtn(sb, n > 0 ? L.T("팔기 +") + got.ToString("N0") : L.T("팔기"), SGreen, n > 0, "#123a1c", 17))
                {
                    int g = market.Sell(me, o.id, n);
                    if (g > 0) { Sfx.Coin(); Toast("+" + g + L.T(" 코인"), 2); }
                }
                y += rowH + gap;
            }
            GUI.EndScrollView();

            Rect all = new Rect(win.center.x - 125, win.yMax - 82, 250, 52);
            if (PillBtn(all, L.T("전부 팔기") + " (" + Keys.Name("sellAll") + ")", SYellow, me.BagCount() > 0, "#2a1a08", 24)) SellAllOres();
            GUI.Label(new Rect(win.x + 20, win.yMax - 28, win.width - 40, 22),
                "<color=#c8c4e8>" + (isBot ? L.T("기계족: '예측'은 다음 시세 움직임 · ") : "") + L.T("팔면 그만큼 시세가 서서히 떨어지고, 안 팔리면 천천히 회복돼요</color>"),
                St(sSmall, align: TextAnchor.MiddleCenter, wrap: false));
        }

        void DrawSparkLine(Rect r, List<float> hist, Color c)
        {
            if (hist.Count < 2) { Fill(new Rect(r.x, r.center.y, r.width, 2), new Color(c.r, c.g, c.b, 0.4f)); return; }
            int from = Mathf.Max(0, hist.Count - 16);
            float mx = -1e9f, mn = 1e9f;
            for (int i = from; i < hist.Count; i++) { mx = Mathf.Max(mx, hist[i]); mn = Mathf.Min(mn, hist[i]); }
            if (mx - mn < 1f) { mx += 1f; mn -= 1f; }
            int cnt = hist.Count - from;
            Vector2 prev = Vector2.zero;
            for (int i = 0; i < cnt; i++)
            {
                Vector2 p = new Vector2(r.x + i / (float)(cnt - 1) * r.width, r.yMax - (hist[from + i] - mn) / (mx - mn) * r.height);
                if (i > 0)
                {
                    // 선분을 점 여러 개로 (IMGUI 라 선 그리기가 없음)
                    int steps = Mathf.CeilToInt(Vector2.Distance(prev, p) / 2f);
                    for (int s = 0; s <= steps; s++) { Vector2 q = Vector2.Lerp(prev, p, s / (float)Mathf.Max(1, steps)); Fill(new Rect(q.x - 1.5f, q.y - 1.5f, 3, 3), c, 1.5f); }
                }
                prev = p;
            }
        }

        // ---------- 사기 ----------
        struct ShopItem { public string id, name, desc, have, btn; public int cost; public bool more; public System.Func<bool> buy; }

        // 탈것 탭: 정해진 값으로 골라서 삼. 이미 있으면 다음 등급으로 업그레이드
        List<ShopItem> VehShopItems()
        {
            var list = new List<ShopItem>();
            foreach (var d in VehDefs)
            {
                var v = me.V(d.id);
                int cost = VehCfg.NextCost(me, d.id);
                string id = d.id;
                int g = v == null ? 0 : Mathf.Min(2, v.grade + 1);
                list.Add(new ShopItem
                {
                    id = "veh:" + d.id, name = d.name, cost = cost > 0 ? cost : VehCfg.Price(d.id), more = cost > 0,
                    have = v == null ? "" : ResCfg.GradeName[v.grade] + L.T(" 보유"),
                    btn = v == null ? L.T("사기") : cost > 0 ? ResCfg.GradeName[v.grade + 1] + L.T("로") : L.T("최고 등급"),
                    desc = d.desc + " · " + (v == null ? "" : L.T("다음 등급: ")) + VehEffect(d.id, g, 1),
                    buy = () => BuyVehicle(me, id),
                });
            }
            return list;
        }

        List<ShopItem> ShopItems()
        {
            int M = ShopCfg.HoldMax;
            return new List<ShopItem>
            {
                new ShopItem { id = "missile", name = L.T("미사일"), cost = me.MissileCost, have = me.missiles + "/" + M, more = me.missiles < M, desc = L.T("상대 기지 -") + MissileDmgOf(false) + L.T(" · 랜덤 상대에게 날아가요. 발사 관제실에서 쏴요"), buy = () => BuyMissile(me, 0) },
                new ShopItem { id = "tmissile", name = L.T("지정 미사일"), cost = me.TMissileCost, have = me.tMissiles + "/" + M, more = me.tMissiles < M, desc = L.T("상대 기지 -") + MissileDmgOf(false) + L.T(" · 맞힐 상대를 골라서 쏴요"), buy = () => BuyMissile(me, 2) },
                new ShopItem { id = "bigmissile", name = L.T("큰 미사일"), cost = me.BigMissileCost, have = me.bigMissiles + "/" + M, more = me.bigMissiles < M, desc = L.T("상대 기지 -") + MissileDmgOf(true) + L.T(" (보통의 ") + Cfg.BigMissileMul + L.T("배) · 랜덤 상대. 쿨타임은 같이 써요"), buy = () => BuyMissile(me, 1) },
                new ShopItem { id = "shield", name = L.T("방어막"), cost = me.ShieldCost, have = me.shield ? L.T("켜짐") : "", more = !me.shield, desc = L.T("다음에 맞는 미사일 한 발 피해 절반. 켜져 있는 동안은 방어 연구원 요격이 안 통해요"), buy = () => BuyShield(me) },
                new ShopItem { id = "o2pack", name = L.T("산소팩"), cost = me.O2PackCost, have = me.o2packs + "/" + ShopCfg.O2PackMax, more = me.o2packs < ShopCfg.O2PackMax, desc = L.T("단축칸에서 들고 ") + Keys.Name("use") + L.T(" → 산소 가득. 먼 황무지 탐사용"), buy = () => BuyO2Pack(me) },
                new ShopItem { id = "scanner", name = L.T("유성 스캐너"), cost = me.ScannerCost, have = me.scanner ? L.T("보유") : "", more = !me.scanner, desc = me.Is("shroom") ? L.T("버섯족은 원래 유성이 보여요") : L.T("떨어진 유성 위치가 보여요 (한 번 사면 끝)"), buy = () => { if (me.coins < me.ScannerCost || me.scanner) return false; me.coins -= me.ScannerCost; me.scanner = true; return true; } },
            };
        }

        void DrawBuyGrid(Rect body, Rect win, List<ShopItem> items, string footer)
        {
            Fill(body, DB.Hex(0x181c3c), 16f);
            int cols = items.Count <= 4 ? 2 : 3, rows = 2;
            float gap = 14f;
            float cw = (body.width - 24 - gap * (cols - 1)) / cols, ch = Mathf.Min(170f, (body.height - 24 - gap * (rows - 1)) / rows);
            float oy = body.y + 12 + ((body.height - 24) - (ch * rows + gap * (rows - 1))) / 2f;
            string hover = null;
            var nameSt = St(sBig, size: 19, align: TextAnchor.MiddleLeft, wrap: false);
            for (int i = 0; i < items.Count && i < cols * rows; i++)
            {
                var it = items[i];
                Rect c = new Rect(body.x + 12 + (i % cols) * (cw + gap), oy + (i / cols) * (ch + gap), cw, ch);
                bool hov = c.Contains(Event.current.mousePosition);
                if (hov) hover = it.id;
                Fill(c, hov ? DB.Hex(0x5a63a8) : SRowEdge, 16f);
                Fill(new Rect(c.x + 2, c.y + 2, c.width - 4, c.height - 4), DB.Hex(0x2a2f58), 14f);
                // 큰 아이콘 (살짝 둥둥)
                float bob = hov ? Mathf.Sin(T * 5f) * 3f : 0f;
                float isz = Mathf.Min(ch - 40f, cw * 0.36f);
                Rect ic = new Rect(c.x + 10, c.y + (ch - isz) / 2f - 4 + bob, isz, isz);
                Fill(new Rect(ic.x + isz * 0.15f, ic.yMax - 6 - bob, isz * 0.7f, 8), new Color(0, 0, 0, 0.25f), 4f);
                DrawIcon(ic, ItemIcon(it.id), ItemCol(it.id), ItemGlyph(it.id));
                float rx = ic.xMax + 8, rw = c.xMax - rx - 12;
                GUI.Label(new Rect(rx, c.y + 14, rw, 30), "<color=#ffffff>" + it.name + "</color>", nameSt);
                if (it.have.Length > 0) GUI.Label(new Rect(rx, c.y + 40, rw, 18), "<color=#a8acd8>" + (it.have.Contains("/") ? L.T("보유 ") : "") + it.have + "</color>", St(sSmall, wrap: false));
                Rect pp = new Rect(rx, c.y + 62, Mathf.Min(rw, 120), 32);
                Fill(pp, DB.Hex(0x161a38), 16f);
                CoinIcon(new Rect(pp.x + 5, pp.y + 5, 22, 22));
                GUI.Label(new Rect(pp.x + 28, pp.y, pp.width - 32, pp.height), "<color=" + (me.coins >= it.cost ? "#ffe58a" : "#ff8a96") + ">" + it.cost.ToString("N0") + "</color>", St(sBig, size: 18, align: TextAnchor.MiddleCenter));
                Rect bb = new Rect(rx, c.yMax - 50, Mathf.Min(rw, 120), 36);
                if (PillBtn(bb, it.btn != null ? it.btn : it.more ? L.T("사기") : (it.id == "shield" || it.id == "scanner" ? L.T("보유 중") : L.T("가득")), SMint, it.more && me.coins >= it.cost, "#123a28", 19))
                {
                    if (it.buy()) { Sfx.Coin(); if (it.btn == null) Toast(it.name + L.T(" 샀어요!"), 2); }
                }
            }
            if (hover != null) shopHover = hover;
            var cur = items.Find(x => x.id == (hover ?? shopHover));
            string line = hover != null ? "<b>" + cur.name + "</b>  " + cur.desc : footer;
            Rect info = new Rect(win.x + 30, win.yMax - 80, win.width - 60, 48);
            Fill(new Rect(info.x - 2, info.y - 2, info.width + 4, info.height + 4), SOut, 26f);
            Fill(info, DB.Hex(0x1d2146), 24f);
            GUI.Label(new Rect(info.x + 18, info.y, info.width - 36, info.height), "<color=#e8e4ff>" + line + "</color>", St(sLabel, size: 15, align: TextAnchor.MiddleCenter));
        }

        // ---------- 상인 (가게 창 위에 걸터앉은 보라 털뭉치) ----------
        static void IconShopkeeper(Transform t)
        {
            Color fur = DB.Hex(0x9a7bff), furD = DB.Hex(0x7a5ae0), cap = DB.Hex(0x3a3450);
            t.localRotation = Quaternion.Euler(0, 180f, 0);
            Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(1.5f, 1.25f, 1.3f), fur, 0.04f);
            // 털 몽글몽글
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f, yy = (i % 2 == 0 ? 0.25f : -0.2f);
                Toon.Prim(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * 0.68f, yy, Mathf.Sin(a) * 0.58f), Vector3.one * 0.38f, i % 3 == 0 ? furD : fur, 0.03f);
            }
            // 눈 3개
            for (int e = -1; e <= 1; e++)
            {
                Vector3 p = new Vector3(e * 0.36f, e == 0 ? 0.3f : 0.12f, -0.6f);
                float s = e == 0 ? 0.34f : 0.28f;
                Toon.Prim(PrimitiveType.Sphere, t, p, new Vector3(s, s * 1.1f, 0.12f), Color.white, 0.02f);
                Toon.Prim(PrimitiveType.Sphere, t, p + new Vector3(0, -0.01f, -0.05f), new Vector3(s * 0.62f, s * 0.7f, 0.08f), DB.Hex(0x3a2416), 0f);
                Toon.Prim(PrimitiveType.Sphere, t, p + new Vector3(0.04f, 0.05f, -0.09f), Vector3.one * s * 0.25f, Color.white, 0f, Color.white * 0.6f);
            }
            // 볼터치 + 입
            for (int s2 = -1; s2 <= 1; s2 += 2) Toon.Prim(PrimitiveType.Sphere, t, new Vector3(s2 * 0.52f, -0.12f, -0.52f), new Vector3(0.2f, 0.1f, 0.06f), DB.Hex(0xff9aaa), 0f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.2f, -0.62f), new Vector3(0.14f, 0.07f, 0.05f), DB.Hex(0x4a1a2a), 0f);
            // 더듬이
            for (int s3 = -1; s3 <= 1; s3 += 2)
            {
                var an = Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(s3 * 0.42f, 0.78f, 0), new Vector3(0.05f, 0.22f, 0.05f), furD, 0.015f);
                an.transform.localRotation = Quaternion.Euler(0, 0, -s3 * 25f);
                Toon.Prim(PrimitiveType.Sphere, t, new Vector3(s3 * 0.54f, 1.0f, 0), Vector3.one * 0.16f, furD, 0.015f);
            }
            // 모자
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.66f, 0), new Vector3(0.62f, 0.14f, 0.62f), cap, 0.025f);
            Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.58f, -0.36f), new Vector3(0.5f, 0.04f, 0.22f), cap, 0.02f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0.68f, -0.3f), new Vector3(0.14f, 0.1f, 0.05f), DB.Hex(0xffc83c), 0.01f, DB.Hex(0x806010));
        }

        // 전부 팔기 (버튼, 또는 상인 가게 창에서 sellAll 키 — 유저 요청 2026-12-12)
        void SellAllOres()
        {
            if (me == null || me.BagCount() <= 0) return;
            int t = 0;
            foreach (var o in DB.Ores) t += market.Sell(me, o.id, me.Get(o.id));
            if (t > 0) { Sfx.Coin(); Toast("+" + t + L.T(" 코인"), 2); }
        }
    }
}
