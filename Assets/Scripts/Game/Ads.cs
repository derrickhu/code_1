#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR && !DOUYIN_MINIGAME
#define LIANGSHAN_WX_AD
#endif
using System;
using Liangshan.Sim;
using UnityEngine;
#if LIANGSHAN_WX_AD
using WeChatWASM;
#endif

namespace Liangshan
{
    /// <summary>
    /// 微信小游戏流量主广告位清单（AppId: wx4afec790790030e8；抖音位见 CloudConfig.DouyinSceneAdUnits）。
    /// 任一场景漏配时回退到非空 DefaultRewarded（真机严禁落入演示片；内置 2 秒演示片仅限 Unity 编辑器与微信/抖音开发者工具）。
    /// </summary>
    public static class AdUnits
    {
        /// <summary>兜底通用激励视频位（严禁留空！防新增场景漏配时在真机穿透到演示片）。</summary>
        public const string DefaultRewarded = CloudConfig.RewardedAdUnitId;

        // ==================== 激励视频广告位（共 9 个业务分组，对应微信 wx4afec790790030e8 真实已开通位） ====================

        /// <summary>1. 战败复活（每局限 1 次：防线回半血并震退全场外星军）</summary>
        public const string Revive = "adunit-fe7a8a11e1ea7ee9";

        /// <summary>2. 结算双倍（胜利结算双倍领取 / 二败离开抚恤双倍 / 卡关 2 星援军）</summary>
        public const string SettleDouble = "adunit-6233ca9f96b05e36";

        /// <summary>3. 局内强化选卡（强化三选一刷新 / 天降神运三张全收）</summary>
        public const string BattlePerk = "adunit-c5587bc19363af50";

        /// <summary>4. 宝箱摇奖重转（外星补给老虎机鸿运重转）</summary>
        public const string ReelJackpot = "adunit-c5587bc19363af50";

        /// <summary>5. 战场特权辅助（卡关 2 星援军入场 / 战中换将令 / 今日全天 ×2.0 极速 / 吴校长自动托管 / 角楼滚木天火+35%回血）</summary>
        public const string BattleAssist = "adunit-c5587bc19363af50";

        /// <summary>6. 招募与寻宝（守村厅每日免费单抽 / 兽魂祭坛每日免费寻宝）</summary>
        public const string GachaPull = "adunit-39a3bb98a95fc55c";

        /// <summary>7. 锻造开箱（无库存时每日免费开启神兵装备箱与锻造洗炼）</summary>
        public const string GearBox = "adunit-39a3bb98a95fc55c";

        /// <summary>8. 体力与集市补给（体力弹窗 +30 / 集市免费体力 / 集市免费星钻 / 每日福利再领一份）</summary>
        public const string Supply = "adunit-3e808f8ac0bd9209";

        /// <summary>9. 巡村与副本加次（快速巡村 / 主线扫荡 / 日常挑战加次 / 截获补给加次 / 邻村驰援加次 / 无尽守卫加次）</summary>
        public const string PatrolDungeon = "adunit-3e808f8ac0bd9209";

        // ==================== 插屏广告位（共 1 个） ====================

        /// <summary>10. 战后返回插屏（通关第 3 关后、未看结算视频返回主界面时低频展示）</summary>
        public static string InterstitialReturn => CloudConfig.WeChatInterstitialAdUnitId ?? "";

        // ==================== 原生模板广告位（可选 1 个，留空不展示） ====================

        /// <summary>11. 主界面悬浮单格原生模板（可选；留空完全不创建，不影响界面）</summary>
        public static string CustomFloat => CloudConfig.WeChatCustomFloatAdUnitId ?? "";

        /// <summary>游戏内全部 29 个激励视频细分埋点场景（与全工程 Ads.Show / FakeAd 调用点一一对齐，由 AdsIntegrityTests 自动校验）。</summary>
        public static readonly string[] AllRewardedScenes =
        {
            "revive",
            "double", "lose_double",
            "reroll", "take_all",
            "reel_jackpot",
            "start_2star", "swap_unit", "speed2", "auto_host", "wall_rescue",
            "recruit", "totem_pull",
            "gear_box", "gear_temper", "gear_melt2", "gear_smith_wash", "gear_smith_craft", "gear_trial",
            "stamina", "shop_stamina", "shop_ingot", "welfare_double",
            "idle", "main_sweep", "daily_extra", "escort_extra", "coop_extra_try", "endless_extra",
        };

