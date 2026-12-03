"""Generate Forgotten Prison modular tileset, parallax layers, and animated decorations via the Aseprite pipeline."""

from __future__ import annotations

import math
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw

from ashbound_art import (
    ART_OUT,
    PAL,
    bayer4,
    height_to_normal,
    outline_rgba,
    save_aseprite_animation,
    save_aseprite_asset,
)


def make_canvas(w: int, h: int):
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    height = np.zeros((h, w), dtype=np.float32)
    emis = np.zeros((h, w, 4), dtype=np.uint8)
    return rgba, height, emis


def put(rgba: np.ndarray, x: int, y: int, col) -> None:
    h, w, _ = rgba.shape
    if 0 <= x < w and 0 <= y < h:
        rgba[y, x] = col


def fill_rect(rgba: np.ndarray, x0: int, y0: int, x1: int, y1: int, col) -> None:
    h, w, _ = rgba.shape
    x0, y0 = max(0, x0), max(0, y0)
    x1, y1 = min(w, x1), min(h, y1)
    if x1 > x0 and y1 > y0:
        rgba[y0:y1, x0:x1] = col


def fill_height(height: np.ndarray, x0: int, y0: int, x1: int, y1: int, val: float) -> None:
    h, w = height.shape
    x0, y0 = max(0, x0), max(0, y0)
    x1, y1 = min(w, x1), min(h, y1)
    if x1 > x0 and y1 > y0:
        height[y0:y1, x0:x1] = val


def paint_stone_block(
    rgba: np.ndarray,
    height: np.ndarray,
    x0: int,
    y0: int,
    x1: int,
    y1: int,
    rng: Random,
    tones=("stone_1", "stone_2", "stone_3"),
    hi="stone_4",
    dk="stone_0",
    base_h: float = 0.65,
) -> None:
    fill_rect(rgba, x0, y0, x1, y1, PAL[dk])
    fill_height(height, x0, y0, x1, y1, base_h * 0.35)
    bx0, by0, bx1, by1 = x0 + 1, y0 + 1, x1 - 1, y1 - 1
    if bx1 <= bx0 or by1 <= by0:
        return
    base_tone = rng.choice(tones)
    fill_rect(rgba, bx0, by0, bx1, by1, PAL[base_tone])
    fill_height(height, bx0, by0, bx1, by1, base_h)

    # Top and left bevel highlights
    for x in range(bx0, bx1):
        if rng.random() > 0.15:
            put(rgba, x, by0, PAL[hi])
            height[by0, x] = base_h + 0.18
    for y in range(by0, by1):
        if rng.random() > 0.25:
            put(rgba, bx0, y, PAL[hi])
            height[y, bx0] = base_h + 0.12

    # Bottom and right shadow bevel
    for x in range(bx0, bx1):
        put(rgba, x, by1 - 1, PAL[dk])
        height[by1 - 1, x] = base_h * 0.5
    for y in range(by0, by1):
        put(rgba, bx1 - 1, y, PAL[dk])
        height[y, bx1 - 1] = base_h * 0.55

    # Surface grain & dithered weathering
    for y in range(by0 + 1, by1 - 1):
        for x in range(bx0 + 1, bx1 - 1):
            n = rng.random()
            if n < 0.09:
                put(rgba, x, y, PAL[dk])
                height[y, x] = base_h - 0.12
            elif n < 0.18 and bayer4(x, y) > 0.45:
                put(rgba, x, y, PAL[tones[-1]])
                height[y, x] = base_h + 0.05

    # Occasional chip / crack
    if rng.random() < 0.45 and (bx1 - bx0) > 6 and (by1 - by0) > 5:
        cx = rng.randint(bx0 + 2, bx1 - 3)
        cy = rng.randint(by0 + 1, by1 - 3)
        put(rgba, cx, cy, PAL["abyss_2"])
        put(rgba, cx + 1, cy + 1, PAL["abyss_2"])
        height[cy, cx] = base_h * 0.25
        height[cy + 1, min(bx1 - 1, cx + 1)] = base_h * 0.25


