using UnityEngine;

namespace Dopamin
{
    // 꾸미기 2차 미사일 8종 연출 (날아갈 때 꼬리 / 돌기 / 터짐). 모양은 CosRef2Missile.cs
    public partial class Game
    {
        static Color[] RibbonCols2(string id)
        {
            switch (id)
            {
                case "trail_chicken": return new[] { Color.white, DB.Hex(0xfff6d0), DB.Hex(0xffd23c) };
                case "trail_donut": return new[] { DB.Hex(0xffd0e4), DB.Hex(0xff8ab8), DB.Hex(0xb27aff) };
                case "trail_lantern": return new[] { DB.Hex(0xfff2a0), DB.Hex(0xffc93c), DB.Hex(0xe8303a) };
                case "trail_snow": return new[] { Color.white, DB.Hex(0xd8f4ff), DB.Hex(0x9fe0ff) };
                case "trail_popcorn": return new[] { DB.Hex(0xfff6d8), DB.Hex(0xffe27a), DB.Hex(0xffb03a) };
                case "trail_piggy": return new[] { DB.Hex(0xfff2a0), DB.Hex(0xffc93c), DB.Hex(0xffa8c4) };
                case "trail_teddy": return new[] { DB.Hex(0xffd0e4), DB.Hex(0xff8ab0), DB.Hex(0xc8a0ff) };
                case "trail_trophy": return new[] { Color.white, DB.Hex(0xfff6c0), DB.Hex(0xffd84a), DB.Hex(0xffc93c), DB.Hex(0xe8902a) };
            }
            return null;
        }
        static float RibbonWidth2(string id)
        {
            switch (id)
            {
                case "trail_chicken": case "trail_snow": return 1.1f;
                case "trail_donut": case "trail_teddy": return 1.2f;
                case "trail_lantern": return 0.9f;
                case "trail_trophy": return 2.4f;
            }
            return 0f;
        }

        static bool CosSpin2(string id, Transform t, float T)
        {
            switch (id)
            {
                case "trail_donut": t.rotation *= Quaternion.Euler(T * 360f, 0, 0); return true;
                case "trail_snow": t.rotation *= Quaternion.Euler(T * 300f, T * 120f, 0); return true;
                case "trail_lantern": t.rotation *= Quaternion.Euler(0, T * 90f, Mathf.Sin(T * 4f) * 8f); return true;
                case "trail_chicken": case "trail_piggy": case "trail_teddy": t.rotation *= Quaternion.Euler(0, Mathf.Sin(T * 3f) * 25f, Mathf.Sin(T * 6f) * 6f); return true;
                case "trail_popcorn": case "trail_trophy": t.rotation *= Quaternion.Euler(0, T * 200f, 0); return true;
            }
            return false;
        }

        void Feather(Transform d, Color c)
        {
            CosBuild.MeshObj(Geo.Slab("fx_feather", Geo.Leaf(0.35f, 0.9f), 0.05f), d, Vector3.zero, Vector3.zero, Vector3.one, c, 0.01f);
        }
        void Kernel(Transform d)
        {
            Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, Vector3.one * 0.5f, DB.Hex(0xfff6d8), 0.02f);
            Toon.Prim(PrimitiveType.Sphere, d, new Vector3(0.18f, 0.12f, 0.05f), Vector3.one * 0.32f, DB.Hex(0xfff6d8), 0.015f);
            Toon.Prim(PrimitiveType.Sphere, d, new Vector3(-0.1f, 0.15f, -0.1f), Vector3.one * 0.3f, DB.Hex(0xffe27a), 0.015f);
        }
        void Coin(Transform d)
        {
            Toon.Prim(PrimitiveType.Cylinder, d, Vector3.zero, new Vector3(0.7f, 0.06f, 0.7f), DB.Hex(0xffc93c), 0.02f, DB.Hex(0x604010));
        }
        void Heart(Transform d, Color c)
        {
            CosBuild.MeshObj(Geo.Slab("fx_heart", CosRef2.HeartPts(1f), 0.25f), d, Vector3.zero, Vector3.zero, Vector3.one, c, 0.02f, c * 0.3f);
        }

