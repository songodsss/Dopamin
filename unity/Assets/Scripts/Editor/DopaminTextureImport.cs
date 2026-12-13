using UnityEditor;
using UnityEngine;

namespace Dopamin.EditorTools
{
    // 홈(로비) 배경 그림 home_bg.png 를 원본 화질 그대로 쓰게 하는 들여오기 설정.
    // Unity 기본값은 (1) 압축(DXT) → 뭉개짐/깍두기, (2) 2의 거듭제곱 크기로 늘림(1672×941 → 2048×1024) → 비율이 틀어졌다 돌아오며 흐려짐,
    // (3) 밉맵 → 작게 그릴 때 흐림. 그래서 홈 화면이 묘하게 화질이 떨어져 보였음 (유저 2026-12-08)
    // → 압축 없음, 원래 크기, 밉맵 없음, 부드러운(Bilinear) 필터
    public class DopaminTextureImport : AssetPostprocessor
    {
        public const string HomeBg = "Assets/Resources/home_bg.png";
        // DNA 카드 앞/뒷면 그림 (Races.cs). 투명 테두리라 알파 유지 + 작게 그려지니 밉맵은 켬
        public static readonly string[] CardTex = { "Assets/Resources/UI/dna_card_front.png", "Assets/Resources/UI/dna_card_back.png" };

        // 판 끝 자랑 카드 그림 (BragCard.cs): 카드 틀·순위 배지·기록 아이콘. 투명 + 원래 크기
        public const string BragPrefix = "Assets/Resources/UI/brag_";

        void OnPreprocessTexture()
        {
            if (System.Array.IndexOf(CardTex, assetPath) >= 0 || assetPath.StartsWith(BragPrefix)) { ApplyCard((TextureImporter)assetImporter); return; }
            if (assetPath != HomeBg) return;
            Apply((TextureImporter)assetImporter);
        }

        public static bool ApplyCard(TextureImporter t)
        {
            bool changed = t.textureType != TextureImporterType.Default || t.npotScale != TextureImporterNPOTScale.None
                || !t.mipmapEnabled || t.textureCompression != TextureImporterCompression.Uncompressed || !t.alphaIsTransparency;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = true;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.maxTextureSize = 2048;
            t.filterMode = FilterMode.Trilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = true;
            return changed;
        }

        public static bool Apply(TextureImporter t)
        {
            bool changed = t.textureType != TextureImporterType.Default || t.npotScale != TextureImporterNPOTScale.None
                || t.mipmapEnabled || t.textureCompression != TextureImporterCompression.Uncompressed
                || t.maxTextureSize < 4096 || t.filterMode != FilterMode.Bilinear || t.wrapMode != TextureWrapMode.Clamp;
            t.textureType = TextureImporterType.Default;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.maxTextureSize = 4096;
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.alphaSource = TextureImporterAlphaSource.None;
            return changed;
        }
    }

    // 이미 예전 설정으로 들여온 그림은 위 규칙이 다시 안 돌아서, 에디터가 켜질 때 한 번 확인하고 다시 들여옴
    [InitializeOnLoad]
    static class DopaminTextureFix
    {
        static DopaminTextureFix()
        {
            EditorApplication.delayCall += () =>
            {
                var t = AssetImporter.GetAtPath(DopaminTextureImport.HomeBg) as TextureImporter;
                if (t != null && DopaminTextureImport.Apply(t)) t.SaveAndReimport();
                foreach (var p in DopaminTextureImport.CardTex)
                {
                    var c = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (c != null && DopaminTextureImport.ApplyCard(c)) c.SaveAndReimport();
                }
            };
        }
    }
}
