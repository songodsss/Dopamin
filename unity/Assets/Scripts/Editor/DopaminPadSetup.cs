using UnityEditor;
using UnityEngine;

namespace Dopamin.EditorTools
{
    // 게임패드 스틱/트리거/십자키 축을 InputManager(ProjectSettings/InputManager.asset)에 넣어 줌.
    // 프로젝트를 열 때 자동으로 확인하고, 없으면 추가 (이미 있으면 아무것도 안 함). 자동 빌드도 빌드 전에 부름.
    // 축 번호는 윈도우 엑스박스(XInput) 패드 기준. 스팀 덱 / 플스 패드는 스팀 입력이 엑스박스 패드로 바꿔 줌.
    [InitializeOnLoad]
    public static class DopaminPadSetup
    {
        // 이름, 축 번호(0부터: 0=X, 1=Y, 3=4번째 축 …), 반전
        static readonly (string name, int axis, bool invert)[] Axes =
        {
            ("PadLX", 0, false), ("PadLY", 1, false),   // 왼스틱 (Y 는 위가 -1 → Pad.cs 에서 뒤집음)
            ("PadRX", 3, false), ("PadRY", 4, false),   // 오른스틱
            ("PadDX", 5, false), ("PadDY", 6, false),   // 십자키
            ("PadLT", 8, false), ("PadRT", 9, false),   // 트리거 (윈도우: 9번째/10번째 축)
        };

        static DopaminPadSetup() { EditorApplication.delayCall += () => Ensure(false); }

        [MenuItem("도파민/게임패드 축 설정")]
        static void FromMenu() { int n = Ensure(true); EditorUtility.DisplayDialog("도파민", n > 0 ? "게임패드 축 " + n + "개를 넣었어요." : "게임패드 축이 이미 다 있어요.", "확인"); }

        public static int Ensure(bool loud)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (assets == null || assets.Length == 0) { if (loud) Debug.LogWarning("[도파민 패드] InputManager.asset 을 못 찾았어요"); return 0; }
            var so = new SerializedObject(assets[0]);
            var arr = so.FindProperty("m_Axes");
            if (arr == null) return 0;
            int added = 0;
            foreach (var a in Axes)
            {
                bool has = false;
                for (int i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue == a.name) { has = true; break; }
                if (has) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                var e = arr.GetArrayElementAtIndex(arr.arraySize - 1);
                e.FindPropertyRelative("m_Name").stringValue = a.name;
                e.FindPropertyRelative("descriptiveName").stringValue = "";
                e.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
                e.FindPropertyRelative("negativeButton").stringValue = "";
                e.FindPropertyRelative("positiveButton").stringValue = "";
                e.FindPropertyRelative("altNegativeButton").stringValue = "";
                e.FindPropertyRelative("altPositiveButton").stringValue = "";
                e.FindPropertyRelative("gravity").floatValue = 0f;
                e.FindPropertyRelative("dead").floatValue = 0.05f;
                e.FindPropertyRelative("sensitivity").floatValue = 1f;
                e.FindPropertyRelative("snap").boolValue = false;
                e.FindPropertyRelative("invert").boolValue = a.invert;
                e.FindPropertyRelative("type").intValue = 2;      // Joystick Axis
                e.FindPropertyRelative("axis").intValue = a.axis;
                e.FindPropertyRelative("joyNum").intValue = 0;    // 모든 패드
                added++;
            }
            if (added > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("[도파민 패드] InputManager 에 게임패드 축 " + added + "개를 넣었어요");
            }
            return added;
        }
    }
}