        bool TrailPuff2(string id, Vector3 p, Vector3 back, float size)
        {
            switch (id)
            {
                case "trail_chicken":
                    if (U.Chance(0.12f) && cosProps.Count < 300) { var f = PropRoot(p + back * 1.4f * size + Random.insideUnitSphere * 0.6f * size, size * U.R(0.4f, 0.7f)); Feather(f, Color.white); f.rotation = Random.rotation; AddProp(f, U.R(1f, 1.6f), false, Random.insideUnitSphere * 2f * size + Vector3.down * size, false); }
                    fx.Puff(p + back * 1.3f * size, DB.Hex(0xfff6d0), 0.4f * size, 0.8f, null, 1f);
                    return true;
                case "trail_donut":
                    for (int i = 0; i < 2; i++) fx.Puff(p + back * 1.3f * size + Random.insideUnitSphere * 0.7f * size, U.Pick(new[] { DB.Hex(0xff4d6d), DB.Hex(0x5ab0ff), DB.Hex(0xffd23c), DB.Hex(0x6ee36a), Color.white, DB.Hex(0xb27aff) }), 0.16f * size, U.R(0.8f, 1.4f), Random.insideUnitSphere * 2f * size + Vector3.down * 2f * size, 0.1f);
                    return true;
                case "trail_lantern":
                    fx.Puff(p + back * 1.2f * size + Random.insideUnitSphere * 0.4f * size, U.Chance(0.7f) ? DB.Hex(0xffd84a) : DB.Hex(0xff6a3a), 0.18f * size, U.R(0.6f, 1.2f), Random.insideUnitSphere * 2.5f * size, 0.2f);
                    return true;
                case "trail_snow":
                    if (U.Chance(0.15f) && cosProps.Count < 300) { var sf = PropRoot(p + back * 1.4f * size + Random.insideUnitSphere * size, size * U.R(0.25f, 0.45f)); CosBuild.MeshObj(Geo.Slab("fx_flake", Geo.StarPts(6, 1f, 0.35f), 0.12f), sf, Vector3.zero, Vector3.zero, Vector3.one, Color.white, 0.02f, DB.Hex(0x406080)); AddProp(sf, U.R(0.8f, 1.3f), true, Random.insideUnitSphere * size, false); }
                    fx.Puff(p + back * 1.2f * size + Random.insideUnitSphere * 0.5f * size, U.Chance(0.6f) ? Color.white : DB.Hex(0xc8ecff), 0.35f * size, 1f, null, 1f);
                    return true;
                case "trail_popcorn":
                    if (U.Chance(0.2f) && cosProps.Count < 300) { var k = PropRoot(p + back * 1.3f * size + Random.insideUnitSphere * 0.6f * size, size * U.R(0.4f, 0.6f)); Kernel(k); AddProp(k, U.R(1.2f, 1.8f), false, Random.insideUnitSphere * 3f * size); }
                    fx.Puff(p + back * 1.6f * size, DB.Hex(0xffe45c), 0.3f * size, 0.5f, null, 0.8f);
                    return true;
                case "trail_piggy":
                    if (U.Chance(0.18f) && cosProps.Count < 300) { var c = PropRoot(p + back * 1.4f * size + Random.insideUnitSphere * 0.6f * size, size * 0.6f); Coin(c); c.rotation = Random.rotation; AddProp(c, U.R(1f, 1.6f), false, Random.insideUnitSphere * 2f * size); }
                    if (U.Chance(0.5f)) fx.Puff(p + Random.insideUnitSphere * 1.2f * size, Color.white, 0.12f * size, 0.5f, null, 0.5f);
                    return true;
                case "trail_teddy":
                    if (U.Chance(0.15f) && cosProps.Count < 300) { var h = PropRoot(p + back * 1.5f * size + Random.insideUnitSphere * 0.8f * size, size * U.R(0.3f, 0.5f)); Heart(h, U.Chance(0.6f) ? DB.Hex(0xff6a9a) : DB.Hex(0xc8a0ff)); if (cam != null) h.rotation = Quaternion.LookRotation(h.position - cam.transform.position); AddProp(h, U.R(0.9f, 1.4f), true, Vector3.up * size, false); }
                    fx.Puff(p + back * 1.4f * size + Random.insideUnitSphere * 0.5f * size, Color.white, 0.4f * size, 0.9f, null, 1f);
                    return true;
                case "trail_trophy":
                    fx.Puff(p + back * 1.2f * size, DB.Hex(0xfff6c0), 0.6f * size, 0.9f, null, 1f);
                    for (int i = 0; i < 2; i++) fx.Puff(p + Random.insideUnitSphere * 1.8f * size, U.Chance(0.5f) ? Color.white : DB.Hex(0xffd84a), 0.16f * size, U.R(0.6f, 1.2f), Random.insideUnitSphere * size, 0.2f);
                    return true;
            }
            return false;
        }

