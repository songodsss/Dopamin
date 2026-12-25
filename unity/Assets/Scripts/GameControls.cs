using System.Collections.Generic;
using UnityEngine;

namespace Dopamin
{
    // ---------- 조작감: 마우스 시점(커서 잠금) + 시야를 가리는 건물 반투명 ----------
    public partial class Game
    {
        // ===== 마우스 시점 =====
        // 게임 중엔 커서를 늘 화면 가운데에 잠그고 숨김 → 마우스 움직임은 전부 시점 돌리기.
        // 커서가 나오는 건 클릭해야 하는 창뿐: 건물 창(슬롯/상인/연구소 뽑기/발사/라운지), 거래 창, 꾸미기, Esc 메뉴/설정,
        // 탈락 후 관전 버튼, 판 끝 화면. 가방(광석 클릭해서 버리기)도 커서. 큰 지도/튜토리얼은 키로 다루니까 잠근 채로 둠. (급할 땐 Alt 누르는 동안 커서)
        int lookFrames;

        bool WantMouseLook()
        {
            if (!Opt.MouseLook || !started || me == null || !Application.isFocused) return false;
            if (panelOpen || menuOpen || keyMenuOpen || settingsOpen || cosOpen) return false;
            if (bagOpen) return false; // 가방: 광석 칸을 클릭해서 버림 (OreDrop.cs)
            if (gameOver || me.dead || tWith >= 0) return false;
            if (HtCursorFree) return false; // 하프타임 설명/결과 창, 슬롯 대결 (Halftime.cs)
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) return false;
            return true;
        }

        // 반환: 이번 프레임에 마우스 움직임을 시점으로 써도 되는지
        bool UpdateCursorLock()
        {
            bool want = WantMouseLook();
            if (want)
            {
                if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                lookFrames++;
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                lookFrames = 0;
            }
            return want && lookFrames > 2; // 잠근 직후 몇 프레임은 마우스 값이 튀어서 버림
        }

        void OnDestroy()
        {
            Keys.Typing = false;
            if (photoOn) { Keys.Block = false; if (phFrozen) Time.timeScale = 1f; } // 사진 모드 중에 판이 끝나도 키/시간 되돌림
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // ===== 시야를 가리는 건물 =====
        class Occ
        {
            public Renderer[] r;
            public Bounds[] b;
            public Bounds all;
            public bool[] canFade;
            public UnityEngine.Rendering.ShadowCastingMode[] shadow;
            public float fade, shown = -1f;
        }

        readonly List<Occ> occs = new List<Occ>();
        MaterialPropertyBlock occMpb;
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        const float OccFade = 0.75f; // 가릴 때 얼마나 비울지 (1 = 완전히 안 보임)

        // 건물/기지/큰 돌을 놓은 다음에 부름 (위치가 정해진 뒤라야 범위가 맞음)
        public void AddOccluder(GameObject g, bool activeOnly = false)
        {
            if (g == null) return;
            var rl = new List<Renderer>();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (activeOnly && !r.gameObject.activeInHierarchy) continue;
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                Vector3 s = r.bounds.size;
                if (s.x < 0.5f && s.y < 0.5f && s.z < 0.5f) continue; // 작은 장식은 가려도 괜찮음
                rl.Add(r);
            }
            if (rl.Count == 0) return;
            var o = new Occ { r = rl.ToArray() };
            o.b = new Bounds[o.r.Length];
            o.canFade = new bool[o.r.Length];
            o.shadow = new UnityEngine.Rendering.ShadowCastingMode[o.r.Length];
            for (int i = 0; i < o.r.Length; i++)
            {
                o.b[i] = o.r[i].bounds;
                o.b[i].Expand(0.3f);
                var m = o.r[i].sharedMaterial;
                o.canFade[i] = m != null && m.HasProperty(FadeId);
                o.shadow[i] = o.r[i].shadowCastingMode;
                if (i == 0) o.all = o.b[i]; else o.all.Encapsulate(o.b[i]);
            }
            occs.Add(o);
        }

        // 모양을 바꿀 때(기지 디자인): root 아래 것을 빼고, 비워 둔 상태를 되돌림
        public void RemoveOccluder(Transform root)
        {
            if (root == null) return;
            if (occMpb == null) occMpb = new MaterialPropertyBlock();
            occs.RemoveAll(o =>
            {
                bool mine = false;
                foreach (var r in o.r) if (r != null && r.transform.IsChildOf(root)) { mine = true; break; }
                if (!mine) return false;
                for (int i = 0; i < o.r.Length; i++)
                {
                    var r = o.r[i];
                    if (r == null) continue;
                    if (o.canFade[i]) { r.GetPropertyBlock(occMpb); occMpb.SetFloat(FadeId, 0f); r.SetPropertyBlock(occMpb); }
                    else r.shadowCastingMode = o.shadow[i];
                }
                return true;
            });
        }

        static bool OccHits(Occ o, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            var ray = new Ray(from, d / len);
            float t;
            if (!o.all.Contains(from) && (!o.all.IntersectRay(ray, out t) || t > len)) return false;
            for (int i = 0; i < o.b.Length; i++)
            {
                if (o.b[i].Contains(to)) continue; // 캐릭터가 그 안(처마 밑 등)에 서 있으면 그 부분은 무시
                if (o.b[i].Contains(from)) return true;
                if (o.b[i].IntersectRay(ray, out t) && t < len - 0.2f) return true;
            }
            return false;
        }

        // 카메라 → 캐릭터(가슴/머리) 선을 가리는 건물은 점점 비우고, 안 가리면 다시 채움
        // skip: 빼고 볼 것(탈락 연출에서 터지는 기지 자신), force: 설정과 상관없이 비움(탈락 연출)
        void UpdateOccluders(Vector3 camPos, Vector3 feet, Room room, float dt, Occ skip = null, bool force = false)
        {
            if (occs.Count == 0) return;
            if (occMpb == null) occMpb = new MaterialPropertyBlock();
            Vector3 chest = feet + Vector3.up * 1.0f, head = feet + Vector3.up * 1.8f;
            foreach (var o in occs)
            {
                bool hide = o != skip && room == null && (force || Opt.SeeThrough) && (OccHits(o, camPos, chest) || OccHits(o, camPos, head));
                o.fade = Mathf.MoveTowards(o.fade, hide ? OccFade : 0f, dt * 4f);
                if (Mathf.Abs(o.fade - o.shown) < 0.01f && !(o.fade == 0f && o.shown != 0f)) continue;
                o.shown = o.fade;
                for (int i = 0; i < o.r.Length; i++)
                {
                    var r = o.r[i];
                    if (r == null) continue;
                    if (o.canFade[i])
                    {
                        r.GetPropertyBlock(occMpb);
                        occMpb.SetFloat(FadeId, o.fade);
                        r.SetPropertyBlock(occMpb);
                    }
                    else
                    {
                        // 툰 셰이더가 아닌 재질(Unity 툰 셰이더 설정 등): 많이 가리면 그림자만 남기고 숨김
                        r.shadowCastingMode = o.fade > OccFade * 0.5f ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : o.shadow[i];
                    }
                }
            }
        }
    }
}
