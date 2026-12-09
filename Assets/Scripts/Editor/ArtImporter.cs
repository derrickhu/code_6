using UnityEditor;
using UnityEngine;

namespace BlueDiver.EditorTools
{
    /// <summary>
    /// 《蓝洞食堂》美术与音频资产自动导入规范：
    /// - 全部贴图微信端一律 ASTC 4x4 原尺寸质量 100（绝不降分辨率，mip=false 防发虚）；
    /// - Resources/Art 全部导入为 Sprite (2D and UI) 供 uGUI / 2.5D 实机直接加载；
    /// - Resources/Audio 分级压缩：BGM 立体声 32kHz CompressedInMemory；短 SFX 单声道 44.1kHz DecompressOnLoad 零迟滞。
    /// </summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            string f = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool isBgm = f.StartsWith("bgm_");

            ai.forceToMono = !isBgm;
            ai.loadInBackground = isBgm;
            var s = ai.defaultSampleSettings;
            s.loadType = isBgm ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = isBgm ? 0.38f : 0.72f;
            s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            s.sampleRateOverride = isBgm ? 32000u : 44100u;
            ai.defaultSampleSettings = s;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;

            var wx = ti.GetPlatformTextureSettings("WeixinMiniGame");
            wx.overridden = true;
            wx.maxTextureSize = 2048;
            wx.format = TextureImporterFormat.ASTC_4x4;
            wx.compressionQuality = 100;
            ti.SetPlatformTextureSettings(wx);
        }
    }
}
