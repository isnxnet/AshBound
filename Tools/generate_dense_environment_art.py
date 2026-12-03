"""Generate Milestone 9B-9F dense Forgotten Prison architecture, chains, props, parallax depth layers, and atmosphere sprites."""

from __future__ import annotations

import math
from random import Random

import numpy as np
from PIL import Image, ImageDraw

from ashbound_art import (
    PAL,
    bayer4,
    height_to_normal,
    outline_rgba,
    save_aseprite_asset,
)

# Subtle cold-damp moss tones harmonized with Forgotten Prison palette
MOSS_0 = (26, 36, 31, 255)
MOSS_1 = (38, 54, 44, 255)
MOSS_2 = (54, 74, 58, 255)
STAIN_0 = (16, 17, 24, 155)
STAIN_1 = (24, 26, 35, 110)


def norm_from_alpha(img: Image.Image, strength: float = 2.4, boost_center: bool = False) -> Image.Image:
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = arr[..., 3]
    lum = (0.299 * arr[..., 0] + 0.587 * arr[..., 1] + 0.114 * arr[..., 2]) / 255.0
    h = np.where(alpha > 0, 0.36 + lum * 0.64, 0.0).astype(np.float32)
    if boost_center and arr.shape[1] > 8:
        w = arr.shape[1]
        xs = np.linspace(-1.0, 1.0, w, dtype=np.float32)
        cyl = np.clip(1.0 - xs * xs, 0.0, 1.0)[None, :]
        h = np.where(alpha > 0, h + cyl * 0.22, 0.0)
    return height_to_normal(h, alpha, strength=strength, bevel_edge=True)


def draw_link(d: ImageDraw.ImageDraw, x: int, y: int, rx: int, ry: int, dark, mid, hi, vertical_twist: bool) -> None:
    if vertical_twist:
        d.ellipse((x - rx, y, x + rx, y + ry), outline=dark, width=2)
        d.ellipse((x - max(1, rx - 1), y + 1, x + max(1, rx - 1), y + ry - 1), outline=mid, width=1)
        d.point((x - max(0, rx - 2), y + 2), fill=hi)
    else:
        d.rectangle((x - 1, y, x + 2, y + ry), fill=mid, outline=dark)
        d.line((x, y + 1, x, y + ry - 1), fill=hi)


