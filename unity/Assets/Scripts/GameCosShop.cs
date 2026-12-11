using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // 꾸미기 상점 화면: 유저가 뽑아 온 제미나이 UI 그림(2026-12-06)대로
    //  복숭아→보라 하늘 배경 + 별자리, 위 가운데 "꾸미기 상점" 현판, 오른쪽 위 별조각 알약,
    //  왼쪽 별빛 패널(스포트라이트 + 받침대 위 캐릭터), 오른쪽 아이콘 탭 + 아이템 카드(그림 + 상태 알약), 아래 큰 노란 사기 버튼
    public partial class Game
    {
        // ---------- 아이템 그림 (따로 찍어서 카드에 붙임) ----------
        Camera thumbCam;
        readonly Dictionary<string, RenderTexture> thumbs = new Dictionary<string, RenderTexture>();
        readonly List<string> thumbQ = new List<string>();
        static readonly Vector3 ThumbPos = new Vector3(7000f, 0f, 7000f);

        static bool HasThumb(CosItem it)
        {
            if (it == null) return false;
            switch (it.slot)
            {
                case "hat": return it.id != "hat_none";
                case "face": return it.id != "face_none";
                case "drill": case "trail": case "base": case "ride": return true;
            }
            return false;
        }

        Texture Thumb(string id)
        {
            RenderTexture rt;
            if (thumbs.TryGetValue(id, out rt) && rt != null && rt.IsCreated()) return rt; // 창 크기 바꾸기 등으로 그림이 날아가면 다시 찍음
            if (!thumbQ.Contains(id)) thumbQ.Add(id);
            return null;
        }

        void UpdateThumbs()
        {
            if (thumbQ.Count == 0) return;
            if (thumbCam == null)
            {
                var g = new GameObject("ThumbCam");
                g.transform.position = ThumbPos + new Vector3(0, 0, 10f);
                thumbCam = g.AddComponent<Camera>();
                thumbCam.enabled = false;
                thumbCam.clearFlags = CameraClearFlags.SolidColor;
                thumbCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                thumbCam.orthographic = true;
                thumbCam.nearClipPlane = 0.1f; thumbCam.farClipPlane = 30f;
            }
            for (int n = 0; n < 2 && thumbQ.Count > 0; n++)
            {
                string id = thumbQ[0];
                thumbQ.RemoveAt(0);
                RenderThumb(id);
            }
        }

        void RenderThumb(string id)
        {
            bool item = id.StartsWith(IconPre); // 가방·단축칸 아이템 그림 (ItemIcons.cs)
            var it = item ? null : Cos.Item(id);
            if (!item && it == null) return;
            var root = new GameObject("thumb_" + id).transform;
            root.position = ThumbPos;
            try
            {
                if (item) BuildItemIcon(id.Substring(IconPre.Length), root);
                else switch (it.slot)
                {
                    case "hat": CosBuild.Hat(id, root, "jelly"); break;
                    case "face": CosBuild.Face(id, root, "rock"); break;
                    case "base":
                        {
                            // 카드 그림은 산호색으로 (실제로는 판의 종족 색)
                            System.Action<float> an;
                            var inner = new GameObject("in").transform; inner.SetParent(root, false);
                            inner.localRotation = Quaternion.Euler(0, 20f, 0);
                            BaseBuild.Make(id, inner, DB.Hex(0xff8a6a), out an);
                            if (an != null) an(0.4f);
                            break;
                        }
                    case "drill":
                        {
                            var inner = new GameObject("in").transform; inner.SetParent(root, false);
                            inner.localRotation = CosRef2.IsGunDrill(id) ? CosRef2.GunThumbRot : Quaternion.Euler(0, 0, -35f);
                            CosBuild.Drill(id, inner);
                            break;
                        }
                    case "ride":
                        {
                            var inner = new GameObject("in").transform; inner.SetParent(root, false);
                            inner.localRotation = Quaternion.Euler(0, 35f, 0);
                            RideShape(id, DB.Hex(0xff8a6a), inner);
                            break;
                        }
                    case "trail":
                        {
                            var inner = new GameObject("in").transform; inner.SetParent(root, false);
                            inner.localRotation = Quaternion.Euler(0, 0, -40f);
                            if (!CosBuild.Missile(id, inner))
                            {
                                Toon.Prim(PrimitiveType.Cylinder, inner, Vector3.zero, new Vector3(1, 1.5f, 1), DB.Hex(0xf4f0ff), 0.04f);
                                Toon.Prim(PrimitiveType.Sphere, inner, new Vector3(0, 1.6f, 0), new Vector3(1, 1.4f, 1), DB.Hex(0xe8505b), 0.04f);
                            }
                            break;
                        }
                }
                // 크기에 맞춰 카메라 맞춤 (살짝 위 앞에서)
                var rs = root.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return;
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                Vector3 dir = item ? Quaternion.Euler(-22f, 28f, 0) * Vector3.forward : Quaternion.Euler(18f, -24f, 0) * Vector3.forward; // 아이템은 살짝 위에서
                thumbCam.transform.position = b.center + dir * 12f;
                thumbCam.transform.LookAt(b.center);
                thumbCam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 1.15f + 0.02f;
                RenderTexture old;
                if (thumbs.TryGetValue(id, out old) && old != null) old.Release();
                var rt = new RenderTexture(item ? 128 : 200, item ? 128 : 200, 16, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                thumbCam.targetTexture = rt;
                thumbCam.Render();
                thumbCam.targetTexture = null;
                thumbs[id] = rt;
            }
            finally { DestroyImmediate(root.gameObject); }
        }

        // ---------- 받침대 (미리보기 무대) ----------
        void BuildPedestal(Transform stage)
        {
            Color rose = DB.Hex(0xb57a6c), roseD = DB.Hex(0x8a5a52), cream = DB.Hex(0xffe8cf), gold = DB.Hex(0xf2c040);
            var p = new GameObject("pedestal").transform;
            p.SetParent(stage, false);
            Geo.Obj(Geo.Lathe("ped_base", new[] { new Vector2(2.35f, -0.95f), new Vector2(2.4f, -0.6f), new Vector2(2.25f, -0.5f), new Vector2(2.15f, -0.12f), new Vector2(2.3f, -0.05f), new Vector2(0f, -0.04f) }, 48), p, Vector3.zero, rose, 0.02f);
            Geo.Obj(Geo.Lathe("ped_top", new[] { new Vector2(2.22f, -0.06f), new Vector2(2.25f, 0f), new Vector2(0f, 0.01f) }, 48), p, Vector3.zero, cream, 0.015f, cream * 0.15f);
            Geo.Obj(Geo.Tube("ped_rim", Geo.Circle(2.27f, 48), k => 0.05f, 6, false, 1f, 1f, true), p, new Vector3(0, -0.02f, 0), new Vector3(90f, 0, 0), Vector3.one, gold, 0.01f, gold * 0.2f);
            Geo.Obj(Geo.Tube("ped_band", Geo.Circle(2.36f, 48), k => 0.04f, 6, false, 1f, 1f, true), p, new Vector3(0, -0.62f, 0), new Vector3(90f, 0, 0), Vector3.one, roseD, 0.01f);
            // 앞면 장식: 가운데 큰 별(빛남), 양옆 작은 별, 톱니
            Vector3 front = new Vector3(0, -0.33f, 2.22f);
            Toon.Prim(PrimitiveType.Cube, p, front + new Vector3(0, 0, -0.04f), new Vector3(1.3f, 0.42f, 0.1f), roseD, 0.01f);
            Geo.Obj(Geo.Slab("ped_star", Geo.StarPts(5, 0.24f, 0.11f), 0.08f), p, front + new Vector3(0, 0, 0.04f), Vector3.zero, Vector3.one, DB.Hex(0xffe27a), 0.008f, DB.Hex(0x8a6a20));
            for (int s = -1; s <= 1; s += 2)
            {
                Geo.Obj(Geo.Slab("ped_star_s", Geo.StarPts(5, 0.1f, 0.045f), 0.05f), p, front + new Vector3(s * 0.45f, 0.02f, 0.03f), Vector3.zero, Vector3.one, gold, 0.006f, gold * 0.3f);
                float a = s * 0.75f;
                var gear = Geo.Obj(Geo.Frame("ped_gear", Geo.StarPts(8, 0.22f, 0.17f), Geo.Ellipse(0.08f, 0.08f, 16).GetRange(0, 16).ConvertAll(v => v), 0.05f), p, Vector3.zero, Vector3.zero, Vector3.one, roseD * 0.9f, 0.006f);
                gear.transform.localPosition = new Vector3(Mathf.Sin(a) * 2.25f, -0.33f, Mathf.Cos(a) * 2.25f);
                gear.transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
            }
            // 무대 뒤 반짝 별 몇 개 (그림의 별빛 배경)
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Sin(i * 2.7f) * 4.5f, y = 1.2f + Mathf.Abs(Mathf.Sin(i * 1.9f)) * 3.5f, z = -3.5f - (i % 3);
                Toon.Prim(PrimitiveType.Sphere, p, new Vector3(x, y, z), Vector3.one * (0.05f + (i % 3) * 0.03f), Color.white, 0f, Color.white * 0.7f);
            }
        }

        // ---------- 그리기 도우미 ----------
        static readonly Dictionary<string, Texture2D> gradCache = new Dictionary<string, Texture2D>();
        static Texture2D Grad(Color top, Color bottom)
        {
            string k = ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            Texture2D t;
            if (gradCache.TryGetValue(k, out t) && t != null) return t;
            t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 64; i++) t.SetPixel(0, i, Color.Lerp(bottom, top, i / 63f));
            t.Apply();
            gradCache[k] = t;
            return t;
        }
        static void GradFill(Rect r, Color top, Color bottom, float radius = 0f)
        {
            GUI.DrawTexture(r, Grad(top, bottom), ScaleMode.StretchToFill, true, 0f, Color.white, 0f, radius);
        }
        static Texture2D coneTex;
        static Texture2D ConeTex()
        {
            if (coneTex != null) return coneTex;
            int w = 128, h = 256;
            coneTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = 1f - y / (float)(h - 1);          // 0 = 위
                    float half = Mathf.Lerp(0.12f, 0.5f, v);     // 아래로 갈수록 넓게
                    float d = Mathf.Abs(x / (float)(w - 1) - 0.5f) / half;
                    float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d * 0.3f) * Mathf.Lerp(0.55f, 0.25f, v);
                    coneTex.SetPixel(x, y, new Color(1f, 0.92f, 0.78f, a));
                }
            coneTex.Apply();
            return coneTex;
        }

        GUIStyle shopSt;
        GUIStyle St(int size, TextAnchor a = TextAnchor.MiddleCenter, bool bold = true)
        {
            if (shopSt == null) shopSt = new GUIStyle(sLabel) { wordWrap = false, richText = true };
            var s = new GUIStyle(shopSt) { fontSize = size, alignment = a, font = bold ? fontT : font }; // 굵은 글씨 = 둥근 제목 글꼴
            return s;
        }
        static void Shadowed(Rect r, string text, GUIStyle s, Color c, Color sh, float off = 2f)
        {
            var old = s.normal.textColor;
            s.normal.textColor = sh;
            GUI.Label(new Rect(r.x + off * 0.5f, r.y + off, r.width, r.height), text, s);
            s.normal.textColor = c;
            GUI.Label(r, text, s);
            s.normal.textColor = old;
        }
        static string Strip(string rich) { return System.Text.RegularExpressions.Regex.Replace(rich, "<.*?>", ""); }

        // 동그란 알약 (상태, 가격)
        void Pill(Rect r, string text, Color fg, Color bg)
        {
            Fill(r, bg, r.height / 2f);
            Shadowed(r, text, St(Mathf.RoundToInt(r.height * 0.52f)), fg, new Color(0, 0, 0, 0.35f), 1.5f);
        }

        // 큰 버튼 (그라데이션 알약). 누르면 true
        bool BigBtn(Rect r, string text, Color top, Color bottom, Color fg, bool enabled = true)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Fill(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0.25f, 0.12f, 0.2f, 0.35f), r.height / 2f);
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), enabled ? DB.Hex(0xfff3dc) : new Color(1, 1, 1, 0.4f), (r.height + 6) / 2f);
            Color t2 = enabled ? (hover ? Color.Lerp(top, Color.white, 0.15f) : top) : Color.Lerp(top, Color.gray, 0.6f);
            Color b2 = enabled ? bottom : Color.Lerp(bottom, Color.gray, 0.6f);
            GradFill(r, t2, b2, r.height / 2f);
            Fill(new Rect(r.x + r.height * 0.3f, r.y + 5, r.width - r.height * 0.6f, r.height * 0.28f), new Color(1, 1, 1, 0.28f), r.height * 0.14f);
            Shadowed(r, text, St(Mathf.RoundToInt(r.height * 0.4f)), fg, new Color(0.3f, 0.15f, 0.05f, 0.45f), 2f);
            if (!enabled) return false;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // 탭 아이콘 대신 쓸 대표 아이템
        static string TabIcon(string slot)
        {
            switch (slot)
            {
                case "hat": return "hat_helmet";
                case "face": return "face_round";
                case "drill": return "drill_base";
                case "trail": return "trail_comet";
                case "base": return "base_dome";
                case "ride": return "ride_sled";
            }
            return null;
        }
        static string TabGlyph(string slot)
        {
            switch (slot)
            {
                case "emote": return "♪";
                case "title": return "「」";
                case "skin": return "✦";
            }
            return "?";
        }

        // ---------- 꾸미기 상점 화면 ----------
        void DrawCosRoom()
        {
            var e = Event.current;
            Color brown = DB.Hex(0x5a3020), cream = DB.Hex(0xfff3dc), lav = DB.Hex(0xc6b2ee);
            // 배경: 위 복숭아 → 아래 보라
            GradFill(new Rect(0, 0, VW, VH), DB.Hex(0xf6b98e), DB.Hex(0x8e78c4));
            // 별자리 (흐린 점과 선)
            for (int i = 0; i < 26; i++)
            {
                float sx0 = Mathf.Repeat(Mathf.Sin(i * 12.9f) * 43758.5f, 1f) * VW, sy0 = Mathf.Repeat(Mathf.Sin(i * 78.2f) * 12345.6f, 1f) * VH;
                float twk = 0.35f + 0.25f * Mathf.Sin(T * 2f + i);
                Fill(new Rect(sx0, sy0, 4, 4), new Color(1, 1, 1, twk), 2f);
                if (i % 3 != 0)
                {
                    float x2 = Mathf.Repeat(Mathf.Sin((i + 1) * 12.9f) * 43758.5f, 1f) * VW, y2 = Mathf.Repeat(Mathf.Sin((i + 1) * 78.2f) * 12345.6f, 1f) * VH;
                    if (Mathf.Abs(x2 - sx0) < 220 && Mathf.Abs(y2 - sy0) < 160)
                    {
                        var m = GUI.matrix;
                        float ang = Mathf.Atan2(y2 - sy0, x2 - sx0) * Mathf.Rad2Deg, len = Mathf.Sqrt((x2 - sx0) * (x2 - sx0) + (y2 - sy0) * (y2 - sy0));
                        GUIUtility.RotateAroundPivot(ang, new Vector2(sx0 + 2, sy0 + 2));
                        Fill(new Rect(sx0 + 2, sy0 + 1.5f, len, 1.2f), new Color(1, 1, 1, 0.18f));
                        GUI.matrix = m;
                    }
                }
            }

            // 위 가운데 현판
            Rect ban = new Rect(VW / 2f - 230, -14, 460, 86);
            Fill(new Rect(ban.x - 4, ban.y, ban.width + 8, ban.height + 4), cream, 26f);
            GradFill(ban, DB.Hex(0xf7c08a), DB.Hex(0xe58c5c), 24f);
            Shadowed(new Rect(ban.x, ban.y + 14, ban.width, 64), L.T("꾸미기 상점"), St(36), cream, DB.Hex(0x8a4a2a), 3f);
            Shadowed(new Rect(ban.x + 22, ban.y + 22, 40, 30), "★", St(22), DB.Hex(0xffe27a), DB.Hex(0x8a4a2a), 1.5f);
            Shadowed(new Rect(ban.xMax - 62, ban.y + 30, 40, 30), "★", St(18), DB.Hex(0xffe27a), DB.Hex(0x8a4a2a), 1.5f);

            // 오른쪽 위 별조각 알약
            Rect sp = new Rect(VW - 330, 20, 300, 66);
            Fill(new Rect(sp.x - 4, sp.y - 4, sp.width + 8, sp.height + 8), DB.Hex(0xffcf5a), 37f);
            GradFill(sp, DB.Hex(0x7a4438), DB.Hex(0x5a2e2a), 33f);
            Fill(new Rect(sp.x + 8, sp.y + 7, 52, 52), DB.Hex(0xfff0b0), 26f);
            Shadowed(new Rect(sp.x + 8, sp.y + 5, 52, 52), "★", St(38), DB.Hex(0xffc93c), DB.Hex(0xa06a10), 1.5f);
            Shadowed(new Rect(sp.x + 64, sp.y, sp.width - 80, sp.height), Cos.Shards.ToString("N0"), St(32, TextAnchor.MiddleRight), Color.white, new Color(0, 0, 0, 0.4f), 2f);
            int achDone = 0; foreach (var ac in Cos.Achs) if (Cos.Done(ac)) achDone++;
            Shadowed(new Rect(sp.x, sp.yMax + 6, sp.width, 22), L.T("별조각 · 테스트 기록 ") + achDone + "/" + Cos.Achs.Length, St(14), cream, new Color(0.3f, 0.1f, 0.2f, 0.5f), 1.2f);
            if (Cos.TestUnlockAll) Shadowed(new Rect(sp.x, sp.yMax + 28, sp.width, 22), L.T("테스트 모드: 전부 열림"), St(14), DB.Hex(0x7dffa8), new Color(0.1f, 0.2f, 0.1f, 0.6f), 1.2f);

            // 왼쪽 위 홈 버튼
            Rect hb = new Rect(28, 22, 150, 54);
            if (BigBtn(hb, L.T("◀ 홈으로"), DB.Hex(0xf0b8b0), DB.Hex(0xd88a8a), cream) || (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape))
            {
                Sfx.Tick(); cosOpen = false; return;
            }

            // ---------- 왼쪽: 별빛 패널 + 받침대 미리보기 ----------
            float top = 104f, bottomUI = 96f;
            float ph = VH - top - bottomUI - 20f, pw = Mathf.Min(ph * 0.82f, VW * 0.36f);
            Rect pv = new Rect(30, top, pw, ph);
            Fill(new Rect(pv.x - 5, pv.y - 5, pv.width + 10, pv.height + 10), DB.Hex(0xf6d2b4), 30f);
            GradFill(pv, DB.Hex(0x2a1e58), DB.Hex(0x4a3684), 26f);
            for (int i = 0; i < 22; i++)
            {
                float px0 = pv.x + 14 + Mathf.Repeat(Mathf.Sin(i * 3.1f) * 9871.3f, 1f) * (pv.width - 28), py0 = pv.y + 14 + Mathf.Repeat(Mathf.Sin(i * 7.7f) * 4567.1f, 1f) * (pv.height * 0.7f);
                float s = 2f + (i % 3);
                Fill(new Rect(px0, py0, s, s), new Color(1, 1, 1, 0.4f + 0.3f * Mathf.Sin(T * 3f + i)), s / 2f);
            }
            GUI.DrawTexture(new Rect(pv.x + pv.width * 0.1f, pv.y, pv.width * 0.8f, pv.height * 0.86f), ConeTex(), ScaleMode.StretchToFill, true);
            if (cosRT != null) GUI.DrawTexture(pv, cosRT, ScaleMode.ScaleAndCrop, true, 0f, Color.white, 0f, 26f);
            if (e.type == EventType.MouseDrag && pv.Contains(e.mousePosition)) { cosYaw += e.delta.x * 0.6f; e.Use(); }
            var look = PreviewLook();
            var title = Cos.Item(look.title);
            string nameTag = (title != null && look.title != "title_none" ? "「" + title.name + "」 " : "") + L.T("나");
            Shadowed(new Rect(pv.x, pv.y + 14, pv.width, 30), nameTag, St(20), cream, new Color(0, 0, 0, 0.5f), 2f);
            Shadowed(new Rect(pv.x, pv.yMax - 30, pv.width, 22), L.T("드래그해서 돌려보기"), St(13, TextAnchor.MiddleCenter, false), new Color(1, 1, 1, 0.75f), new Color(0, 0, 0, 0.4f), 1f);

            // 종족 고르기 (패널 아래 알약)
            string race = CosRace;
            Rect rb = new Rect(pv.x, pv.yMax + 14, pv.width, 70);
            Fill(rb, new Color(0.35f, 0.2f, 0.45f, 0.55f), 22f);
            if (BigBtn(new Rect(rb.x + 8, rb.y + 10, 50, 50), "◀", DB.Hex(0xfff0dc), DB.Hex(0xf0c8a8), brown)) { Sfx.Tick(); cosRaceIdx--; if (CurSlot == "skin") cosSelId = null; }
            if (BigBtn(new Rect(rb.xMax - 58, rb.y + 10, 50, 50), "▶", DB.Hex(0xfff0dc), DB.Hex(0xf0c8a8), brown)) { Sfx.Tick(); cosRaceIdx++; if (CurSlot == "skin") cosSelId = null; }
            int lv = Cos.Level(race), xp = Cos.Xp(race);
            Shadowed(new Rect(rb.x + 60, rb.y + 6, rb.width - 120, 30), DB.Race(race).name + "  <size=15>Lv " + lv + "</size>", St(21), cream, new Color(0, 0, 0, 0.45f), 2f);
            if (lv < Cos.LvXp.Length)
            {
                int a = Cos.LvXp[lv - 1], b = Cos.LvXp[lv];
                Bar(new Rect(rb.x + 80, rb.y + 40, rb.width - 160, 10), (xp - a) / (float)(b - a), DB.Hex(0xffd36b));
                Shadowed(new Rect(rb.x, rb.y + 50, rb.width, 18), L.T("다음 레벨까지 ") + (b - xp) + L.T("판"), St(12, TextAnchor.MiddleCenter, false), new Color(1, 1, 1, 0.8f), new Color(0, 0, 0, 0.3f), 1f);
            }
            else Shadowed(new Rect(rb.x, rb.y + 40, rb.width, 22), L.T("최고 레벨!"), St(14), CGood, new Color(0, 0, 0, 0.4f), 1f);

            // ---------- 오른쪽: 탭 ----------
            float x = pv.xMax + 30, w = VW - x - 30;
            int nt = Cos.Slots.Length;
            float tw = (w - (nt - 1) * 6) / nt, th = 78f;
            for (int i = 0; i < nt; i++)
            {
                Rect tr = new Rect(x + i * (tw + 6), top, tw, th);
                bool on = i == cosTab;
                Rect body = new Rect(tr.x, tr.y + (on ? 0 : 8), tr.width, tr.height - (on ? 0 : 8) + 14);
                Fill(new Rect(body.x - 2, body.y - 2, body.width + 4, body.height + 2), on ? DB.Hex(0xf2a46a) : new Color(1, 1, 1, 0.35f), 16f);
                GradFill(body, on ? DB.Hex(0xfff6e6) : DB.Hex(0xf0c4b4), on ? DB.Hex(0xffe2c4) : DB.Hex(0xd8a49c), 14f);
                string slot0 = Cos.Slots[i];
                string ic = TabIcon(slot0);
                Rect ir = new Rect(tr.x + tw / 2f - 22, body.y + 4, 44, 40);
                var tex = ic != null ? Thumb(ic) : null;
                if (tex != null) GUI.DrawTexture(ir, tex, ScaleMode.ScaleToFit, true);
                else Shadowed(ir, TabGlyph(slot0), St(26), on ? DB.Hex(0xe0803a) : DB.Hex(0x8a5a4a), new Color(1, 1, 1, 0.6f), 1f);
                Shadowed(new Rect(tr.x, body.y + 44, tw, 24), Cos.SlotNames[i], St(tw < 110 ? 13 : 15), on ? brown : DB.Hex(0x7a4a3e), new Color(1, 1, 1, 0.55f), 1f);
                if (GUI.Button(tr, GUIContent.none, GUIStyle.none)) { Sfx.Tick(); cosTab = i; cosSelId = null; cosScroll = Vector2.zero; }
            }

            // ---------- 아이템 카드 격자 ----------
            string slot = CurSlot;
            var items = new List<CosItem>();
            foreach (var it in Cos.Items) if (it.slot == slot && !(it.slot == "flag" && it.id != "flag_base")) items.Add(it);
            var order = new List<CosItem>(items);
            items.Sort((p, q) => p.Tier != q.Tier ? p.Tier.CompareTo(q.Tier) : order.IndexOf(p).CompareTo(order.IndexOf(q)));
            float gy = top + th + 4, actH = 110f;
            Rect grid = new Rect(x, gy, w, VH - gy - actH - 26);
            Fill(new Rect(grid.x - 3, grid.y - 3, grid.width + 6, grid.height + 6), new Color(1, 1, 1, 0.3f), 22f);
            Fill(grid, new Color(0.36f, 0.26f, 0.52f, 0.62f), 20f);
            Rect list = new Rect(grid.x + 12, grid.y + 12, grid.width - 24, grid.height - 24);
            int cols = list.width > 900 ? 5 : list.width > 640 ? 4 : 3;
            float gap = 12f, cw = (list.width - 18 - (cols - 1) * gap) / cols, ch = cw * 0.95f;
            int rows = (items.Count + cols - 1) / cols;
            cosScroll = GUI.BeginScrollView(list, cosScroll, new Rect(0, 0, list.width - 18, rows * (ch + gap)));
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                Rect cr = new Rect((i % cols) * (cw + gap), (i / cols) * (ch + gap), cw, ch);
                // 안 보이는 줄은 건너뜀 (그림 요청도 안 함)
                if (cr.yMax < cosScroll.y - 10 || cr.y > cosScroll.y + list.height + 10) continue;
                bool sel = cosSelId == it.id, eq = IsEquipped(it, race), own = Cos.OwnsFor(it.id, race);
                int tier = it.Tier;
                Color edge = sel ? DB.Hex(0xffd36b) : tier > 0 ? Cos.TierCols[tier] : new Color(1, 1, 1, 0.55f);
                if (sel) Fill(new Rect(cr.x - 4, cr.y - 4, cr.width + 8, cr.height + 8), new Color(1f, 0.85f, 0.4f, 0.35f + 0.15f * Mathf.Sin(T * 4f)), 20f);
                Fill(new Rect(cr.x - 2, cr.y - 2, cr.width + 4, cr.height + 4), edge, 18f);
                GradFill(cr, sel ? DB.Hex(0xf6e2b8) : DB.Hex(0xcdbbf0), sel ? DB.Hex(0xd9b880) : DB.Hex(0x9e88cc), 16f);
                Fill(new Rect(cr.x + 8, cr.y + 6, cr.width - 16, cr.height * 0.18f), new Color(1, 1, 1, 0.22f), 10f);
                if (tier >= 4) Fill(cr, new Color(1, 1, 1, 0.06f + 0.05f * Mathf.Sin(T * 3f)), 16f);
                // 그림
                Rect icon = new Rect(cr.x + cw * 0.17f, cr.y + 8, cw * 0.66f, ch * 0.54f);
                if (HasThumb(it))
                {
                    var tx = Thumb(it.id);
                    if (tx != null) GUI.DrawTexture(icon, tx, ScaleMode.ScaleToFit, true);
                    else Shadowed(icon, "…", St(28), new Color(1, 1, 1, 0.6f), Color.clear, 0f);
                }
                else if (it.slot == "skin") Fill(new Rect(icon.center.x - icon.height * 0.3f, icon.center.y - icon.height * 0.3f, icon.height * 0.6f, icon.height * 0.6f), Color.Lerp(DB.Race(race).col, it.c1, 0.5f), icon.height * 0.3f);
                else Shadowed(icon, TabGlyph(it.slot), St(Mathf.RoundToInt(icon.height * 0.5f)), Color.white, new Color(0.3f, 0.2f, 0.5f, 0.6f), 2f);
                if (tier > 0)
                {
                    Rect bdg = new Rect(cr.x + 8, cr.y + 8, 40, 20);
                    Fill(bdg, Cos.TierCols[tier], 10f);
                    GUI.Label(bdg, "<b><color=#2a1a3a>" + Cos.TierNames[tier] + "</color></b>", St(12));
                }
                if (eq)
                {
                    Rect ck = new Rect(cr.xMax - 34, cr.y + 6, 28, 28);
                    Fill(ck, DB.Hex(0xfff3dc), 14f); Fill(new Rect(ck.x + 2, ck.y + 2, 24, 24), DB.Hex(0xc8902a), 12f);
                    GUI.Label(ck, "<color=#ffffff>✓</color>", St(17));
                }
                Shadowed(new Rect(cr.x + 4, cr.y + ch * 0.6f, cr.width - 8, 24), it.name, St(cw < 150 ? 13 : 15), Color.white, new Color(0.25f, 0.15f, 0.35f, 0.75f), 1.5f);
                Rect pill = new Rect(cr.x + 10, cr.yMax - ch * 0.2f - 6, cr.width - 20, ch * 0.2f);
                string stt; Color fg;
                ShopStatus(it, race, own, eq, out stt, out fg);
                Pill(pill, stt, fg, new Color(0.24f, 0.17f, 0.36f, 0.85f));
                var ach = Cos.AchOf(it);
                if (ach != null && !own) Bar(new Rect(pill.x + 10, pill.yMax + 2, pill.width - 20, 3), Cos.Progress(ach) / (float)ach.target, Cos.TierCols[ach.tier]);
                if (GUI.Button(cr, GUIContent.none, GUIStyle.none)) { Sfx.Tick(); cosSelId = it.id; cosEmoteT = 0f; }
            }
            GUI.EndScrollView();

            // ---------- 아래: 설명 + 큰 버튼 ----------
            Rect ar = new Rect(x, VH - actH - 14, w, actH);
            var si = cosSelId == null ? null : Cos.Item(cosSelId);
            float bw = Mathf.Min(270f, w * 0.3f);
            Rect buy = new Rect(ar.xMax - bw, ar.y + 14, bw, 82);
            Rect back = new Rect(buy.x - 190, ar.y + 24, 172, 62);
            Rect info = new Rect(ar.x + 6, ar.y + 6, back.x - ar.x - 20, ar.height - 12);
            if (si == null)
            {
                Shadowed(new Rect(info.x, info.y + 8, info.width, 30), L.T("아이템을 누르면 왼쪽에서 미리 볼 수 있어요"), St(18, TextAnchor.MiddleLeft), cream, new Color(0.3f, 0.15f, 0.35f, 0.6f), 1.5f);
                var ds = St(14, TextAnchor.UpperLeft, false); ds.wordWrap = true;
                Shadowed(new Rect(info.x, info.y + 42, info.width, 54),
                    slot == "skin" ? L.T("종족 스킨은 종족마다 따로예요. 지금은 ") + DB.Race(race).name + L.T(" 것만 바뀌고, ") + DB.Race(race).name + L.T("으로 변신할 때 보여요. ◀ ▶ 로 다른 종족도 골라 두세요. 종족 레벨 = 그 종족 적응 기록 (그 종족으로 한 판 수)")
                    : L.T("판에서 어떤 종족이 걸려도 자동으로 적용돼요. 별조각은 판이 끝나면 순위, 잭팟, 명중, 버틴 시간만큼 받아요."), ds, new Color(1, 1, 1, 0.9f), new Color(0.3f, 0.15f, 0.35f, 0.5f), 1f);
                BigBtn(buy, L.T("사기"), DB.Hex(0xffe27a), DB.Hex(0xffa53c), DB.Hex(0x7a3a10), false);
            }
            else
            {
                bool own = Cos.OwnsFor(si.id, race), eq = IsEquipped(si, race);
                Shadowed(new Rect(info.x, info.y + 4, info.width, 32), si.name + "  <size=14>" + Cos.SlotName(si.slot) + "</size>", St(22, TextAnchor.MiddleLeft), cream, new Color(0.3f, 0.15f, 0.35f, 0.6f), 2f);
                var sa = Cos.AchOf(si);
                string desc = si.desc.Length > 0 ? si.desc : (si.slot == "title" ? L.T("이름 앞에 붙는 칭호") : " ");
                if (sa != null) desc += "\n[" + Cos.TierNames[sa.tier] + L.T(" 테스트 기록] ") + sa.name + "  " + Cos.Progress(sa) + "/" + sa.target + " " + sa.unit;
                var ds = St(15, TextAnchor.UpperLeft, false); ds.wordWrap = true;
                Shadowed(new Rect(info.x, info.y + 40, info.width, 60), desc, ds, Color.white, new Color(0.3f, 0.15f, 0.35f, 0.5f), 1f);
                Color yt = DB.Hex(0xffe27a), yb = DB.Hex(0xffa53c), ink = DB.Hex(0x7a3a10);
                if (si.id == "aura")
                {
                    if (own) { if (BigBtn(buy, eq ? L.T("끄기") : L.T("켜기"), yt, yb, ink)) { Sfx.Tick(); Cos.SetAura(race, !eq); } }
                    else BigBtn(buy, L.T("종족 Lv 2"), yt, yb, ink, false);
                }
                else if (eq) BigBtn(buy, L.T("✓ 장착 중"), DB.Hex(0xb8f4c0), DB.Hex(0x6ac884), DB.Hex(0x1a5a2a), false);
                else if (own) { if (BigBtn(buy, L.T("장착하기"), DB.Hex(0xb8ecff), DB.Hex(0x5ab0f0), DB.Hex(0x10386a))) { Sfx.Coin(); Equip(si, race); } }
                else if (si.unlock == "")
                {
                    bool can = Cos.Shards >= si.price;
                    if (BigBtn(buy, "★ " + si.price + L.T(" 사기"), yt, yb, ink, can)) { if (Cos.Buy(si)) { Sfx.Coin(); Equip(si, race); } }
                    if (!can) Shadowed(new Rect(buy.x, buy.yMax + 2, buy.width, 18), L.T("별조각 ") + (si.price - Cos.Shards) + L.T(" 모자라요"), St(13), DB.Hex(0xffe0e0), new Color(0.4f, 0.1f, 0.1f, 0.6f), 1f);
                }
                else
                {
                    BigBtn(buy, L.T("잠김"), yt, yb, ink, false);
                    if (sa != null) Bar(new Rect(buy.x + 20, buy.yMax + 4, buy.width - 40, 6), Cos.Progress(sa) / (float)sa.target, Cos.TierCols[sa.tier]);
                }
            }
            if (BigBtn(back, L.T("되돌리기"), DB.Hex(0xf4eef8), DB.Hex(0xc8bcd8), DB.Hex(0x4a3a5a), si != null)) { Sfx.Tick(); cosSelId = null; }
        }

        void ShopStatus(CosItem it, string race, bool own, bool eq, out string text, out Color fg)
        {
            if (it.id == "aura") { text = own ? (eq ? L.T("켜짐") : L.T("꺼짐")) : L.T("종족 Lv 2"); fg = own ? CGood : DB.Hex(0xffb0b8); return; }
            if (eq) { text = L.T("장착 중"); fg = DB.Hex(0x8affa0); return; }
            if (own) { text = L.T("보유"); fg = DB.Hex(0xb8ffc8); return; }
            if (it.unlock == "") { text = "★ " + it.price; fg = Cos.Shards >= it.price ? DB.Hex(0xffe27a) : DB.Hex(0xffb0b8); return; }
            if (it.unlock.StartsWith("lv:")) { text = L.T("종족 Lv ") + it.unlock.Substring(3); fg = DB.Hex(0xffb0b8); return; }
            var a = Cos.AchOf(it);
            text = a != null ? L.T("잠김 ") + Cos.Progress(a) + "/" + a.target : L.T("잠김");
            fg = DB.Hex(0xffb0b8);
        }
    }
}
