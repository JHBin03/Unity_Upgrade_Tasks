using UnityEditor;
using UnityEngine;

// Keep short transients lossless: lossy compression can overshoot quiet peak limits.
public sealed class DungeonRushAudioImport : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = assetPath.EndsWith("CrossroadsTheme.wav") ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = 1f;
        importer.defaultSampleSettings = settings;
    }
}
