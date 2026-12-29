using UnityEditor;
using UnityEngine;

namespace OMX.EditorTools
{
    /// <summary>
    /// How the generated sounds, music and icons go into a build (tools/audio and tools/art make the files).
    /// Music stays packed in memory on phones; browsers decode everything up front, because that is the only way they loop without a gap.
    /// </summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            bool music = assetPath.Contains("/Omnivex/Resources/Music/"); if (!music && !assetPath.Contains("/Omnivex/Resources/Sfx/")) return;
            var a = (AudioImporter)assetImporter; a.forceToMono = !music; a.loadInBackground = music;
            var s = a.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.quality = music ? 0.3f : 0.5f; s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.preloadAudioData = !music; a.defaultSampleSettings = s;
            var web = s; web.compressionFormat = AudioCompressionFormat.AAC; web.loadType = AudioClipLoadType.DecompressOnLoad; web.quality = music ? 0.25f : 0.5f; a.SetOverrideSampleSettings(BuildTargetGroup.WebGL, web);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.EndsWith("/Resources/UI/omx_icons.png")) return;
            var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = true; t.isReadable = false;
            t.mipmapEnabled = true; t.mipmapFilter = TextureImporterMipFilter.KaiserFilter; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_5x5, compressionQuality = 60 });
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.DXT5Crunched, compressionQuality = 88 });
        }
    }
}
