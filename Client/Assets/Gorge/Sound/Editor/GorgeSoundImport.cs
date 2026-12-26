using UnityEditor;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Keeps the recorded sounds small: long beds stream from Vorbis, the machine's layers are unpacked, so that their samples can be read.</summary>
    public sealed class GorgeSoundImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        private void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Gorge/Sound/Resources/GorgeSound/")) return;
            var importer = (AudioImporter)assetImporter; var s = importer.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f;
            s.loadType = assetPath.Contains("/Levels/rave/") ? AudioClipLoadType.DecompressOnLoad
                : assetPath.Contains("/Music/") || assetPath.Contains("/Levels/") ? AudioClipLoadType.Streaming
                : AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = s;
        }
    }
}
