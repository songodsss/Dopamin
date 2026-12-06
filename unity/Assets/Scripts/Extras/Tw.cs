using System.Collections.Generic;
using UnityEngine;
#if DOTWEEN
using DG.Tweening;
#endif

namespace Dopamin
{
    // ---------- 트윈 (부드럽게 움직이기) ----------
    // DOTween 이 설치돼 있으면 DOTween 으로, 없으면 아래 간단한 자체 버전으로 돌아감.
    // DOTween 은 에셋 스토어에서 무료로 받는 도구라 저장소에는 안 들어 있음 (설치법은 unity/README.md).
    // 설치하면 에디터가 자동으로 DOTWEEN 표시를 켜 줌 (Editor/DopaminExtrasSetup.cs).
    public static class Tw
    {
        public static bool UsingDOTween
        {
#if DOTWEEN
            get { return true; }
#else
            get { return false; }
#endif
        }

        // from → to 로 dur 초 동안 값 바꾸기. 튀어나오듯 살짝 넘쳤다 돌아옴 (OutBack). 일시정지/슬로모션과 상관없이 돎
        public static void Float(float from, float to, float dur, System.Action<float> set, bool back = true)
        {
#if DOTWEEN
            DOVirtual.Float(from, to, dur, v => set(v)).SetEase(back ? Ease.OutBack : Ease.OutCubic).SetUpdate(true);
#else
            Runner.Get().Add(new Job { from = from, to = to, dur = Mathf.Max(0.01f, dur), set = set, back = back });
#endif
        }

        // 통통: 크기를 잠깐 키웠다가 흔들리며 원래대로
        public static void Punch(Transform t, float amount = 0.35f, float dur = 0.5f)
        {
            if (t == null) return;
#if DOTWEEN
            t.DOComplete();
            t.DOPunchScale(Vector3.one * amount, dur, 8, 0.7f).SetUpdate(true);
#else
            Vector3 baseS = t.localScale;
            Runner.Get().Add(new Job
            {
                from = 0f, to = 1f, dur = dur, back = false,
                set = k =>
                {
                    if (t == null) return;
                    float s = 1f + amount * Mathf.Sin(k * Mathf.PI * 4f) * (1f - k);
                    t.localScale = baseS * s;
                }
            });
#endif
        }

        public static float OutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        class Job { public float from, to, dur, t; public bool back; public System.Action<float> set; }

        class Runner : MonoBehaviour
        {
            static Runner inst;
            readonly List<Job> jobs = new List<Job>();
            public static Runner Get()
            {
                if (inst != null) return inst;
                var go = new GameObject("Tw");
                Object.DontDestroyOnLoad(go);
                inst = go.AddComponent<Runner>();
                return inst;
            }
            public void Add(Job j) { jobs.Add(j); j.set(j.from); }
            void Update()
            {
                for (int i = jobs.Count - 1; i >= 0; i--)
                {
                    var j = jobs[i];
                    j.t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(j.t / j.dur);
                    float e = j.back ? OutBack(k) : 1f - Mathf.Pow(1f - k, 3f);
                    try { j.set(Mathf.LerpUnclamped(j.from, j.to, e)); } catch { k = 1f; }
                    if (k >= 1f) jobs.RemoveAt(i);
                }
            }
        }
    }
}
