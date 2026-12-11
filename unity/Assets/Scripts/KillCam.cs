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
    // - 스킨이 주인공: 스킨 미사일은 꽂힐 때 기본 주황 폭발을 안 냄. 마지막 한 방이면 스킨 터짐을 크게 보여 주고,
    //   잠깐(KcCollapseSkin) 뒤에야 기지가 그 스킨 색으로 무너짐 → 두 폭발이 한데 뭉개지지 않음
    // - 카메라는 건물/언덕에 안 가리는 자리를 골라 감 (KcClear/KcFindView). 그래도 가리는 건 반투명
    public partial class Game
    {
        // 2) 기지 파괴 단계 (실제 시간, 초)
        // 유저(2026-12-08): 탈락마다 다 길어서 판이 늘어짐 → 우승이 정해지는 마지막 기지만 길게(미사일 추적 + 긴 슬로모션),
        // 중간 탈락은 미사일 추적 없이 기지만 짧게 보여 주고 바로 돌아감
        // 유저(2026-12-09): 마지막 기지가 터지자마자 내 기지로 돌아옴 → 무너짐·버섯구름까지 다 본 뒤(보통 속도로 KcHoldLen 더) 넘어감
        const float KcHoldLen = 3.0f;
        public const float KillCamLen = 6.2f + KcHoldLen - 1f; // 느리게 4.4 + 풀림 0.8 + 보통 속도로 지켜보기 3.0
        const float KillSlowLen = 4.4f;
        const float KillSlowScale = 0.3f;
        const float KillEaseLen = 0.8f;
        const float KcShortLen = 2.3f, KcShortSlow = 1.1f, KcShortScale = 0.55f, KcShortEase = 0.5f;
        // 1) 미사일 단계: 날아가는 동안은 조금 느리게, 꽂히기 직전엔 아주 느리게
        const float KcFlyScale = 0.8f;
        const float KcImpactScale = 0.22f;
        const float KcSlowFrom = 0.74f;     // 비행 진행도(0~1)가 이 이상이면 기지 옆 카메라 + 아주 느리게
        const float KcAfterHit = 1.6f;      // 꽂힌 뒤 탈락 소식을 기다리는 최대 시간(온라인 손님은 방장 판정을 기다림)
        // 스킨 터짐을 먼저 보여 주는 시간 (게임 시간. 0.3배 슬로모션이라 실제로는 약 1.5초 / 기본 미사일은 약 0.8초)
        const float KcCollapseSkin = 0.45f, KcCollapseBase = 0.25f;

        Miner kcTarget, kcBy;
        Missile kcMissile;                  // 따라가는 마지막 미사일 (없으면 기지 단계)
        float kcT = -1f, kcYaw0, kcRestoreScale = 1f, kcHitT = -1f;
        Vector3 kcCamPos, kcLook;
        bool kcSmooth;
        float kcExtra;                      // 기지 단계 앞에 붙는 "스킨 터짐 감상" 시간 (실제 초)
        float kcDir = 1f, kcLift;           // 기지 주위를 도는 방향, 가리면 위로 올리는 정도(0~1)
        bool kcImpSet;                      // 꽂히기 직전 카메라 자리를 골랐는지
        Vector3 kcImpCam;
        Occ kcSelf;                         // 터지는 기지 자신 (가림 판정에서 뺌)
        Miner kcHitOn; string kcHitTrail; float kcHitAt = -99f; // 마지막으로 꽂힌 미사일 (탈락 판정이 늦게 와도 스킨을 앎)
        bool kcShort;                       // 중간 탈락(짧은 연출)
        float KcSlowLen { get { return (kcShort ? KcShortSlow : KillSlowLen) + kcExtra; } }
        float KcLen { get { return (kcShort ? KcShortLen : KillCamLen) + kcExtra; } }
        float KcScale { get { return kcShort ? KcShortScale : KillSlowScale; } }
        float KcEase { get { return kcShort ? KcShortEase : KillEaseLen; } }
        public bool KillCamOn { get { return kcT >= 0f && kcTarget != null; } }

        // SpawnMissile 직후: 이 미사일이 기지를 0으로 만들 한 방이면 발사부터 따라감
        void KillCamOnLaunch(Missile ms)
        {
            if (ms == null || ms.guard || ms.target == null || ms.target.dead || gameOver) return;
            if (KillCamOn) return; // 이미 다른 탈락 연출 중
            if (Alive(ms.target).Count > 1) return; // 우승이 정해지는 마지막 한 방만 발사부터 따라감
            // 먼저 꽂힐 다른 미사일까지 셈 (그 미사일들이 깎은 뒤에도 남는 체력)
            int hp = ms.target.baseHP;
            foreach (var o in missiles) if (o != ms && o.target == ms.target && !o.guard) hp -= MissileDmgFor(o);
            if (hp <= 0 || hp > MissileDmgFor(ms)) return; // 이미 다른 미사일이 끝내거나, 이걸로는 안 끝남
            kcRestoreScale = Time.timeScale > 1f ? Time.timeScale : 1f;
            kcTarget = ms.target; kcBy = ms.from; kcMissile = ms; kcT = 0f; kcHitT = -1f;
            kcSmooth = false; kcImpSet = false; kcExtra = 0f; kcLift = 0f; kcShort = false;
            kcSelf = KcSelfOcc(ms.target);
            Time.timeScale = KcFlyScale;
            bigMap = false;
        }

        // Eliminate() 에서 부름: 기지 단계로 (미사일을 따라오던 중이면 카메라를 끊지 않고 이어감)
        // delay: 기지가 무너지기 전에 스킨 터짐을 보여 주는 시간 (게임 시간, BaseDestroyFX 와 같음)
        void StartKillCam(Miner p, Miner by, float delay = 0f)
        {
            if (p == null || p.site == null) return;
            bool cont = KillCamOn && kcTarget == p;
            if (!KillCamOn) kcRestoreScale = Time.timeScale > 1f ? Time.timeScale : 1f; // 관전 빨리 감기 중이었으면 끝나고 되돌림
            kcTarget = p; kcBy = by; kcMissile = null; kcT = 0f; kcHitT = -1f;
            kcShort = Alive().Count > 1; // Eliminate 가 p.dead 를 먼저 켬 → 남은 사람이 둘 이상이면 중간 탈락
            kcExtra = delay / KcScale; kcLift = 0f;
            kcSelf = KcSelfOcc(p);
            Vector3 c = p.site.pos, look = c + Vector3.up * 3f;
            if (!cont)
            {
                // 지금 카메라가 있는 쪽에서 출발 (갑자기 반대편으로 튀지 않게). 그 자리가 가리면 가까운 안 가리는 쪽으로
                Vector3 d = cam != null ? cam.transform.position - c : Vector3.forward;
                float y0;
                KcFindView(c, look, Mathf.Atan2(d.x, d.z), 30f, 15f, out y0);
                kcYaw0 = y0;
            }
            // 도는 방향: 끝 자리가 안 가리는 쪽으로
            kcDir = 1f;
            if (!KcClear(KcOrbit(c, kcYaw0 + 0.9f, 19f, 8f), look) && KcClear(KcOrbit(c, kcYaw0 - 0.9f, 19f, 8f), look)) kcDir = -1f;
            kcSmooth = cont; // 미사일에서 이어지면 부드럽게 넘어감
            Time.timeScale = KcScale;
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
            if (kcT < KcSlowLen) Time.timeScale = KcScale;
            else if (kcT < KcSlowLen + KcEase) Time.timeScale = Mathf.Lerp(KcScale, 1f, U.Sstep(KcSlowLen, KcSlowLen + KcEase, kcT));
            else Time.timeScale = 1f;
            if (kcT >= KcLen) EndKillCam();
        }

        void EndKillCam()
        {
            kcT = -1f; kcTarget = null; kcBy = null; kcMissile = null; kcSelf = null; kcExtra = 0f; kcShort = false;
            Time.timeScale = kcRestoreScale; kcRestoreScale = 1f;
            snapCam = true; // 원래 따라가던 사람에게 바로 돌아감
            if (winPending) ShowVictory(); // 마지막 기지가 다 터진 다음에 승리 (GameSystems.cs) → 우승자 기지 비추기 → 시상식
        }

        // ---------- 우승자 기지 비추기 (마지막 폭발 → 이것 → 시상식) ----------
        // 유저(2026-12-09): 완전히 터지고 나서 (우승자) 기지 비춰 주고 시상식 화면으로
        const float WinCamLen = 4.5f;
        float wcT = -1f, wcYaw0;
        public bool WinCamOn { get { return wcT >= 0f && winner != null && !CeremonyOn; } }

        void StartWinCam()
        {
            if (winner == null || winner.site == null) { StartCeremony(); return; }
            wcT = 0f; kcSmooth = false;
            // 기지를 등지고 선 우승자를 정면에서: 카메라는 우승자 앞쪽(기지 반대편), 가리면 가까운 안 가리는 쪽
            Vector3 d = winner.pos - winner.site.pos; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
            winner.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float y0;
            KcFindView(winner.pos, winner.pos + Vector3.up * 1.5f, Mathf.Atan2(d.x, d.z), 13f, 6f, out y0);
            wcYaw0 = y0;
        }

        void UpdateWinCam()
        {
            if (wcT < 0f) return;
            if (CeremonyOn || winner == null) { wcT = -1f; return; }
            wcT += Time.unscaledDeltaTime;
            bool skip = wcT > 0.8f && !menuOpen && (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0) || Pad.Down(PadIn.A));
            if (wcT >= WinCamLen || skip) { wcT = -1f; StartCeremony(); }
        }

        bool WinCamCamera()
        {
            if (!WinCamOn || cam == null) return false;
            float e = U.Sstep(0f, 1f, Mathf.Clamp01(wcT / WinCamLen));
            Vector3 c = winner.pos;
            float yaw = wcYaw0 + e * 0.6f;
            float dist = Mathf.Lerp(16f, 7.5f, e), h = Mathf.Lerp(8f, 2.6f, e);
            // 처음엔 하늘의 불꽃놀이와 기지까지, 다가가며 춤추는 우승자에게
            Vector3 look = Vector3.Lerp(Vector3.Lerp(c, winner.site.pos, 0.4f) + Vector3.up * 6f, c + Vector3.up * 1.3f, e);
            KcPlace(KcOrbit(c, yaw, dist, h), look, 2.2f);
            UpdateOccluders(cam.transform.position, c + Vector3.up * 1.2f, null, Time.unscaledDeltaTime, null, true);
            return true;
        }

        void DrawWinCam()
        {
            if (!WinCamOn) return;
            float bar = VH * 0.12f;
            Fill(new Rect(0, 0, VW, bar), Color.black);
            Fill(new Rect(0, VH - bar, VW, bar), Color.black);
            float tk = Mathf.Clamp01((wcT - 0.3f) / 0.5f) * Mathf.Clamp01((WinCamLen - wcT) / 0.4f);
            if (tk <= 0f) return;
            string who = winner == me ? L.T("<color=#ffd166>내가</color>") : "<color=" + Hx(winner.race.col) + ">" + winner.name + "</color>";
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, tk);
            float y = VH - bar - 120f + (1f - tk) * 24f;
            UiFonts.ShadowLabel(new Rect(0, y, VW, 70), who + L.T(" 적응 성공!"), St(sHuge, size: 54, rich: true), 3f);
            UiFonts.ShadowLabel(new Rect(0, VH - bar + bar * 0.5f - 16f, VW, 32), L.T("마지막까지 기지를 지켰어요  ·  <color=#9a9ab8>Space 건너뛰기</color>"), St(sCenter, size: 22, rich: true));
            GUI.color = old;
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
                    UpdateOccluders(cam.transform.position, mp + Vector3.down * 1.2f, null, Time.unscaledDeltaTime, kcSelf, true);
                }
                else
                {
                    // 꽂히기 직전 ~ 꽂힘: 기지 옆에 서서, 날아드는 미사일과 스킨별 터짐을 정면으로
                    if (!kcImpSet)
                    {
                        // 원래 자리(기지 옆)가 건물·언덕에 가리면, 가까운 안 가리는 각도/높이로 (한 번만 고름)
                        Vector3 pref = -fwd * 8f + side * 24f * sz;
                        float y0;
                        kcImpCam = KcFindView(c, c + Vector3.up * 3f, Mathf.Atan2(pref.x, pref.z), pref.magnitude, 7f, out y0);
                        kcImpSet = true;
                    }
                    Vector3 cp = kcImpCam;
                    Vector3 look = alive ? Vector3.Lerp(kcMissile.t.position, c + Vector3.up * 3f, 0.55f) : c + Vector3.up * 3f;
                    KcPlace(cp, look, alive ? 3.2f : 2f);
                    Vector3 d = cp - c; kcYaw0 = Mathf.Atan2(d.x, d.z); // 기지 단계가 이 자리에서 이어서 돌도록
                    UpdateOccluders(cam.transform.position, c + Vector3.up * 1.5f, null, Time.unscaledDeltaTime, kcSelf, true);
                }
                return true;
            }

            float e = U.Sstep(0f, 1f, Mathf.Clamp01(kcT / KcLen));
            float yaw = kcYaw0 + e * 0.9f * kcDir;    // 약 50도 천천히 돎
            float dist = Mathf.Lerp(30f, 19f, e);     // 천천히 다가감
            float h = Mathf.Lerp(15f, 8f, e);
            Vector3 lk = c + Vector3.up * Mathf.Lerp(4f, 2.5f, e);
            // 돌다가 건물·언덕에 가리면 위로 올라가며 살짝 다가감 (안 가리면 천천히 원래 높이로)
            bool clear = KcClear(KcOrbit(c, yaw, dist * (1f - 0.25f * kcLift), h + kcLift * 16f), lk) && KcClear(KcOrbit(c, yaw, dist, h), lk);
            kcLift = Mathf.MoveTowards(kcLift, clear ? 0f : 1f, Time.unscaledDeltaTime * (clear ? 0.5f : 1.6f));
            KcPlace(KcOrbit(c, yaw, dist * (1f - 0.25f * kcLift), h + kcLift * 16f), lk, 2.5f);
            float sh = kcT < kcExtra ? 0f : Mathf.Max(0f, 0.6f - (kcT - kcExtra)) * 1.2f; // 기지가 터지는 순간엔 쾅 흔들림
            if (sh > 0f) cam.transform.position += Random.insideUnitSphere * sh;
            UpdateOccluders(cam.transform.position, c + Vector3.up * 1.5f, null, Time.unscaledDeltaTime, kcSelf, true); // 그래도 가리는 건 반투명
            return true;
        }

        // ---------- 가리지 않는 카메라 자리 ----------
        static Vector3 KcOrbit(Vector3 c, float yaw, float dist, float h)
        {
            Vector3 p = c + new Vector3(Mathf.Sin(yaw) * dist, h, Mathf.Cos(yaw) * dist);
            p.y = Mathf.Max(p.y, U.H(p.x, p.z) + 2f);
            return p;
        }

        Occ KcSelfOcc(Miner p)
        {
            if (p == null || p.site == null || p.site.tr == null) return null;
            foreach (var o in occs) foreach (var r in o.r) if (r != null && r.transform.IsChildOf(p.site.tr)) return o;
            return null;
        }

        // from → to 사이에 언덕이나 건물(터지는 기지 자신은 빼고)이 없으면 true
        bool KcClear(Vector3 from, Vector3 to)
        {
            for (int i = 1; i < 12; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / 12f);
                if (p.y < U.H(p.x, p.z) + 0.4f) return false;
            }
            foreach (var o in occs) if (o != kcSelf && OccHits(o, from, to)) return false;
            return true;
        }

        // c 주위에서 look 이 잘 보이는 자리: 원하는 방향에서 가까운 순(0, +30, -30, +60…도)으로, 다 가리면 높이를 올려 다시
        Vector3 KcFindView(Vector3 c, Vector3 look, float yaw, float dist, float h, out float gotYaw)
        {
            float[] hs = { h, h * 1.7f, h * 2.6f };
            foreach (float hh in hs)
                for (int s = 0; s <= 12; s++)
                {
                    float y = yaw + ((s + 1) / 2) * 0.5236f * (s % 2 == 1 ? 1f : -1f);
                    Vector3 p = KcOrbit(c, y, dist, hh);
                    if (KcClear(p, look)) { gotYaw = y; return p; }
                }
            gotYaw = yaw;
            return KcOrbit(c, yaw, dist * 0.5f, h * 3.2f); // 그래도 안 되면 거의 바로 위에서
        }

        // ---------- 스킨 터짐이 주인공 ----------
        static bool SkinnedTrail(string id) { return id != null && id != "trail_base" && Cos.Item(id) != null; }

        // 스킨 꼬리 색을 진한(채도 높은) 순으로: 많은 스킨이 첫 색이 하양이라 빛·충격파가 밋밋해지지 않게
        static Color[] SkinCols(string id)
        {
            var c = (Color[])RibbonCols(id).Clone();
            System.Array.Sort(c, (a, b) => KcVivid(b).CompareTo(KcVivid(a)));
            return c;
        }
        static float KcVivid(Color c) { float h, s, v; Color.RGBToHSV(c, out h, out s, out v); return s * (0.4f + v); }

        // 스킨 미사일이 꽂힐 때: 주황 불덩이(Boom) 대신 소리·흔들림·짧은 흰 번쩍임만. 나머지는 스킨 터짐(CosImpact)이 맡음
        void SkinHitBoom(Vector3 pos, float big)
        {
            if (big >= 2f) Snd.BigBoom(VolAt(pos, 220f)); else Snd.Boom(VolAt(pos));
            fx.Puff(pos, Color.white, 1.4f * big, 0.18f, null, 3f);
            float d = me != null ? Vector3.Distance(pos, me.pos) : 999f;
            if (d < 80f) shake = Mathf.Max(shake, (1f - d / 80f) * 1.0f * big);
        }

        // 기지 무너질 때 폭발: 마지막 미사일 스킨 색으로 (cols 가 null 이면 원래 주황 Boom)
        void ThemedBoom(Vector3 pos, float big, Color[] cols)
        {
            if (cols == null) { Boom(pos, big); return; }
            if (big >= 2f) Snd.BigBoom(VolAt(pos, 220f)); else Snd.Boom(VolAt(pos));
            float gy = U.H(pos.x, pos.z);
            LightFlash(pos + Vector3.up, cols[0], 6f * big, 22f * big);
            Shockwave(new Vector3(pos.x, gy + 0.3f, pos.z), cols[cols.Length / 2], 7f * big);
            Shards(pos, (int)(6 * big), new[] { DB.Hex(0x5a3a3a), DB.Hex(0x8a5a4a), cols[0] }, 9f * big, 0.35f, gy);
            for (int i = 0; i < (int)(18 * big); i++)
                fx.Puff(pos, i % 3 == 0 ? DB.Hex(0x5a3a4a) : U.Pick(cols), U.R(0.6f, 1.4f) * big, U.R(0.5f, 1.2f), new Vector3(U.R(-8, 8), U.R(2, 12), U.R(-8, 8)) * big * 0.8f, 2f);
            fx.Puff(pos, Color.Lerp(cols[0], Color.white, 0.6f), 2f * big, 0.4f, null, 4f);
            float d = me != null ? Vector3.Distance(pos, me.pos) : 999f;
            if (d < 80f) shake = Mathf.Max(shake, (1f - d / 80f) * 1.2f * big);
        }

        void KcNoteHit(Missile ms) { kcHitOn = ms.target; kcHitTrail = ms.from != null ? ms.from.look.trail : null; kcHitAt = Time.unscaledTime; }

        // Eliminate 에서: 방금 미사일에 맞아 끝났으면 기지 무너짐을 조금 늦춤 (스킨 미사일이면 더)
        void KcCollapseDelay(Miner p, out float delay, out string theme)
        {
            delay = 0f; theme = null;
            if (kcHitOn != p || Time.unscaledTime - kcHitAt > 2.5f) return;
            if (SkinnedTrail(kcHitTrail)) { delay = KcCollapseSkin; theme = kcHitTrail; }
            else delay = KcCollapseBase;
        }

        // 위아래 검은 띠 + 자막
        void DrawKillCam()
        {
            if (!KillCamOn) return;
            bool fly = kcMissile != null;
            float inK = Mathf.Clamp01(kcT / 0.35f);
            float outK = fly ? 1f : Mathf.Clamp01((KcLen - kcT) / 0.4f);
            float a = fly ? inK : Mathf.Min(kcSmooth && kcT < 0.35f ? 1f : inK, outK); // 미사일에서 이어지면 띠 그대로
            float bar = VH * 0.12f * a;
            Fill(new Rect(0, 0, VW, bar), Color.black);
            Fill(new Rect(0, VH - bar, VW, bar), Color.black);

            var p = kcTarget;
            string who = p == me ? L.T("내 기지") : "<color=" + Hx(p.race.col) + ">" + p.name + L.T("</color> 기지");
            string byName = kcBy == null || kcBy == p ? null : kcBy == me ? L.T("<color=#ffd166>내</color>") : "<color=" + Hx(kcBy.race.col) + ">" + kcBy.name + L.T("</color>의");
            string title, sub;
            if (fly)
            {
                title = L.T("마지막 한 방!");
                string mname = kcMissile.big ? L.T("큰 미사일") : L.T("미사일");
                sub = (byName != null ? byName + " " + mname : mname) + " → " + who;
            }
            else
            {
                title = who + L.T(" 파괴!");
                if (p == me) sub = L.T("탈락… 모선으로 돌아가 관전하며 우승자 베팅을 할 수 있어요");
                else if (byName == null) sub = L.T("탈락");
                else sub = (kcBy == me ? L.T("<color=#ffd166>내가</color>") : "<color=" + Hx(kcBy.race.col) + ">" + kcBy.name + L.T("</color>이(가)")) + L.T(" 탈락시켰어요");
                int left = Alive().Count;
                if (left >= 2) sub += L.T("  ·  남은 기지 ") + left;
            }

            float tk = Mathf.Clamp01((kcT - (fly ? 0f : kcExtra) - 0.25f) / 0.5f) * outK; // 자막은 살짝 늦게, 아래에서 떠오름 (스킨 터짐을 보는 동안은 비워 둠)
            if (tk <= 0f) return;
            var stT = St(sHuge, size: fly ? 44 : 54, rich: true);
            var stS = St(sCenter, size: 22, rich: true);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, tk);
            float y = VH - bar - 120f + (1f - tk) * 24f;
            UiFonts.ShadowLabel(new Rect(0, y, VW, 70), title, stT, 3f);
            UiFonts.ShadowLabel(new Rect(0, VH - bar + bar * 0.5f - 16f, VW, 32), sub, stS);
            GUI.color = old;
        }
    }
}
