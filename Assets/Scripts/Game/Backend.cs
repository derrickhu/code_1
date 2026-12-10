#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX
#endif
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if LIANGSHAN_WX
using WeChatWASM;
#endif

namespace Liangshan
{
    /// <summary>云端存档只有一个 key：save，值是 SaveData 的 JSON 原文。</summary>
    [Serializable]
    public sealed class CloudPayload
    {
        public string save;
    }

    [Serializable]
    public sealed class CloudRemote
    {
        public long updatedAt;
        public CloudPayload payload;
    }

    [Serializable]
    public sealed class CloudData
    {
        public string token;
        public string userId;
        public string unionId;
        public string platform;
        public long expiresAt;
        public bool exists;
        public long updatedAt;
        public CloudPayload payload;
        public CloudRemote remote;
        public bool joined;
        public long joinTime;
        public int dayLikes;
        public int dayComments;
        public int dayPosts;
        public int dataCount;
    }

    [Serializable]
    public sealed class CloudReply
    {
        public bool ok;
        public string code;
        public string error;
        public CloudData data;
    }

    [Serializable]
    public sealed class PushBody
    {
        public int schemaVersion;
        public long updatedAt;
        public long baseRemoteUpdatedAt;
        public string clientFingerprint;
        public CloudPayload payload;
    }

    /// <summary>登录拿 JWT，之后每次请求带 Bearer；401 清 token 重登一次。真机走 wx.login，其它环境用本机匿名 ID。</summary>
    public static class Backend
    {
        [Serializable]
        sealed class LoginBody
        {
            public string platform;
            public string code;
            public string anonymousCode;
            public string anonId;
        }

        [Serializable]
        sealed class StoredToken
        {
            public string token;
            public string userId;
            public string unionId;
            public string platform;
            public long expiresAt;
        }

        static StoredToken _tok;
        static bool _announced;
        static bool _loggingIn;
        static string _loginErr;
        static string _activeBaseUrl = CloudConfig.BaseUrl;

        public static string UserId => _tok != null ? _tok.userId : "";
        /// <summary>微信/抖音开放平台跨游戏统一标识（绑定开放平台并满足条件时由 login 透传）。</summary>
        public static string UnionId => _tok != null && !string.IsNullOrEmpty(_tok.unionId) ? _tok.unionId : "";
        /// <summary>当前构建是否为微信真机环境。</summary>
        public static bool IsWechatRuntime => UseWx;

        /// <summary>
        /// 强制走一次云端 login 刷新 token 与 unionId（例如刚绑定开放平台或刚关注公众号后，避免 7 天本地缓存屏蔽新下发的 unionId）。
        /// 仅覆盖成功的新凭证，不会清空现有账号态或影响本地存档。
        /// </summary>
        public static IEnumerator ForceRelogin(Action<string> done)
        {
            while (_loggingIn) yield return null;
            _loggingIn = true;
            string err = null;
            yield return LoginOnce(e => err = e);
            _loggingIn = false;
            done?.Invoke(err);
        }
        /// <summary>云账号已经确定失败，设置页不要再停在「获取中」。</summary>
        public static bool LoginFailed { get; private set; }
        public static bool LoggingIn => _loggingIn;
        public static string LastError { get; private set; }
        /// <summary>拿到 userId 时通知一次。设置页和主页名字可能比登录更早画出来。</summary>
        public static event Action AccountReady;
        /// <summary>这次登录失败，而且手里还没有账号。</summary>
        public static event Action AccountFailed;
        /// <summary>本地 token 被清空（登出或 401 重登前）。</summary>
        public static event Action AccountCleared;

        static bool UseDy => !Application.isEditor && DouyinBridge.IsDouyin;
#if LIANGSHAN_WX
        static bool UseWx => !DouyinBridge.IsDouyin;
#else
        static bool UseWx => false;
#endif
        static string PlatformCode => UseDy ? "dy" : UseWx ? "wx" : "anon";

