using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 꾸미기: 홈 화면 꾸미기 방, 판에 겉모습 적용, 판 끝 별조각 정산 (데이터/모양은 Cosmetics.cs)
    public partial class Game
    {
        public bool cosOpen;
        int cosTab, cosRaceIdx;
        string cosSelId;
        Vector2 cosScroll;
        Cos.Reward cosReward;
        const float EmoteDur = 3f;

        // ---------- 판 시작: 모두에게 겉모습 입히기 ----------
        void CosSetupMatch()
        {
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == me) p.look = Cos.LookFor(p.race.id);
                else if (p.isBot) p.look = BotLook(p, i);
                else
                {
                    // 다른 사람: 모선 대기실에서 입었던 모습으로 시작 (출발 장면 기지 우주선), 프로필이 오면 바뀜
                    CosLook L = null;
                    if (Net.Online && i < Net.I.roster.Count && !string.IsNullOrEmpty(Net.I.roster[i].look)) L = CosLook.FromNet(Net.I.roster[i].look);
                    if (L != null) { L.skin = "skin_base"; L.aura = false; }
                    p.look = L ?? new CosLook();
                }
                DressPlayer(p);
            }
        }

        // 봇: 슬롯 번호로 정해지는 랜덤 (온라인에서도 모두 같은 모습)
        static CosLook BotLook(Miner p, int slot)
        {
            int h = 0; foreach (char ch in p.race.id) h = h * 31 + ch;
            var rnd = new System.Random(slot * 7919 + (h & 0xffff));
            System.Func<string, string, string> Pick = (slot_, def) =>
            {
                if (rnd.NextDouble() < 0.4) return def;
                var list = new List<CosItem>();
                foreach (var it in Cos.Items) if (it.slot == slot_ && !it.unlock.StartsWith("lv:") && it.Tier <= 2) list.Add(it);
                return list[rnd.Next(list.Count)].id;
            };
            return new CosLook
            {
                hat = Pick("hat", "hat_helmet"), face = Pick("face", "face_none"), flag = "flag_base", drill = Pick("drill", "drill_base"),
                trail = Pick("trail", "trail_base"), emote = Pick("emote", "emote_hop"), title = Pick("title", "title_none"), baseId = Pick("base", BaseBuild.Default), ride = Pick("ride", "ride_base"),
            };
        }

        void DressPlayer(Miner p)
        {
            CosBuild.Dress(p.vis, p.look);
            DressBase(p);
            p.lookKey = p.look.VisKey();
        }

        // 기지 디자인: 기본 돔이면 원래 glb, 아니면 원래 모양을 숨기고 그 디자인을 새로 세움
        // 색은 늘 종족 색 (한 판에 종족이 안 겹쳐서 색으로 누구 기지인지 구분됨)
        void DressBase(Miner p)
        {
            var site = p.site;
            if (site == null || site.tr == null || p.dead) return;
            string id = p.look.baseId;
            var it = Cos.Item(id);
            if (it == null || it.slot != "base") id = BaseBuild.Default;
            if (site.design == id) return;
            if (site.design == null && id == BaseBuild.Default && site.tr.Find("cos_base") == null) { site.design = id; return; } // 처음부터 기본: 그대로
            site.design = id;
            RemoveOccluder(site.tr);
            if (site.cos != null) { site.cos.gameObject.SetActive(false); Destroy(site.cos.gameObject); site.cos = null; }
            site.anim = null;
            bool custom = id != BaseBuild.Default;
            foreach (Transform ch in site.tr) if (ch.name != "cos_base") ch.gameObject.SetActive(!custom);
            if (custom)
            {
                System.Action<float> an;
                site.cos = BaseBuild.Make(id, site.tr, p.race.col, out an, site.idx);
                site.anim = an;
            }
            AddOccluder(site.tr.gameObject, true);
        }

        string CosName(Miner p)
        {
            var it = Cos.Item(p.look.title);
            if (it == null || p.look.title == "title_none") return p.name;
            int tier = it.Tier;
            return tier >= 4 ? "✦『" + it.name + "』✦ " + p.name : tier >= 3 ? "『" + it.name + "』 " + p.name : "「" + it.name + "」 " + p.name;
        }

        // ---------- 매 프레임 ----------
        void UpdateCos(float dt)
        {
            UpdateCosProps(dt);
            if (cosOpen) UpdateCosStage(dt);
            else if (cosStage != null) DestroyCosStage();
            if (!started)
            {
                // 홈 광장의 12종족도 내 모자/얼굴을 씀
                string key = Cos.Look.hat + Cos.Look.face + homeChars.Count + string.Join(",", Cos.Data.raceSkin) + string.Join(",", Cos.Data.auraOn);
                if (homeChars.Count > 0 && key != homeDressKey)
                {
                    homeDressKey = key;
                    foreach (var hc in homeChars) CosBuild.Dress(hc, Cos.LookFor(hc.race));
                }
                return;
            }
            if (me != null && !me.dead && !paused && !gameOver && !panelOpen && !menuOpen && !keyMenuOpen && Keys.Down("emote"))
            {
                me.emoteT = 0f; me.emoteId = me.look.emote; me.look.emoteSeq++;
            }
            foreach (var p in players)
            {
                if (p.dead) continue;
                if (p.emoteT >= 0f)
                {
                    p.emoteT += dt;
                    bool winDance = gameOver && p == winner;
                    if (!winDance && (p.emoteT > EmoteDur || p.moving > 0.3f)) p.emoteT = -1f;
                    else if (p.room == me.room) EmoteFx(p.emoteId, p.pos, p.emoteT, dt, 1f);
                }
                if (p.look.aura && p.room == me.room && U.Chance(dt * 5f) && Vector3.Distance(p.pos, cam.transform.position) < 60f)
                    fx.Puff(p.pos + Vector3.up * 0.9f + Random.insideUnitSphere * 1.1f, Color.Lerp(p.race.col, Color.white, 0.4f), 0.1f, 0.9f, Vector3.up * 0.5f, 0.4f);
            }
        }
        string homeDressKey;

        // PlaceChar 다음에 부름: 춤, 모자 장식 흔들기
        void CosPlace(Miner p)
        {
            if (p.emoteT >= 0f) CosBuild.Emote(p.vis, p.emoteId, p.emoteT);
            CosBuild.Bob(p.vis, T);
        }

        // ---------- 미사일 테마 (모양 + 꼬리 + 터지는 연출) ----------
        // SpawnMissile 에서 부름: 테마 모양으로 바꿈
        void CosMissileModel(Miner from, Transform g)
        {
            string id = from != null ? from.look.trail : "trail_base";
            var olds = new List<Transform>();
            foreach (Transform c in g) olds.Add(c);
            if (CosBuild.Missile(id, g)) foreach (var c in olds) Destroy(c.gameObject);
            AddRibbon(g, id, 1f);
            StartCoroutine(ClearSoon(g)); // 처음 자리 잡을 때 생기는 긴 선 지우기
        }

        System.Collections.IEnumerator ClearSoon(Transform g)
        {
            yield return null;
            if (g != null) ClearRibbons(g);
        }

        // 매끈한 리본 꼬리 (TrailRenderer 2겹: 진한 심 + 넓고 옅은 빛)
        static Material ribbonMat;
        static Color[] RibbonCols(string id)
        {
            switch (id)
            {
                case "trail_plane": return new[] { DB.Hex(0xff5a5a), DB.Hex(0xffb84d), DB.Hex(0xffe45c), DB.Hex(0x6ee36a), DB.Hex(0x5ab0ff), DB.Hex(0x9a6aff) };
                case "trail_balloon": return new[] { DB.Hex(0xbfe8ff), DB.Hex(0x5ab8ff) };
                case "trail_duck": return new[] { DB.Hex(0xffffff), DB.Hex(0x9fe8ff), DB.Hex(0x5ab8ff) };
                case "trail_gift": return new[] { DB.Hex(0xe8303a), Color.white, DB.Hex(0xe8303a), Color.white, DB.Hex(0xe8303a), Color.white, DB.Hex(0xe8303a), Color.white };
                case "trail_comet": return new[] { DB.Hex(0xfff6c0), DB.Hex(0xffd84a), DB.Hex(0xe8a020) };
                case "trail_jackpot": return new[] { DB.Hex(0xfff2a0), DB.Hex(0xffc93c), DB.Hex(0xe8902a) };
                case "trail_gem": return new[] { Color.white, DB.Hex(0x9ff4ff), DB.Hex(0x5ce8f0) };
                case "trail_firework": return new[] { DB.Hex(0xfff38a), DB.Hex(0xffb03a), DB.Hex(0xff5a3a), DB.Hex(0x8a6a7a) };
                case "trail_toy": return new[] { DB.Hex(0xfff38a), DB.Hex(0xff8a3a), DB.Hex(0xc8c0d8) };
                case "trail_banana": return new[] { DB.Hex(0xfff6a0), DB.Hex(0xffe04a) };
                case "trail_clover": return new[] { DB.Hex(0xfff38a), DB.Hex(0x8affa0), DB.Hex(0x3fb04a) };
                case "trail_ufo": return new[] { DB.Hex(0xe0ffe0), DB.Hex(0x7dff8a), DB.Hex(0x5ab0ff) };
                case "trail_storm": return new[] { Color.white, DB.Hex(0xc8cce8), DB.Hex(0x6a6a88) };
                case "trail_dice": return new[] { Color.white, DB.Hex(0xff8a9a), DB.Hex(0xe8304a) };
                case "trail_shark": return new[] { Color.white, DB.Hex(0x9fe8ff), DB.Hex(0x3a8ad8) };
                case "trail_cat": return new[] { DB.Hex(0xfff2a0), DB.Hex(0xffc93c), DB.Hex(0xe8304a) };
                case "trail_dragon": return new[] { DB.Hex(0xfff080), DB.Hex(0xff8a2a), DB.Hex(0xe02a2a), DB.Hex(0x4ad67a) };
                case "trail_blackhole": return new[] { DB.Hex(0xffd0ff), DB.Hex(0xc06aff), DB.Hex(0x3a1a6a), DB.Hex(0x0a0612) };
                case "trail_angel": return new[] { Color.white, DB.Hex(0xfff6c0), DB.Hex(0xffe27a), DB.Hex(0xffc0e0) };
                case "trail_lava": return new[] { DB.Hex(0xfff080), DB.Hex(0xff8a1a), DB.Hex(0xc02a1a), DB.Hex(0x3a2a2a) };
                case "trail_phoenix": return new[] { DB.Hex(0xfffbe0), DB.Hex(0xffe45c), DB.Hex(0xff8a2a), DB.Hex(0xff3a2a), DB.Hex(0xb02a6a) };
                case "trail_slot": return new[] { Color.white, DB.Hex(0xfff2a0), DB.Hex(0xffc93c), DB.Hex(0xe8304a), DB.Hex(0x5ab0ff) };
                case "trail_planet": return new[] { Color.white, DB.Hex(0xffd8a0), DB.Hex(0x9ff4ff), DB.Hex(0x5ab0ff), DB.Hex(0x6a4ad6) };
                case "trail_whale": return new[] { Color.white, DB.Hex(0x9ff4ff), DB.Hex(0x5a7aff), DB.Hex(0x6a4ad6), DB.Hex(0x2a1a5a) };
                default: return RibbonCols2(id) ?? new[] { DB.Hex(0xfff2c0), DB.Hex(0xffb050), DB.Hex(0xc8c0d8) };
            }
        }
        static float RibbonWidth(string id)
        {
            switch (id)
            {
                case "trail_banana": return 0.5f;
                case "trail_plane": return 1.1f;
                case "trail_comet": return 2.2f;
                case "trail_firework": case "trail_toy": return 0.8f;
                case "trail_balloon": case "trail_clover": return 0.9f;
                case "trail_blackhole": case "trail_lava": case "trail_dragon": return 1.8f;
                case "trail_phoenix": case "trail_planet": case "trail_whale": case "trail_slot": return 2.6f;
                default: { float w2 = RibbonWidth2(id); return w2 > 0f ? w2 : 1.3f; }
            }
        }

        void AddRibbon(Transform g, string id, float scale)
        {
            if (ribbonMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) return;
                ribbonMat = new Material(sh);
            }
            var cols = RibbonCols(id);
            for (int layer = 0; layer < 2; layer++)
            {
                var host = layer == 0 ? g.gameObject : new GameObject("cos_ribbon_glow");
                if (layer == 1) { host.transform.SetParent(g, false); }
                var tr = host.AddComponent<TrailRenderer>();
                tr.sharedMaterial = ribbonMat;
                int tier = Cos.Item(id) != null ? Cos.Item(id).Tier : 0;
                tr.time = id == "trail_comet" ? 1.4f : tier >= 4 ? 1.6f : tier >= 3 ? 1.2f : 0.9f;
                tr.minVertexDistance = 0.25f * scale;
                tr.numCapVertices = 4; tr.numCornerVertices = 2;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.widthMultiplier = RibbonWidth(id) * scale * (layer == 0 ? 1f : tier >= 4 ? 3.4f : tier >= 3 ? 2.9f : 2.4f);
                tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.55f), new Keyframe(1f, 0f));
                var grad = new Gradient();
                var ck = new GradientColorKey[cols.Length];
                for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], cols.Length == 1 ? 0f : i / (float)(cols.Length - 1));
                float a0 = layer == 0 ? 0.95f : tier >= 3 ? 0.4f : 0.28f;
                grad.SetKeys(ck, new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(a0 * 0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
                if (id == "trail_gift" && layer == 0) grad.mode = GradientMode.Fixed; // 사탕 줄무늬
                tr.colorGradient = grad;
            }
        }

        static void ClearRibbons(Transform g)
        {
            foreach (var tr in g.GetComponentsInChildren<TrailRenderer>(true)) tr.Clear();
        }

        // true 면 기본 연기 대신 이걸로 그림. t = 미사일 (빙글빙글 돌리기)
        bool CosTrail(Miner from, Vector3 p, Vector3 dir, Transform t = null)
        {
            if (from == null) return false;
            string id = from.look.trail;
            if (t != null)
            {
                if (id == "trail_plane") t.rotation *= Quaternion.Euler(0, T * 400f, 0);
                else if (id == "trail_gift" || id == "trail_gem") t.rotation *= Quaternion.Euler(T * 200f, T * 150f, 0);
                else if (id == "trail_jackpot") t.rotation *= Quaternion.Euler(0, T * 250f, 0);
                else if (id == "trail_balloon") t.localScale = new Vector3(1f + Mathf.Sin(T * 12f) * 0.1f, 1f - Mathf.Sin(T * 12f) * 0.1f, 1f + Mathf.Sin(T * 12f) * 0.1f);
                else if (id == "trail_comet") t.rotation *= Quaternion.Euler(0, T * 300f, 0);
                else if (!CosSpin2(id, t, T)) CosSpinX(id, t, T);
            }
            return TrailPuff(id, p, dir, 1f);
        }

        static readonly Color[] Confetti = { DB.Hex(0xff4d6d), DB.Hex(0xffd23c), DB.Hex(0x5ce8b0), DB.Hex(0x5ab0ff), DB.Hex(0xb27aff), DB.Hex(0xff8ad8) };

        bool TrailPuff(string id, Vector3 p, Vector3 dir, float size)
        {
            if (id != "trail_base" && Cos.Item(id) != null && U.Chance(0.45f)) return true; // 리본 꼬리가 있으니 반짝이는 조금만
            Vector3 back = dir.sqrMagnitude > 0.0001f ? -dir.normalized : Vector3.down;
            switch (id)
            {
                case "trail_plane":
                    if (U.Chance(0.5f)) fx.Puff(p + back * 1.6f * size + Random.insideUnitSphere * 0.8f * size, U.Chance(0.5f) ? Color.white : U.Pick(Confetti), 0.2f * size, 0.9f, Random.insideUnitSphere * 2f * size, 0.1f);
                    return true;
                case "trail_balloon":
                    if (U.Chance(0.6f)) fx.Puff(p + back * 1.2f * size + Random.insideUnitSphere * 0.5f * size, U.Chance(0.5f) ? DB.Hex(0x5ab8ff) : DB.Hex(0xbfe8ff), 0.2f * size, 0.8f, new Vector3(0, -6f, 0) * size, 0.3f);
                    return true;
                case "trail_duck":
                    for (int i = 0; i < 2; i++) fx.Puff(p + back * 1.3f * size + Random.insideUnitSphere * 0.9f * size, U.Chance(0.6f) ? DB.Hex(0xe8fbff) : DB.Hex(0x9fe8ff), U.R(0.2f, 0.5f) * size, U.R(0.8f, 1.5f), Random.insideUnitSphere * 0.8f * size + Vector3.up * 0.6f * size, 0.4f);
                    return true;
                case "trail_gift":
                    for (int i = 0; i < 2; i++) fx.Puff(p + back * 1.2f * size + Random.insideUnitSphere * 0.7f * size, U.Pick(Confetti), 0.18f * size, U.R(0.8f, 1.6f), Random.insideUnitSphere * 2f * size + Vector3.down * 2f * size, 0.2f);
                    return true;
                case "trail_comet":
                    if (U.Chance(0.25f) && cosProps.Count < 300)
                    {
                        var st = PropRoot(p + back * 1.5f * size + Random.insideUnitSphere * 1.2f * size, size * U.R(0.25f, 0.45f));
                        CosBuild.MeshObj(CosBuild.Star(5, 1f, 0.45f, 0.25f), st, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xffd84a), 0.02f, DB.Hex(0x806010));
                        AddProp(st, U.R(0.8f, 1.3f), true, Random.insideUnitSphere * size, false);
                    }
                    fx.Puff(p + back * 0.8f * size, DB.Hex(0xfff6c0), 0.6f * size, 1.2f, null, 0.8f);
                    fx.Puff(p + back * 1.5f * size, DB.Hex(0xffd23c), 0.6f * size, 1.2f, null, 1f);
                    if (U.Chance(0.5f)) fx.Puff(p + Random.insideUnitSphere * 1.6f * size, Color.white, 0.15f * size, 1f, Random.insideUnitSphere * size, 0.2f);
                    return true;
                case "trail_jackpot":
                    fx.Puff(p + back * 1.2f * size + Random.insideUnitSphere * 0.6f * size, U.Chance(0.7f) ? DB.Hex(0xffc93c) : DB.Hex(0xfff2a0), 0.22f * size, 1.2f, new Vector3(0, -3f, 0) * size + Random.insideUnitSphere * size, 0.2f);
                    if (U.Chance(0.4f)) fx.Puff(p + Random.insideUnitSphere * 1.2f * size, Color.white, 0.12f * size, 0.5f, null, 0.5f);
                    return true;
                case "trail_gem":
                    if (U.Chance(0.25f) && cosProps.Count < 300)
                    {
                        var sh = PropRoot(p + back * 1.4f * size + Random.insideUnitSphere * size, size * U.R(0.2f, 0.4f));
                        CosBuild.MeshObj(CosBuild.Gem(0.6f, 0.9f), sh, Vector3.zero, Vector3.zero, Vector3.one, U.Chance(0.6f) ? DB.Hex(0x9ff4ff) : Color.white, 0.02f, DB.Hex(0x206070));
                        AddProp(sh, U.R(0.8f, 1.2f), false, back * 3f * size + Random.insideUnitSphere * 2f * size);
                    }
                    fx.Puff(p + back * 1.4f * size, DB.Hex(0x9ff4ff), 0.4f * size, 1f, null, 1.2f);
                    for (int i = 0; i < 2; i++) fx.Puff(p + Random.insideUnitSphere * 1.5f * size, U.Chance(0.5f) ? Color.white : DB.Hex(0xc8f8ff), 0.14f * size, U.R(0.6f, 1.2f), Random.insideUnitSphere * size, 0.2f);
                    return true;
                case "trail_firework":
                    fx.Puff(p + back * 1.4f * size, DB.Hex(0xffe45c), 0.4f * size, 0.5f, null, 0.8f);
                    fx.Puff(p + back * 1.8f * size, Color.HSVToRGB(Random.value, 0.6f, 1f), 0.25f * size, 0.9f, Random.insideUnitSphere * 3f * size, 0.4f);
                    return true;
            }
            if (TrailPuff2(id, p, back, size)) return true;
            return TrailPuffX(id, p, back, size);
        }

        // 터지는 연출 소품 (튀어나왔다 사라지는 것, 튀는 파편)
        class CosProp { public Transform t; public Vector3 vel, spin, scale0; public float life, max, delay, ringR = 7f; public bool pop, gravity, ring, rise; }
        readonly List<CosProp> cosProps = new List<CosProp>();

        void AddProp(Transform t, float life, bool pop, Vector3 vel, bool gravity = true)
        {
            cosProps.Add(new CosProp { t = t, life = life, max = life, pop = pop, vel = vel, gravity = gravity, spin = Random.insideUnitSphere * 600f, scale0 = t.localScale });
            t.gameObject.name = "cos_prop";
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void UpdateCosProps(float dt)
        {
            for (int i = cosProps.Count - 1; i >= 0; i--)
            {
                var P = cosProps[i];
                if (P.delay > 0f)
                {
                    P.delay -= dt;
                    if (P.t != null) P.t.gameObject.SetActive(P.delay <= 0f);
                    continue;
                }
                P.life -= dt;
                if (P.t == null || P.life <= 0f) { if (P.t != null) Destroy(P.t.gameObject); cosProps.RemoveAt(i); continue; }
                float k = 1f - P.life / P.max;
                if (P.ring)
                {
                    // 바닥을 따라 퍼지는 충격파: 넓어지면서 납작해짐
                    float r = Mathf.Lerp(0.5f, P.ringR, Mathf.Sqrt(k));
                    P.t.localScale = new Vector3(P.scale0.x * r, P.scale0.y * Mathf.Lerp(1.5f, 0.05f, k), P.scale0.z * r);
                }
                else if (P.rise)
                {
                    // 빛기둥: 쭉 솟았다가 가늘어지며 사라짐
                    float w = k < 0.15f ? k / 0.15f : Mathf.Lerp(1f, 0f, (k - 0.15f) / 0.85f);
                    float hgt = Mathf.Min(1f, k / 0.12f);
                    P.t.localScale = new Vector3(P.scale0.x * w, P.scale0.y * hgt, P.scale0.z * w);
                }
                else if (P.pop)
                {
                    // 톡 튀어나와서 출렁이다가 작아짐
                    float s = k < 0.15f ? Mathf.SmoothStep(0f, 1.25f, k / 0.15f) : k < 0.3f ? Mathf.Lerp(1.25f, 1f, (k - 0.15f) / 0.15f) : k > 0.8f ? Mathf.Lerp(1f, 0f, (k - 0.8f) / 0.2f) : 1f + Mathf.Sin(k * 30f) * 0.04f;
                    P.t.localScale = P.scale0 * s;
                    P.t.position += P.vel * dt;
                    P.vel *= 1f - dt * 2f;
                }
                else
                {
                    if (P.gravity) P.vel += Vector3.down * 22f * dt;
                    P.t.position += P.vel * dt;
                    P.t.rotation *= Quaternion.Euler(P.spin * dt);
                    if (k > 0.75f) P.t.localScale = P.scale0 * Mathf.Lerp(1f, 0f, (k - 0.75f) / 0.25f);
                }
            }
        }

        Transform PropRoot(Vector3 at, float size)
        {
            var t = new GameObject("cos_prop").transform;
            t.SetParent(world != null ? world : transform, true);
            t.position = at; t.localScale = Vector3.one * size;
            return t;
        }

        // 떠오르는 글자 (잭팟 777)
        Transform PopText(string text, Vector3 at, Color c, float size)
        {
            var t = PropRoot(at, size);
            Font f = UiFonts.Title; // 게임 공통 둥근 글꼴
            if (f == null) try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null) try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            if (f == null) return t;
            for (int k = 0; k < 2; k++)
            {
                var g = new GameObject(k == 0 ? "txt" : "shadow");
                g.transform.SetParent(t, false);
                g.transform.localPosition = k == 0 ? Vector3.zero : new Vector3(0.06f, -0.06f, 0.05f);
                var tm = g.AddComponent<TextMesh>();
                tm.font = f; tm.text = text; tm.fontSize = 64; tm.characterSize = 0.12f; tm.fontStyle = FontStyle.Bold;
                tm.anchor = TextAnchor.MiddleCenter; tm.color = k == 0 ? c : new Color(0.25f, 0.1f, 0f);
                g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            }
            // 카메라를 바라봄
            if (cam != null) t.rotation = Quaternion.LookRotation(t.position - cam.transform.position);
            return t;
        }

        // 미사일이 떨어졌을 때 테마 연출. size: 미리보기는 작게
        void CosImpact(Miner from, Vector3 at, float size = 1f)
        {
            if (from == null) return;
            ImpactFX(from.look.trail, at, size);
            var it = Cos.Item(from.look.trail);
            if (it != null && it.Tier >= 4 && cam != null && (from == me || Vector3.Distance(cam.transform.position, at) < 70f))
                Banner(L.T("전설 미사일! ") + it.name, Cos.TierCols[4], 1.6f);
        }

        void ImpactFX(string id, Vector3 at, float size)
        {
            Vector3 up = Vector3.up;
            if (id != "trail_base" && Cos.Item(id) != null)
            {
                var cols = RibbonCols(id);
                // 충격파 고리 + 번쩍임 + 반짝 별
                var ring = PropRoot(at + up * 0.3f * size, size);
                CosBuild.MeshObj(CosBuild.Torus(1f, 0.12f), ring, Vector3.zero, Vector3.zero, Vector3.one, cols[cols.Length / 2], 0f, cols[cols.Length / 2] * 0.8f);
                AddProp(ring, 0.6f, false, Vector3.zero, false);
                cosProps[cosProps.Count - 1].ring = true;
                if (size >= 1f) LightFlash(at + up * 2f, cols[0], 5f, 28f, 0.45f);
                for (int i = 0; i < 8; i++)
                {
                    var sp = PropRoot(at + up * (1.5f * size) + Random.insideUnitSphere * 3f * size, size * U.R(0.25f, 0.45f));
                    CosBuild.MeshObj(CosBuild.Star(4, 1f, 0.25f, 0.1f), sp, Vector3.zero, Vector3.zero, Vector3.one, Color.white, 0f, U.Pick(cols) * 0.9f);
                    AddProp(sp, U.R(0.5f, 0.9f), true, up * 2f * size, false);
                }
                ImpactTier(id, at, size, cols);
            }
            ImpactX(id, at, size);
            switch (id)
            {
                case "trail_firework":
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 c = at + new Vector3(U.R(-5, 5), U.R(6, 11), U.R(-3, 3)) * size;
                        Color col = Color.HSVToRGB(Random.value, 0.65f, 1f);
                        for (int i = 0; i < 30; i++) fx.Puff(c, col, 0.5f * size, 1.3f, Random.onUnitSphere * 9f * size, 0.3f);
                        // 무지개 빛줄기 (제미나이 시트처럼 사방으로 뻗는 선)
                        var rays = PropRoot(c, size);
                        for (int i = 0; i < 16; i++)
                        {
                            Color rc = Color.HSVToRGB(i / 16f, 0.7f, 1f);
                            var ray = Toon.Prim(PrimitiveType.Capsule, rays, Quaternion.Euler(0, 0, i * 22.5f) * new Vector3(0, 2.2f, 0), new Vector3(0.22f, 1.1f, 0.22f), rc, 0f, rc * 0.8f);
                            ray.transform.localRotation = Quaternion.Euler(0, 0, i * 22.5f);
                        }
                        if (cam != null) rays.rotation = Quaternion.LookRotation(cam.transform.position - c);
                        AddProp(rays, 1.0f, true, Vector3.zero, false);
                        var fs = PropRoot(c, size * 1.2f);
                        CosBuild.MeshObj(CosBuild.Star(5, 1f, 0.45f, 0.2f), fs, Vector3.zero, Vector3.zero, Vector3.one, col, 0f, col);
                        AddProp(fs, 0.9f, true, Vector3.zero, false);
                    }
                    break;
                case "trail_plane":
                    for (int i = 0; i < 24; i++)
                    {
                        var p = PropRoot(at + up * 2f * size, size);
                        Toon.Prim(PrimitiveType.Cube, p, Vector3.zero, new Vector3(0.9f, 0.03f, 0.7f), U.Chance(0.5f) ? Color.white : U.Pick(Confetti), 0.01f);
                        var v = new Vector3(U.R(-1, 1), U.R(0.5f, 1.5f), U.R(-1, 1)) * 9f * size;
                        AddProp(p, U.R(1.5f, 2.5f), false, v);
                        cosProps[cosProps.Count - 1].spin *= 0.5f;
                    }
                    { var pl = PropRoot(at + up * 3.5f * size, size * 2.2f); CosBuild.Missile("trail_plane", pl); pl.rotation = Quaternion.Euler(-60, 30, 0); AddProp(pl, 1.6f, true, up * 3f * size, false); }
                    break;
                case "trail_balloon":
                    for (int i = 0; i < 40; i++)
                    {
                        float a = i / 40f * Mathf.PI * 2f;
                        Vector3 v = new Vector3(Mathf.Cos(a), U.R(0.8f, 2f), Mathf.Sin(a)) * 7f * size;
                        fx.Puff(at + up * 0.5f * size, U.Chance(0.6f) ? DB.Hex(0x5ab8ff) : DB.Hex(0xbfe8ff), U.R(0.25f, 0.6f) * size, U.R(0.6f, 1.2f), v, 0.5f);
                    }
                    { var ring = PropRoot(at + up * 0.2f * size, size); CosBuild.MeshObj(CosBuild.Torus(1.6f, 0.25f), ring, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0x9fd8ff), 0f); AddProp(ring, 1.0f, true, Vector3.zero, false); }
                    FxCrown(at, size, DB.Hex(0x7ac8ff), 10, 2.6f);
                    FxDisc(at, size, DB.Hex(0x5ab8ff), 3.2f, 2f);
                    for (int i = 0; i < 10; i++) { var sh = PropRoot(at + up * size, size); Toon.Prim(PrimitiveType.Sphere, sh, Vector3.zero, new Vector3(0.7f, 0.1f, 0.5f), DB.Hex(0x5ab8ff), 0.02f); AddProp(sh, U.R(1.2f, 1.8f), false, new Vector3(U.R(-1, 1), U.R(0.8f, 1.6f), U.R(-1, 1)) * 8f * size); } // 터진 풍선 조각
                    break;
                case "trail_duck":
                    for (int i = 0; i < 30; i++) fx.Puff(at + up * size, U.Chance(0.6f) ? DB.Hex(0x5ab8ff) : DB.Hex(0xe8fbff), U.R(0.3f, 0.7f) * size, U.R(0.7f, 1.3f), new Vector3(U.R(-6, 6), U.R(4, 12), U.R(-6, 6)) * size, 0.5f);
                    for (int i = 0; i < 16; i++)
                    {
                        var b = PropRoot(at + up * 2f * size + Random.insideUnitSphere * 2f * size, size * U.R(0.4f, 0.9f));
                        Toon.Prim(PrimitiveType.Sphere, b, Vector3.zero, Vector3.one, DB.Hex(0xe8fbff), 0.02f, DB.Hex(0x406070));
                        AddProp(b, U.R(1.5f, 2.6f), true, new Vector3(U.R(-1, 1), U.R(2, 4), U.R(-1, 1)) * size, false);
                    }
                    { var d = PropRoot(at + up * 2.5f * size, size * 2.2f); CosBuild.Missile("trail_duck", d); d.rotation = Quaternion.Euler(90, cam != null ? cam.transform.eulerAngles.y + 180f : 0f, 0); AddProp(d, 2.0f, true, up * 2f * size, false); }
                    FxCrown(at, size, DB.Hex(0x9fe8ff), 8, 2f);
                    Snd.Tone(900f, 0.12f, 1, 0.5f, -500f);
                    break;
                case "trail_gift":
                    for (int i = 0; i < 70; i++) fx.Puff(at + up * 2f * size, U.Pick(Confetti), U.R(0.15f, 0.35f) * size, U.R(1.2f, 2.2f), new Vector3(U.R(-1, 1), U.R(0.8f, 2f), U.R(-1, 1)) * 9f * size, 0.1f);
                    for (int i = 0; i < 14; i++)
                    {
                        var c = PropRoot(at + up * 2f * size, size);
                        Toon.Prim(PrimitiveType.Cube, c, Vector3.zero, new Vector3(0.35f, 0.02f, 0.2f), U.Pick(Confetti), 0f);
                        AddProp(c, U.R(2f, 3f), false, new Vector3(U.R(-1, 1), U.R(1, 2), U.R(-1, 1)) * 8f * size);
                    }
                    { var g = PropRoot(at + up * 1.5f * size, size * 1.3f); CosBuild.Missile("trail_gift", g); AddProp(g, 1.4f, true, up * 4f * size, false); }
                    break;
                case "trail_comet":
                    for (int i = 0; i < 30; i++)
                    {
                        float a = i / 30f * Mathf.PI * 2f;
                        fx.Puff(at + up * 1.5f * size, i % 2 == 0 ? DB.Hex(0xfff38a) : Color.white, 0.4f * size, 1f, new Vector3(Mathf.Cos(a), U.R(0.2f, 1f), Mathf.Sin(a)) * 12f * size, 0.3f);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        var st = PropRoot(at + up * 2f * size, size * U.R(0.6f, 1f));
                        CosBuild.MeshObj(CosBuild.Star(5, 1f, 0.45f, 0.3f), st, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xfff38a), 0.03f, DB.Hex(0x806010));
                        AddProp(st, U.R(1.6f, 2.4f), false, new Vector3(U.R(-1, 1), U.R(1.2f, 2f), U.R(-1, 1)) * 8f * size);
                    }
                    FxPop("trail_comet", at + up * 3.5f * size, size * 1.6f, 1.4f, up * 2f * size);
                    FxDisc(at, size, DB.Hex(0xfff38a), 3f, 1.8f);
                    break;
                case "trail_jackpot":
                    for (int i = 0; i < 26; i++)
                    {
                        var c = PropRoot(at + up * 1.5f * size, size * 0.55f);
                        Toon.Prim(PrimitiveType.Cylinder, c, Vector3.zero, new Vector3(0.8f, 0.05f, 0.8f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x604010));
                        AddProp(c, U.R(1.8f, 2.6f), false, new Vector3(U.R(-0.6f, 0.6f), U.R(1.5f, 2.6f), U.R(-0.6f, 0.6f)) * 8f * size);
                    }
                    { var tx = PopText("777", at + up * 6f * size, DB.Hex(0xffd23c), size * 2.2f); AddProp(tx, 2.2f, true, up * 1.5f * size, false); }
                    { // 바닥에 쌓이는 동전 더미
                        var pile = PropRoot(at, size);
                        for (int i = 0; i < 22; i++)
                        {
                            float ag = i * 2.4f, r = Mathf.Sqrt(i / 22f) * 1.8f;
                            Toon.Prim(PrimitiveType.Cylinder, pile, new Vector3(Mathf.Cos(ag) * r, 0.06f + (1.8f - r) * 0.25f, Mathf.Sin(ag) * r), new Vector3(0.6f, 0.04f, 0.6f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x604010)).transform.localRotation = Quaternion.Euler(U.R(-20, 20), 0, U.R(-20, 20));
                        }
                        AddProp(pile, 3f, true, Vector3.zero, false);
                    }
                    for (int i = 0; i < 20; i++) fx.Puff(at + up * 6f * size + Random.insideUnitSphere * 3f * size, Color.white, 0.2f * size, 0.8f, null, 0.5f);
                    if (size >= 1f) Snd.Jackpot();
                    break;
                case "trail_gem":
                    for (int i = 0; i < 18; i++)
                    {
                        var s = PropRoot(at + up * 1.2f * size, size * U.R(0.5f, 0.9f));
                        CosBuild.MeshObj(CosBuild.Gem(0.6f, 0.9f), s, Vector3.zero, Vector3.zero, Vector3.one, U.Chance(0.7f) ? DB.Hex(0x9ff4ff) : DB.Hex(0xffffff), 0.03f, DB.Hex(0x206070));
                        AddProp(s, U.R(1.6f, 2.6f), false, new Vector3(U.R(-1, 1), U.R(1f, 2f), U.R(-1, 1)) * 9f * size);
                    }
                    for (int i = 0; i < 25; i++) fx.Puff(at + up * size, U.Chance(0.5f) ? Color.white : DB.Hex(0xc8f8ff), 0.25f * size, 0.9f, Random.onUnitSphere * 8f * size, 0.3f);
                    FxPop("trail_gem", at + up * 3.5f * size, size * 1.5f, 1.4f, up * 2f * size);
                    break;
            }
        }

        // ---------- 온라인 ----------
        void CosNetApply(Miner p, string s)
        {
            var L = CosLook.FromNet(s);
            if (L == null) return;
            bool first = !p.netLookSeen;
            p.netLookSeen = true;
            p.look = L;
            if (L.VisKey() != p.lookKey) DressPlayer(p);
            if (L.emoteSeq != p.emoteSeqSeen)
            {
                if (!first && !p.dead) { p.emoteT = 0f; p.emoteId = L.emote; }
                p.emoteSeqSeen = L.emoteSeq;
            }
        }

        // ---------- 판 끝 정산 ----------
        void CosFinishMe(int rank)
        {
            if (cosReward != null || me == null) return;
            cosReward = Cos.Finish(me.race.id, rank, me.cosJack, me.cosHits, gameT / 60f, rank == 1, me.cosKills, me.baseHP, Cfg.BaseHP);
            Toast(L.T("별조각 +") + cosReward.total + L.T(" (홈 화면 꾸미기에서 써요)"), 2);
            foreach (var u in cosReward.unlocked) Toast(L.T("새로 열림: ") + u, 2);
        }

        void CosOnEliminated(Miner p)
        {
            if (p.killer != null && p.killer != p) p.killer.cosKills++;
            if (p == me) CosFinishMe(Alive().Count + 1);
        }

        void CosOnGameOver()
        {
            if (winner == me) CosFinishMe(1);
            else if (me != null && !me.dead) CosFinishMe(2);
            if (me != null && winner != null && me.betOn == winner.name)
            {
                var got = Cos.BetWon();
                foreach (var u in got) { Toast(L.T("새로 열림: ") + u, 2); if (cosReward != null) cosReward.unlocked.Add(u); }
            }
            if (winner != null && !winner.dead) { winner.emoteT = 0f; winner.emoteId = winner.look.emote; }
        }

        // ---------- 꾸미기 방: 미리보기 무대 ----------
        Transform cosStage, cosFlag, cosDrill, cosMissile, cosRing, cosRide;
        string cosRideKey;
        Camera cosCam;
        RenderTexture cosRT;
        CharVisual cosVis;
        string cosVisRace, cosVisKey, cosFlagKey, cosDrillKey, cosMissileKey, cosBaseKey;
        Transform cosBase; System.Action<float> cosBaseAnim;
        float cosMissT; bool cosMissFired;
        float cosYaw, cosEmoteT;
        static readonly Vector3 StagePos = new Vector3(5000f, 0f, 5000f);

        string CosRace { get { return DB.Races[(cosRaceIdx % DB.Races.Length + DB.Races.Length) % DB.Races.Length].id; } }
        string CurSlot { get { return Cos.Slots[cosTab]; } }

        // 지금 미리보기로 보여줄 겉모습: 장착한 것 + 고른 아이템
        CosLook PreviewLook()
        {
            var L = Cos.LookFor(CosRace);
            var it = cosSelId == null ? null : Cos.Item(cosSelId);
            if (it != null)
            {
                switch (it.slot)
                {
                    case "hat": L.hat = it.id; break;
                    case "face": L.face = it.id; break;
                    case "drill": L.drill = it.id; break;
                    case "flag": L.flag = it.id; break;
                    case "base": L.baseId = it.id; break;
                    case "trail": L.trail = it.id; break;
                    case "emote": L.emote = it.id; break;
                    case "title": L.title = it.id; break;
                    case "ride": L.ride = it.id; break;
                    case "skin": if (it.id == "aura") L.aura = true; else L.skin = it.id; break;
                }
            }
            return L;
        }

        void BuildCosStage()
        {
            cosStage = new GameObject("CosStage").transform;
            cosStage.position = StagePos;
            BuildPedestal(cosStage);
            cosRing = Toon.Prim(PrimitiveType.Cylinder, cosStage, new Vector3(0, 0.005f, 0), new Vector3(2.3f, 0.02f, 2.3f), Color.white, 0f).transform;
            var cg = new GameObject("CosCam");
            cg.transform.SetParent(cosStage, false);
            cosCam = cg.AddComponent<Camera>();
            cosCam.clearFlags = CameraClearFlags.SolidColor;
            cosCam.backgroundColor = new Color(0f, 0f, 0f, 0f); // 투명: 화면의 별빛 패널이 비쳐 보이게
            cosCam.fieldOfView = 32f;
            cosCam.nearClipPlane = 0.1f; cosCam.farClipPlane = 40f;
            cosCam.depth = -5;
            cosRT = new RenderTexture(900, 1100, 24, RenderTextureFormat.ARGB32);
            cosRT.antiAliasing = 4;
            cosCam.targetTexture = cosRT;
            cosVisRace = null; cosVisKey = null; cosFlagKey = null; cosDrillKey = null; cosBaseKey = null;
        }

        void DestroyCosStage()
        {
            if (cosStage != null) Destroy(cosStage.gameObject);
            if (cosRT != null) { cosRT.Release(); Destroy(cosRT); }
            cosStage = null; cosRT = null; cosCam = null; cosVis = null; cosFlag = null; cosDrill = null; cosRide = null; cosRideKey = null; cosMissile = null; cosMissileKey = null; cosBase = null; cosBaseAnim = null; cosBaseKey = null;
        }

        void UpdateCosStage(float dt)
        {
            if (cosStage == null) BuildCosStage();
            var L = PreviewLook();
            string slot = CurSlot;
            bool flagTab = slot == "flag", baseTab = slot == "base";
            // 캐릭터
            if (cosVisRace != CosRace)
            {
                if (cosVis != null) Destroy(cosVis.root.gameObject);
                cosVis = new CharVisual(DB.Race(CosRace), cosStage);
                cosVisRace = CosRace; cosVisKey = null;
            }
            string vk = L.VisKey();
            if (vk != cosVisKey) { CosBuild.Dress(cosVis, L); cosVisKey = vk; }
            bool rideTab = slot == "ride";
            cosVis.root.localPosition = new Vector3(flagTab ? 0.9f : 0f, rideTab ? CosRef2.RideLift(L.ride) * 0.8f : 0f, 0f);
            // 탈것: 캐릭터가 호버 위에 올라탐 (받침대에 맞게 0.8배)
            string rk = L.ride + CosRace;
            if (rideTab && rk != cosRideKey)
            {
                if (cosRide != null) Destroy(cosRide.gameObject);
                cosRideKey = rk;
                cosRide = new GameObject("ride").transform;
                cosRide.SetParent(cosStage, false);
                cosRide.localScale = Vector3.one * 0.8f;
                RideShape(L.ride, DB.Race(CosRace).col, cosRide);
            }
            if (cosRide != null) cosRide.gameObject.SetActive(rideTab);
            cosVis.root.gameObject.SetActive(!baseTab);
            if (!Input.GetMouseButton(0)) cosYaw = Mathf.LerpAngle(cosYaw, slot == "drill" ? -35f : Mathf.Sin(T * 0.5f) * 25f, dt * 2f);
            cosVis.root.localRotation = Quaternion.Euler(0, cosYaw, 0);
            if (rideTab && cosRide != null) { cosRide.localRotation = cosVis.root.localRotation; cosRide.localPosition = new Vector3(0, Mathf.Sin(T * 2.2f) * 0.04f, 0); cosVis.root.localPosition += cosRide.localPosition; }
            cosVis.Animate(T, 0f, false);
            if (slot == "emote") { cosEmoteT += dt; CosBuild.Emote(cosVis, L.emote, cosEmoteT); }
            else cosEmoteT = 0f;
            CosBuild.Bob(cosVis, T);
            Vector3 wc = cosVis.root.position;
            if (L.aura && U.Chance(dt * 6f)) fx.Puff(wc + Vector3.up * 0.9f + Random.insideUnitSphere * 1.1f, Color.Lerp(DB.Race(CosRace).col, Color.white, 0.4f), 0.1f, 0.9f, Vector3.up * 0.5f, 0.4f);
            if (slot == "emote") EmoteFx(L.emote, wc, cosEmoteT, dt, 1f);
            // 바닥 띠 = 종족 색 (기지 색 = 종족 색)
            Color bc = DB.Race(CosRace).col;
            cosRing.GetComponent<Renderer>().sharedMaterial = Toon.Mat(bc, 0.01f, null);
            cosRing.localPosition = new Vector3(cosVis.root.localPosition.x, -0.04f, 0);
            // 기지 디자인: 받침대 위에 작게 세워서 천천히 돌림 (드래그로 돌려 보기)
            string bk = L.baseId + CosRace;
            if (baseTab && bk != cosBaseKey)
            {
                if (cosBase != null) Destroy(cosBase.gameObject);
                cosBaseKey = bk;
                cosBase = new GameObject("base").transform;
                cosBase.SetParent(cosStage, false);
                cosBase.localScale = Vector3.one * 0.6f;
                BaseBuild.Make(L.baseId, cosBase, bc, out cosBaseAnim);
            }
            if (cosBase != null)
            {
                cosBase.gameObject.SetActive(baseTab);
                if (baseTab)
                {
                    cosBase.localRotation = Quaternion.Euler(0, cosYaw - 20f, 0);
                    if (cosBaseAnim != null) cosBaseAnim(T);
                }
            }
            // 깃발
            string fk = L.flag + CosRace;
            if (flagTab && fk != cosFlagKey)
            {
                if (cosFlag != null) Destroy(cosFlag.gameObject);
                cosFlagKey = fk;
                cosFlag = new GameObject("flag").transform;
                cosFlag.SetParent(cosStage, false);
                cosFlag.localPosition = new Vector3(-0.9f, 0f, 0f);
                Toon.Prim(PrimitiveType.Cylinder, cosFlag, new Vector3(0, 1.4f, 0), new Vector3(0.08f, 1.4f, 0.08f), DB.Hex(0x9aa0b5), 0.02f);
                Toon.Prim(PrimitiveType.Sphere, cosFlag, new Vector3(0, 2.85f, 0), Vector3.one * 0.16f, DB.Hex(0x6b6f7d), 0.02f);
                var pivot = new GameObject("pivot").transform;
                pivot.SetParent(cosFlag, false);
                pivot.localPosition = new Vector3(0, 2.35f, 0);
                var cloth = Toon.Prim(PrimitiveType.Cube, pivot, new Vector3(-0.65f, 0, 0), new Vector3(1.3f, 0.85f, 0.05f), bc, 0.02f);
                var fl = Cos.Item(L.flag) ?? Cos.Item("flag_base");
                Toon.Prim(PrimitiveType.Cube, pivot, new Vector3(-0.65f, 0.05f, 0), new Vector3(1.3f, 0.2f, 0.06f), L.flag == "flag_base" ? Color.white : fl.c2, 0f);
                for (int s = -1; s <= 1; s += 2)
                    CosBuild.Emblem(L.flag, pivot, cloth.transform.position + cosFlag.forward * (0.04f * s), cosFlag.rotation * Quaternion.Euler(0, s > 0 ? 0 : 180, 0), 0.5f);
            }
            if (cosFlag != null)
            {
                cosFlag.gameObject.SetActive(flagTab);
                if (flagTab && cosFlag.childCount > 2) cosFlag.GetChild(2).localRotation = Quaternion.Euler(0, Mathf.Sin(T * 2.5f) * 14f, 0);
            }
            // 드릴
            if (slot == "drill" && L.drill != cosDrillKey)
            {
                if (cosDrill != null) Destroy(cosDrill.gameObject);
                cosDrillKey = L.drill;
                cosDrill = new GameObject("drill").transform;
                cosDrill.SetParent(cosStage, false);
                var inner = new GameObject("in").transform;
                inner.SetParent(cosDrill, false);
                inner.localScale = Vector3.one * 1.6f;
                CosBuild.Drill(L.drill, inner);
            }
            if (cosDrill != null)
            {
                cosDrill.gameObject.SetActive(slot == "drill");
                cosDrill.localPosition = new Vector3(1.05f, 1.05f + Mathf.Sin(T * 2f) * 0.08f, 0.4f);
                cosDrill.localRotation = Quaternion.Euler(0, T * 60f, -20f);
                var bit = cosDrill.Find("in/bit");
                if (bit != null) bit.localRotation = Quaternion.Euler(0, T * 900f, 0);
            }
            // 미사일 테마: 작은 미사일이 날아와서 옆에 떨어지고 터짐 (2.6초마다)
            if (slot == "trail")
            {
                if (cosMissile == null || cosMissileKey != L.trail)
                {
                    if (cosMissile != null) Destroy(cosMissile.gameObject);
                    cosMissileKey = L.trail;
                    cosMissile = new GameObject("missile").transform;
                    cosMissile.SetParent(cosStage, false);
                    cosMissile.localScale = Vector3.one * 0.32f;
                    if (!CosBuild.Missile(L.trail, cosMissile))
                    {
                        Toon.Prim(PrimitiveType.Cylinder, cosMissile, Vector3.zero, new Vector3(1, 1.5f, 1), DB.Hex(0xf4f0ff), 0.04f);
                        Toon.Prim(PrimitiveType.Sphere, cosMissile, new Vector3(0, 1.6f, 0), new Vector3(1, 1.4f, 1), DB.Hex(0xe8505b), 0.04f);
                    }
                    cosMissT = 0f;
                    AddRibbon(cosMissile, L.trail, 0.32f);
                }
                cosMissT += dt;
                float k = Mathf.Repeat(cosMissT, 2.6f) / 1.6f;
                Vector3 A = new Vector3(2.6f, 0.3f, -1.5f), B = new Vector3(-1.6f, 0f, 0.6f), Cc = (A + B) / 2f + Vector3.up * 3.2f;
                if (k <= 1f)
                {
                    if (cosMissFired) ClearRibbons(cosMissile);
                    cosMissile.gameObject.SetActive(true);
                    Vector3 lp = Bez(A, Cc, B, k), lp2 = Bez(A, Cc, B, Mathf.Min(1f, k + 0.02f));
                    Vector3 dir = (lp2 - lp).sqrMagnitude > 0.00001f ? (lp2 - lp).normalized : Vector3.down;
                    cosMissile.localPosition = lp;
                    cosMissile.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                    var fake = new Miner { look = L };
                    Vector3 wp = cosMissile.position;
                    if (U.Chance(dt * 45f))
                    {
                        if (!CosTrail(fake, wp, dir, null)) fx.Puff(wp - dir * 0.3f, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xdcd4e8) }), 0.22f, 0.8f, null, 2f);
                    }
                    if (L.trail == "trail_plane") cosMissile.rotation *= Quaternion.Euler(0, T * 400f, 0);
                    else if (L.trail == "trail_gift" || L.trail == "trail_gem") cosMissile.rotation *= Quaternion.Euler(T * 200f, T * 150f, 0);
                    else if (L.trail == "trail_jackpot" || L.trail == "trail_comet") cosMissile.rotation *= Quaternion.Euler(0, T * 280f, 0);
                    else if (!CosSpin2(L.trail, cosMissile, T)) CosSpinX(L.trail, cosMissile, T);
                    cosMissFired = false;
                }
                else
                {
                    cosMissile.gameObject.SetActive(false);
                    if (!cosMissFired)
                    {
                        cosMissFired = true;
                        Vector3 at = cosStage.TransformPoint(B);
                        for (int i = 0; i < 10; i++) fx.Puff(at + Vector3.up * 0.2f, DB.Hex(0xfff2c0), 0.35f, 0.4f, Random.insideUnitSphere * 2f, 2f);
                        ImpactFX(L.trail, at, 0.3f);
                        if (L.trail == "trail_base") for (int i = 0; i < 12; i++) fx.Puff(at, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xff6a1a), DB.Hex(0x5a3a4a) }), 0.3f, 0.6f, Random.insideUnitSphere * 2.5f + Vector3.up, 2f);
                    }
                }
            }
            if (cosMissile != null) cosMissile.gameObject.SetActive(slot == "trail");
            // 카메라
            float dist = baseTab ? 9.6f : flagTab ? 8.4f : slot == "trail" ? 10f : 7.2f;
            Vector3 look = StagePos + new Vector3(0, baseTab ? 1.7f : flagTab ? 1.2f : 0.85f, 0);
            cosCam.transform.position = look + new Vector3(0, 0.9f + dist * 0.1f, dist);
            cosCam.transform.LookAt(look);
            UpdateThumbs();
        }

        // ---------- 꾸미기 방: 화면 ----------
        void OpenCos()
        {
            cosOpen = true; homeHelp = false;
            cosSelId = null;
            cosRaceIdx = 0;
        }

        string StatusText(CosItem it, string race, bool own, bool eq)
        {
            if (it.id == "aura") return own ? (eq ? "<color=" + Hx(CGood) + L.T(">켜짐</color>") : "<color=" + Hx(CDim) + L.T(">꺼짐</color>")) : "<color=" + Hx(CBad) + L.T(">종족 Lv 2</color>");
            if (eq) return "<color=" + Hx(CGood) + L.T(">장착 중</color>");
            if (own) return "<color=" + Hx(CDim) + L.T(">가지고 있음</color>");
            if (it.unlock == "") return "<color=" + (Cos.Shards >= it.price ? "#fff38a" : Hx(CBad)) + ">★ " + it.price + "</color>";
            if (it.unlock.StartsWith("lv:")) return "<color=" + Hx(CBad) + L.T(">종족 Lv ") + it.unlock.Substring(3) + "</color>";
            var a = Cos.AchOf(it);
            if (a != null) return "<color=" + Hx(CBad) + L.T(">잠김</color> <color=") + Hx(CDim) + ">· " + a.name + " " + Cos.Progress(a) + "/" + a.target + "</color>";
            return "<color=" + Hx(CBad) + L.T(">잠김 · ") + it.desc + "</color>";
        }

        static bool IsEquipped(CosItem it, string race)
        {
            var L = Cos.Look;
            switch (it.slot)
            {
                case "hat": return L.hat == it.id;
                case "face": return L.face == it.id;
                case "drill": return L.drill == it.id;
                case "flag": return L.flag == it.id;
                case "base": return L.baseId == it.id;
                case "trail": return L.trail == it.id;
                case "emote": return L.emote == it.id;
                case "title": return L.title == it.id;
                case "ride": return L.ride == it.id;
                case "skin": return it.id == "aura" ? Cos.Aura(race) : Cos.Skin(race) == it.id;
            }
            return false;
        }

        static void Equip(CosItem it, string race)
        {
            var L = Cos.Look;
            switch (it.slot)
            {
                case "hat": L.hat = it.id; break;
                case "face": L.face = it.id; break;
                case "drill": L.drill = it.id; break;
                case "flag": L.flag = it.id; break;
                case "base": L.baseId = it.id; break;
                case "trail": L.trail = it.id; break;
                case "emote": L.emote = it.id; break;
                case "title": L.title = it.id; break;
                case "ride": L.ride = it.id; break;
                case "skin": Cos.SetSkin(race, it.id); return;
            }
            Cos.Save();
        }
    }
}
