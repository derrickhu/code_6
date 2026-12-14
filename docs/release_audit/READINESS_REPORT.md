# 全维度游戏上线完整性体检报告 — `code_6`

- **体检时间**：2026-12-14T23:56:41 | **引擎**：`unity`
- **总门禁结论**：**✅ GREEN（满足微信体验版自动发版条件）**
- **总计**：`32/33` 通过 · **P0 阻断 `0`** · P1 建议 `1`

## 1. 八大维度逐项实测总表

| 维度 | 检查项 | 级别 | 状态 | 实测证据 |
| :--- | :--- | :---: | :---: | :--- |
| D1 基础底座与合规 | `B1_BASE_KIT` 通用基础能力底座统一包（11项） | **P0** | ✅ PASS | audit_base_kit.py 11/11 全绿（0 P0 违规） |
| D1 基础底座与合规 | `B7_BUNDLE_ID` Unity 包名四处对齐与版本号 | **P0** | ✅ PASS | bundleId=com.xingyungua.bluediver (company=XingYunGua, product="\u84DD\u6D1E\u98DF\u5802", bundleVersion=1.5.1) |
| D1 基础底座与合规 | `B6_NO_UNLICENSED_IAP` 无版号严禁内购计费（IAP 红线） | **P0** | ✅ PASS | 未检出违规内购计费调用（纯 IAA 合规） |
| D1 基础底座与合规 | `B7_NO_FAKE_ISBN` 严禁伪造版号/占位审批文号 | **P0** | ✅ PASS | 源码未检出伪造版号/占位文号 |
| D1 基础底座与合规 | `B5_DYNAMIC_VERSION` 真实动态版本号（禁硬编码 v1.0） | **P1** | ✅ PASS | 未检出写死 UI 展示版本号 |
| D1 基础底座与合规 | `B1_WX_LINKER_GUARD` 微信驱动防 IL2CPP 裁剪保护（OpenID/UnionID/GM） | **P0** | ✅ PASS | hardRef=True, Assets/link.xml=True（确保 Gp.PublishSdk.WeChat.dll 永不被 UnityLinker 裁剪） |
| D2 音频完整度（BGM/SFX/声学） | `A1_BGM_EXIST` 循环背景音乐（BGM）覆盖 | **P0** | ✅ PASS | 已配置 2 首循环 BGM：bgm_ocean_day.mp3(30.8s), bgm_sushi_night.mp3(30.8s) |
| D2 音频完整度（BGM/SFX/声学） | `A2_SFX_VERBS` 核心游戏动词音效覆盖（5大动词族） | **P0** | ✅ PASS | 5/5 核心动词族全部覆盖（共 15 条实采样 SFX） |
| D2 音频完整度（BGM/SFX/声学） | `A3_AUDIO_ALIVE` 音频零废条/哑音检测 | **P0** | ✅ PASS | 全部 17 条音频均有效发声（峰值 >= -28 dBFS） |
| D2 音频完整度（BGM/SFX/声学） | `A4_LEAD_SILENCE` 短音效首部零死静音（防手感迟滞） | **P0** | ✅ PASS | 全部 15 条短 SFX 前导静音达标（实测最大 2.1ms <= 35ms） |
| D2 音频完整度（BGM/SFX/声学） | `A6_AUDIO_CODEC` 小游戏音频编码与包体规范 | **P0** | ✅ PASS | 音频编码规范，总计 17 轨 / 814.0 KB（无未压缩大 WAV） |
| D2 音频完整度（BGM/SFX/声学） | `A5_LOUDNESS_BALANCE` 三层响度与峰均比平衡（BGM vs SFX） | **P1** | ✅ PASS | BGM 与 SFX 响度层级、峰均比与动态跳变均处于商业舒适区间 |
| D2 音频完整度（BGM/SFX/声学） | `A7_AUDIO_LIFECYCLE` 微信切后台/来电音频中断恢复 | **P0** | ✅ PASS | 已接入后台暂停/来电中断音频恢复逻辑 |
| D2 音频完整度（BGM/SFX/声学） | `A7_MIXER_UX` 双轨音量持久化与混音体验（Ducking/节流） | **P1** | ✅ PASS | 已具备 BGM/SFX 双轨控制、持久化、并发节流与高光闪避 |
| D3 美术、字体与动效 | `V1_ASTC_QUALITY` 美术画质红线（ASTC 4×4 原尺寸零降质） | **P0** | ✅ PASS | 已检出 ASTC_4x4 导入规则且无 6x6/8x8 降质压缩 |
| D3 美术、字体与动效 | `V3_FONTS_PRESENT` 中文字库资产就绪（防微信真机缺字） | **P0** | ✅ PASS | 随包字体 4 套：Heavy.ttf(384KB), Bold.ttf(383KB), Brush.ttf(828KB), Number.ttf(10KB) |
| D3 美术、字体与动效 | `V4_ART_ANIM_ASSETS` 角色/怪物/场景美术与动作帧资产完整度 | **P1** | ✅ PASS | 美术贴图共 131 张，其中角色/怪物/动作序列相关贴图 14 张 |
| D3 美术、字体与动效 | `V5_SKILL_VFX_PARITY` 全技能手绘特效制作一致性（禁程序几何敷衍） | **P1** | ✅ PASS | 已就绪 9 张独立手绘 VFX 贴图，核心技能演出未检出 CircleSoft/WhiteRect 替代品 |
| D3 美术、字体与动效 | `V6_WX_SOCIAL_ART` 微信随包启动封面与 5:4 分享图 | **P0** | ✅ PASS | 启动封面=loading_cover.jpg(177KB)，分享图=share_card.jpg(93KB) |
| D4 4层UI审美与双分辨率实机 | `U2_UI_P0_GATE` L1+L2 实机 0 P0 与 0 Console 报错 | **P0** | ✅ PASS | P0=0, consoleErr=0（账本龄 95.8h，harness=2.3.0） |
| D4 4层UI审美与双分辨率实机 | `U3_UI_AESTHETIC` L2 审美/对比度/微碰撞（0 P1 & 审美分>=90） | **P1** | ✅ PASS | P1=0, P2=0（avgAesthetic=100.0 / min=100.0） |
| D4 4层UI审美与双分辨率实机 | `U1_FRESHNESS` 实机体检账本时效性（<=72h） | **P1** | ⚠️ WARN | issue_ledger.json 距今已 95.8 小时，建议发版前重跑确认未引入回归 |
| D5 核心玩法、FTUE 与手感 | `G2_MOTION_VITALITY` 实机战斗舞台 0.35s 动画活力实测 | **P1** | ✅ PASS | 已对 6 屏战斗态执行 0.35s 双帧像素活力核验（0 静态木桩僵直） |
| D4 4层UI审美与双分辨率实机 | `U5_UX_CRITIC` L4 玩家视角 6 维体验评审（/30） | **P1** | ✅ PASS | 6 维总分 17.8 -> 27.9/30（+10.1，最低单项 4.6/5，来源 ux_review.json） |
| D5 核心玩法、FTUE 与手感 | `G3_JUICE_HOOKS` 核心操作与打击手感反馈体系（Juice） | **P1** | ✅ PASS | 已实现 4/4 类手感机制：按钮按压弹动、震屏/顿帧、受击闪白/飘字、连击升调/反馈 |
| D6 工程健康、单测与性能 | `E1_MISSING_SCRIPT` 场景/预制体零 Missing Script | **P0** | ✅ PASS | 全量 .prefab/.unity/.scene 扫描 m_Script: {fileID: 0} == 0 |
| D6 工程健康、单测与性能 | `E3_UPDATE_GC` 帧循环零高频 GC 反模式（Update/FixedUpdate） | **P1** | ✅ PASS | 帧循环未检出 GameObject.Find / FindObjectOfType / LINQ 高频 GC 隐患 |
| D6 工程健康、单测与性能 | `E2_UNIT_TESTS` 自动化单元测试全通过 | **P0** | ✅ PASS | 8/8 Passed, 0 Failed (code6_editmode_v135.xml) |
| D6 工程健康、单测与性能 | `E4_FRAME_BUDGET` 实机帧耗时预算（<=20ms） | **P1** | ✅ PASS | 全部 22 屏实机最高均帧耗时 16.8ms <= 20ms |
| D7 埋点、活服与商业化 | `L3_ADS_SHARE` 激励广告防重入/multiton 与启动即开转发 | **P0** | ✅ PASS | 激励广告互斥与完播校验(BlueDiverApp.cs), 微信多广告位multiton(PlatformService.cs), 启动转发菜单(PlatformService.cs), 转发/朋友圈回调(PlatformService.cs) |
| D7 埋点、活服与商业化 | `L1_L2_TELEMETRY_LIVEOPS` 核心埋点漏斗与活服配置兜底 | **P1** | ✅ PASS | 埋点漏斗=已接入，活服/远程管理=已接入 |
| D7 埋点、活服与商业化 | `L0_GAME_CONTEXT` 研运发共享上下文 docs/00-game-context.md | **P2** | ✅ PASS | 已维护 docs/00-game-context.md |
| D8 微信出包、CDN 与自动发版 | `R1_R3_WX_READY` 微信导出包体、首包 CDN HTTP 200 与上传通道 | **P0** | ✅ PASS | AppID=wxd46805667e880a5e | 主包 1.18 MB (64 文件) | 分包 wasmcode 3.27 MB | 合计 4.45 MB | 已忽略 5.71 MB | ✅ HTTP 200 → e823da4a9c51e4ba.webgl.data.unityweb.bin.txt | ✅ 端口 14982 已登录 |

