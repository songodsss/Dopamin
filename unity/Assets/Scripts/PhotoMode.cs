using UnityEngine;

namespace Dopamin
{
    // ---------- 사진 모드 (P) ----------
    // 화면 글씨를 다 숨기고 카메라를 자유롭게 움직여 사진 찍기. 스팀 스토어 스크린샷/쇼츠용.
    // WASD 이동 · 마우스 시점 · Space/Ctrl 위아래 · Shift 빠르게 · 휠 줌 · 클릭/Enter 찍기 · F 시간 멈춤(혼자 할 때만) · H 안내 · P/Esc 끝
    // 사진은 "사진/Jackpot Survival" 폴더에 2배 크기 PNG. 몰래 정찰 못 하게 내 캐릭터에서 PhotoCfg.MaxDist 안에서만.
    public static class PhotoCfg
    {
        public const float MaxDist = 45f;     // 내 캐릭터에서 이만큼까지만
        public const float MaxHeight = 40f;   // 땅에서 이 높이까지
        public const float Speed = 8f, FastMul = 3f;
        public const int SuperSize = 2;       // 사진 크기 배수
        public const float HintTime = 5f;
    }

    public partial class Game
    {
        bool photoOn, phFrozen;
        Vector3 phPos;
        float phYaw, phPitch, phFov = 55f, phOldFov = 55f, phHintT, phMsgT, phShotDelay;
        string phMsg = "";
        int phEscFrame = -1;

        public bool PhotoOn { get { return photoOn; } }
        public static bool HideAllUI { get { return I != null && I.photoOn; } } // 다른 화면(음성/업적/FPS)도 숨김
        bool PhotoAteEsc { get { return phEscFrame == Time.frameCount; } }

        bool PhotoCanEnter { get { return started && me != null && !LaunchOn && !CeremonyOn && !WinCamOn && !KillCamOn && !panelOpen && !keyMenuOpen && !settingsOpen && !cosOpen && !gameOver; } }

        public void PhotoEnter()
        {
            if (photoOn || !PhotoCanEnter) return;
            photoOn = true; menuOpen = false; bigMap = false; bagOpen = false; qcOpen = false;
            phPos = cam.transform.position;
            var e = cam.transform.eulerAngles;
            phYaw = e.y; phPitch = e.x > 180f ? e.x - 360f : e.x;
            phOldFov = phFov = cam.fieldOfView;
            phHintT = PhotoCfg.HintTime; phMsgT = 0f; phShotDelay = 0f;
            Keys.Block = true; // 게임 키(상호작용/드릴/단축칸…)는 사진 모드 동안 안 먹게
            Sfx.Tick();
        }

        void PhotoExit()
        {
            if (!photoOn) return;
            photoOn = false;
            Keys.Block = false;
            cam.fieldOfView = phOldFov;
            if (phFrozen) { phFrozen = false; Time.timeScale = 1f; }
            snapCam = true;
        }

        // Update 맨 앞에서
        void UpdatePhoto()
        {
            if (!photoOn)
            {
                if (Keys.Block) Keys.Block = false; // 혹시 남아 있으면 풀기
                if (PhotoCanEnter && !menuOpen && Keys.Down("photo")) PhotoEnter();
                return;
            }
            if (!started || me == null || LaunchOn || KillCamOn || WinCamOn || CeremonyOn || gameOver) { PhotoExit(); return; }
            float dt = Time.unscaledDeltaTime;
            Keys.Raw = true;
            bool exit = Input.GetKeyDown(KeyCode.Escape) || Keys.Down("photo");
            float f, r; Keys.Move(out f, out r);
            bool fast = Keys.Held("run");
            Keys.Raw = false;
            if (exit) { phEscFrame = Time.frameCount; PhotoExit(); return; }

            // 시점
            float ms = Opt.MouseSens;
            phYaw += Input.GetAxisRaw("Mouse X") * 2.6f * ms + Pad.Look.x * 120f * dt;
            phPitch = Mathf.Clamp(phPitch - Input.GetAxisRaw("Mouse Y") * 1.8f * ms * (Opt.InvertY ? -1f : 1f) - Pad.Look.y * 80f * dt, -85f, 85f);
            phFov = Mathf.Clamp(phFov - Input.mouseScrollDelta.y * 3f, 15f, 85f);

            // 이동 (보는 방향 기준)
            var rot = Quaternion.Euler(phPitch, phYaw, 0f);
            Vector3 mv = rot * Vector3.forward * f + rot * Vector3.right * r;
            if (Input.GetKey(KeyCode.Space)) mv += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C)) mv += Vector3.down;
            phPos += mv * PhotoCfg.Speed * (fast ? PhotoCfg.FastMul : 1f) * dt;

