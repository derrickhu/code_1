#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX_NAV
#endif
using System;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if LIANGSHAN_WX_NAV
using WeChatWASM;
#endif

namespace Liangshan
{
    /// <summary>
    /// 业界顶级常驻主城底栏（宋风鎏金玄青长榻 + 破檐青玉鎏金滑移御台 + 手风琴弹性展宽 + 二阶物理弹簧 + 对角扫光星屑 + 横滑切页）。
    /// 挂载于 HomeScreen._root（与 _page 并列，位于 Layer 之下），切页与脏刷新全程零销毁零闪烁，完整保留 GuideAnchor("tab_0..4")。
    /// </summary>
    public sealed class HomeNavBar : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const int MaxTabs = 5;
        const float DockArtH = 152f;          // 宋风雕花长榻主体高度（顶金檐位于 y=152，底边贴 y=0）
        const float PedestalW = 272f;         // 1.414 黄金比例宽幅青玉御台（304x215 无拉伸）
        const float PedestalH = 192f;         // 如意云顶落于 y=192，与上方「开始挑战」(底边197)保留 5px 呼吸影距
        const float IconBaseSz = 86f;
        const float IconInactiveY = 88f;
        const float IconActiveY = 107f;
        const float LabelInactiveY = 26f;
        const float LabelActiveY = 35f;

        static readonly string[] Names = { "供销社", "乡亲", "守村", "村长", "村委" };
        static readonly string[] Icons = { "tab_shop", "tab_hero", "tab_battle", "tab_forge", "tab_fort" };
        static readonly Color ColLabelOff = Pal.Hex("A6C2DC");
        static readonly Color ColLabelOn = Pal.Hex("FFF6D4");
        static readonly Color ColOutlineOff = Pal.Hex("0E1A28");
        static readonly Color ColOutlineOn = Pal.Hex("103052");
        static readonly Color ColGlowBattle = Pal.Hex("68E4FF");
        static readonly Color ColGlowOther = Pal.Hex("54CCFF");
        static readonly Color ColSpark = Pal.Hex("FFF2B0");
        static readonly Color ColIconOff = new Color(0.86f, 0.90f, 0.96f, 0.94f);
        static readonly float[] SparkXs = { -96f, -54f, 0f, 54f, 96f };
        static readonly float[] SparkYs = { 142f, 168f, 186f, 168f, 142f };
        static readonly float[] SparkVxs = { -46f, -24f, 0f, 24f, 46f };
        static readonly float[] SparkVys = { 62f, 84f, 96f, 84f, 62f };
        static readonly float[] SparkSzs = { 18f, 22f, 26f, 22f, 18f };

        public RectTransform Rect { get; private set; }
        HomeScreen _home;

        int _tabCount = 5;
        int _activeTab = HomeScreen.TabBattle;
        bool _initialized;

        // 视觉层引用
        RectTransform _pedestalRoot;
        Image _pedestalImg, _pedestalGlow, _shimmerImg;
        RectTransform _shimmerRt;
        readonly Image[] _dividers = new Image[MaxTabs - 1];
        readonly RectTransform[] _dividerRts = new RectTransform[MaxTabs - 1];

        // 5 枚零 GC 复用的鎏金星屑粒子
        struct Spark { public Image Img; public RectTransform Rt; public Vector2 Pos, Vel; public float Age, Life, Size; }
        readonly Spark[] _sparks = new Spark[5];

        // 页签槽位状态
        sealed class SlotUi
        {
            public RectTransform Root, IconRt, LabelRt, DotRt, DiamondRt;
            public Image IconImg, DotImg, DiamondImg;
            public Text Label;
            public CrispStroke Stroke;
            public float Weight, WeightVel;     // 0=未激活, 1=激活
            public float PressK;                // 0=松开, 1=按下蓄力
            public float BounceT = 99f;         // 选中/复点时的果冻弹跳计时
            public bool HasDot;
        }
        readonly SlotUi[] _slots = new SlotUi[MaxTabs];

        // 布局与弹簧状态
        readonly float[] _weights = new float[MaxTabs];
        readonly float[] _centers = new float[MaxTabs];
        readonly float[] _widths = new float[MaxTabs];
        float _pedX, _pedVel;
        float _pedLandT = 99f;
        float _shimmerT = 99f;
        float _idleGlintCd = 3.2f;
        float _clock;

