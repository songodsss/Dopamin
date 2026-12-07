using UnityEngine;

namespace Dopamin
{
    // ---------- 탈락 연출 (모두가 같이 봄) ----------
    // 1) 마지막 한 방: 기지를 0으로 만들 미사일이 발사되는 순간부터, 판에 있는 모두(온라인 포함, 관전자 포함)의
    //    카메라가 그 미사일을 따라감. 쏜 사람이 낀 미사일 스킨(모양·꼬리)이 날아가는 걸 보고,
    //    다 와 갈 때 기지 옆으로 카메라가 넘어가 아주 느리게 꽂히며 스킨별 터짐 효과까지 보임
    // 2) 기지 파괴: 이어서 무너지는 기지 주위를 슬로모션으로 돌며 다가감. 영화처럼 위아래 검은 띠 + 자막
    // 3) 마지막 기지였으면: 연출이 다 끝난 뒤에 우승자를 자기 기지로 텔레포트하고 승리 화면 (GameSystems.GameOver)
    // - 미사일은 방장/손님 모두 각자 화면에서 날아가고(SpawnMissile), 탈락은 모두에서 Eliminate()가 불림
    //   → 여기서는 각자 화면만 처리. 모두 같은 순간에 같이 느려지니 공평함
    // - 연출 중엔 이동/점프만 막음. HUD·상점 창은 숨겼다가 다시 보여 줌
    // - 연결이 끊겨 탈락하는 경우처럼 미사일 없이 부서지면 2)만 나옴
    public partial class Game
    {
        // 2) 기지 파괴 단계 (실제 시간, 초)
        public const float KillCamLen = 4.6f;
        const float KillSlowLen = 3.0f;
        const float KillSlowScale = 0.3f;
        const float KillEaseLen = 0.7f;
        // 1) 미사일 단계: 날아가는 동안은 조금 느리게, 꽂히기 직전엔 아주 느리게
        const float KcFlyScale = 0.8f;
        const float KcImpactScale = 0.22f;
        const float KcSlowFrom = 0.74f;     // 비행 진행도(0~1)가 이 이상이면 기지 옆 카메라 + 아주 느리게
        const float KcAfterHit = 1.6f;      // 꽂힌 뒤 탈락 소식을 기다리는 최대 시간(온라인 손님은 방장 판정을 기다림)

        Miner kcTarget, kcBy;
        Missile kcMissile;                  // 따라가는 마지막 미사일 (없으면 기지 단계)
        float kcT = -1f, kcYaw0, kcRestoreScale = 1f, kcHitT = -1f;
        Vector3 kcCamPos, kcLook;
        bool kcSmooth;
        public bool KillCamOn { get { return kcT >= 0f && kcTarget != null; } }

        // SpawnMissile 직후: 이 미사일이 기지를 0으로 만들 한 방이면 발사부터 따라감
        void KillCamOnLaunch(Missile ms)
        {
            if (ms == null || ms.guard || ms.target == null || ms.target.dead || gameOver) return;
            if (KillCamOn) return; // 이미 다른 탈락 연출 중
            // 먼저 꽂힐 다른 미사일까지 셈 (그 미사일들이 깎은 뒤에도 남는 체력)
            int hp = ms.target.baseHP;
            foreach (var o in missiles) if (o != ms && o.target == ms.target && !o.guard) hp -= MissileDmgOf(o.big);
            if (hp <= 0 || hp > MissileDmgOf(ms.big)) return; // 이미 다른 미사일이 끝내거나, 이걸로는 안 끝남
            kcRestoreScale = Time.timeScale > 1f ? Time.timeScale : 1f;
            kcTarget = ms.target; kcBy = ms.from; kcMissile = ms; kcT = 0f; kcHitT = -1f;
            kcSmooth = false;
            Time.timeScale = KcFlyScale;
            bigMap = false;
        }

        // Eliminate() 에서 부름: 기지 단계로 (미사일을 따라오던 중이면 카메라를 끊지 않고 이어감)
        void StartKillCam(Miner p, Miner by)
        {
            if (p == null || p.site == null) return;
            bool cont = KillCamOn && kcTarget == p;
            if (!KillCamOn) kcRestoreScale = Time.timeScale > 1f ? Time.timeScale : 1f; // 관전 빨리 감기 중이었으면 끝나고 되돌림
            kcTarget = p; kcBy = by; kcMissile = null; kcT = 0f; kcHitT = -1f;
            // 지금 카메라가 있는 쪽에서 출발해 기지 주위를 천천히 돎 (갑자기 반대편으로 튀지 않게)
            Vector3 d = cam != null ? cam.transform.position - p.site.pos : Vector3.forward;
            kcYaw0 = Mathf.Atan2(d.x, d.z);
            kcSmooth = cont; // 미사일에서 이어지면 부드럽게 넘어감
            Time.timeScale = KillSlowScale;
            bigMap = false;
        }

