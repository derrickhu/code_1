using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Liangshan.Sim;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// 入口：空场景启动后自动挂上。负责镜头、主界面 ↔ 战斗切换。
    /// 命令行带 -shots &lt;目录&gt; 时进入自检模式：机器人自动打一局，在关键节点截图后退出。
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        /// <summary>游戏自己的镜头。编辑器里打开的场景可能自带 Main Camera，不能用 Camera.main。</summary>
        public static Camera Cam { get; private set; }

        Camera _cam;
        RectTransform _floatLayer;
        BattleView _battle;
        HomeScreen _home;
        Vector2Int _screen;
        string _shots;
        bool _auditMode;
        /// <summary>只截局外界面（调界面布局时用，几十秒跑完）。</summary>
        bool _metaOnly;
        int _autoSkill = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Game");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = false;
            DouyinBridge.Init();
            ParseArgs();
            PublishBridge.Init();
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Pal.Hex("1C2128");
            _cam.nearClipPlane = -50;
            _cam.farClipPlane = 50;
            _cam.depth = 100;
            camGo.AddComponent<AudioListener>();
            Cam = _cam;
            MuteForeignCameras();
            FitCamera();

            Ui.Init(transform);
            Tween.Init(gameObject);
            Sfx.Init(gameObject);
            _floatLayer = Ui.Rect(Ui.Root, "FloatLayer");
            _floatLayer.anchorMin = Vector2.zero;
            _floatLayer.anchorMax = Vector2.one;
            _floatLayer.offsetMin = _floatLayer.offsetMax = Vector2.zero;
            WorldFx.Create(transform, _floatLayer, _cam.transform);

            Profile.Load();
            WxProfile.EnsureLaunchScene();
            ArtPack.Init(gameObject);
            ArtPack.Ensure(HomeArt());
            Sfx.SyncFromSave(Profile.S);
            if (_shots != null) StartCoroutine(SelfCheck());
            else if (_auditMode) ShowHome();
            else if (Application.isBatchMode) ShowHome();
            else
            {
                CloudSync.Imported += OnCloudImported;
                // 工作室统一启动标准 v2.0：微信与 Unity 共用同一 1080×1920 合成底图与进度槽；
                // 首帧立刻落屏 Unity 统一 Loading 屏（微信端从 86% 接力），再揭微信原生封面实现 0 闪烁无缝衔接。
                if (LoadingScreen.InWeChat) LoadingScreen.SuppressAutoHide();
                var loading = LoadingScreen.Open(true);
                if (DouyinBridge.IsDouyin) LoadingScreen.HideWeChatCover();
                CloudSync.Startup(() => _cloudReady = true);
                StartCoroutine(FinishBoot(loading));
            }
        }

        bool _cloudReady;

        IEnumerator FinishBoot(LoadingScreen loading)
        {
            if (LoadingScreen.InWeChat)
            {
                yield return null;
                LoadingScreen.HideWeChatCover();
                Analytics.BootMilestone("loading_handoff");
            }
            float until = Time.realtimeSinceStartup + 6.5f;
            while (!_cloudReady && Time.realtimeSinceStartup < until) yield return null;
            if (loading != null) yield return loading.WaitMin();
            try
            {
                if (Meta.ShouldAutoStartFirstBattle(Profile.S))
                    StartLevel(1);
                else
                    ShowHome();
                Analytics.BootMilestone("home_ready");
            }
            catch (Exception e) { Debug.LogException(e); }
            if (LoadingScreen.InWeChat) WxProfile.InstallShare();
            if (loading != null)
            {
                loading.SetFill(1f, "开始游戏");
                loading.BringToFront();
                yield return new WaitForSecondsRealtime(0.10f);
                yield return loading.FadeOut();
            }
            if (LoadingScreen.InWeChat)
            {
                LoadingScreen.HideWeChatCover();
                yield return null;
                // 进游戏即按微信合规要求拉起官方隐私保护指引弹窗（已同意过的玩家微信静默秒过不打扰）；
                // 战斗首关自动进入时先暂停，等隐私弹窗关闭后恢复，避免玩家看弹窗期间受击。
                float prevScale = Time.timeScale;
                bool pausedForPrivacy = _battle != null && prevScale > 0f;
                if (pausedForPrivacy) Time.timeScale = 0f;
                yield return WxProfile.EnsurePrivacyRoutine(true, null);
                if (pausedForPrivacy && _battle != null) Time.timeScale = prevScale;
            }
        }

        void OnDestroy() => CloudSync.Imported -= OnCloudImported;

        /// <summary>局中被云端覆盖不打断，回首页时自然用新档。</summary>
        void OnCloudImported()
        {
            Sfx.SyncFromSave(Profile.S);
            if (_home) ShowHome(_home.Tab);
        }

        void ParseArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-shots") _shots = args[i + 1];
                if (args[i] == "-studio-audit") _auditMode = true;
                if (args[i] == "-safe-top" && float.TryParse(args[i + 1], out float st)) Ui.FakeSafeTopPx = st;
                if (args[i] == "-safe-bottom" && float.TryParse(args[i + 1], out float sb)) Ui.FakeSafeBottomPx = sb;
            }
            _metaOnly = Array.IndexOf(args, "-quickmeta") >= 0;
            if (_shots != null || _auditMode)
            {
                if (_shots != null) Directory.CreateDirectory(_shots);
                PlayerPrefs.DeleteAll();
                Profile.Volatile = true;
                Ads.Fast = true;
            }
        }

        void MuteForeignCameras()
        {
            foreach (var c in FindObjectsOfType<Camera>())
                if (c != _cam) c.enabled = false;
            foreach (var l in FindObjectsOfType<AudioListener>())
                if (l.gameObject != _cam.gameObject) l.enabled = false;
        }

        /// <summary>界面根节点让出底部横条后，战场跟着抬：世界 y = -9.6 对齐到横条上沿，横条里照常画战场。</summary>
        void FitCamera()
        {
            _screen = new Vector2Int(Screen.width, Screen.height);
            float lift = Ui.SafeBottomPixels;
            float area = Mathf.Max(1f, Screen.height - lift);
            float aspect = area / Mathf.Max(1f, Screen.width);
            float half = aspect > 16f / 9f ? 5.4f * aspect : 9.6f;
            float unitsPerPixel = 2f * half / area;
            _cam.orthographicSize = Screen.height * unitsPerPixel * 0.5f;
            var p = new Vector3(0, -9.6f - lift * unitsPerPixel + _cam.orthographicSize, -10);
            _cam.transform.localPosition = p;
            if (WorldFx.I) WorldFx.I.SetCamBase(p);
        }

        void Update()
        {
            if (_screen.x != Screen.width || _screen.y != Screen.height)
            {
                FitCamera();
                Ui.Fit();
                // 首页按 SafeTop 排版，屏幕一变（微信启动头几帧常见）就整页重搭。
                if (_home) ShowHome(_home.Tab);
            }
            if ((_tick -= Time.unscaledDeltaTime) <= 0)
            {
                _tick = 1f;
                int st = Profile.S.Stamina, day = Profile.S.Day;
                Profile.Tick();
                if (st != Profile.S.Stamina || day != Profile.S.Day) Profile.Save();
            }
        }

        float _tick;

        // ---------------- 流程 ----------------

        void Clear()
        {
            Ads.SyncCustomFloat(false);
            MuteForeignCameras();
            if (_battle) Destroy(_battle.gameObject);
            _battle = null;
            if (_home) Destroy(_home.gameObject);
            _home = null;
            if (WorldFx.I != null) WorldFx.I.ClearAll();
            Time.timeScale = 1f;
        }

        public HomeScreen Home => _home;
        public BattleView CurrentBattle => _battle;

        public void RefreshViewport()
        {
            FitCamera();
            Ui.Fit();
            if (_home) ShowHome(_home.Tab);
        }

        /// <summary>首通解锁的新乡亲：回到主页后全屏揭晓一次。</summary>
        HeroId? _pendingReveal;
        /// <summary>登录集中展示「巡村奖励」与「七日迎新登录礼」：每次启动会话各最多自动弹出一次，零叠窗。</summary>
        static bool _loginPatrolShown;
        static bool _loginWelcomeShown;

        public void ShowHome(int tab = 2)
        {
            Clear();
            _home = HomeScreen.Create(tab);
            PowerBanner.Attach(_floatLayer);
            Sfx.PlayMusic(Bgm.Menu);
            RankService.SubmitIfChanged();
            GameClubWatcher.EnsureBackgroundHook();
            if (_pendingReveal.HasValue && _autoSkill < 0)
            {
                var h = _pendingReveal.Value;
                var home = _home;
                Tween.Run(home, 0.35f, k => { }, () =>
                {
                    if (home && home == _home && home.Layer != null) MetaFx.HeroReveal(home.Layer, h);
                });
            }
            else if (!_loginWelcomeShown && _shots == null && !_auditMode && !Application.isBatchMode && _autoSkill < 0
                && (!Meta.InCoreGuide(Profile.S) || (Meta.DayNo(Profile.S, Profile.Today) >= 2 && (Profile.S.Cleared >= 1 || Profile.S.Battles >= 1)))
                && tab == HomeScreen.TabBattle && Meta.ShouldShowLoginGiftPopup(Profile.S, Profile.Today))
            {
                _loginWelcomeShown = true;
                var home = _home;
                Tween.Run(home, 0.25f, k => { }, () =>
                {
                    if (home && home == _home && home.Layer != null && !MetaUi.IsOpen(home.Layer, "login_welcome"))
                        MetaUi.LoginWelcome(home.Layer);
                });
            }
            else if (!_loginPatrolShown && _shots == null && !_auditMode && !Application.isBatchMode && _autoSkill < 0
                && !Meta.InCoreGuide(Profile.S)
                && tab == HomeScreen.TabBattle && Meta.ShouldShowLoginPatrol(Profile.S, Profile.Now))
            {
                _loginPatrolShown = true;
                var home = _home;
                Tween.Run(home, 0.25f, k => { }, () =>
                {
                    if (home && home == _home && home.Layer != null && !MetaUi.IsOpen(home.Layer, "idle"))
                        MetaUi.Idle(home.Layer);
                });
            }
            else if (_shots == null && !_auditMode && !Application.isBatchMode && _autoSkill < 0
                && !Meta.InCoreGuide(Profile.S)
                && tab == HomeScreen.TabBattle && Meta.ShouldShowTomorrowPreview(Profile.S, Profile.Today))
            {
                var home = _home;
                Tween.Run(home, 0.30f, k => { }, () =>
                {
                    if (home && home == _home && home.Layer != null && !MetaUi.IsOpen(home.Layer, "tomorrow_preview"))
                        MetaUi.TomorrowPreview(home.Layer);
                });
            }
            _pendingReveal = null;
            if (Profile.S.Cleared < Defs.LevelCount)
            {
                var next = BattleArt(Defs.Level(Mathf.Min(Profile.S.Selected, Profile.S.Cleared + 1)), Meta.Lineup(Profile.S));
                // 编辑器和 Mac 包图在本地，停在主界面时先装进内存，点开始挑战就不用再盖加载层。
                // 微信只预拉到缓存，进战斗再解码，避免主界面把一局的帧全堆在显存里。
#if UNITY_EDITOR || UNITY_STANDALONE
                ArtPack.Ensure(next);
#endif
                ArtPack.Prefetch(next);
            }
        }

        static List<string> HomeArt()
        {
            var list = new List<string>();
            foreach (var h in Meta.Lineup(Profile.S)) list.Add(Defs.Hero(h).Art);
            return list;
        }

        /// <summary>一局可能用到的图包：上阵乡亲、战场背景、这关会刷的兵和首领精英，外加首领召唤、力士背篓会带出来的兵。</summary>
        static List<string> BattleArt(LevelDef st, HeroId[] lineup)
        {
            var list = new List<string> { st.Bg };
            foreach (var h in lineup) list.Add(Defs.Hero(h).Art);
            void Add(EnemyKind k)
            {
                string a = Defs.Enemy(k).Art;
                if (!list.Contains(a)) list.Add(a);
            }
            Add(EnemyKind.Soldier);
            Add(EnemyKind.Cavalry);
            Add(EnemyKind.Diver);
            Add(EnemyKind.Berserker);
            if (st.BossWave > 0) Add(st.BossKind);
            foreach (var k in st.EliteKinds) Add(k);
            foreach (var t in st.Troops) Add(t.Kind);
            if (st.PorterWaves.Length > 0 || st.Mode == StageMode.Endless) Add(EnemyKind.Porter);
            if (st.Mode == StageMode.Endless)
                foreach (var bk in Defs.BossOrder) Add(bk);
            return list;
        }

        /// <summary>图包齐了再开始。编辑器里读盘是同步的，当场齐了就直接进，不闪启动封面。
        /// 微信第一次进某章要等 CDN 时，只盖一块纯色进度，不再复用启动大图。</summary>
        void WithArt(List<string> need, Action go)
        {
            if (ArtPack.Ready(need)) { go(); return; }
            bool sync = false;
            ArtPack.Ensure(need, () => sync = true);
            if (sync) { go(); return; }
            var loading = LoadingScreen.Open(false);
            loading.Follow(need);
            ArtPack.Ensure(need, () => StartCoroutine(FinishArt(loading, go)));
        }

        IEnumerator FinishArt(LoadingScreen loading, Action go)
        {
            if (loading)
            {
                loading.SetFill(1f);
                loading.BringToFront();
                yield return new WaitForSecondsRealtime(0.12f);
                yield return loading.FadeOut();
            }
            go();
        }

        public void StartLevel(int no, bool bonus2Star = false, bool gearTrial = false, bool waveLeap = false)
        {
            _bonus2Star = bonus2Star;
            _gearTrial = gearTrial;
            int targetNo = Mathf.Min(no, Profile.S.Cleared + 1);
            var st = Defs.Level(targetNo);
            if (waveLeap && Meta.CanWaveLeapMain(Profile.S, targetNo))
                st = st.WithStartWave(Meta.WaveLeapTarget);
            if (!Play(st)) { _bonus2Star = false; _gearTrial = false; }
        }

        bool _bonus2Star;
        bool _gearTrial;
        bool _guideLv2Debut;
        bool _spentStaminaThisRun;
        bool _escortRecordOnly;
        CoopAllySnapshot _coopAlly;

        public void StartDaily() => Play(Defs.DailyStage(Profile.S.Cleared, Profile.Today));

        public void StartEscort() => Play(Defs.EscortStage(Profile.S.Cleared));

        public void StartCoop(CoopAllySnapshot ally, bool waveLeap = false)
        {
            _coopAlly = ally;
            var st = Defs.CoopStage(Profile.S.Cleared, ally?.Name ?? "邻村老乡");
            if (waveLeap && Meta.CanWaveLeapCoop(Profile.S))
                st = st.WithStartWave(Meta.WaveLeapTarget);
            if (!Play(st)) _coopAlly = null;
        }

        public void StartEndless()
        {
            Meta.EnsureEndlessWeek(Profile.S, Profile.TodayCst);
            Play(Defs.EndlessStage(Meta.EndlessWeekOf(Profile.TodayCst)));
        }

        /// <summary>守村检查体力和次数：主线耗体力，训练场演武、外星补给与邻村驰援免体力。</summary>
        public bool Play(LevelDef st)
        {
            var s = Profile.S;
            bool auto = _autoSkill >= 0;
            int maxDaily = Meta.DailyTriesMax + s.AdDailyTries;
            int maxEscort = Meta.EscortTriesMax + s.AdEscortTries;
            if (st.Mode == StageMode.Daily && s.DailyTries >= maxDaily && !auto) { Ui.Toast("今日挑战次数已用完", 200); return false; }
            if (st.Mode == StageMode.Coop && Meta.CoopTriesLeft(s) <= 0 && !auto) { Ui.Toast("今日邻村驰援次数已用完", 200); return false; }
            if (st.Mode == StageMode.Endless)
            {
                Meta.EnsureEndlessWeek(s, Profile.TodayCst);
                if (Meta.EndlessTriesLeft(s) <= 0 && !auto) { Ui.Toast("今日无尽守卫次数已用完", 200); return false; }
            }
            if (st.Mode != StageMode.Coop) _coopAlly = null;
            bool freeFirstGuide = st.Mode == StageMode.Main && st.No == 1 && s.Cleared == 0 && s.Battles == 0 && s.GuideStage == Meta.GuideNone;
            bool needStamina = st.Mode == StageMode.Main && !freeFirstGuide;
            if (!auto && needStamina && !Meta.Spend(s, Cur.Stamina, Meta.BattleStamina))
            {
                if (_home) MetaUi.StaminaShop(_home.Layer);
                else
                {
                    Ui.Toast("体力不足", 200);
                    ShowHome();
                }
                return false;
            }
            _spentStaminaThisRun = !auto && needStamina;
            _escortRecordOnly = false;
            if (st.Mode == StageMode.Main && st.No >= 2 && s.GuideStage >= Meta.GuideTotemDone && s.GuideStage < Meta.GuideLoopDone)
            {
                s.GuideStage = Meta.GuideLoopDone;
                s.TutorialDone = 1;
                _guideLv2Debut = true;
                Analytics.GuideStep("guide_loop_complete_lv2", s.GuideStage);
            }
            if (st.Mode == StageMode.Main) GuideCtrl.OnEnterMainBattle(s);
            if (st.Mode == StageMode.Daily)
            {
                s.DailyTries++;
                if (!Meta.HasGuideFlag(s, Meta.GF_FortUnlock)) Meta.SetGuideFlag(s, Meta.GF_FortUnlock);
            }
            if (st.Mode == StageMode.Escort)
            {
                if (s.EscortTries < maxEscort) s.EscortTries++;
                else _escortRecordOnly = !auto;
                if (!Meta.HasGuideFlag(s, Meta.GF_EscortUnlock)) Meta.SetGuideFlag(s, Meta.GF_EscortUnlock);
            }
            if (st.Mode == StageMode.Coop)
            {
                if (!auto) s.CoopTries++;
            }
            if (st.Mode == StageMode.Endless)
            {
                if (!auto) s.EndlessTries++;
            }
            if (st.Mode == StageMode.Main) s.Selected = st.No;
            Profile.Save();
            Launch(st);
            return true;
        }

        /// <summary>反痛点：前 2 波且防线满血时允许无损撤退，100% 返还本局消耗的 5 点体力（每日最多保护 10 次）。</summary>
        public bool CanRefundStamina()
        {
            if (!_spentStaminaThisRun || _settled || _battle == null || _battle.B == null) return false;
            var b = _battle.B;
            if (b.Stage.Mode != StageMode.Main) return false;
            int safeWave = b.WaveLeaped ? b.Stage.StartWaveNo : 2;
            return b.Wave <= safeWave && b.Wall >= b.WallMax - 0.5f && Profile.S.FreeRetreats < 10;
        }

        public void QuitFromPause()
        {
            bool refund = CanRefundStamina();
            if (refund)
            {
                Profile.S.FreeRetreats++;
                Meta.Give(Profile.S, new Item(Cur.Stamina, Meta.BattleStamina));
                _spentStaminaThisRun = false;
                Profile.Save();
            }
            ShowHome();
            if (refund) Ui.Toast($"前2波无损撤退 · 已返还体力 +{Meta.BattleStamina}", 220);
        }

        /// <summary>重开本关：已经扣过体力，不再扣。</summary>
        public void Restart()
        {
            if (_battle != null && _battle.B != null)
                Analytics.LevelFail("restart", _battle.B.Wave, _battle.B.Kills);
            Launch(_stage);
        }

        LevelDef _stage;
        int _seed;
        bool _settled;
        Rewards _last;

        void Launch(LevelDef st)
        {
            Clear();
            _stage = st;
            _settled = false;
            var lo = Meta.BuildLoadout(Profile.S, null, _gearTrial);
            if (st.Mode == StageMode.Coop && _coopAlly != null)
            {
                Meta.ApplyCoopAllyLoadout(lo, Profile.S, _coopAlly);
            }
            var artLineup = lo.Lineup;
            if (lo.CoopAllyHeroes != null && lo.CoopAllyHeroes.Length > 0)
            {
                var merged = new List<HeroId>(lo.Lineup);
                foreach (var ah in lo.CoopAllyHeroes) if (!merged.Contains(ah)) merged.Add(ah);
                artLineup = merged.ToArray();
            }
            var need = BattleArt(st, artLineup);
            ArtPack.Keep(need);
            WithArt(need, () => Begin(st, lo));
        }

        void Begin(LevelDef st, Loadout lo)
        {
            var go = new GameObject("Battle");
            go.transform.SetParent(transform, false);
            _battle = go.AddComponent<BattleView>();
            bool tutorial = _autoSkill < 0 && Profile.S.TutorialDone == 0 && Profile.S.GuideStage < Meta.GuideBattleDone
                && st.Mode == StageMode.Main && st.No == 1;
            _seed = _autoSkill >= 0 ? 20261031 + _autoSkill : Environment.TickCount;
            _battle.Begin(_seed, st, lo, tutorial);
            if (st.Affix != null)
            {
                _battle.Hud?.Banner($"天时 · {st.Affix.Name}", st.Affix.Desc, Pal.Hex(st.Affix.GlowHex), "ic_flag", true);
            }
            if (_battle.B.WaveLeaped)
            {
                _battle.Hud?.QueueCoin(180);
                _battle.Hud?.Banner("极速波次跃迁 · 直冲第 3 波！", "开局金币 +180 · 起步主力已就位 · 极速畅刷！", Pal.Hex("1D9E6E"), "ic_flag", true);
            }
            if (_guideLv2Debut)
            {
                _guideLv2Debut = false;
                _battle.Hud?.Banner("新阵出击 · 战力飙升！", "检验史诗猛将华木匠、装备强化与神宠徽章的威力吧！", Pal.Gold, "ic_sword", true);
            }
            if (_gearTrial)
            {
                _gearTrial = false;
                Profile.S.AdGearTrial++;
                Profile.Save();
                _battle.Hud?.Banner("装备试穿已生效", "全身装备临时+1阶 · 金币+60 · 护盾+15%", Pal.Hex("D87B16"), "ic_temper", true);
            }
            if (_bonus2Star)
            {
                _bonus2Star = false;
                Profile.S.AdStart2Star++;
                Profile.Save();
                _battle.B.Coins += 80;
                _battle.B.Summon(true, 2);
                // 面板数字只在花钱时往下走，直接加的金币要当场拨上去。
                _battle.Hud.QueueCoin(80);
                _battle.Hud.Banner("援军已到", "一位乡亲以2星入场，金币 +80", Pal.Gold, "ic_star", true);
            }
            if (_autoSkill >= 0)
            {
                _battle.Auto = new Bot(_autoSkill);
                _battle.Speed = 2f;
            }
            else
            {
                // v1.0.12 P0-2：仅首关教学期锁 1.0×；教学完成后全关卡永久免费默认 1.5×（绝不在 L2 打回 1.0× 劝退），
                // 激活 2.0× 极速特权期间沿用玩家上次自选倍速（默认 2.0×）
                var s = Profile.S;
                bool inTut = _battle.Tutorial;
                bool boosted = !inTut && Meta.HasSpeedBoost(s, Profile.Today, Profile.Now);
                if (inTut)
                {
                    _battle.Speed = 1f;
                }
                else if (boosted)
                {
                    int pref = PlayerPrefs.GetInt("battle_spd", 2);
                    _battle.Speed = pref <= 0 ? 1f : pref == 1 ? 1.5f : 2f;
                }
                else
                {
                    int freePref = PlayerPrefs.GetInt("battle_spd_free", 1);
                    _battle.Speed = freePref <= 0 ? 1f : 1.5f;
                }
            }
            _floatLayer.SetAsFirstSibling();
            Sfx.PlayMusic(st.Mode == StageMode.Main && st.IsChapterBoss ? Bgm.Boss : Bgm.Battle);
            string mode = st.Mode == StageMode.Daily ? "daily" : st.Mode == StageMode.Escort ? "escort" : st.Mode == StageMode.Coop ? "coop" : st.Mode == StageMode.Endless ? "endless" : "main";
            Analytics.LevelStart(st.No, st.Title, mode);
        }

        Rewards Compute(Battle b, bool win)
        {
            if (b.Stage.Mode == StageMode.Escort && _escortRecordOnly) return new Rewards();
            if (b.Stage.Mode == StageMode.Endless)
            {
                var r = new Rewards();
                int w = b.EndlessClearedWaves;
                if (w > 0)
                {
                    r.Add(Cur.Copper, 800 + w * 260 + Math.Min(4000, b.Kills * 2));
                    r.Add(Cur.Iron, 6 + w * 2);
                    r.Add(Cur.ForgeStone, Math.Max(4, w * 2));
                    r.Add(Cur.Silk, 80 + w * 28);
                    if (w >= 10) r.Add(Cur.Meteor, Math.Min(8, w / 5));
                    if (w >= 15) r.Add(Cur.Refine, Math.Min(6, w / 5));
                }
                return r;
            }
            return Meta.BattleRewards(Profile.S, b.Stage, win, b.Wave, b.WallMax > 0 ? b.Wall / b.WallMax : 0, b.PortersKilled, new Rng(_seed ^ 0x5A5A));
        }

        public Rewards Preview(Battle b, bool win) => Compute(b, win);

        /// <summary>结算发奖：每局只发一次（失败后复活再赢，按赢算）。</summary>
        public Rewards Settle(Battle b, bool win)
        {
            if (_settled) return _last;
            _settled = true;
            if (b.Stage.Mode == StageMode.Endless)
            {
                if (b.EndlessClearedWaves > 0) Analytics.LevelClear(b.EndlessClearedWaves, b.Kills);
                else Analytics.LevelFail("endless_0", Math.Max(1, b.Wave), b.Kills);
                var es = Profile.S;
                var er = Meta.FinishEndless(es, Profile.TodayCst, b.EndlessClearedWaves, b.Kills, new Rng(_seed ^ 0x5A5A), out bool newRec);
                if (newRec) Ui.Toast($"刷新本周无尽纪录：守住第 {b.EndlessClearedWaves} 波！", 240);
                Meta.MarkSeen(es, b.Seen);
                Profile.Save();
                if (b.EndlessClearedWaves > 0) RankService.SubmitIfChanged();
                _last = er;
                return er;
            }
            if (win) Analytics.LevelClear(b.Wave, b.Kills);
            else Analytics.LevelFail("lose", b.Wave, b.Kills);
            var s = Profile.S;
            int prevPorters = s.BestEscortPorters;
            var r = Compute(b, win);
            Meta.Give(s, r);
            Meta.FinishMain(s, b.Stage, win, r, b.PortersKilled);
            if (b.Stage.Mode == StageMode.Coop && win) s.CoopClears++;
            if (b.Stage.Mode == StageMode.Escort && b.PortersKilled > prevPorters)
                Ui.Toast($"刷新外星补给最高纪录：{b.PortersKilled} 担！", 230);
            Meta.MarkSeen(s, b.Seen);
            Profile.Save();
            if (win || (b.Stage.Mode == StageMode.Escort && b.PortersKilled > 0))
                RankService.SubmitIfChanged();
            if (r.Unlock.HasValue && r.First) _pendingReveal = r.Unlock;
            _last = r;
            return r;
        }

        public void GiveAgain(Rewards r)
        {
            Meta.GiveDoubleBonus(Profile.S, r);
            Profile.Save();
        }

        // ---------------- 自检截图 ----------------

        bool _autoDone, _autoWon;

        public void OnAutoDone(bool won)
        {
            _autoDone = true;
            _autoWon = won;
        }

        void Shot(string name)
        {
            var path = Path.Combine(_shots, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[自检] 截图 " + path);
        }

        /// <summary>
        /// 走路自检：1 倍速，用一台特写相机跟住一个正在走的怪，每 3 帧拍一张共 16 张，
        /// 拼起来能直接看出两腿是否交替迈步、身体是不是在弹。
        /// </summary>
        IEnumerator WalkBurst(EnemyKind kind, string prefix)
        {
            Enemy target = null;
            foreach (var e in _battle.B.Enemies)
                if (e.Def.Kind == kind && !e.Attacking && e.Stun <= 0 && (target == null || e.Pos.Y > target.Pos.Y)) target = e;
            if (target == null) yield break;
            float keep = _battle.Speed;
            _battle.Speed = 1f;
            var cam = new GameObject("walkCam").AddComponent<Camera>();
            cam.CopyFrom(_cam);
            cam.depth = _cam.depth + 1;
            cam.orthographicSize = target.Def.Size * 1.6f;
            for (int i = 0; i < 16; i++)
            {
                for (int f = 0; f < 3; f++)
                {
                    var p = target.Pos.ToV();
                    cam.transform.position = new Vector3(p.x, p.y + target.Def.Size * 0.5f, -10);
                    yield return null;
                }
                Shot(prefix + i.ToString("00"));
            }
            yield return null;
            Destroy(cam.gameObject);
            _battle.Speed = keep;
        }

        IEnumerator WaitReal(float s)
        {
            float end = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>按真人路径操作一遍：点召唤、按引导拖拽合成、点强化选卡。指针走 BattleView 的输入代码。</summary>
        static PerkDef PerkNamed(HeroId hero, string name)
        {
            foreach (var p in Defs.Perks)
                if (p.Hero == hero && p.Name == name) return p;
            throw new System.InvalidOperationException(hero + " 没有强化「" + name + "」");
        }

        IEnumerator ManualPlay()
        {
            var v = _battle;
            v.B.Coins += 600;
            v.Hud.PressSummon();
            yield return WaitReal(0.5f);
            for (int i = 0; i < 8 && !v.FindMergePair(out _, out _); i++)
            {
                v.Hud.PressSummon();
                yield return WaitReal(0.25f);
            }
            yield return WaitReal(1.0f);
            Shot("02b_merge_guide");
            yield return WaitReal(0.3f);

            int a = -1, b = -1;
            for (int i = 0; i < v.B.Slots.Count && a < 0; i++)
                for (int j = 0; j < v.B.Slots.Count; j++)
                    if (v.B.CanMerge(i, j)) { a = i; b = j; break; }
            if (a < 0)
            {
                Debug.LogError("[自检] 没凑出可合成的一对");
                yield break;
            }
            var from = v.SlotWorld(a);
            var to = v.SlotWorld(b);
            var ptr = new BattleView.Pointer { Down = true, Held = true, World = from };
            v.FakePointer = () => ptr;
            yield return null;
            ptr.Down = false;
            float t0 = Time.realtimeSinceStartup;
            bool shot = false;
            while (Time.realtimeSinceStartup - t0 < 0.7f)
            {
                float k = (Time.realtimeSinceStartup - t0) / 0.7f;
                ptr.World = Vector2.Lerp(from, to, k) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 0.6f);
                if (!shot && k > 0.85f) { shot = true; Shot("02c_dragging"); }
                yield return null;
            }
            ptr.World = to;
            yield return null;
            int mergesBefore = v.MergesDone;
            ptr.Held = false;
            ptr.Up = true;
            yield return null;
            v.FakePointer = null;
            yield return WaitReal(0.35f);
            Shot("02d_merged");
            Debug.Log($"[自检] 拖拽合成 {(v.MergesDone > mergesBefore || v.B.Slots[b].Unit?.Star > 1 ? "成功" : "失败")}");
            yield return WaitReal(0.6f);
            Shot("02d2_book_guide");
            yield return WaitReal(0.3f);
            for (int i = 0; i < 8; i++)
            {
                if (v.B.Recruited >= Defs.EnhanceUnlockSummons || !v.B.HasEmptySlot()) break;
                v.Hud.PressSummon();
                yield return WaitReal(0.15f);
            }

            v.B.ShotChoices = new[]
            {
                PerkNamed(HeroId.ShiXiu, "快如闪电"),
                PerkNamed(HeroId.KongLiang, "千钧之力"),
                PerkNamed(HeroId.MaLing, "破冰追击"),
            };
            v.Hud.PressEnhance();
            yield return WaitReal(1.0f);
            Shot("02e_enhance_cards");
            v.Hud.ChooseCard(0);
            yield return WaitReal(1.2f);
            Shot("02f_after_pick");
            yield return WaitReal(0.3f);
            Slot info = null;
            foreach (var sl in v.B.Slots)
                if (sl.Unit != null && (info == null || sl.Unit.Star > info.Unit.Star)) info = sl;
            if (info != null)
            {
                v.Hud.SlotInfo(info);
                yield return WaitReal(0.5f);
                Shot("02i_unit_info");
                yield return WaitReal(0.2f);
                v.Hud.SlotInfo(info, 1);
                yield return WaitReal(0.3f);
                Shot("02j_unit_ult");
                yield return WaitReal(0.2f);
                v.Hud.CloseInfo();
            }
            v.Hud.LordInfo();
            yield return WaitReal(0.45f);
            Shot("02k_lord");
            yield return WaitReal(0.35f);
            v.Hud.CloseInfo();
            var who = v.B.Lineup[0];
            PerkDef plain = null, extra = null;
            foreach (var p in Defs.Perks)
            {
                if (p.Hero != who) continue;
                if (!p.Ult && !p.Star && plain == null) plain = p;
                else if (p.Ult) extra = p;
                else if (p.Star && extra == null) extra = p;
            }
            if (plain != null) v.B.Perks[plain.Id] = 1;
            if (extra != null) v.B.Perks[extra.Id] = 1;
            yield return null;
            v.Hud.OpenPerks(who);
            yield return WaitReal(0.45f);
            Shot("02l_perks");
            yield return WaitReal(0.35f);
            v.Hud.ClosePerk();
            yield return WaitReal(0.3f);
            v.Hud.OpenPanel("stats");
            yield return WaitReal(1.0f);
            Shot("02g_stats");
            v.Hud.ClosePanel();
            yield return WaitReal(0.3f);
            v.Hud.OpenPanel("pause");
            yield return WaitReal(0.6f);
            Shot("02h_pause");
            v.Hud.ClosePanel();
            yield return WaitReal(0.3f);
        }

        void CloseModals()
        {
            if (_home == null) return;
            for (int i = _home.Layer.childCount - 1; i >= 0; i--) DestroyImmediate(_home.Layer.GetChild(i).gameObject);
        }

        /// <summary>截图在帧末才落盘：截完等一下再动界面，免得拍到下一步的半成品。</summary>
        IEnumerator Snap(string name)
        {
            Shot(name);
            yield return WaitReal(0.15f);
        }

        IEnumerator ModalShot(Action open, string name)
        {
            CloseModals();
            open();
            yield return WaitReal(0.9f);
            yield return Snap(name);
        }

        /// <summary>局外各界面截图：先把存档推到“玩了一阵子”的样子。</summary>
        IEnumerator MetaShots()
        {
            _autoSkill = -1;
            var s = Meta.ExpectedSave(12);
            s.Cleared = 11;
            s.Selected = 12;
            for (int i = 0; i < 11; i++)
            {
                s.Stars[i] = i % 4 == 0 ? 2 : 3;
                s.LevelChest[i] = i % 4 == 0 ? 3 : 7;
            }
            s.Pages = 140;
            s.Tomes = 4;
            s.Silk = 2600;
            s.Meteor = 5;
            s.GearBoxes = 3;
            s.RefineStones = 16;
            s.Hammers = 9;
            s.CloakLv = 2;
            Meta.SetWish(s, HeroId.HuaRong);
            var tRng = new Rng(2026);
            s.Totems.Clear();
            var tEpic = Meta.RollTotem(s, 2, tRng, 1);
            tEpic.Beast = 1; tEpic.Kind = 2; // 玄熊徽章·凤翅盔：对前三波怪物增伤
            var tLeg = Meta.RollTotem(s, 3, tRng, 1);
            tLeg.Beast = 5; tLeg.Kind = 8; // 麒麟徽章·凤翅盔：战士职业伤害
            Meta.ToggleInlayTotem(s, tEpic.Id);
            Meta.ToggleInlayTotem(s, tLeg.Id);
            for (int ti = 0; ti < 11; ti++)
            {
                var td = Meta.RollTotem(s, ti < 2 ? 3 : ti < 7 ? 2 : 1, tRng, ti % 6);
                if (ti < 4) Meta.ToggleInlayTotem(s, td.Id);
            }
            s.PageLv = 4;
            s.TomeNodes = 1;
            s.FlagLv = 3;
            s.FlagAffix[0] = 0 * 4 + 2 + 1;
            s.FlagAffix[1] = 7 * 4 + 1 + 1;
            s.FlagLock = 1;
            s.EquipQ[0] = 2;
            s.EquipQ[3] = 1;
            s.EquipQ[5] = 3;
            s.Meals = 1;
            s.HeroLv[(int)HeroId.ZhangQing] = 3;
            s.HeroLv[(int)HeroId.WuYong] = 2;
            s.HeroLv[(int)HeroId.WuSong] = 4;
            s.Lineup[3] = (int)HeroId.WuSong;
            foreach (var h in new[] { HeroId.HuSanniang, HeroId.QinMing, HeroId.AnDaoquan, HeroId.ShiXiu, HeroId.ZhuWu, HeroId.SunErniang, HeroId.ShiQian, HeroId.XieZhen })
                s.HeroLv[(int)h] = Mathf.Max(1, s.HeroLv[(int)h]);
            s.Shards[(int)Meta.Starters[0]] = 30;
            s.Shards[(int)Meta.Starters[2]] = 5;
            s.Tokens = 14;
            s.Ingots = 860;
            s.Copper = 26000;
            s.Iron = 120;
            s.Stamina = 37;
            s.StaminaAt = Profile.Now - 100;
            s.IdleAt = Profile.Now - 3 * 3600 - 1200;
            s.Seen[(int)EnemyKind.Soldier] = 2;
            s.Seen[(int)EnemyKind.Shield] = 1;
            s.Seen[(int)EnemyKind.Cavalry] = 1;
            s.Seen[(int)EnemyKind.Porter] = 2;
            s.Seen[(int)EnemyKind.Hawk] = 1;
            s.Task[(int)Act.Login] = 1;
            s.Task[(int)Act.Battle] = 7;
            s.Task[(int)Act.Win] = 5;
            s.Task[(int)Act.Stamina] = 35;
            s.Task[(int)Act.Ad] = 1;
            s.TaskClaimed = 1 | 2 | 16;
            s.SignDays = 2;
            s.SignDay = Profile.Today - 1;
            s.Day = Profile.Today;
            s.Born = Profile.Today - 2 + 1;
            s.Life[(int)Act.Battle] = 30;
            s.Life[(int)Act.Win] = 22;
            s.Life[(int)Act.HeroUp] = 12;
            s.Life[(int)Act.Forge] = 14;
            s.Life[(int)Act.Stamina] = 160;
            s.Talent = Mathf.Max(s.Talent, 12);
            s.Pulls = 28;
            s.SevenGot = 1 | 2 | 4 | 8 | 32;
            s.SevenBox = 0;
            s.SprintRound = Meta.SprintRoundOf(s, Profile.Today) + 1;
            s.SprintAct[(int)Act.Recruit] = 24;
            s.SprintAct[(int)Act.Battle] = 17;
            s.SprintAct[(int)Act.Stamina] = 90;
            s.SprintTier = 1;
            Profile.Use(s);
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(1.5f);
            yield return Snap("13_home_ch2");
            yield return ModalShot(() => MetaUi.SignIn(_home.Layer), "14_sign");
            yield return ModalShot(() => MetaUi.Tasks(_home.Layer), "15_tasks");
            yield return ModalShot(() => MetaUi.Seven(_home.Layer), "15b_seven");
            yield return ModalShot(() => MetaUi.Seven(_home.Layer, 5), "15c_seven_locked");
            yield return ModalShot(() => MetaUi.Sprint(_home.Layer), "15d_sprint");
            yield return ModalShot(() => MetaUi.Sprint(_home.Layer, 1), "15e_sprint_tasks");
            yield return ModalShot(() => MetaUi.Welfare(_home.Layer), "15f_welfare");
            yield return ModalShot(() => MetaUi.Idle(_home.Layer), "16_idle");
            yield return ModalShot(() => MetaUi.Codex(_home.Layer), "17_codex");
            yield return ModalShot(() => MetaUi.Daily(_home.Layer), "18_daily");
            yield return ModalShot(() => MetaUi.Escort(_home.Layer), "18b_escort");
            yield return ModalShot(() => MetaUi.StaminaShop(_home.Layer), "18c_stamina");
            yield return ModalShot(() => MetaUi.Chest(_home.Layer, 1, 2), "18d_chest");
            var chest2 = _home.transform.Find("page/body/chests/chest2");
            if (chest2)
            {
                yield return ModalShot(() => MetaUi.LevelChestCard(_home.Layer, 15, 2, chest2), "18e_chest_card");
                yield return ModalShot(() =>
                {
                    MetaUi.LevelChestCard(_home.Layer, 15, 2, chest2);
                    var tile = _home.Layer.Find("pop_chest/card/item");
                    MetaUi.ItemTip(_home.Layer, new Item(Cur.Tome, 3), tile ? tile : chest2);
                }, "18f_item_tip");
            }
            yield return ModalShot(() => MetaUi.LevelList(_home.Layer), "18g_levels");
            yield return ModalShot(() => MetaUi.Meals(_home.Layer), "18h_meals");
            yield return ModalShot(() => MetaUi.ChapterChests(_home.Layer, 2), "18i_chapter_chests");
            CloseModals();
            s.Selected = 11;
            Profile.Save();
            yield return WaitReal(0.8f);
            yield return Snap("13b_home_sweep");
            s.Selected = 12;
            Profile.Save();
            yield return WaitReal(0.5f);
            _home.SetTab(HomeScreen.TabHero);
            yield return WaitReal(1.0f);
            yield return Snap("19_heroes");
            yield return ModalShot(() => MetaUi.HeroDetail(_home.Layer, HeroId.HuaRong), "20_hero_detail");
            yield return ModalShot(() => MetaUi.HeroDetail(_home.Layer, HeroId.KongLiang), "20a_hero_kongliang");
            yield return ModalShot(() => MetaUi.HeroDetail(_home.Layer, HeroId.LinChong), "20b_hero_locked");
            yield return ModalShot(() => MetaUi.HeroDetail(_home.Layer, HeroId.HuSanniang), "20c_hero_control");
            yield return ModalShot(() => MetaUi.HeroDetail(_home.Layer, Meta.Starters[0]), "20d_hero_starter");
            yield return ModalShot(() => MetaUi.GetPaths(_home.Layer, Meta.Starters[1]), "20e_getpaths");
            CloseModals();
            _home.BeginSwap(HeroId.ZhangQing);
            yield return WaitReal(0.8f);
            yield return Snap("20f_swap");
            _home.SetTab(HomeScreen.TabBattle);
            _home.SetTab(HomeScreen.TabHero);
            var lh = Meta.Starters[0];
            MetaFx.LevelUp(_home.Layer, new MetaFx.LevelUpInfo { Hero = lh, NewLv = 5, OldPower = Meta.HeroPowerAt(lh, 4), NewPower = Meta.HeroPowerAt(lh, 5), OldCritDmg = 1.6f, NewCritDmg = 1.61f }, null);
            yield return WaitReal(1.4f);
            yield return Snap("20g_levelup");
            yield return WaitReal(2.2f);
            yield return Snap("20h_perma");
            CloseModals();
            MetaUi.HeroDetail(_home.Layer, HeroId.GongSun);
            MetaFx.Perma(_home.Layer, HeroId.GongSun, 1);
            yield return WaitReal(0.75f);
            yield return Snap("20h2_perma_gongsun");
            CloseModals();
            MetaFx.Perma(_home.Layer, HeroId.GongSun, 4);
            yield return WaitReal(0.75f);
            yield return Snap("20h3_perma_lv20");
            CloseModals();
            MetaFx.HeroReveal(_home.Layer, HeroId.HuaRong);
            yield return WaitReal(1.6f);
            yield return Snap("20i_reveal");
            CloseModals();
            _home.SetTab(HomeScreen.TabForge);
            yield return WaitReal(1.0f);
            yield return Snap("21_forge");
            if (s.Totems.Count > 0)
            {
                int firstId = s.Totems[0].Id;
                yield return ModalShot(() => MetaUi.TotemDetail(_home.Layer, firstId), "21b_totem_detail");
            }
            CloseModals();
            _home.SetForgeSubTab(2);
            yield return WaitReal(0.8f);
            yield return Snap("21c_forge_materials");
            var firstMat = _home.transform.Find("page/body/drawer/matView/content/item");
            yield return ModalShot(() => MetaUi.ItemTip(_home.Layer, new Item(Cur.Refine, s.RefineStones), firstMat), "21d_refine_tip");
            CloseModals();
            _home.SetForgeSubTab(1);
            yield return WaitReal(0.6f);
            yield return Snap("21f_forge_equips");
            yield return ModalShot(() => MetaUi.EquipSheet(_home.Layer, 0), "21g_equip_sheet");
            yield return ModalShot(() => MetaUi.Cloak(_home.Layer), "21e_cloak");
            yield return ModalShot(() => MetaUi.ForgeSlot(_home.Layer, 0), "22_forge_slot");
            yield return ModalShot(() => MetaUi.ForgeSlot(_home.Layer, 0, null, true), "22a_forge_wash");
            yield return ModalShot(() => MetaUi.TalentTree(_home.Layer), "22b_talent");
            yield return ModalShot(() => MetaUi.Tome(_home.Layer), "22c_tome");
            yield return ModalShot(() => MetaUi.Flag(_home.Layer), "22d_flag");
            yield return ModalShot(() => MetaUi.GearBox(_home.Layer), "22e_gearbox");
            CloseModals();
            _home.SetTab(HomeScreen.TabFort);
            yield return WaitReal(1.0f);
            yield return Snap("23_fort");
            _home.SetTab(HomeScreen.TabShop);
            yield return WaitReal(1.0f);
            yield return Snap("24_shop");
            yield return ModalShot(() => MetaUi.WishPicker(_home.Layer), "24a_wish_picker");
            CloseModals();
            _home.SetShopSubTab(1);
            yield return WaitReal(0.8f);
            yield return Snap("24c_shop_totem");
            _home.SetShopSubTab(0);
            s.SkipRecruitAnim = 0;
            s.Tokens = Mathf.Max(s.Tokens, 20);
            float tRec0 = Time.realtimeSinceStartup;
            _home.DoRecruit(10, false);
            yield return WaitReal(0.52f);
            yield return Snap("24a_recruit_omen");
            for (float t = 0f; t < 15f && !GameObject.Find("sealFlat") && !GameObject.Find("fx_recruit_sum"); t += 0.08f)
                yield return WaitReal(0.08f);
            yield return WaitReal(0.18f);
            yield return Snap("24b_recruit10");
            for (float t = 0f; t < 4f && GameObject.Find("sealFlat") && !GameObject.Find("fx_recruit_sum"); t += 0.08f)
                yield return WaitReal(0.08f);
            yield return WaitReal(0.28f);
            yield return Snap("24e_recruit_mid");
            // 不点屏、不跳过，完整自动跑完 10 连，限时内必须进入累计获得大屏
            for (float t = 0f; t < 25f && !GameObject.Find("fx_recruit_sum"); t += 0.25f)
                yield return WaitReal(0.25f);
            float recDur = Time.realtimeSinceStartup - tRec0;
            Debug.Log($"[selfcheck] recruit10 total duration = {recDur:F2}s");
            if (!GameObject.Find("fx_recruit_sum")) Debug.LogError("[selfcheck] recruit stage never reached summary");
            yield return WaitReal(1.5f);
            yield return Snap("24d_recruit_sum");
            CloseModals();

            // 验证单点招募抽出传说（即使勾选了「跳过动画」也必触发全屏天罡封神大戏！）
            s.SkipRecruitAnim = 1;
            s.Cleared = Mathf.Max(s.Cleared, Meta.OrangeOpen);
            s.Pity = Meta.OrangePity;
            s.Tokens = Mathf.Max(s.Tokens, 5);
            _home.DoRecruit(1, false);
            yield return WaitReal(0.55f);
            yield return Snap("24f_single_legend_omen");
            yield return WaitReal(1.65f);
            yield return Snap("24g_single_legend_reveal");
            s.SkipRecruitAnim = 0;
            CloseModals();
        }

        /// <summary>v1.1.0 旗舰视觉验收快拍：覆盖新宋风水墨单抽(传说/史诗引导)、全屏2×5漆金牌阵(卡背+结算)、2.5倍巡村收益与干净主城。</summary>
        IEnumerator V110QaShots()
        {
            _autoSkill = -1;
            var s = Meta.ExpectedSave(12);
            s.Cleared = 11;
            s.Selected = 12;
            s.Day = Profile.Today;
            s.Tokens = 25;
            s.ShareHeroDay = 0;
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            s.GuideFlags = 0xFF;
            s.IdleAt = Profile.Now - 6 * 3600;
            Profile.Use(s);
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.9f);

            // 1) 主城清爽态基线校验
            yield return Snap("v110_06_home_clean");

            // 2) 新版离线巡村奖励（6小时满溢 + 2.5倍暴击领取 + 1倍普通领取零逼氪并行）
            MetaUi.Idle(_home.Layer);
            yield return WaitReal(0.65f);
            yield return Snap("v110_05_idle_patrol_25x");
            CloseModals();
            yield return WaitReal(0.25f);

            // 3) 新版单抽传说大特写（孙电工 · 宋风水墨金箔卷轴 + 炫耀欧气领50星钻）
            s.HeroLv[(int)HeroId.GongSun] = 1;
            s.Shards[(int)HeroId.GongSun] = 4;
            Profile.Use(s);
            MetaUi.ShowSingleRecruitForQa(_home.Layer, new Pull { Hero = HeroId.GongSun, New = true, Shards = 0 });
            yield return WaitReal(0.55f);
            yield return Snap("v110_01_single_legend");
            CloseModals();
            yield return WaitReal(0.25f);

            // 4) 新版十连牌阵：Act III 全屏 2×5 玄漆盘金卡背 + 高品光缝预告态
            var demoTen = new List<Pull>
            {
                new Pull { Hero = HeroId.GongSun, New = true, Shards = 0 },
                new Pull { Hero = HeroId.HuaRong, New = false, Shards = 8 },
                new Pull { Hero = HeroId.WuSong, New = true, Shards = 0 },
                new Pull { Hero = HeroId.LingZhen, New = false, Shards = 8 },
                new Pull { Hero = HeroId.ShiXiu, New = false, Shards = 4 },
                new Pull { Hero = HeroId.XieZhen, New = false, Shards = 4 },
                new Pull { Hero = HeroId.XieBao, New = false, Shards = 4 },
                new Pull { Hero = HeroId.KongLiang, New = false, Shards = 4 },
                new Pull { Hero = HeroId.TangLong, New = false, Shards = 4 },
                new Pull { Hero = HeroId.RuanXiaoqi, New = false, Shards = 4 },
            };
            MetaUi.ShowTenPullBacksForQa(_home.Layer, demoTen);
            yield return WaitReal(0.65f);
            yield return Snap("v110_03_tenpull_backs");
            CloseModals();
            yield return WaitReal(0.25f);

            // 5) 新版十连庆典大屏：全屏 2×5 四阶宋风漆器大立绘 + 炫耀欧气领50星钻
            MetaUi.ShowTenPullSummaryForQa(_home.Layer, demoTen);
            yield return WaitReal(0.65f);
            yield return Snap("v110_04_tenpull_summary");
            CloseModals();
            yield return WaitReal(0.25f);

            // 5b) 非传说史诗十连 Act II 紫电破云高潮定格 + Act IV 翻牌星芒斩光爆定格（证明非传说十连同样满血燃炸！）
            var demoEpicTen = new List<Pull>
            {
                new Pull { Hero = HeroId.WuSong, New = true, Shards = 0 },
                new Pull { Hero = HeroId.HuaRong, New = false, Shards = 8 },
                new Pull { Hero = HeroId.LingZhen, New = true, Shards = 0 },
                new Pull { Hero = HeroId.ShiXiu, New = false, Shards = 4 },
                new Pull { Hero = HeroId.XieZhen, New = false, Shards = 4 },
                new Pull { Hero = HeroId.XieBao, New = false, Shards = 4 },
                new Pull { Hero = HeroId.KongLiang, New = false, Shards = 4 },
                new Pull { Hero = HeroId.TangLong, New = false, Shards = 4 },
                new Pull { Hero = HeroId.RuanXiaoqi, New = false, Shards = 4 },
                new Pull { Hero = HeroId.ShiQian, New = false, Shards = 4 },
            };
            MetaUi.ShowTenPullClimaxForQa(_home.Layer, demoEpicTen);
            yield return WaitReal(0.55f);
            yield return Snap("v110_07_tenpull_epic_climax");
            CloseModals();
            yield return WaitReal(0.20f);

            // 5c) 传说十连 Act II 紫极生金天罡逆袭高潮定格
            MetaUi.ShowTenPullClimaxForQa(_home.Layer, demoTen);
            yield return WaitReal(0.55f);
            yield return Snap("v110_08_tenpull_legend_climax");
            CloseModals();
            yield return WaitReal(0.20f);

            // 5d) 非传说史诗十连 Act IV 翻牌光爆进行态（全品阶光爆 + 史诗星芒斩 + 高品紫缝卡背悬念）
            MetaUi.ShowTenPullMidFlipForQa(_home.Layer, demoEpicTen);
            yield return WaitReal(0.55f);
            yield return Snap("v110_09_tenpull_epic_board");
            CloseModals();
            yield return WaitReal(0.20f);

            // 6) 新手 L1 通关首抽史诗华木匠：宋风画卷 + 一键上阵升级
            var sGuide = Meta.NewSave(Profile.Now);
            sGuide.Day = Profile.Today;
            sGuide.Cleared = 1;
            sGuide.Selected = 1;
            sGuide.Tokens = 3;
            sGuide.Copper = 5000;
            sGuide.HeroLv[(int)HeroId.HuaRong] = 1;
            sGuide.Shards[(int)HeroId.HuaRong] = 10;
            sGuide.GuideStage = Meta.GuideRecruitDone;
            sGuide.TutorialDone = 1;
            Profile.Use(sGuide);
            ShowHome(HomeScreen.TabShop);
            yield return WaitReal(0.45f);
            MetaUi.ShowSingleRecruitForQa(_home.Layer, new Pull { Hero = HeroId.HuaRong, New = true, Shards = 0 });
            yield return WaitReal(0.55f);
            yield return Snap("v110_02_single_epic_guide");
            CloseModals();
            yield return WaitReal(0.25f);
        }

        /// <summary>v1.0.8 核心 Feature 视觉验收快拍：覆盖福利观影豪礼、华木匠一键上阵、第2关倍速轻引导、极速确认卡与通L2清爽主城。</summary>
        IEnumerator FeatureQaShots()
        {
            _autoSkill = -1;

            // 1) 每日福利（与旧版 15f_welfare 1:1 对照：0 次观影、免费份可领态）
            var s0 = Meta.ExpectedSave(12);
            s0.Cleared = 11;
            s0.Selected = 12;
            s0.Day = Profile.Today;
            s0.WelfareDay = 0;
            s0.AdWelfareDay = 0;
            s0.Task[(int)Act.Ad] = 0;
            s0.AdBox = 0;
            Profile.Use(s0);
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(1.0f);
            yield return ModalShot(() => MetaUi.Welfare(_home.Layer), "qa_01_welfare_fresh");

            // 2) 每日福利（活跃态：今日免费份已领、已看 3 次视频、1 次箱已领、3 次装备宝箱发光可领！）
            s0.WelfareDay = Profile.Today + 1;
            s0.Task[(int)Act.Ad] = 3;
            s0.AdBox = 1 << 0;
            Profile.Use(s0);
            yield return ModalShot(() => MetaUi.Welfare(_home.Layer), "qa_02_welfare_claimable");
            CloseModals();

            // 2b) v1.0.9 微信下拉复访礼（引导态 vs 下拉激活可领态 + 3 底页签）
            s0.RevisitDay = 0;
            s0.RevisitCount = 0;
            WxProfile.QaForceRevisitScene = 1005;
            Profile.Use(s0);
            yield return ModalShot(() => MetaUi.RevisitGift(_home.Layer), "qa_09_revisit_guide");
            WxProfile.QaForceRevisitScene = 1089;
            yield return ModalShot(() => MetaUi.RevisitGift(_home.Layer), "qa_10_revisit_claimable");
            WxProfile.QaForceRevisitScene = -1;
            CloseModals();

            // 2c) v1.0.12 明日登录大奖预告卡（首日通第 2 关回城奢华展示卡：次日登录直领史诗武教练+5大喇叭券+100星钻）
            s0.TomorrowPreviewDay = 0;
            Profile.Use(s0);
            yield return ModalShot(() => MetaUi.TomorrowPreview(_home.Layer), "qa_11_tomorrow_preview");
            CloseModals();

            // 2c2) v1.0.12 幸福村七日迎新登录礼（首日 10 大喇叭券十连 / 次日免费直领史诗武教练 / 七日豪礼内置迎新登录礼）
            var sWel = Meta.ExpectedSave(2);
            sWel.Day = Profile.Today;
            sWel.Born = Profile.Today;
            sWel.Cleared = 2;
            sWel.LoginGiftBits = 0;
            sWel.GuideFlags = 0xFF;
            sWel.GuideStage = Meta.GuideLoopDone;
            sWel.TutorialDone = 1;
            Profile.Use(sWel);
            yield return ModalShot(() => MetaUi.LoginWelcome(_home.Layer, 1), "qa_13_login_welcome_d1");
            sWel.Born = Profile.Today - 1;
            sWel.LoginGiftBits = 1; // Day 1 已领，Day 2 武教练可领
            Profile.Use(sWel);
            yield return ModalShot(() => MetaUi.LoginWelcome(_home.Layer, 2), "qa_14_login_welcome_d2");
            yield return ModalShot(() => MetaUi.Seven(_home.Layer, 2), "qa_15_seven_with_login");
            CloseModals();
            Profile.Use(s0);

            // 2d) v1.0.9 补充体力 3 行裂变布局（看视频领 + 邀好友助阵分享领 + 星钻换体力）
            s0.Stamina = 25;
            s0.AdStamina = 0;
            s0.ShareStamina = 0;
            s0.ShopStamina = 0;
            Profile.Use(s0);
            yield return ModalShot(() => MetaUi.StaminaShop(_home.Layer), "qa_07_stamina_3row");
            CloseModals();

            // 2e) v1.0.9 装备页广告明示与防叠字修复（0 存箱态：看视频(2) + 汤隆打铁 看视频 2/2 + 0 推销红点）
            s0.GearBoxes = 0;
            s0.AdGearBox = 0;
            s0.AdSmithCraft = 0;
            s0.GuideFlags = 0xFF;
            s0.GuideStage = Meta.GuideLoopDone;
            s0.TutorialDone = 1;
            Profile.Use(s0);
            ShowHome(HomeScreen.TabForge);
            yield return WaitReal(0.5f);
            _home.SetForgeSubTab(1);
            yield return WaitReal(0.6f);
            yield return Snap("qa_08_forge_equips_clean");

            // 2f) v1.0.9 史诗/传说单抽揭晓屏体面「炫耀战绩 · 领 50 星钻」裂变横牌
            s0.SkipRecruitAnim = 1;
            s0.Cleared = Mathf.Max(s0.Cleared, Meta.OrangeOpen);
            s0.Pity = Meta.OrangePity;
            s0.Tokens = Mathf.Max(s0.Tokens, 5);
            s0.ShareHeroDay = 0;
            Profile.Use(s0);
            ShowHome(HomeScreen.TabShop);
            yield return WaitReal(0.45f);
            _home.DoRecruit(1, false);
            yield return WaitReal(2.25f);
            yield return Snap("qa_12_recruit_brag_share");
            s0.SkipRecruitAnim = 0;
            CloseModals();

            // 3) 新手 L1 通关首抽史诗华木匠：新版「一键上阵升级」高质感揭晓屏（10 步压到 4 步）
            var sGuide = Meta.NewSave(Profile.Now);
            sGuide.Day = Profile.Today;
            sGuide.Cleared = 1;
            sGuide.Selected = 1;
            sGuide.Tokens = 3;
            sGuide.Copper = 5000;
            sGuide.GuideStage = Meta.GuideBattleDone;
            sGuide.TutorialDone = 1;
            Profile.Use(sGuide);
            ShowHome(HomeScreen.TabShop);
            yield return WaitReal(0.6f);
            var pulls = Meta.Recruit(sGuide, 1, new Rng(77));
            Meta.SyncGuideProgress(sGuide);
            Profile.Save();
            MetaUi.RecruitResult(_home.Layer, pulls);
            yield return WaitReal(2.2f);
            yield return Snap("qa_03_l1_quick_deploy");
            CloseModals();

            // 4) 通第 2 关回主城：仅柔和提示 1 个七日/日常软引导，零 13 步海啸轰炸
            var sL2 = Meta.ExpectedSave(2);
            sL2.Day = Profile.Today;
            sL2.Cleared = 2;
            sL2.Selected = 3;
            sL2.GuideStage = Meta.GuideLoopDone;
            sL2.TutorialDone = 1;
            sL2.GuideFlags = 0;
            sL2.GearBoxes = 1;
            Profile.Use(sL2);
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(1.0f);
            yield return Snap("qa_04_home_after_l2_clean");

            // 5) v1.0.12 第 2 关永久免费 1.5× 无广告推销实机战斗 + 第 3 关起 2.0× 极速轻引导与确认卡
            var sBat = Meta.ExpectedSave(2);
            sBat.Day = Profile.Today;
            sBat.Cleared = 1;
            sBat.Selected = 2;
            sBat.GuideStage = Meta.GuideLoopDone;
            sBat.TutorialDone = 1;
            sBat.Task[(int)Act.Ad] = 1;
            sBat.AdBox = 1 << 0;
            sBat.AdSpeedDayCount = 0;
            sBat.Speed2Day = 0;
            sBat.SpeedBoostUntil = 0;
            Profile.Use(sBat);
            _autoSkill = -1;
            Play(Defs.Level(2));
            while (_battle == null) yield return null;
            _battle.B.Coins += 260;
            for (int i = 0; i < 4; i++)
            {
                _battle.Hud.PressSummon();
                yield return WaitReal(0.18f);
            }
            yield return WaitReal(2.2f);
            yield return Snap("qa_05a_l2_battle_clean");

            // 第 3 关：展示 2.0× 极速轻引导与更新后的确认卡（含「暂不需要，保持免费 1.5×」）
            sBat.Cleared = 2;
            sBat.Selected = 3;
            Profile.Use(sBat);
            Play(Defs.Level(3));
            while (_battle == null) yield return null;
            _battle.B.Coins += 260;
            for (int i = 0; i < 4; i++)
            {
                _battle.Hud.PressSummon();
                yield return WaitReal(0.18f);
            }
            yield return WaitReal(1.4f);
            _battle.Hud.ShowSpeedAdCoachForQa();
            yield return WaitReal(0.45f);
            yield return Snap("qa_05b_l2_speed_coach");
            _battle.Hud.OpenSpeedModalForQa();
            yield return WaitReal(0.55f);
            yield return Snap("qa_06_speed_unlock_modal");
            yield return WaitReal(0.2f);
        }

        /// <summary>Phase-1 发行裂变与口令兑换视觉验收快拍：覆盖设置页、胜利结算、战败结算（双分辨率）。</summary>
        IEnumerator PubPhase1QaShots()
        {
            _autoSkill = -1;
            var s = Meta.ExpectedSave(2);
            s.Day = Profile.Today;
            s.Cleared = 1;
            s.Selected = 2;
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            Profile.Use(s);

            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.8f);
            yield return ModalShot(() => MetaUi.Settings(_home.Layer), "pub_01_settings");
            yield return ModalShot(() => MetaUi.GiftCode(_home.Layer, null, "BILI04"), "pub_04_gift_code");
            CloseModals();
            var sampleRes = Meta.TryRedeemGiftCode(Profile.S, "BILI04");
            if (sampleRes.Ok)
            {
                MetaUi.ShowRewards(_home.Layer, sampleRes.Title, sampleRes.Rewards.Items);
                yield return WaitReal(1.35f);
                yield return Snap("pub_05_gift_redeemed");
            }
            CloseModals();

            // 胜利结算（第2关常规通关，非新手第1关引导态）
            Play(Defs.Level(2));
            while (_battle == null) yield return null;
            yield return WaitReal(0.4f);
            var bw = _battle.B;
            for (int i = 0; i < bw.Lineup.Length; i++)
                bw.DamageBy[(int)bw.Lineup[i]] = new[] { 9840f, 5420f, 3680f, 1920f }[i % 4];
            bw.LordDamage = 2150f;
            bw.ForceWin();
            while (_battle.Hud.ModalKind != "victory") yield return null;
            yield return WaitReal(1.2f);
            yield return Snap("pub_02_victory");

            // 战败结算（第2关防线失守）
            var sLose = Meta.ExpectedSave(2);
            sLose.Day = Profile.Today;
            sLose.Cleared = 1;
            sLose.Selected = 2;
            sLose.GuideStage = Meta.GuideLoopDone;
            sLose.TutorialDone = 1;
            Profile.Use(sLose);
            Play(Defs.Level(2));
            while (_battle == null) yield return null;
            yield return WaitReal(0.4f);
            var bl = _battle.B;
            for (int i = 0; i < bl.Lineup.Length; i++)
                bl.DamageBy[(int)bl.Lineup[i]] = new[] { 6240f, 3910f, 2450f, 1180f }[i % 4];
            bl.LordDamage = 1320f;
            bl.ForceLose();
            while (_battle.Hud.ModalKind != "defeat") yield return null;
            yield return WaitReal(1.2f);
            yield return Snap("pub_03_defeat");
            yield return WaitReal(0.2f);
        }

        /// <summary>后期关卡：按标准养成让机器人打一局，看新敌人、新首领和章节战场。</summary>
        IEnumerator AutoBattle(int level, string prefix)
        {
            var s = Meta.ExpectedSave(level);
            s.HeroLv[(int)HeroId.ZhangQing] = Mathf.Max(1, s.HeroLv[(int)HeroId.ZhangQing]);
            s.Lineup = level >= 40 ? new[] { 2, 6, 5, 7 } : new[] { 0, 2, 4, 1 };
            for (int h = 0; h < Defs.HeroCount; h++) if (Array.IndexOf(s.Lineup, h) >= 0) s.HeroLv[h] = Mathf.Max(s.HeroLv[h], s.HeroLv[0]);
            Profile.Use(s);
            _autoSkill = 2;
            Play(Defs.Level(level));
            while (_battle == null) yield return null;
            _battle.Speed = 3f;
            bool boss = false, elite = false;
            float last = 0;
            int n = 0, crowd = 14;
            while (true)
            {
                var b = _battle.B;
                var hud = _battle.Hud;
                if (hud.ModalKind == null && b.Wave >= 6)
                {
                    int alive = 0;
                    foreach (var e in b.Enemies) if (!e.Dead && e.Pos.Y < Layout.SpawnY - 0.5f) alive++;
                    if (alive >= crowd + 4) { crowd = alive; Shot($"{prefix}_crowd{alive}_w{b.Wave}"); }
                }
                if (!elite && hud.ModalKind == null)
                    foreach (var e in b.Enemies)
                        if (e.Def.Rank == EnemyRank.Elite && e.Pos.Y < 4f) { elite = true; Shot(prefix + "_elite"); break; }
                if (!boss && b.Wave == b.Stage.BossWave && b.WaveAge > 10f && hud.ModalKind == null) { boss = true; Shot(prefix + "_boss"); }
                if (b.Time - last > 40f && hud.ModalKind == null)
                {
                    last = b.Time;
                    Shot($"{prefix}_p{n++}");
                }
                if (b.Phase == Phase.Victory || b.Phase == Phase.Defeat)
                {
                    while (hud.ModalKind != "victory" && hud.ModalKind != "defeat") yield return null;
                    yield return WaitReal(1.4f);
                    Shot(prefix + "_" + (b.Phase == Phase.Victory ? "win" : "lose"));
                    Debug.Log($"[自检] 第{level}关 {b.Phase}，墙 {b.Wall:0}/{b.WallMax:0}，用时 {b.Time:0}s");
                    break;
                }
                yield return null;
            }
            _autoDone = false;
            yield return WaitReal(0.3f);
        }

        /// <summary>出招特效连拍：指定阵容 1 倍速打一会儿，连拍几十张看刀光、虚影、法阵、落砖。</summary>
        IEnumerator FxBurst(HeroId[] lineup, string prefix, bool meleeOnly = false)
        {
            var s = Meta.ExpectedSave(20);
            s.Lineup = Array.ConvertAll(lineup, h => (int)h);
            foreach (var h in lineup) s.HeroLv[(int)h] = Mathf.Max(s.HeroLv[(int)h], Mathf.Max(1, s.HeroLv[0]));
            Profile.Use(s);
            _autoSkill = 2;
            Play(Defs.Level(20));
            while (_battle == null) yield return null;
            _battle.B.Coins += 3000;
            _battle.Speed = 2f;
            while (_battle.B.Time < 55f) yield return null;
            _battle.Speed = 1f;
            if (meleeOnly)
                foreach (var sl in _battle.B.Slots)
                    if (sl.Unit != null && sl.Unit.Star < 3) sl.Unit.Star = 3;
            var cam = new GameObject("fxCam").AddComponent<Camera>();
            cam.CopyFrom(_cam);
            cam.depth = _cam.depth + 1;
            cam.orthographicSize = 2.6f;
            int n = 0;
            float end = Time.realtimeSinceStartup + 40f, next = 0f;
            while (n < 36 && Time.realtimeSinceStartup < end)
            {
                Sim.Shot pick = null;
                foreach (var sh in _battle.B.Shots)
                {
                    if (sh.T < 0 || sh.Kind == ShotKind.MiniBomb) continue;
                    if (meleeOnly && sh.Kind != ShotKind.Punch && sh.Kind != ShotKind.Spear && sh.Kind != ShotKind.Slam && sh.Kind != ShotKind.Qi) continue;
                    if (pick != null && pick.Kind == ShotKind.Qi && n % 2 == 0) continue;
                    if (pick == null || sh.Id % 7 == n % 7 || sh.Kind == ShotKind.Qi && n % 2 == 0) pick = sh;
                }
                if (_battle.Hud.ModalKind == null && pick != null && Time.realtimeSinceStartup >= next)
                {
                    var at = meleeOnly ? (pick.From.ToV() + pick.To.ToV()) * 0.5f + new Vector2(0, 0.5f)
                        : n % 3 == 2 ? pick.From.ToV() + new Vector2(0, 0.8f) : pick.To.ToV() + new Vector2(0, 0.5f);
                    cam.transform.position = new Vector3(at.x, at.y, -10);
                    for (int f = 0; f < (meleeOnly ? 3 : 1); f++)
                    {
                        yield return null;
                        yield return null;
                        Shot($"{prefix}_{n++:00}");
                    }
                    next = Time.realtimeSinceStartup + 0.12f;
                }
                yield return null;
            }
            Destroy(cam.gameObject);
        }

        /// <summary>v1.1.0 Sprint A 端到端实机视觉自检截图：设置4键、徽章改装二选一与吉运保底、连击+村长开场活剧+角楼天火、大招水墨横幅、智多星锦囊、L4职业阵营卡。</summary>
        IEnumerator SprintAQaShots()
        {
            Sfx.On = false;
            Sfx.Music = false;
            Sfx.VoiceOn = false;
            var s = Meta.ExpectedSave(6);
            s.Cleared = 5;
            s.Selected = 6;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            s.VoiceMuted = 0;
            s.LowPerf = 0;
            s.RefineStones = 18;
            s.TotemRefineLuck = Meta.TotemRefineLuckMax;
            s.Totems.Clear();
            var rng = new Rng(202611);
            var t1 = Meta.RollTotem(s, 3, rng, 0);
            t1.Beast = 0; t1.Kind = 2; // 玄熊徽章 · 前3波增伤
            var t2 = Meta.RollTotem(s, 3, rng, 0);
            t2.Beast = 5; t2.Kind = 8; // 麒麟徽章 · 战士增伤
            Meta.ToggleInlayTotem(s, t1.Id);
            s.HeroLv[(int)HeroId.HuaRong] = 6;
            s.HeroLv[(int)HeroId.WuSong] = 6;
            s.HeroLv[(int)HeroId.LingZhen] = 6;
            s.HeroLv[(int)HeroId.WuYong] = 5;
            s.Lineup = new[] { (int)HeroId.WuSong, (int)HeroId.HuaRong, (int)HeroId.LingZhen, (int)HeroId.WuYong };
            Profile.Use(s);

            // 1. 设置 2x2 面板（音乐 / 音效 / 武将语音 / 流畅省电）
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.65f);
            MetaUi.Settings(_home.Layer);
            yield return WaitReal(0.55f);
            yield return Snap("sa_01_settings");

            // 2. 徽章详情（15/15 吉运自选满格高亮）
            ShowHome(HomeScreen.TabForge);
            yield return WaitReal(0.55f);
            MetaUi.TotemDetail(_home.Layer, t1.Id);
            yield return WaitReal(0.55f);
            yield return Snap("sa_02_totem_detail");

            // 3. 徽章改装防坑「原词条 vs 新词条」二选一对照窗
            s.TotemRefineLuck = 11;
            MetaUi.TotemRefineCompare(_home.Layer, t1.Id, t1.Kind, 14);
            yield return WaitReal(0.55f);
            yield return Snap("sa_03_totem_compare");

            // 4. L3 实战爽感全景（36连斩·势如破竹 + 村长开局活剧气泡 + 右防线角楼「滚木天火·免费」主动钮）
            Play(Defs.Level(3));
            while (_battle == null) yield return null;
            var b = _battle.B;
            var hud = _battle.Hud;
            b.Wave = 3;
            b.Coins = 260;
            b.Recruited = 5;
            b.Combo = 36;
            b.ComboTier = 2;
            b.ComboT = 2.8f;
            b.ComboFrenzyT = 4.5f;
            b.BoonOffered = true;
            b.BoonPending = false;
            b.Slots[1].Unit = new Unit { Id = 9101, Hero = HeroId.HuaRong, Star = 2, Cd = 0.4f };
            b.Slots[3].Unit = new Unit { Id = 9102, Hero = HeroId.WuSong, Star = 3, Cd = 0.5f };
            b.Slots[5].Unit = new Unit { Id = 9103, Hero = HeroId.LingZhen, Star = 2, Cd = 0.6f };
            var sold = Defs.Enemy(EnemyKind.Soldier);
            var cav = Defs.Enemy(EnemyKind.Cavalry);
            b.Enemies.Clear();
            for (int i = 0; i < 8; i++)
                b.Enemies.Add(new Enemy { Id = 9200 + i, Def = i % 3 == 0 ? cav : sold, Hp = 5000, MaxHp = 5000, Pos = new V2(-2.0f + (i % 4) * 1.35f, 1.4f + (i / 4) * 1.6f) });
            yield return WaitReal(0.45f);
            hud.ShowLordShoutForQa();
            yield return WaitReal(0.35f);
            yield return Snap("sa_04_battle_juice");

            // 5. 0.35s 水墨鎏金英雄奥义/大招横幅演出
            hud.ShowCutInForQa(HeroId.WuSong, "景阳冈连环十八跌", "本 命 奥 义 觉 醒");
            yield return WaitReal(0.38f);
            yield return Snap("sa_05_ult_cutin");
            yield return WaitReal(1.25f);

            // 6. 第 3 波「智多星锦囊」局内随机天胡三选一
            hud.OpenBoonModalForQa();
            yield return WaitReal(0.55f);
            yield return Snap("sa_06_boon_modal");
            hud.ClosePanel();
            yield return WaitReal(0.30f);

            // 7. L4 职业通用阵营强化卡（翠玉鎏金「神射营·连珠箭阵」与专属卡同框）
            b.ShotChoices = new[]
            {
                Defs.Perk("gen_archer_1"),
                PerkNamed(HeroId.WuSong, "连环铁拳"),
                PerkNamed(HeroId.HuaRong, "连珠箭"),
            };
            b.Coins = 500;
            hud.PressEnhance();
            yield return WaitReal(0.65f);
            yield return Snap("sa_07_l4_camp_cards");
            yield return WaitReal(0.25f);
        }

        /// <summary>v1.2.0 Sprint B + 工作室高定雕金胶囊全套实机自检截图（双分辨 9:16 + 19.5:9）。</summary>
        IEnumerator SprintBQaShots()
        {
            Sfx.On = false;
            Sfx.Music = false;
            Sfx.VoiceOn = false;
            var s = Meta.ExpectedSave(12);
            s.Cleared = 11;
            s.Selected = 12;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            s.GuideFlags = ~0;
            s.CoopTries = 0;
            s.AdCoopTries = 0;
            s.ChivalryRentDay = 0;
            s.CoopClears = 3;
            s.RefineStones = 18;
            s.TotemRefineLuck = 11;
            s.Totems.Clear();
            var rng = new Rng(20261209);
            var t1 = Meta.RollTotem(s, 3, rng, 0);
            t1.Beast = 0; t1.Kind = 2;
            var t2 = Meta.RollTotem(s, 4, rng, 0);
            t2.Beast = 5; t2.Kind = 14;
            Meta.ToggleInlayTotem(s, t1.Id); // 故意留更高品质徽章在背包，触发「一键最优」红点
            s.HeroLv[(int)HeroId.HuaRong] = 8;
            s.HeroLv[(int)HeroId.WuSong] = 8;
            s.HeroLv[(int)HeroId.LinChong] = 8;
            s.HeroLv[(int)HeroId.LingZhen] = 8;
            s.Lineup = new[] { (int)HeroId.WuSong, (int)HeroId.HuaRong, (int)HeroId.LinChong, (int)HeroId.LingZhen };
            Profile.Use(s);

            // 1. 精简后主城守村页（左右 3 vs 3 呼吸侧翼 + 高定雕金道路/羁绊/扫荡铭牌）
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.75f);
            yield return Snap("sb_01_home_clean");

            // 1b. 福利 5 页签无缝互切验收（福利 + 七日签到 + 守村宴底页签）
            MetaUi.Welfare(_home.Layer);
            yield return WaitReal(0.45f);
            yield return Snap("sb_10_welfare_5tabs");
            Ui.Discard(_home.Layer.Find("modal_welfare"));
            MetaUi.SignIn(_home.Layer);
            yield return WaitReal(0.45f);
            yield return Snap("sb_11_signin_5tabs");
            Ui.Discard(_home.Layer.Find("modal_sign"));
            MetaUi.Meals(_home.Layer);
            yield return WaitReal(0.45f);
            yield return Snap("sb_12_meals_5tabs");
            Ui.Discard(_home.Layer.Find("modal_meals"));

            // 2. 村委地图（全新第 6 英雄地标「邻村驰援」）
            ShowHome(HomeScreen.TabFort);
            yield return WaitReal(0.65f);
            yield return Snap("sb_02_fort_map");

            // 3. 「邻村驰援 · 借邻村一战」轻社交合作大厅（含侠义分红 + 5 位兄台王牌快照 + 摇人助战）
            MetaUi.CoopHub(_home.Layer);
            yield return WaitReal(0.55f);
            yield return Snap("sb_03_coop_hub");

            // 4. 村长装备徽章页（全新翡翠「一键最优」按钮与「强化」齐平 + 雕金徽章计数铭牌）
            ShowHome(HomeScreen.TabForge);
            yield return WaitReal(0.60f);
            yield return Snap("sb_06_forge_optimal");

            // 5. 洗炼词条二选一（验证高定雕金珐琅胶囊替换前后对比）
            MetaUi.TotemRefineCompare(_home.Layer, t1.Id, t1.Kind, 14);
            yield return WaitReal(0.50f);
            yield return Snap("sb_09_refine_luxury");

            // 6. 邻村驰援实战（右翼 2 位兄台 2★ 王牌助阵 + 高定雕金波次/金币/增益铭牌）
            var ally = Meta.CoopAllies(s, Profile.Today)[0];
            StartCoop(ally);
            while (_battle == null) yield return null;
            var b = _battle.B;
            var hud = _battle.Hud;
            b.Wave = 3;
            b.Coins = 280;
            b.BoonOffered = true;
            b.BoonPending = false;
            b.Slots[0].Unit = new Unit { Id = 9301, Hero = HeroId.HuaRong, Star = 2, Cd = 0.4f };
            b.Slots[1].Unit = new Unit { Id = 9302, Hero = HeroId.LinChong, Star = 2, Cd = 0.5f };
            _battle.SyncAllSlotsForQa();
            var sold = Defs.Enemy(EnemyKind.Soldier);
            var cav = Defs.Enemy(EnemyKind.Cavalry);
            b.Enemies.Clear();
            for (int i = 0; i < 8; i++)
                b.Enemies.Add(new Enemy { Id = 9400 + i, Def = i % 2 == 0 ? cav : sold, Hp = 6000, MaxHp = 6000, Pos = new V2(-2.1f + (i % 4) * 1.4f, 1.3f + (i / 4) * 1.6f) });
            yield return WaitReal(0.55f);
            yield return Snap("sb_04_coop_battle");

            // 7. 智多星锦囊（验证 3D 立体釉面「立即施计」钮替换平面椭圆）
            hud.OpenBoonModalForQa();
            yield return WaitReal(0.50f);
            yield return Snap("sb_08_boon_luxury");
            hud.ClosePanel();
            yield return WaitReal(0.25f);

            // 8. 4★ 满星觉醒大形态上墙（武教练/华木匠/林班长/关大爷全员 4★ 专属觉醒形态 + 金色觉醒切镜！）
            b.Slots[0].Unit = new Unit { Id = 9501, Hero = HeroId.HuaRong, Star = 4, Cd = 0.5f };
            b.Slots[1].Unit = new Unit { Id = 9502, Hero = HeroId.WuSong, Star = 4, Cd = 0.5f };
            b.Slots[2].Unit = new Unit { Id = 9503, Hero = HeroId.LinChong, Star = 4, Cd = 0.5f };
            b.Slots[3].Unit = new Unit { Id = 9504, Hero = HeroId.GuanSheng, Star = 4, Cd = 0.5f };
            _battle.SyncAllSlotsForQa();
            yield return WaitReal(0.45f);
            hud.ShowCutInForQa(HeroId.WuSong, Defs.Star4Title(HeroId.WuSong), "★ 满星觉醒变身");
            yield return WaitReal(0.36f);
            yield return Snap("sb_05_star4_form");
            yield return WaitReal(1.20f);

            // 9. 胜利结算「幸福村今日功劳簿」趣味战报卡 + 晒功劳簿 CTA
            b.DamageBy[(int)HeroId.WuSong] = 285000f;
            b.DamageBy[(int)HeroId.HuaRong] = 88000f;
            b.DamageBy[(int)HeroId.LinChong] = 52000f;
            b.DamageBy[(int)HeroId.LingZhen] = 31000f;
            b.LordDamage = 18000f;
            hud.ForceEndForQa(true);
            yield return WaitReal(0.95f);
            yield return Snap("sb_07_victory_merit");
            yield return WaitReal(0.25f);
        }

        /// <summary>v1.3.0 Sprint C 旗舰验收快拍（吴校长托管 + 守村畅玩特权 3/6/10 档 + 零碰撞极限同屏 HUD）。</summary>
        IEnumerator SprintCQaShots()
        {
            _autoSkill = -1;
            Sfx.On = false;
            Sfx.Music = false;

            var s = Meta.ExpectedSave(12);
            s.Cleared = 12;
            s.Selected = 13;
            s.Day = Profile.Today;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            s.GuideFlags = ~0;
            s.WelfareDay = 0;
            s.AdWelfareDay = 0;
            s.AdBox = 0;
            s.HostTrialUsed = 0;
            s.AdHostDayCount = 0;
            s.HostFullDay = 0;
            s.HostBoostUntil = 0;
            s.HeroLv[(int)HeroId.HuaRong] = 8;
            s.HeroLv[(int)HeroId.WuSong] = 8;
            s.HeroLv[(int)HeroId.LinChong] = 8;
            s.HeroLv[(int)HeroId.LingZhen] = 8;
            s.Lineup = new[] { (int)HeroId.WuSong, (int)HeroId.HuaRong, (int)HeroId.LinChong, (int)HeroId.LingZhen };
            if (s.Task != null && s.Task.Length > (int)Act.Ad) s.Task[(int)Act.Ad] = 0;
            Profile.Use(s);

            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.55f);

            // 1. 每日福利（0次观影未解锁态：检验守村畅玩特权 3 张未解锁青铜/白银/黄金卡片 + 5 底页签贴合）
            MetaUi.Welfare(_home.Layer);
            yield return WaitReal(0.45f);
            yield return Snap("sc_01_welfare_playpass_tier0");
            Ui.Discard(_home.Layer.Find("modal_welfare"));

            // 2. 每日福利（10次观影/微信畅玩卡满档态：青铜翠玉/白银湛蓝/黄金鎏金三卡全亮「✓ 今日已生效」+ 4 个观影宝箱可领）
            s.WelfareDay = Profile.Today;
            if (s.Task != null && s.Task.Length > (int)Act.Ad) s.Task[(int)Act.Ad] = 10;
            Profile.Use(s);
            MetaUi.Welfare(_home.Layer);
            yield return WaitReal(0.45f);
            yield return Snap("sc_02_welfare_playpass_tier3");
            Ui.Discard(_home.Layer.Find("modal_welfare"));

            // 3. 战场：吴校长托管 · 首次 10 分钟免费试用弹窗（零广告阻力）
            if (s.Task != null && s.Task.Length > (int)Act.Ad) s.Task[(int)Act.Ad] = 0;
            s.HostTrialUsed = 0;
            s.AdHostDayCount = 0;
            s.HostFullDay = 0;
            s.HostBoostUntil = 0;
            Profile.Use(s);
            Play(Defs.Level(8));
            while (_battle == null) yield return null;
            var b = _battle.B;
            var hud = _battle.Hud;
            b.Wave = 3;
            b.Coins = 240;
            b.BoonOffered = true;
            b.BoonPending = false;
            b.Slots[0].Unit = new Unit { Id = 9601, Hero = HeroId.WuSong, Star = 3, Cd = 0.5f };
            b.Slots[1].Unit = new Unit { Id = 9602, Hero = HeroId.HuaRong, Star = 3, Cd = 0.5f };
            b.Slots[2].Unit = new Unit { Id = 9603, Hero = HeroId.LinChong, Star = 2, Cd = 0.5f };
            b.Slots[3].Unit = new Unit { Id = 9604, Hero = HeroId.LingZhen, Star = 2, Cd = 0.5f };
            _battle.SyncAllSlotsForQa();
            var sold = Defs.Enemy(EnemyKind.Soldier);
            var cav = Defs.Enemy(EnemyKind.Cavalry);
            b.Enemies.Clear();
            for (int i = 0; i < 8; i++)
                b.Enemies.Add(new Enemy { Id = 9700 + i, Def = i % 2 == 0 ? cav : sold, Hp = 8000, MaxHp = 8000, Pos = new V2(-2.1f + (i % 4) * 1.4f, 1.4f + (i / 4) * 1.5f) });
            yield return WaitReal(0.35f);
            hud.OpenAutoHostModalForQa();
            yield return WaitReal(0.45f);
            yield return Snap("sc_03_battle_host_modal_trial");
            hud.ClosePanel();
            yield return WaitReal(0.20f);

            // 4. 战场：吴校长托管 · 第 2 次升级全天托管确认弹窗（1/2 鎏金进度条 + 观影豪礼联动）
            s.HostTrialUsed = 1;
            s.AdHostDayCount = 1;
            s.HostFullDay = 0;
            s.HostBoostUntil = 0;
            if (s.Task != null && s.Task.Length > (int)Act.Ad) s.Task[(int)Act.Ad] = 2;
            hud.OpenAutoHostModalForQa();
            yield return WaitReal(0.45f);
            yield return Snap("sc_04_battle_host_modal_ad");
            hud.ClosePanel();
            yield return WaitReal(0.20f);

            // 5. 战场：吴校长托管全天生效态 + 45连斩同屏极限防重叠检验（左4枚六角钮 + 翠玉状态铭牌 + 45连斩 + 4★觉醒乡亲）
            s.HostFullDay = Profile.Today;
            s.AdHostDayCount = 2;
            _battle.AutoHostOn = true;
            b.Combo = 45;
            b.ComboTier = 2;
            b.ComboT = 4.2f;
            b.ComboFrenzyT = 3.0f;
            b.Slots[0].Unit = new Unit { Id = 9611, Hero = HeroId.WuSong, Star = 4, Cd = 0.5f };
            b.Slots[1].Unit = new Unit { Id = 9612, Hero = HeroId.HuaRong, Star = 4, Cd = 0.5f };
            _battle.SyncAllSlotsForQa();
            yield return WaitReal(0.45f);
            yield return Snap("sc_05_battle_host_active");
            yield return WaitReal(0.20f);
        }

        /// <summary>v1.3.1 业界顶级宋风常驻主城底栏视觉与动效连拍验收（5签全态 + 4签新手态 + 滑移御台/手风琴/扫光星屑过渡帧）。</summary>
        IEnumerator NavBarQaShots()
        {
            _autoSkill = -1;
            Sfx.On = false;
            Sfx.Music = false;

            var s = Meta.ExpectedSave(12);
            s.Cleared = 12;
            s.Selected = 12;
            s.Day = Profile.Today;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            s.GuideFlags = ~0;
            s.Tokens = 5;
            s.Copper = 15000;
            s.Iron = 60;
            s.HeroLv[(int)HeroId.HuaRong] = 8;
            s.HeroLv[(int)HeroId.WuSong] = 8;
            s.HeroLv[(int)HeroId.LinChong] = 8;
            s.HeroLv[(int)HeroId.LingZhen] = 8;
            s.Lineup = new[] { (int)HeroId.WuSong, (int)HeroId.HuaRong, (int)HeroId.LinChong, (int)HeroId.LingZhen };
            Profile.Use(s);

            // 1. 主城「守村」中位核心态
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.65f);
            yield return Snap("nav_01_battle_active");

            // 2. 切至「供销社」最左位（检验左如意见角衔接与隔棱自适应淡出）
            _home.SetTab(HomeScreen.TabShop);
            yield return WaitReal(0.55f);
            yield return Snap("nav_02_shop_active");

            // 3. 切至「乡亲」二号位
            _home.SetTab(HomeScreen.TabHero);
            yield return WaitReal(0.55f);
            yield return Snap("nav_03_hero_active");

            // 4. 切至「村长」四号位（检验浅色羊皮纸背景上的对比度与御台破檐层次）
            _home.SetTab(HomeScreen.TabForge);
            yield return WaitReal(0.55f);
            yield return Snap("nav_04_forge_active");

            // 5. 切至「村委」最右位（检验右如意见角与满地图融合）
            _home.SetTab(HomeScreen.TabFort);
            yield return WaitReal(0.55f);
            yield return Snap("nav_05_fort_active");

            // 6. 物理弹簧过渡连拍（供销社 -> 守村：0.025s 启滑、0.065s 中段扫光+星屑、0.155s 落地微弹）
            _home.SetTab(HomeScreen.TabBattle);
            yield return WaitReal(0.35f);
            _home.NavBar.SimulateTransitionForQa(HomeScreen.TabShop, HomeScreen.TabBattle, 0.025f);
            yield return new WaitForEndOfFrame();
            Shot("nav_07_motion_t1");
            _home.NavBar.SimulateTransitionForQa(HomeScreen.TabShop, HomeScreen.TabBattle, 0.065f);
            yield return new WaitForEndOfFrame();
            Shot("nav_08_motion_t2");
            _home.NavBar.SimulateTransitionForQa(HomeScreen.TabShop, HomeScreen.TabBattle, 0.155f);
            yield return new WaitForEndOfFrame();
            Shot("nav_09_motion_t3");

            // 7. 新手前 2 关 4 页签均衡手风琴态（隐藏村委）
            var s4 = Meta.NewSave(Profile.Now);
            s4.Day = Profile.Today;
            s4.Cleared = 1;
            s4.Selected = 2;
            s4.TutorialDone = 1;
            s4.GuideStage = Meta.GuideLoopDone;
            Profile.Use(s4);
            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.55f);
            yield return Snap("nav_06_newbie_4tabs");
        }

        /// <summary>v1.4.0 Sprint D 专项双分辨率实机验收：16 位 4★ 满星预览、三系元素反应联招、极速波次跃迁、6 套方案与双轨音量滑条。</summary>
        IEnumerator SprintDQaShots()
        {
            var s = Meta.NewSave(Profile.Now);
            s.Day = Profile.Today;
            s.Cleared = 16;
            s.Selected = 12;
            s.CoopClears = 2;
            s.Copper = 180000;
            s.Ingots = 3600;
            s.ForgeStones = 240;
            s.RefineStones = 180;
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideLoopDone;
            s.GuideFlags = ~0;
            for (int i = 0; i < Defs.HeroCount; i++) { s.HeroLv[i] = 15; s.Shards[i] = 40; }
            s.Lineup = new[] { (int)HeroId.QinMing, (int)HeroId.FanRui, (int)HeroId.GongSun, (int)HeroId.ShanTinggui };
            Meta.Normalize(s);
            Meta.SetPresetName(s, 0, "元素联招");
            Meta.SetPresetName(s, 1, "速推主线");
            Meta.SetPresetName(s, 2, "邻村驰援");
            Meta.SetPresetName(s, 3, "首领爆破");
            Meta.SetPresetName(s, 4, "全传说阵");
            Meta.SetPresetName(s, 5, "休闲摸鱼");
            PlayerPrefs.SetInt("wave_leap_main", 1);
            PlayerPrefs.SetInt("wave_leap_coop", 1);
            Sfx.BgmVolume = 0.70f;
            Sfx.SfxVolume = 1.0f;
            Sfx.Music = true;
            Sfx.On = true;
            Sfx.SavePrefs();
            Profile.Use(s);

            ShowHome(HomeScreen.TabBattle);
            yield return WaitReal(0.55f);
            yield return Snap("sd_01_home_leap_synergy");

            MetaUi.BondTip(_home.Layer, Meta.Lineup(s));
            yield return WaitReal(0.35f);
            yield return Snap("sd_02_bond_reactions");

            MetaUi.HeroDetail(_home.Layer, HeroId.LuJunyi, true);
            yield return WaitReal(0.45f);
            yield return Snap("sd_03_hero_s4_lujunyi");

            MetaUi.HeroDetail(_home.Layer, HeroId.HuSanniang, true);
            yield return WaitReal(0.45f);
            yield return Snap("sd_04_hero_s4_husanniang");

            ShowHome(HomeScreen.TabHero);
            yield return WaitReal(0.50f);
            yield return Snap("sd_05_squad_6presets");

            ShowHome(HomeScreen.TabForge);
            yield return WaitReal(0.50f);
            yield return Snap("sd_06_forge_6presets");

            MetaUi.Cloak(_home.Layer);
            yield return WaitReal(0.40f);
            yield return Snap("sd_10_cloak_6presets");

            MetaUi.Settings(_home.Layer);
            yield return WaitReal(0.40f);
            yield return Snap("sd_07_settings_mixer");

            ShowHome(HomeScreen.TabFort);
            yield return WaitReal(0.30f);
            MetaUi.CoopHub(_home.Layer);
            yield return WaitReal(0.45f);
            yield return Snap("sd_08_coop_waveleap");

            var leapSt = Defs.Level(12).WithStartWave(Meta.WaveLeapTarget);
            Play(leapSt);
            yield return WaitReal(0.35f);
            if (_battle != null && _battle.B != null)
            {
                var b = _battle.B;
                HeroId[] showcase = { HeroId.LuJunyi, HeroId.QinMing, HeroId.FanRui, HeroId.GongSun, HeroId.HuSanniang, HeroId.WuYong };
                for (int i = 0; i < showcase.Length && i < b.Slots.Count; i++)
                    b.Slots[i].Unit = new Unit { Id = 9000 + i, Hero = showcase[i], Star = 4, Cd = 0.08f };
                b.Events.Add(new BattleEvent { Type = Ev.Move });
                _battle.Speed = 1.5f;
                for (int k = 0; k < 18; k++)
                {
                    yield return WaitReal(0.10f);
                    if (b.Enemies.Count >= 6) break;
                }
                var ePos = b.Enemies.Count > 0 ? b.Enemies[0].Pos : new V2(0.3f, 0.9f);
                var ePos2 = b.Enemies.Count > 1 ? b.Enemies[1].Pos : new V2(-1.7f, 0.3f);
                var ePos3 = b.Enemies.Count > 2 ? b.Enemies[2].Pos : new V2(1.7f, 1.8f);
                b.Events.Add(new BattleEvent
                {
                    Type = Ev.ElementReact, Slot = (int)Defs.ElementReactKind.FireThunder,
                    Value = 4860, Pos = ePos, From = ePos, Radius = 1.6f, Hero = HeroId.GongSun,
                });
                yield return WaitReal(0.22f);
                b.Events.Add(new BattleEvent
                {
                    Type = Ev.ElementReact, Slot = (int)Defs.ElementReactKind.FireWind,
                    Value = 3240, Pos = ePos2, From = ePos2, Radius = 1.8f, Hero = HeroId.FanRui,
                });
                yield return WaitReal(0.22f);
                b.Events.Add(new BattleEvent
                {
                    Type = Ev.ElementReact, Slot = (int)Defs.ElementReactKind.WaterThunder,
                    Value = 2680, Pos = ePos3, From = ePos, Radius = 2f, Hero = HeroId.GongSun,
                });
                yield return WaitReal(0.08f);
                yield return Snap("sd_09_battle_reactions_leap");
            }
        }

        IEnumerator SelfCheck()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sprintdqa") >= 0)
            {
                yield return SprintDQaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-navqa") >= 0)
            {
                yield return NavBarQaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sprintcqa") >= 0)
            {
                yield return SprintCQaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sprintbqa") >= 0)
            {
                yield return SprintBQaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sprintaqa") >= 0)
            {
                yield return SprintAQaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-v110qa") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                yield return V110QaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-homeshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                s.Cleared = 7;
                s.Selected = 8;
                if (s.Stars != null) for (int k = 0; k < 4 && k < s.Stars.Length; k++) s.Stars[k] = 2;
                if (s.LevelChest == null || s.LevelChest.Length < Defs.LevelCount)
                    s.LevelChest = new int[Defs.LevelCount];
                s.LevelChest[6] = 7;
                ShowHome();
                yield return WaitReal(0.9f);
                s.Cleared = 7;
                s.Selected = 8;
                if (s.Stars != null) for (int k = 0; k < 4 && k < s.Stars.Length; k++) s.Stars[k] = 2;
                Profile.Save();
                yield return null;
                while (true)
                {
                    float c = Time.unscaledTime % 3.4f;
                    if (c >= 0.36f && c <= 0.52f) break;
                    yield return null;
                }
                Shot("ui_home_frontier");
                s.Selected = 7;
                Profile.Save();
                yield return WaitReal(0.5f);
                Shot("ui_home_shimmer");
                MetaUi.BondTip(_home.Layer, Meta.Lineup(s));
                yield return WaitReal(0.55f);
                Shot("ui_home_bonds");
                yield return WaitReal(0.25f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sprintshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                ShowHome();
                yield return WaitReal(0.8f);
                var s = Profile.S;
                s.SprintRound = Meta.SprintRoundOf(s, Profile.Today) + 1;
                s.SprintAct[(int)Act.Recruit] = 40;
                s.SprintTier = 1 | 2;
                MetaUi.Sprint(_home.Layer);
                yield return WaitReal(0.7f);
                Shot("ui_sprint_claimed");
                yield return WaitReal(0.35f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-upshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                var h = Meta.Starters[0];
                s.HeroLv[(int)h] = Mathf.Max(1, s.HeroLv[(int)h]);
                s.Shards[(int)h] = 99;
                s.Copper = 50000;
                ShowHome(HomeScreen.TabHero);
                yield return WaitReal(1.0f);
                Shot("ui_up_heroes");
                MetaUi.HeroDetail(_home.Layer, h);
                yield return WaitReal(0.7f);
                Shot("ui_up_detail");
                yield return WaitReal(0.3f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-setshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                ShowHome();
                yield return WaitReal(0.8f);
                Shot("ui_home_avatar");
                MetaUi.Settings(_home.Layer);
                yield return WaitReal(0.7f);
                Shot("ui_settings");
                yield return WaitReal(0.3f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-heroshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                ShowHome(1);
                yield return WaitReal(1.2f);
                Shot("ui_heroes");
                yield return WaitReal(0.35f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bossshots") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                s.Cleared = 10;
                foreach (var n in new[] { 1, 2, 5, 10 })
                {
                    s.Selected = n;
                    ShowHome();
                    yield return WaitReal(1.2f);
                    Shot("ui_home_boss_" + n);
                    yield return WaitReal(0.2f);
                }
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-codexshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.Cleared = 12;
                s.Selected = 12;
                s.HeroLv[(int)HeroId.GongSun] = 5;
                s.HeroLv[(int)HeroId.QinMing] = 4;
                s.HeroLv[(int)HeroId.LingZhen] = 5;
                s.Seen[(int)EnemyKind.Soldier] = 2;
                s.Seen[(int)EnemyKind.Shield] = 2;
                s.Seen[(int)EnemyKind.Cavalry] = 1;
                s.Seen[(int)EnemyKind.Crossbow] = 2;
                s.Seen[(int)EnemyKind.Hawk] = 1;
                s.Seen[(int)EnemyKind.Armored] = 2;
                s.Seen[(int)EnemyKind.FireBomb] = 2;
                s.Seen[(int)EnemyKind.Diver] = 1;
                s.Seen[(int)EnemyKind.Farmer] = 2;
                s.Seen[(int)EnemyKind.Hound] = 2;
                s.Seen[(int)EnemyKind.Taoist] = 2;
                s.Seen[(int)EnemyKind.Elite] = 2;
                s.Seen[(int)EnemyKind.WaterChief] = 2;
                s.Seen[(int)EnemyKind.CrossbowCapt] = 2;
                s.Seen[(int)EnemyKind.GoldenEagle] = 1;
                s.Seen[(int)EnemyKind.IronPagoda] = 2;
                s.Seen[(int)EnemyKind.HighPriest] = 1;
                s.Seen[(int)EnemyKind.ChainHorse] = 2;
                s.Seen[(int)EnemyKind.GiantBrute] = 2;
                s.Seen[(int)EnemyKind.FireCart] = 0;
                s.Seen[(int)EnemyKind.Boss] = 2;
                s.Seen[(int)EnemyKind.Luan] = 1;
                Profile.Use(s);
                ShowHome(HomeScreen.TabFort);
                yield return WaitReal(0.6f);
                MetaUi.Codex(_home.Layer, 1);
                yield return WaitReal(0.75f);
                Shot("ui_codex_elites");
                yield return WaitReal(0.25f);
                MetaUi.CodexDetail(_home.Layer, EnemyKind.IronPagoda, 1);
                yield return WaitReal(0.75f);
                Shot("ui_codex_elite_detail");
                yield return WaitReal(0.25f);
                ShowHome(HomeScreen.TabBattle);
                yield return WaitReal(0.75f);
                Shot("ui_home_stage12_elite");
                yield return WaitReal(0.35f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-wuyongshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.HeroLv[(int)HeroId.WuYong] = 5;
                s.Lineup = new[] { (int)HeroId.HuaRong, (int)HeroId.WuYong, (int)HeroId.WuSong, (int)HeroId.LingZhen };
                Profile.Use(s);
                Play(Defs.Level(5));
                while (_battle == null) yield return null;
                var b = _battle.B;
                yield return WaitReal(0.55f); // 等第1波外星人走出城门，触发吴校长出手施法
                b.Slots[0].Unit = new Unit { Id = 802, Hero = HeroId.WuYong, Star = 1, Cd = 0.05f };
                b.Slots[4].Unit = new Unit { Id = 801, Hero = HeroId.HuaRong, Star = 2, Cd = 6f };
                yield return WaitReal(0.32f);
                Shot("ui_wuyong_windup");
                yield return WaitReal(0.58f);
                Shot("ui_wuyong_midflight");
                yield return WaitReal(0.65f);
                Shot("ui_wuyong_receive");
                for (int i = 0; i < 8; i++)
                {
                    yield return WaitReal(0.12f);
                    Shot("ui_wuyong_land" + i);
                }
                Shot("ui_wuyong_landed");
                yield return WaitReal(0.7f);
                Shot("ui_wuyong_badge");
                // 验证切换新关卡后绝无残留 UI / 环绕特效！
                Play(Defs.Level(5));
                yield return WaitReal(0.45f);
                Shot("ui_wuyong_reenter_clean");
                yield return WaitReal(0.20f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-textshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.TutorialDone = 1;
                Profile.Use(s);
                Play(Defs.Level(1));
                while (_battle == null) yield return null;
                yield return WaitReal(0.4f);
                var fx = WorldFx.I;
                fx.Say(new Vector2(-2.6f, 4.6f), "386", WorldFx.Tx.Hit);
                fx.Say(new Vector2(0f, 4.6f), "1.2K", WorldFx.Tx.Crit);
                fx.Say(new Vector2(2.6f, 4.6f), "742", WorldFx.Tx.Slash);
                fx.Say(new Vector2(-2.6f, 2.6f), "+35", WorldFx.Tx.Gain);
                fx.Say(new Vector2(0f, 2.6f), "+120", WorldFx.Tx.Heal);
                fx.Say(new Vector2(2.6f, 2.6f), "-58", WorldFx.Tx.Wall);
                fx.Say(new Vector2(-2.2f, 0.6f), "攻速提升 ×3次", WorldFx.Tx.Buff, Pal.Hex("FFC83A"), 1.1f);
                fx.Say(new Vector2(2.4f, 0.6f), "冷却缩短", WorldFx.Tx.Buff, Pal.Hex("6CC4FF"));
                fx.Say(new Vector2(-2.4f, -1.2f), "晕眩", WorldFx.Tx.Status, Pal.Hex("B8C8FF"));
                fx.Say(new Vector2(0f, -1.2f), "格挡", WorldFx.Tx.Status, Pal.Hex("E8D8A0"));
                fx.Say(new Vector2(2.4f, -1.2f), "破绽 易伤+25%", WorldFx.Tx.Status, Pal.Hex("E496FF"), 1.1f);
                fx.Say(new Vector2(-1.6f, -3.0f), "运筹帷幄", WorldFx.Tx.Skill, Pal.Hex("FFD24A"), 0.85f);
                fx.Say(new Vector2(1.9f, -3.0f), "流星飞锤", WorldFx.Tx.Skill, Pal.Hex("FFB070"), 0.96f);
                yield return WaitReal(0.2f);
                Shot("ui_text_pop");
                yield return WaitReal(0.25f);
                Shot("ui_text_hold");
                yield return WaitReal(3.5f);
                Shot("ui_text_battle0");
                yield return WaitReal(1.2f);
                Shot("ui_text_battle1");
                yield return WaitReal(0.25f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bookshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.TutorialDone = 1;
                Profile.Use(s);
                Play(Defs.Level(1));
                while (_battle == null) yield return null;
                var b = _battle.B;
                yield return WaitReal(0.35f);
                Shot("ui_book_idle");
                for (int i = 0; i < Defs.EnhanceUnlockSummons; i++) { b.Coins += b.SummonCost; b.Summon(); }
                b.Coins = 220;
                yield return WaitReal(0.55f);
                Shot("ui_book_lit_a");
                yield return WaitReal(0.95f);
                Shot("ui_book_lit_b");
                yield return WaitReal(0.25f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ubershot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.TutorialDone = 1;
                s.HeroLv[(int)HeroId.LiKui] = 5;
                s.HeroLv[(int)HeroId.LingZhen] = 5;
                s.HeroLv[(int)HeroId.GongSun] = 5;
                s.HeroLv[(int)HeroId.QiaoDaoqing] = 5;
                s.HeroLv[(int)HeroId.WuYong] = 5;
                s.Lineup = new[] { (int)HeroId.LiKui, (int)HeroId.LingZhen, (int)HeroId.GongSun, (int)HeroId.QiaoDaoqing };
                Profile.Use(s);
                Play(Defs.Level(1));
                while (_battle == null) yield return null;
                var b = _battle.B;
                var soldier = Defs.Enemy(EnemyKind.Soldier);
                // 真实战斗比例验证：左=李铁牛刀斧斩，中左=凌焊神炸弹爆炸，中右=孙电工落雷，右=乔道清细束火焰射线 + 头顶美化小Buff条
                b.Enemies.Add(new Enemy { Id = 951, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(-2.6f, -0.4f) });
                b.Enemies.Add(new Enemy { Id = 952, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(-0.8f, 0.8f) });
                b.Enemies.Add(new Enemy { Id = 953, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(1.1f, 1.4f) });
                b.Enemies.Add(new Enemy { Id = 954, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(2.7f, 0.8f) });
                b.Slots[1].Unit = new Unit { Id = 851, Hero = HeroId.LiKui, Star = 1, Cd = 0.05f, BlessN = 3, BlessMul = 2f, BlessWait = 0f };
                b.Slots[2].Unit = new Unit { Id = 852, Hero = HeroId.LingZhen, Star = 2, Cd = 0.05f };
                b.Slots[4].Unit = new Unit { Id = 853, Hero = HeroId.GongSun, Star = 1, Cd = 0.28f };
                b.Slots[5].Unit = new Unit { Id = 854, Hero = HeroId.QiaoDaoqing, Star = 2, Cd = 0.05f, BlessN = 4, BlessMul = 2f, BlessWait = 0f };
                for (int i = 0; i < 12; i++)
                {
                    yield return WaitReal(0.08f);
                    Shot("ui_uber_prop_" + i);
                }
                // 切关验证美化小Buff条绝不残留
                Play(Defs.Level(5));
                yield return WaitReal(0.35f);
                Shot("ui_uber_clean");
                yield return WaitReal(0.2f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-pierceshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.TutorialDone = 1;
                s.HeroLv[(int)HeroId.HuaRong] = 5;
                s.HeroLv[(int)HeroId.XieBao] = 5;
                s.HeroLv[(int)HeroId.ShiXiu] = 5;
                s.HeroLv[(int)HeroId.KongLiang] = 5;
                s.Lineup = new[] { (int)HeroId.HuaRong, (int)HeroId.XieBao, (int)HeroId.ShiXiu, (int)HeroId.KongLiang };
                Profile.Use(s);
                Play(Defs.Level(5));
                while (_battle == null) yield return null;
                var b = _battle.B;
                var soldier = Defs.Enemy(EnemyKind.Soldier);

                // 1) 左列华木匠穿云箭（穿透+2，串联3名敌人），右列解宝倒钩毒叉（穿透+2，串联3名敌人），逐帧连拍验证沿途逐个受击染红爆火花！
                b.Perks["huarong_3"] = 1;
                b.Perks["xiebao_2"] = 1;
                b.Choices = new[] { Defs.Perk("huarong_0") };
                b.Phase = Phase.Choosing;
                b.Pick(0);

                float lx = b.Slots[2].Pos.X, rx = b.Slots[4].Pos.X;
                b.Enemies.Add(new Enemy { Id = 971, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(lx, -1.6f) });
                b.Enemies.Add(new Enemy { Id = 972, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(lx + 0.05f, 0.2f) });
                b.Enemies.Add(new Enemy { Id = 973, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(lx - 0.04f, 2.0f) });
                b.Enemies.Add(new Enemy { Id = 974, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(rx, -1.2f) });
                b.Enemies.Add(new Enemy { Id = 975, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(rx - 0.05f, 0.6f) });
                b.Enemies.Add(new Enemy { Id = 976, Def = soldier, Hp = 99999, MaxHp = 99999, Pos = new V2(rx + 0.04f, 2.4f) });
                b.Slots[2].Unit = new Unit { Id = 871, Hero = HeroId.HuaRong, Star = 2, Cd = 0.04f };
                b.Slots[4].Unit = new Unit { Id = 872, Hero = HeroId.XieBao, Star = 2, Cd = 0.04f };

                for (int i = 0; i < 8; i++)
                {
                    yield return WaitReal(0.065f);
                    Shot("ui_pierce_" + i);
                }

                // 2) 验证 5 格首领关摇奖机触发「超爽!!!」时净空完全不遮挡！
                b.Wave = 7;
                b.PendingReels = 1;
                b.JackpotReels = 1;
                yield return WaitReal(2.5f);
                Shot("ui_reel_jackpot_clean");
                yield return WaitReal(0.2f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-weaponshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261117);
                s.TutorialDone = 1;
                s.HeroLv[(int)HeroId.YanQing] = 5;
                s.HeroLv[(int)HeroId.LinChong] = 5;
                s.HeroLv[(int)HeroId.GuanSheng] = 5;
                s.HeroLv[(int)HeroId.HuaRong] = 5;
                s.Lineup = new[] { (int)HeroId.YanQing, (int)HeroId.LinChong, (int)HeroId.GuanSheng, (int)HeroId.HuaRong };
                Profile.Use(s);
                Play(Defs.Level(5));
                while (_battle == null) yield return null;
                var b = _battle.B;
                var soldier = Defs.Enemy(EnemyKind.Soldier);
                b.Enemies.Add(new Enemy { Id = 900, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[0].Pos.X, 1.5f) });
                b.Enemies.Add(new Enemy { Id = 901, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[1].Pos.X, 1.2f) });
                b.Enemies.Add(new Enemy { Id = 902, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[2].Pos.X, 0.8f) });
                b.Enemies.Add(new Enemy { Id = 906, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[3].Pos.X, 1.6f) });
                b.Enemies.Add(new Enemy { Id = 903, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[4].Pos.X, 0.6f) });
                b.Enemies.Add(new Enemy { Id = 904, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[5].Pos.X, 1.4f) });
                b.Enemies.Add(new Enemy { Id = 905, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[5].Pos.X + 0.06f, 3.0f) });
                b.Enemies.Add(new Enemy { Id = 907, Def = soldier, Hp = 50000, MaxHp = 50000, Pos = new V2(b.Slots[6].Pos.X, 1.3f) });
                b.Slots[0].Unit = new Unit { Id = 700, Hero = HeroId.XieZhen, Star = 3, Cd = 0.05f };
                b.Slots[1].Unit = new Unit { Id = 701, Hero = HeroId.YanQing, Star = 2, Cd = 0.05f };
                b.Slots[2].Unit = new Unit { Id = 702, Hero = HeroId.LinChong, Star = 2, Cd = 0.05f };
                b.Slots[3].Unit = new Unit { Id = 705, Hero = HeroId.LingZhen, Star = 3, Cd = 0.05f };
                b.Slots[4].Unit = new Unit { Id = 703, Hero = HeroId.MaLing, Star = 3, Cd = 0.05f };
                b.Slots[5].Unit = new Unit { Id = 704, Hero = HeroId.HuaRong, Star = 2, Cd = 0.05f };
                b.Slots[6].Unit = new Unit { Id = 706, Hero = HeroId.GuanSheng, Star = 2, Cd = 0.05f };
                b.Perks["xiezhen_surge"] = 5;
                b.Perks["xiezhen_top"] = 1;
                b.Perks["lingzhen_surge"] = 5;
                b.Perks["maling_surge"] = 5;
                b.Perks["huarong_morph"] = 1;
                b.RebuildStats();
                yield return WaitReal(0.24f);
                Shot("ui_weapon_midflight");
                yield return WaitReal(0.18f);
                Shot("ui_weapon_impact");
                for (int i = 0; i < 4; i++)
                {
                    yield return WaitReal(0.10f);
                    Shot("ui_weapon_impact" + i);
                }
                yield return WaitReal(0.25f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-giantshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Meta.NewSave(20261125);
                s.TutorialDone = 1;
                s.HeroLv[(int)HeroId.XieZhen] = 15;
                s.HeroLv[(int)HeroId.HuaRong] = 15;
                s.HeroLv[(int)HeroId.LingZhen] = 15;
                s.HeroLv[(int)HeroId.MaLing] = 15;
                s.Lineup = new[] { (int)HeroId.XieZhen, (int)HeroId.HuaRong, (int)HeroId.LingZhen, (int)HeroId.MaLing };
                Profile.Use(s);
                Play(Defs.Level(5));
                while (_battle == null) yield return null;
                var b = _battle.B;
                var soldier = Defs.Enemy(EnemyKind.Soldier);
                var shield = Defs.Enemy(EnemyKind.Shield);
                b.Enemies.Clear();
                for (int i = 0; i < 14; i++)
                {
                    float ex = -1.55f + (i % 5) * 0.78f + (i / 5) * 0.12f;
                    float ey = 2.0f + (i / 5) * 0.58f;
                    b.Enemies.Add(new Enemy { Id = 950 + i, Def = i % 3 == 0 ? shield : soldier, Hp = 80000, MaxHp = 80000, Pos = new V2(ex, ey) });
                }
                // 还原用户截图布局：左一、左二、右三双侧边缘解珍射出连发巨箭，右侧凌焊神投炸弹，检验所有巨箭起点在弓弦、轨迹走路面、受击火花100%落在怪胸口！
                b.Slots[1].Unit = new Unit { Id = 710, Hero = HeroId.XieZhen, Star = 3, Cd = 0.04f };
                b.Slots[4].Unit = new Unit { Id = 711, Hero = HeroId.XieZhen, Star = 2, Cd = 0.06f };
                b.Slots[5].Unit = new Unit { Id = 712, Hero = HeroId.HuaRong, Star = 2, Cd = 0.08f };
                b.Slots[2].Unit = new Unit { Id = 713, Hero = HeroId.LingZhen, Star = 2, Cd = 0.05f };
                b.Perks["xiezhen_surge"] = 5;
                b.Perks["xiezhen_top"] = 1;
                b.Perks["xiezhen_count"] = 2;
                b.Perks["huarong_surge"] = 5;
                b.RebuildStats();
                yield return WaitReal(0.08f);
                Shot("giant_arrow_launch");
                yield return WaitReal(0.16f);
                Shot("giant_arrow_midflight");
                yield return WaitReal(0.18f);
                Shot("giant_arrow_impact");
                yield return WaitReal(0.15f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-equipshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                s.Cleared = 11;
                s.Iron = 40;
                s.Copper = 800;
                s.RefineStones = 6;
                if (s.EquipLv == null || s.EquipLv.Length < 6) s.EquipLv = new int[6];
                s.EquipLv[0] = 10;
                s.EquipLv[1] = 8;
                s.Totems.Clear();
                var rng = new Rng(7);
                var a = Meta.RollTotem(s, 2, rng, 0);
                a.Beast = 0;
                a.Kind = 0;
                var b = Meta.RollTotem(s, 3, rng, 0);
                b.Beast = 2;
                b.Kind = 8;
                Meta.ToggleInlayTotem(s, a.Id);
                Meta.ToggleInlayTotem(s, b.Id);
                ShowHome(HomeScreen.TabForge);
                yield return WaitReal(0.8f);
                Shot("ui_lord");
                yield return WaitReal(0.2f);
                MetaUi.EquipSheet(_home.Layer, 0);
                yield return WaitReal(0.7f);
                Shot("ui_equip_sheet");
                yield return WaitReal(0.2f);
                MetaUi.ForgeSlot(_home.Layer, 0);
                yield return WaitReal(0.7f);
                Shot("ui_equip_forge");
                yield return WaitReal(0.2f);
                MetaUi.ForgeSlot(_home.Layer, 0, null, true);
                yield return WaitReal(0.5f);
                Shot("ui_equip_wash");
                yield return WaitReal(0.2f);
                MetaEquipUi.SmithCraftModal(_home.Layer);
                yield return WaitReal(0.6f);
                Shot("ui_smith_craft");
                yield return WaitReal(0.3f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tomeshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                s.PageLv = 0;
                s.Pages = 23;
                s.Copper = 12000;
                ShowHome(HomeScreen.TabForge);
                yield return WaitReal(0.6f);
                MetaUi.Tome(_home.Layer);
                yield return WaitReal(0.7f);
                Shot("ui_tome");
                yield return WaitReal(0.3f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sweepshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                s.Cleared = 1;
                s.Stamina = 40;
                s.SweepUsed = 1;
                s.AdSweep = 0;
                ShowHome(HomeScreen.TabBattle);
                yield return WaitReal(0.6f);
                MetaUi.Idle(_home.Layer);
                yield return WaitReal(0.7f);
                Shot("ui_sweep_after1");
                yield return WaitReal(0.3f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-recruitshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                var s = Profile.S;
                s.SkipRecruitAnim = 0;
                s.HeroLv[(int)HeroId.HuaRong] = Mathf.Max(1, s.HeroLv[(int)HeroId.HuaRong]);
                ShowHome(HomeScreen.TabShop);
                yield return WaitReal(0.5f);
                MetaUi.RecruitResult(_home.Layer, new List<Pull> { new Pull { Hero = HeroId.HuaRong, Shards = 10, New = false } });
                yield return WaitReal(1.8f);
                Shot("ui_recruit_skill");
                yield return WaitReal(0.2f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-uishots") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                Play(Defs.Level(5));
                while (_battle == null) yield return null;
                yield return WaitReal(0.6f);
                var b = _battle.B;
                for (int i = 0; i < b.Lineup.Length; i++)
                    b.DamageBy[(int)b.Lineup[i]] = new[] { 12840f, 6320f, 4100f, 860f }[i % 4];
                b.LordDamage = 1540f;
                _battle.Hud.OpenPanel("stats");
                yield return WaitReal(0.7f);
                Shot("ui_stats");
                yield return WaitReal(0.25f);
                _battle.Hud.ClosePanel();
                yield return WaitReal(0.25f);
                _battle.Hud.OpenRoster();
                yield return WaitReal(0.7f);
                Shot("ui_roster");
                yield return WaitReal(0.35f);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-crowdshot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                yield return AutoBattle(12, "crowd_L12");
                yield return AutoBattle(28, "crowd_L28");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fxshots") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fxmelee") < 0)
                {
                    yield return FxBurst(new[] { HeroId.ShiXiu, HeroId.LiKui, HeroId.MaLing, HeroId.WuSong }, "fxa");
                    yield return FxBurst(new[] { HeroId.LinChong, HeroId.GuanSheng, HeroId.ZhuWu, HeroId.GongSun }, "fxb");
                }
                yield return FxBurst(new[] { HeroId.ShiXiu, HeroId.GuanSheng, HeroId.LiKui, HeroId.WuSong }, "fxc", true);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-featureqa") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                yield return FeatureQaShots();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-pubqashot") >= 0)
            {
                Sfx.On = false;
                Sfx.Music = false;
                yield return PubPhase1QaShots();
                Application.Quit(0);
                yield break;
            }
            if (_metaOnly)
            {
                Sfx.On = false;
                Sfx.Music = false;
                _autoSkill = 0;
                Play(Defs.Level(1));
                yield return WaitReal(2f);
                yield return MetaShots();
                Application.Quit(0);
                yield break;
            }
            Sfx.On = false;
            Sfx.Music = false;
            // 模拟编辑器场景里自带的 Main Camera，确认不会抢走画面。
            var decoy = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            decoy.orthographic = true;
            decoy.orthographicSize = 5;
            decoy.gameObject.AddComponent<AudioListener>();
            ShowHome();
            yield return WaitReal(1.5f);
            Shot("01_home");
            yield return WaitReal(0.5f);
            // 新手引导截一张：真人模式开局。
            StartLevel(1);
            yield return WaitReal(2.5f);
            Shot("02_tutorial");
            yield return WaitReal(0.4f);
            yield return ManualPlay();

            _autoSkill = 2;
            Play(Defs.Level(1));
            while (_battle == null) yield return null;
            bool cards = false, reels = false, boss = false, rage = false, mid = false, early = false, late = false, gate = false, walkBig = false;
            float lastPeriodic = 0;
            int periodic = 0, lordCasts = 0;
            _autoDone = false;
            while (!_autoDone)
            {
                var b = _battle.B;
                var hud = _battle.Hud;
                if (!early && b.Time > 6f)
                {
                    early = true;
                    Shot("03_early");
                    yield return WalkBurst(EnemyKind.Soldier, "03w");
                }
                if (!walkBig && b.Wave >= 3 && hud.ModalKind == null)
                {
                    foreach (var en in b.Enemies)
                        if (en.Def.Kind == EnemyKind.Shield && !en.Attacking && en.Pos.Y < 6f) { walkBig = true; break; }
                    if (walkBig) yield return WalkBurst(EnemyKind.Shield, "03s");
                }
                if (!gate && b.Wave == 2 && _battle.GateOpen > 0.95f && hud.ModalKind == null) { gate = true; Shot("03b_gate_open"); }
                if (lordCasts < 2 && b.LordCasts > lordCasts && hud.ModalKind == null)
                {
                    lordCasts = b.LordCasts;
                    for (int i = 0; i < 6; i++)
                    {
                        yield return WaitReal(0.1f);
                        Shot($"03c_lord{lordCasts}_{i}");
                    }
                }
                if (!cards && hud.ModalKind == "cards")
                {
                    cards = true;
                    yield return WaitReal(0.9f);
                    Shot("04_cards");
                }
                if (!reels && hud.ModalKind == "reels")
                {
                    reels = true;
                    yield return WaitReal(0.5f);
                    Shot("05_reels_open");
                    yield return WaitReal(2.8f);
                    Shot("06_reels_result");
                }
                if (!mid && b.Time > 45f && hud.ModalKind == null)
                {
                    mid = true;
                    Shot("07_mid");
                    for (int i = 0; i < 3; i++)
                    {
                        yield return WaitReal(0.12f);
                        Shot("07_fx" + i);
                    }
                    Enemy near = null;
                    foreach (var en in b.Enemies) if (!en.Dead && en.Pos.Y < 4f && (near == null || en.Def.Big)) near = en;
                    if (near != null)
                    {
                        hud.EnemyInfo(near);
                        yield return WaitReal(0.4f);
                        Shot("07e_enemy_info");
                        yield return WaitReal(0.2f);
                        hud.CloseInfo();
                    }
                    Slot top = null;
                    foreach (var sl in b.Slots) if (sl.Unit != null && (top == null || sl.Unit.Star > top.Unit.Star)) top = sl;
                    if (top != null)
                    {
                        hud.SlotInfo(top, 4);
                        yield return WaitReal(0.4f);
                        Shot("07s_star_tab");
                        yield return WaitReal(0.2f);
                        hud.CloseInfo();
                    }
                    hud.OpenRoster();
                    yield return WaitReal(0.5f);
                    Shot("07r_roster");
                    yield return WaitReal(0.2f);
                    hud.CloseRoster();
                }
                if (!boss && b.Wave == b.Stage.BossWave && b.WaveAge > 9f && hud.ModalKind == null) { boss = true; Shot("08_boss"); }
                if (!rage && b.Wave == b.Stage.RageWave && b.WaveAge > 4f && hud.ModalKind == null) { rage = true; Shot("09_rage"); }
                if (!late && b.Wave >= 10 && b.WaveAge > 8f && hud.ModalKind == null) { late = true; Shot("10_late"); }
                if (b.Time - lastPeriodic > 30f && hud.ModalKind == null)
                {
                    lastPeriodic = b.Time;
                    Shot($"p{periodic++:00}_t{Mathf.RoundToInt(b.Time)}");
                }
                if (b.Phase == Phase.Victory || b.Phase == Phase.Defeat)
                {
                    while (hud.ModalKind != "victory" && hud.ModalKind != "defeat") yield return null;
                    yield return WaitReal(1.4f);
                    Shot(b.Phase == Phase.Victory ? "11_victory" : "11_defeat_skill2");
                    Debug.Log($"[自检] 第一局结果 {b.Phase}，墙 {b.Wall:0}/{b.WallMax:0}，用时 {b.Time:0}s");
                    yield return WaitReal(0.4f);
                    break;
                }
                yield return null;
            }

            // 失败结算：只会召唤的机器人。
            _autoSkill = 0;
            Play(Defs.Level(1));
            while (_battle == null) yield return null;
            _battle.Speed = 3f;
            while (true)
            {
                var b = _battle.B;
                if (b.Phase == Phase.Defeat || b.Phase == Phase.Victory)
                {
                    while (_battle.Hud.ModalKind != "victory" && _battle.Hud.ModalKind != "defeat") yield return null;
                    yield return WaitReal(1.2f);
                    Shot("12_" + (b.Phase == Phase.Defeat ? "defeat" : "victory_skill0"));
                    break;
                }
                yield return null;
            }
            yield return WaitReal(0.5f);
            yield return MetaShots();
            yield return AutoBattle(35, "25_L35");
            yield return AutoBattle(50, "26_L50");
            Debug.Log("[自检] 完成");
            Application.Quit(0);
        }
    }
}
