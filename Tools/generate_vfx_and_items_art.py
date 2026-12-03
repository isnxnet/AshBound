"""Generate refined pixel-art Combat VFX, Warden chamber props/hazards, Enemy projectiles, and Relic icons."""

from __future__ import annotations

import math

import numpy as np
from PIL import Image, ImageDraw

from ashbound_art import PAL, height_to_normal, outline_rgba, save_aseprite_asset


def make_norm(img: Image.Image, strength: float = 2.4) -> Image.Image:
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = arr[..., 3]
    lum = (0.299 * arr[..., 0] + 0.587 * arr[..., 1] + 0.114 * arr[..., 2]) / 255.0
    h = np.where(alpha > 0, 0.35 + lum * 0.65, 0.0).astype(np.float32)
    return height_to_normal(h, alpha, strength=strength, bevel_edge=True)


def build_combat_slashes_and_vfx() -> None:
    # 1. Crisp 4-frame Straight Sword horizontal crescent slash (64x40)
    horiz = [
        ([(4, 34), (24, 29), (46, 17), (59, 4), (62, 10), (54, 24), (36, 34), (10, 37)],
         [(10, 35), (34, 28), (52, 15), (60, 6)], PAL["ember_core"], PAL["ember_3"]),
        ([(2, 35), (20, 31), (42, 20), (57, 5), (63, 12), (55, 27), (35, 36), (6, 38)],
         [(8, 36), (32, 30), (50, 17), (60, 8)], (255, 255, 255, 255), PAL["ember_2"]),
        ([(16, 34), (36, 26), (52, 13), (60, 6), (62, 11), (50, 24), (30, 33)],
         [(22, 32), (42, 23), (57, 9)], PAL["ember_4"], PAL["ember_1"]),
        ([(34, 28), (48, 18), (58, 8), (60, 12), (48, 23)],
         [(38, 26), (53, 13)], PAL["ember_3"], PAL["rust_2"]),
    ]
    for i, (poly_pts, line_pts, core, outer) in enumerate(horiz):
        im = Image.new("RGBA", (64, 40))
        d = ImageDraw.Draw(im)
        d.polygon(poly_pts, fill=outer)
        d.line(line_pts, fill=core, width=3 if i < 2 else 2)
        if i == 0:
            save_aseprite_asset("Combat", "slash", im)
        save_aseprite_asset("Combat", f"slash_horiz_{i}", im)

    # 2. 4-frame dome slash (64x48)
    for fi in range(4):
        im = Image.new("RGBA", (64, 48))
        d = ImageDraw.Draw(im)
        outer = [PAL["ember_3"], PAL["ember_2"], PAL["ember_1"], PAL["rust_2"]][fi]
        core = [PAL["ember_core"], (255, 255, 255, 255), PAL["ember_4"], PAL["ember_3"]][fi]
        span = [1.22, 1.32, 1.15, 0.92][fi]
        thick = [10.0, 12.0, 7.5, 4.5][fi]
        cx, cy, rx, ry = 12.0, 24.0, 46.0, 21.0
        steps = 18
        o_pts, i_pts, c_pts = [], [], []
        for s in range(steps + 1):
            a = -span + 2.0 * span * (s / steps)
            ca, sa = math.cos(a), math.sin(a)
            o_pts.append((round(cx + rx * ca), round(cy + ry * sa)))
            inner_t = thick * (0.35 + 0.65 * math.cos(a * 0.85))
            i_pts.append((round(cx + max(8.0, rx - inner_t) * ca), round(cy + max(6.0, ry - inner_t * 0.72) * sa)))
            c_pts.append((round(cx + (rx - 1.5) * ca), round(cy + (ry - 1.5) * sa)))
        d.polygon(o_pts + list(reversed(i_pts)), fill=outer)
        d.line(c_pts, fill=core, width=3 if fi < 2 else 2)
        save_aseprite_asset("Combat", f"slash_dome_{fi}", im)

    # 3. Guard crimson slashes (3 frames, 56x40)
    for i, (pts, line_pts, col, core) in enumerate([
        ([(8, 30), (28, 25), (47, 13), (53, 5), (55, 11), (45, 23), (24, 34)], [(14, 31), (36, 22), (51, 8)], PAL["crimson_2"], PAL["crimson_hi"]),
        ([(12, 31), (34, 24), (49, 11), (55, 6), (55, 12), (43, 25), (22, 34)], [(18, 30), (40, 20), (53, 9)], PAL["crimson_3"], PAL["bone_hi"]),
        ([(24, 29), (42, 19), (52, 9), (54, 14), (41, 24)], [(28, 27), (47, 14)], PAL["crimson_1"], PAL["crimson_3"]),
    ]):
        im = Image.new("RGBA", (56, 40))
        d = ImageDraw.Draw(im)
        d.polygon(pts, fill=col)
        d.line(line_pts, fill=core, width=2)
        save_aseprite_asset("Combat", f"guard_slash_{i}", im)

    # 4. Crisp pixel spark & hit cross
    sp = Image.new("RGBA", (12, 12))
    spd = ImageDraw.Draw(sp)
    spd.polygon([(6, 0), (8, 4), (12, 6), (8, 8), (6, 12), (4, 8), (0, 6), (4, 4)], fill=PAL["ember_3"])
    spd.polygon([(6, 2), (7, 5), (10, 6), (7, 7), (6, 10), (5, 7), (2, 6), (5, 5)], fill=PAL["ember_core"])
    save_aseprite_asset("Combat", "spark", sp)

    hc = Image.new("RGBA", (28, 28))
    hcd = ImageDraw.Draw(hc)
    hcd.line((2, 14, 26, 14), fill=PAL["ember_3"], width=4)
    hcd.line((14, 2, 14, 26), fill=PAL["ember_3"], width=4)
    hcd.line((4, 14, 24, 14), fill=PAL["ember_core"], width=2)
    hcd.line((14, 4, 14, 24), fill=PAL["ember_core"], width=2)
    hcd.ellipse((10, 10, 18, 18), fill=(255, 255, 255, 255))
    save_aseprite_asset("Combat", "hit_cross", hc)

    # 5. Greatsword heavy sweeps & Weapon impacts
    for stage in range(4):
        im = Image.new("RGBA", (110, 52))
        d = ImageDraw.Draw(im)
        reach = (68, 88, 108, 97)[stage]
        top = (20, 9, 2, 12)[stage]
        fill_col = (PAL["rust_2"], PAL["ember_1"], PAL["ember_3"], PAL["rust_1"])[stage]
        d.polygon([(2, 48), (30, 38), (reach - 15, 23), (reach - 6, top), (reach, top + 5),
                   (reach - 13, 33), (55, 46), (23, 51)], fill=fill_col)
        d.line([(10, 47), (48, 43), (reach - 18, 29), (reach - 6, top + 4)], fill=PAL["ember_core"], width=3)
        d.line([(22, 49), (61, 43), (reach - 10, 27)], fill=PAL["brass_3"], width=2)
        save_aseprite_asset("Weapons", f"heavy_slash_{stage}", im)

    hi = Image.new("RGBA", (50, 52))
    hd = ImageDraw.Draw(hi)
    hd.polygon([(25, 0), (28, 15), (42, 7), (34, 21), (49, 26), (34, 29), (42, 45), (28, 36), (25, 51),
                (20, 36), (7, 43), (15, 30), (0, 26), (16, 20), (7, 7), (21, 15)], fill=PAL["ember_2"])
    hd.polygon([(25, 9), (33, 24), (26, 39), (17, 25)], fill=PAL["ember_core"])
    save_aseprite_asset("Weapons", "heavy_impact", hi)

    mi = Image.new("RGBA", (50, 52))
    md = ImageDraw.Draw(mi)
    md.ellipse((8, 9, 41, 43), outline=PAL["cyan_3"], width=3)
    md.ellipse((14, 15, 35, 37), outline=PAL["cyan_1"], width=2)
    md.polygon([(25, 3), (30, 14), (25, 19), (20, 14)], fill=PAL["cyan_hi"])
    md.polygon([(25, 19), (32, 26), (25, 34), (18, 26)], fill=PAL["cyan_core"])
    save_aseprite_asset("Weapons", "magic_impact", mi)


