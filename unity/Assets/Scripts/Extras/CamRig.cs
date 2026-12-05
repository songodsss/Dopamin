using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

namespace Dopamin
{
    // ---------- 카메라 연출 (Cinemachine) ----------
    // 게임 코드(Game.LateUpdate)는 예전처럼 카메라 위치를 계산함. 이 파일은 그 위치를 받아서
    // Cinemachine 가상 카메라로 넘기고, 그 위에 연출을 얹음:
    //   - 화면 흔들림: 폭발 크기/거리에 맞춰 Cinemachine Impulse 로 (예전 랜덤 흔들림 대신)
    //   - 화면 전환: 홈 화면 → 게임 시작할 때 부드럽게 날아 들어감
    //   - 극적인 순간: 내 기지가 부서지거나, 내가 상대 기지를 부수거나, 판이 끝나면 그 기지를 잠깐 비춰 줌
    // 일시정지 메뉴의 "카메라 연출" 끄기로 예전 카메라로 돌아감 (Gfx.CinemachineOn).
    //
    // 순서: Pre(맨 먼저) → Game.LateUpdate → Post(맨 나중)
    //   Pre  : 카메라를 "흔들림/전환 빼고 게임이 원래 놓은 자리"로 되돌림 (게임 코드가 그 자리에서 이어서 계산하게)
    //   Post : 게임이 놓은 자리를 가상 카메라에 복사 → CinemachineBrain 이 최종 화면을 만듦
    [DefaultExecutionOrder(-30000)]
    public class CamRig : MonoBehaviour
    {
        public static CamRig I;
        public static bool Active { get { return I != null && I.brain != null && I.brain.enabled; } }

        Camera cam;
        CinemachineBrain brain;
        CinemachineCamera homeCam, playCam, focusCam;
        CinemachineImpulseDefinition impulse;
        Vector3 cleanPos; Quaternion cleanRot; bool hasClean;
        float focusT;
        Game seenGame;
        bool seenOver;
        readonly HashSet<Miner> seenDead = new HashSet<Miner>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("CamRig");
            DontDestroyOnLoad(go);
            I = go.AddComponent<CamRig>();
            go.AddComponent<CamRigPost>().rig = I;
        }

        CinemachineCamera MakeVcam(string name, int prio)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var v = go.AddComponent<CinemachineCamera>();
            v.Priority = prio;
            var l = go.AddComponent<CinemachineImpulseListener>();
            l.ApplyAfter = CinemachineCore.Stage.Noise;
            l.ChannelMask = 1;
            l.Gain = 1f;
            l.Use2DDistance = false;
            l.UseCameraSpace = true;
            l.ReactionSettings = new CinemachineImpulseListener.ImpulseReaction { AmplitudeGain = 1f, FrequencyGain = 1f, Duration = 1f };
            return v;
        }

        void Setup(Camera c)
        {
            cam = c;
            brain = c.GetComponent<CinemachineBrain>();
            if (brain == null) brain = c.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
            brain.IgnoreTimeScale = true; // 슬로모션 중에도 카메라 전환은 제 속도로
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.1f);
            if (homeCam == null)
            {
                homeCam = MakeVcam("CM Home", 10);
                playCam = MakeVcam("CM Play", 5);
                focusCam = MakeVcam("CM Focus", 0);
            }
            impulse = new CinemachineImpulseDefinition
            {
                ImpulseChannel = 1,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Explosion,
                CustomImpulseShape = new AnimationCurve(),
                ImpulseDuration = 0.6f,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
                DissipationDistance = 100f,
                DissipationRate = 0.25f,
                PropagationSpeed = 343f
            };
            hasClean = false;
        }

        // 게임 코드가 쓰던 흔들림 값(shake)을 Impulse 로 바꿔서 냄
        public void Kick(float amount)
        {
            if (impulse == null || amount <= 0f) return;
            impulse.CreateEvent(cam.transform.position, Random.onUnitSphere * Mathf.Min(2.5f, amount * 1.6f));
        }

        // 잠깐 어떤 곳을 비춰 줌
        public void Focus(Vector3 at, float seconds)
        {
            if (focusCam == null || cam == null) return;
            Vector3 from = cam.transform.position;
            Vector3 dir = from - at; dir.y = 0f;
            if (dir.sqrMagnitude < 1f) dir = Vector3.back;
            Vector3 p = at + dir.normalized * 22f + Vector3.up * 13f;
            focusCam.transform.position = p;
            focusCam.transform.rotation = Quaternion.LookRotation(at + Vector3.up * 2f - p);
            focusT = seconds;
        }

        // Pre: 게임 코드보다 먼저
        void LateUpdate()
        {
            var g = Game.I;
            bool want = Gfx.CinemachineOn && g != null && g.Cam != null;
            if (!want)
            {
                if (brain != null && brain.enabled) { brain.enabled = false; if (hasClean) cam.transform.SetPositionAndRotation(cleanPos, cleanRot); }
                return;
            }
            if (brain == null || cam != g.Cam) Setup(g.Cam);
            if (!brain.enabled) { brain.enabled = true; hasClean = false; }
            if (hasClean) cam.transform.SetPositionAndRotation(cleanPos, cleanRot);

            // 흔들림은 Impulse 로 처리하고 게임 코드의 랜덤 흔들림은 끔
            float s = g.ShakeAmt;
            if (s > 0.02f) Kick(s);
            g.ShakeAmt = 0f;

            if (g != seenGame) { seenGame = g; seenOver = false; seenDead.Clear(); }
            WatchDrama(g);
        }

        void WatchDrama(Game g)
        {
            if (!g.started || g.me == null) return;
            foreach (var p in g.players)
            {
                if (!p.dead || seenDead.Contains(p)) continue;
                seenDead.Add(p);
                if (p == g.me || p.killer == g.me) Focus(p.site.pos, p == g.me ? 3.2f : 2.2f);
            }
            if (g.gameOver && !seenOver && g.winner != null)
            {
                seenOver = true;
                Focus(g.winner.site.pos, 4f);
            }
        }

        // Post: 게임 코드가 끝난 뒤
        public void Post()
        {
            var g = Game.I;
            if (brain == null || !brain.enabled || g == null || cam == null) return;
            cleanPos = cam.transform.position; cleanRot = cam.transform.rotation; hasClean = true;

            bool home = g.me == null;
            var drive = home ? homeCam : playCam;
            drive.transform.SetPositionAndRotation(cleanPos, cleanRot);
            var lens = LensSettings.FromCamera(cam);
            homeCam.Lens = lens; playCam.Lens = lens; focusCam.Lens = lens;

            focusT -= Time.unscaledDeltaTime;
            homeCam.Priority = home ? 10 : 0;
            playCam.Priority = home ? 0 : 10;
            focusCam.Priority = focusT > 0f ? 20 : 0;

            brain.ManualUpdate();
        }
    }

    [DefaultExecutionOrder(30000)]
    public class CamRigPost : MonoBehaviour
    {
        public CamRig rig;
        void LateUpdate() { if (rig != null) rig.Post(); }
    }
}
