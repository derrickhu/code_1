#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX
#endif
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 微信头像加载器：
    /// - 微信头像域名不在小游戏 request 白名单里，统一经云函数 /avatar 中转（绝不在微信端回退直连触发报错）；
    /// - 同一 URL 并发请求自动去重，失败冷却 60 秒；
    /// - 仅在远程头像真正解码就绪后才铺满 mask 尺寸，加载中或失败时保留原立绘比例不被压扁。
    /// </summary>
    public sealed class Avatars : MonoBehaviour
    {
        const float FailCooldownSec = 60f;

        static Avatars _it;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, float> FailedAt = new Dictionary<string, float>();
        static readonly Dictionary<string, List<Action<Sprite>>> InFlight = new Dictionary<string, List<Action<Sprite>>>();
        static readonly Dictionary<int, string> Want = new Dictionary<int, string>();

        static Avatars It
        {
            get
            {
                if (_it != null) return _it;
                var go = new GameObject("Avatars");
                DontDestroyOnLoad(go);
                _it = go.AddComponent<Avatars>();
                return _it;
            }
        }

        /// <summary>有头像地址时异步拉图，成功后再按正方形裁切铺满遮罩；加载中或失败保持原来的立绘不变形。</summary>
        public static void Fill(Image face, RectTransform mask, string url)
        {
            url = WxProfile.Https(url);
            if (!face || url.Length == 0) return;
            Set(face, url, mask);
        }

        public static void Set(Image img, string url, RectTransform fillMask = null)
        {
            if (!img) return;
            int id = img.GetInstanceID();
            if (string.IsNullOrEmpty(url) || !url.StartsWith("https://", StringComparison.Ordinal))
            {
                Want.Remove(id);
                return;
            }
            Want[id] = url;
            if (Cache.TryGetValue(url, out var ready) && ready)
            {
                Apply(img, ready, fillMask);
                return;
            }
            if (FailedAt.TryGetValue(url, out float failTime) && Time.realtimeSinceStartup - failTime < FailCooldownSec)
                return;

            Action<Sprite> deliver = sp =>
            {
                if (!img || !sp) return;
                if (!Want.TryGetValue(id, out var want) || want != url) return;
                Apply(img, sp, fillMask);
            };

            if (InFlight.TryGetValue(url, out var waiters))
            {
                waiters.Add(deliver);
                return;
            }
            InFlight[url] = new List<Action<Sprite>> { deliver };
            It.StartCoroutine(It.Fetch(url));
        }

        static void Apply(Image img, Sprite sprite, RectTransform fillMask)
        {
            if (!img || !sprite) return;
            if (fillMask)
            {
                // 保持等比 Cover 铺满矩形遮罩，避免非正方形遮罩把圆/方微信头像压扁
                Vector2 m = fillMask.sizeDelta;
                float side = Mathf.Max(m.x, m.y);
                img.rectTransform.sizeDelta = new Vector2(side, side);
                img.rectTransform.anchoredPosition = Vector2.zero;
                img.preserveAspect = true;
            }
            img.sprite = sprite;
            img.enabled = true;
        }

        static bool WxHost(string url)
        {
            int scheme = url.IndexOf("://", StringComparison.Ordinal);
            if (scheme < 0) return false;
            int start = scheme + 3;
            int slash = url.IndexOf('/', start);
            string host = slash < 0 ? url.Substring(start) : url.Substring(start, slash - start);
            int colon = host.IndexOf(':');
            if (colon >= 0) host = host.Substring(0, colon);
            host = host.ToLowerInvariant();
            return host == "thirdwx.qlogo.cn" || host == "wx.qlogo.cn"
                || host == "mmbiz.qpic.cn" || host == "thirdqq.qlogo.cn";
        }

        IEnumerator Fetch(string url)
        {
            Texture2D tex = null;
            bool isWx = WxHost(url);
            if (isWx) yield return Pull(url, t => tex = t);
#if LIANGSHAN_WX
            // 微信小游戏环境严禁直连未加白名单的 thirdwx.qlogo.cn
            if (!tex && !isWx) yield return Direct(url, t => tex = t);
#else
            if (!tex) yield return Direct(url, t => tex = t);
#endif
            Sprite sprite = null;
            if (tex)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                if (!Cache.TryGetValue(url, out sprite) || !sprite)
                {
                    sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    Cache[url] = sprite;
                }
                FailedAt.Remove(url);
            }
            else
            {
                FailedAt[url] = Time.realtimeSinceStartup;
            }

            if (InFlight.TryGetValue(url, out var waiters))
            {
                InFlight.Remove(url);
                for (int i = 0; i < waiters.Count; i++)
                {
                    try { waiters[i]?.Invoke(sprite); }
                    catch (Exception) { }
                }
            }
        }

        [Serializable]
        class AvatarAsk { public string url; }

        [Serializable]
        class AvatarPack
        {
            public bool ok;
            public AvatarBits data;
        }

        [Serializable]
        class AvatarBits { public string b64; }

        IEnumerator Pull(string url, Action<Texture2D> done)
        {
            long status = 0;
            string text = null;
            yield return Backend.CallRaw(CloudConfig.AvatarPath, JsonUtility.ToJson(new AvatarAsk { url = url }), (s, t, e) =>
            {
                status = s;
                text = t;
            });
            if (status != 200 || string.IsNullOrEmpty(text))
            {
                done(null);
                yield break;
            }
            AvatarPack pack = null;
            try { pack = JsonUtility.FromJson<AvatarPack>(text); }
            catch (Exception) { pack = null; }
            if (pack == null || pack.data == null || string.IsNullOrEmpty(pack.data.b64))
            {
                done(null);
                yield break;
            }
            byte[] bytes;
            try { bytes = Convert.FromBase64String(pack.data.b64); }
            catch (Exception)
            {
                done(null);
                yield break;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                Destroy(tex);
                done(null);
                yield break;
            }
            done(tex);
        }

        IEnumerator Direct(string url, Action<Texture2D> done)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = CloudConfig.RequestTimeoutSec;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    done(null);
                    yield break;
                }
                var bytes = req.downloadHandler != null ? req.downloadHandler.data : null;
                if (bytes == null || bytes.Length == 0)
                {
                    done(null);
                    yield break;
                }
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    Destroy(tex);
                    done(null);
                    yield break;
                }
                done(tex);
            }
        }
    }
}
