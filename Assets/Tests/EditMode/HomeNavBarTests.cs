using System.IO;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.3.1 宋风常驻主城底栏确定性单测：美术资产完整性、4/5签手风琴几何守恒、物理弹簧收敛、隔棱隐现、横滑与按拖命中。
    /// </summary>
    public sealed class HomeNavBarTests
    {
        [Test]
        public void NavArtKit_AllFiveFlagshipAssetsExistAndNonEmpty()
        {
            string uiDir = Path.Combine(Application.dataPath, "Resources", "Art", "ui");
            string[] files =
            {
                "nav_dock_bg.png",
                "nav_pedestal_on.png",
                "nav_divider.png",
                "nav_shimmer.png",
                "nav_diamond.png",
            };
            foreach (var f in files)
            {
                string full = Path.Combine(uiDir, f);
                Assert.IsTrue(File.Exists(full), $"Missing flagship nav bar asset: {full}");
                Assert.Greater(new FileInfo(full).Length, 512, $"Asset looks corrupt/empty: {full}");
            }
        }

        [Test]
        public void AccordionLayout_ExactFullWidthAndActiveExpansionAcross4And5Tabs()
        {
            foreach (int count in new[] { 4, 5 })
            {
                var centers = new float[count];
                var widths = new float[count];
                for (int active = 0; active < count; active++)
                {
                    HomeNavMath.ComputeSteadyLayout(count, active, HomeNavMath.DefaultBarWidth, centers, widths);
                    float sum = 0f;
                    for (int i = 0; i < count; i++) sum += widths[i];
                    Assert.AreEqual(HomeNavMath.DefaultBarWidth, sum, 0.01f, $"Total width must lock to 1080 (count={count}, active={active})");

                    // 活跃槽必须严格宽于所有非活跃槽，且左右相邻无缝拼接
                    for (int i = 0; i < count; i++)
                    {
                        if (i != active) Assert.Greater(widths[active], widths[i] + 40f);
                        if (i + 1 < count)
                        {
                            float rightEdge = centers[i] + widths[i] * 0.5f;
                            float nextLeft = centers[i + 1] - widths[i + 1] * 0.5f;
                            Assert.AreEqual(rightEdge, nextLeft, 0.01f, "Adjacent slots must meet seamlessly with zero gap/overlap");
                        }
                    }
                    // 边界严丝合缝贴齐 [-540, +540]
                    Assert.AreEqual(-540f, centers[0] - widths[0] * 0.5f, 0.01f);
                    Assert.AreEqual(540f, centers[count - 1] + widths[count - 1] * 0.5f, 0.01f);
                }
            }
        }

        [Test]
        public void BlendedAccordionAndSpringPhysics_ConvergeCleanlyWithoutHitchExplosion()
        {
            float val = -400f, vel = 0f;
            float maxVal = float.MinValue;
            // 常规 60fps 步进 0.6s 必收敛至目标 0f 且过冲受控 (< 12%)
            for (int f = 0; f < 36; f++)
            {
                HomeNavMath.SpringStep(ref val, ref vel, 0f, 420f, 28f, 1f / 60f);
                if (val > maxVal) maxVal = val;
            }
            Assert.Less(Mathf.Abs(val), 0.5f, $"Spring failed to converge within 0.6s (val={val})");
            Assert.Less(maxVal, 48f, $"Spring overshoot exceeded 12% guard (max={maxVal})");

            // 模拟切后台/卡顿 0.35s 巨型 dt，弹簧绝不 NaN 或发散爆炸
            float hitchV = -300f, hitchVel = 0f;
            HomeNavMath.SpringStep(ref hitchV, ref hitchVel, 300f, 420f, 28f, 0.35f);
            Assert.IsFalse(float.IsNaN(hitchV) || float.IsInfinity(hitchV));
            Assert.Less(Mathf.Abs(hitchV - 300f), 120f);

            // 中间态手风琴混合权重总宽仍恒定 1080px
            var w = new[] { 0.35f, 0.65f, 0f, 0f, 0f };
            var c = new float[5];
            var wd = new float[5];
            HomeNavMath.ComputeBlendedLayout(5, w, 1080f, c, wd);
            float sum = wd[0] + wd[1] + wd[2] + wd[3] + wd[4];
            Assert.AreEqual(1080f, sum, 0.01f);
        }

        [Test]
        public void DividerFadeAndSwipeHitTest_BehaveDeterministically()
        {
            var c = new float[5];
            var wd = new float[5];
            HomeNavMath.ComputeSteadyLayout(5, 2, 1080f, c, wd);

            // 中位「出征」(idx=2) 左右两条缝（seam 1 & seam 2）紧贴御台 -> 必须自动淡出至 0
            float seam1 = c[1] + wd[1] * 0.5f;
            float seam2 = c[2] + wd[2] * 0.5f;
            float seam0 = c[0] + wd[0] * 0.5f;
            Assert.AreEqual(0f, HomeNavMath.DividerAlpha(1, c[2], seam1, wd[2] * 0.5f), 0.01f);
            Assert.AreEqual(0f, HomeNavMath.DividerAlpha(2, c[2], seam2, wd[2] * 0.5f), 0.01f);
            Assert.Greater(HomeNavMath.DividerAlpha(0, c[2], seam0, wd[2] * 0.5f), 0.80f);

            // 4 签新手态：展宽至 324px 时左右隔棱也必须完全淡出至 0（零残影）
            var c4 = new float[4];
            var w4 = new float[4];
            HomeNavMath.ComputeSteadyLayout(4, 2, 1080f, c4, w4);
            float seam4L = c4[1] + w4[1] * 0.5f;
            float seam4R = c4[2] + w4[2] * 0.5f;
            Assert.AreEqual(0f, HomeNavMath.DividerAlpha(1, c4[2], seam4L, w4[2] * 0.5f), 0.01f);
            Assert.AreEqual(0f, HomeNavMath.DividerAlpha(2, c4[2], seam4R, w4[2] * 0.5f), 0.01f);

            // 同向直接操纵横滑：右滑(+dx) -> cur+1，左滑(-dx) -> cur-1，边界安全夹紧
            Assert.AreEqual(3, HomeNavMath.SwipeTarget(2, 5, +80f));
            Assert.AreEqual(1, HomeNavMath.SwipeTarget(2, 5, -80f));
            Assert.AreEqual(0, HomeNavMath.SwipeTarget(0, 5, -120f));
            Assert.AreEqual(4, HomeNavMath.SwipeTarget(4, 5, +120f));
            Assert.AreEqual(2, HomeNavMath.SwipeTarget(2, 5, 20f));

            // 移动端微抖点击兜底（P0-1 回归）：拇指在 Tab 0 轻点抖动 dx=12, dy=15 触发 OnBeginDrag 后抬手，仍必须精准命中 Tab 0！
            Assert.AreEqual(0, HomeNavMath.ResolveDockRelease(0, 0, 2, 5, 12f, 15f, didScrub: false, allowSwipe: true));
            // 引导阻挡期（allowSwipe=false）即使大横滑也不切歪，仅命中同槽位才触发
            Assert.AreEqual(1, HomeNavMath.ResolveDockRelease(1, 1, 2, 5, 18f, 10f, didScrub: false, allowSwipe: false));
            Assert.AreEqual(-1, HomeNavMath.ResolveDockRelease(1, 3, 2, 5, 200f, 5f, didScrub: false, allowSwipe: false));
            // 常规大横滑：在宽槽 Tab 2 内右滑 +80px 抬手 -> 同向右切 Tab 3（绝不反向跳 Tab 1！）
            Assert.AreEqual(3, HomeNavMath.ResolveDockRelease(2, 2, 2, 5, +80f, 8f, didScrub: false, allowSwipe: true));
            // 垂直误划（dy=70 > dx=60）不触发横滑切页
            Assert.AreEqual(2, HomeNavMath.ResolveDockRelease(2, 2, 2, 5, +60f, 70f, didScrub: false, allowSwipe: true));
            // 已通过 OnDrag Scrubbing 切完页后抬手不再二次触发
            Assert.AreEqual(-1, HomeNavMath.ResolveDockRelease(2, 3, 2, 5, +180f, 5f, didScrub: true, allowSwipe: true));

            for (int i = 0; i < 5; i++)
                Assert.AreEqual(i, HomeNavMath.HitTabFromLocalX(c[i], 5, c, wd));
        }
    }
}
