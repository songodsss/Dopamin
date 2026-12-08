using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Dopamin
{
    // 온라인 멀티플레이: 로비 화면 + 게임 상태 주고받기 (Net.cs 가 실제 전송 담당)
    public partial class Game
    {
        public bool netLobby;     // 홈 화면에서 "친구와 온라인" 누름
        string joinInput = "", nameInput;
        float claimCd;
        int chunkSeq;
        int forceGuard = -1; // 온라인 참가자: 방어 연구원 요격 여부는 방장이 정해서 보내 줌
        readonly Dictionary<int, float> pickCd = new Dictionary<int, float>();

        // ---------- 온라인으로 판 시작 (Awake 에서) ----------
        void StartOnline()
        {
            var net = Net.I;
            ClearHomeShowcase();
            atHome = false; netLobby = false;
            for (int i = 0; i < net.roster.Count; i++)
            {
                var e = net.roster[i];
                var p = MakePlayer(e.race, e.bot, i);
                bool mine = i == net.mySlot;
                if (!e.bot && !mine) p.name = e.name;
                if (p.tr != null) p.tr.name = p.name;
                // 다른 컴퓨터가 움직이는 캐릭터: 다른 사람, 그리고 (참가자 입장에선) 방장이 돌리는 봇
                p.remote = !mine && (!e.bot || !Net.IsHost);
                labels[labels.Count - 2].me = mine;
                if (mine) me = p;
            }
            if (me == null) me = players[0]; // 혹시 몰라서
            market.remote = Net.IsClientOnly;
            BeginMatch();
            Toast("온라인 게임! 말빨로 협상하고 미사일로 끝내요", 2);
        }

        // ---------- 미사일 ----------
        public void LaunchMissile(Miner from, Miner target, bool big = false)
        {
            if (!Net.Online) { spawnBig = big; SpawnMissile(from, target); spawnBig = false; return; }
            int fi = players.IndexOf(from), ti = players.IndexOf(target);
            if (Net.IsHost) { spawnBig = big; SpawnMissile(from, target); spawnBig = false; Net.I.SendMissile(fi, ti, missiles[missiles.Count - 1].guard, big, missiles[missiles.Count - 1].crit); }
            else Net.I.RequestMissile(ti, big); // 방장이 확인하고 모두에게 쏴 줌
        }

        public void NetMissileRequest(int fromSlot, int targetSlot, bool big = false)
        {
            if (gameOver || htPhase > 0 || targetSlot < 0 || targetSlot >= players.Count || targetSlot == fromSlot) return;
            var from = players[fromSlot]; var target = players[targetSlot];
            if (from.dead || target.dead) return;
            spawnBig = big; SpawnMissile(from, target); spawnBig = false;
            Net.I.SendMissile(fromSlot, targetSlot, missiles[missiles.Count - 1].guard, big, missiles[missiles.Count - 1].crit);
        }

        public void NetMissile(int fromSlot, int targetSlot, bool guard, bool big = false, bool crit = false)
        {
            if (fromSlot < 0 || fromSlot >= players.Count || targetSlot < 0 || targetSlot >= players.Count) return;
            forceGuard = guard ? 1 : 0; forceCrit = crit ? 1 : 0; spawnBig = big;
            SpawnMissile(players[fromSlot], players[targetSlot]);
            forceGuard = -1; forceCrit = -1; spawnBig = false;
        }

        // ---------- 황무지 광석(0) / 노천 광맥 광석(1): 방장이 주인 ----------
        // 방장 쪽에서 상태가 바뀌면(주움/되살아남) 모두에게 알림
        void NetPickSync(int type, int idx)
        {
            if (!Net.IsHost || idx < 0) return;
            if (type == 0) { var n = nodes[idx]; Net.I.SendPick(0, idx, n.alive, n.k, n.t != null ? n.t.position : Vector3.zero); }
            else { var g = gems[idx]; Net.I.SendPick(1, idx, g.alive, g.k, g.p); }
        }

        // 참가자: 근처에 가면 "주울게"
        void ClaimPick(int type, int idx, string k, ref float warnT)
        {
            if (idx < 0) return;
            if (me.BagCount() >= me.cap) { if (warnT <= 0f) { warnT = 4f; Toast("가방이 꽉 찼어요. 상인에게 팔고 오세요", 1); } return; }
            int key = type * 10000 + idx;
            float t;
            if (pickCd.TryGetValue(key, out t) && Time.time < t) return;
            pickCd[key] = Time.time + 0.6f;
            Net.I.SendClaimPick(type, idx);
        }

        // 방장: 참가자의 "주울게" 처리
        public void NetClaimPick(int slot, int type, int idx)
        {
            var p = players[slot];
            string k; Vector3 at;
            if (type == 0)
            {
                if (idx < 0 || idx >= nodes.Count || !nodes[idx].alive) return;
                var n = nodes[idx]; at = n.t.position; k = n.k;
                if (U.DistXZ(p.pos, at) > 4f) return;
                n.alive = false; n.respawn = 60f; n.t.gameObject.SetActive(false);
            }
            else
            {
                if (idx < 0 || idx >= gems.Count || !gems[idx].alive) return;
                var g = gems[idx]; at = g.p; k = g.k;
                if (U.DistXZ(p.pos, at) > 4f) return;
                g.alive = false; g.respawn = 50f; g.t.gameObject.SetActive(false);
            }
            NetPickSync(type, idx);
            Net.I.SendGive(slot, k, type == 0 && p.Is("owl") ? Abil.OwlNodeMul : 1, type == 1 ? " (노천 광맥)" : type == 0 && p.Is("owl") ? " (부엉이족)" : "");
        }

        // 참가자: 방장이 알려 준 상태 적용
        public void NetPickState(int type, int idx, bool alive, string k, float x, float z)
        {
            if (type == 0)
            {
                if (idx < 0 || idx >= nodes.Count) return;
                var n = nodes[idx];
                if (!alive) { n.alive = false; if (n.t != null) n.t.gameObject.SetActive(false); return; }
                if (n.t != null) Destroy(n.t.gameObject);
                n.t = OreModel(k, world, U.OnGround(x, z, 0.8f), 0.8f);
                n.k = k; n.alive = true; n.respawn = 0f;
            }
            else
            {
                if (idx < 0 || idx >= gems.Count) return;
                var g = gems[idx];
                if (!alive) { g.alive = false; if (g.t != null) g.t.gameObject.SetActive(false); return; }
                RespawnGem(g, k);
            }
        }

        public void NetGive(string k, int n, string note)
        {
            int t = me.AddOre(k, n);
            if (t > 0) { Sfx.Pick(); Toast("+" + t + " " + DB.Ore(k).name + note); }
        }

        public void NetExplored(int idx)
        {
            if (idx < 0 || idx >= spots.Count) return;
            if (spots[idx].cd <= 0f) spots[idx].cd = Cfg.SpotCooldown;
        }

        // ---------- 프로필: 연구원, 탈것(타는 중), 베팅, 코인 ----------
        // 각자 자기 것을 0.5초마다 확인해서 바뀌면 보냄. 받은 쪽은 남의 캐릭터에 그대로 적용
        public string NetProfile(Miner p)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(p.coins).Append('|');
            foreach (var kv in p.res) sb.Append(kv.Key).Append(',').Append(kv.Value.grade).Append(',').Append(kv.Value.lv).Append(',').Append(kv.Value.race).Append(';');
            sb.Append('|');
            foreach (var kv in p.veh) sb.Append(kv.Key).Append(',').Append(kv.Value.grade).Append(',').Append(kv.Value.lv).Append(';');
            sb.Append('|').Append(p.riding && p.rideId != null ? p.rideId : "").Append('|');
            int betSlot = p.betOn == null ? -1 : players.FindIndex(q => q.name == p.betOn);
            sb.Append(betSlot).Append(',').Append(p.betAmt).Append(',').Append(p.betMul);
            sb.Append('|').Append(p.look.ToNet()); // 6번째 칸: 꾸미기 (모자/깃발/궤적/칭호/춤…)
            sb.Append('|').Append(p.EnhToNet()); // 7번째 칸: 운빨 강화 단계 (Enhance.cs). 기지 장갑은 방장이 피해 계산에 씀
            return sb.ToString();
        }

        public void NetApplyProfile(int slot, string s)
        {
            if (slot < 0 || slot >= players.Count || slot == Net.I.mySlot) return;
            var p = players[slot];
            var parts = s.Split('|');
            if (parts.Length < 5) return;
            int iv;
            if (int.TryParse(parts[0], out iv)) p.coins = iv;
            var seenRes = new List<string>();
            foreach (var e in parts[1].Split(';'))
            {
                var f = e.Split(',');
                if (f.Length < 4) continue;
                ResDef def = null; foreach (var d in ResDefs) if (d.id == f[0]) def = d;
                if (def == null) continue;
                seenRes.Add(f[0]);
                var r = p.R(f[0]);
                if (r == null)
                {
                    r = new Researcher { def = def, race = f[3] };
                    p.res[f[0]] = r;
                    int.TryParse(f[1], out r.grade);
                    if (f[0] == "mine") BuildDrillRig(p, r);
                }
                int.TryParse(f[1], out r.grade); int.TryParse(f[2], out r.lv);
                SetResRace(r, f[3]);
            }
            // 되팔았거나 거래로 넘긴 연구원은 지움
            foreach (var k in new List<string>(p.res.Keys)) if (!seenRes.Contains(k)) RemoveResearcher(p, k);
            foreach (var e in parts[2].Split(';'))
            {
                var f = e.Split(',');
                if (f.Length < 3) continue;
                VehDef def = null; foreach (var d in VehDefs) if (d.id == f[0]) def = d;
                if (def == null) continue;
                var v = p.V(f[0]);
                if (v == null)
                {
                    v = new Vehicle { def = def };
                    p.veh[f[0]] = v;
                    if (f[0] != "beacon") v.model = BuildVehicleModel(p, v);
                }
                int.TryParse(f[1], out v.grade); int.TryParse(f[2], out v.lv);
            }
            string ride = parts[3];
            if (ride.Length > 0) { if ((!p.riding || p.rideId != ride) && p.V(ride) != null && p.room == null) Mount(p, ride); }
            else if (p.riding) Dismount(p);
            var b = parts[4].Split(',');
            if (b.Length == 3 && int.TryParse(b[0], out iv) && iv >= 0 && iv < players.Count)
            {
                p.betOn = players[iv].name;
                int.TryParse(b[1], out p.betAmt); int.TryParse(b[2], out p.betMul);
            }
            if (parts.Length > 5) CosNetApply(p, parts[5]); // 남의 꾸미기도 내 화면에 보이게
            if (parts.Length > 6) p.EnhFromNet(parts[6]); // 운빨 강화 단계
        }


        // ---------- 수리 / 판매 / 유성 (방장 쪽) ----------
        public void NetRepair(int slot) { } // 기지 수리는 없앰 (2026-12-07). 옛 버전 손님이 보내도 무시

        public void NetSold(int slot, string ore, int n)
        {
            Market.Entry e;
            if (n <= 0 || n > 999 || !market.m.TryGetValue(ore, out e)) return;
            e.pressure += n * 0.025f * (players[slot].Is("shell") ? Abil.ShellPressure : 1f);
        }

        public void NetClaim(int slot, int chunkId, int space)
        {
            var p = players[slot];
            for (int i = 0; i < chunks.Count; i++)
            {
                var ck = chunks[i];
                if (ck.id != chunkId) continue;
                if (U.DistXZ(p.pos, ck.t.position) > 4f) return; // 너무 멀면 무시
                if (ck.gold) { GoldHit(p, ck); return; } // 황금 덩이 (Luck.cs)
                int got = Mathf.Min(ck.n, Mathf.Max(0, space));
                if (got <= 0) return;
                ck.n -= got;
                if (ck.n <= 0) { Destroy(ck.t.gameObject); chunks.RemoveAt(i); }
                Net.I.SendGrant(slot, got);
                if (U.DistXZ(me.pos, p.pos) < 60f) Toast(p.name + "이(가) 운석을 주웠어요");
                return;
            }
        }

        // 참가자: 유성 파편 근처에 가면 방장에게 "내가 주울게"
        void ClaimChunk(Chunk ck, int want = 999) // want: 드릴 한 번에 캐는 개수
        {
            if (Time.time < claimCd || ck.id == 0) return;
            claimCd = Time.time + 0.5f;
            int space = ck.gold ? 1 : Mathf.Min(want, me.cap - me.BagCount()); // 황금 덩이는 가방 상관없음
            if (space <= 0) { if (ck.warnT <= 0f) { ck.warnT = 4f; Toast("가방 꽉 참! 운석을 못 담아요", 1); } return; }
            Net.I.SendClaim(ck.id, space);
        }

        public void NetGranted(int got)
        {
            int t = me.AddOre("met", got);
            if (t > 0) { Sfx.Coin(); Toast("운석 " + t + "개 획득!", 2); }
        }

        // ---------- 나간 사람 ----------
        public void NetPlayerLeft(int slot, string who)
        {
            if (slot < 0 || slot >= players.Count) return;
            var p = players[slot];
            Toast(who + " 님이 나갔어요", 1);
            if (!p.dead && !gameOver) Eliminate(p, p);
        }

        // ---------- 방장 넘기기 (NetMigrate.cs) ----------
        public static int NetBotLv = -1; // 방장 넘기기로 내가 봇을 맡으면 원래 방장의 봇 난이도를 그대로 씀

        // 모두: 방장이 끊겨서 새 방장 찾기 시작. 나간 방장 기지는 다른 사람이 나갔을 때처럼 탈락
        public void NetMigrationBegin(int hostSlot, string hostName)
        {
            if (hostSlot >= 0 && hostSlot < players.Count) NetPlayerLeft(hostSlot, hostName + "(방장)");
        }

        // 내가 새 방장이 됨: 봇/유성/시세/광석 되살리기를 이어받음
        public void NetBecameHost()
        {
            market.remote = false;
            foreach (var p in players) if (p.isBot) { p.remote = false; p.ai = null; }
            meteorAt = gameT + U.R(30f, 60f);
            foreach (var ck in chunks) chunkSeq = Mathf.Max(chunkSeq, ck.id);
            foreach (var n in nodes) if (!n.alive && n.respawn <= 0f) n.respawn = U.R(10f, 60f);
            foreach (var g in gems) if (!g.alive && g.respawn <= 0f) g.respawn = U.R(10f, 50f);
            LuckBecameHost(); // 시세 폭등 / 정체불명 원석 이어받기
            Toast("내가 새 방장이 됐어요! 게임은 그대로 이어져요", 2);
        }

        public void NetHostGone()
        {
            ClosePanel(true);
            fadeText = "방장이 나가서 게임이 끝났어요";
            fadeT = 2.5f;
            StartCoroutine(HomeLater(2.5f));
        }

        System.Collections.IEnumerator HomeLater(float t)
        {
            yield return new WaitForSecondsRealtime(t);
            Restart();
        }

        // ---------- 위치 부드럽게 ----------
        public void NetSmoothRemotes(float dt)
        {
            var net = Net.I;
            float k = 1f - Mathf.Exp(-dt * 12f);
            for (int i = 0; i < players.Count && i < net.remote.Length; i++)
            {
                var p = players[i];
                if (!p.remote || p.dead) continue;
                var rm = net.remote[i];
                if (!rm.has) continue;
                if ((p.pos - rm.pos).sqrMagnitude > 15f * 15f) p.pos = rm.pos; // 건물 출입/텔레포트
                else p.pos = Vector3.Lerp(p.pos, rm.pos, k);
                p.yaw = Mathf.LerpAngle(p.yaw, rm.yaw, k);
                p.moving = rm.moving;
                p.room = rm.room >= 0 && rm.room < rooms.Count ? rooms[rm.room] : null;
                p.stun = rm.stunned ? Mathf.Max(p.stun, 0.2f) : 0f;
                p.onGround = true;
                p.drilling = rm.drilling && p.room == null; // 드릴 캐는 모습 (DrillMine.cs)
                // 불꽃족 질주 자국 (밟으면 누구나 잠깐 빨라짐)
                if (p.Is("flame") && rm.running && rm.moving > 0.3f && p.room == null) { p.trailAcc += dt; if (p.trailAcc > 0.12f) { p.trailAcc = 0f; AddTrail(p.pos); } }
            }
        }

        // ---------- 방장 → 모두: 상태 한 장 (초당 15번) ----------
        public void NetWriteSnap(ref FastBufferWriter w)
        {
            w.WriteValueSafe(gameT);
            w.WriteByteSafe((byte)players.Count);
            foreach (var p in players)
            {
                w.WriteValueSafe(p.pos);
                w.WriteValueSafe(p.yaw);
                w.WriteByteSafe((byte)Mathf.RoundToInt(Mathf.Clamp01(p.moving) * 255f));
                w.WriteByteSafe((byte)(p.room == null ? 255 : rooms.IndexOf(p.room)));
                w.WriteValueSafe((short)p.baseHP);
                bool run = p.remote ? Net.I.remote[players.IndexOf(p)].running : p.running;
                bool drl = p.remote ? Net.I.remote[players.IndexOf(p)].drilling : p.drilling;
                w.WriteByteSafe((byte)((p.dead ? 1 : 0) | (p.stun > 0f ? 2 : 0) | (run ? 4 : 0) | (drl ? 8 : 0)));
                w.WriteByteSafe((byte)(p.killer == null ? 255 : players.IndexOf(p.killer)));
            }
            w.WriteByteSafe((byte)DB.Ores.Length);
            foreach (var o in DB.Ores)
            {
                var e = market.m[o.id];
                w.WriteValueSafe(e.price); w.WriteValueSafe(e.pressure); w.WriteValueSafe(e.nextTrend);
            }
            // 탐사 지점 쿨타임 + 다음 유성 위치(고대 유적 예언용)
            w.WriteByteSafe((byte)spots.Count);
            foreach (var sp in spots) w.WriteValueSafe(sp.cd);
            Vector2 nxt = PeekMeteor();
            w.WriteValueSafe(nxt.x); w.WriteValueSafe(nxt.y);
            int nc = Mathf.Min(chunks.Count, 40);
            w.WriteByteSafe((byte)nc);
            for (int i = 0; i < nc; i++)
            {
                var ck = chunks[i];
                if (ck.id == 0) ck.id = ++chunkSeq;
                w.WriteValueSafe(ck.id);
                w.WriteValueSafe(ck.t.position.x); w.WriteValueSafe(ck.t.position.z);
                w.WriteByteSafe((byte)Mathf.Clamp(ck.n, 0, 255));
                w.WriteValueSafe(ck.big);
                w.WriteValueSafe(ck.gold);
            }
        }

        public void NetReadSnap(ref FastBufferReader r)
        {
            var net = Net.I;
            float t; r.ReadValueSafe(out t);
            gameT = t;
            byte n; r.ReadByteSafe(out n);
            for (int i = 0; i < n; i++)
            {
                Vector3 pos; float yaw; byte mv, room, fl, killer; short hp;
                r.ReadValueSafe(out pos); r.ReadValueSafe(out yaw); r.ReadByteSafe(out mv); r.ReadByteSafe(out room);
                r.ReadValueSafe(out hp); r.ReadByteSafe(out fl); r.ReadByteSafe(out killer);
                if (i >= players.Count) continue;
                var p = players[i];
                if (i != net.mySlot)
                {
                    var rm = net.remote[i];
                    rm.pos = pos; rm.yaw = yaw; rm.moving = mv / 255f; rm.room = room == 255 ? -1 : room; rm.stunned = (fl & 2) != 0; rm.running = (fl & 4) != 0; rm.drilling = (fl & 8) != 0; rm.has = true;
                }
                p.baseHP = hp;
                if ((fl & 1) != 0 && !p.dead)
                {
                    var by = killer < players.Count ? players[killer] : p;
                    Eliminate(p, by);
                }
            }
            byte no; r.ReadByteSafe(out no);
            for (int i = 0; i < no; i++)
            {
                float price, pressure, next;
                r.ReadValueSafe(out price); r.ReadValueSafe(out pressure); r.ReadValueSafe(out next);
                if (i >= DB.Ores.Length) continue;
                var e = market.m[DB.Ores[i].id];
                e.price = price; e.pressure = pressure; e.nextTrend = next;
            }
            byte ns; r.ReadByteSafe(out ns);
            for (int i = 0; i < ns; i++) { float cd; r.ReadValueSafe(out cd); if (i < spots.Count) spots[i].cd = cd; }
            float mx, mz; r.ReadValueSafe(out mx); r.ReadValueSafe(out mz);
            nextMeteor = new Vector2(mx, mz); hasNextMeteor = true;
            byte nc; r.ReadByteSafe(out nc);
            var seen = new HashSet<int>();
            for (int i = 0; i < nc; i++)
            {
                int id; float x, z; byte cn; bool big, gold;
                r.ReadValueSafe(out id); r.ReadValueSafe(out x); r.ReadValueSafe(out z); r.ReadByteSafe(out cn); r.ReadValueSafe(out big); r.ReadValueSafe(out gold);
                seen.Add(id);
                var ck = chunks.Find(c => c.id == id);
                if (ck == null)
                {
                    Transform m;
                    if (gold) { m = new GameObject("meteor_gold").transform; m.SetParent(world, false); m.position = U.OnGround(x, z, 1.2f); GoldChunkLook(m); }
                    else m = MeteorChunk(U.OnGround(x, z, big ? 1f : 0.5f), big);
                    ck = new Chunk { t = m, big = big, gold = gold, id = id };
                    chunks.Add(ck);
                }
                ck.n = cn;
                var cp = ck.t.position; cp.x = x; cp.z = z; ck.t.position = cp;
                if (gold) ck.t.localScale = Vector3.one * (0.7f + 0.3f * cn / Luck.GoldHits); // 캘수록 작아짐
            }
            for (int i = chunks.Count - 1; i >= 0; i--)
                if (!seen.Contains(chunks[i].id)) { Destroy(chunks[i].t.gameObject); chunks.RemoveAt(i); }
        }

        // ---------- 로비 화면 ----------
        void DrawNetLobby()
        {
            var net = Net.Ensure();
            if (nameInput == null) nameInput = net.myName;
            Fill(new Rect(0, 0, VW, VH), new Color(0.06f, 0.05f, 0.13f, 0.55f));
            float w = Mathf.Min(620f, VW - 40f), h = 560f;
            Rect r = new Rect(VW / 2 - w / 2, Mathf.Max(20f, VH / 2 - h / 2), w, h);
            Box(r);
            var field = new GUIStyle(GUI.skin.textField) { font = font, fontSize = 20, padding = new RectOffset(10, 10, 8, 8) };
            GUILayout.BeginArea(new Rect(r.x + 26, r.y + 20, r.width - 52, r.height - 36));
            GUILayout.Label("친구와 온라인", sTitle);
            GUILayout.Space(6);

            if (!net.InSession)
            {
                GUILayout.Label("내 이름", sSmall);
                GUILayout.BeginHorizontal();
                nameInput = GUILayout.TextField(nameInput ?? "", 10, field, GUILayout.Width(260), GUILayout.Height(42));
                GUILayout.EndHorizontal();
                GUILayout.Space(14);
                GUILayout.Label("<b>방 만들기</b> · 만들면 나오는 코드를 친구에게 보내 주세요 (최대 " + Net.MaxPlayers + "명)", sLabel);
                if (Btn(net.busy ? "기다리는 중…" : "방 만들기", !net.busy, true, GUILayout.Width(220), GUILayout.Height(50))) { net.SetName(nameInput); net.Host(); }
                GUILayout.Space(16);
                GUILayout.Label("<b>코드로 참가</b>", sLabel);
                GUILayout.BeginHorizontal();
                joinInput = GUILayout.TextField(joinInput ?? "", 12, field, GUILayout.Width(220), GUILayout.Height(46));
                if (Btn("참가", !net.busy, true, GUILayout.Width(120), GUILayout.Height(46))) { net.SetName(nameInput); net.Join(joinInput); }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("방 코드  <size=34><b><color=" + Hx(CAccent) + ">" + (net.code.Length > 0 ? net.code : "…") + "</color></b></size>", sLabel, GUILayout.Height(48));
                if (Btn("복사", net.code.Length > 0, false, GUILayout.Width(80))) GUIUtility.systemCopyBuffer = net.code;
                GUILayout.EndHorizontal();
                GUILayout.Label("디스코드/카톡으로 이 코드를 보내면 친구가 '코드로 참가'로 들어와요.", sSmall);
                GUILayout.Space(10);
                GUILayout.Label("참가자 " + net.members.Count + "명", sLabel);
                foreach (var m in net.members) GUILayout.Label("  · " + m.name, sLabel);
                GUILayout.Space(8);
                if (net.AmHost)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("봇 추가", sLabel, GUILayout.Width(70));
                    int maxB = Net.MaxPlayers - net.members.Count;
                    for (int b = 0; b <= maxB; b++) if (Btn(b.ToString(), true, net.botCount == b, GUILayout.Width(44))) net.SetBots(b);
                    GUILayout.EndHorizontal();
                    if (net.botCount > 0) { GUILayout.BeginHorizontal(); BotLvButtons(30); GUILayout.EndHorizontal(); } // 봇 난이도 (방장 컴퓨터가 봇을 움직임, Bots.cs)
                    GUILayout.Space(8);
                    bool ok = net.members.Count + net.botCount >= 2;
                    if (Btn(ok ? "게임 시작" : "2명 이상이어야 시작 (봇 추가 가능)", ok, true, GUILayout.Width(320), GUILayout.Height(52))) net.StartMatch();
                    GUILayout.Label("시작하면 모두 종족을 골라요 (" + (int)Abil.PickTime + "초, 겹치기 없음, 안 고르면 자동).", sSmall);
                }
                else
                {
                    GUILayout.Label(net.members.Count == 0 ? "방장 컴퓨터에 연결 중…" : "방장이 시작하길 기다리는 중… (봇 " + net.botCount + ")", sLabel);
                }
            }
            if (net.status.Length > 0) GUILayout.Label("<color=" + Hx(CDim) + ">" + net.status + "</color>", sLabel);
            if (net.error.Length > 0) GUILayout.Label("<color=" + Hx(CBad) + ">" + net.error + "</color>", sLabel);
            GUILayout.FlexibleSpace();
            if (Btn(net.InSession ? "방 나가기" : "← 홈으로", !net.busy, false, GUILayout.Width(160)))
            {
                if (net.InSession) net.Leave(); else netLobby = false;
                net.error = "";
            }
            GUILayout.EndArea();
        }
    }
}
