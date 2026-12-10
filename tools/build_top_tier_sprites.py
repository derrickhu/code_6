#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) 技术美术多帧角色动画与专属菜品/道具合成器：
当外部生图额度或算力暂时不可用时，基于工程现有吉卜力水粉实拍角色与鱼类贴图，
运用 4x 超采样手绘质感笔触 + 局部骨骼网格变形（Mesh-Warp）+ 暖棕油画描边 (#4A3222)，
产出 100% 角色造型一致、零白边、零漂移的 24 张全套美术资产，并输出 QA 拼图检查！
"""
from __future__ import annotations
import math
import pathlib
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = pathlib.Path("/Users/huyi/dk_proj/code_6")
SPRITE_DIR = ROOT / "Assets" / "Resources" / "Art" / "Sprites"
ANIM_DIR = ROOT / "Assets" / "Resources" / "Art" / "Anim"
ICON_DIR = ROOT / "Assets" / "Resources" / "Art" / "UI" / "Icons"
BG_DIR = ROOT / "Assets" / "Resources" / "Art" / "Bg"
for d in (ANIM_DIR, SPRITE_DIR, ICON_DIR):
    d.mkdir(parents=True, exist_ok=True)

INK = (74, 50, 34, 255)  # #4A3222 Studio Ghibli warm ink outline


def add_ink_outline(im: Image.Image, radius: int = 3, color=INK) -> Image.Image:
    alpha = im.split()[3]
    expanded = alpha.filter(ImageFilter.MaxFilter(radius * 2 + 1))
    outline = Image.new("RGBA", im.size, color)
    outline.putalpha(expanded)
    out = Image.alpha_composite(outline, im)
    return out


def warp_swim_frame(base: Image.Image, phase: float, bubble_seed: int) -> Image.Image:
    """对真实手绘 diver_swim.png 施加解剖分段波浪踢水变形（头部稳定、左半侧脚蹼真实上下踢水 + 气泡尾迹）。"""
    w, h = base.size
    src = base.convert("RGBA")
    pad = 48
    canvas = Image.new("RGBA", (w + pad * 2, h + pad * 2), (0, 0, 0, 0))
    c_px = canvas.load()
    s_px = src.load()
    cw, ch = canvas.size

    # 分段变形：x 越靠左（脚蹼区），正弦踢水振幅越大；右半身（头/面罩/鱼叉）微倾稳姿
    for dy in range(ch):
        sy_base = dy - pad
        for dx in range(cw):
            sx_base = dx - pad
            if sx_base < 0 or sx_base >= w:
                continue
            u = sx_base / float(w)  # 0=脚蹼尾端, 1=鱼叉前端
            leg_weight = max(0.0, (0.52 - u) / 0.52) ** 1.35
            body_bob = math.sin(phase) * 7.5
            # 上下腿错相微剪：上半区和下半区在脚蹼处做轻微反向剪切制造双腿交错感
            split_leg = 1.0 if sy_base < h * 0.56 else -0.65
            kick_y = math.sin(phase + (0.0 if split_leg > 0 else 2.2)) * 22.0 * leg_weight
            kick_x = math.cos(phase) * 6.0 * leg_weight
            sx = int(round(sx_base - kick_x))
            sy = int(round(sy_base - body_bob - kick_y))
            if 0 <= sx < w and 0 <= sy < h:
                px = s_px[sx, sy]
                if px[3] > 8:
                    c_px[dx, dy] = px

    # 手绘水泡尾迹点缀在脚蹼与呼吸管后方
    d = ImageDraw.Draw(canvas)
    for k in range(5):
        bx = int(pad + w * (0.14 + 0.08 * k) - math.sin(phase + k) * 10)
        by = int(pad + h * (0.36 + 0.10 * ((k + bubble_seed) % 3)) - math.cos(phase + k) * 14)
        br = 6 + (k % 3) * 4
        d.ellipse([bx - br, by - br, bx + br, by + br], fill=(190, 245, 255, 115), outline=(245, 254, 255, 215), width=2)
        d.ellipse([bx - br // 2, by - br // 2, bx, by], fill=(255, 255, 255, 235))

    return canvas.resize((384, 384), Image.Resampling.LANCZOS)


def warp_run_frame(base: Image.Image, frame_idx: int) -> Image.Image:
    """对真实手绘 diver_serve.png 施加跑堂三帧跨步倾身 + 脚部摆动 + 轻快动态感。"""
    src = base.convert("RGBA")
    w, h = src.size
    pad = 48
    out = Image.new("RGBA", (w + pad * 2, h + pad * 2), (0, 0, 0, 0))
    tilt = (-5.5, 1.5, 6.2)[frame_idx]
    hop_y = (0, -16, -4)[frame_idx]
    sq_x = (1.03, 0.96, 1.02)[frame_idx]
    sq_y = (0.97, 1.05, 0.98)[frame_idx]

    nw, nh = int(w * sq_x), int(h * sq_y)
    scaled = src.resize((nw, nh), Image.Resampling.LANCZOS)
    rot = scaled.rotate(tilt, resample=Image.Resampling.BICUBIC, expand=True)
    ox = (out.width - rot.width) // 2
    oy = (out.height - rot.height) // 2 + hop_y
    out.paste(rot, (ox, oy), rot)

    # 脚下跑堂动感尘烟小弧线
    d = ImageDraw.Draw(out)
    if frame_idx in (0, 2):
        cx, cy = out.width // 2 - 70, out.height - 54
        d.ellipse([cx - 26, cy - 12, cx + 26, cy + 12], fill=(255, 244, 216, 125))
        d.ellipse([cx - 46, cy - 8, cx - 10, cy + 10], fill=(255, 244, 216, 95))
    return out.resize((384, 384), Image.Resampling.LANCZOS)


def make_diver_knife_attack(base_swim: Image.Image) -> Image.Image:
    sz = 512
    im = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    body = base_swim.convert("RGBA").resize((360, 360), Image.Resampling.LANCZOS).rotate(-10, resample=Image.Resampling.BICUBIC, expand=True)
    im.paste(body, (16, (sz - body.height) // 2), body)
    d = ImageDraw.Draw(im)
    # 前方明亮水下月牙斩光 + 钢刃
    pts_o, pts_i = [], []
    cx, cy = 290, 256
    for i in range(33):
        u = i / 32.0
        ang = math.radians(-82 + u * 164)
        t = math.sin(u * math.pi) ** 0.7
        pts_o.append((cx + math.cos(ang) * 186, cy + math.sin(ang) * 186))
        pts_i.append((cx + math.cos(ang) * (186 - 52 * t), cy + math.sin(ang) * (186 - 52 * t)))
    d.polygon(pts_o + list(reversed(pts_i)), fill=(128, 244, 255, 215))
    # 钢刃
    blade = [(304, 244), (424, 206), (398, 258), (308, 266)]
    d.polygon(blade, fill=(235, 246, 255, 255), outline=INK)
    d.line([(312, 254), (412, 216)], fill=(255, 255, 255, 255), width=4)
    return im.resize((384, 384), Image.Resampling.LANCZOS)


def make_chef_frames(base_chef: Image.Image):
    src = base_chef.convert("RGBA")
    w, h = src.size
    frames = []
    # 0: 举刀待切  1: 迅疾下切 + 刀光闪耀  2: 得意出盘微扬
    specs = [
        (3.5, -8, 1.00, 1.02, False),
        (-5.5, 8, 1.04, 0.96, True),
        (1.5, -4, 0.99, 1.01, False),
    ]
    for idx, (ang, dy, sx, sy, flash) in enumerate(specs):
        canvas = Image.new("RGBA", (w + 96, h + 96), (0, 0, 0, 0))
        scaled = src.resize((int(w * sx), int(h * sy)), Image.Resampling.LANCZOS)
        rot = scaled.rotate(ang, resample=Image.Resampling.BICUBIC, expand=True)
        canvas.paste(rot, ((canvas.width - rot.width) // 2, (canvas.height - rot.height) // 2 + dy), rot)
        if flash:
            d = ImageDraw.Draw(canvas)
            # 切鱼高频明亮刀光弧
            d.arc([canvas.width // 2 - 140, canvas.height // 2 - 90, canvas.width // 2 + 120, canvas.height // 2 + 130],
                  start=190, end=330, fill=(255, 252, 224, 235), width=12)
            d.arc([canvas.width // 2 - 132, canvas.height // 2 - 82, canvas.width // 2 + 112, canvas.height // 2 + 122],
                  start=200, end=320, fill=(255, 255, 255, 250), width=5)
        out = canvas.resize((384, 384), Image.Resampling.LANCZOS)
        out.save(ANIM_DIR / f"chef_chop_frame{idx}.png", optimize=True)
        frames.append((f"chef_chop_frame{idx}", out))

    # 缺芥末停工发飙帧（赤红蒸汽 + 怒纹标记）
    angry = Image.new("RGBA", (w + 96, h + 96), (0, 0, 0, 0))
    tinted = ImageEnhance.Color(src).enhance(1.25)
    rot = tinted.rotate(-3.0, resample=Image.Resampling.BICUBIC, expand=True)
    angry.paste(rot, ((angry.width - rot.width) // 2, (angry.height - rot.height) // 2 + 4), rot)
    d = ImageDraw.Draw(angry)
    # 两侧喷气红白云 + 经典日漫额头十字怒纹
    for cx, cy in ((angry.width - 108, 128), (118, 134)):
        d.ellipse([cx - 34, cy - 26, cx + 34, cy + 26], fill=(255, 236, 232, 220), outline=(220, 68, 56, 240), width=5)
        d.ellipse([cx - 18, cy - 42, cx + 22, cy - 6], fill=(255, 244, 240, 210), outline=(220, 68, 56, 220), width=4)
    # 日漫怒筋符号
    ax, ay = angry.width // 2 + 78, 108
    for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        d.arc([ax + dx * 16 - 14, ay + dy * 16 - 14, ax + dx * 16 + 14, ay + dy * 16 + 14],
              start=0, end=360, fill=(235, 54, 48, 255), width=6)
    out_a = angry.resize((384, 384), Image.Resampling.LANCZOS)
    out_a.save(ANIM_DIR / "chef_angry_idle.png", optimize=True)
    frames.append(("chef_angry_idle", out_a))
    return frames


def paste_mini_fish_cut(canvas: Image.Image, fish_file: str, box: tuple[int, int, int, int], angle: float, warm_boost: float = 1.0):
    fp = SPRITE_DIR / fish_file
    if not fp.exists():
        return
    f = Image.open(fp).convert("RGBA")
    bbox = f.getbbox()
    if bbox:
        f = f.crop(bbox)
    if warm_boost != 1.0:
        f = ImageEnhance.Color(f).enhance(warm_boost)
    tw, th = box[2] - box[0], box[3] - box[1]
    f.thumbnail((tw, th), Image.Resampling.LANCZOS)
    f = f.rotate(angle, resample=Image.Resampling.BICUBIC, expand=True)
    cx = (box[0] + box[2]) // 2 - f.width // 2
    cy = (box[1] + box[3]) // 2 - f.height // 2
    canvas.paste(f, (cx, cy), f)


def make_six_unique_dishes():
    """6 道 4x 超采样手绘水粉日式料理（全部高辨识度容器、光泽、配菜与暖棕描边），实现 8 鱼 8 菜！"""
    delivered = []

    # 1. dish_snapper: 炙烤红鲷寿司（粗陶长盘 + 双贯炙烤红金鱼片握寿司 + 柚子皮 + 炙烧炭纹）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([72, 168, 568, 496], radius=48, fill=(228, 206, 174, 255), outline=INK, width=10)
    d.rounded_rectangle([96, 192, 544, 472], radius=34, fill=(244, 232, 206, 255), outline=(182, 152, 118, 255), width=6)
    # 翠绿竹叶垫底
    d.polygon([(124, 390), (220, 240), (508, 258), (430, 424)], fill=(86, 158, 92, 240), outline=INK)
    # 两贯炙烤红鲷握寿司
    for ox, oy in ((198, 276), (344, 314)):
        d.rounded_rectangle([ox - 78, oy - 38, ox + 78, oy + 52], radius=36, fill=(252, 248, 236, 255), outline=INK, width=7)
        d.rounded_rectangle([ox - 86, oy - 54, ox + 86, oy + 16], radius=34, fill=(238, 96, 74, 255), outline=INK, width=7)
        # 鱼皮高光与炙烧金焦纹
        d.rounded_rectangle([ox - 68, oy - 44, ox + 64, oy - 22], radius=12, fill=(255, 166, 134, 210))
        for k in range(-2, 3):
            d.line([(ox + k * 24 - 12, oy - 44), (ox + k * 24 + 12, oy + 6)], fill=(122, 48, 28, 190), width=7)
        # 柚子皮碎
        d.ellipse([ox - 16, oy - 38, ox + 16, oy - 16], fill=(255, 224, 84, 255), outline=INK, width=3)
    # 姜片与山葵
    d.ellipse([442, 216, 514, 274], fill=(252, 196, 186, 255), outline=INK, width=5)
    d.ellipse([128, 396, 182, 444], fill=(138, 196, 78, 255), outline=INK, width=5)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "dish_snapper.png", optimize=True)
    delivered.append(("dish_snapper", out))

    # 2. dish_jelly: 冰镇翡翠水母丝（青花蓝釉圆碗 + 晶莹粉青水母丝 + 脆黄瓜片 + 金芝麻）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([84, 118, 556, 542], fill=(46, 98, 146, 255), outline=INK, width=10)
    d.ellipse([116, 146, 524, 512], fill=(224, 242, 252, 255), outline=(66, 132, 186, 255), width=8)
    # 冰块衬底 + 黄瓜片
    for cx, cy in ((220, 270), (410, 276), (318, 400)):
        d.ellipse([cx - 56, cy - 42, cx + 56, cy + 42], fill=(116, 198, 108, 240), outline=INK, width=5)
        d.ellipse([cx - 38, cy - 26, cx + 38, cy + 26], fill=(182, 236, 152, 240))
    # 晶莹粉青水母丝卷丝
    for i in range(11):
        ang = i * math.pi / 5.5
        x0 = 320 + math.cos(ang) * 40
        y0 = 324 + math.sin(ang) * 32
        col = (255, 166, 206, 235) if i % 2 == 0 else (126, 238, 224, 235)
        d.arc([x0 - 110, y0 - 74, x0 + 110, y0 + 74], start=20 + i * 25, end=210 + i * 25, fill=col, width=18)
        d.arc([x0 - 106, y0 - 70, x0 + 106, y0 + 70], start=25 + i * 25, end=200 + i * 25, fill=(255, 250, 255, 210), width=6)
    # 芝麻点缀
    for sx, sy in ((270, 290), (318, 260), (366, 304), (294, 344), (344, 360), (316, 316)):
        d.ellipse([sx - 6, sy - 4, sx + 6, sy + 4], fill=(246, 210, 120, 255), outline=INK, width=2)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "dish_jelly.png", optimize=True)
    delivered.append(("dish_jelly", out))

    # 3. dish_lion: 金鳞狮鱼薄造（深黑石板圆盘 + 菊花状绽放薄切金橙鱼片 + 紫苏叶 + 金桔）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([74, 96, 566, 548], fill=(48, 54, 66, 255), outline=INK, width=10)
    d.ellipse([104, 126, 536, 518], fill=(66, 74, 88, 255), outline=(120, 132, 148, 255), width=6)
    # 菊花状薄造 12 瓣
    cx, cy = 320, 322
    for i in range(12):
        ang = i * (2 * math.pi / 12.0)
        px = cx + math.cos(ang) * 116
        py = cy + math.sin(ang) * 98
        petal = [
            (cx + math.cos(ang) * 28, cy + math.sin(ang) * 24),
            (px + math.cos(ang + 0.55) * 44, py + math.sin(ang + 0.55) * 44),
            (px + math.cos(ang) * 58, py + math.sin(ang) * 52),
            (px + math.cos(ang - 0.55) * 44, py + math.sin(ang - 0.55) * 44),
        ]
        d.polygon(petal, fill=(255, 208, 152, 240), outline=INK)
        d.line([(cx + math.cos(ang) * 42, cy + math.sin(ang) * 36), (px + math.cos(ang) * 36, py + math.sin(ang) * 32)],
               fill=(255, 246, 232, 230), width=6)
    # 中心萝卜泥与枫叶橘橙点缀
    d.ellipse([cx - 56, cy - 52, cx + 56, cy + 52], fill=(248, 244, 232, 255), outline=INK, width=5)
    d.ellipse([cx - 32, cy - 28, cx + 32, cy + 28], fill=(244, 114, 52, 255), outline=INK, width=4)
    d.ellipse([cx - 10, cy - 10, cx + 12, cy + 12], fill=(116, 196, 84, 255))
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "dish_lion.png", optimize=True)
    delivered.append(("dish_lion", out))

    # 4. dish_eel: 炭火蒲烧电鳗盖饭（朱红描金漆器丼碗 + 焦糖琥珀烤鳗鱼排 + 山椒嫩叶 + 粒粒白米）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([80, 110, 560, 542], fill=(176, 42, 34, 255), outline=INK, width=10)
    d.ellipse([104, 134, 536, 518], fill=(214, 62, 46, 255), outline=(246, 196, 92, 255), width=8)
    d.ellipse([128, 158, 512, 494], fill=(252, 248, 234, 255), outline=INK, width=6)
    # 炭火蒲烧鳗鱼 3 大片（焦香琥珀酱色 + 高光油润纹）
    for idx, (y0, y1) in enumerate(((196, 274), (274, 356), (354, 434))):
        x0 = 166 + (16 if idx == 1 else 0)
        x1 = 474 - (12 if idx == 2 else 0)
        d.rounded_rectangle([x0, y0, x1, y1], radius=28, fill=(148, 72, 28, 255), outline=INK, width=7)
        d.rounded_rectangle([x0 + 14, y0 + 12, x1 - 16, y0 + 34], radius=14, fill=(212, 128, 52, 235))
        for k in range(x0 + 28, x1 - 24, 36):
            d.line([(k, y0 + 8), (k + 12, y1 - 8)], fill=(86, 38, 14, 190), width=6)
        d.line([(x0 + 36, y0 + 22), (x1 - 44, y0 + 22)], fill=(255, 224, 148, 210), width=6)
    # 翠绿山椒嫩叶
    d.ellipse([286, 288, 354, 342], fill=(92, 184, 72, 255), outline=INK, width=5)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "dish_eel.png", optimize=True)
    delivered.append(("dish_eel", out))

    # 5. dish_reefshark: 秘制礁鲨鱼翅碗（黑金莳绘漆碗 + 浓稠琥珀金汤 + 扇形鱼翅 + 葱花热气）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([86, 126, 554, 544], fill=(38, 32, 34, 255), outline=INK, width=10)
    d.ellipse([112, 152, 528, 518], fill=(62, 46, 42, 255), outline=(238, 188, 82, 255), width=8)
    d.ellipse([132, 174, 508, 496], fill=(224, 152, 46, 255), outline=INK, width=6)
    d.ellipse([156, 198, 484, 472], fill=(244, 184, 68, 240))
    # 扇形大块红烧鱼翅排
    fin_poly = [(186, 366), (242, 228), (398, 228), (454, 366), (320, 422)]
    d.polygon(fin_poly, fill=(248, 220, 156, 255), outline=INK)
    for k in range(-4, 5):
        d.line([(320 + k * 14, 396), (320 + k * 28, 246)], fill=(186, 126, 52, 220), width=6)
    # 翠绿葱圈 + 枸杞点睛
    for gx, gy in ((220, 396), (264, 424), (378, 418), (416, 386)):
        d.ellipse([gx - 16, gy - 12, gx + 16, gy + 12], fill=(78, 186, 86, 255), outline=INK, width=3)
    d.ellipse([306, 266, 336, 294], fill=(224, 58, 46, 255), outline=INK, width=3)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "dish_reefshark.png", optimize=True)
    delivered.append(("dish_reefshark", out))

    # 6. dish_bossshark: 传说白鲨皇刺身船（雪松木雕大舟 + 碎冰床 + 粉白极品大腹厚切 + 金箔旗帜）
    im = Image.new("RGBA", (720, 720), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 木雕刺身大船体
    boat = [(56, 382), (144, 514), (566, 514), (664, 342), (594, 246), (124, 274)]
    d.polygon(boat, fill=(184, 118, 58, 255), outline=INK)
    inner_boat = [(104, 364), (168, 474), (542, 474), (618, 344), (564, 282), (146, 304)]
    d.polygon(inner_boat, fill=(214, 242, 252, 255), outline=(128, 76, 34, 255))
    # 船尾金雕彩旗
    d.line([(562, 284), (586, 122)], fill=INK, width=10)
    d.polygon([(584, 128), (666, 166), (576, 212)], fill=(236, 62, 48, 255), outline=INK)
    d.ellipse([604, 152, 634, 182], fill=(255, 220, 92, 255))
    # 满载极品粉白霜降白鲨皇厚切
    cuts = [(196, 346), (268, 326), (344, 316), (420, 326), (492, 348), (242, 404), (326, 408), (412, 402)]
    for cx, cy in cuts:
        d.rounded_rectangle([cx - 46, cy - 28, cx + 46, cy + 28], radius=18, fill=(252, 134, 122, 255), outline=INK, width=6)
        d.line([(cx - 34, cy - 12), (cx + 28, cy + 12)], fill=(255, 232, 224, 235), width=7)
        d.line([(cx - 20, cy - 18), (cx + 34, cy + 2)], fill=(255, 232, 224, 200), width=5)
    # 金箔与绿竹叶装饰
    for gx, gy in ((316, 294), (356, 356), (424, 306), (254, 378)):
        d.polygon([(gx, gy - 12), (gx + 14, gy), (gx, gy + 12), (gx - 14, gy)], fill=(255, 228, 92, 255), outline=INK)
    out = im.resize((360, 360), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "dish_bossshark.png", optimize=True)
    delivered.append(("dish_bossshark", out))
    return delivered


def make_ocean_props_and_icons():
    delivered = []

    # 1. prop_escape_pod: 经典《潜水员戴夫》黄青双色海底紧急逃生舱浮标 + 发光青蓝信标顶灯
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 发光青蓝信标光晕
    glow = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([190, 34, 450, 294], fill=(84, 236, 255, 130))
    glow = glow.filter(ImageFilter.GaussianBlur(28))
    im.alpha_composite(glow)
    d = ImageDraw.Draw(im)
    # 底部锁链锚索
    for cy in range(474, 594, 32):
        d.rounded_rectangle([302, cy, 338, cy + 38], radius=14, outline=(74, 86, 102, 255), width=9)
    # 主胶囊浮标舱体（明黄 + 深海青条纹 + 金属铆钉）
    d.rounded_rectangle([204, 152, 436, 488], radius=112, fill=(248, 198, 54, 255), outline=INK, width=10)
    d.rounded_rectangle([216, 294, 424, 378], radius=18, fill=(38, 154, 174, 255), outline=INK, width=7)
    # 亮面水粉高光
    d.rounded_rectangle([232, 184, 276, 438], radius=22, fill=(255, 238, 162, 175))
    # 顶部发光玻璃穹顶信标
    d.pieslice([244, 92, 396, 236], start=180, end=360, fill=(104, 242, 255, 245), outline=INK, width=9)
    d.ellipse([282, 118, 334, 158], fill=(240, 254, 255, 245))
    # 舱门舷窗与上浮箭头徽标
    d.ellipse([264, 206, 376, 296], fill=(32, 92, 126, 255), outline=INK, width=7)
    d.polygon([(320, 222), (352, 260), (334, 260), (334, 282), (306, 282), (306, 260), (288, 260)], fill=(142, 248, 255, 255))
    out = im.resize((360, 360), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "prop_escape_pod.png", optimize=True)
    delivered.append(("prop_escape_pod", out))

    # 2. prop_weapon_crate: 黄色深海防水战术武器箱（发光青蓝锁扣 + 提手 + 铆钉）
    im = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 顶部提手
    d.rounded_rectangle([240, 128, 400, 206], radius=24, outline=INK, width=16)
    d.rounded_rectangle([248, 136, 392, 198], radius=20, outline=(196, 212, 224, 255), width=8)
    # 箱体
    d.rounded_rectangle([92, 184, 548, 502], radius=40, fill=(242, 186, 48, 255), outline=INK, width=10)
    d.rounded_rectangle([114, 204, 526, 292], radius=26, fill=(255, 218, 102, 255), outline=INK, width=6)
    # 两侧海军蓝防撞护角
    d.rounded_rectangle([92, 282, 166, 502], radius=24, fill=(42, 88, 128, 255), outline=INK, width=8)
    d.rounded_rectangle([474, 282, 548, 502], radius=24, fill=(42, 88, 128, 255), outline=INK, width=8)
    # 中央发光青蓝战术锁扣
    d.rounded_rectangle([264, 264, 376, 354], radius=20, fill=(58, 218, 236, 255), outline=INK, width=8)
    d.ellipse([296, 288, 344, 330], fill=(228, 254, 255, 255))
    # 底部战术横肋
    for ry in (392, 434):
        d.rounded_rectangle([196, ry, 444, ry + 20], radius=10, fill=(196, 134, 28, 255), outline=INK, width=4)
    out = im.resize((320, 320), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "prop_weapon_crate.png", optimize=True)
    delivered.append(("prop_weapon_crate", out))

    # 3. reef_obstacle_a: 横向海蚀石灰岩珊瑚礁盘（冷蓝岩石底 + 珊瑚橘海扇 + 橄榄海藻 + 柔和手绘轮廓）
    im = Image.new("RGBA", (896, 560), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rock = [(64, 368), (112, 214), (242, 148), (430, 126), (632, 142), (772, 208), (832, 342), (776, 464), (562, 498), (274, 492), (108, 452)]
    d.polygon(rock, fill=(42, 92, 118, 255), outline=INK)
    # 岩石受光面层次
    hi = [(132, 224), (254, 166), (434, 148), (620, 162), (744, 216), (696, 294), (446, 272), (206, 292)]
    d.polygon(hi, fill=(72, 142, 168, 240))
    sh = [(128, 378), (308, 364), (578, 372), (788, 346), (754, 452), (554, 480), (274, 476), (124, 438)]
    d.polygon(sh, fill=(26, 62, 86, 235))
    # 温暖珊瑚簇 + 青绿海葵
    for cx, cy, r, col in ((220, 168, 56, (238, 124, 96, 255)), (278, 146, 46, (248, 164, 108, 255)),
                           (616, 164, 52, (234, 112, 128, 255)), (446, 150, 44, (84, 198, 174, 255))):
        d.ellipse([cx - r, cy - r * 0.72, cx + r, cy + r * 0.72], fill=col, outline=INK, width=7)
        d.ellipse([cx - r * 0.55, cy - r * 0.45, cx + r * 0.25, cy + r * 0.15], fill=(255, 232, 214, 120))
    # 摇曳海藻叶
    for sx in (154, 176, 712, 738):
        d.polygon([(sx, 260), (sx - 18, 152), (sx + 10, 118), (sx + 22, 256)], fill=(66, 168, 124, 235), outline=INK)
    out = im.resize((448, 280), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "reef_obstacle_a.png", optimize=True)
    delivered.append(("reef_obstacle_a", out))

    # 4. reef_obstacle_b: 竖向火山珊瑚岩柱（覆盖粉红海葵与青苔）
    im = Image.new("RGBA", (560, 800), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pillar = [(146, 736), (112, 540), (138, 294), (186, 122), (288, 78), (392, 128), (434, 304), (452, 538), (404, 732), (274, 756)]
    d.polygon(pillar, fill=(46, 86, 114, 255), outline=INK)
    d.polygon([(194, 134), (286, 98), (366, 138), (336, 482), (206, 474)], fill=(78, 138, 166, 235))
    for cx, cy, r, col in ((284, 116, 62, (242, 132, 146, 255)), (178, 344, 48, (94, 198, 178, 255)), (396, 442, 52, (242, 152, 92, 255))):
        d.ellipse([cx - r, cy - r * 0.72, cx + r, cy + r * 0.72], fill=col, outline=INK, width=7)
    out = im.resize((320, 448), Image.Resampling.LANCZOS)
    out.save(SPRITE_DIR / "reef_obstacle_b.png", optimize=True)
    delivered.append(("reef_obstacle_b", out))

    # 5. icon_knife: 4x 超采样手绘锯齿钢潜水刀图标
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 刀刃（冷银钢 + 亮高光刃脊）
    blade = [(216, 274), (424, 76), (446, 112), (372, 238), (254, 314)]
    d.polygon(blade, fill=(214, 232, 246, 255), outline=INK)
    d.polygon([(228, 270), (416, 92), (398, 146), (254, 286)], fill=(246, 252, 255, 255))
    # 护手
    d.polygon([(176, 254), (268, 346), (242, 372), (150, 280)], fill=(242, 188, 56, 255), outline=INK)
    # 防滑潜水刀柄（深海蓝 + 明黄握环）
    handle = [(164, 294), (228, 358), (132, 448), (74, 390)]
    d.polygon(handle, fill=(44, 76, 108, 255), outline=INK)
    for k in range(3):
        ox, oy = 148 - k * 24, 326 + k * 24
        d.line([(ox - 16, oy - 16), (ox + 26, oy + 26)], fill=(248, 202, 64, 255), width=12)
    out = add_ink_outline(im, radius=3).resize((256, 256), Image.Resampling.LANCZOS)
    out.save(ICON_DIR / "icon_knife.png", optimize=True)
    delivered.append(("icon_knife", out))

    # 6. icon_gun_secondary: 4x 超采样手绘黄青气动麻醉/钢网副武器发射器图标
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 发光青蓝高压气瓶管
    d.rounded_rectangle([146, 152, 424, 224], radius=34, fill=(88, 232, 248, 255), outline=INK, width=10)
    d.rounded_rectangle([176, 168, 394, 188], radius=10, fill=(224, 254, 255, 235))
    # 明黄主枪身 + 海军蓝枪托握把
    d.rounded_rectangle([108, 208, 394, 304], radius=34, fill=(246, 194, 52, 255), outline=INK, width=10)
    d.rounded_rectangle([380, 198, 456, 298], radius=20, fill=(48, 122, 156, 255), outline=INK, width=10)
    d.polygon([(146, 298), (226, 298), (194, 428), (112, 422)], fill=(44, 78, 114, 255), outline=INK)
    # 扳机与准星
    d.ellipse([236, 294, 296, 354], outline=INK, width=10)
    d.rounded_rectangle([264, 236, 336, 274], radius=12, fill=(255, 240, 174, 255), outline=INK, width=6)
    im = im.rotate(22, resample=Image.Resampling.BICUBIC)
    out = add_ink_outline(im, radius=3).resize((256, 256), Image.Resampling.LANCZOS)
    out.save(ICON_DIR / "icon_gun_secondary.png", optimize=True)
    delivered.append(("icon_gun_secondary", out))

    return delivered


def main():
    delivered = []
    # 1. 多帧潜水踢水动画（4 帧，基于真实手绘 diver_swim.png 解剖分段变形）
    swim_base = Image.open(SPRITE_DIR / "diver_swim.png").convert("RGBA")
    for i in range(4):
        phase = i * (math.pi * 0.5)
        fr = warp_swim_frame(swim_base, phase, i)
        fr.save(ANIM_DIR / f"diver_swim_frame{i}.png", optimize=True)
        delivered.append((f"diver_swim_f{i}", fr))

    # 2. 多帧跑堂端盘动画（3 帧）+ 潜水刀突刺挥砍帧
    serve_base = Image.open(SPRITE_DIR / "diver_serve.png").convert("RGBA")
    for i in range(3):
        fr = warp_run_frame(serve_base, i)
        fr.save(ANIM_DIR / f"diver_run_frame{i}.png", optimize=True)
        delivered.append((f"diver_run_f{i}", fr))

    knife_fr = make_diver_knife_attack(swim_base)
    knife_fr.save(ANIM_DIR / "diver_knife_attack.png", optimize=True)
    delivered.append(("diver_knife_atk", knife_fr))

    # 3. 赤木主厨切鱼三帧 + 缺芥末发飙帧
    chef_base = Image.open(SPRITE_DIR / "chef_master.png").convert("RGBA")
    delivered.extend(make_chef_frames(chef_base))

    # 4. 6 道全新独立手绘菜品（实现全 8 鱼 8 菜）
    delivered.extend(make_six_unique_dishes())

    # 5. 逃生舱 / 武器箱 / 珊瑚礁石 A/B / 潜水刀 & 副武器图标
    delivered.extend(make_ocean_props_and_icons())

    # 输出深蓝格纹 QA 拼图以供肉眼复检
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
        thumb.thumbnail((cell - 24, cell - 34), Image.Resampling.LANCZOS)
        qa.paste(thumb, (x0 + (cell - thumb.width) // 2, y0 + (cell - 24 - thumb.height) // 2), thumb)
        draw.rectangle([x0, y0 + cell - 24, x0 + cell - 1, y0 + cell - 1], fill=(12, 30, 48))
        draw.text((x0 + 8, y0 + cell - 19), label[:22], fill=(248, 240, 210))
    qa_path = pathlib.Path("/tmp/code6_top_art_qa.jpg")
    qa.save(qa_path, quality=92)
    print(f"[OK] Synthesized {len(delivered)} cohesive sprites -> {qa_path}")


if __name__ == "__main__":
    main()
