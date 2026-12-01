"""Draw original arena sprites (player/guard slashes, guard poses) and synthesize crisp combat audio cues."""

from pathlib import Path
import math
import random
import struct
import wave

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"
ART = ROOT / "Art/Combat"
AUDIO = ROOT / "Audio/Combat"
ART.mkdir(exist_ok=True, parents=True)
AUDIO.mkdir(exist_ok=True, parents=True)

INK = "#211e30"


def draw_guard(
    filename,
    leg_l=11,
    leg_r=34,
    bob=0,
    lean=0,
    shield_dx=0,
    shield_dy=0,
    visor_color="#e8a16b",
    pose="idle",
    collapse=0,
):
    image = Image.new("RGBA", (54, 64))
    d = ImageDraw.Draw(image)
    ox = lean
    oy = bob + collapse

    def plate(points, fill):
        d.polygon([(x + ox, y + oy) for x, y in points], fill=fill, outline=INK)

    # Back cloak
    plate([(10, 24), (28, 23), (33, 49), (20, 54), (5, 53)], "#484554")

    # Legs anchored at y=63 unless collapsing
    if collapse < 12:
        for anchor, foot in [(16, leg_l), (29, leg_r)]:
            d.polygon([
                (anchor - 4 + ox, 45 + oy),
                (anchor + 4 + ox, 46 + oy),
                (foot + 3, 59),
                (foot + 6, 61),
                (foot + 6, 63),
                (foot - 4, 63),
            ], fill="#716376", outline=INK)

    # Torso plate + ribs
    plate([(12, 25), (32, 21), (39, 28), (34, 48), (23, 53), (12, 43)], "#5c596f")
    for y in (30, 35, 40):
        d.line((16 + ox, y + oy, 32 + ox, y - 2 + oy), fill="#a39391", width=2)

    # Weapon arm / halberd-blade integrated cleanly for clear telegraphs & strikes
    if pose == "telegraph":
        # Blade raised high overhead with bright warning edge
        d.line([(28 + ox, 25 + oy), (16 + ox, 4 + oy)], fill=INK, width=5)
        d.line([(28 + ox, 25 + oy), (16 + ox, 5 + oy)], fill="#d3c6ba", width=3)
        d.line([(25 + ox, 19 + oy), (17 + ox, 5 + oy)], fill="#fff0c8", width=1)
        d.ellipse((12 + ox, 1 + oy, 20 + ox, 9 + oy), outline="#f5bb77")
    elif pose == "attack":
        # Full forward cleave thrust
        d.line([(32 + ox, 28 + oy), (53, 30 + oy)], fill=INK, width=5)
        d.line([(32 + ox, 28 + oy), (52, 30 + oy)], fill="#d3c6ba", width=3)
        d.line([(35 + ox, 27 + oy), (52, 29 + oy)], fill="#fff0c8", width=1)
        d.line([(33 + ox, 24 + oy), (33 + ox, 34 + oy)], fill="#d3a06e", width=2)
    elif pose == "recover":
        # Blade lowered forward after follow-through
        d.line([(31 + ox, 34 + oy), (49, 49 + oy)], fill=INK, width=5)
        d.line([(31 + ox, 34 + oy), (48, 48 + oy)], fill="#9c9398", width=3)
    else:
        # Guarding side blade
        d.line([(32 + ox, 30 + oy), (46 + ox, 18 + oy)], fill=INK, width=4)
        d.line([(32 + ox, 30 + oy), (45 + ox, 19 + oy)], fill="#c8bbb2", width=2)

    # Hooded iron helm
    plate([(16, 22), (15, 13), (19, 7), (24, 5), (30, 3), (35, 8), (37, 21), (30, 27), (20, 26)], "#7c7585")
    plate([(16, 13), (21, 7), (28, 6), (23, 13), (19, 18)], "#b8a394")
    plate([(22, 16), (37, 13), (36, 20), (23, 21)], INK)
    d.line((28 + ox, 17 + oy, 34 + ox, 16 + oy), fill=visor_color, width=2)

    # Brass-edged shield
    sx = shield_dx
    sy = shield_dy
    d.polygon([(p[0] + ox + sx, p[1] + oy + sy) for p in [(7, 27), (16, 24), (25, 29), (22, 45), (15, 51), (7, 46), (4, 34)]], fill="#a18266", outline=INK)
    d.polygon([(p[0] + ox + sx, p[1] + oy + sy) for p in [(8, 30), (16, 27), (22, 30), (19, 43), (15, 47), (9, 43)]], fill="#424c61", outline=INK)
    d.line((15 + ox + sx, 30 + oy + sy, 13 + ox + sx, 43 + oy + sy), fill="#a68e76", width=2)

    # Jailer key ring
    d.ellipse((27 + ox, 43 + oy, 32 + ox, 48 + oy), outline="#ceaa75")
    for x in (28, 32):
        d.line((x + ox, 47 + oy, x + ox, 54 + oy), fill="#bda077")
        d.line((x + ox, 52 + oy, x + 2 + ox, 52 + oy), fill="#bda077")

    image.save(ART / filename)