        // 指针按压与横滑 Scrubbing 状态（保留原始按下点，彻底避免 10px 微抖吞点击）
        int _downTab = -1;
        int _pressedTab = -1;
        bool _dragging;
        bool _didScrub;
        Vector2 _downLocal;
        int _downActiveTab;

        public int ActiveTab => _activeTab;
        public int TabCount => _tabCount;

        public static HomeNavBar Create(RectTransform parent, HomeScreen home)
        {
            var bar = Ui.Rect(parent, "tabs");
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(0f, HomeScreen.TabH);
            bar.anchoredPosition = Vector2.zero;

            var nav = bar.gameObject.AddComponent<HomeNavBar>();
            nav.Rect = bar;
            nav._home = home;
            nav.BuildVisuals();
            return nav;
        }

        void BuildVisuals()
        {
            // 0. 整栏透明底层承接所有点击与横滑手势（全宽零死区）
            var hit = Rect.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            hit.raycastTarget = true;

            // 1. 全面屏底部安全区无缝玄青底座裙边（向下延伸至 -SafeBottom - 44，杜绝白缝）
            var skirt = Ui.Box(Rect, new Vector2(Ui.W, 80f), Vector2.zero, Pal.Hex("0C1826"), Art.White, "safeSkirt");
            skirt.rectTransform.anchorMin = new Vector2(0f, 0f);
            skirt.rectTransform.anchorMax = new Vector2(1f, 0f);
            skirt.rectTransform.pivot = new Vector2(0.5f, 1f);
            skirt.rectTransform.sizeDelta = new Vector2(0f, Ui.SafeBottom + 64f);
            skirt.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            skirt.raycastTarget = false;

            // 2. 顶檐上方极柔暗影带，让雕花底栏稳稳托浮在石路/羊皮纸之上
            var topShade = Ui.Box(Rect, new Vector2(Ui.W, 28f), new Vector2(0f, DockArtH + 10f), new Color(0.03f, 0.07f, 0.13f, 0.34f), Art.VGrad, "topShade");
            topShade.rectTransform.anchorMin = new Vector2(0f, 0f);
            topShade.rectTransform.anchorMax = new Vector2(1f, 0f);
            topShade.rectTransform.pivot = new Vector2(0.5f, 0f);
            topShade.rectTransform.sizeDelta = new Vector2(0f, 28f);
            topShade.rectTransform.anchoredPosition = new Vector2(0f, DockArtH - 6f);
            topShade.raycastTarget = false;

            // 3. 宋风手绘「鎏金玄青漆雕花长榻」全宽底座
            var dock = Ui.Box(Rect, new Vector2(Ui.W, DockArtH), Vector2.zero, Color.white, Art.Img("ui/nav_dock_bg"), "dockBg");
            dock.type = Image.Type.Simple;
            dock.rectTransform.anchorMin = new Vector2(0f, 0f);
            dock.rectTransform.anchorMax = new Vector2(1f, 0f);
            dock.rectTransform.pivot = new Vector2(0.5f, 0f);
            dock.rectTransform.sizeDelta = new Vector2(0f, DockArtH);
            dock.rectTransform.anchoredPosition = Vector2.zero;
            dock.raycastTarget = false;

            // 4. 槽位竖向古铜金隔棱（随手风琴槽位交界实时平滑滑移，紧邻御台两侧自动优雅淡出）
            var divSpr = Art.Img("ui/nav_divider");
            for (int i = 0; i < MaxTabs - 1; i++)
            {
                var dImg = Ui.Box(Rect, new Vector2(14f, 102f), Vector2.zero, Color.white, divSpr, "div" + i);
                dImg.type = Image.Type.Simple;
                dImg.rectTransform.anchorMin = dImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                dImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                dImg.rectTransform.anchoredPosition = new Vector2(0f, 74f);
                dImg.raycastTarget = false;
                _dividers[i] = dImg;
                _dividerRts[i] = dImg.rectTransform;
            }

            // 5. 破檐滑移御台（底座锚在 y=0，如意云顶升至 y=192，左右下肩与底栏金檐完美咬合）
            _pedestalRoot = Ui.Rect(Rect, "pedestal");
            _pedestalRoot.anchorMin = _pedestalRoot.anchorMax = new Vector2(0.5f, 0f);
            _pedestalRoot.pivot = new Vector2(0.5f, 0f);
            _pedestalRoot.sizeDelta = new Vector2(PedestalW, PedestalH);
            _pedestalRoot.anchoredPosition = Vector2.zero;

            // 御台背光软晕（呼吸青金光池）
            _pedestalGlow = Ui.Box(_pedestalRoot, new Vector2(310f, 200f), new Vector2(0f, 106f), Pal.Hex("58D8FF").A(0.32f), Art.SoftDot, "glow");
            _pedestalGlow.rectTransform.anchorMin = _pedestalGlow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _pedestalGlow.raycastTarget = false;

            // 御台两侧轻落影，强化浮雕立体感
            var pedShadow = Ui.Box(_pedestalRoot, new Vector2(PedestalW + 18f, 148f), new Vector2(0f, 74f), new Color(0.02f, 0.05f, 0.10f, 0.42f), Art.SoftDot, "shadow");
            pedShadow.rectTransform.anchorMin = pedShadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            pedShadow.raycastTarget = false;

            // 御台主体手绘贴图（青玉如意云顶 + 鎏金雕纹拱肩 + 天青琉璃面）
            _pedestalImg = Ui.Box(_pedestalRoot, new Vector2(PedestalW, PedestalH), Vector2.zero, Color.white, Art.Img("ui/nav_pedestal_on"), "art");
            _pedestalImg.type = Image.Type.Simple;
            _pedestalImg.rectTransform.anchorMin = _pedestalImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _pedestalImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            _pedestalImg.rectTransform.anchoredPosition = Vector2.zero;
            _pedestalImg.raycastTarget = false;

            // 对角香槟鎏金扫光层（裁切在琉璃板面内，切页/定时优雅划过）
            var shimClip = Ui.Rect(_pedestalRoot, "shimmerClip");
            shimClip.anchorMin = shimClip.anchorMax = new Vector2(0.5f, 0f);
            shimClip.pivot = new Vector2(0.5f, 0f);
            shimClip.sizeDelta = new Vector2(PedestalW - 24f, 146f);
            shimClip.anchoredPosition = new Vector2(0f, 10f);
            shimClip.gameObject.AddComponent<RectMask2D>();
            _shimmerImg = Ui.Box(shimClip, new Vector2(150f, 190f), new Vector2(-260f, 74f), Color.white.A(0f), Art.Img("ui/nav_shimmer"), "shimmer");
            _shimmerImg.type = Image.Type.Simple;
            _shimmerImg.raycastTarget = false;
            _shimmerRt = _shimmerImg.rectTransform;

            // 5 颗池化鎏金微星屑（切页瞬间自御台双肩轻盈迸散，零 GC 分配）
            for (int i = 0; i < _sparks.Length; i++)
            {
                var sp = Ui.Box(_pedestalRoot, new Vector2(22f, 22f), Vector2.zero, Pal.Hex("FFEFA6").A(0f), Art.Sparkle, "spark" + i);
                sp.rectTransform.anchorMin = sp.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                sp.raycastTarget = false;
                _sparks[i] = new Spark { Img = sp, Rt = sp.rectTransform, Age = 99f, Life = 0.45f };
            }

            // 6. 五个常驻页签槽位（绑定 GuideAnchor "tab_0..4"，绝不销毁重建）
            var diaSpr = Art.Img("ui/nav_diamond");
            var dotSpr = Art.Img("ui/dot");
            for (int i = 0; i < MaxTabs; i++)
            {
                var slot = new SlotUi();
                var rt = Ui.Rect(Rect, "tab" + i);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(216f, HomeScreen.TabH);
                rt.anchoredPosition = Vector2.zero;
                GuideAnchor.Bind(rt, "tab_" + i);
                slot.Root = rt;

                // 图标（固定 86px 基准，通过 localScale 在 1.0 ↔ 1.32 间平滑弹跳，零布局抖动）
                var ic = Ui.Icon(rt, Icons[i], IconBaseSz, new Vector2(0f, IconInactiveY), "icon");
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                ic.raycastTarget = false;
                slot.IconImg = ic;
                slot.IconRt = ic.rectTransform;

                // 标题字（固定 30pt 字号，按 0.84 ↔ 1.0 缩放避免动态改 fontSize 引起字集重建卡顿）
                var lbl = Ui.Outlined(rt, Names[i], 30, ColLabelOff, new Vector2(0f, LabelInactiveY), new Vector2(220f, 40f), ColOutlineOff, 1.8f);
                lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                lbl.raycastTarget = false;
                slot.Label = lbl;
                slot.LabelRt = lbl.rectTransform;
                slot.Stroke = lbl.GetComponent<CrispStroke>();

                // 底部鎏金菱形聚焦宝石（保持近 1:1 原图比例杜绝拉伸变形，仅当前选中页签亮起）
                var dia = Ui.Box(rt, new Vector2(18f, 16f), new Vector2(0f, 14f), Color.white.A(0f), diaSpr, "diamond");
                dia.type = Image.Type.Simple;
                dia.rectTransform.anchorMin = dia.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                dia.raycastTarget = false;
                slot.DiamondImg = dia;
                slot.DiamondRt = dia.rectTransform;

                // 呼吸红点（未选中且有可操作项时轻柔脉动，选中态自动隐去）
                var dot = Ui.Box(rt, new Vector2(28f, 28f), new Vector2(44f, 120f), Color.white, dotSpr, "dot");
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                dot.raycastTarget = false;
                dot.gameObject.SetActive(false);
                slot.DotImg = dot;
                slot.DotRt = dot.rectTransform;

                _slots[i] = slot;
            }
        }

