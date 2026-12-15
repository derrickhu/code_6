#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) 手绘质感 VFX 贴图套件 (Assets/Resources/Art/Vfx/fx_*.png)
与精雕海岛金木书法 Logo (Assets/Resources/Art/UI/loading_logo.png) 生成脚本。
全套采用 4x 超采样渲染与柔和光学梯度，无锯齿、无廉价硬边白块。
"""
from __future__ import annotations
import math
import pathlib
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = pathlib.Path("/Users/huyi/dk_proj/code_6")
VFX_DIR = ROOT / "Assets" / "Resources" / "Art" / "Vfx"
UI_DIR = ROOT / "Assets" / "Resources" / "Art" / "UI"
VFX_DIR.mkdir(parents=True, exist_ok=True)
UI_DIR.mkdir(parents=True, exist_ok=True)


def make_splash():
    sz = 512
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = sz // 2, sz // 2
    # 柔和海沫光晕环
    for r in range(220, 40, -6):
        t = (r - 40) / 180.0
        alpha = int(115 * (1.0 - t) ** 1.6)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(168, 242, 255, alpha))
    # 放射水花液滴
    for i in range(14):
        ang = i * (2 * math.pi / 14.0) + (0.14 if i % 2 else -0.08)
        dist = 115 + (i % 3) * 38
        rad = 18 + (i % 4) * 7
        px = cx + math.cos(ang) * dist
        py = cy + math.sin(ang) * dist
        d.ellipse([px - rad, py - rad, px + rad, py + rad], fill=(230, 252, 255, 225))
        d.ellipse([px - rad * 0.45, py - rad * 0.45, px + rad * 0.45, py + rad * 0.45], fill=(255, 255, 255, 250))
    # 中心亮白爆裂核心
    d.ellipse([cx - 64, cy - 64, cx + 64, cy + 64], fill=(242, 254, 255, 235))
    im = im.filter(ImageFilter.GaussianBlur(2.2))
    out = im.resize((256, 256), Image.Resampling.LANCZOS)
    out.save(VFX_DIR / "fx_splash.png", optimize=True)


def make_starburst():
    sz = 512
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = sz // 2, sz // 2
    # 暖金光晕底
    for r in range(230, 30, -8):
        t = (r - 30) / 200.0
        a = int(130 * (1 - t) ** 2.0)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(255, 210, 92, a))
    # 12 角星芒锋锐射线（吉卜力暖金暴击星）
    pts = []
    for i in range(24):
        ang = i * math.pi / 12.0
        rad = (230 if i % 4 == 0 else 165) if i % 2 == 0 else 58
        pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
    d.polygon(pts, fill=(255, 234, 138, 240))
    inner = []
    for i in range(16):
        ang = i * math.pi / 8.0
        rad = 138 if i % 2 == 0 else 36
        inner.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
    d.polygon(inner, fill=(255, 252, 236, 255))
    im = im.filter(ImageFilter.GaussianBlur(1.8))
    im.resize((256, 256), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_starburst.png", optimize=True)


def make_slash_arc():
    sz = 512
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = sz // 2, sz // 2
    # 手绘月牙斩击弧（潜水刀近战水刃）
    outer_pts = []
    inner_pts = []
    steps = 48
    for i in range(steps + 1):
        u = i / steps
        ang = math.radians(-115 + u * 230)
        taper = math.sin(u * math.pi) ** 0.75
        ro = 215
        ri = 215 - 88 * taper
        outer_pts.append((cx + math.cos(ang) * ro, cy + math.sin(ang) * ro))
        inner_pts.append((cx + math.cos(ang) * ri, cy + math.sin(ang) * ri))
    poly = outer_pts + list(reversed(inner_pts))
    d.polygon(poly, fill=(112, 238, 255, 225))
    # 锋利高光刃芯
    core_o, core_i = [], []
    for i in range(steps + 1):
        u = i / steps
        ang = math.radians(-105 + u * 210)
        taper = math.sin(u * math.pi) ** 1.1
        ro = 206
        ri = 206 - 36 * taper
        core_o.append((cx + math.cos(ang) * ro, cy + math.sin(ang) * ro))
        core_i.append((cx + math.cos(ang) * ri, cy + math.sin(ang) * ri))
    d.polygon(core_o + list(reversed(core_i)), fill=(255, 255, 255, 250))
    im = im.filter(ImageFilter.GaussianBlur(2.4))
    im.resize((256, 256), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_slash_arc.png", optimize=True)


def make_bubble_glow():
    sz = 256
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = sz // 2, sz // 2
    d.ellipse([cx - 98, cy - 98, cx + 98, cy + 98], fill=(165, 240, 255, 58), outline=(225, 252, 255, 210), width=7)
    d.ellipse([cx - 64, cy - 68, cx - 12, cy - 18], fill=(255, 255, 255, 235))
    d.ellipse([cx + 26, cy + 28, cx + 52, cy + 54], fill=(200, 248, 255, 160))
    im = im.filter(ImageFilter.GaussianBlur(1.2))
    im.resize((128, 128), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_bubble_glow.png", optimize=True)


def make_steam():
    sz = 256
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    blobs = [(128, 165, 54, 140), (105, 118, 46, 120), (150, 108, 44, 110), (126, 68, 36, 85)]
    for x, y, r, a in blobs:
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 250, 236, a))
    im = im.filter(ImageFilter.GaussianBlur(14))
    im.resize((128, 128), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_steam.png", optimize=True)


def make_heart_glow():
    sz = 256
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = 128, 134
    pts = []
    for i in range(64):
        t = i * 2 * math.pi / 64.0
        x = 16 * (math.sin(t) ** 3)
        y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
        pts.append((cx + x * 5.6, cy + y * 5.6))
    d.polygon(pts, fill=(255, 108, 138, 242))
    d.ellipse([cx - 56, cy - 58, cx - 18, cy - 22], fill=(255, 226, 232, 210))
    im = im.filter(ImageFilter.GaussianBlur(1.5))
    im.resize((128, 128), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_heart_glow.png", optimize=True)


def make_electric_ring():
    sz = 512
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = sz // 2, sz // 2
    for w, col in ((28, (76, 208, 255, 95)), (14, (148, 242, 255, 210)), (6, (255, 255, 255, 255))):
        pts = []
        for i in range(36):
            ang = i * 2 * math.pi / 36.0
            jitter = 18 if i % 3 == 0 else (-14 if i % 3 == 1 else 6)
            r = 184 + jitter
            pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
        pts.append(pts[0])
        d.line(pts, fill=col, width=w, joint="curve")
    im = im.filter(ImageFilter.GaussianBlur(1.6))
    im.resize((256, 256), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_electric_ring.png", optimize=True)


def make_net_burst():
    sz = 512
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = sz // 2, sz // 2
    # 钢丝捕鱼网展开弧（钢网枪 AoE 特效）
    for r in (90, 148, 206):
        d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(235, 246, 255, 220), width=6)
    for i in range(12):
        ang = i * math.pi / 6.0
        d.line([(cx + math.cos(ang) * 32, cy + math.sin(ang) * 32),
                (cx + math.cos(ang) * 212, cy + math.sin(ang) * 212)],
               fill=(212, 236, 250, 210), width=5)
    for i in range(12):
        ang = i * math.pi / 6.0
        px, py = cx + math.cos(ang) * 208, cy + math.sin(ang) * 208
        d.ellipse([px - 10, py - 10, px + 10, py + 10], fill=(255, 212, 92, 245))
    im = im.filter(ImageFilter.GaussianBlur(1.0))
    im.resize((256, 256), Image.Resampling.LANCZOS).save(VFX_DIR / "fx_net_burst.png", optimize=True)


def make_loading_logo():
    # 精雕海岛暖金与木纹书法主标题 Logo：深蓝寿司屋（含副标“潜海捕鱼 · 现切刺身”）
    W, H = 1160, 340
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    font_candidates = [
        "/System/Library/Fonts/STHeiti Medium.ttc",
        "/Users/huyi/dk_proj/code_6/Assets/Resources/Fonts/Heavy.ttf",
        "/System/Library/Fonts/Hiragino Sans GB.ttc",
    ]
    font_path = next((p for p in font_candidates if pathlib.Path(p).exists()), None)
    f_main = ImageFont.truetype(font_path, 156)
    f_sub = ImageFont.truetype(font_path, 38)

    title = "暗潮摸金船"
    sub = "深海摸金 · 极限撤离"

    # 1. 柔和外发光
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    tb = gd.textbbox((0, 0), title, font=f_main)
    tw, th = tb[2] - tb[0], tb[3] - tb[1]
    tx = (W - tw) // 2 - tb[0]
    ty = 26 - tb[1]
    gd.text((tx, ty), title, font=f_main, fill=(255, 224, 126, 220), stroke_width=18, stroke_fill=(32, 92, 134, 180))
    glow = glow.filter(ImageFilter.GaussianBlur(14))
    im.alpha_composite(glow)

    # 2. 厚重深海木棕立体底影 + 描边
    base = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(base)
    bd.text((tx, ty + 10), title, font=f_main, fill=(38, 22, 14, 240), stroke_width=16, stroke_fill=(38, 22, 14, 240))
    bd.text((tx, ty), title, font=f_main, fill=(78, 44, 22, 255), stroke_width=14, stroke_fill=(78, 44, 22, 255))
    im.alpha_composite(base)

    # 3. 暖金渐变文字表面（上奶油高光 -> 中蜜糖金 -> 下琥珀橘）
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    md.text((tx, ty), title, font=f_main, fill=255)
    grad = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gpx = grad.load()
    y_top, y_bot = 22, 22 + th + 8
    for y in range(max(0, y_top), min(H, y_bot)):
        u = (y - y_top) / max(1, y_bot - y_top)
        if u < 0.45:
            k = u / 0.45
            r = int(255 * (1 - k) + 255 * k)
            g = int(248 * (1 - k) + 216 * k)
            b = int(212 * (1 - k) + 98 * k)
        else:
            k = (u - 0.45) / 0.55
            r = int(255 * (1 - k) + 232 * k)
            g = int(216 * (1 - k) + 132 * k)
            b = int(98 * (1 - k) + 34 * k)
        for x in range(W):
            gpx[x, y] = (r, g, b, 255)
    grad.putalpha(mask)
    im.alpha_composite(grad)

    # 4. 温暖木牌副标题丝带
    sd = ImageDraw.Draw(im)
    sb = sd.textbbox((0, 0), sub, font=f_sub)
    sw, sh = sb[2] - sb[0], sb[3] - sb[1]
    px0, py0 = (W - sw) // 2 - 44, 242
    px1, py1 = (W + sw) // 2 + 44, 242 + sh + 26
    sd.rounded_rectangle([px0, py0 + 4, px1, py1 + 4], radius=24, fill=(36, 20, 12, 185))
    sd.rounded_rectangle([px0, py0, px1, py1], radius=24, fill=(44, 92, 126, 238), outline=(255, 224, 134, 255), width=4)
    sd.text(((W - sw) // 2 - sb[0], py0 + 11 - sb[1]), sub, font=f_sub, fill=(255, 249, 232, 255), stroke_width=2, stroke_fill=(24, 48, 68, 220))

    im.save(UI_DIR / "loading_logo.png", optimize=True)


def main():
    import sys
    if "--logo-only" in sys.argv:
        make_loading_logo()
        print("[OK] Built sculpted loading_logo.png (深蓝寿司屋)")
        return
    make_splash()
    make_starburst()
    make_slash_arc()
    make_bubble_glow()
    make_steam()
    make_heart_glow()
    make_electric_ring()
    make_net_burst()
    make_loading_logo()
    print("[OK] Built 8 painterly VFX sprites + sculpted loading_logo.png")


if __name__ == "__main__":
    main()
