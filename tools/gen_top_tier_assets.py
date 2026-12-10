#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) 1:1 对标潜水员戴夫顶级重做版资产批量生成脚本：
- 多帧角色动画序列（阿海潜水踢水 4 帧、跑堂端盘 3 帧、主厨切鱼 3 帧、缺芥末发飙帧、潜水刀挥砍帧）
- 剩余 6 道专属料理手绘贴图（全 8 种鱼 100% 一鱼一菜）
- 海底核心生态与交互物体（逃生舱、武器箱、珊瑚礁石障碍 A/B、潜水刀与副武器图标）
使用 Vertex AI (gemini-2.5-flash-image) + BiRefNet CPU (birefnet-general) 抠图，
自动归档提示词到 docs/prompt/ 并输出 QA 拼图 /tmp/code6_top_art_qa.jpg。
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
ANIM_DIR = ROOT / "Assets" / "Resources" / "Art" / "Anim"
SPRITE_DIR = ROOT / "Assets" / "Resources" / "Art" / "Sprites"
ICON_DIR = ROOT / "Assets" / "Resources" / "Art" / "UI" / "Icons"
PROMPT_DIR = ROOT / "docs" / "prompt"
RAW_DIR = pathlib.Path("/tmp/code6_top_art_raw")
for d in (ANIM_DIR, SPRITE_DIR, ICON_DIR, PROMPT_DIR, RAW_DIR):
    d.mkdir(parents=True, exist_ok=True)

GEN = "/Users/huyi/dk_proj/game-skills/skills/10-dev/03-art-audio/vertex-media/scripts/generate.py"

STYLE_TAG = (
    "Studio Ghibli warm hand-painted watercolor and gouache 2D game sprite art style, "
    "delicate warm dark-brown ink outlines (#4A3222), soft matte painterly shading, "
    "vibrant sunlit maritime and cozy Japanese izakaya palette, crisp readable silhouette, "
    "NO plastic 3D gloss, NO neon glare, NO text, NO letters, NO numbers, NO borders, NO frames, NO drop shadows."
)

