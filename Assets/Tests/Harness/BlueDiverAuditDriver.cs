#if STUDIO_TEST_HARNESS
using System.Collections;
using System.Collections.Generic;
using BlueDiver.Game;
using BlueDiver.Sim;
using Studio.TestHarness;
using UnityEngine;

namespace BlueDiver.TestHarness
{
    /// <summary>
    /// 《深蓝寿司屋》(code_6) 行业顶级 4 层实机审美 + 动态活力 + 全流程 TDD 体检驱动：
    /// 覆盖启动封面、旗舰主城（首日FTUE）、四大弹窗（装备/图鉴/补给/纯净个人中心）、
    /// 白天潜海（多帧踢水+礁石+逃生舱+武器箱+360°鱼叉+小刀+副武）、夜晚排菜单、实时跑堂冲刺与打烊报表共 10 屏！
    /// 仅在 STUDIO_TEST_HARNESS 宏与 -studio-audit 命令行开启时运行，正式包零污染。
    /// </summary>
    public sealed class BlueDiverAuditDriver : IAestheticAuditDriver
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachIfAuditMode()
        {
            if (!DualResAuditRunner.HasCliAuditFlag(out string outDir, out string profile, out bool capsule))
                return;
            DualResAuditRunner.StartAudit(new BlueDiverAuditDriver(), outDir, profile, capsule);
        }

