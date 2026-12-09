using Gp.PublishSdk;

namespace BlueDiver.Platform
{
    /// <summary>
    /// 《蓝洞食堂》（code_6 / bluediver）云端与发行标识配置。
    /// 体验版上传至老板指定的《村口大战外星人》账号 AppID (wx4afec790790030e8)，
    /// CDN 前缀使用独立 bluediver 目录与 code_1 物理隔离。
    /// </summary>
    public static class CloudConfig
    {
        public const string GameKey = "bluediver";
        public const string GameName = "蓝洞食堂";
        public const string WechatAppId = "wx4afec790790030e8";
        public const string CopyrightHolder = "深圳幸运呱科技有限公司";
        public const string ShareTitle = "蓝洞食堂：白天潜海叉大鲨，夜里开海鲜寿司铺！";
        public const string ShareImageUrl = "images/share_card.jpg";

        public static string BaseUrl => PublishSdkConfig.DefaultCloudBaseOrigin;
        public static string AltUrl => PublishSdkConfig.FallbackCloudBaseOrigin;
        public const string AssetCdn = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/" + GameKey;

        public const string ManageIdentityKey = GameKey + "_manage_identity_v1";
        public const string SaveSlotKey = GameKey + "_progress_v1";
    }
}
