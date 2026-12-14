#!/usr/bin/env python3
"""
Slice all 8 Nano Banana volumetric 2.5D sprite sheets with valley-aware splitting,
remove backgrounds via studio rembg (birefnet-general, CPU, --alpha-cutoff 12),
trim preserving exact natural aspect ratio with safe transparent padding (zero edge-clip),
install into Assets/Resources/Art/, rebuild right-kitchen-only ui_counter_lip.png,
and generate a dark-slate QA contact sheet + automated edge-clip audit.
"""
import os
import shutil
import subprocess
import sys
from PIL import Image, ImageDraw, ImageFilter

ART_SRC_DIR = "/Users/huyi/.gemini/antigravity/brain/b5e61258-b8bb-4c57-b970-bc98d2323c27"
PROJ_ART_DIR = "/Users/huyi/dk_proj/code_6/Assets/Resources/Art"
REMBG_SCRIPT = "/Users/huyi/.gemini/config/plugins/game-skills/skills/remove-background/scripts/rembg_batch.py"

RAW_DIR = "/tmp/code6_nano_raw"
MATTED_DIR = "/tmp/code6_nano_matted"
QA_SHEET_PATH = "/tmp/code6_aaa_matted_dark_qa.jpg"

# (filename, cols, rows, cell_mapping[(row, col)] = (output_key, max_dim, extra_copies))
SHEETS = [
    (
        "hero_diver_4frames_v3_1797265883958.jpg",
        2, 2,
        {
            (0, 0): ("Anim/diver_swim_frame0.png", 512, ["Sprites/diver_swim.png"]),
            (0, 1): ("Anim/diver_swim_frame1.png", 512, []),
            (1, 0): ("Anim/diver_swim_frame2.png", 512, []),
            (1, 1): ("Anim/diver_knife_attack.png", 512, []),
        },
    ),
    (
        "uncle_ahai_waiter_4frames_v2_1797266001126.jpg",
        2, 2,
        {
            (0, 0): ("Anim/diver_run_frame0.png", 512, ["Sprites/diver_serve.png"]),
            (0, 1): ("Anim/diver_run_frame1.png", 512, []),
            (1, 0): ("Anim/diver_run_frame2.png", 512, []),
            (1, 1): ("UI/Icons/icon_avatar_ahai.png", 256, []),
        },
    ),
    (
        "chef_akagi_4frames_v3_1797266050752.jpg",
        2, 2,
        {
            (0, 0): ("Anim/chef_chop_frame0.png", 512, ["Sprites/chef_master.png"]),
            (0, 1): ("Anim/chef_chop_frame1.png", 512, []),
            (1, 0): ("Anim/chef_chop_frame2.png", 512, []),
            (1, 1): ("Anim/chef_angry_idle.png", 512, []),
        },
    ),
    (
        "japanese_seafood_dishes_grid_1797265984017.jpg",
        3, 2,
        {
            (0, 0): ("Sprites/dish_bossshark.png", 384, []),
            (0, 1): ("Sprites/dish_eel.png", 384, []),
            (0, 2): ("Sprites/dish_jelly.png", 384, []),
            (1, 0): ("Sprites/dish_lion.png", 384, []),
            (1, 1): ("Sprites/dish_reefshark.png", 384, []),
            (1, 2): ("Sprites/dish_snapper.png", 384, []),
        },
    ),
    (
        "underwater_assets_grid_3x2_fixed_1797265998007.jpg",
        3, 2,
        {
            (0, 0): ("Sprites/fish_boss_shark.png", 512, []),
            (0, 1): ("Sprites/fish_eel.png", 448, []),
            (0, 2): ("Sprites/prop_weapon_crate.png", 384, []),
            (1, 0): ("Sprites/prop_ingredient_box.png", 384, []),
            (1, 1): ("Sprites/prop_ammo_box.png", 384, []),
            (1, 2): ("Sprites/prop_escape_pod.png", 448, []),
        },
    ),
    (
        "underwater_assets_2x2_1797266057216.jpg",
        2, 2,
        {
            (0, 0): ("Sprites/prop_kelp.png", 448, []),
            (0, 1): ("Sprites/harpoon_spearhead.png", 320, []),
            (1, 0): ("Sprites/reef_obstacle_a.png", 448, []),
            (1, 1): ("Sprites/reef_obstacle_b.png", 448, []),
        },
    ),
    (
        "patrons_and_dirty_plate_2x2_v2_1797266140288.jpg",
        2, 2,
        {
            (0, 0): ("Sprites/patron_tourist.png", 512, ["Sprites/guest_patron.png"]),
            (0, 1): ("Sprites/patron_fisher.png", 512, []),
            (1, 0): ("Sprites/patron_critic.png", 512, []),
            (1, 1): ("Sprites/prop_dirty_plate.png", 320, []),
        },
    ),
    (
        "underwater_assets_grid_3x2_batch2_1797266191915.jpg",
        3, 2,
        {
            (0, 0): ("Sprites/fish_tuna.png", 448, []),
            (0, 1): ("Sprites/fish_lion.png", 448, []),
            (0, 2): ("UI/Icons/icon_phone_idiver.png", 256, []),
            (1, 0): ("UI/Icons/icon_knife.png", 256, []),
            (1, 1): ("UI/Icons/icon_gun_net.png", 256, ["UI/Icons/icon_gun_secondary.png"]),
            (1, 2): ("UI/Icons/icon_gun_tranq.png", 256, []),
        },
    ),
]


