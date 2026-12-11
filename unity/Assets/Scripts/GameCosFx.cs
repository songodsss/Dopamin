using UnityEngine;

namespace Dopamin
{
    // 꾸미기 연출 2: 업적 미사일 (날아가는 모습, 단계별 터짐, 테마별 터짐) + 업적 승리 춤 효과
    public partial class Game
    {
        // ---------- 날아갈 때 돌기 ----------
        static void CosSpinX(string id, Transform t, float T)
        {
            switch (id)
            {
                case "trail_banana": case "trail_dice": t.rotation *= Quaternion.Euler(T * 260f, T * 180f, 0); break;
                case "trail_clover": case "trail_toy": case "trail_lava": t.rotation *= Quaternion.Euler(0, T * 240f, 0); break;
                case "trail_ufo": case "trail_planet": t.rotation *= Quaternion.Euler(0, T * 120f, 0); break;
                case "trail_blackhole": t.rotation *= Quaternion.Euler(0, T * 60f, 0); break;
                case "trail_shark": case "trail_whale": case "trail_dragon": case "trail_phoenix": t.rotation *= Quaternion.Euler(0, Mathf.Sin(T * 3f) * 25f, 0); break;
                case "trail_storm": case "trail_cat": case "trail_angel": case "trail_slot": t.rotation *= Quaternion.Euler(0, Mathf.Sin(T * 2f) * 35f, Mathf.Sin(T * 4f) * 8f); break;
            }
        }

        // ---------- 날아갈 때 뒤에 남는 것 ----------
        bool TrailPuffX(string id, Vector3 p, Vector3 back, float size)
        {
            var it = Cos.Item(id);
            if (it == null || id == "trail_base") return false;
            var cols = RibbonCols(id);
            int tier = it.Tier;
            switch (id)
            {
                case "trail_toy":
                    fx.Puff(p + back * 1.4f * size, DB.Hex(0xffe45c), 0.35f * size, 0.5f, null, 0.8f);
                    if (U.Chance(0.5f)) fx.Puff(p + back * 1.8f * size, DB.Hex(0xc8c0d8), 0.4f * size, 1f, null, 1.5f);
                    return true;
                case "trail_storm":
                    fx.Puff(p + back * 1.3f * size + Random.insideUnitSphere * 0.8f * size, U.Chance(0.5f) ? DB.Hex(0xd8dcf0) : DB.Hex(0x9a9ab8), 0.7f * size, 1.2f, null, 1.2f);
                    if (U.Chance(0.15f)) fx.Puff(p + Random.insideUnitSphere * 1.5f * size, DB.Hex(0xffe45c), 0.3f * size, 0.2f, null, 0.2f);
                    return true;
                case "trail_shark": case "trail_whale":
                    for (int i = 0; i < 2; i++) fx.Puff(p + back * 1.5f * size + Random.insideUnitSphere * 0.9f * size, U.Pick(cols), U.R(0.15f, 0.4f) * size, U.R(0.8f, 1.4f), Random.insideUnitSphere * size, 0.6f);
                    return true;
                case "trail_dragon": case "trail_phoenix": case "trail_lava":
                    fx.Puff(p + back * 1.4f * size, cols[1], 0.6f * size, 0.6f, null, 1.2f);
                    for (int i = 0; i < 2; i++) fx.Puff(p + back * 1.8f * size + Random.insideUnitSphere * 0.6f * size, U.Pick(cols), 0.2f * size, U.R(0.5f, 1f), Random.insideUnitSphere * 2f * size + Vector3.up * size, 0.3f);
                    return true;
                case "trail_blackhole":
                    {
                        // 주변의 가루가 빨려 들어옴
                        Vector3 o = Random.onUnitSphere * 4f * size;
                        fx.Puff(p + o, U.Pick(cols), 0.2f * size, 0.5f, -o * 2f, 0.1f);
                        return true;
                    }
                case "trail_cat": case "trail_slot":
                    fx.Puff(p + back * 1.3f * size + Random.insideUnitSphere * 0.6f * size, U.Chance(0.7f) ? DB.Hex(0xffc93c) : Color.white, 0.24f * size, 1.2f, new Vector3(0, -3f, 0) * size + Random.insideUnitSphere * size, 0.2f);
                    return true;
            }
            // 나머지: 리본 색 반짝이
            fx.Puff(p + back * 1.3f * size + Random.insideUnitSphere * 0.6f * size, U.Pick(cols), (0.18f + tier * 0.05f) * size, U.R(0.6f, 1.1f), Random.insideUnitSphere * size, 0.3f);
            return true;
        }

