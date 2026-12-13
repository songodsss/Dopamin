using System.Collections;
using UnityEngine;

namespace Dopamin
{
    // 판 끝 자랑 카드 (유저 2026-12-13, 제미나이 그림 3장: 카드 틀 / 순위 배지 4개 / 기록 아이콘 5개)
    //  - 결과 창 "자랑 카드" 버튼 → 화면 가운데에 16:9 카드가 뜸
    //  - 왼쪽 초록 칸 = 내 꾸민 캐릭터(3D, RenderTexture), 왼쪽 위 순위 배지, 위 리본 = 순위 문구
    //  - 오른쪽 5칸 = 잭팟 / 미사일 명중 / 부순 기지 / 버틴 시간 / 받은 별조각
    //  - "저장하기" → 버튼을 숨긴 다음 프레임 끝에 카드 부분만 잘라서 사진 폴더(사진 모드와 같은 곳)에 PNG 저장
    // 그림 원본: /mnt/project-files/ui/ref/brag_*_gemini_ref.png, 들여온 그림: Resources/UI/brag_*.png
    // 좌표는 전부 카드 틀 그림 1344×756 기준 (BragArt)
    static class BragArt
    {
        public const float W = 1344f, H = 756f;
        public static readonly Rect Hole = new Rect(136f, 218f, 502f, 428f);          // 초록이던 캐릭터 칸 (지금은 투명)
        public static readonly Rect Ribbon = new Rect(450f, 58f, 444f, 62f);          // 위 리본 글씨 자리
        public static readonly float[] RowY = { 228f, 313f, 398f, 484f, 570f };      // 오른쪽 기록 칸 5개 (위쪽 y)
        public const float RowX = 717f, RowW = 488f, RowH = 70f;
        // 배지 그림 안 동그라미 가운데 (그림 크기 대비 비율) — 금(왕관) / 은 / 동 / 보라(4등 이하)
        public static readonly Vector2[] BadgeCenter = { new Vector2(147f / 297f, 166f / 316f), new Vector2(149f / 298f, 136f / 285f), new Vector2(142f / 284f, 141f / 285f), new Vector2(137f / 285f, 145f / 289f) };
    }

    public partial class Game
    {
        static Texture2D texBragFrame;
        static readonly Texture2D[] texBragBadge = new Texture2D[4];
        static readonly Texture2D[] texBragIcon = new Texture2D[5];
        bool bragOpen, bragHideUi;
        string bragSaved;
        Transform bragStage;
        Camera bragCam;
        RenderTexture bragRT;
        CharVisual bragVis;
        static readonly Vector3 BragStagePos = new Vector3(6000f, 0f, 6000f);

        static bool BragArtReady()
        {
            if (texBragFrame == null)
            {
                texBragFrame = Resources.Load<Texture2D>("UI/brag_frame");
                for (int i = 0; i < 4; i++) texBragBadge[i] = Resources.Load<Texture2D>("UI/brag_badge" + i);
                for (int i = 0; i < 5; i++) texBragIcon[i] = Resources.Load<Texture2D>("UI/brag_icon" + i);
            }
            return texBragFrame != null;
        }

        void OpenBragCard()
        {
            if (me == null || !BragArtReady()) return;
            bragOpen = true; bragSaved = null; bragHideUi = false;
            BuildBragStage();
            Sfx.Tick();
        }

        void CloseBragCard()
        {
            bragOpen = false; bragHideUi = false;
            DestroyBragStage();
        }

        void BuildBragStage()
        {
            DestroyBragStage();
            bragStage = new GameObject("BragStage").transform;
            bragStage.position = BragStagePos;
            bragVis = new CharVisual(me.race, bragStage);
            CosBuild.Dress(bragVis, Cos.LookFor(me.race.id));
            // 발밑 동그란 받침 (종족 색)
            Toon.Prim(PrimitiveType.Cylinder, bragStage, new Vector3(0, -0.02f, 0), new Vector3(1.9f, 0.04f, 1.9f), Color.Lerp(me.race.col, Color.white, 0.25f), 0.01f);
            var cg = new GameObject("BragCam");
            cg.transform.SetParent(bragStage, false);
            bragCam = cg.AddComponent<Camera>();
            bragCam.clearFlags = CameraClearFlags.SolidColor;
            bragCam.backgroundColor = new Color(0f, 0f, 0f, 0f); // 투명: 카드의 빛 배경이 비쳐 보이게
            bragCam.fieldOfView = 30f;
            bragCam.nearClipPlane = 0.1f; bragCam.farClipPlane = 30f;
            bragCam.depth = -6;
            Vector3 look = BragStagePos + new Vector3(0f, 0.95f, 0f);
            bragCam.transform.position = look + new Vector3(0f, 0.75f, 5.6f);
            bragCam.transform.LookAt(look);
            bragRT = new RenderTexture(1004, 856, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "BragCard" };
            bragCam.targetTexture = bragRT;
        }

        void DestroyBragStage()
        {
            if (bragStage != null) Destroy(bragStage.gameObject);
            if (bragRT != null) { bragRT.Release(); Destroy(bragRT); }
            bragStage = null; bragRT = null; bragCam = null; bragVis = null;
        }

