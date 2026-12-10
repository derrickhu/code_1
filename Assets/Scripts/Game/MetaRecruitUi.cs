using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Liangshan
{
    /// <summary>
    /// 敲锣摇人 v12 旗舰级「宋风水墨金箔 · 五幕全屏守村仪式」：
    /// 1. 彻底清除旧版程序几何线框金圈（fx_magic_seal / fx_halo_ring）与廉价上下分屏托盘；
    /// 2. 全屏采用千里江山宋风暮色山水画卷（gacha_scroll_stage）+ 手绘纯黑底光学反预乘水墨流云（fx_gacha_ink_vortex）、
    ///    天雷裂空（fx_gacha_crack）、水墨彗星（fx_gacha_meteor）与破晓星芒（fx_gacha_burst）；
    /// 3. 单抽与十连统一使用四阶宋风漆器/玉石大立绘卡框（青玉/青花银/紫檀云纹/御赐鎏金龙纹）与玄漆盘金英雄帖卡背；
    /// 4. 传说出货触发 65ms 凝固顿帧「紫极生金 · 天罡逆袭」+ 水墨金箔封神大特写；
    /// 5. 十连采用全屏居中 2×5 漆金牌阵，支持手动逐张点翻、一键全翻与随时右上角跳过，结算大屏直挂「炫耀欧气 · 领 50 星钻」裂变入口。
    /// </summary>
    public static partial class MetaUi
    {
        struct MergedPull
        {
            public HeroId Hero;
            public HeroDef Def;
            public bool AnyNew;
            public int GainShards;
            public int Count;
        }

        public static void RecruitResult(Transform layer, List<Pull> pulls)
        {
            if (layer == null || pulls == null || pulls.Count == 0) return;

            foreach (var pl in pulls)
            {
                var artName = Defs.Hero(pl.Hero).Art;
                if (ArtPack.Has(artName)) ArtPack.Ensure(artName);
            }

            bool skip = S.SkipRecruitAnim != 0;

            if (pulls.Count == 1)
            {
                int r1 = Defs.Hero(pulls[0].Hero).Rarity;
                if (!skip || r1 >= 4)
                    ShowSingleRecruitStage(layer, pulls[0], null, false);
                else
                {
                    Sfx.Play(Snd.Drum, 0.85f);
                    ShowRecruitSummary(layer, pulls, true);
                }
                return;
            }

            if (skip)
            {
                int bestLegendIdx = -1;
                for (int i = 0; i < pulls.Count; i++)
                {
                    if (Defs.Hero(pulls[i].Hero).Rarity >= 4 && (bestLegendIdx < 0 || pulls[i].New))
                        bestLegendIdx = i;
                }
                if (bestLegendIdx >= 0)
                {
                    ShowSingleRecruitStage(layer, pulls[bestLegendIdx], () => ShowRecruitSummary(layer, pulls, true), false);
                    return;
                }
                Sfx.Play(Snd.Drum, 0.85f);
                ShowRecruitSummary(layer, pulls, true);
            }
            else
            {
                ShowTenPullCeremony(layer, pulls, false, false);
            }
        }

        /// <summary>QA 视觉验收直达入口：单抽水墨金箔大特写（跳过前摇直接定格高光态）。</summary>
        public static void ShowSingleRecruitForQa(Transform layer, Pull pl)
        {
            if (layer == null) return;
            ShowSingleRecruitStage(layer, pl, null, true);
        }

        /// <summary>QA 视觉验收直达入口：十连 Act II 破云/逆袭高潮定格（展示九霄光柱+裂空雷纹+速度线+预告横幅）。</summary>
        public static void ShowTenPullClimaxForQa(Transform layer, List<Pull> pulls)
        {
            if (layer == null || pulls == null || pulls.Count == 0) return;
            ShowTenPullClimaxPreview(layer, pulls);
        }

        /// <summary>QA 视觉验收直达入口：十连全屏 2×5 玄漆盘金卡背牌阵（展示史诗紫缝+传说金缝与天幕光雾）。</summary>
        public static void ShowTenPullBacksForQa(Transform layer, List<Pull> pulls)
        {
            if (layer == null || pulls == null || pulls.Count == 0) return;
            ShowTenPullCeremony(layer, pulls, true, false);
        }

        /// <summary>QA 视觉验收直达入口：十连 Act IV 翻牌光爆进行态（展示全品阶翻牌光爆+史诗星芒斩+高品悬念卡背）。</summary>
        public static void ShowTenPullMidFlipForQa(Transform layer, List<Pull> pulls)
        {
            if (layer == null || pulls == null || pulls.Count == 0) return;
            ShowTenPullCeremony(layer, pulls, true, true);
        }

        /// <summary>QA 视觉验收直达入口：十连全屏 2×5 四阶漆器大立绘庆典结算屏。</summary>
        public static void ShowTenPullSummaryForQa(Transform layer, List<Pull> pulls)
        {
            if (layer == null || pulls == null || pulls.Count == 0) return;
            ShowRecruitSummary(layer, pulls, true);
        }

        // ---------------- 公共视觉组件：宋风画卷舞台、九霄光柱/斩击/星芒、四阶漆器卡框 ----------------

        static void SpawnPillarBurst(Transform parent, Vector2 pos, float width, float height, Color col, float dur, float peakAlpha = 0.88f, bool staticPreview = false)
        {
            if (!parent) return;
            var img = Ui.Icon(parent, "ui/fx_summon_pillar", height, pos, "fxPillar");
            img.preserveAspect = false;
            img.rectTransform.sizeDelta = new Vector2(width, height);
            img.color = Color.Lerp(col, Color.white, 0.22f).A(peakAlpha);
            img.raycastTarget = false;
            if (staticPreview) return;
            Tween.Run(img, dur, k =>
            {
                if (!img) return;
                float wScale = k < 0.22f ? Mathf.Lerp(0.35f, 1.18f, Tween.OutCubic(k / 0.22f))
                    : Mathf.Lerp(1.18f, 0.22f, (k - 0.22f) / 0.78f);
                img.rectTransform.localScale = new Vector3(wScale, Mathf.Lerp(0.86f, 1.06f, k), 1f);
                img.color = img.color.A(peakAlpha * (1f - k * k));
            }, () => { if (img) Object.Destroy(img.gameObject); });
        }

        static void SpawnArcSlash(Transform parent, Vector2 pos, float width, float height, Color col, float angleDeg, float dur, float peakAlpha = 0.94f, bool staticPreview = false)
        {
            if (!parent) return;
            var img = Ui.Icon(parent, "ui/fx_arc_slash", width, pos, "fxSlash");
            img.preserveAspect = false;
            img.rectTransform.sizeDelta = new Vector2(width, height);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            img.color = Color.Lerp(col, Color.white, 0.24f).A(peakAlpha);
            img.raycastTarget = false;
            if (staticPreview) return;
            Tween.Run(img, dur, k =>
            {
                if (!img) return;
                float sx = Mathf.Lerp(0.28f, 1.38f, Tween.OutCubic(k));
                float sy = Mathf.Lerp(1.35f, 0.14f, k);
                img.rectTransform.localScale = new Vector3(sx, sy, 1f);
                img.color = img.color.A(peakAlpha * (1f - k * k));
            }, () => { if (img) Object.Destroy(img.gameObject); });
        }

        static void SpawnSpeedLinesPulse(Transform parent, Color col, float peakAlpha, float dur, bool staticPreview = false)
        {
            if (!parent) return;
            float sz = Mathf.Max(1180f, Ui.Height * 0.85f);
            var img = Ui.Icon(parent, "ui/fx_speed_lines", sz, Vector2.zero, "fxSpeedLines");
            img.preserveAspect = false;
            img.rectTransform.sizeDelta = new Vector2(1180f, Mathf.Max(1980f, Ui.Height + 120f));
            img.color = Color.Lerp(col, Color.white, 0.18f).A(peakAlpha);
            img.raycastTarget = false;
            if (staticPreview) return;
            Tween.Run(img, dur, k =>
            {
                if (!img) return;
                img.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1.24f, Tween.OutCubic(k));
                img.color = img.color.A(peakAlpha * (1f - k * k));
            }, () => { if (img) Object.Destroy(img.gameObject); });
        }

        static void SpawnShockBurst(Transform parent, Vector2 pos, float size, Color col, float dur, float peakAlpha = 0.90f, bool staticPreview = false)
        {
            if (!parent) return;
            var img = Ui.Icon(parent, "ui/fx_shock_burst", size, pos, "fxShock");
            img.color = Color.Lerp(col, Color.white, 0.24f).A(peakAlpha);
            img.raycastTarget = false;
            if (staticPreview) return;
            Tween.Run(img, dur, k =>
            {
                if (!img) return;
                img.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.32f, 1.36f, Tween.OutCubic(k));
                img.color = img.color.A(peakAlpha * (1f - k * k));
            }, () => { if (img) Object.Destroy(img.gameObject); });
        }

        static void SpawnStarSparks(Transform parent, Vector2 origin, int count, Color col, float spread, float dur, bool staticPreview = false)
        {
            if (!parent) return;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + (staticPreview ? 0.35f : UnityEngine.Random.Range(-0.28f, 0.28f));
                float dist = staticPreview ? spread * (0.55f + (i % 2) * 0.28f) : spread * UnityEngine.Random.Range(0.58f, 1.15f);
                float sz = staticPreview ? (26f + (i % 3) * 10f) : UnityEngine.Random.Range(22f, 44f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 startPos = staticPreview ? origin + dir * dist : origin + dir * 14f;
                var sp = Ui.Icon(parent, "ui/fx_gold_star", sz, startPos, "fxStar");
                Color sc = Color.Lerp(Color.white, col, (i % 2 == 0) ? 0.26f : 0.56f);
                sp.color = sc.A(staticPreview ? 0.88f : 0.96f);
                sp.raycastTarget = false;
                if (staticPreview) continue;
                Vector2 endPos = origin + dir * dist;
                float spin = UnityEngine.Random.Range(-180f, 180f);
                Tween.Run(sp, dur, k =>
                {
                    if (!sp) return;
                    float e = Tween.OutCubic(k);
                    sp.rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, e);
                    sp.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.25f, k);
                    sp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spin * k);
                    sp.color = sc.A(0.96f * (1f - k * k));
                }, () => { if (sp) Object.Destroy(sp.gameObject); });
            }
        }

        static void SpawnConvergingSpirits(Transform parent, Vector2 center, int count, Color col, float dur)
        {
            if (!parent) return;
            for (int i = 0; i < count; i++)
            {
                float ang0 = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                float rad0 = UnityEngine.Random.Range(380f, 640f);
                float sz = UnityEngine.Random.Range(22f, 42f);
                float delay = (i % 5) * 0.045f;
                Color sc = Color.Lerp(Color.white, col, UnityEngine.Random.Range(0.25f, 0.65f));
                var sp = Ui.Icon(parent, "ui/fx_gold_star", sz, center + new Vector2(Mathf.Cos(ang0), Mathf.Sin(ang0)) * rad0, "spiritWisp");
                sp.color = sc.A(0f);
                sp.raycastTarget = false;
                Tween.Run(sp, dur, k =>
                {
                    if (!sp) return;
                    float e = Tween.InCubic(k) * 0.65f + k * 0.35f;
                    float rad = Mathf.Lerp(rad0, 22f, e);
                    float ang = ang0 + e * 2.15f;
                    sp.rectTransform.anchoredPosition = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;
                    sp.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.25f, Mathf.Sin(k * Mathf.PI));
                    sp.color = sc.A(Mathf.Sin(k * Mathf.PI) * 0.92f);
                }, () => { if (sp) Object.Destroy(sp.gameObject); }, delay);
            }
        }

        static void AttachAmbientCornerStars(Transform card, Vector2 sz, Color col, int rarity, bool staticPreview)
        {
            if (!card || rarity < 3) return;
            Vector2[] corners = rarity >= 4
                ? new[]
                {
                    new Vector2(-sz.x * 0.44f, sz.y * 0.44f),
                    new Vector2(sz.x * 0.44f, sz.y * 0.44f),
                    new Vector2(-sz.x * 0.44f, -sz.y * 0.42f),
                    new Vector2(sz.x * 0.44f, -sz.y * 0.42f),
                }
                : new[]
                {
                    new Vector2(-sz.x * 0.44f, sz.y * 0.44f),
                    new Vector2(sz.x * 0.44f, -sz.y * 0.42f),
                };
            for (int c = 0; c < corners.Length; c++)
            {
                float baseSz = rarity >= 4 ? 32f : 26f;
                var st = Ui.Icon(card, "ui/fx_gold_star", baseSz, corners[c], "cornerStar_" + c);
                Color sc = Color.Lerp(Color.white, col, rarity >= 4 ? 0.25f : 0.48f);
                st.color = sc.A(staticPreview ? (rarity >= 4 ? 0.85f : 0.68f) : 0.72f);
                st.raycastTarget = false;
                if (staticPreview) continue;
                int capturedC = c;
                Tween.Run(st, 999f, k =>
                {
                    if (!st) return;
                    float ph = Mathf.Sin(k * 999f * 4.5f + capturedC * 1.6f);
                    float a = (rarity >= 4 ? 0.56f : 0.38f) + 0.36f * ph;
                    float scF = 0.78f + 0.30f * ph;
                    st.color = sc.A(Mathf.Clamp01(a));
                    st.rectTransform.localScale = Vector3.one * scF;
                });
            }
        }

        static string GachaCardArt(int rarity) =>
            rarity >= 4 ? "ui/gacha_card_gold"
            : rarity == 3 ? "ui/gacha_card_purple"
            : rarity == 2 ? "ui/gacha_card_blue"
            : "ui/gacha_card_green";

        static Color BeamColor(int rarity) =>
            rarity >= 4 ? Pal.Hex("F5B841")
            : rarity == 3 ? Pal.Hex("B870FF")
            : rarity == 2 ? Pal.Hex("5BB4F5")
            : Pal.Hex("5AC896");

        static void SafeReplaceOverlay(Transform layer, string name)
        {
            if (layer == null) return;
            var old = layer.Find(name);
            if (old == null) return;
            old.name += "_replaced";
            old.gameObject.SetActive(false);
            Object.Destroy(old.gameObject);
        }

        /// <summary>全屏等比铺满千里江山宋风暮色画卷，彻底消除 19.5:9 全面屏底部黑边与硬切缝。</summary>
        static RectTransform BuildScrollStage(Transform root, out Image stageBg, out Image tintVeil)
        {
            float uiH = Ui.Height;
            var world = Ui.Rect(root, "stageWorld");
            world.anchorMin = Vector2.zero;
            world.anchorMax = Vector2.one;
            world.offsetMin = world.offsetMax = Vector2.zero;

            // 等比 cover 铺满 1080×uiH（源图 1080×1920）
            float scale = Mathf.Max(1080f / 1080f, (uiH + 40f) / 1920f);
            float bgW = 1080f * scale;
            float bgH = 1920f * scale;
            stageBg = Ui.Box(world, new Vector2(bgW, bgH), Vector2.zero, Color.white, Art.Img("gacha_scroll_stage"), "scrollBg");
            stageBg.type = Image.Type.Simple;
            stageBg.raycastTarget = false;

            // 顶部/底部柔和暗晕，确保抬头与底部按钮高对比可读
            var topVig = Ui.Box(world, new Vector2(1480f, 520f), new Vector2(0f, uiH * 0.5f - 90f),
                new Color(0.02f, 0.04f, 0.08f, 0.72f), Art.SoftDot, "topVig");
            topVig.raycastTarget = false;
            var botVig = Ui.Box(world, new Vector2(1580f, 640f), new Vector2(0f, -uiH * 0.5f + 120f),
                new Color(0.02f, 0.04f, 0.08f, 0.82f), Art.SoftDot, "botVig");
            botVig.raycastTarget = false;

            // 稀缺度情绪氛围薄幕
            var veilRt = Ui.Fill(world, new Color(0.03f, 0.05f, 0.10f, 0.24f), false, "tintVeil");
            tintVeil = veilRt.GetComponent<Image>();

            return world;
        }

        static void PlaceSkillDesc(RectTransform card, string desc, Vector2 anchor)
        {
            desc = desc ?? "";
            string lineA = desc, lineB = "";
            int cut = desc.IndexOf('，');
            if (cut >= 6 && cut <= desc.Length - 4)
            {
                lineA = desc.Substring(0, cut);
                lineB = desc.Substring(cut + 1).TrimStart();
            }
            bool two = lineB.Length > 0;
            var a = Ui.Outlined(card, lineA, 22, Pal.Hex("DCEEFF"),
                anchor + new Vector2(0, two ? 18f : 0f), new Vector2(610, two ? 34 : 68), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);
            a.horizontalOverflow = two ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
            a.verticalOverflow = VerticalWrapMode.Overflow;
            a.lineSpacing = 0.92f;
            if (!two) return;
            var b = Ui.Outlined(card, lineB, 22, Pal.Hex("DCEEFF"),
                anchor + new Vector2(0, -20f), new Vector2(610, 34), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);
            b.horizontalOverflow = HorizontalWrapMode.Overflow;
            b.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static void SpawnGoldLeafEmbers(Transform root, int count, Color baseCol, bool staticPreview = false)
        {
            var holder = Ui.Rect(root, "goldEmbers");
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = holder.offsetMax = Vector2.zero;

            for (int i = 0; i < count; i++)
            {
                float x0 = UnityEngine.Random.Range(-490f, 490f);
                float y0 = UnityEngine.Random.Range(-760f, 640f);
                float sz = UnityEngine.Random.Range(10f, 24f);
                float dur = UnityEngine.Random.Range(3.2f, 5.4f);
                float sway = UnityEngine.Random.Range(18f, 46f);
                float ph = UnityEngine.Random.Range(0f, 6.28f);
                Color ec = Color.Lerp(baseCol, Pal.Hex("FFF6D2"), UnityEngine.Random.Range(0.28f, 0.78f));
                var sp = Ui.Box(holder, new Vector2(sz, sz * UnityEngine.Random.Range(0.55f, 0.95f)), new Vector2(x0, y0),
                    ec.A(staticPreview ? 0.58f : 0.62f), Art.SoftDot, "ember");
                sp.rectTransform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(0f, 360f));
                sp.raycastTarget = false;
                if (staticPreview) continue;
                Tween.Run(sp, 999f, k =>
                {
                    float t = (k * 999f + ph) % dur / dur;
                    float cy = Mathf.Lerp(-820f, 820f, t);
                    float cx = x0 + Mathf.Sin(t * Mathf.PI * 2f + ph) * sway;
                    sp.rectTransform.anchoredPosition = new Vector2(cx, cy);
                    sp.color = ec.A(Mathf.Sin(t * Mathf.PI) * 0.68f);
                });
            }
        }

        static void SweepCardShine(RectTransform cardFace, Vector2 sz, float peakAlpha = 0.72f, float delay = 0f)
        {
            var clip = Ui.Rect(cardFace, "shineClip");
            clip.sizeDelta = new Vector2(sz.x * 0.84f, sz.y * 0.86f);
            clip.gameObject.AddComponent<RectMask2D>();
            var bar = Ui.Icon(clip, "ui/gacha_shine_bar", sz.y * 1.15f, new Vector2(-sz.x * 0.9f, 0f), "shine");
            bar.preserveAspect = false;
            bar.rectTransform.sizeDelta = new Vector2(sz.x * 0.55f, sz.y * 1.15f);
            bar.color = new Color(1f, 0.96f, 0.84f, peakAlpha);
            bar.raycastTarget = false;
            Tween.Run(bar, 0.44f, k =>
            {
                if (bar) bar.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-sz.x * 0.9f, sz.x * 0.9f, Tween.OutCubic(k)), 0f);
            }, () => { if (clip) Object.Destroy(clip.gameObject); }, delay);
        }

        /// <summary>
        /// 统一四阶宋风漆器/玉石大立绘英雄卡（无任何几何圆框！立绘占卡面约 68%，一眼 0.1 秒辨清稀有度）。
        /// </summary>
        static RectTransform BuildLacquerHeroCard(
            Transform parent,
            HeroDef d,
            bool isNew,
            int gainShards,
            Vector2 sz,
            bool showShardBar,
            Action onTap,
            float shineDelay = 0.2f,
            bool staticPreview = false)
        {
            int tier = HeroTier(d.Rarity);
            Color qCol = BeamColor(d.Rarity);

            var card = Ui.Rect(parent, "lacquerCard_" + d.Id);
            card.sizeDelta = sz;

            // 高品卡背柔和大气光雾（无硬边、无刺猬圈）
            if (tier >= 2)
            {
                var aura = Ui.Box(card, new Vector2(sz.x * 1.32f, sz.y * 1.24f), new Vector2(0f, 2f),
                    qCol.A(tier >= 3 ? 0.52f : 0.30f), Art.SoftDot, "aura");
                aura.raycastTarget = false;
                if (!staticPreview)
                {
                    Tween.Run(aura, 999f, k =>
                    {
                        float a = (tier >= 3 ? 0.40f : 0.22f) + (tier >= 3 ? 0.14f : 0.08f) * Mathf.Sin(k * 999f * 2.8f);
                        if (aura) aura.color = qCol.A(a);
                    });
                }
            }

            // 漆器/玉石专属卡框与氛围暗底（384×512 高清手绘资产）
            var frame = Ui.Icon(card, GachaCardArt(d.Rarity), Mathf.Max(sz.x, sz.y), Vector2.zero, "frame");
            frame.preserveAspect = true;
            frame.rectTransform.sizeDelta = sz;

            // 内框裁剪舞台（干净柔和的背光雾 + 贴地脚影 + 超大高清乡亲立绘）
            var inner = Ui.Rect(card, "inner");
            inner.sizeDelta = new Vector2(sz.x * 0.78f, sz.y * 0.78f);
            inner.anchoredPosition = new Vector2(0f, sz.y * 0.01f);
            inner.gameObject.AddComponent<RectMask2D>();

            if (tier >= 2)
            {
                var inMist = Ui.Box(inner, new Vector2(sz.x * 0.92f, sz.y * 0.64f), new Vector2(0f, sz.y * 0.04f),
                    qCol.A(tier >= 3 ? 0.34f : 0.22f), Art.SoftDot, "inMist");
                inMist.raycastTarget = false;
            }

            var foot = Ui.Box(inner, new Vector2(sz.x * 0.50f, sz.y * 0.075f), new Vector2(0f, -sz.y * 0.16f),
                new Color(0.02f, 0.02f, 0.05f, 0.46f), Art.GroundShadow, "foot");
            foot.raycastTarget = false;

            var frames = Art.Frames(d.Art);
            float heroDraw = sz.y * 0.56f;
            float heroOffY = -sz.y * 0.18f;
            if (frames != null && frames.Length > 0 && AnimMeta.Info.TryGetValue(d.Art, out var am))
            {
                heroDraw = (sz.y * 0.43f) / Mathf.Max(0.28f, am.Body);
                heroOffY = (0.5f - am.Foot) * heroDraw - sz.y * 0.17f;
            }
            var artImg = Ui.Icon(inner, d.Art, heroDraw, new Vector2(0f, heroOffY), "heroArt");
            if (frames != null && frames.Length > 0) artImg.sprite = frames[0];
            artImg.raycastTarget = false;

            if (!staticPreview)
                SweepCardShine(card, sz, tier >= 3 ? 0.78f : tier >= 2 ? 0.56f : 0.32f, shineDelay);

            // 左上精致职业圆章（高品龙首金框微向内收 4%，避免与龙冠花丝相擦）
            float rSz = sz.x * (tier >= 3 ? 0.172f : 0.185f);
            Vector2 rPos = new Vector2(-sz.x * (tier >= 3 ? 0.31f : 0.30f), sz.y * (tier >= 3 ? 0.31f : 0.33f));
            Ui.Box(card, Vector2.one * (rSz + 4f), rPos, Pal.Hex("F5DFAA").A(0.92f), Art.Circle).raycastTarget = false;
            Ui.Box(card, Vector2.one * rSz, rPos, RoleColor(d.Kind), Art.Circle).raycastTarget = false;
            Ui.Icon(card, RoleArt(d.Kind), rSz * 0.74f, rPos).raycastTarget = false;

            // 右上角标（新入伙红印 / 碎片转化胶囊）
            if (isNew && gainShards <= 0)
            {
                Badge(card, "新!", Pal.Red, new Vector2(sz.x * 0.32f, sz.y * 0.12f),
                    new Vector2(sz.x * 0.25f, sz.y * (tier >= 3 ? 0.32f : 0.34f)), Mathf.Max(16, Mathf.RoundToInt(sz.x * 0.10f)));
            }
            else if (gainShards > 0)
            {
                var spPill = Ui.Rect(card, "spPill");
                spPill.anchoredPosition = new Vector2(sz.x * 0.18f, sz.y * 0.34f);
                spPill.sizeDelta = new Vector2(sz.x * 0.46f, sz.y * 0.115f);
                Ui.Box(spPill, spPill.sizeDelta, Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.88f), Art.Pill).raycastTarget = false;
                Ui.Icon(spPill, "ic_shard", sz.x * 0.125f, new Vector2(-sz.x * 0.135f, 0f)).raycastTarget = false;
                Ui.Outlined(spPill, $"+{gainShards}", Mathf.Max(15, Mathf.RoundToInt(sz.x * 0.098f)), Pal.Hex("FFE78A"),
                    new Vector2(sz.x * 0.055f, 0f), new Vector2(sz.x * 0.32f, sz.y * 0.115f), Pal.Ink, 1.5f).raycastTarget = false;
                if (isNew)
                {
                    Badge(card, "新!", Pal.Red, new Vector2(sz.x * 0.28f, sz.y * 0.105f),
                        new Vector2(sz.x * 0.27f, sz.y * 0.22f), Mathf.Max(14, Mathf.RoundToInt(sz.x * 0.09f)));
                }
            }

            // 底部玄漆名牌条（清晰高对比）
            float nameY = showShardBar ? -sz.y * 0.25f : -sz.y * 0.315f;
            var namePlate = Ui.Box(card, new Vector2(sz.x * 0.78f, sz.y * 0.145f), new Vector2(0f, nameY),
                new Color(0.04f, 0.06f, 0.11f, 0.86f), Art.RoundedSmall, "namePlate");
            namePlate.raycastTarget = false;
            Ui.Box(card, new Vector2(sz.x * 0.72f, 2f), new Vector2(0f, nameY + sz.y * 0.072f),
                qCol.A(tier >= 3 ? 0.80f : 0.45f), Art.White).raycastTarget = false;
            Color nameCol = tier >= 3 ? Pal.Hex("FFE99A") : tier == 2 ? Pal.Hex("F2DAFF") : Color.white;
            Ui.Outlined(card, d.Name, Mathf.Max(18, Mathf.RoundToInt(sz.x * 0.125f)), nameCol,
                new Vector2(0f, nameY), new Vector2(sz.x * 0.76f, sz.y * 0.14f), Pal.Ink, 1.8f).raycastTarget = false;

            // 底部微型碎片进度条（结算大屏开启）
            if (showShardBar)
            {
                int lv = S.HeroLv[(int)d.Id];
                int need = Meta.ShardCost(lv);
                int curShards = S.Shards[(int)d.Id];
                int prevShards = Mathf.Max(0, curShards - gainShards);
                bool max = lv >= Meta.MaxHeroLv;
                bool can = Meta.CanLevel(S, d.Id);
                float bw = sz.x * 0.56f;
                float bh = Mathf.Max(16f, sz.y * 0.068f);
                float by = -sz.y * 0.375f;
                float bx = sz.x * 0.06f;
                float f0 = max ? 1f : Mathf.Clamp01(prevShards / (float)Mathf.Max(1, need));
                float f1 = max ? 1f : Mathf.Clamp01(curShards / (float)Mathf.Max(1, need));
                var fillRt = Bar(card, new Vector2(bx, by), new Vector2(bw, bh), f1, ShardFill(max, can),
                    max ? "满级" : $"{curShards}/{need}");
                if (!staticPreview) GrowBar(fillRt, f0, f1, bw, bh, 0.45f, shineDelay);

                var lvPos = new Vector2(bx - bw * 0.5f - sz.x * 0.085f, by);
                Ui.Box(card, Vector2.one * (bh + 8f), lvPos, Pal.Hex("121B28"), Art.Circle).raycastTarget = false;
                Ui.Box(card, Vector2.one * (bh + 4f), lvPos, tier >= 3 ? Pal.Hex("FFE288") : Pal.Hex("C8D8E8"), Art.Circle).raycastTarget = false;
                Ui.Box(card, Vector2.one * bh, lvPos, Pal.Hex("1D2B3D"), Art.Circle).raycastTarget = false;
                Ui.Outlined(card, lv.ToString(), Mathf.Max(13, Mathf.RoundToInt(bh * 0.68f)), Color.white,
                    lvPos, new Vector2(bh + 12f, bh + 4f), Pal.Hex("101A24"), 1.2f).raycastTarget = false;

                if (can)
                    Ui.Breathe(Ui.UpgradeMark(card, Mathf.Max(22f, sz.x * 0.135f), new Vector2(bx + bw * 0.5f + sz.x * 0.06f, by + 2f)), 3f);
            }

            if (onTap != null)
            {
                var hit = Ui.Box(card, sz, Vector2.zero, new Color(0f, 0f, 0f, 0f), Art.White, "cardHit");
                Ui.Tap(hit, onTap, card);
            }
            return card;
        }

        // =========================================================================================
        // 单抽 & 传说全屏水墨金箔封神大特写（零几何圆框！全屏千里江山画卷 + 手绘水墨祥云气旋）
        // =========================================================================================

        static void ShowSingleRecruitStage(
            Transform layer,
            Pull pl,
            Action onChainSummary,
            bool instantQa,
            string overlayName = "fx_pulls",
            bool tenPullSpotlight = false,
            Action onSkipAll = null)
        {
            var d = Defs.Hero(pl.Hero);
            int r = d.Rarity;
            int tier = HeroTier(r);
            Color trueCol = BeamColor(r);
            Color hotCol = Color.Lerp(trueCol, Color.white, 0.72f);

            SafeReplaceOverlay(layer, overlayName);

            var root = Ui.Rect(layer, overlayName);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            if (!instantQa) Tween.Fade(cg, 0f, 1f, tenPullSpotlight ? 0.10f : 0.14f);
            var block = Ui.Fill(root, new Color(0.02f, 0.03f, 0.06f, 1f), true, "block");
            root.SetAsLastSibling();

            float uiH = Ui.Height;
            var stageWorld = BuildScrollStage(root, out _, out var tintVeil);

            // 中央手绘宋风水墨祥云流金气旋 + 淡雅竖直天柱背光（完全替代旧版几何圆框！）
            float heroCenterY = 216f;
            var vortexHolder = Ui.Rect(stageWorld, "inkVortex");
            vortexHolder.anchoredPosition = new Vector2(0f, heroCenterY);

            var mistBack = Ui.Box(vortexHolder, new Vector2(820f, 660f), Vector2.zero,
                trueCol.A(instantQa ? (r >= 4 ? 0.36f : 0.26f) : 0f), Art.SoftDot, "mistBack");
            mistBack.raycastTarget = false;

            // 高品英雄背后常驻一道通透的竖直微光天柱，定格态也自带史诗/传说圣光感
            Image ambientPillar = null;
            if (r >= 3)
            {
                ambientPillar = Ui.Icon(vortexHolder, "ui/fx_summon_pillar", uiH + 200f, new Vector2(0f, 40f), "ambientPillar");
                ambientPillar.preserveAspect = false;
                ambientPillar.rectTransform.sizeDelta = new Vector2(r >= 4 ? 320f : 230f, uiH + 200f);
                ambientPillar.color = Color.Lerp(Color.white, trueCol, 0.42f).A(instantQa ? (r >= 4 ? 0.24f : 0.17f) : 0f);
                ambientPillar.raycastTarget = false;
            }

            var inkSwirl = Ui.Icon(vortexHolder, "ui/fx_gacha_ink_vortex", r >= 4 ? 760f : 650f, Vector2.zero, "inkSwirl");
            inkSwirl.color = Color.Lerp(Color.white, trueCol, r >= 4 ? 0.35f : 0.55f).A(instantQa ? (r >= 4 ? 0.88f : 0.72f) : 0f);
            inkSwirl.raycastTarget = false;

            float swirlSpin = instantQa ? 0f : 14f;
            float swirlAng = 0f, swirlLastK = 0f;
            if (!instantQa)
            {
                Tween.Run(inkSwirl, 999f, k =>
                {
                    float dt = (k - swirlLastK) * 999f;
                    swirlLastK = k;
                    swirlAng += dt * swirlSpin;
                    inkSwirl.rectTransform.localRotation = Quaternion.Euler(0, 0, swirlAng);
                    float breathe = 1f + 0.035f * Mathf.Sin(k * 999f * 1.8f);
                    vortexHolder.localScale = Vector3.one * breathe;
                });
            }

            var heroLayer = Ui.Rect(stageWorld, "heroLayer");
            heroLayer.anchorMin = Vector2.zero;
            heroLayer.anchorMax = Vector2.one;
            heroLayer.offsetMin = heroLayer.offsetMax = Vector2.zero;

            var hudLayer = Ui.Rect(root, "singleHud");
            hudLayer.anchorMin = Vector2.zero;
            hudLayer.anchorMax = Vector2.one;
            hudLayer.offsetMin = hudLayer.offsetMax = Vector2.zero;

            var flash = Ui.Fill(root, Color.white.A(0f), false, "flash");
            var flashImg = flash.GetComponent<Image>();

            var skipBtn = Ui.Top(root, 412f, Ui.SafeTop + 60f, new Vector2(176f, 66f), "skipSingleBtn");
            var skipFace = Ui.Box(skipBtn, new Vector2(176f, 66f), Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.76f), Art.Pill, "face");
            Ui.Box(skipBtn, new Vector2(172f, 62f), Vector2.zero, Pal.Hex("F2D28B").A(0.20f), Art.Pill).raycastTarget = false;
            Ui.Outlined(skipBtn, "跳过 ›", 26, Pal.Hex("FFF4D2"), Vector2.zero, new Vector2(150f, 52f), Pal.Ink, 1.8f).raycastTarget = false;
            if (instantQa && onChainSummary == null && !tenPullSpotlight) skipBtn.gameObject.SetActive(false);

            void Flash(Color c, float peak, float dur)
            {
                if (!flashImg || instantQa) return;
                flash.SetAsLastSibling();
                if (skipBtn) skipBtn.SetAsLastSibling();
                Tween.Run(flashImg, dur, k => { if (flashImg) flashImg.color = c.A(peak * (1f - Tween.OutCubic(k))); });
            }

            void Shake(float amp, float dur = 0.24f)
            {
                if (instantQa) return;
                Tween.Run(stageWorld, dur, k =>
                {
                    float damp = 1f - k;
                    stageWorld.anchoredPosition = new Vector2(Mathf.Sin(k * 52f) * amp * damp, Mathf.Cos(k * 42f) * amp * 0.7f * damp);
                }, () => { if (stageWorld) stageWorld.anchoredPosition = Vector2.zero; });
            }

            bool revealed = false, closed = false, canTapDismiss = false;
            int seqTok = 0;

            void CloseStage()
            {
                if (closed) return;
                closed = true;
                MetaFx.Dismiss(root);
                onChainSummary?.Invoke();
            }

            void SkipAllFromStage()
            {
                if (closed) return;
                if (onSkipAll != null)
                {
                    closed = true;
                    MetaFx.Dismiss(root);
                    onSkipAll.Invoke();
                    return;
                }
                CloseStage();
            }

            void DoFinalReveal()
            {
                if (revealed || closed || !root) return;
                revealed = true;
                seqTok++;
                swirlSpin = 10f;
                if (skipBtn && onChainSummary == null && !tenPullSpotlight) skipBtn.gameObject.SetActive(false);

                // 柔和暮色暗幕托起英雄，绝不糊白光
                tintVeil.color = r >= 4
                    ? new Color(0.08f, 0.05f, 0.02f, 0.28f)
                    : r == 3 ? new Color(0.06f, 0.03f, 0.11f, 0.26f) : new Color(0.02f, 0.05f, 0.10f, 0.22f);

                mistBack.color = trueCol.A(r >= 4 ? 0.38f : r == 3 ? 0.30f : 0.20f);
                inkSwirl.color = Color.Lerp(Color.white, trueCol, r >= 4 ? 0.26f : 0.48f).A(r >= 4 ? 0.92f : 0.76f);
                if (ambientPillar)
                    ambientPillar.color = Color.Lerp(Color.white, trueCol, 0.42f).A(r >= 4 ? 0.26f : 0.18f);

                // 揭晓高潮瞬爆：天柱冲霄 + 破晓星芒 + 横斩流光 + 动漫速度线 + 四角星辉！
                if (!instantQa)
                {
                    Flash(Color.Lerp(trueCol, Color.white, 0.65f), r >= 4 ? 0.86f : r == 3 ? 0.56f : 0.36f, r >= 4 ? 0.42f : 0.30f);
                    if (r >= 3)
                    {
                        SpawnPillarBurst(heroLayer, new Vector2(0f, heroCenterY + 60f), r >= 4 ? 440f : 320f, uiH + 260f, trueCol, r >= 4 ? 0.56f : 0.44f, r >= 4 ? 0.92f : 0.78f);
                        SpawnSpeedLinesPulse(stageWorld, trueCol, r >= 4 ? 0.60f : 0.40f, r >= 4 ? 0.52f : 0.38f);
                        SpawnArcSlash(heroLayer, new Vector2(0f, heroCenterY), r >= 4 ? 1160f : 960f, r >= 4 ? 118f : 86f, trueCol, r >= 4 ? -11f : 9f, 0.34f);
                        if (r >= 4)
                            SpawnArcSlash(heroLayer, new Vector2(0f, heroCenterY), 1080f, 82f, Pal.Hex("FFF4C0"), 14f, 0.30f, 0.84f);
                    }
                    else
                    {
                        SpawnShockBurst(heroLayer, new Vector2(0f, heroCenterY), 520f, trueCol, 0.32f, 0.82f);
                    }
                    var burst = Ui.Icon(heroLayer, "ui/fx_gacha_burst", r >= 4 ? 940f : 760f, new Vector2(0f, heroCenterY), "dawnBurst");
                    burst.color = Color.Lerp(Color.white, trueCol, 0.35f).A(0.95f);
                    burst.raycastTarget = false;
                    Tween.Run(burst, 0.44f, k =>
                    {
                        if (!burst) return;
                        burst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.38f, Tween.OutCubic(k));
                        burst.color = burst.color.A(0.95f * (1f - k * k));
                    }, () => { if (burst) Object.Destroy(burst.gameObject); });

                    SpawnStarSparks(heroLayer, new Vector2(0f, heroCenterY), r >= 4 ? 12 : r == 3 ? 8 : 5, trueCol, r >= 4 ? 360f : 260f, 0.48f);

                    Shake(r >= 4 ? 13f : r == 3 ? 7f : 3.5f, 0.28f);
                    Haptic(root, r >= 4 ? 3 : r == 3 ? 2 : 1);
                    Sfx.Play(r >= 4 ? Snd.Jackpot : r == 3 ? Snd.Unlock : Snd.Reveal, r >= 4 ? 1f : 0.88f);
                    if (tenPullSpotlight)
                        Tween.Run(root, 0.36f, _ => { }, () => { canTapDismiss = true; });
                }

                // 飘散宋风金箔余烬（告别旧版廉价五颜六色彩纸条！）
                SpawnGoldLeafEmbers(stageWorld, r >= 4 ? 32 : 18, r >= 4 ? Pal.Hex("FFD76E") : trueCol, instantQa);

                // 1) 顶部宋风匾额 / 天罡冠冕
                float topSafe = uiH * 0.5f - Ui.SafeTop;
                float headerY = Mathf.Min(topSafe - 110f, 670f);
                var hdr = Ui.Rect(hudLayer, "revealHeader");
                hdr.anchoredPosition = new Vector2(0f, headerY);
                if (r >= 4)
                {
                    hdr.sizeDelta = new Vector2(820f, 168f);
                    Ui.Box(hdr, new Vector2(860f, 200f), Vector2.zero, Pal.Hex("FFB82E").A(0.32f), Art.SoftDot).raycastTarget = false;
                    var cImg = Ui.Icon(hdr, "ui/gacha_sum_crown", 820f, Vector2.zero, "crownArt");
                    cImg.preserveAspect = false;
                    cImg.rectTransform.sizeDelta = new Vector2(820f, 168f);
                    cImg.raycastTarget = false;
                    Ui.Outlined(hdr, pl.New ? "天罡降世" : "传说再临", 58, Pal.Hex("FFFBE2"),
                        new Vector2(0, -12), new Vector2(520, 76), Pal.Hex("4E1804"), 3.2f);
                }
                else
                {
                    hdr.sizeDelta = new Vector2(500f, 76f);
                    Ui.Skin(hdr, "gacha_oct_badge", new Vector2(500f, 76f), Vector2.zero, -1f);
                    Ui.Outlined(hdr, pl.New ? $"新乡亲入伙 · {RarityName(r)}" : $"招贤纳士 · {RarityName(r)}乡亲",
                        32, Pal.Hex("FFF3C4"), new Vector2(0, 1), new Vector2(460, 56), Pal.Ink, 2.2f);
                }
                if (!instantQa) Tween.Pop(hdr, 0.24f);

                // 2) 中央大舞台：水墨云台 + 400px 巨幅高清乡亲立绘 + 高定玄金铭牌（零几何金圈！）
                var heroStage = Ui.Rect(heroLayer, "heroSpotlight");
                heroStage.anchoredPosition = new Vector2(0f, heroCenterY - 120f);
                heroStage.sizeDelta = new Vector2(520f, 520f);

                // 贴地柔和暖光影
                Ui.Box(heroStage, new Vector2(280f, 56f), new Vector2(0f, -12f),
                    new Color(0.03f, 0.02f, 0.04f, 0.56f), Art.GroundShadow, "footShadow").raycastTarget = false;
                Ui.Box(heroStage, new Vector2(360f, 96f), new Vector2(0f, 6f),
                    trueCol.A(0.28f), Art.SoftDot, "footGlow").raycastTarget = false;

                var idleFrames = Art.Frames(d.Art);
                float revDraw = r >= 4 ? 416f : 386f;
                Vector2 revPos = Vector2.zero;
                if (idleFrames != null && idleFrames.Length > 0 && AnimMeta.Info.TryGetValue(d.Art, out var revMeta))
                {
                    revDraw = (r >= 4 ? 276f : 254f) / Mathf.Max(0.28f, revMeta.Body);
                    revPos = new Vector2(0f, (0.5f - revMeta.Foot) * revDraw - 178f);
                }

                var heroHolder = Ui.Rect(heroStage, "heroHolder");
                heroHolder.anchoredPosition = new Vector2(0f, 174f);
                heroHolder.sizeDelta = new Vector2(420f, 420f);

                var heroImg = Ui.Icon(heroHolder, d.Art, revDraw, revPos, "heroArt");
                if (idleFrames != null && idleFrames.Length > 0) heroImg.sprite = idleFrames[0];
                heroImg.raycastTarget = false;

                if (!instantQa)
                {
                    heroHolder.localScale = Vector3.one * 0.72f;
                    Tween.Run(heroHolder, 0.24f, k =>
                    {
                        float s = Tween.OutBack(k);
                        heroHolder.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, s);
                    }, () =>
                    {
                        if (!heroHolder) return;
                        Tween.Run(heroHolder, 999f, k =>
                        {
                            heroHolder.anchoredPosition = new Vector2(0f, 174f + 5f * Mathf.Sin(k * 999f * 3.6f));
                            var curIdle = Art.Frames(d.Art);
                            if (curIdle != null && curIdle.Length > 1)
                                heroImg.sprite = curIdle[Mathf.FloorToInt(k * 999f * 6f) % curIdle.Length];
                        });
                    });
                }

                // 头顶高定宋风铭牌（位于英雄上方、冠冕下方，间距清爽不拥挤）
                var plaque = Ui.Rect(hudLayer, "heroPlaque");
                plaque.anchoredPosition = new Vector2(0f, heroCenterY + 264f);
                plaque.sizeDelta = new Vector2(468f, 90f);
                var pImg = Ui.Icon(plaque, "ui/fx_hero_plaque", 468f, Vector2.zero, "pBg");
                pImg.preserveAspect = false;
                pImg.rectTransform.sizeDelta = new Vector2(468f, 90f);
                pImg.raycastTarget = false;

                var tagPill = Ui.Rect(plaque, "qTag");
                tagPill.anchoredPosition = new Vector2(0f, 46f);
                tagPill.sizeDelta = new Vector2(180f, 34f);
                Ui.Box(tagPill, new Vector2(180f, 32f), Vector2.zero, QualBanner(tier), Art.Pill).raycastTarget = false;
                Ui.Outlined(tagPill, $"{RarityName(r)} · {d.Role}", 20, Color.white, Vector2.zero, new Vector2(174f, 32f), QualStroke(tier), 1.6f);

                string fullTitle = !string.IsNullOrEmpty(d.Nick) ? $"<color=#FFE28A>「{d.Nick}」</color>{d.Name}" : d.Name;
                Ui.Outlined(plaque, fullTitle, 32, Color.white, new Vector2(0, -4), new Vector2(420, 52), Pal.Ink, 2.3f);
                if (pl.New) Badge(plaque, "新入伙!", Pal.Red, new Vector2(104, 34), new Vector2(176, 40), 19);
                if (!instantQa) Tween.Pop(plaque, 0.20f, 0.04f);

                // 3) 下半区：绝学名帖 + 碎片/信物条 + 底部按钮（自适应 9:16 & 19.5:9，绝不留底部大黑洞！）
                float botSafe = -uiH * 0.5f + Ui.SafeBottom;
                bool hasBrag = onChainSummary == null && !tenPullSpotlight
                    && !(Meta.InCoreGuide(S) && pl.Hero == Meta.GuideFirstHero && S.GuideStage <= Meta.GuideRecruitDone)
                    && r >= 3 && Meta.CanShareHeroBrag(S, Profile.Today);
                float btnY = Mathf.Max(botSafe + (hasBrag ? 196f : 118f), -650f);
                float rewardY = btnY + 188f;
                float skillCardH = (r >= 4 && !string.IsNullOrEmpty(d.UltName)) ? 156f : 190f;
                float skillY = rewardY + 84f + skillCardH * 0.5f;

                var skillCard = Ui.Rect(hudLayer, "skillCard");
                skillCard.anchoredPosition = new Vector2(0f, skillY);
                if (r >= 4 && !string.IsNullOrEmpty(d.UltName))
                {
                    skillCard.sizeDelta = new Vector2(880f, skillCardH);
                    Ui.Skin(skillCard, "gacha_dock_gold", new Vector2(880f, skillCardH), Vector2.zero, 0.72f);
                    var uSlot = Slot(skillCard, "slot_orange", 104f, new Vector2(-354f, 0f));
                    if (!string.IsNullOrEmpty(d.UltIcon)) Ui.Icon(uSlot.transform, d.UltIcon, 78f, Vector2.zero);
                    Badge(skillCard, "天罡大招", Pal.Red, new Vector2(114f, 32f), new Vector2(-354f, 54f), 18);
                    string tipFlat = string.IsNullOrEmpty(d.UltTip) ? d.Desc : d.UltTip.Replace("\n", "，");
                    var ultTitle = Ui.Outlined(skillCard, $"【{d.UltName}】 <size=22><color=#FFE6A0>招牌：{d.AtkName}</color></size>",
                        28, Pal.Hex("FFF4C2"), new Vector2(46f, 24f), new Vector2(650f, 42f), Pal.Ink, 2.0f, TextAnchor.MiddleLeft);
                    ultTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var ultTip = Ui.Outlined(skillCard, tipFlat, 23, Pal.Hex("E6F2FF"),
                        new Vector2(46f, -24f), new Vector2(650f, 40f), Pal.Ink, 1.6f, TextAnchor.MiddleLeft);
                    ultTip.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                else
                {
                    var kit = HeroKits.Of(d.Id);
                    skillCard.sizeDelta = new Vector2(860f, skillCardH);
                    Ui.Skin(skillCard, r == 3 ? "gacha_dock_purple" : "gacha_tray", new Vector2(860f, skillCardH), Vector2.zero, 0.70f);
                    var aSlot = Slot(skillCard, RaritySlot(r), 104f, new Vector2(-346f, 2f));
                    Ui.Icon(aSlot.transform, kit.FinisherIcon, 78f, Vector2.zero);
                    Badge(skillCard, "本命奥义", Pal.Hex("C48A14"), new Vector2(110f, 30f), new Vector2(-346f, 56f), 17);
                    var skillTitle = Ui.Outlined(skillCard, $"【{kit.FinisherName}】 <size=21><color=#FFE6A0>绝技：{kit.SigName}</color></size>",
                        27, Pal.Hex("FFE89E"), new Vector2(48f, 48f), new Vector2(630f, 42f), Pal.Ink, 1.9f, TextAnchor.MiddleLeft);
                    skillTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
                    PlaceSkillDesc(skillCard, kit.TraitDesc, new Vector2(48f, -10f));
                }
                if (!instantQa) Tween.Pop(skillCard, 0.24f, 0.06f);

                var rewardStrip = Ui.Rect(hudLayer, "rewardStrip");
                rewardStrip.anchoredPosition = new Vector2(0f, rewardY);
                rewardStrip.sizeDelta = new Vector2(880f, 134f);
                Ui.Box(rewardStrip, new Vector2(880f, 130f), Vector2.zero, new Color(0.04f, 0.07f, 0.13f, 0.88f), Art.Rounded).raycastTarget = false;
                Ui.Box(rewardStrip, new Vector2(874f, 2f), new Vector2(0f, 64f), trueCol.A(0.62f), Art.White).raycastTarget = false;

                int lv = S.HeroLv[(int)pl.Hero];
                int need = Meta.ShardCost(lv);
                int curShards = S.Shards[(int)pl.Hero];
                int prevShards = Mathf.Max(0, curShards - pl.Shards);
                bool max = lv >= Meta.MaxHeroLv;
                bool canUp = Meta.CanLevel(S, pl.Hero);

                string gainHeadline = pl.New
                    ? $"<color=#FFE678>全新入伙幸福村！</color> 当前 Lv.{lv}"
                    : $"已拥有乡亲 · 转化{RarityName(r)}碎片 <color=#FFE678>+{pl.Shards}</color>";
                Ui.Outlined(rewardStrip, gainHeadline, 25, Color.white, new Vector2(-152f, 28f), new Vector2(510f, 36f), Pal.Ink, 1.8f, TextAnchor.MiddleLeft);

                const float barW = 360f, barH = 24f, barX = -200f, barY = -22f;
                float f0 = max ? 1f : Mathf.Clamp01(prevShards / (float)Mathf.Max(1, need));
                float f1 = max ? 1f : Mathf.Clamp01(curShards / (float)Mathf.Max(1, need));
                var fillRt = Bar(rewardStrip, new Vector2(barX, barY), new Vector2(barW, barH), f1, ShardFill(max, canUp),
                    max ? "满级" : $"{curShards}/{need}");
                if (!instantQa) GrowBar(fillRt, f0, f1, barW, barH, 0.45f, 0.10f);

                Ui.Box(rewardStrip, new Vector2(2f, 94f), new Vector2(74f, 0f), Color.white.A(0.14f), Art.White).raycastTarget = false;
                Ui.Outlined(rewardStrip, "额外获赠", 20, Pal.Hex("FFE294"), new Vector2(256f, 36f), new Vector2(280f, 28f), Pal.Ink, 1.5f);
                Ui.Icon(rewardStrip, "ic_credit", 46f, new Vector2(142f, -14f));
                Ui.Outlined(rewardStrip, $"信物 +{Meta.CreditsPerPull}", 22, Color.white, new Vector2(220f, -14f), new Vector2(120f, 30f), Pal.Ink, 1.6f, TextAnchor.MiddleLeft);
                Ui.Icon(rewardStrip, "stage_drum", 44f, new Vector2(308f, -14f));
                Ui.Outlined(rewardStrip, "经验 +1", 22, Color.white, new Vector2(380f, -14f), new Vector2(100f, 30f), Pal.Ink, 1.6f, TextAnchor.MiddleLeft);
                if (!instantQa) Tween.Pop(rewardStrip, 0.22f, 0.08f);

                var btns = Ui.Rect(hudLayer, "btns");
                btns.anchoredPosition = new Vector2(0f, btnY);
                if (tenPullSpotlight)
                {
                    Ui.Btn(btns, onChainSummary != null ? "继续揭晓" : "收入麾下", new Vector2(460f, 118f), Vector2.zero,
                        r >= 4 ? Pal.Gold : Pal.Azure, CloseStage, 38, null, r >= 4 ? Pal.Hex("542F06") : (Color?)null);
                    Ui.Outlined(btns, "轻触屏幕任意处继续", 22, Pal.Hex("DCE6F4").A(0.84f),
                        new Vector2(0f, -84f), new Vector2(400f, 34f), Pal.Ink, 1.5f).raycastTarget = false;
                }
                else if (onChainSummary != null)
                {
                    Ui.Btn(btns, "查看十连战果", new Vector2(450f, 118f), Vector2.zero, Pal.Gold, CloseStage, 38);
                }
                else if (Meta.InCoreGuide(S) && pl.Hero == Meta.GuideFirstHero && S.GuideStage <= Meta.GuideRecruitDone)
                {
                    var quickBtn = Ui.Btn(btns, "一键上阵升级", new Vector2(520f, 120f), new Vector2(0f, 12f), Pal.Gold, () =>
                    {
                        if (closed) return;
                        closed = true;
                        float beforePw = Meta.TeamPower(S);
                        Meta.QuickDeployAndUpgradeGuideHero(S, out _, out bool leveled);
                        Profile.Save();
                        MetaFx.Dismiss(root);
                        Sfx.Play(Snd.Unlock, 0.9f);
                        var home = Game.I != null ? Game.I.Home : null;
                        if (home != null)
                        {
                            home.SetTab(HomeScreen.TabBattle);
                            if (home.Layer != null)
                                MetaFx.StatUp(home.Layer, "战力", beforePw, Meta.TeamPower(S));
                        }
                        Ui.Toast(leveled
                            ? "华木匠已自动上阵并升至 2 级！即刻守村第 2 关！"
                            : "华木匠已自动上阵！即刻守村第 2 关检验威力！", 230);
                        GuideCtrl.NotifyRefresh();
                    }, 40, null, Pal.Hex("542F06"));
                    Dot(quickBtn, new Vector2(244f, 46f));
                    var laterLbl = Ui.Outlined(btns, "稍后自行编队", 24, Pal.Hex("D8E4F0"),
                        new Vector2(0f, -76f), new Vector2(260f, 42f), Pal.Ink, 1.5f);
                    laterLbl.raycastTarget = true;
                    Ui.Tap(laterLbl, CloseStage, null, false);
                }
                else
                {
                    Ui.Btn(btns, "收入麾下", new Vector2(316f, 116f), new Vector2(-182f, 0f), Pal.Azure, CloseStage, 38);
                    var againBtn = Ui.SubBtn(btns, "再招一次", "ic_token", $"{S.Tokens}/1",
                        new Vector2(336f, 116f), new Vector2(178f, 0f), Pal.Gold, () =>
                        {
                            if (closed) return;
                            closed = true;
                            MetaFx.Dismiss(root);
                            Game.I?.Home?.DoRecruit(1, false);
                        }, 36, 23);
                    if (S.Tokens >= 1) Dot(againBtn, new Vector2(152f, 46f));

                    if (hasBrag)
                        AttachBragShareStrip(btns, new Vector2(0f, -112f), $"刚在《村口大战外星人》抽中{RarityName(r)}乡亲【{d.Name}】！来助我守幸福村！");
                }
                if (!instantQa) Tween.Pop(btns, 0.22f, 0.12f);
            }

            Ui.Tap(skipFace, () =>
            {
                if (tenPullSpotlight) SkipAllFromStage();
                else if (onChainSummary != null || revealed) CloseStage();
                else DoFinalReveal();
            }, skipBtn);

            var tapDummy = Ui.Rect(root, "tapDummy");
            Ui.Tap(block.GetComponent<Image>(), () =>
            {
                if (!revealed) DoFinalReveal();
                else if (tenPullSpotlight && canTapDismiss) CloseStage();
            }, tapDummy, false);

            if (instantQa || tenPullSpotlight)
            {
                DoFinalReveal();
                return;
            }

            // 单抽分品阶五幕节拍（极速利落 + 史诗青升紫破云 + 传说 65ms 紫极生金逆袭）
            int myTok = ++seqTok;
            Sfx.Play(Snd.Drum, 0.92f);
            Haptic(root, r >= 4 ? 2 : 1);

            if (r <= 2)
            {
                // 稀有/良将：水墨旋涡闪现 + 流星坠入，0.28s 干脆直出
                mistBack.color = trueCol.A(0.24f);
                inkSwirl.color = trueCol.A(0.75f);
                LaunchSkyMeteor(heroLayer, new Vector2(-360f, uiH * 0.45f), new Vector2(0f, heroCenterY), trueCol, 0.24f, () =>
                {
                    if (myTok == seqTok) DoFinalReveal();
                });
                return;
            }

            if (r == 3)
            {
                // 史诗紫卡：青光起阵 → 紫电裂空破云 → 流星贯入揭晓！
                Color azureOmen = BeamColor(2);
                swirlSpin = 82f;
                mistBack.color = azureOmen.A(0.30f);
                inkSwirl.color = Color.Lerp(Color.white, azureOmen, 0.45f).A(0.84f);
                SpawnConvergingSpirits(heroLayer, new Vector2(0f, heroCenterY), 10, trueCol, 0.32f);
                Tween.Run(stageWorld, 0.34f, k => { if (stageWorld) stageWorld.localScale = Vector3.one * Mathf.Lerp(1f, 1.07f, Tween.OutCubic(k)); });
                Sfx.Play(Snd.Spell, 0.80f);
                Tween.Run(root, 0.28f, _ => { }, () =>
                {
                    if (myTok != seqTok || !root) return;
                    swirlSpin = 180f;
                    mistBack.color = trueCol.A(0.42f);
                    inkSwirl.color = Color.Lerp(Color.white, trueCol, 0.35f).A(0.95f);
                    Sfx.Play(Snd.ThunderCast, 0.88f);
                    Shake(7f, 0.22f);
                    Flash(Pal.Hex("EAD2FF"), 0.42f, 0.24f);
                    var pCrack = Ui.Icon(heroLayer, "ui/fx_gacha_crack", 660f, new Vector2(0f, heroCenterY), "epicCrack");
                    pCrack.color = Color.Lerp(trueCol, Color.white, 0.38f);
                    pCrack.raycastTarget = false;
                    Tween.Run(pCrack, 0.34f, k =>
                    {
                        if (!pCrack) return;
                        pCrack.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.62f, 1.32f, Tween.OutCubic(k));
                        pCrack.color = pCrack.color.A(1f - k * k);
                    }, () => { if (pCrack) Object.Destroy(pCrack.gameObject); });

                    LaunchSkyMeteor(heroLayer, new Vector2(-420f, uiH * 0.48f), new Vector2(0f, heroCenterY), trueCol, 0.24f, () =>
                    {
                        if (myTok == seqTok)
                        {
                            Tween.Run(stageWorld, 0.30f, k => { if (stageWorld) stageWorld.localScale = Vector3.one * Mathf.Lerp(1.07f, 1f, Tween.OutCubic(k)); });
                            DoFinalReveal();
                        }
                    });
                });
                return;
            }

            // 传说（r >= 4）：紫极生金 65ms 凝固顿帧天雷逆袭！
            Color purpleOmen = BeamColor(3);
            swirlSpin = 90f;
            mistBack.color = purpleOmen.A(0.36f);
            inkSwirl.color = Color.Lerp(Color.white, purpleOmen, 0.55f).A(0.88f);
            Tween.Run(stageWorld, 0.42f, k => stageWorld.localScale = Vector3.one * Mathf.Lerp(1f, 1.09f, Tween.OutCubic(k)));

            Tween.Run(root, 0.40f, _ => { }, () =>
            {
                if (myTok != seqTok || !root) return;
                // 65ms 凝固顿帧：旋涡骤停，情绪拉满
                swirlSpin = 0f;
                Tween.Run(root, 0.065f, _ => { }, () =>
                {
                    if (myTok != seqTok || !root) return;
                    // 天雷劈裂 + 紫极生金炸裂！
                    swirlSpin = 210f;
                    mistBack.color = trueCol.A(0.55f);
                    inkSwirl.color = Color.Lerp(Color.white, trueCol, 0.25f).A(1f);
                    Sfx.Play(Snd.Thunder, 0.98f);
                    Haptic(root, 3);
                    Shake(14f, 0.30f);
                    Flash(Pal.Hex("FFF0B2"), 0.72f, 0.32f);

                    var crack = Ui.Icon(heroLayer, "ui/fx_gacha_crack", 780f, new Vector2(0f, heroCenterY), "skyCrack");
                    crack.color = Color.Lerp(trueCol, Color.white, 0.35f);
                    crack.raycastTarget = false;
                    Tween.Run(crack, 0.44f, k =>
                    {
                        crack.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.38f, Tween.OutCubic(k));
                        crack.color = crack.color.A(1f - k * k);
                    }, () => { if (crack) Object.Destroy(crack.gameObject); });

                    Tween.Run(root, 0.34f, _ => { }, () =>
                    {
                        if (myTok != seqTok || !root) return;
                        Tween.Run(stageWorld, 0.36f, k => stageWorld.localScale = Vector3.one * Mathf.Lerp(1.09f, 1f, Tween.OutCubic(k)));
                        DoFinalReveal();
                    });
                });
            });
        }

        // =========================================================================================
        // 十连招募：全屏 5 幕「幸福村守村天罡阵」（擂鼓聚星 → 蓝升紫/紫升金双逆袭 → 九霄落阵 → 全品阶光爆翻牌+高光大特写 → 庆典大屏）
        // =========================================================================================

        /// <summary>QA 视觉验收专供：定格十连 Act II 破云/逆袭高潮瞬间（九霄光柱 + 天雷裂空 + 速度线 + 星芒横斩 + 预告横幅）。</summary>
        static void ShowTenPullClimaxPreview(Transform layer, List<Pull> pulls)
        {
            int maxRarity = 2;
            foreach (var pl in pulls) maxRarity = Mathf.Max(maxRarity, Defs.Hero(pl.Hero).Rarity);
            Color peakCol = BeamColor(maxRarity);

            SafeReplaceOverlay(layer, "fx_pull_spotlight");
            SafeReplaceOverlay(layer, "fx_pulls");
            var root = Ui.Rect(layer, "fx_pulls");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            Ui.Fill(root, new Color(0.02f, 0.03f, 0.06f, 1f), true, "block");
            root.SetAsLastSibling();

            float uiH = Ui.Height;
            var stageWorld = BuildScrollStage(root, out _, out var tintVeil);
            tintVeil.color = maxRarity >= 4
                ? new Color(0.11f, 0.07f, 0.01f, 0.36f)
                : maxRarity == 3 ? new Color(0.08f, 0.03f, 0.14f, 0.34f) : new Color(0.02f, 0.06f, 0.13f, 0.30f);

            var vig = Ui.Icon(stageWorld, "ui/fx_stage_vignette", Mathf.Max(1180f, uiH), Vector2.zero, "climaxVig");
            vig.preserveAspect = false;
            vig.rectTransform.sizeDelta = new Vector2(1140f, uiH + 80f);
            vig.color = new Color(0.02f, 0.02f, 0.06f, 0.50f);
            vig.raycastTarget = false;

            SpawnSpeedLinesPulse(stageWorld, peakCol, maxRarity >= 4 ? 0.62f : 0.48f, 1f, true);
            SpawnGoldLeafEmbers(stageWorld, maxRarity >= 4 ? 32 : 24, peakCol, true);

            Vector2 altar = new Vector2(0f, 80f);
            Ui.Box(stageWorld, new Vector2(900f, 760f), altar, peakCol.A(0.46f), Art.SoftDot, "vGlow").raycastTarget = false;
            var vOuter = Ui.Icon(stageWorld, "ui/fx_gacha_ink_vortex", 840f, altar, "vSwirlOuter");
            vOuter.color = Color.Lerp(Color.white, peakCol, 0.42f).A(0.62f);
            vOuter.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            vOuter.raycastTarget = false;
            var vInner = Ui.Icon(stageWorld, "ui/fx_gacha_ink_vortex", 660f, altar, "vSwirl");
            vInner.color = Color.Lerp(Color.white, peakCol, 0.24f).A(0.95f);
            vInner.raycastTarget = false;

            var fxLayer = Ui.Rect(root, "fxLayer");
            fxLayer.anchorMin = Vector2.zero;
            fxLayer.anchorMax = Vector2.one;
            fxLayer.offsetMin = fxLayer.offsetMax = Vector2.zero;

            SpawnPillarBurst(fxLayer, altar + new Vector2(0f, 40f), maxRarity >= 4 ? 460f : 360f, uiH + 220f, peakCol, 1f, maxRarity >= 4 ? 0.90f : 0.80f, true);
            var crack = Ui.Icon(fxLayer, "ui/fx_gacha_crack", maxRarity >= 4 ? 860f : 740f, altar, "skyCrack");
            crack.color = Color.Lerp(peakCol, Color.white, 0.34f).A(0.94f);
            crack.raycastTarget = false;
            var bolt = Ui.Icon(fxLayer, "ui/fx_lightning_crack", maxRarity >= 4 ? 760f : 640f, altar, "skyBolt");
            bolt.color = Color.Lerp(Color.white, peakCol, 0.28f).A(0.76f);
            bolt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            bolt.raycastTarget = false;

            SpawnArcSlash(fxLayer, altar, maxRarity >= 4 ? 1140f : 980f, maxRarity >= 4 ? 112f : 86f, peakCol, -11f, 1f, 0.92f, true);
            if (maxRarity >= 4)
                SpawnArcSlash(fxLayer, altar, 1060f, 76f, Pal.Hex("FFF4C0"), 14f, 1f, 0.82f, true);

            Color burstTint = maxRarity >= 4 ? Color.Lerp(Color.white, peakCol, 0.30f) : maxRarity == 3 ? Pal.Hex("A858FF") : Pal.Hex("5CCBFF");
            var burst = Ui.Icon(fxLayer, "ui/fx_gacha_burst", maxRarity >= 4 ? 820f : 680f, altar, "centerBurst");
            burst.color = burstTint.A(0.88f);
            burst.raycastTarget = false;

            var drum = Ui.Icon(fxLayer, "stage_drum", 230f, altar - new Vector2(0f, 220f), "warDrum");
            drum.color = Color.white.A(0.94f);
            drum.raycastTarget = false;
            SpawnShockBurst(fxLayer, altar - new Vector2(0f, 220f), 380f, peakCol, 1f, 0.72f, true);
            SpawnStarSparks(fxLayer, altar, 14, peakCol, 340f, 1f, true);

            // 预告高潮横幅
            float topSafe = uiH * 0.5f - Ui.SafeTop;
            var herald = Ui.Rect(fxLayer, "heraldBanner");
            herald.anchoredPosition = new Vector2(0f, Mathf.Min(topSafe - 240f, 520f));
            herald.sizeDelta = new Vector2(680f, 92f);
            Ui.Box(herald, new Vector2(720f, 118f), Vector2.zero, peakCol.A(0.38f), Art.SoftDot).raycastTarget = false;
            Ui.Skin(herald, "gacha_oct_badge", new Vector2(680f, 92f), Vector2.zero, -1f);
            string hText = maxRarity >= 4 ? "紫极生金！天罡猛将现世！"
                : maxRarity == 3 ? "紫电破云！史诗乡亲降临！"
                : "青锋破阵！十星齐聚！";
            Ui.Outlined(herald, hText, 38, maxRarity >= 4 ? Pal.Hex("FFF6BE") : Pal.Hex("F5E6FF"),
                new Vector2(0f, 2f), new Vector2(640f, 64f), Pal.Hex("2B0E06"), 2.8f);

            var skipBtn = Ui.Top(root, 412f, Ui.SafeTop + 60f, new Vector2(176f, 66f), "skipStageBtn");
            Ui.Box(skipBtn, new Vector2(176f, 66f), Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.76f), Art.Pill, "face");
            Ui.Box(skipBtn, new Vector2(172f, 62f), Vector2.zero, Pal.Hex("F2D28B").A(0.20f), Art.Pill).raycastTarget = false;
            Ui.Outlined(skipBtn, "跳过 ›", 26, Pal.Hex("FFF4D2"), Vector2.zero, new Vector2(150f, 52f), Pal.Ink, 1.8f).raycastTarget = false;
        }

        static void ShowTenPullCeremony(Transform layer, List<Pull> pulls, bool qaBacksOnly, bool qaMidFlip = false)
        {
            int n = pulls.Count;
            int maxRarity = 2;
            foreach (var pl in pulls) maxRarity = Mathf.Max(maxRarity, Defs.Hero(pl.Hero).Rarity);
            Color peakCol = BeamColor(maxRarity);

            // 预选本轮十连高光全屏大特写英雄（传说最多 2 位优先新将；无传说时选 1 位最佳/新史诗，让非传说十连也自带大高潮！）
            var spotlightSet = new HashSet<int>();
            if (maxRarity >= 4)
            {
                var legIdxs = new List<int>();
                for (int i = 0; i < n; i++) if (Defs.Hero(pulls[i].Hero).Rarity >= 4) legIdxs.Add(i);
                legIdxs.Sort((a, b) => pulls[b].New.CompareTo(pulls[a].New));
                int cap = legIdxs.Count > 0 && pulls[legIdxs[0]].New ? Mathf.Min(2, legIdxs.Count) : 1;
                for (int k = 0; k < cap && k < legIdxs.Count; k++)
                {
                    if (k == 0 || pulls[legIdxs[k]].New) spotlightSet.Add(legIdxs[k]);
                }
            }
            else if (maxRarity == 3)
            {
                int bestEpic = -1;
                for (int i = 0; i < n; i++)
                {
                    if (Defs.Hero(pulls[i].Hero).Rarity != 3) continue;
                    if (bestEpic < 0 || (pulls[i].New && !pulls[bestEpic].New)) bestEpic = i;
                }
                if (bestEpic >= 0) spotlightSet.Add(bestEpic);
            }

            SafeReplaceOverlay(layer, "fx_pull_spotlight");
            SafeReplaceOverlay(layer, "fx_pulls");
            var root = Ui.Rect(layer, "fx_pulls");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            if (!qaBacksOnly) Tween.Fade(cg, 0f, 1f, 0.14f);
            Ui.Fill(root, new Color(0.02f, 0.03f, 0.06f, 1f), true, "block");
            root.SetAsLastSibling();

            bool finished = false;
            void GoSummary()
            {
                if (finished) return;
                finished = true;
                SafeReplaceOverlay(layer, "fx_pull_spotlight");
                MetaFx.Dismiss(root);
                ShowRecruitSummary(layer, pulls, false);
            }

            float uiH = Ui.Height;
            var stageWorld = BuildScrollStage(root, out _, out var tintVeil);
            SpawnGoldLeafEmbers(stageWorld, maxRarity >= 4 ? 30 : 22, peakCol, qaBacksOnly);

            // 剧场四边聚光暗角（Act I-II 聚焦中心祭坛，落阵后轻柔退至边缘）
            var stageVig = Ui.Icon(stageWorld, "ui/fx_stage_vignette", Mathf.Max(1180f, uiH), Vector2.zero, "stageVig");
            stageVig.preserveAspect = false;
            stageVig.rectTransform.sizeDelta = new Vector2(1140f, uiH + 80f);
            stageVig.color = new Color(0.02f, 0.02f, 0.06f, qaBacksOnly ? 0.22f : 0f);
            stageVig.raycastTarget = false;

            // 牌阵背后的天幕柔光云雾（让 2×5 卡阵不再孤零零浮在死黑夜空上）
            var boardAura = Ui.Box(stageWorld, new Vector2(1060f, 680f), new Vector2(0f, 52f),
                peakCol.A(qaBacksOnly ? (maxRarity >= 4 ? 0.24f : 0.20f) : 0f), Art.SoftDot, "boardAura");
            boardAura.raycastTarget = false;

            // 中央双层对旋水墨气旋 + 擂鼓聚星战鼓（Act I-II 展现，落阵后退场绝不遮挡 2×5 卡牌）
            Vector2 altarPos = new Vector2(0f, 88f);
            var vortexWrap = Ui.Rect(stageWorld, "actVortex");
            vortexWrap.anchoredPosition = altarPos;
            var vGlow = Ui.Box(vortexWrap, new Vector2(820f, 700f), Vector2.zero, peakCol.A(0f), Art.SoftDot, "vGlow");
            vGlow.raycastTarget = false;
            var vSwirlOuter = Ui.Icon(vortexWrap, "ui/fx_gacha_ink_vortex", 820f, Vector2.zero, "vSwirlOuter");
            vSwirlOuter.color = Color.white.A(0f);
            vSwirlOuter.raycastTarget = false;
            var vSwirl = Ui.Icon(vortexWrap, "ui/fx_gacha_ink_vortex", 660f, Vector2.zero, "vSwirl");
            vSwirl.color = Color.white.A(0f);
            vSwirl.raycastTarget = false;

            var drumImg = Ui.Icon(vortexWrap, "stage_drum", 252f, new Vector2(0f, -12f), "actDrum");
            drumImg.color = Color.white.A(0f);
            drumImg.raycastTarget = false;

            float vSpin = 72f, vAng = 0f, vLastK = 0f;
            if (!qaBacksOnly)
            {
                Tween.Run(vSwirl, 999f, k =>
                {
                    if (!vSwirl || finished) return;
                    float dt = (k - vLastK) * 999f;
                    vLastK = k;
                    vAng += dt * vSpin;
                    vSwirl.rectTransform.localRotation = Quaternion.Euler(0, 0, vAng);
                    if (vSwirlOuter) vSwirlOuter.rectTransform.localRotation = Quaternion.Euler(0, 0, -vAng * 0.62f + 24f);
                });
            }

            // 顶部标题与右上角跳过按钮
            float topSafe = uiH * 0.5f - Ui.SafeTop;
            var topTitle = Ui.Rect(root, "tenHdr");
            topTitle.anchoredPosition = new Vector2(0f, Mathf.Min(topSafe - 116f, 680f));
            topTitle.sizeDelta = new Vector2(540f, 78f);
            Ui.Skin(topTitle, "gacha_oct_badge", new Vector2(540f, 78f), Vector2.zero, -1f);
            Ui.Outlined(topTitle,
                maxRarity >= 4 ? "天罡守村 · 传说降临" : maxRarity >= 3 ? "紫电破云 · 史诗现世" : "敲锣摇人 · 群英荟萃",
                32, Pal.Hex("FFF3C4"), new Vector2(0f, 1f), new Vector2(500f, 54f), Pal.Ink, 2.2f);
            var titleCg = topTitle.gameObject.AddComponent<CanvasGroup>();
            titleCg.alpha = qaBacksOnly ? 1f : 0f;

            // 全屏居中 2×5 玄漆盘金英雄帖阵位（每张 192×256，3:4 黄金比例，大气舒展）
            var board = Ui.Rect(root, "cardBoard");
            board.anchorMin = Vector2.zero;
            board.anchorMax = Vector2.one;
            board.offsetMin = board.offsetMax = Vector2.zero;

            Vector2 cardSz = new Vector2(192f, 256f);
            const float stepX = 204f, stepY = 286f;
            float boardCenterY = 48f;
            var seats = new RectTransform[n];
            var seatPos = new Vector2[n];
            var flipped = new bool[n];
            int flippedCount = 0;
            bool boardReady = qaBacksOnly;
            bool userInteracted = false;
            bool fastFlipping = false;
            bool spotlightActive = false;
            int waveToken = 0;

            var fxLayer = Ui.Rect(root, "fxLayer");
            fxLayer.anchorMin = Vector2.zero;
            fxLayer.anchorMax = Vector2.one;
            fxLayer.offsetMin = fxLayer.offsetMax = Vector2.zero;

            // Act I-II 戏台高潮预告横幅（擂鼓聚星 → 紫电破云 / 紫极生金！）
            var heraldWrap = Ui.Rect(fxLayer, "heraldBanner");
            heraldWrap.anchoredPosition = new Vector2(0f, Mathf.Min(topSafe - 236f, 520f));
            heraldWrap.sizeDelta = new Vector2(680f, 90f);
            var heraldGlow = Ui.Box(heraldWrap, new Vector2(720f, 118f), Vector2.zero, peakCol.A(0.35f), Art.SoftDot, "hGlow");
            heraldGlow.raycastTarget = false;
            Ui.Skin(heraldWrap, "gacha_oct_badge", new Vector2(680f, 90f), Vector2.zero, -1f);
            var heraldTxt = Ui.Outlined(heraldWrap, "", 36, Pal.Hex("FFF6C8"),
                new Vector2(0f, 2f), new Vector2(640f, 60f), Pal.Hex("2B0E06"), 2.6f);
            heraldTxt.raycastTarget = false;
            var heraldCg = heraldWrap.gameObject.AddComponent<CanvasGroup>();
            heraldCg.alpha = 0f;

            void ShowHerald(string msg, Color glowCol, Color txtCol)
            {
                if (!heraldWrap || finished) return;
                heraldTxt.text = msg;
                heraldTxt.color = txtCol;
                heraldGlow.color = glowCol.A(0.42f);
                heraldCg.alpha = 1f;
                heraldWrap.localScale = Vector3.one * 0.72f;
                Tween.Run(heraldWrap, 0.22f, k => { if (heraldWrap) heraldWrap.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, Tween.OutBack(k)); });
            }

            // 底部操作条（Act III 落阵后浮现「一键全翻」与提示）
            float botSafe = -uiH * 0.5f + Ui.SafeBottom;
            var actionBar = Ui.Rect(root, "actionBar");
            actionBar.anchoredPosition = new Vector2(0f, Mathf.Max(botSafe + 148f, -540f));
            actionBar.sizeDelta = new Vector2(760f, 160f);
            var actionCg = actionBar.gameObject.AddComponent<CanvasGroup>();
            actionCg.alpha = qaBacksOnly ? 1f : 0f;

            var tipLbl = Ui.Outlined(actionBar, "轻触英雄帖翻牌，或静候十星逐一揭晓", 24, Pal.Hex("E8DEC4"),
                new Vector2(0f, 76f), new Vector2(740f, 38f), Pal.Ink, 1.6f);

            var flash = Ui.Fill(root, Color.white.A(0f), false, "flash");
            var flashImg = flash.GetComponent<Image>();

            var skipBtn = Ui.Top(root, 412f, Ui.SafeTop + 60f, new Vector2(176f, 66f), "skipStageBtn");
            var skipFace = Ui.Box(skipBtn, new Vector2(176f, 66f), Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.76f), Art.Pill, "face");
            Ui.Box(skipBtn, new Vector2(172f, 62f), Vector2.zero, Pal.Hex("F2D28B").A(0.20f), Art.Pill).raycastTarget = false;
            Ui.Outlined(skipBtn, "跳过 ›", 26, Pal.Hex("FFF4D2"), Vector2.zero, new Vector2(150f, 52f), Pal.Ink, 1.8f).raycastTarget = false;
            Ui.Tap(skipFace, GoSummary, skipBtn);

            void TenFlash(Color c, float peak, float dur)
            {
                if (!flashImg || finished || qaBacksOnly) return;
                flash.SetAsLastSibling();
                if (skipBtn) skipBtn.SetAsLastSibling();
                Tween.Run(flashImg, dur, k => { if (flashImg) flashImg.color = c.A(peak * (1f - Tween.OutCubic(k))); });
            }

            void TenShake(float amp, float dur = 0.26f)
            {
                if (!stageWorld || finished || qaBacksOnly) return;
                Tween.Run(stageWorld, dur, k =>
                {
                    if (!stageWorld) return;
                    float d = 1f - k;
                    stageWorld.anchoredPosition = new Vector2(Mathf.Sin(k * 56f) * amp * d, Mathf.Cos(k * 44f) * amp * 0.72f * d);
                }, () => { if (stageWorld) stageWorld.anchoredPosition = Vector2.zero; });
            }

            RectTransform flipAllBtn = null;
            Action<bool> continueWave = null;

            void CheckAllFlipped()
            {
                if (finished || !root || flippedCount < n || spotlightActive) return;
                if (tipLbl) tipLbl.text = "十星归位！点击任意乡亲细赏，或进入庆典结算";
                if (flipAllBtn) Ui.SetBtnText(flipAllBtn, "查看十连结算");
                Tween.Run(root, 0.65f, _ => { }, () =>
                {
                    if (!finished && root && !spotlightActive) GoSummary();
                });
            }

            void FlipCardAt(int idx, bool allowSpotlight, Action onAfterFlip = null)
            {
                if (finished || !boardReady || idx < 0 || idx >= n || flipped[idx])
                {
                    onAfterFlip?.Invoke();
                    return;
                }
                flipped[idx] = true;
                var seat = seats[idx];
                if (!seat) { onAfterFlip?.Invoke(); return; }
                var pl = pulls[idx];
                var d = Defs.Hero(pl.Hero);
                int r = d.Rarity;
                Color qCol = BeamColor(r);

                var backNode = seat.Find("cardBack") as RectTransform;
                var backGlow = seat.Find("backGlow");
                var backRim = seat.Find("backRim");
                var seatShaft = seat.Find("seatShaft");
                if (backGlow) Object.Destroy(backGlow.gameObject);
                if (backRim) Object.Destroy(backRim.gameObject);
                if (seatShaft) Object.Destroy(seatShaft.gameObject);

                // 3D 翻牌动画：背面向内缩至 0 → 全品阶专属光爆 → 四阶宋风漆器正面弹开！
                void ShowFront()
                {
                    if (!seat || finished) return;
                    if (backNode) Object.Destroy(backNode.gameObject);
                    var front = BuildLacquerHeroCard(seat, d, pl.New, pl.Shards, cardSz, false,
                        () => ShowSingleRecruitStage(layer, pl, null, false, "fx_pull_spotlight", true, GoSummary), 0.08f, false);
                    AttachAmbientCornerStars(front, cardSz, qCol, r, false);
                    front.localScale = new Vector3(0f, 1.06f, 1f);

                    float pitch = 0.94f + flippedCount * 0.026f;
                    Sfx.Play(r >= 4 ? Snd.Jackpot : r >= 3 ? Snd.Unlock : Snd.Flip,
                        r >= 4 ? 0.96f : r >= 3 ? 0.84f : 0.70f, r >= 4 ? 1f : pitch);

                    // 全品阶翻牌光爆（告别低品无特效与史诗寡淡！）
                    if (r >= 4)
                    {
                        var bigBurst = Ui.Icon(fxLayer, "ui/fx_gacha_burst", 420f, seatPos[idx], "flipBurstGold");
                        bigBurst.color = Color.Lerp(Color.white, qCol, 0.32f);
                        bigBurst.raycastTarget = false;
                        Tween.Run(bigBurst, 0.42f, k =>
                        {
                            if (!bigBurst) return;
                            bigBurst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.42f, Tween.OutCubic(k));
                            bigBurst.color = bigBurst.color.A(1f - k * k);
                        }, () => { if (bigBurst) Object.Destroy(bigBurst.gameObject); });
                        SpawnPillarBurst(fxLayer, seatPos[idx] + new Vector2(0f, 80f), 220f, 1180f, qCol, 0.44f, 0.86f);
                        SpawnArcSlash(fxLayer, seatPos[idx], 700f, 84f, qCol, -10f, 0.30f);
                        SpawnStarSparks(fxLayer, seatPos[idx], 10, qCol, 175f, 0.44f);
                        TenFlash(Pal.Hex("FFF2BA"), 0.44f, 0.28f);
                        TenShake(11f, 0.24f);
                        Haptic(root, 3);
                    }
                    else if (r == 3)
                    {
                        var epicBurst = Ui.Icon(fxLayer, "ui/fx_gacha_burst", 300f, seatPos[idx], "flipBurstEpic");
                        epicBurst.color = Pal.Hex("A858FF");
                        epicBurst.raycastTarget = false;
                        Tween.Run(epicBurst, 0.36f, k =>
                        {
                            if (!epicBurst) return;
                            epicBurst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.38f, 1.36f, Tween.OutCubic(k));
                            epicBurst.color = epicBurst.color.A(1f - k * k);
                        }, () => { if (epicBurst) Object.Destroy(epicBurst.gameObject); });
                        SpawnPillarBurst(fxLayer, seatPos[idx] + new Vector2(0f, 40f), 116f, 480f, qCol, 0.34f, 0.72f);
                        SpawnArcSlash(fxLayer, seatPos[idx], 320f, 48f, qCol, 12f, 0.24f, 0.86f);
                        SpawnStarSparks(fxLayer, seatPos[idx], 6, qCol, 130f, 0.36f);
                        TenFlash(Pal.Hex("E8CCFF"), 0.20f, 0.20f);
                        TenShake(5f, 0.16f);
                        Haptic(root, 2);
                    }
                    else
                    {
                        SpawnShockBurst(fxLayer, seatPos[idx], 188f, qCol, 0.28f, 0.76f);
                        SpawnStarSparks(fxLayer, seatPos[idx], 4, qCol, 92f, 0.30f);
                    }

                    Tween.Run(front, 0.18f, k =>
                    {
                        if (front) front.localScale = new Vector3(Tween.OutBack(k), Mathf.Lerp(1.06f, 1f, k), 1f);
                    });

                    flippedCount++;
                    bool triggerSpotlight = allowSpotlight && spotlightSet.Contains(idx);
                    if (triggerSpotlight)
                    {
                        spotlightSet.Remove(idx);
                        spotlightActive = true;
                        Tween.Run(root, 0.28f, _ => { }, () =>
                        {
                            if (finished || !root) return;
                            ShowSingleRecruitStage(layer, pl, () =>
                            {
                                spotlightActive = false;
                                if (finished || !root) return;
                                if (flippedCount >= n) CheckAllFlipped();
                                else onAfterFlip?.Invoke();
                            }, false, "fx_pull_spotlight", true, GoSummary);
                        });
                        return;
                    }

                    if (flippedCount >= n) CheckAllFlipped();
                    else onAfterFlip?.Invoke();
                }

                if (backNode)
                {
                    float hitStop = r >= 4 ? 0.045f : 0f;
                    Tween.Run(backNode, 0.095f, k =>
                    {
                        if (backNode) backNode.localScale = new Vector3(1f - k, 1.05f, 1f);
                    }, () =>
                    {
                        if (hitStop > 0f) Tween.Run(root, hitStop, _ => { }, ShowFront);
                        else ShowFront();
                    });
                }
                else ShowFront();
            }

            // 丝滑波浪自动/加速翻牌（低品→高品，把最佳史诗/传说留作压轴全屏大特写！）
            continueWave = fast =>
            {
                if (finished || !root || !boardReady || spotlightActive) return;
                int myWave = ++waveToken;
                var remain = new List<int>();
                for (int i = 0; i < n; i++) if (!flipped[i]) remain.Add(i);
                if (remain.Count == 0) { CheckAllFlipped(); return; }
                remain.Sort((a, b) =>
                {
                    bool sa = spotlightSet.Contains(a), sb = spotlightSet.Contains(b);
                    if (sa != sb) return sa ? 1 : -1; // 压轴高光卡永远最后翻！
                    int rr = Defs.Hero(pulls[a].Hero).Rarity.CompareTo(Defs.Hero(pulls[b].Hero).Rarity);
                    if (rr != 0) return rr;
                    return a.CompareTo(b);
                });

                int cursor = 0;
                void StepNext()
                {
                    if (finished || !root || myWave != waveToken || spotlightActive) return;
                    while (cursor < remain.Count && flipped[remain[cursor]]) cursor++;
                    if (cursor >= remain.Count) { CheckAllFlipped(); return; }
                    int nextIdx = remain[cursor++];
                    int rNext = Defs.Hero(pulls[nextIdx].Hero).Rarity;
                    bool isSpot = spotlightSet.Contains(nextIdx);
                    float stepGap = fast ? (rNext >= 3 ? 0.095f : 0.055f) : (rNext >= 4 ? 0.24f : rNext == 3 ? 0.18f : 0.105f);
                    if (isSpot)
                    {
                        FlipCardAt(nextIdx, true, () =>
                        {
                            if (!finished && root && myWave == waveToken)
                                Tween.Run(root, 0.10f, _ => { }, StepNext);
                        });
                    }
                    else
                    {
                        FlipCardAt(nextIdx, false);
                        Tween.Run(root, stepGap, _ => { }, StepNext);
                    }
                }
                StepNext();
            };

            flipAllBtn = Ui.Btn(actionBar, "一键全翻", new Vector2(400f, 108f), new Vector2(0f, -12f), Pal.Gold, () =>
            {
                if (!boardReady) return;
                if (flippedCount >= n) { GoSummary(); return; }
                userInteracted = true;
                if (fastFlipping) return;
                fastFlipping = true;
                Ui.SetBtnText(flipAllBtn, "连翻揭晓中...");
                continueWave?.Invoke(true);
            }, 38, null, Pal.Hex("542F06"));

            // 预建 10 个 2×5 卡背席位（史诗紫缝 + 传说金缝 + 四角星辉 + 天柱背光！）
            for (int i = 0; i < n; i++)
            {
                int col = i % 5;
                int row = i / 5;
                Vector2 pos = new Vector2((col - 2f) * stepX, boardCenterY + (0.5f - row) * stepY);
                seatPos[i] = pos;

                var seat = Ui.Rect(board, "seat_" + i);
                seat.anchoredPosition = pos;
                seat.sizeDelta = cardSz;
                seats[i] = seat;

                int r = Defs.Hero(pulls[i].Hero).Rarity;
                Color qCol = BeamColor(r);

                // 高品席位微光天柱 + 呼吸外晕 + 漆金/紫电发光边框
                if (r >= 3)
                {
                    var seatShaft = Ui.Icon(seat, "ui/fx_summon_pillar", cardSz.y * 1.65f, new Vector2(0f, 12f), "seatShaft");
                    seatShaft.preserveAspect = false;
                    seatShaft.rectTransform.sizeDelta = new Vector2(cardSz.x * (r >= 4 ? 0.92f : 0.72f), cardSz.y * (r >= 4 ? 1.72f : 1.48f));
                    seatShaft.color = Color.Lerp(Color.white, qCol, 0.35f).A(r >= 4 ? 0.42f : 0.28f);
                    seatShaft.raycastTarget = false;

                    var bGlow = Ui.Box(seat, new Vector2(cardSz.x * 1.62f, cardSz.y * 1.46f), Vector2.zero,
                        qCol.A(r >= 4 ? 0.84f : 0.62f), Art.SoftDot, "backGlow");
                    bGlow.raycastTarget = false;
                    var bRim = Ui.Box(seat, new Vector2(cardSz.x + 14f, cardSz.y + 14f), Vector2.zero,
                        qCol.A(r >= 4 ? 0.95f : 0.78f), Art.Rounded, "backRim");
                    bRim.raycastTarget = false;
                    if (!qaBacksOnly)
                    {
                        int ci = i;
                        Tween.Run(bGlow, 999f, k =>
                        {
                            float ph = Mathf.Sin(k * 999f * 4.5f + ci);
                            float a = (r >= 4 ? 0.60f : 0.42f) + (r >= 4 ? 0.26f : 0.20f) * ph;
                            if (bGlow) bGlow.color = qCol.A(a);
                            if (bRim) bRim.color = qCol.A(Mathf.Clamp01(a + 0.22f));
                            if (seatShaft) seatShaft.color = Color.Lerp(Color.white, qCol, 0.35f).A(Mathf.Clamp01((r >= 4 ? 0.36f : 0.24f) + 0.12f * ph));
                        });
                    }
                }
                else
                {
                    var rRim = Ui.Box(seat, new Vector2(cardSz.x + 6f, cardSz.y + 6f), Vector2.zero,
                        qCol.A(0.28f), Art.Rounded, "backRim");
                    rRim.raycastTarget = false;
                }

                var backNode = Ui.Rect(seat, "cardBack");
                backNode.sizeDelta = cardSz;
                var backImg = Ui.Icon(backNode, "ui/gacha_card_back", Mathf.Max(cardSz.x, cardSz.y), Vector2.zero, "backFace");
                backImg.preserveAspect = true;
                backImg.rectTransform.sizeDelta = cardSz;

                // 传说炽金光缝 + 史诗紫电光缝 + 四角星芒闪耀！
                if (r >= 3)
                {
                    var slit = Ui.Box(backNode, new Vector2(cardSz.x * (r >= 4 ? 0.16f : 0.12f), cardSz.y * (r >= 4 ? 0.92f : 0.84f)),
                        Vector2.zero, (r >= 4 ? Pal.Hex("FFF2B0") : Pal.Hex("E9C4FF")).A(r >= 4 ? 0.56f : 0.42f), Art.SoftDot, r >= 4 ? "goldSlit" : "epicSlit");
                    slit.raycastTarget = false;
                    AttachAmbientCornerStars(backNode, cardSz, qCol, r, qaBacksOnly);
                }

                int captured = i;
                Ui.Tap(backImg, () =>
                {
                    if (!boardReady) return;
                    userInteracted = true;
                    FlipCardAt(captured, true);
                }, backNode);
                seat.localScale = qaBacksOnly ? Vector3.one : Vector3.zero;
            }

            if (qaBacksOnly)
            {
                tintVeil.color = maxRarity >= 4
                    ? new Color(0.08f, 0.05f, 0.02f, 0.26f)
                    : maxRarity == 3 ? new Color(0.06f, 0.03f, 0.11f, 0.26f) : new Color(0.03f, 0.05f, 0.10f, 0.24f);

                if (qaMidFlip)
                {
                    // QA Act IV 翻牌进行态定格：下方 5 张已翻（带青光余波）+ 上排中位史诗正在紫芒横斩光爆 + 两侧保留悬念卡背！
                    for (int i = 0; i < n; i++)
                    {
                        bool flipThis = i >= 5 || i == 2 || i == 4;
                        if (!flipThis) continue;
                        var seat = seats[i];
                        var bn = seat.Find("cardBack");
                        var bg = seat.Find("backGlow");
                        var br = seat.Find("backRim");
                        var ss = seat.Find("seatShaft");
                        if (bn) Object.Destroy(bn.gameObject);
                        if (bg) Object.Destroy(bg.gameObject);
                        if (br) Object.Destroy(br.gameObject);
                        if (ss) Object.Destroy(ss.gameObject);

                        var pl = pulls[i];
                        var hd = Defs.Hero(pl.Hero);
                        var front = BuildLacquerHeroCard(seat, hd, pl.New, pl.Shards, cardSz, false, null, 0f, true);
                        AttachAmbientCornerStars(front, cardSz, BeamColor(hd.Rarity), hd.Rarity, true);

                        if (i == 2)
                        {
                            Color ec = BeamColor(hd.Rarity);
                            SpawnPillarBurst(fxLayer, seatPos[i] + new Vector2(0f, 40f), 150f, 640f, ec, 1f, 0.82f, true);
                            var eb = Ui.Icon(fxLayer, "ui/fx_gacha_burst", 330f, seatPos[i], "qaFlipBurst");
                            eb.color = (hd.Rarity == 3 ? Pal.Hex("A858FF") : Color.Lerp(Color.white, ec, 0.32f)).A(0.92f);
                            eb.raycastTarget = false;
                            SpawnArcSlash(fxLayer, seatPos[i], 460f, 64f, ec, -10f, 1f, 0.90f, true);
                            SpawnStarSparks(fxLayer, seatPos[i], 8, ec, 145f, 1f, true);
                        }
                        else if (i == 5 || i == 7)
                        {
                            Color rc = BeamColor(hd.Rarity);
                            SpawnShockBurst(fxLayer, seatPos[i], 190f, rc, 1f, 0.70f, true);
                            SpawnStarSparks(fxLayer, seatPos[i], 4, rc, 95f, 1f, true);
                        }
                    }
                    tipLbl.text = "史诗紫电绽放！星芒横斩连翻进行中";
                }
                return;
            }

            // -------- 启动五幕导演时间轴 --------
            void DropMeteorsToBoard()
            {
                if (finished || !root) return;
                // 隐去中央气旋/横幅，冲霄光柱+速度线+十道水墨彗星流星弧线落阵！
                Tween.Run(vSwirl, 0.24f, k =>
                {
                    if (vSwirl) vSwirl.color = vSwirl.color.A(1f - k);
                    if (vSwirlOuter) vSwirlOuter.color = vSwirlOuter.color.A(0.65f * (1f - k));
                    if (vGlow) vGlow.color = vGlow.color.A(0.45f * (1f - k));
                    if (heraldCg) heraldCg.alpha = 1f - k;
                    if (stageVig) stageVig.color = new Color(0.02f, 0.02f, 0.06f, Mathf.Lerp(0.54f, 0.20f, k));
                    if (boardAura) boardAura.color = peakCol.A(Mathf.Lerp(0f, maxRarity >= 4 ? 0.24f : 0.20f, k));
                });

                SpawnPillarBurst(fxLayer, altarPos + new Vector2(0f, 30f), maxRarity >= 4 ? 380f : 280f, uiH + 180f, peakCol, 0.44f, 0.80f);
                SpawnSpeedLinesPulse(stageWorld, peakCol, maxRarity >= 4 ? 0.48f : 0.34f, 0.38f);
                var centerBurst = Ui.Icon(fxLayer, "ui/fx_gacha_burst", 880f, altarPos, "tenBurst");
                centerBurst.color = maxRarity >= 4 ? Color.Lerp(Color.white, peakCol, 0.32f) : maxRarity == 3 ? Pal.Hex("A858FF") : Pal.Hex("5CCBFF");
                centerBurst.raycastTarget = false;
                Tween.Run(centerBurst, 0.40f, k =>
                {
                    if (!centerBurst) return;
                    centerBurst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.42f, Tween.OutCubic(k));
                    centerBurst.color = centerBurst.color.A(1f - k * k);
                }, () => { if (centerBurst) Object.Destroy(centerBurst.gameObject); });

                Sfx.Play(maxRarity >= 4 ? Snd.Jackpot : Snd.Unlock, 0.90f);
                Haptic(root, maxRarity >= 4 ? 3 : 2);

                Vector2 origin = new Vector2(0f, 190f);
                for (int i = 0; i < n; i++)
                {
                    int idx = i;
                    int r = Defs.Hero(pulls[idx].Hero).Rarity;
                    Color mCol = BeamColor(r);
                    float delay = idx * 0.042f;
                    Tween.Run(root, 0.001f, _ => { }, () =>
                    {
                        if (finished || !root) return;
                        LaunchSkyMeteor(fxLayer, origin, seatPos[idx], mCol, 0.22f, () =>
                        {
                            if (finished || !seats[idx]) return;
                            Sfx.Play(Snd.Card, r >= 3 ? 0.68f : 0.56f, 0.94f + idx * 0.03f);
                            SpawnShockBurst(fxLayer, seatPos[idx], r >= 4 ? 300f : r == 3 ? 235f : 178f, mCol, 0.28f, r >= 3 ? 0.88f : 0.70f);
                            SpawnStarSparks(fxLayer, seatPos[idx], r >= 4 ? 6 : r == 3 ? 4 : 2, mCol, r >= 4 ? 125f : 86f, 0.32f);
                            Tween.Run(seats[idx], 0.18f, k =>
                            {
                                if (seats[idx]) seats[idx].localScale = Vector3.one * Tween.OutBack(k);
                            });
                        });
                    }, delay);
                }

                Tween.Run(root, 0.64f, _ => { }, () =>
                {
                    if (finished || !root) return;
                    boardReady = true;
                    Tween.Fade(titleCg, 0f, 1f, 0.20f);
                    Tween.Fade(actionCg, 0f, 1f, 0.22f);

                    // 告别死等发呆：若 0.72 秒内未手动点牌，自动启动「低品→高品」丝滑波浪连翻！
                    Tween.Run(root, 0.72f, _ => { }, () =>
                    {
                        if (!finished && root && !userInteracted && !fastFlipping && !spotlightActive && flippedCount < n)
                            continueWave?.Invoke(false);
                    });
                });
            }

            // Act I：擂鼓开天盘 + 双旋水墨气旋 + 20 枚聚星流萤（0.00–0.56s）
            Color omenStart = maxRarity >= 4 ? BeamColor(3) : maxRarity == 3 ? BeamColor(2) : peakCol;
            string omenShout = maxRarity >= 4 ? "星盘泛紫！大将欲出！"
                : maxRarity == 3 ? "擂鼓聚星！青光凝阵！"
                : "敲锣摇人！十星齐聚！";
            ShowHerald(omenShout, omenStart, Pal.Hex("FFF6CE"));

            void StrikeDrum(float vol, float pitch, float scaleKick)
            {
                if (!drumImg || finished) return;
                Sfx.Play(Snd.Drum, vol, pitch);
                Haptic(root, 1);
                SpawnShockBurst(fxLayer, altarPos, 360f * scaleKick, omenStart, 0.32f, 0.78f);
                Tween.Run(drumImg, 0.20f, k =>
                {
                    if (!drumImg) return;
                    float sx = k < 0.28f ? Mathf.Lerp(1f, 1.18f * scaleKick, k / 0.28f) : Mathf.Lerp(1.18f * scaleKick, 1f, Tween.OutBack((k - 0.28f) / 0.72f));
                    float sy = k < 0.28f ? Mathf.Lerp(1f, 0.84f, k / 0.28f) : Mathf.Lerp(0.84f, 1f, Tween.OutBack((k - 0.28f) / 0.72f));
                    drumImg.rectTransform.localScale = new Vector3(sx, sy, 1f);
                });
            }

            drumImg.color = Color.white;
            StrikeDrum(0.92f, 0.96f, 1.0f);
            SpawnConvergingSpirits(fxLayer, altarPos, 20, omenStart, 0.48f);

            // 第二声急鼓 + 蓄力音频爬升
            Tween.Run(root, 0.24f, _ => { }, () =>
            {
                if (finished || !root) return;
                StrikeDrum(1.0f, 1.12f, 1.10f);
                Sfx.Play(Snd.Spell, 0.78f, 1.05f);
            });

            Tween.Run(vSwirl, 0.54f, k =>
            {
                if (finished) return;
                if (vSwirl) vSwirl.color = Color.Lerp(Color.white, omenStart, 0.42f).A(k * 0.94f);
                if (vSwirlOuter) vSwirlOuter.color = Color.Lerp(Color.white, omenStart, 0.55f).A(k * 0.62f);
                if (vGlow) vGlow.color = omenStart.A(k * 0.46f);
                if (stageVig) stageVig.color = new Color(0.02f, 0.02f, 0.06f, k * 0.54f);
                vortexWrap.localScale = Vector3.one * Mathf.Lerp(0.64f, 1.10f, Tween.OutCubic(k));
                stageWorld.localScale = Vector3.one * Mathf.Lerp(1f, 1.09f, Tween.OutCubic(k));
            }, () =>
            {
                if (finished || !root) return;
                // 战鼓化光爆散，进入 Act II 全品阶高潮！
                if (drumImg)
                {
                    Tween.Run(drumImg, 0.16f, k =>
                    {
                        if (!drumImg) return;
                        drumImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.48f, k);
                        drumImg.color = Color.white.A(1f - k);
                    });
                }

                if (maxRarity >= 4)
                {
                    // Act II-A 传说大逆袭：65ms 凝固顿帧 → 紫极生金双雷裂空 + 九霄金柱 + 双星芒横斩 + 动漫速度线！
                    vSpin = 0f;
                    Tween.Run(root, 0.065f, _ => { }, () =>
                    {
                        if (finished || !root) return;
                        vSpin = 240f;
                        vGlow.color = peakCol.A(0.66f);
                        vSwirl.color = Color.Lerp(Color.white, peakCol, 0.22f).A(1f);
                        if (vSwirlOuter) vSwirlOuter.color = Color.Lerp(Color.white, peakCol, 0.34f).A(0.84f);
                        Sfx.Play(Snd.Thunder, 1f);
                        Sfx.Play(Snd.Awaken, 0.88f);
                        Haptic(root, 3);
                        TenFlash(Pal.Hex("FFF0B2"), 0.80f, 0.34f);
                        TenShake(15f, 0.32f);
                        ShowHerald("紫极生金！天罡猛将现世！", peakCol, Pal.Hex("FFF6BE"));

                        SpawnPillarBurst(fxLayer, altarPos + new Vector2(0f, 40f), 460f, uiH + 240f, peakCol, 0.54f, 0.92f);
                        SpawnSpeedLinesPulse(stageWorld, peakCol, 0.62f, 0.48f);
                        SpawnArcSlash(fxLayer, altarPos, 1180f, 118f, peakCol, -11f, 0.34f);
                        SpawnArcSlash(fxLayer, altarPos, 1100f, 84f, Pal.Hex("FFF4C0"), 14f, 0.30f, 0.86f);
                        SpawnStarSparks(fxLayer, altarPos, 14, peakCol, 380f, 0.46f);

                        var crack = Ui.Icon(fxLayer, "ui/fx_gacha_crack", 860f, altarPos, "tenCrack");
                        crack.color = Color.Lerp(peakCol, Color.white, 0.32f);
                        crack.raycastTarget = false;
                        Tween.Run(crack, 0.44f, k =>
                        {
                            if (!crack) return;
                            crack.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.58f, 1.44f, Tween.OutCubic(k));
                            crack.color = crack.color.A(1f - k * k);
                        }, () => { if (crack) Object.Destroy(crack.gameObject); });

                        var bolt = Ui.Icon(fxLayer, "ui/fx_lightning_crack", 780f, altarPos, "tenBolt");
                        bolt.color = Color.Lerp(Color.white, peakCol, 0.25f).A(0.85f);
                        bolt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
                        bolt.raycastTarget = false;
                        Tween.Run(bolt, 0.38f, k =>
                        {
                            if (!bolt) return;
                            bolt.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.38f, Tween.OutCubic(k));
                            bolt.color = bolt.color.A(0.85f * (1f - k * k));
                        }, () => { if (bolt) Object.Destroy(bolt.gameObject); });

                        Tween.Run(root, 0.46f, _ => { }, () =>
                        {
                            if (finished || !root) return;
                            Tween.Run(stageWorld, 0.32f, k => { if (stageWorld) stageWorld.localScale = Vector3.one * Mathf.Lerp(1.09f, 1f, Tween.OutCubic(k)); });
                            DropMeteorsToBoard();
                        });
                    });
                }
                else if (maxRarity == 3)
                {
                    // Act II-B 史诗破云逆袭（覆盖绝大多数十连！）：45ms 顿帧 → 青极生紫双裂空 + 紫霄天柱 + 星芒横斩 + 速度线！
                    vSpin = 0f;
                    Tween.Run(root, 0.045f, _ => { }, () =>
                    {
                        if (finished || !root) return;
                        vSpin = 200f;
                        vGlow.color = peakCol.A(0.58f);
                        vSwirl.color = Color.Lerp(Color.white, peakCol, 0.28f).A(1f);
                        if (vSwirlOuter) vSwirlOuter.color = Color.Lerp(Color.white, peakCol, 0.38f).A(0.78f);
                        Sfx.Play(Snd.ThunderCast, 0.95f);
                        Sfx.Play(Snd.Spell, 0.85f, 1.15f);
                        Haptic(root, 2);
                        TenFlash(Pal.Hex("ECD2FF"), 0.54f, 0.28f);
                        TenShake(10f, 0.26f);
                        ShowHerald("紫电破云！史诗乡亲降临！", peakCol, Pal.Hex("F5E6FF"));

                        SpawnPillarBurst(fxLayer, altarPos + new Vector2(0f, 40f), 360f, uiH + 220f, peakCol, 0.48f, 0.86f);
                        SpawnSpeedLinesPulse(stageWorld, peakCol, 0.50f, 0.42f);
                        SpawnArcSlash(fxLayer, altarPos, 1040f, 94f, peakCol, -10f, 0.32f);
                        SpawnStarSparks(fxLayer, altarPos, 10, peakCol, 320f, 0.42f);

                        var crack = Ui.Icon(fxLayer, "ui/fx_gacha_crack", 760f, altarPos, "epicCrack");
                        crack.color = Color.Lerp(peakCol, Color.white, 0.34f);
                        crack.raycastTarget = false;
                        Tween.Run(crack, 0.40f, k =>
                        {
                            if (!crack) return;
                            crack.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.60f, 1.38f, Tween.OutCubic(k));
                            crack.color = crack.color.A(1f - k * k);
                        }, () => { if (crack) Object.Destroy(crack.gameObject); });

                        var bolt = Ui.Icon(fxLayer, "ui/fx_lightning_crack", 660f, altarPos, "epicBolt");
                        bolt.color = Color.Lerp(Color.white, peakCol, 0.32f).A(0.76f);
                        bolt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -15f);
                        bolt.raycastTarget = false;
                        Tween.Run(bolt, 0.34f, k =>
                        {
                            if (!bolt) return;
                            bolt.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.66f, 1.32f, Tween.OutCubic(k));
                            bolt.color = bolt.color.A(0.76f * (1f - k * k));
                        }, () => { if (bolt) Object.Destroy(bolt.gameObject); });

                        Tween.Run(root, 0.40f, _ => { }, () =>
                        {
                            if (finished || !root) return;
                            Tween.Run(stageWorld, 0.30f, k => { if (stageWorld) stageWorld.localScale = Vector3.one * Mathf.Lerp(1.09f, 1f, Tween.OutCubic(k)); });
                            DropMeteorsToBoard();
                        });
                    });
                }
                else
                {
                    // Act II-C 稀有青锋破阵（零哑火！照样有青光天柱+星芒斩+震屏）
                    vSpin = 165f;
                    Sfx.Play(Snd.Spell, 0.88f, 1.10f);
                    TenFlash(Pal.Hex("CBEBFF"), 0.34f, 0.24f);
                    TenShake(6f, 0.20f);
                    ShowHerald("青锋破阵！群英齐聚！", peakCol, Pal.Hex("E4F5FF"));
                    SpawnPillarBurst(fxLayer, altarPos + new Vector2(0f, 30f), 280f, uiH + 180f, peakCol, 0.38f, 0.76f);
                    SpawnArcSlash(fxLayer, altarPos, 920f, 76f, peakCol, -8f, 0.28f);
                    SpawnStarSparks(fxLayer, altarPos, 8, peakCol, 260f, 0.36f);

                    Tween.Run(root, 0.30f, _ => { }, () =>
                    {
                        if (finished || !root) return;
                        Tween.Run(stageWorld, 0.28f, k => { if (stageWorld) stageWorld.localScale = Vector3.one * Mathf.Lerp(1.09f, 1f, Tween.OutCubic(k)); });
                        DropMeteorsToBoard();
                    });
                }
            });
        }

        static void LaunchSkyMeteor(Transform parent, Vector2 from, Vector2 to, Color col, float dur, Action onHit)
        {
            var m = Ui.Icon(parent, "ui/fx_gacha_meteor", 280f, from, "meteor");
            m.color = Color.Lerp(Color.white, col, 0.38f);
            m.raycastTarget = false;
            Vector2 mid = (from + to) * 0.5f + new Vector2((to.x >= from.x ? -1f : 1f) * 75f, 110f);
            Vector2 prev = from;
            Tween.Run(m, dur, k =>
            {
                float t = Tween.InCubic(k) * 0.30f + Tween.OutCubic(k) * 0.70f;
                float u = 1f - t;
                Vector2 p = u * u * from + 2f * u * t * mid + t * t * to;
                Vector2 vel = p - prev;
                if (vel.sqrMagnitude > 0.25f)
                {
                    // fx_gacha_meteor 源图头朝左下（约 -148°），校正对齐飞行切线方向
                    float ang = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg + 148f;
                    m.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                }
                prev = p;
                m.rectTransform.anchoredPosition = p;
                m.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.05f, k);
            }, () =>
            {
                if (m) Object.Destroy(m.gameObject);
                onHit?.Invoke();
            });
        }

        // =========================================================================================
        // 阶段五：「守村大捷」高定全屏 2×5 漆器庆典结算屏（零几何圆框 · 支持点击重温大特写）
        // =========================================================================================

        static void ShowRecruitSummary(Transform layer, List<Pull> pulls, bool instantQa)
        {
            int n = pulls.Count;
            var merged = MergePulls(pulls);
            int mCount = merged.Count;
            int maxRarity = 2, orangeCnt = 0, purpleCnt = 0;
            HeroDef bestHero = Defs.Hero(pulls[0].Hero);
            foreach (var pl in pulls)
            {
                var hd = Defs.Hero(pl.Hero);
                if (hd.Rarity > maxRarity) { maxRarity = hd.Rarity; bestHero = hd; }
                if (hd.Rarity >= 4) orangeCnt++;
                else if (hd.Rarity == 3) purpleCnt++;
            }

            SafeReplaceOverlay(layer, "fx_recruit_sum");
            var root = Ui.Rect(layer, "fx_recruit_sum");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            if (!instantQa) Tween.Fade(cg, 0f, 1f, 0.16f);
            Ui.Fill(root, new Color(0.02f, 0.03f, 0.06f, 1f), true, "block");
            root.SetAsLastSibling();

            float uiH = Ui.Height;
            var stageWorld = BuildScrollStage(root, out _, out var tintVeil);
            tintVeil.color = maxRarity >= 4
                ? new Color(0.08f, 0.05f, 0.02f, 0.36f)
                : new Color(0.02f, 0.04f, 0.09f, 0.34f);

            Color themeCol = BeamColor(maxRarity);
            var softSky = Ui.Box(stageWorld, new Vector2(1280f, 880f), new Vector2(0f, 240f), themeCol.A(0.24f), Art.SoftDot, "softSky");
            softSky.raycastTarget = false;
            SpawnGoldLeafEmbers(stageWorld, maxRarity >= 4 ? 32 : 22, Pal.Hex("FFD868"), instantQa);
            if (!instantQa)
            {
                Sfx.Play(maxRarity >= 4 ? Snd.Jackpot : Snd.Reward, 0.94f);
                SpawnSpeedLinesPulse(stageWorld, themeCol, maxRarity >= 4 ? 0.44f : 0.30f, 0.48f);
            }

            // 1) 顶部皇家冠冕与收获胶囊
            float topSafe = uiH * 0.5f - Ui.SafeTop;
            float crownY = Mathf.Min(topSafe - 118f, 690f);
            if (!instantQa)
            {
                var crownFlare = Ui.Icon(stageWorld, "ui/fx_gacha_burst", 760f, new Vector2(0f, crownY), "crownFlare");
                crownFlare.color = Color.Lerp(Color.white, themeCol, 0.36f).A(0.82f);
                crownFlare.raycastTarget = false;
                Tween.Run(crownFlare, 0.52f, k =>
                {
                    if (!crownFlare) return;
                    crownFlare.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.38f, Tween.OutCubic(k));
                    crownFlare.color = crownFlare.color.A(0.82f * (1f - k * k));
                }, () => { if (crownFlare) Object.Destroy(crownFlare.gameObject); });
            }
            var crown = Ui.Rect(root, "sumCrown");
            crown.anchoredPosition = new Vector2(0f, crownY);
            crown.sizeDelta = new Vector2(820f, 168f);
            var crownImg = Ui.Icon(crown, "ui/gacha_sum_crown", 820f, Vector2.zero, "crownFace");
            crownImg.preserveAspect = false;
            crownImg.rectTransform.sizeDelta = new Vector2(820f, 168f);
            crownImg.raycastTarget = false;
            Ui.Outlined(crown, n > 1 ? "十连大捷" : "招贤纳士", 60, Pal.Hex("FFF9DE"),
                new Vector2(0f, -8f), new Vector2(460f, 84f), Pal.Hex("4E1608"), 4.0f);
            if (!instantQa) Tween.Pop(crown, 0.26f);

            string statStr = orangeCnt > 0
                ? $"本轮十连大捷：<color=#FFD84D>传说 ×{orangeCnt}</color>  ·  <color=#E29EFF>史诗 ×{purpleCnt}</color>  ·  共 <color=#7CF29C>{n}</color> 抽"
                : purpleCnt > 0
                    ? $"本轮擂鼓招得 <color=#7CF29C>{n}</color> 次嘉奖  ·  含 <color=#E6A6FF>史诗乡亲 ×{purpleCnt}</color>"
                    : $"本轮敲锣摇人共获 <color=#7CF29C>{n}</color> 次乡亲嘉奖";
            var subPill = Ui.Rect(root, "subPill");
            subPill.anchoredPosition = new Vector2(0f, crownY - 102f);
            subPill.sizeDelta = new Vector2(780f, 48f);
            Ui.Box(subPill, new Vector2(760f, 44f), Vector2.zero, new Color(0.05f, 0.08f, 0.14f, 0.84f), Art.Pill).raycastTarget = false;
            Ui.Box(subPill, new Vector2(752f, 2f), new Vector2(0f, 21f), Pal.Gold.A(0.50f), Art.White).raycastTarget = false;
            Ui.Outlined(subPill, statStr, 24, Pal.Hex("F4F9FF"), Vector2.zero, new Vector2(740f, 42f), Pal.Ink, 1.8f);

            // 2) 中央无遮挡全屏 2×5 四阶漆器大立绘阵列（10 抽直接按稀缺度排序完整展陈所有卡，视觉气势拉满！）
            bool showAllTen = n >= 10;
            int totalCards = showAllTen ? n : mCount;
            var displayList = new List<MergedPull>(totalCards);
            if (showAllTen)
            {
                var sorted = new List<Pull>(pulls);
                sorted.Sort((a, b) =>
                {
                    int rr = Defs.Hero(b.Hero).Rarity.CompareTo(Defs.Hero(a.Hero).Rarity);
                    if (rr != 0) return rr;
                    if (a.New != b.New) return a.New ? -1 : 1;
                    return b.Shards.CompareTo(a.Shards);
                });
                foreach (var pl in sorted)
                {
                    displayList.Add(new MergedPull
                    {
                        Hero = pl.Hero,
                        Def = Defs.Hero(pl.Hero),
                        AnyNew = pl.New,
                        GainShards = pl.Shards,
                        Count = 1,
                    });
                }
            }
            else
            {
                displayList.AddRange(merged);
            }

            int maxPerRow = totalCards <= 4 ? Mathf.Max(1, totalCards) : totalCards <= 8 ? 4 : 5;
            int rows = (totalCards + maxPerRow - 1) / maxPerRow;
            Vector2 cardSz = totalCards == 1 ? new Vector2(312f, 416f)
                : maxPerRow == 5 ? new Vector2(192f, 256f)
                : new Vector2(228f, 304f);
            float stepX = maxPerRow == 5 ? 204f : cardSz.x + 18f;
            float stepY = cardSz.y + 24f;
            float gridCenterY = rows == 1 ? 150f : 148f;

            for (int i = 0; i < totalCards; i++)
            {
                int row = i / maxPerRow;
                int col = i % maxPerRow;
                int colsInRow = Mathf.Min(maxPerRow, totalCards - row * maxPerRow);
                float x = (col - (colsInRow - 1) * 0.5f) * stepX;
                float y = gridCenterY + ((rows - 1) * 0.5f - row) * stepY;

                var mp = displayList[i];
                var slotWrap = Ui.Rect(root, "sumSlot_" + i);
                slotWrap.anchoredPosition = new Vector2(x, y);
                slotWrap.sizeDelta = cardSz;

                var capturedPull = new Pull { Hero = mp.Hero, New = mp.AnyNew, Shards = mp.GainShards };
                var builtCard = BuildLacquerHeroCard(slotWrap, mp.Def, mp.AnyNew, mp.GainShards, cardSz, true,
                    () => ShowSingleRecruitStage(layer, capturedPull, null, false),
                    0.16f + i * 0.05f, instantQa);
                AttachAmbientCornerStars(builtCard, cardSz, BeamColor(mp.Def.Rarity), mp.Def.Rarity, instantQa);

                if (!instantQa)
                {
                    slotWrap.localScale = Vector3.zero;
                    int rCard = mp.Def.Rarity;
                    Vector2 cardPos = new Vector2(x, y);
                    float popDelay = 0.06f + i * 0.045f;
                    Tween.Run(slotWrap, 0.20f, k => { if (slotWrap) slotWrap.localScale = Vector3.one * Tween.OutBack(k); }, () =>
                    {
                        if (rCard >= 3 && root)
                        {
                            Color rc = BeamColor(rCard);
                            SpawnShockBurst(stageWorld, cardPos, rCard >= 4 ? 260f : 210f, rc, 0.34f, rCard >= 4 ? 0.84f : 0.68f);
                            SpawnStarSparks(stageWorld, cardPos, rCard >= 4 ? 5 : 3, rc, 108f, 0.38f);
                        }
                    }, popDelay);
                }
            }

            // 3) 额外获赠条（守村信物 + 招募经验，紧凑雅致）
            float botSafe = -uiH * 0.5f + Ui.SafeBottom;
            bool showBrag = maxRarity >= 3 && Meta.CanShareHeroBrag(S, Profile.Today);
            float btnY = Mathf.Max(botSafe + (showBrag ? 196f : 116f), -650f);
            float bonusY = Mathf.Min(gridCenterY - (rows * stepY * 0.5f) - 72f, btnY + 178f);
            bonusY = Mathf.Max(bonusY, btnY + 148f);

            var bonusBar = Ui.Rect(root, "bonusStrip");
            bonusBar.anchoredPosition = new Vector2(0f, bonusY);
            bonusBar.sizeDelta = new Vector2(884f, 104f);
            Ui.Box(bonusBar, new Vector2(884f, 100f), Vector2.zero, new Color(0.04f, 0.07f, 0.13f, 0.86f), Art.Rounded).raycastTarget = false;
            Ui.Box(bonusBar, new Vector2(876f, 2f), new Vector2(0f, 49f), Pal.Gold.A(0.45f), Art.White).raycastTarget = false;

            Ui.Outlined(bonusBar, "额外获赠", 24, Pal.Hex("FFE694"), new Vector2(-356f, 0f), new Vector2(132f, 40f), Pal.Ink, 1.8f);
            int gainCred = n * Meta.CreditsPerPull;
            BuildInlineBonus(bonusBar, new Vector2(-106f, 0f), 292f, "ic_credit", $"守村信物 ×{gainCred}",
                () => Ui.Hint(bonusBar, "守村信物", $"本轮获赠 +{gainCred}（当前共 {Meta.RecruitCredits(S)}）\n可在供销社【信物商店】半价定向兑换已拥有乡亲碎片"));
            BuildInlineBonus(bonusBar, new Vector2(236f, 0f), 344f, "stage_drum", $"招募经验 +{n} (Lv.{S.RecruitLv})",
                () => Ui.Hint(bonusBar, $"招募等级 Lv.{S.RecruitLv}", $"每招募 1 次积累 1 点招募经验\n升级永久提高传说与史诗乡亲招募概率！"));

            // 4) 底部行动按钮 + 炫耀欧气裂变长牌
            var btns = Ui.Rect(root, "btns");
            btns.anchoredPosition = new Vector2(0f, btnY);
            Ui.Btn(btns, "收入麾下", new Vector2(316f, 114f), new Vector2(-182f, 0f), Pal.Azure, () => MetaFx.Dismiss(root), 38);

            var againBtn = Ui.SubBtn(btns, n > 1 ? "再招十次" : "再招一次", "ic_token", $"{S.Tokens}/{n}",
                new Vector2(336f, 114f), new Vector2(178f, 0f), Pal.Gold, () =>
                {
                    MetaFx.Dismiss(root);
                    Game.I?.Home?.DoRecruit(n, false);
                }, 36, 23);
            if (n >= 10) Badge(againBtn, "必出史诗", Pal.Red, new Vector2(112f, 34f), new Vector2(-98f, 54f), 19);
            if (S.Tokens >= n) Dot(againBtn, new Vector2(152f, 46f));

            if (showBrag)
            {
                string bragCopy = orangeCnt > 0
                    ? $"十连爆出传说乡亲【{bestHero.Name}】！快来《村口大战外星人》比比谁更欧！"
                    : $"十连招募狂揽 {purpleCnt} 位史诗乡亲！快来《村口大战外星人》一起守幸福村！";
                AttachBragShareStrip(btns, new Vector2(0f, -110f), bragCopy);
            }
        }

        static void BuildInlineBonus(Transform parent, Vector2 pos, float pillW, string icon, string text, Action onTap)
        {
            var pill = Ui.Rect(parent, "b_" + icon);
            pill.anchoredPosition = pos;
            pill.sizeDelta = new Vector2(pillW, 66f);
            var bg = Ui.Box(pill, new Vector2(pillW, 62f), Vector2.zero, new Color(0.10f, 0.16f, 0.26f, 0.78f), Art.Pill);
            Ui.Icon(pill, icon, 44f, new Vector2(-pillW * 0.5f + 38f, 0f)).raycastTarget = false;
            var lbl = Ui.Outlined(pill, text, 21, Color.white, new Vector2(24f, 0f), new Vector2(pillW - 72f, 40f), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            lbl.raycastTarget = false;
            Ui.Tap(bg, onTap, pill);
        }

        static void AttachBragShareStrip(Transform parent, Vector2 pos, string shareTitle)
        {
            var brag = Ui.Rect(parent, "bragShareBtn");
            brag.sizeDelta = new Vector2(492f, 76f);
            brag.anchoredPosition = pos;
            var bragFace = Ui.Skin(brag, "gacha_dock_gold", new Vector2(492f, 76f), Vector2.zero, 0.56f, null, "bg");
            Ui.Icon(brag, "ic_flag", 46f, new Vector2(-194f, 2f), "flag").raycastTarget = false;
            var bragLbl = Ui.Outlined(brag, $"炫耀欧气 · 领 {Meta.ShareHeroBragIngots} 星钻", 26, Pal.Hex("FFE99C"),
                new Vector2(12f, 1f), new Vector2(344f, 44f), Pal.Hex("1A0D04"), 1.8f);
            bragLbl.raycastTarget = false;
            Ui.Icon(brag, "ic_ingot", 38f, new Vector2(198f, 1f), "ingot").raycastTarget = false;
            bool bragDone = false;
            Ui.Tap(bragFace, () =>
            {
                if (bragDone || !Meta.CanShareHeroBrag(S, Profile.Today))
                {
                    Ui.Toast("今日乡亲炫耀礼已领取", 200f);
                    return;
                }
                WxProfile.ShareWithReward("hero_brag", shareTitle, () =>
                {
                    if (!Meta.ClaimShareHeroBrag(S, Profile.Today)) return;
                    bragDone = true;
                    Save();
                    if (bragLbl) bragLbl.text = "今日炫耀礼已领取";
                    if (bragFace) bragFace.color = new Color(0.74f, 0.78f, 0.84f, 0.85f);
                    Sfx.Play(Snd.Coin, 0.85f);
                    Ui.Toast($"分享成功！获赠 {Meta.ShareHeroBragIngots} 星钻", 220f);
                }, true);
            }, brag);
        }

        static void Haptic(Object owner, int level)
        {
            int pulses = level >= 3 ? 3 : level == 2 ? 2 : 1;
            string type = level >= 3 ? "heavy" : level == 2 ? "medium" : "light";
            for (int p = 0; p < pulses; p++)
                Tween.Run(owner, 0.001f, _ => { }, () => VibrateShort(type), p * 0.10f);
        }

        static void VibrateShort(string type)
        {
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.VibrateShort(type);
                return;
            }
#if !DOUYIN_MINIGAME
            try
            {
                var wx = Type.GetType("WeChatWASM.WX, Wx") ?? Type.GetType("WeChatWASM.WX");
                if (wx == null) return;
                var optT = wx.Assembly.GetType("WeChatWASM.VibrateShortOption");
                if (optT == null) return;
                var opt = Activator.CreateInstance(optT);
                var f = optT.GetField("type");
                if (f != null) f.SetValue(opt, type);
                else optT.GetProperty("type")?.SetValue(opt, type);
                wx.GetMethod("VibrateShort", new[] { optT })?.Invoke(null, new[] { opt });
            }
            catch (Exception) { }
#endif
        }

        static List<MergedPull> MergePulls(List<Pull> pulls)
        {
            var map = new Dictionary<HeroId, int>();
            var list = new List<MergedPull>();
            foreach (var pl in pulls)
            {
                if (!map.TryGetValue(pl.Hero, out int idx))
                {
                    idx = list.Count;
                    map[pl.Hero] = idx;
                    list.Add(new MergedPull
                    {
                        Hero = pl.Hero,
                        Def = Defs.Hero(pl.Hero),
                        AnyNew = pl.New,
                        GainShards = pl.Shards,
                        Count = 1,
                    });
                }
                else
                {
                    var cur = list[idx];
                    cur.AnyNew |= pl.New;
                    cur.GainShards += pl.Shards;
                    cur.Count++;
                    list[idx] = cur;
                }
            }
            list.Sort((a, b) =>
            {
                int r = b.Def.Rarity.CompareTo(a.Def.Rarity);
                if (r != 0) return r;
                if (a.AnyNew != b.AnyNew) return a.AnyNew ? -1 : 1;
                return b.GainShards.CompareTo(a.GainShards);
            });
            return list;
        }
    }
}