def make_tileset() -> None:
    rng = Random(901)

    def build_stone_body(variant: int, dark_core: bool = False, cracked: bool = False, iron_band: bool = False):
        rgba, height, _ = make_canvas(32, 32)
        if dark_core:
            tones = ("abyss_1", "abyss_2", "abyss_3")
            hi, dk, bh = "stone_0", "abyss_0", 0.32
        else:
            tones = ("stone_1", "stone_2", "stone_3")
            hi, dk, bh = "stone_4", "stone_0", 0.68

        # Two staggered horizontal masonry courses (16px each)
        rows = [(0, 16, 0 if variant % 2 == 0 else -8), (16, 32, -8 if variant % 2 == 0 else 0)]
        for r_idx, (y0, y1, x_shift) in enumerate(rows):
            widths = [16, 16] if (variant + r_idx) % 2 == 0 else [12, 20]
            x = x_shift
            while x < 32:
                w = widths[(abs(x) // 8) % len(widths)]
                x0 = max(0, x)
                x1 = min(32, x + w)
                if x1 > x0:
                    paint_stone_block(rgba, height, x0, y0, x1, y1, rng, tones=tones, hi=hi, dk=dk, base_h=bh)
                x += w

        if cracked:
            pts = [(6, 4), (7, 5), (7, 7), (9, 8), (10, 11), (10, 14), (12, 16), (13, 19), (12, 22)]
            for px, py in pts:
                put(rgba, px, py, PAL["abyss_0"])
                put(rgba, px + 1, py, PAL["stone_4"])
                height[py, px] = 0.12

        if iron_band:
            fill_rect(rgba, 0, 12, 32, 19, PAL["iron_0"])
            fill_rect(rgba, 0, 13, 32, 18, PAL["iron_2"])
            fill_rect(rgba, 0, 13, 32, 14, PAL["iron_4"])
            fill_rect(rgba, 0, 17, 32, 18, PAL["iron_1"])
            height[12:19, :] = 0.85
            height[13, :] = 0.96
            for rx in (4, 12, 20, 28):
                fill_rect(rgba, rx, 14, rx + 2, 17, PAL["brass_2"])
                put(rgba, rx, 14, PAL["brass_hi"])
                height[14:17, rx : rx + 2] = 1.0

        img = Image.fromarray(rgba, mode="RGBA")
        norm = height_to_normal(height, rgba[..., 3], strength=2.4, bevel_edge=False)
        suffix = (
            f"core_{variant}"
            if dark_core
            else "cracked"
            if cracked
            else "iron"
            if iron_band
            else f"body_{variant}"
        )
        save_aseprite_asset("Environment", f"tile_{suffix}", img, normal=norm)

    for v in range(4):
        build_stone_body(v)
    for v in range(2):
        build_stone_body(v, dark_core=True)
    build_stone_body(0, cracked=True)
    build_stone_body(1, iron_band=True)

    # Walkable top cap variants (32x32: top 7px ornate beveled walkable slab + 25px supporting masonry)
    for v in range(4):
        rgba, height, _ = make_canvas(32, 32)
        # Lower stone masonry (subtle mortar so floor reads as cohesive weathered rock)
        paint_stone_block(rgba, height, 0, 8, 17, 20, rng, tones=("stone_0", "stone_1", "stone_2"), hi="stone_3", dk="abyss_2", base_h=0.62)
        paint_stone_block(rgba, height, 17, 8, 32, 20, rng, tones=("stone_0", "stone_1", "stone_2"), hi="stone_3", dk="abyss_2", base_h=0.62)
        paint_stone_block(rgba, height, 0, 20, 11, 32, rng, tones=("stone_0", "stone_1", "stone_2"), hi="stone_3", dk="abyss_2", base_h=0.62)
        paint_stone_block(rgba, height, 11, 20, 26, 32, rng, tones=("stone_0", "stone_1", "stone_2"), hi="stone_3", dk="abyss_2", base_h=0.62)
        paint_stone_block(rgba, height, 26, 20, 32, 32, rng, tones=("stone_0", "stone_1", "stone_2"), hi="stone_3", dk="abyss_2", base_h=0.62)

        # Warm ash/taupe bevel walkable cap (rows 0..7)
        fill_rect(rgba, 0, 0, 32, 8, PAL["lip_0"])
        fill_rect(rgba, 0, 1, 32, 6, PAL["lip_2"])
        fill_rect(rgba, 0, 0, 32, 2, PAL["lip_3"])
        fill_rect(rgba, 0, 0, 32, 1, PAL["lip_hi"])
        # Undercut shadow lip
        fill_rect(rgba, 0, 7, 32, 9, PAL["ink"])
        height[0:8, :] = 0.92
        height[0:2, :] = 1.0
        height[7:9, :] = 0.25

        # Stone slab vertical joints and chips along cap
        for jx in (8 * ((v % 2) + 1), 24 - (v % 2) * 3):
            fill_rect(rgba, jx, 0, jx + 1, 7, PAL["lip_0"])
            put(rgba, jx + 1, 1, PAL["lip_hi"])
            height[0:7, jx] = 0.45
        for c in range(3):
            cx = (v * 9 + c * 11 + 3) % 30 + 1
            put(rgba, cx, 0, PAL["lip_2"])
            put(rgba, cx, 3, PAL["lip_1"])
            height[0, cx] = 0.72
            if v == 2 and c == 1:
                # Subtle damp moss accent on one variant
                fill_rect(rgba, cx - 1, 5, cx + 3, 7, PAL["teal_0"])
                put(rgba, cx, 4, PAL["teal_1"])

        img = Image.fromarray(rgba, mode="RGBA")
        norm = height_to_normal(height, rgba[..., 3], strength=2.6, bevel_edge=False)
        save_aseprite_asset("Environment", f"tile_top_{v}", img, normal=norm)

    # Top-left & Top-right corner caps + left/right wall edges + underside corbel tiles
    for side in ("left", "right"):
        rgba, height, _ = make_canvas(32, 32)
        paint_stone_block(rgba, height, 0, 8, 32, 20, rng, base_h=0.62)
        paint_stone_block(rgba, height, 0, 20, 32, 32, rng, base_h=0.62)
        fill_rect(rgba, 0, 0, 32, 8, PAL["lip_0"])
        fill_rect(rgba, 0, 1, 32, 6, PAL["lip_2"])
        fill_rect(rgba, 0, 0, 32, 2, PAL["lip_3"])
        fill_rect(rgba, 0, 0, 32, 1, PAL["lip_hi"])
        fill_rect(rgba, 0, 7, 32, 9, PAL["ink"])
        height[0:8, :] = 0.92
        height[0:2, :] = 1.0
        # Edge bevel
        ex = 0 if side == "left" else 31
        ex_in = 1 if side == "left" else 30
        fill_rect(rgba, ex, 0, ex + 1, 32, PAL["ink"])
        fill_rect(rgba, ex_in, 1, ex_in + 1, 32, PAL["lip_3"] if side == "left" else PAL["stone_0"])
        height[:, ex] = 0.2
        height[:, ex_in] = 0.85 if side == "left" else 0.45
        # Corner chamfer pixel
        put(rgba, ex, 0, (0, 0, 0, 0))
        put(rgba, ex_in, 0, PAL["lip_hi"])
        img = Image.fromarray(rgba, mode="RGBA")
        norm = height_to_normal(height, rgba[..., 3], strength=2.6, bevel_edge=False)
        save_aseprite_asset("Environment", f"tile_top_{side}", img, normal=norm)

        # Vertical wall edge tile
        w_rgba, w_h, _ = make_canvas(32, 32)
        paint_stone_block(w_rgba, w_h, 0, 0, 32, 16, rng, base_h=0.66)
        paint_stone_block(w_rgba, w_h, 0, 16, 32, 32, rng, base_h=0.66)
        fill_rect(w_rgba, ex, 0, ex + 1, 32, PAL["ink"])
        fill_rect(w_rgba, ex_in, 0, ex_in + 1, 32, PAL["stone_hi"] if side == "left" else PAL["abyss_2"])
        w_h[:, ex] = 0.15
        img_w = Image.fromarray(w_rgba, mode="RGBA")
        norm_w = height_to_normal(w_h, w_rgba[..., 3], strength=2.4, bevel_edge=False)
        save_aseprite_asset("Environment", f"tile_wall_{side}", img_w, normal=norm_w)

    # Underside platform edge (beveled stone soffit + iron brackets)
    for v in range(2):
        rgba, height, _ = make_canvas(32, 32)
        paint_stone_block(rgba, height, 0, 0, 16, 26, rng, base_h=0.62)
        paint_stone_block(rgba, height, 16, 0, 32, 26, rng, base_h=0.62)
        fill_rect(rgba, 0, 26, 32, 31, PAL["stone_0"])
        fill_rect(rgba, 0, 31, 32, 32, PAL["ink"])
        height[26:32, :] = 0.3
        # Corbel / iron bracket
        bx = 4 if v == 0 else 16
        fill_rect(rgba, bx, 20, bx + 10, 31, PAL["iron_1"])
        fill_rect(rgba, bx + 1, 21, bx + 9, 29, PAL["iron_2"])
        fill_rect(rgba, bx + 2, 22, bx + 4, 24, PAL["brass_2"])
        height[20:31, bx : bx + 10] = 0.88
        img = Image.fromarray(rgba, mode="RGBA")
        norm = height_to_normal(height, rgba[..., 3], strength=2.4, bevel_edge=False)
        save_aseprite_asset("Environment", f"tile_under_{v}", img, normal=norm)

    # Thin platform slab (32x16 for 0.5u–0.75u platforms if needed as single-row sprite)
    rgba, height, _ = make_canvas(32, 24)
    fill_rect(rgba, 0, 0, 32, 7, PAL["lip_0"])
    fill_rect(rgba, 0, 1, 32, 5, PAL["lip_2"])
    fill_rect(rgba, 0, 0, 32, 2, PAL["lip_3"])
    fill_rect(rgba, 0, 0, 32, 1, PAL["lip_hi"])
    fill_rect(rgba, 0, 6, 32, 8, PAL["ink"])
    paint_stone_block(rgba, height, 0, 8, 16, 20, rng, base_h=0.65)
    paint_stone_block(rgba, height, 16, 8, 32, 20, rng, base_h=0.65)
    fill_rect(rgba, 0, 20, 32, 23, PAL["stone_0"])
    fill_rect(rgba, 0, 23, 32, 24, PAL["ink"])
    height[0:7, :] = 0.95
    height[20:24, :] = 0.3
    img = Image.fromarray(rgba, mode="RGBA")
    norm = height_to_normal(height, rgba[..., 3], strength=2.6, bevel_edge=False)
    save_aseprite_asset("Environment", "tile_slab", img, normal=norm)


def make_parallax_layers() -> None:
    rng = Random(1204)

    # 1. Far abyssal cavern & Gothic prison silhouettes (960x448, horizontally seamless)
    fw, fh = 960, 448
    far = Image.new("RGBA", (fw, fh))
    fd = ImageDraw.Draw(far)
    for y in range(fh):
        t = y / fh
        # Subtle atmospheric gradient with cool slate-indigo horizon haze
        haze = math.exp(-((y - 210) / 130.0) ** 2)
        r = int(11 + 8 * t + 10 * haze)
        g = int(13 + 9 * t + 14 * haze)
        b = int(22 + 13 * t + 20 * haze)
        fd.line((0, y, fw, y), fill=(r, g, b, 255))

    # Diagonal cold volumetric light shafts from upper dungeon grates
    shaft_layer = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shaft_layer)
    for sx in (110, 390, 690):
        pts = [(sx, 0), (sx + 78, 0), (sx + 190, fh), (sx + 55, fh)]
        sd.polygon(pts, fill=(46, 62, 92, 26))
        sd.polygon([(sx + 18, 0), (sx + 56, 0), (sx + 145, fh), (sx + 82, fh)], fill=(64, 86, 122, 18))
    far = Image.alpha_composite(far, shaft_layer)
    fd = ImageDraw.Draw(far)

    # Distant monumental Gothic towers, bridges & cavernous ribs (seamless wrap mod fw)
    for tx in (40, 220, 460, 660, 840):
        tw = rng.choice((72, 92, 64))
        top_y = rng.randint(52, 118)
        fd.rectangle((tx, top_y, tx + tw, fh), fill=(18, 22, 37, 255))
        fd.line((tx, top_y, tx, fh), fill=(26, 32, 52, 255), width=2)
        # Weathered horizontal stone courses on far towers
        for ty in range(top_y + 12, fh, 16):
            fd.line((tx + 2, ty, tx + tw - 2, ty), fill=(14, 17, 29, 255))
            for bx in range(tx + ((ty // 16) % 2) * 14, tx + tw - 4, 28):
                fd.line((bx, ty, bx, ty + 16), fill=(14, 17, 29, 255))
        # Battlement / spire
        fd.polygon([(tx - 4, top_y), (tx + tw // 2, top_y - 34), (tx + tw + 4, top_y)], fill=(15, 19, 32, 255))
        fd.line([(tx - 4, top_y), (tx + tw // 2, top_y - 34)], fill=(28, 34, 54, 255), width=1)
        # Distant narrow barred lancet window with cold faint blue glow
        wx = tx + tw // 2 - 6
        wy = top_y + 38
        fd.polygon([(wx, wy + 46), (wx, wy + 12), (wx + 6, wy), (wx + 12, wy + 12), (wx + 12, wy + 46)], fill=(44, 62, 92, 255))
        fd.line((wx + 6, wy + 4, wx + 6, wy + 46), fill=(17, 21, 35, 255), width=2)
        for by in range(wy + 16, wy + 44, 10):
            fd.line((wx, by, wx + 12, by), fill=(17, 21, 35, 255), width=1)

    # Far arch bridge across mid-height
    bridge_y = 268
    fd.rectangle((0, bridge_y, fw, bridge_y + 18), fill=(19, 23, 38, 255))
    for bx in range(0, fw, 96):
        fd.pieslice((bx + 10, bridge_y + 18, bx + 86, bridge_y + 92), 180, 360, fill=(14, 17, 29, 255))
        fd.rectangle((bx, bridge_y + 18, bx + 12, fh), fill=(19, 23, 38, 255))

    # Stalactites along ceiling
    for sx in range(0, fw, 24):
        sh = rng.randint(14, 52)
        fd.polygon([(sx, 0), (sx + rng.randint(10, 22), 0), (sx + 7, sh)], fill=(13, 16, 27, 255))

    save_aseprite_asset("Environment", "parallax_far", far)

    # 2. Midground Gothic prison bays, cell bars, chains & stone arches (768x416, transparent openings!)
    mw, mh = 768, 416
    rgba, height, _ = make_canvas(mw, mh)
    mid_img = Image.new("RGBA", (mw, mh), (0, 0, 0, 0))
    md = ImageDraw.Draw(mid_img)

    bay_w = 192
    for bay in range(mw // bay_w):
        cx = bay * bay_w + bay_w // 2
        # Stone pier columns
        md.rectangle((bay * bay_w, 0, bay * bay_w + 22, mh), fill=PAL["abyss_3"])
        md.rectangle((bay * bay_w + 22, 0, bay * bay_w + 26, mh), fill=PAL["stone_0"])
        md.rectangle((bay * bay_w + bay_w - 22, 0, bay * bay_w + bay_w, mh), fill=PAL["abyss_3"])
        md.rectangle((bay * bay_w + bay_w - 26, 0, bay * bay_w + bay_w - 22, mh), fill=PAL["abyss_1"])
        # Masonry mortar ticks on piers
        for py in range(16, mh, 24):
            md.line((bay * bay_w + 2, py, bay * bay_w + 24, py), fill=PAL["abyss_1"])
            md.line((bay * bay_w + bay_w - 24, py, bay * bay_w + bay_w - 2, py), fill=PAL["abyss_1"])

        # Pointed Gothic upper spandrel
        md.polygon(
            [
                (bay * bay_w, 0),
                (bay * bay_w + bay_w, 0),
                (bay * bay_w + bay_w, 138),
                (cx + 68, 128),
                (cx + 46, 72),
                (cx, 38),
                (cx - 46, 72),
                (cx - 68, 128),
                (bay * bay_w, 138),
            ],
            fill=PAL["abyss_2"],
        )
        # Arch trim rim
        md.line(
            [(cx - 68, 128), (cx - 46, 72), (cx, 38), (cx + 46, 72), (cx + 68, 128)],
            fill=PAL["stone_1"],
            width=4,
        )

        # Distant barred cell gallery inside bay (leaving upper arch open to show far layer!)
        md.rectangle((cx - 68, 186, cx + 68, 198), fill=PAL["abyss_3"])
        md.line((cx - 68, 186, cx + 68, 186), fill=PAL["stone_1"], width=2)
        for bx in range(cx - 56, cx + 60, 16):
            md.rectangle((bx, 198, bx + 3, 380), fill=(24, 28, 42, 235))
            md.line((bx, 198, bx, 380), fill=(46, 52, 74, 210))
        for ry in (240, 298, 356):
            md.rectangle((cx - 66, ry, cx + 66, ry + 3), fill=(21, 24, 37, 235))

        # Hanging background chain in bay
        ch_x = cx + (-28 if bay % 2 == 0 else 32)
        ch_end = 135 + (bay * 37) % 75
        for cy in range(44, ch_end, 10):
            md.rectangle((ch_x - 2, cy, ch_x + 2, cy + 7), outline=PAL["stone_0"])
        md.ellipse((ch_x - 4, ch_end, ch_x + 4, ch_end + 8), outline=PAL["stone_1"])

    # Compute subtle normal map for midground arches
    m_arr = np.array(mid_img, dtype=np.uint8)
    m_h = np.where(m_arr[..., 3] > 0, 0.55, 0.0).astype(np.float32)
    m_norm = height_to_normal(m_h, m_arr[..., 3], strength=1.6, bevel_edge=True)
    save_aseprite_asset("Environment", "parallax_mid", mid_img, normal=m_norm)


def make_decorations_and_lights() -> None:
    rng = Random(2044)

    # 1. Wall Torch Sconce (20x32)
    rgba, height, _ = make_canvas(20, 32)
    d = ImageDraw.Draw(Image.fromarray(rgba))
    # Use PIL draw on an Image then convert
    im = Image.new("RGBA", (20, 32))
    dr = ImageDraw.Draw(im)
    # Iron wall backplate + rivets
    dr.rectangle((7, 14, 12, 29), fill=PAL["iron_1"], outline=PAL["ink"])
    dr.point((9, 16), fill=PAL["brass_2"])
    dr.point((9, 26), fill=PAL["brass_2"])
    # Bracket arm
    dr.polygon([(8, 22), (14, 15), (15, 17), (10, 24)], fill=PAL["iron_2"], outline=PAL["ink"])
    # Torch wood shaft & iron cup
    dr.polygon([(7, 9), (12, 9), (11, 22), (8, 22)], fill=PAL["wood_2"], outline=PAL["ink"])
    dr.rectangle((6, 7, 13, 11), fill=PAL["iron_3"], outline=PAL["ink"])
    dr.line((7, 8, 12, 8), fill=PAL["iron_hi"])
    arr = np.array(im, dtype=np.uint8)
    hmap = np.where(arr[..., 3] > 0, 0.72, 0.0).astype(np.float32)
    norm = height_to_normal(hmap, arr[..., 3], strength=2.4)
    save_aseprite_asset("Environment", "torch_sconce", im, normal=norm)

    # 2. Animated 4-frame Torch Flame (24x32, with HDR _e.png emission map!)
    flame_frames = []
    for f in range(4):
        fl = Image.new("RGBA", (24, 32))
        fd = ImageDraw.Draw(fl)
        em = Image.new("RGBA", (24, 32))
        ed = ImageDraw.Draw(em)
        sway = (-1, 1, 2, -1)[f]
        tip_y = (3, 1, 4, 2)[f]
        outer_pts = [
            (7, 24), (5, 17), (8 + sway, 10), (11 + sway, tip_y),
            (15 + sway, 11), (18, 17), (16, 24), (12, 27),
        ]
        mid_pts = [
            (8, 23), (7, 17), (10 + sway, 11), (12 + sway, tip_y + 4),
            (15 + sway, 14), (15, 22), (12, 25),
        ]
        core_pts = [
            (10, 23), (9, 18), (12 + sway // 2, 13), (14, 19), (12, 24),
        ]
        fd.polygon(outer_pts, fill=PAL["ember_1"])
        fd.polygon(mid_pts, fill=PAL["ember_3"])
        fd.polygon(core_pts, fill=PAL["ember_core"])
        # Floating spark pixel per frame
        sp_y = (6 - f) % 8 + 1
        fd.point((10 + f * 2, sp_y), fill=PAL["ember_4"])

        ed.polygon(mid_pts, fill=PAL["ember_3"])
        ed.polygon(core_pts, fill=PAL["ember_core"])
        ed.point((10 + f * 2, sp_y), fill=PAL["ember_core"])
        flame_frames.append((fl, None, em, 110))

    save_aseprite_animation(
        "Environment",
        "torch_flame",
        {"burn": flame_frames},
        export_individual_frames={"burn": [f"torch_flame_{i}" for i in range(4)]},
    )

    # 3. Gothic Stone Pillar (32x128, normal mapped)
    pil = Image.new("RGBA", (32, 128))
    pd = ImageDraw.Draw(pil)
    # Capital & plinth
    pd.rectangle((2, 0, 29, 14), fill=PAL["stone_1"], outline=PAL["ink"])
    pd.rectangle((5, 14, 26, 20), fill=PAL["stone_2"], outline=PAL["ink"])
    pd.line((4, 2, 27, 2), fill=PAL["stone_hi"])
    # Shaft
    pd.rectangle((7, 20, 24, 110), fill=PAL["stone_1"], outline=PAL["ink"])
    for fx in (10, 14, 18, 21):
        pd.line((fx, 21, fx, 109), fill=PAL["stone_0"])
        pd.line((fx + 1, 21, fx + 1, 109), fill=PAL["stone_3"])
    for cy in (36, 58, 82, 98):
        pd.line((8, cy, 23, cy), fill=PAL["abyss_2"])
    # Plinth
    pd.rectangle((4, 110, 27, 118), fill=PAL["stone_2"], outline=PAL["ink"])
    pd.rectangle((1, 118, 30, 127), fill=PAL["stone_1"], outline=PAL["ink"])
    pd.line((2, 119, 29, 119), fill=PAL["stone_4"])
    p_arr = np.array(pil, dtype=np.uint8)
    p_h = np.where(p_arr[..., 3] > 0, 0.65, 0.0).astype(np.float32)
    p_h[:, 11:20] += 0.16
    p_norm = height_to_normal(p_h, p_arr[..., 3], strength=2.6)
    save_aseprite_asset("Environment", "pillar_column", pil, normal=p_norm)

    # 4. Recessed Prison Cell Door (52x72, normal mapped)
    cell = Image.new("RGBA", (52, 72))
    cd = ImageDraw.Draw(cell)
    arch_pts = [(3, 71), (3, 24), (10, 11), (26, 2), (42, 11), (49, 24), (49, 71)]
    cd.polygon(arch_pts, fill=PAL["stone_1"], outline=PAL["ink"])
    cd.line(arch_pts[:-1], fill=PAL["stone_4"], width=1)
    inner_pts = [(9, 70), (9, 26), (14, 16), (26, 9), (38, 16), (43, 26), (43, 70)]
    cd.polygon(inner_pts, fill=PAL["abyss_0"], outline=PAL["iron_2"])
    for bx in range(13, 41, 6):
        cd.rectangle((bx, 18, bx + 2, 69), fill=PAL["iron_1"])
        cd.line((bx, 18, bx, 69), fill=PAL["iron_3"])
    for ry in (30, 48, 62):
        cd.rectangle((9, ry, 42, ry + 2), fill=PAL["iron_0"])
        for rx in range(13, 41, 12):
            cd.point((rx + 1, ry + 1), fill=PAL["rust_3"])
    c_arr = np.array(cell, dtype=np.uint8)
    c_h = np.where(c_arr[..., 3] > 0, 0.55, 0.0).astype(np.float32)
    c_norm = height_to_normal(c_h, c_arr[..., 3], strength=2.2)
    save_aseprite_asset("Environment", "cell_door_bg", cell, normal=c_norm)

    # 5. Hanging Iron Chains (16x96 & 16x48 + Foreground 20x128)
    for cname, ch_h, fg_mode in [("chain_long", 96, False), ("chain_short", 48, False), ("fg_chain", 128, True)]:
        ch = Image.new("RGBA", (20 if fg_mode else 16, ch_h))
        chd = ImageDraw.Draw(ch)
        cx = 10 if fg_mode else 8
        c_dark = PAL["abyss_0"] if fg_mode else PAL["iron_0"]
        c_mid = PAL["abyss_2"] if fg_mode else PAL["iron_2"]
        c_hi = PAL["iron_1"] if fg_mode else PAL["iron_4"]
        for y in range(0, ch_h - 14, 10):
            if (y // 10) % 2 == 0:
                chd.rectangle((cx - 3, y, cx + 3, y + 8), outline=c_dark, width=1)
                chd.rectangle((cx - 2, y + 1, cx + 2, y + 7), outline=c_mid, width=1)
                chd.point((cx - 2, y + 2), fill=c_hi)
            else:
                chd.rectangle((cx - 1, y - 1, cx + 1, y + 9), fill=c_mid, outline=c_dark)
                chd.line((cx, y, cx, y + 7), fill=c_hi)
        # Shackle/hook end
        ey = ch_h - 13
        chd.ellipse((cx - 5, ey, cx + 5, ey + 10), outline=c_dark, width=2)
        chd.arc((cx - 4, ey + 1, cx + 4, ey + 9), 180, 360, fill=c_hi, width=1)
        ch_arr = np.array(ch, dtype=np.uint8)
        ch_norm = None if fg_mode else height_to_normal(
            np.where(ch_arr[..., 3] > 0, 0.78, 0.0).astype(np.float32), ch_arr[..., 3], strength=2.6
        )
        save_aseprite_asset("Environment", cname, ch, normal=ch_norm)

    # 6. Tattered Banners (Combat crimson & Warden gold-sigil)
    for bname, bw, bh, sigil_col in [("banner_tattered", 28, 68, "brass_2"), ("banner_warden", 32, 84, "ember_3")]:
        bn = Image.new("RGBA", (bw, bh))
        bd = ImageDraw.Draw(bn)
        be = Image.new("RGBA", (bw, bh))
        bed = ImageDraw.Draw(be)
        # Brass crossbar
        bd.rectangle((1, 2, bw - 2, 5), fill=PAL["iron_2"], outline=PAL["ink"])
        bd.rectangle((0, 1, 3, 6), fill=PAL["brass_3"], outline=PAL["ink"])
        bd.rectangle((bw - 4, 1, bw - 1, 6), fill=PAL["brass_3"], outline=PAL["ink"])
        # Cloth body with tattered bottom
        cloth_pts = [
            (4, 6), (bw - 5, 6), (bw - 5, bh - 12),
            (bw * 3 // 4, bh - 2), (bw // 2 + 2, bh - 16),
            (bw // 2 - 2, bh - 4), (bw // 4, bh - 18), (4, bh - 8),
        ]
        bd.polygon(cloth_pts, fill=PAL["cloak_1"], outline=PAL["ink"])
        # Fold shading
        bd.line((8, 8, 8, bh - 14), fill=PAL["cloak_2"], width=2)
        bd.line((bw - 9, 8, bw - 9, bh - 16), fill=PAL["cloak_0"], width=2)
        # Center diamond/chain emblem
        mx, my = bw // 2, bh // 3
        bd.polygon([(mx, my - 8), (mx + 6, my), (mx, my + 8), (mx - 6, my)], fill=PAL[sigil_col], outline=PAL["ink"])
        if bname == "banner_warden":
            bed.polygon([(mx, my - 5), (mx + 3, my), (mx, my + 5), (mx - 3, my)], fill=PAL["ember_3"])
        bn_arr = np.array(bn, dtype=np.uint8)
        bn_norm = height_to_normal(np.where(bn_arr[..., 3] > 0, 0.5, 0.0).astype(np.float32), bn_arr[..., 3], strength=1.8)
        save_aseprite_asset(
            "Environment",
            bname,
            bn,
            normal=bn_norm,
            emission=be if bname == "banner_warden" else None,
        )

    # 7. Floor Rubble, Broken Crate & Brazier
    for rv in range(3):
        rb = Image.new("RGBA", (32, 16))
        rd = ImageDraw.Draw(rb)
        for _ in range(5 + rv * 2):
            rx = rng.randint(2, 24)
            ry = rng.randint(6, 12)
            rw = rng.randint(4, 8)
            rh = rng.randint(3, 6)
            rd.polygon(
                [(rx, ry + rh), (rx + 1, ry), (rx + rw, ry + 1), (rx + rw - 1, ry + rh)],
                fill=rng.choice((PAL["stone_1"], PAL["stone_2"], PAL["lip_1"])),
                outline=PAL["ink"],
            )
        r_arr = np.array(rb, dtype=np.uint8)
        r_norm = height_to_normal(np.where(r_arr[..., 3] > 0, 0.65, 0.0).astype(np.float32), r_arr[..., 3], strength=2.4)
        save_aseprite_asset("Environment", f"rubble_{rv}", rb, normal=r_norm)

    # Standing Iron Brazier (36x38, with glowing coals)
    br = Image.new("RGBA", (36, 38))
    brd = ImageDraw.Draw(br)
    bre = Image.new("RGBA", (36, 38))
    bred = ImageDraw.Draw(bre)
    brd.polygon([(7, 37), (12, 24), (23, 24), (28, 37), (24, 37), (20, 27), (15, 27), (11, 37)], fill=PAL["iron_1"], outline=PAL["ink"])
    brd.polygon([(4, 15), (31, 15), (27, 25), (8, 25)], fill=PAL["iron_2"], outline=PAL["ink"])
    brd.line((5, 16, 30, 16), fill=PAL["iron_4"])
    for bx in range(9, 28, 4):
        brd.line((bx, 16, bx, 24), fill=PAL["iron_0"])
    # Glowing coals in bowl
    brd.ellipse((9, 12, 26, 17), fill=PAL["ember_1"])
    brd.line((11, 14, 24, 14), fill=PAL["ember_3"])
    bred.ellipse((11, 13, 24, 16), fill=PAL["ember_3"])
    br_arr = np.array(br, dtype=np.uint8)
    br_norm = height_to_normal(np.where(br_arr[..., 3] > 0, 0.72, 0.0).astype(np.float32), br_arr[..., 3], strength=2.4)
    save_aseprite_asset("Environment", "brazier", br, normal=br_norm, emission=bre)

    # 8. Pixel Particle Sprite (4x4 crisp pixel square in VFX/)
    px = Image.new("RGBA", (4, 4), (255, 255, 255, 255))
    save_aseprite_asset("VFX", "pixel_particle", px)


if __name__ == "__main__":
    make_tileset()
    make_parallax_layers()
    make_decorations_and_lights()
    print("Generated Environment + VFX base assets via Aseprite pipeline.")
