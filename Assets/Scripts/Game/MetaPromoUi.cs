using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// Phase-1 零预算发行专属弹窗：口令兑换（支持一键粘贴、微信原生键盘输入、图块化奖励预览与 redeem_attribution 反向染色）。
    /// </summary>
    public static partial class MetaUi
    {
        static readonly List<Item> PromoPreviewItems = new List<Item>
        {
            new Item(Cur.Token, 2),
            new Item(Cur.Ingot, 150),
            new Item(Cur.Copper, 2000),
        };

        /// <summary>打开口令兑换弹窗（位于设置页「福利与分享」入口）。</summary>
        public static void GiftCode(Transform layer, Action onRedeemed = null, string prefillCode = "")
        {
            WxProfile.Hide();
            var m = Modal(layer, "gift_code", "口令兑换", new Vector2(860, 780), out var p, Pal.Hex("3A6E98"));

            Ui.Label(p, "输入视频号、小红书或B站专属口令，即领村委补给", 24, WarmSub,
                new Vector2(0, 262), new Vector2(760, 44), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 输入框槽位 + 右侧「粘贴」按钮（手机端一键粘贴，零手打阻力）
            var inputWell = Ui.Box(p, new Vector2(548, 96), new Vector2(-92, 168), Pal.Hex("F4E6CC"), Art.Rounded, "codeWell");
            var border = Ui.Box(inputWell.transform, new Vector2(544, 92), Vector2.zero, Pal.Hex("FFF9EC"), Art.Rounded, "codeInner");
            border.raycastTarget = false;

            var field = Ui.Rect(inputWell.transform, "codeField");
            field.sizeDelta = new Vector2(512, 82);
            var hitImg = field.gameObject.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0.001f);

            var shown = Ui.Label(field, "", 38, Pal.Hex("4E2C06"), Vector2.zero, new Vector2(490, 74),
                TextAnchor.MiddleCenter, Fonts.Heavy, "codeText");
            shown.supportRichText = false;
            var ph = Ui.Label(field, "请输入口令码", 32, Pal.Hex("B29472"), Vector2.zero, new Vector2(490, 74),
                TextAnchor.MiddleCenter, Fonts.Bold, "codePh");
            ph.raycastTarget = false;

            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = shown;
            input.placeholder = ph;
            input.characterLimit = 24;
            input.lineType = InputField.LineType.SingleLine;
            input.caretColor = Pal.Hex("4E2C06");
            input.selectionColor = new Color(0.91f, 0.71f, 0.35f, 0.45f);
            if (!string.IsNullOrEmpty(prefillCode)) input.text = prefillCode;

            var hintLbl = Ui.Label(p, "不区分大小写，每个口令码每账号限领 1 次", 22, WarmSub,
                new Vector2(0, 88), new Vector2(740, 40), TextAnchor.MiddleCenter, Fonts.Bold);

            void SetCodeText(string raw)
            {
                string norm = Meta.NormalizeGiftCode(raw);
                input.text = string.IsNullOrEmpty(norm) ? (raw ?? "").Trim() : norm;
            }

            void TrySubmit()
            {
                WxProfile.CloseWxKeyboard();
                var res = Meta.TryRedeemGiftCode(S, input.text);
                if (!res.Ok)
                {
                    hintLbl.text = res.Message;
                    hintLbl.color = Pal.Hex("C0392B");
                    Ui.Toast(res.Message, 210f);
                    return;
                }
                Save();
                Analytics.RedeemAttributionCode(res.Code, res.Summary, res.ChannelHint);
                Sfx.Play(Snd.Jackpot, 0.65f);
                Close(m);
                ShowRewards(layer, res.Title, res.Rewards.Items, null, onRedeemed);
            }

            // 微信端点击输入框主动唤起原生键盘；非微信端沿用 Unity InputField 键盘输入
            if (WxProfile.CanAsk)
            {
                var wxHit = Ui.Box(inputWell.transform, new Vector2(548, 96), Vector2.zero, new Color(1f, 1f, 1f, 0f), null, "wxKbHit");
                Ui.Tap(wxHit, () =>
                {
                    WxProfile.OpenWxKeyboard(input.text, 24,
                        v => { input.text = v ?? ""; },
                        v => { SetCodeText(v); TrySubmit(); });
                }, null, false);
            }
            else if (string.IsNullOrEmpty(prefillCode))
            {
                input.ActivateInputField();
            }

            Ui.Btn(p, "粘贴", new Vector2(168, 92), new Vector2(288, 168), Pal.Azure, () =>
            {
                WxProfile.ReadClipboard(clip =>
                {
                    string norm = Meta.NormalizeGiftCode(clip);
                    if (string.IsNullOrEmpty(norm))
                    {
                        hintLbl.text = "剪贴板暂无可用口令，请先复制后再粘贴";
                        hintLbl.color = Pal.Hex("B56E06");
                        Ui.Toast("剪贴板里还没有口令码", 190f);
                        return;
                    }
                    input.text = norm;
                    hintLbl.text = $"已粘贴口令「{norm}」，点击立即兑换";
                    hintLbl.color = Pal.Hex("2D7A4D");
                });
            }, 34);

            // 图标+数值礼包预览槽（严禁纯文字密字墙）
            var rwWell = Ui.Skin(p, "modal_well", new Vector2(760, 224), new Vector2(0, -56), 1f);
            Ui.Label(rwWell.transform, "军饷补给示例（按不同活动口令发放）", 22, WarmSub,
                new Vector2(0, 84), new Vector2(700, 34), TextAnchor.MiddleCenter, Fonts.Heavy);
            ItemRow(rwWell.transform, PromoPreviewItems, new Vector2(0, -2), 100);

            int used = S != null && S.RedeemedCodes != null ? S.RedeemedCodes.Count : 0;
            Ui.Label(p, $"本账号已领推广口令：{used}/{Meta.MaxPromoCodesPerAccount}", 22, WarmSub,
                new Vector2(0, -196), new Vector2(680, 36), TextAnchor.MiddleCenter, Fonts.Bold);

            Ui.Btn(p, "关闭", new Vector2(256, 96), new Vector2(-176, -286), Pal.Slate, () =>
            {
                WxProfile.CloseWxKeyboard();
                Close(m);
            }, 36);
            Ui.Btn(p, "立即兑换", new Vector2(336, 96), new Vector2(146, -286), Pal.Gold, TrySubmit, 38, null, Pal.Hex("543008"));
        }

        /// <summary>触发设置页「邀请好友」并按每日首次规则发放 50 星钻。</summary>
        public static void TriggerSettingsInvite(Transform layer)
        {
            int cleared = S != null ? S.Cleared : 0;
            string title = cleared > 0
                ? $"我已在《村口大战外星人》连破 {cleared} 关，快来幸福村助阵！"
                : "村口大战外星人！单手竖屏村口合成塔防，点开一起破阵！";
            WxProfile.SharePromo("settings_invite", title, Meta.ShareBragCreativeId, false, ok =>
            {
                if (!ok)
                {
                    Ui.Toast(DouyinBridge.IsDouyin ? "分享给抖音好友后即可领每日好礼" : "分享给微信好友后即可领每日好礼", 210f);
                    return;
                }
                var rw = Meta.ClaimShareBragReward(S, Profile.Today);
                if (rw != null)
                {
                    Save();
                    Sfx.Play(Snd.Jackpot, 0.6f);
                    if (layer)
                    {
                        Settings(layer);
                        ShowRewards(layer, "每日分享好礼", rw.Items);
                    }
                    else
                    {
                        Ui.Toast($"分享成功，获赠 {Meta.ShareBragIngots} 星钻", 210f);
                    }
                }
                else
                {
                    Ui.Toast("已发出幸福村守村帖，谢谢支持！", 200f);
                }
            });
        }
    }
}