def build_chains_and_hanging_cages() -> None:
    # 1. Heavy chains (2 variants)
    for idx, ch_h in enumerate((112, 80)):
        im = Image.new("RGBA", (20, ch_h))
        d = ImageDraw.Draw(im)
        cx = 10
        step = 11
        for k, y in enumerate(range(0, ch_h - 16, step)):
            draw_link(d, cx, y, 4, 9, PAL["abyss_0"], PAL["iron_2"], PAL["iron_4"], k % 2 == 0)
            if (k + idx) % 3 == 0:
                d.point((cx + 2, y + 4), fill=PAL["rust_2"])
        # Heavy forged iron shackle / anchor
        ey = ch_h - 15
        d.ellipse((cx - 6, ey, cx + 6, ey + 12), outline=PAL["ink"], width=2)
        d.ellipse((cx - 5, ey + 1, cx + 5, ey + 11), outline=PAL["iron_2"], width=2)
        d.arc((cx - 4, ey + 2, cx + 4, ey + 10), 185, 345, fill=PAL["iron_4"], width=1)
        if idx == 0:
            d.rectangle((cx - 3, ey + 10, cx + 3, ch_h - 1), fill=PAL["iron_1"], outline=PAL["ink"])
        save_aseprite_asset("Environment", f"chain_thick_{idx}", im, normal=norm_from_alpha(im, 2.7))

    # 2. Broken / snapped chains (2 variants)
    for idx, ch_h in enumerate((64, 44)):
        im = Image.new("RGBA", (24, ch_h))
        d = ImageDraw.Draw(im)
        cx = 12
        for k, y in enumerate(range(0, ch_h - 14, 9)):
            off = 1 if (k + idx) % 4 == 3 else 0
            draw_link(d, cx + off, y, 3, 8, PAL["ink"], PAL["iron_1"], PAL["iron_3"], k % 2 == 0)
            d.point((cx + off + 1, y + 3), fill=PAL["rust_2"])
        ey = ch_h - 13
        # Splayed broken hook/half-link
        d.arc((cx - 4, ey, cx + 5, ey + 11), 40, 290, fill=PAL["iron_2"], width=2)
        d.point((cx + 4, ey + 9), fill=PAL["iron_hi"])
        save_aseprite_asset("Environment", f"chain_broken_{idx}", im, normal=norm_from_alpha(im, 2.5))

    # 3. Curved diagonal slack chains (L & R)
    for side, flip in (("l", False), ("r", True)):
        im = Image.new("RGBA", (48, 72))
        d = ImageDraw.Draw(im)
        for s in range(15):
            t = s / 14.0
            px = round(4 + t * 38)
            py = round(4 + (t * t) * 58 + math.sin(t * math.pi) * 6)
            if flip:
                px = 47 - px
            col = PAL["iron_2"] if s % 2 == 0 else PAL["iron_3"]
            d.ellipse((px - 3, py - 3, px + 3, py + 3), outline=PAL["ink"], width=1)
            d.ellipse((px - 2, py - 2, px + 2, py + 2), outline=col, width=1)
            if s % 3 == 0:
                d.point((px - 1, py - 1), fill=PAL["iron_4"])
            if s % 5 == 2:
                d.point((px + 1, py + 1), fill=PAL["rust_2"])
        save_aseprite_asset("Environment", f"chain_diag_{side}", im, normal=norm_from_alpha(im, 2.4))

    # 4. Hanging prisoner cages (2 variants)
    for idx, (cw, ch, cage_top) in enumerate([(44, 96, 34), (40, 76, 24)]):
        im = Image.new("RGBA", (cw, ch))
        d = ImageDraw.Draw(im)
        cx = cw // 2
        # Top suspension chain
        for k, y in enumerate(range(0, cage_top, 7)):
            draw_link(d, cx, y, 2, 6, PAL["ink"], PAL["iron_1"], PAL["iron_3"], k % 2 == 0)
        # Crown ring + cross collar
        d.ellipse((cx - 4, cage_top - 4, cx + 4, cage_top + 4), outline=PAL["iron_3"], width=2)
        bw = cw // 2 - 5
        by0 = cage_top + 4
        by1 = ch - 8
        # Dome / collar + bottom floor pan
        d.polygon([(cx - bw + 3, by0 + 8), (cx, by0), (cx + bw - 3, by0 + 8)], fill=PAL["iron_1"], outline=PAL["ink"])
        d.rectangle((cx - bw, by0 + 8, cx + bw, by0 + 11), fill=PAL["iron_2"], outline=PAL["ink"])
        d.rectangle((cx - bw + 1, by1 - 4, cx + bw - 1, by1), fill=PAL["iron_1"], outline=PAL["ink"])
        # Dark interior silhouette + faint skull/rib shadow inside cage 0
        d.rectangle((cx - bw + 3, by0 + 12, cx + bw - 3, by1 - 5), fill=(11, 11, 18, 175))
        if idx == 0:
            d.ellipse((cx - 5, by1 - 15, cx + 3, by1 - 6), fill=PAL["stone_1"])
            d.point((cx - 2, by1 - 11), fill=PAL["abyss_0"])
        # Vertical iron cage bars with rust accents
        for bx in range(cx - bw + 2, cx + bw, 5):
            if idx == 1 and bx == cx + 3:
                d.line((bx, by0 + 11, bx, by0 + 26), fill=PAL["iron_2"], width=2)
                d.line((bx, by0 + 26, bx + 2, by0 + 34), fill=PAL["rust_2"], width=1)
            else:
                d.rectangle((bx, by0 + 11, bx + 1, by1 - 4), fill=PAL["iron_2"])
                d.line((bx, by0 + 11, bx, by1 - 4), fill=PAL["iron_4"])
        # Mid horizontal lock band
        mid_y = (by0 + by1) // 2 + 2
        d.rectangle((cx - bw, mid_y, cx + bw, mid_y + 3), fill=PAL["iron_0"], outline=PAL["ink"])
        d.rectangle((cx - 2, mid_y - 1, cx + 3, mid_y + 4), fill=PAL["brass_2"], outline=PAL["ink"])
        save_aseprite_asset("Environment", f"hanging_cage_{idx}", im, normal=norm_from_alpha(im, 2.5))

    # 5. Hanging wrought-iron lantern (2 flicker frames + emission)
    for fi in range(2):
        im = Image.new("RGBA", (24, 64))
        d = ImageDraw.Draw(im)
        em = Image.new("RGBA", (24, 64))
        ed = ImageDraw.Draw(em)
        cx = 12
        for k, y in enumerate(range(0, 32, 6)):
            draw_link(d, cx, y, 2, 5, PAL["ink"], PAL["iron_1"], PAL["iron_3"], k % 2 == 0)
        # Hood & base
        d.polygon([(cx - 7, 39), (cx, 32), (cx + 7, 39)], fill=PAL["iron_2"], outline=PAL["ink"])
        d.rectangle((cx - 6, 40, cx + 6, 54), fill=PAL["abyss_1"], outline=PAL["ink"])
        # Warm glowing flame core
        fy = 44 - fi
        d.ellipse((cx - 4, fy - 2, cx + 4, 52), fill=PAL["ember_2"])
        d.ellipse((cx - 2, fy, cx + 2, 51), fill=PAL["ember_4"])
        d.point((cx, fy + 2 + fi), fill=PAL["ember_core"])
        ed.ellipse((cx - 4, fy - 1, cx + 4, 52), fill=PAL["ember_3"])
        ed.ellipse((cx - 2, fy + 1, cx + 2, 50), fill=PAL["ember_core"])
        # Front cage bars over glow
        d.line((cx - 5, 40, cx - 5, 54), fill=PAL["iron_1"])
        d.line((cx + 5, 40, cx + 5, 54), fill=PAL["iron_1"])
        d.line((cx, 40, cx, 54), fill=PAL["iron_0"])
        d.polygon([(cx - 6, 54), (cx + 6, 54), (cx + 2, 60), (cx - 2, 60)], fill=PAL["iron_1"], outline=PAL["ink"])
        save_aseprite_asset("Environment", f"hanging_lantern_{fi}", im, normal=norm_from_alpha(im, 2.2), emission=em)


