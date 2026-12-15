using System;
using System.Collections.Generic;
using BlueDiver.Platform;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《蓝洞食堂》业界顶级商业 UI 构建工具集（100% 对齐工作室 minigame-ui-ux 标准）：
    /// - 全套 4× 超采样 9-Slice 航海石青 × 和风雪松皮肤（零裸画平面矩形）；
    /// - 工作室复用套件直连：Ad Kit（翡翠绿/耀金激励视频大钮 + 暖瓷待赚钮 + 场记板徽章）+ Pill Kit（雕金珐琅胶囊）+ Loading Kit；
    /// - 黄金 5 级大字阶（正片 ≥ 26px 硬底线）+ 统一按钮按压回弹 0.94x + 全四边安全夹紧飘字。
    /// </summary>
    public static class UiKit
    {
        // 黄金 5 级字阶常量（1080×1920 参考画布，正片硬底线 26px）
        public const int FontHero = 44;
        public const int FontCta = 38;
        public const int FontSubBtn = 30;
        public const int FontBody = 28;
        public const int FontMin = 26;

        // 高对比全游配色（彻底杜绝发灰看不清的字！浅纸用深焦咖/深胡桃，暗板用纯象牙/亮金/翡翠）
        public static readonly Color InkDark = new Color(0.14f, 0.08f, 0.04f, 1f);
        public static readonly Color InkSub = new Color(0.27f, 0.16f, 0.09f, 1f);
        public static readonly Color InkCaramel = new Color(0.58f, 0.25f, 0.04f, 1f);
        public static readonly Color BrightIvory = new Color(1f, 0.99f, 0.94f, 1f);
        public static readonly Color BrightGold = new Color(1f, 0.90f, 0.42f, 1f);
        public static readonly Color BrightJade = new Color(0.48f, 1f, 0.74f, 1f);
        public static readonly Color WarmOutline = new Color(0.15f, 0.08f, 0.03f, 0.94f);
        public static readonly Color OceanOutline = new Color(0.03f, 0.09f, 0.16f, 0.95f);
        public static readonly Color EmeraldOutline = new Color(0.04f, 0.22f, 0.14f, 0.96f);

        static Font _fontBold;
        static Font _fontHeavy;
        static Font _fontNumber;
        static Sprite _roundedRect;
        static Sprite _circleSprite;
        static Sprite _ringSprite;
        static Sprite _softAuraSprite;
        static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        public static Font FontBold => _fontBold ??= LoadFont("Fonts/Bold");
        public static Font FontHeavy => _fontHeavy ??= LoadFont("Fonts/Heavy");
        public static Font FontNumber => _fontNumber ??= LoadFont("Fonts/Number");

        static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f != null) return f;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        public static Sprite LoadArtSprite(string resourceSubPath)
        {
            if (string.IsNullOrEmpty(resourceSubPath)) return null;
            if (SpriteCache.TryGetValue(resourceSubPath, out var cached)) return cached;
            var sp = Resources.Load<Sprite>("Art/" + resourceSubPath);
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>("Art/" + resourceSubPath);
                if (tex != null)
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            SpriteCache[resourceSubPath] = sp;
            return sp;
        }

        public static Sprite RoundedSprite => _roundedRect ??= BuildRoundedRectSprite(64, 18);
        public static Sprite CircleSprite => _circleSprite ??= BuildCircleSprite(64, false);
        public static Sprite RingSprite => _ringSprite ??= BuildCircleSprite(96, true);
        public static Sprite SoftAuraSprite => _softAuraSprite ??= BuildSoftRadialAura(96);

        static Sprite BuildRoundedRectSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r + 0.5f - dist)));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        static Sprite BuildCircleSprite(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float c = (size - 1) * 0.5f;
            float rOut = c - 1.5f;
            float rIn = ringOnly ? rOut * 0.72f : 0f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(rOut + 0.8f - d);
                    if (ringOnly) a *= Mathf.Clamp01(d - rIn + 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite BuildSoftRadialAura(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.85f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>通用 9-Slice 美术皮肤底板（优先使用 Art/UI/* 高定贴图，彻底消灭裸色块）。</summary>
        public static Image CreateSkinPanel(string name, Transform parent, string artSubPath, Color? tint = null, bool sliced = true)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            var sp = LoadArtSprite(artSubPath);
            img.sprite = sp != null ? sp : RoundedSprite;
            img.color = tint ?? Color.white;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        public static Image CreatePanel(string name, Transform parent, Color color, bool rounded = true)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                img.sprite = RoundedSprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color? tint = null)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint ?? Color.white;
            img.preserveAspect = true;
            return img;
        }

        public static Text CreateText(string name, Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool heavy = false, bool outline = true, Color? outlineColor = null)
        {
            var rt = CreateRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = heavy ? FontHeavy : FontBold;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var ol = rt.gameObject.AddComponent<CrispOutlineFx>();
                ol.OutlineColor = outlineColor ?? OceanOutline;
                ol.Thickness = size >= 34 ? 2.4f : 1.9f;
            }
            return t;
        }

        /// <summary>T0 手绘立体主行动钮（等比无拉伸渲染，含呼吸心跳 + 扫光 + 按压 0.94x 回弹）。</summary>
        public static Button CreateHeroSculptedButton(string name, Transform parent, string artPath, string label,
            Color textColor, int fontSize, Action onClick, Color? outlineColor = null, bool breathe = true)
        {
            var img = CreateImage(name, parent, LoadArtSprite(artPath), Color.white);
            img.preserveAspect = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.90f, 0.90f, 0.90f, 1f);
            colors.disabledColor = new Color(0.76f, 0.72f, 0.66f, 0.92f);
            btn.colors = colors;
            img.gameObject.AddComponent<PressBounceFx>();
            if (breathe) img.gameObject.AddComponent<HeroBreathFx>();

            if (!string.IsNullOrEmpty(label))
            {
                var txt = CreateText("Label", img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter,
                    true, true, outlineColor ?? EmeraldOutline);
                Stretch(txt.rectTransform, 64f, 12f, 64f, 10f);
            }

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClick?.Invoke();
            });
            return btn;
        }

        /// <summary>T0 纯图标立体圆形小按钮（如旋转/丢弃，零冗余文字）。</summary>
        public static Button CreateCircleIconButton(string name, Transform parent, string artPath, Action onClick)
        {
            var img = CreateImage(name, parent, LoadArtSprite(artPath), Color.white);
            img.preserveAspect = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            img.gameObject.AddComponent<PressBounceFx>();
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClick?.Invoke();
            });
            return btn;
        }

        /// <summary>商业级 4× 立体 3D 釉面按钮（支持可选左侧手绘图标 + 按压缩放 0.94x 手感）。</summary>
        public static Button CreateSkinButton(string name, Transform parent, string skinPath, string label,
            Color textColor, int fontSize, Action onClick, string iconPath = null, bool heavy = true, bool outline = true,
            Color? outlineColor = null)
        {
            var img = CreateSkinPanel(name, parent, skinPath, Color.white, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.90f, 0.90f, 0.90f, 1f);
            colors.disabledColor = new Color(0.76f, 0.74f, 0.72f, 0.92f);
            btn.colors = colors;
            img.gameObject.AddComponent<PressBounceFx>();

            if (!string.IsNullOrEmpty(iconPath))
            {
                var ic = CreateImage("Icon", img.transform, LoadArtSprite(iconPath));
                ic.raycastTarget = false;
                ic.rectTransform.anchorMin = new Vector2(0.05f, 0.14f);
                ic.rectTransform.anchorMax = new Vector2(0.24f, 0.88f);
                ic.rectTransform.offsetMin = Vector2.zero;
                ic.rectTransform.offsetMax = Vector2.zero;

                if (!string.IsNullOrEmpty(label))
                {
                    var txt = CreateText("Label", img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, heavy, outline, outlineColor);
                    txt.rectTransform.anchorMin = new Vector2(0.23f, 0.08f);
                    txt.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
                    txt.rectTransform.offsetMin = Vector2.zero;
                    txt.rectTransform.offsetMax = Vector2.zero;
                }
            }
            else if (!string.IsNullOrEmpty(label))
            {
                var txt = CreateText("Label", img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, heavy, outline, outlineColor);
                Stretch(txt.rectTransform, 16f, 10f, 16f, 6f);
            }

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClick?.Invoke();
            });
            return btn;
        }

        /// <summary>工作室统一激励视频广告按钮（复刻 universal-ad-button-and-hierarchy.md，彻底消灭文本括号标与系统彩绘符）。</summary>
        public static Button CreateAdButton(string name, Transform parent, string label, bool goldStyle,
            int fontSize, Action onClick)
        {
            string btnSkin = goldStyle ? "UI/Studio/Ad/ui_btn_ad_gold" : "UI/Studio/Ad/ui_btn_ad_emerald";
            string iconPath = goldStyle ? "UI/Studio/Ad/icon_ad_video_gold" : "UI/Studio/Ad/icon_ad_video_white";
            // 亮金底按钮配深焦咖纯文字（CR > 8.5:1，无重影且锐利醒目！）；翡翠绿按钮配纯象牙白字+深绿描边
            Color txtCol = goldStyle ? InkDark : BrightIvory;
            bool useOutline = !goldStyle;
            Color olCol = EmeraldOutline;
            return CreateSkinButton(name, parent, btnSkin, label, txtCol, fontSize, onClick, iconPath, true, useOutline, olCol);
        }

        /// <summary>反冷灰规范：暂买不起但可赚币解锁的暖瓷奶油按钮（附金币图标 + 暖焦糖价标）。</summary>
        public static Button CreatePriceButton(string name, Transform parent, string verb, int cost, bool canAfford,
            Action onClick, string affordSkin = "UI/ui_btn_amber", string maxText = "已满级")
        {
            if (cost <= 0)
            {
                var maxBtn = CreateSkinButton(name, parent, "UI/Studio/Ad/ui_btn_soft_cream", maxText, InkSub, FontMin, onClick, null, true, false);
                maxBtn.interactable = false;
                return maxBtn;
            }
            string skin = canAfford ? affordSkin : "UI/Studio/Ad/ui_btn_soft_cream";
            Color mainCol = canAfford ? Color.white : InkCaramel;
            bool ol = canAfford;
            var btn = CreateSkinButton(name, parent, skin, "", mainCol, FontMin, onClick, null, true, ol);

            var vTxt = CreateText("Verb", btn.transform, verb, 26, mainCol, TextAnchor.MiddleCenter, true, ol, WarmOutline);
            vTxt.rectTransform.SetAnchors(0.05f, 0.48f, 0.95f, 0.94f);

            var coin = CreateImage("CoinIc", btn.transform, LoadArtSprite("UI/Icons/icon_coin"));
            coin.raycastTarget = false;
            coin.rectTransform.SetAnchors(0.12f, 0.12f, 0.36f, 0.48f);

            var pTxt = CreateText("Price", btn.transform, cost.ToString("N0"), 26,
                canAfford ? new Color(1f, 0.96f, 0.72f) : InkCaramel, TextAnchor.MiddleLeft, true, ol, WarmOutline);
            pTxt.rectTransform.SetAnchors(0.38f, 0.10f, 0.94f, 0.48f);
            return btn;
        }

        /// <summary>双折耳燕尾立体标题横幅（悬浮叠于双层弹窗顶沿）。</summary>
        public static Text CreateRibbonHeader(Transform modalCard, string title, string bannerPath = "UI/ui_banner_ocean")
        {
            var ban = CreateSkinPanel("RibbonHeader", modalCard, bannerPath, Color.white, true);
            ban.raycastTarget = false;
            ban.rectTransform.SetAnchors(0.09f, 0.925f, 0.91f, 1.035f);
            var t = CreateText("Title", ban.transform, title, 36, new Color(1f, 0.98f, 0.90f), TextAnchor.MiddleCenter, true, true, WarmOutline);
            t.rectTransform.SetAnchors(0.14f, 0.22f, 0.86f, 0.92f);
            return t;
        }

        /// <summary>珊瑚朱红立体八角关闭勋章（位于弹窗右上角，热区 ≥ 84px）。</summary>
        public static Button CreateCloseOctagon(Transform modalCard, Action onClose)
        {
            var img = CreateImage("CloseBtn", modalCard, LoadArtSprite("UI/ui_btn_close"));
            img.rectTransform.SetAnchors(0.90f, 0.915f, 1.02f, 1.02f);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            img.gameObject.AddComponent<PressBounceFx>();
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClose?.Invoke();
            });
            return btn;
        }

        /// <summary>雕金珐琅 / 暖象牙顶栏资源胶囊（图标探出左缘 + 单行粗体数值 + 可选点击弹窗）。</summary>
        public static Text CreateCurrencyPill(string name, Transform parent, string pillPath, string iconPath,
            string initialValue, Color textColor, Action onClick = null, bool outline = true)
        {
            var pill = CreateSkinPanel(name, parent, pillPath, Color.white, true);
            if (onClick != null)
            {
                var btn = pill.gameObject.AddComponent<Button>();
                btn.targetGraphic = pill;
                pill.gameObject.AddComponent<PressBounceFx>();
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    onClick();
                });
            }
            else pill.raycastTarget = false;

            var ic = CreateImage("Icon", pill.transform, LoadArtSprite(iconPath));
            ic.raycastTarget = false;
            ic.rectTransform.SetAnchors(-0.08f, -0.14f, 0.32f, 1.14f);

            var txt = CreateText("Val", pill.transform, initialValue, 28, textColor, TextAnchor.MiddleLeft, true, outline, OceanOutline);
            txt.rectTransform.SetAnchors(0.32f, 0.04f, 0.94f, 0.96f);
            return txt;
        }

        /// <summary>业界顶级无框 3D 精雕侧翼大图标（严格遵守 flagship-home-lobby-standard：零笨重黑框 + 柔和底影 + 图文分区零碰撞）。</summary>
        public static Button CreateFramelessWingIcon(string name, Transform parent, string iconPath, string label,
            Action onClick, bool warmGlow = false)
        {
            var root = CreateRect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.001f); // 透明大热区
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            root.gameObject.AddComponent<PressBounceFx>();

            var aura = CreateImage("Aura", root, LoadArtSprite("Vfx/fx_wreck_glint"),
                warmGlow ? new Color(1f, 0.82f, 0.36f, 0.56f) : new Color(0.02f, 0.09f, 0.15f, 0.58f));
            aura.raycastTarget = false;
            aura.rectTransform.SetAnchors(0.00f, 0.22f, 1.00f, 1.00f);

            var ic = CreateImage("Icon", root, LoadArtSprite(iconPath));
            ic.raycastTarget = false;
            ic.preserveAspect = true;
            ic.rectTransform.SetAnchors(0.04f, 0.27f, 0.96f, 1.00f);

            var txt = CreateText("Lbl", root, label, FontMin, BrightIvory, TextAnchor.MiddleCenter, true, true, WarmOutline);
            var ol = txt.GetComponent<CrispOutlineFx>();
            if (ol != null) ol.Thickness = 2.5f;
            txt.rectTransform.SetAnchors(-0.18f, 0.00f, 1.18f, 0.24f);

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClick?.Invoke();
            });
            return btn;
        }

        public static Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor,
            int fontSize, Action onClick, bool heavy = true)
        {
            string skin = bgColor.r > 0.7f ? "UI/ui_btn_amber" : (bgColor.g > 0.6f && bgColor.b < 0.6f ? "UI/ui_btn_jade" : "UI/ui_btn_ocean");
            return CreateSkinButton(name, parent, skin, label, textColor, fontSize, onClick, null, heavy, true);
        }

        public static void SpawnFloatingToast(string msg, Vector2 anchoredPos, Color color, int fontSize = 34)
        {
            if (PortraitViewport.FloatLayer == null) return;
            // 四边安全夹紧，防飘字出屏裁切
            float clampedX = Mathf.Clamp(anchoredPos.x, -300f, 300f);
            float clampedY = Mathf.Clamp(anchoredPos.y, -680f, 680f);
            var clamped = new Vector2(clampedX, clampedY);

            var t = CreateText("Toast", PortraitViewport.FloatLayer, msg, fontSize, color, TextAnchor.MiddleCenter, true, true, WarmOutline);
            t.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(700f, 88f);
            t.rectTransform.anchoredPosition = clamped;
            var fx = t.gameObject.AddComponent<FloatingToastFx>();
            fx.Init(t, clamped);
        }
        public static void AttachModalPop(GameObject cardObj)
        {
            if (cardObj == null) return;
            if (cardObj.GetComponent<ModalPopFx>() == null)
                cardObj.AddComponent<ModalPopFx>();
        }

        public static void AttachSheenSweep(RectTransform btnRt)
        {
            if (btnRt == null) return;
            var maskGo = CreateRect("SheenMask", btnRt);
            Stretch(maskGo, 14f, 12f, 14f, 12f);
            maskGo.gameObject.AddComponent<RectMask2D>();

            var sheen = CreateImage("SheenBar", maskGo, LoadArtSprite("Vfx/fx_searchlight_beam"), new Color(1f, 0.98f, 0.86f, 0.26f));
            sheen.raycastTarget = false;
            sheen.preserveAspect = true;
            var srt = sheen.rectTransform;
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(160f, 186f);
            srt.localRotation = Quaternion.Euler(0f, 0f, -22f);
            var fx = sheen.gameObject.AddComponent<SheenSweepFx>();
            fx.Init(srt);
        }
    }

    /// <summary>单组件零 GC 8 向圆周顺滑描边 + 立体下沿（彻底告别 Unity Outline+Shadow 10 倍重影！）。</summary>
    public sealed class CrispOutlineFx : BaseMeshEffect
    {
        public Color OutlineColor = new Color(0.05f, 0.11f, 0.18f, 0.95f);
        public float Thickness = 2.0f;

        static readonly Vector2[] Dirs =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(0.707f, 0.707f), new Vector2(-0.707f, 0.707f), new Vector2(0.707f, -0.707f), new Vector2(-0.707f, -0.707f),
            new Vector2(0f, -1.55f), // 立体 3D 底沿
        };
        static readonly List<UIVertex> SrcVerts = new List<UIVertex>(512);
        static readonly List<UIVertex> OutVerts = new List<UIVertex>(4096);

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            SrcVerts.Clear();
            vh.GetUIVertexStream(SrcVerts);
            int n = SrcVerts.Count;
            if (n == 0) return;

            OutVerts.Clear();
            int dirCount = n > 720 ? 5 : Dirs.Length; // 长文本自动控顶点数防超 65k
            if (OutVerts.Capacity < n * (dirCount + 1)) OutVerts.Capacity = n * (dirCount + 1);

            for (int d = 0; d < dirCount; d++)
            {
                float ox = Dirs[d].x * Thickness;
                float oy = Dirs[d].y * Thickness;
                for (int i = 0; i < n; i++)
                {
                    var v = SrcVerts[i];
                    v.position.x += ox;
                    v.position.y += oy;
                    byte a = (byte)((v.color.a * OutlineColor.a));
                    v.color = new Color32(
                        (byte)(OutlineColor.r * 255f),
                        (byte)(OutlineColor.g * 255f),
                        (byte)(OutlineColor.b * 255f),
                        a);
                    OutVerts.Add(v);
                }
            }
            for (int i = 0; i < n; i++) OutVerts.Add(SrcVerts[i]);
            vh.Clear();
            vh.AddUIVertexTriangleStream(OutVerts);
        }
    }

    public sealed class HeroBreathFx : MonoBehaviour
    {
        Vector3 _base = Vector3.one;
        void Awake() => _base = transform.localScale;
        void Update()
        {
            float s = 1f + 0.016f * Mathf.Sin(Time.unscaledTime * 2.8f);
            transform.localScale = _base * s;
        }
    }

    public sealed class ModalPopFx : MonoBehaviour
    {
        float _t;
        const float Dur = 0.16f;
        CanvasGroup _cg;

        void OnEnable()
        {
            _t = 0f;
            _cg = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            _cg.alpha = 0.01f;
            transform.localScale = Vector3.one * 0.90f;
        }

        void Update()
        {
            if (_t >= Dur) return;
            _t = Mathf.Min(Dur, _t + Time.unscaledDeltaTime);
            float u = _t / Dur;
            // EaseOutBack 轻弹性入场（0.16s 稳收于 1.00，零拖沓！）
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
            float sc = Mathf.LerpUnclamped(0.90f, 1.0f, eased);
            transform.localScale = Vector3.one * sc;
            if (_cg != null) _cg.alpha = Mathf.Clamp01(u * 1.4f);
            if (_t >= Dur)
            {
                transform.localScale = Vector3.one;
                if (_cg != null) _cg.alpha = 1f;
            }
        }
    }

    public sealed class SheenSweepFx : MonoBehaviour
    {
        RectTransform _rt;
        public void Init(RectTransform rt) => _rt = rt;

        void Update()
        {
            if (_rt == null) return;
            float cycle = Time.unscaledTime % 3.4f;
            if (cycle < 0.75f)
            {
                float u = cycle / 0.75f;
                float x = Mathf.Lerp(-520f, 520f, u);
                _rt.anchoredPosition = new Vector2(x, 0f);
            }
            else
            {
                _rt.anchoredPosition = new Vector2(-900f, 0f);
            }
        }
    }

    public sealed class PressBounceFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 _baseScale = Vector3.one;
        bool _pressed;

        void Awake() => _baseScale = transform.localScale;
        public void OnPointerDown(PointerEventData e) { _pressed = true; transform.localScale = _baseScale * 0.94f; }
        public void OnPointerUp(PointerEventData e) { if (_pressed) { _pressed = false; transform.localScale = _baseScale; } }
        public void OnPointerExit(PointerEventData e) { if (_pressed) { _pressed = false; transform.localScale = _baseScale; } }
    }

    public sealed class FloatingToastFx : MonoBehaviour
    {
        Text _txt;
        Vector2 _start;
        float _t;
        const float Dur = 1.15f;

        public void Init(Text txt, Vector2 start)
        {
            _txt = txt;
            _start = start;
            transform.localScale = Vector3.one * 0.90f;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_t / Dur);
            float pop = u < 0.18f ? Mathf.Lerp(0.90f, 1.12f, u / 0.18f) : Mathf.Lerp(1.12f, 1.0f, (u - 0.18f) / 0.25f);
            transform.localScale = Vector3.one * pop;
            if (_txt != null)
            {
                _txt.rectTransform.anchoredPosition = _start + new Vector2(0f, u * 115f);
                var c = _txt.color;
                c.a = u < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.65f) / 0.35f);
                _txt.color = c;
            }
            if (_t >= Dur) Destroy(gameObject);
        }
    }
}