def find_whitest_split(gray_im: Image.Image, nominal: int, axis: str, search_radius: int) -> int:
    """Find the whitest horizontal or vertical line within +/-search_radius of nominal."""
    w, h = gray_im.size
    best_pos = nominal
    best_score = -1.0
    if axis == "x":
        lo = max(1, nominal - search_radius)
        hi = min(w - 2, nominal + search_radius)
        for x in range(lo, hi + 1):
            col = gray_im.crop((x, 0, x + 1, h))
            vals = list(col.getdata())
            # Prefer columns where ALL pixels are very bright (>245) and high mean
            dark_count = sum(1 for v in vals if v < 235)
            score = (sum(vals) / len(vals)) - dark_count * 2.5 - abs(x - nominal) * 0.02
            if score > best_score:
                best_score = score
                best_pos = x
    else:
        lo = max(1, nominal - search_radius)
        hi = min(h - 2, nominal + search_radius)
        for y in range(lo, hi + 1):
            row = gray_im.crop((0, y, w, y + 1))
            vals = list(row.getdata())
            dark_count = sum(1 for v in vals if v < 235)
            score = (sum(vals) / len(vals)) - dark_count * 2.5 - abs(y - nominal) * 0.02
            if score > best_score:
                best_score = score
                best_pos = y
    return best_pos


def slice_sheets() -> dict:
    """Slice all sheets into RAW_DIR and return key -> (rel_dest, max_dim, extra_copies)."""
    if os.path.exists(RAW_DIR):
        shutil.rmtree(RAW_DIR)
    os.makedirs(RAW_DIR, exist_ok=True)
    if os.path.exists(MATTED_DIR):
        shutil.rmtree(MATTED_DIR)
    os.makedirs(MATTED_DIR, exist_ok=True)

    manifest = {}
    for fname, cols, rows, mapping in SHEETS:
        src_path = os.path.join(ART_SRC_DIR, fname)
        im = Image.open(src_path).convert("RGB")
        w, h = im.size
        gray = im.convert("L")

        xs = [0]
        for c in range(1, cols):
            nom = int(round(w * c / cols))
            xs.append(find_whitest_split(gray, nom, "x", int(w * 0.08)))
        xs.append(w)

        ys = [0]
        for r in range(1, rows):
            nom = int(round(h * r / rows))
            ys.append(find_whitest_split(gray, nom, "y", int(h * 0.08)))
        ys.append(h)

        print(f"[SLICE] {fname} ({w}x{h}) -> xs={xs}, ys={ys}")
        for (r, c), (rel_dest, max_dim, extras) in mapping.items():
            x0, x1 = xs[c], xs[c + 1]
            y0, y1 = ys[r], ys[r + 1]
            cell = im.crop((x0, y0, x1, y1))
            # Add generous pure-white border around cell so BiRefNet has full context at outer boundaries
            pad = 48
            canvas = Image.new("RGB", (cell.width + pad * 2, cell.height + pad * 2), (255, 255, 255))
            canvas.paste(cell, (pad, pad))
            key = rel_dest.replace("/", "__").replace(".png", "")
            raw_path = os.path.join(RAW_DIR, f"{key}.png")
            canvas.save(raw_path)
            manifest[key] = (rel_dest, max_dim, extras)
    return manifest


def run_birefnet():
    cmd = [
        "/usr/bin/python3",
        REMBG_SCRIPT,
        RAW_DIR,
        "-o",
        MATTED_DIR,
        "-m",
        "birefnet-general",
        "--alpha-cutoff",
        "12",
    ]
    print(f"[REMBG] Running: {' '.join(cmd)}")
    subprocess.run(cmd, check=True)


