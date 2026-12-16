using UnityEngine;

namespace Dopamin
{
    // ---------- 발사 관제실 안 전투 슬롯머신 3D (유저 제미나이 앞·옆·뒤 그림 2026-12-16) ----------
    //  원본 /mnt/project-files/ui/war_refs/machine3d_turnaround_gemini_ref.png
    //  강철 틀 + 남색 판 + 위 아치(빨간 전구, 꼭대기 작은 로켓) + 검은 화면 + 릴 3개(전투 슬롯 그림) + 빨간 발사 버튼(노란 덮개)
    //  + 오른쪽 통에 노랑검정 레버(빨간 로켓 코 손잡이) + 아래 노랑검정 띠. 앞 = -z (입구 쪽)
    //  내가 전투 슬롯을 돌리면 릴이 빨리 돌고 레버가 당겨짐 (Game.WarSpinning)
    public static partial class RoomDecor
    {
        static Material warSprite;
        static GameObject SymQuad(Transform t, string sym, Vector3 p, Quaternion r, float size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(t, false);
            g.transform.localPosition = p; g.transform.localRotation = r; g.transform.localScale = Vector3.one * size;
            var tex = Resources.Load<Texture2D>("WarUI/war_sym_" + sym);
            var sh = Shader.Find("Sprites/Default");
            if (sh == null || tex == null) { g.GetComponent<Renderer>().sharedMaterial = Toon.Mat(H(0xff5a4a), 0f); return g; }
            var m = new Material(sh) { mainTexture = tex };
            var rd = g.GetComponent<Renderer>();
            rd.sharedMaterial = m; rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static void WarSlotMachine(Ctx c, Vector3 at)
        {
            var t = new GameObject("war_slot_machine").transform;
            t.SetParent(c.t, false);
            t.localPosition = at;
            Color steel = H(0x9a9a9e), steelD = H(0x6e6e74), navy = H(0x2c3a58), navyD = H(0x202a40), black = H(0x15171e);
            Color yel = H(0xf2c230), red = H(0xe8303a), redE = H(0x6a1010);

            // 받침 + 노랑검정 띠
            B(t, new Vector3(0, 0.25f, 0), new Vector3(3.9f, 0.5f, 2.3f), steel, null, 0.02f);
            for (int k = 0; k < 9; k++) Rot(B(t, new Vector3(-1.6f + k * 0.4f, 0.27f, -1.17f), new Vector3(0.2f, 0.32f, 0.04f), k % 2 == 0 ? yel : black, null, 0f), 0, 0, 30f);
            // 아래 몸통 (앞 회색 판 + 톱니)
            B(t, new Vector3(0, 1.25f, 0.05f), new Vector3(3.2f, 1.5f, 1.9f), navy, null, 0.02f);
            B(t, new Vector3(0, 1.25f, -0.92f), new Vector3(1.8f, 0.9f, 0.06f), steelD, null, 0.012f);
            for (int s = -1; s <= 1; s += 2)
            {
                M(Geo.Slab("wgear", Geo.StarPts(10, 0.38f, 0.3f), 0.1f), t, new Vector3(s * 1.72f, 0.8f, -0.2f), new Vector3(0, 90f, 0), H(0xa08050), 0.01f);
                // 옆 파이프
                Cy(t, new Vector3(s * 1.0f, 1.0f, -1.0f), new Vector3(0.14f, 0.35f, 0.14f), steel, null, 0.01f);
            }
            // 조작대 (앞으로 튀어나온 선반) + 빨간 발사 버튼 + 노란 덮개
            Rot(B(t, new Vector3(0, 2.15f, -0.45f), new Vector3(3.7f, 0.4f, 1.6f), navyD, null, 0.02f), -6f, 0, 0);
            B(t, new Vector3(0, 2.0f, -1.25f), new Vector3(3.75f, 0.18f, 0.12f), steel, null, 0.012f);
            B(t, new Vector3(0, 2.36f, -0.85f), new Vector3(0.9f, 0.08f, 0.7f), yel, H(0x5a4010), 0.012f);
            M(Geo.Lathe("war_btn", Geo.Dome(0.32f, 0.2f, 6), 24), t, new Vector3(0, 2.4f, -0.88f), Vector3.zero, red, 0.012f, redE);
            Rot(B(t, new Vector3(0, 2.58f, -0.74f), new Vector3(0.9f, 0.4f, 0.06f), yel, H(0x5a4010), 0.01f), -25f, 0, 0); // 열린 노란 덮개
            // 위 몸통 + 양옆 강철 기둥
            B(t, new Vector3(0, 3.45f, 0.15f), new Vector3(3.2f, 2.2f, 1.6f), navy, null, 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                // 옆판은 남색, 앞·뒤 모서리와 아래는 강철 띠
                B(t, new Vector3(s * 1.66f, 2.75f, 0.1f), new Vector3(0.24f, 4.9f, 1.9f), navy, null, 0.02f);
                B(t, new Vector3(s * 1.66f, 2.75f, -0.82f), new Vector3(0.34f, 4.9f, 0.3f), steel, null, 0.015f);
                B(t, new Vector3(s * 1.66f, 2.75f, 1.0f), new Vector3(0.3f, 4.9f, 0.16f), steel, null, 0.012f);
                B(t, new Vector3(s * 1.66f, 0.62f, 0.1f), new Vector3(0.34f, 0.22f, 1.9f), steel, null, 0.012f);
                for (int k = 0; k < 8; k++) S(t, new Vector3(s * 1.66f, 0.7f + k * 0.6f, -0.86f), Vector3.one * 0.11f, steelD, null, 0.004f); // 리벳
                // 옆 둥근 통
                Rot(Cy(t, new Vector3(s * 1.9f, 3.4f, 0.1f), new Vector3(0.95f, 0.18f, 0.95f), steel, null, 0.015f), 0, 0, 90);
                Rot(Cy(t, new Vector3(s * 2.0f, 3.4f, 0.1f), new Vector3(0.55f, 0.06f, 0.55f), steelD, null, 0.01f), 0, 0, 90);
            }
            // 릴 창 (어두운 틀) + 릴 3개
            // 틀이 앞으로 나와서 릴 앞면과 맞음 (릴이 창 안에 들어간 느낌)
            B(t, new Vector3(0, 3.45f, -0.66f), new Vector3(2.6f, 1.45f, 0.04f), black, null, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                B(t, new Vector3(0, 3.45f + s * 0.8f, -0.8f), new Vector3(2.9f, 0.16f, 0.32f), steelD, null, 0.012f);
                B(t, new Vector3(s * 1.37f, 3.45f, -0.8f), new Vector3(0.16f, 1.76f, 0.32f), steelD, null, 0.012f);
            }
            for (int s = -1; s <= 1; s += 2) B(t, new Vector3(s * 0.41f, 3.45f, -0.8f), new Vector3(0.06f, 1.45f, 0.3f), steelD, null, 0.006f); // 릴 사이 칸막이
            string[] sy = WarCfg.Syms;
            var reels = new Transform[3];
            for (int r = 0; r < 3; r++)
            {
                var reel = new GameObject("war_reel").transform;
                reel.SetParent(t, false);
                reel.localPosition = new Vector3((r - 1) * 0.82f, 3.45f, -0.3f);
                Rot(Cy(reel, Vector3.zero, new Vector3(1.3f, 0.34f, 1.3f), H(0xeef2f8), null, 0.008f), 0, 0, 90);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 45f;
                    Quaternion q = Quaternion.Euler(a, 0, 0);
                    SymQuad(reel, sy[(k + r * 2) % sy.Length], q * new Vector3(0, 0, -0.66f), q, 0.5f);
                }
                reels[r] = reel;
            }
            // 위 아치: 간판 + 검은 화면 + 빨간 전구 + 꼭대기 로켓
            B(t, new Vector3(0, 5.0f, -0.05f), new Vector3(3.4f, 1.2f, 1.2f), navyD, null, 0.02f);
            Rot(Cy(t, new Vector3(0, 5.55f, -0.05f), new Vector3(3.4f, 0.6f, 1.6f), navyD, null, 0.02f), 90f, 0, 0).transform.localScale = new Vector3(3.4f, 0.6f, 1.2f);
            B(t, new Vector3(0, 5.0f, -0.67f), new Vector3(3.5f, 1.3f, 0.06f), steel, null, 0.012f);
            var screen = NoShadowG(B(t, new Vector3(0, 5.05f, -0.72f), new Vector3(2.8f, 0.85f, 0.05f), black, H(0x1a1030), 0f));
            var bulbs = new System.Collections.Generic.List<Renderer>();
            for (int k = 0; k < 16; k++)
            {
                Vector3 p;
                if (k < 6) p = new Vector3(-1.5f + k * 0.6f, 4.38f, -0.74f);
                else if (k < 8) p = new Vector3(k == 6 ? 1.6f : -1.6f, 4.9f, -0.74f);
                else { float a = Mathf.Lerp(160f, 20f, (k - 8) / 7f) * Mathf.Deg2Rad; p = new Vector3(Mathf.Cos(a) * 1.6f, 5.5f + Mathf.Sin(a) * 0.55f, -0.74f); }
                bulbs.Add(S(t, p, Vector3.one * 0.17f, red, redE, 0.004f).GetComponent<Renderer>());
            }
            var rk = new GameObject("war_rocket").transform; rk.SetParent(t, false); rk.localPosition = new Vector3(0, 6.05f, -0.1f); rk.localScale = Vector3.one * 0.38f;
            M(Geo.Lathe("rocket_body", new[] { new Vector2(0.45f, 0f), new Vector2(0.55f, 0.8f), new Vector2(0.5f, 2f), new Vector2(0.3f, 2.6f), new Vector2(0f, 2.9f) }, 20), rk, Vector3.zero, Vector3.zero, H(0xfaf2e8), 0.015f, H(0x4a4038));
            M(Geo.Lathe("rocket_nose", new[] { new Vector2(0.42f, 0f), new Vector2(0.3f, 0.4f), new Vector2(0f, 0.72f) }, 20), rk, new Vector3(0, 2.2f, 0), Vector3.zero, H(0xe0603a), 0.012f, H(0x5a2010));
            S(rk, new Vector3(0, 1.5f, -0.48f), new Vector3(0.45f, 0.45f, 0.1f), H(0x6ad0e8), H(0x2a6a7a), 0.008f);
            for (int s = -1; s <= 1; s += 2) Rot(B(rk, new Vector3(s * 0.6f, 0.4f, 0), new Vector3(0.45f, 0.9f, 0.12f), H(0xe0603a), H(0x5a2010), 0.01f), 0, 0, s * 18f);

            // 레버 (오른쪽 통): 노랑검정 막대 + 빨간 로켓 코 손잡이
            var lever = new GameObject("war_lever").transform;
            lever.SetParent(t, false);
            lever.localPosition = new Vector3(2.15f, 3.4f, 0.1f);
            for (int k = 0; k < 6; k++) Cy(lever, new Vector3(0, 0.2f + k * 0.26f, 0), new Vector3(0.16f, 0.13f, 0.16f), k % 2 == 0 ? yel : black, null, 0.008f);
            M(Geo.Lathe("war_knob", new[] { new Vector2(0.16f, 0f), new Vector2(0.24f, 0.18f), new Vector2(0.2f, 0.42f), new Vector2(0f, 0.6f) }, 18), lever, new Vector3(0, 1.75f, 0), Vector3.zero, red, 0.012f, redE);

            // 뒤 판 통풍구 + 바닥 케이블
            for (int k = 0; k < 4; k++) B(t, new Vector3(-0.8f, 3.9f - k * 0.18f, 0.97f), new Vector3(0.8f, 0.06f, 0.04f), steelD, null, 0f);
            PointLight(t, new Vector3(0, 4.6f, -1.8f), H(0xff5040), 6f, 0.9f, c.anim, 0.3f);
            Coll(c, at.x, at.z, 2.3f);

            // 움직임: 평소엔 가끔 한 바퀴, 내가 돌리면 빨리 돌고 레버 당김. 전구는 돌아가며 깜빡
            var reelAng = new float[3]; float lastSpin = -9f; bool wasSpin = false;
            var on = Toon.Mat(H(0xff6a5a), 0.004f, H(0xff3020)); var off = bulbs[0].sharedMaterial;
            c.anim.Add(T =>
            {
                if (t == null) return;
                var g = Game.I;
                bool spin = g != null && g.WarSpinning;
                if (spin && !wasSpin) lastSpin = T;
                wasSpin = spin;
                for (int r = 0; r < 3; r++)
                {
                    if (reels[r] == null) continue;
                    float spd = spin ? 900f - r * 120f : (Mathf.Repeat(T * 0.2f + r * 0.13f, 1f) < 0.12f ? 360f : 0f);
                    reelAng[r] += spd * Time.deltaTime;
                    if (spd == 0f) reelAng[r] = Mathf.MoveTowards(reelAng[r], Mathf.Round(reelAng[r] / 45f) * 45f, 200f * Time.deltaTime);
                    reels[r].localRotation = Quaternion.Euler(reelAng[r], 0, 0);
                }
                float pk = T - lastSpin;
                float th = pk < 0.2f ? Mathf.SmoothStep(0f, 70f, pk / 0.2f) : pk < 0.8f ? Mathf.Lerp(70f, 0f, (pk - 0.2f) / 0.6f) : 0f;
                if (lever != null) lever.localRotation = Quaternion.Euler(th, 0, 0);
                int n = bulbs.Count;
                for (int k = 0; k < n; k++)
                    if (bulbs[k] != null) bulbs[k].sharedMaterial = ((k + (int)(T * (spin ? 14f : 4f))) % (spin ? 2 : 4) == 0) ? on : off;
            });
        }

        static GameObject NoShadowG(GameObject g) { NoShadow(g); return g; }
    }
}