def draw_sword_and_effects():
    # Sword sprite (kept for compatibility with setup/prefab)
    image = Image.new("RGBA", (44, 12))
    d = ImageDraw.Draw(image)
    d.polygon([(7, 5), (35, 3), (43, 5), (35, 8), (8, 8)], fill="#d3c6ba", outline=INK)
    d.line((10, 5, 37, 4), fill="#fff0c8")
    d.line((10, 7, 34, 6), fill="#89859b")
    d.rectangle((1, 5, 8, 7), fill="#8f6553")
    d.line((8, 2, 9, 10), fill="#d3a06e", width=2)
    image.save(ART / "sword.png")

    # Crisp 4-frame horizontal crescent slash (64x40, 32 PPU = 2.0 x 1.25 units)
    # Leading bright edge + warm amber/steel body, sweeping and thinning cleanly.
    horiz_frames = [
        # Frame 0: initial burst flash
        ([(4, 34), (24, 29), (46, 17), (59, 4), (62, 10), (54, 24), (36, 34), (10, 37)],
         [(10, 35), (34, 28), (52, 15), (60, 6)], "#fff6dc", "#e5ac69"),
        # Frame 1: wide peak crescent
        ([(2, 35), (20, 31), (42, 20), (57, 5), (63, 12), (55, 27), (35, 36), (6, 38)],
         [(8, 36), (32, 30), (50, 17), (60, 8)], "#ffffff", "#d89a5b"),
        # Frame 2: thinning trailing arc
        ([(16, 34), (36, 26), (52, 13), (60, 6), (62, 11), (50, 24), (30, 33)],
         [(22, 32), (42, 23), (57, 9)], "#ffedc4", "#b87a4a"),
        # Frame 3: dissolving tip wisps
        ([(34, 28), (48, 18), (58, 8), (60, 12), (48, 23)],
         [(38, 26), (53, 13)], "#ecc58e", "#8f5f42"),
    ]
    for i, (poly_pts, line_pts, core, outer) in enumerate(horiz_frames):
        im = Image.new("RGBA", (64, 40))
        d = ImageDraw.Draw(im)
        d.polygon(poly_pts, fill=outer)
        d.line(line_pts, fill=core, width=3 if i < 2 else 2)
        if i == 0:
            im.save(ART / "slash.png")  # preserve legacy slash.png with crisp frame 0
        im.save(ART / f"slash_horiz_{i}.png")

    # Distinct wide dome upward slash (64x48, 32 PPU = 2.0 x 1.5 units — rendered upright when Aim=Up or via rotation)
    # Wait: MeleeHitbox aligns X axis with Aim! So along +X is "forward in Aim direction" and Y is "width".
    # Therefore an X-forward symmetrical crescent arc (pointing +X) works cleanly for Up/Down,
    # while a sweeping asymmetrical crescent works cleanly for Horizontal!
    # Smooth curved crescent arc along +X (for Up / Down directional slashes)
    def make_dome(frame_idx):
        im = Image.new("RGBA", (64, 48))
        d = ImageDraw.Draw(im)
        outer_col = ["#e5ac69", "#cf925d", "#a86f46", "#82553a"][frame_idx]
        core_col = ["#fff6dc", "#ffffff", "#ffedc4", "#ecc58e"][frame_idx]
        span = [1.22, 1.32, 1.15, 0.92][frame_idx]
        thick = [10.0, 12.0, 7.5, 4.5][frame_idx]
        cx, cy = 12.0, 24.0
        rx, ry = 46.0, 21.0
        steps = 18
        outer_pts = []
        inner_pts = []
        core_pts = []
        for s in range(steps + 1):
            a = -span + 2.0 * span * (s / steps)
            taper = max(0.08, math.cos((s / steps - 0.5) * math.pi))
            ox = cx + rx * math.cos(a)
            oy = cy + ry * math.sin(a)
            ix = cx + (rx - thick * taper) * math.cos(a)
            iy = cy + (ry - thick * 0.45 * taper) * math.sin(a)
            outer_pts.append((ox, oy))
            inner_pts.append((ix, iy))
            if 1 <= s <= steps - 1:
                kx = cx + (rx - 2.5) * math.cos(a)
                ky = cy + (ry - 1.2) * math.sin(a)
                core_pts.append((kx, ky))
        d.polygon(outer_pts + list(reversed(inner_pts)), fill=outer_col)
        if len(core_pts) >= 2:
            d.line(core_pts, fill=core_col, width=2)
        im.save(ART / f"slash_dome_{frame_idx}.png")

    for i in range(4):
        make_dome(i)

    # Guard crimson-amber cleave slash (56x36)
    guard_slash_frames = [
        ([(4, 30), (22, 25), (40, 14), (52, 4), (54, 9), (44, 21), (26, 30), (6, 33)],
         [(10, 30), (30, 23), (48, 10)], "#ffe2c4", "#b8453c"),
        ([(12, 29), (30, 22), (45, 11), (52, 6), (53, 10), (42, 21), (24, 29)],
         [(18, 27), (36, 18), (49, 8)], "#ffbd8f", "#943530"),
        ([(28, 24), (42, 15), (50, 9), (51, 12), (40, 20)],
         [(32, 21), (46, 11)], "#d97a54", "#6e2a28"),
    ]
    for i, (poly_pts, line_pts, core, outer) in enumerate(guard_slash_frames):
        im = Image.new("RGBA", (56, 36))
        d = ImageDraw.Draw(im)
        d.polygon(poly_pts, fill=outer)
        d.line(line_pts, fill=core, width=2)
        im.save(ART / f"guard_slash_{i}.png")

    # Spark & sharp hit-cross star
    spark = Image.new("RGBA", (4, 4))
    ImageDraw.Draw(spark).polygon([(0, 2), (2, 0), (3, 1), (2, 3)], fill="#ffffff")
    spark.save(ART / "spark.png")

    cross = Image.new("RGBA", (24, 24))
    dc = ImageDraw.Draw(cross)
    dc.polygon([(11, 0), (13, 0), (14, 10), (23, 11), (23, 13), (14, 14), (13, 23), (11, 23), (10, 14), (0, 13), (0, 11), (10, 10)], fill="#fff2cc")
    dc.polygon([(11, 4), (13, 4), (13, 11), (19, 11), (19, 13), (13, 13), (13, 19), (11, 19), (11, 13), (4, 13), (4, 11), (11, 11)], fill="#ffffff")
    cross.save(ART / "hit_cross.png")