        /// <summary>按细分场景解析微信激励视频 adUnitId（未登记场景强制记 Error 并安全回退 DefaultRewarded，绝不返回空串）。</summary>
        public static string RewardedOf(string scene)
        {
            if (!CloudConfig.HasExplicitWeChatScene(scene))
                Debug.LogError("[Ads] 未注册激励视频场景 '" + scene + "'，已自动回退到 DefaultRewarded，请立即补齐 CloudConfig/AdUnits 映射！");
            string id = CloudConfig.GetWeChatAdUnitId(scene);
            return !string.IsNullOrEmpty(id) ? id : DefaultRewarded;
        }

        /// <summary>场景所属的业务组键名（用于经分按业务分组归类）。</summary>
        public static string GroupKeyOf(string scene)
        {
            switch (scene)
            {
                case "revive": return "reward_revive";
                case "double":
                case "lose_double": return "reward_settle_double";
                case "reroll":
                case "take_all": return "reward_battle_perk";
                case "reel_jackpot": return "reward_reel_jackpot";
                case "start_2star":
                case "swap_unit":
                case "speed2":
                case "auto_host":
                case "wall_rescue": return "reward_battle_assist";
                case "recruit":
                case "totem_pull": return "reward_gacha_pull";
                case "gear_box":
                case "gear_temper":
                case "gear_melt2":
                case "gear_smith_wash":
                case "gear_smith_craft":
                case "gear_trial": return "reward_gear_box";
                case "stamina":
                case "shop_stamina":
                case "shop_ingot":
                case "welfare_double": return "reward_supply";
                case "idle":
                case "main_sweep":
                case "daily_extra":
                case "escort_extra":
                case "coop_extra_try":
                case "endless_extra": return "reward_patrol_dungeon";
                default: return "reward_default";
            }
        }
    }

    /// <summary>
    /// 统一广告服务：
    /// 1. 激励视频（WXRewardedVideoAd）：单实例现建现拆 + multiton，规避多广告位切换不发奖与鸿蒙多实例卡顿；播放期自动静音恢复。
    /// 2. 插屏广告（WXInterstitialAd）：新手前 3 关免弹、启动 180s 免弹、间隔 180s、看完激励视频 90s 免弹、每日上限 6 次。
    /// 3. 原生模板（WXCustomAd）：预留悬浮单格，仅在填写 AdUnits.CustomFloat 且处于出征主页时展示。
    /// </summary>
    public static class Ads
    {
        /// <summary>自检截图模式缩短演示时长并关闭插屏。</summary>
        public static bool Fast;

        public const int InterstitialMinCleared = 3;
        public const float InterstitialBootGraceSec = 180f;
        public const float InterstitialIntervalSec = 180f;
        public const float InterstitialAfterRewardSec = 90f;

        static float _bootAt = -1f;
        static float _lastRewardedAt = -999f;
        static float _lastInterstitialAt = -999f;
        static RectTransform _fallbackLayer;

        /// <summary>当前是否正在加载或播放激励/插屏/演示广告（供局内战斗即时冻结时间，防止角楼天火拉广告期间防线被拆毁）。</summary>
        public static bool IsBusy
        {
            get
            {
                if (_fallbackLayer != null || DouyinBridge.IsAdBusy) return true;
#if LIANGSHAN_WX_AD
                if (_wxBusy || _interstitialBusy) return true;
#endif
                return false;
            }
        }

        /// <summary>兜底显式 Load() 的宽限时间（秒）：必须大于微信弱网/冷启动自动首拉的典型耗时（2.0~3.5s），彻底杜绝双请求折半曝光率。</summary>
        public const float WxFallbackLoadGraceSec = 4.5f;
        /// <summary>单次激励视频总超时上限（秒）。</summary>
        public const float WxLoadTimeoutSec = 14.0f;
        /// <summary>两次激励视频拉起之间的最小防抖冷却（秒），防止宿主关闭动画未完就撞上 while other video-ad is showed。</summary>
        public const float WxCloseCooldownSec = 0.65f;

