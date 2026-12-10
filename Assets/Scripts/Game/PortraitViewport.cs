#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define BLUEDIVER_WX_VP
#endif
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if BLUEDIVER_WX_VP
using WeChatWASM;
#endif

namespace BlueDiver.Game
{
    /// <summary>
    /// 9:16 竖屏小游戏视口与全面屏安全区标准（Width-First + 宽屏 Pillarbox + 微信胶囊避让）。
    /// </summary>
    public static class PortraitViewport
    {
        public const float DesignW = 1080f;
        public const float DesignH = 1920f;
        public const float DesignAspect = DesignW / DesignH;

        public static Canvas Canvas { get; private set; }
        public static RectTransform PhoneRoot { get; private set; }
        public static RectTransform FloatLayer { get; private set; }
        public static Camera MainCamera { get; private set; }
        public static float TopSafeDesignPx { get; private set; }
        public static float BottomSafeDesignPx { get; private set; }
        public static event Action SafeAreaChanged;

        static RectTransform _canvasRt;
        static CanvasScaler _scaler;
        static Vector2Int _lastScreen;
        static Vector2 _lastCanvasSize;
        static Rect _lastSafe;
        static float _simTopSafePx;
        static float _simBottomSafePx;

        public static void SetSimulatedSafeInsets(float topPx, float bottomPx)
        {
            _simTopSafePx = Mathf.Max(0f, topPx);
            _simBottomSafePx = Mathf.Max(0f, bottomPx);
            ApplyFit(true);
        }

        public static void Init(Transform host)
        {
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>())
                c.gameObject.SetActive(false);

            var clearGo = new GameObject("DesktopClearCamera");
            clearGo.transform.SetParent(host, false);
            var clearCam = clearGo.AddComponent<Camera>();
            clearCam.clearFlags = CameraClearFlags.SolidColor;
            clearCam.backgroundColor = new Color(0.05f, 0.14f, 0.22f, 1f);
            clearCam.cullingMask = 0;
            clearCam.depth = -100;

            var camGo = new GameObject("MainCamera");
            camGo.transform.SetParent(host, false);
            camGo.tag = "MainCamera";
            MainCamera = camGo.AddComponent<Camera>();
            MainCamera.orthographic = true;
            MainCamera.orthographicSize = 10f;
            MainCamera.clearFlags = CameraClearFlags.SolidColor;
            MainCamera.backgroundColor = new Color(0.06f, 0.28f, 0.42f, 1f);
            MainCamera.depth = 10;
            camGo.AddComponent<AudioListener>();

            var canvasGo = new GameObject("UiCanvas");
            canvasGo.transform.SetParent(host, false);
            Canvas = canvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100;
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(DesignW, DesignH);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRt = canvasGo.GetComponent<RectTransform>();

            var phoneGo = new GameObject("Phone");
            phoneGo.transform.SetParent(canvasGo.transform, false);
            PhoneRoot = phoneGo.AddComponent<RectTransform>();
            phoneGo.AddComponent<RectMask2D>();

            var floatGo = new GameObject("FloatLayer");
            floatGo.transform.SetParent(PhoneRoot, false);
            FloatLayer = floatGo.AddComponent<RectTransform>();
            FloatLayer.anchorMin = Vector2.zero;
            FloatLayer.anchorMax = Vector2.one;
            FloatLayer.offsetMin = Vector2.zero;
            FloatLayer.offsetMax = Vector2.zero;

            if (EventSystem.current == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.transform.SetParent(host, false);
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            ApplyFit(true);
        }

        public static void Tick()
        {
            if (_canvasRt == null) return;
            var curScreen = new Vector2Int(Screen.width, Screen.height);
            var curCanvas = _canvasRt.rect.size;
            var curSafe = Screen.safeArea;
            if (curScreen != _lastScreen || (curCanvas - _lastCanvasSize).sqrMagnitude > 1f || curSafe != _lastSafe)
                ApplyFit(false);
        }

        public static void ApplyFit(bool force)
        {
            if (_canvasRt == null || PhoneRoot == null) return;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            _lastSafe = Screen.safeArea;

            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            float winAspect = sw / sh;
            _scaler.matchWidthOrHeight = winAspect > DesignAspect + 0.002f ? 1f : 0f;
            Canvas.ForceUpdateCanvases();
            _lastCanvasSize = _canvasRt.rect.size;

            float cw = Mathf.Max(1f, _lastCanvasSize.x);
            float ch = Mathf.Max(1f, _lastCanvasSize.y);

            if (winAspect > DesignAspect + 0.002f)
            {
                float phoneW = ch * DesignAspect;
                PhoneRoot.anchorMin = new Vector2(0.5f, 0f);
                PhoneRoot.anchorMax = new Vector2(0.5f, 1f);
                PhoneRoot.pivot = new Vector2(0.5f, 0.5f);
                PhoneRoot.sizeDelta = new Vector2(phoneW, 0f);
                PhoneRoot.anchoredPosition = Vector2.zero;
            }
            else
            {
                PhoneRoot.anchorMin = Vector2.zero;
                PhoneRoot.anchorMax = Vector2.one;
                PhoneRoot.pivot = new Vector2(0.5f, 0.5f);
                PhoneRoot.offsetMin = Vector2.zero;
                PhoneRoot.offsetMax = Vector2.zero;
            }

            // 计算顶部安全区（避让刘海与微信胶囊按钮）与底部安全区
            float topPx = Mathf.Max(_simTopSafePx, Mathf.Max(0f, sh - (_lastSafe.y + _lastSafe.height)));
            float botPx = Mathf.Max(_simBottomSafePx, Mathf.Max(0f, _lastSafe.y));
            float scaleToDesign = ch / sh;
            float topDesign = topPx * scaleToDesign;
            float botDesign = botPx * scaleToDesign;

#if BLUEDIVER_WX_VP
            try
            {
                var menu = WX.GetMenuButtonBoundingClientRect();
                var sys = WX.GetWindowInfo();
                if (menu != null && sys != null && sys.windowHeight > 10)
                {
                    float wxTop = (float)(menu.bottom / sys.windowHeight) * ch + 10f;
                    topDesign = Mathf.Max(topDesign, wxTop);
                }
            }
            catch { }
#endif
            // 保底至少留出 42px 顶部呼吸位（宽屏/全面屏一致）
            topDesign = Mathf.Clamp(Mathf.Max(topDesign, 42f), 42f, 210f);
            botDesign = Mathf.Clamp(botDesign, 0f, 110f);

            bool changed = force || Mathf.Abs(topDesign - TopSafeDesignPx) > 1f || Mathf.Abs(botDesign - BottomSafeDesignPx) > 1f;
            TopSafeDesignPx = topDesign;
            BottomSafeDesignPx = botDesign;
            if (changed) SafeAreaChanged?.Invoke();
        }
    }
}
