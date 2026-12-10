#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) 吉卜力水粉手绘 UI 图标、零穿帮吧台食客与海底珊瑚视差层批量生产脚本。
使用 Vertex AI (gemini-2.5-flash-image) + BiRefNet CPU (birefnet-general) 抠图，全部输出至 Assets/Resources/Art/。
"""
from __future__ import annotations
import os
import pathlib
import subprocess
import time
from collections import deque
from PIL import Image, ImageDraw

os.environ["OMP_NUM_THREADS"] = "8"

ROOT = pathlib.Path("/Users/huyi/dk_proj/code_6")
ICON_DIR = ROOT / "Assets" / "Resources" / "Art" / "UI" / "Icons"
SPRITE_DIR = ROOT / "Assets" / "Resources" / "Art" / "Sprites"
BG_DIR = ROOT / "Assets" / "Resources" / "Art" / "Bg"
PROMPT_DIR = ROOT / "docs" / "prompt"
RAW_DIR = pathlib.Path("/tmp/code6_ui_art_raw")
for d in (ICON_DIR, SPRITE_DIR, BG_DIR, PROMPT_DIR, RAW_DIR):
    d.mkdir(parents=True, exist_ok=True)

GEN = "/Users/huyi/dk_proj/game-skills/skills/10-dev/03-art-audio/vertex-media/scripts/generate.py"

STYLE_TAG = (
    "Studio Ghibli warm hand-painted watercolor and gouache 2D game UI art style, "
    "delicate warm dark-brown ink outlines (#4A3222), soft matte painterly shading, "
    "vibrant sunny maritime and cozy Japanese izakaya palette, crisp readable silhouette, "
    "NO plastic 3D candy gloss, NO neon glare, NO text, NO letters, NO numbers, NO borders, NO frames."
)

SHEETS = [
    (
        "ui_icons_sheet_1",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered hand-painted game UI icons on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants and zero shadows. {STYLE_TAG} "
            f"Top-left: gleaming stack of three island golden coins with wave emblem. "
            f"Top-right: vibrant coral-pink glossy heart medal with tiny golden star emblem (social gourmet likes icon). "
            f"Bottom-left: charming wooden seaside ice crate overflowing with shiny blue-silver fresh fish and ice cubes. "
            f"Bottom-right: warm smiling portrait bust (head and shoulders only, circular composition) of a friendly stout bearded fisherman diver uncle wearing orange-rimmed diving goggles on his forehead and yellow strap."
        ),
        [
            (ICON_DIR / "icon_coin.png", 256),
            (ICON_DIR / "icon_heart_star.png", 256),
            (ICON_DIR / "icon_crate_fish.png", 256),
            (ICON_DIR / "icon_avatar_ahai.png", 256),
        ],
    ),
    (
        "ui_icons_sheet_2",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered hand-painted game UI lobby icons on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants and zero shadows. {STYLE_TAG} "
            f"Top-left: polished vintage brass diving helmet beside a turquoise oxygen tank (gear upgrade icon). "
            f"Top-right: royal-blue leather marine encyclopedia book embossed with a golden starfish and coral (fish catalog icon). "
            f"Bottom-left: cozy weathered wooden ocean drift treasure chest tied with a festive coral-red silk ribbon bow (daily supply icon). "
            f"Bottom-right: warm glowing crimson-orange Japanese izakaya paper lantern hanging with a tiny sushi nigiri wooden charm (open sushi shop icon)."
        ),
        [
            (ICON_DIR / "icon_dock_gear.png", 256),
            (ICON_DIR / "icon_dock_marinca.png", 256),
            (ICON_DIR / "icon_dock_supply.png", 256),
            (ICON_DIR / "icon_dock_sushi.png", 256),
        ],
    ),
    (
        "ui_icons_sheet_3",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered hand-painted game action HUD icons on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants and zero shadows. {STYLE_TAG} "
            f"Top-left: gleaming golden-brass underwater harpoon speargun angled diagonally with cyan rope coil. "
            f"Top-right: pair of turquoise-and-gold turbo diving swim fins with tiny sparkling air bubbles. "
            f"Bottom-left: warm lacquered cedar wooden serving tray carrying two glistening tuna nigiri sushi pieces. "
            f"Bottom-right: fresh bright-green Japanese wasabi root resting on a traditional wooden grater with a dollop of grated green wasabi."
        ),
        [
            (ICON_DIR / "icon_harpoon_gold.png", 256),
            (ICON_DIR / "icon_fin_boost.png", 256),
            (ICON_DIR / "icon_serve_tray.png", 256),
            (ICON_DIR / "icon_wasabi_grater.png", 256),
        ],
    ),
    (
        "ui_icons_sheet_4",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered hand-painted game art sprites on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants and zero shadows. {STYLE_TAG} "
            f"Top-left: classic vintage brass nautical ship anchor wrapped with light hemp rope (return to boat icon). "
            f"Top-right: cheerful yellow-and-teal ocean rescue quadcopter drone carrying a wooden fish basket (airlift supply icon). "
            f"Bottom-left: upper-body back-three-quarter seated diner portrait (WAIST-UP ONLY, NO STOOL, NO CHAIR, NO TABLE) of a happy seaside tourist wearing a woven straw sunhat and coral floral aloha shirt. "
            f"Bottom-right: upper-body back-three-quarter seated VIP gourmet critic portrait (WAIST-UP ONLY, NO STOOL, NO CHAIR, NO TABLE) wearing a navy beret, golden monocle, mustard scarf, and holding a vintage camera."
        ),
        [
            (ICON_DIR / "icon_anchor_home.png", 256),
            (ICON_DIR / "icon_airlift.png", 256),
            (SPRITE_DIR / "patron_tourist.png", 384),
            (SPRITE_DIR / "patron_critic.png", 384),
        ],
    ),
]

SINGLE_JOBS = [
    (
        "patron_fisher_raw",
        "1:1",
        (
            f"Single centered upper-body back-three-quarter seated character sprite (WAIST-UP ONLY, NO STOOL, NO CHAIR, NO TABLE, clean flat lower hem) "
            f"of a cheerful local Japanese seaside fisherman diner wearing a turquoise happi vest and twisted white headband, "
            f"isolated directly on pure solid flat white (#FFFFFF) background with generous whitespace margin and zero drop shadow. {STYLE_TAG}"
        ),
        SPRITE_DIR / "patron_fisher.png",
        384,
        True,
    ),
    (
        "bg_reef_layer_raw",
        "9:16",
        (
            "Vertical 9:16 underwater blue hole ocean background in Studio Ghibli hand-painted watercolor and gouache art style. "
            "Bright sunlit crystal turquoise surface waters at the very top fading smoothly into deep serene marine blue and cool cobalt twilight blue near the bottom. "
            "Lush layered rocky coral reef canyon walls and gentle swaying kelp silhouettes framing ONLY the far left and far right edges (outer 22% on each side), "
            "leaving a wide, open, calm cool-toned underwater blue center channel (middle 56% completely clear of clutter and fish so bright foreground game fish pop clearly). "
            "Soft diagonal sunbeams from above, cool low-saturation sea blues and teal-slate rocks, NO characters, NO divers, NO fish, NO UI, NO text."
        ),
        BG_DIR / "bg_reef_layer.png",
        None,
        False,
    ),
]


def call_vertex(name: str, aspect: str, prompt: str) -> pathlib.Path:
    raw = RAW_DIR / f"{name}.png"
    pf = PROMPT_DIR / f"{name}.txt"
    pf.write_text(prompt, encoding="utf-8")
    if raw.exists() and raw.stat().st_size > 30000:
        print(f"  [skip raw] {name}")
        return raw
    for attempt in range(1, 5):
        model = "gemini-2.5-flash-image" if attempt <= 2 else "gemini-3.1-flash-image"
        res = subprocess.run(
            ["/usr/bin/python3", GEN, "image", "--prompt-file", str(pf), "--output", str(raw),
             "--model", model, "--aspect-ratio", aspect],
            capture_output=True, text=True,
        )
        if res.returncode == 0 and raw.exists() and raw.stat().st_size > 30000:
            print(f"  [ok raw] {name} ({raw.stat().st_size // 1024} KB via {model})")
            return raw
        print(f"  [retry {attempt}] {name}: {res.stderr[-180:]}")
        time.sleep(8 * attempt)
    raise RuntimeError(f"Failed to generate {name}")


def clean_cutout(im_rgba: Image.Image, target_size: int) -> Image.Image:
    px = im_rgba.load()
    w, h = im_rgba.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 14 or (a < 110 and r > 235 and g > 235 and b > 235):
                px[x, y] = (0, 0, 0, 0)

    # 去除角落残留小杂片（保留所有面积 >= 最大连通块 4% 的主体组件，保住独立气泡/星芒）
    visited = [[False] * w for _ in range(h)]
    comps = []
    for y in range(h):
        for x in range(w):
            if not visited[y][x] and px[x, y][3] >= 20:
                q = deque([(x, y)])
                visited[y][x] = True
                pts = []
                while q:
                    cx, cy = q.popleft()
                    pts.append((cx, cy))
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx] and px[nx, ny][3] >= 20:
                            visited[ny][nx] = True
                            q.append((nx, ny))
                comps.append(pts)
    if comps:
        max_sz = max(len(c) for c in comps)
        for c in comps:
            # 清理贴在四边且面积极小的残片
            touch_edge = any(x <= 2 or y <= 2 or x >= w - 3 or y >= h - 3 for x, y in c)
            if len(c) < max(18, int(max_sz * 0.015)) or (touch_edge and len(c) < int(max_sz * 0.12)):
                for x, y in c:
                    px[x, y] = (0, 0, 0, 0)

    bbox = im_rgba.getbbox()
    if not bbox:
        return im_rgba.resize((target_size, target_size), Image.Resampling.LANCZOS)
    crop = im_rgba.crop(bbox)
    cw, ch = crop.size
    pad_box = int(round(target_size * 0.88))
    scale = pad_box / max(cw, ch)
    nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
    resized = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    out = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    out.paste(resized, ((target_size - nw) // 2, (target_size - nh) // 2), resized)
    return out


def main():
    from rembg import new_session, remove
    session = new_session("birefnet-general", providers=["CPUExecutionProvider"])

    delivered = []
    for s_name, aspect, prompt, targets in SHEETS:
        raw_p = call_vertex(s_name, aspect, prompt)
        full = Image.open(raw_p).convert("RGBA")
        w, h = full.size
        hw, hh = w // 2, h // 2
        quads = [
            (0, 0, hw, hh),
            (hw, 0, w, hh),
            (0, hh, hw, h),
            (hw, hh, w, h),
        ]
        for (box, (dst, tsz)) in zip(quads, targets):
            tile = full.crop(box)
            # 内缩 2% 边缘防网格交叉线
            tw, th = tile.size
            m = max(2, int(tw * 0.02))
            tile = tile.crop((m, m, tw - m, th - m))
            cut = remove(tile, session=session)
            final = clean_cutout(cut, tsz)
            final.save(dst, optimize=True)
            delivered.append((dst.stem, final))
            print(f"  [icon] {dst.name} ({dst.stat().st_size // 1024} KB)")
        time.sleep(1.2)

    for s_name, aspect, prompt, dst, tsz, do_mat in SINGLE_JOBS:
        raw_p = call_vertex(s_name, aspect, prompt)
        im = Image.open(raw_p)
        if do_mat:
            cut = remove(im.convert("RGBA"), session=session)
            final = clean_cutout(cut, tsz)
            final.save(dst, optimize=True)
            delivered.append((dst.stem, final))
            print(f"  [sprite] {dst.name} ({dst.stat().st_size // 1024} KB)")
        else:
            # 9:16 背景统一 1080x1920 高清无损 PNG
            bg_out = im.convert("RGB").resize((1080, 1920), Image.Resampling.LANCZOS)
            bg_out.save(dst, optimize=True)
            print(f"  [bg] {dst.name} ({dst.stat().st_size // 1024} KB)")
        time.sleep(1.2)

    # 输出深浅双底图标质检拼板
    cols = 5
    rows = (len(delivered) + cols - 1) // cols
    cell = 180
    qa = Image.new("RGB", (cols * cell + 20, rows * (cell + 26) + 20), (26, 38, 48))
    dr = ImageDraw.Draw(qa)
    for i, (nm, img) in enumerate(delivered):
        r, c = divmod(i, cols)
        x0, y0 = 10 + c * cell, 10 + r * (cell + 26)
        bg = (42, 64, 78) if (r + c) % 2 == 0 else (238, 228, 210)
        dr.rectangle([x0 + 6, y0 + 6, x0 + cell - 6, y0 + cell - 6], fill=bg)
        th = img.resize((cell - 28, cell - 28), Image.Resampling.LANCZOS)
        qa.paste(th, (x0 + 14, y0 + 14), th)
        dr.text((x0 + 8, y0 + cell - 2), nm, fill=(244, 240, 228))
    qa.save("/tmp/code6_ui_icons_qa.jpg", quality=92)
    print(f"[DONE] Delivered {len(delivered)} icons/patrons + bg_reef_layer.png -> /tmp/code6_ui_icons_qa.jpg")


if __name__ == "__main__":
    main()