        // ---------- 터짐 도우미 ----------
        void FxRing(Vector3 at, float size, Color c, float life, float delay, float maxR, float thick = 0.12f)
        {
            var r = PropRoot(at, size);
            CosBuild.MeshObj(CosBuild.Torus(1f, thick), r, Vector3.zero, Vector3.zero, Vector3.one, c, 0f, c * 0.85f);
            AddProp(r, life, false, Vector3.zero, false);
            var P = cosProps[cosProps.Count - 1];
            P.ring = true; P.delay = delay; P.ringR = maxR;
            if (delay > 0f) r.gameObject.SetActive(false);
        }

        void FxPillar(Vector3 at, float size, Color c, float height, float width, float life, float delay = 0f)
        {
            var r = PropRoot(at, 1f);
            Toon.Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1f, 0), Vector3.one, c, 0f, c);
            Toon.Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1f, 0), new Vector3(0.45f, 1.01f, 0.45f), Color.white, 0f, Color.white);
            r.localScale = new Vector3(width * size, height * size * 0.5f, width * size);
            AddProp(r, life, false, Vector3.zero, false);
            var P = cosProps[cosProps.Count - 1];
            P.rise = true; P.delay = delay;
            if (delay > 0f) r.gameObject.SetActive(false);
        }

        void FxDisc(Vector3 at, float size, Color c, float radius, float life)
        {
            var r = PropRoot(at + Vector3.up * 0.08f * size, size);
            Toon.Prim(PrimitiveType.Cylinder, r, Vector3.zero, new Vector3(radius * 2f, 0.02f, radius * 2f), c, 0f, c * 0.7f);
            AddProp(r, life, true, Vector3.zero, false);
        }

        void FxDebris(Vector3 at, float size, int n, float speed, float life, System.Action<Transform> build, float scale = 1f, bool gravity = true)
        {
            for (int i = 0; i < n; i++)
            {
                var d = PropRoot(at, size * scale * U.R(0.7f, 1.2f));
                build(d);
                AddProp(d, U.R(life * 0.7f, life * 1.2f), false, new Vector3(U.R(-1, 1), U.R(0.8f, 1.8f), U.R(-1, 1)) * speed * size, gravity);
            }
        }

        // 물 튀는 왕관 (물풍선/상어/고무오리): 둥글게 솟는 물기둥
        void FxCrown(Vector3 at, float size, Color c, int n, float h)
        {
            for (int i = 0; i < n; i++)
            {
                float ag = i / (float)n * 360f;
                var r = PropRoot(at, size);
                r.rotation = Quaternion.Euler(0, ag, 0) * Quaternion.Euler(28f, 0, 0);
                Toon.Prim(PrimitiveType.Capsule, r, new Vector3(0, h * 0.5f, 1.6f), new Vector3(0.45f, h * 0.5f, 0.45f), c, 0.02f, c * 0.35f);
                Toon.Prim(PrimitiveType.Sphere, r, new Vector3(0, h * 1.05f, 1.6f), Vector3.one * 0.55f, Color.Lerp(c, Color.white, 0.5f), 0.02f, c * 0.35f);
                AddProp(r, U.R(0.9f, 1.2f), true, Vector3.zero, false);
            }
        }

        void FxPop(string missileId, Vector3 at, float scale, float life, Vector3 vel)
        {
            var m = PropRoot(at, scale);
            CosBuild.Missile(missileId, m);
            if (cam != null)
            {
                Vector3 d = cam.transform.position - at; d.y = 0f;
                if (d.sqrMagnitude > 0.001f) m.rotation = Quaternion.LookRotation(d);
            }
            AddProp(m, life, true, vel, false);
        }

        void FxBurst(Vector3 at, float size, Color[] cols, int n, float speed, float psize, float life, float up = 1f)
        {
            for (int i = 0; i < n; i++) fx.Puff(at, U.Pick(cols), psize * size * U.R(0.7f, 1.3f), U.R(life * 0.7f, life * 1.3f), (Random.onUnitSphere + Vector3.up * up) * speed * size, 0.3f);
        }

        void CosShake(Vector3 at, float amt)
        {
            if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, at);
            if (d < 90f) shake = Mathf.Max(shake, amt * (1f - d / 90f));
        }

        // ---------- 단계별로 커지는 터짐 (동 < 은 < 금 < 전설) ----------
        void ImpactTier(string id, Vector3 at, float size, Color[] cols)
        {
            var it = Cos.Item(id);
            int tier = it == null ? 0 : it.Tier;
            Vector3 up = Vector3.up;
            bool real = size >= 1f;
            if (tier >= 2)
            {
                FxRing(at + up * 0.4f * size, size, cols[0], 0.8f, 0.1f, 10f, 0.09f);
                FxBurst(at + up * size, size, cols, 24, 7f, 0.3f, 0.9f, 0.6f);
                if (real) Snd.Tone(520f, 0.25f, 1, 0.35f, 600f);
            }
            if (tier >= 3)
            {
                Color pc = cols[Mathf.Min(1, cols.Length - 1)];
                FxPillar(at, size, pc, 16f, 1.4f, 1.1f);
                for (int i = 0; i < 3; i++) FxRing(at + up * (0.3f + i * 0.4f) * size, size, cols[i % cols.Length], 1f, 0.15f + i * 0.18f, 9f + i * 2f, 0.1f);
                FxDisc(at, size, pc, 3.2f, 2.6f);
                for (int i = 0; i < 14; i++)
                {
                    var sp = PropRoot(at + up * U.R(2f, 8f) * size + Random.insideUnitSphere * 2f * size, size * U.R(0.35f, 0.6f));
                    Color c = U.Pick(cols);
                    CosBuild.MeshObj(CosBuild.Star(4, 1f, 0.22f, 0.1f), sp, Vector3.zero, Vector3.zero, Vector3.one, c, 0f, c);
                    AddProp(sp, U.R(0.9f, 1.5f), true, up * U.R(2f, 5f) * size, false);
                }
                if (real) { CosShake(at, 0.7f); LightFlash(at + up * 4f, pc, 7f, 40f, 0.6f); Snd.Zap(0.7f); }
            }
            if (tier >= 4)
            {
                Color pc = cols[Mathf.Min(2, cols.Length - 1)];
                FxPillar(at, size, pc, 60f, 3.2f, 1.8f);
                FxPillar(at, size, cols[0], 45f, 1.6f, 1.4f, 0.2f);
                for (int i = 0; i < 5; i++) FxRing(at + up * 0.3f * size, size * (1.2f + i * 0.25f), cols[i % cols.Length], 1.2f, 0.25f + i * 0.2f, 12f, 0.14f);
                FxDisc(at, size, cols[1 % cols.Length], 6f, 3.5f);
                for (int i = 0; i < 50; i++) fx.Puff(at + Random.insideUnitSphere * 5f * size, U.Pick(cols), U.R(0.25f, 0.6f) * size, U.R(1.2f, 2.4f), new Vector3(U.R(-1, 1), U.R(4, 12), U.R(-1, 1)) * size, 0.3f);
                if (real) { CosShake(at, 1.4f); LightFlash(at + up * 6f, pc, 10f, 70f, 0.9f); Snd.BigBoom(0.6f); Snd.Fanfare(); }
            }
        }

        // ---------- 테마별 터짐 ----------
        void ImpactX(string id, Vector3 at, float size)
        {
            if (Impact2(id, at, size)) return;
            Vector3 up = Vector3.up;
            bool real = size >= 1f;
            switch (id)
            {
                case "trail_toy":
                    FxDebris(at + up * size, size, 14, 9f, 2.2f, d =>
                    {
                        int k = Random.Range(0, 3);
                        Color c = U.Pick(new[] { DB.Hex(0xff4d5a), DB.Hex(0x5ab0ff), DB.Hex(0xffd23c), DB.Hex(0xb8bccb) });
                        if (k == 0) Toon.Prim(PrimitiveType.Cube, d, Vector3.zero, Vector3.one * 0.4f, c, 0.02f);
                        else if (k == 1) CosBuild.MeshObj(CosBuild.Torus(0.25f, 0.08f), d, Vector3.zero, Vector3.zero, Vector3.one, c, 0.01f);
                        else Toon.Prim(PrimitiveType.Cylinder, d, Vector3.zero, new Vector3(0.15f, 0.3f, 0.15f), c, 0.01f);
                    }, 2.2f);
                    { var tx = PopText("POP!", at + up * 6.5f * size, DB.Hex(0xff4d5a), size * 2f); AddProp(tx, 1.4f, true, up * 1.5f * size, false); }
                    for (int i = 0; i < 12; i++) fx.Puff(at + up * size, DB.Hex(0xe8e0f0), U.R(0.6f, 1.1f) * size, U.R(0.6f, 1f), new Vector3(U.R(-5, 5), U.R(2, 6), U.R(-5, 5)) * size, 1f);
                    FxPop("trail_toy", at + up * 3f * size, size * 1.5f, 1.3f, up * 3f * size);
                    if (real) Snd.Tone(1200f, 0.18f, 2, 0.4f, -900f);
                    break;
                case "trail_banana":
                    FxDebris(at + up * size, size, 8, 7f, 2.2f, d =>
                    {
                        Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, new Vector3(0.9f, 0.12f, 0.35f), DB.Hex(0xffe04a), 0.02f);
                        Toon.Prim(PrimitiveType.Sphere, d, new Vector3(0.4f, 0, 0), new Vector3(0.15f, 0.12f, 0.15f), DB.Hex(0x6a4a2a), 0f);
                    }, 2.2f);
                    FxDisc(at, size, DB.Hex(0xfff3a0), 2.6f, 2.5f); // 미끌미끌 바닥
                    FxPop("trail_banana", at + up * 3f * size, size * 1.4f, 1.4f, up * 2.5f * size);
                    { var tx = PopText("SLIP!", at + up * 6.5f * size, DB.Hex(0xffe04a), size * 1.8f); AddProp(tx, 1.4f, true, up * 1.2f * size, false); }
                    FxBurst(at + up * size, size, new[] { DB.Hex(0xfff6a0), DB.Hex(0xffe04a) }, 20, 6f, 0.3f, 0.8f);
                    if (real) Snd.Tone(300f, 0.3f, 1, 0.4f, 900f);
                    break;
                case "trail_clover":
                    FxDebris(at + up * 1.5f * size, size, 16, 6f, 2.6f, d =>
                    {
                        CosBuild.MeshObj(CosBuild.Heart(0.7f, 0.05f), d, Vector3.zero, Vector3.zero, Vector3.one, U.Chance(0.5f) ? DB.Hex(0x5ce86a) : DB.Hex(0x8affa0), 0.01f);
                    }, 2f, false);
                    for (int i = cosProps.Count - 16; i < cosProps.Count; i++) if (i >= 0) { cosProps[i].vel *= 0.4f; cosProps[i].vel += Vector3.down * 1.5f * size; cosProps[i].spin *= 0.3f; }
                    FxPop("trail_clover", at + up * 3.5f * size, size * 2f, 1.6f, up * 2f * size);
                    FxRing(at + up * 0.3f * size, size, DB.Hex(0x5ce86a), 1f, 0f, 6f, 0.2f);
                    FxBurst(at + up * size, size, new[] { DB.Hex(0xfff38a), Color.white }, 20, 5f, 0.25f, 1f);
                    break;
                case "trail_ufo":
                    {
                        var beam = PropRoot(at, size);
                        CosBuild.MeshObj(CosBuild.Cone(1.6f, 0.4f, 7f, 20), beam, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xb8ffc0), 0f, DB.Hex(0x7dff8a) * 0.8f);
                        AddProp(beam, 1.2f, true, Vector3.zero, false);
                        FxPop("trail_ufo", at + up * 7.5f * size, size * 1.2f, 1.6f, up * 2f * size);
                        FxRing(at + up * 0.3f * size, size, DB.Hex(0x7dff8a), 0.9f, 0f, 6f);
                        for (int i = 0; i < 24; i++) fx.Puff(at + Random.insideUnitSphere * 2f * size, DB.Hex(0x7dff8a), 0.3f * size, 1.2f, up * U.R(3f, 7f) * size, 0.3f);
                        if (real) Snd.Tone(400f, 0.6f, 0, 0.4f, 800f);
                        break;
                    }
                case "trail_storm":
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 o = new Vector3(U.R(-3, 3), 0, U.R(-3, 3)) * size;
                        var b = PropRoot(at + o + up * 5f * size, size * U.R(2.5f, 3.5f));
                        CosBuild.MeshObj(CosBuild.Bolt(1f, 0.15f), b, Vector3.zero, new Vector3(0, U.R(0, 360), 0), Vector3.one, DB.Hex(0xffe45c), 0f, DB.Hex(0xffe45c));
                        AddProp(b, 0.35f + k * 0.08f, true, Vector3.zero, false);
                        cosProps[cosProps.Count - 1].delay = k * 0.12f; b.gameObject.SetActive(false);
                    }
                    FxBurst(at + up * size, size, new[] { Color.white, DB.Hex(0xc8cce8), DB.Hex(0x9a9ab8) }, 30, 5f, 0.7f, 1.4f, 0.3f);
                    FxPop("trail_storm", at + up * 8.5f * size, size * 2.2f, 1.5f, Vector3.zero);
                    FxDisc(at, size, DB.Hex(0xfff38a), 2.2f, 0.8f);
                    if (real) { Snd.Zap(1f); LightFlash(at + up * 5f, DB.Hex(0xfff8c0), 8f, 40f, 0.25f); }
                    break;
                case "trail_dice":
                    FxDebris(at + up * size, size, 7, 9f, 2.4f, d => CosBuild.Missile("trail_dice", d), 0.6f);
                    {
                        var tx = PopText("6", at + up * 6f * size, DB.Hex(0xe8304a), size * 2.6f); AddProp(tx, 1.8f, true, up * 1.5f * size, false);
                    }
                    if (real) for (int i = 0; i < 3; i++) Snd.ReelStop(i);
                    break;
                case "trail_shark":
                    for (int i = 0; i < 50; i++) fx.Puff(at + up * size, U.Chance(0.6f) ? DB.Hex(0x5ab8ff) : DB.Hex(0xe8fbff), U.R(0.3f, 0.8f) * size, U.R(0.8f, 1.5f), new Vector3(U.R(-4, 4), U.R(6, 16), U.R(-4, 4)) * size, 0.5f);
                    FxRing(at + up * 0.2f * size, size, DB.Hex(0x9fe8ff), 1.1f, 0f, 8f, 0.2f);
                    FxCrown(at, size, DB.Hex(0x5ab8ff), 12, 3.2f);
                    FxDisc(at, size, DB.Hex(0x5ab8ff), 3f, 1.6f);
                    FxPop("trail_shark", at + up * 4f * size, size * 2.2f, 1.4f, up * 3f * size);
                    if (real) Snd.Tone(150f, 0.4f, 3, 0.6f, -80f);
                    break;
                case "trail_cat":
                    FxDebris(at + up * 1.5f * size, size, 24, 8f, 2.6f, d => Toon.Prim(PrimitiveType.Cylinder, d, Vector3.zero, new Vector3(0.7f, 0.05f, 0.7f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x604010)), 1f);
                    FxDebris(at + up * 1.5f * size, size, 4, 6f, 2.6f, d =>
                    {
                        Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f), DB.Hex(0xe8304a), 0.03f);
                        CosBuild.MeshObj(CosBuild.Torus(0.18f, 0.06f), d, new Vector3(0, 0.45f, 0), Vector3.zero, Vector3.one, DB.Hex(0xffc93c), 0f);
                    });
                    FxPop("trail_cat", at + up * 3.5f * size, size * 2f, 1.8f, up * 2f * size);
                    if (real) Snd.Jackpot();
                    break;
                case "trail_dragon":
                    {
                        var col = PropRoot(at, size);
                        CosBuild.MeshObj(CosBuild.Cone(1.8f, 0.3f, 9f, 18), col, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xffb03a), 0f, DB.Hex(0xff6a1a));
                        AddProp(col, 1.2f, true, Vector3.zero, false);
                        for (int i = 0; i < 40; i++) fx.Puff(at + Random.insideUnitSphere * 2f * size, U.Pick(new[] { DB.Hex(0xfff080), DB.Hex(0xff8a2a), DB.Hex(0xe02a2a) }), U.R(0.5f, 1.1f) * size, U.R(0.8f, 1.6f), new Vector3(U.R(-2, 2), U.R(6, 14), U.R(-2, 2)) * size, 0.8f);
                        FxPop("trail_dragon", at + up * 4f * size, size * 1.5f, 1.8f, up * 3f * size);
                        if (real) Snd.BigBoom(0.5f);
                        break;
                    }
                case "trail_blackhole":
                    {
                        // 빨려 들어갔다가 (작은 구) → 보랏빛 폭발
                        var core = PropRoot(at + up * 2f * size, size * 3f);
                        Toon.Prim(PrimitiveType.Sphere, core, Vector3.zero, Vector3.one, DB.Hex(0x0a0612), 0.02f);
                        CosBuild.MeshObj(CosBuild.Torus(0.7f, 0.08f), core, Vector3.zero, new Vector3(70, 0, 0), Vector3.one, DB.Hex(0xc06aff), 0f, DB.Hex(0xc06aff));
                        AddProp(core, 0.9f, true, Vector3.zero, false);
                        for (int i = 0; i < 40; i++) { Vector3 o = Random.onUnitSphere * 7f * size; fx.Puff(at + up * 2f * size + o, U.Pick(new[] { DB.Hex(0xc06aff), DB.Hex(0xffd0ff), DB.Hex(0x6a4ad6) }), 0.3f * size, 0.6f, -o * 1.6f, 0.1f); }
                        for (int i = 0; i < 4; i++) FxRing(at + up * 2f * size, size * 1.4f, i % 2 == 0 ? DB.Hex(0xc06aff) : DB.Hex(0xffd0ff), 1f, 0.6f + i * 0.12f, 12f, 0.15f);
                        if (real) Snd.Tone(80f, 0.9f, 0, 0.6f, -40f);
                        break;
                    }
                case "trail_angel":
                    FxDebris(at + up * 6f * size, size, 22, 4f, 3.2f, d => Toon.Prim(PrimitiveType.Capsule, d, Vector3.zero, new Vector3(0.18f, 0.35f, 0.08f), Color.white, 0.02f, DB.Hex(0x302820)), 2f, false);
                    for (int i = cosProps.Count - 22; i < cosProps.Count; i++) if (i >= 0) { cosProps[i].vel = new Vector3(U.R(-2, 2), U.R(-2.5f, -1f), U.R(-2, 2)) * size; cosProps[i].spin *= 0.25f; }
                    FxPop("trail_angel", at + up * 4f * size, size * 1.4f, 2f, up * 2f * size);
                    FxBurst(at + up * 2f * size, size, new[] { Color.white, DB.Hex(0xfff6c0), DB.Hex(0xffe27a) }, 30, 6f, 0.35f, 1.4f);
                    if (real) Snd.Reveal(3);
                    break;
                case "trail_lava":
                    FxDebris(at + up * size, size, 18, 10f, 2.4f, d =>
                    {
                        Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, Vector3.one * 0.5f, DB.Hex(0xff8a1a), 0f, DB.Hex(0xff6a1a));
                    }, 0.8f);
                    FxDebris(at + up * size, size, 8, 7f, 2.4f, d => Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, Vector3.one * 0.6f, DB.Hex(0x3a2a2a), 0.03f));
                    FxDisc(at, size, DB.Hex(0xff6a1a), 4f, 4f);
                    for (int i = 0; i < 30; i++) fx.Puff(at + Random.insideUnitSphere * 3f * size, U.Chance(0.5f) ? DB.Hex(0x3a2a2a) : DB.Hex(0x6a4a42), U.R(0.8f, 1.6f) * size, U.R(1.5f, 2.5f), up * U.R(2f, 5f) * size, 1.2f);
                    if (real) Snd.BigBoom(0.6f);
                    break;
                case "trail_phoenix":
                    {
                        FxDebris(at + up * 4f * size, size, 28, 7f, 3f, d =>
                        {
                            Color c = U.Pick(new[] { DB.Hex(0xff3a2a), DB.Hex(0xff8a2a), DB.Hex(0xffe45c) });
                            CosBuild.MeshObj(CosBuild.Cone(0.15f, 0f, 0.8f, 6), d, Vector3.zero, Vector3.zero, new Vector3(1, 1, 0.4f), c, 0f, c);
                        }, 1f, false);
                        for (int i = cosProps.Count - 28; i < cosProps.Count; i++) if (i >= 0) { cosProps[i].vel *= 0.7f; cosProps[i].vel += Vector3.down * size; }
                        FxPop("trail_phoenix", at + up * 7f * size, size * 2.2f, 2.2f, up * 4f * size);
                        for (int i = 0; i < 2; i++) FxRing(at + up * (0.5f + i * 3f) * size, size * 1.6f, i == 0 ? DB.Hex(0xff8a2a) : DB.Hex(0xffe45c), 1.2f, i * 0.2f, 11f, 0.18f);
                        break;
                    }
                case "trail_slot":
                    {
                        var tx = PopText("777", at + up * 9f * size, DB.Hex(0xffd23c), size * 3.6f); AddProp(tx, 2.6f, true, up * 1.2f * size, false);
                        for (int w = 0; w < 4; w++)
                        {
                            FxDebris(at + up * size, size, 14, 9f + w, 3f, d =>
                            {
                                Toon.Prim(PrimitiveType.Cylinder, d, Vector3.zero, new Vector3(0.75f, 0.05f, 0.75f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x604010));
                            }, 0.6f);
                            for (int i = cosProps.Count - 14; i < cosProps.Count; i++) if (i >= 0) { cosProps[i].delay = w * 0.3f; cosProps[i].vel = new Vector3(U.R(-0.4f, 0.4f), U.R(1.8f, 2.8f), U.R(-0.4f, 0.4f)) * 9f * size; cosProps[i].t.gameObject.SetActive(w == 0); }
                        }
                        FxPop("trail_slot", at + up * 2.5f * size, size * 1.6f, 2.4f, up * 1.5f * size);
                        if (real) Snd.Jackpot();
                        break;
                    }
                case "trail_planet":
                    {
                        FxDebris(at + up * size, size, 20, 11f, 2.6f, d => Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, Vector3.one * 0.7f, U.Chance(0.5f) ? DB.Hex(0x6ee36a) : DB.Hex(0x5ab0ff), 0.03f), 0.9f);
                        for (int i = 0; i < 3; i++) FxRing(at + up * (0.5f + i * 0.2f) * size, size * (2f + i * 0.6f), i == 1 ? DB.Hex(0x9ff4ff) : DB.Hex(0xffd8a0), 1.4f, i * 0.35f, 14f, 0.2f);
                        FxPop("trail_planet", at + up * 5f * size, size * 2f, 1.8f, up * 2f * size);
                        if (real) Snd.BigBoom(0.9f);
                        break;
                    }
                case "trail_whale":
                    {
                        // 별빛 물보라 분수
                        for (int i = 0; i < 70; i++)
                        {
                            Color c = U.Pick(new[] { Color.white, DB.Hex(0x9ff4ff), DB.Hex(0x5a7aff), DB.Hex(0xc8b0ff) });
                            fx.Puff(at + up * size, c, U.R(0.3f, 0.7f) * size, U.R(1.4f, 2.4f), new Vector3(U.R(-3, 3), U.R(10, 22), U.R(-3, 3)) * size, 0.4f);
                        }
                        FxDebris(at + up * 6f * size, size, 14, 5f, 3f, d =>
                        {
                            CosBuild.MeshObj(CosBuild.Star(5, 0.5f, 0.22f, 0.1f), d, Vector3.zero, Vector3.zero, Vector3.one, Color.white, 0f, DB.Hex(0x9ff4ff));
                        });
                        FxPop("trail_whale", at + up * 5f * size, size * 2.2f, 2.2f, up * 2f * size);
                        if (real) Snd.Tone(220f, 0.9f, 0, 0.5f, -60f);
                        break;
                    }
            }
        }

        // ---------- 승리 춤 효과 (판 안 / 꾸미기 무대 공통) ----------
        void EmoteFx(string id, Vector3 pos, float t, float dt, float s)
        {
            Vector3 up = Vector3.up;
            switch (id)
            {
                case "emote_float":
                    if (U.Chance(dt * 8f)) fx.Puff(pos + up * 1.2f + Random.insideUnitSphere * 0.9f, DB.Hex(0xfff38a), 0.12f, 0.6f, up * 0.6f, 0.5f);
                    break;
                case "emote_bow":
                    {
                        float p = Mathf.Repeat(t, 1.6f) / 1.6f;
                        if (p > 0.3f && p < 0.6f && U.Chance(dt * 6f)) fx.Puff(pos + up * 2.3f + Random.insideUnitSphere * 0.3f, DB.Hex(0xff6a9a), 0.25f, 0.9f, up * 1.2f, 0.5f);
                        break;
                    }
                case "emote_dizzy":
                    for (int i = 0; i < 3; i++)
                    {
                        float ag = t * 5f + i * 2.1f;
                        if (U.Chance(dt * 30f)) fx.Puff(pos + up * 2.2f + new Vector3(Mathf.Cos(ag), 0, Mathf.Sin(ag)) * 0.6f, DB.Hex(0xffe45c), 0.14f, 0.25f, null, 0.2f);
                    }
                    break;
                case "emote_moon":
                    if (U.Chance(dt * 10f)) fx.Puff(pos + up * 0.05f + Random.insideUnitSphere * 0.3f, U.Chance(0.5f) ? Color.white : DB.Hex(0x9ff4ff), 0.15f, 0.8f, null, 0.5f);
                    break;
                case "emote_rocket":
                    {
                        float y = CosBuild.RocketY(t);
                        if (y > 0.05f) for (int i = 0; i < 2; i++) if (U.Chance(dt * 30f)) fx.Puff(pos + up * (y + 0.1f) + Random.insideUnitSphere * 0.2f, U.Pick(new[] { DB.Hex(0xffe45c), DB.Hex(0xff8a2a), DB.Hex(0xff3a2a) }), 0.3f, 0.5f, Vector3.down * 5f, 0.8f);
                        float p = Mathf.Repeat(t, 2.2f) / 2.2f, p0 = Mathf.Repeat(t - dt, 2.2f) / 2.2f;
                        if (p0 < 0.85f && p >= 0.85f) for (int i = 0; i < 16; i++) fx.Puff(pos + up * 0.1f, DB.Hex(0xc8c0d8), 0.4f, 0.8f, new Vector3(U.R(-1, 1), 0.2f, U.R(-1, 1)) * 4f, 1f);
                        break;
                    }
                case "emote_rain":
                    if (U.Chance(dt * 25f))
                    {
                        Vector3 o = new Vector3(U.R(-1.4f, 1.4f), 4f, U.R(-1.4f, 1.4f));
                        fx.Puff(pos + o, U.Chance(0.8f) ? DB.Hex(0xffc93c) : Color.white, 0.18f, 0.8f, Vector3.down * 5f, 0.1f);
                    }
                    break;
                case "emote_shy":
                    if (U.Chance(dt * 3f)) fx.Puff(pos + up * 2.1f + Random.insideUnitSphere * 0.4f, DB.Hex(0xff7aa8), 0.22f, 1f, up * 1.1f, 0.5f);
                    break;
                case "emote_pogo":
                    {
                        float p = Mathf.Repeat(t * 2.4f, 1f), p0 = Mathf.Repeat((t - dt) * 2.4f, 1f);
                        if (p < p0) for (int i = 0; i < 5; i++) fx.Puff(pos + up * 0.05f, DB.Hex(0xe8dcc8), 0.2f, 0.4f, new Vector3(U.R(-1, 1), 0.3f, U.R(-1, 1)) * 2f, 0.6f);
                        break;
                    }
                case "emote_headbang":
                    if (U.Chance(dt * 6f)) fx.Puff(pos + up * 2f + Random.insideUnitSphere * 0.5f, U.Pick(new[] { DB.Hex(0xff4d6d), DB.Hex(0x9a7aff), Color.white }), 0.16f, 0.5f, up * 1.5f, 0.3f);
                    break;
                case "emote_ballet":
                    if (U.Chance(dt * 12f)) { float ag = t * 9f; fx.Puff(pos + up * 0.3f + new Vector3(Mathf.Cos(ag), 0, Mathf.Sin(ag)) * 0.9f, DB.Hex(0xffd0f0), 0.14f, 0.7f, up * 0.8f, 0.4f); }
                    break;
                case "emote_roll":
                    if (U.Chance(dt * 10f)) fx.Puff(pos + up * 0.05f + Random.insideUnitSphere * 0.6f, DB.Hex(0xd8c8b0), 0.25f, 0.5f, up * 0.4f, 0.6f);
                    break;
                case "emote_coins":
                    {
                        float p = Mathf.Repeat(t * 2f, 1f), p0 = Mathf.Repeat((t - dt) * 2f, 1f);
                        if (p < p0) for (int i = 0; i < 6; i++) fx.Puff(pos + up * 1.4f, U.Chance(0.75f) ? DB.Hex(0xffc93c) : DB.Hex(0xff4d5a), 0.2f, 0.9f, new Vector3(U.R(-1, 1), U.R(1.2f, 2f), U.R(-1, 1)) * 2.6f, 1.2f);
                        break;
                    }
                case "emote_tornado":
                    {
                        float p = Mathf.Repeat(t, 3f) / 3f;
                        if (p < 0.75f)
                            for (int i = 0; i < 2; i++)
                                if (U.Chance(dt * (10f + p * 50f)))
                                {
                                    float ag = t * 12f + i * Mathf.PI, h = U.R(0f, 2.5f), r = 0.6f + h * 0.45f;
                                    fx.Puff(pos + new Vector3(Mathf.Cos(ag) * r, h, Mathf.Sin(ag) * r), U.Chance(0.6f) ? DB.Hex(0xd8c8b0) : DB.Hex(0x9ff4ff), 0.22f, 0.5f, new Vector3(-Mathf.Sin(ag), 0.6f, Mathf.Cos(ag)) * 4f, 0.2f);
                                }
                        break;
                    }
                case "emote_nova":
                    {
                        float p = Mathf.Repeat(t, 2.5f) / 2.5f, p0 = Mathf.Repeat(t - dt, 2.5f) / 2.5f;
                        if (p < 0.5f && U.Chance(dt * 30f))
                        {
                            Vector3 o = Random.onUnitSphere * 2.2f;
                            fx.Puff(pos + up * 0.9f + o, U.Chance(0.5f) ? Color.white : DB.Hex(0xfff38a), 0.15f, 0.45f, -o * 2f, 0.2f);
                        }
                        if (p0 < 0.5f && p >= 0.5f)
                        {
                            for (int i = 0; i < 36; i++)
                            {
                                float ag = i / 36f * Mathf.PI * 2f;
                                fx.Puff(pos + up * 0.9f, i % 2 == 0 ? DB.Hex(0xfff38a) : DB.Hex(0xff8ad8), 0.3f, 0.9f, new Vector3(Mathf.Cos(ag), U.R(-0.2f, 0.4f), Mathf.Sin(ag)) * 8f, 0.4f);
                            }
                            LightFlash(pos + up * 1.5f, DB.Hex(0xfff38a), 4f, 14f, 0.35f);
                        }
                        break;
                    }
            }
        }
    }
}
