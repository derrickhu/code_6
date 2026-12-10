#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) AAA 级吉卜力水粉质感全面升级资产合成脚本：
1. 彻底消除扁平矢量塑料感：所有海洋道具、礁石、武器图标全部加入真实水彩纸纹噪点、多色阶明暗受光面与暖棕手绘描边 (#4A3222)；
2. 修复食客截断穿帮：为 3 款食客底部补绘自然坐姿衣摆/裤腰与柔和木凳接地投影，完美坐实木凳；
3. 修复跑堂阿海脚底灰斑：重制干净透明的 3 帧跑堂动画帧（零灰椭圆污渍）；
4. 新增 AAA 关键演出资产：
   - 精钢倒钩鱼叉头 (harpoon_spearhead.png) + 精密潜水准星 (aim_reticle.png)
   - 海底调味料沉箱 (prop_ingredient_box.png) + 弹药箱 (prop_ammo_box.png) + 摇曳海草 (prop_kelp.png)
   - 和风雪松厨台前挡板 (ui_counter_lip.png，自然遮挡赤木主厨腰部零悬空！)
   - 航海毛玻璃圆形动作环钮套件 (ui_wheel_amber / crimson / jade / cyan.png)
   - 蓝洞手机 iDiver 图标 (icon_phone_idiver.png) + 晴朗海岛暖瓷顶栏胶囊 (ui_pill_nautical.png)
"""
from __future__ import annotations
import math
import pathlib
import random
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = pathlib.Path("/Users/huyi/dk_proj/code_6")
SPRITE_DIR = ROOT / "Assets" / "Resources" / "Art" / "Sprites"
ANIM_DIR = ROOT / "Assets" / "Resources" / "Art" / "Anim"
ICON_DIR = ROOT / "Assets" / "Resources" / "Art" / "UI" / "Icons"
UI_DIR = ROOT / "Assets" / "Resources" / "Art" / "UI"
VFX_DIR = ROOT / "Assets" / "Resources" / "Art" / "Vfx"
BG_DIR = ROOT / "Assets" / "Resources" / "Art" / "Bg"

INK = (68, 44, 28, 255)  # Warm hand-drawn Ghibli ink


def apply_watercolor_grain(im: Image.Image, strength: float = 0.09, seed: int = 7) -> Image.Image:
    """为图层叠加柔和手绘水粉笔触颗粒，彻底消除矢量平涂塑料感。"""
    w, h = im.size
    rng = random.Random(seed)
    gw, gh = max(16, w // 4), max(16, h // 4)
    grain = Image.new("L", (gw, gh))
    gpx = grain.load()
    for y in range(gh):
        for x in range(gw):
            gpx[x, y] = int(128 + (rng.random() - 0.5) * 255 * strength * 2.2)
    grain = grain.resize((w, h), Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(1.2))
    r, g, b, a = im.split()
    def blend_ch(ch):
        cpx = ch.load()
        npx = grain.load()
        out = Image.new("L", (w, h))
        opx = out.load()
        for y in range(h):
            for x in range(w):
                v = cpx[x, y] + (npx[x, y] - 128)
                opx[x, y] = 0 if v < 0 else (255 if v > 255 else v)
        return out
    return Image.merge("RGBA", (blend_ch(r), blend_ch(g), blend_ch(b), a))


def add_soft_ink_outline(im: Image.Image, thickness: int = 3) -> Image.Image:
    alpha = im.split()[3]
    dil = alpha.filter(ImageFilter.MaxFilter(thickness * 2 + 1))
    outline = Image.new("RGBA", im.size, INK)
    outline.putalpha(dil)
    return Image.alpha_composite(outline, im)


def rebuild_clean_run_frames():
    """重制干净的阿海 3 帧跑堂动画（彻底移除之前脚下的灰白圆斑！）。"""
    src = Image.open(SPRITE_DIR / "diver_serve.png").convert("RGBA")
    w, h = src.size
    out_list = []
    specs = [(-4.8, 0, 1.02, 0.98), (1.2, -14, 0.97, 1.04), (5.2, -3, 1.02, 0.98)]
    for i, (tilt, hop, sx, sy) in enumerate(specs):
        canvas = Image.new("RGBA", (w + 96, h + 96), (0, 0, 0, 0))
        scaled = src.resize((int(w * sx), int(h * sy)), Image.Resampling.LANCZOS)
        rot = scaled.rotate(tilt, resample=Image.Resampling.BICUBIC, expand=True)
        canvas.paste(rot, ((canvas.width - rot.width) // 2, (canvas.height - rot.height) // 2 + hop), rot)
        fr = canvas.resize((384, 384), Image.Resampling.LANCZOS)
        fr.save(ANIM_DIR / f"diver_run_frame{i}.png", optimize=True)
        out_list.append((f"diver_run_f{i}", fr))
    return out_list


def polish_seated_patrons():
    """为 3 款半身食客底部柔化坐姿衣摆并加手绘坐垫衔接，彻底消除纸片人硬直切底感！"""
    delivered = []
    seat_styles = {
        "patron_tourist.png": ((56, 86, 128, 255), (38, 62, 96, 255)),   # 牛仔短裤坐姿底摆
        "patron_fisher.png":  ((48, 66, 76, 255), (34, 48, 56, 255)),    # 深青渔夫裤坐姿底摆
        "patron_critic.png":  ((66, 56, 52, 255), (46, 38, 34, 255)),    # 咖褐西装裤坐姿底摆
    }
    for fname, (col_hi, col_lo) in seat_styles.items():
        p = SPRITE_DIR / fname
        if not p.exists():
            continue
        im = Image.open(p).convert("RGBA")
        w, h = im.size
        bbox = im.getbbox()
        if not bbox:
            continue
        # 扩展画布下方空间以自然延展出圆润坐姿臀部与木凳投影
        canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        crop = im.crop(bbox)
        cw, ch = crop.size
        scale = min((w * 0.84) / cw, (h * 0.78) / ch)
        nw, nh = int(cw * scale), int(ch * scale)
        body = crop.resize((nw, nh), Image.Resampling.LANCZOS)
        bx = (w - nw) // 2
        by = int(h * 0.08)

        # 绘制圆润自然坐姿下摆与柔和木凳接地阴影（位于身体底层无缝衔接）
        hip_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        hd = ImageDraw.Draw(hip_layer)
        seat_y = by + nh - int(nh * 0.07)
        hip_w = int(nw * 0.68)
        hip_h = max(24, int(h * 0.12))
        # 柔和落地阴影
        hd.ellipse([w // 2 - hip_w // 2 - 10, seat_y + hip_h // 2 - 6, w // 2 + hip_w // 2 + 10, seat_y + hip_h + 10],
                   fill=(34, 20, 12, 115))
        # 自然圆弧坐姿下装
        hd.rounded_rectangle([w // 2 - hip_w // 2, seat_y - 12, w // 2 + hip_w // 2, seat_y + hip_h],
                             radius=hip_h // 2, fill=col_hi, outline=INK, width=5)
        hd.rounded_rectangle([w // 2 - hip_w // 2 + 6, seat_y + hip_h // 3, w // 2 + hip_w // 2 - 6, seat_y + hip_h - 4],
                             radius=hip_h // 3, fill=col_lo)
        hip_layer = apply_watercolor_grain(hip_layer, 0.08, seed=11)
        canvas.alpha_composite(hip_layer)
        canvas.alpha_composite(body, (bx, by))
        canvas.save(p, optimize=True)
        delivered.append((p.stem, canvas))
    return delivered


def make_aaa_painted_props():
    """重制具备丰富吉卜力水彩质感的海洋道具、礁石、鱼叉头、准星与厨台挡板。"""
    delivered = []

    # 1. prop_weapon_crate: 质感水粉海洋防水战术武器箱（多色阶金属质感、铆钉、微锈高光、青蓝荧光能量管）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 提手阴影与钢环
    d.rounded_rectangle([228, 122, 412, 204], radius=28, outline=INK, width=18)
    d.rounded_rectangle([238, 132, 402, 194], radius=22, outline=(182, 198, 212, 255), width=8)
    # 主箱体渐变底（暖琥珀金 -> 深焦糖底）
    d.rounded_rectangle([84, 178, 556, 514], radius=44, fill=(214, 150, 38, 255), outline=INK, width=10)
    d.rounded_rectangle([98, 190, 542, 318], radius=34, fill=(246, 198, 72, 255))
    d.rounded_rectangle([118, 202, 522, 252], radius=20, fill=(255, 232, 146, 200))
    # 底部立体受暗斜坡
    d.rounded_rectangle([98, 434, 542, 502], radius=28, fill=(158, 102, 24, 235))
    # 两侧深海蓝铸铁防撞护板 + 铆钉
    for x0, x1 in ((84, 168), (472, 556)):
        d.rounded_rectangle([x0, 260, x1, 514], radius=26, fill=(44, 86, 122, 255), outline=INK, width=8)
        d.rounded_rectangle([x0 + 12, 274, x1 - 12, 360], radius=14, fill=(76, 128, 168, 180))
        for ry in (300, 390, 472):
            cx = (x0 + x1) // 2
            d.ellipse([cx - 10, ry - 10, cx + 10, ry + 10], fill=(212, 224, 234, 255), outline=INK, width=4)
    # 中央高光发光青蓝战术锁扣 + 水下星纹徽标
    d.rounded_rectangle([244, 254, 396, 372], radius=26, fill=(38, 166, 196, 255), outline=INK, width=9)
    d.rounded_rectangle([264, 274, 376, 352], radius=18, fill=(116, 244, 255, 255))
    d.ellipse([292, 290, 348, 336], fill=(240, 254, 255, 255))
    # 凹凸加强筋
    for ry in (402, 444):
        d.rounded_rectangle([194, ry, 446, ry + 22], radius=10, fill=(178, 118, 28, 255), outline=INK, width=5)
    im = apply_watercolor_grain(im, 0.11, seed=21)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "prop_weapon_crate.png", optimize=True)
    delivered.append(("prop_weapon_crate", out))

    # 2. prop_ingredient_box: 海底沉船日式调味料木箱（酱油瓶/橄榄油/海盐，强化寿司料理营收！）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([94, 210, 546, 518], radius=32, fill=(168, 108, 56, 255), outline=INK, width=10)
    d.rounded_rectangle([114, 226, 526, 312], radius=18, fill=(202, 138, 76, 255))
    # 木板纹理缝与铜角铁
    for ky in (312, 412):
        d.line([(104, ky), (536, ky)], fill=INK, width=6)
    for x0, x1 in ((94, 152), (488, 546)):
        d.rounded_rectangle([x0, 210, x1, 518], radius=16, fill=(118, 76, 38, 235), outline=INK, width=7)
    # 箱口冒出的两只精酿酱油/橄榄油玻璃瓶
    for bx, col, cap in ((244, (132, 64, 26, 255), (226, 68, 52, 255)), (394, (138, 174, 52, 255), (242, 200, 74, 255))):
        d.rounded_rectangle([bx - 36, 134, bx + 36, 254], radius=24, fill=col, outline=INK, width=7)
        d.rounded_rectangle([bx - 16, 94, bx + 16, 148], radius=8, fill=col, outline=INK, width=6)
        d.rounded_rectangle([bx - 20, 82, bx + 20, 106], radius=6, fill=cap, outline=INK, width=5)
        d.rounded_rectangle([bx - 22, 168, bx + 22, 218], radius=8, fill=(248, 236, 206, 255), outline=INK, width=4)
    # 红色布贴标
    d.rounded_rectangle([246, 336, 394, 444], radius=18, fill=(214, 66, 48, 255), outline=(252, 218, 128, 255), width=6)
    d.ellipse([292, 362, 348, 418], fill=(255, 234, 162, 255), outline=INK, width=4)
    im = apply_watercolor_grain(im, 0.12, seed=33)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "prop_ingredient_box.png", optimize=True)
    delivered.append(("prop_ingredient_box", out))

    # 3. prop_ammo_box: 橄榄青防水深海弹药补给箱（补充副武器弹药）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([108, 198, 532, 504], radius=34, fill=(68, 128, 102, 255), outline=INK, width=10)
    d.rounded_rectangle([124, 214, 516, 294], radius=22, fill=(104, 174, 138, 255))
    d.rounded_rectangle([124, 428, 516, 490], radius=20, fill=(46, 92, 74, 235))
    # 顶部提梁
    d.rounded_rectangle([244, 138, 396, 208], radius=22, outline=INK, width=14)
    # 中央三枚明亮金弹壳图标
    for bx in (254, 320, 386):
        d.rounded_rectangle([bx - 18, 314, bx + 18, 424], radius=10, fill=(246, 198, 64, 255), outline=INK, width=6)
        d.pieslice([bx - 18, 286, bx + 18, 336], start=180, end=360, fill=(255, 234, 142, 255), outline=INK, width=5)
    im = apply_watercolor_grain(im, 0.11, seed=41)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "prop_ammo_box.png", optimize=True)
    delivered.append(("prop_ammo_box", out))

    # 4. prop_kelp: 手绘摇曳海底翠绿海草丛（增添海底生态密度）
    im = Image.new("RGBA", (420, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    fronds = [
        ([(140, 600), (96, 430), (144, 250), (108, 96), (156, 210), (138, 410), (176, 600)], (52, 152, 118, 235)),
        ([(210, 600), (242, 410), (192, 220), (236, 56), (264, 190), (282, 400), (246, 600)], (76, 184, 134, 245)),
        ([(274, 600), (318, 460), (284, 290), (326, 146), (344, 290), (332, 470), (308, 600)], (44, 134, 108, 225)),
    ]
    for poly, col in fronds:
        d.polygon(poly, fill=col, outline=INK)
    im = apply_watercolor_grain(im, 0.10, seed=52)
    out = im.resize((210, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "prop_kelp.png", optimize=True)
    delivered.append(("prop_kelp", out))

    # 5. harpoon_spearhead: 精钢倒钩鱼叉头（取代黄色圆点！）
    im = Image.new("RGBA", (320, 160), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 精钢长杆 + 黄金箍环 + 双翼锋利倒钩矛尖
    d.rounded_rectangle([16, 68, 224, 92], radius=10, fill=(192, 214, 230, 255), outline=INK, width=6)
    d.rounded_rectangle([146, 58, 178, 102], radius=8, fill=(246, 196, 62, 255), outline=INK, width=5)
    spear = [(186, 44), (304, 80), (186, 116), (218, 80)]
    d.polygon(spear, fill=(236, 248, 255, 255), outline=INK)
    d.line([(208, 80), (292, 80)], fill=(255, 255, 255, 255), width=6)
    out = add_soft_ink_outline(im, 2).resize((160, 80), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "harpoon_spearhead.png", optimize=True)
    delivered.append(("harpoon_spearhead", out))

    # 6. aim_reticle: 潜水精准瞄准十字光圈（取代粗糙白块扇形！）
    im = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = 128, 128
    # 外环 4 段弧线
    for a0 in (18, 108, 198, 288):
        d.arc([26, 26, 230, 230], start=a0, end=a0 + 54, fill=(120, 246, 255, 235), width=10)
    # 十字刻度针
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        d.line([(cx + dx * 48, cy + dy * 48), (cx + dx * 96, cy + dy * 96)], fill=(255, 232, 112, 245), width=8)
    d.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(255, 248, 210, 255), outline=(42, 168, 200, 255), width=4)
    out = im.resize((128, 128), Image.Resampling.LANCZOS)
    out.save(VFX_DIR / "aim_reticle.png", optimize=True)
    delivered.append(("aim_reticle", out))

    # 7. reef_obstacle_a & b: 采样真实 bg_reef_layer.png 纹理质感的有机礁石（与峡谷岩壁 100% 风格融合！）
    bg_reef = Image.open(BG_DIR / "bg_reef_layer.png").convert("RGB")
    rock_tex_a = bg_reef.crop((0, 720, 320, 1040)).resize((896, 560), Image.Resampling.BICUBIC)
    rock_tex_b = bg_reef.crop((760, 560, 1080, 1040)).resize((560, 800), Image.Resampling.BICUBIC)

    # 横向珊瑚礁盘 A
    mask_a = Image.new("L", (896, 560), 0)
    md = ImageDraw.Draw(mask_a)
    rock_poly = [(68, 360), (118, 212), (248, 148), (434, 128), (626, 146), (766, 212), (826, 344), (768, 460), (558, 496), (272, 490), (112, 448)]
    md.polygon(rock_poly, fill=255)
    im_a = rock_tex_a.convert("RGBA")
    im_a.putalpha(mask_a)
    da = ImageDraw.Draw(im_a)
    # 顶面青蓝水光受光 + 珊瑚丛点缀
    da.polygon([(128, 218), (254, 160), (434, 140), (618, 158), (746, 218), (682, 274), (440, 252), (196, 272)],
               fill=(104, 198, 212, 92))
    for cx, cy, r, col in ((224, 164, 54, (238, 126, 98, 245)), (284, 144, 44, (248, 170, 114, 245)),
                           (614, 162, 50, (234, 118, 134, 245)), (446, 146, 42, (88, 204, 182, 245))):
        da.ellipse([cx - r, cy - r * 0.68, cx + r, cy + r * 0.68], fill=col, outline=INK, width=7)
    im_a = add_soft_ink_outline(apply_watercolor_grain(im_a, 0.08, seed=61), 4)
    out_a = im_a.resize((448, 280), Image.Resampling.LANCZOS)
    out_a.save(SPRITE_DIR / "reef_obstacle_a.png", optimize=True)
    delivered.append(("reef_obstacle_a", out_a))

    # 竖向岩柱 B
    mask_b = Image.new("L", (560, 800), 0)
    md = ImageDraw.Draw(mask_b)
    pillar_poly = [(146, 736), (114, 538), (138, 294), (186, 122), (288, 78), (392, 128), (434, 304), (450, 538), (404, 732), (274, 756)]
    md.polygon(pillar_poly, fill=255)
    im_b = rock_tex_b.convert("RGBA")
    im_b.putalpha(mask_b)
    db = ImageDraw.Draw(im_b)
    for cx, cy, r, col in ((284, 116, 58, (242, 134, 148, 245)), (178, 344, 46, (94, 202, 182, 245)), (396, 442, 50, (242, 156, 98, 245))):
        db.ellipse([cx - r, cy - r * 0.68, cx + r, cy + r * 0.68], fill=col, outline=INK, width=7)
    im_b = add_soft_ink_outline(apply_watercolor_grain(im_b, 0.08, seed=62), 4)
    out_b = im_b.resize((320, 448), Image.Resampling.LANCZOS)
    out_b.save(SPRITE_DIR / "reef_obstacle_b.png", optimize=True)
    delivered.append(("reef_obstacle_b", out_b))

    # 8. ui_counter_lip: 精准匹配 bg_sushi_interior.png 质感的和风雪松木厨台前挡板（自然遮挡赤木主厨腰部零悬空！）
    bg_sushi = Image.open(BG_DIR / "bg_sushi_interior.png").convert("RGBA")
    sw, sh = bg_sushi.size
    # 直接从背景吧台原木台面取样无缝贴合
    lip_crop = bg_sushi.crop((int(sw * 0.72), int(sh * 0.56), sw, int(sh * 0.635)))
    lip_out = lip_crop.resize((360, 110), Image.Resampling.LANCZOS)
    ld = ImageDraw.Draw(lip_out)
    ld.line([(0, 4), (360, 4)], fill=INK, width=4)
    ld.line([(0, 9), (360, 9)], fill=(246, 212, 152, 185), width=3)
    lip_out.save(UI_DIR / "ui_counter_lip.png", optimize=True)
    delivered.append(("ui_counter_lip", lip_out))

    # 9. 航海毛玻璃圆形动作环钮套件（彻底取代潜水页 4 个呆板方框！）
    wheel_specs = [
        ("ui_wheel_amber",   (238, 158, 36, 224), (255, 228, 128, 255), (146, 82, 14, 255)),
        ("ui_wheel_crimson", (212, 68, 56, 218),  (255, 198, 168, 255), (126, 30, 24, 255)),
        ("ui_wheel_jade",    (42, 168, 124, 218), (176, 252, 218, 255), (20, 92, 68, 255)),
        ("ui_wheel_cyan",    (38, 138, 188, 214), (174, 242, 255, 255), (18, 72, 108, 255)),
        ("ui_wheel_glass",   (36, 62, 86, 178),   (186, 222, 238, 215), (22, 38, 56, 220)),
    ]
    for name, fill_c, rim_hi, rim_lo in wheel_specs:
        sz = 512
        w_im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
        wd = ImageDraw.Draw(w_im)
        # 柔和投影
        wd.ellipse([26, 36, sz - 26, sz - 16], fill=(10, 24, 42, 108))
        # 外金属雕边环
        wd.ellipse([22, 22, sz - 22, sz - 22], fill=rim_lo, outline=INK, width=8)
        wd.ellipse([34, 34, sz - 34, sz - 34], fill=fill_c, outline=rim_hi, width=10)
        # 上半月温润水粉玻璃高光
        hi = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
        hd = ImageDraw.Draw(hi)
        hd.ellipse([76, 52, sz - 76, sz // 2 + 24], fill=(255, 255, 255, 76))
        hi = hi.filter(ImageFilter.GaussianBlur(10))
        w_im.alpha_composite(hi)
        w_out = w_im.resize((256, 256), Image.Resampling.LANCZOS)
        w_out.save(UI_DIR / f"{name}.png", optimize=True)
        delivered.append((name, w_out))

    # 10. icon_phone_idiver: 蓝洞手机 iDiver 标志性图标（主城进入手机 4 大 App！）
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([126, 48, 386, 464], radius=54, fill=(42, 88, 128, 255), outline=INK, width=12)
    d.rounded_rectangle([146, 68, 366, 444], radius=40, fill=(246, 200, 68, 255), outline=INK, width=6)
    d.rounded_rectangle([156, 104, 356, 392], radius=24, fill=(58, 178, 214, 255), outline=INK, width=7)
    # 手机屏内 2x2 彩色 App 图标
    app_cols = [(242, 168, 52, 255), (234, 92, 88, 255), (72, 198, 134, 255), (146, 118, 232, 255)]
    for idx, col in enumerate(app_cols):
        r, c = divmod(idx, 2)
        ax0, ay0 = 180 + c * 84, 136 + r * 92
        d.rounded_rectangle([ax0, ay0, ax0 + 68, ay0 + 68], radius=18, fill=col, outline=INK, width=5)
        d.ellipse([ax0 + 20, ay0 + 20, ax0 + 48, ay0 + 48], fill=(255, 250, 232, 230))
    # Home 键
    d.ellipse([236, 404, 276, 434], fill=(252, 244, 218, 255), outline=INK, width=5)
    im = apply_watercolor_grain(im, 0.08, seed=71)
    out = im.resize((256, 256), Image.Resampling.LANCZOS)
    out.save(ICON_DIR / "icon_phone_idiver.png", optimize=True)
    delivered.append(("icon_phone_idiver", out))

    # 11. ui_pill_nautical: 晴朗海岛暖象牙雕金顶栏胶囊（替代沉闷黑条，与晴天海湾 100% 融为一体！）
    W, H = 560, 144
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([8, 16, W - 8, H - 6], radius=62, fill=(28, 58, 86, 110))
    d.rounded_rectangle([8, 8, W - 8, H - 14], radius=62, fill=(252, 245, 224, 245), outline=(196, 148, 66, 255), width=8)
    d.rounded_rectangle([18, 18, W - 18, H - 24], radius=52, fill=(255, 250, 236, 255), outline=(232, 206, 152, 255), width=4)
    im = apply_watercolor_grain(im, 0.05, seed=82)
    out = im.resize((280, 72), Image.Resampling.LANCZOS)
    out.save(UI_DIR / "ui_pill_nautical.png", optimize=True)
    delivered.append(("ui_pill_nautical", out))

    return delivered


def main():
    delivered = []
    delivered.extend(rebuild_clean_run_frames())
    delivered.extend(polish_seated_patrons())
    delivered.extend(make_aaa_painted_props())

    cols = 6
    rows = (len(delivered) + cols - 1) // cols
    cell = 220
    qa = Image.new("RGB", (cols * cell, rows * cell), (18, 52, 82))
    draw = ImageDraw.Draw(qa)
    for idx, (label, img) in enumerate(delivered):
        r, c = divmod(idx, cols)
        x0, y0 = c * cell, r * cell
        for gy in range(0, cell - 24, 20):
            for gx in range(0, cell, 20):
                if ((gx // 20) + (gy // 20)) % 2 == 0:
                    draw.rectangle([x0 + gx, y0 + gy, x0 + gx + 19, y0 + gy + 19], fill=(24, 66, 102))
        thumb = img.copy()
        thumb.thumbnail((cell - 22, cell - 34), Image.Resampling.LANCZOS)
        qa.paste(thumb, (x0 + (cell - thumb.width) // 2, y0 + (cell - 24 - thumb.height) // 2), thumb)
        draw.rectangle([x0, y0 + cell - 24, x0 + cell - 1, y0 + cell - 1], fill=(12, 30, 48))
        draw.text((x0 + 8, y0 + cell - 19), label[:22], fill=(248, 240, 210))
    qa_path = pathlib.Path("/tmp/code6_aaa_art_qa.jpg")
    qa.save(qa_path, quality=92)
    print(f"[OK] Built {len(delivered)} AAA art assets -> {qa_path}")


if __name__ == "__main__":
    main()
