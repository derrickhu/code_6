using System;
using System.Collections.Generic;
using BlueDiver.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《蓝洞食堂》高质感暖海风 uGUI 构建工具集：
    /// - 缓存中文字体（Heavy/Bold/Number）零缺字；
    /// - 生成平滑圆角 9-Slice 卡片与圆形贴图，彻底消灭锯齿方块；
    /// - 统一按钮按压回弹手感与全局飘字反馈。
    /// </summary>
    public static class UiKit
    {
        static Font _fontBold;
        static Font _fontHeavy;
        static Font _fontNumber;
        static Sprite _roundedRect;
        static Sprite _circleSprite;
        static Sprite _ringSprite;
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
                    float a = Mathf.Clamp01(r + 0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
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
            TextAnchor align = TextAnchor.MiddleCenter, bool heavy = false, bool outline = true)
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
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.06f, 0.09f, 0.14f, 0.85f);
                ol.effectDistance = new Vector2(1.8f, -1.8f);
            }
            return t;
        }

        public static Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor,
            int fontSize, Action onClick, bool heavy = true)
        {
            var img = CreatePanel(name, parent, bgColor, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.12f);
            colors.pressedColor = Color.Lerp(bgColor, Color.black, 0.16f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.52f, 0.85f);
            btn.colors = colors;

            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.08f, 0.14f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -5f);

            var txt = CreateText("Label", img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, heavy, true);
            Stretch(txt.rectTransform, 14f, 6f, 14f, 6f);

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                PlatformService.VibrateLight();
                onClick?.Invoke();
            });
            return btn;
        }

        public static void SpawnFloatingToast(string msg, Vector2 anchoredPos, Color color, int fontSize = 34)
        {
            if (PortraitViewport.FloatLayer == null) return;
            var t = CreateText("Toast", PortraitViewport.FloatLayer, msg, fontSize, color, TextAnchor.MiddleCenter, true, true);
            t.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(640f, 80f);
            t.rectTransform.anchoredPosition = anchoredPos;
            var fx = t.gameObject.AddComponent<FloatingToastFx>();
            fx.Init(t, anchoredPos);
        }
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
            transform.localScale = Vector3.one * 0.72f;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_t / Dur);
            float pop = u < 0.18f ? Mathf.Lerp(0.72f, 1.14f, u / 0.18f) : Mathf.Lerp(1.14f, 1.0f, (u - 0.18f) / 0.25f);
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
