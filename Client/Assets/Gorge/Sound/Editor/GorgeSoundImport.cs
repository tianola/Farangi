using UnityEditor;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Keeps the recorded sounds small: long beds stream from Vorbis, the machine's layers stay packed in memory so that they start together.</summary>
    public sealed class GorgeSoundImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Gorge/Sound/Resources/GorgeSound/")) return;
            var importer = (AudioImporter)assetImporter; var s = importer.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f;
            s.loadType = assetPath.Contains("/Levels/rave/") ? AudioClipLoadType.CompressedInMemory
                : assetPath.Contains("/Music/") || assetPath.Contains("/Levels/") ? AudioClipLoadType.Streaming
                : AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = s;
        }
    }
}