def write_wav(name, samples, sr=32000):
    clipped = np.clip(samples, -0.95, 0.95)
    pcm = (clipped * 32767.0).astype("<i2")
    with wave.open(str(AUDIO / f"{name}.wav"), "wb") as out:
        out.setparams((1, 2, sr, 0, "NONE", "not compressed"))
        out.writeframes(pcm.tobytes())


def synthesize_audio():
    sr = 32000
    rng = np.random.default_rng(231)

    def noise_band(n, low_alpha, high_alpha):
        raw = rng.uniform(-1.0, 1.0, n)
        lp = np.zeros(n)
        hp = np.zeros(n)
        acc = 0.0
        prev_in = 0.0
        prev_hp = 0.0
        for i in range(n):
            acc = acc + low_alpha * (raw[i] - acc)
            lp[i] = acc
            prev_hp = high_alpha * (prev_hp + lp[i] - prev_in)
            prev_in = lp[i]
            hp[i] = prev_hp
        return hp / (np.max(np.abs(hp)) + 1e-6)

    # 1. Player sword swings (fast airy blade whoosh)
    for idx, base_f in enumerate((520.0, 610.0)):
        dur = 0.115
        n = int(sr * dur)
        t = np.arange(n) / sr
        p = t / dur
        env = np.minimum(1.0, t / 0.004) * ((1.0 - p) ** 2.2)
        freq = base_f + 780.0 * p - 240.0 * (p ** 2)
        phase = np.cumsum(2.0 * math.pi * freq / sr)
        air = noise_band(n, 0.35, 0.78)
        sig = (air * 0.78 + np.sin(phase) * 0.18 + np.sin(phase * 1.9) * 0.08) * env * 0.72
        write_wav("swing" if idx == 0 else "swing_alt", sig, sr)

    # 2. Player hit impacts (crisp transient + body punch + steel bite)
    for idx, (f0, ring_f) in enumerate(((210.0, 1180.0), (245.0, 1340.0))):
        dur = 0.15
        n = int(sr * dur)
        t = np.arange(n) / sr
        p = t / dur
        punch_freq = f0 * np.exp(-9.0 * t) + 52.0
        punch = np.sin(np.cumsum(2.0 * math.pi * punch_freq / sr)) * np.exp(-26.0 * t)
        snap = noise_band(n, 0.55, 0.85) * np.exp(-48.0 * t)
        ring = (np.sin(2.0 * math.pi * ring_f * t) * 0.6 + np.sin(2.0 * math.pi * ring_f * 1.47 * t) * 0.4) * np.exp(-34.0 * t)
        sig = (punch * 0.58 + snap * 0.55 + ring * 0.28) * np.minimum(1.0, t / 0.0015)
        sig = np.tanh(sig * 1.35) * 0.82
        write_wav("impact" if idx == 0 else "impact_alt", sig, sr)

    # 3. Pogo bounce impact (bright parry chime + spring bounce)
    dur = 0.165
    n = int(sr * dur)
    t = np.arange(n) / sr
    chime = (
        np.sin(2.0 * math.pi * 760.0 * t) * 0.45
        + np.sin(2.0 * math.pi * 1140.0 * t) * 0.35
        + np.sin(2.0 * math.pi * 1680.0 * t) * 0.20
    ) * np.exp(-24.0 * t)
    sweep_f = 340.0 + 720.0 * (t / dur)
    sweep = np.sin(np.cumsum(2.0 * math.pi * sweep_f / sr)) * np.exp(-16.0 * t) * 0.38
    crack = noise_band(n, 0.6, 0.85) * np.exp(-55.0 * t) * 0.45
    write_wav("pogo", np.tanh((chime + sweep + crack) * 1.2) * 0.78, sr)

    # 4. Killing blow impact (heavier sub-thud + sharp steel ring)
    dur = 0.24
    n = int(sr * dur)
    t = np.arange(n) / sr
    sub_f = 155.0 * np.exp(-11.0 * t) + 38.0
    sub = np.sin(np.cumsum(2.0 * math.pi * sub_f / sr)) * np.exp(-13.0 * t)
    crack = noise_band(n, 0.65, 0.82) * np.exp(-32.0 * t)
    ring = np.sin(2.0 * math.pi * 920.0 * t) * np.exp(-18.0 * t) * 0.35
    write_wav("kill_impact", np.tanh((sub * 0.68 + crack * 0.56 + ring) * 1.35) * 0.85, sr)

    # 5. Dash whoosh
    dur = 0.17
    n = int(sr * dur)
    t = np.arange(n) / sr
    p = t / dur
    env = np.minimum(1.0, t / 0.008) * ((1.0 - p) ** 1.8)
    air = noise_band(n, 0.28, 0.70)
    tone = np.sin(np.cumsum(2.0 * math.pi * (320.0 - 180.0 * p) / sr)) * 0.22
    write_wav("dash", (air * 0.75 + tone) * env * 0.68, sr)

    # 6. Guard telegraph glint (sharp metallic blade-draw cue)
    dur = 0.145
    n = int(sr * dur)
    t = np.arange(n) / sr
    env = np.minimum(1.0, t / 0.006) * np.exp(-19.0 * t)
    scrape = noise_band(n, 0.70, 0.92) * 0.36
    glint = (np.sin(2.0 * math.pi * 1040.0 * t) * 0.5 + np.sin(2.0 * math.pi * 1560.0 * t) * 0.35)
    write_wav("guard_telegraph", (glint + scrape) * env * 0.68, sr)

    # 7. Guard cleave swing (heavier low-mid iron whoosh)
    dur = 0.15
    n = int(sr * dur)
    t = np.arange(n) / sr
    p = t / dur
    env = np.minimum(1.0, t / 0.006) * ((1.0 - p) ** 1.9)
    air = noise_band(n, 0.22, 0.65)
    low = np.sin(np.cumsum(2.0 * math.pi * (280.0 - 120.0 * p) / sr)) * 0.32
    write_wav("guard_swing", (air * 0.72 + low) * env * 0.72, sr)

    # 8. Guard death (armor clatter + dull collapse thud + ash hiss)
    dur = 0.34
    n = int(sr * dur)
    t = np.arange(n) / sr
    thud = np.sin(np.cumsum(2.0 * math.pi * (120.0 * np.exp(-8.0 * t) + 36.0) / sr)) * np.exp(-10.0 * t)
    clatter = (
        np.sin(2.0 * math.pi * 640.0 * t) * np.exp(-28.0 * np.maximum(0.0, t - 0.03)) * (t >= 0.03)
        + np.sin(2.0 * math.pi * 810.0 * t) * np.exp(-32.0 * np.maximum(0.0, t - 0.09)) * (t >= 0.09)
    ) * 0.28
    hiss = noise_band(n, 0.40, 0.75) * np.exp(-11.0 * t) * 0.45
    write_wav("guard_death", np.tanh((thud * 0.65 + clatter + hiss) * 1.2) * 0.80, sr)

    # 9. Player hurt (heavy dull impact + warning crack)
    dur = 0.19
    n = int(sr * dur)
    t = np.arange(n) / sr
    thud = np.sin(np.cumsum(2.0 * math.pi * (175.0 * np.exp(-14.0 * t) + 48.0) / sr)) * np.exp(-16.0 * t)
    crunch = noise_band(n, 0.35, 0.70) * np.exp(-24.0 * t)
    buzz = np.sin(2.0 * math.pi * 195.0 * t) * np.exp(-22.0 * t) * 0.30
    write_wav("player_hurt", np.tanh((thud * 0.65 + crunch * 0.50 + buzz) * 1.3) * 0.82, sr)


