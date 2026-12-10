#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX
#endif
using System;
using System.Collections;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 经分「通用游戏管理」纯旁路客户端标准实现（Game Manage Standard v1）。
    ///
    /// 架构边界（主/旁路物理隔离）：
    ///   - 登录主路径（拿 OpenID / UnionID）严格由可靠云函数（cunkou-api 或独立 publish_sdk/publish-auth）完成；
    ///   - 本类仅作旁路异步同步：
    ///     1. POST {ManageConfigUrl}     — 透传 OpenID / UnionID 拉取 GM 配置 + 同步 8 位客服短码
    ///     2. POST {ManageClaimCodeUrl}  — 版本号连点 5 次生成 5 分钟一次性 6 位真机诊断/认领码（后台确认才授权）
    ///
    /// 安全与体验准则：
    /// 1. 网络失败/经分重启默认关闭远程 GM（fail-closed），绝不阻塞或影响游戏登录与云存档。
    /// 2. 登录完成立即校验一次；切回前台按 ttl_sec（未授权时 30 秒）自动静默复查，后台刚认领后切回小游戏或点刷新即生效。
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

        [Serializable]
        sealed class ConfigRequest
        {
            public string game_key;
            public string user_id;
            public string open_id;
            public string union_id;
            public string platform;
            public string app_version;
            public string device_brand;
            public string device_model;
            public string device_system;
        }

        [Serializable]
        sealed class ClaimCodeRequest
        {
            public string game_key;
            public string platform;
            public string user_id;
            public string open_id;
            public string union_id;
            public string player_code;
            public string app_version;
            public string device_brand;
            public string device_model;
            public string device_system;
        }

        [Serializable]
        sealed class IdentityPayload
        {
            public string user_id;
            public string open_id;
            public string union_id;
            public string player_code;
            public bool union_ready;
        }

        [Serializable]
        sealed class GmPayload
        {
            public bool enabled;
            public string scope;
            public string matched_by;
            public string role;
            public string[] permissions;
            public string label;
            public long expires_at;
        }

        [Serializable]
        sealed class ConfigResponse
        {
            public bool ok;
            public int schema_version;
            public string game_key;
            public string platform;
            public long server_time;
            public int ttl_sec;
            public IdentityPayload identity;
            public GmPayload gm;
            public string error;
        }

        [Serializable]
        sealed class ClaimCodeResponse
        {
            public bool ok;
            public string claim_code;
            public long expires_at;
            public int expires_in_sec;
            public IdentityPayload identity;
            public string error;
        }

        [Serializable]
        sealed class CachedIdentity
        {
            public string userId = "";
            public string openId = "";
            public string unionId = "";
            public string playerCode = "";
        }

        const float UnauthRecheckSec = 30f;

        static GameManage _it;
        static bool _hooked;
        static CachedIdentity _cached;
        static bool _cacheLoaded;

        bool _fetching;
        bool _queuedForce;
        string _lastUserId = "";
        float _lastFetchAt = -999f;
        float _ttlSec = 300f;
        Action<bool> _pendingDone;

        /// <summary>OpenID / UnionID / 玩家短码就绪或更新时通知设置页刷新。</summary>
        public static event Action IdentityChanged;

        /// <summary>当前生效的纯 OpenID（优先云登录，其次统一身份缓存）。</summary>
        public static string OpenId
        {
            get
            {
                string fromBackend = StripPlatformPrefix(Backend.UserId);
                if (!string.IsNullOrEmpty(fromBackend)) return fromBackend;
                EnsureCache();
                return _cached.openId ?? "";
            }
        }

        /// <summary>当前生效的完整 user_id（如 wx:openid）。</summary>
        public static string UserId
        {
            get
            {
                if (!string.IsNullOrEmpty(Backend.UserId)) return Backend.UserId;
                EnsureCache();
                return _cached.userId ?? "";
            }
        }

        /// <summary>跨游戏统一 UnionID（优先云登录透传，其次经分服务端回填缓存）。</summary>
        public static string UnionId
        {
            get
            {
                if (!string.IsNullOrEmpty(Backend.UnionId)) return Backend.UnionId;
                EnsureCache();
                string openId = StripPlatformPrefix(Backend.UserId);
                if (!string.IsNullOrEmpty(openId) && !string.IsNullOrEmpty(_cached.openId) && _cached.openId != openId)
                    return "";
                return _cached.unionId ?? "";
            }
        }

        /// <summary>经分分配的稳定 8 位客服短码（如 K7M3-9P2A）。</summary>
        public static string PlayerCode
        {
            get
            {
                EnsureCache();
                string openId = StripPlatformPrefix(Backend.UserId);
                if (!string.IsNullOrEmpty(openId) && !string.IsNullOrEmpty(_cached.openId) && _cached.openId != openId)
                    return "";
                return _cached.playerCode ?? "";
            }
        }

        public static bool UnionReady => !string.IsNullOrEmpty(UnionId);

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

        /// <summary>挂接账号与前后台事件，幂等可多次调用。</summary>
        public static void Init()
        {
            EnsureCache();
            _ = It;
            if (_hooked) return;
            _hooked = true;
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
            It.TriggerFetch(force, done);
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
            It.StartCoroutine(It.ClaimCodeRoutine(done));
        }

        static void OnAccountReady() => Refresh(true, null);

        static void OnAccountCleared()
        {
            if (_it != null)
            {
                _it._lastUserId = "";
                _it._lastFetchAt = -999f;
            }
            Gm.ClearRemote();
        }

        static void OnForeground()
        {
            if (_it == null || string.IsNullOrEmpty(UserId)) return;
            float elapsed = Time.realtimeSinceStartup - _it._lastFetchAt;
            float threshold = Gm.RemoteEnabled ? _it._ttlSec : UnauthRecheckSec;
            if (elapsed >= threshold)
                Refresh(false, null);
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) OnForeground();
        }

        void TriggerFetch(bool force, Action<bool> done)
        {
            string userId = UserId;
            if (string.IsNullOrEmpty(userId))
            {
                done?.Invoke(false);
                return;
            }
            if (!force && userId == _lastUserId)
            {
                float elapsed = Time.realtimeSinceStartup - _lastFetchAt;
                float threshold = Gm.RemoteEnabled ? _ttlSec : UnauthRecheckSec;
                if (elapsed < threshold)
                {
                    done?.Invoke(Gm.LastSyncOk);
                    return;
                }
            }
            if (_fetching)
            {
                if (force) _queuedForce = true;
                if (done != null) _pendingDone += done;
                return;
            }
            StartCoroutine(FetchRoutine(userId, done));
        }

        IEnumerator FetchRoutine(string userId, Action<bool> done)
        {
            _fetching = true;
            string openId = StripPlatformPrefix(userId);
            string unionId = UnionId;
            CollectDeviceInfo(out string brand, out string model, out string system);

            var reqObj = new ConfigRequest
            {
                game_key = CloudConfig.GameKey,
                user_id = userId,
                open_id = openId,
                union_id = unionId,
                platform = DetectPlatform(),
                app_version = Gp.PublishSdk.AppVersionInfo.RawVersion,
                device_brand = brand,
                device_model = model,
                device_system = system,
            };

            long status = 0;
            string text = null;
            string netErr = null;
            yield return Backend.PostJson(
                CloudConfig.ManageConfigPath,
                JsonUtility.ToJson(reqObj),
                null,
                CloudConfig.ManageTimeoutSec,
                (s, t, e) => { status = s; text = t; netErr = e; });

            bool ok = ApplyConfigResponse(userId, status, text, "[GameManage]");
            if (!ok)
            {
                if (_lastUserId != userId) Gm.ClearRemote();
                Debug.LogWarning($"[GameManage] config sync failed status={status} err={netErr}");
            }

            _fetching = false;
            done?.Invoke(ok);
            var queuedCb = _pendingDone;
            _pendingDone = null;
            queuedCb?.Invoke(ok);

            if (_queuedForce)
            {
                _queuedForce = false;
                TriggerFetch(true, null);
            }
        }

        IEnumerator ClaimCodeRoutine(Action<ClaimCodeResult> done)
        {
            // 登录主路径始终走可靠云函数 cunkou-api，绝不让旁路 game-analysis 承担登录换取。
            if (string.IsNullOrEmpty(Backend.UserId))
            {
                yield return Backend.EnsureToken(_ => { });
            }
            else if (Backend.IsWechatRuntime && string.IsNullOrEmpty(UnionId))
            {
                // 若真机仍命中旧版 7 天缓存 token（unionId 为空），在主动 5 连点触发诊断时通过 cunkou-api 刷新一次拿最新 UnionID。
                yield return Backend.ForceRelogin(_ => { });
            }

            string userId = UserId;
            string openId = OpenId;
            string unionId = UnionId;

            if (string.IsNullOrEmpty(openId) && string.IsNullOrEmpty(userId))
            {
                done?.Invoke(new ClaimCodeResult { Ok = false, Error = "账号登录尚未完成，请稍后重试" });
                yield break;
            }

            CollectDeviceInfo(out string brand, out string model, out string system);
            var reqObj = new ClaimCodeRequest
            {
                game_key = CloudConfig.GameKey,
                platform = DetectPlatform(),
                user_id = userId,
                open_id = openId,
                union_id = unionId,
                player_code = PlayerCode,
                app_version = Gp.PublishSdk.AppVersionInfo.RawVersion,
                device_brand = brand,
                device_model = model,
                device_system = system,
            };

            long status = 0;
            string text = null;
            string netErr = null;
            yield return Backend.PostJson(
                CloudConfig.ManageClaimCodePath,
                JsonUtility.ToJson(reqObj),
                null,
                CloudConfig.RequestTimeoutSec,
                (s, t, e) => { status = s; text = t; netErr = e; });

            ClaimCodeResponse reply = null;
            if (!string.IsNullOrEmpty(text))
            {
                try { reply = JsonUtility.FromJson<ClaimCodeResponse>(text); }
                catch (Exception) { reply = null; }
            }

            if (status == 200 && reply != null && reply.ok && !string.IsNullOrEmpty(reply.claim_code))
            {
                if (reply.identity != null)
                    MergeIdentity(reply.identity);

                done?.Invoke(new ClaimCodeResult
                {
                    Ok = true,
                    ClaimCode = reply.claim_code,
                    ExpiresInSec = reply.expires_in_sec > 0 ? reply.expires_in_sec : 300,
                    OpenId = !string.IsNullOrEmpty(reply.identity?.open_id) ? reply.identity.open_id : OpenId,
                    UnionId = !string.IsNullOrEmpty(reply.identity?.union_id) ? reply.identity.union_id : UnionId,
                    PlayerCode = !string.IsNullOrEmpty(reply.identity?.player_code) ? reply.identity.player_code : PlayerCode,
                });
                yield break;
            }

            string errMsg = reply != null && !string.IsNullOrEmpty(reply.error)
                ? reply.error
                : (status == 0 && !string.IsNullOrEmpty(netErr) ? "网络连接失败" : "请求失败 (" + status + ")");
            done?.Invoke(new ClaimCodeResult { Ok = false, Error = errMsg });
        }

        bool ApplyConfigResponse(string fallbackUserId, long status, string text, string logTag)
        {
            if (status != 200 || string.IsNullOrEmpty(text)) return false;
            ConfigResponse reply = null;
            try { reply = JsonUtility.FromJson<ConfigResponse>(text); }
            catch (Exception) { reply = null; }

            if (reply == null || !reply.ok || reply.gm == null) return false;

            if (reply.identity != null)
                MergeIdentity(reply.identity);

            string effectiveUserId = !string.IsNullOrEmpty(reply.identity?.user_id)
                ? reply.identity.user_id
                : fallbackUserId;
            _lastUserId = effectiveUserId;
            _lastFetchAt = Time.realtimeSinceStartup;
            if (reply.ttl_sec >= 30 && reply.ttl_sec <= 3600)
                _ttlSec = reply.ttl_sec;

            Gm.ApplyRemote(
                reply.gm.enabled,
                reply.gm.scope,
                reply.gm.role,
                reply.gm.label,
                reply.gm.permissions,
                reply.gm.matched_by);

            string unionLog = string.IsNullOrEmpty(UnionId) ? "(none)" : UnionId;
            Debug.Log($"{logTag} synced openId={OpenId} unionId={unionLog} playerCode={PlayerCode} gm={reply.gm.enabled} scope={reply.gm.scope} by={reply.gm.matched_by}");
            return true;
        }

        static void MergeIdentity(IdentityPayload incoming)
        {
            if (incoming == null) return;
            EnsureCache();
            bool changed = false;

            if (!string.IsNullOrEmpty(incoming.open_id) && _cached.openId != incoming.open_id)
            {
                _cached.openId = incoming.open_id;
                changed = true;
            }
            if (!string.IsNullOrEmpty(incoming.user_id) && _cached.userId != incoming.user_id)
            {
                _cached.userId = incoming.user_id;
                changed = true;
            }
            if (!string.IsNullOrEmpty(incoming.union_id) && _cached.unionId != incoming.union_id)
            {
                _cached.unionId = incoming.union_id;
                changed = true;
            }
            if (!string.IsNullOrEmpty(incoming.player_code) && _cached.playerCode != incoming.player_code)
            {
                _cached.playerCode = incoming.player_code;
                changed = true;
            }

            if (changed)
            {
                try
                {
                    PlayerPrefs.SetString(CloudConfig.ManageIdentityKey, JsonUtility.ToJson(_cached));
                    PlayerPrefs.Save();
                }
                catch (Exception) { }
                IdentityChanged?.Invoke();
            }
        }

        static void EnsureCache()
        {
            if (_cacheLoaded) return;
            _cacheLoaded = true;
            _cached = new CachedIdentity();
            try
            {
                string raw = PlayerPrefs.GetString(CloudConfig.ManageIdentityKey, "");
                if (!string.IsNullOrEmpty(raw))
                {
                    var loaded = JsonUtility.FromJson<CachedIdentity>(raw);
                    if (loaded != null) _cached = loaded;
                }
            }
            catch (Exception) { }
        }

        static void CollectDeviceInfo(out string brand, out string model, out string system)
        {
            brand = "";
            model = "";
            system = "";
            if (DouyinBridge.IsDouyin && DouyinBridge.TryGetDeviceInfo(out string dBrand, out string dModel, out string dSys, out _))
            {
                brand = (dBrand ?? "").Trim();
                model = (dModel ?? "").Trim();
                system = (dSys ?? "").Trim();
            }
#if LIANGSHAN_WX
            else
            {
                try
                {
                    var info = WeChatWASM.WX.GetDeviceInfo();
                    if (info != null)
                    {
                        brand = (info.brand ?? "").Trim();
                        model = (info.model ?? "").Trim();
                        system = (info.system ?? "").Trim();
                    }
                }
                catch (Exception) { }
            }
#endif

            if (string.IsNullOrEmpty(model)) model = UnityEngine.SystemInfo.deviceModel ?? "";
            if (string.IsNullOrEmpty(system)) system = UnityEngine.SystemInfo.operatingSystem ?? "";
            if (brand.Length > 60) brand = brand.Substring(0, 60);
            if (model.Length > 120) model = model.Substring(0, 120);
            if (system.Length > 60) system = system.Substring(0, 60);
        }

        static string StripPlatformPrefix(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return "";
            int cut = userId.IndexOf(':');
            return cut >= 0 && cut < userId.Length - 1 ? userId.Substring(cut + 1) : userId;
        }

        static string DetectPlatform()
        {
            if (DouyinBridge.IsDouyin) return "douyin";
#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !DOUYIN_MINIGAME
            return "wechat";
#elif MINIGAME_SUBPLATFORM_DOUYIN || DOUYIN_MINIGAME
            return "douyin";
#else
            return "h5";
#endif
        }
    }
}