        public static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static IEnumerator EnsureToken(Action<string> done)
        {
            long now = NowMs();
            if (_tok != null && !string.IsNullOrEmpty(_tok.userId) && _tok.expiresAt - now > 60000L)
            {
                Announce("memory");
                done(null);
                yield break;
            }
            StoredToken cached = LoadToken();
            if (cached != null && cached.expiresAt - now > 60000L)
            {
                _tok = cached;
                Announce("cache");
                done(null);
                yield break;
            }
            if (_loggingIn)
            {
                while (_loggingIn) yield return null;
                done(_loginErr);
                yield break;
            }

            _loggingIn = true;
            _loginErr = null;
            LoginFailed = false;

            string err = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (attempt > 0) yield return new WaitForSecondsRealtime(1f);
                err = null;
                yield return LoginOnce(e => err = e);
                if (err == null)
                {
                    LastError = null;
                    _loggingIn = false;
                    _loginErr = null;
                    done(null);
                    yield break;
                }
                Debug.LogWarning($"[Backend] login attempt {attempt + 1} failed: {err}");
            }

            LastError = err;
            _loginErr = err;
            _loggingIn = false;
            FailLogin();
            done(err);
        }

        static IEnumerator LoginOnce(Action<string> done)
        {
            var body = new LoginBody { platform = PlatformCode };
            if (UseDy)
            {
                body.anonId = AnonId();
                string rawCode = null, fail = null;
                bool back = false;
                DouyinBridge.Login(c => { rawCode = c; back = true; }, e => { fail = e; back = true; });
                float until = Time.realtimeSinceStartup + 4f;
                while (!back && Time.realtimeSinceStartup < until) yield return null;
                if (!string.IsNullOrEmpty(rawCode))
                {
                    int sep = rawCode.IndexOf('|');
                    if (sep >= 0)
                    {
                        body.code = rawCode.Substring(0, sep);
                        body.anonymousCode = rawCode.Substring(sep + 1);
                    }
                    else body.code = rawCode;
                }
                else if (!string.IsNullOrEmpty(fail))
                {
                    Debug.LogWarning("[Backend] tt.login fallback to anonId: " + fail);
                }
            }
            else if (UseWx)
            {
                string code = null, fail = null;
                bool back = false;
                WxLogin(c => { code = c; back = true; }, e => { fail = e; back = true; });
                float until = Time.realtimeSinceStartup + CloudConfig.RequestTimeoutSec;
                while (!back && Time.realtimeSinceStartup < until) yield return null;
                if (string.IsNullOrEmpty(code))
                {
                    done("wx.login gave no code: " + (fail ?? "timeout"));
                    yield break;
                }
                body.code = code;
            }
            else body.anonId = AnonId();

            long status = 0;
            CloudReply reply = null;
            string netErr = null;
            yield return PostWithError(CloudConfig.LoginPath, JsonUtility.ToJson(body), null, (s, r, e) => { status = s; reply = r; netErr = e; });
            if (status != 200 || reply == null || !reply.ok || reply.data == null || string.IsNullOrEmpty(reply.data.token) || string.IsNullOrEmpty(reply.data.userId))
            {
                string desc = Describe(status, reply);
                if (status == 0 && !string.IsNullOrEmpty(netErr)) desc += " (" + netErr + ")";
                done(desc);
                yield break;
            }
            _tok = new StoredToken
            {
                token = reply.data.token,
                userId = reply.data.userId,
                unionId = reply.data.unionId ?? "",
                platform = string.IsNullOrEmpty(reply.data.platform) ? body.platform : reply.data.platform,
                expiresAt = reply.data.expiresAt
            };
            PlayerPrefs.SetString(CloudConfig.TokenKey, JsonUtility.ToJson(_tok));
            PlayerPrefs.Save();
            LogLocalIdentity("login");
            Announce("login");
            done(null);
        }

