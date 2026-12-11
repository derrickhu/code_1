using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>战斗界面：顶栏、墙血、底部召唤/强化、横幅、三选一、老虎机、暂停、统计、结算、新手引导。</summary>
    public sealed class BattleHud : MonoBehaviour
    {
        BattleView _v;
        Battle B => _v.B;
        RectTransform _root;
        float _st;

        Text _title, _wave, _timer, _speedText, _speedSub, _coins, _hpText, _leaderText, _lordCd;
        RectTransform _lordBadge;
        Image _lordFill, _lordGlow;
        Text _sumLabel, _sumCost, _enhLabel, _enhCost;
        Image _hpFill, _hpGhost, _speedHex, _sumGlow, _enhGlow;
        Image _enhRim, _enhFace, _enhBevel, _sumRim, _sumFace, _sumBevel;
        Vector3 _bookBaseScale = Vector3.one, _bookBasePos;
        float _bookLitK;
        RectTransform _coinPill, _sumBtn, _enhBtn, _hpBar, _wavePill;
        RectTransform _gm, _gmPanel;
        bool _bossAlive;
        RectTransform _bubble;
        Text _bubbleText;
        float _bubbleT;
        RectTransform _info;
        float _infoT;
        bool _infoLord;
        RectTransform _perkDock, _perkPanel;
        string _perkSig = "";
        HeroId _perkHero;
        float _shownHp = 1f, _ghostHp = 1f;
        int _shownCoins, _coinInFlight;
        Image[] _rage;
        float _rageT;

        RectTransform _modal;
        string _modalKind;
        float _reelsDelay;
        readonly Queue<Action> _banners = new Queue<Action>();
        /// <summary>播报层；弹窗打开时整层隐藏，不透到弹窗上。</summary>
        RectTransform _announce;
        CanvasGroup _announceGroup;
        RectTransform _rageTag;
        float _bannerBusy;
        RectTransform _guide;
        GuideVisuals.SpotlightRig _guideSpotRig;
        Vector2 _guideSpotCenter;
        float _guideAnimT;
        int _guideStep = -1;
        int _guideRecShown = -1;
        bool _guideStep1Logged, _guideStep2Logged, _guideStep3Logged, _g3HintUpgraded;
        float _g3WaitSec;
        RectTransform _speedRoot;
        GameObject _speedAdMark;
        bool _hadSpeedBoost;
        // v1.3.0 Sprint C1：吴校长智囊自动合成托管（左列第4枚六角钮 + 顶部翠玉状态铭牌）
        RectTransform _hostRoot, _hostBanner;
        Image _hostHex, _hostRing;
        Text _hostText, _hostSub;
        GameObject _hostAdMark;
        // 局内倍速轻引导（第1关教学结束后指明左侧 ×1 可切 1.5 倍速；第2~3关开场温和提醒 ×2.0 极速特权，均非阻挡）
        RectTransform _speedGuide, _speedGuideHand;
        Image _speedGuideRipple;
        GuideVisuals.SpotlightRig _speedSpotRig;
        Vector2 _speedSpotCenter;
        float _speedGuideT;
        bool _speedGuideShown;
        bool _speedAdCoachShown;
        // 前期关卡（1~2关）后台静默动态护航教练（压境/掉血/闲置可操作时轻指引召唤/合成/强化）
        RectTransform _coachRoot, _coachHand;
        Image _coachRipple;
        GuideVisuals.SpotlightRig _coachSpotRig;
        Vector2 _coachSpotCenter, _coachHandAt;
        Meta.BattleCoachKind _coachKind;
        float _coachAnimT, _coachRemain, _coachIdleT, _coachCd = 5f;
        int _coachShownCount, _coachLastRecruited, _coachLastMerges, _coachLastEnhances;
        // 第1关大爷利结算界面「回村委变强」聚光引导
        RectTransform _winGuide, _winHand;
        Image _winRipple;
        GuideVisuals.SpotlightRig _winSpotRig;
        Vector2 _winSpotCenter;
        float _winGuideT;
        // 村口防线主动机关按钮状态
        readonly List<(int slotIdx, int mechId, RectTransform rt, Image rim, Image glow, Image fill, Text cdTxt)> _mechBtns = new List<(int, int, RectTransform, Image, Image, Image, Text)>();
        // v1.1.0 Sprint A：村长开局活剧喊话 + 百人斩实时连击 + 0.35s水墨鎏金大招横幅 + 防线角楼「拖拉机火攻」主动救场
        bool _openingShoutDone;
        RectTransform _comboRoot, _cutInRoot, _rescueRoot;
        Text _comboNum, _comboTitle, _rescueLabel, _rescueCdText;
        Image _comboBar, _comboRim, _comboGlow, _rescueGlow, _rescueRim, _rescueCdFill, _rescuePill;
        GameObject _rescueAdIcon;
        int _lastComboShown;

        public void PressSummon() => TrySummon();
        public void PressEnhance() => TryEnhance();
        public void ChooseCard(int i) => PickCard(i, _cards);
        public void OpenPanel(string kind)
        {
            if (kind == "pause") OpenPause();
            else if (!_statsOpen) ToggleStats();
        }
        public void ClosePanel() => CloseModal();
        List<RectTransform> _cards = new List<RectTransform>();

        public bool Blocking => _modal != null;
        public string ModalKind => _modal != null ? _modalKind : null;

        public static BattleHud Create(BattleView v)
        {
            var rt = Ui.Rect(Ui.Root, "BattleHud");
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var hud = rt.gameObject.AddComponent<BattleHud>();
            hud._v = v;
            hud._root = rt;
            hud.Build();
            return hud;
        }

        // ---------------- 搭建 ----------------

        void Build()
        {
            _st = Ui.SafeTop;
            BuildTop();
            BuildBottom();
            BuildCastleMechButtons();
            BuildComboHud();
            BuildWallRescueButton();
            BuildRage();
            _announce = Ui.Rect(_root, "announce");
            _announce.anchorMin = Vector2.zero;
            _announce.anchorMax = Vector2.one;
            _announce.offsetMin = _announce.offsetMax = Vector2.zero;
            _announceGroup = _announce.gameObject.AddComponent<CanvasGroup>();
            _announceGroup.blocksRaycasts = false;
            _shownCoins = B.Coins;
            BuildGm();
            Gm.Changed += BuildGm;
        }

        void OnDestroy()
        {
            Gm.Changed -= BuildGm;
            _guideSpotRig?.Dispose(); _guideSpotRig = null;
            _speedSpotRig?.Dispose(); _speedSpotRig = null;
            _coachSpotRig?.Dispose(); _coachSpotRig = null;
            _winSpotRig?.Dispose(); _winSpotRig = null;
        }

        /// <summary>左侧统计下面的小巧调试钮。弹层或详情打开时自动避让隐藏，绝不遮挡任何界面。</summary>
        void BuildGm()
        {
            if (_gm)
            {
                Destroy(_gm.gameObject);
                _gm = null;
            }
            if (!Gm.Allowed || !Gm.HasPermission("battle_gm"))
            {
                CloseBattleGm();
                return;
            }
            _gm = TopRt(-462, 640, new Vector2(108, 54), "gm");
            Ui.Btn(_gm, "GM", new Vector2(108, 54), Vector2.zero, Pal.Red, ShowBattleGm, 28);
        }

        void ShowBattleGm()
        {
            if (_gmPanel || B.Phase == Phase.Victory || B.Phase == Phase.Defeat) return;
            _v.Paused = true;
            var layer = Ui.Rect(_root, "gmPanel");
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            _gmPanel = layer;
            var dim = Ui.Fill(layer, new Color(0.02f, 0.04f, 0.08f, 0.72f), true, "dim");
            var hit = dim.gameObject.AddComponent<Button>();
            hit.transition = Selectable.Transition.None;
            hit.onClick.AddListener(CloseBattleGm);
            var card = Ui.Panel(layer, new Vector2(820, 960), new Vector2(0, 40));
            Ui.Ribbon(card, "GM", new Vector2(0, 486), 420, Pal.Red);
            var x = Ui.Icon(card, "ui/close", 100, new Vector2(370, 440), "close");
            Ui.Tap(x, CloseBattleGm, null, false);
            var statusLbl = Ui.Label(card, $"当前测试难度：怪血 ×{Balance.Current.WaveStage.GlobalHpMul:0.00} · 拆墙 ×{Balance.Current.WaveStage.GlobalAtkMul:0.00}\n调整难度对本局后续刷出的外星军与之后各关即时生效。", 28, Pal.SubInk, new Vector2(0, 300), new Vector2(720, 110));
            Ui.Btn(card, "难度 -10%", new Vector2(224, 80), new Vector2(-240, 175), Pal.Green, () => GmBattleDiff(-0.10f, statusLbl), 28);
            Ui.Btn(card, "标准 1.0x", new Vector2(224, 80), new Vector2(0, 175), Pal.Slate, () => GmBattleDiff(0f, statusLbl), 28);
            Ui.Btn(card, "难度 +10%", new Vector2(224, 80), new Vector2(240, 175), Pal.Red, () => GmBattleDiff(0.10f, statusLbl), 28);
            Ui.Btn(card, "局内能量币 +500", new Vector2(560, 96), new Vector2(0, 50), Pal.Gold, () => { B.Coins += 500; Ui.Toast("局内能量币 +500", 880); }, 38);
            Ui.Btn(card, "跳过本关", new Vector2(560, 108), new Vector2(0, -85), Pal.Red, GmWin, 44);
            Ui.Btn(card, "失败结算", new Vector2(560, 108), new Vector2(0, -220), Pal.Slate, GmLose, 44);
            layer.SetAsLastSibling();
            Tween.Pop(card, 0.25f);
        }

        void GmBattleDiff(float delta, Text statusLbl)
        {
            if (Mathf.Abs(delta) < 0.001f) Gm.ResetDifficulty();
            else Gm.NudgeDifficulty(delta);
            if (B.Stage.Mode == StageMode.Main)
            {
                B.Stage.HpMul = Defs.StageHp(B.Stage.No);
                B.Stage.AtkMul = Defs.StageAtk(B.Stage.No);
            }
            float hpM = Balance.Current.WaveStage.GlobalHpMul;
            float atkM = Balance.Current.WaveStage.GlobalAtkMul;
            if (statusLbl) statusLbl.text = $"当前测试难度：怪血 ×{hpM:0.00} · 拆墙 ×{atkM:0.00}\n调整难度对本局后续刷出的外星军与之后各关即时生效。";
            Ui.Toast($"测试难度：怪血 ×{hpM:0.00}", 880);
        }

        void CloseBattleGm()
        {
            if (!_gmPanel) return;
            Destroy(_gmPanel.gameObject);
            _gmPanel = null;
            _v.Paused = false;
        }

        public void ForceEndForQa(bool win) => GmEnd(win);

        void GmWin() => GmEnd(true);

        void GmLose() => GmEnd(false);

        void GmEnd(bool win)
        {
            CloseBattleGm();
            if (_modal != null) CloseModal();
            if (win) B.ForceWin();
            else B.ForceLose();
            _resultDelay = 0f;
        }

        RectTransform TopRt(float x, float y, Vector2 size, string name) => Ui.Top(_root, x, y + _st, size, name);

        void BuildTop()
        {
            var title = TopRt(0, 60, new Vector2(760, 76), "title");
            _title = Ui.Outlined(title, B.Stage.Title, 48, Color.white, Vector2.zero, new Vector2(760, 66), Pal.Hex("102236"), 3.5f);
            MetaUi.Fit(_title, 32);
            _wavePill = TopRt(0, 126, new Vector2(292, 54), "wave");
            Ui.Pill(_wavePill, new Vector2(292, 54), Vector2.zero, Ui.PillStyle.Obsidian, "waveBg");
            _wave = Ui.Outlined(_wavePill, B.Stage.Mode == StageMode.Endless ? $"无尽 · 第{Mathf.Max(1, B.Stage.StartWaveNo)}波" : $"波次：{Mathf.Max(1, B.Stage.StartWaveNo)}/{B.Stage.Waves}", 30, Pal.Cream, new Vector2(0, 1), new Vector2(268, 48), Pal.Hex("0D1824"), 2f);
            if (B.Stage.BuffRole.HasValue)
            {
                var buff = TopRt(-282, 126, new Vector2(246, 48), "buff");
                Ui.Pill(buff, new Vector2(246, 48), Vector2.zero, Ui.PillStyle.Jade, "buffBg");
                Ui.Outlined(buff, B.Stage.BuffText, 22, Pal.Hex("EEFFDC"), new Vector2(0, 1), new Vector2(218, 44), Pal.Hex("0C2C1A"), 1.6f);
            }

            // 狂暴后挂在波次下面的朱砂雕金提示条
            _rageTag = TopRt(0, 184, new Vector2(316, 52), "rageTag");
            Ui.Pill(_rageTag, new Vector2(316, 52), Vector2.zero, Ui.PillStyle.Crimson, "rageBg");
            Ui.Icon(_rageTag, "ic_rage", 58, new Vector2(-124, 5));
            Ui.Outlined(_rageTag, "外星军进入狂暴", 28, Color.white, new Vector2(18, 1), new Vector2(240, 44), Pal.Hex("5A1410"), 2f);
            _rageTag.gameObject.SetActive(false);

            // v1.3.0 C1：吴校长托管翠玉铭牌（与波次条及左侧连击卡留足安全距，狂暴提示出现时主动让位零重叠）
            _hostBanner = TopRt(0, 180, new Vector2(280, 44), "hostBanner");
            var hostBg = Ui.Pill(_hostBanner, new Vector2(280, 44), Vector2.zero, Ui.PillStyle.Jade, "hostBg");
            hostBg.raycastTarget = false;
            var hostLbl = Ui.Outlined(_hostBanner, "吴校长托管中 · 仅停选卡", 20, Pal.Hex("EEFFDC"), new Vector2(0, 1), new Vector2(246, 36), Pal.Hex("0C2C1A"), 1.6f);
            hostLbl.raycastTarget = false;
            MetaUi.Fit(hostLbl, 16);
            _hostBanner.gameObject.SetActive(false);

            // 左列三枚六角框同一外径、同一描边，计时夹在暂停和倍速中间。
            const float hex = 96f, face = 84f;
            Image Hex(float y, string name, out RectTransform rt)
            {
                rt = TopRt(-462, y, new Vector2(hex, hex), name);
                Ui.Box(rt, new Vector2(hex, hex), new Vector2(0, -3), Pal.Shadow, Art.Hex6);
                Ui.Box(rt, new Vector2(hex - 4, hex - 4), Vector2.zero, Pal.Hex("6D8EAE").A(0.75f), Art.Hex6);
                return Ui.Box(rt, new Vector2(face, face), Vector2.zero, Pal.Hex("162638").A(0.86f), Art.Hex6);
            }
            var pbg = Hex(80, "pause", out var pause);
            Ui.Box(pause, new Vector2(12, 34), new Vector2(-11, 0), Pal.Cream, Art.RoundedSmall);
            Ui.Box(pause, new Vector2(12, 34), new Vector2(11, 0), Pal.Cream, Art.RoundedSmall);
            Ui.Tap(pbg, OpenPause, pause);
            _timer = Ui.Outlined(TopRt(-462, 152, new Vector2(120, 40), "timer"), "0:00", 28, Color.white, Vector2.zero, new Vector2(120, 40), Pal.Hex("0E1A28"), 2.2f);

            _speedHex = Hex(224, "speed", out var speed);
            _speedRoot = speed;
            _speedText = Ui.Outlined(speed, "×1", 34, Color.white, new Vector2(0, 1), new Vector2(hex, 52), Pal.Hex("0E1A28"), 2.2f);
            _speedSub = Ui.Outlined(speed, "", 22, Pal.Hex("FFE47A"), new Vector2(0, -62), new Vector2(116, 32), Pal.Hex("0E1A28"), 2f);
            _speedSub.raycastTarget = false;
            var speedAd = Ui.Icon(speed, "ic_ad", 30, new Vector2(30, -28), "adMark");
            speedAd.raycastTarget = false;
            _speedAdMark = speedAd.gameObject;
            _speedAdMark.SetActive(false);
            _hadSpeedBoost = Meta.HasSpeedBoost(Profile.S, Profile.Today, Profile.Now);
            Ui.Tap(_speedHex, ToggleSpeed, speed);
            if (_v.Tutorial) speed.gameObject.SetActive(false);

            Hex(368, "stats", out var stats);
            _statRing = stats.GetChild(1).GetComponent<Image>();
            _statHex = stats.GetChild(2).GetComponent<Image>();
            _statBars = new Image[3];
            for (int i = 0; i < 3; i++)
                _statBars[i] = Ui.Box(stats, new Vector2(11, 18 + i * 10), new Vector2(-16 + i * 16, -6 + i * 8), Pal.Cream, Art.RoundedSmall);
            Ui.Outlined(stats, "统计", 24, Color.white, new Vector2(0, -62), new Vector2(96, 32), Pal.Hex("0E1A28"), 2f);
            Ui.Tap(_statHex, ToggleStats, stats);

            // 左列第4枚六角框：吴校长托管（通关第5关或副本地图开放；教程期隐藏）
            _hostHex = Hex(512, "host", out var host);
            _hostRoot = host;
            _hostRing = host.GetChild(1).GetComponent<Image>();
            _hostText = Ui.Outlined(host, "托管", 28, Color.white, new Vector2(0, 1), new Vector2(hex, 46), Pal.Hex("0E1A28"), 2.2f);
            _hostSub = Ui.Outlined(host, "", 22, Pal.Hex("FFE47A"), new Vector2(0, -62), new Vector2(118, 32), Pal.Hex("0E1A28"), 2f);
            _hostSub.raycastTarget = false;
            var hostAd = Ui.Icon(host, "ic_ad", 30, new Vector2(30, -28), "hostAdMark");
            hostAd.raycastTarget = false;
            _hostAdMark = hostAd.gameObject;
            _hostAdMark.SetActive(false);
            Ui.Tap(_hostHex, ToggleAutoHost, host);
            bool hostVis = !_v.Tutorial && Meta.IsAutoHostUnlocked(Profile.S, B.Stage);
            host.gameObject.SetActive(hostVis);

            // 右列：本关怪物入口（清爽双线方框，无波次预告噪点；首领血条改为直接跟随首领头顶，绝不横挡视野）
            BuildRoster();
        }

        const float HpW = 924f, HpH = 34f;

        /// <summary>贴在填充条上的横条（随填充一起伸缩）：inset 为左右总内缩，y 为离中心的偏移。</summary>
        static void Strip(Transform parent, float inset, float h, float y, Color c)
        {
            var rt = Ui.Box(parent, new Vector2(0, h), new Vector2(0, y), c, Art.RoundedSmall).rectTransform;
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(inset, h);
            rt.anchoredPosition = new Vector2(0, y);
        }

        void BuildBottom()
        {
            // 墙血条：贴着墙脚，按世界坐标换算。
            _hpBar = Ui.Bottom(_root, 0, Ui.FromBottom(-6.48f), new Vector2(920, 50), "hp");
            Ui.Box(_hpBar, new Vector2(948, 56), new Vector2(0, -4), Color.black.A(0.42f), Art.RoundedSmall);
            Ui.Box(_hpBar, new Vector2(948, 56), Vector2.zero, Pal.Hex("121E2C"), Art.RoundedSmall);
            Ui.Box(_hpBar, new Vector2(938, 46), Vector2.zero, Pal.Hex("4E6882"), Art.RoundedSmall);
            Ui.Box(_hpBar, new Vector2(932, 40), Vector2.zero, Pal.Hex("1C2B3B"), Art.RoundedSmall);
            Ui.Box(_hpBar, new Vector2(926, 10), new Vector2(0, 14), Color.black.A(0.32f), Art.RoundedSmall);
            _hpGhost = Ui.Box(_hpBar, new Vector2(HpW, HpH), Vector2.zero, Pal.Hex("F2F6FA"), Art.RoundedSmall);
            _hpFill = Ui.Box(_hpBar, new Vector2(HpW, HpH), Vector2.zero, Pal.Hex("3ED248"), Art.RoundedSmall);
            Strip(_hpFill.transform, -10, 7, -12, Color.black.A(0.18f));
            Strip(_hpFill.transform, -12, 11, 7, new Color(0.86f, 1f, 0.72f, 0.45f));
            foreach (var img in new[] { _hpGhost, _hpFill })
            {
                img.rectTransform.pivot = new Vector2(0, 0.5f);
                img.rectTransform.anchoredPosition = new Vector2(-HpW * 0.5f, 0);
            }
            var heart = Ui.Icon(_hpBar, "ic_heart", 42, new Vector2(315, 44));
            _hpText = Ui.Outlined(_hpBar, "6000", 36, Color.white, new Vector2(416, 44), new Vector2(160, 48), Pal.Hex("0E1A28"), 2.6f, TextAnchor.MiddleLeft);
            heart.rectTransform.anchoredPosition = new Vector2(315, 44);

            // 能量币：紧贴血条左下方，高定玄墨雕金 9-Slice 铭牌 + 亮银祥云币（数字字号与下方强化/召唤价格统一 36 号）。
            _coinPill = Ui.Bottom(_root, -444, Ui.FromBottom(-7.22f), new Vector2(204, 68), "coins");
            Ui.Pill(_coinPill, new Vector2(184, 54), new Vector2(14, 0), Ui.PillStyle.Obsidian, "coinBg");
            Ui.Box(_coinPill, new Vector2(72, 72), new Vector2(-64, -2), Color.black.A(0.28f), Art.Circle);
            Ui.Box(_coinPill, new Vector2(68, 68), new Vector2(-64, 1), Color.white, Art.Coin);
            _coins = Ui.Outlined(_coinPill, "100", 36, Color.white, new Vector2(26, 1), new Vector2(132, 50), Pal.Hex("0C1622"), 2.5f);

            // 底部按钮：严格镜像对称，上下分栏铭牌，价格字号全栏统一 36 号。
            if (_v.Book)
            {
                _bookBaseScale = _v.Book.localScale;
                _bookBasePos = _v.Book.localPosition;
            }
            _enhBtn = BottomButton(-304, "强化", out _enhLabel, out _enhCost, out _enhGlow, out _enhRim, out _enhFace, out _enhBevel, () => TryEnhance(), _v.Book);
            _sumBtn = BottomButton(304, "召唤", out _sumLabel, out _sumCost, out _sumGlow, out _sumRim, out _sumFace, out _sumBevel, () => TrySummon(), _v.Drum);

            // 召唤进度刻在点将碉台下层条石正中（高定玄墨雕金铭牌）。
            var leader = Ui.Bottom(_root, 0, 32, new Vector2(150, 44), "leader");
            Ui.Pill(leader, new Vector2(136, 38), Vector2.zero, Ui.PillStyle.Obsidian, "leaderBg", new Color(1f, 1f, 1f, 0.90f));
            _leaderText = Ui.Outlined(leader, "0/5", 30, Pal.Hex("8CE0FF"), new Vector2(0, 1), new Vector2(140, 40), Pal.Hex("0B1520"), 2.2f);
            var leaderHit = Ui.Bottom(_root, 0, 158, new Vector2(156, 224), "leaderHit").gameObject.AddComponent<Image>();
            leaderHit.color = new Color(0, 0, 0, 0);
            Ui.Tap(leaderHit, () => LordInfo(), null, false);

            // 村长技能章挂在点将碉台右侧台肩，左右均与 leaderHit 和召唤钮留足安全间距，倒计时胶囊落于底缘绝不压盖剑标。
            _lordBadge = Ui.Bottom(_root, 116, 118, new Vector2(68, 68), "lordSkill");
            _lordGlow = Ui.Box(_lordBadge, new Vector2(118, 118), Vector2.zero, Pal.Gold.A(0), Art.SoftDot, "glow");
            Ui.Box(_lordBadge, new Vector2(68, 68), Vector2.zero, Pal.Hex("D8B258"), Art.Circle);
            var lbg = Ui.Box(_lordBadge, new Vector2(60, 60), Vector2.zero, Pal.Hex("152434"), Art.Circle);
            _lordFill = Ui.Box(_lordBadge, new Vector2(60, 60), Vector2.zero, Pal.Hex("F2B632"), Art.Circle, "fill");
            _lordFill.type = Image.Type.Filled;
            _lordFill.fillMethod = Image.FillMethod.Radial360;
            _lordFill.fillOrigin = (int)Image.Origin360.Top;
            _lordFill.fillClockwise = true;
            Ui.Box(_lordBadge, new Vector2(46, 46), Vector2.zero, Pal.Hex("1E3248").A(0.94f), Art.Circle);
            Ui.Icon(_lordBadge, "ic_sword", 32, new Vector2(0, 8));
            _lordCd = Ui.Outlined(_lordBadge, "", 20, Pal.Hex("FFF2B2"), new Vector2(0, -28), new Vector2(84, 24), Pal.Hex("0E1A28"), 1.8f);
            Ui.Tap(lbg, () => LordInfo(), _lordBadge, false);

            _bubble = Ui.Bottom(_root, 0, 398, new Vector2(488, 112), "bubble");
            Ui.Box(_bubble, new Vector2(488, 106), new Vector2(0, -4), Pal.Shadow, Art.Rounded);
            Ui.Box(_bubble, new Vector2(488, 106), Vector2.zero, Pal.Hex("D69628"), Art.Rounded);
            Ui.Box(_bubble, new Vector2(476, 94), Vector2.zero, Pal.Hex("FFF9E8"), Art.Rounded);
            var tail = Ui.Box(_bubble, new Vector2(26, 26), new Vector2(0, -51), Pal.Hex("FFF9E8"), Art.RoundedSmall);
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            _bubbleText = Ui.Label(_bubble, "", 28, Pal.Hex("3B220A"), new Vector2(0, 1), new Vector2(452, 92), TextAnchor.MiddleCenter, Fonts.Heavy);
            _bubbleText.lineSpacing = 0.90f;
            MetaUi.Fit(_bubbleText, 24);
            _bubble.gameObject.SetActive(false);
        }

        RectTransform BottomButton(float x, string label, out Text lbl, out Text cost, out Image glow,
            out Image rim, out Image face, out Image bevel, Action onTap, Transform prop)
        {
            var hit = Ui.Bottom(_root, x, 154, new Vector2(276, 268), label + "Hit");
            var hitImg = hit.gameObject.AddComponent<Image>();
            hitImg.color = new Color(0, 0, 0, 0);
            // 对标蔚蓝星球上下双色铭牌：上层深靛标题栏、下层亮底价格栏、左侧外凸立体圆银币，标题 34 号 / 价格固定 36 号。
            var b = Ui.Bottom(_root, x, 44, new Vector2(252, 98), label);
            glow = Ui.Box(b, new Vector2(316, 158), new Vector2(0, 4), Pal.Gold.A(0), Art.SoftDot, "glow");
            Ui.Box(b, new Vector2(240, 92), new Vector2(4, -5), Pal.Shadow, Art.Rounded);
            Ui.Box(b, new Vector2(240, 92), new Vector2(4, 0), Pal.Hex("0D1824"), Art.Rounded);
            rim = Ui.Box(b, new Vector2(232, 84), new Vector2(4, 0), Pal.Hex("5A7692"), Art.Rounded);
            face = Ui.Box(b, new Vector2(224, 76), new Vector2(4, 0), Pal.Hex("152436"), Art.Rounded);
            bevel = Ui.Box(b, new Vector2(216, 36), new Vector2(4, -17), Pal.Hex("243B54"), Art.RoundedSmall);
            Ui.Box(b, new Vector2(84, 84), new Vector2(-84, -2), Color.black.A(0.32f), Art.Circle);
            Ui.Box(b, new Vector2(80, 80), new Vector2(-84, 0), Pal.Hex("0E1A28"), Art.Circle);
            Ui.Box(b, new Vector2(74, 74), new Vector2(-84, 1), Color.white, Art.Coin);
            lbl = Ui.Outlined(b, label, 34, Pal.Hex("FFE68A"), new Vector2(28, 19), new Vector2(158, 40), Pal.Hex("0B1420"), 2.4f);
            cost = Ui.Outlined(b, "0", 36, Color.white, new Vector2(28, -17), new Vector2(158, 40), Pal.Hex("0B1420"), 2.5f, TextAnchor.MiddleCenter);
            cost.resizeTextForBestFit = false;
            lbl.resizeTextForBestFit = false;
            Ui.Tap(hitImg, () =>
            {
                if (prop)
                {
                    if (prop == _v.Book) prop.localScale = _bookBaseScale;
                    Tween.Punch(prop, 0.18f, 0.08f);
                }
                onTap();
            }, b, false);
            return b;
        }

        void BuildCastleMechButtons()
        {
            _mechBtns.Clear();
            if (B?.Lo?.MechIds == null || B.Lo.MechIds.Length == 0) return;
            int activeIdx = 0;
            for (int i = 0; i < B.Lo.MechIds.Length; i++)
            {
                int mid = B.Lo.MechIds[i];
                if (mid < 0 || mid >= Meta.MechCount) continue;
                var def = Meta.CastleMechs[mid];
                if (!def.Active) continue;
                // 排在右侧安全位置（与左侧暂停/倍速/统计按钮对称，绝不遮挡血条与底部操作区）
                float y = 260f + activeIdx * 124f;
                var rt = TopRt(462, y, new Vector2(98, 98), "mechBtn" + i);
                var glow = Ui.Box(rt, new Vector2(120, 120), Vector2.zero, Pal.Gold.A(0), Art.SoftDot, "glow");
                Ui.Box(rt, new Vector2(92, 92), new Vector2(0, -3), Pal.Shadow, Art.Circle);
                var rim = Ui.Box(rt, new Vector2(90, 90), Vector2.zero, Pal.Hex(def.TintHex), Art.Circle);
                var face = Ui.Box(rt, new Vector2(80, 80), Vector2.zero, Pal.Hex("182A3E"), Art.Circle);
                Ui.Icon(rt, def.Icon, 52, new Vector2(0, 4));
                var fill = Ui.Box(rt, new Vector2(80, 80), Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.68f), Art.Circle, "cdMask");
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Radial360;
                fill.fillOrigin = (int)Image.Origin360.Top;
                fill.fillClockwise = false;
                var cdTxt = Ui.Outlined(rt, "", 24, Pal.Hex("FFE69E"), Vector2.zero, new Vector2(86, 36), Pal.Ink, 2f);
                Ui.Outlined(rt, def.Name.Length > 4 ? def.Name.Substring(0, 4) : def.Name, 17, Color.white,
                    new Vector2(0, -56), new Vector2(116, 26), Pal.Hex("0E1A28"), 1.6f);
                int slotIdx = i;
                Ui.Tap(face, () =>
                {
                    if (Blocking || B.Phase != Phase.Running) return;
                    if (!B.CastMech(slotIdx)) { Sfx.Play(Snd.Deny, 0.5f); return; }
                    Tween.Punch(rt, 0.22f, 0.14f);
                }, rt, false);
                _mechBtns.Add((slotIdx, mid, rt, rim, glow, fill, cdTxt));
                activeIdx++;
            }
        }

        void UpdateCastleMechButtons()
        {
            for (int i = 0; i < _mechBtns.Count; i++)
            {
                var b = _mechBtns[i];
                float cd = b.slotIdx < B.MechCd.Length ? B.MechCd[b.slotIdx] : 0f;
                float dur = b.slotIdx < B.MechDur.Length ? Mathf.Max(0.5f, B.MechDur[b.slotIdx]) : 1f;
                bool ready = cd <= 0.05f;
                b.fill.fillAmount = ready ? 0f : Mathf.Clamp01(cd / dur);
                b.cdTxt.text = ready ? "就绪" : $"{Mathf.CeilToInt(cd)}s";
                b.cdTxt.color = ready ? Pal.Hex("7EF28A") : Pal.Hex("FFE69E");
                b.glow.color = Pal.Gold.A(ready ? 0.34f + 0.20f * Mathf.Sin(Time.unscaledTime * 6f) : 0f);
            }
        }

        void BuildRage()
        {
            _rage = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var img = Ui.Box(_root, new Vector2(1080, 260), Vector2.zero, Pal.Red.A(0), Art.VGrad, "rage");
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(0, i == 0 ? 1 : 0);
                rt.anchorMax = new Vector2(1, i == 0 ? 1 : 0);
                rt.sizeDelta = new Vector2(0, 260);
                rt.anchoredPosition = new Vector2(0, i == 0 ? -130 : 130);
                if (i == 0) rt.localRotation = Quaternion.Euler(0, 0, 180);
                img.transform.SetAsFirstSibling();
                _rage[i] = img;
            }
        }

        // ---------------- 操作 ----------------

        void TrySummon()
        {
            if (Blocking || B.Phase != Phase.Running) return;
            if (!B.HasEmptySlot())
            {
                Sfx.Play(Snd.Deny);
                Say("防线站满了\n拖动相同乡亲合成");
                return;
            }
            if (B.SpendableCoins < B.SummonCost)
            {
                Sfx.Play(Snd.Deny);
                Tween.Punch(_coinPill, 0.2f, 0.15f);
                Ui.Toast("能量币不足", 260);
                return;
            }
            B.Summon();
            if (_guideStep == 0 || _guideStep == 1) NextGuide();
        }

        /// <summary>本局解锁书案强化所需的召唤次数：第1关降为3次（消除首次强化前的早退断崖），第2关起维持标准5次。</summary>
        int EnhanceUnlockNeed => (B != null && B.Stage != null && B.Stage.Mode == StageMode.Main && B.Stage.No == 1) ? 3 : Defs.EnhanceUnlockSummons;

        /// <summary>本局已经召唤的次数。合成会把场上人数吃掉，强化只看召唤了几次。</summary>
        bool SummonedEnough() => B.Recruited >= EnhanceUnlockNeed;

        void TryEnhance()
        {
            if (Blocking || B.Phase != Phase.Running) return;
            if (!SummonedEnough())
            {
                Sfx.Play(Snd.Deny);
                ShowEnhanceNeed();
                return;
            }
            if (B.SpendableCoins < B.EnhanceCost)
            {
                Sfx.Play(Snd.Deny);
                Tween.Punch(_coinPill, 0.2f, 0.15f);
                Ui.Toast("能量币不足", 260);
                return;
            }
            if (!B.Enhance())
            {
                Ui.Toast("所有强化都已拿满", 260);
                return;
            }
            Sfx.Play(Snd.Card);
            if (_guideStep == 4) ClearBattleGuide();
        }

        RectTransform _enhNeedTip;

        /// <summary>召唤次数不够时，提示贴在强化书正上方，点下去就能看见。</summary>
        void ShowEnhanceNeed()
        {
            string s = $"召唤{EnhanceUnlockNeed}次，才能强化";
            if (_enhNeedTip) Destroy(_enhNeedTip.gameObject);
            const float w = 456f, h = 72f;
            // 强化点击区顶边离底 288。提示底边再抬 12，和按钮同一列，略往右让左边不裁出屏幕。
            var host = Ui.Bottom(_root, -248f, 288f + 12f + h * 0.5f, new Vector2(w, h), "enhNeed");
            var bg = Ui.Skin(host, "pill", new Vector2(w, h), Vector2.zero, -1f);
            bg.raycastTarget = false;
            var label = Ui.Label(host, s, 32, Pal.Cream, Vector2.zero, new Vector2(w - 28f, h), TextAnchor.MiddleCenter, Fonts.Heavy);
            label.raycastTarget = false;
            host.SetAsLastSibling();
            Tween.Pop(host, 0.18f);
            _enhNeedTip = host;
            Tween.Run(host, 1.6f, _ => { }, () =>
            {
                if (_enhNeedTip == host) _enhNeedTip = null;
                if (host) Destroy(host.gameObject);
            });
        }

        /// <summary>v1.0.12 P0-2：仅第 1 关教学期锁 1×；教学结束后全关卡永久免费 1.5×，第 3 关起可看广告升 2.0× 极速（15 分钟/2次全天）。</summary>
        bool SpeedLocked() => _v.Auto == null && _v.Tutorial;

        void ToggleSpeed()
        {
            if (SpeedLocked())
            {
                _v.Speed = 1f;
                Sfx.Play(Snd.Deny);
                Ui.Toast("完成当前新手引导后自动开启 1.5 倍速", 200);
                return;
            }
            var s = Profile.S;
            bool canAd2x = Meta.IsSpeed2AdAvailable(B.Stage);
            bool boosted = Meta.HasSpeedBoost(s, Profile.Today, Profile.Now) || _v.Auto != null;

            // 1) 未激活 2.0× 特权时：全关卡永久免费 1.0× ↔ 1.5×；第 3 关起在 1.5× 态再点弹出 2.0× 极速特权确认卡
            if (!boosted)
            {
                if (_speedGuide != null) ClearSpeedGuide();
                if (_v.Speed < 1.2f)
                {
                    _v.Speed = 1.5f;
                    PlayerPrefs.SetInt("battle_spd_free", 1);
                    return;
                }
                if (!canAd2x)
                {
                    _v.Speed = 1f;
                    PlayerPrefs.SetInt("battle_spd_free", 0);
                    return;
                }
                OpenSpeedUnlockModal();
                return;
            }

            // 2) 2.0× 极速特权生效期：自由循环切换 1.0× → 1.5× → 2.0× → 1.0×，兼顾手速偏好并记住选择
            if (_v.Speed < 1.2f)
            {
                _v.Speed = 1.5f;
                PlayerPrefs.SetInt("battle_spd", 1);
            }
            else if (_v.Speed < 1.8f)
            {
                _v.Speed = 2f;
                PlayerPrefs.SetInt("battle_spd", 2);
            }
            else
            {
                _v.Speed = 1f;
                PlayerPrefs.SetInt("battle_spd", 0);
            }
        }

        public void OpenSpeedModalForQa() => OpenSpeedUnlockModal();
        public void ShowSpeedAdCoachForQa() => ShowSpeedAdCoach(true);

        void OpenSpeedUnlockModal()
        {
            if (Blocking) return;
            var s = Profile.S;
            Meta.RollDay(s, Profile.Today);
            int watched = Mathf.Clamp(s.AdSpeedDayCount, 0, Meta.SpeedAdDailyCap);
            bool nextFullDay = watched + 1 >= Meta.SpeedAdDailyCap;

            var c = OpenModal("speed_unlock", 0.72f);
            var dimImg = _modal.Find("dim")?.GetComponent<Image>();
            if (dimImg != null) Ui.Tap(dimImg, () => CloseModal(), null, false);

            var card = Ui.Panel(c, new Vector2(760, 588), new Vector2(0, 12));
            Ui.Ribbon(card, "极速特权", new Vector2(0, 298), 408, Pal.Hex("D68C1E"));
            var x = Ui.Icon(card, "ui/close", 82, new Vector2(344, 258), "close");
            Ui.Tap(x, () => CloseModal(), null, false);

            // 1. 顶部宋风鎏金深蓝展示台（100% 手绘九宫格 gacha_dock_gold + 精绘 3D 鎏金勋章，零程序平涂色块）
            var stage = Ui.Rect(card, "speedStage");
            stage.sizeDelta = new Vector2(668, 214);
            stage.anchoredPosition = new Vector2(0, 108);
            Ui.Skin(stage, "gacha_dock_gold", new Vector2(668, 214), Vector2.zero, 0.80f, null, "stageBg").raycastTarget = false;

            var halo = Ui.Icon(stage, "ui/fx_halo_ring", 206, new Vector2(-204, 0), "halo");
            halo.color = Pal.Gold.A(0.46f);
            halo.raycastTarget = false;
            Ui.Icon(stage, "ic_speed_2x", 150, new Vector2(-204, 0), "medallion").raycastTarget = false;

            Ui.Outlined(stage, nextFullDay ? "升级全天 2× 极速" : "开启 15 分钟 2× 极速",
                41, Pal.Hex("FFE99C"), new Vector2(94, 42), new Vector2(424, 54), Pal.Hex("241206"), 2.2f, TextAnchor.MiddleLeft);
            Ui.Label(stage, nextFullDay ? "本次看完今日全天免再看" : "今日看满 2 次 · 升级全天免费",
                23, Pal.Hex("C8D9EA"), new Vector2(94, -8), new Vector2(424, 34), TextAnchor.MiddleLeft, Fonts.Heavy).raycastTarget = false;

            // 手绘金属进度条（bar_bg + bar_gold），安静克制，彻底去掉醒目程序横框
            const float progW = 308f;
            var progBg = Ui.Skin(stage, "bar_bg", new Vector2(progW, 20), new Vector2(38, -54), -1f, null, "progBg");
            progBg.raycastTarget = false;
            if (watched > 0)
            {
                float fillW = Mathf.Clamp((progW - 10f) * watched / Meta.SpeedAdDailyCap, 24f, progW - 10f);
                var progFill = Ui.Skin(progBg.transform, "bar_gold", new Vector2(fillW, 13),
                    new Vector2(-(progW - 10f) * 0.5f + fillW * 0.5f, 0), -1f, null, "progFill");
                progFill.raycastTarget = false;
            }
            Ui.Outlined(stage, $"{watched}/{Meta.SpeedAdDailyCap}",
                23, Pal.Hex("FFD86E"), new Vector2(240, -54), new Vector2(88, 34), Pal.Hex("182432"), 1.6f, TextAnchor.MiddleLeft);

            // 2. 手绘典雅分割线 + 无框通透观影豪礼联动行（不套横框、零推销感）
            var div = Ui.Box(card, new Vector2(604, 22), new Vector2(0, -18), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider");
            div.raycastTarget = false;

            string shortHint = Meta.AdBoxShortHint(s);
            string bonusLine = $"同步计入 · {shortHint}";
            var bonusRow = Ui.Rect(card, "adBonusRow");
            bonusRow.sizeDelta = new Vector2(560, 40);
            bonusRow.anchoredPosition = new Vector2(0, -54);
            float estW = Mathf.Clamp(bonusLine.Length * 18.5f, 180f, 380f);
            Ui.Icon(bonusRow, "ic_chest_gold", 34, new Vector2(-estW * 0.5f - 14f, 1)).raycastTarget = false;
            Ui.Label(bonusRow, bonusLine, 24, Pal.Hex("8A4E16"),
                new Vector2(20f, 0), new Vector2(460, 36), TextAnchor.MiddleCenter, Fonts.Heavy).raycastTarget = false;

            // 3. 唯一主焦全宽金色行动钮（确保高转化主视觉层级）
            var cta = Ui.Btn(card, nextFullDay ? "解锁今日全天极速" : "开启 15 分钟极速", new Vector2(528, 106), new Vector2(0, -146), Pal.Gold, () =>
            {
                FakeAd("speed2", () =>
                {
                    if (this == null || _v == null || B == null || !_root) return;
                    bool fullDay = Meta.GrantSpeedBoostAd(Profile.S, Profile.Today, Profile.Now)
                        || Meta.IsSpeedFullDay(Profile.S, Profile.Today);
                    Profile.Save();
                    _hadSpeedBoost = true;
                    _v.Speed = 2f;
                    PlayerPrefs.SetInt("battle_spd", 2);
                    CloseModal();
                    Sfx.Play(Snd.Unlock, 0.85f);
                    Ui.Toast(fullDay
                        ? "已升级今日全天 ×2.0 极速！"
                        : "已开启 15 分钟 ×2.0 极速！", 220);
                });
            }, 39, "ic_ad", Pal.Hex("542F06"));
            Tween.Pop(cta, 0.24f, 0.08f);

            // 4. 下方克制次级退路（保持永久免费的 1.5×，绝不逼回 1×！）
            var cancelLbl = Ui.Label(card, "暂不需要，保持免费 1.5×", 25, Pal.Hex("7E8C9A"), new Vector2(0, -234), new Vector2(360, 48), TextAnchor.MiddleCenter);
            cancelLbl.raycastTarget = true;
            Ui.Tap(cancelLbl, () =>
            {
                if (_v != null && _v.Speed < 1.4f) _v.Speed = 1.5f;
                CloseModal();
            }, null, false);

            Tween.Pop(card, 0.24f);
        }

        // ---------------- v1.3.0 Sprint C1：吴校长智囊自动合成托管 ----------------

        public void OpenAutoHostModalForQa() => OpenAutoHostModal();

        public void OnAutoHostExpired()
        {
            var s = Profile.S;
            bool nextFullDay = s != null && (s.AdHostDayCount >= Meta.HostAdDailyCap - 1 || Meta.AdWatchToday(s) >= 5);
            Ui.Toast(nextFullDay
                ? "智囊托管时长已到期，再看 1 次升级今日全天托管！"
                : "10 分钟免费托管体验已结束，点左侧「托管」可开启 15 分钟！", 220);
        }

        void ToggleAutoHost()
        {
            if (Blocking || _v == null || B == null || B.Phase != Phase.Running) return;
            var s = Profile.S;
            Meta.RollDay(s, Profile.Today);
            if (!Meta.IsAutoHostUnlocked(s, B.Stage))
            {
                Sfx.Play(Snd.Deny);
                Ui.Toast($"通关第 {Meta.HostUnlockCleared} 关解锁吴校长托管", 200);
                return;
            }
            if (_v.AutoHostOn)
            {
                _v.AutoHostOn = false;
                Sfx.Play(Snd.Tap, 0.65f);
                Ui.Toast("已暂停吴校长托管，切换回手动操作", 200);
                return;
            }
            if (Meta.HasAutoHost(s, Profile.Today, Profile.Now))
            {
                _v.AutoHostOn = true;
                Sfx.Play(Snd.Unlock, 0.75f);
                Say("军师已接手召唤与合星，三选一留给村长亲决！", 2.2f);
                return;
            }
            OpenAutoHostModal();
        }

        void OpenAutoHostModal()
        {
            if (Blocking) return;
            var s = Profile.S;
            Meta.RollDay(s, Profile.Today);
            bool canTrial = Meta.CanClaimFreeHostTrial(s, B.Stage);
            int watched = Mathf.Clamp(s.AdHostDayCount, 0, Meta.HostAdDailyCap);
            bool nextFullDay = !canTrial && watched + 1 >= Meta.HostAdDailyCap;

            var c = OpenModal("auto_host", 0.72f);
            var dimImg = _modal.Find("dim")?.GetComponent<Image>();
            if (dimImg != null) Ui.Tap(dimImg, () => CloseModal(), null, false);

            var card = Ui.Panel(c, new Vector2(760, 588), new Vector2(0, 12));
            Ui.Ribbon(card, "吴校长托管", new Vector2(0, 298), 440, Pal.Hex("1D8A5E"));
            var x = Ui.Icon(card, "ui/close", 82, new Vector2(344, 258), "close");
            Ui.Tap(x, () => CloseModal(), null, false);

            // 1. 顶部宋风鎏金深蓝展示台（gacha_dock_gold + 智多星吴校长立绘 + 精炼承诺 < 30字）
            var stage = Ui.Rect(card, "hostStage");
            stage.sizeDelta = new Vector2(668, 214);
            stage.anchoredPosition = new Vector2(0, 108);
            Ui.Skin(stage, "gacha_dock_gold", new Vector2(668, 214), Vector2.zero, 0.80f, null, "stageBg").raycastTarget = false;

            var halo = Ui.Icon(stage, "ui/fx_halo_ring", 206, new Vector2(-204, 0), "halo");
            halo.color = Pal.Hex("7CFFB2").A(0.46f);
            halo.raycastTarget = false;
            Ui.Icon(stage, "hero_wuyong", 168, new Vector2(-204, 4), "wuyong").raycastTarget = false;

            string titleTxt = canTrial ? "免费体验 10 分钟托管"
                : nextFullDay ? "升级全天智囊托管" : "开启 15 分钟智囊托管";
            string subTxt = canTrial ? "自动召唤并合星 · 三选一留给你亲选"
                : nextFullDay ? "本次看完今日全天免再看 · 仅停三选一"
                : "自动召唤合星 · 看满 2 次升级全天免费";
            Ui.Outlined(stage, titleTxt, 39, Pal.Hex("FFE99C"), new Vector2(94, 42), new Vector2(432, 54), Pal.Hex("10261C"), 2.2f, TextAnchor.MiddleLeft);
            Ui.Label(stage, subTxt, 22, Pal.Hex("C8E8DC"), new Vector2(94, -8), new Vector2(432, 34), TextAnchor.MiddleLeft, Fonts.Heavy).raycastTarget = false;

            // 手绘金属进度条（bar_bg + bar_gold），右侧预留足量留白绝不顶字
            const float progW = 286f;
            var progBg = Ui.Skin(stage, "bar_bg", new Vector2(progW, 20), new Vector2(24, -54), -1f, null, "progBg");
            progBg.raycastTarget = false;
            int barFillCnt = canTrial ? 0 : watched;
            if (barFillCnt > 0)
            {
                float fillW = Mathf.Clamp((progW - 10f) * barFillCnt / Meta.HostAdDailyCap, 24f, progW - 10f);
                var progFill = Ui.Skin(progBg.transform, "bar_gold", new Vector2(fillW, 13),
                    new Vector2(-(progW - 10f) * 0.5f + fillW * 0.5f, 0), -1f, null, "progFill");
                progFill.raycastTarget = false;
            }
            Ui.Outlined(stage, canTrial ? "首试免费" : $"{watched}/{Meta.HostAdDailyCap}",
                22, canTrial ? Pal.Hex("98FFB4") : Pal.Hex("FFD86E"), new Vector2(236, -54), new Vector2(116, 34), Pal.Hex("182432"), 1.6f, TextAnchor.MiddleLeft);

            // 2. 手绘典雅分割线 + 无框通透观影豪礼/白银畅玩联动行（按真实字宽精准摆图标，零叠字）
            var div = Ui.Box(card, new Vector2(604, 22), new Vector2(0, -18), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider");
            div.raycastTarget = false;

            string bonusLine = canTrial
                ? "首次零广告试用 · 满 6 次观影享全天白银畅玩"
                : $"同步计入 · {Meta.AdBoxShortHint(s)}";
            var bonusRow = Ui.Rect(card, "adBonusRow");
            bonusRow.sizeDelta = new Vector2(640, 40);
            bonusRow.anchoredPosition = new Vector2(0, -54);
            var bonusLbl = Ui.Label(bonusRow, bonusLine, 22, Pal.Hex("8A4E16"),
                new Vector2(20f, 0), new Vector2(560, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
            bonusLbl.raycastTarget = false;
            float textW = Mathf.Clamp(bonusLbl.preferredWidth, 180f, 520f);
            Ui.Icon(bonusRow, canTrial ? "ic_crown" : "ic_chest_gold", 30, new Vector2(20f - textW * 0.5f - 22f, 1)).raycastTarget = false;

            // 3. 唯一主焦全宽行动钮（首试翡翠免费按钮 / 后续金色观影按钮）
            string ctaTxt = canTrial ? "免费试用 10 分钟" : nextFullDay ? "解锁今日全天托管" : "开启 15 分钟托管";
            Color ctaCol = canTrial ? Pal.Green : Pal.Gold;
            var cta = Ui.Btn(card, ctaTxt, new Vector2(528, 106), new Vector2(0, -146), ctaCol, () =>
            {
                if (canTrial)
                {
                    if (!Meta.ClaimFreeHostTrial(Profile.S, Profile.Now, B.Stage)) return;
                    Profile.Save();
                    _v.AutoHostOn = true;
                    CloseModal();
                    Sfx.Play(Snd.Unlock, 0.85f);
                    Say("军师已接手召唤与合星，三选一留给村长亲决！", 2.4f);
                    Ui.Toast("已开启 10 分钟免费智囊托管！", 220);
                    return;
                }
                FakeAd("auto_host", () =>
                {
                    if (this == null || _v == null || B == null || !_root) return;
                    bool fullDay = Meta.GrantAutoHostAd(Profile.S, Profile.Today, Profile.Now)
                        || Meta.IsAutoHostFullDay(Profile.S, Profile.Today);
                    Profile.Save();
                    _v.AutoHostOn = true;
                    CloseModal();
                    Sfx.Play(Snd.Unlock, 0.85f);
                    Say("军师已接手召唤与合星，三选一留给村长亲决！", 2.4f);
                    Ui.Toast(fullDay ? "已升级今日全天吴校长托管！" : "已开启 15 分钟吴校长托管！", 220);
                });
            }, 39, canTrial ? null : "ic_ad", canTrial ? Color.white : Pal.Hex("542F06"));
            Tween.Pop(cta, 0.24f, 0.08f);

            // 4. 克制次级退路
            var cancelLbl = Ui.Label(card, "暂不需要，继续手动操作", 25, Pal.Hex("7E8C9A"), new Vector2(0, -234), new Vector2(360, 48), TextAnchor.MiddleCenter);
            cancelLbl.raycastTarget = true;
            Ui.Tap(cancelLbl, () => CloseModal(), null, false);

            Tween.Pop(card, 0.24f);
        }

        // ---------------- 每帧 ----------------

        void Update()
        {
            if (_v == null || B == null) return;
            MaybeShowRoster();
            float dt = Time.unscaledDeltaTime;
            _wave.text = B.Stage.Mode == StageMode.Endless ? $"无尽 · 第{Mathf.Max(1, B.Wave)}波" : $"波次：{Mathf.Max(1, B.Wave)}/{B.Stage.Waves}";
            int sec = Mathf.FloorToInt(B.Time);
            _timer.text = $"{sec / 60}:{sec % 60:00}";
            var sv = Profile.S;
            bool spdLocked = SpeedLocked();
            bool canAd2x = Meta.IsSpeed2AdAvailable(B.Stage);
            int remSec = Meta.SpeedBoostRemainSec(sv, Profile.Today, Profile.Now);
            bool boosted = remSec > 0 || _v.Auto != null;
            if (spdLocked && _v.Speed > 1.01f) _v.Speed = 1f;
            else if (!spdLocked && !boosted && _v.Speed > 1.75f)
            {
                // 15 分钟 2× 到期温和回落到永久免费的 1.5×，不再强行打回 1.0×！
                _v.Speed = 1.5f;
                if (_hadSpeedBoost)
                {
                    _hadSpeedBoost = false;
                    Ui.Toast("15 分钟 2× 极速已到期，已切回免费 1.5×，再看 1 次升级全天 2×！", 220);
                }
            }
            else if (boosted) _hadSpeedBoost = true;

            bool fast2 = _v.Speed > 1.75f;
            bool fast = _v.Speed > 1.01f;
            _speedText.text = fast2 ? "×2" : fast ? "×1.5" : "×1";
            _speedHex.color = fast2 ? Pal.Hex("C84828") : fast ? Pal.Hex("D88424") : Pal.Hex("162638").A(0.86f);
            if (_speedAdMark != null)
                _speedAdMark.SetActive(!spdLocked && canAd2x && !boosted);
            if (_speedSub != null)
            {
                if (spdLocked) _speedSub.text = "";
                else if (boosted)
                {
                    if (remSec == int.MaxValue || _v.Auto != null) { _speedSub.text = "全天"; _speedSub.color = Pal.Hex("98FFB4"); }
                    else { _speedSub.text = $"{remSec / 60}:{remSec % 60:00}"; _speedSub.color = Pal.Hex("FFE47A"); }
                }
                else if (!canAd2x) { _speedSub.text = "免费"; _speedSub.color = Pal.Hex("98FFB4"); }
                else
                {
                    _speedSub.text = sv.AdSpeedDayCount >= 1 ? "升全天" : "升2×";
                    _speedSub.color = Pal.Hex("FFE47A");
                }
            }

            // v1.3.0 C1：刷新左侧第4枚六角「托管」钮与翠玉状态铭牌
            if (_hostRoot != null)
            {
                bool hostShow = !_v.Tutorial && Meta.IsAutoHostUnlocked(sv, B.Stage);
                if (_hostRoot.gameObject.activeSelf != hostShow) _hostRoot.gameObject.SetActive(hostShow);
                if (hostShow)
                {
                    int hRem = Meta.AutoHostRemainSec(sv, Profile.Today, Profile.Now);
                    bool hActive = _v.AutoHostOn && hRem > 0;
                    bool hTrial = Meta.CanClaimFreeHostTrial(sv, B.Stage);
                    _hostHex.color = hActive ? Pal.Hex("1A8F5E") : Pal.Hex("162638").A(0.86f);
                    if (_hostRing != null)
                        _hostRing.color = hActive
                            ? Color.Lerp(Pal.Hex("68F2A6"), Pal.Hex("D6FFE8"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f))
                            : Pal.Hex("6D8EAE").A(0.75f);
                    if (_hostAdMark != null)
                        _hostAdMark.SetActive(hRem <= 0 && !hTrial);
                    if (_hostSub != null)
                    {
                        if (hActive)
                        {
                            _hostSub.text = hRem == int.MaxValue ? "全天·开" : $"{hRem / 60}:{hRem % 60:00}";
                            _hostSub.color = Pal.Hex("98FFB4");
                        }
                        else if (hRem > 0)
                        {
                            _hostSub.text = hRem == int.MaxValue ? "全天" : "点此开";
                            _hostSub.color = Pal.Hex("98FFB4");
                        }
                        else if (hTrial)
                        {
                            _hostSub.text = "试用10m";
                            _hostSub.color = Pal.Hex("98FFB4");
                        }
                        else
                        {
                            _hostSub.text = sv.AdHostDayCount >= 1 ? "升全天" : "开托管";
                            _hostSub.color = Pal.Hex("FFE47A");
                        }
                    }
                }
            }
            if (_hostBanner != null)
            {
                bool showHostBan = _v.AutoHostOn && B.Phase == Phase.Running && !Blocking && !InfoOpen
                    && (_rageTag == null || !_rageTag.gameObject.activeSelf);
                if (_hostBanner.gameObject.activeSelf != showHostBan) _hostBanner.gameObject.SetActive(showHostBan);
            }
            if (_statsOpen && _stats != null)
            {
                bool show = B.Phase == Phase.Running && !Blocking && !InfoOpen;
                if (_stats.gameObject.activeSelf != show) _stats.gameObject.SetActive(show);
                if (show) RefreshStats();
            }

            if (B.Phase == Phase.Victory || B.Phase == Phase.Defeat)
            {
                _coinInFlight = 0;
                B.FlushHeldCoins();
                _shownCoins = Mathf.Max(0, B.Coins);
            }
            else
            {
                int coinTarget = Mathf.Max(0, B.Coins - _coinInFlight);
                int coinGap = coinTarget - _shownCoins;
                if (coinGap < 0)
                {
                    float step = Mathf.Max(1f, -coinGap * 14f * dt);
                    _shownCoins = (int)Mathf.MoveTowards(_shownCoins, coinTarget, step);
                }
            }
            _coins.text = Ui.Num(_shownCoins);
            _coins.color = Color.white;

            float hp = B.WallMax > 0 ? Mathf.Clamp01(B.Wall / B.WallMax) : 0;
            _shownHp = Mathf.MoveTowards(_shownHp, hp, dt * 2f);
            _ghostHp = _ghostHp < _shownHp ? _shownHp : Mathf.MoveTowards(_ghostHp, _shownHp, dt * 0.35f);
            _hpFill.rectTransform.sizeDelta = new Vector2(HpW * Mathf.Max(0.03f, _shownHp), HpH);
            _hpGhost.rectTransform.sizeDelta = new Vector2(HpW * Mathf.Max(0.03f, _ghostHp), HpH);
            _hpFill.color = hp > 0.5f ? Pal.Hex("45C531") : hp > 0.25f ? Pal.Hex("E8B830") : Pal.Hex("E2483A");
            _hpText.text = B.WallShield > 0.5f
                ? $"{Mathf.CeilToInt(B.Wall)} <color=#7BE8FF>+{Mathf.CeilToInt(B.WallShield)}</color>"
                : Mathf.CeilToInt(B.Wall).ToString();

            RefreshSummonEnhance();
            float cd = Mathf.Max(0.5f, B.LordDur);
            // 满圈（正好 1）时径向填充的网格会粘住，下一轮不再转。停在 0.999。
            float charge = Mathf.Clamp(1f - B.LordT / cd, 0f, 0.999f);
            if (_lordFill.fillAmount > 0.99f && charge < 0.5f)
            {
                _lordFill.fillMethod = Image.FillMethod.Horizontal;
                _lordFill.fillAmount = 0f;
                _lordFill.fillMethod = Image.FillMethod.Radial360;
                _lordFill.fillOrigin = (int)Image.Origin360.Top;
                _lordFill.fillClockwise = true;
            }
            _lordFill.fillAmount = charge;
            _lordCd.text = B.LordT > 0.5f ? $"{Mathf.CeilToInt(B.LordT)}s" : "";
            _lordGlow.color = Pal.Gold.A(B.LordT < 3f ? 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f) : 0);
            UpdateCastleMechButtons();
            UpdateOpeningShout();
            UpdateComboHud(dt);
            UpdateWallRescueButton();

            UpdateBubble(dt);
            if (_info && ((_infoT -= dt) <= 0 || (_infoSlot != null && _infoSlot.Unit == null))) CloseInfo();
            UpdateEnemyInfo();
            SyncPerks();
            if (_rageT > 0)
            {
                float a = 0.5f + 0.18f * Mathf.Sin(Time.unscaledTime * 4f);
                foreach (var r in _rage) r.color = Pal.Red.A(a);
            }
            if (_bannerBusy > 0) _bannerBusy -= dt;
            else if (_banners.Count > 0 && !Blocking) _banners.Dequeue()();
            _announceGroup.alpha = Mathf.MoveTowards(_announceGroup.alpha, Blocking || InfoOpen ? 0 : 1, dt * 10f);
            if (_info && !Blocking) _info.SetAsLastSibling();
            UpdatePhase(dt);
            UpdateGuide();
            UpdateSpeedGuide(dt);
            MaybeShowSpeedAdCoach();
            UpdateSilentCoach(dt);
            UpdateWinGuide(dt);
            if (_gm)
            {
                bool done = B.Phase == Phase.Victory || B.Phase == Phase.Defeat;
                _gm.gameObject.SetActive(!done && _gmPanel == null && !Blocking && !InfoOpen);
                if (_gm.gameObject.activeSelf) _gm.SetAsLastSibling();
            }
        }

        void UpdateBubble(float dt)
        {
            if (_bubbleT <= 0) return;
            _bubbleT -= dt;
            if (_bubbleT <= 0) _bubble.gameObject.SetActive(false);
        }

        public void Say(string s, float dur = 2.2f)
        {
            _bubbleText.text = s;
            _bubble.gameObject.SetActive(true);
            _bubble.SetAsLastSibling();
            _bubble.localScale = Vector3.one;
            Tween.Pop(_bubble, 0.25f);
            _bubbleT = dur;
        }

        // ---------------- 视图回调 ----------------

        public void OnSummon()
        {
            if (_sumBtn == null) return;
            _sumBtn.localScale = Vector3.one;
            Tween.Punch(_sumBtn, 0.15f, 0.08f);
        }

        public void OnLordSkill()
        {
            Tween.Punch(_lordBadge, 0.3f, 0.25f);
        }

        public void OnSlotAdded()
        {
            Say("兵团壮大\n扩建防线！");
        }

        public void OnWallHit()
        {
            Tween.Punch(_hpBar, 0.12f, 0.025f);
        }

        public void PunchCoins() => Tween.Punch(_coinPill, 0.16f, 0.12f);

        bool BattleOver => B != null && (B.Phase == Phase.Victory || B.Phase == Phase.Defeat);

        /// <summary>银币离手：账上先挂住，数字先别涨，也不能拿去花。</summary>
        public void HoldCoin(int amount)
        {
            if (amount <= 0 || BattleOver) return;
            _coinInFlight += amount;
            B.HoldCoins(amount);
        }

        /// <summary>银币落到银币点：这一下就入账，数字跟上，召唤和强化马上能花。</summary>
        public void ArriveCoin(int amount)
        {
            if (amount <= 0 || BattleOver) return;
            _coinInFlight = Mathf.Max(0, _coinInFlight - amount);
            B.ReleaseCoins(amount);
            SnapSpendableCoins();
            if (_coinPill) Tween.Punch(_coinPill, 0.2f, 0.16f);
        }

        /// <summary>飞不动了的银币：不飘，直接入账。</summary>
        public void QueueCoin(int amount)
        {
            if (amount <= 0 || BattleOver) return;
            SnapSpendableCoins();
            PunchCoins();
        }

        /// <summary>把左下角余额拨到当前能花的数，并立刻重刷召唤、强化。</summary>
        void SnapSpendableCoins()
        {
            _shownCoins = Mathf.Max(0, B.Coins - _coinInFlight);
            if (_coins)
            {
                _coins.text = Ui.Num(_shownCoins);
                _coins.color = Color.white;
            }
            RefreshSummonEnhance();
        }

        void RefreshSummonEnhance()
        {
            bool canSum = B.CanSummon;
            _sumCost.text = Ui.Num(B.SummonCost);
            _sumCost.color = canSum ? Color.white : B.SpendableCoins >= B.SummonCost ? Pal.Hex("AFC2D4") : Pal.Hex("FF5C52");
            _sumRim.color = canSum ? Pal.Hex("E8C060") : Pal.Hex("5A7692");
            _sumFace.color = canSum ? Pal.Hex("182D44") : Pal.Hex("152436");
            _sumBevel.color = canSum ? Pal.Hex("2D5278") : Pal.Hex("223850");
            _sumLabel.color = canSum ? Pal.Hex("FFE68A") : Pal.Hex("DCEAF8");
            _sumGlow.color = Pal.Gold.A(canSum ? 0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 0);

            bool canEnh = B.CanEnhance && SummonedEnough();
            _enhCost.text = Ui.Num(B.EnhanceCost);
            _enhCost.color = canEnh ? Color.white : B.SpendableCoins >= B.EnhanceCost ? Pal.Hex("AFC2D4") : Pal.Hex("FF5C52");
            _enhRim.color = canEnh ? Pal.Hex("E8C060") : Pal.Hex("5A7692");
            _enhFace.color = canEnh ? Pal.Hex("182D44") : Pal.Hex("152436");
            _enhBevel.color = canEnh ? Pal.Hex("2D5278") : Pal.Hex("223850");
            _enhLabel.color = canEnh ? Pal.Hex("FFE68A") : Pal.Hex("DCEAF8");
            _enhGlow.color = Pal.Gold.A(canEnh ? 0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 0);
            if (_v.Book)
            {
                _bookLitK = Mathf.MoveTowards(_bookLitK, canEnh ? 1f : 0f, Time.unscaledDeltaTime * 5.5f);
                float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
                if (!Tween.IsPunching(_v.Book))
                    _v.Book.localScale = _bookBaseScale * (1f + _bookLitK * (0.012f + 0.024f * breath));
                _v.Book.localPosition = _bookBasePos + new Vector3(0f, _bookLitK * 0.025f * (breath - 0.5f), 0f);
                if (_v.BookLit)
                    _v.BookLit.color = Color.white.A(_bookLitK * (0.86f + 0.14f * breath));
                if (_v.BookAura)
                {
                    _v.BookAura.color = Pal.Hex("5CF2FF").A(_bookLitK * (0.14f + 0.16f * breath));
                    float asx = 0.78f + 0.14f * breath;
                    float asy = 0.52f + 0.10f * breath;
                    _v.BookAura.transform.localScale = new Vector3(asx, asy, 1f);
                }
            }
            _leaderText.text = B.Slots.Count >= Layout.MaxSlots ? "已满" : $"{Defs.SummonsPerSlot - B.SummonsToNextSlot}/{Defs.SummonsPerSlot}";
        }

        /// <summary>波次自然连续演进，仅静默更新顶部「波次：X/10」，绝不弹出任何波次大字或倒计时框。</summary>
        public void OnWave(int w) { }

        public void OnWaveClear(int w) { }

        public void Rage()
        {
            _rageT = 999f;
            if (_rageTag.gameObject.activeSelf) return;
            _rageTag.gameObject.SetActive(true);
            Tween.Pop(_rageTag, 0.35f);
        }

        public void SyncBoss(Enemy boss)
        {
            bool on = boss != null;
            if (_bossAlive != on)
            {
                _bossAlive = on;
                if (!on) Sfx.PlayMusic(Bgm.Battle);
            }
        }

        /// <summary>横幅：深色长条从右滑入，停一下再滑出。</summary>
        public void Banner(string title, string sub, Color accent, string icon, bool small = false)
        {
            _banners.Enqueue(() => ShowBanner(title, sub, accent, icon, small));
        }

        void ShowBanner(string title, string sub, Color accent, string icon, bool small)
        {
            _bannerBusy = 1.5f;
            float h = small ? 200f : 228f;
            float w = 1040f;
            var band = Ui.Rect(_announce, "banner");
            band.anchorMin = band.anchorMax = new Vector2(0.5f, 1f);
            band.sizeDelta = new Vector2(w, h);
            band.anchoredPosition = new Vector2(0, -(_st + 640));
            var group = band.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Ui.Box(band, new Vector2(w, h), Vector2.zero, Pal.Hex("0F1C2A").A(0.92f), Art.White);
            Ui.Box(band, new Vector2(w, 5), new Vector2(0, h * 0.5f - 2.5f), accent, Art.White);
            Ui.Box(band, new Vector2(w, 5), new Vector2(0, -h * 0.5f + 2.5f), accent, Art.White);
            var content = Ui.Rect(band, "content");
            content.sizeDelta = band.sizeDelta;
            float iconSize = small ? 136f : 176f;
            float textLeft = -w * 0.5f + 28f;
            if (icon != null)
            {
                float iconX = -w * 0.5f + 20f + iconSize * 0.5f;
                Ui.Icon(content, icon, iconSize, new Vector2(iconX, 0));
                textLeft = iconX + iconSize * 0.5f + 16f;
            }
            float textRight = w * 0.5f - 28f;
            float textW = Mathf.Max(240f, textRight - textLeft);
            float textCx = (textLeft + textRight) * 0.5f;
            string[] lines = string.IsNullOrEmpty(sub) ? new string[0] : sub.Split('\n');
            int titleSize = small ? 46 : 64;
            int subSize = small ? 30 : 32;
            // 框高必须盖住字体行高。竖向截断时，框比行高矮一点，Unity 会把整行丢掉，横幅就只剩空底。
            float titleY = lines.Length > 1 ? 46f : 22f;
            var titleTx = Ui.Outlined(content, title, titleSize, accent == Pal.TealDeep ? Pal.Hex("FFE9A8") : Pal.Hex("FFE08A"), new Vector2(textCx, titleY), new Vector2(textW, 72f), accent.Mul(0.45f), 3.2f);
            titleTx.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleTx.verticalOverflow = VerticalWrapMode.Overflow;
            float lineH = 40f;
            float subY = lines.Length > 1 ? -6f : -36f;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = Ui.Label(content, lines[i], subSize, Pal.Cream, new Vector2(textCx, subY - i * lineH), new Vector2(textW, lineH), TextAnchor.MiddleCenter);
                line.horizontalOverflow = HorizontalWrapMode.Overflow;
                line.verticalOverflow = VerticalWrapMode.Overflow;
            }
            Tween.Run(band, 1.5f, k =>
            {
                float x = k < 0.18f ? Mathf.Lerp(1100, 0, Tween.OutCubic(k / 0.18f)) : k > 0.85f ? Mathf.Lerp(0, -1100, Tween.InCubic((k - 0.85f) / 0.15f)) : 0;
                content.anchoredPosition = new Vector2(x, 0);
                group.alpha = k < 0.1f ? k / 0.1f : k > 0.9f ? (1 - k) / 0.1f : 1;
            }, () => Destroy(band.gameObject));
        }

        public void ChestDrop(Vector2 world)
        {
            _reelsDelay = 1.0f;
            var fx = WorldFx.I;
            fx.Burst(Art.SoftDot, world + new Vector2(0, 0.5f), 2.5f, 0.6f, 9500, Pal.Gold.A(0.9f));
            fx.Fly(Art.Img("ic_chest"), world + new Vector2(0, 0.4f), new Vector2(0, 1.2f), 1.2f, 0.85f, 1.5f);
            fx.Sparks(Art.Img("fx_star"), world + new Vector2(0, 0.4f), 10, 0.35f, 3.5f, Color.white, 0.6f, 9600, 2f);
            Sfx.Play(Snd.Jackpot, 0.5f);
        }

        RectTransform _mergeTip;
        Text _mergeTipText;
        readonly HashSet<EnemyKind> _flashedNew = new HashSet<EnemyKind>();
        RectTransform _newEnemyCard;

        /// <summary>拖拽悬停到可合成目标格上方时，浮出合成结果与辅助奖励预览。</summary>
        public void ShowMergePreview(Slot from, Slot to)
        {
            if (from?.Unit == null || to?.Unit == null) { HideMergePreview(); return; }
            if (_mergeTip == null)
            {
                _mergeTip = Ui.Rect(_root, "mergePreview");
                _mergeTip.sizeDelta = new Vector2(360, 56);
                Ui.Pill(_mergeTip, new Vector2(380, 56), Vector2.zero, Ui.PillStyle.Obsidian, "mergeBg");
                _mergeTipText = Ui.Outlined(_mergeTip, "", 24, Color.white, new Vector2(0, 1), new Vector2(336, 40), Pal.Ink, 1.5f);
            }
            int nextStar = to.Unit.Star + 1;
            bool wild = from.Unit.Wild || to.Unit.Wild;
            bool sup = from.Unit.Def.Kind == Role.Support || to.Unit.Def.Kind == Role.Support;
            string label = nextStar >= 4 ? "合成 → 满星觉醒！" : $"合成 → ★{nextStar} 随机乡亲";
            if (wild) label = $"易容百搭 → ★{nextStar}";
            if (sup) label += $" <color=#7CF29A>+{14 * nextStar}银</color>";
            _mergeTipText.text = label;
            Vector3 sp = Game.Cam.WorldToScreenPoint(to.Pos.ToV() + new Vector2(0, 1.28f));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, sp, null, out var lp);
            _mergeTip.anchoredPosition = lp;
            _mergeTip.gameObject.SetActive(true);
            _mergeTip.SetAsLastSibling();
        }

        public void HideMergePreview()
        {
            if (_mergeTip) _mergeTip.gameObject.SetActive(false);
        }

        /// <summary>首次遭遇未收录的特殊外星军时，右上角滑出 2.6 秒非阻塞弱点快闪卡。</summary>
        public void NotifyNewEnemy(EnemyDef d)
        {
            if (_v.Auto != null || !_flashedNew.Add(d.Kind)) return;
            if (_newEnemyCard) Destroy(_newEnemyCard.gameObject);
            float cardX = _mechBtns != null && _mechBtns.Count > 0 ? 184f : 292f;
            var card = TopRt(cardX, 286, new Vector2(420, 108), "newEnemyFlash");
            _newEnemyCard = card;
            var cg = card.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            Ui.Box(card, new Vector2(420, 104), new Vector2(0, -4), Pal.Shadow, Art.RoundedSmall);
            Ui.Box(card, new Vector2(416, 100), Vector2.zero, Pal.Hex("E5A832"), Art.RoundedSmall);
            Ui.Box(card, new Vector2(408, 92), Vector2.zero, Pal.Hex("15283C").A(0.95f), Art.RoundedSmall);
            Ui.Icon(card, d.Art, 78, new Vector2(-156, 2));
            Ui.Outlined(card, $"新敌情 · {d.Name}", 25, Pal.Hex("FFE27A"), new Vector2(36, 22), new Vector2(288, 34), Pal.Ink, 1.6f, TextAnchor.MiddleLeft);
            string tip = EnemyText.Counter(d);
            if (string.IsNullOrEmpty(tip)) tip = d.Desc;
            var body = Ui.Label(card, tip, 21, Pal.Cream, new Vector2(36, -18), new Vector2(288, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
            MetaUi.Fit(body, 17);
            Tween.Pop(card, 0.24f);
            Tween.Run(card, 2.8f, k => { if (k > 0.82f) cg.alpha = (1f - k) / 0.18f; }, () => { if (card) Destroy(card.gameObject); });
        }

        Slot _infoSlot;
        const float InfoDur = 6f;

        /// <summary>
        /// 参考视频：点中乡亲，顶部铺满一块深蓝信息面板（立绘卡 + 攻击力 + 定位 + 技能名/冷却/描述 + 六边形技能槽），
        /// 地面同时亮出攻击范围圈、所在格变蓝。点技能槽切换说明，点空地或超时收起。
        /// </summary>
        public void SlotInfo(Slot s, int tab = 0)
        {
            var u = s.Unit;
            if (u == null) return;
            ClosePerk();
            _infoLord = false;
            bool fresh = _info == null || _infoSlot != s;
            if (_info) Destroy(_info.gameObject);
            if (_infoEnemy != null) _v.MarkEnemy(-1, 0f);
            _infoEnemy = null;
            _infoEnemyHp = null;
            _infoSlot = s;
            var d = u.Def;
            const float W = 1044, H = 396;
            _info = TopRt(0, 386, new Vector2(W, H), "info");
            _info.SetAsLastSibling();
            Ui.Fill(_info, Color.clear, true, "eat");
            Ui.Box(_info, new Vector2(W, H), new Vector2(0, -8), Pal.Shadow, Art.Rounded);
            Ui.Box(_info, new Vector2(W, H), Vector2.zero, Pal.Hex("101E2E"), Art.Rounded);
            Ui.Box(_info, new Vector2(W - 8, H - 8), Vector2.zero, Pal.Hex("6B92B8"), Art.Rounded);
            Ui.Box(_info, new Vector2(W - 14, H - 14), Vector2.zero, Pal.Hex("1C2F44"), Art.Rounded);

            // 左侧立绘卡（统一五阶高清雕花品质卡框 + 星级徽标，与局外名册 100% 同品质皮肤）
            var card = new Vector2(-386, 0);
            MetaUi.Card(_info, MetaUi.RarityCard(d.Rarity), new Vector2(226, 354), card);
            Ui.Box(_info, new Vector2(150, 30), card + new Vector2(0, -40), new Color(0.05f, 0.08f, 0.14f, 0.30f), Art.GroundShadow);
            var infoArt = Ui.Icon(_info, d.Art, 178, Vector2.zero);
            infoArt.rectTransform.pivot = new Vector2(0.5f, 0f);
            infoArt.rectTransform.anchoredPosition = card + new Vector2(0, -42);
            for (int i = 0; i < u.Star; i++)
                Ui.Icon(_info, "ic_star", 34, card + new Vector2((i - (u.Star - 1) * 0.5f) * 30, -82));
            Ui.Box(_info, new Vector2(186, 50), card + new Vector2(0, -134), new Color(0.06f, 0.10f, 0.16f, 0.72f), Art.Pill);
            Ui.Outlined(_info, d.Name, 32, d.Rarity >= 4 ? Pal.Hex("FFF1B4") : Color.white, card + new Vector2(0, -133), new Vector2(182, 48), Pal.Ink, 2f);

            // 第一层（顶行）：实时攻击力（与局外详情页完全同源） + 定位稀有度 + 右上关闭钮
            float atk = B.SlotHeroAtk(s);
            var row = new Vector2(130, 146);
            Ui.Box(_info, new Vector2(746, 58), row, Pal.Hex("132233"), Art.Rounded);
            Ui.Icon(_info, "ic_sword", 44, row + new Vector2(-334, 0));
            Ui.Label(_info, $"攻击力 {Ui.Num(atk)}", 32, Color.white, row + new Vector2(-194, 0), new Vector2(236, 52), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Box(_info, new Vector2(46, 46), row + new Vector2(-42, 0), Pal.Hex("2D4C6E"), Art.Circle);
            Ui.Icon(_info, d.AtkIcon, 34, row + new Vector2(-42, 0));
            string roleStr = $"{d.Role} · {d.RarityName}";
            if (u.Wild) roleStr += " · <color=#6CF2E8>百搭</color>";
            else if (B.IsAwakened(u.Hero)) roleStr += " · <color=#FFE066>已觉醒</color>";
            Ui.Label(_info, roleStr, 26, Pal.Hex("DCEAF8"), row + new Vector2(92, 1), new Vector2(210, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
            // 反痛点「换将令」：每局 1 次，可将 ≥2 星乡亲（尤其是卡手的高星辅助）重随为同星输出乡亲
            if (B.CanSwapUnit(s.Index))
            {
                bool freeForSup = d.Kind == Role.Support;
                var swapBtn = Ui.Btn(_info, freeForSup ? "换将(免)" : "换将令", new Vector2(150, 48), row + new Vector2(248, 0),
                    freeForSup ? Pal.Gold : Pal.Teal, () =>
                    {
                        int idx = s.Index;
                        Action doSwap = () =>
                        {
                            if (!B.SwapUnit(idx)) return;
                            CloseInfo();
                            Sfx.Play(Snd.Reveal, 0.8f);
                            Say($"换将令生效！\n变身为 {B.Slots[idx].Unit.Def.Name}");
                        };
                        if (freeForSup) doSwap();
                        else FakeAd("swap_unit", doSwap);
                    }, 24, freeForSup ? null : "ic_ad");
            }
            var closeX = Ui.Box(_info, new Vector2(46, 46), new Vector2(W * 0.5f - 36, H * 0.5f - 36), Pal.Hex("29425C"), Art.Circle, "x");
            Ui.Label(closeX.transform, "×", 32, Color.white, new Vector2(0, 2), new Vector2(46, 46), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Tap(closeX, () => CloseInfo(), closeX.transform, false);

            // 第二层（独立技能说明区，底边止于 y = -66，绝不与下方技能槽重叠！）
            var sk = Skill(u, tab, atk);
            var blk = new Vector2(130, 20);
            Ui.Box(_info, new Vector2(746, 174), blk, Pal.Hex("132233"), Art.Rounded);
            Ui.Outlined(_info, sk.Name, 34, sk.Locked ? Pal.Hex("8CA2B8") : Color.white, blk + new Vector2(-176, 58), new Vector2(368, 44), Pal.Hex("0C1622"), 2f, TextAnchor.MiddleLeft);
            string cd = sk.Cd <= 0 ? "" : sk.Cut > 0.05f
                ? $"冷却：<color=#FFB648>{sk.Cd:0.0#}s</color><color=#7DE35A>-{sk.Cut:0.0#}s</color>"
                : $"冷却：<color=#FFB648>{sk.Cd:0.0#}s</color>";
            Ui.Label(_info, cd, 26, Pal.Hex("D7E6F5"), blk + new Vector2(196, 58), new Vector2(320, 42), TextAnchor.MiddleRight, Fonts.Heavy);
            Ui.Box(_info, new Vector2(712, 2), blk + new Vector2(0, 34), Pal.Hex("6D92B6").A(0.24f), Art.White);
            string descClean = tab == 4 ? sk.Desc : System.Text.RegularExpressions.Regex.Replace(sk.Desc ?? "", @"(?<!<color)[ \t]+", "");
            var descTxt = Ui.Label(_info, descClean, tab == 4 ? 23 : 26, Pal.Hex("DCE8F4"), blk + new Vector2(0, -24), new Vector2(710, 106), TextAnchor.UpperLeft);
            descTxt.lineSpacing = 1.18f;
            MetaUi.Fit(descTxt, 20);

            // 第三层（独立底部六边形切换栏：普攻 / 特性 / 绝技 / 大招或奥义 / 成长，全员满编无空槽！）
            var kit = HeroKits.Of(d.Id);
            string[] icons = { d.AtkIcon, kit.TraitIcon, kit.SigIcon, kit.FinisherIcon, "ic_scroll" };
            string[] tabNames = { "普攻", "特性", "绝技", d.HasUlt ? "大招" : "奥义", "成长" };
            for (int i = 0; i < icons.Length; i++)
            {
                var info = Skill(u, i, atk);
                var hp = new Vector2(-130 + i * 130, -124);
                bool sel = i == tab;
                var edge = Ui.Box(_info, new Vector2(88, 88), hp, sel ? Pal.Hex("FFE066") : Pal.Hex("0F1D2C"), Art.Hex6, "hex" + i);
                edge.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                var face = Ui.Box(_info, new Vector2(78, 78), hp, info.Locked ? Pal.Hex("344658") : sel ? Pal.Hex("D89226") : Pal.Hex("29435E"), Art.Hex6);
                face.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                var icon = Ui.Icon(_info, icons[i], 48, hp);
                if (info.Locked)
                {
                    icon.color = new Color(0.55f, 0.64f, 0.74f, 0.55f);
                    Ui.Icon(_info, "ic_lock", 36, hp + new Vector2(0, -3));
                }
                Ui.Label(_info, tabNames[i], 20, sel ? Pal.Hex("FFE482") : Pal.Hex("B8CCE0"), hp + new Vector2(0, -52), new Vector2(96, 26), TextAnchor.MiddleCenter, Fonts.Heavy);
                if (info.Lv > 0)
                {
                    Ui.Box(_info, new Vector2(30, 30), hp + new Vector2(32, 28), Pal.Hex("101E2E"), Art.Circle);
                    Ui.Label(_info, info.Lv.ToString(), 20, Color.white, hp + new Vector2(32, 28), new Vector2(30, 30), TextAnchor.MiddleCenter, Fonts.Heavy);
                }
                int k = i;
                Ui.Tap(edge, () => SlotInfo(s, k), edge.transform);
            }

            if (fresh) Tween.Pop(_info, 0.2f);
            _infoT = InfoDur;
            _v.ShowRange(s, InfoDur);
            _v.Select(s.Index);
        }

        /// <summary>点主公：说明卡，地面画出全村集合实际打到的半圆。</summary>
        public void LordInfo()
        {
            if (_infoLord && _info != null) { CloseInfo(); return; }
            ClosePerk();
            if (_info) Destroy(_info.gameObject);
            if (_infoEnemy != null) _v.MarkEnemy(-1, 0f);
            _infoEnemy = null;
            _infoEnemyHp = null;
            _infoSlot = null;
            _infoLord = true;
            Sfx.Play(Snd.Tap);
            // 顶边和原来对齐，多出来的高度只往下长，用来放下三行说明。
            const float W = 820, H = 336;
            _info = TopRt(0, 384, new Vector2(W, H), "info");
            _info.SetAsLastSibling();
            Ui.Fill(_info, Color.clear, true, "eat");
            Ui.Box(_info, new Vector2(W, H), new Vector2(0, -6), Pal.Shadow, Art.Rounded);
            Ui.Box(_info, new Vector2(W, H), Vector2.zero, Pal.Hex("101E2E"), Art.Rounded);
            Ui.Box(_info, new Vector2(W - 8, H - 8), Vector2.zero, Pal.Hex("D8B058"), Art.Rounded);
            Ui.Box(_info, new Vector2(W - 14, H - 14), Vector2.zero, Pal.Hex("1C2F44"), Art.Rounded);

            var card = new Vector2(-304, 0);
            Ui.Box(_info, new Vector2(176, 300), card + new Vector2(0, -3), Pal.Hex("0E1B28"), Art.Rounded);
            Ui.Box(_info, new Vector2(168, 292), card, Pal.Hex("DFB256"), Art.Rounded);
            Ui.Box(_info, new Vector2(158, 282), card, Pal.Hex("F6F1E4"), Art.Rounded);
            int lSkinId = B.Lo.LordSkin >= 0 && B.Lo.LordSkin < Meta.LordSkinCount ? B.Lo.LordSkin : 0;
            var lSkin = Meta.LordSkins[lSkinId];
            Ui.Icon(_info, lSkin.Portrait, 156, card + new Vector2(0, 26));
            Ui.Box(_info, new Vector2(158, 48), card + new Vector2(0, -112), Pal.Hex("E8DFC8"), Art.Rounded);
            Ui.Label(_info, lSkinId > 0 ? lSkin.Name : "村长", lSkinId > 0 ? 24 : 30, Pal.Ink, card + new Vector2(0, -112), new Vector2(152, 46), TextAnchor.MiddleCenter, Fonts.Heavy);

            const float colX = 40f, colW = 478f;
            Ui.Box(_info, new Vector2(colW, 48), new Vector2(colX, 122), Pal.Hex("132233"), Art.Rounded);
            Ui.Icon(_info, "ic_sword", 34, new Vector2(colX - colW * 0.5f + 30, 122));
            Ui.Label(_info, Ui.Num(B.LordPower), 34, Color.white, new Vector2(colX - 78, 122), new Vector2(170, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(_info, "主公", 26, Pal.Hex("FFE082"), new Vector2(colX + colW * 0.5f - 58, 122), new Vector2(90, 44), TextAnchor.MiddleRight, Fonts.Heavy);

            int hits = Mathf.Max(1, B.Lo.LordHits);
            string times = hits <= 1 ? "1道" : hits + "道";
            float pct = B.Lo.LordPct * 100f;
            float cut = Defs.LordCdBase - B.Lo.LordCd;
            string cd = cut > 0.05f
                ? $"冷却：<color=#FFB648>{Defs.LordCdBase:0.0}s</color> <color=#7DE35A>-{cut:0.0}s</color>"
                : $"冷却：<color=#FFB648>{B.Lo.LordCd:0.0}s</color>";
            string skinName = B.Lo.WeaponSkin > 0 && B.Lo.WeaponSkin < Meta.WeaponSkinCount ? $" · {Meta.WeaponSkins[B.Lo.WeaponSkin].Name}" : "";
            Ui.Outlined(_info, Defs.LordSkillName + skinName, 30, Color.white, new Vector2(colX - 110, 68), new Vector2(280, 42), Pal.Hex("0C1622"), 2f, TextAnchor.MiddleLeft);
            Ui.Label(_info, cd, 24, Pal.Hex("D7E6F5"), new Vector2(colX + 130, 68), new Vector2(220, 40), TextAnchor.MiddleRight, Fonts.Heavy);
            Ui.Box(_info, new Vector2(colW, 2), new Vector2(colX, 40), Pal.Hex("6D92B6").A(0.24f), Art.White);
            string desc = $"向范围内的敌人发出<color=#FFB648>{times}</color>扩音声波，单道<color=#FFB648>{Ui.Num(B.LordPower)}</color>（{pct:0}%）。";
            if (B.Lo.LordStun > 0.05f) desc += $" 眩晕<color=#FFB648>{B.Lo.LordStun:0.#}s</color>";
            if (B.Lo.LordWideMul > 1.01f) desc += " 宽锋+35%";
            if (B.Lo.LordBig > 1.01f) desc += $" 首领<color=#FFB648>+{(B.Lo.LordBig - 1f) * 100f:0}%</color>";
            if (B.Lo.LordArmorBreak > 0.01f) desc += " 破甲+15%";
            if (B.Lo.LordThirdCrit) desc += " 第3道必暴";
            if (B.Lo.WeaponSkin > 0 && B.Lo.WeaponSkin < Meta.WeaponSkinCount)
                desc += $"\n<color=#7EE4FF>【{Meta.WeaponSkins[B.Lo.WeaponSkin].Name}】{Meta.WeaponSkins[B.Lo.WeaponSkin].EffectDesc}</color>";
            if (lSkinId > 0)
                desc += $"\n<color=#FFE082>【法相 · {lSkin.SkillName}】已叠 {B.AvatarStacks}/5 层 · {lSkin.SkillDesc}</color>";
            else if (B.Lo.WeaponSkin == 0)
                desc += $"\n<color=#8EA6BE>开战 {Defs.LordFirstCast:0} 秒第一次出手</color>";
            var descT = Ui.Label(_info, desc, 24, Pal.Hex("DCE8F4"), new Vector2(colX, -58), new Vector2(colW, 164), TextAnchor.UpperLeft);
            descT.verticalOverflow = VerticalWrapMode.Truncate;

            var hp = new Vector2(348, 16);
            var edge = Ui.Box(_info, new Vector2(96, 96), hp, Pal.Hex("FFE066"), Art.Hex6);
            edge.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            var face = Ui.Box(_info, new Vector2(82, 82), hp, Pal.Hex("2A4560"), Art.Hex6);
            face.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            Ui.Icon(_info, "ic_sword", 54, hp);

            var x = Ui.Box(_info, new Vector2(46, 46), new Vector2(-W * 0.5f + 36, -H * 0.5f - 32), Pal.Hex("132233"), Art.Circle, "x");
            Ui.Label(x.transform, "×", 32, Color.white, new Vector2(0, 2), new Vector2(46, 46), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Tap(x, () => CloseInfo(), x.transform, false);

            Tween.Pop(_info, 0.2f);
            Tween.Punch(_v.Leader, 0.2f, 0.08f);
            _infoT = InfoDur;
            _v.ShowLordRange(InfoDur);
            _v.Select(-1);
        }

        Enemy _infoEnemy;
        Text _infoEnemyHp;
        Image _infoEnemyFill;

        /// <summary>点中外星军：顶部同款信息卡，写清血量、攻城伤害、标签（高速、远程、飞行……）、克制和特性，脚下套红圈。</summary>
        public void EnemyInfo(Enemy e)
        {
            ClosePerk();
            bool fresh = _info == null || _infoEnemy != e;
            if (_info) Destroy(_info.gameObject);
            _infoSlot = null;
            _infoLord = false;
            _infoEnemy = e;
            _v.HideRange();
            _v.Select(-1);
            var d = e.Def;
            const float W = 1044, H = 304;
            _info = TopRt(0, 344, new Vector2(W, H), "info");
            _info.SetAsLastSibling();
            Ui.Fill(_info, Color.clear, true, "eat");
            Ui.Box(_info, new Vector2(W, H), new Vector2(0, -8), Pal.Shadow, Art.Rounded);
            Ui.Box(_info, new Vector2(W, H), Vector2.zero, Pal.Hex("101E2E"), Art.Rounded);
            Ui.Box(_info, new Vector2(W - 8, H - 8), Vector2.zero, Pal.Hex("6B92B8"), Art.Rounded);
            Ui.Box(_info, new Vector2(W - 14, H - 14), Vector2.zero, Pal.Hex("1C2F44"), Art.Rounded);

            var rankC = EnemyText.RankColor(d);
            var card = new Vector2(-392, 0);
            Ui.Box(_info, new Vector2(232, 268), card + new Vector2(0, -4), Pal.Hex("0E1B28"), Art.Rounded);
            Ui.Box(_info, new Vector2(226, 260), card, rankC, Art.Rounded);
            Ui.Box(_info, new Vector2(216, 250), card, Pal.Hex("EEF3F8"), Art.Rounded);
            Ui.Box(_info, new Vector2(162, 34), card + new Vector2(0, -34), new Color(0.05f, 0.1f, 0.18f, 0.16f), Art.GroundShadow);
            Ui.Icon(_info, d.Art, 188, card + new Vector2(0, 22));
            Ui.Box(_info, new Vector2(216, 58), card + new Vector2(0, -96), Pal.Hex("D6E3F0"), Art.Rounded);
            Ui.Label(_info, d.Name, 34, Pal.Ink, card + new Vector2(0, -96), new Vector2(214, 56), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 第一行：血条 + 定位（同步切换为清爽胶囊皮肤）
            var row = new Vector2(132, 106);
            Ui.Box(_info, new Vector2(750, 62), row, Pal.Hex("132233"), Art.Rounded);
            Ui.Icon(_info, "ic_heart", 44, row + new Vector2(-332, 0));
            Ui.Skin(_info, "bar_bg", new Vector2(404, 34), row + new Vector2(-90, 0), -1f, null, "hpBg");
            _infoEnemyFill = Ui.Skin(_info, "bar_gold", new Vector2(392, 24), row + new Vector2(-90, 0), -1f, null, "hpFill");
            _infoEnemyFill.rectTransform.pivot = new Vector2(0, 0.5f);
            _infoEnemyFill.rectTransform.anchoredPosition = row + new Vector2(-90 - 196, 0);
            _infoEnemyHp = Ui.Outlined(_info, "", 24, Color.white, row + new Vector2(-90, 1), new Vector2(400, 40), Pal.Hex("0D1824"), 2f);
            var chip = Ui.Box(_info, new Vector2(138, 44), row + new Vector2(290, 0), B.FocusEnemyId == e.Id ? Pal.Red : rankC, Art.Pill);
            Ui.Outlined(chip.transform, B.FocusEnemyId == e.Id ? "集火中" : EnemyText.RankName(d), 26, Color.white, new Vector2(0, 1), new Vector2(138, 44), Pal.Ink, 2f);
            UpdateEnemyInfo();

            // 标签 + 说明
            var blk = new Vector2(132, -42);
            Ui.Box(_info, new Vector2(750, 196), blk, Pal.Hex("132233"), Art.Rounded);
            float tx = -350;
            foreach (var (text, color) in EnemyText.Tags(d))
            {
                float w = 30 * text.Length + 30;
                var tg = Ui.Box(_info, new Vector2(w, 42), blk + new Vector2(tx + w * 0.5f, 62), color, Art.Pill);
                Ui.Outlined(tg.transform, text, 26, Color.white, new Vector2(0, 1), new Vector2(w, 42), Pal.Ink, 1.6f);
                tx += w + 12;
            }
            string wall = d.WallDps > 0 ? $"攻城：每秒 <color=#FFB648>{Ui.Num(B.EnemyWallDps(e))}</color>" : "不攻城";
            if (d.Kind == EnemyKind.FireBomb || d.Kind == EnemyKind.Lantern) wall = $"撞墙自爆：<color=#FFB648>{Ui.Num(B.EnemyWallDps(e))}</color>";
            Ui.Label(_info, wall, 26, Pal.Hex("FFE2A6"), blk + new Vector2(tx + 150, 62), new Vector2(300, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
            string counter = EnemyText.Counter(d);
            string body = d.Desc + (counter.Length > 0 ? "\n" + counter : "");
            Ui.Label(_info, body, 27, Pal.Hex("DCE8F4"), blk + new Vector2(0, -28), new Vector2(712, 110), TextAnchor.UpperLeft);

            var x = Ui.Box(_info, new Vector2(46, 46), new Vector2(W * 0.5f - 30, H * 0.5f - 30), Pal.Hex("132233"), Art.Circle, "x");
            Ui.Label(x.transform, "×", 32, Color.white, new Vector2(0, 2), new Vector2(46, 46), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Tap(x, () => CloseInfo(), x.transform, false);

            if (fresh) Tween.Pop(_info, 0.2f);
            _infoT = InfoDur;
            _v.MarkEnemy(e.Id, InfoDur);
        }

        void UpdateEnemyInfo()
        {
            if (_infoEnemy == null || _infoEnemyHp == null) return;
            if (_infoEnemy.Dead || !B.Enemies.Contains(_infoEnemy)) { CloseInfo(); return; }
            float k = _infoEnemy.MaxHp > 0 ? Mathf.Clamp01(_infoEnemy.Hp / _infoEnemy.MaxHp) : 0f;
            _infoEnemyFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, 392f * k), 24f);
            _infoEnemyHp.text = $"{Ui.Num(Mathf.Ceil(_infoEnemy.Hp))}/{Ui.Num(Mathf.Ceil(_infoEnemy.MaxHp))}";
        }

        RectTransform _roster;
        GameObject _rosterNew;

        /// <summary>右列「本关怪物」双线方框按钮（对标参考图右上怪物头像入口）。</summary>
        void BuildRoster()
        {
            _roster = TopRt(462, 186, new Vector2(106, 106), "roster");
            Ui.Box(_roster, new Vector2(100, 100), new Vector2(0, -3), Pal.Shadow, Art.RoundedSmall);
            Ui.Box(_roster, new Vector2(96, 96), Vector2.zero, Pal.Hex("1D334A"), Art.RoundedSmall);
            Ui.Box(_roster, new Vector2(90, 90), Vector2.zero, Color.white, Art.RoundedSmall);
            var bg = Ui.Box(_roster, new Vector2(82, 82), Vector2.zero, Pal.Hex("86C4EB"), Art.RoundedSmall);
            var list = B.StageRoster();
            string preview = Defs.Enemy(list.Count > 1 ? list[1] : EnemyKind.Soldier).Art;
            Ui.Icon(_roster, preview, 74, new Vector2(0, 2));
            var dot = Ui.Icon(_roster, "ui/dot", 30, new Vector2(36, 36), "new");
            _rosterNew = dot.gameObject;
            _rosterNew.SetActive(NewKinds() > 0);
            Ui.Tap(bg, () => OpenRoster(), _roster);
        }

        int NewKinds()
        {
            int n = 0;
            var seen = Profile.S.Seen;
            foreach (var k in B.StageRoster()) if ((int)k >= seen.Length || seen[(int)k] == 0) n++;
            return n;
        }

        /// <summary>本关怪物仅由右上角方框按钮按需点开查看（有新怪亮红点提醒），开局绝不主动弹窗打断战斗。</summary>
        void MaybeShowRoster() { }

        /// <summary>本关怪物：战场上的浅瓷卡片。左列立绘，右列名字和色签同一行，说明只写在名字下面，互不压住。</summary>
        public void OpenRoster()
        {
            if (_modal != null) return;
            Sfx.Play(Snd.Open, 0.6f);
            var list = B.StageRoster();
            var seen = Profile.S.Seen;
            const float pw = 920f, header = 92f, footer = 56f;
            float iconX = -pw * 0.5f + 92f;
            float textLeft = -pw * 0.5f + 176f;
            float textRight = pw * 0.5f - 32f;
            float textW = textRight - textLeft;
            var c = OpenModal("roster", 0.36f);
            var hit = _modal.GetComponentInChildren<Image>();
            Ui.Tap(hit, () => CloseModal(), null, false);

            float Measure(string s)
            {
                var probe = Ui.Label(c, s, 24, Color.white, new Vector2(0, 4000f), new Vector2(textW, 40), TextAnchor.UpperLeft);
                probe.lineSpacing = 0.92f;
                Canvas.ForceUpdateCanvases();
                float h = Mathf.Ceil(probe.preferredHeight);
                Destroy(probe.gameObject);
                return Mathf.Max(34f, h + 2f);
            }
            var descH = new float[list.Count];
            var rowH = new float[list.Count];
            float listH = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                descH[i] = Measure(EnemyText.SheetBody(Defs.Enemy(list[i])));
                rowH[i] = Mathf.Max(128f, 64f + descH[i]);
                listH += rowH[i];
            }
            float maxPh = Mathf.Min(1200f, Ui.Height - 160f);
            float viewH = Mathf.Min(listH, Mathf.Max(160f, maxPh - header - footer));
            float ph = header + viewH + footer;
            bool scroll = listH > viewH + 1f;

            var panel = Ui.Rect(c, "sheet");
            panel.sizeDelta = new Vector2(pw, ph);
            panel.anchoredPosition = new Vector2(0, 48);
            Ui.Box(panel, new Vector2(pw + 10, ph + 10), new Vector2(0, -6), new Color(0.05f, 0.08f, 0.12f, 0.28f), Art.Rounded);
            Ui.Box(panel, new Vector2(pw, ph), Vector2.zero, Pal.Hex("E4DDD0"), Art.Rounded);
            var face = Ui.Box(panel, new Vector2(pw - 10, ph - 10), Vector2.zero, Pal.Hex("FBF8F1"), Art.Rounded);
            face.raycastTarget = true;
            Ui.Tap(face, () => CloseModal(), null, false);
            float top = ph * 0.5f;
            float titleY = top - 48f;
            Ui.Box(panel, new Vector2(168, 3), new Vector2(-196, titleY), Pal.Hex("D5CBB8"), Art.Pill);
            Ui.Box(panel, new Vector2(168, 3), new Vector2(196, titleY), Pal.Hex("D5CBB8"), Art.Pill);
            Ui.Label(panel, "本关怪物", 36, Pal.Hex("3B2E22"), new Vector2(0, titleY), new Vector2(220, 52), TextAnchor.MiddleCenter, Fonts.Heavy);

            float viewTop = top - header;
            var view = Ui.Rect(panel, "rows");
            view.sizeDelta = new Vector2(pw - 8f, viewH);
            view.anchoredPosition = new Vector2(0, viewTop - viewH * 0.5f);
            if (scroll) view.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(pw - 8f, listH);
            content.anchoredPosition = Vector2.zero;
            if (scroll)
            {
                var sr = view.gameObject.AddComponent<ScrollRect>();
                sr.content = content;
                sr.viewport = view;
                sr.horizontal = false;
                sr.movementType = ScrollRect.MovementType.Clamped;
                sr.scrollSensitivity = 40f;
                Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "grab").transform.SetAsFirstSibling();
            }

            float walked = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                var d = Defs.Enemy(list[i]);
                float h = rowH[i];
                float mid = listH * 0.5f - walked - h * 0.5f;
                float rowTop = mid + h * 0.5f;
                walked += h;
                if (i > 0)
                    Ui.Box(content, new Vector2(pw - 48, 2), new Vector2(0, rowTop), Pal.Hex("E6E0D4"), Art.White);
                Ui.Icon(content, d.Art, 108, new Vector2(iconX, mid + 2));

                const int nameSize = 32;
                float nameW = nameSize * d.Name.Length + 6f;
                float nameY = rowTop - 32f;
                var name = Ui.Label(content, d.Name, nameSize, Pal.Hex("1E2D3D"), new Vector2(textLeft + nameW * 0.5f, nameY), new Vector2(nameW, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;

                var tags = EnemyText.Tags(d);
                if (d.Big) tags.Insert(0, (EnemyText.RankName(d), EnemyText.RankColor(d)));
                bool isNew = (int)d.Kind >= seen.Length || seen[(int)d.Kind] == 0;
                if (isNew) tags.Insert(0, ("新", Pal.Red));
                float tagLeft = textLeft + nameW + 12f;
                foreach (var (text, color) in tags)
                {
                    float tw = 26f * text.Length + 28f;
                    if (tagLeft + tw > textRight) break;
                    var tg = Ui.Box(content, new Vector2(tw, 32), new Vector2(tagLeft + tw * 0.5f, nameY), color, Art.RoundedSmall);
                    Ui.Outlined(tg.transform, text, 20, Color.white, new Vector2(0, 1), new Vector2(tw, 32), color.Mul(0.45f), 1.2f);
                    tagLeft += tw + 8f;
                }

                float dTop = nameY - 26f;
                float dH = descH[i];
                var body = Ui.Label(content, EnemyText.SheetBody(d), 24, Pal.Hex("5C6B78"),
                    new Vector2(textLeft + textW * 0.5f, dTop - dH * 0.5f), new Vector2(textW, dH), TextAnchor.UpperLeft);
                body.lineSpacing = 0.92f;
            }
            Ui.Box(panel, new Vector2(pw - 64, 2), new Vector2(0, -top + footer), Pal.Hex("E6E0D4"), Art.White);
            Ui.Label(panel, "点击任意处继续", 22, Pal.Hex("8A8174"), new Vector2(0, -top + footer * 0.5f), new Vector2(pw - 48, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
            Tween.Pop(panel, 0.22f);
            if (_rosterNew) _rosterNew.SetActive(false);
        }

        public void CloseRoster()
        {
            if (_modalKind == "roster") CloseModal();
        }

        struct SkillText
        {
            public string Name, Desc;
            public float Cd, Cut;
            public bool Locked;
            public int Lv;
        }

        static string O(object s) => $"<color=#FF9A3A>{s}</color>";

        SkillText Skill(Unit u, int tab, float panelAtk = 0f)
        {
            var d = u.Def;
            var h = d.Id;
            var kit = HeroKits.Of(h);
            var t = new SkillText();
            float spd = B.HeroSpeedMul(h);
            if (tab == 0)
            {
                float s = spd * Defs.StarSpeed[u.Star - 1] * (1f + B.ChargeAura);
                float rawCd = B.SkillCd(h) * (1f - StarTraits.Fx(d, u.Star).Cd) / Mathf.Max(0.01f, s);
                float effCd = d.Buff.HasValue || d.Chan > 0f ? rawCd : Mathf.Max(Defs.MinAtkInterval, rawCd);
                float overMul = !d.Buff.HasValue && d.Chan <= 0f && rawCd < Defs.MinAtkInterval ? Defs.MinAtkInterval / Mathf.Max(0.05f, rawCd) : 1f;
                t.Name = d.AtkName;
                t.Cd = d.Interval;
                t.Cut = Mathf.Max(0f, d.Interval - effCd);
                t.Lv = u.Star;
                t.Desc = HeroText.Atk(d, B, panelAtk * overMul, u.Star) + "\n<color=#8E9BAC>" + HeroText.Tip(d) + "</color>";
            }
            else if (tab == 1)
            {
                t.Name = kit.TraitName;
                t.Locked = false;
                t.Desc = HeroText.Trait(d) + "\n<color=#7DE35A>天生常驻生效</color>";
            }
            else if (tab == 2)
            {
                int pNeed = Meta.PassiveUnlock(h);
                t.Name = kit.SigName;
                t.Locked = !B.HasSig(h);
                string live = B.SigLiveNote(h);
                t.Desc = kit.SigDesc + (t.Locked
                    ? $"\n<color=#8E9BAC>乡亲升到 {pNeed} 级自动拥有（无需抽卡）</color>"
                    : !string.IsNullOrEmpty(live) ? $"\n<color=#7DE35A>{live}</color>" : "");
            }
            else if (tab == 3)
            {
                if (d.HasUlt)
                {
                    t.Locked = !B.HasUlt(h);
                    t.Lv = t.Locked ? 0 : 1;
                    t.Name = d.UltName;
                    t.Cd = d.UltCd;
                    t.Cut = d.UltCd - B.UltCd(h) / (spd * (1f + B.ChargeAura));
                    t.Desc = HeroText.Ult(d, 1f + B.Stat(h, Eff.UltPow))
                        + (B.Lo.Lv[(int)h] < Meta.UltLv ? $"\n<color=#FFB648>乡亲升至 {Meta.UltLv} 级后大招进入强化池</color>"
                        : t.Locked ? "\n<color=#8E9BAC>强化三选一抽到大招卡后当场释放</color>" : "");
                }
                else
                {
                    t.Locked = !B.IsAwakened(h);
                    t.Lv = t.Locked ? 0 : 1;
                    t.Name = kit.FinisherName;
                    t.Desc = kit.FinisherDesc
                        + (B.Lo.Lv[(int)h] < Meta.UltLv ? $"\n<color=#FFB648>乡亲升至 {Meta.UltLv} 级解锁奥义卡（集齐3词条亦可觉醒）</color>"
                        : t.Locked ? "\n<color=#8E9BAC>强化抽到「奥义」卡或集齐3张专属词条后当场觉醒</color>"
                        : "\n<color=#FFE066>本命奥义已觉醒生效！</color>");
                }
            }
            else
            {
                t.Name = "本局成长";
                var sb = new System.Text.StringBuilder();
                foreach (var tr in StarTraits.Of(d))
                {
                    if (u.Star < tr.Star) continue;
                    if (sb.Length > 0) sb.Append("  ");
                    sb.Append($"<color=#FFD24A>{tr.Star}★{tr.Name}</color>");
                }
                if (sb.Length > 0) sb.Append('\n');
                int pCnt = 0;
                foreach (var p in Defs.Perks)
                {
                    int lv = B.Level(p.Id);
                    if (lv <= 0 || p.Hero != h) continue;
                    if (pCnt > 0) sb.Append("  ");
                    sb.Append(p.Star ? "<color=#FFD24A>★</color>" : "").Append(p.Name).Append(O(" Lv" + lv));
                    t.Lv += lv;
                    pCnt++;
                }
                foreach (var p in Defs.RoleGenericPerks)
                {
                    int lv = B.Level(p.Id);
                    if (lv <= 0 || p.GenericRole != d.Kind) continue;
                    if (pCnt > 0) sb.Append("  ");
                    sb.Append("<color=#62F2B0>营·</color>").Append(p.Name).Append(O(" Lv" + lv));
                    t.Lv += lv;
                    pCnt++;
                }
                t.Locked = t.Lv == 0 && u.Star < 2;
                t.Desc = t.Locked ? "<color=#8E9BAC>合成升星解锁 2/3/4 星攻击质变；选到的专属词条在此汇总</color>" : sb.ToString();
            }
            return t;
        }

        // ---------------- 状态切换 ----------------

        void UpdatePhase(float dt)
        {
            if (_reelsDelay > 0) _reelsDelay -= dt;
            if (_modal != null) return;
            if (B.Phase == Phase.Running && B.BoonPending)
            {
                if (_v.Auto != null) B.PickBoon(BoonKind.CheapHaste);
                else OpenBoonModal();
                return;
            }
            switch (B.Phase)
            {
                case Phase.Choosing: OpenCards(); break;
                case Phase.Reels: if (_reelsDelay <= 0) OpenReels(); break;
                case Phase.Victory: OpenResult(true); break;
                case Phase.Defeat: OpenResult(false); break;
            }
        }

        RectTransform OpenModal(string kind, float dim = 0.7f)
        {
            CloseInfo();
            _modalKind = kind;
            var m = Ui.Rect(_root, "modal_" + kind);
            m.anchorMin = Vector2.zero;
            m.anchorMax = Vector2.one;
            m.offsetMin = m.offsetMax = Vector2.zero;
            var bg = Ui.Fill(m, new Color(0.02f, 0.04f, 0.08f, dim), true, "dim");
            var g = m.gameObject.AddComponent<CanvasGroup>();
            Tween.Fade(g, 0, 1, 0.18f);
            _modal = m;
            var c = Ui.Rect(m, "content");
            c.sizeDelta = new Vector2(1080, 1920);
            try { WorldFx.I?.ShowNumbers(false); }
            catch (Exception e) { Debug.LogException(e); }
            return c;
        }

        void CloseModal(Action after = null)
        {
            var m = _modal;
            _modal = null;
            _modalKind = null;
            var oldWinRig = _winSpotRig;
            _winSpotRig = null;
            _winGuide = _winHand = null;
            _winRipple = null;
            WorldFx.I?.ShowNumbers(true);
            if (m == null) { oldWinRig?.Dispose(); after?.Invoke(); return; }
            var g = m.GetComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            Tween.Fade(g, 1, 0, 0.15f, () =>
            {
                if (m) Destroy(m.gameObject);
                oldWinRig?.Dispose();
            });
            after?.Invoke();
        }

        public bool InfoOpen => _info != null;

        public void CloseInfo()
        {
            ClosePerk();
            _infoLord = false;
            if (_infoEnemy != null) _v.MarkEnemy(-1, 0f);
            _infoEnemy = null;
            _infoEnemyHp = null;
            if (_info == null) return;
            Destroy(_info.gameObject);
            _info = null;
            _infoSlot = null;
            _v.HideRange();
            _v.Select(-1);
        }

        /// <summary>强化过后，战场右侧挂出拿过词条的乡亲，点开回看。</summary>
        void SyncPerks()
        {
            if (_perkDock) _perkDock.gameObject.SetActive(!Blocking && !InfoOpen);
            string sig = PerkSig();
            if (sig == _perkSig) return;
            _perkSig = sig;
            if (_perkDock) Destroy(_perkDock.gameObject);
            _perkDock = null;
            bool any = false;
            foreach (var id in B.Lineup) if (PerkCount(id) > 0) any = true;
            if (!any) return;
            _perkDock = Ui.Rect(_root, "perkDock");
            _perkDock.anchorMin = Vector2.zero;
            _perkDock.anchorMax = Vector2.one;
            _perkDock.offsetMin = _perkDock.offsetMax = Vector2.zero;
            float y0 = 400 + _st;
            int i = 0;
            foreach (var h in B.Lineup)
            {
                int cnt = PerkCount(h);
                if (cnt <= 0) continue;
                var hero = h;
                var b = Ui.Top(_perkDock, 468, y0 + i * 102f, new Vector2(88, 88), "perk" + (int)hero);
                var d = Defs.Hero(hero);
                Ui.Box(b, new Vector2(84, 84), new Vector2(0, -3), Pal.Shadow, Art.RoundedSmall);
                Ui.Box(b, new Vector2(82, 82), Vector2.zero, Pal.Hex("7DA6CC"), Art.RoundedSmall);
                Ui.Box(b, new Vector2(72, 72), Vector2.zero, Pal.Hex("1A2D42"), Art.RoundedSmall);
                Ui.Icon(b, d.Art, 66, new Vector2(0, 2));
                var badge = Ui.Box(b, new Vector2(36, 36), new Vector2(26, -26), Pal.Hex("0F1C2A"), Art.Hex6);
                badge.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                Ui.Label(b, cnt.ToString(), 22, Color.white, new Vector2(26, -26), new Vector2(36, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
                var hit = Ui.Box(b, new Vector2(88, 88), Vector2.zero, new Color(0, 0, 0, 0), Art.Rounded, "hit");
                Ui.Tap(hit, () => OpenPerks(hero), b);
                i++;
            }
            if (Blocking || InfoOpen) _perkDock.gameObject.SetActive(false);
            else if (_perkPanel) _perkDock.SetAsLastSibling();
        }

        static int PerkCount(Battle b, HeroId h)
        {
            int n = 0;
            var role = Defs.Hero(h).Kind;
            foreach (var p in Defs.Perks) if (p.Hero == h) n += b.Level(p.Id);
            foreach (var p in Defs.RoleGenericPerks) if (p.GenericRole == role) n += b.Level(p.Id);
            return n;
        }

        int PerkCount(HeroId h) => PerkCount(B, h);

        string PerkSig()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var h in B.Lineup) sb.Append((int)h).Append(':').Append(PerkCount(h)).Append(';');
            return sb.ToString();
        }

        public void OpenPerks(HeroId h)
        {
            bool toggle = _perkPanel != null && _perkHero == h;
            CloseInfo();
            if (toggle || PerkCount(h) <= 0) return;
            _perkHero = h;
            var d = Defs.Hero(h);
            var list = new List<PerkDef>();
            foreach (var p in Defs.Perks) if (p.Hero == h && B.Level(p.Id) > 0) list.Add(p);
            foreach (var p in Defs.RoleGenericPerks) if (p.GenericRole == d.Kind && B.Level(p.Id) > 0) list.Add(p);
            int cols = Mathf.Min(2, list.Count);
            int rows = Mathf.CeilToInt(list.Count / (float)cols);
            float cw = cols == 1 ? 360 : 324;
            float ch = rows <= 1 ? 430 : rows == 2 ? 340 : 248;
            const float gapX = 20, gapY = 16;
            float pw = Mathf.Min(780, cols * cw + (cols - 1) * gapX + 56);
            float ph = rows * ch + (rows - 1) * gapY + 118;
            _perkPanel = Ui.Rect(_root, "perkPanel");
            _perkPanel.anchorMin = Vector2.zero;
            _perkPanel.anchorMax = Vector2.one;
            _perkPanel.offsetMin = _perkPanel.offsetMax = Vector2.zero;
            var dim = Ui.Fill(_perkPanel, new Color(0, 0, 0, 0.28f), true, "dim");
            Ui.Tap(dim.GetComponent<Image>(), () => ClosePerk(), null, false);
            var panel = Ui.Rect(_perkPanel, "sheet");
            panel.sizeDelta = new Vector2(pw, ph);
            var block = Ui.Box(panel, new Vector2(pw, ph), new Vector2(0, -6), Pal.Shadow, Art.Rounded);
            block.raycastTarget = true;
            Ui.Box(panel, new Vector2(pw, ph), Vector2.zero, Pal.Hex("101E2E"), Art.Rounded);
            Ui.Box(panel, new Vector2(pw - 8, ph - 8), Vector2.zero, Pal.Hex("6B92B8"), Art.Rounded);
            Ui.Box(panel, new Vector2(pw - 14, ph - 14), Vector2.zero, Pal.Hex("1C2F44"), Art.Rounded);
            Ui.Outlined(panel, d.Name + "词条", 38, Color.white, new Vector2(0, ph * 0.5f - 46), new Vector2(pw - 120, 60), Pal.Hex("0C1622"), 2.5f);
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                int c = i % cols, r = i / cols;
                float x0 = (c - (cols - 1) * 0.5f) * (cw + gapX);
                float y0 = ph * 0.5f - 96 - r * (ch + gapY) - ch * 0.5f;
                var card = Ui.Rect(panel, "pk" + i);
                card.sizeDelta = new Vector2(cw, ch);
                card.anchoredPosition = new Vector2(x0, y0);
                var head = CardHeadColor(p);
                float headH = Mathf.Clamp(ch * 0.18f, 52, 74);
                int nameSize = ch > 340 ? 32 : 27;
                int descSize = ch > 340 ? 25 : 22;
                float icon = ch > 340 ? 154 : ch > 280 ? 112 : 84;
                Ui.Box(card, new Vector2(cw + 8, ch + 8), new Vector2(0, -4), Pal.Shadow, Art.Rounded);
                var face = Ui.Box(card, new Vector2(cw, ch), Vector2.zero, Pal.Hex("C8C2B4"), Art.Rounded);
                face.raycastTarget = true;
                Ui.Box(card, new Vector2(cw - 6, ch - 6), Vector2.zero, Pal.Hex("F6F4EC"), Art.Rounded);
                Ui.Box(card, new Vector2(cw - 6, headH), new Vector2(0, ch * 0.5f - 3 - headH * 0.5f), head, Art.Rounded);
                Ui.Box(card, new Vector2(cw - 6, 20), new Vector2(0, ch * 0.5f - headH + 6), head, Art.White);
                Ui.Box(card, new Vector2(cw - 20, ch - headH - 22), new Vector2(0, -headH * 0.5f + 2), Pal.Hex("DFD9C8"), Art.RoundedSmall);
                Ui.Box(card, new Vector2(cw - 24, ch - headH - 26), new Vector2(0, -headH * 0.5f + 2), Pal.Hex("F6F4EC"), Art.RoundedSmall);
                bool stamp = p.Ult || p.Finisher || p.Star;
                Ui.Outlined(card, p.Name, nameSize, Color.white, new Vector2(stamp ? -26 : 0, ch * 0.5f - headH * 0.5f - 2), new Vector2(cw - (stamp ? 106 : 28), headH), head.Mul(0.4f), 2f);
                Ui.Box(card, new Vector2(icon * 0.85f, icon * 0.24f), new Vector2(0, ch * 0.04f - icon * 0.34f), new Color(0.05f, 0.1f, 0.16f, 0.14f), Art.GroundShadow);
                Ui.Icon(card, PerkIcon(p), p.RoleGeneric ? icon * 0.78f : icon, new Vector2(0, ch * 0.08f));
                if (stamp)
                {
                    var tag = Ui.Box(card, new Vector2(76, 34), new Vector2(cw * 0.5f - 50, ch * 0.5f - headH * 0.5f - 2), p.Ult ? Pal.Hex("B83E18") : p.Finisher ? Pal.Hex("B87E14") : Pal.Hex("A87A14"), Art.Pill);
                    Ui.Outlined(tag.transform, p.Ult ? "大招" : p.Finisher ? "奥义" : "满星", 21, Color.white, Vector2.zero, new Vector2(76, 34), Pal.Ink, 1.4f);
                }
                int lv = B.Level(p.Id);
                int heroLv = B.Lo.Lv[(int)h];
                float bodyCenterY = -ch * 0.27f + (lv > 1 ? 10f : 0f);
                if (lv > 1)
                    Ui.Label(card, "Lv." + lv, 21, Pal.Hex("5E7286"), new Vector2(0, -ch * 0.5f + 26), new Vector2(cw - 36, 28), TextAnchor.MiddleCenter, Fonts.Heavy);
                RenderPerkRows(card, Defs.PerkDesc(p, heroLv), bodyCenterY, cw - 28f, ch * 0.34f, descSize, false);
            }
            var btn = _perkDock != null ? _perkDock.Find("perk" + (int)h) as RectTransform : null;
            if (btn != null)
            {
                var host = (RectTransform)panel.parent;
                Vector2 at = host.InverseTransformPoint(btn.TransformPoint(btn.rect.center));
                float x = at.x - btn.rect.width * 0.5f - 18f - pw * 0.5f;
                float y = at.y;
                float halfH = Ui.Height * 0.5f;
                float halfW = 540f;
                y = Mathf.Clamp(y, -halfH + 430f + ph * 0.5f, halfH - 150f - ph * 0.5f);
                x = Mathf.Clamp(x, -halfW + pw * 0.5f + 20f, halfW - pw * 0.5f - 20f);
                panel.anchoredPosition = new Vector2(x, y);
            }
            Tween.Pop(panel, 0.22f);
            if (_perkDock) _perkDock.SetAsLastSibling();
        }

        public void ClosePerk()
        {
            if (_perkPanel == null) return;
            Destroy(_perkPanel.gameObject);
            _perkPanel = null;
        }

        static readonly Regex NumRx = new Regex(@"[+\-×]?\d+(\.\d+)?%?");

        static string Colorize(string s) => NumRx.Replace(s, m => m.Value.StartsWith("-")
            ? $"<color=#D63B2F>{m.Value}</color>"
            : $"<color=#1E9438>{m.Value}</color>");

        /// <summary>
        /// 按行结构化排布强化词条（1 行 1 效果、垂直居中、双行细瓷分隔线、单行自适应防断词），彻底消除数字与单位被挤断跨行。
        /// </summary>
        static void RenderPerkRows(RectTransform card, string rawDesc, float centerY, float rowW, float zoneH, int baseFont, bool showDividers)
        {
            if (string.IsNullOrEmpty(rawDesc)) return;
            string[] lines = rawDesc.Split('\n');
            int n = lines.Length;
            int font = n <= 1 ? baseFont + 2 : n == 2 ? baseFont : Mathf.Max(20, baseFont - 2);
            int minFont = Mathf.Max(16, font - 7);
            float step = n <= 1 ? 0f : Mathf.Min(zoneH / n, n == 2 ? font * 1.92f : font * 1.66f);
            float rowH = n <= 1 ? font * 1.48f : Mathf.Min(step - 4f, font * 1.38f);
            for (int i = 0; i < n; i++)
            {
                float y = centerY + ((n - 1) * 0.5f - i) * step;
                var row = Ui.Label(card, Colorize(lines[i].Trim()), font, Pal.Hex("243240"), new Vector2(0, y), new Vector2(rowW, rowH), TextAnchor.MiddleCenter);
                row.fontSize = font;
                row.resizeTextForBestFit = true;
                row.resizeTextMinSize = minFont;
                row.resizeTextMaxSize = font;
                row.horizontalOverflow = HorizontalWrapMode.Wrap;
                row.verticalOverflow = VerticalWrapMode.Truncate;
                if (showDividers && i < n - 1)
                    Ui.Box(card, new Vector2(Mathf.Min(148f, rowW * 0.52f), 1.5f), new Vector2(0, y - step * 0.5f), Pal.Hex("E6E0D2"), Art.White);
            }
        }

        static string RoleCampIcon(Role r)
        {
            switch (r)
            {
                case Role.Archer: return "ic_arrow";
                case Role.Fighter: return "ic_sword";
                case Role.Bomber: return "ic_bomb";
                case Role.Mage: return "fx_lightning";
                case Role.Control: return "ic_hand";
                default: return "ic_flag";
            }
        }

        static string PerkIcon(PerkDef p) => p.RoleGeneric ? RoleCampIcon(p.GenericRole) : Defs.Hero(p.Hero).Art;

        static Color KindColor(PerkKind k) => Pal.Hex(k == PerkKind.Trade ? "CE7028" : k == PerkKind.Morph ? "7A52C4" : k == PerkKind.Adv ? "C84038" : "4C7294");

        /// <summary>词条顶栏一律用这名乡亲的品质色；L4 职业通用阵营卡用专属翠玉鎏金顶栏一眼识别。</summary>
        static Color CardHeadColor(PerkDef p) => p.RoleGeneric ? Pal.Hex("1C8A62") : MetaUi.RarityColor(Defs.Hero(p.Hero).Rarity);

        /// <summary>卡底一行：L4 职业通用标注全队共享、流派质变提示终阶解锁、取舍卡提示20级免负面、进阶卡标注前置来源。</summary>
        static string PerkNote(PerkDef p, int heroLv)
        {
            if (p.RoleGeneric) return "全队同类乡亲共享生效";
            if (p.Req != null) return $"进阶自「{Defs.Perk(p.Req)?.Name}」";
            if (p.Kind == PerkKind.Morph) return "流派质变 · 解锁终阶形态";
            if (p.Kind == PerkKind.Trade && p.Has2 && p.V2 < 0f)
                return heroLv >= Meta.NoPenaltyLv ? "满20级 · 已免负面代价" : "重装取舍 · 20级免负面";
            return null;
        }

        int Recommend(PerkDef[] c)
        {
            int best = 0;
            float bs = -1;
            for (int i = 0; i < c.Length; i++)
            {
                var p = c[i];
                float s = 1;
                foreach (var sl in B.Slots)
                {
                    if (sl.Unit == null) continue;
                    if (p.RoleGeneric)
                    {
                        if (sl.Unit.Def.Kind == p.GenericRole) s += sl.Unit.Star * 0.9f;
                    }
                    else if (sl.Unit.Hero == p.Hero) s += sl.Unit.Star;
                }
                if (p.RoleGeneric) s += 1.2f;
                if (p.Eff == Eff.Dmg || p.Eff == Eff.Count || p.Eff == Eff.UltPow || p.Eff == Eff.Conduct || p.Eff == Eff.Refract) s += 0.7f;
                if (p.Kind == PerkKind.Morph) s += 1.4f;
                if (p.Kind == PerkKind.Adv) s += 2.2f;
                if (p.Ult) s += 6f;
                if (p.Finisher) s += 5f;
                if (s > bs) { bs = s; best = i; }
            }
            return best;
        }

        void OpenCards()
        {
            var c = OpenModal("cards", 0.80f);
            Sfx.Play(Snd.Card);
            bool star = B.StarPick.HasValue;
            if (star)
            {
                Sfx.Play(Snd.Jackpot, 0.7f);
                Ui.Box(c, new Vector2(900, 380), new Vector2(0, 560), Pal.Gold.A(0.38f), Art.SoftDot);
                Ui.Icon(c, Defs.Hero(B.StarPick.Value).Art, 224, new Vector2(0, 640));
            }
            var head = star
                ? Ui.Outlined(c, $"恭喜获得满星{Defs.Hero(B.StarPick.Value).Name}！\n请选择1个额外技能", 48, Pal.Hex("FFE27A"), new Vector2(0, 456), new Vector2(980, 140), Pal.Hex("0E1A28"), 3f)
                : Ui.Outlined(c, "请选择", 60, Color.white, new Vector2(0, 404), new Vector2(400, 88), Pal.Hex("0E1A28"), 3f);
            for (int s = -1; s <= 1 && !star; s += 2)
            {
                Ui.Box(c, new Vector2(216, 4), new Vector2(s * 276, 404), Pal.Hex("B8D6EC").A(0.85f), Art.Pill);
                var dia = Ui.Box(c, new Vector2(20, 20), new Vector2(s * 164, 404), Pal.Hex("B8D6EC"), Art.RoundedSmall);
                dia.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                var dot2 = Ui.Box(c, new Vector2(12, 12), new Vector2(s * 144, 404), Pal.Hex("B8D6EC").A(0.7f), Art.RoundedSmall);
                dot2.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            Tween.Pop(head.transform, 0.3f);
            var cards = new List<RectTransform>();
            _cards = cards;
            BuildCards(c, cards);

            var watch = Ui.Label(c, "", 28, Pal.Hex("DCE8F5"), new Vector2(0, -372), new Vector2(640, 42));
            RectTransform reroll = null, takeAll = null;
            bool showTakeAll = !star && B.OfferTakeAll && Profile.S.AdTakeAll < 5;
            Action refresh = () =>
            {
                int left = B.RerolledOnce ? 0 : 1;
                watch.text = showTakeAll ? "天降神运！可一次性收下全部 3 张强化" : $"当局剩余刷新次数 {left}/1";
                if (reroll)
                {
                    reroll.gameObject.SetActive(left > 0 && !star);
                    reroll.anchoredPosition = new Vector2(showTakeAll ? -196 : 0, -476);
                }
                if (takeAll) takeAll.gameObject.SetActive(showTakeAll);
                watch.gameObject.SetActive(!star);
            };
            reroll = Ui.Btn(c, "刷新", new Vector2(320, 102), new Vector2(showTakeAll ? -196 : 0, -476), Pal.Teal, () =>
            {
                if (B.RerolledOnce) return;
                FakeAd("reroll", () =>
                {
                    B.Reroll();
                    foreach (var x in cards) if (x) Destroy(x.gameObject);
                    cards.Clear();
                    BuildCards(c, cards);
                    refresh();
                });
            }, 42, "ic_ad");
            if (showTakeAll)
            {
                takeAll = Ui.Btn(c, "全收下", new Vector2(340, 102), new Vector2(196, -476), Pal.Gold, () =>
                {
                    FakeAd("take_all", () =>
                    {
                        Profile.S.AdTakeAll++;
                        Profile.Save();
                        Sfx.Play(Snd.Jackpot, 0.8f);
                        CloseModal(() =>
                        {
                            B.PickAll();
                            Ui.Toast("鸿运当头！三张强化全部收下", -200);
                        });
                    });
                }, 42, "ic_ad");
            }
            refresh();
            if (_v.Auto != null) Tween.Run(c, 1.4f, k => { }, () => { if (_modalKind == "cards") PickCard(AutoPick(), cards); });
        }

        int AutoPick()
        {
            return Recommend(B.Choices);
        }

        void BuildCards(RectTransform c, List<RectTransform> cards)
        {
            var choices = B.Choices;
            const float cw = 326f, chh = 624f, gap = 22f;
            for (int i = 0; i < choices.Length; i++)
            {
                var p = choices[i];
                float x = (i - (choices.Length - 1) * 0.5f) * (cw + gap);
                var card = Ui.Rect(c, "card" + i);
                card.sizeDelta = new Vector2(cw, chh);
                card.anchoredPosition = new Vector2(x, -6);
                var hd = p.RoleGeneric ? null : Defs.Hero(p.Hero);
                var headC = CardHeadColor(p);

                // 宋瓷立式卡面：霁蓝顶栏 + 温润米白瓷身 + 细双线内框 + 底纹菱花。
                bool tutRec = _v.Tutorial && B.Enhances <= 1 && i == 0;
                bool firstFinTag = !tutRec && (p.Ult || p.Finisher) && !Meta.HasGuideFlag(Profile.S, Meta.GF_UltUnlock);
                if (tutRec)
                {
                    var recGlow = Ui.Box(card, new Vector2(cw + 28, chh + 28), Vector2.zero, Pal.Gold.A(0.55f), Art.GuideGlowFrame, "recGlow");
                    recGlow.type = Image.Type.Sliced;
                    recGlow.raycastTarget = false;
                    Tween.Run(recGlow, 999f, kk => recGlow.color = Pal.Gold.A(0.35f + 0.35f * Mathf.Sin(kk * 999f * 5f)));
                }
                Ui.Box(card, new Vector2(cw + 10, chh + 12), new Vector2(0, -8), new Color(0.02f, 0.05f, 0.1f, 0.48f), Art.Rounded);
                var face = Ui.Box(card, new Vector2(cw, chh), Vector2.zero, tutRec ? Pal.Hex("D89618") : p.RoleGeneric ? Pal.Hex("2CA878") : Pal.Hex("34495E"), Art.Rounded);
                Ui.Box(card, new Vector2(cw - 8, chh - 8), Vector2.zero, p.RoleGeneric ? Pal.Hex("F2FAF5") : Pal.Hex("F6F4EC"), Art.Rounded);

                float top = chh * 0.5f;
                float headH = 82f;
                float headY = top - 4 - headH * 0.5f;
                Ui.Box(card, new Vector2(cw - 8, headH), new Vector2(0, headY), headC, Art.Rounded);
                Ui.Box(card, new Vector2(cw - 8, 26), new Vector2(0, headY - headH * 0.5f + 12), headC, Art.White);
                Ui.Box(card, new Vector2(cw - 8, 3), new Vector2(0, headY - headH * 0.5f), headC.Mul(0.75f), Art.White);
                for (int s = -1; s <= 1; s += 2)
                {
                    var orn = Ui.Box(card, new Vector2(12, 12), new Vector2(s * (cw * 0.5f - 28), headY), Color.white.A(0.32f), Art.RoundedSmall);
                    orn.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                }
                bool fin = p.Ult || p.Finisher;
                bool hasSubHead = fin || p.RoleGeneric;
                Ui.Outlined(card, p.Name, hasSubHead ? 34 : 38, Color.white, new Vector2(0, headY + (hasSubHead ? 16 : 1)), new Vector2(cw - 56, hasSubHead ? 40 : headH), headC.Mul(0.4f), 2.3f);
                if (hasSubHead)
                {
                    // 顶栏副题，一行四字。框高 >= 42 且允许纵向不截断，彻底杜绝字高略超框高被裁成空白。
                    string kind = p.RoleGeneric ? "职 业 阵 营" : p.Ult ? "天 罡 大 招" : "本 命 奥 义";
                    float kindY = headY - 24f;
                    Ui.Box(card, new Vector2(24, 2), new Vector2(-98, kindY), Color.white.A(0.55f), Art.White);
                    Ui.Box(card, new Vector2(24, 2), new Vector2(98, kindY), Color.white.A(0.55f), Art.White);
                    var kindTx = Ui.Label(card, kind, 21, Pal.Hex(p.RoleGeneric ? "D8FFEC" : p.Ult ? "FFE4CC" : "FFE7A8"), new Vector2(0, kindY), new Vector2(cw - 64, 42), TextAnchor.MiddleCenter, Fonts.Heavy);
                    kindTx.fontSize = 21;
                    kindTx.horizontalOverflow = HorizontalWrapMode.Overflow;
                    kindTx.verticalOverflow = VerticalWrapMode.Overflow;
                }

                // 内衬细线框与底角菱纹
                float bodyH = chh - headH - 22f;
                float bodyY = -headH * 0.5f + 2f;
                Ui.Box(card, new Vector2(cw - 26, bodyH), new Vector2(0, bodyY), p.RoleGeneric ? Pal.Hex("B8DFCC") : Pal.Hex("E0DACB"), Art.RoundedSmall);
                Ui.Box(card, new Vector2(cw - 30, bodyH - 4), new Vector2(0, bodyY), p.RoleGeneric ? Pal.Hex("F2FAF5") : Pal.Hex("F6F4EC"), Art.RoundedSmall);
                var botDia = Ui.Box(card, new Vector2(12, 12), new Vector2(0, -top + 13), p.RoleGeneric ? Pal.Hex("86C8A8") : Pal.Hex("D6CEBC"), Art.RoundedSmall);
                botDia.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

                // 乡亲立绘居中 / L4 阵营卡展示翠玉金边军营徽章；大招/奥义只在右上留技能徽。
                if (p.RoleGeneric)
                {
                    Ui.Box(card, new Vector2(174, 174), new Vector2(0, 102), Pal.Hex("1C8A62").A(0.16f), Art.SoftDot);
                    Ui.Box(card, new Vector2(150, 150), new Vector2(0, 102), Pal.Hex("D4A036"), Art.Circle);
                    Ui.Box(card, new Vector2(138, 138), new Vector2(0, 102), Pal.Hex("14362C"), Art.Circle);
                    Ui.Icon(card, PerkIcon(p), 106, new Vector2(0, 102));
                    Ui.Label(card, $"{Defs.RoleCampName(p.GenericRole)} · 全体{Defs.RoleName(p.GenericRole)}", 23, Pal.Hex("1A6E4E"), new Vector2(0, -6), new Vector2(cw - 44, 32), TextAnchor.MiddleCenter, Fonts.Heavy);
                }
                else
                {
                    Ui.Box(card, new Vector2(150, 32), new Vector2(0, 30), new Color(0.05f, 0.1f, 0.16f, 0.14f), Art.GroundShadow);
                    Ui.Icon(card, PerkIcon(p), 178, new Vector2(0, 96));
                    if (fin)
                    {
                        var kit = HeroKits.Of(p.Hero);
                        string skIc = p.Ult ? (hd.UltIcon ?? hd.AtkIcon) : kit.FinisherIcon;
                        MetaFx.Hex(card, skIc, 54, new Vector2(cw * 0.5f - 48f, 148f), false, hd.Rarity);
                    }
                    Ui.Label(card, $"{hd.Name} · {hd.Role}", 23, Pal.Hex("5E7082"), new Vector2(0, -6), new Vector2(cw - 48, 32), TextAnchor.MiddleCenter, Fonts.Heavy);
                }

                Ui.Box(card, new Vector2(cw - 64, 2), new Vector2(0, -34), Pal.Hex("E2DDD0"), Art.White);
                int heroLv = p.RoleGeneric ? 1 : B.Lo.Lv[(int)p.Hero];
                string note = PerkNote(p, heroLv);
                bool hasFoot = note != null || p.Max > 1;
                float bodyCenterY = hasFoot ? -141f : -154f;
                float bodyZoneH = hasFoot ? 182f : 206f;
                RenderPerkRows(card, Defs.PerkDesc(p, heroLv), bodyCenterY, cw - 30f, bodyZoneH, 27, true);

                float foot = -top + 42f;
                if (note != null)
                {
                    var kc = p.RoleGeneric ? Pal.Hex("1C8A62") : KindColor(p.Kind);
                    Ui.Pill(card, new Vector2(cw - 44f, 38f), new Vector2(0, foot), p.RoleGeneric ? Ui.PillStyle.Jade : Ui.PillStyle.Ivory, "noteBg");
                    var nt = Ui.Label(card, note, 19, p.RoleGeneric ? Pal.Hex("F2FFF4") : kc, new Vector2(0, foot + 0.5f), new Vector2(cw - 72f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
                    nt.fontSize = 19;
                    nt.resizeTextForBestFit = true;
                    nt.resizeTextMinSize = 15;
                    nt.resizeTextMaxSize = 19;
                    nt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    nt.verticalOverflow = VerticalWrapMode.Truncate;
                }
                else if (p.Max > 1)
                {
                    Ui.Pill(card, new Vector2(166f, 36f), new Vector2(0, foot), Ui.PillStyle.Ivory, "lvBg");
                    var lvTag = Ui.Label(card, $"等级 {B.Level(p.Id)} → {B.Level(p.Id) + 1}", 19, Pal.Hex("4E5C6A"), new Vector2(0, foot + 0.5f), new Vector2(144f, 32f), TextAnchor.MiddleCenter, Fonts.Heavy);
                    lvTag.fontSize = 19;
                }
                int idx = i;
                Ui.Tap(face, () => PickCard(idx, cards), card);
                if (tutRec || firstFinTag)
                {
                    var recPill = Ui.Pill(card, new Vector2(tutRec ? 172f : 204f, 42f), new Vector2(0f, chh * 0.5f + 12f),
                        tutRec ? Ui.PillStyle.Crimson : Ui.PillStyle.Gold, "recTag");
                    recPill.raycastTarget = false;
                    Ui.Outlined(recPill.transform, tutRec ? "★ 推荐强卡" : "★ 5级觉醒必选", 21, Pal.Hex("FFFBE0"),
                        new Vector2(0f, 1f), new Vector2(182f, 36f), Pal.Hex("5A140C"), 1.8f).raycastTarget = false;
                }
                Tween.Pop(card, 0.32f, 0.05f + i * 0.07f);
                cards.Add(card);
            }
        }

        void PickCard(int i, List<RectTransform> cards)
        {
            if (_modalKind != "cards" || B.Phase != Phase.Choosing) return;
            _modalKind = "picking";
            var p = B.Choices[i];
            Sfx.Play(Snd.Merge, 0.7f, 1.1f);
            for (int k = 0; k < cards.Count; k++)
            {
                var card = cards[k];
                if (k == i)
                {
                    Tween.Run(card, 0.35f, t => card.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t * Mathf.PI)));
                }
                else
                {
                    var g = card.gameObject.AddComponent<CanvasGroup>();
                    Tween.Fade(g, 1, 0, 0.2f);
                }
            }
            Tween.Run(_root, 0.4f, k => { }, () =>
            {
                if (!_root || _v == null || B == null) return;
                CloseModal();
                B.Pick(i);
                Ui.Toast((p.RoleGeneric ? "阵营强化：" : p.Ult ? "解锁大招：" : p.Finisher ? "觉醒奥义：" : p.Star ? "满星技能：" : "获得：") + p.Name, -200);
            });
        }

        // ---------------- v1.1.0 Sprint A：村长活剧开场 + 百人斩连击 + 0.35s大招横幅 + 吴校长锦囊 + 防线角楼救场 ----------------

        void UpdateOpeningShout()
        {
            if (_openingShoutDone || B == null || _v == null) return;
            if (_v.Auto != null || Blocking || B.Phase != Phase.Running) return;
            if (B.Time < 0.45f) return;
            _openingShoutDone = true;
            if (B.Stage.Mode == StageMode.Main)
                ShowLordOpeningShout(true);
        }

        public void ShowLordShoutForQa() => ShowLordOpeningShout(false);

        void ShowLordOpeningShout(bool playVoice)
        {
            Say("外星人降落啦！乡亲们别慌，抄家伙上！", 3.2f);
            if (_v.Leader != null) Tween.Punch(_v.Leader, 0.25f, 0.10f);
            if (playVoice) Sfx.PlayVoice("vo_songjiang_start", 0.96f, true);
        }

        void BuildComboHud()
        {
            _comboRoot = TopRt(-268, 238, new Vector2(252, 108), "comboHud");
            _comboGlow = Ui.Box(_comboRoot, new Vector2(284, 138), Vector2.zero, Pal.Hex("FF9828").A(0f), Art.SoftDot, "glow");
            _comboGlow.raycastTarget = false;
            Ui.Box(_comboRoot, new Vector2(250, 102), new Vector2(0, -4), Pal.Shadow, Art.RoundedSmall).raycastTarget = false;
            _comboRim = Ui.Box(_comboRoot, new Vector2(248, 100), Vector2.zero, Pal.Hex("E89A28"), Art.RoundedSmall, "rim");
            _comboRim.raycastTarget = false;
            Ui.Box(_comboRoot, new Vector2(238, 90), Vector2.zero, Pal.Hex("1A1014").A(0.92f), Art.RoundedSmall).raycastTarget = false;
            _comboNum = Ui.Outlined(_comboRoot, "0 连斩", 34, Pal.Hex("FFE678"), new Vector2(0, 22), new Vector2(228, 44), Pal.Hex("5A1408"), 2.4f);
            _comboNum.horizontalOverflow = HorizontalWrapMode.Overflow;
            _comboNum.verticalOverflow = VerticalWrapMode.Overflow;
            _comboNum.raycastTarget = false;
            _comboTitle = Ui.Label(_comboRoot, "", 20, Pal.Hex("FFB86A"), new Vector2(0, -14), new Vector2(232, 34), TextAnchor.MiddleCenter, Fonts.Heavy);
            _comboTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _comboTitle.verticalOverflow = VerticalWrapMode.Overflow;
            _comboTitle.raycastTarget = false;
            Ui.Box(_comboRoot, new Vector2(212, 7), new Vector2(0, -37), Pal.Hex("38201C"), Art.Pill).raycastTarget = false;
            _comboBar = Ui.Box(_comboRoot, new Vector2(212, 7), new Vector2(-106, -37), Pal.Hex("FFAC32"), Art.Pill, "bar");
            _comboBar.rectTransform.pivot = new Vector2(0f, 0.5f);
            _comboBar.rectTransform.anchoredPosition = new Vector2(-106, -37);
            _comboBar.raycastTarget = false;
            _comboRoot.gameObject.SetActive(false);
        }

        void UpdateComboHud(float dt)
        {
            if (_comboRoot == null || B == null) return;
            bool show = B.Phase == Phase.Running && !Blocking && !InfoOpen && B.Combo >= 3;
            if (_comboRoot.gameObject.activeSelf != show) _comboRoot.gameObject.SetActive(show);
            if (!show) { _lastComboShown = 0; return; }
            if (B.Combo != _lastComboShown)
            {
                _lastComboShown = B.Combo;
                _comboNum.text = $"{B.Combo} 连斩";
                _comboRoot.localScale = Vector3.one;
                Tween.Punch(_comboRoot, 0.16f, B.ComboTier >= 2 ? 0.14f : 0.08f);
            }
            int tier = B.ComboTier;
            bool frenzy = B.ComboFrenzyT > 0f;
            _comboTitle.text = tier >= 4 ? (frenzy ? "百人斩 · 暴+15%!" : "百连击 · 全村反击")
                : tier == 3 ? (frenzy ? "威震村口 · 暴+10%" : "威震村口")
                : tier == 2 ? (frenzy ? "势如破竹 · 暴+6%" : "势如破竹")
                : tier == 1 ? "十步杀一人"
                : "连击蓄势中";
            _comboTitle.color = tier >= 3 ? Pal.Hex("FFE678") : tier >= 2 ? Pal.Hex("FF9658") : Pal.Hex("D8C6A8");
            _comboRim.color = tier >= 4 ? Pal.Hex("FF4E2A") : tier >= 2 ? Pal.Hex("F2A22C") : Pal.Hex("A86E34");
            _comboBar.color = frenzy ? Pal.Hex("FF5C28") : Pal.Hex("F5B83C");
            float ratio = Mathf.Clamp01(B.ComboT / Battle.ComboWindowSec);
            _comboBar.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, 212f * ratio), 7f);
            _comboGlow.color = Pal.Hex("FF8820").A(frenzy ? 0.34f + 0.18f * Mathf.Sin(Time.unscaledTime * 8f) : 0f);
        }

        public void OnComboMilestone(int combo, int tier)
        {
            if (_comboRoot == null) return;
            _comboRoot.gameObject.SetActive(true);
            _comboRoot.localScale = Vector3.one;
            Tween.Punch(_comboRoot, 0.28f, 0.22f);
            if (tier >= 2)
            {
                string shout = tier >= 4 ? "百连击！全村反击！" : tier == 3 ? "60连击 · 威震全村！" : "30连击 · 势如破竹！";
                Say(shout, 2.0f);
            }
        }

        public void ShowCutInForQa(HeroId h, string skillName, string tag) => ShowCutIn(h, skillName, tag, false);

        /// <summary>v1.1.0 0.35s 水墨鎏金英雄奥义/大招半屏横幅演出（非阻挡、0卡顿，并同步播放武将中文配音）。</summary>
        public void ShowCutIn(HeroId h, string skillName, string tag, bool playVoice = true)
        {
            if (_announce == null) return;
            if (_cutInRoot != null) { Destroy(_cutInRoot.gameObject); _cutInRoot = null; }
            var hd = Defs.Hero(h);
            var rCol = MetaUi.RarityColor(hd.Rarity);
            var root = Ui.Rect(_announce, "heroCutIn");
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(1080, 214);
            root.anchoredPosition = new Vector2(0, 224);
            _cutInRoot = root;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            // 1. 深邃墨黑横贯底带 + 上下鎏金赤红双线 + 中央疾风金光条
            Ui.Box(root, new Vector2(1080, 178), new Vector2(0, -6), new Color(0, 0, 0, 0.45f), Art.White).raycastTarget = false;
            Ui.Box(root, new Vector2(1080, 172), Vector2.zero, Pal.Hex("0B1422").A(0.93f), Art.White).raycastTarget = false;
            Ui.Box(root, new Vector2(1080, 86), new Vector2(0, 8), rCol.A(0.24f), Art.SoftDot).raycastTarget = false;
            Ui.Box(root, new Vector2(1080, 6), new Vector2(0, 86), Pal.Hex("F5C44E"), Art.White).raycastTarget = false;
            Ui.Box(root, new Vector2(1080, 4), new Vector2(0, 78), Pal.Hex("D84428"), Art.White).raycastTarget = false;
            Ui.Box(root, new Vector2(1080, 6), new Vector2(0, -86), Pal.Hex("F5C44E"), Art.White).raycastTarget = false;
            Ui.Box(root, new Vector2(1080, 4), new Vector2(0, -78), Pal.Hex("D84428"), Art.White).raycastTarget = false;

            // 2. 左侧破框英雄立绘（背后鎏金光晕）
            var heroNode = Ui.Rect(root, "heroPort");
            heroNode.sizeDelta = new Vector2(280, 260);
            heroNode.anchoredPosition = new Vector2(-340, 10);
            Ui.Box(heroNode, new Vector2(270, 270), Vector2.zero, Pal.Gold.A(0.52f), Art.SoftDot).raycastTarget = false;
            Ui.Box(heroNode, new Vector2(198, 198), Vector2.zero, Pal.Hex("F5C44E"), Art.Circle).raycastTarget = false;
            Ui.Box(heroNode, new Vector2(184, 184), Vector2.zero, Pal.Hex("15283C"), Art.Circle).raycastTarget = false;
            string cutArt = (tag.Contains("觉醒") && Defs.HasStar4Form(h) && Art.Has(Defs.Star4Art(h))) ? Defs.Star4Art(h) : hd.Art;
            Ui.Icon(heroNode, cutArt, 232, new Vector2(0, 8)).raycastTarget = false;

            // 3. 右侧鎏金印章标签 + 超大墨金招式名 + 流光刀锋线
            var textNode = Ui.Rect(root, "textNode");
            textNode.sizeDelta = new Vector2(720, 160);
            textNode.anchoredPosition = new Vector2(132, 0);
            var pill = Ui.Pill(textNode, new Vector2(288, 44), new Vector2(-166, 46), tag.Contains("觉醒") ? Ui.PillStyle.Gold : Ui.PillStyle.Crimson, "cutTag");
            pill.raycastTarget = false;
            var cutTagTxt = Ui.Outlined(pill.transform, tag, 23, Pal.Hex("FFFBE0"), new Vector2(0, 1), new Vector2(246, 36), Pal.Hex("4A1606"), 1.8f);
            cutTagTxt.raycastTarget = false;
            MetaUi.Fit(cutTagTxt, 18);
            var title = Ui.Outlined(textNode, $"{hd.Name} · {skillName}", 50, Pal.Hex("FFF2B0"), new Vector2(0, -10), new Vector2(680, 72), Pal.Hex("5A2606"), 3.6f, TextAnchor.MiddleLeft);
            title.raycastTarget = false;
            MetaUi.Fit(title, 34);
            Ui.Box(textNode, new Vector2(640, 4), new Vector2(-16, -54), Pal.Hex("FFE078").A(0.85f), Art.Pill).raycastTarget = false;

            if (playVoice) Sfx.PlayVoice(Sfx.HeroUltVoice(h), 1.0f, true);

            Tween.Run(root, 1.38f, k =>
            {
                if (k < 0.16f)
                {
                    float e = Tween.OutCubic(k / 0.16f);
                    cg.alpha = e;
                    heroNode.anchoredPosition = new Vector2(Mathf.Lerp(-680f, -340f, e), 10f);
                    textNode.anchoredPosition = new Vector2(Mathf.Lerp(620f, 132f, e), 0f);
                }
                else if (k > 0.82f)
                {
                    float e = Tween.InCubic((k - 0.82f) / 0.18f);
                    cg.alpha = 1f - e;
                    textNode.anchoredPosition = new Vector2(Mathf.Lerp(132f, -140f, e), 0f);
                }
                else
                {
                    cg.alpha = 1f;
                    heroNode.anchoredPosition = new Vector2(-340f, 10f);
                    textNode.anchoredPosition = new Vector2(132f, 0f);
                }
            }, () =>
            {
                if (_cutInRoot == root) _cutInRoot = null;
                if (root) Destroy(root.gameObject);
            });
        }

        public void OpenBoonModalForQa() => OpenBoonModal(false);

        /// <summary>v1.1.0 第 3 波「吴校长锦囊」局内随机天胡三选一奇遇弹窗（全免费）。</summary>
        void OpenBoonModal(bool playVoice = true)
        {
            if (_modal != null) return;
            var c = OpenModal("boon", 0.80f);
            Sfx.Play(Snd.Card);
            if (playVoice) Sfx.PlayVoice("vo_zhiduoxing", 1.0f, true);

            // 顶栏吴校长军师立绘 + 金边题匾
            var header = Ui.Rect(c, "boonHeader");
            header.sizeDelta = new Vector2(960, 174);
            header.anchoredPosition = new Vector2(0, 454);
            Ui.Box(header, new Vector2(960, 152), new Vector2(0, -6), Pal.Shadow, Art.Rounded);
            Ui.Box(header, new Vector2(960, 148), Vector2.zero, Pal.Hex("D69E32"), Art.Rounded);
            Ui.Box(header, new Vector2(948, 136), Vector2.zero, Pal.Hex("14263A"), Art.Rounded);
            Ui.Box(header, new Vector2(144, 144), new Vector2(-384, 4), Pal.Gold.A(0.32f), Art.SoftDot);
            Ui.Icon(header, "hero_wuyong", 156, new Vector2(-384, 8));
            Ui.Outlined(header, "吴校长锦囊 · 破阵奇遇", 48, Pal.Hex("FFE686"), new Vector2(68, 24), new Vector2(720, 62), Pal.Hex("241204"), 3.0f, TextAnchor.MiddleLeft);
            Ui.Label(header, "吴校长献上三条村口妙计，任选其一即刻生效（免费）", 26, Pal.Hex("C8E0F6"), new Vector2(68, -32), new Vector2(720, 40), TextAnchor.MiddleLeft, Fonts.Heavy);
            Tween.Pop(header, 0.28f);

            const float cw = 322f, ch = 594f, gap = 22f;
            Color[] headCols = { Pal.Hex("1D78B4"), Pal.Hex("C68618"), Pal.Hex("C63A24") };
            Color[] bgTints = { Pal.Hex("EEF7FC"), Pal.Hex("FCF8EC"), Pal.Hex("FCF2EE") };
            var boons = Defs.Boons;
            for (int i = 0; i < boons.Length; i++)
            {
                var b = boons[i];
                float x = (i - (boons.Length - 1) * 0.5f) * (cw + gap);
                var card = Ui.Rect(c, "boonCard" + i);
                card.sizeDelta = new Vector2(cw, ch);
                card.anchoredPosition = new Vector2(x, -26);
                var hc = headCols[i % headCols.Length];

                Ui.Box(card, new Vector2(cw + 10, ch + 12), new Vector2(0, -8), new Color(0.02f, 0.05f, 0.10f, 0.50f), Art.Rounded);
                var face = Ui.Box(card, new Vector2(cw, ch), Vector2.zero, hc, Art.Rounded);
                Ui.Box(card, new Vector2(cw - 8, ch - 8), Vector2.zero, bgTints[i % bgTints.Length], Art.Rounded);

                float top = ch * 0.5f;
                const float headH = 92f;
                float headY = top - 4 - headH * 0.5f;
                Ui.Box(card, new Vector2(cw - 8, headH), new Vector2(0, headY), hc, Art.Rounded);
                Ui.Box(card, new Vector2(cw - 8, 24), new Vector2(0, headY - headH * 0.5f + 12), hc, Art.White);
                Ui.Outlined(card, b.Name, 40, Color.white, new Vector2(0, headY + 14), new Vector2(cw - 32, 48), hc.Mul(0.4f), 2.5f);
                Ui.Label(card, b.Tag, 24, Pal.Hex("FFF2BA"), new Vector2(0, headY - 24), new Vector2(cw - 40, 32), TextAnchor.MiddleCenter, Fonts.Heavy);

                // 图标光盘
                Ui.Box(card, new Vector2(180, 180), new Vector2(0, 86), hc.A(0.18f), Art.SoftDot);
                Ui.Box(card, new Vector2(154, 154), new Vector2(0, 86), Pal.Hex("E2B048"), Art.Circle);
                Ui.Box(card, new Vector2(142, 142), new Vector2(0, 86), Pal.Hex("15283C"), Art.Circle);
                Ui.Icon(card, b.Icon, 108, new Vector2(0, 86));

                Ui.Box(card, new Vector2(cw - 60, 2), new Vector2(0, -18), Pal.Hex("DCD4C4"), Art.White);
                RenderPerkRows(card, b.Desc, -124f, cw - 36f, 168f, 27, false);

                var kind = b.Kind;
                var bName = b.Name;
                Action pickBoon = () =>
                {
                    if (_modalKind != "boon") return;
                    _modalKind = "boon_picked";
                    Sfx.Play(Snd.Awaken, 0.85f);
                    Tween.Run(card, 0.24f, k => card.localScale = Vector3.one * (1f + 0.10f * Mathf.Sin(k * Mathf.PI)), () =>
                    {
                        CloseModal(() =>
                        {
                            B.PickBoon(kind);
                            Say($"妙计「{bName}」已施展！", 2.4f);
                            Ui.Toast("吴校长锦囊生效：" + bName, -200);
                        });
                    });
                };

                // 底部行动按钮：升级为高定立体 3D 釉面按钮（全面告别扁平程序椭圆）
                Ui.Btn(card, "立即施计", new Vector2(cw - 56, 74), new Vector2(0, -top + 64), hc, pickBoon, 30,
                    null, i == 1 ? Pal.Hex("542F06") : Color.white);
                Ui.Tap(face, pickBoon, card);
                Tween.Pop(card, 0.30f, 0.06f + i * 0.08f);
            }

            Ui.Label(c, "第 3 波专属福利 · 选择后立即继续战斗", 26, Pal.Hex("B8CCE0"), new Vector2(0, -372), new Vector2(640, 42));
        }

        /// <summary>v1.1.0 防线右角楼「拖拉机火攻」主动救场大杀器（不挤占底部三件套：1次免费 + 1次广告附带+35%回血）。</summary>
        void BuildWallRescueButton()
        {
            _rescueRoot = Ui.Bottom(_root, 456, Ui.FromBottom(-3.05f), new Vector2(124, 134), "wallRescue");
            _rescueGlow = Ui.Box(_rescueRoot, new Vector2(136, 136), new Vector2(0, 12), Pal.Hex("FF7E24").A(0f), Art.SoftDot, "glow");
            _rescueGlow.raycastTarget = false;
            Ui.Box(_rescueRoot, new Vector2(96, 96), new Vector2(0, 8), Pal.Shadow, Art.Circle).raycastTarget = false;
            _rescueRim = Ui.Box(_rescueRoot, new Vector2(94, 94), new Vector2(0, 12), Pal.Hex("F2A832"), Art.Circle, "rim");
            var face = Ui.Box(_rescueRoot, new Vector2(82, 82), new Vector2(0, 12), Pal.Hex("341812"), Art.Circle, "face");
            Ui.Icon(_rescueRoot, "fx_fireball", 72, new Vector2(0, 14)).raycastTarget = false;
            _rescueCdFill = Ui.Box(_rescueRoot, new Vector2(82, 82), new Vector2(0, 12), new Color(0.05f, 0.08f, 0.14f, 0.72f), Art.Circle, "cdMask");
            _rescueCdFill.type = Image.Type.Filled;
            _rescueCdFill.fillMethod = Image.FillMethod.Radial360;
            _rescueCdFill.fillOrigin = (int)Image.Origin360.Top;
            _rescueCdFill.fillClockwise = false;
            _rescueCdFill.raycastTarget = false;
            _rescueCdText = Ui.Outlined(_rescueRoot, "", 24, Pal.Hex("FFE69E"), new Vector2(0, 12), new Vector2(84, 34), Pal.Ink, 2f);
            _rescueCdText.raycastTarget = false;

            _rescuePill = Ui.Pill(_rescueRoot, new Vector2(132, 36), new Vector2(0, -44), Ui.PillStyle.Crimson, "pill");
            _rescuePill.raycastTarget = false;
            var adIc = Ui.Icon(_rescuePill.transform, "ic_ad", 22, new Vector2(-42, 0), "ad");
            adIc.raycastTarget = false;
            _rescueAdIcon = adIc.gameObject;
            _rescueAdIcon.SetActive(false);
            _rescueLabel = Ui.Outlined(_rescuePill.transform, "天火·免费", 19, Color.white, Vector2.zero, new Vector2(114, 30), Pal.Hex("381008"), 1.6f);
            _rescueLabel.raycastTarget = false;

            Ui.Tap(face, OnTapWallRescue, _rescueRoot, false);
            _rescueRoot.gameObject.SetActive(false);
        }

        void UpdateWallRescueButton()
        {
            if (_rescueRoot == null || B == null) return;
            bool show = B.Phase == Phase.Running && !Blocking && !InfoOpen && B.WallRescueUnlocked
                && (B.CanFreeWallRescue || B.CanAdWallRescue || (B.WallRescueUsed == 1 && B.WallRescueCd > 0f));
            if (_rescueRoot.gameObject.activeSelf != show) _rescueRoot.gameObject.SetActive(show);
            if (!show) return;

            bool freeReady = B.CanFreeWallRescue;
            bool adReady = B.CanAdWallRescue;
            bool onCd = B.WallRescueCd > 0.05f;
            _rescueCdFill.fillAmount = onCd ? Mathf.Clamp01(B.WallRescueCd / 18f) : 0f;
            _rescueCdText.text = onCd ? $"{Mathf.CeilToInt(B.WallRescueCd)}s" : "";
            _rescueAdIcon.SetActive(adReady);
            if (freeReady)
            {
                _rescueRim.color = Pal.Hex("FFC244");
                _rescuePill.sprite = Art.Skin("pill_crimson");
                _rescuePill.color = Color.white;
                _rescueLabel.rectTransform.anchoredPosition = Vector2.zero;
                _rescueLabel.text = "天火·免费";
                _rescueGlow.color = Pal.Hex("FF9628").A(0.42f + 0.24f * Mathf.Sin(Time.unscaledTime * 6.5f));
            }
            else if (adReady)
            {
                _rescueRim.color = Pal.Hex("5CE688");
                _rescuePill.sprite = Art.Skin("pill_jade");
                _rescuePill.color = Color.white;
                _rescueLabel.rectTransform.anchoredPosition = new Vector2(11, 0);
                _rescueLabel.text = "天火+35%";
                _rescueGlow.color = Pal.Hex("58E888").A(0.32f + 0.18f * Mathf.Sin(Time.unscaledTime * 5f));
            }
            else
            {
                _rescueRim.color = Pal.Hex("6B7E92");
                _rescuePill.sprite = Art.Skin("pill_obsidian");
                _rescuePill.color = Color.white;
                _rescueLabel.rectTransform.anchoredPosition = Vector2.zero;
                _rescueLabel.text = "装填中";
                _rescueGlow.color = Color.clear;
            }
        }

        void OnTapWallRescue()
        {
            if (Blocking || B == null || B.Phase != Phase.Running) return;
            if (B.CanFreeWallRescue)
            {
                B.TriggerWallRescue(false);
                Tween.Punch(_rescueRoot, 0.26f, 0.18f);
                return;
            }
            if (B.CanAdWallRescue)
            {
                FakeAd("wall_rescue", () =>
                {
                    if (this == null || B == null || B.Phase != Phase.Running) return;
                    B.TriggerWallRescue(true);
                });
                return;
            }
            Sfx.Play(Snd.Deny, 0.5f);
        }

        // ---------------- 老虎机（对标《永远的蔚蓝星球》木匣滚轮 + 顶部横向清晰奖励卡） ----------------

        string RandomReelArt()
        {
            if (UnityEngine.Random.value < 0.55f || B.Lineup == null || B.Lineup.Length == 0) return "ic_silver";
            return Defs.Hero(B.Lineup[UnityEngine.Random.Range(0, B.Lineup.Length)]).Art;
        }

        string FinalReelArt(Reel[] r, int idx)
        {
            if (r == null || idx < 0 || idx >= r.Length || r[idx] == Reel.Silver) return "ic_silver";
            var heroes = B.ReelCellHeroes;
            var h = heroes != null && idx < heroes.Length ? heroes[idx] : B.Lineup[0];
            return Defs.Hero(h).Art;
        }

        void OpenReels()
        {
            var c = OpenModal("reels", 0.74f);
            int cnt = B.ReelCount;
            bool gold5 = cnt >= 5;

            bool canClose = false, usedLucky = false;
            Reel[] r = null;

            Action collect = () =>
            {
                if (!canClose || _modalKind != "reels") return;
                _modalKind = "collecting";
                int gainedSilver = r != null ? B.ReelSilverOf(r) : 0;
                CloseModal(() =>
                {
                    B.ApplyReels(r);
                    if (gainedSilver > 0) QueueCoin(gainedSilver);
                });
                Sfx.Play(Snd.Coin, 0.8f);
            };

            // 全屏空白处点击关闭层（停轮展示完奖励后生效）
            var bgTap = Ui.Fill(c, Color.clear, true, "tapBlank");
            Ui.Tap(bgTap.GetComponent<Graphic>(), collect, null, false);

            // 背景柔光层在摇奖机后，前景徽标与彩带层压在摇奖机前（防止「超爽!!!」被摇奖机上木梁遮挡）
            var backFxLayer = Ui.Rect(c, "reelBackFx");
            backFxLayer.sizeDelta = new Vector2(1080, 1920);

            // 中下区：古风木架赤金摇奖机箱体（不再用大白板盖住滚轮，也不让大字糊标题）
            var machine = Ui.Rect(c, "reelMachine");
            machine.anchoredPosition = new Vector2(0, -196);
            float mw = gold5 ? 984f : 908f;
            const float mh = 316f;
            machine.sizeDelta = new Vector2(mw, mh + 96f);
            Ui.Fill(machine, Color.clear, true, "eatMachine");

            // 上下木质横梁与立柱底座（还原参考图厚实木匣造型）
            foreach (float sx in new[] { -mw * 0.36f, mw * 0.36f })
            {
                Ui.Box(machine, new Vector2(104, mh + 92), new Vector2(sx, 0), Pal.Hex("4A2E16"), Art.RoundedSmall);
                Ui.Box(machine, new Vector2(94, mh + 82), new Vector2(sx, 0), Pal.Hex("9E7244"), Art.RoundedSmall);
            }
            foreach (float by in new[] { mh * 0.5f + 22f, -mh * 0.5f - 22f })
            {
                Ui.Box(machine, new Vector2(mw - 36f, 58f), new Vector2(0, by - 4f), Pal.Shadow, Art.RoundedSmall);
                Ui.Box(machine, new Vector2(mw - 36f, 56f), new Vector2(0, by), Pal.Hex("4A2E16"), Art.RoundedSmall);
                Ui.Box(machine, new Vector2(mw - 46f, 46f), new Vector2(0, by), Pal.Hex("B58552"), Art.RoundedSmall);
            }

            // 赤褐金边滚轮主箱体
            Ui.Box(machine, new Vector2(mw + 8f, mh + 10f), new Vector2(0, -8f), Pal.Shadow, Art.Rounded);
            Ui.Box(machine, new Vector2(mw, mh), Vector2.zero, Pal.Hex("4E221C"), Art.Rounded);
            Ui.Box(machine, new Vector2(mw - 10f, mh - 10f), Vector2.zero, gold5 ? Pal.Hex("A84B3E") : Pal.Hex("8E4239"), Art.Rounded);
            Ui.Box(machine, new Vector2(mw - 28f, mh - 28f), Vector2.zero, Pal.Hex("682922"), Art.Rounded);

            var icons = new Image[cnt];
            var peekTops = new Image[cnt];
            var peekBots = new Image[cnt];
            var windows = new RectTransform[cnt];
            float step = gold5 ? 178f : 202f;
            float cellW = gold5 ? 160f : 182f;
            const float cellH = 242f;
            for (int i = 0; i < cnt; i++)
            {
                float x = (i - (cnt - 1) * 0.5f) * step;
                var w = Ui.Rect(machine, "reel" + i);
                w.anchoredPosition = Vector2.zero + new Vector2(x, 0);
                w.sizeDelta = new Vector2(cellW, cellH);
                Ui.Box(w, new Vector2(cellW + 8f, cellH + 8f), Vector2.zero, gold5 ? Pal.Hex("D9A13B") : Pal.Hex("B8893A"), Art.Rounded);

                var drum = Ui.Box(w, new Vector2(cellW - 4f, cellH - 4f), Vector2.zero, Pal.Hex("F5DF74"), Art.Rounded, "drum");
                drum.raycastTarget = false;
                var mask = drum.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = true;

                // 上下滚轮微露半截相邻图案（对齐参考图真实滚筒质感）
                peekTops[i] = Ui.Icon(drum.transform, RandomReelArt(), 96, new Vector2(0, 138));
                peekTops[i].color = new Color(1f, 1f, 1f, 0.88f);
                peekBots[i] = Ui.Icon(drum.transform, RandomReelArt(), 96, new Vector2(0, -138));
                peekBots[i].color = new Color(1f, 1f, 1f, 0.88f);
                icons[i] = Ui.Icon(drum.transform, i % 2 == 0 ? "ic_silver" : RandomReelArt(), 114, Vector2.zero);

                // 上下滚筒弧面暗影
                var shadeTop = Ui.Box(drum.transform, new Vector2(cellW, 44f), new Vector2(0, cellH * 0.5f - 22f), new Color(0.20f, 0.12f, 0.04f, 0.24f), Art.FadeDown);
                shadeTop.type = Image.Type.Simple;
                var shadeBot = Ui.Box(drum.transform, new Vector2(cellW, 44f), new Vector2(0, -cellH * 0.5f + 22f), new Color(0.20f, 0.12f, 0.04f, 0.24f), Art.FadeDown);
                shadeBot.type = Image.Type.Simple;
                shadeBot.rectTransform.localScale = new Vector3(1f, -1f, 1f);

                windows[i] = w;
            }

            // 前景层：停轮后弹出的横向奖励详情卡 + 顶层「超爽!!!」大字与彩带
            var cardsLayer = Ui.Rect(c, "reelCards");
            cardsLayer.sizeDelta = new Vector2(1080, 1920);
            var fxLayer = Ui.Rect(c, "reelFx");
            fxLayer.sizeDelta = new Vector2(1080, 1920);

            var closeHint = Ui.Outlined(c, "点击空白处关闭", 30, Pal.Hex("E8EEF5"), new Vector2(0, -442), new Vector2(520, 46), Pal.Hex("0E1824"), 2.2f);
            closeHint.gameObject.SetActive(false);

            RectTransform takeBtn = null, luckyBtn = null;
            Action showAfterSpin = () =>
            {
                canClose = true;
                foreach (Transform ch in backFxLayer) Destroy(ch.gameObject);
                foreach (Transform ch in fxLayer) Destroy(ch.gameObject);
                foreach (Transform ch in cardsLayer) Destroy(ch.gameObject);

                bool all = Battle.IsAllSame(r);
                bool big = Battle.IsBigReelWin(r);
                if (big) Jackpot(backFxLayer, fxLayer);
                BuildReelRewardCards(cardsLayer, r, big);

                closeHint.gameObject.SetActive(true);
                bool canLucky = !all && !usedLucky && _v.Auto == null;
                if (takeBtn)
                {
                    takeBtn.anchoredPosition = new Vector2(canLucky ? -188 : 0, -536);
                    takeBtn.gameObject.SetActive(canLucky);
                    if (canLucky) Tween.Pop(takeBtn, 0.22f);
                }
                if (luckyBtn)
                {
                    luckyBtn.gameObject.SetActive(canLucky);
                    if (canLucky) Tween.Pop(luckyBtn, 0.22f);
                }
                if (_v.Auto != null) Tween.Run(c, 1.2f, k => { }, collect);
            };

            takeBtn = Ui.Btn(c, "收下", new Vector2(310, 104), new Vector2(-188, -536), Pal.Orange, collect, 42);
            takeBtn.gameObject.SetActive(false);
            luckyBtn = Ui.Btn(c, "鸿运重转", new Vector2(340, 104), new Vector2(188, -536), Pal.Gold, () =>
            {
                if (usedLucky) return;
                FakeAd("reel_jackpot", () =>
                {
                    usedLucky = true;
                    canClose = false;
                    closeHint.gameObject.SetActive(false);
                    takeBtn.gameObject.SetActive(false);
                    luckyBtn.gameObject.SetActive(false);
                    foreach (Transform ch in backFxLayer) Destroy(ch.gameObject);
                    foreach (Transform ch in fxLayer) Destroy(ch.gameObject);
                    foreach (Transform ch in cardsLayer) Destroy(ch.gameObject);
                    r = B.SpinReels(true);
                    SpinAnim(icons, peekTops, peekBots, windows, r, showAfterSpin);
                });
            }, 38, "ic_ad");
            luckyBtn.gameObject.SetActive(false);

            Tween.Pop(machine, 0.26f);
            Sfx.Play(Snd.Jackpot, 0.38f);
            // 打开宝箱即自动转动滚轮，利落不拖沓
            Tween.Run(machine, 0.16f, k => { }, () =>
            {
                if (!machine || !_root || B == null) return;
                r = B.SpinReels();
                SpinAnim(icons, peekTops, peekBots, windows, r, showAfterSpin);
            });
        }

        /// <summary>在摇奖机正上方依次弹出横向白底金头奖励卡：左图标 + 右标题与完整词条/能量币说明。</summary>
        void BuildReelRewardCards(RectTransform parent, Reel[] r, bool big)
        {
            var rows = new List<(string icon, float iconSz, string title, string desc)>();
            foreach (var p in B.ReelPerks)
            {
                var hd = Defs.Hero(p.Hero);
                string tag = p.Ult ? "（大招）" : "";
                string cleanDesc = Colorize(p.Desc.Replace("\n", "，"));
                rows.Add((hd.Art, 114f, $"{hd.Name} · {p.Name}{tag}", cleanDesc));
            }
            int silver = B.ReelSilverOf(r);
            if (silver > 0)
            {
                int sCnt = Array.FindAll(r, x => x == Reel.Silver).Length;
                string sTitle = Battle.IsAllSame(r) ? "整箱能量币 · 翻倍大奖" : sCnt >= 3 ? "整箱能量币" : sCnt == 2 ? "大袋能量币" : "钱袋能量币";
                rows.Add(("ic_silver", 92f, sTitle, $"立即获得 <color=#1E9438>+{silver}</color> 枚能量币"));
            }
            if (rows.Count == 0) return;

            const float cw = 868f;
            float ch = rows.Count >= 3 ? 122f : 136f;
            const float gap = 14f;
            // 摇奖机上木梁顶边在 y = +13；触发「超爽!!!」时预留 y = 14..186 共 172px 宽敞净空带，上下各留 30px+ 呼吸间距，绝不贴边互遮！
            float baseBottomY = big ? 188f : 48f;
            for (int i = 0; i < rows.Count; i++)
            {
                var item = rows[rows.Count - 1 - i];
                float cy = baseBottomY + ch * 0.5f + i * (ch + gap);
                var card = Ui.Rect(parent, "rewardCard" + i);
                card.anchoredPosition = new Vector2(0, cy);
                card.sizeDelta = new Vector2(cw, ch);

                Ui.Box(card, new Vector2(cw + 8f, ch + 8f), new Vector2(0, -5f), Pal.Shadow, Art.Rounded);
                Ui.Box(card, new Vector2(cw + 2f, ch + 2f), Vector2.zero, Pal.Hex("DFCFA6"), Art.Rounded);
                var body = Ui.Box(card, new Vector2(cw - 4f, ch - 4f), Vector2.zero, Pal.Hex("FFFDF7"), Art.Rounded, "body");
                body.raycastTarget = false;
                var mask = body.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = true;

                // 左侧暖金图标舱
                const float leftW = 166f;
                var leftWell = Ui.Box(body.transform, new Vector2(leftW, ch + 8f), new Vector2(-cw * 0.5f + leftW * 0.5f, 0), Pal.Hex("F6D672"), Art.White);
                leftWell.raycastTarget = false;
                Ui.Icon(body.transform, item.icon, Mathf.Min(item.iconSz, ch - 16f), new Vector2(-cw * 0.5f + leftW * 0.5f, 0));

                // 右侧标题 + 效果详情
                float textW = cw - leftW - 48f;
                float textX = -cw * 0.5f + leftW + 24f + textW * 0.5f;
                Ui.Label(body.transform, item.title, rows.Count >= 3 ? 29 : 32, Pal.Hex("2B231C"),
                    new Vector2(textX, ch * 0.22f), new Vector2(textW, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
                var desc = Ui.Label(body.transform, item.desc, rows.Count >= 3 ? 23 : 25, Pal.Hex("5A5248"),
                    new Vector2(textX, -ch * 0.19f), new Vector2(textW, 56f), TextAnchor.MiddleLeft, Fonts.Bold);
                MetaUi.Fit(desc, 19);

                card.localScale = Vector3.zero;
                int delayIdx = rows.Count - 1 - i;
                Tween.Run(card, 0.08f * delayIdx + 0.01f, k => { }, () =>
                {
                    if (!card) return;
                    card.localScale = Vector3.one;
                    Tween.Pop(card, 0.24f);
                });
            }
        }

        void SpinAnim(Image[] icons, Image[] peekTops, Image[] peekBots, RectTransform[] windows, Reel[] r, Action done)
        {
            int cnt = r.Length;
            var stopped = new bool[cnt];
            float dur = 0.78f + cnt * 0.24f;
            float tick = 0;
            var owner = icons[0];
            Tween.Run(owner, dur, k =>
            {
                float t = k * dur;
                tick -= Time.unscaledDeltaTime;
                bool doTick = tick <= 0;
                if (doTick) tick = 0.055f;
                for (int i = 0; i < cnt; i++)
                {
                    if (stopped[i] || !icons[i] || !peekTops[i] || !peekBots[i]) continue;
                    float stopAt = 0.68f + i * 0.24f;
                    if (t >= stopAt)
                    {
                        stopped[i] = true;
                        string art = FinalReelArt(r, i);
                        icons[i].sprite = Art.Img(art);
                        float sz = art == "ic_silver" ? 102f : 118f;
                        icons[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                        icons[i].rectTransform.anchoredPosition = Vector2.zero;
                        peekTops[i].sprite = Art.Img(RandomReelArt());
                        peekTops[i].rectTransform.anchoredPosition = new Vector2(0, 140f);
                        peekBots[i].sprite = Art.Img(RandomReelArt());
                        peekBots[i].rectTransform.anchoredPosition = new Vector2(0, -140f);
                        Tween.Punch(windows[i], 0.2f, 0.10f);
                        Sfx.Play(Snd.ReelStop, 0.8f);
                        continue;
                    }
                    if (doTick)
                    {
                        string spinArt = RandomReelArt();
                        icons[i].sprite = Art.Img(spinArt);
                        float sz = spinArt == "ic_silver" ? 100f : 114f;
                        icons[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                        peekTops[i].sprite = Art.Img(RandomReelArt());
                        peekBots[i].sprite = Art.Img(RandomReelArt());
                        if (i == 0) Sfx.Play(Snd.Reel, 0.35f);
                    }
                    float scroll = Mathf.Repeat(t * 1500f, 84f) - 42f;
                    icons[i].rectTransform.anchoredPosition = new Vector2(0, scroll);
                    peekTops[i].rectTransform.anchoredPosition = new Vector2(0, 138f + scroll);
                    peekBots[i].rectTransform.anchoredPosition = new Vector2(0, -138f + scroll);
                }
            }, done);
        }

        void Jackpot(RectTransform backLayer, RectTransform frontLayer)
        {
            Sfx.Play(Snd.Jackpot);
            var rays = Ui.Box(backLayer, new Vector2(880, 620), new Vector2(0, -140), Pal.Gold.A(0.42f), Art.SoftDot);
            rays.transform.SetAsFirstSibling();
            var t = Ui.GradOutlined(frontLayer, "超爽!!!", 84, Pal.Hex("FFF9A6"), Pal.Hex("FFA824"),
                new Vector2(0, 98), new Vector2(720, 118), Pal.Hex("5E1804"), 4.4f);
            t.rectTransform.localRotation = Quaternion.Euler(0, 0, 4);
            Tween.Pop(t.transform, 0.32f);
            Confetti(frontLayer, 36);
        }

        void Confetti(RectTransform parent, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var col = new[] { Pal.Gold, Pal.Red, Pal.Teal, Pal.Blue, Pal.Green, Color.white }[UnityEngine.Random.Range(0, 6)];
                var img = Ui.Box(parent, new Vector2(18, 30), Vector2.zero, col, Art.RoundedSmall, "confetti");
                var rt = img.rectTransform;
                var p0 = new Vector2(UnityEngine.Random.Range(-520f, 520f), UnityEngine.Random.Range(700f, 1100f));
                float spd = UnityEngine.Random.Range(500f, 900f), sway = UnityEngine.Random.Range(30f, 90f), rot = UnityEngine.Random.Range(200f, 700f);
                float delay = UnityEngine.Random.Range(0f, 0.8f);
                Tween.Run(img, 2.6f, k =>
                {
                    float t = k * 2.6f;
                    rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 4f + p0.x) * sway, -spd * t);
                    rt.localRotation = Quaternion.Euler(0, 0, rot * t);
                }, () => { if (img) Destroy(img.gameObject); }, delay);
            }
        }

        // ---------------- 暂停 / 统计 ----------------

        void OpenPause()
        {
            if (Blocking || B.Phase != Phase.Running) return;
            var c = OpenModal("pause");
            var panel = Ui.Panel(c, new Vector2(720, 780), new Vector2(0, 0));
            Ui.Ribbon(c, "暂停", new Vector2(0, 390), 420);
            string wavePause = B.Stage.Mode == StageMode.Endless ? $"无尽第{Mathf.Max(1, B.Wave)}波" : $"第{Mathf.Max(1, B.Wave)}/{B.Stage.Waves}波";
            Ui.Label(panel, $"{B.Stage.Title} · {wavePause}", 34, Pal.SubInk, new Vector2(0, 240), new Vector2(640, 50), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Btn(panel, "继续战斗", new Vector2(460, 112), new Vector2(0, 120), Pal.Green, () => CloseModal(), 46);
            RectTransform snd = null;
            snd = Ui.Btn(panel, Sfx.On ? "音效：开" : "音效：关", new Vector2(460, 112), new Vector2(0, -10), Pal.Blue, () =>
            {
                bool on = !Sfx.On;
                Sfx.On = on;
                Sfx.Music = on;
                if (on)
                {
                    if (Sfx.SfxVolume <= 0.01f) Sfx.SfxVolume = 0.70f;
                    if (Sfx.BgmVolume <= 0.01f) Sfx.BgmVolume = 0.70f;
                }
                if (Profile.S != null)
                {
                    Profile.S.Sound = on ? 1 : 0;
                    Profile.S.Music = on ? 1 : 0;
                    Profile.Save();
                }
                Sfx.SavePrefs();
                bool bossBgm = B != null && B.Stage != null && B.Stage.Mode == StageMode.Main && B.Stage.IsChapterBoss;
                Sfx.PlayMusic(on ? (bossBgm ? Bgm.Boss : Bgm.Battle) : Bgm.None);
                Ui.SetBtnText(snd, on ? "音效：开" : "音效：关");
            }, 42);
            bool refund = Game.I.CanRefundStamina();
            Ui.Btn(panel, "重新开始", new Vector2(460, 112), new Vector2(0, -140), Pal.Orange, () => { CloseModal(); Game.I.Restart(); }, 42);
            Ui.Btn(panel, refund ? "退出（返还体力）" : "返回主页", new Vector2(460, 112), new Vector2(0, -270), refund ? Pal.Teal : Pal.Red,
                () => { CloseModal(); Game.I.QuitFromPause(); }, refund ? 36 : 42);
            Tween.Pop(panel, 0.25f);
        }

        bool _statsOpen;
        RectTransform _stats;
        Image _statHex, _statRing;
        Image[] _statBars;
        Text[] _statName, _statNum;
        Image[] _statIcon;

        void ToggleStats()
        {
            if (B.Phase != Phase.Running || Blocking) return;
            _statsOpen = !_statsOpen;
            PaintStatBtn();
            if (_statsOpen)
            {
                ShowStats();
                _stats.gameObject.SetActive(true);
                RefreshStats();
                Sfx.Play(Snd.Open, 0.55f);
            }
            else if (_stats) _stats.gameObject.SetActive(false);
        }

        void PaintStatBtn()
        {
            if (!_statHex) return;
            _statRing.color = _statsOpen ? Pal.Hex("E8B03A") : Pal.Hex("6D8EAE").A(0.75f);
            _statHex.color = _statsOpen ? Pal.Hex("F6C445") : Pal.Hex("162638").A(0.86f);
            if (_statBars == null) return;
            foreach (var b in _statBars) if (b) b.color = _statsOpen ? Color.white : Pal.Cream;
        }

        /// <summary>点开后常驻，战斗不停，半透明底透出战场。再点统计按钮收起。</summary>
        void ShowStats()
        {
            if (_stats) return;
            var rows = DmgRows();
            const float pw = 440f, rowH = 64f, header = 48f;
            float ph = header + rows.Count * rowH;
            var card = Ui.Rect(_root, "statboard");
            card.sizeDelta = new Vector2(pw, ph);
            card.anchoredPosition = new Vector2(-160f, 790f - ph * 0.5f);
            var dim = card.gameObject.AddComponent<CanvasGroup>();
            dim.blocksRaycasts = false;
            dim.interactable = false;
            Ui.Box(card, new Vector2(pw, ph), Vector2.zero, Pal.Hex("16344F").A(0.58f), Art.Rounded);
            Ui.Box(card, new Vector2(pw - 8, header - 6), new Vector2(0, ph * 0.5f - header * 0.5f), Pal.Hex("2A5278").A(0.72f), Art.RoundedSmall);
            Ui.Label(card, "我方贡献统计", 26, Pal.Hex("F3F8FF"), new Vector2(0, ph * 0.5f - header * 0.5f), new Vector2(pw - 20, header), TextAnchor.MiddleCenter, Fonts.Heavy);
            _statName = new Text[rows.Count];
            _statNum = new Text[rows.Count];
            _statIcon = new Image[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                float y = ph * 0.5f - header - rowH * 0.5f - i * rowH;
                if (i % 2 == 1)
                    Ui.Box(card, new Vector2(pw - 10, rowH - 2), new Vector2(0, y), Pal.Hex("081624").A(0.28f), Art.RoundedSmall);
                float iconX = -pw * 0.5f + 40f;
                Ui.Box(card, new Vector2(48, 48), new Vector2(iconX, y), Pal.Hex("8FB3D6").A(0.55f), Art.RoundedSmall);
                _statIcon[i] = Ui.Icon(card, rows[i].Art, 44, new Vector2(iconX, y + 1));
                _statName[i] = Ui.Label(card, rows[i].Name, 26, Pal.Hex("F4F8FF"), new Vector2(-pw * 0.5f + 156, y), new Vector2(160, 42), TextAnchor.MiddleLeft, Fonts.Heavy);
                _statNum[i] = Ui.Label(card, Ui.Num(rows[i].Dmg), 26, Color.white, new Vector2(pw * 0.5f - 72, y), new Vector2(120, 42), TextAnchor.MiddleRight, Fonts.Heavy);
            }
            _stats = card;
        }

        void RefreshStats()
        {
            if (_statNum == null) return;
            var rows = DmgRows();
            int n = Mathf.Min(rows.Count, _statNum.Length);
            for (int i = 0; i < n; i++)
            {
                _statName[i].text = rows[i].Name;
                _statNum[i].text = Ui.Num(rows[i].Dmg);
                var sp = Art.Img(rows[i].Art);
                if (sp && _statIcon[i].sprite != sp) _statIcon[i].sprite = sp;
            }
        }

        readonly struct DmgRow
        {
            public readonly string Name, Art;
            public readonly float Dmg;
            public readonly Color Col;
            public DmgRow(string name, string art, float dmg, Color col) { Name = name; Art = art; Dmg = dmg; Col = col; }
        }

        /// <summary>四位上阵乡亲加村长村长，按输出从高到低。</summary>
        List<DmgRow> DmgRows()
        {
            var rows = new List<DmgRow>();
            var added = new HashSet<HeroId>();
            foreach (var h in B.Lineup)
            {
                if (added.Add(h)) rows.Add(new DmgRow(Defs.Hero(h).Name, Defs.Hero(h).Art, B.DamageBy[(int)h], RoleColor(h)));
            }
            if (B.Lo.CoopAllyHeroes != null)
            {
                foreach (var h in B.Lo.CoopAllyHeroes)
                    if (added.Add(h)) rows.Add(new DmgRow($"友·{Defs.Hero(h).Name}", Defs.Hero(h).Art, B.DamageBy[(int)h], Pal.Hex("46E288")));
            }
            string lordArt = Meta.LordSkins[Mathf.Clamp(B.Lo.LordSkin, 0, Meta.LordSkinCount - 1)].Portrait;
            rows.Add(new DmgRow("村长", lordArt, B.LordDamage, Pal.Gold));
            rows.Sort((a, b) => b.Dmg.CompareTo(a.Dmg));
            return rows;
        }

        static Color RoleColor(HeroId h) => MetaUi.RoleColor(Defs.Hero(h).Kind);

        // ---------------- 结算 ----------------

        float _resultDelay = -1;

        void OpenResult(bool win)
        {
            if (_resultDelay < 0) { _resultDelay = win ? 1.6f : 1.2f; return; }
            _resultDelay -= Time.unscaledDeltaTime;
            if (_resultDelay > 0) return;
            _resultDelay = -1;
            bool isEndless = B.Stage.Mode == StageMode.Endless;
            bool showWinCard = win || (isEndless && B.EndlessClearedWaves > 0);
            // 先结算再排版：首通奖励经常超过一行，行数决定板子要不要往下加长。
            Rewards settled = showWinCard ? Game.I.Settle(B, win) : null;
            const float rewardWidth = 1000f;
            float rewardSize = 168f;
            int rewardRows = 1;
            if (settled != null)
                MetaUi.PlanItemWrap(settled.Items.Count, 168f, 128f, rewardWidth, true, out rewardSize, out rewardRows);
            int dropShown = showWinCard && settled != null ? Mathf.Min(4, settled.Drops.Count) : 0;
            // 和物资奖励同一行距。装备单独成行，居中排在最后一行物资下面。
            float rewardGapY = rewardSize * 1.50f;
            int dropCols = Mathf.Clamp(dropShown, 1, 4);
            int dropRows = dropShown == 0 ? 0 : Mathf.CeilToInt(dropShown / (float)dropCols);
            float dropExtra = dropRows * rewardGapY;
            bool tallRewards = showWinCard && rewardRows > 1;
            var c = OpenModal(showWinCard ? "victory" : "defeat", 0.6f);
            Sfx.PlayMusic(showWinCard ? Bgm.Victory : Bgm.Defeat);
            var band = Ui.Rect(c, "band");
            band.sizeDelta = new Vector2(1080, 1060);
            band.anchoredPosition = new Vector2(0, -10);
            // 一行奖励维持原板；物资换行或有装备掉落时只把板子往下加长，顶部皇冠和标题不动。
            float panelH = !showWinCard ? 1060f : (tallRewards ? 1090f : 960f) + dropExtra;
            float panelY = !showWinCard ? 0f : (tallRewards ? -15f : 50f) - dropExtra * 0.5f;
            Ui.Box(band, new Vector2(1200, panelH), new Vector2(0, panelY), (showWinCard ? Pal.Hex("182D44") : Pal.Hex("232E3A")).A(0.96f), Art.White);
            float lip = panelH * 0.5f - 4f;
            Ui.Box(band, new Vector2(1200, 8), new Vector2(0, panelY + lip), showWinCard ? Pal.Gold : Pal.Hex("7C8FA4"), Art.White);
            Ui.Box(band, new Vector2(1200, 8), new Vector2(0, panelY - lip), showWinCard ? Pal.Gold : Pal.Hex("7C8FA4"), Art.White);
            if (showWinCard) Ui.Box(c, new Vector2(1000, 700), new Vector2(0, 560), Pal.Gold.A(0.45f), Art.SoftDot).transform.SetSiblingIndex(0);
            var crown = Ui.Icon(c, showWinCard ? "ic_crown" : "ic_wall", 250, new Vector2(0, 660));
            if (!showWinCard) crown.color = Pal.Hex("B0A6A0");
            Tween.Pop(crown.transform, 0.4f, 0.1f);
            string ribTxt = isEndless ? "无尽守卫结算" : win ? "战斗胜利" : "防线失守";
            var rib = Ui.Ribbon(c, ribTxt, new Vector2(0, 520), 560, showWinCard ? Pal.Hex("E0A022") : Pal.Hex("7A6A64"));
            Tween.Pop(rib, 0.35f);
            float hpPct = B.WallMax > 0 ? B.Wall / B.WallMax * 100f : 0;
            Ui.Label(band, B.Stage.Title, 40, Pal.Hex("FFD87A"), new Vector2(0, 390), new Vector2(780, 56), TextAnchor.MiddleCenter, Fonts.Heavy);
            string subLine = isEndless
                ? (B.EndlessClearedWaves > 0
                    ? $"守住 第{B.EndlessClearedWaves}波 · 击退 {B.Kills}（已计入本周无尽榜）"
                    : $"未能守住第 1 波 · 击退 {B.Kills}（调整配装再冲周榜！）")
                : win ? $"剩余血量：{Mathf.RoundToInt(hpPct)}%" : $"坚守到 第{Mathf.Max(1, B.Wave)}/{B.Stage.Waves}波";
            Ui.Label(band, subLine, 34, Pal.Hex("D6E6F6"), new Vector2(0, 336), new Vector2(780, 50));

            SectionTitle(band, "输出统计", 260);
            var rows = DmgRows();
            for (int i = 0; i < rows.Count; i++)
            {
                float x = -330 + (i % 3) * 330;
                float y = 160 - (i / 3) * 135;
                var r = rows[i];
                Ui.Box(band, new Vector2(112, 112), new Vector2(x - 90, y), r.Name == "村长" ? Pal.Gold : Color.white, Art.Rounded);
                Ui.Box(band, new Vector2(100, 100), new Vector2(x - 90, y), Pal.Hex("8FB3D6"), Art.Rounded);
                var statMask = Ui.Rect(band, "statMask" + i);
                statMask.sizeDelta = new Vector2(96, 96);
                statMask.anchoredPosition = new Vector2(x - 90, y);
                statMask.gameObject.AddComponent<RectMask2D>();
                Ui.Icon(statMask, r.Art, 92, new Vector2(0, -1));
                if (i == 0)
                {
                    var mvp = Ui.Outlined(band, "MVP", 30, Pal.Hex("FFD84A"), new Vector2(x - 110, y + 50), new Vector2(110, 44), Pal.Hex("8A3A0A"), 2.5f);
                    mvp.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
                }
                Ui.Label(band, Ui.Num(r.Dmg), 40, Color.white, new Vector2(x + 60, y + 14), new Vector2(170, 56), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(band, r.Name, 28, Pal.Hex("BFD4EA"), new Vector2(x + 60, y - 30), new Vector2(170, 40), TextAnchor.MiddleLeft);
            }

            if (showWinCard)
            {
                var r = settled;
                for (int i = 0; i < 3 && B.Stage.Mode == StageMode.Main; i++)
                {
                    var st = Ui.Icon(band, "ic_star", i == 1 ? 96 : 76, new Vector2((i - 1) * 110, 470 + (i == 1 ? 14 : 0)));
                    if (i >= r.Stars) st.color = new Color(0.43f, 0.34f, 0.27f, 0.9f);
                    Tween.Pop(st.transform, 0.3f, 0.5f + i * 0.15f);
                }
                if (r.First)
                {
                    var tag = Ui.Pill(band, new Vector2(142, 48), new Vector2(300, 390), Ui.PillStyle.Crimson, "firstTag");
                    Ui.Outlined(tag.transform, "首通", 27, Color.white, Vector2.zero, new Vector2(124, 42), Pal.RedDeep, 2f);
                }

                // v1.2.0 Sprint B3：「村口今日功劳簿」趣味水浒战报卡（高定玄墨雕金铭牌 + 1 键病毒分享文案）
                HeroId mvpHero = B.Lineup[0];
                float bestHeroDmg = 0f, totalDmg = Mathf.Max(1f, B.LordDamage);
                for (int hi = 0; hi < B.DamageBy.Length; hi++)
                {
                    totalDmg += B.DamageBy[hi];
                    if (B.DamageBy[hi] > bestHeroDmg) { bestHeroDmg = B.DamageBy[hi]; mvpHero = (HeroId)hi; }
                }
                float mvpShare = bestHeroDmg > 0f ? bestHeroDmg / totalDmg : 0.45f;
                string meritQuote = Meta.BuildMeritQuote(mvpHero, mvpShare, B.Stage, B.Lo.CoopAllyName);
                var meritPill = Ui.Pill(band, new Vector2(972f, 56f), new Vector2(0f, -64f), Ui.PillStyle.Obsidian, "meritScroll");
                var meritTag = Ui.Pill(meritPill.transform, new Vector2(124f, 38f), new Vector2(-404f, 0f), Ui.PillStyle.Gold, "meritTag");
                Ui.Outlined(meritTag.transform, "功劳簿", 21, Pal.Hex("FFFBE0"), Vector2.zero, new Vector2(104f, 32f), Pal.Hex("4A2404"), 1.6f);
                var meritTxt = Ui.Label(meritPill.transform, meritQuote, 23, Pal.Hex("FFF6D8"),
                    new Vector2(64f, 0.5f), new Vector2(784f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
                MetaUi.Fit(meritTxt, 18);

                SectionTitle(band, isEndless ? $"无尽守卫 · 第 {B.EndlessClearedWaves} 波犒赏" : B.Stage.Mode == StageMode.Escort ? $"截获外星补给 {B.PortersKilled} 担" : B.Stage.Mode == StageMode.Coop ? "邻村驰援奖励" : "通关奖励", -118);
                float itemTopY = -162f - rewardSize * 0.5f;
                MetaUi.ItemWrap(band, r.Items, new Vector2(0, itemTopY), rewardSize, rewardWidth);
                if (dropShown > 0)
                {
                    float gapX = rewardSize * 1.30f;
                    float row0 = itemTopY - rewardRows * rewardGapY;
                    for (int di = 0; di < dropShown; di++)
                    {
                        var eq = r.Drops[di];
                        int row = di / dropCols;
                        int col = di % dropCols;
                        int inRow = Mathf.Min(dropCols, dropShown - row * dropCols);
                        var cur = Meta.GetEquipped(Profile.S, eq.Slot);
                        bool better = cur == null || Meta.EquipItemScore(eq) > Meta.EquipItemScore(cur) + 0.01f;
                        var pos = new Vector2((col - (inRow - 1) * 0.5f) * gapX, row0 - row * rewardGapY);
                        MetaUi.EquipTile(band, eq, pos, rewardSize, false, better, null);
                        Ui.Outlined(band, Meta.Equips[eq.Slot].Name, Mathf.Max(20, Mathf.RoundToInt(rewardSize * 0.165f)), Color.white,
                            pos + new Vector2(0f, -rewardSize * 0.65f), new Vector2(rewardSize * 1.45f, rewardSize * 0.25f), Pal.Ink, 1.5f);
                    }
                }
                Confetti(c, 60);
                Sfx.Play(Snd.Jackpot, 0.6f);
                bool doubled = false;
                RectTransform dbl = null;
                float btnY = (tallRewards ? -628f : -540f) - dropExtra;
                bool guideWinLoop = B.Stage.Mode == StageMode.Main && B.Stage.No == 1 && Profile.S.GuideStage < Meta.GuideLoopDone;
                dbl = Ui.Btn(c, r.First ? "双倍军饷" : "双倍领取",
                    new Vector2(guideWinLoop ? 340 : 326, 124),
                    new Vector2(guideWinLoop ? -190 : -332, btnY), Pal.Teal, () =>
                {
                    if (doubled) return;
                    FakeAd("double", () =>
                    {
                        doubled = true;
                        Game.I.GiveAgain(r);
                        Ui.SetBtnText(dbl, "已双倍");
                        Ui.Toast(r.First ? "金币合金钢碎片已双倍入库" : "奖励已翻倍", 200);
                        Sfx.Play(Snd.Jackpot, 0.6f);
                    });
                }, guideWinLoop ? 40 : 36, "ic_ad");

                if (!guideWinLoop)
                {
                    bool canBragReward = Meta.CanClaimShareBragReward(Profile.S, Profile.Today);
                    RectTransform shareBtn = null;
                    Image bragPill = null;
                    shareBtn = Ui.Btn(c, "晒功劳簿", new Vector2(296, 124), new Vector2(0, btnY), Pal.Gold, () =>
                    {
                        string title = meritQuote;
                        WxProfile.SharePromo("stage_brag", title, Meta.ShareBragCreativeId, false, ok =>
                        {
                            if (!ok) { Ui.Toast("分享功劳簿给好友即可领每日好礼", 200); return; }
                            var srw = Meta.ClaimShareBragReward(Profile.S, Profile.Today);
                            if (srw != null)
                            {
                                Profile.Save();
                                Sfx.Play(Snd.Jackpot, 0.6f);
                                if (bragPill) bragPill.gameObject.SetActive(false);
                                Ui.SetBtnText(shareBtn, "已分享");
                                Ui.Toast($"功劳簿已分享，获赠 {Meta.ShareBragIngots} 星钻！", 210);
                            }
                            else
                            {
                                Ui.Toast("功劳簿已分享给好友！", 200);
                            }
                        });
                    }, 38, null, Pal.Hex("542F06"));
                    if (canBragReward)
                    {
                        bragPill = Ui.Pill(shareBtn, new Vector2(162, 38), new Vector2(82, 58), Ui.PillStyle.Crimson, "winSharePill");
                        bragPill.raycastTarget = false;
                        Ui.Outlined(bragPill.transform, $"+{Meta.ShareBragIngots}星钻", 19, Color.white, Vector2.zero, new Vector2(140, 32), Pal.RedDeep, 1.5f).raycastTarget = false;
                    }
                }

                var backBtn = Ui.Btn(c, guideWinLoop ? "回村委变强" : "返回",
                    new Vector2(guideWinLoop ? 340 : 280, 124),
                    new Vector2(guideWinLoop ? 190 : 326, btnY),
                    guideWinLoop ? Pal.Gold : Pal.Slate, () =>
                {
                    if (guideWinLoop && Profile.S.GuideStage < Meta.GuideBattleDone)
                    {
                        Profile.S.GuideStage = Meta.GuideBattleDone;
                        Profile.S.TutorialDone = 1;
                        Profile.Save();
                    }
                    CloseModal();
                    Game.I.ShowHome();
                    if (!doubled && !guideWinLoop) Ads.TryInterstitial("win_return");
                }, guideWinLoop ? 42 : 44, null, guideWinLoop ? Pal.Hex("542F06") : (Color?)null);
                if (guideWinLoop && _v.Auto == null)
                {
                    Tween.Run(c, 0.62f, _ => { }, () =>
                    {
                        if (c && _modal == c && backBtn) ShowVictoryReturnGuide(c, backBtn);
                    });
                }
                if (_v.Auto != null) Tween.Run(c, 3f, k => { }, () => Game.I.OnAutoDone(true));
            }
            else
            {
                SectionTitle(band, "立即变强推荐", -110);
                var pre = Game.I.Preview(B, false);
                void Leave(int tab)
                {
                    Game.I.Settle(B, false);
                    CloseModal();
                    Game.I.ShowHome(tab);
                    Ads.TryInterstitial("lose_return");
                }
                void LeaveToHint(UpgradeHint hint)
                {
                    Game.I.Settle(B, false);
                    CloseModal();
                    Game.I.ShowHome(hint.Tab);
                    var home = Game.I.Home;
                    if (home != null)
                    {
                        if (hint.Tab == HomeScreen.TabForge && hint.SubTab >= 0) home.SetForgeSubTab(hint.SubTab);
                        else if (hint.Tab == HomeScreen.TabShop && hint.SubTab >= 0) home.SetShopSubTab(hint.SubTab);
                        if (hint.Hero.HasValue) MetaUi.HeroDetail(home.Layer, hint.Hero.Value);
                    }
                    GuideCtrl.RequestPulse(hint.Hero.HasValue ? "hero_levelup" : hint.Anchor, hint.Title, 4.2f);
                    Analytics.GuideStep("defeat_hint_" + hint.Id, Profile.S.GuideStage);
                }

                // 战败智能变强诊断卡片（最多 3 张横向对称排列，实时精准指出当前最高收益变强入口）
                var hints = Meta.DiagnoseUpgrades(Profile.S, 3);
                if (hints.Count > 0)
                {
                    float cardW = hints.Count == 1 ? 560f : hints.Count == 2 ? 430f : 296f;
                    float cardH = 196f;
                    float gap = hints.Count == 3 ? 18f : 26f;
                    float rowY = -256f;
                    for (int hi = 0; hi < hints.Count; hi++)
                    {
                        var hItem = hints[hi];
                        float hx = (hi - (hints.Count - 1) * 0.5f) * (cardW + gap);
                        var hc = Ui.Rect(band, "hint_" + hi);
                        hc.sizeDelta = new Vector2(cardW, cardH);
                        hc.anchoredPosition = new Vector2(hx, rowY);
                        Color accent = Pal.Hex(hItem.AccentHex);

                        Ui.Box(hc, new Vector2(cardW + 6f, cardH + 6f), new Vector2(0f, -4f), new Color(0f, 0f, 0f, 0.36f), Art.RoundedSmall).raycastTarget = false;
                        var hFace = Ui.Box(hc, new Vector2(cardW, cardH), Vector2.zero, accent.Mul(0.85f), Art.RoundedSmall);
                        Ui.Box(hc, new Vector2(cardW - 6f, cardH - 6f), Vector2.zero, Pal.Hex("1B2F44"), Art.RoundedSmall).raycastTarget = false;
                        Ui.Box(hc, new Vector2(cardW - 14f, 44f), new Vector2(0f, cardH * 0.5f - 26f), accent.A(0.28f), Art.RoundedSmall).raycastTarget = false;

                        Ui.Box(hc, Vector2.one * 74f, new Vector2(0f, 36f), accent.A(0.24f), Art.Circle).raycastTarget = false;
                        Ui.Icon(hc, hItem.Icon, 62f, new Vector2(0f, 36f)).raycastTarget = false;
                        Ui.Outlined(hc, hItem.Title, hints.Count == 3 ? 25 : 28, Pal.Hex("FFF6D8"),
                            new Vector2(0f, -18f), new Vector2(cardW - 18f, 36f), Pal.Ink, 1.8f).raycastTarget = false;
                        var subLbl = Ui.Label(hc, hItem.Sub, hints.Count == 3 ? 19 : 22, Pal.Hex("A8E8B8"),
                            new Vector2(0f, -48f), new Vector2(cardW - 18f, 32f), TextAnchor.MiddleCenter, Fonts.Heavy);
                        subLbl.resizeTextForBestFit = true;
                        subLbl.resizeTextMinSize = 16;
                        subLbl.resizeTextMaxSize = hints.Count == 3 ? 19 : 22;
                        subLbl.raycastTarget = false;

                        var goPill = Ui.Pill(hc, new Vector2(128f, 34f), new Vector2(0f, -cardH * 0.5f + 22f), Ui.PillStyle.Jade, "goPill");
                        goPill.raycastTarget = false;
                        Ui.Outlined(goPill.transform, "前往 →", 19, Color.white, new Vector2(0f, 1f), new Vector2(106f, 28f), Pal.GreenDeep, 1.4f).raycastTarget = false;

                        var captured = hItem;
                        Ui.Tap(hFace, () => LeaveToHint(captured), hc);
                        Tween.Pop(hc, 0.28f, 0.08f + hi * 0.06f);
                    }
                }
                else
                {
                    Ui.Label(band, Tip(), 34, Pal.Cream, new Vector2(0, -210), new Vector2(880, 120));
                }

                // 局内战术轻提示 + 战败可得军饷紧贴底部
                Ui.Label(band, Tip().Replace("\n", " · "), 23, Pal.Hex("A8C2DC"), new Vector2(0, -384), new Vector2(920, 38), TextAnchor.MiddleCenter, Fonts.Bold);
                if (pre.Items.Count > 0)
                {
                    Ui.Label(band, "离开可得", 26, Pal.Hex("A8BDD2"), new Vector2(-340, -448), new Vector2(200, 38));
                    MetaUi.ItemRow(band, pre.Items, new Vector2(60, -448), 94);
                }
                bool canGearTrial = B.Stage.Mode == StageMode.Main && B.RevivedOnce && Profile.S.AdGearTrial < Meta.AdGearTrialMax;
                bool canLoseDouble = B.RevivedOnce && !canGearTrial && pre.Items.Count > 0;
                bool canAdRevive = !B.RevivedOnce && !isEndless;
                if (canAdRevive)
                {
                    Ui.Btn(c, "复活再战", new Vector2(340, 124), new Vector2(-340, -640), Pal.Teal, () =>
                    {
                        FakeAd("revive", () =>
                        {
                            CloseModal();
                            B.Revive();
                            Sfx.PlayMusic(Bgm.Battle);
                        });
                    }, 44, "ic_ad");
                }
                else if (canGearTrial)
                {
                    Ui.Btn(c, "装备试穿", new Vector2(340, 124), new Vector2(-340, -640), Pal.Orange, () =>
                    {
                        FakeAd("gear_trial", () =>
                        {
                            Game.I.Settle(B, false);
                            CloseModal();
                            Game.I.StartLevel(B.Stage.No, false, true);
                        });
                    }, 40, "ic_ad");
                }
                else if (canLoseDouble)
                {
                    Ui.Btn(c, "双倍抚恤", new Vector2(340, 124), new Vector2(-340, -640), Pal.Teal, () =>
                    {
                        FakeAd("lose_double", () =>
                        {
                            var settled = Game.I.Settle(B, false);
                            Game.I.GiveAgain(settled);
                            CloseModal();
                            Game.I.ShowHome(2);
                            Ui.Toast("战败抚恤已翻倍领取", 200);
                        });
                    }, 40, "ic_ad");
                }
                bool threeBtns = canAdRevive || canGearTrial || canLoseDouble;
                Ui.Btn(c, "去养成", new Vector2(280, 124), new Vector2(threeBtns ? 0 : -170, -640), Pal.Hex("F2B632"), () => Leave(1), 44);
                Ui.Btn(c, "返回", new Vector2(260, 124), new Vector2(threeBtns ? 330 : 170, -640), Pal.Slate, () => Leave(2), 44);

                // 战败情绪高峰主动社交裂变入口：喊兄弟来救村长（每日首次送 10 体力，零强制、绝不挤压主按钮）
                bool canAssistReward = Meta.CanClaimShareReviveReward(Profile.S, Profile.Today);
                RectTransform assistBtn = null;
                Image assistPill = null;
                string assistLabel = canAssistReward
                    ? $"喊兄弟救村长 · 分享领 {Meta.ShareReviveStamina} 体力"
                    : "喊兄弟来助阵 · 邀好友一起破阵";
                assistBtn = Ui.Btn(c, assistLabel, new Vector2(760, 86), new Vector2(0, -772), Pal.Orange, () =>
                {
                    string shareTitle = isEndless
                        ? $"我在《村口大战外星人》无尽守卫迎战全服周榜！快来帮村里借一波援军！"
                        : $"村长在第{B.Stage.No}关被波波大帝堵在幸福村了！快来帮兄弟借一波援军！";
                    WxProfile.SharePromo("revive_help", shareTitle, Meta.ShareReviveCreativeId, true, ok =>
                    {
                        if (!ok) { Ui.Toast(DouyinBridge.IsDouyin ? "发给好友即可领取援军体力" : "发给微信好友即可领取援军体力", 210); return; }
                        var arw = Meta.ClaimShareReviveReward(Profile.S, Profile.Today);
                        if (arw != null)
                        {
                            Profile.Save();
                            Sfx.Play(Snd.Jackpot, 0.6f);
                            if (assistPill) assistPill.gameObject.SetActive(false);
                            Ui.SetBtnText(assistBtn, "援军已集结 · 体力已入库");
                            Ui.Toast($"好友援军已召唤，获赠 {Meta.ShareReviveStamina} 点体力！", 220);
                        }
                        else
                        {
                            Ui.Toast("求助帖已发出，邀好友一起来破阵！", 200);
                        }
                    });
                }, 31);
                if (canAssistReward)
                {
                    assistPill = Ui.Pill(assistBtn, new Vector2(138, 36), new Vector2(310, 42), Ui.PillStyle.Crimson, "defeatSharePill");
                    assistPill.raycastTarget = false;
                    Ui.Outlined(assistPill.transform, "每日1次", 19, Color.white, Vector2.zero, new Vector2(118, 30), Pal.RedDeep, 1.4f).raycastTarget = false;
                }
                if (_v.Auto != null) Tween.Run(c, 3f, k => { }, () => { Game.I.Settle(B, false); Game.I.OnAutoDone(false); });
            }
            Tween.Pop(band, 0.3f);
        }

        void SectionTitle(RectTransform parent, string s, float y)
        {
            var d = Ui.Box(parent, new Vector2(20, 20), new Vector2(-440, y), Pal.Hex("C8A870"), Art.RoundedSmall);
            d.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Label(parent, s, 36, Pal.Hex("EAF3FC"), new Vector2(-260, y), new Vector2(320, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Box(parent, new Vector2(900, 3), new Vector2(0, y - 36), Pal.Hex("7FA6CC").A(0.6f), Art.White);
        }

        string Tip()
        {
            int best = 0;
            foreach (var s in B.Slots) if (s.Unit != null) best = Mathf.Max(best, s.Unit.Star);
            if (best < 3) return "多把相同乡亲拖到一起合成\n三星、满星乡亲伤害成倍增长";
            int ults = 0;
            foreach (var h in B.Lineup) if (B.HasUlt(h)) ults++;
            if (ults < 2) return "点书案「强化」解锁乡亲大招\n大招清群、打首领最有效";
            return "首领来之前多攒合成\n狂暴波前记得加固防线";
        }

        // ---------------- 激励视频统一防呆入口 ----------------

        void FakeAd(string scene, Action done)
        {
            var host = _root;
            Ads.Show(scene, () =>
            {
                if (!host || _v == null || B == null) return;
                done?.Invoke();
            });
        }

        // ---------------- 导演级局内新手引导（6 步心流 + 慢动作保护 + 双格发光箭轨） ----------------

        bool _tutLordNoticed, _tutStar3Noticed;
        RectTransform _mergeRingA, _mergeRingB, _mergeTrack, _mergeBadgeB;
        Image _mergeBurstA, _mergeBurstB, _dragGlow;
        readonly List<Image> _trackDots = new List<Image>();
        RectTransform _guideWait;
        Text _guideWaitBadge, _guideWaitTxt;
        RectTransform _guideWaitFill;

        /// <summary>引导期间自动放慢外星军速度（G1 首次召唤 0.35x，G3 拖拽合成 0.16x 防漏怪），不卡顿不误伤。</summary>
        public float GuideSlowMo
        {
            get
            {
                if (!_v.Tutorial || _v.Auto != null || Blocking || _guide == null) return 1f;
                if (_guideStep == 0) return 0.35f;
                if (_guideStep == 2) return _v.Dragging ? 0.25f : 0.16f;
                return 1f;
            }
        }

        public void OnTutorialLordSkill()
        {
            if (_tutLordNoticed || _v.Auto != null) return;
            if (B.Stage.Mode != StageMode.Main || B.Stage.No > 2 || Profile.S.GuideStage >= Meta.GuideLoopDone) return;
            _tutLordNoticed = true;
            Banner("村长村长 · 全村集合！", "全屏扩音声波斩杀外星军 · 局外可强化装备提升剑威", Pal.Hex("D68C1E"), "eq_weapon", true);
        }

        public void OnTutorialMerge(int star)
        {
            if (_v.Auto != null) return;
            if (_v.Tutorial && star == 2 && _v.MergesDone == 1)
            {
                Banner("★2 合成升星成功！", "伤害整整翻倍 · 还腾出 1 个防线空位！", Pal.Green, "ic_star", true);
            }
            else if (!_tutStar3Noticed && star >= 3 && B.Stage.No <= 2 && Profile.S.GuideStage < Meta.GuideLoopDone)
            {
                _tutStar3Noticed = true;
                Banner("★3 战力质变觉醒！", "高星乡亲形态进化，搭配书案词条威力翻倍", Pal.Purple, "ic_star", true);
            }
        }

        void ClearBattleGuide()
        {
            _guideSpotRig?.Dispose();
            _guideSpotRig = null;
            if (_guide) Destroy(_guide.gameObject);
            _guide = null;
            _hand = null;
            _handRipple = null;
            _mergeRingA = _mergeRingB = _mergeTrack = _mergeBadgeB = null;
            _mergeBurstA = _mergeBurstB = _dragGlow = null;
            _trackDots.Clear();
            _guideRecShown = -1;
        }

        void UpdateGuide()
        {
            if (!_v.Tutorial || _v.Auto != null) return;
            if (_guideStep < 0)
            {
                _guideStep = 0;
                if (B.SpendableCoins >= B.SummonCost && B.HasEmptySlot()) ShowGuide();
                Analytics.GuideStep("battle_g1_summon1", Profile.S.GuideStage);
                return;
            }
            if (Blocking)
            {
                if (_guide) _guide.gameObject.SetActive(false);
                if (_guideWait) _guideWait.gameObject.SetActive(false);
                return;
            }
            if (_guide) _guide.gameObject.SetActive(true);
            switch (_guideStep)
            {
                case 0:
                    if (B.Recruited >= 1) NextGuide();
                    else if (_guide == null && B.SpendableCoins >= B.SummonCost && B.HasEmptySlot()) ShowGuide();
                    else if (_guide != null && (B.SpendableCoins < B.SummonCost || !B.HasEmptySlot())) ClearBattleGuide();
                    break;
                case 1:
                    // G2：击杀赚够第 2 次召唤能量币后立刻引导再点战鼓（保底出同名射手）
                    if (B.Recruited >= 2) NextGuide();
                    else if (_guide == null && B.SpendableCoins >= B.SummonCost && B.HasEmptySlot())
                    {
                        ShowGuide();
                        if (!_guideStep1Logged)
                        {
                            _guideStep1Logged = true;
                            Analytics.GuideStep("battle_g2_summon2", Profile.S.GuideStage);
                        }
                    }
                    else if (_guide != null && (B.SpendableCoins < B.SummonCost || !B.HasEmptySlot())) ClearBattleGuide();
                    break;
                case 2:
                    // G3：场上有一对相同 1 星乡亲时，双格发光箭轨引导拖拽合成（停留 ≥4s 补充「依次点击两位同名乡亲」无障碍提示）
                    if (_v.MergesDone > 0) NextGuide();
                    else if (_v.FindMergePair(out _, out _))
                    {
                        if (_guide == null)
                        {
                            _g3WaitSec = 0f;
                            _g3HintUpgraded = false;
                            ShowGuide();
                            if (!_guideStep2Logged)
                            {
                                _guideStep2Logged = true;
                                Analytics.GuideStep("battle_g3_merge", Profile.S.GuideStage);
                            }
                        }
                        else
                        {
                            MoveMergeGhost();
                            _g3WaitSec += Time.unscaledDeltaTime;
                            if (!_g3HintUpgraded && _g3WaitSec >= 4.0f)
                            {
                                _g3HintUpgraded = true;
                                var msgT = _guide.Find("guideCard/msg")?.GetComponent<Text>();
                                if (msgT) msgT.text = "拖到同名乡亲上，或<color=#C94028>依次点击两位相同乡亲</color>即可升星！";
                            }
                        }
                    }
                    else
                    {
                        if (_guide != null) ClearBattleGuide();
                        if (SummonedEnough()) NextGuide();
                    }
                    break;
                case 3:
                    // G4：持续指引点满召唤至 5/5 解锁书案强化，实时显示剩余次数，彻底杜绝不点满召唤卡住强化引导
                    if (SummonedEnough() || B.Enhances > 0) NextGuide();
                    else if (B.SpendableCoins >= B.SummonCost && B.HasEmptySlot())
                    {
                        if (_guide == null || _guideRecShown != B.Recruited)
                        {
                            bool firstShow = _guide == null;
                            ShowGuide(firstShow);
                            _guideRecShown = B.Recruited;
                            if (!_guideStep3Logged)
                            {
                                _guideStep3Logged = true;
                                Analytics.GuideStep("battle_g4_unlock_enhance", Profile.S.GuideStage);
                            }
                        }
                    }
                    else if (_guide != null) ClearBattleGuide();
                    break;
                case 4:
                    // G5：满 5 次召唤解锁书案且能量币够强化时引导点书案选兵法（选完卡再收尾，保留首张兵法「推荐」金框）
                    if (B.Enhances > 0 && B.Choices == null) NextGuide();
                    else if (B.Enhances == 0 && SummonedEnough() && B.SpendableCoins >= B.EnhanceCost)
                    {
                        if (_guide == null)
                        {
                            ShowGuide();
                            Analytics.GuideStep("battle_g5_enhance", Profile.S.GuideStage);
                        }
                    }
                    else if (_guide != null) ClearBattleGuide();
                    break;
            }
            TickHand();
            if (_guideSpotRig != null && _guide != null && _guide.gameObject.activeSelf)
            {
                _guideAnimT += Time.unscaledDeltaTime;
                GuideVisuals.TickRig(_guideSpotRig, _guideAnimT, _guideSpotCenter);
            }
            UpdateGuideWait();
        }

        /// <summary>
        /// 局内攒能量币过渡期的轻量化非阻挡进度胶囊：
        /// 杜绝等待能量币的 3~6 秒里指引凭空消失造成「中断/坏了」错觉，同时零遮挡不拦操作。
        /// </summary>
        void UpdateGuideWait()
        {
            bool want = _v.Tutorial && _v.Auto == null && !Blocking && _guide == null
                && (_guideStep == 0 || _guideStep == 1 || _guideStep == 3 || (_guideStep == 4 && B.Enhances == 0));
            if (!want)
            {
                if (_guideWait) _guideWait.gameObject.SetActive(false);
                return;
            }
            if (_guideWait == null)
            {
                const float w = 736f, h = 62f;
                _guideWait = TopRt(0, 198, new Vector2(w, h), "guideWait");
                var rim = Ui.Box(_guideWait, new Vector2(w, h), Vector2.zero, Pal.Hex("DFB04A").A(0.82f), Art.Pill, "rim");
                rim.raycastTarget = false;
                var bg = Ui.Box(_guideWait, new Vector2(w - 4f, h - 4f), Vector2.zero, Pal.Hex("132436").A(0.90f), Art.Pill, "bg");
                bg.raycastTarget = false;

                var bp = Ui.Box(_guideWait, new Vector2(154f, 36f), new Vector2(-w * 0.5f + 96f, 3f), Pal.Hex("D68C1E"), Art.Pill, "badge");
                bp.raycastTarget = false;
                _guideWaitBadge = Ui.Outlined(bp.transform, "指引 2/5", 20, Color.white, new Vector2(0f, 1f), new Vector2(148f, 34f), Pal.Hex("1B2838"), 1.5f);
                _guideWaitBadge.raycastTarget = false;

                _guideWaitTxt = Ui.Label(_guideWait, "", 25, Pal.Cream, new Vector2(82f, 3f), new Vector2(536f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy);
                _guideWaitTxt.supportRichText = true;
                _guideWaitTxt.raycastTarget = false;

                // 底部纤细能量币进度条
                var barBg = Ui.Box(_guideWait, new Vector2(w - 64f, 6f), new Vector2(0f, -21f), new Color(1f, 1f, 1f, 0.14f), Art.Pill, "barBg");
                barBg.raycastTarget = false;
                var fillRt = Ui.Rect(barBg.transform, "fill");
                fillRt.anchorMin = new Vector2(0f, 0f);
                fillRt.anchorMax = new Vector2(0f, 1f);
                fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
                var fillImg = fillRt.gameObject.AddComponent<Image>();
                fillImg.sprite = Art.HpBarRect;
                fillImg.color = Pal.Hex("FFD85A");
                fillImg.raycastTarget = false;
                _guideWaitFill = fillRt;
            }
            _guideWait.gameObject.SetActive(true);
            int coins = B.SpendableCoins;
            string badge, msg;
            float ratio;
            if (_guideStep == 0)
            {
                int need = Mathf.Max(1, B.SummonCost);
                badge = "指引 1/5";
                msg = $"攒能量币 <color=#FFE47A>{coins}/{need}</color>，准备擂鼓召唤乡亲";
                ratio = Mathf.Clamp01((float)coins / need);
            }
            else if (_guideStep == 1)
            {
                int need = Mathf.Max(1, B.SummonCost);
                badge = "指引 2/5";
                msg = $"击退外星军攒能量币 <color=#FFE47A>{coins}/{need}</color>，准备召唤增援";
                ratio = Mathf.Clamp01((float)coins / need);
            }
            else if (_guideStep == 3)
            {
                int need = Mathf.Max(1, B.SummonCost);
                int left = Mathf.Max(1, EnhanceUnlockNeed - B.Recruited);
                badge = "指引 4/5";
                msg = $"攒能量币 <color=#FFE47A>{coins}/{need}</color> · 再召 <color=#FFE47A>{left}</color> 次解锁书案强化";
                ratio = Mathf.Clamp01((float)coins / need);
            }
            else
            {
                int need = Mathf.Max(1, B.EnhanceCost);
                badge = "指引 5/5";
                msg = $"书案已解锁！攒能量币 <color=#FFE47A>{coins}/{need}</color> 选强力兵法";
                ratio = Mathf.Clamp01((float)coins / need);
            }
            _guideWaitBadge.text = badge;
            _guideWaitTxt.text = msg;
            if (_guideWaitFill != null) _guideWaitFill.anchorMax = new Vector2(ratio, 1f);
        }

        void NextGuide()
        {
            ClearBattleGuide();
            _guideStep++;
            if (_guideStep > 4)
            {
                _v.Tutorial = false;
                if (_guideWait) _guideWait.gameObject.SetActive(false);
                if (_speedRoot)
                {
                    _speedRoot.gameObject.SetActive(true);
                    Tween.Pop(_speedRoot, 0.25f);
                }
                Profile.S.TutorialDone = 1;
                if (Profile.S.GuideStage < Meta.GuideBattleDone) Profile.S.GuideStage = Meta.GuideBattleDone;
                Profile.Save();
                Analytics.GuideStep("battle_guide_done", Profile.S.GuideStage);
                // v1.0.12 P0-1/P0-2：教学结束自动开启永久免费 1.5× 倍速，丝滑衔接爽快割草，零打断零降速！
                _coachCd = 5.5f;
                _coachIdleT = 0f;
                if (_v.Auto == null && _v.Speed < 1.2f)
                {
                    _v.Speed = 1.5f;
                    PlayerPrefs.SetInt("battle_spd_free", 1);
                    Analytics.GuideStep("battle_g6_speed15_toggled", Profile.S.GuideStage);
                    Ui.Toast("教学完成！已自动开启免费 1.5 倍速，畅快清场！", 230);
                }
                else
                    Ui.Toast("引导完成！左侧按钮可随时切换倍速", 220);
                return;
            }
            if (_guideStep == 1 && B.SpendableCoins >= B.SummonCost && B.HasEmptySlot())
            {
                ShowGuide();
                if (!_guideStep1Logged)
                {
                    _guideStep1Logged = true;
                    Analytics.GuideStep("battle_g2_summon2", Profile.S.GuideStage);
                }
            }
            else if (_guideStep == 2 && _v.FindMergePair(out _, out _))
            {
                _g3WaitSec = 0f;
                _g3HintUpgraded = false;
                ShowGuide();
                if (!_guideStep2Logged)
                {
                    _guideStep2Logged = true;
                    Analytics.GuideStep("battle_g3_merge", Profile.S.GuideStage);
                }
            }
            else if (_guideStep == 3 && !SummonedEnough() && B.SpendableCoins >= B.SummonCost && B.HasEmptySlot())
            {
                ShowGuide();
                _guideRecShown = B.Recruited;
                if (!_guideStep3Logged)
                {
                    _guideStep3Logged = true;
                    Analytics.GuideStep("battle_g4_unlock_enhance", Profile.S.GuideStage);
                }
            }
            else if (_guideStep == 4 && B.Enhances == 0 && SummonedEnough() && B.SpendableCoins >= B.EnhanceCost)
            {
                ShowGuide();
                Analytics.GuideStep("battle_g5_enhance", Profile.S.GuideStage);
            }
        }

        float _ghostT;
        RectTransform _hand;
        Image _handRipple;
        Vector2 _handAt;
        float _handT;
        bool _handDrag;

        static RectTransform BottomRect(Transform parent, Vector2 pos, Vector2 size, string name)
        {
            var rt = Ui.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        static Vector2 WorldToBottomUi(Vector3 w) => new Vector2(w.x * 100f, Ui.FromBottom(w.y));

        static Vector2 BottomToCenter(Vector2 bottomPos) => new Vector2(bottomPos.x, bottomPos.y - Ui.Height * 0.5f);

        void ShowGuide(bool fadeIn = true)
        {
            ClearBattleGuide();
            _guide = Ui.Rect(_root, "guide");
            _guide.anchorMin = Vector2.zero;
            _guide.anchorMax = Vector2.one;
            _guide.offsetMin = _guide.offsetMax = Vector2.zero;
            var cg = _guide.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            if (fadeIn)
            {
                cg.alpha = 0;
                Tween.Run(_guide, 0.28f, k => cg.alpha = k);
            }
            else cg.alpha = 1f;

            if (_guideStep == 0 || _guideStep == 1 || _guideStep == 3 || _guideStep == 4)
            {
                bool sum = _guideStep != 4;
                var prop = WorldToBottomUi((sum ? _v.Drum : _v.Book).position);
                var center = BottomToCenter(new Vector2(prop.x, prop.y - 16f));
                _guideSpotCenter = center;
                _guideAnimT = 0f;
                var holeRect = new Rect(center.x - 122f, center.y - 122f, 244f, 244f);
                _guideSpotRig = GuideVisuals.CreateSpotlight(
                    _guide, holeRect, 122f, _guideStep == 3 ? 0.24f : 0.30f, false, true);
                Hand(prop + new Vector2(8, -6), false);
                string badge = _guideStep == 0 ? "战场指引 · 1/5"
                    : _guideStep == 1 ? "战场指引 · 2/5"
                    : _guideStep == 3 ? "战场指引 · 4/5"
                    : "战场指引 · 5/5";
                int need = Mathf.Max(1, EnhanceUnlockNeed - B.Recruited);
                string text = _guideStep == 0
                    ? "先擂<color=#C94028>战鼓</color>，召唤乡亲登墙迎敌！"
                    : _guideStep == 1
                        ? "能量币够了！再点<color=#C94028>战鼓</color>召唤增援！"
                        : _guideStep == 3
                            ? $"再点<color=#C94028>战鼓</color>召唤 <color=#C94028>{need} 次</color>（{B.Recruited}/{EnhanceUnlockNeed}），解锁左侧书案强化！"
                            : "书案已解锁！点<color=#C94028>书案</color>选强力兵法，让乡亲火力暴涨！";
                GuideText(badge, text, new Vector2(sum ? 30 : -30, prop.y + 340), !sum, fadeIn);
            }
            else
            {
                BuildMergeGhostRig(_guide);
                Hand(Vector2.zero, true);
                _ghostT = 0;
                GuideText("战场指引 · 3/5", "按住乡亲拖到相同乡亲上，<color=#C94028>升星伤害翻倍</color>！", new Vector2(0, Ui.FromBottom(-1.2f)), false);
            }
        }

        /// <summary>搭建双石台鎏金描边括弧框 + 抛物线流光箭轨 + ★2 预览徽标（教学 G3 与后台护航共用）。</summary>
        void BuildMergeGhostRig(RectTransform parent)
        {
            _mergeRingA = BottomRect(parent, Vector2.zero, new Vector2(142f, 128f), "tileFrameA");
            var glowA = Ui.Box(_mergeRingA, new Vector2(110f, 94f), Vector2.zero, Pal.Hex("FFE270").A(0.20f), Art.SoftDot, "glowA");
            glowA.raycastTarget = false;
            var fa = _mergeRingA.gameObject.AddComponent<Image>();
            fa.sprite = Art.GuideCornerFrame;
            fa.type = Image.Type.Sliced;
            fa.color = Color.white;
            fa.raycastTarget = false;

            _mergeRingB = BottomRect(parent, Vector2.zero, new Vector2(142f, 128f), "tileFrameB");
            var glowB = Ui.Box(_mergeRingB, new Vector2(110f, 94f), Vector2.zero, Pal.Hex("68FFA8").A(0.24f), Art.SoftDot, "glowB");
            glowB.raycastTarget = false;
            var fb = _mergeRingB.gameObject.AddComponent<Image>();
            fb.sprite = Art.GuideCornerFrame;
            fb.type = Image.Type.Sliced;
            fb.color = Pal.Hex("B8FFD8");
            fb.raycastTarget = false;

            _mergeBurstA = BottomRect(parent, Vector2.zero, Vector2.one * 124f, "burstA").gameObject.AddComponent<Image>();
            _mergeBurstA.sprite = Art.ThinRing;
            _mergeBurstA.color = Pal.Hex("FFE680").A(0f);
            _mergeBurstA.raycastTarget = false;

            _mergeBurstB = BottomRect(parent, Vector2.zero, Vector2.one * 136f, "burstB").gameObject.AddComponent<Image>();
            _mergeBurstB.sprite = Art.ThinRing;
            _mergeBurstB.color = Pal.Hex("84FFB8").A(0f);
            _mergeBurstB.raycastTarget = false;

            _mergeBadgeB = BottomRect(parent, Vector2.zero, new Vector2(68f, 30f), "star2Badge");
            var bRim = Ui.Box(_mergeBadgeB, new Vector2(68f, 30f), Vector2.zero, Pal.Hex("FFE480"), Art.Pill);
            bRim.raycastTarget = false;
            var bIn = Ui.Box(_mergeBadgeB, new Vector2(62f, 24f), Vector2.zero, Pal.Hex("1D6A3B"), Art.Pill);
            bIn.raycastTarget = false;
            Ui.Outlined(_mergeBadgeB, "★2", 19, Pal.Hex("FFF9CC"), new Vector2(0, 1), new Vector2(64f, 28f), Pal.Hex("0E321A"), 1.5f).raycastTarget = false;

            _mergeTrack = BottomRect(parent, Vector2.zero, Vector2.zero, "track");
            _trackDots.Clear();
            for (int di = 0; di < 5; di++)
            {
                var ch = Ui.Box(_mergeTrack, Vector2.one * (24f + di * 2.5f), Vector2.zero, Pal.Hex("FFF098"), Art.Chevron, "ch" + di);
                ch.raycastTarget = false;
                _trackDots.Add(ch);
            }

            _dragGlow = BottomRect(parent, Vector2.zero, Vector2.one * 58f, "dragGlow").gameObject.AddComponent<Image>();
            _dragGlow.sprite = Art.SoftDot;
            _dragGlow.color = Pal.Hex("FFE888").A(0f);
            _dragGlow.raycastTarget = false;
        }

        // ---------------- 局内倍速轻引导（教学结束后指明左侧 ×1 可切换 1.5 倍速） ----------------

        void ShowSpeedGuide()
        {
            ClearSpeedGuide();
            if (_speedRoot == null) return;
            _speedGuideShown = true;
            _speedGuideT = 0f;

            Canvas.ForceUpdateCanvases();
            var speedRect = GuideVisuals.LocalRectOf(_speedRoot, _root, new Vector2(10f, 10f));
            if (speedRect.width < 60f || speedRect.height < 60f)
                speedRect = new Rect(speedRect.center.x - 58f, speedRect.center.y - 58f, 116f, 116f);
            _speedSpotCenter = speedRect.center;

            _speedGuide = Ui.Rect(_root, "speedGuide");
            _speedGuide.anchorMin = Vector2.zero;
            _speedGuide.anchorMax = Vector2.one;
            _speedGuide.offsetMin = _speedGuide.offsetMax = Vector2.zero;
            _speedGuide.SetAsLastSibling();

            _speedSpotRig = GuideVisuals.CreateSpotlight(_speedGuide, speedRect, speedRect.width * 0.5f, 0.36f, false, true);

            // 白手套从右下方轻点左侧倍速六角钮，绝不贴边裁切
            Vector2 tapPt = speedRect.center + new Vector2(12f, -10f);
            _speedGuideRipple = Ui.Box(_speedGuide, new Vector2(138f, 138f), tapPt, Color.white.A(0f), Art.ThinRing, "spRipple");
            _speedGuideRipple.raycastTarget = false;
            var hImg = Ui.Icon(_speedGuide, "ic_hand", 118f, tapPt, "spHand");
            hImg.raycastTarget = false;
            _speedGuideHand = hImg.rectTransform;
            _speedGuideHand.pivot = new Vector2(0.13f, 0.93f);

            float tipY = Mathf.Clamp(speedRect.yMin - 134f, -Ui.Height * 0.5f + 260f, Ui.Height * 0.5f - _st - 340f);
            BuildGuideScrollCard(_speedGuide, "首关试玩 · 战斗倍速",
                "首关免费试玩加速！点左侧 <color=#C94028>×1</color> 体验 <color=#C94028>1.5 倍速</color>，爽快清场！",
                new Vector2(24f, tipY), true, true, ClearSpeedGuide, true);

            var cg = _speedGuide.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            Tween.Fade(cg, 0f, 1f, 0.24f);
            Analytics.GuideStep("battle_g6_speed_shown", Profile.S.GuideStage);
        }

        /// <summary>
        /// v1.0.12 P0-2 第 3~4 关开场温和提醒 ×2.0 极速特权（L1-L2 保持永久免费 1.5× 零广告阻力）：
        /// 零暗幕、零阻挡、每日最多提醒 1 次、8 秒自动淡出。
        /// </summary>
        void MaybeShowSpeedAdCoach()
        {
            if (_speedAdCoachShown || _speedGuide != null || _v == null || B == null) return;
            if (_v.Tutorial || _v.Auto != null || Blocking || InfoOpen || B.Phase != Phase.Running) return;
            if (B.Stage.Mode != StageMode.Main || B.Stage.No < 3 || B.Stage.No > 4) return;
            if (B.Time < 5.5f || _v.Speed > 1.75f) return;
            if (Meta.HasSpeedBoost(Profile.S, Profile.Today, Profile.Now)) return;
            if (PlayerPrefs.GetInt("speed2_coach_day", 0) == Profile.Today) { _speedAdCoachShown = true; return; }

            PlayerPrefs.SetInt("speed2_coach_day", Profile.Today);
            ShowSpeedAdCoach(false);
        }

        void ShowSpeedAdCoach(bool qaMode)
        {
            ClearSpeedGuide();
            if (_speedRoot == null) return;
            _speedAdCoachShown = true;
            _speedGuideT = 0f;

            Canvas.ForceUpdateCanvases();
            var speedRect = GuideVisuals.LocalRectOf(_speedRoot, _root, new Vector2(10f, 10f));
            if (speedRect.width < 60f || speedRect.height < 60f)
                speedRect = new Rect(speedRect.center.x - 58f, speedRect.center.y - 58f, 116f, 116f);
            _speedSpotCenter = speedRect.center;

            _speedGuide = Ui.Rect(_root, "speedGuide");
            _speedGuide.anchorMin = Vector2.zero;
            _speedGuide.anchorMax = Vector2.one;
            _speedGuide.offsetMin = _speedGuide.offsetMax = Vector2.zero;
            _speedGuide.SetAsLastSibling();

            // 零暗幕（dimAlpha = 0f）+ 轻量星盘脉动，不盖战场、不用大手挡怪
            _speedSpotRig = GuideVisuals.CreateSpotlight(_speedGuide, speedRect, speedRect.width * 0.5f, 0f, false, true);

            // 紧贴 ×1 右侧的手绘宋风精简决策浮条（100% 手绘 gacha_dock_gold + 精绘 ic_speed_2x 勋章 + 原生 ui/close）
            bool nextFullDay = Profile.S != null && Profile.S.AdSpeedDayCount + 1 >= Meta.SpeedAdDailyCap;
            const float pillW = 486f, pillH = 88f;
            float px = Mathf.Min(speedRect.xMax + 18f + pillW * 0.5f, 540f - pillW * 0.5f - 24f);
            float py = Mathf.Clamp(speedRect.center.y - 2f, -Ui.Height * 0.5f + 260f, Ui.Height * 0.5f - _st - 180f);

            var pill = Ui.Rect(_speedGuide, "speedChoicePill");
            pill.sizeDelta = new Vector2(pillW, pillH);
            pill.anchoredPosition = new Vector2(px, py);

            Ui.Skin(pill, "gacha_dock_gold", new Vector2(pillW, pillH), Vector2.zero, 0.58f, null, "pillBg").raycastTarget = false;

            var miniHalo = Ui.Icon(pill, "ui/fx_halo_ring", 82, new Vector2(-190, 0), "miniHalo");
            miniHalo.color = Pal.Gold.A(0.42f);
            miniHalo.raycastTarget = false;
            Ui.Icon(pill, "ic_speed_2x", 62, new Vector2(-190, 0), "miniMedallion").raycastTarget = false;

            Ui.Outlined(pill, nextFullDay ? "升全天 2×" : "2× 极速", 27, Pal.Hex("FFE99C"),
                new Vector2(-42, 15), new Vector2(216, 34), Pal.Hex("162230"), 1.8f, TextAnchor.MiddleLeft);
            Ui.Label(pill, nextFullDay ? "看 1 次今日全天" : "15分钟 · 2次全天", 19, Pal.Hex("C8D9EA"),
                new Vector2(-42, -16), new Vector2(216, 26), TextAnchor.MiddleLeft, Fonts.Heavy).raycastTarget = false;

            Ui.Btn(pill, "开启", new Vector2(134, 54), new Vector2(142, 0), Pal.Gold, () =>
            {
                ClearSpeedGuide();
                OpenSpeedUnlockModal();
            }, 25, "ic_ad", Pal.Hex("542F06"));

            var closeBtn = Ui.Icon(pill, "ui/close", 44, new Vector2(pillW * 0.5f - 6f, pillH * 0.5f - 4f), "spClose");
            Ui.Tap(closeBtn, ClearSpeedGuide, closeBtn.rectTransform);

            var cg = _speedGuide.gameObject.AddComponent<CanvasGroup>();
            if (qaMode) cg.alpha = 1f;
            else
            {
                cg.alpha = 0f;
                Tween.Fade(cg, 0f, 1f, 0.24f);
                Tween.Pop(pill, 0.26f);
                Analytics.GuideStep("battle_l2_speed2_coach", Profile.S.GuideStage);
            }
        }

        void ClearSpeedGuide()
        {
            _speedSpotRig?.Dispose();
            _speedSpotRig = null;
            if (_speedGuide) Destroy(_speedGuide.gameObject);
            _speedGuide = _speedGuideHand = null;
            _speedGuideRipple = null;
        }

        void UpdateSpeedGuide(float dt)
        {
            if (_speedGuide == null) return;
            if (Blocking || B.Phase != Phase.Running || _v.Speed > 1.75f)
            {
                ClearSpeedGuide();
                return;
            }
            _speedGuideT += dt;
            if (_speedGuideT >= 9.5f)
            {
                ClearSpeedGuide();
                return;
            }
            GuideVisuals.TickRig(_speedSpotRig, _speedGuideT, _speedSpotCenter);
            TickTapHand(_speedGuideHand, _speedGuideRipple, _speedSpotCenter + new Vector2(12f, -10f), _speedGuideT, false);
        }

        // ---------------- 后台静默动态护航（第 1~2 关教学后，怪压境/掉血/闲置可操作时轻指引） ----------------

        void ClearCoach()
        {
            _coachSpotRig?.Dispose();
            _coachSpotRig = null;
            if (_coachRoot) Destroy(_coachRoot.gameObject);
            _coachRoot = _coachHand = null;
            _coachRipple = null;
            if (_coachKind == Meta.BattleCoachKind.Merge && _guide == null)
            {
                _hand = null;
                _handRipple = null;
                _mergeRingA = _mergeRingB = _mergeTrack = _mergeBadgeB = null;
                _mergeBurstA = _mergeBurstB = _dragGlow = null;
                _trackDots.Clear();
            }
            _coachKind = Meta.BattleCoachKind.None;
            _coachRemain = 0f;
        }

        void ShowCoach(Meta.BattleCoachKind kind, bool struggling)
        {
            ClearCoach();
            _coachKind = kind;
            _coachAnimT = 0f;
            _coachRemain = 6.5f;
            _coachShownCount++;

            _coachRoot = Ui.Rect(_root, "battleCoach");
            _coachRoot.anchorMin = Vector2.zero;
            _coachRoot.anchorMax = Vector2.one;
            _coachRoot.offsetMin = _coachRoot.offsetMax = Vector2.zero;
            var cg = _coachRoot.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0f;
            Tween.Fade(cg, 0f, 1f, 0.24f);

            if (kind == Meta.BattleCoachKind.Merge)
            {
                BuildMergeGhostRig(_coachRoot);
                _handRipple = Ui.Box(_coachRoot, new Vector2(156, 156), Vector2.zero, Color.white.A(0), Art.ThinRing, "ripple");
                _handRipple.rectTransform.anchorMin = _handRipple.rectTransform.anchorMax = new Vector2(0.5f, 0);
                _handRipple.raycastTarget = false;
                var img = Ui.Icon(_coachRoot, "ic_hand", 112, Vector2.zero, "hand");
                img.raycastTarget = false;
                _hand = img.rectTransform;
                _hand.anchorMin = _hand.anchorMax = new Vector2(0.5f, 0);
                _hand.pivot = new Vector2(0.13f, 0.93f);
                _handDrag = true;
                _ghostT = 0f;

                string tip = struggling
                    ? "外星军压近！拖动<color=#C94028>同名乡亲合成升星</color>，火力翻倍守住防线！"
                    : "场上可升星！按住<color=#C94028>同名乡亲拖到一起</color>，伤害整整翻倍！";
                BuildGuideScrollCard(_coachRoot, struggling ? "战局护航 · 紧急升星" : "变强提示 · 合成升星",
                    tip, BottomToCenter(new Vector2(0f, Ui.FromBottom(-1.15f))), false, true, null, true);
                MoveMergeGhost();
            }
            else
            {
                bool isSum = kind == Meta.BattleCoachKind.Summon;
                var prop = WorldToBottomUi((isSum ? _v.Drum : _v.Book).position);
                var center = BottomToCenter(new Vector2(prop.x, prop.y - 16f));
                _coachSpotCenter = center;
                var holeRect = new Rect(center.x - 118f, center.y - 118f, 236f, 236f);
                // 零压暗纯净鎏金星盘准星，不干扰实时战斗视线
                _coachSpotRig = GuideVisuals.CreateSpotlight(_coachRoot, holeRect, 118f, 0f, false, true);

                _coachHandAt = center + new Vector2(10f, -8f);
                _coachRipple = Ui.Box(_coachRoot, new Vector2(142f, 142f), _coachHandAt, Color.white.A(0f), Art.ThinRing, "cRipple");
                _coachRipple.raycastTarget = false;
                var hImg = Ui.Icon(_coachRoot, "ic_hand", 122f, _coachHandAt, "cHand");
                hImg.raycastTarget = false;
                _coachHand = hImg.rectTransform;
                _coachHand.pivot = new Vector2(0.13f, 0.93f);

                string badge = isSum
                    ? (struggling ? "战局护航 · 急召增援" : "战局提示 · 召唤乡亲")
                    : "战局护航 · 书案强化";
                string tip = isSum
                    ? (struggling ? "外星军攻势凶猛！快擂<color=#C94028>战鼓召唤乡亲</color>增援防线！" : "能量币充足！点击<color=#C94028>战鼓召唤乡亲</color>，铺满火力更稳！")
                    : "书案就绪！点击左侧<color=#C94028>书案</color>选强力兵法，全队战力暴涨！";
                BuildGuideScrollCard(_coachRoot, badge, tip, BottomToCenter(new Vector2(isSum ? 28f : -28f, prop.y + 334f)), !isSum, true, null, true);
            }
            Analytics.GuideStep("battle_coach_" + kind.ToString().ToLowerInvariant(), Profile.S.GuideStage);
        }

        void UpdateSilentCoach(float dt)
        {
            if (_v.Tutorial || _v.Auto != null || B.Stage.Mode != StageMode.Main || B.Stage.No > 2)
            {
                if (_coachRoot != null) ClearCoach();
                return;
            }
            if (Blocking || _speedGuide != null || B.Phase != Phase.Running)
            {
                if (_coachRoot != null) ClearCoach();
                return;
            }

            // 监听玩家任意主动操作：立刻清零闲置计时并瞬间收起对应护航提示
            bool acted = B.Recruited != _coachLastRecruited || _v.MergesDone != _coachLastMerges || B.Enhances != _coachLastEnhances || _v.Dragging;
            if (acted)
            {
                _coachLastRecruited = B.Recruited;
                _coachLastMerges = _v.MergesDone;
                _coachLastEnhances = B.Enhances;
                _coachIdleT = 0f;
                if (_coachRoot != null)
                {
                    ClearCoach();
                    _coachCd = 9.0f;
                }
                return;
            }

            if (_coachRoot != null)
            {
                _coachAnimT += dt;
                _coachRemain -= dt;
                bool stillValid = _coachKind == Meta.BattleCoachKind.Enhance
                    ? (SummonedEnough() && B.SpendableCoins >= B.EnhanceCost && B.Choices == null)
                    : _coachKind == Meta.BattleCoachKind.Merge
                        ? _v.FindMergePair(out _, out _)
                        : (B.HasEmptySlot() && B.SpendableCoins >= B.SummonCost);
                if (!stillValid || _coachRemain <= 0f)
                {
                    ClearCoach();
                    _coachCd = 9.5f;
                    return;
                }
                if (_coachKind == Meta.BattleCoachKind.Merge)
                {
                    MoveMergeGhost();
                    TickHand();
                }
                else
                {
                    GuideVisuals.TickRig(_coachSpotRig, _coachAnimT, _coachSpotCenter);
                    TickTapHand(_coachHand, _coachRipple, _coachHandAt, _coachAnimT, false);
                }
                return;
            }

            _coachIdleT += dt;
            if (_coachCd > 0f) { _coachCd -= dt; return; }
            if (_coachShownCount >= 4) return;

            bool hasMerge = _v.FindMergePair(out _, out _);
            var hint = Meta.PickBattleCoachHint(B, hasMerge, _coachIdleT, out bool struggling);
            if (hint != Meta.BattleCoachKind.None)
                ShowCoach(hint, struggling);
        }

        // ---------------- 第 1 关大爷利结算「回村委变强」聚光引导 ----------------

        void ShowVictoryReturnGuide(RectTransform modal, RectTransform backBtn)
        {
            _winSpotRig?.Dispose();
            _winSpotRig = null;
            if (_winGuide) Destroy(_winGuide.gameObject);

            Canvas.ForceUpdateCanvases();
            var btnRect = GuideVisuals.LocalRectOf(backBtn, modal, new Vector2(12f, 10f));
            _winSpotCenter = btnRect.center;
            _winGuideT = 0f;

            _winGuide = Ui.Rect(modal, "winGuide");
            _winGuide.anchorMin = Vector2.zero;
            _winGuide.anchorMax = Vector2.one;
            _winGuide.offsetMin = _winGuide.offsetMax = Vector2.zero;
            _winGuide.SetAsLastSibling();
            var cg = _winGuide.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0f;
            Tween.Fade(cg, 0f, 1f, 0.28f);

            // 顶级单 Pass 圆角羽化聚光遮罩 + 鎏金描边四角括弧框（非阻挡，不拦双倍军饷）
            _winSpotRig = GuideVisuals.CreateSpotlight(_winGuide, btnRect, 26f, 0.56f, false, false);

            Vector2 tapPt = btnRect.center + new Vector2(28f, -16f);
            _winRipple = Ui.Box(_winGuide, new Vector2(146f, 146f), tapPt, Color.white.A(0f), Art.ThinRing, "wRipple");
            _winRipple.raycastTarget = false;
            var hImg = Ui.Icon(_winGuide, "ic_hand", 122f, tapPt, "wHand");
            hImg.raycastTarget = false;
            _winHand = hImg.rectTransform;
            _winHand.pivot = new Vector2(0.13f, 0.93f);

            float tipY = Mathf.Clamp(btnRect.yMax + 142f, -Ui.Height * 0.5f + 340f, Ui.Height * 0.5f - _st - 260f);
            BuildGuideScrollCard(_winGuide, "胜利指引 · 变强启程",
                "首战大捷！点击<color=#C94028>「回村委变强」</color>，去招募<color=#8E44AD>史诗猛将华木匠</color>助阵！",
                new Vector2(0f, tipY), false, false, null, true);
            Analytics.GuideStep("battle_win_return_guide", Profile.S.GuideStage);
        }

        void UpdateWinGuide(float dt)
        {
            if (_winGuide == null || _winSpotRig == null) return;
            _winGuideT += dt;
            GuideVisuals.TickRig(_winSpotRig, _winGuideT, _winSpotCenter);
            TickTapHand(_winHand, _winRipple, _winSpotCenter + new Vector2(28f, -16f), _winGuideT, false);
        }

        static void TickTapHand(RectTransform hand, Image ripple, Vector2 at, float animT, bool flipLeft)
        {
            if (hand == null || ripple == null) return;
            float dirX = flipLeft ? -1f : 1f;
            float t = Mathf.Repeat(animT, 1.15f) / 1.15f;
            float press = t < 0.35f ? Tween.OutCubic(t / 0.35f) : t < 0.6f ? 1f : 1f - Tween.OutCubic((t - 0.6f) / 0.4f);
            hand.anchoredPosition = at + new Vector2(dirX * 44f, -44f) * (1f - press);
            float hs = t > 0.35f && t < 0.6f ? 0.88f : 1f;
            hand.localScale = new Vector3(flipLeft ? -hs : hs, hs, 1f);
            float rr = t < 0.35f ? 0f : (t - 0.35f) / 0.65f;
            ripple.rectTransform.anchoredPosition = at;
            ripple.rectTransform.localScale = Vector3.one * (0.28f + 0.95f * rr);
            ripple.color = Pal.Hex("FFE98A").A(t < 0.35f ? 0f : (1f - rr) * 0.92f);
        }

        /// <summary>白手套：指尖对准 at。drag=true 时由合成引导每帧挪位置，不做点按动画。</summary>
        void Hand(Vector2 at, bool drag)
        {
            _handRipple = Ui.Box(_guide, new Vector2(156, 156), Vector2.zero, Color.white.A(0), Art.ThinRing, "ripple");
            _handRipple.rectTransform.anchorMin = _handRipple.rectTransform.anchorMax = new Vector2(0.5f, 0);
            var img = Ui.Icon(_guide, "ic_hand", drag ? 114 : 132, Vector2.zero, "hand");
            _hand = img.rectTransform;
            _hand.anchorMin = _hand.anchorMax = new Vector2(0.5f, 0);
            _hand.pivot = new Vector2(0.13f, 0.93f);
            _handAt = at;
            _handDrag = drag;
            _handT = 0;
            TickHand();
        }

        void TickHand()
        {
            if (_hand == null) return;
            _handT += Time.unscaledDeltaTime;
            if (_handDrag)
            {
                _hand.anchoredPosition = _handAt;
                _handRipple.color = Color.white.A(0);
                return;
            }
            float t = Mathf.Repeat(_handT, 1.15f) / 1.15f;
            float press = t < 0.35f ? Tween.OutCubic(t / 0.35f) : t < 0.6f ? 1f : 1f - Tween.OutCubic((t - 0.6f) / 0.4f);
            _hand.anchoredPosition = _handAt + new Vector2(46, -46) * (1 - press);
            _hand.localScale = Vector3.one * (t > 0.35f && t < 0.6f ? 0.88f : 1f);
            float rr = t < 0.35f ? 0f : (t - 0.35f) / 0.65f;
            _handRipple.rectTransform.anchoredPosition = _handAt;
            _handRipple.rectTransform.localScale = Vector3.one * (0.28f + 0.95f * rr);
            _handRipple.color = Pal.Hex("FFE98A").A(t < 0.35f ? 0 : (1 - rr) * 0.92f);
        }

        /// <summary>国风宋瓷鎏金卷轴村长对话框（与局外 GuideCtrl 视觉完全统一）。</summary>
        void GuideText(string badge, string s, Vector2 bottomPos, bool portraitRight, bool popAnim = true)
            => BuildGuideScrollCard(_guide, badge, s, BottomToCenter(bottomPos), portraitRight, false, null, popAnim);

        void BuildGuideScrollCard(RectTransform parent, string badge, string s, Vector2 centerPos, bool portraitRight, bool softTone, Action onDismiss, bool popAnim)
        {
            const float boxW = 756f, boxH = 160f;
            var box = Ui.Rect(parent, "tip");
            box.sizeDelta = new Vector2(boxW, boxH);
            box.anchoredPosition = centerPos;
            Ui.Box(box, new Vector2(boxW + 10, boxH + 10), new Vector2(0, -6), new Color(0.02f, 0.05f, 0.10f, 0.48f), Art.Rounded).raycastTarget = false;
            Ui.Box(box, new Vector2(boxW, boxH), Vector2.zero, Pal.Hex("213A54"), Art.Rounded).raycastTarget = false;
            Ui.Box(box, new Vector2(boxW - 6, boxH - 6), Vector2.zero, Pal.Hex("DFB04A"), Art.Rounded).raycastTarget = false;
            Ui.Box(box, new Vector2(boxW - 14, boxH - 14), Vector2.zero, Pal.Hex("F9F5EB"), Art.Rounded).raycastTarget = false;
            var inLine = Ui.Box(box, new Vector2(boxW - 28, boxH - 28), Vector2.zero, Pal.Hex("DFCFA8").A(0.65f), Art.GuideFrame);
            inLine.type = Image.Type.Sliced;
            inLine.raycastTarget = false;

            float side = portraitRight ? 1 : -1;
            float badgeX = onDismiss != null ? -side * 34f : -side * 116f;
            var inPill = Ui.Pill(box, new Vector2(276f, 42f), new Vector2(badgeX, boxH * 0.5f - 2f), softTone ? Ui.PillStyle.Jade : Ui.PillStyle.Gold, "badgePill");
            inPill.raycastTarget = false;
            Ui.Outlined(inPill.transform, badge, 21, Color.white, new Vector2(0, 1), new Vector2(246f, 34f), Pal.Hex("1B2838"), 1.6f).raycastTarget = false;

            float faceX = side * (boxW * 0.5f - 92f);
            Ui.Box(box, new Vector2(146f, 146f), new Vector2(faceX, 14f), Pal.Gold.A(0.24f), Art.SoftDot).raycastTarget = false;
            var face = Ui.Icon(box, "lord_songjiang", 172, new Vector2(faceX, 24));
            face.raycastTarget = false;
            if (portraitRight) face.rectTransform.localScale = new Vector3(-1, 1, 1);
            var tag = Ui.Pill(box, new Vector2(116, 38), new Vector2(faceX, -60), Ui.PillStyle.Crimson, "nameTag");
            tag.raycastTarget = false;
            Ui.Outlined(tag.transform, "村长", 22, Color.white, new Vector2(0, 1), new Vector2(96, 32), Pal.Hex("54160E"), 1.6f).raycastTarget = false;
            var lbl = Ui.Label(box, s, 31, Pal.Hex("1E2D3D"), new Vector2(-side * 76f, -4f), new Vector2(boxW - 220f, 114f), TextAnchor.MiddleLeft, Fonts.Heavy);
            lbl.supportRichText = true;
            lbl.lineSpacing = 1.08f;
            lbl.raycastTarget = false;

            if (onDismiss != null)
            {
                float okX = -side * (boxW * 0.5f - 82f);
                var okBg = Ui.Pill(box, new Vector2(138f, 44f), new Vector2(okX, boxH * 0.5f - 2f), Ui.PillStyle.Azure, "okBtn");
                okBg.raycastTarget = true;
                Ui.Outlined(okBg.transform, "知道了", 21, Color.white, new Vector2(0f, 1f), new Vector2(118f, 34f), Pal.Ink, 1.5f).raycastTarget = false;
                Ui.Tap(okBg, onDismiss, okBg.rectTransform);
            }
            if (popAnim) Tween.Pop(box, 0.28f);
        }

        void MoveMergeGhost()
        {
            if (_mergeRingA == null || !_v.FindMergePair(out var a, out var b))
            {
                if (_hand) _hand.gameObject.SetActive(false);
                if (_mergeRingA) _mergeRingA.gameObject.SetActive(false);
                if (_mergeRingB) _mergeRingB.gameObject.SetActive(false);
                if (_mergeTrack) _mergeTrack.gameObject.SetActive(false);
                if (_mergeBadgeB) _mergeBadgeB.gameObject.SetActive(false);
                if (_mergeBurstA) _mergeBurstA.gameObject.SetActive(false);
                if (_mergeBurstB) _mergeBurstB.gameObject.SetActive(false);
                if (_dragGlow) _dragGlow.gameObject.SetActive(false);
                return;
            }
            bool show = !_v.Dragging;
            if (_hand) _hand.gameObject.SetActive(show);
            if (_mergeRingA) _mergeRingA.gameObject.SetActive(show);
            if (_mergeRingB) _mergeRingB.gameObject.SetActive(show);
            if (_mergeTrack) _mergeTrack.gameObject.SetActive(show);
            if (_mergeBadgeB) _mergeBadgeB.gameObject.SetActive(show);
            if (_mergeBurstA) _mergeBurstA.gameObject.SetActive(show);
            if (_mergeBurstB) _mergeBurstB.gameObject.SetActive(show);
            if (_dragGlow) _dragGlow.gameObject.SetActive(show);
            if (!show) return;

            _ghostT += Time.unscaledDeltaTime;
            const float dur = 1.78f;
            float k = Mathf.Repeat(_ghostT, dur) / dur; // 0..1 电影级 4 拍循环

            // 石台中心坐标（精准贴合防线石台顶面，不浮在人物脸上）
            var tileA = new Vector2(a.x * 100f, Ui.FromBottom(a.y) - 2f);
            var tileB = new Vector2(b.x * 100f, Ui.FromBottom(b.y) - 2f);

            // 1) 双石台纤细发光方框（错峰轻呼吸，互不重叠）
            float breath = 0.5f + 0.5f * Mathf.Sin(_ghostT * 4.6f);
            _mergeRingA.anchoredPosition = tileA;
            _mergeRingA.localScale = Vector3.one * (0.985f + 0.03f * breath);
            _mergeRingB.anchoredPosition = tileB;
            _mergeRingB.localScale = Vector3.one * (0.985f + 0.035f * (1f - breath));

            // 2) 上方弧形流光燕尾箭轨（横跨两格头顶上方，清晰指向目标）
            Vector2 arcStart = tileA + new Vector2(0f, 88f);
            Vector2 arcEnd = tileB + new Vector2(0f, 88f);
            Vector2 arcCtrl = (arcStart + arcEnd) * 0.5f + new Vector2(0f, 64f);
            static Vector2 Quad(Vector2 p0, Vector2 p1, Vector2 p2, float u)
            {
                float inv = 1f - u;
                return inv * inv * p0 + 2f * inv * u * p1 + u * u * p2;
            }
            for (int i = 0; i < _trackDots.Count; i++)
            {
                float frac = (i + 0.85f) / (_trackDots.Count + 0.7f);
                var pt = Quad(arcStart, arcCtrl, arcEnd, frac);
                var ptNext = Quad(arcStart, arcCtrl, arcEnd, Mathf.Min(1f, frac + 0.04f));
                var dir = ptNext - pt;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                var img = _trackDots[i];
                img.rectTransform.anchoredPosition = pt;
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
                // 流动光波沿弧线由起点向终点扫过
                float wave = Mathf.Repeat(_ghostT * 1.45f - frac * 0.85f, 1f);
                float hi = Mathf.Clamp01(1f - Mathf.Abs(wave - 0.22f) * 3.4f);
                img.rectTransform.localScale = Vector3.one * (0.82f + 0.34f * hi);
                img.color = Color.Lerp(Pal.Hex("FFE678"), Pal.Hex("A8FFD0"), frac).A(0.32f + 0.68f * hi);
            }

            // 3) 4 拍丝滑白手套动作：0..0.24 按下起手 → 0.24..0.72 弧线滑向终点 → 0.72..0.88 抵达松手爆波 → 0.88..1.00 淡出
            Vector2 fingerA = tileA + new Vector2(4f, 6f);
            Vector2 fingerB = tileB + new Vector2(4f, 6f);
            Vector2 fingerCtrl = (fingerA + fingerB) * 0.5f + new Vector2(0f, 44f);

            Vector2 handPos;
            float handScale = 1f;
            float handAlpha = 1f;
            if (k < 0.24f)
            {
                float p = k / 0.24f;
                handPos = fingerA + new Vector2(18f, -18f) * (1f - Tween.OutCubic(p));
                handScale = Mathf.Lerp(1.06f, 0.86f, Tween.OutCubic(p));
                handAlpha = Mathf.Clamp01(p * 2.2f);
            }
            else if (k < 0.72f)
            {
                float m = Tween.OutCubic((k - 0.24f) / 0.48f);
                handPos = Quad(fingerA, fingerCtrl, fingerB, m);
                handScale = 0.86f;
            }
            else if (k < 0.88f)
            {
                float r = (k - 0.72f) / 0.16f;
                handPos = fingerB;
                handScale = Mathf.Lerp(0.86f, 1.02f, Tween.OutBack(r));
            }
            else
            {
                float f = (k - 0.88f) / 0.12f;
                handPos = fingerB + new Vector2(12f, -12f) * f;
                handScale = 1.02f;
                handAlpha = 1f - f;
            }

            _handAt = handPos;
            if (_hand != null)
            {
                _hand.localScale = Vector3.one * handScale;
                _hand.GetComponent<Image>().color = Color.white.A(handAlpha);
            }
            if (_dragGlow != null)
            {
                bool draggingPhase = k >= 0.18f && k <= 0.78f;
                _dragGlow.rectTransform.anchoredPosition = handPos + new Vector2(-4f, 6f);
                _dragGlow.color = Pal.Hex("FFE98A").A(draggingPhase ? 0.55f * handAlpha : 0f);
            }

            // 4) 起手点按涟漪 (0.12..0.44) & 终点合星光波 + ★2 徽标轻弹 (0.70..0.98)
            if (_mergeBurstA != null)
            {
                float ba = Mathf.Clamp01((k - 0.12f) / 0.30f);
                bool activeA = k >= 0.12f && k <= 0.42f;
                _mergeBurstA.rectTransform.anchoredPosition = tileA;
                _mergeBurstA.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.18f, Tween.OutCubic(ba));
                _mergeBurstA.color = Pal.Hex("FFE684").A(activeA ? (1f - ba) * 0.78f : 0f);
            }
            if (_mergeBurstB != null)
            {
                float bb = Mathf.Clamp01((k - 0.70f) / 0.28f);
                bool activeB = k >= 0.70f && k <= 0.98f;
                _mergeBurstB.rectTransform.anchoredPosition = tileB;
                _mergeBurstB.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.58f, 1.32f, Tween.OutCubic(bb));
                _mergeBurstB.color = Pal.Hex("84FFB8").A(activeB ? (1f - bb) * 0.88f : 0f);
            }
            if (_mergeBadgeB != null)
            {
                float pop = k >= 0.70f && k <= 0.92f ? 1f + 0.18f * Mathf.Sin(((k - 0.70f) / 0.22f) * Mathf.PI) : 1f;
                _mergeBadgeB.anchoredPosition = tileB + new Vector2(0f, 108f + 4f * Mathf.Sin(_ghostT * 4f));
                _mergeBadgeB.localScale = Vector3.one * pop;
            }
        }
    }
}