def remove_white_fringe_and_trim(im: Image.Image, max_dim: int, pad: int = 12, force_square: bool = False) -> Image.Image:
    """
    Clean faint alpha dust (<16), de-fringe outer semi-transparent pixels softly,
    trim tightly around non-transparent content, scale preserving exact natural aspect ratio,
    and add crisp transparent padding so 0 opaque pixels ever touch the edges.
    """
    rgba = im.convert("RGBA")
    px = rgba.load()
    w, h = rgba.size
    # Clean faint alpha dust (< 18) and suppress pure-white halo on semi-transparent fringe
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 18:
                px[x, y] = (0, 0, 0, 0)
            elif a < 210 and r > 228 and g > 228 and b > 228:
                # Softly pull white fringe alpha down so no pale halo on dark backgrounds
                na = int(a * 0.35)
                px[x, y] = (r, g, b, 0 if na < 18 else na)

    bbox = rgba.getbbox()
    if not bbox:
        raise RuntimeError("Empty matted image after alpha cleanup!")
    cropped = rgba.crop(bbox)
    cw, ch = cropped.size

    inner_max = max_dim - pad * 2
    scale = min(inner_max / max(1, cw), inner_max / max(1, ch), 1.0)
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    if nw != cw or nh != ch:
        cropped = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    if force_square:
        out_w = max_dim
        out_h = max_dim
        out = Image.new("RGBA", (out_w, out_h), (0, 0, 0, 0))
        ox = (out_w - nw) // 2
        oy = (out_h - nh) // 2
        out.paste(cropped, (ox, oy), cropped)
        return out

    out = Image.new("RGBA", (nw + pad * 2, nh + pad * 2), (0, 0, 0, 0))
    out.paste(cropped, (pad, pad), cropped)
    return out


def make_midstroke_diver_frame3(frame1_path: str, out_path: str):
    """
    Create a super-clean volumetric mid-glide recovery frame (diver_swim_frame3.png)
    from diver_swim_frame1.png via subtle -3.5 deg pitch rotation + slight streamline glide
    (ZERO slicing, ZERO artifacts, 100% same identity & proportions).
    """
    im = Image.open(frame1_path).convert("RGBA")
    # Expand canvas slightly before rotation so zero corners clip
    tmp = Image.new("RGBA", (im.width + 64, im.height + 64), (0, 0, 0, 0))
    tmp.paste(im, (32, 32), im)
    rot = tmp.rotate(-3.2, resample=Image.Resampling.BICUBIC, expand=True)
    bbox = rot.getbbox()
    cropped = rot.crop(bbox)
    pad = 12
    out = Image.new("RGBA", (cropped.width + pad * 2, cropped.height + pad * 2), (0, 0, 0, 0))
    out.paste(cropped, (pad, pad), cropped)
    out.save(out_path)
    print(f"[FRAME3] Created smooth glide recovery frame: {out_path} ({out.size})")


def rebuild_right_kitchen_counter_lip():
    """
    Slice ONLY the right-side kitchen counter rail from bg_sushi_interior.png so Chef Akagi stands
    naturally behind the kitchen counter, while the 4 foreground patrons sit IN FRONT on the 4 real stools!
    Normalized screen region: x=[0.74..1.00], y_bottom=[0.335..0.465] (in PIL top-down y: [1-0.465 .. 1-0.335]).
    Softly feather the left edge and bottom edge so it blends invisibly into bg_sushi_interior.png.
    """
    bg_path = os.path.join(PROJ_ART_DIR, "Bg/bg_sushi_interior.png")
    bg = Image.open(bg_path).convert("RGBA")
    bw, bh = bg.size
    x0 = int(round(bw * 0.74))
    x1 = bw
    y0 = int(round(bh * (1.0 - 0.455)))
    y1 = int(round(bh * (1.0 - 0.340)))
    patch = bg.crop((x0, y0, x1, y1))
    pw, ph = patch.size
    alpha = Image.new("L", (pw, ph), 255)
    apx = alpha.load()
    fade_l = max(8, int(pw * 0.14))
    fade_t = max(6, int(ph * 0.12))
    fade_b = max(6, int(ph * 0.14))
    for y in range(ph):
        vt = min(1.0, y / fade_t) if y < fade_t else 1.0
        vb = min(1.0, (ph - 1 - y) / fade_b) if y > ph - 1 - fade_b else 1.0
        for x in range(pw):
            vl = min(1.0, x / fade_l) if x < fade_l else 1.0
            apx[x, y] = int(round(255 * vl * vt * vb))
    patch.putalpha(alpha)
    dest = os.path.join(PROJ_ART_DIR, "UI/ui_counter_lip.png")
    patch.save(dest)
    print(f"[COUNTER_LIP] Rebuilt right-kitchen-only counter lip: {dest} ({patch.size}) from bg ({bw}x{bh})")


