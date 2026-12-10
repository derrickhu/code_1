using System;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 业界顶级统一新手指引视觉组件（局内战斗 / 结算弹窗 / 局外主城三端共享）：
    /// 1) 单 Pass SDF 柔边圆角聚光遮罩（Liangshan/GuideSpotlight），彻底消灭 4 矩形拼接硬缝与圆角黑三角；
    /// 2) 鎏金描边四角括弧 9 宫格框（GuideCornerFrame）与星盘准星环（GuideReticle），与水浒主视觉一脉相承；
    /// 3) 透明 4 侧拦截区（仅 Blocking=true 时启用），确保视觉零硬边、交互严防误触。
    /// </summary>
    public static class GuideVisuals
    {
        static Shader _spotlightShader;
        static readonly int PropRectSize = Shader.PropertyToID("_RectSize");
        static readonly int PropHoleRect = Shader.PropertyToID("_HoleRect");
        static readonly int PropHoleParams = Shader.PropertyToID("_HoleParams");
        static readonly int PropDimColor = Shader.PropertyToID("_DimColor");
        static readonly int PropRimColor = Shader.PropertyToID("_RimColor");

        public sealed class SpotlightRig
        {
            public Image MaskImage;
            public Material Material;
            public RectTransform OverlayRect;
            public RectTransform[] Blockers;
            public RectTransform Frame;
            public RectTransform Glow;
            public Image Reticle;
            public Image ReticleRipple;
            public bool Circular;

            public void UpdateRect(Rect localRect, float cornerRadius, float dimAlpha, float feather = 14f)
            {
                if (Material != null && OverlayRect != null)
                {
                    Vector2 sz = OverlayRect.rect.size;
                    if (sz.x < 10f || sz.y < 10f) sz = Ui.Root ? Ui.Root.rect.size : new Vector2(1080f, Ui.Height);
                    if (sz.x < 10f || sz.y < 10f) sz = new Vector2(1080f, Ui.Height);
                    Material.SetVector(PropRectSize, new Vector4(sz.x, sz.y, 0f, 0f));
                    Material.SetVector(PropHoleRect, new Vector4(localRect.center.x, localRect.center.y, localRect.width * 0.5f, localRect.height * 0.5f));
                    Material.SetVector(PropHoleParams, new Vector4(cornerRadius, feather, 20f, 0.14f));
                    Material.SetColor(PropDimColor, new Color(0.025f, 0.055f, 0.105f, dimAlpha));
                    Material.SetColor(PropRimColor, new Color(1.0f, 0.87f, 0.45f, dimAlpha > 0.05f ? 0.46f : 0f));
                }
                if (Blockers != null && Blockers.Length == 4)
                {
                    float halfW = (OverlayRect && OverlayRect.rect.width > 10f ? OverlayRect.rect.width : 1080f) * 0.5f + 220f;
                    float halfH = (OverlayRect && OverlayRect.rect.height > 10f ? OverlayRect.rect.height : Ui.Height) * 0.5f + 220f;
                    SetBlocker(Blockers[0], -halfW, localRect.yMax, halfW, halfH);
                    SetBlocker(Blockers[1], -halfW, -halfH, halfW, localRect.yMin);
                    SetBlocker(Blockers[2], -halfW, localRect.yMin, localRect.xMin, localRect.yMax);
                    SetBlocker(Blockers[3], localRect.xMax, localRect.yMin, halfW, localRect.yMax);
                }
            }

            public void Dispose()
            {
                if (Material != null)
                {
                    UnityEngine.Object.Destroy(Material);
                    Material = null;
                }
            }
        }

        static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>将任意 UI 节点精确转换为目标父节点下的局部 Rect（跨 9:16 / 20:9 / iPad 零偏移）。</summary>
        public static Rect LocalRectOf(RectTransform target, RectTransform relativeTo, Vector2 pad)
        {
            if (target == null || relativeTo == null) return default;
            target.GetWorldCorners(Corners);
            Vector3 bl = relativeTo.InverseTransformPoint(Corners[0]);
            Vector3 tr = relativeTo.InverseTransformPoint(Corners[2]);
            float xMin = Mathf.Min(bl.x, tr.x) - pad.x;
            float xMax = Mathf.Max(bl.x, tr.x) + pad.x;
            float yMin = Mathf.Min(bl.y, tr.y) - pad.y;
            float yMax = Mathf.Max(bl.y, tr.y) + pad.y;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        static Shader LoadSpotlightShader()
        {
            if (_spotlightShader == null)
                _spotlightShader = Resources.Load<Shader>("Shaders/GuideSpotlight");
            return _spotlightShader;
        }

        static void SetBlocker(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            if (rt == null) return;
            rt.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
            rt.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
        }

        /// <summary>
        /// 在 overlay 下创建完整聚光遮罩 + 顶级鎏金引导框（或圆形星盘准星）。
        /// localRect 为相对 overlay 中心 (0,0) 的局部坐标矩形。
        /// </summary>
        public static SpotlightRig CreateSpotlight(
            RectTransform overlay,
            Rect localRect,
            float cornerRadius,
            float dimAlpha,
            bool blocking,
            bool circular,
            Action onTapOutside = null)
        {
            var rig = new SpotlightRig { OverlayRect = overlay, Circular = circular };

            // 1) 单 Pass SDF 柔边圆角聚光遮罩（零拼接缝、零黑三角）
            if (dimAlpha > 0.01f)
            {
                var maskRt = Ui.Rect(overlay, "spotMask");
                maskRt.anchorMin = Vector2.zero;
                maskRt.anchorMax = Vector2.one;
                maskRt.offsetMin = maskRt.offsetMax = Vector2.zero;
                var img = maskRt.gameObject.AddComponent<Image>();
                img.sprite = Art.White;
                img.color = Color.white;
                img.raycastTarget = false;
                var sh = LoadSpotlightShader();
                if (sh != null)
                {
                    rig.Material = new Material(sh);
                    img.material = rig.Material;
                }
                else
                {
                    // 极端兜底：无 shader 时退回极淡柔和半透明（不留硬缝）
                    img.color = new Color(0.025f, 0.055f, 0.105f, dimAlpha * 0.45f);
                }
                rig.MaskImage = img;
            }

            // 2) 仅 Blocking 模式创建 4 侧完全透明点击拦截区，视觉 100% 由 Shader 承载
            if (blocking)
            {
                rig.Blockers = new RectTransform[4];
                for (int i = 0; i < 4; i++)
                {
                    var img = Ui.Box(overlay, Vector2.zero, Vector2.zero, Color.clear, Art.White, "block" + i);
                    img.raycastTarget = true;
                    var btn = img.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    if (onTapOutside != null) btn.onClick.AddListener(() => onTapOutside());
                    rig.Blockers[i] = img.rectTransform;
                }
            }

            rig.UpdateRect(localRect, cornerRadius, dimAlpha);

            // 3) 顶级鎏金描边引导框 / 星盘准星环
            Vector2 center = localRect.center;
            Vector2 sz = localRect.size;
            if (circular)
            {
                float d = Mathf.Max(sz.x, sz.y);
                var glow = Ui.Box(overlay, Vector2.one * (d + 46f), center, Pal.Gold.A(0.28f), Art.SoftDot, "spotAura");
                glow.raycastTarget = false;
                rig.Glow = glow.rectTransform;

                var ripple = Ui.Box(overlay, Vector2.one * (d + 16f), center, Pal.Hex("FFE68A").A(0f), Art.ThinRing, "spotRipple");
                ripple.raycastTarget = false;
                rig.ReticleRipple = ripple;

                var ret = Ui.Box(overlay, Vector2.one * (d + 28f), center, Color.white, Art.GuideReticle, "spotReticle");
                ret.raycastTarget = false;
                rig.Reticle = ret;
                rig.Frame = ret.rectTransform;
            }
            else
            {
                var glowImg = Ui.Box(overlay, sz + new Vector2(44f, 44f), center, Pal.Gold.A(0.32f), Art.GuideGlowFrame, "holeGlow");
                glowImg.type = Image.Type.Sliced;
                glowImg.raycastTarget = false;
                rig.Glow = glowImg.rectTransform;

                // 鎏金描边四角括弧框（自带深墨描边与菱钻，使用 Color.white 保留原色高对比度）
                var frameImg = Ui.Box(overlay, sz + new Vector2(36f, 36f), center, Color.white, Art.GuideCornerFrame, "holeFrame");
                frameImg.type = Image.Type.Sliced;
                frameImg.raycastTarget = false;
                rig.Frame = frameImg.rectTransform;
            }

            return rig;
        }

        /// <summary>每帧驱动呼吸缩放与星盘缓慢流转动画。</summary>
        public static void TickRig(SpotlightRig rig, float animT, Vector2 center, float shakeX = 0f, float shakeKick = 0f)
        {
            if (rig == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(animT * 4.6f);
            if (rig.Circular)
            {
                if (rig.Reticle != null)
                {
                    float s = 0.985f + 0.045f * pulse + shakeKick * 0.05f;
                    rig.Reticle.rectTransform.anchoredPosition = center + new Vector2(shakeX, 0f);
                    rig.Reticle.rectTransform.localScale = Vector3.one * s;
                    rig.Reticle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -animT * 26f);
                }
                if (rig.Glow != null)
                {
                    rig.Glow.anchoredPosition = center;
                    rig.Glow.localScale = Vector3.one * (0.96f + 0.10f * pulse);
                    var img = rig.Glow.GetComponent<Image>();
                    if (img) img.color = Pal.Gold.A(0.20f + 0.18f * pulse);
                }
                if (rig.ReticleRipple != null)
                {
                    float cyc = Mathf.Repeat(animT * 0.68f, 1f);
                    rig.ReticleRipple.rectTransform.anchoredPosition = center;
                    rig.ReticleRipple.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.88f, 1.28f, Tween.OutCubic(cyc));
                    rig.ReticleRipple.color = Pal.Hex("FFE68A").A((1f - cyc) * 0.55f);
                }
            }
            else
            {
                if (rig.Frame != null)
                {
                    float s = 0.992f + 0.028f * pulse + shakeKick * 0.055f;
                    rig.Frame.anchoredPosition = center + new Vector2(shakeX, 0f);
                    rig.Frame.localScale = Vector3.one * s;
                }
                if (rig.Glow != null)
                {
                    rig.Glow.anchoredPosition = center;
                    rig.Glow.localScale = Vector3.one * (1.00f + 0.055f * pulse);
                    var img = rig.Glow.GetComponent<Image>();
                    if (img) img.color = Pal.Gold.A(0.20f + 0.24f * pulse);
                }
            }
        }
    }
}