        static float BootAt
        {
            get
            {
                if (_bootAt < 0f) _bootAt = Time.realtimeSinceStartup;
                return _bootAt;
            }
        }

#if LIANGSHAN_WX_AD
        static WXRewardedVideoAd _wxAd;
        static Action<bool, bool> _wxClosed;
        static bool _wxBusy;
        static bool _wxDidLoad;
        static bool _wxShowRequested;
        static bool _wxDidShow;
        static int _wxGen;
        static float _wxShowStartedAt = -999f;
        static float _wxLastClosedAt = -999f;
        static bool _onShowHooked;

        static WXInterstitialAd _interstitial;
        static bool _interstitialBusy;

        static WXCustomAd _customAd;
        static bool _customWantShow;
#endif

        /// <summary>播放激励视频：完整看完才触发 done 并发放奖励、累计每日看广告任务。</summary>
        public static void Show(string scene, Action done, Action onFail = null)
        {
            _ = BootAt;
            if (DouyinBridge.IsDouyin && !Application.isEditor)
            {
                string dyUnit = CloudConfig.GetDouyinAdUnitId(scene);
                string dyTrack = !string.IsNullOrEmpty(dyUnit) ? dyUnit : AdUnits.GroupKeyOf(scene);
                Analytics.AdRequest(scene, dyTrack, "reward");
                if (!string.IsNullOrEmpty(dyUnit))
                {
                    DouyinBridge.ShowRewardedAd(
                        dyUnit,
                        () =>
                        {
                            _lastRewardedAt = Time.realtimeSinceStartup;
                            Sfx.SetAdMute(true);
                            Analytics.AdShow(scene, dyTrack, "reward");
                        },
                        ended =>
                        {
                            Sfx.SetAdMute(false);
                            Analytics.AdClose(scene, ended, dyTrack, "reward");
                            if (!ended)
                            {
                                Ui.Toast("完整观看视频才可获得奖励", 200);
                                SafeInvoke(onFail, "Ads.DyAbort:" + scene);
                                return;
                            }
                            _lastRewardedAt = Time.realtimeSinceStartup;
                            GrantAdTask(false);
                            SafeInvoke(done, "Ads.DyDone:" + scene);
                        },
                        err =>
                        {
                            Sfx.SetAdMute(false);
                            if (DouyinBridge.IsDevtools)
                            {
                                Debug.Log("[Ads] 抖音开发工具模拟激励视频（" + err + "）");
                                ShowFallback(scene, dyTrack, done);
                                return;
                            }
                            Analytics.AdError(scene, err, dyTrack, "reward");
                            Analytics.AdClose(scene, false, dyTrack, "reward");
                            Ui.Toast("暂无可播放的广告，请稍后再试", 200);
                            SafeInvoke(onFail, "Ads.DyErr:" + scene);
                        });
                    return;
                }
                if (DouyinBridge.IsDevtools)
                {
                    ShowFallback(scene, dyTrack, done);
                    return;
                }
                Debug.LogError("[Ads] 抖音真机广告位为空，严禁回退演示片！scene=" + scene);
                Analytics.AdError(scene, "empty_ad_unit", dyTrack, "reward");
                Analytics.AdClose(scene, false, dyTrack, "reward");
                Ui.Toast("暂无可播放的广告，请稍后再试", 200);
                SafeInvoke(onFail, "Ads.DyEmpty:" + scene);
                return;
            }
            string unit = AdUnits.RewardedOf(scene);
            string trackUnit = !string.IsNullOrEmpty(unit) ? unit : AdUnits.GroupKeyOf(scene);

#if LIANGSHAN_WX_AD
            // 微信开发者工具播不出激励视频，Show/Load 经常永不回调，按钮会一直停在「广告加载中」。
            // 注意只看开发环境 IsDevEnv，真机 GM 账号依然走真实微信激励视频。
            if (Gm.IsDevEnv)
            {
                if (_wxBusy) { SettleRewarded(_wxGen); DropRewarded(); }
                Analytics.AdRequest(scene, trackUnit, "reward");
                ShowFallback(scene, trackUnit, done);
                return;
            }
            if (string.IsNullOrEmpty(unit))
            {
                Debug.LogError("[Ads] WX 真机广告位为空，严禁回退演示片！scene=" + scene);
                Analytics.AdRequest(scene, trackUnit, "reward");
                Analytics.AdError(scene, "empty_ad_unit", trackUnit, "reward");
                Analytics.AdClose(scene, false, trackUnit, "reward");
                Ui.Toast("暂无可播放的广告，请稍后再试", 200);
                SafeInvoke(onFail, "Ads.EmptyUnit:" + scene);
                return;
            }
            if (_wxBusy || _interstitialBusy || (Time.realtimeSinceStartup - _wxLastClosedAt < WxCloseCooldownSec))
            {
                Ui.Toast("广告加载中，请稍候", 180);
                return;
            }
            Analytics.AdRequest(scene, trackUnit, "reward");
            HookWxOnShow();
            try
            {
                DropRewarded();
                _wxBusy = true;
                _wxDidLoad = false;
                _wxShowRequested = false;
                _wxDidShow = false;
                int gen = ++_wxGen;

                _wxAd = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam
                {
                    adUnitId = unit,
                    multiton = true,
                });
                _wxAd.OnClose(r =>
                {
                    if (!_wxBusy || gen != _wxGen)
                    {
                        DropRewarded();
                        return;
                    }
                    bool ended = r == null || r.isEnded;
                    float showStartedAt = _wxShowStartedAt;
                    bool playPassSkip = ended && showStartedAt >= 0f
                        && Meta.IsPlayPassSkipWindow(Time.realtimeSinceStartup - showStartedAt);
                    var cb = _wxClosed;
                    SettleRewarded(gen);
                    DropRewarded();
                    SafeInvoke(() => cb?.Invoke(ended, playPassSkip), "Ads.OnClose:" + scene);
                });
                _wxAd.OnError(e =>
                {
                    string msg = e != null ? e.errCode + " " + e.errMsg : "unknown";
                    Debug.LogWarning("[Ads] wx reward error (" + scene + "): " + msg);
                    if (_wxBusy && !_wxDidShow && gen == _wxGen)
                        FailWx(scene, trackUnit, gen, msg, onFail);
                });

                _wxClosed = (ended, playPassSkip) =>
                {
                    Analytics.AdClose(scene, ended, trackUnit, "reward");
                    if (!ended)
                    {
                        Ui.Toast("完整观看视频才可获得奖励", 200);
                        SafeInvoke(onFail, "Ads.Abort:" + scene);
                        return;
                    }
                    _lastRewardedAt = Time.realtimeSinceStartup;
                    if (playPassSkip && Profile.S != null)
                    {
                        Meta.RecordPlayPassSkip(Profile.S);
                        Analytics.AdShow("play_pass_skip", trackUnit, "playpass");
                    }
                    GrantAdTask(playPassSkip);
                    SafeInvoke(done, "Ads.Done:" + scene);
                };

                // 消除同帧双请求浪费（AD_DOUBLE_LOAD_WASTE）与并发重入（while other video-ad is showed）：
                // 1) CreateRewardedVideoAd(multiton:true) 创建即自动发起第 1 次拉取，严禁同帧盲调 Show() 触发失败再 Load()；
                // 2) 监听 OnLoad 就绪后直接 Show()（1 请求 = 1 曝光）；
                // 3) 兜底 Load() 宽限拉长至 4.5s（原 1.8s 会在 4G/弱网自动首拉尚未回来时二次请求，直接把曝光率折半至 45%）。
                _wxAd.OnLoad(_ =>
                {
                    if (!_wxBusy || gen != _wxGen || _wxDidShow || _wxShowRequested || _wxAd == null) return;
                    _wxDidLoad = true;
                    _wxShowRequested = true;
                    _wxShowStartedAt = Time.realtimeSinceStartup;
                    _wxAd.Show(
                        __ => OnRewardedShown(scene, trackUnit, gen),
                        err => FailWx(scene, trackUnit, gen, err != null ? err.errCode + " " + err.errMsg : "show_after_onload_failed", onFail));
                });

                if (Game.I != null)
                {
                    Tween.Run(Game.I, WxFallbackLoadGraceSec, _ => { }, () =>
                    {
                        if (Game.I == null || !_wxBusy || gen != _wxGen || _wxDidLoad || _wxDidShow || _wxShowRequested || _wxAd == null) return;
                        _wxShowRequested = true;
                        try
                        {
                            _wxAd.Load(
                                __ =>
                                {
                                    if (!_wxBusy || gen != _wxGen || _wxAd == null || _wxDidLoad || _wxDidShow) return;
                                    _wxDidLoad = true;
                                    _wxShowStartedAt = Time.realtimeSinceStartup;
                                    _wxAd.Show(
                                        ___ => OnRewardedShown(scene, trackUnit, gen),
                                        err => FailWx(scene, trackUnit, gen, err != null ? err.errCode + " " + err.errMsg : "show_after_load_failed", onFail));
                                },
                                err => FailWx(scene, trackUnit, gen, err != null ? err.errCode + " " + err.errMsg : "load_failed", onFail));
                        }
                        catch (Exception ex)
                        {
                            FailWx(scene, trackUnit, gen, "load_ex:" + ex.GetType().Name, onFail);
                        }
                    });
                    Tween.Run(Game.I, WxLoadTimeoutSec, _ => { }, () =>
                    {
                        if (Game.I != null && _wxBusy && !_wxDidShow && gen == _wxGen)
                            FailWx(scene, trackUnit, gen, "timeout", onFail);
                    });
                }
                return;
            }
            catch (Exception e)
            {
                // 微信真机创建异常严禁穿透至演示片，统一走 FailWx 报错提示并释放锁。
                Debug.LogWarning("[Ads] wx create failed: " + e.Message);
                FailWx(scene, trackUnit, _wxGen, "create_ex:" + e.GetType().Name, onFail);
                return;
            }
#else
            Analytics.AdRequest(scene, trackUnit, "reward");
            ShowFallback(scene, trackUnit, done);
#endif
        }