def build_architectural_structures() -> None:
    rng = Random(91042)

    # 1. Thick fluted stone column with iron collars (48x160)
    pt = Image.new("RGBA", (48, 160))
    d = ImageDraw.Draw(pt)
    d.rectangle((4, 0, 43, 18), fill=PAL["stone_1"], outline=PAL["ink"])
    d.rectangle((8, 18, 39, 25), fill=PAL["stone_2"], outline=PAL["ink"])
    d.line((5, 2, 42, 2), fill=PAL["stone_hi"])
    d.rectangle((10, 25, 37, 138), fill=PAL["stone_1"], outline=PAL["ink"])
    for fx in range(13, 35, 5):
        d.line((fx, 26, fx, 137), fill=PAL["stone_0"])
        d.line((fx + 2, 26, fx + 2, 137), fill=PAL["stone_3"])
    for by in (48, 88, 122):
        d.rectangle((9, by, 38, by + 5), fill=PAL["iron_1"], outline=PAL["ink"])
        d.line((10, by + 1, 37, by + 1), fill=PAL["iron_3"])
        for rx in (13, 21, 29, 34):
            d.point((rx, by + 3), fill=PAL["iron_4"])
    d.rectangle((6, 138, 41, 147), fill=PAL["stone_2"], outline=PAL["ink"])
    d.rectangle((2, 147, 45, 159), fill=PAL["stone_1"], outline=PAL["ink"])
    d.line((3, 148, 44, 148), fill=PAL["stone_4"])
    save_aseprite_asset("Environment", "pillar_thick", pt, normal=norm_from_alpha(pt, 2.6, boost_center=True))

    # 2. Broken ruin pillar stub (36x96)
    pb = Image.new("RGBA", (36, 96))
    d = ImageDraw.Draw(pb)
    pts = [(7, 26), (12, 16), (17, 22), (22, 10), (28, 19), (28, 80), (7, 80)]
    d.polygon(pts, fill=PAL["stone_1"], outline=PAL["ink"])
    for fx in (11, 17, 23):
        d.line((fx, 25, fx, 79), fill=PAL["stone_0"])
        d.line((fx + 1, 24, fx + 1, 79), fill=PAL["stone_3"])
    d.line((12, 16, 17, 22), fill=PAL["stone_hi"])
    d.line((22, 10, 27, 18), fill=PAL["stone_hi"])
    # Exposed bent iron rebar on top
    d.line((14, 18, 13, 6), fill=PAL["rust_2"], width=2)
    d.line((23, 11, 26, 3), fill=PAL["iron_3"], width=2)
    d.rectangle((4, 80, 31, 88), fill=PAL["stone_2"], outline=PAL["ink"])
    d.rectangle((1, 88, 34, 95), fill=PAL["stone_1"], outline=PAL["ink"])
    save_aseprite_asset("Environment", "pillar_broken", pb, normal=norm_from_alpha(pb, 2.6, boost_center=True))

    # 3. Slender iron pole stanchion (16x144)
    ip = Image.new("RGBA", (16, 144))
    d = ImageDraw.Draw(ip)
    d.rectangle((5, 0, 10, 143), fill=PAL["iron_1"], outline=PAL["ink"])
    d.line((6, 0, 6, 143), fill=PAL["iron_3"])
    d.line((9, 0, 9, 143), fill=PAL["abyss_2"])
    for cy in (12, 52, 92, 130):
        d.rectangle((3, cy, 12, cy + 5), fill=PAL["iron_2"], outline=PAL["ink"])
        d.line((4, cy + 1, 11, cy + 1), fill=PAL["iron_4"])
        d.point((7, cy + 3), fill=PAL["rust_2"])
    save_aseprite_asset("Environment", "iron_pole", ip, normal=norm_from_alpha(ip, 2.5, boost_center=True))

    # 4. Horizontal structural beam (128x24) & corner diagonal brace (40x40)
    bh = Image.new("RGBA", (128, 24))
    d = ImageDraw.Draw(bh)
    d.rectangle((0, 2, 127, 21), fill=PAL["iron_1"], outline=PAL["ink"])
    d.rectangle((0, 4, 127, 7), fill=PAL["iron_3"])
    d.rectangle((0, 16, 127, 19), fill=PAL["abyss_2"])
    d.rectangle((0, 8, 127, 15), fill=PAL["iron_0"])
    for gx in range(0, 128, 32):
        d.rectangle((gx, 1, gx + 10, 22), fill=PAL["iron_2"], outline=PAL["ink"])
        d.point((gx + 3, 5), fill=PAL["iron_hi"])
        d.point((gx + 3, 18), fill=PAL["iron_hi"])
        d.point((gx + 7, 12), fill=PAL["rust_2"])
    save_aseprite_asset("Environment", "beam_horizontal", bh, normal=norm_from_alpha(bh, 2.4))

    bb = Image.new("RGBA", (40, 40))
    d = ImageDraw.Draw(bb)
    d.polygon([(0, 0), (14, 0), (40, 26), (40, 40), (28, 40), (0, 12)], fill=PAL["wood_1"], outline=PAL["ink"])
    d.line((3, 2, 37, 36), fill=PAL["wood_3"], width=2)
    d.rectangle((0, 0, 10, 10), fill=PAL["iron_2"], outline=PAL["ink"])
    d.rectangle((29, 29, 39, 39), fill=PAL["iron_2"], outline=PAL["ink"])
    d.point((4, 4), fill=PAL["iron_hi"])
    d.point((34, 34), fill=PAL["iron_hi"])
    save_aseprite_asset("Environment", "beam_brace", bb, normal=norm_from_alpha(bb, 2.4))

    # 5. Crumbled Gothic arch (96x56) & Wide vaulted rib (160x64)
    ab = Image.new("RGBA", (96, 56))
    d = ImageDraw.Draw(ab)
    d.polygon([(0, 55), (0, 22), (16, 6), (38, 1), (42, 16), (26, 20), (14, 34), (14, 55)], fill=PAL["stone_1"], outline=PAL["ink"])
    d.polygon([(56, 2), (80, 8), (95, 24), (95, 55), (81, 55), (81, 33), (68, 20), (54, 15)], fill=PAL["stone_1"], outline=PAL["ink"])
    d.line((16, 6, 38, 1), fill=PAL["stone_hi"])
    d.line((56, 2, 80, 8), fill=PAL["stone_hi"])
    # Hanging chain stump from missing keystone gap
    draw_link(d, 48, 8, 3, 7, PAL["ink"], PAL["iron_2"], PAL["iron_4"], True)
    save_aseprite_asset("Environment", "arch_broken", ab, normal=norm_from_alpha(ab, 2.3))

    av = Image.new("RGBA", (160, 64))
    d = ImageDraw.Draw(av)
    outer, inner = [], []
    for s in range(33):
        t = s / 32.0
        a = math.pi * (1.0 - t)
        ox = round(80 + 78 * math.cos(a))
        oy = round(63 - 58 * math.sin(a))
        ix = round(80 + 62 * math.cos(a))
        iy = round(63 - 44 * math.sin(a))
        outer.append((ox, oy))
        inner.append((ix, iy))
    d.polygon(outer + list(reversed(inner)), fill=PAL["stone_0"], outline=PAL["ink"])
    d.line(inner, fill=PAL["stone_3"], width=2)
    d.rectangle((73, 1, 86, 20), fill=PAL["stone_2"], outline=PAL["ink"])
    save_aseprite_asset("Environment", "arch_vault_rib", av, normal=norm_from_alpha(av, 2.2))

    # 6. Background catwalk & dense prison cell grille
    cw = Image.new("RGBA", (96, 28))
    d = ImageDraw.Draw(cw)
    d.rectangle((0, 18, 95, 25), fill=PAL["abyss_2"], outline=PAL["ink"])
    d.line((0, 19, 95, 19), fill=PAL["iron_1"])
    d.rectangle((0, 4, 95, 6), fill=PAL["iron_0"])
    for px in range(4, 96, 16):
        d.rectangle((px, 4, px + 2, 24), fill=PAL["iron_1"])
        if px + 10 < 95:
            d.line((px + 2, 18, px + 14, 27), fill=PAL["abyss_1"])
    save_aseprite_asset("Environment", "catwalk_bg", cw, normal=norm_from_alpha(cw, 2.0))

    cb = Image.new("RGBA", (64, 80))
    d = ImageDraw.Draw(cb)
    d.rectangle((2, 2, 61, 79), fill=(9, 10, 16, 175), outline=PAL["stone_1"])
    d.rectangle((0, 0, 63, 7), fill=PAL["stone_2"], outline=PAL["ink"])
    for bx in range(8, 58, 7):
        d.rectangle((bx, 7, bx + 2, 79), fill=PAL["iron_1"])
        d.line((bx, 7, bx, 79), fill=PAL["iron_3"])
    for ry in (26, 52):
        d.rectangle((4, ry, 59, ry + 3), fill=PAL["iron_0"], outline=PAL["ink"])
    d.rectangle((26, 48, 37, 59), fill=PAL["brass_1"], outline=PAL["ink"])
    d.point((31, 54), fill=PAL["ink"])
    save_aseprite_asset("Environment", "cell_bars_dense", cb, normal=norm_from_alpha(cb, 2.2))


