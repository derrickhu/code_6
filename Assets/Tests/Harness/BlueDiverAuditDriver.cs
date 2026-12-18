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
    /// 《暗潮摸金船》v8.0 【纯正《Pirate Raid 海盗掠夺》开放群岛侧舷海战 × 拟人木质舵盘 × 泊港自动叮叮卸货 × 雾海灯塔解锁】双分辨率 GPU 验收驱动（9 屏）。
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

        public string ProjectName => "暗潮摸金船 (code_6 v8.0)";
        public float DesignWidth => PortraitViewport.DesignW;
        public float DesignHeight => PortraitViewport.DesignH;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "dredge_dark_maritime_extraction",
            description = "《暗潮摸金船》v8.0：3200×3000 开放群岛自由航海 + 浮动木质舵盘拟人航速 + 左右独立侧舷炮扇形射界 + 敌舰红扇预警 + 泊港自动卸货 + 雾海灯塔注金驱雾。",
            maxPureWhiteRatio = 0.20f,
            maxNeonGlareRatio = 0.14f,
            minStageLuminanceSpan = 0.22f,
            minStageFigureGroundSep = 0.04f,
            enforceTextContrast = true,
            minReadableFontDesignPx = 20f,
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
            p.Gold = 3600;
            p.VoyageCount = 2;
            p.BestSingleHaul = 28600;
            p.CargoLevel = 2;
            p.EngineLevel = 2;
            p.WinchLevel = 3; // 4 门铁甲侧舷重炮齐射展示！
            p.HullLevel = 2;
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
                Label = "迷雾码头主城（实景泊港战船 + 左右 4 门侧舷炮配置条 + 极简操控坞）",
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
                Label = "船坞实战改装弹窗（侧舷重炮 2-6门 / 秘宝货舱 / 钢铁船甲 / 破浪风帆 / 重击声呐）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterShipyardModal,
            },
            new AuditScenario
            {
                Id = "03_codex_museum",
                Label = "深海百宝藏馆（12 件古董与传世大红图鉴）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.15f,
                EnterRoutine = EnterCodexModal,
            },
            new AuditScenario
            {
                Id = "04_sector1_broadside_duel",
                Label = "开放群岛侧舷炮对决（左右可见扇形射界 + 敌舰红扇预警 + 弧线炮弹 + 浮动木质舵盘）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.06f, y = 0.22f, w = 0.88f, h = 0.56f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterSector1BroadsideDuel,
            },
            new AuditScenario
            {
                Id = "05_home_wharf_auto_unload",
                Label = "南方母港泊位自动卸货（绿金卸货环 + 货箱飞卸叮叮入账 + 船坞浮标 + 黑市鉴宝按钮）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.06f, y = 0.22f, w = 0.88f, h = 0.56f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterHomeWharfUnload,
            },
            new AuditScenario
            {
                Id = "06_dock_shipyard_live",
                Label = "海上船坞实时改装弹窗（不切场景当场升级侧舷重炮与货舱）",
                IsGameplayStage = false,
                SettleFrames = 6,
                ExtraWaitSec = 0.16f,
                EnterRoutine = EnterDockShipyardLive,
            },
            new AuditScenario
            {
                Id = "07_sector3_kraken_broadside",
                Label = "克苏鲁风暴深渊巨妖王侧舷决战（动态暗夜探照灯 + 触手红圈 + 天雷暴雨 + 黄金王冠掉落）",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                StageViewportBox = new NormalizedRect { x = 0.06f, y = 0.22f, w = 0.88f, h = 0.56f },
                SettleFrames = 8,
                ExtraWaitSec = 0.24f,
                EnterRoutine = EnterSector3KrakenBoss,
            },
            new AuditScenario
            {
                Id = "08_blackmarket_appraisal",
                Label = "码头黑市鉴宝估价（撬锁黑铁箱 + 传世大红皇室御印 + 双倍竞拍）",
                IsGameplayStage = false,
                SettleFrames = 8,
                ExtraWaitSec = 0.22f,
                EnterRoutine = EnterAppraisal,
            },
        };

        IEnumerator EnterLoading()
        {
            App.SetLoadingProgressForInspect(0.74f, "正在装填左右侧舷重炮与航海罗盘...");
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

        IEnumerator EnterSector1BroadsideDuel()
        {
            App.HideLoadingForAudit();
            SeedShowcaseProgress();
            App.StartVoyage();
            var sim = App.VoyageView.ActiveSim;
            if (!App.VoyageView.HasValidLivingOceanMaterial) Debug.LogError("LivingOcean material missing!");
            if (!App.VoyageView.HasValidDynamicLightingMaterial) Debug.LogError("DynamicLighting material missing!");
            sim.SetupForShowcase(1, VoyagePhase.Sailing);
            App.VoyageView.ClearFloatLabelsImmediate();
            App.VoyageView.SyncOverlayVisibility();
            // 仅推进 3 帧（0.12s），清晰定格左右舷 8 发弧线铁炮弹齐射空中飞行 + 敌舰红扇蓄力预警高光瞬间！
            for (int i = 0; i < 3; i++) sim.Step(0.04f, out _, out _);
            App.VoyageView.ShowJoystickForShowcase(new Vector2(-240f, -520f), new Vector2(0.32f, 0.86f));
            yield return null;
        }

        IEnumerator EnterHomeWharfUnload()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(2, VoyagePhase.Sailing);
            App.VoyageView.HideJoystickImmediate();
            App.VoyageView.ClearFloatLabelsImmediate();
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 5; i++) sim.Step(0.04f, out _, out _);
            yield return null;
        }

        IEnumerator EnterDockShipyardLive()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(2, VoyagePhase.DockShipyard);
            App.VoyageView.HideJoystickImmediate();
            App.VoyageView.ClearFloatLabelsImmediate();
            App.VoyageView.SyncOverlayVisibility();
            yield return null;
        }

        IEnumerator EnterSector3KrakenBoss()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(4, VoyagePhase.Sailing);
            App.VoyageView.HideJoystickImmediate();
            App.VoyageView.ClearFloatLabelsImmediate();
            App.VoyageView.SyncOverlayVisibility();
            for (int i = 0; i < 4; i++) sim.Step(0.04f, out _, out _);
            App.VoyageView.TriggerShowcaseLightning(0.36f);
            yield return null;
        }

        IEnumerator EnterAppraisal()
        {
            var sim = App.VoyageView.ActiveSim;
            if (sim == null) { App.StartVoyage(); sim = App.VoyageView.ActiveSim; }
            sim.SetupForShowcase(4, VoyagePhase.Sailing);
            sim.ForceExtractForTest();
            App.OnVoyageExtracted(sim);
            yield return null;
        }
    }
}
#endif