            // 내 캐릭터 근처, 땅 위
            Vector3 anchor = CamTarget().pos;
            Vector3 d = phPos - anchor; d.y = 0f;
            if (d.magnitude > PhotoCfg.MaxDist) { d = d.normalized * PhotoCfg.MaxDist; phPos.x = anchor.x + d.x; phPos.z = anchor.z + d.z; }
            if (me.room == null)
            {
                float gy = U.H(phPos.x, phPos.z);
                phPos.y = Mathf.Clamp(phPos.y, gy + 0.3f, gy + PhotoCfg.MaxHeight);
            }

            // 시간 멈춤 (혼자 할 때만)
            if (Input.GetKeyDown(KeyCode.F))
            {
                if (Net.Online) { phMsg = L.T("온라인에서는 시간을 멈출 수 없어요"); phMsgT = 2.5f; }
                else { phFrozen = !phFrozen; Time.timeScale = phFrozen ? 0f : 1f; }
            }
            if (Input.GetKeyDown(KeyCode.H)) phHintT = phHintT > 0f ? 0f : PhotoCfg.HintTime;
            phHintT -= dt; phMsgT -= dt;

            // 찍기: 안내 글씨가 사라진 다음 프레임에 찍음
            if (phShotDelay > 0f)
            {
                phShotDelay -= 1f;
                if (phShotDelay <= 0f) PhotoShoot();
            }
            else if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Pad.Down(PadIn.A)) { phShotDelay = 2f; phHintT = 0f; phMsgT = 0f; }
        }

        void PhotoShoot()
        {
            string dir;
            try { dir = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures), "Jackpot Survival"); System.IO.Directory.CreateDirectory(dir); }
            catch (System.Exception) { dir = System.IO.Path.Combine(Application.persistentDataPath, "Screenshots"); System.IO.Directory.CreateDirectory(dir); }
            string path = System.IO.Path.Combine(dir, "jackpot_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(path, PhotoCfg.SuperSize);
            Snd.Tone(1800f, 0.04f, 1, 0.35f); Snd.Tone(600f, 0.08f, 3, 0.3f, -200f); // 찰칵
            phMsg = L.T("찰칵! 저장: ") + path; phMsgT = 3.5f;
        }

        // LateUpdate 카메라
        bool PhotoCamera()
        {
            if (!photoOn) return false;
            cam.transform.SetPositionAndRotation(phPos, Quaternion.Euler(phPitch, phYaw, 0f));
            cam.fieldOfView = phFov;
            return true;
        }

        // OnGUI: 안내만 (찍을 땐 아무것도 안 그림)
        void DrawPhoto()
        {
            if (phShotDelay > 0f) return;
            if (phHintT > 0f)
            {
                float a = Mathf.Clamp01(phHintT);
                var r = new Rect(VW / 2 - 330, VH - 110, 660, 82);
                Fill(r, new Color(0.06f, 0.05f, 0.14f, 0.8f * a), 14f);
                GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 28, r.height - 12),
                    "<b>" + L.T("사진 모드") + "</b>" + (phFrozen ? L.T("  <color=#7dd8ff>(시간 멈춤)</color>") : "") + "\n<size=14>" +
                    L.T("WASD 이동 · 마우스 시점 · Space/Ctrl 위아래 · Shift 빠르게 · 휠 줌\n클릭/Enter 찍기 · F 시간 멈춤(혼자) · H 안내 숨기기 · P/Esc 끝") + "</size>",
                    St(sLabel, align: TextAnchor.MiddleCenter, rich: true, wrap: true, col: new Color(1f, 1f, 1f, a)));
            }
            if (phMsgT > 0f)
                UiFonts.ShadowLabel(new Rect(0, 24, VW, 30), phMsg, St(sSmall, align: TextAnchor.MiddleCenter, wrap: false));
        }
    }
}
