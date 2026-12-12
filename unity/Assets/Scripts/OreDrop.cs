using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 광석 버리기 / 땅에 떨어진 광석 줍기 (유저 요청 2026-12-12) ----------
    // 단축칸에서 광석을 들고 Q(키 "drop") → 1개 버림, Ctrl+Q → 그 광석 전부 버림.
    // 가방(B)에서는 광석 칸 왼쪽 클릭 = 1개, 오른쪽 클릭 = 그 종류 전부.
    // 버린 광석은 앞에 떨어져 반짝이며 둥둥 뜸 → 누구든(나, 봇, 다른 사람) 밟으면 가방에 들어감 (가방 빈칸만큼).
    // 슬롯 결과가 가방에 다 안 들어가면 남는 건 슬롯 앞 바닥에 떨어짐 (SpillOre, GameUI.cs FinishSpin).
    // 버린 사람은 2초 동안 다시 못 주움(버리자마자 도로 줍지 않게). 5분 지나면 사라짐.
    // 온라인: 방장이 더미를 관리. Luck 채널 문자열 "lo…" (Net.cs 에서 LooseFromClient/LooseFromHost 먼저 봄)
    //   참가자 → 방장: "lodrop|k|n|x|y|z", "lopick|id|빈칸"
    //   방장 → 모두: "lo+|id|k|n|x|y|z|버린슬롯", "lo-|id|주운슬롯(-1=사라짐)|개수"
    public static class OreDropCfg
    {
        public const float PickR = 1.6f;       // 이만큼 가까이 가면 주움
        public const float OwnerWait = 2f;     // 버린 사람이 다시 주울 수 있기까지
        public const float Life = 300f;        // 5분 뒤 사라짐
        public const int MaxPiles = 60;        // 너무 많으면 오래된 것부터 지움
    }

    public partial class Game
    {
        class LooseOre
        {
            public int id, n, owner;
            public string k;
            public Vector3 p;
            public Transform t;
            public float age, reqT;
        }
        readonly List<LooseOre> loose = new List<LooseOre>();
        int looseSeq;

        int SlotOfMiner(Miner p) { return players.IndexOf(p); }

        // ===== 버리기 =====
        public void DropOre(Miner p, string k, int n, bool spill = false)
        {
            if (p == null || p.dead || DB.Ore(k) == null) return;
            n = Mathf.Min(n, p.Get(k));
            if (n <= 0) return;
            p.Remove(k, n);
            Vector3 fwd = p.tr != null ? p.tr.forward : Vector3.forward;
            fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 at = p.pos + fwd.normalized * 1.7f;
            if (p.room == null) at.y = Mathf.Max(p.pos.y, U.H(at.x, at.z)); else at.y = p.pos.y;
            if (p == me && spill) Toast(L.T("가방이 꽉 차서 ") + DB.Ore(k).name + " " + n + L.T("개가 바닥에 떨어졌어요! (아무나 주울 수 있어요)"), 1);
            else if (p == me)
            {
                Sfx.Tick(); Snd.Tone(420f, 0.08f, 1, 0.4f, -200f);
                Toast(DB.Ore(k).name + " " + n + L.T("개를 버렸어요 (아무나 주울 수 있어요)"));
            }
            if (Net.IsClientOnly)
            {
                Net.I.SendLuckReq("lodrop|" + k + "|" + n + "|" + F(at.x) + "|" + F(at.y) + "|" + F(at.z));
                return;
            }
            SpawnLoose(++looseSeq, k, n, at, SlotOfMiner(p));
        }

        // 가방에 못 들어간 광석을 발밑에 쏟음 (슬롯 잭팟인데 가방이 꽉 찼을 때 등)
        public void SpillOre(Miner p, string k, int n)
        {
            if (p == null || n <= 0 || DB.Ore(k) == null) return;
            p.bag[k] = p.Get(k) + n; // DropOre 가 가방에서 빼니까 잠깐 넣었다가
            DropOre(p, k, n, true);
        }

        // 방장/혼자: 더미 만들기 (방장이면 모두에게 알림)
        void SpawnLoose(int id, string k, int n, Vector3 at, int owner)
        {
            if (Net.IsHost) Net.I.SendLuck("lo+|" + id + "|" + k + "|" + n + "|" + F(at.x) + "|" + F(at.y) + "|" + F(at.z) + "|" + owner);
            MakeLoose(id, k, n, at, owner);
            if (!Net.IsClientOnly && loose.Count > OreDropCfg.MaxPiles) RemoveLoose(loose[0], -1, loose[0].n);
        }

        void MakeLoose(int id, string k, int n, Vector3 at, int owner)
        {
            if (loose.Exists(x => x.id == id)) return;
            var lo = new LooseOre { id = id, k = k, n = n, p = at, owner = owner };
            var root = new GameObject("loose_" + k).transform;
            root.SetParent(world, false);
            root.position = at;
            var m = LooseModel(k, root, 0.6f); // 가방 그림 모양(괴·컷 보석). 맵의 원석 바위와 헷갈리지 않게
            m.localPosition = Vector3.up * 0.55f;
            var o = DB.Ore(k);
            // 바닥 빛 고리: 떨어진 광석이 눈에 띄게
            var ring = Toon.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.04f, 0), new Vector3(1.1f, 0.01f, 1.1f), o.col, 0f, o.col * 0.6f);
            foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);
            lo.t = root;
            loose.Add(lo);
            fx.Puff(at + Vector3.up * 0.5f, o.col, 0.35f, 0.5f, Vector3.up * 2f, 1.2f);
        }

        // 가방 그림과 같은 광석 모양 (손에 든 광석에도 씀)
        static Transform LooseModel(string k, Transform parent, float size)
        {
            var root = new GameObject("ore").transform;
            root.SetParent(parent, false);
            var inner = new GameObject("shape").transform;
            inner.SetParent(root, false);
            inner.localScale = Vector3.one * size;
            IconOre(k, inner, true);
            return root;
        }

        // 개수 줄이기 (0 이면 없앰). slot = 주운 사람(-1 = 그냥 사라짐)
        void RemoveLoose(LooseOre lo, int slot, int take)
        {
            if (Net.IsHost) Net.I.SendLuck("lo-|" + lo.id + "|" + slot + "|" + take);
            ApplyTake(lo, slot, take);
        }

        void ApplyTake(LooseOre lo, int slot, int take)
        {
            lo.n -= take; lo.reqT = 0f;
            if (lo.n <= 0) { if (lo.t != null) Destroy(lo.t.gameObject); loose.Remove(lo); }
            if (slot < 0 || slot >= players.Count || take <= 0) return;
            var p = players[slot];
            if (!LuckOwns(p)) return; // 다른 컴퓨터의 가방은 그 컴퓨터가 넣음
            int got = p.AddOre(lo.k, take);
            if (p == me)
            {
                Sfx.Pick();
                Toast(L.T("주웠어요: ") + DB.Ore(lo.k).name + " +" + got, 2);
                fx.Puff(me.pos + Vector3.up, DB.Ore(lo.k).col, 0.4f, 0.5f, Vector3.up * 3f, 1.2f);
            }
            if (got < take) // 그 사이 가방이 찼으면 남은 건 다시 바닥에
            {
                SpillOre(p, lo.k, take - got);
            }
        }

        // ===== 매 프레임 (UpdateHotbar 에서) =====
        void UpdateLoose(float dt)
        {
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                var lo = loose[i];
                lo.age += dt;
                if (lo.reqT > 0f) lo.reqT -= dt;
                if (lo.t != null)
                {
                    var m = lo.t.Find("ore");
                    if (m != null)
                    {
                        m.position = lo.p + Vector3.up * (0.55f + Mathf.Sin(T * 2.5f + lo.id) * 0.12f);
                        m.rotation = Quaternion.Euler(0, T * 70f + lo.id * 40f, 0);
                    }
                    if (lo.age > OreDropCfg.Life - 10f) lo.t.gameObject.SetActive(Mathf.Repeat(T, 0.4f) < 0.25f); // 곧 사라짐: 깜빡
                }
                if (Net.IsClientOnly)
                {
                    if (lo.reqT <= 0f && CanPick(me, lo)) { lo.reqT = 1f; Net.I.SendLuckReq("lopick|" + lo.id + "|" + (me.cap - me.BagCount())); }
                    continue;
                }
                if (lo.age > OreDropCfg.Life) { RemoveLoose(lo, -1, lo.n); continue; }
                foreach (var p in players)
                {
                    if (!LuckOwns(p) || !CanPick(p, lo)) continue;
                    RemoveLoose(lo, SlotOfMiner(p), Mathf.Min(lo.n, p.cap - p.BagCount()));
                    break;
                }
            }
        }

        bool CanPick(Miner p, LooseOre lo)
        {
            if (p == null || p.dead || p.riding || p.BagCount() >= p.cap) return false;
            if (lo.owner == SlotOfMiner(p) && lo.age < OreDropCfg.OwnerWait) return false;
            return U.DistXZ(p.pos, lo.p) < OreDropCfg.PickR && Mathf.Abs(p.pos.y - lo.p.y) < 2.5f;
        }

        // ===== 온라인 =====
        // 참가자 → 방장. 처리했으면 true
        public bool LooseFromClient(int slot, string s)
        {
            if (!s.StartsWith("lo")) return false;
            var f = s.Split('|');
            if (slot < 0 || slot >= players.Count) return true;
            if (f[0] == "lodrop" && f.Length >= 6)
            {
                int n = Mathf.Clamp(PI(f[2]), 0, Cfg.BagCap);
                if (n > 0 && DB.Ore(f[1]) != null)
                    SpawnLoose(++looseSeq, f[1], n, new Vector3(PF(f[3]), PF(f[4]), PF(f[5])), slot);
            }
            else if (f[0] == "lopick" && f.Length >= 3)
            {
                var lo = loose.Find(x => x.id == PI(f[1]));
                int room = PI(f[2]);
                var p = players[slot];
                if (lo == null || room <= 0 || p.dead) return true;
                if (lo.owner == slot && lo.age < OreDropCfg.OwnerWait) return true;
                if (U.DistXZ(p.pos, lo.p) > OreDropCfg.PickR + 3f) return true; // 위치가 조금 늦게 와도 봐줌
                RemoveLoose(lo, slot, Mathf.Min(lo.n, room));
            }
            return true;
        }

        // 방장 → 모두. 처리했으면 true
        public bool LooseFromHost(string s)
        {
            if (!s.StartsWith("lo")) return false;
            var f = s.Split('|');
            if (f[0] == "lo+" && f.Length >= 8)
            {
                if (DB.Ore(f[2]) != null) MakeLoose(PI(f[1]), f[2], PI(f[3]), new Vector3(PF(f[4]), PF(f[5]), PF(f[6])), PI(f[7]));
            }
            else if (f[0] == "lo-" && f.Length >= 4)
            {
                var lo = loose.Find(x => x.id == PI(f[1]));
                if (lo != null) ApplyTake(lo, PI(f[2]), PI(f[3]));
            }
            return true;
        }

        // ===== 화면: 가까운 더미 위에 이름 × 개수 =====
        void DrawLooseLabels()
        {
            if (cam == null || me == null) return;
            foreach (var lo in loose)
            {
                float d = Vector3.Distance(me.pos, lo.p);
                if (d > 14f) continue;
                Vector3 sp = cam.WorldToScreenPoint(lo.p + Vector3.up * 1.4f);
                if (sp.z < 0f) continue;
                float x = sp.x / uiScale, y = (Screen.height - sp.y) / uiScale;
                var o = DB.Ore(lo.k);
                string txt = "<color=" + Hx(o.col) + ">◆</color> " + o.name + (lo.n > 1 ? " ×" + lo.n : "");
                var st = St(sSmall, size: 13, align: TextAnchor.MiddleCenter, wrap: false, rich: true);
                Vector2 sz = st.CalcSize(Tmp(txt));
                Rect r = new Rect(x - sz.x / 2 - 8, y - 11, sz.x + 16, 22);
                Fill(r, new Color(0.08f, 0.07f, 0.16f, 0.7f), 10f);
                GUI.Label(r, txt, st);
            }
        }
    }
}