        public string ProjectName => "深蓝寿司屋 (code_6)";
        public float DesignWidth => PortraitViewport.DesignW;
        public float DesignHeight => PortraitViewport.DesignH;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "ghibli_maritime_izakaya",
            description = "吉卜力晴朗海岛水粉 × 温暖和风寿司屋：冷调海蓝底景配暖金/珊瑚焦前景，羊皮纸奶油窗体，严禁刺眼纯白与霓虹过曝。",
            maxPureWhiteRatio = 0.22f,
            maxNeonGlareRatio = 0.12f,
            minStageLuminanceSpan = 0.34f,
            minStageFigureGroundSep = 0.05f,
            enforceTextContrast = true,
            minReadableFontDesignPx = 26f,
        };

        public IEnumerator WaitUntilGameReady()
        {
            int guard = 0;
            while ((BlueDiverApp.Instance == null || BlueDiverApp.Instance.BoatHub == null || PortraitViewport.PhoneRoot == null) && guard < 180)
            {
                guard++;
                yield return null;
            }
            for (int i = 0; i < 6; i++) yield return null;
        }

        public RectTransform ResolvePhoneRoot() => PortraitViewport.PhoneRoot;

        public void ConfigureResolutionProfile(string profileName, bool simulateCapsule, float simulatedCapsuleBottomPx)
        {
            float bottomSafePx = simulateCapsule ? Screen.height * 0.028f : 0f;
            PortraitViewport.SetSimulatedSafeInsets(simulateCapsule ? simulatedCapsuleBottomPx : 0f, bottomSafePx);
        }

        BlueDiverApp App => BlueDiverApp.Instance;

        void SeedShowcaseProgress()
        {
            var p = App.Progress;
            p.Gold = 680;
            p.Day = 2;
            p.CookstaLikes = 88;
            p.Phase = DayPhase.Morning;
            p.TutorialCompleted = true;
            p.TutorialStep = 4;
            p.DialogueSeenMask = 3;
            p.SeasoningStock = 2;
            p.CommissionIndex = 0;
            p.CommissionProgress = 2;
            if (p.CookstaFeed == null || p.CookstaFeed.Count == 0)
            {
                p.AddCookstaPost("第1夜 · ★美食评委：「极上大腹金枪鱼太绝了！」♥+22");
                p.AddCookstaPost("第1夜 · 探店达人酥酥：「炙烤红鲷寿司入口即化！」♥+11");
            }
            foreach (var fid in new[] { "tuna", "snapper", "clownfish", "lionfish", "eel" })
            {
                var st = p.GetOrCreateStock(fid);
                st.Count = 5;
                st.TotalCaught = 5;
                st.BestStars = 3;
            }
        }

        public IReadOnlyList<AuditScenario> BuildScenarios() => new List<AuditScenario>
        {
            new AuditScenario
            {
                Id = "00_loading_screen",
                Label = "统一合规启动封面（v2.0 套件+CADPA 12+）",
                IsLoadingScreen = true,
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = EnterLoading,
                ExitRoutine = ExitLoading,
            },
            new AuditScenario
            {
                Id = "01_boat_hub_main",
                Label = "渔船海湾旗舰主城（纯通透吉卜力天海+水中阿海+暖象牙胶囊）",
                IsGameplayStage = true,
                IsFtueStart = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.04f, y = 0.44f, w = 0.92f, h = 0.38f },
                SettleFrames = 8,
                ExtraWaitSec = 0.20f,
                EnterRoutine = EnterBoatHub,
            },
            new AuditScenario
            {
                Id = "01b_boat_hub_day1_ftue",
                Label = "首日新档主城引导（聚焦核心三步玩法+脉冲箭头直指纵身潜海）",
                IsGameplayStage = true,
                StageViewportBox = new NormalizedRect { x = 0.04f, y = 0.44f, w = 0.92f, h = 0.36f },
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterBoatHubDay1Ftue,
            },
            new AuditScenario
            {
                Id = "02_idiver_phone",
                Label = "蓝洞手机·武器锻造工坊（永久副武器+调味料+四合一标签）",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = () => EnterBoatModal(() => App.BoatHub.OpenPhoneWeaponsForQa()),
                ExitRoutine = CloseBoatModal,
            },
            new AuditScenario
            {
                Id = "03_gear_modal",
                Label = "蓝洞手机·潜水装备升级（4大装备+服务员）",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = () => EnterBoatModal(() => App.BoatHub.OpenGearForQa()),
                ExitRoutine = CloseBoatModal,
            },
            new AuditScenario
            {
                Id = "04_marinca_modal",
                Label = "蓝洞手机·海洋鱼类图鉴（8种鱼与8道菜）",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = () => EnterBoatModal(() => App.BoatHub.OpenMarincaForQa()),
                ExitRoutine = CloseBoatModal,
            },
            new AuditScenario
            {
                Id = "05_supply_modal",
                Label = "每日海上补给与里程碑宝箱弹窗",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = () => EnterBoatModal(() => App.BoatHub.OpenSupplyForQa()),
                ExitRoutine = CloseBoatModal,
            },
            new AuditScenario
            {
                Id = "06_profile_modal",
                Label = "纯净个人中心弹窗（零Debug/GM外露）",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = () => EnterBoatModal(() => App.BoatHub.OpenProfileForQa()),
                ExitRoutine = CloseBoatModal,
            },
            new AuditScenario
            {
                Id = "07_diving_ocean",
                Label = "白天深海蓝洞潜猎实机（英雄潜水员+锁鱼准星+毛玻璃战斗圆轮+海草礁石）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterDivingOcean,
            },
            new AuditScenario
            {
                Id = "07b_diving_day1_ftue",
                Label = "首日潜海交互教学（左手滑屏幽灵摇杆+捕鱼0/3目标+智能锁鱼）",
                IsGameplayStage = true,
                SettleFrames = 8,
                ExtraWaitSec = 0.18f,
                EnterRoutine = EnterDivingDay1Ftue,
            },
            new AuditScenario
            {
                Id = "08_sushi_prep",
                Label = "夜晚寿司屋排菜单弹窗（主题祭典+调味料增幅+份数微调）",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = EnterSushiPrep,
            },
            new AuditScenario
            {
                Id = "09_sushi_rush",
                Label = "夜晚寿司屋高能营业实机（4凳像素对齐+厨台遮挡赤木+洁净奔跑阿海）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.04f, y = 0.34f, w = 0.92f, h = 0.54f },
                SettleFrames = 6,
                ExtraWaitSec = 0.08f,
                EnterRoutine = EnterSushiRush,
            },
            new AuditScenario
            {
                Id = "10_sushi_report",
                Label = "夜晚打烊营业报表与热搜翻倍结算窗",
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = EnterSushiReport,
            },
        };

        IEnumerator EnterLoading()
        {
            App.SetLoadingProgressForInspect(0.76f, "正在探测阳光深海洋流... 76%");
            yield return null;
        }

        IEnumerator ExitLoading()
        {
            App.HideLoadingForAudit();
            yield return null;
        }

        IEnumerator EnterBoatHub()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.ClearPendingHaulSummary();
            App.ShowBoatHub();
            App.BoatHub.CloseModalForQa();
            yield return null;
        }

        IEnumerator EnterBoatHubDay1Ftue()
        {
            App.HideLoadingForAudit();
            App.ClearPendingHaulSummary();
            var p = App.Progress;
            p.Day = 1;
            p.Phase = DayPhase.Morning;
            p.Gold = 120;
            p.CookstaLikes = 18;
            p.CommissionIndex = 0;
            p.CommissionProgress = 0;
            p.TutorialCompleted = false;
            p.TutorialStep = 0;
            p.Stocks.Clear();
            App.ShowBoatHub();
            App.BoatHub.CloseModalForQa();
            yield return null;
        }

        IEnumerator EnterDivingDay1Ftue()
        {
            App.HideLoadingForAudit();
            var p = App.Progress;
            p.Day = 1;
            p.Phase = DayPhase.Morning;
            p.TutorialCompleted = false;
            p.TutorialStep = 0;
            p.Stocks.Clear();
            App.StartDiveSession();
            yield return null;
        }

        IEnumerator EnterBoatModal(System.Action opener)
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.ShowBoatHub();
            opener?.Invoke();
            yield return null;
        }

        IEnumerator CloseBoatModal()
        {
            App.BoatHub.CloseModalForQa();
            yield return null;
        }

        IEnumerator EnterDivingOcean()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartDiveSession();
            yield return null;
        }

        IEnumerator EnterSushiPrep()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartSushiNight();
            yield return null;
        }

        IEnumerator EnterSushiRush()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartSushiNight();
            App.SushiView.ForceStartRushForQa();
            yield return null;
        }

        IEnumerator EnterSushiReport()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartSushiNight();
            App.SushiView.ForceFinishReportForQa();
            yield return null;
        }
    }
}
#endif
