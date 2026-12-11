using UnityEditor;

namespace Dopamin.EditorTools
{
    // 게임 글꼴(Resources/Fonts)을 들여올 때 설정: 한글이 많아서 '동적' 글꼴로, 혹시 없는 글자(이모지 등)는 윈도우 글꼴로 대신 그림
    // 영어는 게임 글꼴에 다 들어 있음. 일본어 한자/중국어는 아직 게임 글꼴에 없어서 윈도우 글꼴(Yu Gothic, Microsoft YaHei)로 대신 그림
    // (일본어/중국어 번역을 넣을 때 Noto Sans CJK 를 Resources/Fonts 에 넣으면 스팀 덱에서도 확실하게 나옴)
    public class DopaminFontImport : AssetPostprocessor
    {
        public override uint GetVersion() { return 2; } // 바꾸면 글꼴을 다시 들여옴
        void OnPreprocessAsset()
        {
            if (!assetPath.StartsWith("Assets/Resources/Fonts/")) return;
            var imp = assetImporter as TrueTypeFontImporter;
            if (imp == null) return;
            imp.fontTextureCase = FontTextureCase.Dynamic;
            imp.includeFontData = true;
            imp.fontRenderingMode = FontRenderingMode.Smooth;
            imp.fontNames = new[] { "Malgun Gothic", "Segoe UI", "Yu Gothic UI", "Meiryo", "Microsoft YaHei", "SimHei", "Segoe UI Symbol", "Segoe UI Emoji", "Arial" };
        }
    }
}