def main():
    draw_guard("guard.png")
    draw_guard("guard_walk_0.png", leg_l=8, leg_r=36, bob=1, lean=1, shield_dx=1)
    draw_guard("guard_walk_1.png", leg_l=14, leg_r=30, bob=0, lean=1, shield_dx=1)
    draw_guard("guard_walk_2.png", leg_l=24, leg_r=22, bob=-1, lean=1, shield_dx=0)
    draw_guard("guard_walk_3.png", leg_l=18, leg_r=28, bob=0, lean=1, shield_dx=1)
    draw_guard("guard_telegraph.png", leg_l=10, leg_r=35, bob=2, lean=-2, shield_dx=2, shield_dy=-2, visor_color="#ffd17a", pose="telegraph")
    draw_guard("guard_attack.png", leg_l=9, leg_r=38, bob=2, lean=4, shield_dx=-1, shield_dy=1, visor_color="#ff9966", pose="attack")
    draw_guard("guard_recover.png", leg_l=10, leg_r=36, bob=3, lean=3, shield_dx=0, shield_dy=3, visor_color="#e8a16b", pose="recover")
    draw_guard("guard_hurt.png", leg_l=13, leg_r=33, bob=1, lean=-4, shield_dx=-2, shield_dy=-1, visor_color="#ffffff", pose="idle")
    draw_guard("guard_death_0.png", leg_l=12, leg_r=33, bob=3, lean=-3, shield_dx=-2, shield_dy=2, pose="recover", collapse=4)
    draw_guard("guard_death_1.png", leg_l=12, leg_r=33, bob=4, lean=-4, shield_dx=-3, shield_dy=4, pose="recover", collapse=13)

    draw_sword_and_effects()
    synthesize_audio()


if __name__ == "__main__":
    main()
