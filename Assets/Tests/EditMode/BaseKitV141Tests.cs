using System;
using System.Collections.Generic;
using System.Reflection;
using Gp.PublishSdk;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.4.1 统一基础能力底座（com.gp.publish-sdk）回归护栏：
    /// 验证 LocalDualSlotStore 主备双槽损坏回退、CloudConfig 合法域名一致性、
    /// PublishSdkConfig 端点契约、WxPrivacyGate 非微信直通及 GameManageClient 权限判定。
    /// </summary>
    public sealed class BaseKitV141Tests
    {
        sealed class MemoryStorage : IPublishStorage
        {
            public readonly Dictionary<string, string> Map = new Dictionary<string, string>();
            public string GetString(string key) => Map.TryGetValue(key, out var v) ? v : null;
            public void SetString(string key, string value) => Map[key] = value ?? "";
            public void Remove(string key) => Map.Remove(key);
        }

        [Test]
        public void LocalDualSlotStore_RotatesBackupAndRecoversCorruptPrimary()
        {
            var store = new MemoryStorage();
            const string key = "save";
            const string bak = "save_bak";

            LocalDualSlotStore.WriteWithBackupRotation(store, key, bak, "{\"Cleared\":12,\"Ingot\":880}");
            Assert.AreEqual("{\"Cleared\":12,\"Ingot\":880}", store.GetString(key));
            Assert.IsNull(store.GetString(bak), "首次写入前主槽为空，不应写入空备份");

            LocalDualSlotStore.WriteWithBackupRotation(store, key, bak, "{\"Cleared\":13,\"Ingot\":950}");
            Assert.AreEqual("{\"Cleared\":13,\"Ingot\":950}", store.GetString(key));
            Assert.AreEqual("{\"Cleared\":12,\"Ingot\":880}", store.GetString(bak));

            store.SetString(key, "{\"Cleared\":13,\"Ingot\":");
            string recovered = LocalDualSlotStore.ReadWithBackupFallback(store, key, bak);
            Assert.AreEqual("{\"Cleared\":12,\"Ingot\":880}", recovered, "主槽损坏时必须无缝回退备份槽");

            LocalDualSlotStore.RemoveBoth(store, key, bak);
            Assert.IsNull(store.GetString(key));
            Assert.IsNull(store.GetString(bak));
        }

        [Test]
        public void CloudConfig_AndProfile_UseUnifiedPublishSdkContracts()
        {
            Type cloudCfg = FindGameType("Liangshan.CloudConfig");
            Assert.IsNotNull(cloudCfg, "未找到 Liangshan.CloudConfig");

            Assert.AreEqual(PublishSdkConfig.DefaultCloudBaseOrigin, GetConst<string>(cloudCfg, "BaseUrl"),
                "主域名必须直接绑定 PublishSdkConfig.DefaultCloudBaseOrigin (*.service.tcloudbase.com)");
            Assert.AreEqual(PublishSdkConfig.FallbackCloudBaseOrigin, GetConst<string>(cloudCfg, "AltUrl"),
                "兜底域名必须直接绑定 PublishSdkConfig.FallbackCloudBaseOrigin");
            Assert.AreEqual(PublishSdkConfig.ManageConfigPath, GetConst<string>(cloudCfg, "ManageConfigPath"));
            Assert.AreEqual(PublishSdkConfig.ManageClaimCodePath, GetConst<string>(cloudCfg, "ManageClaimCodePath"));

            Type profileType = FindGameType("Liangshan.Profile");
            Assert.IsNotNull(profileType, "未找到 Liangshan.Profile");
            Assert.AreEqual("save", GetConst<string>(profileType, "Key"), "必须保留既有主键 'save' 兼容老玩家存档");
            Assert.AreEqual("save_bak", GetConst<string>(profileType, "BackupKey"), "必须具备 'save_bak' 备份槽");

            Type cloudSyncType = FindGameType("Liangshan.CloudSync");
            Assert.IsNotNull(cloudSyncType, "未找到 Liangshan.CloudSync");
            Assert.IsNotNull(cloudSyncType.GetMethod("WipeRemote", BindingFlags.Public | BindingFlags.Static),
                "CloudSync 必须暴露 GM 远端强覆写接口 WipeRemote");
        }

        [Test]
        public void PublishBridge_AndWxPrivacyGate_WorkSafelyOutsideWeChat()
        {
            Type bridgeType = FindGameType("Liangshan.PublishBridge");
            Assert.IsNotNull(bridgeType, "未找到 Liangshan.PublishBridge");
            Assert.IsNotNull(bridgeType.GetMethod("Init", BindingFlags.Public | BindingFlags.Static));
            Assert.IsNotNull(bridgeType.GetMethod("SyncIdentity", BindingFlags.Public | BindingFlags.Static));

            WxPrivacyGate.ResetForTest();
            bool? agreed = null;
            WxPrivacyGate.EnsurePrivacy(null, true, ok => agreed = ok);
            Assert.AreEqual(true, agreed, "非微信运行时 WxPrivacyGate 必须直接放行");
            Assert.IsTrue(WxPrivacyGate.PrivacyAgreed);
        }

        [Test]
        public void GameManageClient_DualTrackGmGate_RespectsDevtoolsAndFailClosed()
        {
            var store = new MemoryStorage();
            bool devtools = false;
            var client = new GameManageClient();
            client.Configure(new GameManageOptions
            {
                GameKey = "cunkou",
                Storage = store,
                IsDevtoolsProvider = () => devtools,
                UserIdProvider = () => "wx:test_open_id_01",
                OpenIdProvider = () => "test_open_id_01",
            });

            Assert.IsFalse(client.GmAllowed, "未授权真机账号必须默认 fail-closed 关闭 GM");
            Assert.IsFalse(client.HasPermission("wipe"));

            devtools = true;
            Assert.IsTrue(client.GmAllowed, "开发环境/开发者工具轨道应放行 GM");
            Assert.IsTrue(client.HasPermission("wipe"));
            Assert.IsFalse(client.RemoteGmEnabled, "开发环境放行不得污染 RemoteGmEnabled 真相");
        }

        static Type FindGameType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        static T GetConst<T>(Type t, string name)
        {
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(f, $"缺少常量字段 {t.Name}.{name}");
            return (T)f.GetRawConstantValue();
        }
    }
}
