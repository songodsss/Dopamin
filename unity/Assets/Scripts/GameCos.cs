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
                else p.look = new CosLook(); // 다른 사람: 프로필이 오면 바뀜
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
                trail = Pick("trail", "trail_base"), emote = Pick("emote", "emote_hop"), title = Pick("title", "title_none"), basecol = "col_race",
            };
        }

        void DressPlayer(Miner p)
        {
            CosBuild.Dress(p.vis, p.look);
            DressBase(p);
            p.lookKey = p.look.VisKey();
        }

        static Color BaseColor(CosLook L, RaceDef race)
        {
            var it = Cos.Item(L.basecol);
            return it == null || L.basecol == "col_race" ? race.col : it.c1;
        }

        // 기지: 띠/지붕/문틀/깃발 색 + 깃발 문장
        void DressBase(Miner p)
        {
            if (p.site == null || p.site.tr == null) return;
            Color col = BaseColor(p.look, p.race);
            var fl = Cos.Item(p.look.flag) ?? Cos.Item("flag_base");
            Renderer cloth = null;
            var olds = new List<GameObject>();
            foreach (var t in p.site.tr.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "cos_emblem") { olds.Add(t.gameObject); continue; }
                var r = t.GetComponent<Renderer>();
                if (r == null) continue;
                if (t.name.StartsWith("pc_")) r.sharedMaterial = Toon.Mat(col, 0f, null);
                if (t.name == "pc_flag") cloth = r;
                if (t.name == "flag_stripe") r.sharedMaterial = Toon.Mat(fl.id == "flag_base" ? Color.white : fl.c2, 0f, null);
            }
            foreach (var o in olds) Destroy(o);
            if (cloth != null && p.look.flag != "flag_base")
            {
                Vector3 c = cloth.bounds.center, fw = p.site.tr.forward;
                for (int s = -1; s <= 1; s += 2)
                    CosBuild.Emblem(p.look.flag, cloth.transform.parent, c + fw * (0.2f * s), p.site.tr.rotation * Quaternion.Euler(0, s > 0 ? 0 : 180, 0), 0.55f);
            }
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
                default: return new[] { DB.Hex(0xfff2c0), DB.Hex(0xffb050), DB.Hex(0xc8c0d8) };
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
                default: return 1.3f;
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
                else CosSpinX(id, t, T);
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
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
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
                Banner("전설 미사일! " + it.name, Cos.TierCols[4], 1.6f);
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
            Toast("별조각 +" + cosReward.total + " (홈 화면 꾸미기에서 써요)", 2);
            foreach (var u in cosReward.unlocked) Toast("새로 열림: " + u, 2);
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
                foreach (var u in got) { Toast("새로 열림: " + u, 2); if (cosReward != null) cosReward.unlocked.Add(u); }
            }
            if (winner != null && !winner.dead) { winner.emoteT = 0f; winner.emoteId = winner.look.emote; }
        }

        void DrawCosReward()
        {
            if (cosReward == null) return;
            var R = cosReward;
            GUILayout.Space(8);
            GUILayout.Label("<color=" + Hx(DB.Hex(0xfff38a)) + "><b>★ 별조각 +" + R.total + "</b></color>   <color=" + Hx(CDim) + ">순위 " + R.rankPts + " · 잭팟 " + R.jackPts + " · 미사일 명중 " + R.hitPts + " · 버틴 시간 " + R.timePts + "</color>", sLabel);
            string lv = DB.Race(R.race).name + " 레벨 " + R.lvAfter + (R.lvAfter > R.lvBefore ? " <color=" + Hx(CGood) + ">레벨 업!</color>" : "") + "  (경험치 +" + R.xpGain + ")";
            GUILayout.Label(lv, sSmall);
            foreach (var u in R.unlocked) GUILayout.Label("<color=" + Hx(CGood) + ">새로 열림: " + u + "</color>", sSmall);
            GUILayout.Label("<color=" + Hx(CDim) + ">가진 별조각 " + Cos.Shards + " · 홈 화면 → 꾸미기에서 써요</color>", sSmall);
        }

        // ---------- 꾸미기 방: 미리보기 무대 ----------
        Transform cosStage, cosFlag, cosDrill, cosMissile, cosRing;
        Camera cosCam;
        RenderTexture cosRT;
        CharVisual cosVis;
        string cosVisRace, cosVisKey, cosFlagKey, cosDrillKey, cosMissileKey;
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
                    case "basecol": L.basecol = it.id; break;
                    case "trail": L.trail = it.id; break;
                    case "emote": L.emote = it.id; break;
                    case "title": L.title = it.id; break;
                    case "skin": if (it.id == "aura") L.aura = true; else L.skin = it.id; break;
                }
            }
            return L;
        }

        void BuildCosStage()
        {
            cosStage = new GameObject("CosStage").transform;
            cosStage.position = StagePos;
            Toon.Prim(PrimitiveType.Cylinder, cosStage, new Vector3(0, -0.15f, 0), new Vector3(7f, 0.15f, 7f), DB.Hex(0x6a3a5a), 0.02f);
            cosRing = Toon.Prim(PrimitiveType.Cylinder, cosStage, new Vector3(0, -0.04f, 0), new Vector3(2.2f, 0.06f, 2.2f), Color.white, 0.02f).transform;
            var cg = new GameObject("CosCam");
            cg.transform.SetParent(cosStage, false);
            cosCam = cg.AddComponent<Camera>();
            cosCam.clearFlags = CameraClearFlags.SolidColor;
            cosCam.backgroundColor = DB.Hex(0x2a2050);
            cosCam.fieldOfView = 32f;
            cosCam.nearClipPlane = 0.1f; cosCam.farClipPlane = 40f;
            cosCam.depth = -5;
            cosRT = new RenderTexture(900, 900, 24);
            cosRT.antiAliasing = 4;
            cosCam.targetTexture = cosRT;
            cosVisRace = null; cosVisKey = null; cosFlagKey = null; cosDrillKey = null;
        }

        void DestroyCosStage()
        {
            if (cosStage != null) Destroy(cosStage.gameObject);
            if (cosRT != null) { cosRT.Release(); Destroy(cosRT); }
            cosStage = null; cosRT = null; cosCam = null; cosVis = null; cosFlag = null; cosDrill = null; cosMissile = null; cosMissileKey = null;
        }

        void UpdateCosStage(float dt)
        {
            if (cosStage == null) BuildCosStage();
            var L = PreviewLook();
            string slot = CurSlot;
            bool flagTab = slot == "flag" || slot == "basecol";
            // 캐릭터
            if (cosVisRace != CosRace)
            {
                if (cosVis != null) Destroy(cosVis.root.gameObject);
                cosVis = new CharVisual(DB.Race(CosRace), cosStage);
                cosVisRace = CosRace; cosVisKey = null;
            }
            string vk = L.VisKey();
            if (vk != cosVisKey) { CosBuild.Dress(cosVis, L); cosVisKey = vk; }
            cosVis.root.localPosition = new Vector3(flagTab ? 0.9f : 0f, 0f, 0f);
            if (!Input.GetMouseButton(0)) cosYaw = Mathf.LerpAngle(cosYaw, slot == "drill" ? -35f : Mathf.Sin(T * 0.5f) * 25f, dt * 2f);
            cosVis.root.localRotation = Quaternion.Euler(0, cosYaw, 0);
            cosVis.Animate(T, 0f, false);
            if (slot == "emote") { cosEmoteT += dt; CosBuild.Emote(cosVis, L.emote, cosEmoteT); }
            else cosEmoteT = 0f;
            CosBuild.Bob(cosVis, T);
            Vector3 wc = cosVis.root.position;
            if (L.aura && U.Chance(dt * 6f)) fx.Puff(wc + Vector3.up * 0.9f + Random.insideUnitSphere * 1.1f, Color.Lerp(DB.Race(CosRace).col, Color.white, 0.4f), 0.1f, 0.9f, Vector3.up * 0.5f, 0.4f);
            if (slot == "emote") EmoteFx(L.emote, wc, cosEmoteT, dt, 1f);
            // 바닥 띠 = 기지 색
            Color bc = BaseColor(L, DB.Race(CosRace));
            cosRing.GetComponent<Renderer>().sharedMaterial = Toon.Mat(bc, 0.01f, null);
            cosRing.localPosition = new Vector3(cosVis.root.localPosition.x, -0.04f, 0);
            // 깃발
            string fk = L.flag + L.basecol + CosRace;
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
                    else CosSpinX(L.trail, cosMissile, T);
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
            float dist = flagTab ? 7.6f : slot == "trail" ? 9f : 6f;
            Vector3 look = StagePos + new Vector3(0, flagTab ? 1.3f : 0.95f, 0);
            cosCam.transform.position = look + new Vector3(0, 0.55f + dist * 0.08f, dist);
            cosCam.transform.LookAt(look);
        }

        // ---------- 꾸미기 방: 화면 ----------
        void OpenCos()
        {
            cosOpen = true; homeHelp = false;
            cosSelId = null;
            cosRaceIdx = 0;
        }

        void DrawCosRoom()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.06f, 0.05f, 0.13f, 0.88f));
            // 위쪽
            GUI.Label(new Rect(30, 18, 400, 44), "꾸미기", sTitle);
            GUI.Label(new Rect(140, 30, 600, 24), "<color=" + Hx(CDim) + ">여기서 미리 골라두면 판에서 어떤 종족이 걸려도 자동으로 적용돼요. 능력에는 영향 없어요.</color>", sSmall);
            var shardSt = new GUIStyle(sBig) { alignment = TextAnchor.MiddleRight };
            GUI.Label(new Rect(VW - 470, 20, 300, 40), "<color=#fff38a>★ " + Cos.Shards + "</color> <size=15>별조각</size>", shardSt);
            int achDone = 0; foreach (var ac in Cos.Achs) if (Cos.Done(ac)) achDone++;
            GUI.Label(new Rect(VW - 770, 20, 280, 40), "<size=15><color=" + Hx(CDim) + ">업적</color> <b>" + achDone + "/" + Cos.Achs.Length + "</b>  <color=" + Hx(Cos.TierCols[1]) + ">동</color> <color=" + Hx(Cos.TierCols[2]) + ">은</color> <color=" + Hx(Cos.TierCols[3]) + ">금</color> <color=" + Hx(Cos.TierCols[4]) + ">전설</color></size>", shardSt);
            if (GUI.Button(new Rect(VW - 150, 20, 120, 40), "홈으로", sBtn) || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape))
            {
                Sfx.Tick(); cosOpen = false; return;
            }

            // 왼쪽: 미리보기
            float L = Mathf.Min(VH - 210f, VW * 0.42f);
            Rect pv = new Rect(30, 80, L, L);
            Fill(new Rect(pv.x - 3, pv.y - 3, pv.width + 6, pv.height + 6), CEdge, 16f);
            if (cosRT != null) GUI.DrawTexture(pv, cosRT, ScaleMode.ScaleAndCrop, false, 0f, Color.white, 0f, 14f);
            var e = Event.current;
            if (e.type == EventType.MouseDrag && pv.Contains(e.mousePosition)) { cosYaw += e.delta.x * 0.6f; e.Use(); }
            var look = PreviewLook();
            var title = Cos.Item(look.title);
            string nameTag = (title != null && look.title != "title_none" ? "「" + title.name + "」 " : "") + "나";
            GUI.Label(new Rect(pv.x, pv.y + 10, pv.width, 26), nameTag, new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
            GUI.Label(new Rect(pv.x, pv.yMax - 26, pv.width, 22), "<color=" + Hx(CDim) + ">드래그해서 돌려보기</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            string race = CosRace;
            float ry = pv.yMax + 14;
            if (GUI.Button(new Rect(pv.x, ry, 54, 44), "◀", sBtn)) { Sfx.Tick(); cosRaceIdx--; if (CurSlot == "skin") cosSelId = null; }
            if (GUI.Button(new Rect(pv.xMax - 54, ry, 54, 44), "▶", sBtn)) { Sfx.Tick(); cosRaceIdx++; if (CurSlot == "skin") cosSelId = null; }
            int lv = Cos.Level(race), xp = Cos.Xp(race);
            GUI.Label(new Rect(pv.x + 60, ry, pv.width - 120, 26), "<b>" + DB.Race(race).name + "</b>  종족 레벨 " + lv, new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
            if (lv < Cos.LvXp.Length)
            {
                int a = Cos.LvXp[lv - 1], b = Cos.LvXp[lv];
                Bar(new Rect(pv.x + 80, ry + 30, pv.width - 160, 8), (xp - a) / (float)(b - a), CAccent);
                GUI.Label(new Rect(pv.x, ry + 40, pv.width, 20), "<color=" + Hx(CDim) + ">다음 레벨까지 " + (b - xp) + "판 정도 · 이 종족으로 하면 올라요</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
            }
            else GUI.Label(new Rect(pv.x, ry + 30, pv.width, 20), "<color=" + Hx(CGood) + ">최고 레벨!</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });

            // 오른쪽: 탭
            float x = pv.xMax + 26, w = VW - x - 30;
            int perRow = 5;
            float tw = (w - (perRow - 1) * 6) / perRow;
            for (int i = 0; i < Cos.Slots.Length; i++)
            {
                Rect tr = new Rect(x + (i % perRow) * (tw + 6), 80 + (i / perRow) * 46, tw, 40);
                if (GUI.Button(tr, Cos.SlotNames[i], i == cosTab ? sBtnPri : sBtn)) { Sfx.Tick(); cosTab = i; cosSelId = null; cosScroll = Vector2.zero; }
            }

            // 아이템 목록
            string slot = CurSlot;
            var items = new List<CosItem>();
            foreach (var it in Cos.Items) if (it.slot == slot && !(it.slot == "flag" && it.id != "flag_base")) items.Add(it);
            // 상점/기본 먼저, 그다음 업적 동 → 은 → 금 → 전설 (같은 단계는 원래 순서)
            var order = new List<CosItem>(items);
            items.Sort((p, q) => p.Tier != q.Tier ? p.Tier.CompareTo(q.Tier) : order.IndexOf(p).CompareTo(order.IndexOf(q)));
            float gy = 80 + 2 * 46 + 8, detailH = 120f;
            Rect list = new Rect(x, gy, w, VH - gy - detailH - 30);
            int cols = w > 720 ? 3 : 2;
            float cw = (w - 24 - (cols - 1) * 8) / cols, ch = 62f;
            int rows = (items.Count + cols - 1) / cols;
            cosScroll = GUI.BeginScrollView(list, cosScroll, new Rect(0, 0, w - 20, rows * (ch + 8)));
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                Rect cr = new Rect((i % cols) * (cw + 8), (i / cols) * (ch + 8), cw, ch);
                bool sel = cosSelId == it.id, eq = IsEquipped(it, race), own = Cos.OwnsFor(it.id, race);
                Fill(cr, sel ? CAccent : eq ? CGood : CEdge, 12f);
                Fill(new Rect(cr.x + 2, cr.y + 2, cr.width - 4, cr.height - 4), sel ? DB.Hex(0x3a2a5a) : CPanel, 11f);
                if (it.slot == "basecol" && it.id != "col_race") Fill(new Rect(cr.x + 10, cr.y + 14, 34, 34), it.c1, 17f);
                float tx = it.slot == "basecol" && it.id != "col_race" ? 52 : 12;
                int tier = it.Tier;
                if (tier > 0)
                {
                    // 단계 배지 + 테두리 색
                    Color tc = Cos.TierCols[tier];
                    if (!sel && !eq) { Fill(cr, new Color(tc.r, tc.g, tc.b, tier >= 3 ? 0.9f : 0.55f), 12f); Fill(new Rect(cr.x + 2, cr.y + 2, cr.width - 4, cr.height - 4), CPanel, 11f); }
                    if (tier >= 4) Fill(new Rect(cr.x + 2, cr.y + 2, cr.width - 4, cr.height - 4), new Color(tc.r, tc.g, tc.b, 0.08f + 0.05f * Mathf.Sin(T * 3f)), 11f);
                    Rect bdg = new Rect(cr.xMax - 50, cr.y + 7, 42, 20);
                    Fill(bdg, tc, 10f);
                    GUI.Label(bdg, "<b><color=#2a1a3a>" + Cos.TierNames[tier] + "</color></b>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
                }
                GUI.Label(new Rect(cr.x + tx, cr.y + 8, cr.width - tx - (tier > 0 ? 58 : 8), 24), "<b>" + it.name + "</b>", sLabel);
                GUI.Label(new Rect(cr.x + tx, cr.y + 34, cr.width - tx - 8, 20), StatusText(it, race, own, eq), sSmall);
                var ach = Cos.AchOf(it);
                if (ach != null && !own) Bar(new Rect(cr.x + 12, cr.yMax - 7, cr.width - 24, 3), Cos.Progress(ach) / (float)ach.target, Cos.TierCols[ach.tier]);
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none)) { Sfx.Tick(); cosSelId = it.id; cosEmoteT = 0f; }
            }
            GUI.EndScrollView();

            // 고른 아이템 설명 + 버튼
            Rect dr = new Rect(x, VH - detailH - 20, w, detailH);
            Box(dr);
            var si = cosSelId == null ? null : Cos.Item(cosSelId);
            if (si == null)
            {
                GUI.Label(new Rect(dr.x + 18, dr.y + 16, dr.width - 36, dr.height - 30),
                    slot == "skin" ? "종족 전용은 <b>" + DB.Race(race).name + "</b>에만 적용돼요. 왼쪽 ◀ ▶ 로 종족을 바꿔서 종족마다 따로 골라둘 수 있어요.\n종족 레벨은 그 종족으로 판을 하면 올라요 (판에서 종족은 고르는 시간 안에 정하니까 미리 다 골라두면 편해요)."
                    : "아이템을 누르면 왼쪽에서 미리 볼 수 있어요. 별조각은 판이 끝나면 순위, 잭팟, 미사일 명중, 버틴 시간만큼 받아요.", sLabel);
            }
            else
            {
                bool own = Cos.OwnsFor(si.id, race), eq = IsEquipped(si, race);
                GUI.Label(new Rect(dr.x + 18, dr.y + 14, dr.width - 240, 30), "<b>" + si.name + "</b>  <size=13><color=" + Hx(CDim) + ">" + Cos.SlotName(si.slot) + "</color></size>", new GUIStyle(sBig) { richText = true });
                var sa = Cos.AchOf(si);
                string desc = si.desc.Length > 0 ? si.desc : (si.slot == "title" ? "이름 앞에 붙는 칭호" : " ");
                if (sa != null)
                    desc += "\n<color=" + Hx(Cos.TierCols[sa.tier]) + "><b>[" + Cos.TierNames[sa.tier] + " 업적]</b> " + sa.name + "</color>  <color=" + Hx(CDim) + ">" + Cos.Progress(sa) + "/" + sa.target + " " + sa.unit + "</color>";
                GUI.Label(new Rect(dr.x + 18, dr.y + 48, dr.width - 240, 66), desc, sLabel);
                Rect br = new Rect(dr.xMax - 210, dr.y + 30, 190, 56);
                if (si.id == "aura")
                {
                    if (own && GUI.Button(br, eq ? "끄기" : "켜기", sBtnPri)) { Sfx.Tick(); Cos.SetAura(race, !eq); }
                    else if (!own) GUI.Label(br, "<color=" + Hx(CBad) + ">종족 레벨 2 필요</color>", new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter });
                }
                else if (eq) GUI.Label(br, "<color=" + Hx(CGood) + "><b>장착 중</b></color>", new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter });
                else if (own) { if (GUI.Button(br, "장착하기", sBtnPri)) { Sfx.Coin(); Equip(si, race); } }
                else if (si.unlock == "")
                {
                    bool can = Cos.Shards >= si.price;
                    bool old = GUI.enabled; GUI.enabled = can;
                    if (GUI.Button(br, "★ " + si.price + " 사기", sBtnPri)) { if (Cos.Buy(si)) { Sfx.Coin(); Equip(si, race); } }
                    GUI.enabled = old;
                    if (!can) GUI.Label(new Rect(br.x, br.yMax + 2, br.width, 20), "<color=" + Hx(CBad) + ">별조각 " + (si.price - Cos.Shards) + " 모자라요</color>", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
                }
                else
                {
                    GUI.Label(br, "<color=" + Hx(CBad) + ">잠김</color>", new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter });
                    if (sa != null) Bar(new Rect(br.x + 10, br.yMax + 2, br.width - 20, 6), Cos.Progress(sa) / (float)sa.target, Cos.TierCols[sa.tier]);
                }
            }
        }

        string StatusText(CosItem it, string race, bool own, bool eq)
        {
            if (it.id == "aura") return own ? (eq ? "<color=" + Hx(CGood) + ">켜짐</color>" : "<color=" + Hx(CDim) + ">꺼짐</color>") : "<color=" + Hx(CBad) + ">종족 Lv 2</color>";
            if (eq) return "<color=" + Hx(CGood) + ">장착 중</color>";
            if (own) return "<color=" + Hx(CDim) + ">가지고 있음</color>";
            if (it.unlock == "") return "<color=" + (Cos.Shards >= it.price ? "#fff38a" : Hx(CBad)) + ">★ " + it.price + "</color>";
            if (it.unlock.StartsWith("lv:")) return "<color=" + Hx(CBad) + ">종족 Lv " + it.unlock.Substring(3) + "</color>";
            var a = Cos.AchOf(it);
            if (a != null) return "<color=" + Hx(CBad) + ">잠김</color> <color=" + Hx(CDim) + ">· " + a.name + " " + Cos.Progress(a) + "/" + a.target + "</color>";
            return "<color=" + Hx(CBad) + ">잠김 · " + it.desc + "</color>";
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
                case "basecol": return L.basecol == it.id;
                case "trail": return L.trail == it.id;
                case "emote": return L.emote == it.id;
                case "title": return L.title == it.id;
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
                case "basecol": L.basecol = it.id; break;
                case "trail": L.trail = it.id; break;
                case "emote": L.emote = it.id; break;
                case "title": L.title = it.id; break;
                case "skin": Cos.SetSkin(race, it.id); return;
            }
            Cos.Save();
        }
    }
}
