using System;
using System.Collections;
using Gp.PublishSdk;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 经分「通用游戏管理」薄门面（委托工作室唯一统一包 com.gp.publish-sdk 的 PublishSdk.Manage / GameManageClient）：
    /// - 保留既有静态签名与事件，业务层（MetaUi / HomeGm / CloudSync / WxProfile）零改动平滑升级；
    /// - 登录主路径始终由 cunkou-api 承担，本类仅作旁路 GM 白名单与 6 位真机认领码同步（fail-closed）。
    /// </summary>
    public sealed class GameManage : MonoBehaviour
    {
        public sealed class ClaimCodeResult
        {
            public bool Ok;
            public string ClaimCode = "";
            public int ExpiresInSec;
            public string OpenId = "";
            public string UnionId = "";
            public string PlayerCode = "";
            public string Error = "";
        }

        static GameManage _it;
        static bool _hooked;

        /// <summary>OpenID / UnionID / 玩家短码就绪或更新时通知设置页刷新。</summary>
        public static event Action IdentityChanged;

        /// <summary>当前生效的纯 OpenID（优先云登录，其次统一包身份缓存）。</summary>
        public static string OpenId
        {
            get
            {
                PublishBridge.Init();
                return PublishSdk.Manage.OpenId;
            }
        }

        /// <summary>当前生效的完整 user_id（如 wx:openid / dy:openid）。</summary>
        public static string UserId
        {
            get
            {
                PublishBridge.Init();
                return PublishSdk.Manage.UserId;
            }
        }

        /// <summary>跨游戏统一 UnionID（优先云登录透传，其次经分服务端回填缓存）。</summary>
        public static string UnionId
        {
            get
            {
                PublishBridge.Init();
                return PublishSdk.Manage.UnionId;
            }
        }

        /// <summary>经分分配的稳定 8 位客服短码（如 K7M3-9P2A）。</summary>
        public static string PlayerCode
        {
            get
            {
                PublishBridge.Init();
                return PublishSdk.Manage.PlayerCode;
            }
        }

        public static bool UnionReady
        {
            get
            {
                PublishBridge.Init();
                return PublishSdk.Manage.UnionReady;
            }
        }

        static GameManage It
        {
            get
            {
                if (_it != null) return _it;
                var go = new GameObject("GameManage");
                DontDestroyOnLoad(go);
                _it = go.AddComponent<GameManage>();
                return _it;
            }
        }

        /// <summary>初始化统一包并挂接账号与前后台事件，幂等可多次调用。</summary>
        public static void Init()
        {
            PublishBridge.Init();
            _ = It;
            if (_hooked) return;
            _hooked = true;
            PublishSdk.Manage.IdentityChanged += OnSdkIdentityChanged;
            PublishSdk.Manage.GmChanged += Gm.NotifyChanged;
            Backend.AccountReady += OnAccountReady;
            Backend.AccountCleared += OnAccountCleared;
            Backend.HookShow(OnForeground);
            if (!string.IsNullOrEmpty(UserId))
                Refresh(false, null);
        }

        /// <summary>向经分拉取当前账号的通用管理配置（含 UnionID / OpenID 判定与短码同步）。</summary>
        public static void Refresh(bool force = false, Action<bool> done = null)
        {
            if (Profile.Volatile)
            {
                done?.Invoke(false);
                return;
            }
            Init();
            It.StartCoroutine(RefreshRoutine(force, done));
        }

        /// <summary>
        /// 生成 5 分钟一次性 6 位真机诊断/认领码（版本号连点 5 次触发）。
        /// 仅在经分后台人工确认后才授出 GM 权限，客户端零越权风险。
        /// </summary>
        public static void RequestClaimCode(Action<ClaimCodeResult> done)
        {
            if (Profile.Volatile)
            {
                done?.Invoke(new ClaimCodeResult { Ok = false, Error = "预览模式不可用" });
                return;
            }
            Init();
            It.StartCoroutine(ClaimCodeRoutine(done));
        }

        static IEnumerator RefreshRoutine(bool force, Action<bool> done)
        {
            var task = PublishSdk.Manage.RefreshAsync(force);
            while (!task.IsCompleted) yield return null;
            bool ok = !task.IsFaulted && !task.IsCanceled && task.Result;
            done?.Invoke(ok);
        }

        static IEnumerator ClaimCodeRoutine(Action<ClaimCodeResult> done)
        {
            var task = PublishSdk.Manage.RequestClaimCodeAsync();
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted || task.IsCanceled || task.Result == null)
            {
                done?.Invoke(new ClaimCodeResult { Ok = false, Error = "网络连接失败" });
                yield break;
            }
            var r = task.Result;
            done?.Invoke(new ClaimCodeResult
            {
                Ok = r.Ok,
                ClaimCode = r.ClaimCode ?? "",
                ExpiresInSec = r.ExpiresInSec,
                OpenId = r.OpenId ?? "",
                UnionId = r.UnionId ?? "",
                PlayerCode = r.PlayerCode ?? "",
                Error = r.Error ?? "",
            });
        }

        static void OnSdkIdentityChanged() => IdentityChanged?.Invoke();

        static void OnAccountReady() => Refresh(true, null);

        static void OnAccountCleared() => PublishSdk.Manage.OnAccountResolved("");

        static void OnForeground()
        {
            if (_it == null || Profile.Volatile) return;
            PublishSdk.Manage.OnForeground();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) OnForeground();
        }
    }
}