        bool Impact2(string id, Vector3 at, float size)
        {
            Vector3 up = Vector3.up;
            bool real = size >= 1f;
            switch (id)
            {
                case "trail_chicken":
                    FxDebris(at + up * 1.5f * size, size, 22, 8f, 2.6f, d => Feather(d, U.Chance(0.8f) ? Color.white : DB.Hex(0xffe27a)), 1f, false);
                    for (int i = 0; i < 14; i++) fx.Puff(at + up * size, DB.Hex(0xfff6e8), U.R(0.7f, 1.3f) * size, U.R(0.6f, 1.1f), new Vector3(U.R(-5, 5), U.R(2, 6), U.R(-5, 5)) * size, 1f);
                    { var tx = PopText("꽥!", at + up * 6.5f * size, DB.Hex(0xffd23c), size * 2f); AddProp(tx, 1.4f, true, up * 1.5f * size, false); }
                    FxPop("trail_chicken", at + up * 3f * size, size * 1.6f, 1.3f, up * 3f * size);
                    if (real) Snd.Tone(700f, 0.2f, 2, 0.4f, -400f);
                    return true;
                case "trail_donut":
                    {
                        // 분홍 크림 철퍽 (바닥 얼룩 + 사방 크림 방울) + 도넛 조각
                        var splat = PropRoot(at + up * 0.1f * size, size);
                        for (int i = 0; i < 9; i++) { float ag = i * 40f * Mathf.Deg2Rad; Toon.Prim(PrimitiveType.Sphere, splat, new Vector3(Mathf.Cos(ag) * 2.6f, 0, Mathf.Sin(ag) * 2.6f), new Vector3(1.4f, 0.2f, 1.4f), DB.Hex(0xff8ab8), 0.02f); }
                        Toon.Prim(PrimitiveType.Cylinder, splat, Vector3.zero, new Vector3(5f, 0.08f, 5f), DB.Hex(0xff8ab8), 0.02f);
                        AddProp(splat, 2.6f, true, Vector3.zero, false);
                        for (int i = 0; i < 40; i++) fx.Puff(at + up * size, U.Chance(0.7f) ? DB.Hex(0xff8ab8) : DB.Hex(0xffd0e4), U.R(0.3f, 0.6f) * size, U.R(0.8f, 1.4f), new Vector3(U.R(-1, 1), U.R(0.6f, 1.6f), U.R(-1, 1)) * 9f * size, 0.3f);
                        FxDebris(at + up * size, size, 10, 8f, 2f, d => Toon.Prim(PrimitiveType.Sphere, d, Vector3.zero, new Vector3(0.6f, 0.45f, 0.5f), DB.Hex(0xe8b070), 0.02f));
                        FxDebris(at + up * size, size, 24, 10f, 1.8f, d => Toon.Prim(PrimitiveType.Capsule, d, Vector3.zero, new Vector3(0.1f, 0.2f, 0.1f), U.Pick(new[] { DB.Hex(0xff4d6d), DB.Hex(0x5ab0ff), DB.Hex(0xffd23c), DB.Hex(0x6ee36a) }), 0f));
                        if (real) Snd.Tone(160f, 0.25f, 0, 0.5f, -80f);
                        return true;
                    }
                case "trail_lantern":
                    for (int i = 0; i < 40; i++)
                    {
                        float ag = i / 40f * Mathf.PI * 2f, el = U.R(-0.3f, 1f);
                        Vector3 v = new Vector3(Mathf.Cos(ag), el, Mathf.Sin(ag)).normalized * 14f * size;
                        fx.Puff(at + up * 5f * size, i % 3 == 0 ? DB.Hex(0xff5a3a) : DB.Hex(0xffd84a), 0.35f * size, U.R(0.9f, 1.4f), v, 0.2f);
                    }
                    FxDebris(at + up * 4f * size, size, 14, 6f, 2.4f, d => Toon.Prim(PrimitiveType.Cube, d, Vector3.zero, new Vector3(0.5f, 0.03f, 0.35f), DB.Hex(0xe8303a), 0.01f));
                    FxRing(at + up * 5f * size, size, DB.Hex(0xffd84a), 0.7f, 0f, 9f, 0.1f);
                    if (real) LightFlash(at + up * 5f, DB.Hex(0xffc93c), 6f, 30f, 0.5f);
                    if (real) Snd.Tone(880f, 0.3f, 0, 0.4f, 500f);
                    return true;
                case "trail_snow":
                    for (int i = 0; i < 26; i++) fx.Puff(at + up * size, U.Chance(0.7f) ? Color.white : DB.Hex(0xd8f4ff), U.R(0.8f, 1.6f) * size, U.R(0.8f, 1.5f), new Vector3(U.R(-6, 6), U.R(2, 8), U.R(-6, 6)) * size, 1.2f);
                    FxDebris(at + up * size, size, 16, 10f, 1.8f, d => CosBuild.MeshObj(Geo.Lathe("fx_ice", new[] { new Vector2(0.2f, 0f), new Vector2(0f, 0.6f) }, 5), d, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xbfeeff), 0.02f, DB.Hex(0x305068)));
                    FxDebris(at + up * 3f * size, size, 10, 4f, 2.4f, d => CosBuild.MeshObj(Geo.Slab("fx_flake", Geo.StarPts(6, 1f, 0.35f), 0.12f), d, Vector3.zero, Vector3.zero, Vector3.one * 0.5f, Color.white, 0.02f, DB.Hex(0x406080)), 1f, false);
                    FxDisc(at, size, Color.white, 3.4f, 2.6f);
                    if (real) Snd.Tone(300f, 0.25f, 3, 0.4f, -150f);
                    return true;
                case "trail_popcorn":
                    FxDebris(at + up * 1.5f * size, size, 36, 10f, 2.4f, d => Kernel(d), 1f);
                    for (int i = 0; i < 20; i++) fx.Puff(at + up * size, DB.Hex(0xfff6d8), U.R(0.5f, 1f) * size, U.R(0.5f, 0.9f), new Vector3(U.R(-6, 6), U.R(3, 9), U.R(-6, 6)) * size, 0.8f);
                    { var tx = PopText("POP!", at + up * 6.5f * size, DB.Hex(0xe8303a), size * 2f); AddProp(tx, 1.4f, true, up * 1.5f * size, false); }
                    FxPop("trail_popcorn", at + up * 2.5f * size, size * 1.5f, 1.2f, up * 3f * size);
                    if (real) for (int i = 0; i < 3; i++) Snd.Tone(900f + i * 200f, 0.08f, 1, 0.3f, -300f);
                    return true;
                case "trail_piggy":
                    FxDebris(at + up * 1.5f * size, size, 30, 9f, 2.6f, d => { Coin(d); d.rotation = Random.rotation; }, 1f);
                    FxDebris(at + up * 1.5f * size, size, 12, 8f, 2f, d => CosBuild.MeshObj(Geo.Slab("fx_shard", new System.Collections.Generic.List<Vector2> { new Vector2(-0.3f, 0f), new Vector2(0.35f, 0.05f), new Vector2(0f, 0.45f) }, 0.08f), d, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xffa8c4), 0.02f));
                    { var tx = PopText("$$$", at + up * 6.5f * size, DB.Hex(0xffc93c), size * 2f); AddProp(tx, 1.6f, true, up * 1.5f * size, false); }
                    if (real) for (int i = 0; i < 4; i++) Snd.Tone(1200f + i * 150f, 0.07f, 3, 0.3f, 200f);
                    return true;
                case "trail_teddy":
                    for (int i = 0; i < 30; i++) fx.Puff(at + up * size, Color.white, U.R(0.7f, 1.4f) * size, U.R(0.9f, 1.6f), new Vector3(U.R(-5, 5), U.R(2, 7), U.R(-5, 5)) * size, 1.4f);
                    FxDebris(at + up * 2f * size, size, 14, 6f, 2.2f, d => Heart(d, U.Chance(0.6f) ? DB.Hex(0xff6a9a) : DB.Hex(0xc8a0ff)), 0.6f, false);
                    FxPop("trail_teddy", at + up * 3.5f * size, size * 1.4f, 1.6f, up * 2f * size);
                    if (real) Snd.Tone(500f, 0.3f, 0, 0.4f, 200f);
                    return true;
                case "trail_trophy":
                    {
                        var st = PropRoot(at + up * 5f * size, size * 2.4f);
                        CosBuild.MeshObj(Geo.Slab("fx_bigstar", Geo.StarPts(5, 1f, 0.45f), 0.3f), st, Vector3.zero, Vector3.zero, Vector3.one, DB.Hex(0xffd84a), 0.02f, DB.Hex(0xa07a20));
                        if (cam != null) st.rotation = Quaternion.LookRotation(st.position - cam.transform.position);
                        AddProp(st, 1.8f, true, up * size, false);
                        for (int i = 0; i < 24; i++)
                        {
                            float ag = i / 24f * 360f;
                            var ray = PropRoot(at + up * 5f * size, size);
                            Toon.Prim(PrimitiveType.Capsule, ray, new Vector3(0, 3.2f, 0), new Vector3(0.25f, 1.4f, 0.25f), DB.Hex(0xfff2a0), 0f, DB.Hex(0xffd84a));
                            if (cam != null) ray.rotation = Quaternion.LookRotation(ray.position - cam.transform.position) * Quaternion.Euler(0, 0, ag);
                            AddProp(ray, 0.9f, true, Vector3.zero, false);
                        }
                        FxRing(at + up * 0.4f * size, size * 1.5f, DB.Hex(0xffd84a), 1.2f, 0f, 14f, 0.16f);
                        FxDebris(at + up * 2f * size, size, 20, 8f, 2.4f, d => Coin(d), 0.8f);
                        FxPop("trail_trophy", at + up * 3f * size, size * 2f, 2f, up * 2f * size);
                        return true;
                    }
            }
            return false;
        }
    }
}