        /// <summary>在自然转场点（如未看双倍视频从结算页返回主界面）尝试展示插屏广告。不满足频控时静默跳过。</summary>
        public static bool TryInterstitial(string scene = "return_home")
        {
            if (Application.isEditor || Profile.Volatile || Fast) return false;
            var s = Profile.S;
            if (s == null || s.Cleared < InterstitialMinCleared) return false;
            if (Meta.HasNoInterstitialPrivilege(s)) return false;
            if (s.AdInterstitial >= Meta.InterstitialDailyMax) return false;

            float now = Time.realtimeSinceStartup;
            if (now - BootAt < InterstitialBootGraceSec) return false;
            if (_lastInterstitialAt > 0f && now - _lastInterstitialAt < InterstitialIntervalSec) return false;
            if (_lastRewardedAt > 0f && now - _lastRewardedAt < InterstitialAfterRewardSec) return false;

            if (DouyinBridge.IsDouyin)
            {
                string dyUnit = CloudConfig.DouyinInterstitialAdUnitId;
                if (string.IsNullOrEmpty(dyUnit)) return false;
                Analytics.AdRequest(scene, dyUnit, "interstitial");
                _lastInterstitialAt = Time.realtimeSinceStartup;
                if (Profile.S != null) { Profile.S.AdInterstitial++; Profile.Save(); }
                DouyinBridge.ShowInterstitialAd(dyUnit);
                return true;
            }

#if LIANGSHAN_WX_AD
            string unit = AdUnits.InterstitialReturn;
            if (string.IsNullOrEmpty(unit) || _wxBusy || _interstitialBusy) return false;
            try
            {
                DropInterstitial();
                _interstitialBusy = true;
                Analytics.AdRequest(scene, unit, "interstitial");
                _interstitial = WX.CreateInterstitialAd(new WXCreateInterstitialAdParam { adUnitId = unit });
                _interstitial.OnClose(() =>
                {
                    _interstitialBusy = false;
                    Sfx.SetAdMute(false);
                    Analytics.AdClose(scene, true, unit, "interstitial");
                    DropInterstitial();
                });
                _interstitial.OnError(e =>
                {
                    string msg = e != null ? e.errCode + " " + e.errMsg : "unknown";
                    Debug.LogWarning("[Ads] wx interstitial error: " + msg);
                    _interstitialBusy = false;
                    Sfx.SetAdMute(false);
                    Analytics.AdError(scene, msg, unit, "interstitial");
                    DropInterstitial();
                });
                _interstitial.Load(_ =>
                {
                    if (_interstitial == null || _wxBusy) { _interstitialBusy = false; DropInterstitial(); return; }
                    _interstitial.Show(__ =>
                    {
                        Sfx.SetAdMute(true);
                        _lastInterstitialAt = Time.realtimeSinceStartup;
                        if (Profile.S != null)
                        {
                            Profile.S.AdInterstitial++;
                            Profile.Save();
                        }
                        Analytics.AdShow(scene, unit, "interstitial");
                    }, __ =>
                    {
                        _interstitialBusy = false;
                        Sfx.SetAdMute(false);
                        DropInterstitial();
                    });
                }, _ =>
                {
                    _interstitialBusy = false;
                    DropInterstitial();
                });
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] interstitial failed: " + e.Message);
                _interstitialBusy = false;
                Sfx.SetAdMute(false);
                DropInterstitial();
            }
#endif
            return false;
        }

        /// <summary>同步主界面可选单格原生模板广告显隐（未填 AdUnits.CustomFloat 时完全不创建）。</summary>
        public static void SyncCustomFloat(bool visible)
        {
            if (DouyinBridge.IsDouyin) return;
#if LIANGSHAN_WX_AD
            string unit = AdUnits.CustomFloat;
            if (string.IsNullOrEmpty(unit)) return;
            _customWantShow = visible;
            try
            {
                if (!visible)
                {
                    if (_customAd != null) _customAd.Hide(_ => { }, _ => { });
                    return;
                }
                if (_customAd == null)
                {
                    var win = WX.GetWindowInfo();
                    int left = win != null ? Mathf.Max(8, (int)win.windowWidth - 76) : 12;
                    int top = win != null ? Mathf.Max(96, (int)(win.windowHeight * 0.42f)) : 260;
                    _customAd = WX.CreateCustomAd(new WXCreateCustomAdParam
                    {
                        adUnitId = unit,
                        adIntervals = 60,
                        style = new CustomStyle { left = left, top = top, width = 68 },
                    });
                    _customAd.OnLoad(_ =>
                    {
                        if (_customWantShow && _customAd != null)
                            _customAd.Show(__ => Analytics.AdShow("home_custom", unit, "custom"), __ => { });
                    });
                    _customAd.OnError(e =>
                    {
                        Debug.LogWarning("[Ads] custom ad error: " + (e != null ? e.errCode + " " + e.errMsg : "?"));
                    });
                    return;
                }
                _customAd.Show(_ => { }, _ => { });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] custom ad exception: " + e.Message);
            }
