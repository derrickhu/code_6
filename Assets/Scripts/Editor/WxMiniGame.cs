using System;
using System.IO;
using System.Reflection;
using BlueDiver.Platform;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BlueDiver.EditorTools
{
    /// <summary>
    /// 《蓝洞食堂》微信小游戏导出（AppID: wxd46805667e880a5e）与 Mac 实机视觉验收构建工具。
    /// </summary>
    public static class WxMiniGame
    {
        const string ConfigPath = "Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset";

        [MenuItem("BlueDiver/构建 Mac 实机 Demo")]
        public static void BuildMacDemoPlayer()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string outPath = GetArg("-demo-out") ?? Path.Combine(ProjectRoot, "Builds", "BlueDiverDemo.app");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath) ?? ProjectRoot);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.scene" },
                locationPathName = outPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"[BlueDiver] Mac Demo Build: {report.summary.result} -> {outPath}");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("BlueDiver/导出微信小游戏 (WeChat MiniGame)")]
        public static void Export()
        {
            int code = 1;
            try
            {
                ActivateWeChat();
                EnsureConfig();
                ShaderBundleGuard.EnsureAll();
                ApplyLoadingCover("--prepare-only");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.scene", true) };
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"[微信] 开始转换《{CloudConfig.GameName}》AppID={CloudConfig.WechatAppId} CDN={CloudConfig.AssetCdn}");
                object result = Invoke("WeChatWASM.WXConvertCore", "DoExport", new object[] { true });
                bool ok = result != null && result.ToString() == "SUCCEED";
                Debug.Log("[微信] 转换结果：" + (result ?? "未找到 WeChatWASM.WXConvertCore"));
                bool exported = ok && Directory.Exists(Path.Combine(ProjectRoot, "wechat-minigame", "minigame"));
                if (exported)
                {
                    ApplyLoadingCover();
                }
                code = exported && CheckGameJs() ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogError("[微信] 导出失败：" + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void ApplyLoadingCover(string extraArg = "")
        {
            string script = Path.Combine(ProjectRoot, "tools", "wechat_loading_cover.py");
            if (!File.Exists(script))
                throw new Exception("缺少工作室标准封面补丁脚本: " + script);
            string args = string.IsNullOrEmpty(extraArg) ? "\"" + script + "\"" : "\"" + script + "\" " + extraArg;
            string py = File.Exists("/usr/bin/python3") ? "/usr/bin/python3" : "python3";
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = py,
                Arguments = args,
                WorkingDirectory = ProjectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (var p = System.Diagnostics.Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (!string.IsNullOrEmpty(stdout)) Debug.Log("[微信] " + stdout.Trim());
                if (p.ExitCode != 0)
                    throw new Exception($"启动封面与 game.js 对齐补丁失败 (exit {p.ExitCode}): {stderr}");
            }
        }

        static bool CheckGameJs()
        {
            string jsPath = Path.Combine(ProjectRoot, "wechat-minigame", "minigame", "game.js");
            if (!File.Exists(jsPath)) return false;
            string js = File.ReadAllText(jsPath);
            bool hasNoBorder = js.Contains("scaleMode.noBorder") && js.Contains("designWidth: 720") && js.Contains("designHeight: 1280");
            bool hasCdn = js.Contains(CloudConfig.AssetCdn);
            if (!hasNoBorder) Debug.LogError("[微信] game.js loadingPageConfig 未对齐 720x1280 scaleMode.noBorder，将导致真机进度条错位！");
            if (!hasCdn) Debug.LogError("[微信] game.js 缺少 CDN 地址！");
            return hasNoBorder && hasCdn;
        }

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        static void EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ConfigPath);
            if (config == null) throw new Exception("缺少 " + ConfigPath);
            var so = new SerializedObject(config);
            Set(so, "ProjectConf.projectName", CloudConfig.GameKey);
            Set(so, "ProjectConf.Appid", CloudConfig.WechatAppId);
            Set(so, "ProjectConf.CDN", CloudConfig.AssetCdn);
            Set(so, "ProjectConf.relativeDST", "wechat-minigame");
            Set(so, "ProjectConf.DST", Path.Combine(ProjectRoot, "wechat-minigame"));
            Set(so, "ProjectConf.assetLoadType", 0);
            Set(so, "ProjectConf.compressDataPackage", false);
            Set(so, "ProjectConf.Orientation", 0);
            Set(so, "ProjectConf.HideAfterCallMain", false);
            Set(so, "CompileOptions.showMonitorSuggestModal", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        static void ActivateWeChat()
        {
            var t = typeof(EditorUserBuildSettings);
            var p = t.GetProperty("activeMiniGameSubplatform", BindingFlags.Public | BindingFlags.Static)
                 ?? t.GetProperty("activeSubplatform", BindingFlags.Public | BindingFlags.Static);
            if (p != null && p.CanWrite)
                p.SetValue(null, Enum.ToObject(p.PropertyType, 1));
        }

        static void Set(SerializedObject so, string prop, object val)
        {
            var p = so.FindProperty(prop);
            if (p == null) return;
            if (val is string s) p.stringValue = s;
            else if (val is int iv) p.intValue = iv;
            else if (val is bool bv) p.boolValue = bv;
        }

        static object Invoke(string typeName, string methodName, object[] args)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(typeName);
                if (t == null) continue;
                var m = t.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (m != null) return m.Invoke(null, args);
            }
            return null;
        }

        static string GetArg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == key) return args[i + 1];
            return null;
        }
    }
}