SHEETS = [
    (
        "anim_diver_swim_sheet",
        "1:1",
        (
            f"A clean 2x2 animation sprite sheet of 4 sequential swimming kick frames of the SAME friendly stout bearded fisherman diver character "
            f"(facing right horizontally, wearing black-and-yellow wetsuit, yellow oxygen tank on back, orange-rimmed diving mask, yellow swim fins, holding brass harpoon), "
            f"isolated on pure solid flat white (#FFFFFF) background with generous wide white margins between all 4 quadrants. {STYLE_TAG} "
            f"Top-left (Frame 1): upper leg kicked high, lower leg down, right arm extended holding harpoon steadily. "
            f"Top-right (Frame 2): legs crossing smoothly at mid-stroke, body gliding forward slightly tilted up. "
            f"Bottom-left (Frame 3): lower leg kicked low, upper leg tucked forward, fins curving with motion. "
            f"Bottom-right (Frame 4): legs streamlining together in brisk forward glide, bubbles trailing slightly behind mask."
        ),
        [
            (ANIM_DIR / "diver_swim_frame0.png", 384),
            (ANIM_DIR / "diver_swim_frame1.png", 384),
            (ANIM_DIR / "diver_swim_frame2.png", 384),
            (ANIM_DIR / "diver_swim_frame3.png", 384),
        ],
    ),
    (
        "anim_diver_serve_sheet",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered character action sprites of the SAME friendly stout bearded fisherman uncle character, "
            f"isolated on pure solid flat white (#FFFFFF) background with generous wide white margins separating all 4 quadrants. {STYLE_TAG} "
            f"Top-left: character wearing cozy navy izakaya apron and white headband, briskly running right carrying a wooden sushi serving tray at chest height, left foot forward. "
            f"Top-right: same apron server character mid-stride airborne hustle running right carrying wooden sushi tray eagerly, leaning slightly forward. "
            f"Bottom-left: same apron server character right foot forward running right carrying wooden sushi tray steadily with cheerful expression. "
            f"Bottom-right: same bearded diver character in wetsuit lunging right performing a swift underwater combat slash with a gleaming steel diving knife."
        ),
        [
            (ANIM_DIR / "diver_run_frame0.png", 384),
            (ANIM_DIR / "diver_run_frame1.png", 384),
            (ANIM_DIR / "diver_run_frame2.png", 384),
            (ANIM_DIR / "diver_knife_attack.png", 384),
        ],
    ),
    (
        "anim_chef_chop_sheet",
        "1:1",
        (
            f"A clean 2x2 grid of 4 centered upper-body-to-hip sprites of the SAME dignified Japanese sushi master chef wearing crisp white chef coat, dark indigo apron, and twisted white hachimaki headband, "
            f"isolated on pure solid flat white (#FFFFFF) background with generous wide white margins separating all 4 quadrants. {STYLE_TAG} "
            f"Top-left: calm master chef poised at wooden cutting board holding gleaming sashimi knife raised slightly ready to slice. "
            f"Top-right: master chef slicing cleanly downward through a fresh coral-pink tuna fillet with focused intense eyes. "
            f"Bottom-left: master chef triumphantly presenting a freshly plated nigiri with one hand and knife resting calmly. "
            f"Bottom-right: master chef crossing both arms sternly with furrowed brows and tiny red comic steam puffs near temples signaling out-of-wasabi kitchen halt."
        ),
        [
            (ANIM_DIR / "chef_chop_frame0.png", 384),
            (ANIM_DIR / "chef_chop_frame1.png", 384),
            (ANIM_DIR / "chef_chop_frame2.png", 384),
            (ANIM_DIR / "chef_angry_idle.png", 384),
        ],
    ),
    (
        "dishes_sheet_1",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct appetizing overhead-three-quarter hand-painted Japanese seafood sushi dishes on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants. {STYLE_TAG} "
            f"Top-left: two lightly flame-seared red-gold sea bream nigiri sushi pieces topped with tiny yellow yuzu zest on a rustic stoneware plate. "
            f"Top-right: chilled shimmering translucent emerald-and-pink jellyfish ribbon salad garnished with cucumber slices and toasted sesame in a small indigo ceramic bowl. "
            f"Bottom-left: delicate golden-peach lionfish translucent thin sashimi slices arranged in a blooming chrysanthemum flower pattern on dark slate plate with shiso leaf. "
            f"Bottom-right: glossy charcoal-grilled kabayaki deep-sea eel fillets glazed in rich amber tare sauce over warm rice in a round crimson-lacquer donburi bowl."
        ),
        [
            (SPRITE_DIR / "dish_snapper.png", 320),
            (SPRITE_DIR / "dish_jelly.png", 320),
            (SPRITE_DIR / "dish_lion.png", 320),
            (SPRITE_DIR / "dish_eel.png", 320),
        ],
    ),
    (
        "dishes_and_props_sheet",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered hand-painted game sprites on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants. {STYLE_TAG} "
            f"Top-left: steaming rich golden-amber braised reef shark fin gourmet soup in an ornate black-and-gold Japanese lacquer soup bowl with scallion garnish. "
            f"Top-right: grand miniature cedar-wood sashimi boat overflowing with gleaming white-shark toro cuts, crushed ice, bamboo leaf, and tiny gold leaf garnish. "
            f"Bottom-left: iconic yellow-and-teal cylindrical underwater emergency escape pod buoy floating upright with a glowing cyan beacon dome on top and steel anchor cable below. "
            f"Bottom-right: sturdy yellow-and-navy waterproof underwater tactical weapon crate case with glowing turquoise latch emblem and twin carry handles."
        ),
        [
            (SPRITE_DIR / "dish_reefshark.png", 320),
            (SPRITE_DIR / "dish_bossshark.png", 360),
            (SPRITE_DIR / "prop_escape_pod.png", 360),
            (SPRITE_DIR / "prop_weapon_crate.png", 320),
        ],
    ),
    (
        "reef_and_weapon_icons_sheet",
        "1:1",
        (
            f"A clean 2x2 grid of 4 distinct centered hand-painted game sprites on a pure solid flat white (#FFFFFF) background "
            f"with generous wide white margins separating all 4 quadrants. {STYLE_TAG} "
            f"Top-left: wide organic horizontal underwater limestone reef rock ledge covered in vibrant coral-orange sea fans, turquoise brain coral, and gentle olive seaweed. "
            f"Top-right: chunky vertical underwater volcanic reef rock pillar encrusted with pink sea anemones, barnacles, and teal moss. "
            f"Bottom-left: gleaming serrated stainless-steel underwater diving knife angled diagonally with textured yellow-and-navy grip handle (HUD weapon icon). "
            f"Bottom-right: compact yellow-and-teal underwater pneumatic tranquilizer and steel-net launcher gun angled diagonally with glowing cyan dart tube (HUD secondary weapon icon)."
        ),
        [
            (SPRITE_DIR / "reef_obstacle_a.png", 448),
            (SPRITE_DIR / "reef_obstacle_b.png", 448),
            (ICON_DIR / "icon_knife.png", 256),
            (ICON_DIR / "icon_gun_secondary.png", 256),
        ],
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
        print(f"  [retry {attempt}] {name}: {res.stderr[-200:]}")
        time.sleep(8 * attempt)
    raise RuntimeError(f"Failed to generate {name}")


def clean_cutout(im_rgba: Image.Image, target_size: int) -> Image.Image:
    px = im_rgba.load()
    w, h = im_rgba.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            # 清除残余白雾与极低透明噪点
            if a < 16 or (a < 130 and r > 232 and g > 232 and b > 232):
                px[x, y] = (0, 0, 0, 0)

    # 连通域除尘（保留主体和合理装饰组件，清理贴边残片）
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
            touch_edge = any(x <= 2 or y <= 2 or x >= w - 3 or y >= h - 3 for x, y in c)
            if len(c) < max(20, int(max_sz * 0.015)) or (touch_edge and len(c) < int(max_sz * 0.14)):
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
            tw, th = tile.size
            m = max(3, int(tw * 0.025))
            tile = tile.crop((m, m, tw - m, th - m))
            cut = remove(tile, session=session)
            final = clean_cutout(cut, tsz)
            final.save(dst, optimize=True)
            delivered.append((dst.stem, final))
            print(f"  [delivered] {dst.relative_to(ROOT)} ({dst.stat().st_size // 1024} KB)")
        time.sleep(1.5)

    # 输出深海蓝背景 QA 拼图，一目了然检查抠图是否零白边、零残片
    cols = 6
    rows = (len(delivered) + cols - 1) // cols
    cell = 220
    qa = Image.new("RGB", (cols * cell, rows * cell), (18, 52, 82))
    draw = ImageDraw.Draw(qa)
    for idx, (label, img) in enumerate(delivered):
        r, c = divmod(idx, cols)
        x0, y0 = c * cell, r * cell
        # 棋盘底纹便于检查透明边缘
        for gy in range(0, cell - 24, 20):
            for gx in range(0, cell, 20):
                if ((gx // 20) + (gy // 20)) % 2 == 0:
                    draw.rectangle([x0 + gx, y0 + gy, x0 + gx + 19, y0 + gy + 19], fill=(24, 66, 102))
        thumb = img.resize((cell - 28, cell - 28), Image.Resampling.LANCZOS)
        qa.paste(thumb, (x0 + 14, y0 + 6), thumb)
        draw.rectangle([x0, y0 + cell - 24, x0 + cell - 1, y0 + cell - 1], fill=(12, 30, 48))
        draw.text((x0 + 8, y0 + cell - 19), label[:24], fill=(248, 240, 210))
    qa_path = pathlib.Path("/tmp/code6_top_art_qa.jpg")
    qa.save(qa_path, quality=92)
    print(f"\n[DONE] Generated {len(delivered)} top-tier assets -> QA contact sheet: {qa_path}")


if __name__ == "__main__":
    main()