#endif
        }

        static void GrantAdTask(bool playPassSkip = false)
        {
            if (Profile.S == null) return;
            Meta.RollDay(Profile.S, Profile.Today);
            int beforeBadge = Meta.AdBoxBadge(Profile.S);
            int beforeTier = Meta.PlayPassTier(Profile.S);
            Meta.Progress(Profile.S, Act.Ad);
            int afterBadge = Meta.AdBoxBadge(Profile.S);
            int afterTier = Meta.PlayPassTier(Profile.S);
            Profile.Save();
            if (afterTier > beforeTier)
            {
                int idx = Mathf.Clamp(afterTier - 1, 0, Meta.PlayPassTierNames.Length - 1);
                Ui.Toast($"已达成「{Meta.PlayPassTierNames[idx]}」· {Meta.PlayPassBenefits[idx]}生效！", 240);
            }
            else if (playPassSkip)
                Ui.Toast(DouyinBridge.IsDouyin ? "尊享免广告畅玩权益 · 同步计入畅玩特权！" : "尊享微信畅玩卡免广告权益 · 同步计入畅玩特权！", 220);
            else if (afterBadge > beforeBadge)
                Ui.Toast("已解锁今日观影豪礼宝箱！可前往「福利」领取", 230);
        }

#if LIANGSHAN_WX_AD
        static void OnRewardedShown(string scene, string trackUnit, int gen)
        {
            if (!_wxBusy || gen != _wxGen || _wxDidShow) return;
            _wxDidShow = true;
            _lastRewardedAt = Time.realtimeSinceStartup;
            Sfx.SetAdMute(true);
            Analytics.AdShow(scene, trackUnit, "reward");
        }

        static void FailWx(string scene, string trackUnit, int gen, string errMsg, Action onFail)
        {
            if (!_wxBusy || gen != _wxGen) return;
            SettleRewarded(gen);
            DropRewarded();
            Analytics.AdError(scene, errMsg, trackUnit, "reward");
            Analytics.AdClose(scene, false, trackUnit, "reward");
            Ui.Toast("暂无可播放的广告，请稍后再试", 200);
            SafeInvoke(onFail, "Ads.FailWx:" + scene);
        }

        static void SettleRewarded(int gen)
        {
            if (!_wxBusy || gen != _wxGen) return;
            _wxBusy = false;
            _wxDidLoad = false;
            _wxShowRequested = false;
            _wxDidShow = false;
            _wxShowStartedAt = -999f;
            _wxLastClosedAt = Time.realtimeSinceStartup;
            _wxGen++;
            _wxClosed = null;
            Sfx.SetAdMute(false);
        }

        static void DropRewarded()
        {
            var ad = _wxAd;
            _wxAd = null;
            if (ad == null) return;
            try { ad.Destroy(); }
            catch (Exception) { }
        }

        static void DropInterstitial()
        {
            var ad = _interstitial;
            _interstitial = null;
            if (ad == null) return;
            try { ad.Destroy(); }
            catch (Exception) { }
        }

        static void HookWxOnShow()
        {
            if (_onShowHooked) return;
            _onShowHooked = true;
            try
            {
                WX.OnShow(_ =>
                {
                    // 极端情况下宿主关闭广告回到前台却丢了 OnClose，延迟兜底解封音源与忙状态。
                    if (!_wxBusy || !_wxDidShow || Game.I == null) return;
                    int snapGen = _wxGen;
                    Tween.Run(Game.I, 2.2f, __ => { }, () =>
                    {
                        if (Game.I != null && _wxBusy && _wxDidShow && snapGen == _wxGen)
                        {
                            var cb = _wxClosed;
                            SettleRewarded(snapGen);
                            DropRewarded();
                            SafeInvoke(() => cb?.Invoke(true, false), "Ads.OnShowFallback");
                        }
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] WX.OnShow hook failed: " + e.Message);
            }
        }
#endif

        /// <summary>防呆执行广告回调：防止玩家切场景/关闭弹窗后回调访问已销毁节点抛 NullReferenceException。</summary>
        public static void SafeInvoke(Action cb, string context)
        {
            if (cb == null) return;
            try { cb(); }
            catch (Exception e) { Analytics.ReportCaughtException(context, e); }
        }

        static void ShowFallback(string scene, string trackUnit, Action done)
        {
            if (_fallbackLayer != null) return;
            Analytics.AdShow(scene, trackUnit, "reward");
            var layer = Ui.Rect(Ui.Root, "ad");
            _fallbackLayer = layer;
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            layer.SetAsLastSibling();
            Ui.Fill(layer, new Color(0, 0, 0, 0.92f), true);
            Ui.Icon(layer, "ic_ad", 160, new Vector2(0, 160));
            var t = Ui.Label(layer, "", 44, Color.white, new Vector2(0, -40), new Vector2(900, 200), TextAnchor.MiddleCenter, Fonts.Heavy);
            float dur = Fast ? 0.5f : 2f;
            Tween.Run(layer, dur, k => { if (t) t.text = $"（演示）激励视频播放中…\n{Mathf.CeilToInt(dur * (1 - k))}"; }, () =>
            {
                _lastRewardedAt = Time.realtimeSinceStartup;
                Analytics.AdClose(scene, true, trackUnit, "reward");
                if (_fallbackLayer == layer) _fallbackLayer = null;
                if (layer) UnityEngine.Object.Destroy(layer.gameObject);
                GrantAdTask();
                SafeInvoke(done, "Ads.FallbackDone:" + scene);
            });
        }
    }
}
