using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 단축칸 1~9 + 가방 ----------
    // 숫자키로 손에 들 것을 고름. 맞는 도구를 들고 상호작용하면 더 빠름.
    //  드릴: 황무지 광석·노천 광맥·유성 덩이를 드릴 키(R) 꾹 눌러 직접 캠 (DrillMine.cs). 슬롯엔 영향 없음
    //  삽: 탐사가 3초 → 0.8초, 광석 +1
    //  탈것(뽑기): F 설치 → E 타기 → F 내리기 · 귀환 비콘: F 사용
    // B: 가방 열기
    //  광석: 가방에 들어오면 빈 단축칸에도 종류별로 한 칸씩 자동으로 생김 (×개수). 다 팔거나 버리면 칸이 빠짐.
    //        도구(탈것·산소팩)가 들어올 자리가 없으면 광석 칸을 밀어냄 (광석은 가방에 그대로). 버리기는 OreDrop.cs
    public partial class Miner
    {
        public readonly List<string> hotbar = new List<string> { "drill", "shovel" };
        public int hotSel;
        public string Held { get { return hotSel >= 0 && hotSel < hotbar.Count ? hotbar[hotSel] : null; } }
        public bool Holding(string id) { return Held == id; }
    }

    public partial class Game
    {
        public const int HotbarSize = 9;

        void AddHotbar(Miner p, string id)
        {
            if (p.hotbar.Contains(id)) return;
            if (p.hotbar.Count >= HotbarSize && !id.StartsWith("ore:"))
            {
                int oi = p.hotbar.FindLastIndex(x => x.StartsWith("ore:")); // 도구가 먼저: 광석 칸 하나 비킴
                if (oi >= 0) RemoveHotbarAt(p, oi);
            }
            if (p.hotbar.Count >= HotbarSize) return;
            p.hotbar.Add(id);
        }

        // 도구 칸이 꽉 찼나 (광석 칸은 비켜 줄 수 있으니 빈칸으로 침)
        bool HotbarFull(Miner p) { return p.hotbar.FindAll(x => !x.StartsWith("ore:")).Count >= HotbarSize; }

        void RemoveHotbarAt(Miner p, int i)
        {
            p.hotbar.RemoveAt(i);
            if (p.hotSel == i) p.hotSel = -1; // 들고 있던 게 없어지면 빈 손
            else if (p.hotSel > i) p.hotSel--;
        }

        // 가방 광석 ↔ 단축칸 광석 칸 맞추기 (매 프레임, 나만)
        // 유저(2026-12-16): 같은 물건이 한 칸에 합쳐지면(×5) 칸이 무의미 → 광석·산소팩은 1개 = 1칸
        //  남는 칸이 없으면 단축칸엔 못 들어가고 가방에만 있음 (가방 광석 칸은 원래 1개 = 1칸)
        void SyncOreHotbar(Miner p)
        {
            // 1) 개수보다 칸이 많으면 뒤에서부터 뺌 (들고 있는 칸은 마지막에 뺌: Q 연타로 계속 버릴 수 있게)
            TrimHotbar(p, "o2pack", p.o2packs);
            foreach (var o in DB.Ores) TrimHotbar(p, "ore:" + o.id, p.Get(o.id));
            // 2) 산소팩(도구)은 광석 칸을 밀어내고서라도 들어감
            int have = CountHot(p, "o2pack");
            while (have < p.o2packs)
            {
                if (p.hotbar.Count >= HotbarSize)
                {
                    int oi = p.hotbar.FindLastIndex(x => x.StartsWith("ore:"));
                    if (oi < 0) break;
                    RemoveHotbarAt(p, oi);
                }
                p.hotbar.Add("o2pack"); have++;
            }
            // 3) 광석은 빈칸에만, 종류 순서대로 하나씩
            foreach (var o in DB.Ores)
            {
                string id = "ore:" + o.id;
                int n = p.Get(o.id), h = CountHot(p, id);
                while (h < n && p.hotbar.Count < HotbarSize) { p.hotbar.Add(id); h++; }
            }
        }

        static int CountHot(Miner p, string id) { int n = 0; foreach (var x in p.hotbar) if (x == id) n++; return n; }

        void TrimHotbar(Miner p, string id, int want)
        {
            int have = CountHot(p, id);
            while (have > Mathf.Max(0, want))
            {
                int idx = -1;
                for (int i = p.hotbar.Count - 1; i >= 0; i--) if (p.hotbar[i] == id && i != p.hotSel) { idx = i; break; }
                if (idx < 0) idx = p.hotbar.IndexOf(id);
                if (idx < 0) break;
                RemoveHotbarAt(p, idx); have--;
            }
        }

        static int ItemStack(Miner p, string id)
        {
            switch (id)
            {
                case "missile": return p.missiles;
                case "tmissile": return p.tMissiles;
                case "bigmissile": return p.bigMissiles;
            }
            return 0; // 광석·산소팩은 1개 = 1칸이라 ×개수 없음 (2026-12-16)
        }

        static string ItemName(Miner p, string id)
        {
            switch (id)
            {
                case "drill": return L.T("채굴 드릴");
                case "shovel": return L.T("탐사 삽");
                case "scanner": return L.T("유성 스캐너");
                case "missile": return L.T("미사일");
                case "tmissile": return L.T("지정 미사일");
                case "bigmissile": return L.T("큰 미사일");
                case "shield": return L.T("방어막");
                case "o2pack": return L.T("산소팩");
            }
            if (id.StartsWith("veh:")) { var v = p.V(id.Substring(4)); return v != null ? v.def.name : id; }
            if (id.StartsWith("ore:")) { var o = DB.Ore(id.Substring(4)); return o != null ? o.name : id; }
            return id;
        }
        static string BatHint(Miner p, string vid)
        {
            var v = p.V(vid);
            return v == null ? "" : L.T(" · 배터리 ") + Mathf.RoundToInt(v.bat * 100) + L.T("% (약 ") + Mathf.RoundToInt(v.bat * p.VehRange(v)) + L.T("m, 달리면 절반)");
        }

        static string ItemHint(Miner p, string id)
        {
            switch (id)
            {
                case "drill": return Keys.Name("drill") + L.T(" 꾹: 황무지 광석 · 노천 광맥 · 유성 덩이 캐기");
                case "shovel": return L.T("들고 탐사 → 3초가 ") + EnhCfg.ShovelTime(p.E("shovel")).ToString("0.##") + L.T("초, 광석 +1") + (p.E("shovel") > 0 ? L.T(" (강화 +") + p.E("shovel") + ")" : "");
                case "veh:beacon": return Keys.Name("use") + L.T(": 내 기지로 순간이동");
                case "scanner": return L.T("떨어진 유성 위치가 보여요");
                case "missile": return L.T("발사 관제실에서 랜덤 상대에게 발사 (") + p.missiles + L.T("개)");
                case "tmissile": return L.T("발사 관제실에서 상대를 골라 발사 (") + p.tMissiles + L.T("개)");
                case "bigmissile": return L.T("발사 관제실에서 랜덤 상대에게 발사, 피해 ") + Cfg.BigMissileMul + L.T("배 (") + p.bigMissiles + L.T("개)");
                case "shield": return L.T("켜져 있음: 요격 안 된 미사일이 맞으면 피해 절반");
                case "o2pack": return Keys.Name("use") + L.T(": 산소 가득 (") + p.o2packs + L.T("개)");
                case "veh:jet": return Keys.Name("use") + L.T(": 착용/벗기 · 착용 중 ") + Keys.Name("jump") + L.T(" 꾹 = 비행") + BatHint(p, "jet");
            }
            if (id.StartsWith("ore:")) return "×" + p.Get(id.Substring(4)) + L.T(" · 상인에게 팔기 · ") + Keys.Name("drop") + L.T(": 1개 버리기 · Ctrl+") + Keys.Name("drop") + L.T(": 전부 버리기");
            if (id.StartsWith("veh:")) return Keys.Name("use") + L.T(": 설치 (멀리 있으면 불러오기) → ") + Keys.Name("interact") + L.T(" 타기 → ") + Keys.Name("use") + L.T(" 내리기") + BatHint(p, id.Substring(4));
            return "";
        }
        static Color ItemCol(string id)
        {
            switch (id)
            {
                case "drill": return DB.Hex(0xffb84d);
                case "shovel": return DB.Hex(0xb07a5a);
                case "o2pack": case "shield": return DB.Hex(0x9fe8ff);
                case "missile": case "tmissile": case "bigmissile": return DB.Hex(0xe8505b);
            }
            if (id.StartsWith("veh:")) { Color c; return VehCol.TryGetValue(id.Substring(4), out c) ? c : Color.white; }
            if (id.StartsWith("ore:")) { var o = DB.Ore(id.Substring(4)); return o != null ? o.col : Color.white; }
            return Color.white;
        }
        static string ItemGlyph(string id)
        {
            switch (id)
            {
                case "drill": return "▼";
                case "shovel": return "♠";
                case "o2pack": return "O₂";
                case "shield": return "◎";
                case "missile": case "tmissile": case "bigmissile": return "▲";
            }
            if (id.StartsWith("veh:")) { string g; return VehIcon.TryGetValue(id.Substring(4), out g) ? g : "?"; }
            if (id.StartsWith("ore:")) return "◆";
            return "?";
        }

        // ---------- 손에 든 물건 (캐릭터 옆에 둥둥) ----------
        Transform heldObj; string heldId;
        void RefreshHeld()
        {
            string id = me.Held;
            if (id == heldId && heldObj != null) return;
            heldId = id;
            if (heldObj != null) Destroy(heldObj.gameObject);
            heldObj = null;
            if (id != "drill" && id != "shovel" && (id == null || !id.StartsWith("ore:"))) return;
            var t = new GameObject("held_" + id).transform;
            t.SetParent(me.tr, false);
            t.localPosition = new Vector3(0.95f, 1.0f, 0.35f);
            if (id.StartsWith("ore:")) LooseModel(id.Substring(4), t, 0.45f); // 광석: 손 옆에 둥둥
            else if (id == "drill")
            {
                CosBuild.Drill(me.look.drill, t); // 꾸미기: 드릴 스킨 (날 이름은 "bit")
            }
            else
            {
                Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.25f, 0), new Vector3(0.07f, 0.4f, 0.07f), DB.Hex(0x8a5a3a), 0.01f);
                Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, -0.25f, 0), new Vector3(0.32f, 0.36f, 0.06f), DB.Hex(0xa4adbb), 0.02f);
            }
            t.localRotation = Quaternion.Euler(0, 0, -20f);
            heldObj = t;
        }

        // ---------- 탐사 (시간이 걸림, 삽이면 빠름) ----------
        Spot exploring; float exploreT, exploreDur;
        void StartExplore(Spot sp)
        {
            if (sp.cd > 0f || exploring != null) { if (exploring == null) Explore(me, sp); return; }
            exploring = sp; exploreT = 0f;
            exploreDur = me.Holding("shovel") ? EnhCfg.ShovelTime(me.E("shovel")) : 3f; // 운빨 강화로 더 빨라짐
            if (!me.Holding("shovel")) Toast(L.T("탐사 중… (탐사 삽을 들면 훨씬 빨라요)"));
        }

        void UpdateExplore(float dt)
        {
            if (exploring == null) return;
            if (me.dead || me.stun > 0f || U.DistXZ(me.pos, new Vector3(exploring.x, 0, exploring.z)) > 10f || exploring.cd > 0f)
            {
                if (exploring.cd > 0f && exploreT < exploreDur) Toast(exploring.name + L.T(": 누가 먼저 뒤졌어요!"), 1);
                exploring = null; return;
            }
            exploreT += dt;
            if (U.Chance(dt * 14f)) fx.Puff(me.pos + me.tr.forward * 1.2f + Vector3.up * 0.3f, DB.Hex(0xb07a6a), 0.35f, 0.5f, new Vector3(U.R(-1.5f, 1.5f), U.R(1.5f, 3f), U.R(-1.5f, 1.5f)), 1f);
            if (Mathf.Repeat(exploreT, 0.25f) < dt) Snd.Tone(240f + exploreT * 60f, 0.05f, 3, 0.4f, -60f);
            if (exploreT >= exploreDur)
            {
                var sp = exploring; exploring = null;
                bool shovel = me.Holding("shovel");
                Explore(me, sp);
                if (shovel)
                {
                    string k = U.Pick(new[] { "ag", "au", "sap" });
                    int n = U.Chance(EnhCfg.ShovelDouble(me.E("shovel"))) ? 2 : 1; // 강화하면 가끔 2개
                    if (me.AddOre(k, n) > 0) Toast(L.T("삽 보너스: ") + DB.Ore(k).name + " +" + n, 2);
                }
            }
        }

        // ---------- 입력 ----------
        public bool bagOpen;
        void UpdateHotbar(float dt)
        {
            if (me == null) return;
            UpdateThumbs(); // 가방·단축칸 아이템 그림 찍기 (ItemIcons.cs)
            SyncOreHotbar(me); // 광석도 단축칸에
            UpdateLoose(dt); // 땅에 떨어진 광석 (OreDrop.cs)
            if (!me.dead && !menuOpen && !keyMenuOpen)
            {
                for (int i = 0; i < HotbarSize; i++)
                    if (Keys.Down("hot" + (i + 1)) && !(panelOpen && panel == PanelType.Lounge))
                    {
                        if (i < me.hotbar.Count) { me.hotSel = i; Sfx.Tick(); } else me.hotSel = i;
                    }
                int ps = Pad.HotStep(); // 패드 LB/RB: 단축칸 넘기기
                int hn = me.hotbar.Count;
                if (ps != 0 && !panelOpen && hn > 0) { int cur = me.hotSel >= 0 && me.hotSel < hn ? me.hotSel : (ps > 0 ? -1 : 0); me.hotSel = (cur + ps + hn) % hn; Sfx.Tick(); }
                if (!panelOpen && Keys.Down("bag")) { bagOpen = !bagOpen; Sfx.Tick(); }
                if (!panelOpen && htPhase == 0 && Keys.Down("drop") && me.Held != null && me.Held.StartsWith("ore:")) // 광석 버리기 (OreDrop.cs)
                {
                    string k = me.Held.Substring(4);
                    bool all = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                    DropOre(me, k, all ? me.Get(k) : 1);
                }
                if (!panelOpen && me.stun <= 0f && Keys.Down("use"))
                {
                    string h = me.Held;
                    if (me.riding && (h == null || !h.StartsWith("veh:") || h == "veh:" + me.rideId)) Dismount(me);
                    else if (h == "o2pack") UseO2Pack(me);
                    else if (h != null && h.StartsWith("veh:")) UseVehicleItem(h.Substring(4));
                    else if (me.riding) Dismount(me);
                }
            }
            RefreshHeld();
            if (heldObj != null)
            {
                if (heldId == "drill" && me.drilling) PoseDrilling(heldObj, me, dt); // 캐는 중: 앞으로 겨누고 덜덜
                else
                {
                    heldObj.localPosition = new Vector3(0.95f, 1.0f + Mathf.Sin(T * 3f) * 0.08f + (me.riding ? RideLift(me, me.rideId) : 0f), 0.35f);
                    heldObj.localRotation = Quaternion.Slerp(heldObj.localRotation, Quaternion.Euler(0, 0, -20f), Mathf.Min(1f, dt * 10f));
                    var bit = heldObj.Find("bit");
                    if (bit != null) bit.localRotation = Quaternion.Euler(0, T * 90f, 0);
                }
            }
            UpdateExplore(dt);
        }

        // ---------- 그리기 ----------
        void DrawHotbar()
        {
            DrawLooseLabels(); // 땅에 떨어진 광석 이름표 (OreDrop.cs)
            int n = HotbarSize;
            float s = 54f, gap = 6f, w = n * s + (n - 1) * gap;
            float x0 = VW / 2 - w / 2, y0 = VH - s - 40f;
            Fill(new Rect(x0 - 8, y0 - 8, w + 16, s + 16), new Color(0.08f, 0.07f, 0.16f, 0.75f), 14f);
            for (int i = 0; i < n; i++)
            {
                Rect r = new Rect(x0 + i * (s + gap), y0, s, s);
                bool sel = me.hotSel == i;
                Fill(r, sel ? CAccent : CEdge, 12f);
                Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), DB.Hex(0x14112a), 10f);
                GUI.Label(new Rect(r.x + 5, r.y + 2, 20, 16), "<size=11>" + (i + 1) + "</size>", sSmall);
                if (i >= me.hotbar.Count) continue;
                string id = me.hotbar[i];
                Color c = ItemCol(id);
                float bob = sel ? Mathf.Sin(T * 6f) * 2f : 0f;
                var tex = ItemIcon(id);
                if (tex != null) DrawIcon(new Rect(r.x + 5, r.y + 5 + bob, r.width - 10, r.height - 10), tex, c, null);
                else DrawIcon(new Rect(r.center.x - 16, r.center.y - 14 + bob, 32, 32), null, c, ItemGlyph(id));
                int hs = ItemStack(me, id);
                if (hs > 1) GUI.Label(new Rect(r.x, r.yMax - 17, r.width - 4, 16), "<size=11><b>×" + hs + "</b></size>", St(sSmall, align: TextAnchor.LowerRight));
                if (id.StartsWith("veh:"))
                {
                    var v = me.V(id.Substring(4));
                    if (v != null) GUI.Label(new Rect(r.x, r.yMax - 16, r.width - 4, 14), "<size=10><color=" + Hx(ResCfg.GradeCol[v.grade]) + ">" + new string('★', v.grade + 1) + "</color></size>", St(sSmall, align: TextAnchor.LowerRight));
                    if (me.riding && me.rideId == v.def.id) Fill(new Rect(r.x + 6, r.yMax - 8, r.width - 12, 3), CGood, 1.5f);
                    if (v != null && v.def.id == "beacon" && me.beaconCd > 0f)
                    {
                        float k = me.beaconCd / Miner.BeaconCd(v.grade, v.lv);
                        Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, (r.height - 6) * k), new Color(0, 0, 0, 0.6f), 10f);
                    }
                    if (v != null && v.def.id == "jet" && me.riding && me.rideId == "jet")
                        Bar(new Rect(r.x + 6, r.yMax - 8, r.width - 12, 4), me.jetFuel, DB.Hex(0xffc04d));
                    if (v != null && v.def.id != "beacon") // 배터리 (위쪽 막대)
                        Bar(new Rect(r.x + 6, r.y + 4, r.width - 12, 4), v.bat, v.bat < 0.25f ? CBad : DB.Hex(0x6fe0ff));
                }
            }
            // 손에 든 것 이름 + 설명
            string held = me.Held;
            string line = held == null ? "<color=" + Hx(CDim) + L.T(">빈 손</color>") : "<b>" + ItemName(me, held) + "</b>  <color=" + Hx(CDim) + ">" + ItemHint(me, held) + "</color>";
            GUI.Label(new Rect(VW / 2 - 400, y0 - 30, 800, 22), line, St(sLabel, size: 14, align: TextAnchor.MiddleCenter, wrap: false));

            DrawDrillHud(y0); // 드릴 캐기 안내 + 진행 막대 (DrillMine.cs)

            // 탐사 진행 막대
            if (exploring != null)
            {
                Rect pr = new Rect(VW / 2 - 150, y0 - 66, 300, 26);
                Fill(pr, new Color(0.08f, 0.07f, 0.16f, 0.9f), 13f);
                Bar(new Rect(pr.x + 8, pr.y + 17, pr.width - 16, 5), exploreT / exploreDur, CAccent);
                GUI.Label(new Rect(pr.x, pr.y - 1, pr.width, 20), exploring.name + L.T(" 탐사 중…"), St(sLabel, size: 13, align: TextAnchor.UpperCenter));
            }
        }

        void DrawBag()
        {
            int cols = 8, cap = me.cap;
            int rows = Mathf.CeilToInt(cap / (float)cols);
            float s = 46f, gap = 5f;
            // 도구 줄: 단축칸 물건(드릴·삽·탈것) + 유성 스캐너 + 지정 공격 표식
            var tools = me.hotbar.FindAll(x => !x.StartsWith("ore:")); // 광석은 아래 광석 칸에
            if (me.scanner) tools.Add("scanner");
            for (int k = 0; k < me.missiles; k++) tools.Add("missile"); // 1개 = 1칸 (합치지 않음)
            for (int k = 0; k < me.tMissiles; k++) tools.Add("tmissile");
            for (int k = 0; k < me.bigMissiles; k++) tools.Add("bigmissile");
            if (me.shield) tools.Add("shield");
            float ts = 54f, tg = 12f;
            float w = Mathf.Max(cols * s + (cols - 1) * gap, tools.Count * (ts + tg) - tg) + 36f;
            float h = rows * (s + gap) + 172f + ts + 58f;
            Rect r = new Rect(VW / 2 - w / 2, VH / 2 - h / 2 - 40f, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 18, r.y + 12, w - 36, 30), L.T("가방 ") + me.BagCount() + "/" + cap, sBig);
            GUI.Label(new Rect(r.x + 18, r.y + 14, w - 36, 30), "<color=" + Hx(CDim) + L.T(">B 닫기</color>"), St(sSmall, align: TextAnchor.UpperRight));

            // 도구
            float gx = r.x + 18, gy = r.y + 50;
            GUI.Label(new Rect(gx, gy, w - 36, 18), "<color=" + Hx(CDim) + L.T(">도구</color>"), sSmall);
            gy += 20;
            string hover = null;
            for (int i = 0; i < tools.Count; i++)
            {
                string id = tools[i];
                Rect c = new Rect(gx + i * (ts + tg), gy, ts, ts);
                int hi = -1, seen = 0; // 같은 물건이 여러 칸이면 몇 번째 칸인지로 단축칸 번호를 찾음
                for (int q = 0; q < i; q++) if (tools[q] == id) seen++;
                for (int q = 0; q < me.hotbar.Count; q++) if (me.hotbar[q] == id && seen-- == 0) { hi = q; break; }
                bool held = hi >= 0 && me.hotSel == hi;
                Fill(c, held ? CAccent : CEdge, 10f);
                Fill(new Rect(c.x + 2, c.y + 2, c.width - 4, c.height - 4), DB.Hex(0x14112a), 9f);
                DrawIcon(new Rect(c.x + 5, c.y + 5, c.width - 10, c.height - 10), ItemIcon(id), ItemCol(id), ItemGlyph(id));
                if (hi >= 0) GUI.Label(new Rect(c.x + 4, c.y + 1, 20, 16), "<size=11>" + (hi + 1) + "</size>", sSmall);
                int stack = ItemStack(me, id);
                if (stack > 1) GUI.Label(new Rect(c.x, c.yMax - 17, c.width - 4, 16), "<size=11><b>×" + stack + "</b></size>", St(sSmall, align: TextAnchor.LowerRight));
                if (c.Contains(Event.current.mousePosition)) hover = id;
                string nm = ItemName(me, id);
                GUI.Label(new Rect(c.x - tg / 2, c.yMax + 1, ts + tg, 16), "<size=10>" + nm + "</size>", St(sSmall, align: TextAnchor.UpperCenter, wrap: false));
            }
            gy += ts + 30;

            // 광석 하나 = 한 칸
            GUI.Label(new Rect(gx, gy, w - 36, 18), "<color=" + Hx(CDim) + L.T(">광석</color>"), sSmall);
            gy += 20;
            var cells = new List<string>();
            foreach (var o in DB.Ores) for (int i = 0; i < me.Get(o.id); i++) cells.Add(o.id);
            for (int i = 0; i < rows * cols; i++)
            {
                Rect c = new Rect(gx + (i % cols) * (s + gap), gy + (i / cols) * (s + gap), s, s);
                if (i >= cap) break;
                Fill(c, CEdge, 9f);
                Fill(new Rect(c.x + 2, c.y + 2, c.width - 4, c.height - 4), DB.Hex(0x14112a), 8f);
                if (i < cells.Count)
                {
                    var o = DB.Ore(cells[i]);
                    var tex = OreIcon(o.id);
                    if (tex != null) GUI.DrawTexture(new Rect(c.x + 4, c.y + 4, c.width - 8, c.height - 8), tex, ScaleMode.ScaleToFit, true);
                    else
                    {
                        Fill(new Rect(c.center.x - 13, c.center.y - 13, 26, 26), o.col, 7f);
                        Fill(new Rect(c.center.x - 9, c.center.y - 10, 8, 5), new Color(1, 1, 1, 0.55f), 2.5f);
                    }
                    if (c.Contains(Event.current.mousePosition))
                    {
                        hover = "ore:" + o.id;
                        Fill(c, new Color(1f, 1f, 1f, 0.12f), 9f);
                        var ev = Event.current;
                        if (ev.type == EventType.MouseDown && (ev.button == 0 || ev.button == 1) && htPhase == 0) // 왼쪽 = 1개, 오른쪽 = 그 종류 전부 버리기
                        {
                            DropOre(me, o.id, ev.button == 1 ? me.Get(o.id) : 1);
                            ev.Use();
                        }
                    }
                }
            }
            // 요약: 종류별 개수와 지금 팔면 얼마
            float value = 0f; var parts = new List<string>();
            foreach (var o in DB.Ores)
            {
                int n = me.Get(o.id); if (n <= 0) continue;
                parts.Add("<color=" + Hx(o.col) + ">◆</color>" + o.name + " " + n);
                value += n * market.m[o.id].price * (1f + me.SellBonus);
            }
            float yy = gy + rows * (s + gap) + 4;
            GUI.Label(new Rect(r.x + 18, yy, w - 36, 40), parts.Count > 0 ? string.Join("  ", parts) : L.T("비어 있음"), St(sLabel, size: 13));
            GUI.Label(new Rect(r.x + 18, yy + 58, w - 36, 22), "<color=" + Hx(CDim) + L.T(">광석 칸 클릭: 1개 버리기 · 오른쪽 클릭: 그 광석 전부 버리기 (땅에 떨어져서 아무나 주울 수 있어요)</color>"), sSmall);
            GUI.Label(new Rect(r.x + 18, yy + 40, w - 36, 22), L.T("지금 다 팔면 약 <b>") + Mathf.RoundToInt(value) + L.T("</b> 코인") + (me.StoreCount() > 0 ? L.T(" · 기지 창고 ") + me.StoreCount() + L.T("개") : ""), sSmall);

            // 마우스 올린 칸 이름 (Alt 로 커서를 띄웠을 때)
            if (hover != null)
            {
                string nm, ds;
                if (hover.StartsWith("ore:")) { var o = DB.Ore(hover.Substring(4)); nm = o.name; ds = L.T("지금 시세 ") + Mathf.RoundToInt(market.m[o.id].price) + L.T("코인") + L.T(" · 클릭: 1개 버리기 · 오른쪽 클릭: 전부"); }
                else { nm = ItemName(me, hover); ds = ItemHint(me, hover); }
                Vector2 mp = Event.current.mousePosition;
                var st = St(sSmall, wrap: false, rich: true);
                string txt = "<b>" + nm + "</b>  <color=" + Hx(CDim) + ">" + ds + "</color>";
                float tw = st.CalcSize(Tmp(txt)).x + 20f;
                Rect tr = new Rect(Mathf.Min(mp.x + 14, VW - tw - 4), mp.y + 16, tw, 26);
                Fill(tr, new Color(0.08f, 0.07f, 0.16f, 0.95f), 8f);
                GUI.Label(new Rect(tr.x + 10, tr.y + 4, tw - 10, 20), txt, st);
            }
        }
    }
}
