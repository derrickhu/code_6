#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) 业界顶级 4× 超采样 9-Slice「航海石青 × 和风雪松」UI 皮肤套件生成器。
严格遵循工作室 ui-craft-9slice-kit.md & luxury-9slice-pill-standard.md 标准：
- 全套 22 件商业级 9-Slice 皮肤，彻底消灭程序裸画平面矩形
- 60-30-10 明亮温润色温：暖羊皮/和纸奶油内页 + 立体石青/原木外框 + 3D 釉面大钮
- 同步生成深浅双底质检拼板 /tmp/code6_ui_kit_qa.jpg
"""
from __future__ import annotations
import math
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = pathlib.Path("/Users/huyi/dk_proj/code_6")
OUT = ROOT / "Assets" / "Resources" / "Art" / "UI"
OUT.mkdir(parents=True, exist_ok=True)
SS = 4


def rgb(h: str) -> np.ndarray:
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32)


def blend(dst: np.ndarray, col: np.ndarray, mask: np.ndarray) -> np.ndarray:
    m = np.clip(mask, 0.0, 1.0)[:, :, None]
    return dst * (1.0 - m) + col * m


def sdf_rrect(x, y, cx, cy, hw, hh, r):
    dx = np.abs(x - cx) - (hw - r)
    dy = np.abs(y - cy) - (hh - r)
    return np.hypot(np.maximum(dx, 0.0), np.maximum(dy, 0.0)) + np.minimum(np.maximum(dx, dy), 0.0) - r


def sdf_circle(x, y, cx, cy, r):
    return np.hypot(x - cx, y - cy) - r


def sdf_octagon(x, y, cx, cy, radius, round_r):
    ax, ay = np.abs(x - cx), np.abs(y - cy)
    k = 0.70710678
    ri = radius - round_r
    d1, d2, d3 = ax - ri, ay - ri, (ax + ay) * k - ri
    m = np.maximum(np.maximum(d1, d2), d3)
    p1, p2, p3 = np.maximum(d1, 0.0), np.maximum(d2, 0.0), np.maximum(d3, 0.0)
    out = np.maximum(np.hypot(p1, p2) * 0.55 + p3 * 0.45, m)
    return np.where(m <= 0.0, m, out) - round_r


def finalize_with_shadow(col, alpha, bw, bh, shadow_alpha=0.28, shadow_dy=3, shadow_blur=4.0, shadow_rgb=(12, 22, 34)):
    h, w = alpha.shape
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, :3] = np.clip(np.round(col), 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.clip(np.round(np.clip(alpha, 0.0, 1.0) * 255.0), 0, 255).astype(np.uint8)
    body = Image.fromarray(rgba, "RGBA").resize((bw, bh), Image.Resampling.LANCZOS)
    if shadow_alpha <= 0:
        return body
    sh_a = Image.fromarray(rgba[:, :, 3], "L").resize((bw, bh), Image.Resampling.LANCZOS)
    sh_blur = sh_a.filter(ImageFilter.GaussianBlur(radius=shadow_blur))
    sh_np = np.array(sh_blur, dtype=np.float32) * shadow_alpha
    cnp = np.zeros((bh, bw, 4), dtype=np.uint8)
    cnp[:, :, 0], cnp[:, :, 1], cnp[:, :, 2] = shadow_rgb
    if shadow_dy > 0:
        cnp[shadow_dy:, :, 3] = np.clip(np.round(sh_np[:-shadow_dy, :]), 0, 255).astype(np.uint8)
    else:
        cnp[:, :, 3] = np.clip(np.round(sh_np), 0, 255).astype(np.uint8)
    canvas = Image.fromarray(cnp, "RGBA")
    canvas.alpha_composite(body, (0, 0))
    return canvas


def make_double_panel(stroke_hex, lip_hex, out_top_hex, out_bot_hex, hi_hex,
                      paper_top_hex, paper_bot_hex, inner_rim_hex, deco_hex, dot_hex):
    """384x448 (9-slice 70,70,70,70) 顶级双层外框 + 温润奶油和纸内页。"""
    bw, bh = 384, 448
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5 - 3.0 * SS
    hw, hh, r_out = (bw * 0.5 - 6.0) * SS, (bh * 0.5 - 9.0) * SS, 34.0 * SS
    d_face = sdf_rrect(x, y, cx, cy, hw, hh, r_out)
    d_lip = sdf_rrect(x, y - 7.0 * SS, cx, cy, hw, hh, r_out)
    d_union = np.minimum(d_face, d_lip)
    a_main = np.clip(0.5 - d_union, 0.0, 1.0)
    st = 2.8 * SS

    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb(stroke_hex)[None, None, :], a_main)
    col = blend(col, rgb(lip_hex)[None, None, :], np.clip(0.5 - (d_lip + st), 0.0, 1.0))

    yn = np.clip((y - (cy - hh)) / max(1.0, 2.0 * hh), 0.0, 1.0)
    ot, ob = rgb(out_top_hex), rgb(out_bot_hex)
    outer_grad = ot[None, None, :] * (1.0 - yn[:, :, None]) + ob[None, None, :] * yn[:, :, None]
    d_out_in = d_face + st
    d_dn = np.roll(d_out_in, int(round(2.6 * SS)), axis=0)
    d_dn[:int(round(2.6 * SS)), :] = 1e9
    top_hi = np.clip(0.5 - d_out_in, 0.0, 1.0) * np.clip(d_dn + 0.5, 0.0, 1.0) * np.clip(1.0 - yn * 3.0, 0.0, 1.0)
    outer_grad = blend(outer_grad, rgb(hi_hex)[None, None, :], top_hi * 0.82)
    col = blend(col, outer_grad, np.clip(0.5 - d_out_in, 0.0, 1.0))

    in_px, in_pt, in_pb = 14.0 * SS, 16.0 * SS, 14.0 * SS
    in_cy = cy + (in_pt - in_pb) * 0.5
    in_hw, in_hh, r_in = hw - in_px, hh - (in_pt + in_pb) * 0.5, 22.0 * SS
    d_paper = sdf_rrect(x, y, cx, in_cy, in_hw, in_hh, r_in)
    col = blend(col, rgb(inner_rim_hex)[None, None, :], np.clip(0.5 - (d_paper - 2.2 * SS), 0.0, 1.0))
    col = blend(col, rgb("FFFDF9")[None, None, :], np.clip(0.5 - d_paper, 0.0, 1.0))
    yp = np.clip((y - (in_cy - in_hh)) / max(1.0, 2.0 * in_hh), 0.0, 1.0)
    pt, pb = rgb(paper_top_hex), rgb(paper_bot_hex)
    paper_fill = pt[None, None, :] * (1.0 - yp[:, :, None]) + pb[None, None, :] * yp[:, :, None]
    col = blend(col, paper_fill, np.clip(0.5 - (d_paper + 2.4 * SS), 0.0, 1.0))

    # 四角精细装饰内线与菱珠（严格在 70px 保护角内）
    d_deco = sdf_rrect(x, y, cx, in_cy, in_hw - 7.5 * SS, in_hh - 7.5 * SS, 15.0 * SS)
    deco_line = np.clip(1.0 - np.abs(d_deco) / (1.05 * SS), 0.0, 1.0) * 0.55
    col = blend(col, rgb(deco_hex)[None, None, :], deco_line * np.clip(0.5 - d_paper, 0.0, 1.0))
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            px = cx + sx * (in_hw - 17.0 * SS)
            py = in_cy + sy * (in_hh - 17.0 * SS)
            dd = (np.abs(x - px) + np.abs(y - py)) - 4.0 * SS
            col = blend(col, rgb(dot_hex)[None, None, :], np.clip(0.5 - dd, 0.0, 1.0) * 0.78)

    return finalize_with_shadow(col, a_main, bw, bh, 0.30, 3, 4.2)


def make_ribbon_banner(stroke_hex, tail_hex, body_top_hex, body_bot_hex, lip_hex, rim_hex):
    """640x136 (9-slice 152,0,152,0) 立体双折耳燕尾标题横幅。"""
    bw, bh = 640, 136
    w, h = bw * SS, bh * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    def c(hx, a=255):
        v = rgb(hx)
        return (int(v[0]), int(v[1]), int(v[2]), a)

    # 左右折耳燕尾（落在 x < 146 与 x > 494 内）
    lw = 3 * SS
    left_tail = [(22 * SS, 34 * SS), (138 * SS, 34 * SS), (138 * SS, 114 * SS),
                 (22 * SS, 114 * SS), (54 * SS, 74 * SS)]
    right_tail = [(w - 22 * SS, 34 * SS), (w - 138 * SS, 34 * SS), (w - 138 * SS, 114 * SS),
                  (w - 22 * SS, 114 * SS), (w - 54 * SS, 74 * SS)]
    for poly in (left_tail, right_tail):
        d.polygon(poly, fill=c(tail_hex), outline=c(stroke_hex), width=lw)

    # 折耳暗部三角折影
    d.polygon([(112 * SS, 102 * SS), (144 * SS, 102 * SS), (144 * SS, 120 * SS)], fill=c(stroke_hex))
    d.polygon([(w - 112 * SS, 102 * SS), (w - 144 * SS, 102 * SS), (w - 144 * SS, 120 * SS)], fill=c(stroke_hex))

    # 主牌匾（x = 96..544，水平完全均匀支持任意 9-slice 拉伸！）
    bx0, by0, bx1, by1 = 96 * SS, 14 * SS, w - 96 * SS, 108 * SS
    rad = 22 * SS
    # 外描边 + 厚底沿
    d.rounded_rectangle([bx0 - 3 * SS, by0 - 3 * SS, bx1 + 3 * SS, by1 + 9 * SS], radius=rad + 3 * SS, fill=c(stroke_hex))
    d.rounded_rectangle([bx0, by0 + 6 * SS, bx1, by1 + 6 * SS], radius=rad, fill=c(lip_hex))

    # 渐变主面
    bh_in = by1 - by0
    grad = Image.new("RGBA", (1, bh_in))
    gpx = grad.load()
    ct, cb = rgb(body_top_hex), rgb(body_bot_hex)
    for yy in range(bh_in):
        t = yy / max(1, bh_in - 1)
        vv = ct * (1 - t) + cb * t
        gpx[0, yy] = (int(vv[0]), int(vv[1]), int(vv[2]), 255)
    grad_full = grad.resize((bx1 - bx0, bh_in), Image.Resampling.NEAREST)
    mask = Image.new("L", (bx1 - bx0, bh_in), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, bx1 - bx0 - 1, bh_in - 1], radius=rad, fill=255)
    im.paste(grad_full, (bx0, by0), mask)

    # 顶部柔清漆光泽 + 内细金线 + 肩部小菱珠（在 152px 保护角内）
    ov = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.rounded_rectangle([bx0 + 6 * SS, by0 + 4 * SS, bx1 - 6 * SS, by0 + int(bh_in * 0.42)],
                         radius=rad - 4 * SS, fill=(255, 252, 236, 52))
    od.rounded_rectangle([bx0 + 7 * SS, by0 + 7 * SS, bx1 - 7 * SS, by1 - 7 * SS],
                         radius=rad - 6 * SS, outline=c(rim_hex, 210), width=2 * SS)
    for cx_dot in (122 * SS, w - 122 * SS):
        cy_dot = (by0 + by1) // 2
        od.polygon([(cx_dot, cy_dot - 7 * SS), (cx_dot + 7 * SS, cy_dot),
                    (cx_dot, cy_dot + 7 * SS), (cx_dot - 7 * SS, cy_dot)], fill=c(rim_hex, 240))
    im = Image.alpha_composite(im, ov)
    return im.resize((bw, bh), Image.Resampling.LANCZOS)


def make_3d_button(stroke_hex, lip_hex, top_hex, mid_hex, bot_hex, rim_hex, gloss=0.34, bw=240, bh=112, rad=26.0):
    """240x112 (9-slice 44,44,44,48) 立体 3D 釉面大钮（水平均匀拉伸零接缝）。"""
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5 - 4.5 * SS
    hw, hh = (bw * 0.5 - 6.0) * SS, (bh * 0.5 - 10.0) * SS
    r = rad * SS
    d_face = sdf_rrect(x, y, cx, cy, hw, hh, r)
    d_lip = sdf_rrect(x, y - 8.0 * SS, cx, cy, hw, hh, r)
    d_union = np.minimum(d_face, d_lip)
    a_main = np.clip(0.5 - d_union, 0.0, 1.0)
    st = 3.0 * SS

    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb(stroke_hex)[None, None, :], a_main)
    col = blend(col, rgb(lip_hex)[None, None, :], np.clip(0.5 - (d_lip + st), 0.0, 1.0))

    yn = np.clip((y - (cy - hh)) / max(1.0, 2.0 * hh), 0.0, 1.0)
    c0, c1, c2 = rgb(top_hex), rgb(mid_hex), rgb(bot_hex)
    face = np.where(yn[:, :, None] < 0.52,
                    c0[None, None, :] * (1.0 - yn[:, :, None] / 0.52) + c1[None, None, :] * (yn[:, :, None] / 0.52),
                    c1[None, None, :] * (1.0 - (yn[:, :, None] - 0.52) / 0.48) + c2[None, None, :] * ((yn[:, :, None] - 0.52) / 0.48))
    d_in = d_face + st
    col = blend(col, face, np.clip(0.5 - d_in, 0.0, 1.0))

    # 上半段水平清漆高光（拉伸零接缝）
    gloss_band = np.clip(0.5 - (d_face + st + 2.5 * SS), 0.0, 1.0) * np.clip(1.0 - yn / 0.46, 0.0, 1.0)
    col = blend(col, rgb("FFFDF4")[None, None, :], gloss_band * gloss)

    # 内亮描边
    d_rim = d_face + st + 3.2 * SS
    rim_m = np.clip(1.0 - np.abs(d_rim) / (1.3 * SS), 0.0, 1.0) * 0.72
    col = blend(col, rgb(rim_hex)[None, None, :], rim_m)

    return finalize_with_shadow(col, a_main, bw, bh, 0.28, 3, 3.6)


def make_card(stroke_hex, lip_hex, top_hex, bot_hex, inner_hex, bw=288, bh=156, rad=22.0, inset=False):
    """288x156 (9-slice 44,44,44,48) 温润奶油列表卡 / 鎏金卡 / 内凹暖米槽。"""
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx = (w - 1) * 0.5
    cy = (h - 1) * 0.5 - (0.0 if inset else 2.5 * SS)
    hw, hh = (bw * 0.5 - 5.0) * SS, (bh * 0.5 - (5.0 if inset else 7.5)) * SS
    r = rad * SS
    d_face = sdf_rrect(x, y, cx, cy, hw, hh, r)
    d_lip = d_face if inset else sdf_rrect(x, y - 5.0 * SS, cx, cy, hw, hh, r)
    d_union = np.minimum(d_face, d_lip)
    a_main = np.clip(0.5 - d_union, 0.0, 1.0)
    st = 2.2 * SS

    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb(stroke_hex)[None, None, :], a_main)
    if not inset:
        col = blend(col, rgb(lip_hex)[None, None, :], np.clip(0.5 - (d_lip + st), 0.0, 1.0))

    yn = np.clip((y - (cy - hh)) / max(1.0, 2.0 * hh), 0.0, 1.0)
    ct, cb = rgb(top_hex), rgb(bot_hex)
    fill = ct[None, None, :] * (1.0 - yn[:, :, None]) + cb[None, None, :] * yn[:, :, None]
    col = blend(col, fill, np.clip(0.5 - (d_face + st), 0.0, 1.0))

    if inset:
        # 顶部轻微暖内阴影
        top_sh = np.clip(0.5 - (d_face + st), 0.0, 1.0) * np.clip(1.0 - yn * 4.5, 0.0, 1.0) * 0.16
        col = blend(col, rgb("6E583E")[None, None, :], top_sh)
    else:
        d_rim = d_face + st + 3.0 * SS
        col = blend(col, rgb(inner_hex)[None, None, :], np.clip(1.0 - np.abs(d_rim) / (1.0 * SS), 0.0, 1.0) * 0.65)

    return finalize_with_shadow(col, a_main, bw, bh, 0.0 if inset else 0.18, 2, 2.6, (44, 30, 18))


def make_close_octagon():
    """112x112 珊瑚朱红立体八角关闭勋章 + 粗圆白 X。"""
    bw, bh = 112, 112
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5 - 2.5 * SS
    rad, rr = 46.0 * SS, 11.0 * SS
    d_face = sdf_octagon(x, y, cx, cy, rad, rr)
    d_lip = sdf_octagon(x, y - 5.5 * SS, cx, cy, rad, rr)
    d_union = np.minimum(d_face, d_lip)
    a_main = np.clip(0.5 - d_union, 0.0, 1.0)
    st = 3.0 * SS

    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb("521614")[None, None, :], a_main)
    col = blend(col, rgb("9E2622")[None, None, :], np.clip(0.5 - (d_lip + st), 0.0, 1.0))
    yn = np.clip((y - (cy - rad)) / (2.0 * rad), 0.0, 1.0)
    fill = rgb("F45B4E")[None, None, :] * (1.0 - yn[:, :, None]) + rgb("CE322B")[None, None, :] * yn[:, :, None]
    col = blend(col, fill, np.clip(0.5 - (d_face + st), 0.0, 1.0))
    col = blend(col, rgb("FFE8E4")[None, None, :], np.clip(0.5 - (d_face + st + 3 * SS), 0.0, 1.0) * np.clip(1.0 - yn * 2.4, 0.0, 1.0) * 0.34)

    # 居中粗白圆角 X
    arm = 16.5 * SS
    th = 5.4 * SS
    # 两条对角线段 SDF
    def seg(ax, ay, bx, by):
        vx, vy = bx - ax, by - ay
        t = np.clip(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy), 0.0, 1.0)
        return np.hypot(x - (ax + t * vx), y - (ay + t * vy))
    dx1 = seg(cx - arm, cy - arm, cx + arm, cy + arm)
    dx2 = seg(cx + arm, cy - arm, cx - arm, cy + arm)
    dx_x = np.minimum(dx1, dx2) - th
    dx_sh = np.minimum(seg(cx - arm, cy - arm + 3 * SS, cx + arm, cy + arm + 3 * SS),
                       seg(cx + arm, cy - arm + 3 * SS, cx - arm, cy + arm + 3 * SS)) - th
    col = blend(col, rgb("7D1B18")[None, None, :], np.clip(0.5 - dx_sh, 0.0, 1.0) * 0.72)
    col = blend(col, rgb("FFFDF8")[None, None, :], np.clip(0.5 - dx_x, 0.0, 1.0))

    return finalize_with_shadow(col, a_main, bw, bh, 0.32, 3, 3.2)


def make_dive_housing():
    """440x188 (9-slice 60,40,60,40) 潜水员戴夫风格斜角深海潜水电脑外壳。"""
    bw, bh = 440, 188
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5
    hw, hh = (bw * 0.5 - 6.0) * SS, (bh * 0.5 - 6.0) * SS
    d_base = sdf_rrect(x, y, cx, cy, hw, hh, 30.0 * SS)
    # 右上切角营造战术潜水表质感
    d_cut = ((x - (w - 58 * SS)) + -(y - 6 * SS)) * 0.7071 - 14 * SS
    d_shape = np.maximum(d_base, d_cut)
    a_main = np.clip(0.5 - d_shape, 0.0, 1.0)

    col = np.zeros((h, w, 3), dtype=np.float32)
    # 外深蓝黑边 + 亮青细边框
    col = blend(col, rgb("081826")[None, None, :], a_main)
    col = blend(col, rgb("4AD4F5")[None, None, :], np.clip(0.5 - (d_shape + 2.4 * SS), 0.0, 1.0))
    yn = np.clip(y / h, 0.0, 1.0)
    bg = rgb("13324D")[None, None, :] * (1.0 - yn[:, :, None]) + rgb("091A2B")[None, None, :] * yn[:, :, None]
    col = blend(col, bg, np.clip(0.5 - (d_shape + 5.2 * SS), 0.0, 1.0))
    # 顶部细微玻璃反光
    col = blend(col, rgb("8BE8FF")[None, None, :], np.clip(0.5 - (d_shape + 7 * SS), 0.0, 1.0) * np.clip(1.0 - yn * 3.2, 0.0, 1.0) * 0.16)
    return finalize_with_shadow(col, a_main * 0.94, bw, bh, 0.34, 3, 4.0)


def make_o2_bezel():
    """180x180 金属潜水表盘外圈（带刻度与玻璃微光）。"""
    bw, bh = 180, 180
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5
    dist = np.hypot(x - cx, y - cy)
    r_out = 84.0 * SS
    r_in = 70.0 * SS
    a_main = np.clip(0.5 - (dist - r_out), 0.0, 1.0)

    col = np.zeros((h, w, 3), dtype=np.float32)
    yn = np.clip((y - (cy - r_out)) / (2 * r_out), 0.0, 1.0)
    col = blend(col, rgb("091622")[None, None, :], a_main)
    metal = rgb("7CA6C4")[None, None, :] * (1.0 - yn[:, :, None]) + rgb("2D4B63")[None, None, :] * yn[:, :, None]
    col = blend(col, metal, np.clip(0.5 - (dist - (r_out - 3 * SS)), 0.0, 1.0))
    col = blend(col, rgb("0A1D2E")[None, None, :], np.clip(0.5 - (dist - r_in), 0.0, 1.0))

    # 表圈 12 刻度
    ang = np.arctan2(y - cy, x - cx)
    tick_band = (dist >= r_in + 2.5 * SS) & (dist <= r_out - 5 * SS)
    for k in range(12):
        ta = k * (2 * math.pi / 12.0)
        da = np.abs(np.arctan2(np.sin(ang - ta), np.cos(ang - ta)))
        m = tick_band & (da < 0.032)
        col[m] = rgb("DCEFF9")

    return finalize_with_shadow(col, a_main, bw, bh, 0.30, 2, 3.0)


def make_avatar_ring():
    """140x140 航海黄铜圆环头像框（无齿轮！纯净高质感）。"""
    bw, bh = 140, 140
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5
    dist = np.hypot(x - cx, y - cy)
    r_out, r_in = 65.0 * SS, 54.0 * SS
    ring = np.clip(0.5 - (dist - r_out), 0.0, 1.0) * np.clip(0.5 - (r_in - dist), 0.0, 1.0)

    yn = np.clip((y - (cy - r_out)) / (2 * r_out), 0.0, 1.0)
    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb("42290E")[None, None, :], ring)
    gold = rgb("FFE38E")[None, None, :] * (1.0 - yn[:, :, None]) + rgb("C48329")[None, None, :] * yn[:, :, None]
    inner_ring = np.clip(0.5 - (dist - (r_out - 2.6 * SS)), 0.0, 1.0) * np.clip(0.5 - ((r_in + 2.2 * SS) - dist), 0.0, 1.0)
    col = blend(col, gold, inner_ring)
    return finalize_with_shadow(col, ring, bw, bh, 0.30, 2, 2.5)


def make_cloud_bubble():
    """220x200 温润奶油手绘点单气泡（带底部小圆尾尖，零硬方角）。"""
    bw, bh = 220, 200
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, 86.0 * SS
    d_body = sdf_rrect(x, y, cx, cy, 96.0 * SS, 74.0 * SS, 44.0 * SS)
    # 下方可爱小圆尾
    d_tail = sdf_circle(x, y, cx, 168.0 * SS, 14.0 * SS)
    d_dot = sdf_circle(x, y, cx, 188.0 * SS, 6.5 * SS)
    d_all = np.minimum(np.minimum(d_body, d_tail), d_dot)
    a_main = np.clip(0.5 - d_all, 0.0, 1.0)
    st = 3.2 * SS

    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb("6E4B32")[None, None, :], a_main)
    yn = np.clip(y / (170 * SS), 0.0, 1.0)
    fill = rgb("FFFDF7")[None, None, :] * (1.0 - yn[:, :, None]) + rgb("F8EFE0")[None, None, :] * yn[:, :, None]
    col = blend(col, fill, np.clip(0.5 - (d_all + st), 0.0, 1.0))
    return finalize_with_shadow(col, a_main, bw, bh, 0.24, 3, 3.0, (42, 26, 16))


def make_bar(stroke_hex, top_hex, bot_hex, bh=34, is_track=False):
    """256x34 (9-slice 18,0,18,0) 亮泽胶囊进度槽/填充条。"""
    bw = 256
    w, h = bw * SS, bh * SS
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5
    hw, hh = (bw * 0.5 - 2.0) * SS, (bh * 0.5 - 2.0) * SS
    r = hh
    d = sdf_rrect(x, y, cx, cy, hw, hh, r)
    a = np.clip(0.5 - d, 0.0, 1.0)
    st = 2.0 * SS
    col = np.zeros((h, w, 3), dtype=np.float32)
    col = blend(col, rgb(stroke_hex)[None, None, :], a)
    yn = np.clip((y - (cy - hh)) / max(1.0, 2.0 * hh), 0.0, 1.0)
    fill = rgb(top_hex)[None, None, :] * (1.0 - yn[:, :, None]) + rgb(bot_hex)[None, None, :] * yn[:, :, None]
    col = blend(col, fill, np.clip(0.5 - (d + st), 0.0, 1.0))
    if not is_track:
        col = blend(col, rgb("FFFFFF")[None, None, :], np.clip(0.5 - (d + st + 1.5 * SS), 0.0, 1.0) * np.clip(1.0 - yn * 2.2, 0.0, 1.0) * 0.36)
    return finalize_with_shadow(col, a, bw, bh, 0.0)


def make_wood_sign():
    """320x96 (9-slice 40,20,40,20) 和风原木菜牌/顶条。"""
    return make_card("3D2212", "4E2C16", "734424", "593218", "B6824C", bw=320, bh=96, rad=16.0, inset=False)


def main():
    assets = {
        # 1. 双层主弹窗框（航海石青 + 和风原木）
        "ui_panel_maritime": make_double_panel("1E354A", "33516B", "658CA6", "466A86", "9AC0D9", "FDF9F1", "F4ECE0", "35546E", "D9C39A", "DFBE82"),
        "ui_panel_izakaya":  make_double_panel("3A1F0E", "5B3318", "9E6234", "784621", "CFA06C", "FEF9EE", "F4E9D6", "6B3E1E", "D8B884", "E5BE74"),
        # 2. 双折耳燕尾标题横幅
        "ui_banner_ocean":   make_ribbon_banner("193247", "2C5574", "3A89B8", "22638E", "1A4B6C", "CBEFFF"),
        "ui_banner_warm":    make_ribbon_banner("4A250B", "A85717", "F4B23E", "D87E1E", "9C520E", "FFF1BE"),
        "ui_banner_crimson": make_ribbon_banner("4C1414", "8C2222", "DF4A42", "B52924", "7E1916", "FFD2C8"),
        # 3. 4x 3D 釉面大钮
        "ui_btn_ocean":      make_3d_button("12324A", "14597E", "33B6E0", "1993C4", "1177A6", "A6EEFF", 0.34),
        "ui_btn_amber":      make_3d_button("4C2308", "A84F0F", "FFB944", "F08C20", "D86D14", "FFF1B8", 0.36),
        "ui_btn_jade":       make_3d_button("103A29", "166847", "3FD08B", "22AE6D", "178E56", "B8FFE0", 0.32),
        "ui_btn_coral":      make_3d_button("4E1816", "9E2B24", "F26956", "DA4538", "BE3026", "FFD6CC", 0.30),
        # 4. 列表卡与内凹槽
        "ui_card_cream":     make_card("8C7154", "D6C4A8", "FFFDF8", "F5ECDC", "FFFFFF", inset=False),
        "ui_card_gold":      make_card("8A5B18", "CFA048", "FFF7DC", "FBE5A8", "FFFDF0", inset=False),
        "ui_card_inset":     make_card("C8B99F", "C8B99F", "EAE0CE", "EFE6D6", "EAE0CE", inset=True),
        # 5. 专属航海/和风控件
        "ui_btn_close":      make_close_octagon(),
        "ui_dive_housing":   make_dive_housing(),
        "ui_o2_bezel":       make_o2_bezel(),
        "ui_avatar_ring":    make_avatar_ring(),
        "ui_cloud_bubble":   make_cloud_bubble(),
        "ui_wood_sign":      make_wood_sign(),
        # 6. 胶囊进度条组
        "ui_bar_track":      make_bar("172838", "182B3C", "223A50", bh=36, is_track=True),
        "ui_bar_fill_cyan":  make_bar("0E4A66", "4CE8FF", "16A8D8", bh=30, is_track=False),
        "ui_bar_fill_green": make_bar("154E28", "68E874", "28B24B", bh=30, is_track=False),
        "ui_bar_fill_gold":  make_bar("6B3E0A", "FFE064", "E5951A", bh=30, is_track=False),
        "ui_bar_fill_magenta": make_bar("48145C", "D96BFF", "9C34D8", bh=28, is_track=False),
    }

    total_kb = 0
    for name, im in assets.items():
        p = OUT / f"{name}.png"
        im.save(p, optimize=True)
        kb = p.stat().st_size / 1024.0
        total_kb += kb
        print(f"  [UI] {name}.png ({im.size[0]}x{im.size[1]}, {kb:.1f} KB)")

    # 生成双底质检拼板
    cols = 4
    rows = math.ceil(len(assets) / cols)
    cw, ch = 260, 160
    qa = Image.new("RGB", (cols * cw + 20, rows * ch + 20), (30, 44, 56))
    dr = ImageDraw.Draw(qa)
    for idx, (name, im) in enumerate(assets.items()):
        r, c = divmod(idx, cols)
        x0, y0 = 10 + c * cw, 10 + r * ch
        bg = (46, 68, 86) if (r + c) % 2 == 0 else (218, 208, 192)
        dr.rectangle([x0 + 4, y0 + 4, x0 + cw - 6, y0 + ch - 24], fill=bg)
        thumb = im.copy()
        thumb.thumbnail((cw - 24, ch - 40), Image.Resampling.LANCZOS)
        tx = x0 + (cw - thumb.size[0]) // 2
        ty = y0 + 6 + (ch - 34 - thumb.size[1]) // 2
        qa.paste(thumb, (tx, ty), thumb)
        dr.text((x0 + 10, y0 + ch - 20), name, fill=(240, 240, 232))
    qa.save("/tmp/code6_ui_kit_qa.jpg", quality=92)
    print(f"[DONE] {len(assets)} 4x 9-slice UI skins saved ({total_kb:.1f} KB total) -> /tmp/code6_ui_kit_qa.jpg")


if __name__ == "__main__":
    main()
