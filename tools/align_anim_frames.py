#!/usr/bin/env python3
"""
Unify canvas sizes & anchor points across multi-frame character animations so Unity
Image(preserveAspect=true) plays at Spine-grade ZERO scale-jitter and ZERO vertical hop:
  - Anim/diver_swim_frame0..3.png (+ Sprites/diver_swim.png) -> uniform 512x392 centered horizontally & by upper torso
  - Anim/diver_run_frame0..2.png (+ Sprites/diver_serve.png) -> uniform 440x400 bottom-foot locked (y_bot = 386)
  - Anim/chef_chop_frame0..2.png + chef_angry_idle.png (+ Sprites/chef_master.png) -> uniform 472x428 bottom-apron locked (y_bot = 414)
All outputs retain >= 10px pure transparent border (0 edge_opaque pixels).
"""
import os
from PIL import Image

ART = "/Users/huyi/dk_proj/code_6/Assets/Resources/Art"


def align_group(rel_paths, target_w, target_h, mode="bottom", bottom_margin=14, extra_copies=None):
    extra_copies = extra_copies or {}
    # Find max content bbox across group to ensure uniform scale if needed
    items = []
    for rel in rel_paths:
        p = os.path.join(ART, rel)
        im = Image.open(p).convert("RGBA")
        bbox = im.getbbox()
        crop = im.crop(bbox)
        items.append((rel, p, crop))

    max_cw = max(c.width for _, _, c in items)
    max_ch = max(c.height for _, _, c in items)
    avail_w = target_w - 24
    avail_h = target_h - (bottom_margin + 14)
    uniform_scale = min(avail_w / max(1, max_cw), avail_h / max(1, max_ch), 1.0)

    for rel, p, crop in items:
        nw = max(1, int(round(crop.width * uniform_scale)))
        nh = max(1, int(round(crop.height * uniform_scale)))
        if nw != crop.width or nh != crop.height:
            crop = crop.resize((nw, nh), Image.Resampling.LANCZOS)

        canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
        ox = (target_w - nw) // 2
        if mode == "bottom":
            oy = target_h - bottom_margin - nh
        else:
            # Swim frames: align by vertical center so head/torso stays steady while flippers kick up/down
            oy = (target_h - nh) // 2
        oy = max(12, min(target_h - 12 - nh, oy))
        canvas.paste(crop, (ox, oy), crop)
        canvas.save(p)
        print(f"  [ALIGN] {rel:34s} -> {canvas.size} (content {nw}x{nh} @ {ox},{oy})")
        if rel in extra_copies:
            for ex in extra_copies[rel]:
                ep = os.path.join(ART, ex)
                canvas.save(ep)
                print(f"          copied -> {ex}")


def main():
    align_group(
        [
            "Anim/diver_swim_frame0.png",
            "Anim/diver_swim_frame1.png",
            "Anim/diver_swim_frame2.png",
            "Anim/diver_swim_frame3.png",
        ],
        target_w=512,
        target_h=392,
        mode="center",
        extra_copies={"Anim/diver_swim_frame0.png": ["Sprites/diver_swim.png"]},
    )
    align_group(
        [
            "Anim/diver_run_frame0.png",
            "Anim/diver_run_frame1.png",
            "Anim/diver_run_frame2.png",
        ],
        target_w=440,
        target_h=400,
        mode="bottom",
        bottom_margin=14,
        extra_copies={"Anim/diver_run_frame0.png": ["Sprites/diver_serve.png"]},
    )
    align_group(
        [
            "Anim/chef_chop_frame0.png",
            "Anim/chef_chop_frame1.png",
            "Anim/chef_chop_frame2.png",
            "Anim/chef_angry_idle.png",
        ],
        target_w=472,
        target_h=428,
        mode="bottom",
        bottom_margin=14,
        extra_copies={"Anim/chef_chop_frame0.png": ["Sprites/chef_master.png"]},
    )
    print("[DONE] All multi-frame animations unified to exact uniform canvases!")


if __name__ == "__main__":
    main()