        void UpdateBragStage()
        {
            if (bragVis == null) return;
            float t = Time.unscaledTime;
            bragVis.root.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(t * 0.6f) * 22f, 0f);
            bragVis.Animate(t, 0f, false);
            if (winner == me) CosBuild.Emote(bragVis, Cos.LookFor(me.race.id).emote, t % 4f);
            CosBuild.Bob(bragVis, t);
        }

        int BragRank()
        {
            int i = standings.IndexOf(me);
            return i < 0 ? standings.Count : i + 1;
        }

        // 결과 창 위에 덮어 그림 (ResultScreen.cs 끝에서 부름)
        void DrawBragCard()
        {
            if (!bragOpen) { if (bragStage != null) DestroyBragStage(); return; }
            if (bragStage == null) BuildBragStage();
            if (Event.current.type == EventType.Repaint) UpdateBragStage();

            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.01f, 0.05f, 0.9f));
            float cw = Mathf.Min(VW - 60f, (VH - 150f) * BragArt.W / BragArt.H);
            float k = cw / BragArt.W, ch = BragArt.H * k;
            Rect card = new Rect((VW - cw) / 2f, (VH - ch) / 2f - 30f, cw, ch);
            System.Func<Rect, Rect> R = a => new Rect(card.x + a.x * k, card.y + a.y * k, a.width * k, a.height * k);

            int rank = BragRank();
            Color rc = me.race.col;

            // 1) 캐릭터 칸 바탕: 어두운 하늘 + 종족 색 빛 (틀보다 조금 크게 깔아서 둥근 모서리 틈이 안 보이게)
            Rect hole = R(BragArt.Hole);
            Rect under = new Rect(hole.x - 4 * k, hole.y - 4 * k, hole.width + 8 * k, hole.height + 8 * k);
            Fill(under, Color.Lerp(DB.Hex(0x1b1640), rc, 0.18f));
            LoadCardTex(); // texGlow (Races.cs)
            if (texGlow != null)
            {
                var c0 = GUI.color;
                GUI.color = new Color(rc.r, rc.g, rc.b, 0.75f);
                float gs = hole.height * 1.15f;
                GUI.DrawTexture(new Rect(hole.center.x - gs / 2f, hole.center.y - gs / 2f + 10f * k, gs, gs), texGlow);
                GUI.color = new Color(1f, 1f, 1f, 0.35f);
                float gs2 = hole.height * 0.7f;
                GUI.DrawTexture(new Rect(hole.center.x - gs2 / 2f, hole.center.y - gs2 / 2f, gs2, gs2), texGlow);
                GUI.color = c0;
            }
            // 2) 3D 캐릭터
            if (bragRT != null) GUI.DrawTexture(hole, bragRT, ScaleMode.ScaleAndCrop, true);
            // 3) 카드 틀 (가운데가 뚫린 그림)
            GUI.DrawTexture(card, texBragFrame, ScaleMode.StretchToFill, true);

            // 4) 리본 글씨
            string ribbon = winner == me ? L.T("정착권 획득!") : L.Korean ? rank + "등 · 적응 기록" : L.T("적응 기록") + " #" + rank;
            var stRib = St(sLabel, font: fontT, size: Mathf.RoundToInt(40 * k), align: TextAnchor.MiddleCenter, wrap: false, col: DB.Hex(0x5a2a12));
            GUI.Label(R(BragArt.Ribbon), ribbon, stRib);

            // 5) 순위 배지 (캐릭터 칸 왼쪽 위에 걸침) + 숫자
            var bt = texBragBadge[Mathf.Clamp(rank - 1, 0, 3)];
            if (bt != null)
            {
                float bw = 150f * k, bh = bw * bt.height / bt.width;
                Rect br = new Rect(hole.x - 34f * k, hole.y - 44f * k, bw, bh);
                GUI.DrawTexture(br, bt, ScaleMode.StretchToFill, true);
                var bc = BragArt.BadgeCenter[Mathf.Clamp(rank - 1, 0, 3)];
                Rect nr = new Rect(br.x + bc.x * bw - 50f * k, br.y + bc.y * bh - 40f * k, 100f * k, 80f * k);
                UiFonts.ShadowLabel(nr, rank.ToString(), St(sLabel, font: fontT, size: Mathf.RoundToInt(52 * k), align: TextAnchor.MiddleCenter, wrap: false, col: Color.white), 2f * k);
            }

            // 6) 이름 · 종족 (캐릭터 칸 아래쪽)
            Rect nameBox = new Rect(hole.x + 16f * k, hole.yMax - 66f * k, hole.width - 32f * k, 50f * k);
            Fill(nameBox, new Color(0.06f, 0.04f, 0.14f, 0.72f), 14f * k);
            string nm = me.name + "  <size=" + Mathf.RoundToInt(20 * k) + "><color=" + Hx(Color.Lerp(rc, Color.white, 0.45f)) + ">" + me.race.name + "</color></size>";
            UiFonts.ShadowLabel(nameBox, nm, St(sLabel, font: fontT, size: Mathf.RoundToInt(28 * k), align: TextAnchor.MiddleCenter, wrap: false, rich: true, col: Color.white), 2f * k);

            // 7) 오른쪽 기록 5칸
            float alive = me.dead ? me.deadAt : gameT;
            string[] labels = { L.T("잭팟 횟수"), L.T("미사일 명중"), L.T("부순 기지"), L.T("버틴 시간"), L.T("받은 별조각") };
            string[] vals = {
                me.cosJack + (L.Korean ? "번" : ""), me.cosHits + (L.Korean ? "발" : ""), me.cosKills + (L.Korean ? "개" : ""),
                Mathf.FloorToInt(alive / 60f) + ":" + Mathf.FloorToInt(alive % 60f).ToString("00"),
                "+" + (cosReward != null ? cosReward.total : 0) };
            Color[] vcol = { DB.Hex(0xffd34d), DB.Hex(0xff7a6b), DB.Hex(0x9fe2ff), Color.white, DB.Hex(0xf59bff) };
            var stLab = St(sLabel, font: fontT, size: Mathf.RoundToInt(26 * k), align: TextAnchor.MiddleLeft, wrap: false, col: DB.Hex(0xd9d2f5));
            for (int i = 0; i < 5; i++)
            {
                Rect row = R(new Rect(BragArt.RowX, BragArt.RowY[i], BragArt.RowW, BragArt.RowH));
                var ic = texBragIcon[i];
                if (ic != null)
                {
                    float ih = row.height * 0.86f, iw = ih * ic.width / ic.height;
                    if (iw > ih * 1.4f) { iw = ih * 1.4f; ih = iw * ic.height / ic.width; }
                    GUI.DrawTexture(new Rect(row.x + 12f * k + (ih * 1.4f - iw) / 2f, row.center.y - ih / 2f, iw, ih), ic, ScaleMode.StretchToFill, true);
                }
                float tx = row.x + 12f * k + row.height * 0.86f * 1.4f + 12f * k;
                GUI.Label(new Rect(tx, row.y, row.xMax - tx, row.height), labels[i], stLab);
                var stVal = St(sLabel, font: fontT, size: Mathf.RoundToInt(36 * k), align: TextAnchor.MiddleRight, wrap: false, col: vcol[i]);
                UiFonts.ShadowLabel(new Rect(tx, row.y, row.xMax - tx - 20f * k, row.height), vals[i], stVal, 2f * k);
            }

            if (bragHideUi) return; // 찍는 중: 버튼·안내 숨김

            // 8) 버튼
            float by = card.yMax + 18f;
            if (GUI.Button(new Rect(VW / 2f - 250f, by, 240f, 52f), L.T("저장하기"), St(sBtnPri, size: 21))) { Sfx.Tick(); StartCoroutine(BragCapture(card)); }
            if (GUI.Button(new Rect(VW / 2f + 10f, by, 240f, 52f), L.T("닫기"), St(sBtn, size: 21))) { Sfx.Tick(); CloseBragCard(); }
            if (bragSaved != null)
            {
                Rect sr = new Rect(VW / 2f - 420f, by + 58f, 840f, 28f);
                GUI.Label(sr, L.T("저장했어요: ") + bragSaved, St(sSmall, align: TextAnchor.MiddleCenter, wrap: false, clip: TextClipping.Clip));
                if (GUI.Button(new Rect(VW / 2f - 80f, by + 88f, 160f, 34f), L.T("폴더 열기"), St(sBtn, size: 15)))
                    Application.OpenURL("file://" + System.IO.Path.GetDirectoryName(bragSaved).Replace('\\', '/'));
            }
        }

        IEnumerator BragCapture(Rect card)
        {
            bragHideUi = true;
            yield return null;                    // 버튼 없는 화면이 한 번 그려지게
            yield return new WaitForEndOfFrame();
            float s = uiScale;
            int x = Mathf.Clamp(Mathf.RoundToInt(card.x * s), 0, Screen.width - 1);
            int w = Mathf.Clamp(Mathf.RoundToInt(card.width * s), 1, Screen.width - x);
            int h = Mathf.Clamp(Mathf.RoundToInt(card.height * s), 1, Screen.height);
            int y = Mathf.Clamp(Screen.height - Mathf.RoundToInt(card.yMax * s), 0, Screen.height - h); // 화면 픽셀은 아래가 0
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(x, y, w, h), 0, 0);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            bragHideUi = false;
            string dir;
            try { dir = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures), "Jackpot Survival"); System.IO.Directory.CreateDirectory(dir); }
            catch (System.Exception) { dir = System.IO.Path.Combine(Application.persistentDataPath, "Screenshots"); System.IO.Directory.CreateDirectory(dir); }
            string path = System.IO.Path.Combine(dir, "card_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            try { System.IO.File.WriteAllBytes(path, png); bragSaved = path; Snd.Tone(1800f, 0.04f, 1, 0.35f); Snd.Tone(600f, 0.08f, 3, 0.3f, -200f); }
            catch (System.Exception e) { Debug.LogWarning("자랑 카드 저장 실패: " + e.Message); Toast(L.T("저장하지 못했어요"), 1); }
        }
    }
}
