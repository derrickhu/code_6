using Gp.PublishSdk;

namespace BlueDiver.Platform
{
    /// <summary>
    /// 《暗潮摸金船》（code_6 / 技术标识 bluediver）云端、活服兜底与发行标识配置。
    /// 微信小游戏独立账号 AppID (wxd46805667e880a5e)，CDN 沿用独立 bluediver 前缀零中断物理隔离。
    /// </summary>
    public static class CloudConfig
    {
        public const string GameKey = "bluediver";
        public const string GameName = "暗潮摸金船";
        public const string WechatAppId = "wxd46805667e880a5e";
        public const string CopyrightHolder = "深圳幸运呱科技有限公司";
        public const string CopyrightOwner = CopyrightHolder;
        public const string ShareTitle = "暗潮摸金船：深海摸出传世大红，极限冲灯塔撤离！";
        public const string ShareImageUrl = "images/share_card.jpg";

        public static string BaseUrl => PublishSdkConfig.DefaultCloudBaseOrigin;
        public static string AltUrl => PublishSdkConfig.FallbackCloudBaseOrigin;
        public const string AssetCdn = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/" + GameKey;

        // CloudBase 云存档接口与元数据键
        public const int SchemaVersion = 3;
        public const string PullPath = "/" + GameKey + "-api/save/pull";
        public const string PushPath = "/" + GameKey + "-api/save/push";
        public const string WipePath = "/" + GameKey + "-api/save/wipe";
        public const string ManageIdentityKey = GameKey + "_manage_identity_v1";
        public const string SaveSlotKey = GameKey + "_progress_v1";
        public const string SyncMetaKey = GameKey + "_sync_meta_v1";
        public const float RequestTimeoutSec = 6.0f;

        // 微信多激励视频广告位（四大损失厌恶原生激励点 + 每日补给）
        public const string AdUnitRescue = "adunit-bluediver-rescue-01";
        public const string AdUnitBasket = "adunit-bluediver-airlift-02";
        public const string AdUnitChestPry = "adunit-bluediver-chest-03";
        public const string AdUnitAppraiseDouble = "adunit-bluediver-sushi-04";
        public const string AdUnitRadarReveal = "adunit-bluediver-supply-05";

        public sealed class LiveOpsConfig
        {
            public string ConfigVersion = "liveops-v3.0.0";
            public float NightRushGoldMultiplier = 1.0f;
            public float DailySupplyBonusMultiplier = 1.0f;
            public bool WeekendRushEventEnabled = false;
        }

        public static readonly LiveOpsConfig LiveOpsDefaults = new LiveOpsConfig();

        public static string ResolveAdUnitId(string placement)
        {
            if (string.IsNullOrEmpty(placement)) return AdUnitRadarReveal;
            if (placement.Contains("rescue")) return AdUnitRescue;
            if (placement.Contains("basket")) return AdUnitBasket;
            if (placement.Contains("chest") || placement.Contains("pry")) return AdUnitChestPry;
            if (placement.Contains("double") || placement.Contains("appraise")) return AdUnitAppraiseDouble;
            return AdUnitRadarReveal;
        }
    }
}
