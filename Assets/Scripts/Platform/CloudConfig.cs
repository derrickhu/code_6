using Gp.PublishSdk;

namespace BlueDiver.Platform
{
    /// <summary>
    /// 《蓝洞食堂》（code_6 / bluediver）云端、活服兜底与发行标识配置。
    /// 体验版上传至指定测试账号 AppID (wx4afec790790030e8)，CDN 使用独立 bluediver 前缀物理隔离。
    /// </summary>
    public static class CloudConfig
    {
        public const string GameKey = "bluediver";
        public const string GameName = "蓝洞食堂";
        public const string WechatAppId = "wx4afec790790030e8";
        public const string CopyrightHolder = "深圳幸运呱科技有限公司";
        public const string CopyrightOwner = CopyrightHolder;
        public const string ShareTitle = "蓝洞食堂：白天潜海叉大鲨，夜里开海鲜寿司铺！";
        public const string ShareImageUrl = "images/share_card.jpg";

        public static string BaseUrl => PublishSdkConfig.DefaultCloudBaseOrigin;
        public static string AltUrl => PublishSdkConfig.FallbackCloudBaseOrigin;
        public const string AssetCdn = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/" + GameKey;

        // CloudBase 云存档接口与元数据键
        public const int SchemaVersion = 2;
        public const string PullPath = "/" + GameKey + "-api/save/pull";
        public const string PushPath = "/" + GameKey + "-api/save/push";
        public const string WipePath = "/" + GameKey + "-api/save/wipe";
        public const string ManageIdentityKey = GameKey + "_manage_identity_v1";
        public const string SaveSlotKey = GameKey + "_progress_v1";
        public const string SyncMetaKey = GameKey + "_sync_meta_v1";
        public const float RequestTimeoutSec = 6.0f;

        // 微信多激励视频广告位（支持按场景配置真实 adUnitId，占位/开发工具环境自动平滑回退）
        public const string AdUnitRescue = "adunit-bluediver-rescue-01";
        public const string AdUnitAirlift = "adunit-bluediver-airlift-02";
        public const string AdUnitChestAll = "adunit-bluediver-chest-03";
        public const string AdUnitSushiDouble = "adunit-bluediver-sushi-04";
        public const string AdUnitDailySupply = "adunit-bluediver-supply-05";

        // 活服远程配置默认兜底参数（离线/超时零阻塞）
        public sealed class LiveOpsConfig
        {
            public string ConfigVersion = "liveops-v1.3.3";
            public float NightRushGoldMultiplier = 1.0f;
            public float DailySupplyBonusMultiplier = 1.0f;
            public bool WeekendRushEventEnabled = false;
        }

        public static readonly LiveOpsConfig LiveOpsDefaults = new LiveOpsConfig();

        public static string ResolveAdUnitId(string placement)
        {
            if (string.IsNullOrEmpty(placement)) return AdUnitDailySupply;
            if (placement.Contains("rescue")) return AdUnitRescue;
            if (placement.Contains("airlift")) return AdUnitAirlift;
            if (placement.Contains("chest")) return AdUnitChestAll;
            if (placement.Contains("double") || placement.Contains("helper")) return AdUnitSushiDouble;
            return AdUnitDailySupply;
        }
    }
}
