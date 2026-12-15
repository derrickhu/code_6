using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BlueDiver.Game
{
    /// <summary>
    /// 《蓝洞食堂》零 GC 对象池手绘质感 VFX 渲染层（挂于 FloatLayer 下方）：
    /// - 全部读取 Assets/Resources/Art/Vfx/fx_*.png 独立手绘光学贴图（杜绝白块敷衍）；
    /// - 支持水花爆裂、三星金星芒、月牙刀光、电弧脉冲、钢丝捕网展开、热气蒸腾、Cooksta 爱心喷泉与贝塞尔飞金币；
    /// - 内置轻量化 HitStop 打击顿帧计数，大幅拉升捕鱼与上菜爽感。
    /// </summary>
    public sealed class VfxOverlay : MonoBehaviour
    {
        public static VfxOverlay Instance { get; private set; }

        sealed class FxParticle
        {
            public bool Active;
            public bool IsBezier;
            public Image Img;
            public RectTransform Rt;
            public float Age;
            public float Life;
            public Vector2 StartPos;
            public Vector2 CtrlPos;
            public Vector2 EndPos;
            public Vector2 Velocity;
            public float StartScale;
            public float EndScale;
            public float BaseRot;
            public float RotSpeed;
            public Color BaseColor;
        }

        const int PoolSize = 56;
        readonly List<FxParticle> _pool = new List<FxParticle>(PoolSize);
        float _hitStopRemain;

        public bool IsInHitStop => _hitStopRemain > 0f;

        public void ClearAll()
        {
            _hitStopRemain = 0f;
            for (int i = 0; i < _pool.Count; i++)
            {
                _pool[i].Active = false;
                if (_pool[i].Img != null) _pool[i].Img.gameObject.SetActive(false);
            }
        }

        public static VfxOverlay Create(Transform parent)
        {
            var rt = UiKit.CreateRect("VfxOverlay", parent);
            UiKit.Stretch(rt);
            var v = rt.gameObject.AddComponent<VfxOverlay>();
            v.InitPool();
            return v;
        }

        void InitPool()
        {
            Instance = this;
            for (int i = 0; i < PoolSize; i++)
            {
                var img = UiKit.CreateImage("Fx_" + i, transform, UiKit.LoadArtSprite("Vfx/fx_splash"));
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                var rt = img.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                _pool.Add(new FxParticle { Img = img, Rt = rt });
            }
        }

        FxParticle Acquire()
        {
            for (int i = 0; i < _pool.Count; i++)
                if (!_pool[i].Active) return _pool[i];
            return _pool[0];
        }

        public void TriggerHitStop(float seconds = 0.045f)
        {
            _hitStopRemain = Mathf.Max(_hitStopRemain, Mathf.Clamp(seconds, 0.01f, 0.085f));
        }

        public void SpawnSpriteBurst(
            string artPath,
            Vector2 pos,
            float size,
            Color tint,
            float life,
            float startScale,
            float endScale,
            float rotDeg = 0f,
            float rotSpeed = 0f,
            Vector2 velocity = default)
        {
            var p = Acquire();
            p.Active = true;
            p.IsBezier = false;
            p.Age = 0f;
            p.Life = Mathf.Max(0.08f, life);
            p.StartPos = pos;
            p.Velocity = velocity;
            p.StartScale = startScale;
            p.EndScale = endScale;
            p.BaseRot = rotDeg;
            p.RotSpeed = rotSpeed;
            p.BaseColor = tint;
            p.Img.sprite = UiKit.LoadArtSprite(artPath);
            p.Img.color = tint;
            p.Rt.sizeDelta = new Vector2(size, size);
            p.Rt.anchoredPosition = pos;
            p.Rt.localScale = Vector3.one * startScale;
            p.Rt.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
            p.Img.gameObject.SetActive(true);
        }

        public void SpawnKnifeSlash(Vector2 pos, bool facingRight)
        {
            TriggerHitStop(0.042f);
            float baseRot = facingRight ? 0f : 180f;
            SpawnSpriteBurst("Vfx/fx_slash_arc", pos, 260f, new Color(0.88f, 1f, 1f, 0.98f), 0.26f, 0.55f, 1.32f, baseRot, facingRight ? -42f : 42f);
            SpawnSpriteBurst("Vfx/fx_splash", pos, 168f, new Color(0.90f, 1f, 1f, 0.86f), 0.30f, 0.45f, 1.22f);
        }

        public void SpawnCatchSplash(Vector2 pos, bool threeStar)
        {
            if (threeStar) TriggerHitStop(0.048f);
            SpawnSpriteBurst("Vfx/fx_splash", pos, 224f, new Color(0.94f, 1f, 1f, 0.96f), 0.44f, 0.40f, 1.42f);
            if (threeStar)
                SpawnSpriteBurst("Vfx/fx_starburst", pos, 236f, new Color(1f, 0.96f, 0.68f, 0.98f), 0.48f, 0.35f, 1.38f, 0f, 92f);
            for (int i = 0; i < 5; i++)
            {
                float vx = UnityEngine.Random.Range(-115f, 115f);
                float vy = UnityEngine.Random.Range(90f, 225f);
                SpawnSpriteBurst("Vfx/fx_bubble_glow", pos, UnityEngine.Random.Range(32f, 52f),
                    new Color(0.95f, 1f, 1f, 0.92f), 0.65f, 0.5f, 1.15f, 0f, 0f, new Vector2(vx, vy));
            }
        }

        /// <summary>捕鱼瞬间让刚抓到的鲜鱼缩影沿弧线飞入左下角渔获箱，强感知收获正反馈！</summary>
        public void SpawnFlyingSprite(string artPath, Vector2 fromPos, Vector2 toPos, float size = 82f, float life = 0.56f)
        {
            var sp = UiKit.LoadArtSprite(artPath);
            if (sp == null) return;
            var p = Acquire();
            p.Active = true;
            p.IsBezier = true;
            p.Age = 0f;
            p.Life = Mathf.Max(0.25f, life);
            p.StartPos = fromPos;
            p.EndPos = toPos;
            p.CtrlPos = Vector2.Lerp(fromPos, toPos, 0.42f) + new Vector2(-120f, 180f);
            p.StartScale = 1.05f;
            p.EndScale = 0.48f;
            p.BaseRot = 0f;
            p.RotSpeed = -260f;
            p.BaseColor = Color.white;
            p.Img.sprite = sp;
            p.Img.color = Color.white;
            p.Rt.sizeDelta = new Vector2(size, size);
            p.Rt.anchoredPosition = fromPos;
            p.Img.gameObject.SetActive(true);
        }

        public void SpawnNetExpand(Vector2 pos)
        {
            TriggerHitStop(0.040f);
            SpawnSpriteBurst("Vfx/fx_net_burst", pos, 320f, new Color(0.92f, 0.98f, 1f, 0.96f), 0.48f, 0.25f, 1.25f, 0f, 38f);
            SpawnSpriteBurst("Vfx/fx_splash", pos, 220f, new Color(0.70f, 0.96f, 1f, 0.85f), 0.40f, 0.45f, 1.30f);
        }

        public void SpawnElectricBurst(Vector2 pos)
        {
            TriggerHitStop(0.050f);
            SpawnSpriteBurst("Vfx/fx_electric_ring", pos, 280f, new Color(0.55f, 0.94f, 1f, 0.98f), 0.40f, 0.35f, 1.35f, 0f, 180f);
            SpawnSpriteBurst("Vfx/fx_starburst", pos, 180f, new Color(0.75f, 0.98f, 1f, 0.95f), 0.34f, 0.40f, 1.22f);
        }

        public void SpawnUpgradeCelebration(Vector2 pos)
        {
            SpawnSpriteBurst("Vfx/fx_starburst", pos, 280f, new Color(1f, 0.90f, 0.44f, 0.96f), 0.55f, 0.30f, 1.45f, 0f, 95f);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI * 2f / 6f);
                Vector2 vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * UnityEngine.Random.Range(120f, 220f);
                SpawnSpriteBurst("Vfx/fx_bubble_glow", pos, 40f, new Color(1f, 0.94f, 0.56f, 0.92f), 0.52f, 0.6f, 0.2f, 0f, 0f, vel);
            }
        }

        public void SpawnFlyingCoins(Vector2 fromPos, Vector2 toPos, int count = 5)
        {
            int n = Mathf.Clamp(count, 2, 8);
            for (int i = 0; i < n; i++)
            {
                var p = Acquire();
                p.Active = true;
                p.IsBezier = true;
                p.Age = -i * 0.045f; // 错峰起飞形成金币喷泉尾流
                p.Life = 0.58f;
                p.StartPos = fromPos + new Vector2(UnityEngine.Random.Range(-28f, 28f), UnityEngine.Random.Range(-14f, 18f));
                p.EndPos = toPos;
                p.CtrlPos = new Vector2(Mathf.Min(p.StartPos.x, p.EndPos.x) - UnityEngine.Random.Range(40f, 110f), Mathf.Lerp(p.StartPos.y, p.EndPos.y, 0.35f));
                p.StartScale = 0.85f;
                p.EndScale = 0.55f;
                p.BaseRot = 0f;
                p.RotSpeed = UnityEngine.Random.Range(-240f, 240f);
                p.BaseColor = Color.white;
                p.Img.sprite = UiKit.LoadArtSprite("UI/Icons/icon_coin");
                p.Img.color = Color.white;
                p.Rt.sizeDelta = new Vector2(56f, 56f);
                p.Rt.anchoredPosition = p.StartPos;
                p.Img.gameObject.SetActive(true);
            }
        }

        public void SpawnHeartFountain(Vector2 pos, int count = 3)
        {
            int n = Mathf.Clamp(count, 1, 6);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = new Vector2(UnityEngine.Random.Range(-75f, 75f), UnityEngine.Random.Range(115f, 210f));
                SpawnSpriteBurst("Vfx/fx_heart_glow", pos + new Vector2(UnityEngine.Random.Range(-24f, 24f), 10f),
                    UnityEngine.Random.Range(42f, 58f), new Color(1f, 0.72f, 0.80f, 0.96f), 0.72f, 0.45f, 1.18f, 0f, 0f, v);
            }
        }

        public void SpawnSteamPuff(Vector2 pos)
        {
            SpawnSpriteBurst("Vfx/fx_steam", pos, 96f, new Color(1f, 0.98f, 0.92f, 0.65f), 0.75f, 0.45f, 1.35f, 0f, 18f, new Vector2(UnityEngine.Random.Range(-18f, 18f), 78f));
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hitStopRemain > 0f) _hitStopRemain = Mathf.Max(0f, _hitStopRemain - dt);

            for (int i = 0; i < _pool.Count; i++)
            {
                var p = _pool[i];
                if (!p.Active) continue;
                p.Age += dt;
                if (p.Age < 0f)
                {
                    p.Img.color = new Color(p.BaseColor.r, p.BaseColor.g, p.BaseColor.b, 0f);
                    continue;
                }
                float t = p.Age / p.Life;
                if (t >= 1f)
                {
                    p.Active = false;
                    p.Img.gameObject.SetActive(false);
                    continue;
                }

                if (p.IsBezier)
                {
                    float u = 1f - t;
                    Vector2 pos = u * u * p.StartPos + 2f * u * t * p.CtrlPos + t * t * p.EndPos;
                    p.Rt.anchoredPosition = pos;
                    float s = Mathf.Lerp(p.StartScale, p.EndScale, t);
                    p.Rt.localScale = Vector3.one * s;
                    float a = t > 0.82f ? Mathf.Lerp(1f, 0f, (t - 0.82f) / 0.18f) : 1f;
                    p.Img.color = new Color(p.BaseColor.r, p.BaseColor.g, p.BaseColor.b, p.BaseColor.a * a);
                }
                else
                {
                    float ease = 1f - (1f - t) * (1f - t);
                    p.Rt.anchoredPosition = p.StartPos + p.Velocity * p.Age;
                    float s = Mathf.Lerp(p.StartScale, p.EndScale, ease);
                    p.Rt.localScale = Vector3.one * s;
                    float a = t < 0.22f ? (t / 0.22f) : Mathf.Lerp(1f, 0f, (t - 0.22f) / 0.78f);
                    p.Img.color = new Color(p.BaseColor.r, p.BaseColor.g, p.BaseColor.b, p.BaseColor.a * a);
                }

                if (Mathf.Abs(p.RotSpeed) > 0.1f)
                    p.Rt.localRotation = Quaternion.Euler(0f, 0f, p.BaseRot + p.RotSpeed * p.Age);
            }
        }
    }
}