        static void LogLocalIdentity(string source)
        {
            if (_tok == null || string.IsNullOrEmpty(_tok.userId)) return;
            string uid = _tok.userId;
            int cut = uid.IndexOf(':');
            string openId = cut >= 0 && cut < uid.Length - 1 ? uid.Substring(cut + 1) : uid;
            string unionText = string.IsNullOrEmpty(_tok.unionId) ? "(none)" : _tok.unionId;
            Debug.Log($"[Identity] source={source} platform={_tok.platform} openId={openId} userId={uid} unionId={unionText}");
        }

        static void Announce(string source)
        {
            if (string.IsNullOrEmpty(UserId)) return;
            LoginFailed = false;
            if (_announced) return;
            _announced = true;
            if (source != "login") LogLocalIdentity(source);
            AccountReady?.Invoke();
        }

        static void FailLogin()
        {
            if (!string.IsNullOrEmpty(UserId)) return;
            LoginFailed = true;
            AccountFailed?.Invoke();
        }

        public static IEnumerator Call(string path, string json, Action<long, CloudReply, string> done)
        {
            string err = null;
            yield return EnsureToken(e => err = e);
            if (err != null) { done(0, null, err); yield break; }

            long status = 0;
            CloudReply reply = null;
            yield return Post(path, json, _tok.token, (s, r) => { status = s; reply = r; });
            if (status == 401)
            {
                ClearToken();
                yield return EnsureToken(e => err = e);
                if (err != null) { done(401, reply, err); yield break; }
                yield return Post(path, json, _tok.token, (s, r) => { status = s; reply = r; });
            }
            bool ok = status == 200 && reply != null && reply.ok;
            done(status, reply, ok ? null : Describe(status, reply));
        }

        public static IEnumerator CallRaw(string path, string json, Action<long, string, string> done)
        {
            string err = null;
            yield return EnsureToken(e => err = e);
            if (err != null) { done(0, null, err); yield break; }

            long status = 0;
            string text = null;
            yield return PostText(path, json, _tok.token, (s, t) => { status = s; text = t; });
            if (status == 401)
            {
                ClearToken();
                yield return EnsureToken(e => err = e);
                if (err != null) { done(401, text, err); yield break; }
                yield return PostText(path, json, _tok.token, (s, t) => { status = s; text = t; });
            }
            done(status, text, status == 200 ? null : "HTTP " + status);
        }

        public static void ClearToken()
        {
            _tok = null;
            _announced = false;
            PlayerPrefs.DeleteKey(CloudConfig.TokenKey);
            AccountCleared?.Invoke();
        }

        public static bool HookHide(Action hide)
        {
            if (Application.isEditor || hide == null) return false;
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.Init();
                DouyinBridge.AppHidden += hide;
                return true;
            }
#if LIANGSHAN_WX
            WX.OnHide(_ => hide());
            return true;
#else
            return false;
#endif
        }

        public static bool HookShow(Action show)
        {
            if (Application.isEditor || show == null) return false;
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.Init();
                DouyinBridge.AppShown += show;
                return true;
            }
