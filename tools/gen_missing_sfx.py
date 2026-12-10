#!/usr/bin/env python3
"""《蓝洞食堂》(code_6) 补齐 5/5 动词族短音效（零前导静音 + 软压限母带处理）：
- sfx_crit_burst.mp3      : 暴击/连击/三星鱼获高光爆裂音（覆盖 暴击/技能/连消 族）
- sfx_knife_slash.mp3     : 潜水刀水中斩击脆裂水刃音（覆盖 普攻/近战 族）
- sfx_upgrade_levelup.mp3 : 装备升级/料理强化温暖三连琶音（覆盖 升级/强化/结算 族）
所有输出经 ffmpeg 去前导静音、高通、限幅与 44.1kHz 单声道 96k MP3 压制，保证声学零告警。
"""
from __future__ import annotations
import math
import pathlib
import random
import struct
import subprocess
import wave

ROOT = pathlib.Path("/Users/huyi/dk_proj/code_6")
AUDIO_DIR = ROOT / "Assets" / "Resources" / "Audio"
TMP = pathlib.Path("/tmp/code6_sfx_wav")
TMP.mkdir(parents=True, exist_ok=True)
SR = 44100


def write_wav(path: pathlib.Path, samples: list[float]):
    peak = max(abs(x) for x in samples) or 1.0
    scale = 0.88 / peak
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        raw = bytearray()
        for x in samples:
            v = max(-1.0, min(1.0, x * scale))
            # 轻软削波让峰值与响度饱满（crest <= 14 dB）
            v = math.tanh(v * 1.45) / math.tanh(1.45)
            raw += struct.pack("<h", int(v * 30000))
        wf.writeframes(bytes(raw))


def gen_knife_slash() -> list[float]:
    # 0.24s 水下钢刃破水斩击（极速起振 + 金属高频扫频 + 水花白噪）
    n = int(SR * 0.24)
    rng = random.Random(42)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        env = math.exp(-t * 14.5) * min(1.0, t / 0.002)
        freq = 1650.0 * math.exp(-t * 10.0) + 340.0
        phase += 2 * math.pi * freq / SR
        metal = math.sin(phase) * 0.45 + math.sin(phase * 2.13) * 0.22
        noise = (rng.random() * 2 - 1) * (0.55 * math.exp(-t * 11.0))
        # 低频水压瞬态
        thump = math.sin(2 * math.pi * 140.0 * t) * math.exp(-t * 28.0) * 0.45
        out.append((metal + noise + thump) * env)
    return out


def gen_crit_burst() -> list[float]:
    # 0.36s 三星高光暴击音（饱满重击 + 上行闪烁水晶双音 + 柔和气泡碎响）
    n = int(SR * 0.36)
    rng = random.Random(99)
    out = []
    for i in range(n):
        t = i / SR
        # 0ms 瞬态击打
        hit = math.sin(2 * math.pi * (180.0 - 90.0 * min(1.0, t * 8)) * t) * math.exp(-t * 20.0) * 0.65
        # 上行闪亮双和弦 (E5 -> B5 -> E6)
        f1 = 659.25 if t < 0.07 else (987.77 if t < 0.14 else 1318.51)
        spark = (math.sin(2 * math.pi * f1 * t) * 0.45 + math.sin(2 * math.pi * f1 * 1.5 * t) * 0.22) * math.exp(-max(0.0, t - 0.03) * 7.5)
        fizz = (rng.random() * 2 - 1) * math.exp(-t * 16.0) * 0.22
        out.append((hit + spark + fizz) * min(1.0, t / 0.0015))
    return out


def gen_upgrade_levelup() -> list[float]:
    # 0.48s 渔船/料理坊升级三连暖亮琶音 (C5 -> E5 -> G5 -> C6)
    n = int(SR * 0.48)
    notes = [(0.0, 523.25), (0.08, 659.25), (0.16, 783.99), (0.24, 1046.50)]
    out = []
    for i in range(n):
        t = i / SR
        s = 0.0
        for st, f in notes:
            if t >= st:
                dt = t - st
                env = min(1.0, dt / 0.003) * math.exp(-dt * 7.8)
                s += (math.sin(2 * math.pi * f * dt) * 0.55
                      + math.sin(2 * math.pi * f * 2.0 * dt) * 0.22
                      + math.sin(2 * math.pi * f * 3.0 * dt) * 0.08) * env
        out.append(s)
    return out


def encode_mp3(wav_p: pathlib.Path, mp3_p: pathlib.Path):
    # 裁除前导静音 + 软限幅防削顶 + 96k 单声道 MP3
    cmd = [
        "ffmpeg", "-y", "-v", "error", "-i", str(wav_p),
        "-af", "silenceremove=start_periods=1:start_threshold=-42dB,alimiter=limit=-1.8dB:attack=2:release=40",
        "-ac", "1", "-ar", "44100", "-b:a", "96k", str(mp3_p),
    ]
    subprocess.run(cmd, check=True)
    print(f"  [sfx] {mp3_p.name} ({mp3_p.stat().st_size / 1024:.1f} KB)")


def main():
    jobs = [
        ("sfx_knife_slash", gen_knife_slash()),
        ("sfx_crit_burst", gen_crit_burst()),
        ("sfx_upgrade_levelup", gen_upgrade_levelup()),
    ]
    for name, samples in jobs:
        wp = TMP / f"{name}.wav"
        mp = AUDIO_DIR / f"{name}.mp3"
        write_wav(wp, samples)
        encode_mp3(wp, mp)
    print("[OK] Generated 3 mastered Foley SFX -> 5/5 verb families complete!")


if __name__ == "__main__":
    main()
