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
    # 1. Crisp 4-frame Straight Sword horizontal crescent slash (64x40) with bright core & trailing sparks
    horiz = [
        ([(3, 35), (23, 29), (47, 16), (60, 3), (63, 10), (55, 25), (35, 35), (8, 38)],
         [(9, 36), (34, 28), (52, 14), (61, 5)], PAL["ember_core"], PAL["ember_3"]),
        ([(1, 36), (19, 31), (42, 20), (57, 4), (63, 12), (55, 28), (35, 37), (5, 39)],
         [(7, 36), (32, 30), (50, 17), (60, 7)], (255, 255, 255, 255), PAL["ember_2"]),
        ([(15, 34), (36, 26), (52, 13), (60, 5), (63, 11), (50, 25), (29, 34)],
         [(21, 32), (42, 23), (57, 8)], PAL["ember_4"], PAL["ember_1"]),
        ([(34, 28), (48, 18), (58, 7), (61, 12), (48, 23)],
         [(38, 26), (53, 12)], PAL["ember_3"], PAL["rust_2"]),
    ]
    for i, (poly_pts, line_pts, core, outer) in enumerate(horiz):
        im = Image.new("RGBA", (64, 40))
        d = ImageDraw.Draw(im)
        d.polygon(poly_pts, fill=outer)
        d.line(line_pts, fill=core, width=3 if i < 2 else 2)
        if i == 1:
            d.point((15, 26), fill=PAL["ember_4"])
            d.point((45, 7), fill=(255, 255, 255, 255))
        if i == 0:
            save_aseprite_asset("Combat", "slash", im)
        save_aseprite_asset("Combat", f"slash_horiz_{i}", im)

    # 2. 4-frame dome slash (64x48)
    for fi in range(4):
        im = Image.new("RGBA", (64, 48))
        d = ImageDraw.Draw(im)
        outer = [PAL["ember_3"], PAL["ember_2"], PAL["ember_1"], PAL["rust_2"]][fi]
        core = [PAL["ember_core"], (255, 255, 255, 255), PAL["ember_4"], PAL["ember_3"]][fi]
        span = [1.24, 1.34, 1.15, 0.92][fi]
        thick = [10.5, 13.0, 8.0, 4.5][fi]
        cx, cy, rx, ry = 12.0, 24.0, 47.0, 21.5
        steps = 20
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
        reach = (72, 92, 109, 100)[stage]
        top = (18, 7, 1, 10)[stage]
        fill_col = (PAL["rust_2"], PAL["ember_1"], PAL["ember_3"], PAL["rust_1"])[stage]
        d.polygon([(2, 48), (30, 38), (reach - 15, 23), (reach - 6, top), (reach, top + 5),
                   (reach - 13, 33), (55, 46), (23, 51)], fill=fill_col)
        d.line([(10, 47), (48, 43), (reach - 18, 29), (reach - 6, top + 4)], fill=PAL["ember_core"], width=3)
        d.line([(22, 49), (61, 43), (reach - 10, 27)], fill=PAL["gold_hi"], width=2)
        if stage in (1, 2):
            d.point((reach - 4, top + 2), fill=(255, 255, 255, 255))
            d.point((reach - 24, top + 12), fill=PAL["ember_4"])
        save_aseprite_asset("Weapons", f"heavy_slash_{stage}", im)

    hi = Image.new("RGBA", (50, 52))
    hd = ImageDraw.Draw(hi)
    hd.polygon([(25, 0), (28, 15), (42, 7), (34, 21), (49, 26), (34, 29), (42, 45), (28, 36), (25, 51),
                (20, 36), (7, 43), (15, 30), (0, 26), (16, 20), (7, 7), (21, 15)], fill=PAL["ember_2"])
    hd.polygon([(25, 9), (33, 24), (26, 39), (17, 25)], fill=PAL["ember_core"])
    save_aseprite_asset("Weapons", "heavy_impact", hi)

    mi = Image.new("RGBA", (50, 52))
    md = ImageDraw.Draw(mi)
    md.ellipse((6, 7, 43, 45), outline=PAL["cyan_2"], width=3)
    md.ellipse((13, 14, 36, 38), outline=PAL["cyan_3"], width=2)
    md.polygon([(25, 1), (30, 14), (25, 19), (20, 14)], fill=PAL["cyan_hi"])
    md.polygon([(25, 33), (30, 49), (25, 44), (20, 49)], fill=PAL["cyan_hi"])
    md.polygon([(25, 19), (33, 26), (25, 34), (17, 26)], fill=PAL["cyan_core"])
    save_aseprite_asset("Weapons", "magic_impact", mi)

    # 6. Additional crisp pooled VFX sprites (glow_ring, crit_star, cast_rune, iron_shield_fx)
    gr = Image.new("RGBA", (48, 48))
    grd = ImageDraw.Draw(gr)
    grd.ellipse((3, 3, 44, 44), outline=(255, 255, 255, 195), width=3)
    grd.ellipse((7, 7, 40, 40), outline=(255, 255, 255, 255), width=1)
    save_aseprite_asset("VFX", "glow_ring", gr)

    cs = Image.new("RGBA", (36, 36))
    csd = ImageDraw.Draw(cs)
    csd.polygon([(18, 0), (21, 14), (35, 18), (21, 22), (18, 35), (15, 22), (0, 18), (15, 14)], fill=PAL["cyan_3"])
    csd.polygon([(18, 5), (20, 15), (30, 18), (20, 21), (18, 30), (16, 21), (5, 18), (16, 15)], fill=PAL["cyan_core"])
    save_aseprite_asset("VFX", "crit_star", cs)

    cr = Image.new("RGBA", (28, 28))
    crd = ImageDraw.Draw(cr)
    crd.ellipse((2, 2, 25, 25), outline=PAL["cyan_3"], width=2)
    crd.polygon([(14, 3), (24, 14), (14, 24), (3, 14)], outline=PAL["cyan_core"])
    crd.ellipse((10, 10, 17, 17), fill=PAL["cyan_core"])
    save_aseprite_asset("VFX", "cast_rune", cr)

    ir = Image.new("RGBA", (44, 48))
    ird = ImageDraw.Draw(ir)
    ird.polygon([(22, 3), (38, 12), (35, 34), (22, 44), (9, 34), (6, 12)], outline=PAL["brass_3"], width=3)
    ird.polygon([(22, 7), (34, 14), (31, 32), (22, 39), (13, 32), (10, 14)], outline=PAL["gold_hi"], width=1)
    save_aseprite_asset("VFX", "iron_shield_fx", ir)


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
    # Preserve existing 32x32 relic icons untouched; upgrade *_fx effect artwork + animated status frames!
    halo = Image.new("RGBA", (48, 48))
    hd = ImageDraw.Draw(halo)
    hd.ellipse((5, 5, 42, 42), outline=(255, 232, 185, 210), width=2)
    for px, py in [(5, 24), (24, 5), (42, 24), (24, 42)]:
        hd.rectangle((px - 1, py - 1, px + 1, py + 1), fill=(255, 246, 215, 240))
    save_aseprite_asset("Relics", "pickup_halo", halo)

    # 1. Ember Heart flame burst + animated burn status frames
    eh = Image.new("RGBA", (28, 32))
    d = ImageDraw.Draw(eh)
    d.polygon([(14, 1), (20, 10), (24, 19), (19, 29), (9, 29), (4, 19), (9, 9)], fill=PAL["crimson_2"])
    d.polygon([(14, 5), (19, 13), (21, 22), (14, 28), (7, 22), (10, 12)], fill=PAL["ember_3"])
    d.polygon([(14, 11), (17, 19), (14, 26), (11, 19)], fill=PAL["ember_core"])
    save_aseprite_asset("Relics", "ember-heart_fx", eh)

    for fi in range(3):
        fl = Image.new("RGBA", (18, 24))
        fd = ImageDraw.Draw(fl)
        dx = (-1, 1, 0)[fi]
        fd.polygon([(9 + dx, 1), (14, 10), (15, 19), (9, 23), (3, 19), (5, 10)], fill=PAL["ember_2"])
        fd.polygon([(9, 6), (13, 14), (9, 21), (5, 14)], fill=PAL["ember_core"])
        save_aseprite_asset("VFX", f"relic_flame_{fi}", fl)

    # 2. Fractured Mirror shatter burst
    fm = Image.new("RGBA", (40, 40))
    d = ImageDraw.Draw(fm)
    for ang in range(0, 360, 45):
        r1 = 18 if ang % 90 == 0 else 13
        rad = math.radians(ang)
        x1 = round(20 + math.cos(rad) * r1)
        y1 = round(20 + math.sin(rad) * r1)
        d.line((20, 20, x1, y1), fill=PAL["cyan_3"], width=2)
    d.polygon([(20, 8), (29, 20), (20, 32), (11, 20)], fill=PAL["cyan_2"], outline=PAL["cyan_core"])
    d.polygon([(20, 13), (25, 20), (20, 27), (15, 20)], fill=PAL["cyan_core"])
    save_aseprite_asset("Relics", "fractured-mirror_fx", fm)

    # 3. Thunderstep crackling lightning footprint arc
    th = Image.new("RGBA", (96, 52))
    d = ImageDraw.Draw(th)
    bolt = [(4, 34), (20, 16), (34, 30), (50, 11), (66, 26), (82, 13), (92, 22)]
    d.line(bolt, fill=PAL["cyan_2"], width=5)
    d.line(bolt, fill=PAL["cyan_core"], width=2)
    d.line([(20, 16), (26, 4), (35, 9)], fill=PAL["gold_hi"], width=2)
    d.line([(50, 11), (56, 36), (65, 42)], fill=PAL["cyan_3"], width=2)
    d.line([(66, 26), (76, 42)], fill=PAL["gold_hi"], width=2)
    save_aseprite_asset("Relics", "thunderstep_fx", th)

    # 4. Phantom Blade spectral cleave
    pb = Image.new("RGBA", (52, 64))
    d = ImageDraw.Draw(pb)
    d.polygon([(38, 2), (48, 12), (41, 37), (26, 59), (12, 51), (26, 33), (33, 14)], fill=PAL["violet_2"])
    d.polygon([(36, 7), (43, 15), (36, 37), (21, 56), (17, 50), (30, 31)], fill=PAL["violet_core"])
    d.line((24, 18, 42, 4), fill=PAL["violet_hi"], width=2)
    save_aseprite_asset("Relics", "phantom-blade_fx", pb)

    # 5. Blood Bloom rose blossom burst
    bb = Image.new("RGBA", (36, 36))
    d = ImageDraw.Draw(bb)
    d.ellipse((5, 5, 30, 30), outline=PAL["crimson_3"], width=3)
    for ox, oy in [(18, 7), (28, 18), (18, 28), (7, 18)]:
        d.ellipse((ox - 3, oy - 3, ox + 3, oy + 3), fill=PAL["crimson_hi"])
    d.polygon([(18, 11), (25, 18), (18, 25), (11, 18)], fill=PAL["bone_hi"])
    save_aseprite_asset("Relics", "blood-bloom_fx", bb)

    # 6. Gravity Stone ground slam shockwave & rubble spikes
    gs = Image.new("RGBA", (128, 40))
    d = ImageDraw.Draw(gs)
    d.arc((4, 14, 124, 48), 185, 355, fill=PAL["violet_2"], width=5)
    d.arc((10, 18, 118, 46), 190, 350, fill=PAL["ember_4"], width=2)
    for sx, sh in [(22, 16), (42, 22), (64, 28), (86, 22), (106, 16)]:
        d.polygon([(sx - 5, 36), (sx, 36 - sh), (sx + 5, 36)], fill=PAL["violet_3"], outline=PAL["violet_core"])
    save_aseprite_asset("Relics", "gravity-stone_fx", gs)

    # 7. Frozen Clock frost crystal + animated chill crystals
    fc = Image.new("RGBA", (32, 36))
    d = ImageDraw.Draw(fc)
    d.polygon([(16, 2), (21, 13), (30, 18), (21, 23), (16, 34), (11, 23), (2, 18), (11, 13)], fill=PAL["cyan_2"])
    d.polygon([(16, 6), (19, 14), (26, 18), (19, 22), (16, 30), (13, 22), (6, 18), (13, 14)], fill=PAL["cyan_core"])
    save_aseprite_asset("Relics", "frozen-clock_fx", fc)

    for fi in range(2):
        fr = Image.new("RGBA", (18, 22))
        fd = ImageDraw.Draw(fr)
        dx = 1 if fi == 1 else -1
        fd.polygon([(9 + dx, 1), (13, 9), (9, 17), (5, 9)], fill=PAL["cyan_3"])
        fd.polygon([(9, 4), (11, 9), (9, 14), (7, 9)], fill=PAL["cyan_core"])
        save_aseprite_asset("VFX", f"relic_frost_{fi}", fr)


if __name__ == "__main__":
    build_combat_slashes_and_vfx()
    build_warden_props_and_hazards()
    build_relics()
    print("Generated Combat VFX, Warden props, and Relic halo via Aseprite pipeline.")
