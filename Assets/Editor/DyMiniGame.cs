using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Liangshan.EditorTools
{
    /// <summary>
    /// 村口大战外星人 抖音小游戏一键导出器（适配团结引擎 2022.3 + 字节跳动官方 TTSDK com.bytedance.ttsdk）：
    /// - 命令行：-buildTarget WeixinMiniGame -executeMethod Liangshan.EditorTools.DyMiniGame.Export
    /// - 配合 release_minigame.mjs --platform dy：影子目录自动剥离 Assets/WX-WASM-SDK-V2 并嵌入式挂载官方 TTSDK，零冲突导出
    /// - 自动注入 DOUYIN_MINIGAME 宏、固定全部自定义 Shader 防裁剪、打包 ArtCdn AssetBundles、对接全渠道共享 CDN (cunkou/)
    /// - 导出后自动执行 tools/patch_dy_export.py（印刻版本号封面、usePrivacyCheck、0KB data-package CDN 回退与性能白框屏蔽）
    /// </summary>
    public static class DyMiniGame
    {
        public const string DouyinAppId = CloudConfig.DouyinAppId;
        public const string ProjectName = "村口大战外星人";
        // 全工作室「一款游戏一套共享 CDN」铁律：微信 (.bin.txt) 与抖音 (.bin.br) 首包按 MD5 哈希文件名天然共存于同一 CDN 根路径；尾斜杠兼容 DATA_CDN + dataFileSubPrefix + filename
        public const string UnitySharedCdnUrl = CloudConfig.AssetCdn + "/";
        public const string UnitySharedCdnHost = "726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la";

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string OutputRoot => Path.Combine(ProjectRoot, "douyin-minigame");

        [MenuItem("村口大战外星人/导出抖音小游戏 (官方TTSDK)")]
        public static void Export()
        {
            int code = ExportCore() ? 0 : 1;
            if (Application.isBatchMode)
                EditorApplication.Exit(code);
        }

        public static bool ExportCore()
        {
            try
            {
                ActivateDouyinMiniGameTarget();
                EnsureAlwaysIncludedShaders();
                PrepareLoadingCover();
                AssetDatabase.Refresh();

                long packs = ArtPacks.Build(EditorUserBuildSettings.activeBuildTarget);
                Debug.Log($"[抖音] 图包 {packs / 1048576f:0.0} MB。首包与图包共用共享 CDN ({UnitySharedCdnUrl})：导出后跑 node tools/upload_cdn.mjs。");
                Debug.Log($"[抖音] 开始通过字节官方 TTSDK 导出抖音小游戏（appId={DouyinAppId}, bundleVersion={PlayerSettings.bundleVersion}）...");

                bool exported = InvokeTtsdkBuildForTuanjie(OutputRoot);
                if (!exported)
                {
                    Debug.LogError(
                        "[抖音] 未检测到字节跳动官方 TTSDK (com.bytedance.ttsdk / com.bytedance.starksdk) 或 BuildForTuanjie 导出失败。\n" +
                        "请通过工作室统一流水线运行：node \"$DEV_SKILL_ROOT/skills/10-dev/04-platform/wechat-minigame-export/scripts/release_minigame.mjs\" --project /Users/huyi/dk_proj/code_1 --platform dy --desc \"...\"");
                    return false;
                }

                if (Directory.Exists(OutputRoot))
                {
                    CopyShareThumbnail(OutputRoot);
                    ApplyPostExportPatch();
                    return VerifyOutput(OutputRoot);
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogError("[抖音] 导出异常：" + ex);
                return false;
            }
        }

        static void ActivateDouyinMiniGameTarget()
        {
            BuildTargetGroup group = BuildTargetGroup.WebGL;
            BuildTarget target = BuildTarget.WebGL;
            bool useMiniGame = false;
            try
            {
                group = (BuildTargetGroup)Enum.Parse(typeof(BuildTargetGroup), "MiniGame");
                target = (BuildTarget)Enum.Parse(typeof(BuildTarget), "WeixinMiniGame");
                useMiniGame = true;
            }
            catch
            {
                // Fallback for non-Tuanjie Unity Editor with WebGLSupport
            }

            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                    Debug.LogWarning($"[抖音] SwitchActiveBuildTarget({group}, {target}) 返回 false");
            }

            // 清除其它渠道宏，严格注入 DOUYIN_MINIGAME
            void PatchDefines(BuildTargetGroup g)
            {
                try
                {
                    string raw = PlayerSettings.GetScriptingDefineSymbolsForGroup(g) ?? "";
                    var defs = raw
                        .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .Where(s => !string.Equals(s, "WECHAT_WASM_SDK", StringComparison.OrdinalIgnoreCase)
                                 && !string.Equals(s, "KUAISHOU_MINIGAME", StringComparison.OrdinalIgnoreCase)
                                 && !string.Equals(s, "TAPTAP_MINIGAME", StringComparison.OrdinalIgnoreCase)
                                 && !string.Equals(s, "HUAWEI_QUICKGAME", StringComparison.OrdinalIgnoreCase))
                        .Distinct(StringComparer.Ordinal)
                        .ToList();
                    if (!defs.Contains("DOUYIN_MINIGAME")) defs.Add("DOUYIN_MINIGAME");
                    PlayerSettings.SetScriptingDefineSymbolsForGroup(g, string.Join(";", defs));
                }
                catch { /* ignore unsupported group */ }
            }

            PatchDefines(group);
            if (useMiniGame) PatchDefines(BuildTargetGroup.WebGL);

            try
            {
                PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
            }
            catch { /* ignore */ }

            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.companyName = "Luckygua";
            PlayerSettings.productName = "CunKou";
            if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
                PlayerSettings.bundleVersion = "1.3.1";
        }

        static void EnsureAlwaysIncludedShaders()
        {
            string[] shaderPaths =
            {
                "Assets/Resources/Shaders/FxAdd.shader",
                "Assets/Resources/Shaders/FxUber.shader",
                "Assets/Resources/Shaders/SpriteBend.shader",
                "Assets/Resources/Shaders/GuideSpotlight.shader",
            };
            var gfx = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gfx == null || gfx.Length == 0) return;

            var so = new SerializedObject(gfx[0]);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            bool changed = false;
            foreach (var sp in shaderPaths)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(sp);
                if (shader == null) continue;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                    changed = true;
                }
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("[抖音] 已将自定义 Shader 固定至 AlwaysIncludedShaders");
            }
        }

        static void PrepareLoadingCover()
        {
            string script = Path.Combine(ProjectRoot, "tools", "wechat_loading_cover.py");
            if (!File.Exists(script)) return;
            string py = File.Exists("/usr/bin/python3") ? "/usr/bin/python3" : "python3";
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = py,
                Arguments = $"\"{script}\" --prepare-only",
                WorkingDirectory = ProjectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (var p = System.Diagnostics.Process.Start(psi))
            {
                if (p == null) return;
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (!string.IsNullOrEmpty(stdout)) Debug.Log("[抖音] " + stdout.Trim());
                if (p.ExitCode != 0) Debug.LogWarning("[抖音] 预合成 Loading 封面异常：" + stderr);
            }
        }

        static bool InvokeTtsdkBuildForTuanjie(string outDir)
        {
            var settingsType = FindType("TTSDK.Tool.StarkBuilderSettings")
                ?? FindTypeBySimpleName("StarkBuilderSettings");
            var buildMgrType = FindType("TTSDK.Tool.API.BuildManager")
                ?? FindTypeBySimpleName("BuildManager", "ttsdk");
            if (settingsType == null || buildMgrType == null)
            {
                Debug.LogError($"[抖音] 未找到 StarkBuilderSettings / TTSDK.Tool.API.BuildManager (settings={settingsType?.FullName}, mgr={buildMgrType?.FullName})");
                return false;
            }
            Debug.Log($"[抖音] 命中字节官方构建引擎: settings={settingsType.FullName}, mgr={buildMgrType.FullName}");

            var loadMethod = settingsType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name == "LoadSettings")
                .OrderBy(m => m.GetParameters().Length)
                .FirstOrDefault();
            object starkSettings = InvokeWithDefaults(loadMethod, null);
            if (starkSettings == null)
            {
                Debug.LogError("[抖音] StarkBuilderSettings.LoadSettings() 返回 null");
                return false;
            }

            // 强制关闭开发调试构建标记，杜绝导出包泄漏 player-connection-ip 与调试弹窗
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;

            SetMember(starkSettings, "appId", DouyinAppId);
            SetMember(starkSettings, "CDN", UnitySharedCdnUrl);
            SetMember(starkSettings, "wasmMemorySize", 256);
            SetMember(starkSettings, "needCompress", true);
            SetMember(starkSettings, "profiling", false);
            SetMember(starkSettings, "EnableProfiling", false);
            SetMember(starkSettings, "iOSPerformancePlus", false);
            SetMember(starkSettings, "clearStreamingAssets", false);
            SetMember(starkSettings, "isOldBuildFormat", false);
            SetMember(starkSettings, "enableEmscriptenGlx", false);
            SetMember(starkSettings, "dataFileSubPrefix", "");
            SetMember(starkSettings, "urlCacheList", new[] { UnitySharedCdnHost });
            SetMember(starkSettings, "dontCacheFileNames", new[] { "json" });
            SetEnumMember(starkSettings, "orientation", 0); // Portrait
            SetEnumMember(starkSettings, "dataLoadType", 0); // DataLoadType.CDN (首包走共享 CloudBase CDN)
            SetEnumMember(starkSettings, "framework", 0);

            var saveMethod = settingsType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == "Save")
                .OrderBy(m => m.GetParameters().Length)
                .FirstOrDefault();
            InvokeWithDefaults(saveMethod, starkSettings);
            Debug.Log($"[抖音] 已配置 StarkBuilderSettings: appId={DouyinAppId}, CDN={UnitySharedCdnUrl}, dataLoadType=CDN, needCompress=true");

            Directory.CreateDirectory(outDir);
            var playerSettings = AssetDatabase.LoadAssetAtPath<PlayerSettings>("ProjectSettings/ProjectSettings.asset");

            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var buildMethod = buildMgrType.GetMethods(flags)
                .Where(m => m.Name == "BuildForTuanjie")
                .OrderBy(m => m.GetParameters().Length)
                .FirstOrDefault();
            if (buildMethod != null)
            {
                var pCount = buildMethod.GetParameters().Length;
                object res = pCount >= 2
                    ? InvokeWithDefaults(buildMethod, null, outDir, playerSettings)
                    : InvokeWithDefaults(buildMethod, null, outDir);
                string resStr = res?.ToString() ?? "";
                Debug.Log($"[抖音] BuildForTuanjie 返回: {(string.IsNullOrEmpty(resStr) ? "<empty>" : resStr)}");
                return !string.IsNullOrEmpty(resStr) && Directory.Exists(outDir);
            }

            Debug.LogError("[抖音] TTSDK.Tool.API.BuildManager 上未找到 BuildForTuanjie 方法");
            return false;
        }

        static string ResolveMiniGameDir(string outDir)
        {
            string ttSub = Path.Combine(outDir, "tt-minigame");
            if (File.Exists(Path.Combine(ttSub, "game.js"))) return ttSub;
            string miniSub = Path.Combine(outDir, "minigame");
            if (File.Exists(Path.Combine(miniSub, "game.js"))) return miniSub;
            return outDir;
        }

        static void CopyShareThumbnail(string outDir)
        {
            string[] sources =
            {
                Path.Combine(Application.dataPath, "StreamingAssets/share/share_dy_612x489.jpg"),
                Path.Combine(ProjectRoot, "store/share_dy_612x489.jpg"),
                Path.Combine(Application.dataPath, "StreamingAssets/share/share_brag.jpg"),
            };
            string src = sources.FirstOrDefault(File.Exists);
            if (string.IsNullOrEmpty(src)) return;
            string targetRoot = ResolveMiniGameDir(outDir);
            string dstDir = Path.Combine(targetRoot, "images", "share");
            Directory.CreateDirectory(dstDir);
            File.Copy(src, Path.Combine(dstDir, "share_dy_612x489.jpg"), true);
            Debug.Log($"[抖音] 已同步 612x489 分享封面至 {Path.GetFileName(targetRoot)}/images/share/share_dy_612x489.jpg");
        }

        static void ApplyPostExportPatch()
        {
            string[] candidates =
            {
                Path.Combine(ProjectRoot, "tools", "patch_dy_export.py"),
                Path.Combine(ProjectRoot, "scripts", "patch-unity-dy-export.py"),
            };
            string script = candidates.FirstOrDefault(File.Exists);
            if (string.IsNullOrEmpty(script))
            {
                Debug.LogWarning("[抖音] 未找到 tools/patch_dy_export.py，跳过导出后补丁");
                return;
            }
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = File.Exists("/usr/bin/python3") ? "/usr/bin/python3" : "python3",
                Arguments = $"\"{script}\" \"{ProjectRoot}\"",
                WorkingDirectory = ProjectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (var p = System.Diagnostics.Process.Start(psi))
            {
                if (p == null) return;
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (!string.IsNullOrEmpty(stdout)) Debug.Log("[抖音] " + stdout.Trim());
                if (p.ExitCode != 0) throw new Exception($"[抖音] 导出后补丁失败 (exit {p.ExitCode}): {stderr}");
            }
        }

        static bool VerifyOutput(string outDir)
        {
            string targetRoot = ResolveMiniGameDir(outDir);
            string projCfg = Path.Combine(targetRoot, "project.config.json");
            string gameJson = Path.Combine(targetRoot, "game.json");
            string gameJs = Path.Combine(targetRoot, "game.js");
            bool okProj = File.Exists(projCfg) && File.ReadAllText(projCfg).Contains(DouyinAppId);
            string gjText = File.Exists(gameJson) ? File.ReadAllText(gameJson) : "";
            bool okGame = gjText.Contains("usePrivacyCheck") && gjText.Contains("data-package")
                && File.Exists(Path.Combine(targetRoot, "data-package", "game.js"));
            bool okJs = File.Exists(gameJs) && File.ReadAllText(gameJs).Contains(UnitySharedCdnUrl);
            Debug.Log($"[抖音] 产物自检({Path.GetFileName(targetRoot)}): project.config.json(appId)={okProj}, game.json(privacy+dataPkg)={okGame}, game.js(sharedCdn)={okJs}");
            return okProj && okGame && okJs;
        }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        static Type FindTypeBySimpleName(string simpleName, string asmHint = null)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!string.IsNullOrEmpty(asmHint) && asm.GetName().Name.IndexOf(asmHint, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                Type[] types;
                try { types = asm.GetTypes(); } catch { continue; }
                foreach (var t in types)
                {
                    if (string.Equals(t.Name, simpleName, StringComparison.Ordinal)) return t;
                }
            }
            return null;
        }

        static object InvokeWithDefaults(MethodInfo method, object target, params object[] provided)
        {
            if (method == null) return null;
            var ps = method.GetParameters();
            var args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                if (provided != null && i < provided.Length)
                    args[i] = provided[i];
                else if (ps[i].HasDefaultValue)
                    args[i] = ps[i].DefaultValue;
                else
                    args[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
            }
            return method.Invoke(target, args);
        }

        static void SetMember(object target, string name, object value)
        {
            var t = target.GetType();
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && (value == null || f.FieldType.IsAssignableFrom(value.GetType())))
            {
                f.SetValue(target, value);
                return;
            }
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.CanWrite && (value == null || p.PropertyType.IsAssignableFrom(value.GetType())))
            {
                p.SetValue(target, value);
            }
        }

        static void SetEnumMember(object target, string name, int enumIntVal)
        {
            var t = target.GetType();
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && f.FieldType.IsEnum)
            {
                f.SetValue(target, Enum.ToObject(f.FieldType, enumIntVal));
                return;
            }
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.CanWrite && p.PropertyType.IsEnum)
            {
                p.SetValue(target, Enum.ToObject(p.PropertyType, enumIntVal));
            }
        }
    }
}
