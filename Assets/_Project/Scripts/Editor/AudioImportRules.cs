using UnityEditor;
using UnityEngine;

namespace Ojas.EditorTools
{
    /// <summary>
    /// Applies GDD 11.3 / CLAUDE.md audio import settings automatically:
    /// music (Audio/Music) = Streaming + Vorbis; SFX (Audio/SFX) = Decompress On Load + ADPCM + mono.
    /// To re-apply to existing files: select the Audio folder and choose Reimport.
    /// </summary>
    public sealed class AudioImportRules : AssetPostprocessor
    {
        private const string MusicFolder = "Assets/_Project/Audio/Music/";
        private const string SfxFolder = "Assets/_Project/Audio/SFX/";
        private const float MusicQuality = 0.5f; // Vorbis quality 50: good for music, small download

        private void OnPreprocessAudio()
        {
            AudioImporter importer = (AudioImporter)assetImporter;
            string path = assetPath.Replace('\\', '/');

            if (path.StartsWith(MusicFolder))
            {
                importer.forceToMono = false;
                importer.loadInBackground = true;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = MusicQuality;
                s.preloadAudioData = false;
                importer.defaultSampleSettings = s;
            }
            else if (path.StartsWith(SfxFolder))
            {
                importer.forceToMono = true;
                importer.loadInBackground = false;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                s.preloadAudioData = true;
                importer.defaultSampleSettings = s;
            }
        }
    }
}