        /// <summary>同步页签状态、显示数量与红点；animate=true 且目标变更时触发弹簧滑移、扫光、星屑与轻触感。</summary>
        public void Sync(int activeTab, bool showFort, bool[] dots, bool animate)
        {
            int newCount = showFort ? 5 : 4;
            int clampedActive = Mathf.Clamp(activeTab, 0, newCount - 1);
            bool countChanged = newCount != _tabCount;
            bool tabChanged = clampedActive != _activeTab;
            _tabCount = newCount;
            _activeTab = clampedActive;

            for (int i = 0; i < MaxTabs; i++)
            {
                bool vis = i < _tabCount;
                _slots[i].Root.gameObject.SetActive(vis);
                _slots[i].HasDot = vis && dots != null && i < dots.Length && dots[i];
            }
            for (int i = 0; i < MaxTabs - 1; i++)
                _dividers[i].gameObject.SetActive(i < _tabCount - 1);

            if (!_initialized || countChanged || (!animate && tabChanged))
            {
                _initialized = true;
                SnapToTarget();
                if (animate) TriggerLandingFx();
            }
            else if (tabChanged)
            {
                _slots[_activeTab].BounceT = 0f;
                TriggerLandingFx();
                TriggerLightHaptic();
            }
            ApplyVisuals(0f);
        }

