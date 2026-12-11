using System;
using System.IO;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    public class DouyinCompatTests
    {
        const string ExpectedDouyinAppId = "tt5b402dfdc53db6ff07";

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        [Test]
        public void AllWeChatSdkFilesGuardDouyinMacro()
        {
            string gameDir = Path.Combine(ProjectRoot, "Assets", "Scripts", "Game");
            var files = Directory.GetFiles(gameDir, "*.cs", SearchOption.AllDirectories);
            Assert.Greater(files.Length, 20, "Expected game script directory to exist");

            foreach (var f in files)
            {
                string src = File.ReadAllText(f);
                if (!src.Contains("WeChatWASM")) continue;
                Assert.IsTrue(
                    src.Contains("!DOUYIN_MINIGAME"),
                    $"{Path.GetFileName(f)} references WeChatWASM without !DOUYIN_MINIGAME isolation guard");
            }
        }

        [Test]
        public void MiniGameHostJslibMeets2026DouyinSpec()
        {
            string jslib = Path.Combine(ProjectRoot, "Assets", "Plugins", "MiniGameHost.jslib");
            Assert.IsTrue(File.Exists(jslib), "MiniGameHost.jslib missing");
            string src = File.ReadAllText(jslib);

            Assert.IsTrue(src.Contains("autoAddDeps(MiniGameHostLib, '$MiniGameHost')"), "autoAddDeps missing");
            Assert.IsTrue(src.Contains("mergeInto(LibraryManager.library, MiniGameHostLib)"), "mergeInto missing");

            int directTt = src.IndexOf("typeof tt !== 'undefined' && tt", StringComparison.Ordinal);
            int globalTt = src.IndexOf("GameGlobal.__tt", StringComparison.Ordinal);
            Assert.Greater(directTt, 0, "tt() must check direct global typeof tt");
            Assert.Less(directTt, globalTt, "tt() must check direct global tt BEFORE GameGlobal.__tt");

            Assert.IsTrue(src.Contains("launch_from") && src.Contains("sidebar_card"), "isSidebarOpts must enforce launch_from + sidebar_card");
            Assert.IsTrue(src.Contains("21500") && src.Contains("pendingShortcutOnTouch"), "AddShortcut must include 21500 gesture fallback");
            Assert.IsFalse(src.Contains("multiton"), "Douyin createRewardedVideoAd must NOT pass multiton");

            foreach (var fn in new[]
            {
                "MiniGame_InstallShare",
                "MiniGame_ShareAppMessage",
                "MiniGame_SetClipboard",
                "MiniGame_GetClipboard",
                "MiniGame_ShowKeyboard",
                "MiniGame_HideKeyboard",
                "MiniGame_StartRecord",
                "MiniGame_StopRecord",
                "MiniGame_ShareVideo",
            })
            {
                Assert.IsTrue(src.Contains(fn + ":"), $"Missing native Douyin jslib export: {fn}");
            }
        }

        [Test]
        public void OfficialTtsdkExporterSharedCdnAndShareAssetsExist()
        {
            string dyEditor = Path.Combine(ProjectRoot, "Assets", "Editor", "DyMiniGame.cs");
            Assert.IsTrue(File.Exists(dyEditor), "Assets/Editor/DyMiniGame.cs missing");
            string dySrc = File.ReadAllText(dyEditor);
            Assert.IsTrue(dySrc.Contains("BuildForTuanjie"), "DyMiniGame.cs must invoke TTSDK BuildForTuanjie");
            Assert.IsTrue(dySrc.Contains("DOUYIN_MINIGAME"), "DyMiniGame.cs must inject DOUYIN_MINIGAME");
            Assert.IsTrue(dySrc.Contains("GuideSpotlight.shader"), "DyMiniGame.cs must lock GuideSpotlight.shader");
            Assert.IsTrue(dySrc.Contains("ArtPacks.Build"), "DyMiniGame.cs must build ArtPacks");

            string patchPy = Path.Combine(ProjectRoot, "tools", "patch_dy_export.py");
            Assert.IsTrue(File.Exists(patchPy), "tools/patch_dy_export.py missing");
            string patchSrc = File.ReadAllText(patchPy);
            Assert.IsTrue(patchSrc.Contains(ExpectedDouyinAppId), "patch_dy_export.py must use DouyinAppId");
            Assert.IsTrue(patchSrc.Contains("usePrivacyCheck"), "patch_dy_export.py must enforce usePrivacyCheck");
            Assert.IsTrue(patchSrc.Contains("data-package"), "patch_dy_export.py must keep 0KB data-package CDN fallback");
            Assert.IsTrue(patchSrc.Contains("__cunkouPerfModalGuard"), "patch_dy_export.py must include perf modal guard");

            string cdnJs = Path.Combine(ProjectRoot, "tools", "upload_cdn.mjs");
            Assert.IsTrue(File.Exists(cdnJs), "tools/upload_cdn.mjs missing");
            string cdnSrc = File.ReadAllText(cdnJs);
            Assert.IsTrue(cdnSrc.Contains("wechat-minigame") && cdnSrc.Contains("douyin-minigame"),
                "upload_cdn.mjs must scan both WeChat and Douyin webgl directories (One Game = One CDN)");

            string shareStore = Path.Combine(ProjectRoot, "store", "share_dy_612x489.jpg");
            string shareSa = Path.Combine(ProjectRoot, "Assets", "StreamingAssets", "share", "share_dy_612x489.jpg");
            Assert.IsTrue(File.Exists(shareStore), "store/share_dy_612x489.jpg missing");
            Assert.IsTrue(File.Exists(shareSa), "Assets/StreamingAssets/share/share_dy_612x489.jpg missing");
            Assert.Greater(new FileInfo(shareSa).Length, 5000, "share_dy_612x489.jpg looks empty");
        }

        [Test]
        public void CloudConfigAndDouyinBridgeDefineExpectedIdsAndHostRouting()
        {
            string cfgSrc = File.ReadAllText(Path.Combine(ProjectRoot, "Assets", "Scripts", "Game", "CloudConfig.cs"));
            Assert.IsTrue(cfgSrc.Contains(ExpectedDouyinAppId), "CloudConfig missing DouyinAppId");
            Assert.IsTrue(cfgSrc.Contains("DouyinSceneAdUnits"), "CloudConfig missing 26-scene DouyinSceneAdUnits");

            string bridgeSrc = File.ReadAllText(Path.Combine(ProjectRoot, "Assets", "Scripts", "Game", "DouyinBridge.cs"));
            Assert.IsTrue(bridgeSrc.Contains("HostDisplayName"), "DouyinBridge missing HostDisplayName");
            Assert.IsTrue(bridgeSrc.Contains("#if DOUYIN_MINIGAME && !UNITY_EDITOR"), "DouyinBridge.IsDouyin must compile true under DOUYIN_MINIGAME");
            Assert.IsTrue(bridgeSrc.Contains("MiniGame_ShareAppMessage"), "DouyinBridge missing native share P/Invoke");
            Assert.IsTrue(bridgeSrc.Contains("MiniGame_ShowKeyboard"), "DouyinBridge missing native keyboard P/Invoke");
            Assert.IsTrue(bridgeSrc.Contains("MiniGame_SetClipboard"), "DouyinBridge missing native clipboard P/Invoke");

            string bridgePubSrc = File.ReadAllText(Path.Combine(ProjectRoot, "Assets", "Scripts", "Game", "PublishBridge.cs"));
            Assert.IsTrue(bridgePubSrc.Contains("if (DouyinBridge.IsDouyin) return \"douyin\";"),
                "PublishBridge.DetectPlatformName must report douyin on Douyin runtime");
        }

        [Test]
        public void DouyinSidebarAndShortcutRewardsFollowOncePerDayAndOncePerAccount()
        {
            var s = Meta.NewSave(1000);
            Assert.IsTrue(Meta.CanDySidebar(s, 100));
            var sb = Meta.ClaimDySidebar(s, 100);
            Assert.IsNotNull(sb);
            Assert.Greater(sb.Length, 0);
            Assert.IsFalse(Meta.CanDySidebar(s, 100));
            Assert.IsTrue(Meta.CanDySidebar(s, 101));

            Assert.IsTrue(Meta.CanDyShortcut(s));
            var sc = Meta.ClaimDyShortcut(s);
            Assert.IsNotNull(sc);
            Assert.Greater(sc.Length, 0);
            Assert.IsFalse(Meta.CanDyShortcut(s));
        }

        [Test]
        public void NoHardcodedWeChatBrandLeakInDouyinFacingFiles()
        {
            string[] checkedFiles =
            {
                "Ads.cs",
                "BattleHud.cs",
                "MetaCoopUi.cs",
                "MetaPromoUi.cs",
                "RankUi.cs",
                "HomeGm.cs",
            };
            string gameDir = Path.Combine(ProjectRoot, "Assets", "Scripts", "Game");
            foreach (var name in checkedFiles)
            {
                string[] lines = File.ReadAllLines(Path.Combine(gameDir, name));
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("//") || trimmed.StartsWith("///")) continue;
                    if (!trimmed.Contains("\"") || !trimmed.Contains("微信")) continue;
                    Assert.IsTrue(
                        trimmed.Contains("IsDouyin") || trimmed.Contains("ForceSimulateDouyin"),
                        $"{name}:{i + 1} has unguarded WeChat text: {trimmed}");
                }
            }
        }
    }
}