## 2. 待清剿根因行动清单

- **[P1][`U1_FRESHNESS`] 实机体检账本时效性（<=72h）**：issue_ledger.json 距今已 95.8 小时，建议发版前重跑确认未引入回归

## 3. 全量音频资产声学实测明细（BGM & SFX）

| 文件 | 类型 | 体积 | 时长 | 采样/声道/码率 | 首部静音 | 峰值 dBFS | 均值 RMS | 峰均比 | 诊断标记 |
| :--- | :---: | ---: | ---: | :---: | ---: | ---: | ---: | ---: | :--- |
| `bgm_ocean_day.mp3` | BGM | 361.3KB | 30.77s | 44100Hz/2ch/96k | 6.0ms | -2.6 | -19.0 | 16.4dB | OK |
| `bgm_sushi_night.mp3` | BGM | 361.3KB | 30.77s | 44100Hz/2ch/96k | 5.9ms | -2.3 | -18.0 | 15.8dB | OK |
| `sfx_chest_open.mp3` | SFX | 8.9KB | 0.68s | 44100Hz/1ch/107k | 1.5ms | -2.2 | -15.1 | 12.8dB | OK |
| `sfx_click.mp3` | SFX | 2.5KB | 0.14s | 44100Hz/1ch/145k | 1.5ms | -2.2 | -16.1 | 13.9dB | OK |
| `sfx_coin.mp3` | SFX | 4.9KB | 0.34s | 44100Hz/1ch/118k | 1.5ms | -2.4 | -15.3 | 12.9dB | OK |
| `sfx_crit_burst.mp3` | SFX | 4.9KB | 0.36s | 44100Hz/1ch/112k | 0.0ms | -0.2 | -12.0 | 11.8dB | OK |
| `sfx_dive_splash.mp3` | SFX | 8.3KB | 0.65s | 44100Hz/1ch/104k | 0.0ms | -2.7 | -16.5 | 13.8dB | OK |
| `sfx_fanfare.mp3` | SFX | 12.0KB | 0.95s | 44100Hz/1ch/103k | 1.6ms | -2.4 | -17.0 | 14.6dB | OK |
| `sfx_fish_catch.mp3` | SFX | 6.8KB | 0.52s | 44100Hz/1ch/106k | 1.5ms | -2.1 | -14.0 | 11.9dB | OK |
| `sfx_fish_hit.mp3` | SFX | 3.7KB | 0.24s | 44100Hz/1ch/126k | 0.0ms | -2.6 | -16.8 | 14.2dB | OK |
| `sfx_harpoon_fire.mp3` | SFX | 4.3KB | 0.30s | 44100Hz/1ch/118k | 0.2ms | -2.2 | -15.0 | 12.7dB | OK |
| `sfx_knife_slash.mp3` | SFX | 3.7KB | 0.24s | 44100Hz/1ch/126k | 0.0ms | -1.5 | -16.8 | 15.3dB | OK |
| `sfx_shark_roar.mp3` | SFX | 9.8KB | 0.78s | 44100Hz/1ch/103k | 2.1ms | -2.1 | -13.4 | 11.3dB | OK |
| `sfx_sushi_chop.mp3` | SFX | 4.0KB | 0.28s | 44100Hz/1ch/117k | 0.1ms | -3.5 | -19.0 | 15.4dB | OK |
| `sfx_tea_pour.mp3` | SFX | 6.2KB | 0.45s | 44100Hz/1ch/112k | 1.5ms | -2.3 | -14.7 | 12.4dB | OK |
| `sfx_upgrade_levelup.mp3` | SFX | 6.5KB | 0.48s | 44100Hz/1ch/110k | 2.0ms | -0.4 | -8.9 | 8.4dB | OK |
| `sfx_wasabi_grind.mp3` | SFX | 4.9KB | 0.34s | 44100Hz/1ch/118k | 0.4ms | -8.9 | -22.9 | 14.1dB | OK |