        /// <summary>重复点击当前已激活页签：触发轻盈小跳 + 扫光 + 轻触感，拒绝死板无响应。</summary>
        public void PulseActiveTab()
        {
            if (_activeTab < 0 || _activeTab >= _tabCount) return;
            _slots[_activeTab].BounceT = 0f;
            _pedLandT = 0f;
            _shimmerT = 0f;
            EmitSparks();
            TriggerLightHaptic();
        }

        void SnapToTarget()
        {
            for (int i = 0; i < MaxTabs; i++)
            {
                _slots[i].Weight = i == _activeTab ? 1f : 0f;
                _slots[i].WeightVel = 0f;
                _weights[i] = _slots[i].Weight;
            }
            HomeNavMath.ComputeBlendedLayout(_tabCount, _weights, Ui.W, _centers, _widths);
            _pedX = _centers[_activeTab];
            _pedVel = 0f;
            _pedLandT = 99f;
            _shimmerT = 99f;
        }

        void TriggerLandingFx()
        {
            _pedLandT = 0f;
            _shimmerT = 0f;
            _idleGlintCd = 4.2f;
            EmitSparks();
        }

        void EmitSparks()
        {
            // 5 颗轻盈鎏金星屑自御台拱肩向外上方散逸（复用静态常量数组，真零 GC 分配）
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].Pos = new Vector2(SparkXs[i], SparkYs[i]);
                _sparks[i].Vel = new Vector2(SparkVxs[i], SparkVys[i]);
                _sparks[i].Age = 0f;
                _sparks[i].Life = 0.42f + (i % 2) * 0.08f;
                _sparks[i].Size = SparkSzs[i];
            }
        }

        void Update()
        {
            if (!_initialized) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            StepSimulation(dt);
        }

        /// <summary>供 QA 自动化连拍（-navqa）在精确物理时刻定格过渡帧，展示滑移御台、手风琴展宽、扫光与星屑！</summary>
        public void SimulateTransitionForQa(int fromTab, int toTab, float simSec)
        {
            _activeTab = Mathf.Clamp(fromTab, 0, _tabCount - 1);
            SnapToTarget();
            _activeTab = Mathf.Clamp(toTab, 0, _tabCount - 1);
            _slots[_activeTab].BounceT = 0f;
            TriggerLandingFx();
            const float step = 1f / 60f;
            float t = 0f;
            while (t < simSec)
            {
                float h = Mathf.Min(step, simSec - t);
                StepSimulation(h);
                t += h;
            }
            ApplyVisuals(0f);
        }

        void StepSimulation(float dt)
        {
            _clock += dt;

            // 1. 驱动所有槽位手风琴权重二阶阻尼弹簧（380 stiffness / 27 damping -> 约 0.26s 利落微过冲回弹）
            for (int i = 0; i < _tabCount; i++)
            {
                var sl = _slots[i];
                float target = i == _activeTab ? 1f : 0f;
                HomeNavMath.SpringStep(ref sl.Weight, ref sl.WeightVel, target, 380f, 27f, dt);
                _weights[i] = sl.Weight;
                float pressTarget = _pressedTab == i ? 1f : 0f;
                sl.PressK = Mathf.MoveTowards(sl.PressK, pressTarget, dt * 16f);
                if (sl.BounceT < 1f) sl.BounceT += dt;
            }

            // 2. 按当前弹簧权重实时计算 5 槽位精准中心与宽度（总宽恒锁 1080px）
            HomeNavMath.ComputeBlendedLayout(_tabCount, _weights, Ui.W, _centers, _widths);

            // 3. 御台水平弹簧追踪当前激活槽位中心
            float pedTargetX = _centers[_activeTab];
            HomeNavMath.SpringStep(ref _pedX, ref _pedVel, pedTargetX, 420f, 28f, dt);

            if (_pedLandT < 1f) _pedLandT += dt;
            if (_shimmerT < 1f) _shimmerT += dt;
            else if (_activeTab == HomeScreen.TabBattle)
            {
                // 中位核心「守村」静置期每隔 4.5s 自动掠过一道轻柔金辉，持续强化守村主循环
                _idleGlintCd -= dt;
                if (_idleGlintCd <= 0f)
                {
                    _shimmerT = 0f;
                    _idleGlintCd = 4.6f;
                }
            }

            ApplyVisuals(dt);
        }

        void ApplyVisuals(float dt)
        {
            // A. 滑移御台位置 + 速度弹性微拉伸 + 落地微压弹
            float speedStretch = Mathf.Clamp(Mathf.Abs(_pedVel) * 0.000042f, 0f, 0.065f);
            float landPulse = _pedLandT < 0.24f ? Mathf.Sin(_pedLandT / 0.24f * Mathf.PI) * 0.045f : 0f;
            float sx = 1f + speedStretch + landPulse * 0.7f;
            float sy = 1f - speedStretch * 0.45f + landPulse;
            _pedestalRoot.anchoredPosition = new Vector2(_pedX, 0f);
            _pedestalRoot.localScale = new Vector3(sx, sy, 1f);

            // 背光柔和呼吸（复用静态颜色，零每帧 string 分配）
            float glowPulse = 0.28f + 0.09f * Mathf.Sin(_clock * 2.4f);
            _pedestalGlow.color = (_activeTab == HomeScreen.TabBattle ? ColGlowBattle : ColGlowOther).A(glowPulse);

            // 对角香槟金扫光
            if (_shimmerT < 0.44f)
            {
                float k = _shimmerT / 0.44f;
                float ease = 1f - (1f - k) * (1f - k);
                _shimmerRt.anchoredPosition = new Vector2(Mathf.Lerp(-230f, 230f, ease), 74f);
                float a = Mathf.Sin(k * Mathf.PI) * 0.78f;
                _shimmerImg.color = new Color(1f, 0.96f, 0.82f, a);
            }
            else _shimmerImg.color = Color.clear;

            // 池化鎏金微星屑
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i].Age >= _sparks[i].Life)
                {
                    if (_sparks[i].Img.color.a > 0f) _sparks[i].Img.color = Color.clear;
                    continue;
                }
                _sparks[i].Age += dt;
                float p = Mathf.Clamp01(_sparks[i].Age / _sparks[i].Life);
                _sparks[i].Pos += _sparks[i].Vel * dt;
                _sparks[i].Vel *= Mathf.Pow(0.28f, dt);
                _sparks[i].Rt.anchoredPosition = _sparks[i].Pos;
                float sc = Mathf.Sin(p * Mathf.PI) * 1.15f;
                _sparks[i].Rt.sizeDelta = Vector2.one * (_sparks[i].Size * sc);
                _sparks[i].Img.color = ColSpark.A(Mathf.Sin(p * Mathf.PI) * 0.92f);
            }

            // B. 竖向古铜金隔棱紧贴相邻槽位中缝，御台掠过时自动隐去（4/5 签均按实际展宽半宽淡出，零残影）
            float activeHalfW = _activeTab >= 0 && _activeTab < _tabCount ? Mathf.Max(PedestalW * 0.5f, _widths[_activeTab] * 0.5f) : PedestalW * 0.5f;
            for (int i = 0; i < _tabCount - 1; i++)
            {
                float seamX = _centers[i] + _widths[i] * 0.5f;
                _dividerRts[i].anchoredPosition = new Vector2(seamX, 72f);
                float a = HomeNavMath.DividerAlpha(i, _pedX, seamX, activeHalfW);
                _dividers[i].color = new Color(1f, 1f, 1f, a);
            }

            // C. 五枚页签槽位：宽度/中心 + 图标破檐弹跳浮游 + 文字缩放高光 + 菱形锚点 + 呼吸红点
            for (int i = 0; i < _tabCount; i++)
            {
                var sl = _slots[i];
                float w = Mathf.Clamp01(sl.Weight);
                sl.Root.anchoredPosition = new Vector2(_centers[i], 0f);
                sl.Root.sizeDelta = new Vector2(_widths[i], HomeScreen.TabH);

                // 图标四段微交互：按压蓄力(0.88x) -> 破檐跃升(88->114) -> 果冻挤压回弹 -> 激活微浮(±3px)
                float hover = w > 0.85f ? Mathf.Sin(_clock * 2.8f) * 3.0f * ((w - 0.85f) / 0.15f) : 0f;
                float bounceY = 0f, sqX = 1f, sqY = 1f;
                if (sl.BounceT < 0.34f)
                {
                    float b = sl.BounceT / 0.34f;
                    float wave = Mathf.Sin(b * Mathf.PI * 1.5f) * Mathf.Exp(-b * 4.2f);
                    bounceY = Mathf.Sin(b * Mathf.PI) * 11f;
                    sqX = 1f - wave * 0.12f;
                    sqY = 1f + wave * 0.14f;
                }
                float pressMul = 1f - sl.PressK * 0.12f;
                float baseScale = Mathf.Lerp(1.0f, 1.24f, w) * pressMul;
                sl.IconRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(IconInactiveY, IconActiveY, w) + hover + bounceY - sl.PressK * 4f);
                sl.IconRt.localScale = new Vector3(baseScale * sqX, baseScale * sqY, 1f);
                sl.IconImg.color = Color.Lerp(ColIconOff, Color.white, w);

                // 文字平滑提亮缩放 + 描边换色
                sl.LabelRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(LabelInactiveY, LabelActiveY, w));
                float lblSc = Mathf.Lerp(0.84f, 1.0f, w);
                sl.LabelRt.localScale = Vector3.one * lblSc;
                sl.Label.color = Color.Lerp(ColLabelOff, ColLabelOn, w);
                if (sl.Stroke != null)
                {
                    sl.Stroke.Color = Color.Lerp(ColOutlineOff, ColOutlineOn, w);
                    sl.Stroke.Radius = Mathf.Lerp(1.5f, 2.2f, w);
                }

                // 选中底部的鎏金菱钻锚点
                sl.DiamondImg.color = new Color(1f, 1f, 1f, w > 0.25f ? (w - 0.25f) / 0.75f : 0f);
                sl.DiamondRt.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, w);

                // 呼吸红点（当前选中页签自动静音隐藏，未选中时节奏呼吸吸引大拇指）
                bool showDot = sl.HasDot && i != _activeTab;
                if (sl.DotImg.gameObject.activeSelf != showDot)
                    sl.DotImg.gameObject.SetActive(showDot);
                if (showDot)
                {
                    float pulse = 1.0f + 0.11f * (0.5f + 0.5f * Mathf.Sin(_clock * 4.4f + i * 0.9f));
                    sl.DotRt.anchoredPosition = new Vector2(36f, 118f);
                    sl.DotRt.localScale = Vector3.one * pulse;
                }
            }
        }

        // ---------------- 触控按压、防微抖点击与底栏同向横滑切页手势 ----------------

        void ClearPointerState()
        {
            _downTab = -1;
            _pressedTab = -1;
            _dragging = false;
            _didScrub = false;
        }

        void OnDisable() => ClearPointerState();

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ClearPointerState();
        }

        Vector2 ScreenToLocal(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, e.pressEventCamera, out var lp);
            return lp;
        }

        void CommitTabSelect(int tab)
        {
            if (_home == null || tab < 0 || tab >= _tabCount) return;
            if (tab == _activeTab)
            {
                Sfx.Play(Snd.Tap, 0.55f);
                PulseActiveTab();
            }
            else
            {
                _home.SetTab(tab);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var lp = ScreenToLocal(eventData);
            _downTab = HomeNavMath.HitTabFromLocalX(lp.x, _tabCount, _centers, _widths);
            _pressedTab = _downTab;
            _dragging = false;
            _didScrub = false;
            _downLocal = lp;
            _downActiveTab = _activeTab;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // 不覆盖 _downLocal / _downTab，保留最初落点以区分微抖轻点与真实横滑
            _dragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || _home == null || GuideCtrl.IsBlocking) return;
            var lp = ScreenToLocal(eventData);
            float dx = lp.x - _downLocal.x;
            float dy = lp.y - _downLocal.y;
            int over = HomeNavMath.HitTabFromLocalX(lp.x, _tabCount, _centers, _widths);
            _pressedTab = over;
            // 仅当水平位移占主导且超过 34px 时激活按拖实时跟手切页（Scrubbing）
            if (Mathf.Abs(dx) >= 34f && Mathf.Abs(dx) > Mathf.Abs(dy) && over != _activeTab)
            {
                _didScrub = true;
                _home.SetTab(over);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragging && _home != null)
            {
                var lp = ScreenToLocal(eventData);
                int upTab = HomeNavMath.HitTabFromLocalX(lp.x, _tabCount, _centers, _widths);
                int target = HomeNavMath.ResolveDockRelease(
                    _downTab, upTab, _downActiveTab, _tabCount,
                    lp.x - _downLocal.x, lp.y - _downLocal.y,
                    _didScrub, !GuideCtrl.IsBlocking);
                if (target >= 0) CommitTabSelect(target);
            }
            ClearPointerState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // 若已进入拖拽序列，交由紧随其后的 OnEndDrag 统一走 ResolveDockRelease（含微抖轻点兜底），绝不重复触发也不吞点
            if (_dragging) return;
            int down = _downTab;
            ClearPointerState();
            if (_home == null || down < 0 || down >= _tabCount) return;
            var lp = ScreenToLocal(eventData);
            int upTab = HomeNavMath.HitTabFromLocalX(lp.x, _tabCount, _centers, _widths);
            if (upTab == down) CommitTabSelect(upTab);
        }

        /// <summary>微信真机轻触震动反馈（直接调用 WeChatWASM.WX.VibrateShort，避免跨 wx-runtime 反射落空）。</summary>
        static void TriggerLightHaptic()
        {
            if (!Sfx.On || Application.isBatchMode) return;
            if (DouyinBridge.IsDouyin) { DouyinBridge.VibrateShort("light"); return; }
#if LIANGSHAN_WX_NAV
            try
            {
                WX.VibrateShort(new VibrateShortOption { type = "light" });
            }
            catch { }
#endif
        }
    }
}
