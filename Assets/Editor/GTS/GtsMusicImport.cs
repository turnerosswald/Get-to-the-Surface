using UnityEditor;

// Import settings for the music: streamed from disk (no 20 MB of decoded audio in memory), Vorbis.
public class GtsMusicImport : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Music/")) return;
        var imp = (AudioImporter)assetImporter;
        var s = imp.defaultSampleSettings;
        s.loadType = UnityEngine.AudioClipLoadType.Streaming;
        s.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
        s.quality = 0.7f;
        imp.defaultSampleSettings = s;
        imp.forceToMono = false;
        imp.loadInBackground = true;
    }
}
