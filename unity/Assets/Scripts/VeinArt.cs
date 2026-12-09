using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 노천 광맥 (그림: /mnt/project-files/map/region_refs/vein_region_gemini_ref.png) ----------
    // 계단처럼 깎인 보랏빛 바위 절벽, 절벽을 타고 흘러내리는 금 줄기, 나무 버팀목 갱도 입구와 랜턴,
    // 굽은 레일 위 금 실은 광차, 나무 비계, 상자, 큰 금빛·에메랄드 결정, 주황 모래 바닥.
    // 소품은 전부 PropBatch 한 메시(+금 줄기 띠 메시 하나)라 가벼움.
    public partial class Game
    {
        static readonly Color VWood = new Color(0.72f, 0.5f, 0.32f), VWoodD = new Color(0.55f, 0.36f, 0.22f), VMetal = new Color(0.55f, 0.56f, 0.62f);
        static readonly Color VRock = new Color(0.69f, 0.52f, 0.56f), VRockD = new Color(0.56f, 0.41f, 0.47f), VGold = new Color(1f, 0.78f, 0.2f), VGoldL = new Color(1f, 0.89f, 0.45f);
        static readonly Color VEme = new Color(0.25f, 0.88f, 0.5f), VYel = new Color(1f, 0.82f, 0.24f);

        // 가장 가파른 쪽으로 따라 내려가는 길 (금 줄기)
        static List<Vector2> DownPath(float x, float z, int max = 60, float step = 0.5f)
        {
            var L = new List<Vector2> { new Vector2(x, z) };
            for (int i = 0; i < max; i++)
            {
                float gx = U.H(x + 0.5f, z) - U.H(x - 0.5f, z), gz = U.H(x, z + 0.5f) - U.H(x, z - 0.5f);
                float l = Mathf.Sqrt(gx * gx + gz * gz);
                if (l < 0.08f) break; // 평평해지면 멈춤
                x -= gx / l * step; z -= gz / l * step;
                L.Add(new Vector2(x, z));
            }
            return L;
        }

        static float Steep(float x, float z)
        {
            float gx = U.H(x + 0.5f, z) - U.H(x - 0.5f, z), gz = U.H(x, z + 0.5f) - U.H(x, z - 0.5f);
            return Mathf.Sqrt(gx * gx + gz * gz);
        }

        // 두 점을 잇는 각목
        static void PBeam(PropBatch B, Vector3 a, Vector3 b, float th, Color c)
        {
            Vector3 d = b - a; float hz = Mathf.Sqrt(d.x * d.x + d.z * d.z), len = d.magnitude;
            var q = Quaternion.Euler(-Mathf.Atan2(d.y, hz) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            B.Add("cube", (a + b) * 0.5f, q, new Vector3(th, th, len), c);
        }

        static void PLantern(PropBatch B, Vector3 p, Quaternion q)
        {
            B.Add("cube", p + Vector3.up * 0.42f, q, new Vector3(0.08f, 0.3f, 0.08f), new Color(0.25f, 0.2f, 0.18f));  // 고리
            B.Add("cube", p + Vector3.up * 0.25f, q, new Vector3(0.46f, 0.1f, 0.46f), new Color(0.3f, 0.22f, 0.18f));  // 뚜껑
            B.Add("cube", p, q, new Vector3(0.34f, 0.42f, 0.34f), new Color(1f, 0.86f, 0.4f), 0.9f);                  // 빛
            B.Add("cube", p - Vector3.up * 0.25f, q, new Vector3(0.42f, 0.08f, 0.42f), new Color(0.3f, 0.22f, 0.18f)); // 받침
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2)
                    B.Add("cube", p + q * new Vector3(s * 0.18f, 0, f * 0.18f), q, new Vector3(0.05f, 0.44f, 0.05f), new Color(0.3f, 0.22f, 0.18f)); // 창살
        }

        static void PCrate(PropBatch B, Vector3 p, Quaternion q, float s)
        {
            B.Add("cube", p + Vector3.up * s * 0.5f, q, Vector3.one * s, VWood);
            for (int k = -1; k <= 1; k += 2)
            {
                B.Add("cube", p + q * new Vector3(0, s * 0.5f + k * s * 0.42f, 0), q, new Vector3(s * 1.04f, s * 0.12f, s * 1.04f), VWoodD); // 테두리
                B.Add("cube", p + q * new Vector3(k * s * 0.42f, s * 0.5f, 0), q, new Vector3(s * 0.12f, s * 1.02f, s * 1.04f), VWoodD);
            }
        }

        static void PCart(PropBatch B, Vector3 p, Quaternion q, System.Random rnd)
        {
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            Vector3 c = p + Vector3.up * 0.85f;
            B.Add("cube", c, q, new Vector3(1.3f, 0.75f, 1.8f), VWood);                             // 몸통
            B.Add("cube", c + q * new Vector3(0, -0.3f, 0), q, new Vector3(1.1f, 0.2f, 1.6f), VWoodD);
            for (int k = -1; k <= 1; k += 2)
            {
                B.Add("cube", c + q * new Vector3(0, 0, k * 0.55f), q, new Vector3(1.36f, 0.8f, 0.1f), VMetal);  // 쇠 띠
                B.Add("cube", c + q * new Vector3(0, 0.36f, k * 0.86f), q, new Vector3(1.4f, 0.1f, 0.12f), VMetal);
            }
            for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2)
                    B.Add("cyl", p + q * new Vector3(s * 0.62f, 0.32f, f * 0.55f), q * Quaternion.Euler(0, 0, 90), new Vector3(0.55f, 0.07f, 0.55f), new Color(0.24f, 0.24f, 0.28f));
            for (int k = 0; k < 9; k++) // 금 더미
                B.Add("rock" + (k % 6), c + q * new Vector3(R(-0.42f, 0.42f), 0.42f + R(0f, 0.22f), R(-0.65f, 0.65f)), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(0.38f, 0.6f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.35f);
        }

        // 레일 (점 목록을 따라 침목 + 쇠 레일 두 줄)
        static void PRail(PropBatch B, List<Vector3> pts)
        {
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 d = pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)];
                var q = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
                B.Add("cube", pts[i] + Vector3.up * 0.05f, q, new Vector3(1.8f, 0.12f, 0.34f), VWoodD);
                if (i == 0) continue;
                Vector3 dp = pts[i] - pts[i - 1]; var qp = Quaternion.Euler(0, Mathf.Atan2(dp.x, dp.z) * Mathf.Rad2Deg, 0);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = pts[i - 1] + qp * new Vector3(s * 0.6f, 0.17f, 0), b = pts[i] + qp * new Vector3(s * 0.6f, 0.17f, 0);
                    PBeam(B, a, b + (b - a).normalized * 0.04f, 0.12f, VMetal);
                }
            }
        }

        // 계단처럼 납작하고 각진 바위 (그림의 절벽 블록)
        static void PBlock(PropBatch B, Vector3 p, float s, float yaw, System.Random rnd)
        {
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            Color c = Color.Lerp(VRock, VRockD, R(0, 1));
            B.Add("rock" + rnd.Next(6), p + Vector3.up * s * 0.25f, Quaternion.Euler(R(-4, 4), yaw, R(-4, 4)), new Vector3(s * 1.5f, s * 0.75f, s * 1.25f), c);
            if (R(0, 1) < 0.6f) B.Add("rock" + rnd.Next(6), p + Quaternion.Euler(0, yaw, 0) * new Vector3(s * R(-0.4f, 0.4f), s * 0.7f, s * R(-0.3f, 0.3f)), Quaternion.Euler(R(-4, 4), yaw + R(-20, 20), R(-4, 4)), new Vector3(s * 0.95f, s * 0.5f, s * 0.85f), Color.Lerp(c, Color.white, 0.08f));
        }

        // 금 줄기 양옆에 금덩이 + 끝에 금 더미
        static void PGoldEdge(PropBatch B, List<Vector2> path, System.Random rnd)
        {
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 1; i < path.Count - 1; i += 2)
            {
                Vector2 d = (path[i + 1] - path[i - 1]).normalized, sd = new Vector2(-d.y, d.x);
                if (R(0, 1) < 0.5f) { Vector2 m = path[i] + sd * R(-0.35f, 0.35f); float ms = R(0.3f, 0.5f); B.Add("rock" + rnd.Next(6), U.OnGround(m.x, m.y, 0.12f), Quaternion.Euler(R(0, 360), R(0, 360), 0), new Vector3(ms * 1.3f, ms * 0.55f, ms * 1.2f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.3f); } // 줄기 위 금덩이
                for (int s = -1; s <= 1; s += 2)
                {
                    if (R(0, 1) < 0.45f) continue;
                    Vector2 q = path[i] + sd * s * R(0.75f, 1.2f);
                    float sc = R(0.3f, 0.6f);
                    B.Add("rock" + rnd.Next(6), U.OnGround(q.x, q.y, sc * 0.1f), Quaternion.Euler(R(0, 360), R(0, 360), 0), new Vector3(sc * 1.2f, sc * 0.8f, sc * 1.1f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.3f);
                }
            }
            Vector2 e = path[path.Count - 1];
            for (int k = 0; k < 10; k++)
            {
                float sc = R(0.35f, 0.75f);
                B.Add("rock" + rnd.Next(6), U.OnGround(e.x + R(-1.3f, 1.3f), e.y + R(-1.3f, 1.3f), sc * 0.15f), Quaternion.Euler(R(0, 360), R(0, 360), 0), new Vector3(sc * 1.2f, sc * 0.85f, sc * 1.1f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.3f);
            }
        }

        void GoldStreams(Transform t, List<List<Vector2>> paths, string name)
        {
            Ribbon(t, name, paths, 0.62f, new[] { RHex(0xc98a1c), RHex(0xe9a826), RHex(0xffc838), RHex(0xffe486) }, new[] { 0.08f, 0.18f, 0.3f, 0.45f }, 0.16f);
        }

        // 탐사지점 가운데: 갱도 입구 (GameSpots.BuildVein 에서 부름). origin/yaw = 지점 위치, +Z가 마을 쪽
        void BuildVeinSpot(Vector3 origin, float yawDeg)
        {
            var rnd = new System.Random(4646);
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            var Q0 = Quaternion.Euler(0, yawDeg, 0);
            System.Func<float, float, Vector2> L2 = (lx, lz) => { Vector3 w = origin + Q0 * new Vector3(lx, 0, lz); return new Vector2(w.x, w.z); };
            System.Func<float, float, float, Vector3> P = (lx, lz, up) => { Vector2 w = L2(lx, lz); return U.OnGround(w.x, w.y, up); };
            System.Func<float, Quaternion> Q = yl => Quaternion.Euler(0, yawDeg + yl, 0);
            var root = NewGroup("VeinSpotProps");
            var B = new PropBatch();

            // 갱도 입구: 어두운 굴 + 둘레 바위 + 나무 버팀목
            float yb = P(0, -7.6f, 0).y;
            System.Func<float, float, float, Vector3> M = (lx, y, lz) => { Vector2 w = L2(lx, lz); return new Vector3(w.x, yb + y, w.y); };
            B.Add("cube", M(0, 1.7f, -9.4f), Q(0), new Vector3(3.5f, 3.4f, 3.0f), new Color(0.11f, 0.06f, 0.09f));                 // 굴 안쪽 어둠
            for (int k = 0; k < 5; k++) B.Add("rock" + (k % 6), M(R(-1.1f, 1.1f), 0.2f, -8.9f - R(0, 0.8f)), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(0.35f, 0.55f), VGold, 0.55f); // 굴 속 금빛
            for (int s = -1; s <= 1; s += 2)
            {
                B.Add("rock" + (s < 0 ? 1 : 4), M(s * 3.3f, 1.4f, -9.0f), Q(R(-20, 20)), new Vector3(2.6f, 3.6f, 2.8f), VRock);           // 옆 바위
                B.Add("rock" + (s < 0 ? 2 : 5), M(s * 4.6f, 0.8f, -8.2f), Q(R(0, 360)), new Vector3(2.2f, 2.0f, 2.2f), VRockD);
            }
            B.Add("rock3", M(0, 4.6f, -9.4f), Q(0), new Vector3(7.5f, 2.4f, 3.6f), VRock);                                               // 위 바위
            for (int s = -1; s <= 1; s += 2)
            {
                B.Add("cube", M(s * 1.85f, 1.8f, -7.9f), Q(0), new Vector3(0.45f, 3.6f, 0.45f), VWood);                                  // 기둥
                B.Add("cube", M(s * 1.85f, 0.15f, -7.9f), Q(0), new Vector3(0.6f, 0.3f, 0.6f), VWoodD);
                PBeam(B, M(s * 1.85f, 2.7f, -7.75f), M(s * 0.95f, 3.45f, -7.75f), 0.24f, VWoodD);                                       // 버팀 사선
                B.Add("cube", M(s * 1.85f, 3.62f, -7.62f), Q(0), new Vector3(0.5f, 0.42f, 0.06f), VMetal);                              // 쇠 판
                // 랜턴 팔 + 랜턴
                B.Add("cube", M(s * 2.35f, 3.1f, -7.6f), Q(0), new Vector3(0.9f, 0.12f, 0.12f), VWoodD);
                PLantern(B, M(s * 2.7f, 2.45f, -7.6f), Q(0));
            }
            B.Add("cube", M(0, 3.75f, -7.9f), Q(0), new Vector3(5.2f, 0.55f, 0.6f), VWood);                                              // 윗 들보
            B.Add("cube", M(0, 4.15f, -8.15f), Q(0), new Vector3(4.6f, 0.32f, 0.5f), VWoodD);
            for (int s = -1; s <= 1; s += 2) B.Add("cube", M(s * 2.3f, 3.75f, -7.58f), Q(0), new Vector3(0.12f, 0.12f, 0.08f), new Color(0.3f, 0.3f, 0.34f)); // 못
            colls.Add(new Vector3(L2(-3.6f, -8.6f).x, L2(-3.6f, -8.6f).y, 1.9f));
            colls.Add(new Vector3(L2(3.6f, -8.6f).x, L2(3.6f, -8.6f).y, 1.9f));

            // 굽은 레일: 갱도에서 나와 오른쪽으로 휘어짐
            var rail = new List<Vector3>();
            for (float z = -8.4f; z < -3f; z += 0.75f) rail.Add(P(0, z, 0));
            for (float a = 0f; a <= 1.25f; a += 0.11f) rail.Add(P(7f - 7f * Mathf.Cos(a), -3f + 7f * Mathf.Sin(a), 0));
            PRail(B, rail);
            {
                float a = 0.55f; Vector2 c = L2(7f - 7f * Mathf.Cos(a), -3f + 7f * Mathf.Sin(a));
                PCart(B, U.OnGround(c.x, c.y), Q(Mathf.Atan2(Mathf.Sin(a), Mathf.Cos(a)) * Mathf.Rad2Deg), rnd);
                colls.Add(new Vector3(c.x, c.y, 1.1f));
            }

            // 왼쪽 나무 비계 (위에 금 더미와 상자)
            {
                float bx = -6.4f, bz = -6.2f, hh = 2.6f; float y0 = P(bx, bz, 0).y;
                System.Func<float, float, float, Vector3> S = (lx, y, lz) => { Vector2 w = L2(bx + lx, bz + lz); return new Vector3(w.x, y0 + y, w.y); };
                for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2)
                        B.Add("cube", S(s * 1.4f, hh * 0.5f, f * 1.05f), Q(0), new Vector3(0.3f, hh, 0.3f), VWood);
                B.Add("cube", S(0, hh + 0.1f, 0), Q(0), new Vector3(3.3f, 0.2f, 2.6f), VWood);
                for (int k = -2; k <= 2; k++) B.Add("cube", S(k * 0.62f, hh + 0.22f, 0), Q(0), new Vector3(0.06f, 0.04f, 2.6f), VWoodD); // 판자 틈
                B.Add("cube", S(0, hh + 0.9f, -1.05f), Q(0), new Vector3(3.2f, 0.16f, 0.16f), VWoodD);                                     // 난간
                for (int s = -1; s <= 1; s += 2) B.Add("cube", S(s * 1.4f, hh + 0.5f, -1.05f), Q(0), new Vector3(0.18f, 0.9f, 0.18f), VWoodD);
                PBeam(B, S(-1.4f, 0.2f, 1.05f), S(1.4f, hh - 0.1f, 1.05f), 0.18f, VWoodD);                                                // X 버팀
                PBeam(B, S(1.4f, 0.2f, 1.05f), S(-1.4f, hh - 0.1f, 1.05f), 0.18f, VWoodD);
                for (int k = 0; k < 8; k++) B.Add("rock" + (k % 6), S(R(-1.1f, 0.4f), hh + 0.35f + R(0, 0.25f), R(-0.7f, 0.7f)), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(0.35f, 0.6f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.35f);
                PCrate(B, S(1.0f, hh + 0.2f, 0.2f), Q(10), 0.8f);
                colls.Add(new Vector3(L2(bx, bz).x, L2(bx, bz).y, 1.8f));
            }
            // 상자·나무통
            PCrate(B, P(-3.4f, -5.0f, 0), Q(8), 1.0f); PCrate(B, P(-3.4f, -5.0f, 1.0f), Q(-12), 0.75f); PCrate(B, P(-4.5f, -3.9f, 0), Q(30), 0.8f);
            colls.Add(new Vector3(L2(-3.8f, -4.6f).x, L2(-3.8f, -4.6f).y, 1.0f));
            {
                Vector3 bp = P(3.4f, -6.0f, 0);
                B.Add("cyl", bp + Vector3.up * 0.55f, Q(0), new Vector3(0.9f, 0.55f, 0.9f), VWood);
                for (int k = -1; k <= 1; k += 2) B.Add("cyl", bp + Vector3.up * (0.55f + k * 0.32f), Q(0), new Vector3(0.95f, 0.06f, 0.95f), VMetal);
                for (int k = 0; k < 4; k++) B.Add("rock" + k, bp + new Vector3(R(-0.2f, 0.2f), 1.15f, R(-0.2f, 0.2f)), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(0.3f, 0.42f), VGold, 0.35f);
                colls.Add(new Vector3(bp.x, bp.z, 0.6f));
            }
            // 오른쪽 나무 울타리
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = P(6.2f + k * 0.5f, -1.5f + k * 1.6f, 0), b = P(6.7f + k * 0.5f, 0.1f + k * 1.6f, 0);
                B.Add("cube", a + Vector3.up * 0.6f, Q(0), new Vector3(0.24f, 1.2f, 0.24f), VWood);
                if (k < 3) { PBeam(B, a + Vector3.up * 0.95f, b + Vector3.up * 0.95f, 0.14f, VWoodD); PBeam(B, a + Vector3.up * 0.5f, b + Vector3.up * 0.5f, 0.14f, VWoodD); }
            }

            // 결정: 큰 금빛 결정, 에메랄드 무리 (절벽 턱과 바닥)
            System.Func<float, float, float> RR2 = R;
            PCrystals(B, P(-8.2f, 1.0f, 0), 2.6f, VYel, 0.45f, 6, RR2);
            PCrystals(B, P(-7.0f, 2.6f, 0), 1.4f, VEme, 0.35f, 5, RR2);
            PCrystals(B, P(8.4f, -6.0f, 0), 1.8f, VYel, 0.45f, 5, RR2);
            PCrystals(B, P(-4.6f, -10.2f, 0), 1.6f, VEme, 0.35f, 5, RR2);
            PCrystals(B, P(5.2f, -10.8f, 0), 1.7f, VEme, 0.35f, 5, RR2);
            PCrystals(B, P(9.4f, 0.5f, 0), 1.3f, VEme, 0.35f, 5, RR2);
            colls.Add(new Vector3(L2(-8.2f, 1f).x, L2(-8.2f, 1f).y, 1.3f));
            for (int k = 0; k < 14; k++) { float sc = R(0.35f, 0.7f); B.Add("rock" + (k % 6), P(-8.2f + R(-2f, 2f), 1f + R(-2f, 2f), sc * 0.1f), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * sc, Color.Lerp(VGold, VGoldL, R(0, 1)), 0.3f); }

            // 절벽을 타고 흘러내리는 금 줄기 (갱도 양옆 위에서)
            var paths = new List<List<Vector2>>();
            float[] sx = { 4.2f, 7.4f, -5.6f };
            float[] sz = { -12.5f, -10.5f, -12.0f };
            for (int i = 0; i < sx.Length; i++)
            {
                Vector2 st = L2(sx[i], sz[i]);
                var path = DownPath(st.x, st.y);
                if (path.Count < 6) continue;
                paths.Add(path);
                PGoldEdge(B, path, rnd);
            }
            GoldStreams(root, paths, "GoldStreams");

            // 절벽 아래 각진 바위 블록
            for (int k = 0; k < 14; k++)
            {
                float a = R(-170, -10) * Mathf.Deg2Rad, d = R(9.5f, 14f);
                float lx = Mathf.Cos(a) * d, lz = Mathf.Sin(a) * d;
                if (Mathf.Abs(lx) < 5f && lz > -12f) continue; // 갱도 앞은 비움
                PBlock(B, P(lx, lz, -0.2f), R(1.2f, 2.4f), yawDeg + R(-15, 15), rnd);
            }
            B.Build(root, "Props");
        }

        // 지역 전체: 계단 절벽 블록, 금 줄기, 금빛 바위, 결정, 랜턴 길, 짧은 레일과 광차
        void BuildVeinField(Transform t, RegionDef g, PropBatch B)
        {
            System.Func<float, float, float> R = RR;
            var rnd = new System.Random(4747);
            float x, z;
            // 금 줄기: 가파른 비탈을 찾아 흘러내리게
            var paths = new List<List<Vector2>>();
            for (int i = 0; i < 500 && paths.Count < 6; i++)
            {
                if (!RegPoint(g, 0.3f, out x, out z, true, 0.15f, 0.9f)) continue;
                if (Steep(x, z) < 0.75f) continue;
                // 꼭대기 쪽으로 조금 올라가서 시작
                for (int k = 0; k < 6; k++) { float gx = U.H(x + 0.5f, z) - U.H(x - 0.5f, z), gz = U.H(x, z + 0.5f) - U.H(x, z - 0.5f), l = Mathf.Sqrt(gx * gx + gz * gz); if (l < 0.3f) break; x += gx / l * 0.6f; z += gz / l * 0.6f; }
                var path = DownPath(x, z);
                if (path.Count < 8) continue;
                bool near = false;
                foreach (var p in paths) if ((p[0] - path[0]).magnitude < 9f) near = true;
                if (near) continue;
                paths.Add(path);
                PGoldEdge(B, path, rnd);
            }
            GoldStreams(t, paths, "GoldStreams");
            // 계단 절벽 블록 (비탈에 층층이)
            for (int i = 0; i < 28; i++)
                if (RegPoint(g, 0.25f, out x, out z, true))
                {
                    if (Steep(x, z) < 0.35f && R(0, 1) < 0.6f) continue;
                    float s = R(1.6f, 3.2f);
                    PBlock(B, G(x, z, -0.3f), s, R(0, 360), rnd);
                    if (s > 2.2f) colls.Add(new Vector3(x, z, s * 0.6f));
                }
            // 금 줄무늬 바위
            for (int i = 0; i < 8; i++)
                if (RegPoint(g, 0.2f, out x, out z, true))
                {
                    float s = R(2.2f, 3.6f), yaw = R(0, 360); Vector3 p = G(x, z);
                    B.Add("rock" + (int)R(0, 6), p + Vector3.up * s * 0.3f, Yaw(yaw), new Vector3(s * 1.4f, s, s * 1.2f), Color.Lerp(VRock, VRockD, R(0, 1)));
                    for (int k = 0; k < 4; k++) B.Add("rock" + (int)R(0, 6), p + Yaw(yaw + k * 35f) * new Vector3(0, s * (0.2f + k * 0.13f), s * 0.6f), Yaw(R(0, 360)), new Vector3(s * 0.42f, s * 0.2f, s * 0.3f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.32f);
                    colls.Add(new Vector3(x, z, s * 0.6f));
                }
            // 결정
            for (int i = 0; i < 9; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), R(1.3f, 2.3f), VEme, 0.35f, 5, R);
            for (int i = 0; i < 6; i++) if (RegPoint(g, 0.3f, out x, out z, true)) PCrystals(B, G(x, z), R(1.5f, 2.6f), VYel, 0.42f, 5, R);
            // 금 부스러기 더미
            for (int i = 0; i < 12; i++)
                if (RegPoint(g, 0.25f, out x, out z, true))
                {
                    Vector3 p = G(x, z);
                    for (int k = 0; k < 7; k++) B.Add("rock" + (int)R(0, 6), p + Yaw(R(0, 360)) * new Vector3(0, 0.08f, R(0, 1.2f)), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(0.25f, 0.5f), Color.Lerp(VGold, VGoldL, R(0, 1)), 0.3f);
                }
            // 짧은 굽은 레일 + 광차
            if (RegPoint(g, 0.45f, out x, out z, true))
            {
                float yaw0 = R(0, 360); var pts = new List<Vector3>();
                for (float a = -0.7f; a <= 0.7f; a += 0.1f)
                {
                    Vector3 o = Yaw(yaw0) * new Vector3(9f - 9f * Mathf.Cos(a), 0, 9f * Mathf.Sin(a));
                    pts.Add(G(x + o.x, z + o.z));
                }
                PRail(B, pts);
                Vector3 cp = pts[pts.Count / 2 + 2], dd = pts[pts.Count / 2 + 3] - cp;
                PCart(B, cp, Yaw(Mathf.Atan2(dd.x, dd.z) * Mathf.Rad2Deg), rnd);
                colls.Add(new Vector3(cp.x, cp.z, 1.1f));
            }
            // 랜턴 기둥 + 나무 울타리
            for (int i = 0; i < 5; i++)
                if (RegPoint(g, 0.35f, out x, out z, true))
                {
                    Vector3 p = G(x, z); var q = Yaw(R(0, 360));
                    B.Add("cube", p + Vector3.up * 1.6f, q, new Vector3(0.28f, 3.2f, 0.28f), VWood);
                    B.Add("cube", p + q * new Vector3(0.45f, 3.1f, 0), q, new Vector3(1.1f, 0.18f, 0.18f), VWoodD);
                    PLantern(B, p + q * new Vector3(0.85f, 2.45f, 0), q);
                    for (int k = 1; k <= 3; k++)
                    {
                        Vector3 a = p + q * new Vector3(0, 0, k * 1.8f), b = p + q * new Vector3(0, 0, (k - 1) * 1.8f); a = G(a.x, a.z); b = G(b.x, b.z);
                        B.Add("cube", a + Vector3.up * 0.6f, q, new Vector3(0.22f, 1.2f, 0.22f), VWood);
                        PBeam(B, a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, 0.13f, VWoodD);
                    }
                }
            // 자갈
            for (int i = 0; i < 26; i++) if (RegPoint(g, 0.15f, out x, out z, true)) B.Add("rock" + (int)R(0, 6), G(x, z, 0.1f), Yaw(R(0, 360)), Vector3.one * R(0.4f, 0.9f), Color.Lerp(VRock, VRockD, R(0, 1)));
        }
    }
}
