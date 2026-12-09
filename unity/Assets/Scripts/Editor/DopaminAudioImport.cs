using UnityEditor;
using UnityEngine;

namespace Dopamin.EditorTools
{
    // 배경음악 파일(Resources/Music) 들여오기 설정: 몇 분짜리 스테레오 곡을 통째로 풀어 두면 곡마다 수십 MB 메모리를 먹으니
    // 재생하면서 조금씩 읽는 Streaming + Vorbis 압축으로. 백그라운드에서 읽어서 게임이 안 멈추게 함
    public class DopaminAudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Music/")) return;
            var a = (AudioImporter)assetImporter;
            var s = a.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            a.defaultSampleSettings = s;
            a.loadInBackground = true;
        }
    }
}