        void UpdateKillCam()
        {
            if (!KillCamOn) return;
            kcT += Time.unscaledDeltaTime;
            if (menuOpen && !Net.Online) { Time.timeScale = 1f; return; } // 혼자 하다 일시정지하면 그대로 둠
            if (kcMissile != null)
            {
                if (missiles.Contains(kcMissile))
                {
                    float k = Mathf.Clamp01(kcMissile.time / 3.5f);
                    Time.timeScale = Mathf.Lerp(KcFlyScale, KcImpactScale, U.Sstep(KcSlowFrom - 0.06f, KcSlowFrom + 0.06f, k));
                }
                else if (kcMissile.intercepted) EndKillCam(); // 방어 연구원 요격 (발사 때 정해져서 보통은 안 옴)
                else
                {
                    // 꽂힘. 방장(혼자)은 바로 Eliminate → StartKillCam 이 불려 여기 안 옴. 손님은 방장 판정을 잠깐 기다림
                    if (kcHitT < 0f) kcHitT = kcT;
                    Time.timeScale = KcImpactScale;
                    if (kcTarget.dead) StartKillCam(kcTarget, kcBy);
                    else if (kcT - kcHitT > KcAfterHit) EndKillCam(); // 안 끝났으면(체력 어긋남 등) 그냥 돌아감
                }
                return;
            }
            if (kcT < KillSlowLen) Time.timeScale = KillSlowScale;
            else if (kcT < KillSlowLen + KillEaseLen) Time.timeScale = Mathf.Lerp(KillSlowScale, 1f, U.Sstep(KillSlowLen, KillSlowLen + KillEaseLen, kcT));
            else Time.timeScale = 1f;
            if (kcT >= KillCamLen) EndKillCam();
        }

        void EndKillCam()
        {
            kcT = -1f; kcTarget = null; kcBy = null; kcMissile = null;
            Time.timeScale = kcRestoreScale; kcRestoreScale = 1f;
            snapCam = true; // 원래 따라가던 사람에게 바로 돌아감
            if (winPending) ShowVictory(); // 마지막 기지가 다 터진 다음에 승리 (GameSystems.cs)
        }

        // 카메라를 원하는 곳으로 (처음엔 바로, 그다음은 부드럽게)
        void KcPlace(Vector3 want, Vector3 look, float speed)
        {
            want.y = Mathf.Max(want.y, U.H(want.x, want.z) + 2f);
            if (!kcSmooth) { kcCamPos = want; kcLook = look; kcSmooth = true; }
            else
            {
                float s = Mathf.Min(1f, Time.unscaledDeltaTime * speed);
                kcCamPos = Vector3.Lerp(kcCamPos, want, s);
                kcLook = Vector3.Lerp(kcLook, look, Mathf.Min(1f, s * 1.6f));
            }
            cam.transform.position = kcCamPos;
            cam.transform.LookAt(kcLook);
        }