def install_and_audit(manifest: dict):
    installed = []
    for key, (rel_dest, max_dim, extras) in manifest.items():
        matted_path = os.path.join(MATTED_DIR, f"{key}.png")
        im = Image.open(matted_path)
        force_sq = rel_dest.endswith("icon_avatar_ahai.png")
        out = remove_white_fringe_and_trim(im, max_dim=max_dim, pad=12, force_square=force_sq)
        dest_path = os.path.join(PROJ_ART_DIR, rel_dest)
        os.makedirs(os.path.dirname(dest_path), exist_ok=True)
        out.save(dest_path)
        installed.append((rel_dest, dest_path, out.size))
        for ex in extras:
            ex_path = os.path.join(PROJ_ART_DIR, ex)
            os.makedirs(os.path.dirname(ex_path), exist_ok=True)
            out.save(ex_path)

    # Also build diver_swim_frame3.png smoothly from diver_swim_frame1.png
    f1 = os.path.join(PROJ_ART_DIR, "Anim/diver_swim_frame1.png")
    f3 = os.path.join(PROJ_ART_DIR, "Anim/diver_swim_frame3.png")
    make_midstroke_diver_frame3(f1, f3)
    installed.append(("Anim/diver_swim_frame3.png", f3, Image.open(f3).size))

    # Rebuild right-kitchen-only counter lip
    rebuild_right_kitchen_counter_lip()

    # Automated 0-edge-clip & transparency audit on ALL installed sprites
    clipped = []
    for rel, path, sz in installed:
        im = Image.open(path).convert("RGBA")
        w, h = im.size
        a = im.getchannel("A")
        apx = a.load()
        edge_opaque = 0
        for x in range(w):
            for y in (0, 1, h - 2, h - 1):
                if apx[x, y] > 16:
                    edge_opaque += 1
        for y in range(h):
            for x in (0, 1, w - 2, w - 1):
                if apx[x, y] > 16:
                    edge_opaque += 1
        if edge_opaque > 0:
            clipped.append((rel, edge_opaque))
        print(f"  [OK] {rel:36s} {w:4d}x{h:<4d} aspect={w/h:.2f} edge_opaque={edge_opaque}")

    if clipped:
        print(f"[ERROR] Edge-clipped sprites found: {clipped}")
        sys.exit(1)

    # Generate dark-slate QA contact sheet so we inspect every single asset with eyes on glass!
    cols = 6
    rows = (len(installed) + cols - 1) // cols
    cell_w, cell_h = 300, 260
    sheet = Image.new("RGB", (cols * cell_w, rows * cell_h), (22, 34, 48))
    draw = ImageDraw.Draw(sheet)
    for idx, (rel, path, sz) in enumerate(installed):
        r, c = divmod(idx, cols)
        x0, y0 = c * cell_w, r * cell_h
        # Alternate dark navy & warm charcoal cells to catch BOTH white and dark halos!
        bg_col = (24, 38, 54) if (r + c) % 2 == 0 else (46, 36, 32)
        draw.rectangle([x0 + 2, y0 + 2, x0 + cell_w - 3, y0 + cell_h - 3], fill=bg_col, outline=(70, 92, 118))
        im = Image.open(path).convert("RGBA")
        avail_w, avail_h = cell_w - 24, cell_h - 42
        sc = min(avail_w / im.width, avail_h / im.height, 1.0)
        nw, nh = max(1, int(im.width * sc)), max(1, int(im.height * sc))
        im_r = im.resize((nw, nh), Image.Resampling.LANCZOS)
        ox = x0 + (cell_w - nw) // 2
        oy = y0 + 8 + (avail_h - nh) // 2
        sheet.paste(im_r, (ox, oy), im_r)
        label = os.path.basename(rel).replace(".png", "") + f" ({sz[0]}x{sz[1]})"
        draw.text((x0 + 10, y0 + cell_h - 24), label, fill=(230, 240, 250))

    sheet.save(QA_SHEET_PATH, quality=92)
    print(f"\n[DONE] Installed {len(installed)} AAA sprites (0 edge-clipped!). Dark-slate QA sheet -> {QA_SHEET_PATH}")


if __name__ == "__main__":
    manifest = slice_sheets()
    run_birefnet()
    install_and_audit(manifest)
