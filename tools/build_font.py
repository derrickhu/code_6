#!/usr/bin/env python3
"""《深蓝寿司屋》(code_6) 专用中文字体子集构建与 cmap 零缺字校验脚本。
用法：uv run --with fonttools python3 tools/build_font.py
"""
from __future__ import annotations
import pathlib
import re
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = pathlib.Path(__file__).resolve().parent.parent
SRC = ROOT.parent / "game_assets" / "code_2" / "fonts"
OUT = ROOT / "Assets" / "Resources" / "Fonts"

EXTRA = (
    "，。！？、：；「」『』（）【】《》—…·★☆♥◆◇▲▼◀▶↑↓←→"
    "×÷＋－±％‰✓!?+-:/%."
    "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz¥"
    "暗潮摸金船深海摸金极限撤离探照灯迷雾沉船传世大红声呐震怪涡轮疾驰应急吊篮黑市鉴宝"
    "体验版开发版正式版健康游戏忠告抵制不良游戏拒绝盗版游戏注意自我保护谨防受骗上当"
    "适度游戏益脑沉迷游戏伤身合理安排时间享受健康生活"
    "深圳市幸运呱科技有限公司版权所有著作权人隐私保护指引"
)


def collect_chars() -> str:
    chars = set(chr(c) for c in range(0x20, 0x7F))
    chars.update(EXTRA)
    for p in (ROOT / "Assets" / "Scripts").rglob("*.cs"):
        txt = p.read_text(encoding="utf-8", errors="ignore")
        for ch in re.findall(r"[^\x00-\x7F]", txt):
            # 仅收录常规中文标点、CJK 与通用符号，排除彩绘 Emoji
            cp = ord(ch)
            if cp <= 0x26FF or (0x3000 <= cp <= 0x9FFF) or (0xFF00 <= cp <= 0xFFEF):
                chars.add(ch)
    return "".join(sorted(chars))


def build_subset(src_ttf: pathlib.Path, dst_ttf: pathlib.Path, text: str, weight: int | None = None):
    font = TTFont(str(src_ttf))
    if weight is not None and "fvar" in font:
        font = instancer.instantiateVariableFont(font, {"wght": weight}, inplace=True)
    opt = subset.Options()
    opt.layout_features = ["*"]
    opt.notdef_outline = True
    sub = subset.Subsetter(options=opt)
    sub.populate(text=text)
    sub.subset(font)
    dst_ttf.parent.mkdir(parents=True, exist_ok=True)
    font.save(str(dst_ttf))

    check = TTFont(str(dst_ttf))
    cmap = check.getBestCmap() or {}
    missing = [ch for ch in text if ord(ch) > 127 and ord(ch) not in cmap]
    print(f"[Font] {dst_ttf.name}: {dst_ttf.stat().st_size/1024:.1f} KB | chars={len(text)} | missing={missing[:20]}")
    return missing


def main():
    chars = collect_chars()
    var_sans = next(SRC.glob("SourceHanSans*.ttf"), None) or next(SRC.glob("*Sans*.ttf"))
    m_heavy = build_subset(var_sans, OUT / "Heavy.ttf", chars, weight=700)
    m_bold = build_subset(var_sans, OUT / "Bold.ttf", chars, weight=500)

    brush = SRC / "MaShanZheng-Regular.ttf"
    if brush.exists():
        build_subset(brush, OUT / "Brush.ttf", chars)

    num = SRC / "LilitaOne-Regular.ttf"
    if num.exists():
        build_subset(num, OUT / "Number.ttf", "".join(chr(c) for c in range(0x20, 0x7F)) + "×")

    if m_heavy or m_bold:
        raise SystemExit(f"Primary sans fonts missing glyphs: heavy={m_heavy} bold={m_bold}")
    print("[Font] OK: Heavy.ttf & Bold.ttf have 0 missing glyphs!")


if __name__ == "__main__":
    main()
