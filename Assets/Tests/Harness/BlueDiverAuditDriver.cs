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
    /// 《暗潮摸金船》v7.0 【92% 全屏实景活海单指动作割草 × 动态暗夜探照光影 × 肉鸽 3 选 1 × 绿塔分岔撤离】双分辨率 GPU 验收驱动（9 屏）。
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

        public string ProjectName => "暗潮摸金船 (code_6 v7.0)";
        public float DesignWidth => PortraitViewport.DesignW;
        public float DesignHeight => PortraitViewport.DesignH;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "dredge_dark_maritime_extraction",
            description = "《暗潮摸金船》v7.0：92% 全屏实景活海单指控船割草 + 动态暗夜探照光影 + 海面双选武装门 + 肉鸽 3 选 1 超武进化 + 绿光灯塔实体分岔撤离。",
            maxPureWhiteRatio = 0.20f,
            maxNeonGlareRatio = 0.14f,
            minStageLuminanceSpan = 0.24f,
            minStageFigureGroundSep = 0.04f,
            enforceTextContrast = true,
            minReadableFontDesignPx = 22f,
        };

        public IEnumerator WaitUntilGameReady()
        {
            int guard = 0;
            while ((BlueDiverApp.Instance == null || BlueDiverApp.Instance.HarborHub == null || PortraitViewport.PhoneRoot == null) && guard < 180)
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
            p.Gold = 12800;
            p.VoyageCount = 2;
            p.BestSingleHaul = 28600;
            p.CargoLevel = 2;
            p.EngineLevel = 2;
            p.WinchLevel = 2;
            p.UnlockedZoneMax = 1;
            p.SelectedZoneIndex = 0;
            p.TutorialCompleted = true;
            foreach (var id in new[] { "pearl_shell", "bronze_pocket", "brass_sextant", "mutant_angler", "emperor_crown" })
            {
                var c = p.GetOrCreateCodex(id);
                c.Discovered = true;
                c.TotalExtracted = 2;
                c.BestValue = GameDefs.FindLoot(id).BaseValue;
            }
        }

        public IReadOnlyList<AuditScenario> BuildScenarios() => new List<AuditScenario>
        {
            new AuditScenario
            {
                Id = "00_loading_screen",
                Label = "统一合规启动封面（暗潮摸金船 + CADPA 12+）",
                IsLoadingScreen = true,
                SettleFrames = 6,
                ExtraWaitSec = 0.10f,
                EnterRoutine = EnterLoading,
                ExitRoutine = ExitLoading,
            },
            new AuditScenario
            {
                Id = "01_harbor_hub",
                Label = "迷雾码头主城（实景泊港摸金船 + 暖灯海湾 + 极简操控坞）",
                IsGameplayStage = true,
                IsFtueStart = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.10f, y = 0.34f, w = 0.80f, h = 0.34f },
                SettleFrames = 8,
                ExtraWaitSec = 0.20f,
                EnterRoutine = EnterHarborHub,
            },
            new AuditScenario
            {
                Id = "02_shipyard_upgrade",
                Label = "船坞实战改装弹窗（宝舱/涡轮/重炮/钢甲/声呐）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterShipyardModal,
            },
            new AuditScenario
            {
                Id = "03_codex_museum",
                Label = "深海百宝藏馆（12 件异形珍宝图鉴）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterCodexModal,
            },
            new AuditScenario
            {
                Id = "04_fullscreen_stage1_action",
                Label = "92% 全屏实景活海激战（0格盘 + 双选武装海门 + 秘宝沉船 + 暖金弹幕）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.06f, y = 0.22f, w = 0.88f, h = 0.56f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterStage1Action,
            },
            new AuditScenario
            {
                Id = "05_roguelike_3pick_draft",
                Label = "满经验暂停肉鸽 3 选 1 超武进化（暗海铜木高对比大卡 + 零米黄弹窗）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.16f,
                EnterRoutine = EnterSkillDraft,
            },
            new AuditScenario
            {
                Id = "06_fullscreen_lighthouse_fork",
                Label = "海面实体分岔抉择（左转绿光灯塔稳赚返航 vs 右转暴雨深潜 ×1.8）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.06f, y = 0.22f, w = 0.88f, h = 0.56f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterLighthouseFork,
            },
            new AuditScenario
            {
                Id = "07_fullscreen_stage3_kraken_boss",
                Label = "暴雨暗夜巨妖王决战（动态暗夜探照灯 + 扇形墨球 + 红圈预警 + 超武齐射 ×3.0）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.06f, y = 0.22f, w = 0.88f, h = 0.56f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterStage3KrakenBoss,
            },
            new AuditScenario
            {
                Id = "08_blackmarket_appraisal",
                Label = "码头黑市鉴宝估价（海区倍率 + 撬锁黑铁箱 + 双倍竞拍）",
                IsGameplayStage = false,
                SettleFrames = 8,
                ExtraWaitSec = 0.22f,
                EnterRoutine = EnterAppraisal,
            },
        };

        IEnumerator EnterLoading()
        {
            App.SetLoadingProgressForInspect(0.74f, "正在装填重型鱼叉炮与探照灯...");
            yield return null;
        }

        IEnumerator ExitLoading()
        {
            App.HideLoadingForAudit();
            yield return null;
        }

        IEnumerator EnterHarborHub()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.ShowHarborHub();
            App.HarborHub.CloseModal();
            yield return null;
        }

        IEnumerator EnterShipyardModal()
        {
            App.ShowHarborHub();
            App.HarborHub.OpenModal("upgrade");
            yield return null;
        }

        IEnumerator EnterCodexModal()
        {
            App.ShowHarborHub();
            App.HarborHub.OpenModal("codex");
            yield return null;
        }

        IEnumerator EnterStage1Action()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartVoyage();
            var sim = App.VoyageView.ActiveSim;
            if (!App.VoyageView.HasValidLivingOceanMaterial) Debug.LogError("LivingOcean material missing!");
            if (!App.VoyageView.HasValidDynamicLightingMaterial) Debug.LogError("DynamicLighting material missing!");
            sim.SetupForShowcase(1, VoyagePhase.Sailing);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 14; i++) sim.Step(0.05f, out _, out _);
            yield return null;
        }

        IEnumerator EnterSkillDraft()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(2, VoyagePhase.SkillDraft);
            App.VoyageView.SyncOverlayVisibility();
            yield return null;
        }

        IEnumerator EnterLighthouseFork()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(1, VoyagePhase.Sailing, withFork: true);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 6; i++) sim.Step(0.04f, out _, out _);
            yield return null;
        }

        IEnumerator EnterStage3KrakenBoss()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(3, VoyagePhase.Sailing);
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 12; i++) sim.Step(0.05f, out _, out _);
            App.VoyageView.TriggerShowcaseLightning(0.40f);
            yield return null;
        }

        IEnumerator EnterAppraisal()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(3, VoyagePhase.Sailing);
            sim.ForceExtractForTest();
            App.OnVoyageExtracted(sim);
            yield return null;
        }
    }
}
#endif