def build_warden_props_and_hazards() -> None:
    # Warden Gate (96x108), Cache Closed/Open (72x52), Falling Stone Debris (36x38)
    wg = Image.new("RGBA", (96, 108))
    gd = ImageDraw.Draw(wg)
    wge = Image.new("RGBA", (96, 108))
    ged = ImageDraw.Draw(wge)
    outer = [(4, 106), (4, 34), (18, 15), (48, 2), (78, 15), (92, 34), (92, 106)]
    inner = [(14, 104), (14, 36), (25, 22), (48, 12), (71, 22), (82, 36), (82, 104)]
    gd.polygon(outer, fill=PAL["stone_1"], outline=PAL["ink_deep"])
    gd.line(outer[:-1], fill=PAL["stone_4"], width=2)
    gd.polygon(inner, fill=PAL["abyss_0"], outline=PAL["brass_2"])
    for bx in range(21, 79, 8):
        gd.rectangle((bx, 24, bx + 2, 102), fill=PAL["iron_1"])
        gd.line((bx + 1, 25, bx + 1, 101), fill=PAL["iron_3"])
    gd.polygon([(48, 16), (56, 24), (48, 32), (40, 24)], fill=PAL["crimson_2"], outline=PAL["ink_deep"])
    gd.polygon([(48, 19), (53, 24), (48, 29), (43, 24)], fill=PAL["ember_4"])
    ged.polygon([(48, 19), (53, 24), (48, 29), (43, 24)], fill=PAL["ember_3"])
    save_aseprite_asset("Warden", "warden_gate", wg, normal=make_norm(wg, 2.5), emission=wge)

    for opened in (False, True):
        wc = Image.new("RGBA", (72, 52))
        cd = ImageDraw.Draw(wc)
        wce = Image.new("RGBA", (72, 52))
        ced = ImageDraw.Draw(wce)
        if not opened:
            cd.polygon([(5, 22), (10, 11), (62, 11), (67, 22), (67, 48), (5, 48)], fill=PAL["iron_1"], outline=PAL["ink_deep"])
            cd.line((11, 13, 61, 13), fill=PAL["brass_3"], width=2)
            for bx in (15, 53):
                cd.rectangle((bx, 12, bx + 4, 47), fill=PAL["brass_2"], outline=PAL["ink_deep"])
            cd.polygon([(36, 20), (43, 27), (36, 35), (29, 27)], fill=PAL["ember_3"], outline=PAL["ink_deep"])
            ced.polygon([(36, 22), (41, 27), (36, 32), (31, 27)], fill=PAL["ember_core"])
        else:
            cd.polygon([(7, 28), (12, 8), (60, 8), (65, 28)], fill=PAL["iron_0"], outline=PAL["ink_deep"])
            cd.polygon([(11, 28), (15, 16), (57, 16), (61, 28)], fill=PAL["abyss_0"], outline=PAL["brass_2"])
            cd.rectangle((5, 28, 67, 48), fill=PAL["iron_2"], outline=PAL["ink_deep"])
            cd.line((8, 29, 64, 29), fill=PAL["gold_hi"], width=2)
            ced.line((12, 27, 60, 27), fill=PAL["gold_hi"], width=2)
        save_aseprite_asset(
            "Warden",
            "cache_open" if opened else "cache_closed",
            wc,
            normal=make_norm(wc, 2.5),
            emission=wce,
        )

    db = Image.new("RGBA", (36, 38))
    dbd = ImageDraw.Draw(db)
    dbd.polygon([(8, 4), (24, 2), (34, 14), (31, 31), (16, 36), (3, 27), (2, 14)], fill=PAL["stone_2"], outline=PAL["ink_deep"])
    dbd.line((9, 6, 24, 5, 31, 15), fill=PAL["stone_hi"], width=2)
    dbd.line((12, 13, 20, 22, 15, 30), fill=PAL["abyss_1"], width=2)
    save_aseprite_asset("Warden", "debris", db, normal=make_norm(db, 2.6))


def build_relics() -> None:
    # 32x32 crisp dark-fantasy relic icons + pickup_halo
    halo = Image.new("RGBA", (48, 48))
    hd = ImageDraw.Draw(halo)
    hd.ellipse((5, 5, 42, 42), outline=(255, 232, 185, 210), width=2)
    for px, py in [(5, 24), (24, 5), (42, 24), (24, 42)]:
        hd.rectangle((px - 1, py - 1, px + 1, py + 1), fill=(255, 246, 215, 240))
    save_aseprite_asset("Relics", "pickup_halo", halo)


if __name__ == "__main__":
    build_combat_slashes_and_vfx()
    build_warden_props_and_hazards()
    build_relics()
    print("Generated Combat VFX, Warden props, and Relic halo via Aseprite pipeline.")
