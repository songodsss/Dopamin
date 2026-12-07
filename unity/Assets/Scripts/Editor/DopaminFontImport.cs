using UnityEditor;

namespace Dopamin.EditorTools
{
    // 게임 글꼴(Resources/Fonts)을 들여올 때 설정: 한글이 많아서 '동적' 글꼴로, 혹시 없는 글자(이모지 등)는 윈도우 글꼴로 대신 그림
    public class DopaminFontImport : AssetPostprocessor
    {
        void OnPreprocessAsset()
        {
            if (!assetPath.StartsWith("Assets/Resources/Fonts/")) return;
            var imp = assetImporter as TrueTypeFontImporter;
            if (imp == null) return;
            imp.fontTextureCase = FontTextureCase.Dynamic;
            imp.includeFontData = true;
            imp.fontRenderingMode = FontRenderingMode.Smooth;
            imp.fontNames = new[] { "Malgun Gothic", "Segoe UI Symbol", "Segoe UI Emoji", "Arial" };
        }
    }
}