#if LIANGSHAN_WX
            WX.OnShow(_ => show());
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// 统一 JSON POST：优先走工作室标准 request 合法域名（BaseUrl = *.service.tcloudbase.com），
        /// 仅在请求被域名校验拦截或底层断链（status == 0）时自动回退到 AltUrl，并记住当前会话可用域名。
        /// </summary>
        public static IEnumerator PostJson(string path, string json, string token, int timeoutSec, Action<long, string, string> done)
        {
            string primary = string.IsNullOrEmpty(_activeBaseUrl) ? CloudConfig.BaseUrl : _activeBaseUrl;
            long status = 0;
            string text = null;
            string netErr = null;
            yield return PostRawOnce(primary + path, json, token, timeoutSec, (s, t, e) => { status = s; text = t; netErr = e; });
            if (status == 0)
            {
                string fallback = primary == CloudConfig.BaseUrl ? CloudConfig.AltUrl : CloudConfig.BaseUrl;
                if (!string.IsNullOrEmpty(fallback) && fallback != primary)
                {
                    Debug.LogWarning($"[Backend] {primary}{path} unreachable (status=0, err={netErr}), fallback to {fallback}");
                    long fbStatus = 0;
                    string fbText = null;
                    string fbErr = null;
                    yield return PostRawOnce(fallback + path, json, token, timeoutSec, (s, t, e) => { fbStatus = s; fbText = t; fbErr = e; });
                    if (fbStatus > 0)
                    {
                        _activeBaseUrl = fallback;
                        status = fbStatus;
                        text = fbText;
                        netErr = fbErr;
                    }
                    else if (!string.IsNullOrEmpty(fbErr))
                    {
                        netErr = string.IsNullOrEmpty(netErr) ? fbErr : (netErr + " | fallback: " + fbErr);
                    }
                }
            }
            done(status, text, netErr);
        }

        static IEnumerator PostRawOnce(string url, string json, string token, int timeoutSec, Action<long, string, string> done)
        {
            using (var req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json ?? "{}"));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("Authorization", "Bearer " + token);
                req.timeout = timeoutSec > 0 ? timeoutSec : CloudConfig.RequestTimeoutSec;
                yield return req.SendWebRequest();
                done(req.responseCode, req.downloadHandler != null ? req.downloadHandler.text : null, req.error);
            }
        }

        static IEnumerator PostWithError(string path, string json, string token, Action<long, CloudReply, string> done)
        {
            yield return PostJson(path, json, token, CloudConfig.RequestTimeoutSec, (status, text, netErr) =>
            {
                CloudReply reply = null;
                if (!string.IsNullOrEmpty(text))
                {
                    try { reply = JsonUtility.FromJson<CloudReply>(text); }
                    catch (Exception) { reply = null; }
                }
                done(status, reply, netErr);
            });
        }

        static IEnumerator Post(string path, string json, string token, Action<long, CloudReply> done)
        {
            yield return PostText(path, json, token, (status, text) =>
            {
                CloudReply reply = null;
                if (!string.IsNullOrEmpty(text))
                {
                    try { reply = JsonUtility.FromJson<CloudReply>(text); }
                    catch (Exception) { reply = null; }
                }
                done(status, reply);
            });
        }

        static IEnumerator PostText(string path, string json, string token, Action<long, string> done)
        {
            yield return PostJson(path, json, token, CloudConfig.RequestTimeoutSec, (status, text, _) => done(status, text));
        }

        static StoredToken LoadToken()
        {
            string raw = PlayerPrefs.GetString(CloudConfig.TokenKey, "");
            if (string.IsNullOrEmpty(raw)) return null;
            StoredToken t;
            try { t = JsonUtility.FromJson<StoredToken>(raw); }
            catch (Exception) { return null; }
            if (t == null || string.IsNullOrEmpty(t.token) || string.IsNullOrEmpty(t.userId)) return null;
            if (!string.IsNullOrEmpty(t.platform) && t.platform != PlatformCode) return null;
            return t;
        }

        static string AnonId()
        {
            string id = PlayerPrefs.GetString(CloudConfig.AnonKey, "");
            if (!string.IsNullOrEmpty(id)) return id;
            id = "anon_" + NowMs().ToString("x") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            PlayerPrefs.SetString(CloudConfig.AnonKey, id);
            PlayerPrefs.Save();
            return id;
        }

        static string Describe(long status, CloudReply reply)
        {
            if (reply == null) return "HTTP " + status;
            return (reply.code ?? ("HTTP " + status)) + " " + (reply.error ?? "");
        }

        static void WxLogin(Action<string> ok, Action<string> fail)
        {
#if LIANGSHAN_WX
            try
            {
                WX.Login(new LoginOption
                {
                    success = r => ok(r != null ? r.code : null),
                    fail = e => fail(e != null && !string.IsNullOrEmpty(e.errMsg) ? e.errMsg : "wx.login fail"),
                });
            }
            catch (Exception e) { fail(e.Message); }
#else
            fail("not minigame");
#endif
        }
    }
}
