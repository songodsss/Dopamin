using UnityEngine;

namespace Dopamin
{
    // ---------- 탈락 연출 (모두가 같이 봄) ----------
    // 어느 기지든 부서지면, 판에 있는 모두(온라인 포함, 관전자 포함)의 카메라가 그 기지로 넘어가
    // 슬로모션으로 무너지는 걸 보고, 영화처럼 위아래 검은 띠 + 자막이 나옴. 끝나면 원래 카메라로.
    // - Eliminate()가 방장/손님 모두에서 불리므로 (GameSystems.cs, GameNet.cs 스냅샷) 여기서는 각자 화면만 처리
    // - 연출 중엔 이동/점프만 막음 (모두 똑같이 멈추니 불공평하지 않음). 상점 창은 숨겼다가 다시 보여 줌
    public partial class Game
    {
        public const float KillCamLen = 4.6f;     // 실제 시간(초)
        const float KillSlowLen = 3.0f;           // 이 동안 슬로모션
        const float KillSlowScale = 0.3f;
        const float KillEaseLen = 0.7f;           // 슬로모션에서 보통 속도로 돌아오는 시간

        Miner kcTarget, kcBy;
        float kcT = -1f, kcYaw0, kcRestoreScale = 1f;
        public bool KillCamOn { get { return kcT >= 0f && kcTarget != null; } }

        void StartKillCam(Miner p, Miner by)
        {
            if (p == null || p.site == null) return;
            if (!KillCamOn) kcRestoreScale = Time.timeScale > 1f ? Time.timeScale : 1f; // 관전 빨리 감기 중이었으면 끝나고 되돌림
            kcTarget = p; kcBy = by; kcT = 0f;
            // 지금 카메라가 있는 쪽에서 출발해 기지 주위를 천천히 돎 (갑자기 반대편으로 튀지 않게)
            Vector3 d = cam != null ? cam.transform.position - p.site.pos : Vector3.forward;
            kcYaw0 = Mathf.Atan2(d.x, d.z);
            Time.timeScale = KillSlowScale;
            bigMap = false;
        }

        void UpdateKillCam()
        {
            if (!KillCamOn) return;
            kcT += Time.unscaledDeltaTime;
            if (menuOpen && !Net.Online) { Time.timeScale = 1f; return; } // 혼자 하다 일시정지하면 그대로 둠
            if (kcT < KillSlowLen) Time.timeScale = KillSlowScale;
            else if (kcT < KillSlowLen + KillEaseLen) Time.timeScale = Mathf.Lerp(KillSlowScale, 1f, U.Sstep(KillSlowLen, KillSlowLen + KillEaseLen, kcT));
            else Time.timeScale = 1f;
            if (kcT >= KillCamLen) EndKillCam();
        }

        void EndKillCam()
        {
            kcT = -1f; kcTarget = null; kcBy = null;
            Time.timeScale = kcRestoreScale; kcRestoreScale = 1f;
            snapCam = true; // 원래 따라가던 사람에게 바로 돌아감
        }

        // Game.LateUpdate 에서 부름: 연출 중이면 카메라를 기지 쪽으로 놓고 true
        bool KillCamCamera()
        {
            if (!KillCamOn || cam == null) return false;
            Vector3 c = kcTarget.site.pos;
            float k = Mathf.Clamp01(kcT / KillCamLen);
            float e = U.Sstep(0f, 1f, k);
            float yaw = kcYaw0 + e * 0.9f;            // 약 50도 천천히 돎
            float dist = Mathf.Lerp(30f, 19f, e);     // 천천히 다가감
            float h = Mathf.Lerp(15f, 8f, e);
            Vector3 cp = c + new Vector3(Mathf.Sin(yaw) * dist, h, Mathf.Cos(yaw) * dist);
            cp.y = Mathf.Max(cp.y, U.H(cp.x, cp.z) + 2f);
            Vector3 look = c + Vector3.up * Mathf.Lerp(4f, 2.5f, e);
            // 처음 순간엔 쾅 흔들림
            float sh = Mathf.Max(0f, 0.6f - kcT) * 1.2f;
            cam.transform.position = cp + Random.insideUnitSphere * sh;
            cam.transform.LookAt(look);
            RenderSettings.fogEndDistance = Mathf.Max(RenderSettings.fogEndDistance, 160f);
            RenderSettings.fogStartDistance = Mathf.Max(RenderSettings.fogStartDistance, 50f);
            return true;
        }

        // 위아래 검은 띠 + 자막
        void DrawKillCam()
        {
            if (!KillCamOn) return;
            float inK = Mathf.Clamp01(kcT / 0.35f), outK = Mathf.Clamp01((KillCamLen - kcT) / 0.4f);
            float a = Mathf.Min(inK, outK);
            float bar = VH * 0.12f * a;
            Fill(new Rect(0, 0, VW, bar), Color.black);
            Fill(new Rect(0, VH - bar, VW, bar), Color.black);

            var p = kcTarget;
            string col = Hx(p.race.col);
            string who = p == me ? "내 기지" : "<color=" + col + ">" + p.name + "</color> 기지";
            string title = who + " 파괴!";
            string sub;
            if (p == me) sub = "탈락… 관전하면서 우승자 베팅을 할 수 있어요";
            else if (kcBy == null || kcBy == p) sub = "탈락";
            else sub = (kcBy == me ? "<color=#ffd166>내가</color>" : "<color=" + Hx(kcBy.race.col) + ">" + kcBy.name + "</color>이(가)") + " 탈락시켰어요";
            int left = Alive().Count;
            if (left >= 2) sub += "  ·  남은 기지 " + left;

            // 자막은 살짝 늦게, 아래에서 떠오름
            float tk = Mathf.Clamp01((kcT - 0.25f) / 0.5f) * outK;
            if (tk <= 0f) return;
            var stT = new GUIStyle(sHuge) { fontSize = 54, richText = true };
            var stS = new GUIStyle(sCenter) { fontSize = 22, richText = true };
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, tk);
            float y = VH - bar - 120f + (1f - tk) * 24f;
            UiFonts.ShadowLabel(new Rect(0, y, VW, 70), title, stT, 3f);
            UiFonts.ShadowLabel(new Rect(0, VH - bar + bar * 0.5f - 16f, VW, 32), sub, stS);
            GUI.color = old;
        }
    }
}
