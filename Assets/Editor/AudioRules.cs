using UnityEditor;
using UnityEngine;

/// Import rules for sound: songs and place noise stay compressed in memory (small, no hitch when they start); short loops are ready to play at once.
public class AudioRules : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        bool song = assetPath.Contains("/Audio/music/"), amb = assetPath.Contains("/Audio/amb/"), loop = assetPath.Contains("/Audio/loops/"); if (!song && !amb && !loop) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings;
        s.loadType = loop ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory; s.compressionFormat = loop ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis; s.quality = song ? .55f : .45f; s.preloadAudioData = loop; a.defaultSampleSettings = s; a.loadInBackground = !loop; a.forceToMono = loop;
    }
}
