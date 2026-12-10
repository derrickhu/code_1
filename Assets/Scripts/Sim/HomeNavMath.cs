using System;

namespace Liangshan.Sim
{
    /// <summary>
    /// 业界顶级主城底栏确定性几何与物理弹簧数学库（手风琴弹性展宽 + 二阶欠阻尼弹簧 + 隔棱隐现 + 横滑切页判定）。
    /// 纯 Sim 层无 UnityEngine 依赖，100% 受 EditMode 单测覆盖。
    /// </summary>
    public static class HomeNavMath
    {
        public const float DefaultBarWidth = 1080f;
        public const float ActiveWidthRatio5 = 1.425f; // 5 签：活跃 284px，其余 4 签各 199px（合计 1080px）
        public const float ActiveWidthRatio4 = 1.285f; // 4 签：活跃 324px，其余 3 签各 252px（合计 1080px）
        public const float SwipeThresholdPx = 56f;

        /// <summary>
        /// 按各页签实时弹簧权重（0=未选中，1=完全激活）计算手风琴弹性宽度与中心 X（总宽恒严格等于 barWidth，零缝隙零溢出）。
        /// </summary>
        public static void ComputeBlendedLayout(int tabCount, float[] activeWeights, float barWidth, float[] outCenters, float[] outWidths)
        {
            if (tabCount <= 0 || outCenters == null || outWidths == null) return;
            float ratio = tabCount <= 4 ? ActiveWidthRatio4 : ActiveWidthRatio5;
            float totalWeight = 0f;
            for (int i = 0; i < tabCount; i++)
            {
                float a = activeWeights != null && i < activeWeights.Length ? Clamp01(activeWeights[i]) : 0f;
                float w = 1f + (ratio - 1f) * a;
                outWidths[i] = w;
                totalWeight += w;
            }
            if (totalWeight <= 1e-4f) totalWeight = tabCount;

            float cursor = -barWidth * 0.5f;
            for (int i = 0; i < tabCount; i++)
            {
                float pxW = barWidth * (outWidths[i] / totalWeight);
                outWidths[i] = pxW;
                outCenters[i] = cursor + pxW * 0.5f;
                cursor += pxW;
            }
        }

        /// <summary>计算稳态（单个 activeTab = 1，其余 = 0）的手风琴槽位中心与宽度。</summary>
        public static void ComputeSteadyLayout(int tabCount, int activeTab, float barWidth, float[] outCenters, float[] outWidths)
        {
            var weights = new float[tabCount];
            if (activeTab >= 0 && activeTab < tabCount) weights[activeTab] = 1f;
            ComputeBlendedLayout(tabCount, weights, barWidth, outCenters, outWidths);
        }

        /// <summary>
        /// 半隐式欧拉二阶阻尼弹簧步进（自动切分大 dt 子步，即使弱网/切后台掉帧 0.25s 也绝不发散爆炸）。
        /// </summary>
        public static void SpringStep(ref float value, ref float velocity, float target, float stiffness, float damping, float dt)
        {
            if (dt <= 0f) return;
            float remain = dt > 0.25f ? 0.25f : dt;
            const float maxSub = 1f / 120f;
            while (remain > 1e-6f)
            {
                float h = remain > maxSub ? maxSub : remain;
                float force = (target - value) * stiffness - velocity * damping;
                velocity += force * h;
                value += velocity * h;
                remain -= h;
            }
            if (Math.Abs(target - value) < 1e-3f && Math.Abs(velocity) < 1e-2f)
            {
                value = target;
                velocity = 0f;
            }
        }

        /// <summary>
        /// 计算第 seamIndex 条竖向隔棱（位于 tab[seamIndex] 与 tab[seamIndex+1] 交界）的不透明度：
        /// 当滑动高台经过其左右紧邻槽位时平滑淡出至 0，远离高台时恢复 0.85。
        /// </summary>
        public static float DividerAlpha(int seamIndex, float pedestalCenterX, float seamX, float pedestalHalfWidth)
        {
            float dist = Math.Abs(pedestalCenterX - seamX);
            float inner = pedestalHalfWidth * 1.08f;
            float outer = pedestalHalfWidth * 1.42f;
            if (dist <= inner) return 0f;
            if (dist >= outer) return 0.85f;
            float t = (dist - inner) / Math.Max(1f, outer - inner);
            return 0.85f * t * t * (3f - 2f * t);
        }

        /// <summary>
        /// 底栏直接操纵横滑切页目标（与按拖 Scrubbing 同向）：
        /// 向右滑（deltaX &gt;= +threshold）滑向右邻页签 cur + 1，向左滑（deltaX &lt;= -threshold）滑向左邻页签 cur - 1，边界安全夹紧。
        /// </summary>
        public static int SwipeTarget(int currentTab, int tabCount, float deltaX, float thresholdPx = SwipeThresholdPx)
        {
            if (tabCount <= 1) return 0;
            int cur = Math.Max(0, Math.Min(tabCount - 1, currentTab));
            if (deltaX >= thresholdPx) return Math.Min(tabCount - 1, cur + 1);
            if (deltaX <= -thresholdPx) return Math.Max(0, cur - 1);
            return cur;
        }

        /// <summary>
        /// 统一裁定底栏抬手动作（解决移动端拇指轻点微抖 &gt;=10px 被 OnBeginDrag 吞掉的痛点）：
        /// 1) 若未触发横拖 Scrubbing：优先判定水平主导且超阈值的同向快滑；
        /// 2) 否则若抬手仍在按下槽位（upTab == downTab），即使中途触发过 OnBeginDrag 微抖仍稳定执行点击！
        /// 返回应切往的目标槽位索引，返回 -1 表示不触发切换。
        /// </summary>
        public static int ResolveDockRelease(int downTab, int upTab, int activeTab, int tabCount, float deltaX, float deltaY, bool didScrub, bool allowSwipe, float thresholdPx = SwipeThresholdPx)
        {
            if (tabCount <= 0 || didScrub) return -1;
            if (allowSwipe && Math.Abs(deltaX) >= thresholdPx && Math.Abs(deltaX) > Math.Abs(deltaY))
            {
                int sw = SwipeTarget(activeTab, tabCount, deltaX, thresholdPx);
                if (sw != activeTab) return sw;
            }
            if (downTab >= 0 && downTab < tabCount && upTab == downTab)
                return downTab;
            return -1;
        }

        /// <summary>按底栏局部 X 坐标命中对应页签索引（用于底栏按住横拖 Scrubbing 实时切页）。</summary>
        public static int HitTabFromLocalX(float localX, int tabCount, float[] centers, float[] widths)
        {
            if (tabCount <= 0 || centers == null || widths == null) return 0;
            for (int i = 0; i < tabCount; i++)
            {
                float half = widths[i] * 0.5f;
                if (localX >= centers[i] - half && localX <= centers[i] + half)
                    return i;
            }
            return localX < centers[0] ? 0 : tabCount - 1;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
