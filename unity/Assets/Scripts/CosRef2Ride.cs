using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 탈것 스킨 8종 (유저 제미나이 그림 vehicles_gemini_ref.png, 2026-12-11)
    // 호버보드(판 안 "hover" 탈것 + 하프타임 경주 호버)의 겉모습만 바뀜. 성능은 그대로
    // 좌표: 앞 = +Z, 몸이 올라서는 높이 ≈ 0.2 (Game.RideLift("hover") = 0.25), 크기 ≈ 폭 2 x 길이 2.8
    public static partial class CosRef2
    {
        static void Glow(Transform t, Color c, float rx, float rz, float y = 0.02f)
        {
            P(PrimitiveType.Cylinder, t, new Vector3(0, y, 0), new Vector3(rx, 0.03f, rz), c, c * 0.8f, 0f);
        }

        static List<Vector2> Seven(float s)
        {
            // 앞(+Z)에서 보면 +X 가 왼쪽이라 x 를 뒤집어 둠 (안 그러면 7 이 거울글씨)
            var l = new List<Vector2> { new Vector2(-0.5f, 0.5f) * s, new Vector2(0.5f, 0.5f) * s, new Vector2(0.5f, 0.32f) * s, new Vector2(0.02f, -0.5f) * s, new Vector2(-0.22f, -0.5f) * s, new Vector2(0.24f, 0.3f) * s, new Vector2(-0.5f, 0.3f) * s };
            for (int i = 0; i < l.Count; i++) l[i] = new Vector2(-l[i].x, l[i].y);
            l.Reverse();
            return l;
        }

        // 그 스킨 위에 올라선 몸 높이 (기본 호버 0.25)
        public static float RideLift(string id)
        {
            switch (id)
            {
                case "ride_sled": return 0.4f;
                case "ride_donut": return 0.42f;
                case "ride_leaf": return 0.3f;
                case "ride_shark": return 0.45f;
                case "ride_carpet": return 0.3f;
                case "ride_ufo": return 0.45f;
                case "ride_duck": return 0.62f;
                case "ride_slot": return 0.55f;
            }
            return 0.25f;
        }

        public static bool Ride(string id, Transform t, Color pc)
        {
            switch (id)
            {
                case "ride_sled":
                    {
                        // 주황 채굴 호버 썰매: 둥근 차체 + 앞 보닛 전조등 + 회색 범퍼 + 바람막이 + 하늘색 분사구
                        Color o = H(0xff8a2a), oD = H(0xd8601a), gr = H(0x6a6e7c), cy = H(0x5cf0ff);
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.22f, 0), new Vector3(1.9f, 0.3f, 2.7f), o, null, 0.03f);
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.45f, 0.95f), new Vector3(1.7f, 0.35f, 0.8f), o, null, 0.03f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            P(PrimitiveType.Cube, t, new Vector3(s * 0.9f, 0.48f, -0.2f), new Vector3(0.18f, 0.3f, 1.6f), oD, null, 0.02f);
                            P(PrimitiveType.Cube, t, new Vector3(s * 1.0f, 0.2f, 0f), new Vector3(0.14f, 0.2f, 2.5f), gr, null, 0.02f);
                            Sp(t, new Vector3(s * 0.55f, 0.45f, 1.36f), new Vector3(0.32f, 0.26f, 0.12f), H(0xfff2a0), H(0xffd060), 0.01f);
                            var j = P(PrimitiveType.Cylinder, t, new Vector3(s * 0.6f, 0.3f, -1.42f), new Vector3(0.4f, 0.12f, 0.4f), gr, null, 0.02f);
                            j.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                            P(PrimitiveType.Cylinder, t, new Vector3(s * 0.6f, 0.3f, -1.5f), new Vector3(0.28f, 0.02f, 0.28f), cy, cy, 0f).transform.localRotation = Quaternion.Euler(90f, 0, 0);
                        }
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.3f, 1.4f), new Vector3(0.8f, 0.18f, 0.08f), gr, null, 0.01f);
                        var ws = P(PrimitiveType.Cube, t, new Vector3(0, 0.78f, 0.62f), new Vector3(1.2f, 0.35f, 0.04f), H(0xbff4ff), H(0x204050), 0.01f);
                        ws.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
                        Glow(t, cy, 1.5f, 2.2f);
                        return true;
                    }
                case "ride_donut":
                    {
                        // 분홍 크림 도넛 고리에 쏙 들어가 앉음
                        var d = Geo.Node(t, "donut", new Vector3(0, 0.3f, 0));
                        O(Geo.Tube("ride_donut", RingXZ(0.98f, 48), k => 0.42f, 16, false, 1f, 0.8f, true), d, Vector3.zero, Vector3.zero, H(0xe8b070), 0.03f);
                        O(Geo.Lathe("ride_icing", new[] { new Vector2(0.62f, 0.2f), new Vector2(0.8f, 0.32f), new Vector2(1.0f, 0.35f), new Vector2(1.2f, 0.3f), new Vector2(1.38f, 0.1f) }, 64,
                            (ag, r, yy) => { float wob = r > 1.3f ? 0.06f * Mathf.Sin(ag * 11f) : 0f; return new Vector3(Mathf.Cos(ag) * r, yy + wob, Mathf.Sin(ag) * r); }, false), d, Vector3.zero, Vector3.zero, H(0xff8ab8), 0.02f);
                        Color[] spr = { H(0xff4d6d), H(0x5ab0ff), H(0xffd23c), H(0x6ee36a), H(0xffffff), H(0xb27aff) };
                        for (int i = 0; i < 40; i++)
                        {
                            float ag = i * 2.4f, r = 0.75f + (i % 5) * 0.12f;
                            Rot(P(PrimitiveType.Capsule, d, new Vector3(Mathf.Cos(ag) * r, 0.33f, Mathf.Sin(ag) * r), new Vector3(0.05f, 0.09f, 0.05f), spr[i % spr.Length], null, 0f), 90f, i * 47f, 0);
                        }
                        Glow(t, H(0xff9ad0), 2.6f, 2.6f);
                        return true;
                    }
                case "ride_leaf":
                    {
                        // 커다란 초록 잎 (앞이 살짝 말려 올라감) + 잎맥 + 이슬방울
                        Color g = H(0x5ab84a), gD = H(0x3a8a34);
                        var lf = new List<Vector3>(); var tr = new List<int>();
                        int nu = 24, nv = 8; float L = 3.2f, W = 1.9f;
                        for (int i = 0; i <= nu; i++)
                            for (int j = 0; j <= nv; j++)
                            {
                                float u = i / (float)nu, v = j / (float)nv * 2f - 1f;
                                float w = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.75f)) * 0.5f * W;
                                float z = (u - 0.5f) * L, x = v * w;
                                float y = 0.25f + 0.12f * v * v + (u > 0.8f ? Mathf.Pow((u - 0.8f) / 0.2f, 2f) * 0.5f : 0f);
                                lf.Add(new Vector3(x, y, z));
                            }
                        // 윗면/아랫면을 따로 (한 면에 양쪽 삼각형을 겹치면 법선이 상쇄돼 까맣게 나옴)
                        var lb = new List<Vector3>(); var tb = new List<int>();
                        foreach (var q in lf) lb.Add(q + new Vector3(0, -0.05f, 0));
                        for (int i = 0; i < nu; i++)
                            for (int j = 0; j < nv; j++)
                            {
                                int a = i * (nv + 1) + j, b = a + 1, c = a + nv + 1, e = c + 1;
                                tr.AddRange(new[] { a, c, b, b, c, e });
                                tb.AddRange(new[] { a, b, c, b, e, c });
                            }
                        O(Geo.Make("ride_leaf_m", lf, tr), t, Vector3.zero, Vector3.zero, g, 0.03f);
                        O(Geo.Make("ride_leaf_b", lb, tb), t, Vector3.zero, Vector3.zero, gD, 0.03f);
                        var vein = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float u = i / 12f; vein.Add(new Vector3(0, 0.27f + (u > 0.8f ? Mathf.Pow((u - 0.8f) / 0.2f, 2f) * 0.5f : 0f), (u - 0.5f) * L * 0.95f)); }
                        O(Geo.Tube("ride_leaf_v", vein.ToArray(), k => 0.04f, 6), t, Vector3.zero, Vector3.zero, gD, 0f);
                        for (int s = -1; s <= 1; s += 2)
                            for (int k = 0; k < 4; k++)
                            {
                                float z0 = -1.0f + k * 0.55f;
                                O(Geo.Tube("ride_leaf_sv", new[] { new Vector3(0, 0.27f, z0), new Vector3(s * 0.45f, 0.29f, z0 + 0.3f), new Vector3(s * 0.75f, 0.34f, z0 + 0.45f) }, q => 0.025f, 5), t, Vector3.zero, Vector3.zero, gD, 0f);
                            }
                        O(Geo.Tube("ride_leaf_stem", Geo.Spline(new[] { new Vector3(0, 0.27f, -1.6f), new Vector3(0, 0.3f, -1.9f), new Vector3(0.1f, 0.45f, -2.1f) }, 4), k => 0.06f, 6), t, Vector3.zero, Vector3.zero, gD, 0.01f);
                        Vector3[] dew = { new Vector3(0.5f, 0.38f, 0.6f), new Vector3(-0.55f, 0.38f, -0.3f), new Vector3(0.3f, 0.36f, -0.9f) };
                        foreach (var d in dew) Sp(t, d, new Vector3(0.18f, 0.12f, 0.18f), H(0xd8fbff), H(0x406070), 0.01f);
                        Glow(t, H(0x9aff7a), 1.6f, 2.6f);
                        return true;
                    }
                case "ride_shark":
                    {
                        // 상어 보드: 파란 등 + 흰 배, 앞에 눈과 이빨, 뒤에 등지느러미·꼬리
                        Color bl = H(0x5a8ad8), wh = H(0xf4f8ff);
                        var b = Geo.Node(t, "shark", new Vector3(0, 0.35f, 0));
                        Sp(b, Vector3.zero, new Vector3(1.6f, 0.55f, 3.0f), bl, null, 0.03f);
                        Sp(b, new Vector3(0, -0.08f, 0.05f), new Vector3(1.45f, 0.42f, 2.8f), wh, null, 0f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(b, new Vector3(s * 0.38f, 0.1f, 1.2f), new Vector3(0.18f, 0.2f, 0.12f), Color.white, null, 0.005f);
                            Sp(b, new Vector3(s * 0.4f, 0.1f, 1.25f), new Vector3(0.1f, 0.13f, 0.06f), H(0x1a1a2a), null, 0f);
                            var pf = Geo.Node(b, "pfin", new Vector3(s * 0.75f, -0.05f, 0.3f), new Vector3(0, s * 20f, s * -25f));
                            O(Geo.Slab("shark_pfin", new List<Vector2> { new Vector2(0f, 0.2f), new Vector2(0f, -0.25f), new Vector2(s * 0.7f, -0.35f) }, 0.08f), pf, Vector3.zero, new Vector3(90f, 0, 0), bl, 0.01f);
                        }
                        // 웃는 입 + 이빨
                        var mouth = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float k = Mathf.Lerp(-1f, 1f, i / 12f); mouth.Add(new Vector3(k * 0.45f, -0.1f + k * k * 0.06f, 1.32f - k * k * 0.25f)); }
                        O(Geo.Tube("shark_mouth", mouth.ToArray(), k => 0.025f, 5), b, Vector3.zero, Vector3.zero, H(0x2a2a3a), 0f);
                        for (int i = 0; i < 6; i++) { float k = Mathf.Lerp(-0.8f, 0.8f, i / 5f); var th = O(Geo.Lathe("shark_tooth", new[] { new Vector2(0.04f, 0f), new Vector2(0f, -0.08f) }, 4), b, new Vector3(k * 0.45f, -0.09f + k * k * 0.06f, 1.33f - k * k * 0.25f), Vector3.zero, Color.white, 0f); }
                        var df = Geo.Node(b, "dfin", new Vector3(0, 0.22f, -0.75f));
                        O(Geo.Slab("shark_dfin", new List<Vector2> { new Vector2(0.35f, 0f), new Vector2(-0.35f, 0f), new Vector2(-0.45f, 0.65f), new Vector2(-0.25f, 0.5f) }, 0.1f), df, Vector3.zero, new Vector3(0, 90f, 0), bl, 0.015f);
                        var tail = Geo.Node(b, "tail", new Vector3(0, 0.05f, -1.45f));
                        O(Geo.Slab("shark_tail", new List<Vector2> { new Vector2(0f, 0f), new Vector2(-0.5f, 0.6f), new Vector2(-0.3f, 0f), new Vector2(-0.45f, -0.4f) }, 0.1f), tail, Vector3.zero, new Vector3(0, 90f, 0), bl, 0.015f);
                        CosFx.On(tail).swing = 14f; CosFx.On(tail).swingAxis = Vector3.up; CosFx.On(tail).swingSpd = 5f;
                        Glow(t, H(0x7ac8ff), 1.4f, 2.5f);
                        return true;
                    }
                case "ride_carpet":
                    {
                        // 날아다니는 양탄자: 보라 바탕 + 금 테두리 무늬 + 네 귀퉁이 금 술, 물결치듯 살짝 휨
                        Color pu = H(0x7a4ad0), gold = H(0xffc93c), teal = H(0x4ad0c8);
                        var cv = new List<Vector3>(); var ctr = new List<int>(); var cc = new List<Color>();
                        int nx = 10, nz = 14; float W = 2.0f, L = 2.8f;
                        for (int i = 0; i <= nz; i++)
                            for (int j = 0; j <= nx; j++)
                            {
                                float u = i / (float)nz, v = j / (float)nx;
                                cv.Add(new Vector3((v - 0.5f) * W, 0.22f + Mathf.Sin(u * Mathf.PI * 2f) * 0.05f, (u - 0.5f) * L));
                            }
                        for (int i = 0; i < nz; i++)
                            for (int j = 0; j < nx; j++)
                            {
                                int a = i * (nx + 1) + j, b = a + 1, c = a + nx + 1, e = c + 1;
                                ctr.AddRange(new[] { a, c, b, b, c, e });
                            }
                        // 아랫면은 정점을 따로 둬야 노멀이 서로 지워지지 않음 (안 그러면 검게 보임)
                        int cn = cv.Count, ctn = ctr.Count;
                        for (int i = 0; i < cn; i++) cv.Add(cv[i] + Vector3.down * 0.02f);
                        for (int i = 0; i < ctn; i += 3) ctr.AddRange(new[] { cn + ctr[i], cn + ctr[i + 2], cn + ctr[i + 1] });
                        O(Geo.Make("ride_carpet_m", cv, ctr), t, Vector3.zero, Vector3.zero, pu, 0.02f);
                        // 테두리·가운데 무늬 (얇은 관)
                        System.Func<float, float, Vector3> At = (x, z) => new Vector3(x, 0.245f + Mathf.Sin((z / L + 0.5f) * Mathf.PI * 2f) * 0.05f, z);
                        System.Action<float, float, Color, float, string> Rect = (hw, hl, c, r, key) =>
                        {
                            var pts = new List<Vector3>();
                            for (int i = 0; i <= 10; i++) pts.Add(At(Mathf.Lerp(-hw, hw, i / 10f), hl));
                            for (int i = 0; i <= 14; i++) pts.Add(At(hw, Mathf.Lerp(hl, -hl, i / 14f)));
                            for (int i = 0; i <= 10; i++) pts.Add(At(Mathf.Lerp(hw, -hw, i / 10f), -hl));
                            for (int i = 0; i <= 14; i++) pts.Add(At(-hw, Mathf.Lerp(-hl, hl, i / 14f)));
                            O(Geo.Tube(key, pts.ToArray(), k => r, 5, false, 1f, 0.5f, true), t, Vector3.zero, Vector3.zero, c, 0f);
                        };
                        Rect(0.92f, 1.32f, gold, 0.05f, "carpet_r1");
                        Rect(0.75f, 1.12f, teal, 0.035f, "carpet_r2");
                        var dia = new List<Vector3> { At(0, 0.6f), At(0.4f, 0), At(0, -0.6f), At(-0.4f, 0) };
                        O(Geo.Tube("carpet_dia", dia.ToArray(), k => 0.04f, 5, false, 1f, 0.5f, true), t, Vector3.zero, Vector3.zero, gold, 0f);
                        for (int sx = -1; sx <= 1; sx += 2)
                            for (int sz = -1; sz <= 1; sz += 2)
                            {
                                Vector3 c0 = At(sx * 1.0f, sz * 1.4f);
                                Sp(t, c0, Vector3.one * 0.12f, gold, null, 0.008f);
                                var ts = O(Geo.Lathe("carpet_tassel", new[] { new Vector2(0.03f, 0f), new Vector2(0.08f, -0.18f), new Vector2(0.0f, -0.22f) }, 8), t, c0 + new Vector3(sx * 0.08f, 0, sz * 0.08f), new Vector3(sz * -40f, 0, sx * 40f), gold, 0.006f);
                            }
                        Glow(t, H(0xc8a0ff), 1.6f, 2.4f);
                        return true;
                    }
                case "ride_ufo":
                    {
                        // 꼬마 UFO 접시: 은색 원반 + 알록달록 불빛 + 낮은 유리 테 + 안테나
                        Color sv = H(0xc8cce0), svD = H(0x8a90b0);
                        O(Geo.Lathe("ride_ufo", new[] { new Vector2(0.3f, -0.05f), new Vector2(1.0f, 0.08f), new Vector2(1.35f, 0.22f), new Vector2(1.0f, 0.36f), new Vector2(0.75f, 0.4f) }, 48), t, new Vector3(0, 0.05f, 0), Vector3.zero, sv, 0.03f);
                        O(Geo.Tube("ride_ufo_rim", RingXZ(1.35f, 48), k => 0.05f, 6, false, 1f, 1f, true), t, new Vector3(0, 0.27f, 0), Vector3.zero, svD, 0.01f);
                        Color[] lc = { H(0xff5a8a), H(0xffd23c), H(0x5cf0a0), H(0x5ab0ff), H(0xc06aff) };
                        for (int i = 0; i < 10; i++) { float ag = i * 36f * Mathf.Deg2Rad; Color c = lc[i % lc.Length]; var l = Sp(t, new Vector3(Mathf.Cos(ag) * 1.15f, 0.37f, Mathf.Sin(ag) * 1.15f), Vector3.one * 0.16f, c, c * 0.8f, 0.006f); CosFx.On(l).pulse = 8f; CosFx.On(l).phase = i * 0.6f; CosFx.On(l).pulseAmp = 0.2f; }
                        GlassPart(t, Geo.Lathe("ride_ufo_glass", new[] { new Vector2(0.95f, 0f), new Vector2(0.92f, 0.3f), new Vector2(0.85f, 0.45f) }, 40, null, false), new Vector3(0, 0.42f, 0), new Color(0.75f, 0.9f, 1f, 0.25f));
                        P(PrimitiveType.Cylinder, t, new Vector3(0.7f, 0.75f, -0.5f), new Vector3(0.04f, 0.3f, 0.04f), svD, null, 0.005f);
                        Sp(t, new Vector3(0.7f, 1.08f, -0.5f), Vector3.one * 0.12f, H(0xc06aff), H(0xc06aff) * 0.7f, 0.006f);
                        Glow(t, H(0x9ab0ff), 2.2f, 2.2f, -0.02f);
                        return true;
                    }
                case "ride_duck":
                    {
                        // 고무오리 보트: 노란 오리 몸통(가운데 앉는 자리) + 앞 머리·부리 + 양옆 날개
                        Color y = H(0xffd23c), yD = H(0xf0b020), bk = H(0xff8a2a);
                        O(Geo.Lathe("ride_duck_body", new[] { new Vector2(0.75f, 0.62f), new Vector2(1.05f, 0.6f), new Vector2(1.15f, 0.35f), new Vector2(1.0f, 0.05f), new Vector2(0.4f, -0.02f), new Vector2(0f, 0f) }, 40,
                            (ag, r, yy) => new Vector3(Mathf.Cos(ag) * r, yy, Mathf.Sin(ag) * r * 1.3f)), t, Vector3.zero, Vector3.zero, y, 0.03f);
                        P(PrimitiveType.Cylinder, t, new Vector3(0, 0.35f, 0), new Vector3(1.5f, 0.02f, 1.95f), yD, null, 0f);
                        // 꼬리 (뒤로 솟음)
                        Rot(O(Geo.Lathe("ride_duck_tail", new[] { new Vector2(0.35f, 0f), new Vector2(0f, 0.55f) }, 16), t, new Vector3(0, 0.45f, -1.3f), Vector3.zero, y, 0.02f), -50f, 0, 0);
                        var hd = Geo.Node(t, "head", new Vector3(0, 0.95f, 1.35f));
                        Sp(hd, Vector3.zero, Vector3.one * 0.85f, y, null, 0.025f);
                        Sp(hd, new Vector3(0, -0.08f, 0.45f), new Vector3(0.5f, 0.14f, 0.42f), bk, null, 0.015f);
                        Sp(hd, new Vector3(0, -0.16f, 0.42f), new Vector3(0.42f, 0.1f, 0.34f), H(0xe86a20), null, 0.01f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Sp(hd, new Vector3(s * 0.2f, 0.12f, 0.36f), new Vector3(0.1f, 0.13f, 0.06f), H(0x2a1a14), null, 0f);
                            Sp(hd, new Vector3(s * 0.18f, 0.15f, 0.39f), Vector3.one * 0.03f, Color.white, Color.white * 0.6f, 0f);
                            var w = Geo.Node(t, "wing", new Vector3(s * 1.12f, 0.42f, -0.1f), new Vector3(0, 0, s * -10f));
                            Sp(w, Vector3.zero, new Vector3(0.22f, 0.45f, 0.9f), yD, null, 0.015f);
                        }
                        Sp(hd, new Vector3(0.22f, 0.28f, 0.2f), new Vector3(0.12f, 0.08f, 0.12f), H(0xfff6c0), H(0x605020), 0f);
                        Glow(t, H(0xfff07a), 1.9f, 2.6f);
                        return true;
                    }
                case "ride_slot":
                    {
                        // 황금 잭팟 슬롯머신 수레: 빨강·금 상자 + 앞 777 릴 + 전구 + 옆 레버 + 금 바퀴 빛
                        Color red = H(0xd8303a), gold = H(0xffc93c), goldE = H(0x604010), cream = H(0xfff6e0);
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.3f, 0), new Vector3(1.9f, 0.45f, 2.6f), red, null, 0.03f);
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.55f, 1.0f), new Vector3(1.9f, 0.7f, 0.65f), red, null, 0.03f);
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.08f, 0), new Vector3(2.0f, 0.1f, 2.7f), gold, goldE, 0.02f);
                        P(PrimitiveType.Cube, t, new Vector3(0, 0.92f, 1.0f), new Vector3(2.0f, 0.1f, 0.75f), gold, goldE, 0.02f);
                        for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Cube, t, new Vector3(s * 0.98f, 0.5f, 0), new Vector3(0.08f, 0.1f, 2.62f), gold, goldE, 0f);
                        // 릴 창 3개 + 7
                        for (int i = -1; i <= 1; i++)
                        {
                            P(PrimitiveType.Cube, t, new Vector3(i * 0.55f, 0.55f, 1.33f), new Vector3(0.44f, 0.46f, 0.04f), cream, null, 0.01f);
                            O(Geo.Slab("ride_seven", Seven(0.3f), 0.04f), t, new Vector3(i * 0.55f, 0.55f, 1.36f), Vector3.zero, red, 0f);
                        }
                        // 전구
                        for (int i = 0; i < 9; i++) { var b = Sp(t, new Vector3(-0.88f + i * 0.22f, 0.97f, 1.36f), Vector3.one * 0.11f, H(0xfff2a0), H(0xffd060), 0f); CosFx.On(b).pulse = 10f; CosFx.On(b).phase = i * 0.4f; CosFx.On(b).pulseAmp = 0.25f; }
                        for (int i = 0; i < 10; i++) Sp(t, new Vector3(-0.98f, 0.5f, -1.2f + i * 0.27f), Vector3.one * 0.09f, H(0xfff2a0), H(0xffd060), 0f);
                        for (int i = 0; i < 10; i++) Sp(t, new Vector3(0.98f, 0.5f, -1.2f + i * 0.27f), Vector3.one * 0.09f, H(0xfff2a0), H(0xffd060), 0f);
                        // 레버
                        P(PrimitiveType.Cylinder, t, new Vector3(1.12f, 0.75f, 0.9f), new Vector3(0.06f, 0.3f, 0.06f), H(0xb8bccb), null, 0.006f);
                        Sp(t, new Vector3(1.12f, 1.08f, 0.9f), Vector3.one * 0.16f, red, null, 0.008f);
                        Glow(t, H(0xffd84a), 1.8f, 2.5f);
                        Sparkles(t, 4f, H(0xfff38a), 1.4f, 0.12f);
                        return true;
                    }
            }
            return false;
        }
    }
}
