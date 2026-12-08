using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 젤리족: 말랑 분신 (2026-12-08) ----------
    // [Q] → 가방 광석 중 보낼 것만 체크하는 작은 창. 고른 건 기억해 둠(PlayerPrefs) → 다음엔 Q 두 번이면 바로 보냄.
    // 작은 젤리가 고른 광석을 들고 상인 문 앞까지 굴러가서, 도착한 순간의 시세로 대신 팔아 줌. 쿨 Abil.JellyCloneCool.
    // 분신은 보내는 사람 화면에만 보임(가벼운 연출). 판매 자체는 보통 판매와 같은 길(market.Sell)이라 온라인도 그대로 맞음.
    public partial class Miner
    {
        public float jellyCd;
    }

    public partial class Game
    {
        class JellyClone { public Miner owner; public Dictionary<string, int> load = new Dictionary<string, int>(); public Transform t; public CharVisual vis; public Vector3 pos; }
        readonly List<JellyClone> jellyClones = new List<JellyClone>();
        public bool jellyPickOpen;
        HashSet<string> jellySel;

        HashSet<string> JellySel
        {
            get
            {
                if (jellySel != null) return jellySel;
                jellySel = new HashSet<string>();
                // 처음엔 별빛석·운석은 빼고 전부 (아껴 둘 만한 것)
                string saved = PlayerPrefs.GetString("jelly_sel", "cu,ag,au,sap,eme,dia,stone");
                foreach (var k in saved.Split(',')) if (k.Length > 0) jellySel.Add(k);
                return jellySel;
            }
        }
        void SaveJellySel() { PlayerPrefs.SetString("jelly_sel", string.Join(",", new List<string>(JellySel).ToArray())); }

        Vector3 MerchantDoor { get { foreach (var r in rooms) if (r.name == "상인 가게") return r.outside; return Vector3.zero; } }

        void UpdateJellyClones(float dt)
        {
            if (!started) return;
            foreach (var p in players) if (p.jellyCd > 0f) p.jellyCd -= dt;

            // 내 입력
            if (me != null && me.Is("jelly"))
            {
                bool free = !panelOpen && !menuOpen && !keyMenuOpen && !bigMap && !me.dead && tWith < 0 && !gameOver;
                if (!free) jellyPickOpen = false;
                else if (Keys.Down("ability"))
                {
                    if (!jellyPickOpen)
                    {
                        if (me.jellyCd > 0f) Toast("말랑 분신 준비 중: " + Mathf.CeilToInt(me.jellyCd) + "초", 1);
                        else if (me.BagCount() == 0) Toast("가방에 보낼 광석이 없어요", 1);
                        else { jellyPickOpen = true; Sfx.Tick(); }
                    }
                    else SendJellyFromPick();
                }
            }
            else jellyPickOpen = false;

            // 봇 젤리: 황무지 멀리서 가방이 꽤 차면 분신으로 팜
            foreach (var p in players)
            {
                if (!p.isBot || p.remote || p.dead || !p.Is("jelly") || p.jellyCd > 0f || BotLv == 0) continue;
                if (p.BagCount() < p.cap * 0.7f || U.DistXZ(BotOut(p), MerchantDoor) < 60f) continue;
                var load = new Dictionary<string, int>();
                foreach (var o in DB.Ores) { int n = p.Get(o.id); if (n > 0 && o.id != "rare" && o.id != "met") load[o.id] = n; }
                SendJelly(p, load);
            }

            // 분신 굴러가기
            for (int i = jellyClones.Count - 1; i >= 0; i--)
            {
                var c = jellyClones[i];
                if (gameOver) { KillClone(c, i); continue; }
                Vector3 to = MerchantDoor;
                Vector3 d = new Vector3(to.x - c.pos.x, 0f, to.z - c.pos.z);
                float len = d.magnitude, step = Abil.JellyCloneSpeed * dt;
                if (len <= step + 0.5f)
                {
                    int tot = 0;
                    foreach (var kv in c.load)
                    {
                        // 맡겼던 광석을 잠깐 가방에 되돌려 놓고 보통 판매와 똑같이 팜 (시세·업적·온라인 동기화 그대로)
                        c.owner.bag[kv.Key] = c.owner.Get(kv.Key) + kv.Value;
                        tot += market.Sell(c.owner, kv.Key, kv.Value);
                    }
                    if (c.owner == me) { Sfx.Win(); Toast("말랑 분신이 상인에게 팔았어요: +" + tot + "코인", 2); }
                    if (c.t != null) for (int k = 0; k < 8; k++) fx.Puff(c.t.position + Vector3.up * 0.4f, DB.Hex(0x6ee36a), 0.3f, 0.8f, new Vector3(U.R(-3, 3), U.R(2, 5), U.R(-3, 3)));
                    KillClone(c, i);
                    continue;
                }
                c.pos += d / len * step;
                c.pos.y = U.H(c.pos.x, c.pos.z);
                if (c.t != null)
                {
                    float hop = Mathf.Abs(Mathf.Sin(T * 9f + i)) * 0.6f; // 통통 튀며 굴러감
                    c.t.position = c.pos + Vector3.up * hop;
                    c.t.rotation = Quaternion.LookRotation(d / len);
                    if (c.vis != null) c.vis.Animate(T, 1f, false);
                }
            }
        }

        void KillClone(JellyClone c, int i)
        {
            if (c.t != null) Destroy(c.t.gameObject);
            jellyClones.RemoveAt(i);
        }

        void SendJellyFromPick()
        {
            var load = new Dictionary<string, int>();
            foreach (var k in JellySel) { int n = me.Get(k); if (n > 0) load[k] = n; }
            if (load.Count == 0) { Toast("고른 광석이 가방에 없어요", 1); return; }
            jellyPickOpen = false;
            SendJelly(me, load);
        }

        void SendJelly(Miner p, Dictionary<string, int> load)
        {
            if (load.Count == 0 || p.jellyCd > 0f) return;
            Vector3 from = BotOut(p); // 건물 안이면 문 밖에서 출발
            var c = new JellyClone { owner = p, pos = from };
            int cnt = 0;
            foreach (var kv in load) { p.Remove(kv.Key, kv.Value); c.load[kv.Key] = kv.Value; cnt += kv.Value; }
            p.jellyCd = Abil.JellyCloneCool;
            if (p == me) // 분신은 내 화면에만 (온라인 다른 사람에겐 판매 결과만)
            {
                c.t = new GameObject("jelly_clone").transform;
                c.t.SetParent(world, false);
                c.t.localScale = Vector3.one * 0.45f;
                c.vis = new CharVisual(p.race, c.t);
                c.t.position = c.pos;
                for (int k = 0; k < 6; k++) fx.Puff(from + Vector3.up * 0.6f, DB.Hex(0x6ee36a), 0.3f, 0.7f, new Vector3(U.R(-2, 2), U.R(1, 3), U.R(-2, 2)));
                Sfx.Jump();
                Toast("말랑 분신 출발! 광석 " + cnt + "개를 상인에게 가져가요", 0);
            }
            jellyClones.Add(c);
        }

        // 고르는 창 + 쿨타임 표시
        void DrawJellyHUD()
        {
            if (me == null || !me.Is("jelly") || me.dead) return;
            if (!jellyPickOpen)
            {
                if (panelOpen || bigMap) return;
                string s = me.jellyCd > 0f ? "말랑 분신 " + Mathf.CeilToInt(me.jellyCd) + "초" : "[" + Keys.Name("ability") + "] 말랑 분신 준비됨";
                GUI.Label(new Rect(14, VH - 200, 260, 22), "<color=#6ee36a>" + s + "</color>", sSmall);
                return;
            }
            float w = 360, h;
            var list = new List<OreDef>();
            foreach (var o in DB.Ores) if (me.Get(o.id) > 0) list.Add(o);
            int rows = (list.Count + 2) / 3;
            h = 96 + rows * 34;
            Rect r = new Rect((VW - w) / 2f, VH * 0.55f - h / 2f, w, h);
            Box(r);
            GUI.Label(new Rect(r.x + 16, r.y + 10, w - 32, 22), "<b>말랑 분신</b> <color=" + Hx(CDim) + ">· 보낼 광석만 체크 (기억됨)</color>", sSmall);
            int sendN = 0, sendV = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                bool on = JellySel.Contains(o.id);
                Rect b = new Rect(r.x + 16 + (i % 3) * 110, r.y + 38 + (i / 3) * 34, 104, 28);
                string lab = (on ? "☑ " : "☐ ") + "<color=" + Hx(o.col) + ">◆</color>" + o.name + " " + me.Get(o.id);
                if (GUI.Button(b, lab, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, wordWrap = false }))
                {
                    if (on) JellySel.Remove(o.id); else JellySel.Add(o.id);
                    SaveJellySel(); Sfx.Tick();
                }
                if (on) { sendN += me.Get(o.id); sendV += me.Get(o.id) * market.Price(o.id); }
            }
            Rect bb = new Rect(r.x + 16, r.yMax - 46, w - 32 - 90, 34);
            if (GUI.Button(bb, "보내기 [" + Keys.Name("ability") + "] · " + sendN + "개 (지금 시세 약 " + sendV + ")", sSmall) && sendN > 0) SendJellyFromPick();
            if (GUI.Button(new Rect(bb.xMax + 8, bb.y, 82, 34), "닫기", sSmall)) jellyPickOpen = false;
        }
    }
}