def build_wall_decals_and_clutter() -> None:
    rng = Random(4419)

    # 1. Carved stone wall reliefs (2 variants)
    r0 = Image.new("RGBA", (44, 44))
    d = ImageDraw.Draw(r0)
    d.rectangle((2, 2, 41, 41), fill=PAL["stone_1"], outline=PAL["ink"])
    d.rectangle((5, 5, 38, 38), fill=PAL["stone_0"], outline=PAL["stone_2"])
    d.ellipse((11, 11, 32, 32), outline=PAL["stone_3"], width=2)
    d.polygon([(22, 8), (34, 22), (22, 36), (10, 22)], outline=PAL["brass_1"])
    d.ellipse((18, 18, 25, 25), fill=PAL["brass_2"], outline=PAL["ink"])
    save_aseprite_asset("Environment", "wall_relief_0", r0, normal=norm_from_alpha(r0, 2.4))

    r1 = Image.new("RGBA", (40, 52))
    d = ImageDraw.Draw(r1)
    d.polygon([(4, 50), (4, 18), (20, 2), (35, 18), (35, 50)], fill=PAL["stone_1"], outline=PAL["ink"])
    d.polygon([(9, 46), (9, 20), (20, 8), (30, 20), (30, 46)], fill=PAL["stone_0"], outline=PAL["stone_3"])
    d.polygon([(20, 14), (27, 25), (20, 38), (13, 25)], fill=PAL["iron_2"], outline=PAL["ink"])
    save_aseprite_asset("Environment", "wall_relief_1", r1, normal=norm_from_alpha(r1, 2.4))

    # 2. Wall shackles (2 variants)
    for idx in range(2):
        sh = Image.new("RGBA", (32, 40))
        d = ImageDraw.Draw(sh)
        d.rectangle((10, 2, 21, 11), fill=PAL["iron_2"], outline=PAL["ink"])
        d.ellipse((12, 8, 19, 15), outline=PAL["iron_4"], width=2)
        for sx in ((9, 22) if idx == 0 else (16,)):
            for k in range(3):
                draw_link(d, sx, 14 + k * 5, 2, 4, PAL["ink"], PAL["iron_1"], PAL["iron_3"], k % 2 == 0)
            d.ellipse((sx - 4, 28, sx + 4, 36), outline=PAL["iron_2"], width=2)
            d.point((sx - 2, 30), fill=PAL["rust_2"])
        save_aseprite_asset("Environment", f"wall_shackle_{idx}", sh, normal=norm_from_alpha(sh, 2.3))

    # 3. Wall cracks (3 variants)
    cracks = [
        [(24, 2), (21, 12), (27, 20), (19, 31), (22, 44)],
        [(6, 18), (18, 22), (30, 17), (43, 24), (52, 20)],
        [(18, 4), (14, 18), (21, 30), (16, 48)],
    ]
    sizes = [(48, 48), (56, 40), (36, 56)]
    for idx, (pts, (w, h)) in enumerate(zip(cracks, sizes)):
        cr = Image.new("RGBA", (w, h))
        d = ImageDraw.Draw(cr)
        d.line([(x + 1, y + 1) for x, y in pts], fill=PAL["stone_3"], width=2)
        d.line(pts, fill=PAL["abyss_0"], width=2)
        mid = pts[len(pts) // 2]
        d.line([mid, (mid[0] + 9, mid[1] - 7)], fill=PAL["abyss_0"], width=1)
        d.line([mid, (mid[0] - 8, mid[1] + 8)], fill=PAL["abyss_1"], width=1)
        save_aseprite_asset("Environment", f"wall_crack_{idx}", cr)

    # 4. Water stains (2) & Damp moss clusters (2)
    for idx, (w, h) in enumerate(((32, 64), (44, 72))):
        ws = Image.new("RGBA", (w, h))
        d = ImageDraw.Draw(ws)
        for s in range(3 + idx):
            sx = 5 + s * (w // (4 + idx))
            slen = rng.randint(h // 2, h - 4)
            d.polygon([(sx - 3, 0), (sx + 4, 0), (sx + 2, slen // 2), (sx, slen), (sx - 2, slen // 2)], fill=STAIN_0)
            d.line((sx, 0, sx, slen - 3), fill=STAIN_1)
        save_aseprite_asset("Environment", f"water_stain_{idx}", ws)

    for idx, (w, h) in enumerate(((36, 20), (28, 24))):
        ms = Image.new("RGBA", (w, h))
        d = ImageDraw.Draw(ms)
        for _ in range(14):
            mx = rng.randint(3, w - 5)
            my = rng.randint(2, h - 5)
            d.ellipse((mx - 4, my - 2, mx + 4, my + 3), fill=MOSS_0)
            d.ellipse((mx - 2, my - 1, mx + 3, my + 2), fill=MOSS_1)
            if rng.random() > 0.45:
                d.point((mx, my - 1), fill=MOSS_2)
        save_aseprite_asset("Environment", f"moss_cluster_{idx}", ms, normal=norm_from_alpha(ms, 1.6))

    # 5. Ground Clutter: Crates, Barrels, Wood debris, Bones, Candles, Broken Weapon Rack
    for idx, (w, h) in enumerate(((32, 30), (26, 24))):
        ct = Image.new("RGBA", (w, h))
        d = ImageDraw.Draw(ct)
        d.rectangle((1, 1, w - 2, h - 1), fill=PAL["wood_1"], outline=PAL["ink"])
        d.line((3, 3, w - 4, h - 4), fill=PAL["wood_0"], width=3)
        d.line((3, 3, w - 4, 3), fill=PAL["wood_hi"])
        for py in range(7, h - 4, 5):
            d.line((3, py, w - 4, py), fill=PAL["wood_0"])
        # Iron corner brackets
        d.rectangle((1, 1, w - 2, 4), fill=PAL["iron_1"], outline=PAL["ink"])
        d.rectangle((1, h - 5, w - 2, h - 1), fill=PAL["iron_1"], outline=PAL["ink"])
        d.rectangle((1, 1, 4, h - 1), fill=PAL["iron_2"], outline=PAL["ink"])
        d.rectangle((w - 5, 1, w - 2, h - 1), fill=PAL["iron_2"], outline=PAL["ink"])
        save_aseprite_asset("Environment", f"crate_{idx}", ct, normal=norm_from_alpha(ct, 2.3))

    for idx in range(2):
        br = Image.new("RGBA", (26, 32) if idx == 0 else (30, 22))
        d = ImageDraw.Draw(br)
        if idx == 0:
            d.polygon([(5, 2), (20, 2), (24, 15), (21, 31), (4, 31), (1, 15)], fill=PAL["wood_1"], outline=PAL["ink"])
            for sx in (8, 13, 18):
                d.line((sx, 3, sx, 30), fill=PAL["wood_0"])
            d.line((6, 3, 19, 3), fill=PAL["wood_hi"])
            for hy in (7, 23):
                d.rectangle((2, hy, 23, hy + 3), fill=PAL["iron_2"], outline=PAL["ink"])
        else:
            d.polygon([(2, 5), (22, 2), (28, 12), (23, 21), (3, 18)], fill=PAL["wood_0"], outline=PAL["ink"])
            d.ellipse((1, 5, 8, 18), fill=PAL["abyss_1"], outline=PAL["wood_2"])
            d.rectangle((10, 4, 13, 19), fill=PAL["iron_2"], outline=PAL["ink"])
            d.rectangle((19, 3, 22, 20), fill=PAL["iron_2"], outline=PAL["ink"])
        save_aseprite_asset("Environment", f"barrel_{idx}", br, normal=norm_from_alpha(br, 2.4))

    dw = Image.new("RGBA", (40, 16))
    d = ImageDraw.Draw(dw)
    d.polygon([(2, 13), (22, 7), (24, 10), (4, 15)], fill=PAL["wood_2"], outline=PAL["ink"])
    d.polygon([(14, 14), (37, 10), (38, 14), (15, 15)], fill=PAL["wood_1"], outline=PAL["ink"])
    d.point((28, 11), fill=PAL["iron_3"])
    save_aseprite_asset("Environment", "debris_wood", dw, normal=norm_from_alpha(dw, 2.0))

    bn = Image.new("RGBA", (28, 16))
    d = ImageDraw.Draw(bn)
    d.ellipse((4, 4, 14, 14), fill=PAL["bone_2"], outline=PAL["ink"])
    d.rectangle((6, 9, 8, 11), fill=PAL["ink"])
    d.rectangle((10, 9, 12, 11), fill=PAL["ink"])
    d.line((14, 13, 25, 10), fill=PAL["bone_1"], width=2)
    d.line((17, 14, 24, 14), fill=PAL["bone_3"], width=2)
    save_aseprite_asset("Environment", "bones_skull", bn, normal=norm_from_alpha(bn, 2.1))

    # Candles (3 flicker frames + emission)
    for fi in range(3):
        cd = Image.new("RGBA", (22, 20))
        d = ImageDraw.Draw(cd)
        ce = Image.new("RGBA", (22, 20))
        ed = ImageDraw.Draw(ce)
        d.rectangle((2, 16, 19, 19), fill=PAL["brass_1"], outline=PAL["ink"])
        for cx, cy in ((5, 9), (10, 6), (15, 11)):
            d.rectangle((cx, cy, cx + 3, 16), fill=PAL["bone_2"], outline=PAL["ink"])
            fy = cy - 3 - ((fi + cx) % 2)
            d.polygon([(cx + 1, fy), (cx + 3, cy - 1), (cx, cy - 1)], fill=PAL["ember_3"])
            d.point((cx + 1, fy + 1), fill=PAL["ember_core"])
            ed.ellipse((cx, fy, cx + 3, cy), fill=PAL["ember_4"])
        save_aseprite_asset("Environment", f"candle_cluster_{fi}", cd, normal=norm_from_alpha(cd, 1.9), emission=ce)

    wr = Image.new("RGBA", (44, 40))
    d = ImageDraw.Draw(wr)
    d.rectangle((6, 4, 9, 39), fill=PAL["wood_1"], outline=PAL["ink"])
    d.rectangle((34, 4, 37, 39), fill=PAL["wood_1"], outline=PAL["ink"])
    d.rectangle((4, 12, 39, 15), fill=PAL["wood_2"], outline=PAL["ink"])
    d.rectangle((4, 32, 39, 35), fill=PAL["wood_0"], outline=PAL["ink"])
    d.line((15, 2, 18, 37), fill=PAL["iron_2"], width=2)
    d.polygon([(14, 1), (17, 0), (17, 6), (13, 6)], fill=PAL["iron_4"])
    d.line((26, 7, 23, 37), fill=PAL["rust_2"], width=2)
    save_aseprite_asset("Environment", "weapon_rack_broken", wr, normal=norm_from_alpha(wr, 2.2))


def build_parallax_and_atmosphere() -> None:
    rng = Random(7731)

    # 1. Far Cavern & Distant Monolith Skyline (512x256, seamless)
    far = Image.new("RGBA", (512, 256))
    d = ImageDraw.Draw(far)
    d.rectangle((0, 0, 511, 255), fill=(7, 8, 15, 255))
    # Subtle depth gradient bands
    for y in range(256):
        c = 8 + int(10 * (1.0 - y / 255.0))
        d.line((0, y, 511, y), fill=(c, c + 1, c + 10, 255))
    # Towering distant stone buttresses & chain hoists
    for x0 in range(0, 512, 64):
        tw = rng.randint(24, 40)
        d.rectangle((x0, 12, x0 + tw, 255), fill=(12, 13, 22, 255))
        # Distant narrow slit window with faint moonlit/teal gleam
        if rng.random() > 0.35:
            wx = x0 + tw // 2 - 2
            d.rectangle((wx, 44, wx + 4, 86), fill=(26, 36, 48, 255))
            d.line((wx + 2, 46, wx + 2, 84), fill=(44, 62, 78, 255))
        # Vertical chain drop lines across open chasm
        cx = x0 + tw + rng.randint(8, 20)
        if cx < 512:
            d.line((cx, 0, cx, rng.randint(150, 250)), fill=(16, 17, 27, 255), width=2)
    save_aseprite_asset("Environment", "parallax_far_cavern", far)

    # 2. Distant Sunken Prison Arches (512x256, transparent upper gaps, seamless)
    da = Image.new("RGBA", (512, 256))
    d = ImageDraw.Draw(da)
    for x0 in range(0, 512, 128):
        d.rectangle((x0, 0, x0 + 26, 255), fill=(15, 16, 26, 240))
        d.rectangle((x0 + 26, 0, x0 + 28, 255), fill=(26, 28, 42, 240))
        # Span arch between x0+26 and x0+128
        for x in range(x0 + 26, x0 + 128):
            nx = (x - (x0 + 77)) / 51.0
            arch_y = int(18 + (1.0 - nx * nx) * 58)
            d.line((x, 0, x, arch_y), fill=(14, 15, 25, 230))
            d.point((x, arch_y), fill=(27, 29, 44, 240))
        # Distant suspended cage silhouette in arch bay
        cx = x0 + 77
        d.line((cx, 12, cx, 78), fill=(18, 20, 32, 220))
        d.rectangle((cx - 8, 78, cx + 8, 104), outline=(22, 24, 38, 230), fill=(11, 12, 20, 190))
    save_aseprite_asset("Environment", "parallax_distant_arches", da)

    # 3. Near Background Trusses & Vault Piers (512x256, normal mapped, seamless)
    nb = Image.new("RGBA", (512, 256))
    d = ImageDraw.Draw(nb)
    for x0 in range(0, 512, 256):
        d.rectangle((x0, 0, x0 + 36, 255), fill=(20, 21, 31, 225), outline=PAL["ink"])
        d.line((x0 + 35, 0, x0 + 35, 255), fill=PAL["stone_1"])
        # Horizontal iron beam span across mid height
        d.rectangle((x0, 110, x0 + 255, 122), fill=(24, 25, 36, 215), outline=PAL["ink"])
        d.line((x0, 111, x0 + 255, 111), fill=PAL["iron_1"])
        # Diagonal steel cross-braces
        d.line((x0 + 36, 122, x0 + 110, 255), fill=(19, 20, 30, 210), width=4)
        d.line((x0 + 255, 122, x0 + 180, 255), fill=(19, 20, 30, 210), width=4)
    save_aseprite_asset("Environment", "parallax_near_beams", nb, normal=norm_from_alpha(nb, 1.7))

    # 4. Foreground Silhouette Pillar Edge (64x256)
    fg = Image.new("RGBA", (64, 256))
    d = ImageDraw.Draw(fg)
    d.rectangle((0, 0, 28, 255), fill=(6, 7, 13, 245))
    d.line((28, 0, 28, 255), fill=(18, 19, 28, 220))
    d.polygon([(28, 0), (62, 0), (28, 36)], fill=(6, 7, 13, 240))
    d.polygon([(28, 255), (56, 255), (28, 215)], fill=(6, 7, 13, 240))
    save_aseprite_asset("Environment", "fg_pillar_edge", fg)

    # 5. VFX: Contact Shadow (32x12), Light Shaft (64x192), Fog Strip (256x64), Fog Wisp (64x32)
    cs = Image.new("RGBA", (32, 12))
    csd = ImageDraw.Draw(cs)
    csd.ellipse((1, 1, 30, 10), fill=(5, 5, 10, 125))
    csd.ellipse((5, 2, 26, 9), fill=(4, 4, 8, 185))
    csd.ellipse((9, 3, 22, 8), fill=(3, 3, 7, 225))
    save_aseprite_asset("VFX", "contact_shadow", cs)

    ls = Image.new("RGBA", (64, 192))
    ls_arr = np.zeros((192, 64, 4), dtype=np.uint8)
    for y in range(192):
        vy = math.sin(min(1.0, max(0.0, y / 191.0)) * math.pi * 0.85) * (1.0 - 0.55 * (y / 191.0))
        for x in range(64):
            nx = abs(x - 31.5) / 31.5
            vx = max(0.0, 1.0 - nx * nx)
            streak = 0.82 + 0.18 * math.sin(x * 0.45)
            a = int(np.clip(vx * vy * streak * 255.0, 0, 255))
            ls_arr[y, x] = (232, 238, 255, a)
    save_aseprite_asset("VFX", "light_shaft", Image.fromarray(ls_arr, "RGBA"))

    fs = np.zeros((64, 256, 4), dtype=np.uint8)
    for y in range(64):
        vy = 1.0 - abs(y - 38.0) / 36.0
        vy = max(0.0, vy) ** 1.35
        for x in range(256):
            wave = 0.58 + 0.24 * math.sin(x * math.tau / 128.0 + y * 0.12) + 0.18 * math.cos(x * math.tau / 64.0 - y * 0.08)
            a = int(np.clip(vy * wave * 210.0, 0, 255))
            fs[y, x] = (210, 220, 238, a)
    save_aseprite_asset("VFX", "fog_strip", Image.fromarray(fs, "RGBA"))

    fw = np.zeros((32, 64, 4), dtype=np.uint8)
    for y in range(32):
        dy = (y - 15.5) / 15.5
        for x in range(64):
            dx = (x - 31.5) / 31.5
            d2 = dx * dx + dy * dy
            if d2 < 1.0:
                a = int(np.clip(((1.0 - d2) ** 1.5) * 195.0, 0, 255))
                fw[y, x] = (212, 220, 235, a)
    save_aseprite_asset("VFX", "fog_wisp", Image.fromarray(fw, "RGBA"))


def main() -> None:
    build_chains_and_hanging_cages()
    build_architectural_structures()
    build_wall_decals_and_clutter()
    build_parallax_and_atmosphere()
    print("Generated Milestone 9B-9F dense Environment + VFX atmosphere assets.")


if __name__ == "__main__":
    main()
