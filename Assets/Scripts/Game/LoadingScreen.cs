using System;
using System.Collections;
using System.Collections.Generic;
using Gp.PublishSdk;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 《村口大战外星人》业界顶尖统一启动 Loading 页（严格对齐工作室 loading-screen-standard v2.0）：
    /// - 与微信小游戏封面共用同一张 1080×1920 合成底图（Art/loading.jpg，由 compose_loading_cover.py 合成：
    ///   官方 T/CADPA 1—2021 蓝色 12+ 徽章、清边书法 Logo、墨金雕塑进度槽、无缝底部暗场底板、菱纹饰线、
    ///   48 字《健康游戏忠告》与著作权人声明）；
    /// - 舞台容器按 Mathf.Max(w/1080, h/1920) 与微信 scaleMode.noBorder 像素级等比铺满对齐，零闪烁、零跳变；
    /// - 进度条填充与前端流光直接复用团队套件 PNG（Art/loading_bar_fill / Art/loading_bar_head）配合 RectMask2D 零拉伸变形；
    /// - 微信端首帧落屏即调 WxLoadingPage.Hide() 接管并从 86% 平滑推进至 100%，杜绝“两次加载”割裂感；
    /// - 底部正中安全区（y=40px）实时叠印统一包动态版本号 AppVersionInfo.Display，与微信封面、设置页、公众平台四端逐像素一致。
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        public const float MinSeconds = 1.1f;
        public const float WeChatHandoffMinSeconds = 0.36f;

        // 单一合规元数据真相源（与 loading-cover.json 一致，供兜底渲染与 Base Kit 严格审计引用）
        public const string CopyrightOwner = "深圳幸运呱科技有限公司";
        public const string AgeRatingLabel = ComplianceConstants.CadpaAge12;
        public const string HealthAdviceText = ComplianceConstants.HealthGameNotice;

        public static string CopyrightNoticeText => $"著作权人：{CopyrightOwner}   |   版本：{AppVersionInfo.Display}";

        // 720×1280 × 1.5 = 1080×1920 精确对齐坐标（与 loading-cover.json & game.js loadingPageConfig 逐像素一致）
        public const float ArtW = 1080f;
        public const float ArtH = 1920f;
        public const float BarW = 600f;
        public const float BarH = 18f;
        public const float BarBottom = 369f;
        public const float TextBottom = 406f;
        public const float TextHeight = 36f;
        public const float VersionCenterBottom = 40f;

        RectTransform _root, _frame, _stage;
        CanvasGroup _group;
        RectTransform _fillClip, _head;
        Text _status, _versionTxt;
        float _born, _startFill;
        bool _hold, _boot, _manualInspect;
        List<string> _packs;

        public static bool InWeChat
        {
            get
            {
#if (UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || UNITY_MINIGAME || WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
                return !DouyinBridge.IsDouyin;
#else
                return false;
#endif
            }
        }

        /// <summary>boot=true 铺统一启动大图与动态版本号；进战斗等图包传 boot=false 使用深墨极简进度。</summary>
        public static LoadingScreen Open(bool boot = true)
        {
            var go = new GameObject("Loading");
            var s = go.AddComponent<LoadingScreen>();
            s._boot = boot;
            s.Build();
            return s;
        }

        /// <summary>微信封面留到 Unity 统一启动屏首帧落屏再揭，消除空场景黑闪。</summary>
        public static void SuppressAutoHide()
        {
            var auto = GameObject.Find("HideLoadingPage");
            if (auto != null) Destroy(auto);
        }

        public static void HideWeChatCover()
        {
            WxLoadingPage.Hide();
        }

        void Build()
        {
            _born = Time.realtimeSinceStartup;
            _root = Ui.Rect(Ui.Root, "Loading");
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = true;
            _group.interactable = true;

            var night = Ui.Rect(_root, "night");
            night.anchorMin = Vector2.zero;
            night.anchorMax = Vector2.one;
            night.offsetMin = night.offsetMax = Vector2.zero;
            var nightImg = night.gameObject.AddComponent<Image>();
            nightImg.color = Pal.Hex("100A07");
            nightImg.raycastTarget = true;

            // 1080×1920 统一舞台容器，与微信 scaleMode.noBorder 等比铺满对齐
            _frame = Ui.Rect(_root, "frame");
            _frame.anchorMin = Vector2.zero;
            _frame.anchorMax = Vector2.one;
            _frame.offsetMin = _frame.offsetMax = Vector2.zero;
            _stage = Ui.Rect(_frame, "art");
            _stage.anchorMin = _stage.anchorMax = new Vector2(0.5f, 0.5f);
            _stage.sizeDelta = new Vector2(ArtW, ArtH);

            var img = _stage.gameObject.AddComponent<Image>();
            img.sprite = _boot ? LoadSprite("Art/loading") : null;
            img.raycastTarget = false;
            img.color = img.sprite == null ? Pal.Hex("100A07") : Color.white;
            if (_boot && img.sprite == null) BuildFallbackComplianceBlock();

            BuildUnifiedBar();
            if (_boot) BuildVersionWatermark();
            Canvas.ForceUpdateCanvases();
            Fit();
            _root.SetAsLastSibling();

            // 微信端已走完 0~100% 引擎下载编译，Unity 首帧接管直接从 86% 平滑过渡至 100%，零倒退割裂感
            _startFill = _boot && InWeChat ? 0.86f : 0.08f;
            ApplyFill(_startFill, _boot && InWeChat ? "正在同步云端存档..." : null);
        }

        /// <summary>底部正中安全区动态真实版本号（y=40px），与微信封面 background.jpg 版本号逐像素重合零跳变。</summary>
        void BuildVersionWatermark()
        {
            var ver = Ui.Label(_stage, AppVersionInfo.Display, 20, Pal.Hex("EBDDBE").A(0.80f),
                Vector2.zero, new Vector2(560f, 32f), TextAnchor.MiddleCenter, Fonts.Bold, "versionWatermark");
            ver.raycastTarget = false;
            var rt = ver.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, VersionCenterBottom);
            _versionTxt = ver;
        }

        /// <summary>精确落入底图墨金雕塑进度槽内窗（600×18 @ bottom=369），复用团队套件 PNG + RectMask2D 零变形展开。</summary>
        void BuildUnifiedBar()
        {
            var trackRt = Ui.Rect(_stage, "barWindow");
            DockBottom(trackRt, BarBottom, BarH);
            trackRt.sizeDelta = new Vector2(BarW, BarH);

            // 非启动态（进战下载图包无底图槽框时）补绘深墨轨道底
            if (!_boot)
            {
                var bg = trackRt.gameObject.AddComponent<Image>();
                bg.sprite = Art.Rounded;
                bg.color = Pal.Hex("000000").A(0.58f);
                bg.raycastTarget = false;
            }

            var clipGo = new GameObject("fillClip", typeof(RectTransform), typeof(RectMask2D));
            clipGo.transform.SetParent(trackRt, false);
            _fillClip = (RectTransform)clipGo.transform;
            _fillClip.anchorMin = _fillClip.anchorMax = new Vector2(0f, 0.5f);
            _fillClip.pivot = new Vector2(0f, 0.5f);
            _fillClip.anchoredPosition = Vector2.zero;
            _fillClip.sizeDelta = new Vector2(BarH, BarH);

            var fillRt = Ui.Rect(_fillClip, "barFill");
            fillRt.anchorMin = fillRt.anchorMax = new Vector2(0f, 0.5f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.anchoredPosition = Vector2.zero;
            fillRt.sizeDelta = new Vector2(BarW, BarH);
            var fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.raycastTarget = false;
            var fillSpr = LoadSprite("Art/loading_bar_fill");
            if (fillSpr != null)
            {
                fillImg.sprite = fillSpr;
                fillImg.color = Color.white;
            }
            else
            {
                fillImg.sprite = Art.Rounded;
                fillImg.color = Pal.Hex("E6B54A");
            }

            // 前端流光星芒（挂在 trackRt 下避免被 RectMask2D 裁切光晕）
            var headRt = Ui.Rect(trackRt, "barHead");
            headRt.anchorMin = headRt.anchorMax = new Vector2(0f, 0.5f);
            headRt.pivot = new Vector2(0.5f, 0.5f);
            headRt.sizeDelta = new Vector2(56f, 56f);
            var headImg = headRt.gameObject.AddComponent<Image>();
            headImg.raycastTarget = false;
            var headSpr = LoadSprite("Art/loading_bar_head");
            if (headSpr != null)
            {
                headImg.sprite = headSpr;
                headImg.color = Color.white;
            }
            else
            {
                headImg.sprite = Art.SoftDot;
                headImg.color = Pal.Hex("FFE7A8").A(0.88f);
            }
            _head = headRt;

            _status = Ui.Label(_stage, "正在加载资源", 25, Pal.Hex("EBDDBE"), Vector2.zero,
                new Vector2(BarW + 160f, TextHeight), TextAnchor.MiddleCenter, Fonts.Heavy, "status");
            _status.raycastTarget = false;
            DockBottom(_status.rectTransform, TextBottom, TextHeight);
        }

        /// <summary>仅当统一合成底图 Art/loading 缺失时的防御性合规文字兜底，正常运行时 100% 由统一底图承载。</summary>
        void BuildFallbackComplianceBlock()
        {
            var txt = $"CADPA 适龄提示：{AgeRatingLabel}\n《健康游戏忠告》\n{HealthAdviceText}\n{CopyrightNoticeText}";
            var lbl = Ui.Label(_stage, txt, 20, Pal.Hex("EDE5D4"), Vector2.zero,
                new Vector2(760f, 220f), TextAnchor.MiddleCenter, Fonts.Bold, "fallbackCompliance");
            lbl.raycastTarget = false;
            DockBottom(lbl.rectTransform, 76f, 220f);
        }

        void Fit()
        {
            if (_frame == null || _stage == null) return;
            var size = _frame.rect.size;
            if (size.x < 1f || size.y < 1f) return;
            float k = Mathf.Max(size.x / ArtW, size.y / ArtH);
            _stage.localScale = new Vector3(k, k, 1f);
        }

        /// <summary>进战斗等图包时，进度跟着下载走。</summary>
        public void Follow(List<string> packs)
        {
            _hold = true;
            _packs = packs;
            ApplyFill(0.06f, "正在加载战场资源");
        }

        public void SetFill(float p, string phaseLabel = null)
        {
            _hold = true;
            _packs = null;
            ApplyFill(p, phaseLabel);
        }

        /// <summary>自动化审美门禁与软著截屏定帧检视接口（loading-screen-standard v2.0 契约）。</summary>
        public void SetProgressForInspect(float progress, string phaseLabel = null, string fixedTip = null)
        {
            _manualInspect = true;
            _hold = true;
            _packs = null;
            if (_root != null)
            {
                _root.gameObject.SetActive(true);
                _root.SetAsLastSibling();
            }
            if (_group != null)
            {
                _group.alpha = 1f;
                _group.blocksRaycasts = true;
                _group.interactable = true;
            }
            Fit();
            ApplyFill(progress, string.IsNullOrEmpty(phaseLabel) ? "正在连接云端存档..." : phaseLabel);
        }

        public void HideImmediate()
        {
            _manualInspect = false;
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }
            WxLoadingPage.Hide();
            Destroy(gameObject);
        }

        void ApplyFill(float p, string phaseLabel = null)
        {
            if (_fillClip == null) return;
            p = Mathf.Clamp01(p);
            float fillW = Mathf.Clamp(BarW * p, BarH, BarW);
            _fillClip.sizeDelta = new Vector2(fillW, BarH);
            if (_head != null)
            {
                _head.anchoredPosition = new Vector2(fillW, 0f);
                _head.gameObject.SetActive(p > 0.02f && p < 0.995f);
            }
            if (_status != null)
            {
                int pct = Mathf.RoundToInt(p * 100f);
                if (_boot && pct >= 100)
                    _status.text = string.IsNullOrEmpty(phaseLabel) ? "开始游戏" : phaseLabel;
                else
                {
                    string lbl = string.IsNullOrEmpty(phaseLabel)
                        ? (_boot && InWeChat ? "正在同步云端存档..." : "正在加载资源")
                        : phaseLabel;
                    _status.text = $"{lbl}  {pct}%";
                }
            }
            if (_versionTxt != null)
                _versionTxt.text = AppVersionInfo.Display;
        }

        static Sprite LoadSprite(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null && sprite.texture != null && sprite.texture.width > 16) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null || tex.width <= 16) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static void DockBottom(RectTransform rt, float y, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        void Update()
        {
            Fit();
            if (_head != null && _head.gameObject.activeSelf)
            {
                float pulse = 0.86f + 0.16f * Mathf.Sin(Time.realtimeSinceStartup * 8.5f);
                _head.localScale = new Vector3(pulse, pulse, 1f);
            }
            if (_manualInspect) return;
            if (_packs != null)
            {
                ApplyFill(Mathf.Lerp(0.08f, 0.94f, ArtPack.Progress(_packs)), "正在加载战场资源");
                return;
            }
            if (_hold || _fillClip == null) return;
            float dur = _boot && InWeChat ? 1.8f : MinSeconds;
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - _born) / dur);
            float eased = 1f - Mathf.Pow(1f - t, 2f);
            ApplyFill(Mathf.Lerp(_startFill, 0.96f, eased));
        }

        public void BringToFront()
        {
            if (_root) _root.SetAsLastSibling();
        }

        public IEnumerator WaitMin()
        {
            float target = _boot && InWeChat ? WeChatHandoffMinSeconds : MinSeconds;
            while (Time.realtimeSinceStartup - _born < target) yield return null;
        }

        public IEnumerator FadeOut()
        {
            if (_group != null)
            {
                // 开始淡出瞬间立刻放开穿透，避免吞掉玩家首击
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }
            float t = 0f;
            const float dur = 0.28f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                if (_group) _group.alpha = 1f - Mathf.Clamp01(t / dur);
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_root) Destroy(_root.gameObject);
        }
    }
}
