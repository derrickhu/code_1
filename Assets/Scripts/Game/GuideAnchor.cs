using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 轻量级 UI 引导锚点：挂在任意需要聚光/高亮指引的按钮或槽位上，自动注册与注销，
    /// 支持把任意嵌套层级（含 ScrollRect / 弹窗 / SafeArea）精确投影到 Ui.Root 画布坐标，
    /// 并在目标被 ScrollRect 滚出视口时自动回滚至居中可见位置，杜绝挖洞挖到屏外或空白。
    /// </summary>
    public sealed class GuideAnchor : MonoBehaviour
    {
        static readonly Dictionary<string, List<GuideAnchor>> Reg = new Dictionary<string, List<GuideAnchor>>();
        static readonly Vector3[] Corners = new Vector3[4];
        static readonly Vector3[] ViewCorners = new Vector3[4];

        public string Key { get; private set; }
        public RectTransform Rt => transform as RectTransform;

        public static GuideAnchor Bind(Transform t, string key)
        {
            if (t == null || string.IsNullOrEmpty(key)) return null;
            var a = t.GetComponent<GuideAnchor>();
            if (a != null && a.Key == key) return a;
            if (a != null) a.Unregister();
            else a = t.gameObject.AddComponent<GuideAnchor>();
            a.Key = key;
            a.Register();
            return a;
        }

        void Register()
        {
            if (string.IsNullOrEmpty(Key)) return;
            if (!Reg.TryGetValue(Key, out var list))
            {
                list = new List<GuideAnchor>(2);
                Reg[Key] = list;
            }
            if (!list.Contains(this)) list.Add(this);
        }

        void Unregister()
        {
            if (string.IsNullOrEmpty(Key)) return;
            if (Reg.TryGetValue(Key, out var list))
            {
                list.Remove(this);
                if (list.Count == 0) Reg.Remove(Key);
            }
        }

        void OnDestroy() => Unregister();

        static void EnsureVisibleInScroll(RectTransform target, RectTransform canvasRoot)
        {
            var sr = target.GetComponentInParent<ScrollRect>();
            if (sr == null || sr.content == null || !sr.vertical) return;
            var vp = sr.viewport != null ? sr.viewport : sr.GetComponent<RectTransform>();
            if (vp == null) return;

            vp.GetWorldCorners(ViewCorners);
            float vpMinY = canvasRoot.InverseTransformPoint(ViewCorners[0]).y;
            float vpMaxY = canvasRoot.InverseTransformPoint(ViewCorners[2]).y;

            target.GetWorldCorners(Corners);
            float tMinY = canvasRoot.InverseTransformPoint(Corners[0]).y;
            float tMaxY = canvasRoot.InverseTransformPoint(Corners[2]).y;

            // 若目标完整落在可视区内部（留 12px 余量），无需滚动
            if (tMinY >= vpMinY + 12f && tMaxY <= vpMaxY - 12f) return;

            float tCenter = (tMinY + tMaxY) * 0.5f;
            float vpCenter = (vpMinY + vpMaxY) * 0.5f;
            float deltaY = vpCenter - tCenter;
            float maxScroll = Mathf.Max(0f, sr.content.rect.height - vp.rect.height);
            var pos = sr.content.anchoredPosition;
            pos.y = Mathf.Clamp(pos.y + deltaY, 0f, maxScroll);
            sr.content.anchoredPosition = pos;
            sr.StopMovement();
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>快速检查是否存在指定 key 的激活锚点（不要求当前已滚入 ScrollRect 可视区）。</summary>
        public static bool HasActive(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (!Reg.TryGetValue(key, out var list) || list.Count == 0) return false;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null) { list.RemoveAt(i); continue; }
                if (list[i].gameObject.activeInHierarchy) return true;
            }
            return false;
        }

        /// <summary>查找指定 key 最新激活且在屏可见的锚点，并返回其在 canvasRoot 本地坐标系中的包围盒。</summary>
        public static bool TryGetRect(string key, RectTransform canvasRoot, out Rect localRect, out RectTransform target, bool autoScroll = false)
        {
            localRect = default;
            target = null;
            if (string.IsNullOrEmpty(key) || canvasRoot == null) return false;
            if (!Reg.TryGetValue(key, out var list) || list.Count == 0) return false;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var a = list[i];
                if (a == null) { list.RemoveAt(i); continue; }
                if (!a.gameObject.activeInHierarchy) continue;
                var rt = a.Rt;
                if (rt == null) continue;
                // 弹窗/卡片 Tween.Pop 起手缩放极小时等待 2~3 帧展开到位，避免首帧闪出微小方框
                var ls = rt.lossyScale;
                var cs = canvasRoot.lossyScale;
                float relX = cs.x > 1e-4f ? Mathf.Abs(ls.x / cs.x) : 1f;
                float relY = cs.y > 1e-4f ? Mathf.Abs(ls.y / cs.y) : 1f;
                if (relX < 0.65f || relY < 0.65f) continue;
                if (autoScroll) EnsureVisibleInScroll(rt, canvasRoot);

                rt.GetWorldCorners(Corners);
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 max = new Vector2(float.MinValue, float.MinValue);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 lp = canvasRoot.InverseTransformPoint(Corners[k]);
                    if (lp.x < min.x) min.x = lp.x;
                    if (lp.y < min.y) min.y = lp.y;
                    if (lp.x > max.x) max.x = lp.x;
                    if (lp.y > max.y) max.y = lp.y;
                }
                if (max.x - min.x < 4f || max.y - min.y < 4f) continue;

                // 校验目标确实在屏幕可见范围内（不在屏外）
                float hw = canvasRoot.rect.width * 0.5f + 40f;
                float hh = canvasRoot.rect.height * 0.5f + 40f;
                if (max.x < -hw || min.x > hw || max.y < -hh || min.y > hh) continue;

                // 若目标位于 ScrollRect 内且不自动滚动，校验其未被父级视口裁切隐藏
                if (!autoScroll)
                {
                    var sr = rt.GetComponentInParent<ScrollRect>();
                    if (sr != null)
                    {
                        var vp = sr.viewport != null ? sr.viewport : sr.GetComponent<RectTransform>();
                        if (vp != null)
                        {
                            vp.GetWorldCorners(ViewCorners);
                            float vpMinY = canvasRoot.InverseTransformPoint(ViewCorners[0]).y;
                            float vpMaxY = canvasRoot.InverseTransformPoint(ViewCorners[2]).y;
                            float vpMinX = canvasRoot.InverseTransformPoint(ViewCorners[0]).x;
                            float vpMaxX = canvasRoot.InverseTransformPoint(ViewCorners[2]).x;
                            float cy = (min.y + max.y) * 0.5f;
                            float cx = (min.x + max.x) * 0.5f;
                            if (cy < vpMinY || cy > vpMaxY || cx < vpMinX || cx > vpMaxX) continue;
                        }
                    }
                }

                localRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                target = rt;
                return true;
            }
            return false;
        }
    }
}
