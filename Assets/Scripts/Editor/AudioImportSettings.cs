using UnityEditor;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Músicas tocam em streaming (não ocupam memória inteiras); efeitos curtos ficam descomprimidos.</summary>
    sealed class AudioImportSettings : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            if (assetPath.StartsWith("Assets/Resources/Musica/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.loadInBackground = true;
            }
            else if (assetPath.StartsWith("Assets/Resources/Sons/"))
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                imp.forceToMono = true;
            }
            else return;
            imp.defaultSampleSettings = s;
        }
    }
}
