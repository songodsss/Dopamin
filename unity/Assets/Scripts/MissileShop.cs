using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 상인 가게 물건 + 발사 관제실 (유저 결정 2026-12-07) ----------
    //  사고파는 건 전부 상인 가게: 광석 팔기 / 미사일·큰 미사일·지정 미사일·방어막·산소팩·유성 스캐너 사기
    //  산 미사일은 가방 '도구' 줄에 보관 → 발사 관제실 콘솔에서 발사 (쿨 20초 공유)
    //   미사일·큰 미사일 = 랜덤 상대, 지정 미사일 = 상대를 골라서 (보통 미사일 피해)
    //  방어막: 다음에 맞는 미사일 한 발 피해 절반. 켜져 있는 동안은 방어 연구원 요격이 안 통함 (둘 중 하나만)
    //  산소팩: 단축칸에 들어감, 손에 들고 F → 산소 가득
    //  옛 '타겟 심볼'은 없앰 → 지정 미사일. 정보 연구원은 '반격 표식'(나를 쏜 사람에게 보통 미사일 지정 발사)
    public static class ShopCfg
    {
        public const int TMissileCost = 2500;  // 지정 미사일 (보통 1500 + 고르는 값)
        public const int ShieldCost = 3000;    // 방어막 (좀 비싸게)
        public const float ShieldCut = 0.5f;   // 방어막: 피해 절반
        public const int O2PackCost = 300;     // 산소팩
        public const int HoldMax = 9;          // 미사일 종류마다 최대 보유
        public const int O2PackMax = 3;
    }

    public partial class Miner
    {
        public int missiles;    // 보통 미사일 (랜덤 상대)
        public int bigMissiles; // 큰 미사일 (랜덤 상대)
        public int tMissiles;   // 지정 미사일 (상대 고름)
        public bool shield;     // 방어막 켜짐 (다음 한 발 피해 절반)
        public int o2packs;     // 산소팩
        public Miner revenge;   // 정보 연구원: 나를 쏜 사람 (보통 미사일을 이 사람에게 지정해서 쏠 수 있음)
        public int MissileStock { get { return missiles + bigMissiles + tMissiles; } }
        public int TMissileCost { get { return Mathf.RoundToInt(ShopCfg.TMissileCost * (MissileCost / (float)Cfg.MissileCost) / 10f) * 10; } } // 포병 할인 같이
    }

    public partial class Game
    {
        int merchTab; // 상인 창: 0 팔기 / 1 사기

        // 미사일 사기 (사람·봇 공용). kind 0 보통, 1 큰, 2 지정
        bool BuyMissile(Miner p, int kind)
        {
            int cost = kind == 1 ? p.BigMissileCost : kind == 2 ? p.TMissileCost : p.MissileCost;
            int have = kind == 1 ? p.bigMissiles : kind == 2 ? p.tMissiles : p.missiles;
            if (p.coins < cost || have >= ShopCfg.HoldMax) return false;
            p.coins -= cost;
            if (kind == 1) p.bigMissiles++; else if (kind == 2) p.tMissiles++; else p.missiles++;
            return true;
        }

        bool BuyShield(Miner p)
        {
            if (p.shield || p.coins < ShopCfg.ShieldCost) return false;
            p.coins -= ShopCfg.ShieldCost;
            SetShield(p, true);
            return true;
        }

        // 방어막 켜기/끄기. 온라인: 피해는 방장이 계산하니 방장과 모두에게 알림 (운빨 채널 재사용)
        void SetShield(Miner p, bool on)
        {
            p.shield = on;
            if (!Net.Online) return;
            int slot = players.IndexOf(p);
            if (Net.IsHost) Net.I.SendLuck("shd|" + slot + "|" + (on ? 1 : 0));
            else if (p == me && on) Net.I.SendLuckReq("shd|1");
        }

        bool BuyO2Pack(Miner p)
        {
            if (p.o2packs >= ShopCfg.O2PackMax || p.coins < ShopCfg.O2PackCost) return false;
            if (p == me && !p.hotbar.Contains("o2pack") && p.hotbar.Count >= HotbarSize) { Toast("단축칸이 꽉 찼어요", 1); return false; }
            p.coins -= ShopCfg.O2PackCost;
            p.o2packs++;
            if (p == me) AddHotbar(p, "o2pack");
            return true;
        }

        void UseO2Pack(Miner p)
        {
            if (p.o2packs <= 0) return;
            p.o2packs--;
            p.o2 = 100f;
            if (p == me)
            {
                Sfx.Win(); Toast("산소팩 사용! 산소 가득 (남은 " + p.o2packs + "개)", 2);
                if (p.o2packs <= 0) { int i = p.hotbar.IndexOf("o2pack"); if (i >= 0) p.hotbar.RemoveAt(i); }
                for (int k = 0; k < 10; k++) fx.Puff(p.pos + Vector3.up, DB.Hex(0x9fe8ff), 0.4f, 0.6f, new Vector3(U.R(-2, 2), U.R(1, 3), U.R(-2, 2)), 1f);
            }
        }

        // 발사 관제실에서 쏘기 (사람·봇 공용). kind 0 보통, 1 큰, 2 지정
        bool FireOwnedMissile(Miner p, Miner target, int kind)
        {
            if (target == null || target.dead || target == p) return false;
            int have = kind == 1 ? p.bigMissiles : kind == 2 ? p.tMissiles : p.missiles;
            if (have <= 0 || gameT - p.lastMissile < Cfg.MissileCool) return false;
            if (kind == 1) p.bigMissiles--; else if (kind == 2) p.tMissiles--; else p.missiles--;
            p.lastMissile = gameT;
            LaunchMissile(p, target, kind == 1);
            return true;
        }

        // 맞을 때 방어막 처리 (UpdateMissiles 에서 부름). 피해를 돌려줌
        int ShieldHit(Miner target, int dmg)
        {
            if (!target.shield) return dmg;
            int cut = Mathf.Max(1, Mathf.RoundToInt(dmg * (1f - ShopCfg.ShieldCut)));
            if (!Net.IsClientOnly) SetShield(target, false);
            else if (target == me) target.shield = false;
            ShieldFx(target);
            Toast((target == me ? "내" : target.name) + " 방어막이 막았어요! 피해 " + dmg + " → " + cut, target == me ? 2 : 0);
            return cut;
        }

        void ShieldFx(Miner target)
        {
            Vector3 c = target.site.pos + Vector3.up * 3f;
            Shockwave(new Vector3(c.x, U.H(c.x, c.z) + 0.4f, c.z), DB.Hex(0x7ad8ff), 16f, 0.8f);
            LightFlash(c, DB.Hex(0x7ad8ff), 8f, 30f, 0.5f);
        }

        // 기지 위 방어막 거품 (켜진 사람만)
        readonly Dictionary<Miner, Transform> shieldBubbles = new Dictionary<Miner, Transform>();
        void UpdateShieldBubbles()
        {
            foreach (var p in players)
            {
                Transform b;
                shieldBubbles.TryGetValue(p, out b);
                bool want = p.shield && !p.dead && p.site != null;
                if (want && b == null)
                {
                    // 기지를 감싸는 빛나는 고리 3개 (투명 구 대신: 툰 셰이더라 기지가 가려지지 않게)
                    var root = new GameObject("shield_" + p.name).transform;
                    root.SetParent(world, false);
                    root.position = p.site.pos + Vector3.up * 3f;
                    Color c = DB.Hex(0x7ad8ff);
                    for (int i = 0; i < 3; i++)
                    {
                        var ring = CosBuild.MeshObj(CosBuild.Torus(6.5f, 0.12f), root, Vector3.zero, new Vector3(90f + i * 60f, i * 60f, 0), Vector3.one, c, 0f, c * 0.9f);
                        var col = ring.GetComponent<Collider>(); if (col != null) Destroy(col);
                    }
                    shieldBubbles[p] = root;
                }
                else if (!want && b != null) { Destroy(b.gameObject); shieldBubbles.Remove(p); }
                else if (b != null) { b.rotation = Quaternion.Euler(0, T * 40f, Mathf.Sin(T) * 8f); b.localScale = Vector3.one * (1f + Mathf.Sin(T * 2f) * 0.03f); }
            }
        }

        // 온라인: 방어막 메시지 (Luck.cs 의 LuckFromClient / LuckFromHost 가 넘김)
        void ShieldFromClient(int slot, string[] f)
        {
            if (slot < 0 || slot >= players.Count) return;
            SetShield(players[slot], f.Length >= 2 && f[1] == "1");
        }
        void ShieldFromHost(string[] f)
        {
            if (f.Length < 3) return;
            int s; if (!int.TryParse(f[1], out s) || s < 0 || s >= players.Count) return;
            players[s].shield = f[2] == "1";
        }

        // ---------- 상인 창 ----------
        void DrawMerchant()
        {
            GUILayout.BeginHorizontal();
            if (Btn("광석 팔기", true, merchTab == 0, GUILayout.Width(160))) merchTab = 0;
            if (Btn("물건 사기", true, merchTab == 1, GUILayout.Width(160))) merchTab = 1;
            GUILayout.FlexibleSpace();
            GUILayout.Label(CoinsLine(), sLabel, GUILayout.Width(120));
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            if (merchTab == 0) DrawMerchantSell(); else DrawMerchantBuy();
        }

        Vector2 shopScroll;
        void DrawMerchantBuy()
        {
            bool disc = me.MissileCost < Cfg.MissileCost;
            GUILayout.Label("산 물건은 가방(" + Keys.Name("bag") + ")에 들어가요. 미사일은 <b>발사 관제실</b>에 가서 쏴요." + (disc ? " <color=" + Hx(CGood) + ">포병 연구원 할인 중</color>" : ""), sSmall);
            GUILayout.Space(4);
            shopScroll = GUILayout.BeginScrollView(shopScroll);
            int M = ShopCfg.HoldMax;
            ShopRow("missile", "미사일", "상대 기지 -" + MissileDmgOf(false) + " · 랜덤 상대", me.MissileCost, me.missiles + "/" + M, me.missiles < M, () => BuyMissile(me, 0));
            ShopRow("tmissile", "지정 미사일", "상대 기지 -" + MissileDmgOf(false) + " · <b>맞힐 상대를 골라서</b> 쏴요", me.TMissileCost, me.tMissiles + "/" + M, me.tMissiles < M, () => BuyMissile(me, 2));
            ShopRow("bigmissile", "큰 미사일", "상대 기지 -" + MissileDmgOf(true) + " (보통의 " + Cfg.BigMissileMul + "배) · 랜덤 상대", me.BigMissileCost, me.bigMissiles + "/" + M, me.bigMissiles < M, () => BuyMissile(me, 1));
            ShopRow("shield", "방어막", "다음에 맞는 미사일 한 발 피해 절반. 켜져 있으면 방어 연구원 요격은 안 통해요", ShopCfg.ShieldCost, me.shield ? "켜짐" : "없음", !me.shield, () => BuyShield(me));
            ShopRow("o2pack", "산소팩", "단축칸에서 들고 " + Keys.Name("use") + " → 산소 가득. 먼 황무지 탐사용", ShopCfg.O2PackCost, me.o2packs + "/" + ShopCfg.O2PackMax, me.o2packs < ShopCfg.O2PackMax, () => BuyO2Pack(me));
            ShopRow("scanner", "유성 스캐너", me.Is("shroom") ? "버섯족은 원래 유성이 보여요" : "떨어진 유성 위치가 보여요 (한 번 사면 끝)", Cfg.ScannerCost, me.scanner ? "보유" : "없음", !me.scanner, () =>
            {
                if (me.coins < Cfg.ScannerCost || me.scanner) return false;
                me.coins -= Cfg.ScannerCost; me.scanner = true; return true;
            });
            GUILayout.EndScrollView();
        }

        void ShopRow(string icon, string name, string desc, int cost, string have, bool canMore, System.Func<bool> buy)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(60));
            Rect ir = GUILayoutUtility.GetRect(54, 54, GUILayout.Width(54), GUILayout.Height(54));
            Fill(ir, CEdge, 10f);
            Fill(new Rect(ir.x + 2, ir.y + 2, ir.width - 4, ir.height - 4), DB.Hex(0x14112a), 9f);
            DrawIcon(new Rect(ir.x + 5, ir.y + 5, ir.width - 10, ir.height - 10), ItemIcon(icon), ItemCol(icon), ItemGlyph(icon));
            GUILayout.Space(10);
            GUILayout.BeginVertical();
            GUILayout.Label("<b>" + name + "</b>  <color=" + Hx(CDim) + ">" + have + "</color>", sLabel);
            GUILayout.Label(desc, sSmall);
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            if (Btn(canMore ? "사기 " + cost : "가득", canMore && me.coins >= cost, true, GUILayout.Width(120), GUILayout.Height(40)))
            {
                if (buy()) { Sfx.Coin(); Toast(name + " 샀어요!", 2); }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        // ---------- 발사 관제실 창 ----------
        void DrawLaunch()
        {
            Header("발사 관제실", "가진 미사일: 보통 <b>" + me.missiles + "</b> · 지정 <b>" + me.tMissiles + "</b> · 큰 <b>" + me.bigMissiles + "</b>.  미사일은 <b>상인 가게</b>에서 사요.");
            var opp = Alive(me);
            float cool = Cfg.MissileCool - (gameT - me.lastMissile);
            bool ready = cool <= 0f && opp.Count > 0;
            if (me.MissileStock == 0)
                GUILayout.Label("<color=" + Hx(CBad) + ">미사일이 없어요. 상인 가게에서 사 오세요</color>", sLabel);
            else if (!ready && opp.Count > 0) GUILayout.Label("<color=" + Hx(CBad) + ">재장전 중… " + Mathf.CeilToInt(cool) + "초</color>", sLabel);
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (Btn("미사일 랜덤 발사 (" + me.missiles + ")", me.missiles > 0 && ready, true, GUILayout.Width(250)))
            {
                FireOwnedMissile(me, U.Pick(opp), 0); ClosePanel(); GUILayout.EndHorizontal(); return;
            }
            GUILayout.Space(10);
            if (Btn("큰 미사일 랜덤 발사 (" + me.bigMissiles + ")", me.bigMissiles > 0 && ready, true, GUILayout.Width(260)))
            {
                FireOwnedMissile(me, U.Pick(opp), 1); ClosePanel(); GUILayout.EndHorizontal(); return;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(12);
            GUILayout.Label("지정 미사일 (" + me.tMissiles + "개): 맞힐 상대 고르기", sSmall);
            GUILayout.BeginHorizontal();
            foreach (var q in opp)
            {
                if (Btn(q.name + " (체력 " + q.baseHP + ")" + (q.shield ? " · 방어막" : ""), me.tMissiles > 0 && ready))
                {
                    FireOwnedMissile(me, q, 2); ClosePanel(); GUILayout.EndHorizontal(); return;
                }
            }
            GUILayout.EndHorizontal();
            // 정보 연구원: 나를 쏜 사람에게 보통 미사일로 반격
            if (me.revenge != null && !me.revenge.dead)
            {
                GUILayout.Space(8);
                if (Btn("반격! " + me.revenge.name + "에게 보통 미사일 (정보 연구원)", me.missiles > 0 && ready, false, GUILayout.Width(380)))
                {
                    if (FireOwnedMissile(me, me.revenge, 0)) me.revenge = null;
                    ClosePanel(); return;
                }
            }
            GUILayout.Space(10);
            GUILayout.Label("기지 체력 " + Cfg.BaseHP + " · 한 방 " + MissileDmgOf(false) + ", 큰 미사일 " + MissileDmgOf(true) + " (15분부터 ×2, 25분부터 ×3) · 다시 쏘려면 " + (int)Cfg.MissileCool + "초(모두 같이). 기지 수리는 없어요", sSmall);
            GUILayout.Label("<color=" + Hx(CAccent) + ">운빨</color>: 쏠 때마다 " + Mathf.RoundToInt(Luck.CritChance * 100f) + "% 확률로 <b>대박 미사일</b> (피해 " + Luck.CritMul + "배). 방어막 켜진 기지는 피해 절반", sSmall);
        }

        // ---------- 가방 아이콘 ----------
        static void IconMissile(Transform root, int kind)
        {
            bool big = kind == 1;
            var t = new GameObject("m").transform; t.SetParent(root, false);
            t.localRotation = Quaternion.Euler(0, 0, -40f);
            float s = big ? 0.95f : 0.8f;
            t.localScale = Vector3.one * s;
            t.localPosition = new Vector3(0.5f * s, -0.6f * s, 0);
            Color body = big ? DB.Hex(0xffd23c) : kind == 2 ? DB.Hex(0xff8a9a) : DB.Hex(0xf4f0ff), fin = DB.Hex(0xe8505b), win = DB.Hex(0x6ff0ff);
            CosBuild.MeshObj(Geo.Lathe("icon_missile", new[] { new Vector2(0.36f, 0f), new Vector2(0.4f, 1.1f), new Vector2(0.28f, 1.6f), new Vector2(0f, 2.0f) }, 20), t, Vector3.zero, Vector3.zero, Vector3.one, body, 0.03f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.15f, 0.33f), new Vector3(0.26f, 0.26f, 0.1f), win, 0.015f, win * 0.5f);
            for (int i = 0; i < 3; i++)
            {
                var f = Toon.Prim(PrimitiveType.Cube, t, Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, 0.28f, 0.42f), new Vector3(0.08f, 0.56f, 0.36f), fin, 0.02f);
                f.transform.localRotation = Quaternion.Euler(0, i * 120f, 0);
            }
            if (big) Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.75f, 0), new Vector3(0.84f, 0.08f, 0.84f), fin, 0.02f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.12f, 0), new Vector3(0.4f, 0.3f, 0.4f), DB.Hex(0xff9a3a), 0f, DB.Hex(0xff8a2a));
            if (kind == 2) // 지정: 과녁 고리
            {
                Color red = DB.Hex(0xe8505b);
                CosBuild.MeshObj(CosBuild.Torus(0.5f, 0.07f), root, new Vector3(-0.45f, 0.45f, 0.3f), new Vector3(90, 0, 0), Vector3.one, red, 0.02f, red * 0.3f);
                Toon.Prim(PrimitiveType.Sphere, root, new Vector3(-0.45f, 0.45f, 0.3f), new Vector3(0.2f, 0.2f, 0.1f), red, 0.015f, red * 0.4f);
            }
        }

        static void IconShield(Transform t)
        {
            Color c = DB.Hex(0x7ad8ff), rim = DB.Hex(0x3a6aa0);
            Toon.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(1.2f, 1.4f, 0.3f), c, 0.035f, c * 0.35f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, 0, 0.1f), new Vector3(0.8f, 1.0f, 0.2f), rim, 0.0f, rim * 0.3f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(-0.2f, 0.28f, 0.18f), new Vector3(0.2f, 0.3f, 0.06f), Color.white, 0f, Color.white * 0.8f);
        }

        static void IconO2Pack(Transform t)
        {
            // 작은 산소팩: 말랑한 파우치 + 빨대 마개 + O₂ 동그라미
            Color body = DB.Hex(0x9fe8ff), band = DB.Hex(0x3fb8d8), cap = DB.Hex(0xf4f0ff);
            t.localRotation = Quaternion.Euler(0, 0, -12f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.05f, 0), new Vector3(1.0f, 1.15f, 0.45f), body, 0.035f, body * 0.15f);
            Toon.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.5f, 0), new Vector3(0.62f, 0.12f, 0.3f), band, 0.025f);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.66f, 0), new Vector3(0.2f, 0.1f, 0.2f), cap, 0.02f);
            Toon.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.82f, 0), new Vector3(0.08f, 0.12f, 0.08f), band, 0.015f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(0, -0.08f, 0.2f), new Vector3(0.42f, 0.42f, 0.08f), Color.white, 0.015f);
            CosBuild.MeshObj(CosBuild.Torus(0.12f, 0.035f), t, new Vector3(0, -0.06f, 0.25f), new Vector3(90, 0, 0), Vector3.one, band, 0f, band * 0.4f);
            Toon.Prim(PrimitiveType.Sphere, t, new Vector3(-0.26f, 0.2f, 0.18f), new Vector3(0.12f, 0.24f, 0.05f), Color.white, 0f, Color.white * 0.8f);
        }
    }
}