        // Game.LateUpdate 에서 부름: 연출 중이면 카메라를 놓고 true
        bool KillCamCamera()
        {
            if (!KillCamOn || cam == null) return false;
            RenderSettings.fogEndDistance = Mathf.Max(RenderSettings.fogEndDistance, 200f);
            RenderSettings.fogStartDistance = Mathf.Max(RenderSettings.fogStartDistance, 70f);
            Vector3 c = kcTarget.site.pos;

            if (kcMissile != null)
            {
                Vector3 flat = new Vector3(kcMissile.b.x - kcMissile.a.x, 0f, kcMissile.b.z - kcMissile.a.z);
                Vector3 fwd = flat.sqrMagnitude > 1f ? flat.normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, fwd);
                bool alive = missiles.Contains(kcMissile) && kcMissile.t != null;
                float k = alive ? Mathf.Clamp01(kcMissile.time / 3.5f) : 1f;
                float sz = kcMissile.big ? 1.6f : 1f; // 큰 미사일은 조금 떨어져서
                if (alive && k < KcSlowFrom)
                {
                    Vector3 mp = kcMissile.t.position;
                    if (k < 0.12f)
                        KcPlace(kcMissile.a - fwd * 10f * sz + side * 12f * sz + Vector3.up * 3f, mp + Vector3.up * 2f, 6f); // 발사: 발사대 옆에서 올려다봄
                    else
                    {
                        // 비행: 미사일 뒤 옆에서 따라가며 스킨 모양과 꼬리를 보여 줌 (미사일은 +Y가 앞)
                        Vector3 dir = kcMissile.t.up;
                        Vector3 back = new Vector3(dir.x, dir.y * 0.5f, dir.z).normalized;
                        KcPlace(mp - back * 13f * sz + side * 6f * sz + Vector3.up * 3.5f, mp + dir * 4f, 5f);
                    }
                }
                else
                {
                    // 꽂히기 직전 ~ 꽂힘: 기지 옆에 서서, 날아드는 미사일과 스킨별 터짐을 정면으로
                    Vector3 cp = c - fwd * 8f + side * 24f * sz + Vector3.up * 7f;
                    Vector3 look = alive ? Vector3.Lerp(kcMissile.t.position, c + Vector3.up * 3f, 0.55f) : c + Vector3.up * 3f;
                    KcPlace(cp, look, alive ? 3.2f : 2f);
                    Vector3 d = cp - c; kcYaw0 = Mathf.Atan2(d.x, d.z); // 기지 단계가 이 자리에서 이어서 돌도록
                }
                return true;
            }

            float e = U.Sstep(0f, 1f, Mathf.Clamp01(kcT / KillCamLen));
            float yaw = kcYaw0 + e * 0.9f;            // 약 50도 천천히 돎
            float dist = Mathf.Lerp(30f, 19f, e);     // 천천히 다가감
            float h = Mathf.Lerp(15f, 8f, e);
            KcPlace(c + new Vector3(Mathf.Sin(yaw) * dist, h, Mathf.Cos(yaw) * dist), c + Vector3.up * Mathf.Lerp(4f, 2.5f, e), 2.5f);
            float sh = Mathf.Max(0f, 0.6f - kcT) * 1.2f; // 터지는 순간엔 쾅 흔들림
            if (sh > 0f) cam.transform.position += Random.insideUnitSphere * sh;
            return true;
        }

        // 위아래 검은 띠 + 자막
        void DrawKillCam()
        {
            if (!KillCamOn) return;
            bool fly = kcMissile != null;
            float inK = Mathf.Clamp01(kcT / 0.35f);
            float outK = fly ? 1f : Mathf.Clamp01((KillCamLen - kcT) / 0.4f);
            float a = fly ? inK : Mathf.Min(kcSmooth && kcT < 0.35f ? 1f : inK, outK); // 미사일에서 이어지면 띠 그대로
            float bar = VH * 0.12f * a;
            Fill(new Rect(0, 0, VW, bar), Color.black);
            Fill(new Rect(0, VH - bar, VW, bar), Color.black);

            var p = kcTarget;
            string who = p == me ? "내 기지" : "<color=" + Hx(p.race.col) + ">" + p.name + "</color> 기지";
            string byName = kcBy == null || kcBy == p ? null : kcBy == me ? "<color=#ffd166>내</color>" : "<color=" + Hx(kcBy.race.col) + ">" + kcBy.name + "</color>의";
            string title, sub;
            if (fly)
            {
                title = "마지막 한 방!";
                string mname = kcMissile.big ? "큰 미사일" : "미사일";
                sub = (byName != null ? byName + " " + mname : mname) + " → " + who;
            }
            else
            {
                title = who + " 파괴!";
                if (p == me) sub = "탈락… 관전하면서 우승자 베팅을 할 수 있어요";
                else if (byName == null) sub = "탈락";
                else sub = (kcBy == me ? "<color=#ffd166>내가</color>" : "<color=" + Hx(kcBy.race.col) + ">" + kcBy.name + "</color>이(가)") + " 탈락시켰어요";
                int left = Alive().Count;
                if (left >= 2) sub += "  ·  남은 기지 " + left;
            }

            float tk = Mathf.Clamp01((kcT - 0.25f) / 0.5f) * outK; // 자막은 살짝 늦게, 아래에서 떠오름
            if (tk <= 0f) return;
            var stT = new GUIStyle(sHuge) { fontSize = fly ? 44 : 54, richText = true };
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
