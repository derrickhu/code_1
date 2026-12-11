using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 旗舰级全屏排行榜系统（v3 完整版）：
    /// - 顶部：守村荣光金殿穹顶 + 皇室暖金双折耳卷轴牌匾 + 左上「炫耀战绩」分享钮 + 冠亚季军立体荣耀高台（大尺寸威武乡亲 + 玩家微信头像金章 + 雕花称号牌 + 金章点赞）
    /// - 中部：无缝微拱鎏金青石顶檐 + 双层深海蓝内凹槽 + 顶部点赞福利/定位/刷新状态条 + 4~50 名奶油白立体榜卡（局部原地刷新不闪烁、滚动条不回弹）
    /// - 底部：暖琥珀个人专属横幅（未授权支持榜内一键微信授权）+ 巨幅暖金光晕【进度奖励】宝箱（主线冲榜 + 战力冲榜双页签）
    /// - 底栏：左青蓝 3D 返回键 + 实装三榜（主线榜 / 战力榜 / 拦截补给榜），零上锁占位符
    /// </summary>
    public static class RankUi
    {
        static int _board = RankService.BoardStage;
        static float _savedScroll;
        static ViewCtx _ctx;
        static SaveData S => Profile.S;

        const float TabBarH = 148f;
        const float MeRowH = 142f;
        const float StatusBarH = 64f;
        const float ListRowH = 140f;
        const float ListGap = 14f;

        sealed class ViewCtx
        {
            public RectTransform Root;
            public Transform Layer;
            public RectTransform Header;
            public RectTransform Stage;
            public RectTransform StatusSlot;
            public RectTransform Content;
            public RectTransform View;
            public ScrollRect Scroll;
            public RectTransform MeSlot;
            public RectTransform TabBar;
            public Action OnClose;
            public List<RankService.Entry> Entries = new List<RankService.Entry>();
            public int MyRank = -1;
            public bool Loading;
            public int FetchSeq;
        }

        static bool Alive => _ctx != null && _ctx.Root;

        public static void Open(Transform layer, int board = -1, Action onClose = null)
        {
            if (board >= 0)
            {
                if (board != _board) _savedScroll = 0f;
                _board = board;
            }
            if (_board != RankService.BoardStage && _board != RankService.BoardPower && _board != RankService.BoardEscort && _board != RankService.BoardEndless)
                _board = RankService.BoardStage;

            WxProfile.Hide();
            bool again = layer.Find("modal_rank") != null;
            var old = layer.Find("modal_rank");
            if (old) Ui.Discard(old);

            var root = Ui.Rect(layer, "modal_rank");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsLastSibling();

            // 宽幅底衬遮罩（与外层面板 #2F5678 同色）
            Ui.Box(root, new Vector2(1280, 3200), Vector2.zero, Pal.Hex("2F5678"), Art.White, "backdrop").raycastTarget = true;

            float sp = Ui.Spare;
            float st = Ui.SafeTop;

            // 1. 顶部守村荣光金殿穹顶背景（按屏宽铺满上半屏）
            float bgScale = Mathf.Max(Ui.W / 1080f, Ui.Height / 1920f);
            Vector2 bgSize = new Vector2(1080f * bgScale, 1920f * bgScale);
            var hall = Ui.Top(root, 0, bgSize.y * 0.48f, bgSize, "hallBg");
            var hallImg = hall.gameObject.AddComponent<Image>();
            hallImg.sprite = Art.Img("rank_hall_bg");
            hallImg.raycastTarget = false;

            // 顶部皇室暖金双折耳卷轴标题（严格避让微信右上角胶囊：宽 516px，右缘 x=+258）
            float hdrY = st + 58f + sp * 0.02f;
            var hdr = Ui.Top(root, 0, hdrY, new Vector2(516, 108), "header");

            // 左上角「炫耀战绩」快捷分享钮（位于 x=-398，远离中间标题与右上胶囊）
            var shareHost = Ui.Top(root, -398f, hdrY + 2f, new Vector2(188, 66), "shareHost");
            Ui.Btn(shareHost, "炫耀战绩", new Vector2(184, 62), Vector2.zero, Pal.Gold, ShareCurrentRank, 24, null, Pal.Hex("543008"));

            // 2. 高台与中部深海青蓝榜单区的黄金腰线
            float panelTopY = st + 664f + sp * 0.22f;

            // 先建高台容器（位于微拱顶檐下层，让微拱顶檐自然压住三座高台底脚）
            var stage = Ui.Rect(root, "podiumStage");
            stage.anchorMin = Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMin = stage.offsetMax = Vector2.zero;

            // 3. 中下半屏双层深海蓝容器（外层 #2F5678 + 微拱鎏金顶檐无缝叠合 + 内层 rank_well 圆角暗槽）
            var bodyFill = Ui.Rect(root, "listBackdrop");
            bodyFill.anchorMin = Vector2.zero;
            bodyFill.anchorMax = Vector2.one;
            bodyFill.offsetMin = new Vector2(-100f, TabBarH - 8f);
            bodyFill.offsetMax = new Vector2(100f, -(panelTopY + 76f));
            var bodyImg = bodyFill.gameObject.AddComponent<Image>();
            bodyImg.color = Pal.Hex("2F5678");
            bodyImg.sprite = Art.White;
            bodyImg.raycastTarget = true;

            var arch = Ui.Top(root, 0, panelTopY + 56f, new Vector2(1080, 112), "arch");
            var archImg = arch.gameObject.AddComponent<Image>();
            archImg.sprite = Art.Img("ui/rank_arch");
            archImg.raycastTarget = false;

            // 内凹深蓝大圆角槽底（包住状态条、滚动列表与个人底栏）
            float wellTopInset = panelTopY + 62f;
            float wellBotInset = TabBarH + 16f;
            var wellRt = Ui.Rect(root, "listWell");
            wellRt.anchorMin = Vector2.zero;
            wellRt.anchorMax = Vector2.one;
            wellRt.offsetMin = new Vector2(24f, wellBotInset);
            wellRt.offsetMax = new Vector2(-24f, -wellTopInset);
            var wellImg = wellRt.gameObject.AddComponent<Image>();
            wellImg.sprite = Art.Skin("rank_well");
            wellImg.type = Image.Type.Sliced;
            wellImg.raycastTarget = false;

            // 槽顶轻量状态条（今日点赞领奖进度 + 定位我 + 刷新）
            var statusSlot = Ui.Top(root, 0f, wellTopInset + 12f + StatusBarH * 0.5f, new Vector2(972, StatusBarH), "statusSlot");

            // 榜单滚动视口（嵌于状态条下方与个人底栏上方）
            float listTopInset = wellTopInset + 16f + StatusBarH + 6f;
            float listBotInset = wellBotInset + MeRowH + 20f;
            var view = Ui.Rect(root, "scrollView");
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(36f, listBotInset);
            view.offsetMax = new Vector2(-36f, -listTopInset);
            view.gameObject.AddComponent<RectMask2D>();
            Ui.Fill(view, new Color(0f, 0f, 0f, 0.001f), true, "dragHit");

            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);

            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.scrollSensitivity = 42f;

            // 底部「我」专属容器（嵌在深蓝凹槽底端）
            var meSlot = Ui.Bottom(root, 0, wellBotInset + MeRowH * 0.5f + 10f, new Vector2(996, MeRowH), "meSlot");

            // 4. 最底部实装三榜导航栏
            var tabBar = Ui.Rect(root, "rankTabs");
            tabBar.anchorMin = tabBar.anchorMax = new Vector2(0.5f, 0f);
            tabBar.pivot = new Vector2(0.5f, 0.5f);
            tabBar.sizeDelta = new Vector2(1080, TabBarH);
            tabBar.anchoredPosition = new Vector2(0f, TabBarH * 0.5f);

            _ctx = new ViewCtx
            {
                Root = root,
                Layer = layer,
                Header = hdr,
                Stage = stage,
                StatusSlot = statusSlot,
                Content = content,
                View = view,
                Scroll = sr,
                MeSlot = meSlot,
                TabBar = tabBar,
                OnClose = onClose,
            };

            RenderHeader();
            RenderBottomTabs();
            LoadBoard(false, false);

            if (!again)
            {
                Sfx.Play(Snd.Open, 0.7f);
                var cg = root.gameObject.AddComponent<CanvasGroup>();
                Tween.Fade(cg, 0f, 1f, 0.16f);
            }
        }

        static string BoardTitle(int board) =>
            board == RankService.BoardPower ? "战力排行榜"
            : board == RankService.BoardEscort ? "拦截补给排行榜"
            : board == RankService.BoardEndless ? "无尽守卫周榜"
            : "主线排行榜";

        static void ClearChildren(Transform t)
        {
            if (!t) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                Ui.Discard(t.GetChild(i));
        }

        static void RenderHeader()
        {
            if (!Alive || !_ctx.Header) return;
            ClearChildren(_ctx.Header);
            var ban = Ui.Icon(_ctx.Header, "ui/rank_scroll_hdr", 516, Vector2.zero, "ribbon");
            ban.preserveAspect = true;
            Ui.GradOutlined(_ctx.Header, BoardTitle(_board), 42, Color.white, Pal.Hex("FFF0B8"),
                new Vector2(0, 5f), new Vector2(400, 66), Pal.Hex("6E3B08"), 3.2f);
        }

        static void LoadBoard(bool forceRefresh, bool showRefreshToast)
        {
            if (!Alive) return;
            var ctx = _ctx;
            int seq = ++ctx.FetchSeq;
            int reqBoard = _board;

            // 先立刻渲染加载态骨架与本机底部栏，彻底消灭 1~2 秒全白板体验
            ctx.Loading = true;
            RenderLoadingState();

            RankService.FetchBoard(reqBoard, forceRefresh, (entries, myRank) =>
            {
                if (_ctx != ctx || !ctx.Root || seq != ctx.FetchSeq || reqBoard != _board) return;
                ctx.Loading = false;
                ctx.Entries = entries ?? new List<RankService.Entry>();
                ctx.MyRank = myRank;
                PopulateBoard(false);
                if (showRefreshToast)
                    Ui.Toast(myRank < 0 ? "连接失败，请稍后重试" : "已同步最新榜单", 220f);
            });
        }

        /// <summary>局部原地刷新榜面（保留滚动条位置与子弹窗 Z 序，绝不销毁重建 modal_rank）。</summary>
        static void ReRenderInPlace()
        {
            if (!Alive) return;
            if (_ctx.Content) _savedScroll = _ctx.Content.anchoredPosition.y;
            if (RankService.TryGetCachedBoard(_board, out var entries, out int myRank))
            {
                _ctx.Entries = entries ?? _ctx.Entries;
                _ctx.MyRank = myRank;
            }
            PopulateBoard(true);
        }

        static void RefreshMyBarOnly()
        {
            if (!Alive) return;
            var ctx = _ctx;
            FindChaseTarget(ctx.Entries, ctx.MyRank, out var prevEntry, out int others, out bool chasingTail);
            BuildMyBar(ctx.MeSlot, ctx.Layer, RankService.BuildMyEntry(), ctx.MyRank, prevEntry, others, chasingTail, false);
        }

        static void RenderLoadingState()
        {
            if (!Alive) return;
            var ctx = _ctx;
            ClearChildren(ctx.Stage);
            ClearChildren(ctx.StatusSlot);
            ClearChildren(ctx.Content);
            ClearChildren(ctx.MeSlot);

            float sp = Ui.Spare;
            float panelTopY = Ui.SafeTop + 664f + sp * 0.22f;
            int[] podiumOrder = { 1, 2, 0 };
            foreach (int idx in podiumOrder)
                BuildPodiumVacant(ctx.Stage, idx + 1, panelTopY, "同步中…");

            RenderStatusBar(0, -1, 0, true);

            float viewH = Mathf.Max(260f, ctx.View.rect.height);
            ctx.Content.sizeDelta = new Vector2(996, viewH + 4f);
            ctx.Content.anchoredPosition = Vector2.zero;
            var hintTxt = Ui.Label(ctx.Content, "正在同步全服榜单…", 28, Pal.Hex("D6E6F4"),
                new Vector2(0f, -96f), new Vector2(720, 52), TextAnchor.MiddleCenter, Fonts.Bold, "loadingHint");
            var hintRt = hintTxt.rectTransform;
            hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 1f);

            BuildMyBar(ctx.MeSlot, ctx.Layer, RankService.BuildMyEntry(), -1, null, 0, false, true);
        }

        static void PopulateBoard(bool preserveScroll)
        {
            if (!Alive) return;
            var ctx = _ctx;
            if (preserveScroll && ctx.Content) _savedScroll = ctx.Content.anchoredPosition.y;

            ClearChildren(ctx.Stage);
            ClearChildren(ctx.StatusSlot);
            ClearChildren(ctx.Content);
            ClearChildren(ctx.MeSlot);

            var entries = ctx.Entries;
            int myRank = ctx.MyRank;

            float sp = Ui.Spare;
            float panelTopY = Ui.SafeTop + 664f + sp * 0.22f;

            // 1. 冠、亚、季军三座荣耀高台（先画 2、3 再画 1，中央冠军居中压场）
            int[] podiumOrder = { 1, 2, 0 };
            foreach (int idx in podiumOrder)
            {
                if (idx >= entries.Count)
                    BuildPodiumVacant(ctx.Stage, idx + 1, panelTopY, "虚位以待");
                else
                    BuildPodiumOne(ctx.Stage, ctx.Layer, entries[idx], idx + 1, panelTopY);
            }

            // 2. 顶部点赞福利 + 定位我 + 刷新状态栏
            int total = Mathf.Max(RankService.GetBoardTotal(_board), entries.Count);
            RenderStatusBar(total, myRank, entries.Count, false);

            // 3. 第 4 ~ 50 名奶油白圆角榜卡列表
            const float step = ListRowH + ListGap;
            int listCount = Mathf.Max(0, entries.Count - 3);
            float viewH = Mathf.Max(260f, ctx.View.rect.height);
            float totalH = Mathf.Max(viewH + 4f, listCount * step + 12f);
            ctx.Content.sizeDelta = new Vector2(996, totalH);

            for (int i = 3; i < entries.Count; i++)
            {
                int rk = i + 1;
                float cy = -(6f + (i - 3) * step + ListRowH * 0.5f);
                BuildListRow(ctx.Content, ctx.Layer, entries[i], rk, cy);
            }

            if (listCount == 0)
            {
                if (myRank < 0)
                {
                    var hintTxt = Ui.Label(ctx.Content, "榜单暂时连不上，请检查网络", 28, Pal.Hex("D6E6F4"),
                        new Vector2(0f, -72f), new Vector2(720, 48), TextAnchor.MiddleCenter, Fonts.Bold, "emptyHint");
                    var hintRt = hintTxt.rectTransform;
                    hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 1f);

                    var retryBtn = Ui.Btn(ctx.Content, "重新连接", new Vector2(240, 74), new Vector2(0f, -152f),
                        Pal.Gold, () => LoadBoard(true, true), 30, null, Pal.Hex("543008"));
                    retryBtn.anchorMin = retryBtn.anchorMax = new Vector2(0.5f, 1f);
                }
                else
                {
                    string hint = _board == RankService.BoardEscort && entries.Count == 0
                        ? "拦截补给榜虚位以待 · 挑战【外星补给】抢占首榜！"
                        : _board == RankService.BoardEndless && entries.Count == 0
                            ? $"本周无尽榜虚位以待 · 剩 {Meta.EndlessDaysLeftInWeek(Profile.TodayCst)} 天重置，速抢周榜头筹！"
                            : entries.Count == 0
                                ? "还没有乡亲上榜，快来拔得头筹！"
                                : "前 3 名已登荣耀高台，更多乡亲正在赶来";
                    var hintTxt = Ui.Label(ctx.Content, hint, 26, Pal.Hex("D6E6F4"),
                        new Vector2(0f, -88f), new Vector2(820, 52), TextAnchor.MiddleCenter, Fonts.Bold, "emptyHint");
                    var hintRt = hintTxt.rectTransform;
                    hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 1f);
                }
            }

            float maxScroll = Mathf.Max(0f, totalH - viewH);
            ctx.Content.anchoredPosition = new Vector2(0f, Mathf.Clamp(_savedScroll, 0f, maxScroll));

            // 4. 底部个人排名横幅 + 榜内微信授权 + 大光晕进度奖励宝箱
            FindChaseTarget(entries, myRank, out var prevEntry, out int others, out bool chasingTail);
            BuildMyBar(ctx.MeSlot, ctx.Layer, RankService.BuildMyEntry(), myRank, prevEntry, others, chasingTail, false);
        }

        static void FindChaseTarget(List<RankService.Entry> entries, int myRank,
            out RankService.Entry prevEntry, out int others, out bool chasingTail)
        {
            prevEntry = null;
            chasingTail = false;
            if (myRank > 1 && myRank - 2 >= 0 && myRank - 2 < entries.Count)
                prevEntry = entries[myRank - 2];
            else if ((myRank == 0 || myRank > entries.Count) && entries.Count > 0)
            {
                prevEntry = entries[entries.Count - 1];
                chasingTail = true;
            }
            others = 0;
            for (int i = 0; i < entries.Count; i++)
                if (!entries[i].IsMe) others++;
        }

        static void RenderStatusBar(int total, int myRank, int entryCount, bool loading)
        {
            if (!Alive || !_ctx.StatusSlot) return;
            var bar = _ctx.StatusSlot;
            ClearChildren(bar);

            Ui.Box(bar, new Vector2(968, StatusBarH), Vector2.zero, Pal.Hex("193652").A(0.84f), Art.RoundedSmall, "bg");

            bool likeDone = S.RankLikes >= Meta.RankLikesMax;
            string leftTxt;
            Color leftCol;
            if (loading)
            {
                leftTxt = "正在同步全服战绩…";
                leftCol = Pal.Hex("B8D6F0");
            }
            else if (!likeDone)
            {
                leftTxt = $"点赞领奖 {S.RankLikes}/{Meta.RankLikesMax} · 每次+10星钻 +200金币";
                leftCol = Pal.Hex("FFE896");
            }
            else
            {
                string totalPart = total > 0 ? $" · 全服 {total} 位乡亲" : "";
                leftTxt = $"今日点赞福利已领完 ({Meta.RankLikesMax}/{Meta.RankLikesMax}){totalPart}";
                leftCol = Pal.Hex("9CE8B4");
            }
            Ui.Label(bar, leftTxt, 22, leftCol, new Vector2(-150f, 0f), new Vector2(620, 36), TextAnchor.MiddleLeft, Fonts.Bold);

            // 玩家位于 4~50 名时展示「定位我」一键滚动定位按钮
            if (!loading && myRank >= 4 && myRank <= entryCount)
            {
                Ui.Btn(bar, "定位我", new Vector2(124, 56), new Vector2(272f, 0f), Pal.Hex("2D7CA8"), () =>
                {
                    ScrollToMyRow(myRank);
                }, 20);
            }

            // 右侧手动刷新按钮
            Ui.Btn(bar, "刷新", new Vector2(118, 56), new Vector2(410f, 0f), Pal.Hex("3B6D96"), () =>
            {
                Sfx.Play(Snd.Tap, 0.7f);
                LoadBoard(true, true);
            }, 20);
        }

        static void ScrollToMyRow(int myRank)
        {
            if (!Alive || !_ctx.Content || !_ctx.View || myRank < 4) return;
            const float step = ListRowH + ListGap;
            float viewH = Mathf.Max(260f, _ctx.View.rect.height);
            float totalH = _ctx.Content.sizeDelta.y;
            float targetY = (myRank - 4) * step - viewH * 0.35f;
            float clamped = Mathf.Clamp(targetY, 0f, Mathf.Max(0f, totalH - viewH));
            _savedScroll = clamped;
            float startY = _ctx.Content.anchoredPosition.y;
            Tween.Run(_ctx.Content, 0.22f, k =>
            {
                float e = 1f - (1f - k) * (1f - k);
                _ctx.Content.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, clamped, e));
            });
            var row = _ctx.Content.Find("row_" + myRank);
            if (row) Tween.Pop(row, 0.28f);
            Sfx.Play(Snd.Tap, 0.7f);
        }

        static void BuildPodiumOne(RectTransform stage, Transform layer, RankService.Entry e, int rank, float panelTopY)
        {
            bool isFirst = rank == 1;
            float x = rank == 1 ? 0f : rank == 2 ? -338f : 338f;
            Vector2 podSz = isFirst ? new Vector2(364, 244) : rank == 2 ? new Vector2(316, 206) : new Vector2(316, 192);
            float archSolidAtX = panelTopY + (isFirst ? 20f : 38f);
            float podBottomY = archSolidAtX + 24f;
            float podCenterY = podBottomY - podSz.y * 0.5f;

            var slot = Ui.Top(stage, x, podCenterY, podSz, "top" + rank);

            // 背后荣耀圣光环
            if (isFirst)
            {
                var halo = Ui.Box(slot, new Vector2(440, 440), new Vector2(0, 236), Pal.Hex("FFE27A").A(0.42f), Art.SoftDot, "halo");
                Tween.Run(halo, 999f, k =>
                {
                    float t = k * 999f;
                    halo.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 2.4f));
                    halo.color = Pal.Hex("FFE27A").A(0.34f + 0.10f * Mathf.Sin(t * 2.4f));
                });
            }
            else
            {
                Ui.Box(slot, new Vector2(300, 280), new Vector2(0, 186),
                    (rank == 2 ? Pal.Hex("A8D8FF") : Pal.Hex("FFD2A2")).A(0.28f), Art.SoftDot, "subHalo");
            }

            // 高台主体贴图
            var pod = Ui.Icon(slot, "ui/rank_podium_" + rank, podSz.x, Vector2.zero, "pedestal");
            pod.rectTransform.sizeDelta = podSz;
            pod.preserveAspect = false;

            // 大尺寸威武乡亲立绘
            float deckTopLocalY = podSz.y * 0.5f - 24f;
            var hd = Defs.Hero(e.Hero);
            float heroDraw = isFirst ? 342f : 284f;
            float standY = deckTopLocalY + heroDraw * 0.40f;
            bool framed = Art.Animated(hd.Art);
            if (framed && AnimMeta.Info.TryGetValue(hd.Art, out var meta))
            {
                float targetBody = isFirst ? 268f : 222f;
                heroDraw = targetBody / Mathf.Max(0.28f, meta.Body);
                standY = deckTopLocalY - heroDraw * (meta.Foot - 0.5f);
            }

            Ui.Box(slot, new Vector2(isFirst ? 204 : 172, 38), new Vector2(0, deckTopLocalY + 2f),
                new Color(0.08f, 0.04f, 0.02f, 0.36f), Art.GroundShadow, "shadow");

            var heroImg = Ui.Icon(slot, hd.Art, heroDraw, new Vector2(0, standY), "hero");
            if (framed)
            {
                string key = hd.Art;
                Art.Late(heroImg, key, () =>
                {
                    var fr = Art.Frames(key);
                    if (fr != null && fr.Length > 0 && heroImg) heroImg.sprite = fr[0];
                });
            }
            float bobPhase = rank * 1.1f;
            float baseHeroY = standY;
            Tween.Run(heroImg, 999f, k => heroImg.rectTransform.anchoredPosition = new Vector2(0, baseHeroY + 4f * Mathf.Sin(k * 999f * 2.3f + bobPhase)));

            // 头顶美术级雕花称号徽章
            var (titleTxt, titleTier) = Meta.HonorTitle(rank, e.Cleared, e.Power);
            float badgeY = deckTopLocalY + (isFirst ? 302f : 252f);
            BuildTitleBadge(slot, titleTxt, titleTier, new Vector2(0, badgeY), isFirst ? 0.98f : 0.90f);

            // 高台左上肩玩家微信头像金章（已授权头像时与右侧点赞金章对称，凸显上榜露脸荣誉感！）
            if (!string.IsNullOrEmpty(e.Avatar))
            {
                Vector2 avPos = new Vector2(-podSz.x * 0.5f + 44f, deckTopLocalY + 34f);
                BuildOrnateAvatar(slot, e.Hero, isFirst || rank == 2, avPos, isFirst ? 78f : 68f, e.Avatar);
            }

            // 高台左上压角金/银/铜展翼名次奖章
            float medalSz = isFirst ? 86f : 76f;
            Vector2 medalPos = new Vector2(-podSz.x * 0.5f + (isFirst ? 48f : 42f), podSz.y * 0.5f - (isFirst ? 60f : 56f));
            var medal = Ui.Icon(slot, "ui/rank_medal_" + rank, medalSz, medalPos, "medal");
            Color medalEdge = rank == 1 ? Pal.Hex("5C3204") : rank == 2 ? Pal.Hex("1A3554") : Pal.Hex("4A250E");
            Ui.GradOutlined(medal.transform, rank.ToString(), isFirst ? 36 : 31, Color.white, Pal.Hex("FFEFA8"),
                new Vector2(0, -1), new Vector2(70, 50), medalEdge, 2.6f);

            // 台面铭牌内的玩家昵称 + 成绩
            Color plaqueEdge = rank == 1 ? Pal.Hex("481014") : rank == 2 ? Pal.Hex("162A44") : Pal.Hex("3C1E0E");
            float textCenterX = 18f;
            float nameY = isFirst ? 12f : 10f;
            float scoreY = isFirst ? -32f : -28f;
            var podName = Ui.Outlined(slot, Truncate(e.Name, 7), isFirst ? 28 : 25, e.IsMe ? Pal.Hex("FFF284") : Color.white,
                new Vector2(textCenterX, nameY), new Vector2(podSz.x - 84f, 40), plaqueEdge, 2.2f);
            WxProfile.ApplyFont(podName);
            Ui.GradOutlined(slot, ScoreLabel(e), isFirst ? 30 : 26, Color.white, Pal.Hex("FFE68E"),
                new Vector2(textCenterX, scoreY), new Vector2(podSz.x - 44f, 44), plaqueEdge, 2.6f);

            // 点击高台或乡亲查看该名强者的出战阵容名片（右缘主动退让出右侧点赞金章，杜绝按钮叠撞）
            float likeW = isFirst ? 92f : 84f;
            float hitW = Mathf.Max(140f, podSz.x - likeW - 12f);
            var inspectHit = Ui.Box(slot, new Vector2(hitW, podSz.y + 220f), new Vector2(-likeW * 0.5f, 104f), new Color(0, 0, 0, 0), Art.White, "inspectHit");
            inspectHit.raycastTarget = true;
            Ui.Tap(inspectHit, () => ShowPlayerCard(layer, e, rank), slot, false);

            // 高台右上侧立体金圆点赞钮 + 点赞数字
            Vector2 likePos = new Vector2(podSz.x * 0.5f - 40f, deckTopLocalY + 34f);
            BuildLikeBtn(slot, e, likePos, isFirst ? 76f : 68f, true);
        }

        static void BuildPodiumVacant(RectTransform stage, int rank, float panelTopY, string label)
        {
            bool isFirst = rank == 1;
            float x = rank == 1 ? 0f : rank == 2 ? -338f : 338f;
            Vector2 podSz = isFirst ? new Vector2(364, 244) : rank == 2 ? new Vector2(316, 206) : new Vector2(316, 192);
            float archSolidAtX = panelTopY + (isFirst ? 20f : 38f);
            float podBottomY = archSolidAtX + 24f;
            float podCenterY = podBottomY - podSz.y * 0.5f;

            var slot = Ui.Top(stage, x, podCenterY, podSz, "top" + rank);
            var pod = Ui.Icon(slot, "ui/rank_podium_" + rank, podSz.x, Vector2.zero, "pedestal");
            pod.rectTransform.sizeDelta = podSz;
            pod.preserveAspect = false;
            pod.color = new Color(1f, 1f, 1f, 0.42f);

            Color plaqueEdge = rank == 1 ? Pal.Hex("481014") : rank == 2 ? Pal.Hex("162A44") : Pal.Hex("3C1E0E");
            Ui.Outlined(slot, label, isFirst ? 28 : 24, new Color(1f, 1f, 1f, 0.78f),
                new Vector2(18f, isFirst ? -4f : -2f), new Vector2(podSz.x - 84f, 44), plaqueEdge, 2.0f);
        }

        static void BuildListRow(RectTransform parent, Transform layer, RankService.Entry e, int rank, float cy)
        {
            var row = Ui.Rect(parent, "row_" + rank);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(968, ListRowH);
            row.anchoredPosition = new Vector2(0f, cy);

            string rowSkin = e.IsMe ? "rank_row_me" : "rank_row";
            var bg = Ui.Skin(row, rowSkin, new Vector2(968, ListRowH), Vector2.zero, 1f, null, "card");
            Ui.Tap(bg, () => ShowPlayerCard(layer, e, rank), row, false);

            // 1) 左侧立体金黄双色渐变大名次
            if (rank <= 6)
            {
                Ui.GradOutlined(row, rank.ToString(), 52, Pal.Hex("FFF699"), Pal.Hex("F2AD24"),
                    new Vector2(-412f, 2f), new Vector2(112, 80), Pal.Hex("543208"), 3.2f);
            }
            else
            {
                Ui.GradOutlined(row, rank.ToString(), rank >= 100 ? 40 : 48, Color.white, Pal.Hex("EAE0CE"),
                    new Vector2(-412f, 2f), new Vector2(112, 76), Pal.Hex("4E4236"), 2.8f);
            }

            // 2) 手绘宝剑雕花头像框
            BuildOrnateAvatar(row, e.Hero, rank <= 6 || e.Cleared >= 36, new Vector2(-288f, 2f), 116f, e.Avatar);

            // 3) 冰白粗体昵称（「我」高亮标记）+ 雕花称号徽章
            string nameDisp = Truncate(e.Name, 8) + (e.IsMe ? " <color=#FFE074>(我)</color>" : "");
            var rowName = Ui.Label(row, nameDisp, 29, Pal.Cream,
                new Vector2(-58f, 30f), new Vector2(316, 42), TextAnchor.MiddleLeft, Fonts.Heavy, "name");
            WxProfile.ApplyFont(rowName);

            var (titleTxt, titleTier) = Meta.HonorTitle(rank, e.Cleared, e.Power);
            BuildTitleBadge(row, titleTxt, titleTier, new Vector2(-114f, -22f), 0.90f);

            // 4) 中右醒目单一主成绩大字
            Ui.Label(row, ScoreLabel(e), (_board == RankService.BoardEscort || _board == RankService.BoardEndless) ? 28 : 34, Pal.Champagne,
                new Vector2(204f, 2f), new Vector2(256, 52), TextAnchor.MiddleCenter, Fonts.Heavy, "score");

            // 5) 最右侧金色点赞勋章 + 获赞数
            BuildLikeBtn(row, e, new Vector2(404f, 10f), 74f, false);
        }

        static void BuildMyBar(RectTransform meSlot, Transform layer, RankService.Entry me, int myRank,
            RankService.Entry prev, int others, bool chasingTail, bool loading)
        {
            ClearChildren(meSlot);
            WxProfile.Hide();

            Ui.Skin(meSlot, "rank_row_me", new Vector2(968, MeRowH), Vector2.zero, 1f, null, "meBg");

            // 左侧我的排名
            if (myRank >= 1 && myRank <= 3)
            {
                var m = Ui.Icon(meSlot, "ui/rank_medal_" + myRank, 82, new Vector2(-412f, 2f), "myMedal");
                Ui.GradOutlined(m.transform, myRank.ToString(), 32, Color.white, Pal.Hex("FFEFA8"),
                    new Vector2(0, -1), new Vector2(64, 46), Pal.Hex("4E2A06"), 2.4f);
            }
            else if (myRank == 0 && !loading)
            {
                Ui.GradOutlined(meSlot, "未上榜", 26, Pal.Hex("FFF699"), Pal.Hex("F2AD24"),
                    new Vector2(-412f, 2f), new Vector2(120, 66), Pal.Hex("543208"), 2.4f);
            }
            else if (myRank <= 0)
            {
                Ui.GradOutlined(meSlot, "—", 46, Pal.Hex("FFF699"), Pal.Hex("F2AD24"),
                    new Vector2(-412f, 2f), new Vector2(114, 72), Pal.Hex("543208"), 3.0f);
            }
            else
            {
                string rkStr = myRank > 999 ? "999+" : myRank.ToString();
                Ui.GradOutlined(meSlot, rkStr, myRank >= 100 ? 36 : 46, Pal.Hex("FFF699"), Pal.Hex("F2AD24"),
                    new Vector2(-412f, 2f), new Vector2(114, 72), Pal.Hex("543208"), 3.0f);
            }

            // 个人头像框
            var av = Ui.Rect(meSlot, "myAvatar");
            av.anchoredPosition = new Vector2(-288f, 2f);
            av.sizeDelta = new Vector2(114, 114);
            var mask = Ui.Rect(av, "mask");
            mask.sizeDelta = new Vector2(74, 78);
            mask.anchoredPosition = new Vector2(0f, -4f);
            mask.gameObject.AddComponent<RectMask2D>();
            Ui.Box(mask, new Vector2(82, 86), Vector2.zero, Pal.Hex("234466"), Art.White);
            var myFace = Ui.Icon(mask, Meta.LordPortrait(S), 116, new Vector2(0, -12));
            Avatars.Fill(myFace, mask, me.Avatar);
            Ui.Icon(av, "ui/rank_av_gold", 116, Vector2.zero, "frame");

            // 中部醒目个人进度 + 追赶目标
            string myMain = ScoreLabel(me);
            bool needAuth = !WxProfile.HasNick;
            float mainW = needAuth ? 290f : 430f;
            float mainX = needAuth ? -66f : 4f;
            Ui.Label(meSlot, myMain, (_board == RankService.BoardEscort || _board == RankService.BoardEndless) ? 28 : 34, Pal.Champagne,
                new Vector2(mainX, 20f), new Vector2(mainW, 46), TextAnchor.MiddleLeft, Fonts.Heavy);

            string chaseTxt;
            if (loading)
                chaseTxt = "正在同步你的最新全服排名…";
            else if (myRank < 0)
                chaseTxt = "榜单暂时连不上 · 本地进度已保留";
            else if (_board == RankService.BoardEscort && me.EscortPorters <= 0)
                chaseTxt = "挑战【外星补给】截获挑担即可上榜";
            else if (_board == RankService.BoardEndless && me.EndlessWave <= 0)
                chaseTxt = $"挑战【无尽守卫】即可冲本周榜（剩 {Meta.EndlessDaysLeftInWeek(Profile.TodayCst)} 天重置）";
            else if (myRank == 1 && others > 0)
                chaseTxt = $"{Truncate(me.Name, 7)} · 全服第一魁首";
            else if (myRank == 1)
                chaseTxt = me.Cleared > 0 ? "榜上暂仅你一人，快来邀好友一战" : "通关主线后，才算真正的魁首";
            else if (prev != null)
            {
                string goal = chasingTail ? $"冲进前{Mathf.Max(1, others + 1)}名" : $"升至第{myRank - 1}名";
                if (_board == RankService.BoardPower)
                    chaseTxt = $"差 {Ui.Num(Mathf.Max(1, prev.Power - me.Power + 1))} 战力{goal}";
                else if (_board == RankService.BoardEscort)
                {
                    int prevScore = prev.EscortPorters > 0 ? Mathf.Max(1, prev.EscortStage) * 1000 + prev.EscortPorters : 0;
                    int myScore = me.EscortPorters > 0 ? Mathf.Max(1, me.EscortStage) * 1000 + me.EscortPorters : 0;
                    chaseTxt = myScore < prevScore && me.EscortStage < prev.EscortStage
                        ? $"挑战第{prev.EscortStage}关外星补给{goal}"
                        : $"多截 {Mathf.Max(1, prev.EscortPorters - me.EscortPorters + 1)} 担{goal}";
                }
                else if (_board == RankService.BoardEndless)
                {
                    chaseTxt = me.EndlessWave < prev.EndlessWave
                        ? $"多守 {Mathf.Max(1, prev.EndlessWave - me.EndlessWave)} 波{goal}"
                        : $"多击退 {Mathf.Max(1, prev.EndlessKills - me.EndlessKills + 1)} 敌{goal}";
                }
                else
                    chaseTxt = me.Cleared < prev.Cleared
                        ? $"再闯 {Mathf.Max(1, prev.Cleared - me.Cleared)} 关{goal}"
                        : $"再夺 {Mathf.Max(1, prev.Stars - me.Stars + 1)} 星{goal}";
            }
            else
                chaseTxt = WxProfile.HasNick ? Truncate(me.Name, 8) : (DouyinBridge.IsDouyin ? "点右侧「授权头像」展示抖音名片" : "点右侧「授权头像」展示微信名片");

            var chase = Ui.Label(meSlot, chaseTxt, 22, Pal.Hex("B8D2EC"),
                new Vector2(20f, -24f), new Vector2(468, 32), TextAnchor.MiddleLeft, Fonts.Bold);
            if (WxProfile.HasNick) WxProfile.ApplyFont(chase);

            // 点击左侧头像/进度区查看自己的名片与获赞数
            var selfHit = Ui.Box(meSlot, new Vector2(needAuth ? 520f : 690f, MeRowH - 12f),
                new Vector2(needAuth ? -210f : -125f, 0f), new Color(0, 0, 0, 0), Art.White, "selfHit");
            selfHit.raycastTarget = true;
            Ui.Tap(selfHit, () => ShowPlayerCard(layer, me, myRank > 0 ? myRank : 0), null, false);

            // 未授权微信昵称/头像时，在榜内直接给出「授权头像」按钮（复用 OverlayWatcher 自动避让子弹窗）
            if (needAuth && Alive)
            {
                RectTransform authRt = null;
                void HandleWxAuth(string n, string a, string err)
                {
                    void Done()
                    {
                        RankService.InvalidateCache();
                        if (Alive)
                            LoadBoard(true, false);
                        else
                            RankService.SubmitIfChanged(true);
                    }
                    if (WxProfile.Take(n, a, err, () =>
                    {
                        if (Alive && authRt) WxProfile.Attach(_ctx.Root, authRt, HandleWxAuth);
                    }, (n2, a2) =>
                    {
                        if (WxProfile.Take(n2, a2, "", null)) Done();
                    }))
                    {
                        Done();
                    }
                }

                Action<DouyinBridge.WxUserPayload> onDyOk = u =>
                {
                    RankService.ApplyWeChatUser(u);
                    if (Alive) LoadBoard(true, false);
                };
                Action<string> onDyFail = err => Ui.Toast("授权已取消或暂不可用", 200);
                authRt = Ui.Btn(meSlot, "授权头像", new Vector2(166, 58), new Vector2(174f, 18f), Pal.Hex("2F89C8"), () =>
                {
                    if (!Alive) return;
                    if (DouyinBridge.IsDouyin)
                        DouyinBridge.RequestDouyinUserProfile(onDyOk, onDyFail);
                    else
                        WxProfile.RequestFromTap(_ctx.Root, authRt, HandleWxAuth);
                }, 23);
                if (DouyinBridge.IsDouyin)
                    DouyinBridge.BindDouyinUserProfileGesture(authRt, onDyOk, onDyFail);
                else if (WxProfile.CanAsk)
                    WxProfile.Attach(_ctx.Root, authRt, HandleWxAuth);
            }

            // 右侧大范围暖金放射光晕 + 发光宝箱【进度奖励】
            var chestSlot = Ui.Rect(meSlot, "rewardBtn");
            chestSlot.anchoredPosition = new Vector2(368f, 4f);
            chestSlot.sizeDelta = new Vector2(172, 130);

            int readyCnt = Meta.RankAllRewardBadge(S);
            var outerGlow = Ui.Box(chestSlot, new Vector2(196, 152), new Vector2(0, 6),
                Pal.Hex("FFA822").A(readyCnt > 0 ? 0.56f : 0.34f), Art.SoftDot, "outerGlow");
            Ui.Box(chestSlot, new Vector2(124, 112), new Vector2(0, 12), Pal.Hex("FFF2A6").A(0.42f), Art.SoftDot, "innerGlow");
            var chestIc = Ui.Icon(chestSlot, "ic_rank_chest", 98, new Vector2(0, 14), "chest");
            Ui.GradOutlined(chestSlot, "进度奖励", 25, Color.white, Pal.Hex("FFEBA4"),
                new Vector2(0, -40), new Vector2(160, 36), Pal.Hex("4A2806"), 2.4f);

            if (readyCnt > 0)
            {
                MetaUi.Dot(chestSlot, new Vector2(42, 44));
                Tween.Run(chestIc, 999f, k =>
                {
                    float t = k * 999f;
                    chestIc.rectTransform.localRotation = Quaternion.Euler(0, 0, 6.5f * Mathf.Sin(t * 5.8f));
                    outerGlow.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * 4.2f));
                });
            }
            var chestHit = Ui.Box(chestSlot, new Vector2(172, 130), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
            chestHit.raycastTarget = true;
            Ui.Tap(chestHit, () => ShowProgressRewards(layer, _board == RankService.BoardPower ? 1 : 0, RefreshMyBarOnly), chestSlot);
        }

        static void RenderBottomTabs()
        {
            if (!Alive || !_ctx.TabBar) return;
            var bar = _ctx.TabBar;
            ClearChildren(bar);

            float halfH = TabBarH * 0.5f;
            float extDown = Ui.SafeBottom + 48f;
            var under = Ui.Box(bar, new Vector2(1280, TabBarH + extDown), new Vector2(0, -extDown * 0.5f), Pal.Hex("234360"), Art.White, "bg");
            under.raycastTarget = true;

            // 顶沿冷铁铆钉锯齿压边
            Ui.Box(bar, new Vector2(1280, 7), new Vector2(0, halfH - 3.5f), Pal.Hex("3E688E"), Art.White);
            Ui.Box(bar, new Vector2(1280, 3), new Vector2(0, halfH + 0.5f), Pal.Hex("14283C"), Art.White);
            for (int i = 0; i < 24; i++)
            {
                var cog = Ui.Box(bar, new Vector2(12, 12), new Vector2((i - 11.5f) * 48f, halfH - 3.5f), Pal.Hex("3E688E"), Art.RoundedSmall);
                cog.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }

            // 左下 3D 圆角青蓝左箭头返回键
            var back = Ui.Icon(bar, "ui/forge_back", 132, new Vector2(-436f, -2f), "back");
            Ui.Tap(back, () =>
            {
                Sfx.Play(Snd.Close, 0.6f);
                WxProfile.Hide();
                var layer = _ctx != null ? _ctx.Layer : null;
                var onClose = _ctx != null ? _ctx.OnClose : null;
                _ctx = null;
                if (layer)
                {
                    var m = layer.Find("modal_rank");
                    if (m) UnityEngine.Object.Destroy(m.gameObject);
                }
                onClose?.Invoke();
            }, back.transform, true);

            // 实装四榜：主线榜 / 战力榜 / 拦截补给榜 / 无尽周榜（对称均匀排布，零重叠）
            (string Name, string Icon, int Id)[] tabs =
            {
                ("主线榜", "ic_rank_stage",  RankService.BoardStage),
                ("战力榜", "ic_rank_power",  RankService.BoardPower),
                ("拦截补给榜", "ic_rank_escort", RankService.BoardEscort),
                ("无尽周榜", "ic_crown",     RankService.BoardEndless),
            };

            float[] xs = { -214f, -6f, 202f, 410f };
            for (int i = 0; i < tabs.Length; i++)
            {
                var tb = tabs[i];
                bool on = _board == tb.Id;
                var slot = Ui.Rect(bar, "tab_" + i);
                slot.anchoredPosition = new Vector2(xs[i], 0f);
                slot.sizeDelta = new Vector2(200, TabBarH);

                var hit = Ui.Box(slot, new Vector2(200, TabBarH), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
                hit.raycastTarget = true;

                if (on)
                {
                    Ui.Box(slot, new Vector2(178, 126), new Vector2(0, 12), Pal.Hex("68D4FF").A(0.28f), Art.SoftDot, "glow");
                    Ui.Icon(slot, "ui/forge_tab_on", 110, new Vector2(0, 15), "plate");
                }
                else
                {
                    var offPlate = Ui.Icon(slot, "ui/forge_tab_off", 96, new Vector2(0, 15), "plate");
                    offPlate.color = new Color(0.76f, 0.86f, 0.96f, 0.86f);
                }

                var ic = Ui.Icon(slot, tb.Icon, on ? 76 : 62, new Vector2(0, on ? 19 : 16), "icon");
                if (!on) ic.color = new Color(0.82f, 0.91f, 1f, 0.90f);

                if (on)
                {
                    Ui.GradOutlined(slot, tb.Name, 26, Color.white, Pal.Hex("FFE98E"),
                        new Vector2(0, -46), new Vector2(188, 36), Pal.Hex("0E2034"), 2.2f);
                }
                else
                {
                    Ui.Outlined(slot, tb.Name, 23, Pal.Hex("B8D0E8"), new Vector2(0, -46), new Vector2(188, 34), Pal.Hex("0F2032"), 1.6f);
                }

                int targetBoard = tb.Id;
                Ui.Tap(hit, () =>
                {
                    if (_board == targetBoard)
                    {
                        if (Alive && _ctx.MyRank < 0) LoadBoard(true, true);
                        return;
                    }
                    Sfx.Play(Snd.Swap);
                    _board = targetBoard;
                    _savedScroll = 0f;
                    RenderHeader();
                    RenderBottomTabs();
                    LoadBoard(false, false);
                }, slot, true);
            }
        }

        static void ShareCurrentRank()
        {
            Sfx.Play(Snd.Tap, 0.7f);
            int rk = Alive ? _ctx.MyRank : 0;
            string rkTxt = rk > 0 ? $"名列全服第 {rk} 名" : "正在幸福村冲榜";
            string title;
            if (_board == RankService.BoardPower)
                title = $"我在《村口大战外星人》战力榜{rkTxt}（总战力 {Ui.Num(Meta.TeamPower(S))}），敢来一较高下吗？";
            else if (_board == RankService.BoardEscort)
                title = S.BestEscortPorters > 0
                    ? $"我在《村口大战外星人》拦截补给榜{rkTxt}（第{Mathf.Max(1, S.BestEscortStage)}关截获{S.BestEscortPorters}担），快来抢外星补给！"
                    : "《村口大战外星人》外星补给拦截补给榜火热开启，快来一起截获外星补给！";
            else if (_board == RankService.BoardEndless)
                title = S.EndlessBestWave > 0
                    ? $"我在《村口大战外星人》无尽守卫周榜{rkTxt}（守住第{S.EndlessBestWave}波·击退{S.EndlessBestKills}敌），敢来破纪录吗？"
                    : "《村口大战外星人》无尽守卫每周周榜火热开战，快来一决高低！";
            else
                title = S.Cleared > 0
                    ? $"我在《村口大战外星人》主线榜{rkTxt}（已闯过第{S.Cleared}关），你能超我吗？"
                    : "村口乡亲集结！《村口大战外星人》百关村口塔防等你来破阵！";
            WxProfile.ShareRank(title);
        }

        static void BuildTitleBadge(Transform parent, string title, int tier, Vector2 pos, float scale = 1f)
        {
            var b = Ui.Rect(parent, "titleBadge");
            b.anchoredPosition = pos;
            float w = Mathf.Clamp(title.Length * 30f + 118f, 224f, 268f);
            b.sizeDelta = new Vector2(w, 68f);
            b.localScale = Vector3.one * scale;
            string skin = "rank_badge_" + Mathf.Clamp(tier, 1, 4);
            Ui.Skin(b, skin, new Vector2(w, 68f), Vector2.zero, 68f / 84f);

            Color edge = tier == 1 ? Pal.Hex("5A1408") : tier == 2 ? Pal.Hex("2E1254") : tier == 3 ? Pal.Hex("0E3050") : Pal.Hex("123C22");
            Color bot = tier == 1 ? Pal.Hex("FFE27A") : tier == 2 ? Pal.Hex("F6D8FF") : tier == 3 ? Pal.Hex("CAFAFF") : Pal.Hex("E2FFB8");
            Ui.GradOutlined(b, title, 23, Color.white, bot, new Vector2(2f, 1f), new Vector2(w - 64f, 44), edge, 2.2f);
        }

        static void BuildOrnateAvatar(Transform parent, HeroId h, bool gold, Vector2 pos, float sz, string photo = null)
        {
            var box = Ui.Rect(parent, "avatar");
            box.anchoredPosition = pos;
            box.sizeDelta = new Vector2(sz, sz);

            float innerW = sz * (gold ? 0.61f : 0.65f);
            float innerH = sz * 0.65f;
            var mask = Ui.Rect(box, "mask");
            mask.sizeDelta = new Vector2(innerW, innerH);
            mask.anchoredPosition = new Vector2(gold ? 0f : -sz * 0.022f, -sz * (gold ? 0.036f : 0.018f));
            mask.gameObject.AddComponent<RectMask2D>();
            Ui.Box(mask, new Vector2(innerW + 6f, innerH + 6f), Vector2.zero,
                gold ? Pal.Hex("2C4E72") : Pal.Hex("24486A"), Art.White, "bg");

            var d = Defs.Hero(h);
            var face = Ui.Icon(mask, d.Art, innerH * 0.98f, new Vector2(0, -innerH * 0.01f));
            Avatars.Fill(face, mask, photo);

            Ui.Icon(box, gold ? "ui/rank_av_gold" : "ui/rank_av_azure", sz, Vector2.zero, "frame");
        }

        static void BuildLikeBtn(Transform parent, RankService.Entry e, Vector2 pos, float sz, bool onPodium)
        {
            bool liked = !e.IsMe && RankService.HasLikedToday(e.Id);
            var wrap = Ui.Rect(parent, "like");
            wrap.anchoredPosition = pos;
            wrap.sizeDelta = new Vector2(sz + 24f, sz + 36f);

            var ic = Ui.Icon(wrap, "ic_rank_like", sz, new Vector2(0, 10f), "thumb");
            if (liked) ic.color = new Color(1f, 0.94f, 0.78f, 0.80f);
            else if (e.IsMe) ic.color = new Color(1f, 0.96f, 0.82f, 0.92f);

            if (onPodium)
            {
                Ui.Outlined(wrap, e.Likes.ToString(), 22, Color.white,
                    new Vector2(0, -sz * 0.43f), new Vector2(124, 30), Pal.Hex("2E1808"), 2.0f);
            }
            else
            {
                Color cntFg = liked ? Pal.Hex("C46A10") : Pal.Hex("5A4A3A");
                Ui.Label(wrap, e.Likes.ToString(), 22, cntFg,
                    new Vector2(0, -sz * 0.42f), new Vector2(120, 30), TextAnchor.MiddleCenter, Fonts.Heavy);
            }

            var hit = Ui.Box(wrap, new Vector2(sz + 24f, sz + 36f), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
            hit.raycastTarget = true;
            Ui.Tap(hit, () =>
            {
                HandleLikeTap(e, wrap, null);
            }, wrap);
        }

        static void HandleLikeTap(RankService.Entry e, Transform popTarget, Action afterUi)
        {
            var res = RankService.TryLike(e, out var got, _ =>
            {
                if (Alive) ReRenderInPlace();
            });
            if (res == RankService.LikeResult.SelfNotAllowed)
            {
                Sfx.Play(Snd.Tap, 0.6f);
                Ui.Toast($"你已收获 {e.Likes} 次乡亲点赞！给其他乡亲点赞可领每日福利", 220f);
                return;
            }
            if (res != RankService.LikeResult.Ok)
            {
                Ui.Toast("今日已为该乡亲点过赞啦", 220f);
                return;
            }
            Sfx.Play(Snd.Coin);
            if (popTarget) Tween.Pop(popTarget, 0.28f);
            if (got != null && got.Count > 0)
                Ui.Toast($"点赞成功！星钻 +10 · 金币 +200（今日 {S.RankLikes}/{Meta.RankLikesMax}）", 260f);
            else
                Ui.Toast("点赞成功！人气 +1", 260f);

            // 原地刷新榜面数据（不销毁 modal_rank，不改变弹窗层级，不丢滚动位置）
            ReRenderInPlace();
            afterUi?.Invoke();
        }

        // ---------------- 排行榜【进度奖励】双页签里程碑弹窗（主线冲榜 + 战力冲榜） ----------------

        public static void ShowProgressRewards(Transform layer, Action changed = null) =>
            ShowProgressRewards(layer, _board == RankService.BoardPower ? 1 : 0, changed);

        public static void ShowProgressRewards(Transform layer, int tab, Action changed = null)
        {
            bool powerTab = tab == 1;
            float ph = Mathf.Min(1420f, Ui.Height - Ui.SafeTop - 210f);
            MetaUi.Modal(layer, "rankRewards", "冲榜进度奖励", new Vector2(940, ph), out var p, Pal.Hex("C8861C"));
            float top = ph * 0.5f;

            // 顶部双页签：主线冲榜 / 战力冲榜
            int stageBadge = Meta.RankRewardBadge(S);
            int powerBadge = Meta.PowerRewardBadge(S);
            var tabStage = Ui.Btn(p, "主线冲榜", new Vector2(418, 68), new Vector2(-218f, top - 92f),
                !powerTab ? Pal.Gold : Pal.Hex("3B5B78"), () =>
                {
                    if (!powerTab) return;
                    Sfx.Play(Snd.Swap, 0.7f);
                    ShowProgressRewards(layer, 0, changed);
                }, 28, null, !powerTab ? Pal.Hex("543008") : (Color?)null);
            if (stageBadge > 0) MetaUi.Dot(tabStage, new Vector2(182, 24));

            var tabPower = Ui.Btn(p, "战力冲榜", new Vector2(418, 68), new Vector2(218f, top - 92f),
                powerTab ? Pal.Gold : Pal.Hex("3B5B78"), () =>
                {
                    if (powerTab) return;
                    Sfx.Play(Snd.Swap, 0.7f);
                    ShowProgressRewards(layer, 1, changed);
                }, 28, null, powerTab ? Pal.Hex("543008") : (Color?)null);
            if (powerBadge > 0) MetaUi.Dot(tabPower, new Vector2(182, 24));

            int curPower = Meta.TeamPower(S);
            int ready = powerTab ? powerBadge : stageBadge;

            Ui.Skin(p, "dark", new Vector2(868, 124), new Vector2(0, top - 202f), 1f);
            string headVal = powerTab ? $"当前战力：{Ui.Num(curPower)}" : $"当前通关：第 {S.Cleared} 关";
            string headSub = powerTab ? "提升战力达成档位即可领取海量星钻与养成珍材" : "突破主线关口即可领取丰厚星钻、大喇叭券与破译扳手";
            Ui.GradOutlined(p, headVal, 34, Color.white, Pal.Hex("FFE27A"),
                new Vector2(-150f, top - 182f), new Vector2(480, 46), Pal.Ink, 2.2f, TextAnchor.MiddleLeft);
            Ui.Label(p, headSub, 22, Pal.Hex("C6DCF0"),
                new Vector2(-110f, top - 224f), new Vector2(560, 34), TextAnchor.MiddleLeft, Fonts.Bold);

            if (ready > 0)
            {
                var claimAll = Ui.Btn(p, "一键全领", new Vector2(228, 76), new Vector2(296f, top - 202f), Pal.Gold, () =>
                {
                    var items = powerTab ? Meta.ClaimAllPowerMilestones(S) : Meta.ClaimAllRankMilestones(S);
                    if (items.Count == 0) return;
                    Profile.Save();
                    Sfx.Play(Snd.Coin);
                    changed?.Invoke();
                    ShowProgressRewards(layer, tab, changed);
                    MetaUi.ShowRewards(layer, powerTab ? "战力冲榜大奖" : "主线冲榜大奖", items);
                }, 30, null, Pal.Hex("543008"));
                MetaUi.Dot(claimAll, new Vector2(96, 30));
            }

            float viewH = ph - 346f;
            float viewCenterY = top - 282f - viewH * 0.5f;
            Ui.Skin(p, "modal_well", new Vector2(884, viewH + 16f), new Vector2(0, viewCenterY), 1f);
            var view = Ui.Rect(p, "view");
            view.sizeDelta = new Vector2(868, viewH);
            view.anchoredPosition = new Vector2(0, viewCenterY);
            view.gameObject.AddComponent<RectMask2D>();
            Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "hit");

            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            const float rowH = 138f;
            int count = powerTab ? Meta.PowerMilestones.Length : Meta.RankMilestones.Length;
            float totalH = Mathf.Max(viewH + 4f, count * rowH + 16f);
            content.sizeDelta = new Vector2(868, totalH);

            int firstFocus = 0;
            for (int i = 0; i < count; i++)
            {
                bool got = powerTab ? Meta.PowerMilestoneGot(S, i) : Meta.RankMilestoneGot(S, i);
                if (!got) { firstFocus = i; break; }
            }

            for (int i = 0; i < count; i++)
            {
                bool got = powerTab ? Meta.PowerMilestoneGot(S, i) : Meta.RankMilestoneGot(S, i);
                bool can = powerTab ? Meta.CanClaimPowerMilestone(S, i) : Meta.CanClaimRankMilestone(S, i);
                Item[] itemsDef = powerTab ? Meta.PowerMilestones[i].Items : Meta.RankMilestones[i].Items;
                string titleStr = powerTab
                    ? $"战力达 {Ui.Num(Meta.PowerMilestones[i].Power)} · {Meta.PowerMilestones[i].Name}"
                    : $"通关第 {Meta.RankMilestones[i].Stage} 关 · {Meta.RankMilestones[i].Name}";
                float frac = powerTab
                    ? Mathf.Clamp01(curPower / (float)Mathf.Max(1, Meta.PowerMilestones[i].Power))
                    : Mathf.Clamp01(S.Cleared / (float)Mathf.Max(1, Meta.RankMilestones[i].Stage));
                string barStr = powerTab
                    ? $"{Ui.Num(Mathf.Min(curPower, Meta.PowerMilestones[i].Power))}/{Ui.Num(Meta.PowerMilestones[i].Power)}"
                    : $"{Mathf.Min(S.Cleared, Meta.RankMilestones[i].Stage)}/{Meta.RankMilestones[i].Stage}";
                string lockTip = powerTab
                    ? $"总战力达到 {Ui.Num(Meta.PowerMilestones[i].Power)} 即可领取"
                    : $"通关第 {Meta.RankMilestones[i].Stage} 关即可领取";
                string rewardTitle = powerTab
                    ? $"战力 {Ui.Num(Meta.PowerMilestones[i].Power)} 冲榜奖励"
                    : $"通关第{Meta.RankMilestones[i].Stage}关奖励";

                float ry = -(8f + i * rowH + rowH * 0.5f);
                var r = Ui.Rect(content, "ms_" + i);
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                r.sizeDelta = new Vector2(852, 128);
                r.anchoredPosition = new Vector2(0, ry);
                Ui.Skin(r, can ? "row_claim" : got ? "row_done" : "row", new Vector2(852, 128), Vector2.zero, 1f);

                for (int k = 0; k < itemsDef.Length; k++)
                {
                    var tl = MetaUi.ItemTile(r, itemsDef[k], new Vector2(-362f + k * 98f, 1f), 90f, false, layer);
                    if (got) foreach (var img in tl.GetComponentsInChildren<Image>()) img.color = img.color.Mul(0.82f);
                }

                float textLeft = -362f + itemsDef.Length * 98f - 28f;
                float midW = 224f - textLeft;
                float midCx = textLeft + midW * 0.5f;
                Ui.Label(r, titleStr, 26, got ? Pal.Hex("8A8276") : Pal.Hex("443322"),
                    new Vector2(midCx, 22f), new Vector2(midW, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
                MetaUi.Bar(r, new Vector2(midCx, -22f), new Vector2(midW, 24f), frac, can || got ? Pal.Hex("58C2EE") : Pal.Green, barStr);

                int idx = i;
                if (got)
                {
                    const float mark = 40f, gap = 16f, wordW = 112f;
                    float left = 326f - (mark + gap + wordW) * 0.5f;
                    MetaUi.Check(r, new Vector2(left + mark * 0.5f, 0f), mark - 6f);
                    var done = Ui.Label(r, "已领取", 26, Pal.Hex("8A8276"),
                        new Vector2(left + mark + gap + wordW * 0.5f, 0f), new Vector2(wordW, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
                    done.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                else if (can)
                {
                    var btn = Ui.Btn(r, "领取", new Vector2(168, 76), new Vector2(326f, 0f), Pal.Gold, () =>
                    {
                        var items = powerTab ? Meta.ClaimPowerMilestone(S, idx) : Meta.ClaimRankMilestone(S, idx);
                        if (items.Count == 0) return;
                        Profile.Save();
                        Sfx.Play(Snd.Coin);
                        changed?.Invoke();
                        ShowProgressRewards(layer, tab, changed);
                        MetaUi.ShowRewards(layer, rewardTitle, items);
                    }, 30, null, Pal.Hex("543008"));
                    MetaUi.Dot(btn, new Vector2(72, 28));
                }
                else
                {
                    Ui.Btn(r, "未达成", new Vector2(168, 74), new Vector2(326f, 0f), Pal.Slate,
                        () => Ui.Toast(lockTip, 220f), 28);
                }
            }

            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(firstFocus * rowH - 60f, 0f, Mathf.Max(0f, totalH - viewH)));
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40f;
        }

        // ---------------- 榜单强者阵容名片检视 ----------------

        static void ShowPlayerCard(Transform layer, RankService.Entry e, int rank)
        {
            MetaUi.Modal(layer, "rankPlayer", e.IsMe ? "我的幸福村名片" : "乡亲名片", new Vector2(880, 880), out var p, Pal.Hex("2B6E9A"));

            Ui.Skin(p, "dark", new Vector2(804, 222), new Vector2(0, 220f), 1f);
            BuildOrnateAvatar(p, e.Hero, (rank > 0 && rank <= 6) || e.Cleared >= 30, new Vector2(-296f, 220f), 146f, e.Avatar);

            var cardName = Ui.GradOutlined(p, e.Name, 36, Color.white, Pal.Hex("FFE890"),
                new Vector2(26f, 274f), new Vector2(440, 48), Pal.Ink, 2.4f, TextAnchor.MiddleLeft);
            WxProfile.ApplyFont(cardName);

            int titleRank = rank > 0 ? rank : 999;
            var (titleTxt, titleTier) = Meta.HonorTitle(titleRank, e.Cleared, e.Power);
            BuildTitleBadge(p, titleTxt, titleTier, new Vector2(-84f, 214f), 0.94f);

            string rkPart = rank > 0 ? $"第 {rank} 名" : "暂未上榜";
            string stagePart = e.Cleared > 0 ? $"第{e.Cleared}关" : "第1关前";
            string escortPart = e.EscortPorters > 0 ? $"  ·  外星补给 {e.EscortPorters}担" : "";
            Ui.Outlined(p, $"{rkPart}  ·  主线 {stagePart}  ·  总战力 {Ui.Num(e.Power)}{escortPart}",
                22, Pal.Hex("CBE2F6"), new Vector2(40f, 152f), new Vector2(510, 38), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);

            Ui.Label(p, "主力出战阵容", 28, Pal.Ink, new Vector2(0, 68f), new Vector2(400, 40), TextAnchor.MiddleCenter, Fonts.Heavy);

            var lu = e.Lineup ?? Meta.Starters;
            for (int i = 0; i < lu.Length && i < 4; i++)
            {
                var hd = Defs.Hero(lu[i]);
                int hlv = e.LineupLv != null && i < e.LineupLv.Length ? e.LineupLv[i] : 1;
                float cx = (i - 1.5f) * 194f;
                var cell = Ui.Rect(p, "lu_" + i);
                cell.anchoredPosition = new Vector2(cx, -88f);
                cell.sizeDelta = new Vector2(174, 224);

                Ui.Icon(cell, "ui/" + MetaUi.RarityCard(hd.Rarity), 168, new Vector2(0, 14f));
                var mask = Ui.Rect(cell, "m");
                mask.sizeDelta = new Vector2(146, 146);
                mask.anchoredPosition = new Vector2(0, 18f);
                mask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(mask, hd.Art, 134, new Vector2(0, 4f));
                Ui.Outlined(cell, $"Lv.{hlv}", 21, Pal.Hex("FFE684"), new Vector2(0, -48f), new Vector2(140, 30), Pal.Ink, 1.6f);
                Ui.Label(cell, hd.Name, 25, Pal.Ink, new Vector2(0, -92f), new Vector2(170, 34), TextAnchor.MiddleCenter, Fonts.Heavy);
            }

            if (e.IsMe)
            {
                Ui.Btn(p, $"已收获点赞 ({e.Likes}) · 炫耀战绩", new Vector2(440, 92), new Vector2(0, -304f),
                    Pal.Gold, ShareCurrentRank, 30, null, Pal.Hex("543008"));
            }
            else
            {
                bool liked = RankService.HasLikedToday(e.Id);
                Ui.Btn(p, liked ? $"已点赞 ({e.Likes})" : $"点赞致敬 ({e.Likes})", new Vector2(360, 92), new Vector2(0, -304f),
                    liked ? Pal.Slate : Pal.Gold, () =>
                    {
                        HandleLikeTap(e, null, () => ShowPlayerCard(layer, e, rank));
                    }, 34, null, liked ? (Color?)null : Pal.Hex("543008"));
            }
        }

        static string ScoreLabel(RankService.Entry e)
        {
            if (_board == RankService.BoardPower) return $"战力 {Ui.Num(e.Power)}";
            if (_board == RankService.BoardEscort)
                return e.EscortPorters > 0 ? $"第{Mathf.Max(1, e.EscortStage)}关·{e.EscortPorters}担" : "未上榜";
            if (_board == RankService.BoardEndless)
                return e.EndlessWave > 0 ? $"第{e.EndlessWave}波·{Ui.Num(e.EndlessKills)}敌" : "本周未战";
            return e.Cleared > 0 ? $"第{e.Cleared}关" : "第1关前";
        }

        static string Truncate(string s, int maxChars)
        {
            if (string.IsNullOrEmpty(s)) return "村口乡亲";
            if (s.Length <= maxChars) return s;
            return s.Substring(0, maxChars) + "…";
        }
    }
}
