using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Dopamin.EditorTools
{
    // 오픈소스 도구 자동 준비 (프로젝트 열 때마다 확인, 이미 돼 있으면 아무것도 안 함)
    //  1) steam_appid.txt (스팀 테스트 앱 480) 이 프로젝트 폴더에 있는지
    //  2) DOTween 이 설치돼 있으면 DOTWEEN 표시 켜기 / 지우면 끄기 (Extras/Tw.cs 가 이걸 보고 DOTween 을 씀)
    //  3) Unity Toon Shader 패키지가 있으면 Assets/Resources/DopaminUTS.mat 재질 만들기
    [InitializeOnLoad]
    public static class DopaminExtrasSetup
    {
        const string UtsMatPath = "Assets/Resources/DopaminUTS.mat";
        static readonly string[] UtsShaderNames = { "Toon/Toon", "Toon", "UnityChanToonShader/Toon_DoubleShadeWithFeather" };

        static DopaminExtrasSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureSteamAppId();
                SyncDOTweenDefine();
                if (!File.Exists(UtsMatPath)) MakeUtsMaterial(false);
            };
        }

        static void EnsureSteamAppId()
        {
            string p = Path.Combine(Directory.GetCurrentDirectory(), "steam_appid.txt");
            if (!File.Exists(p)) File.WriteAllText(p, "480");
        }

        static void SyncDOTweenDefine()
        {
            bool has = System.AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "DOTween");
            var target = NamedBuildTarget.Standalone;
            var defs = PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Where(s => s.Length > 0).ToList();
            bool on = defs.Contains("DOTWEEN");
            if (has == on) return;
            if (has) defs.Add("DOTWEEN"); else defs.Remove("DOTWEEN");
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defs));
            Debug.Log(has ? "[도파민] DOTween 을 찾았어요. 애니메이션에 DOTween 을 써요." : "[도파민] DOTween 이 없어서 기본 애니메이션으로 돌아가요.");
        }

        [MenuItem("도파민/툰 셰이더 재질 다시 만들기")]
        static void RemakeUts() { MakeUtsMaterial(true); }

        static void MakeUtsMaterial(bool loud)
        {
            Shader sh = null;
            foreach (var n in UtsShaderNames) { sh = Shader.Find(n); if (sh != null) break; }
            if (sh == null)
            {
                if (loud) EditorUtility.DisplayDialog("도파민", "Unity Toon Shader 패키지를 못 찾았어요.\nWindow > Package Manager 에서 Unity Toon Shader 가 설치됐는지 확인해 주세요.", "확인");
                return;
            }
            var m = new Material(sh) { name = "DopaminUTS" };
            void F(string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
            void C(string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
            F("_utsTechnique", 0);              // 2단 그림자 (DoubleShadeWithFeather)
            F("_BaseColor_Step", 0.55f); F("_BaseShade_Feather", 0.03f);
            F("_ShadeColor_Step", 0.22f); F("_1st2nd_Shades_Feather", 0.03f);
            F("_Use_BaseAs1st", 0); F("_Use_1stAs2nd", 0);
            F("_Set_SystemShadowsToBase", 1); F("_Tweak_SystemShadowsLevel", 0);
            F("_RimLight", 1); C("_RimLightColor", new Color(0.86f, 0.8f, 1f)); F("_RimLight_Power", 0.22f); F("_RimLight_InsideMask", 0.0001f);
            F("_HighColor_Power", 0);
            F("_GI_Intensity", 0.35f);          // 하늘/땅 주변광 조금 받기
            F("_Outline_Width", 0); C("_Outline_Color", new Color(0.1f, 0.08f, 0.15f));
            F("_Farthest_Distance", 400f); F("_Nearest_Distance", 0.5f);
            C("_Emissive_Color", Color.black);
            m.EnableKeyword("UTS_RP_BUILTIN");
            m.EnableKeyword("_EMISSIVE_SIMPLE");
            m.EnableKeyword("_OUTLINE_NML");
            m.EnableKeyword("_IS_CLIPPING_OFF");
            m.EnableKeyword("_IS_TRANSCLIPPING_OFF");
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (File.Exists(UtsMatPath)) AssetDatabase.DeleteAsset(UtsMatPath);
            AssetDatabase.CreateAsset(m, UtsMatPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[도파민] Unity 툰 셰이더 재질을 만들었어요: " + UtsMatPath + " (게임 설정에서 켜면 써요)");
            if (loud) EditorUtility.DisplayDialog("도파민", "툰 셰이더 재질을 만들었어요.\n게임의 설정 > Unity 툰 셰이더를 켜고 새 게임을 시작해 보세요.", "확인");
        }

        [MenuItem("도파민/DOTween 받기 (에셋 스토어, 무료)")]
        static void OpenDOTween() { Application.OpenURL("https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676"); }

        [MenuItem("도파민/무료 3D 소품 받기 (Kenney Space Kit)")]
        static void OpenKenney()
        {
            Application.OpenURL("https://kenney.nl/assets/space-kit");
            var folder = AssetDatabase.LoadAssetAtPath<Object>("Assets/Resources/Props");
            if (folder != null) { Selection.activeObject = folder; EditorGUIUtility.PingObject(folder); }
        }

        [MenuItem("도파민/업적 기록 지우기 (테스트용)")]
        static void ResetAch()
        {
            if (!EditorUtility.DisplayDialog("도파민", "이 컴퓨터에 저장된 게임 안 업적 기록을 전부 지울까요? (스팀 쪽 업적은 그대로)", "지우기", "취소")) return;
            foreach (var d in Ach.Defs) { PlayerPrefs.DeleteKey("ach_" + d.id); PlayerPrefs.DeleteKey("achp_" + d.id); PlayerPrefs.DeleteKey("achs_" + d.id); }
            PlayerPrefs.Save();
        }
    }
}
