using UnityEditor;
using UnityEngine;

/// Müzik dosyaları akıştan çalınır (belleği şişirmez), efektler mono ve hafif yüklenir.
public class SesIthal : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        var imp = (AudioImporter)assetImporter;
        var s = imp.defaultSampleSettings;
        if (assetPath.Contains("/Resources/Muzik/"))
        {
            s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f;
            imp.forceToMono = false;
        }
        else if (assetPath.Contains("/Resources/Sesler/"))
        {
            s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f;
            imp.forceToMono = true;
        }
        else return;
        imp.defaultSampleSettings = s;
    }
}
