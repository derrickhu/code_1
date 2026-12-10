using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// 全局「战力飙升」顶级视觉横幅：
    /// 只要局外养成（换强将上阵、乡亲升级、装备强化、图腾镶嵌、神兵/华服解锁等）引起总战力净提升，
    /// 立刻在屏幕中上方弹出鎏金战力横幅，数字高速滚动、翠绿增幅弹跳入场、金芒扫光，让每一次点击变强都上瘾。
    /// </summary>
    public sealed class PowerBanner : MonoBehaviour
    {
        static PowerBanner _inst;
        static int _lastPower = -1;

        RectTransform _root, _bar;
        CanvasGroup _cg;
        Text _numTxt, _deltaTxt;
        Image _shine;
        int _fromVal, _toVal;
        float _age, _dur = 1.65f;
        bool _showing;
        int _lastTickStep = -1;

        public static void ResetBaseline()
        {
            _lastPower = Profile.S != null ? Meta.TeamPower(Profile.S) : -1;
        }

        public static void Attach(RectTransform parent)
        {
            if (parent == null) return;
            if (_inst != null) Destroy(_inst.gameObject);
            var go = new GameObject("PowerBanner", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _inst = go.AddComponent<PowerBanner>();
            _inst._root = rt;
            if (_lastPower < 0 && Profile.S != null) _lastPower = Meta.TeamPower(Profile.S);
            Profile.Changed += _inst.OnProfileChanged;
        }

        void OnDestroy()
        {
            Profile.Changed -= OnProfileChanged;
            if (_inst == this) _inst = null;
        }

        void OnProfileChanged()
        {
            if (Profile.S == null) return;
            int now = Meta.TeamPower(Profile.S);
            if (_lastPower < 0) { _lastPower = now; return; }
            int diff = now - _lastPower;
            if (diff > 0)
            {
                Show(_lastPower, now);
            }
            _lastPower = now;
        }

        public void Show(int from, int to)
        {
            if (to <= from) return;
            if (_showing)
            {
                // 连续养成升级时无缝续接，数字一路往高处冲！
                _toVal = to;
                _age = 0.08f;
                _lastTickStep = -1;
            }
            else
            {
                _fromVal = from;
                _toVal = to;
                _age = 0f;
                _lastTickStep = -1;
                _showing = true;
                BuildBar();
            }
            if (_deltaTxt != null)
                _deltaTxt.text = $"▲ +{Ui.Num(_toVal - _fromVal)}";
            _root.SetAsLastSibling();
            Sfx.Play(Snd.Coin, 0.55f, 1.18f);
        }

        void BuildBar()
        {
            if (_bar != null) Destroy(_bar.gameObject);
            float yTop = Ui.SafeTop + 216f;
            _bar = Ui.Top(_root, 0f, yTop, new Vector2(680f, 108f), "bar");
            _cg = _bar.gameObject.AddComponent<CanvasGroup>();
            _cg.blocksRaycasts = false;
            _cg.interactable = false;

            // 外柔金光晕 + 深海暗青渐变缎带 + 上下描金流光线
            var glow = Ui.Box(_bar, new Vector2(820f, 168f), Vector2.zero, Pal.Gold.A(0.30f), Art.SoftDot, "glow");
            glow.raycastTarget = false;
            var outer = Ui.Box(_bar, new Vector2(680f, 96f), Vector2.zero, Pal.Hex("D9A334"), Art.Pill, "outer");
            outer.raycastTarget = false;
            var core = Ui.Box(_bar, new Vector2(670f, 86f), Vector2.zero, Pal.Hex("12253A").A(0.96f), Art.Pill, "core");
            core.raycastTarget = false;
            var innerRim = Ui.Box(_bar, new Vector2(656f, 72f), Vector2.zero, Pal.Hex("23466A").A(0.55f), Art.GuideFrame, "innerRim");
            innerRim.type = Image.Type.Sliced;
            innerRim.raycastTarget = false;

            // 扫光亮带
            var mask = Ui.Rect(_bar, "shineMask");
            mask.sizeDelta = new Vector2(666f, 82f);
            mask.gameObject.AddComponent<RectMask2D>();
            _shine = Ui.Box(mask, new Vector2(180f, 120f), new Vector2(-420f, 0f), Pal.Hex("FFF6C8").A(0.32f), Art.SoftDot, "shine");
            _shine.raycastTarget = false;

            // 左侧鎏金剑徽 + 「战力飙升」标签
            var crest = Ui.Box(_bar, Vector2.one * 74f, new Vector2(-268f, 0f), Pal.Hex("F2BA36"), Art.Circle, "crestRim");
            crest.raycastTarget = false;
            var crestIn = Ui.Box(_bar, Vector2.one * 64f, new Vector2(-268f, 0f), Pal.Hex("2A4668"), Art.Circle, "crestIn");
            crestIn.raycastTarget = false;
            var sw = Ui.Icon(_bar, "ic_sword", 48f, new Vector2(-268f, 1f), "sw");
            sw.raycastTarget = false;

            var lbl = Ui.Outlined(_bar, "战力", 30, Pal.Hex("FFD978"), new Vector2(-178f, 1f), new Vector2(100f, 48f), Pal.Hex("0E1B2B"), 2.2f);
            lbl.raycastTarget = false;

            _numTxt = Ui.GradOutlined(_bar, Ui.Num(_fromVal), 44, Pal.Hex("FFFDF0"), Pal.Hex("FFD048"),
                new Vector2(-22f, 1f), new Vector2(220f, 60f), Pal.Hex("241404"), 2.6f, TextAnchor.MiddleCenter);
            _numTxt.raycastTarget = false;

            _deltaTxt = Ui.GradOutlined(_bar, $"▲ +{Ui.Num(_toVal - _fromVal)}", 34, Pal.Hex("DCFFC4"), Pal.Hex("4CE86A"),
                new Vector2(204f, 1f), new Vector2(220f, 54f), Pal.Hex("0D3816"), 2.4f, TextAnchor.MiddleLeft);
            _deltaTxt.raycastTarget = false;
        }

        void Update()
        {
            if (!_showing || _bar == null) return;
            _age += Time.unscaledDeltaTime;

            // 弹入阶段 (0..0.22s)
            if (_age < 0.22f)
            {
                float k = _age / 0.22f;
                float s = Tween.OutBack(k);
                _bar.localScale = new Vector3(Mathf.Lerp(0.76f, 1f, s), Mathf.Lerp(0.76f, 1f, s), 1f);
                _cg.alpha = Mathf.Clamp01(k * 1.4f);
            }
            else if (_age > _dur - 0.30f)
            {
                float k = Mathf.Clamp01((_dur - _age) / 0.30f);
                _cg.alpha = k;
                _bar.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, k);
            }
            else
            {
                _cg.alpha = 1f;
                _bar.localScale = Vector3.one;
            }

            // 数字滚动 (0.08..0.62s)
            float rollK = Mathf.Clamp01((_age - 0.08f) / 0.54f);
            int cur = Mathf.RoundToInt(Mathf.Lerp(_fromVal, _toVal, Tween.OutCubic(rollK)));
            if (_numTxt != null) _numTxt.text = Ui.Num(cur);
            int step = Mathf.FloorToInt(rollK * 6f);
            if (rollK > 0f && rollK < 1f && step != _lastTickStep)
            {
                _lastTickStep = step;
                Sfx.Play(Snd.Tick, 0.25f, 1.05f + rollK * 0.35f);
            }

            // 增幅弹性放大 + 扫光穿过
            if (_deltaTxt != null)
            {
                float dk = Mathf.Clamp01((_age - 0.14f) / 0.28f);
                float ds = dk < 1f ? Mathf.Lerp(1.36f, 1f, Tween.OutBack(dk)) : 1f;
                _deltaTxt.rectTransform.localScale = Vector3.one * ds;
            }
            if (_shine != null)
            {
                float sk = Mathf.Clamp01((_age - 0.12f) / 0.72f);
                _shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-420f, 440f, sk), 0f);
                _shine.color = Pal.Hex("FFF6C8").A(Mathf.Sin(sk * Mathf.PI) * 0.42f);
            }

            if (_age >= _dur)
            {
                _showing = false;
                Destroy(_bar.gameObject);
                _bar = null;
            }
        }
    }
}
