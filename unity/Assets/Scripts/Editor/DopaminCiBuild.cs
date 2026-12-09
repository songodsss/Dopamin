using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dopamin.EditorTools
{
    // GitHub 이 자동으로 윈도우 빌드를 만들 때 쓰는 함수 (.github/workflows/build-windows.yml)
    // 내 컴퓨터에서도 위 메뉴 "도파민 > 윈도우 빌드 만들기" 로 똑같이 만들 수 있음 → unity/Builds/Windows/
    // 하는 일: Main 씬 준비 → 게임 이름 설정 → (있으면) Unity Cloud 프로젝트 ID 넣기 → 빌드 → steam_appid.txt 같이 넣기
    public static class DopaminCiBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ProductName = "Jackpot Survival";
        const string CompanyName = "Dopamin";
        // 유저가 Unity 에서 연결한 Unity Cloud 프로젝트 (2026-12-09). 비밀값 아님. GitHub 변수 UNITY_PROJECT_ID 가 있으면 그게 우선
        const string DefaultCloudProjectId = "3314564d-43be-4497-803c-fa92f69c1df8";

        [MenuItem("도파민/윈도우 빌드 만들기")]
        public static void BuildFromMenu()
        {
            Build(Path.Combine("Builds", "Windows", "JackpotSurvival.exe"), null, false);
        }

        // GitHub Actions (game-ci/unity-builder) 가 부르는 함수
        public static void BuildWindows()
        {
            string path = Arg("-customBuildPath") ?? Path.Combine("Builds", "Windows", "JackpotSurvival.exe");
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) path = Path.Combine(path, "JackpotSurvival.exe");
            Build(path, Arg("-dopaminCloudProjectId") ?? DefaultCloudProjectId, true);
        }

        static void Build(string exePath, string cloudProjectId, bool ci)
        {
            EnsureScene();

            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.runInBackground = true;
            if (!string.IsNullOrWhiteSpace(cloudProjectId)) SetCloudProjectId(cloudProjectId.Trim());
            else Debug.LogWarning("[도파민 빌드] Unity Cloud 프로젝트 ID 가 없어요. 혼자 하기는 되지만 '친구와 온라인'은 안 될 수 있어요.");

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = new[] { ScenePath };

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(exePath)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });

            bool ok = report.summary.result == BuildResult.Succeeded;
            if (ok)
            {
                // 스팀 밖에서 켜도 스팀 기능(친구 초대 등)이 되게 앱 번호 파일을 exe 옆에 둠
                string appId = Path.Combine(Directory.GetCurrentDirectory(), "steam_appid.txt");
                if (File.Exists(appId)) File.Copy(appId, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exePath)), "steam_appid.txt"), true);
                Debug.Log($"[도파민 빌드] 완료: {exePath} ({report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime})");
                if (!ci) EditorUtility.RevealInFinder(exePath);
            }
            else Debug.LogError($"[도파민 빌드] 실패: {report.summary.result}, 오류 {report.summary.totalErrors}개");

            if (ci) EditorApplication.Exit(ok ? 0 : 1);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath && s.enabled))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // 온라인(Relay/세션/음성)은 빌드 안에 Unity Cloud 프로젝트 ID 가 있어야 동작함.
        // 저장소에는 ProjectSettings 폴더가 없어서, GitHub 빌드 때는 변수(UNITY_PROJECT_ID)로 받아서 넣음
        static void SetCloudProjectId(string id)
        {
            var ps = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            var so = new SerializedObject(ps);
            var p = so.FindProperty("cloudProjectId");
            if (p == null) { Debug.LogWarning("[도파민 빌드] cloudProjectId 칸을 못 찾았어요."); return; }
            p.stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[도파민 빌드] Unity Cloud 프로젝트 ID 를 넣었어요.");
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == name && !a[i + 1].StartsWith("-")) return a[i + 1];
            return null;
        }
    }
}
