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
                foreach (var it in Cos.Items) if (it.slot == slot_ && !it.unlock.StartsWith("lv:")) list.Add(it);
                return list[rnd.Next(list.Count)].id;
            };
            return new CosLook
            {
                hat = Pick("hat", "hat_helmet"), face = Pick("face", "face_none"), flag = Pick("flag", "flag_base"),
                trail = Pick("trail", "trail_base"), emote = Pick("emote", "emote_hop"), basecol = "col_race",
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
            return it == null || p.look.title == "title_none" ? p.name : "「" + it.name + "」 " + p.name;
        }

        // ---------- 매 프레임 ----------
        void UpdateCos(float dt)
        {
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
                    else if (p.emoteId == "emote_float" && U.Chance(dt * 8f)) fx.Puff(p.pos + Vector3.up * 1.2f + Random.insideUnitSphere * 0.9f, DB.Hex(0xfff38a), 0.12f, 0.6f, Vector3.up * 0.6f, 0.5f);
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

        // ---------- 미사일 궤적 ----------
        // true 면 기본 연기 대신 이걸로 그림
        bool CosTrail(Miner from, Vector3 p, Vector3 dir)
        {
            return from != null && TrailPuff(from.look.trail, p, dir, 1f);
        }

        bool TrailPuff(string id, Vector3 p, Vector3 dir, float size)
        {
            Vector3 back = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
            switch (id)
            {
                case "trail_rainbow":
                    {
                        Color c = Color.HSVToRGB(Mathf.Repeat(T * 0.6f, 1f), 0.65f, 1f);
                        fx.Puff(p, c, 0.7f * size, 1.4f, null, 1.5f);
                        return true;
                    }
                case "trail_heart":
                    fx.Puff(p, U.Chance(0.5f) ? DB.Hex(0xff5a8a) : DB.Hex(0xffb0d0), 0.55f * size, 1.1f, null, 1.5f);
                    if (U.Chance(0.25f)) fx.Puff(p + Random.insideUnitSphere * 0.8f * size, DB.Hex(0xff2a6a), 0.3f * size, 0.6f, null, 2f);
                    return true;
                case "trail_star":
                    fx.Puff(p, DB.Hex(0xfff6c0), 0.35f * size, 0.7f, null, 1f);
                    for (int i = 0; i < 2; i++) fx.Puff(p + Random.insideUnitSphere * 1.2f * size, U.Chance(0.5f) ? DB.Hex(0xfff38a) : Color.white, 0.18f * size, U.R(0.6f, 1.4f), Random.insideUnitSphere, 0.3f);
                    return true;
                case "trail_ice":
                    fx.Puff(p, U.Chance(0.6f) ? DB.Hex(0x9fe8ff) : Color.white, 0.6f * size, 1.2f, null, 1.2f);
                    return true;
                case "trail_toxic":
                    fx.Puff(p, U.Chance(0.6f) ? DB.Hex(0x7dff5a) : DB.Hex(0x3a8a2a), U.R(0.4f, 0.8f) * size, 1.3f, new Vector3(0, -0.6f, 0), 1.6f);
                    return true;
                case "trail_firework":
                    fx.Puff(p, Color.HSVToRGB(Random.value, 0.6f, 1f), 0.4f * size, 0.8f, Random.insideUnitSphere * 2f * size, 0.6f);
                    fx.Puff(p - back * 0.6f * size, DB.Hex(0xffe45c), 0.3f * size, 0.4f, null, 0.5f);
                    return true;
            }
            return false;
        }

        // 미사일이 떨어졌을 때 (불꽃놀이 궤적이면 폭죽)
        void CosImpact(Miner from, Vector3 at)
        {
            if (from == null || from.look.trail != "trail_firework") return;
            for (int k = 0; k < 3; k++)
            {
                Vector3 c = at + new Vector3(U.R(-6, 6), U.R(10, 18), U.R(-6, 6));
                Color col = Color.HSVToRGB(Random.value, 0.65f, 1f);
                for (int i = 0; i < 18; i++) fx.Puff(c, col, 0.4f, 1.2f, Random.onUnitSphere * 9f, 0.3f);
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
            cosReward = Cos.Finish(me.race.id, rank, me.cosJack, me.cosHits, gameT / 60f, rank == 1);
            Toast("별조각 +" + cosReward.total + " (홈 화면 꾸미기에서 써요)", 2);
            foreach (var u in cosReward.unlocked) Toast("새로 열림: " + u, 2);
        }

        void CosOnEliminated(Miner p)
        {
            if (p == me) CosFinishMe(Alive().Count + 1);
        }

        void CosOnGameOver()
        {
            if (winner == me) CosFinishMe(1);
            else if (me != null && !me.dead) CosFinishMe(2);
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
        string cosVisRace, cosVisKey, cosFlagKey, cosDrillKey;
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
            cosStage = null; cosRT = null; cosCam = null; cosVis = null; cosFlag = null; cosDrill = null; cosMissile = null;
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
            if (L.emote == "emote_float" && slot == "emote" && U.Chance(dt * 8f)) fx.Puff(wc + Vector3.up * 1.2f + Random.insideUnitSphere * 0.9f, DB.Hex(0xfff38a), 0.12f, 0.6f, Vector3.up * 0.6f, 0.5f);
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
            // 미사일 궤적: 작은 미사일이 빙빙 돎
            if (slot == "trail")
            {
                if (cosMissile == null)
                {
                    cosMissile = new GameObject("missile").transform;
                    cosMissile.SetParent(cosStage, false);
                    Toon.Prim(PrimitiveType.Cylinder, cosMissile, Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), DB.Hex(0xf4f0ff), 0.02f);
                    Toon.Prim(PrimitiveType.Sphere, cosMissile, new Vector3(0, 0.32f, 0), new Vector3(0.22f, 0.3f, 0.22f), DB.Hex(0xe8505b), 0.02f);
                }
                float a = T * 1.6f;
                Vector3 lp = new Vector3(Mathf.Cos(a) * 1.9f, 1.3f + Mathf.Sin(a * 2f) * 0.3f, Mathf.Sin(a) * 1.9f);
                Vector3 dir = new Vector3(-Mathf.Sin(a), Mathf.Cos(a * 2f) * 0.3f, Mathf.Cos(a)).normalized;
                cosMissile.localPosition = lp;
                cosMissile.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                Vector3 wp = cosMissile.position;
                if (U.Chance(dt * 40f) && !TrailPuff(L.trail, wp - dir * 0.3f, dir, 0.35f))
                    fx.Puff(wp - dir * 0.3f, U.Pick(new[] { DB.Hex(0xffc04d), DB.Hex(0xdcd4e8) }), 0.22f, 0.8f, null, 2f);
            }
            if (cosMissile != null) cosMissile.gameObject.SetActive(slot == "trail");
            // 카메라
            float dist = flagTab ? 7.6f : slot == "trail" ? 8.5f : 6f;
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
            foreach (var it in Cos.Items) if (it.slot == slot) items.Add(it);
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
                GUI.Label(new Rect(cr.x + tx, cr.y + 8, cr.width - tx - 8, 24), "<b>" + it.name + "</b>", sLabel);
                GUI.Label(new Rect(cr.x + tx, cr.y + 34, cr.width - tx - 8, 20), StatusText(it, race, own, eq), sSmall);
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
                GUI.Label(new Rect(dr.x + 18, dr.y + 48, dr.width - 240, 60), si.desc.Length > 0 ? si.desc : " ", sLabel);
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
                else GUI.Label(br, "<color=" + Hx(CBad) + ">잠김</color>", new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter });
            }
        }

        string StatusText(CosItem it, string race, bool own, bool eq)
        {
            if (it.id == "aura") return own ? (eq ? "<color=" + Hx(CGood) + ">켜짐</color>" : "<color=" + Hx(CDim) + ">꺼짐</color>") : "<color=" + Hx(CBad) + ">종족 Lv 2</color>";
            if (eq) return "<color=" + Hx(CGood) + ">장착 중</color>";
            if (own) return "<color=" + Hx(CDim) + ">가지고 있음</color>";
            if (it.unlock == "") return "<color=" + (Cos.Shards >= it.price ? "#fff38a" : Hx(CBad)) + ">★ " + it.price + "</color>";
            if (it.unlock.StartsWith("lv:")) return "<color=" + Hx(CBad) + ">종족 Lv " + it.unlock.Substring(3) + "</color>";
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
