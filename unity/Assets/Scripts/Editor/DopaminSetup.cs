using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dopamin.EditorTools
{
    // 프로젝트를 처음 열면 Main 씬을 만들어서 열어 줌. 그 다음엔 Play만 누르면 됨.
    [InitializeOnLoad]
    public static class DopaminSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static DopaminSetup()
        {
            EditorApplication.delayCall += EnsureScene;
        }

        static void EnsureScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (System.IO.File.Exists(ScenePath)) return;
            CreateAndOpen();
        }

        [MenuItem("도파민/게임 씬 열기")]
        public static void OpenMain()
        {
            if (!System.IO.File.Exists(ScenePath)) { CreateAndOpen(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        static void CreateAndOpen()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[도파민] Main 씬을 만들었어요. 위쪽 ▶ Play 버튼을 누르면 게임이 시작돼요.");
        }
    }
}
