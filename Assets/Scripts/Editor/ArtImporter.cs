using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlueDiver.EditorTools
{
    /// <summary>
    /// 《蓝洞食堂》美术与音频资产自动导入规范（含 9-Slice 商业 UI 套件精准自动切边）：
    /// - 全部贴图微信端一律 ASTC 4x4 原尺寸质量 100（绝不降分辨率，mip=false 防发虚）；
    /// - Resources/Art 全部导入为 Sprite (2D and UI) 供 uGUI / 2.5D 实机直接加载；
    /// - 自动为 UI 9-Slice 皮肤与工作室套件配置精确 spriteBorder，拉伸零接缝、圆角零挤尖；
    /// - Resources/Audio 分级压缩：BGM 立体声 32kHz CompressedInMemory；短 SFX 单声道 44.1kHz DecompressOnLoad 零迟滞。
    /// </summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 12;

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            string f = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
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
            string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            ti.wrapMode = (name == "bg_ocean_tile" || name == "ui_winch_chain" || name == "sea_cliff_wall" || name == "fx_storm_rain")
                ? TextureWrapMode.Repeat
                : TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;

            // 为全套 4× 超采样 9-Slice 皮肤与工作室通用套件精确配置 spriteBorder (L, B, R, T)
            Vector4 border = ResolveNineSliceBorder(name);
            if (border.sqrMagnitude > 0.1f)
                ti.spriteBorder = border;

            var wx = ti.GetPlatformTextureSettings("WeixinMiniGame");
            wx.overridden = true;
            wx.maxTextureSize = 2048;
            wx.format = TextureImporterFormat.ASTC_4x4;
            wx.compressionQuality = 100;
            ti.SetPlatformTextureSettings(wx);
        }

        static Vector4 ResolveNineSliceBorder(string name)
        {
            // (left, bottom, right, top)
            switch (name)
            {
                case "ui_panel_maritime":
                case "ui_panel_izakaya":
                    return new Vector4(70, 70, 70, 70);
                case "ui_hud_dark_plate":
                    return new Vector4(76, 72, 76, 72);
                case "ui_cargo_slot":
                case "ui_cargo_slot_gold":
                    return new Vector4(44, 44, 44, 44);
                case "ui_banner_ocean":
                case "ui_banner_warm":
                case "ui_banner_crimson":
                    return new Vector4(152, 0, 152, 0);
                case "ui_btn_ocean":
                case "ui_btn_amber":
                case "ui_btn_jade":
                    return new Vector4(60, 38, 60, 38);
                case "ui_btn_coral":
                case "ui_btn_ad_emerald":
                case "ui_btn_ad_gold":
                case "ui_btn_ad_purple":
                case "ui_btn_soft_cream":
                    return new Vector4(44, 48, 44, 44);
                case "ui_card_cream":
                case "ui_card_gold":
                case "ui_card_inset":
                    return new Vector4(44, 48, 44, 44);
                case "ui_dive_housing":
                    return new Vector4(60, 40, 72, 48);
                case "ui_wood_sign":
                    return new Vector4(48, 28, 48, 28);
                case "ui_bar_track":
                    return new Vector4(22, 0, 22, 0);
                case "ui_hp_frame_dark":
                    return new Vector4(58, 30, 58, 30);
                case "ui_hp_fill_hero":
                case "ui_hp_fill_enemy":
                    return new Vector4(28, 14, 28, 14);
                case "ui_bar_fill_cyan":
                case "ui_bar_fill_green":
                case "ui_bar_fill_gold":
                case "ui_bar_fill_magenta":
                    return new Vector4(18, 0, 18, 0);
                case "pill_obsidian":
                case "pill_gold":
                case "pill_crimson":
                case "pill_jade":
                case "pill_azure":
                case "pill_ivory":
                case "pill_neutral":
                case "ui_pill_nautical":
                    return new Vector4(48, 0, 48, 0);
                default:
                    return Vector4.zero;
            }
        }
    }
}
