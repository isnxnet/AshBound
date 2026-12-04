"""Generate detailed pixel art, normal maps, and emission maps for Sanctuary Hall, Dungeon props, and Special Rooms."""

from __future__ import annotations

from random import Random

import numpy as np
from PIL import Image, ImageDraw

from ashbound_art import PAL, height_to_normal, outline_rgba, save_aseprite_animation, save_aseprite_asset


def norm_from_alpha(img: Image.Image, strength: float = 2.4) -> Image.Image:
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = arr[..., 3]
    # Use luminance subtle height variation so bevels, seams, and carved trim pop under 2D lights
    lum = (0.299 * arr[..., 0] + 0.587 * arr[..., 1] + 0.114 * arr[..., 2]) / 255.0
    h = np.where(alpha > 0, 0.35 + lum * 0.65, 0.0).astype(np.float32)
    return height_to_normal(h, alpha, strength=strength, bevel_edge=True)


def draw_stone_arch_frame(d: ImageDraw.ImageDraw, cx: int, w: int, h: int, outer_r: int, inner_r: int, rng: Random) -> None:
    outer = [
        (cx - outer_r, h - 2), (cx - outer_r, 34), (cx - outer_r + 12, 16),
        (cx, 2), (cx + outer_r - 12, 16), (cx + outer_r, 34), (cx + outer_r, h - 2),
    ]
    inner = [
        (cx - inner_r, h - 5), (cx - inner_r, 37), (cx - inner_r + 9, 21),
        (cx, 10), (cx + inner_r - 9, 21), (cx + inner_r, 37), (cx + inner_r, h - 5),
    ]
    d.polygon(outer, fill=PAL["stone_1"], outline=PAL["ink"], width=1)
    d.line(outer[:-1], fill=PAL["stone_4"], width=1)
    d.polygon(inner, fill=PAL["abyss_0"], outline=PAL["iron_2"], width=1)
    # Stone voussoir joint lines
    for y in range(42, h - 8, 14):
        d.line((cx - outer_r + 1, y, cx - inner_r - 1, y), fill=PAL["abyss_2"])
        d.line((cx + inner_r + 1, y, cx + outer_r - 1, y), fill=PAL["abyss_2"])
        d.line((cx - outer_r + 2, y + 1, cx - inner_r - 2, y + 1), fill=PAL["stone_3"])
        d.line((cx + inner_r + 2, y + 1, cx + outer_r - 2, y + 1), fill=PAL["stone_3"])


def build_sanctuary_art() -> None:
    rng = Random(4310)

    # 1. Sanctuary Hall warm backdrop (1024x464, lit stone cathedral/sanctuary vaults without baked flat glows)
    w, h = 1024, 464
    hall = Image.new("RGBA", (w, h), PAL["abyss_1"])
    d = ImageDraw.Draw(hall)
    for y in range(h):
        warm = max(0.0, 1.0 - abs(y - 300) / 260.0)
        d.line((0, y, w, y), fill=(24 + int(12 * warm), 22 + int(8 * warm), 36 + int(7 * warm), 255))

    # Coursed ashlar masonry behind Sanctuary arches
    for row, y in enumerate(range(0, h, 24)):
        shift = (row % 2) * 28
        for x in range(-shift, w, 56):
            shade = rng.choice((PAL["abyss_2"], PAL["abyss_3"], PAL["stone_0"]))
            d.rectangle((x + 1, y + 1, x + 54, y + 22), fill=shade)
            d.line((x + 2, y + 2, x + 52, y + 2), fill=PAL["stone_1"])

    # Five soaring Sanctuary arches with recessed lancet windows and stone piers
    for ax in (84, 298, 512, 726, 940):
        outer = [(ax - 90, 442), (ax - 90, 185), (ax - 68, 122), (ax - 30, 84),
                 (ax, 46), (ax + 30, 84), (ax + 68, 122), (ax + 90, 185), (ax + 90, 442)]
        inner = [(ax - 72, 442), (ax - 72, 190), (ax - 54, 132), (ax - 21, 98),
                 (ax, 70), (ax + 21, 98), (ax + 54, 132), (ax + 72, 190), (ax + 72, 442)]
        d.polygon(outer, fill=PAL["stone_0"], outline=PAL["ink"])
        d.line(outer[:-1], fill=PAL["stone_3"], width=2)
        d.polygon(inner, fill=PAL["abyss_0"], outline=PAL["stone_2"], width=1)
        for y in range(200, 440, 22):
            d.line((ax - 88, y, ax - 74, y), fill=PAL["abyss_1"])
            d.line((ax + 74, y, ax + 88, y), fill=PAL["abyss_1"])
        # Tall recessed leaded-glass/iron tracery bay
        d.rectangle((ax - 46, 215, ax + 46, 418), outline=PAL["abyss_3"], width=2)
        for gy in range(248, 415, 34):
            d.line((ax - 46, gy, ax + 46, gy), fill=PAL["abyss_3"])
        for gx in (-28, 0, 28):
            d.line((ax + gx, 215, ax + gx, 418), fill=PAL["abyss_3"], width=2)

    # Fluted engaged piers between arches
    for px in (190, 406, 618, 832):
        d.rectangle((px - 12, 155, px + 12, 442), fill=PAL["stone_1"], outline=PAL["ink"])
        d.line((px - 10, 157, px - 10, 440), fill=PAL["stone_3"], width=2)
        d.line((px + 9, 157, px + 9, 440), fill=PAL["abyss_2"], width=2)
        for y in range(175, 435, 22):
            d.line((px - 11, y, px + 11, y), fill=PAL["abyss_2"])

    save_aseprite_asset("Sanctuary", "hall", hall, normal=norm_from_alpha(hall, 1.8))

    # 2. Character Pedestal (92x115) — ornate stone dais + detailed Exile memorial statue + glowing amber visor & candles
    ped = Image.new("RGBA", (92, 115))
    pd = ImageDraw.Draw(ped)
    ped_e = Image.new("RGBA", (92, 115))
    pde = ImageDraw.Draw(ped_e)
    # Stepped carved plinth
    pd.polygon([(4, 114), (6, 97), (14, 95), (16, 82), (76, 82), (78, 95), (86, 97), (88, 114)],
               fill=PAL["stone_1"], outline=PAL["ink"])
    pd.rectangle((14, 98, 78, 107), fill=PAL["abyss_2"], outline=PAL["ink"])
    pd.line((10, 97, 82, 97), fill=PAL["lip_2"], width=2)
    pd.line((18, 83, 74, 83), fill=PAL["lip_3"], width=2)
    pd.line((11, 111, 81, 111), fill=PAL["stone_3"])
    # Brass memorial plaque
    pd.rectangle((34, 99, 58, 106), fill=PAL["brass_1"], outline=PAL["ink"])
    pd.line((36, 102, 56, 102), fill=PAL["brass_3"])
    # Statue of The Exile (carved dark slate + crimson weathered sash)
    pd.polygon([(28, 81), (27, 60), (32, 48), (32, 34), (36, 20), (41, 10), (50, 9),
                (58, 15), (62, 27), (61, 41), (67, 52), (64, 81)], fill=PAL["stone_2"], outline=PAL["ink"])
    pd.polygon([(31, 66), (43, 49), (56, 52), (60, 79), (35, 80)], fill=PAL["stone_0"], outline=PAL["ink"])
    pd.line((35, 50, 57, 48), fill=PAL["stone_4"], width=2)
    pd.line((36, 59, 51, 60), fill=PAL["stone_hi"], width=1)
    # Helm & glowing amber visor slit
    pd.polygon([(34, 28), (37, 16), (48, 11), (56, 14), (61, 22), (56, 33), (44, 34), (37, 32)],
               fill=PAL["iron_3"], outline=PAL["ink"])
    pd.line((44, 26, 59, 24), fill=PAL["ink"], width=3)
    pd.line((49, 25, 56, 24), fill=PAL["ember_3"], width=1)
    pde.line((49, 25, 56, 24), fill=PAL["ember_3"], width=1)
    # Flanking brass candles on plinth
    for cx in (20, 70):
        pd.rectangle((cx - 2, 74, cx + 2, 83), fill=PAL["bone_2"], outline=PAL["ink"])
        pd.rectangle((cx - 3, 81, cx + 3, 84), fill=PAL["brass_2"], outline=PAL["ink"])
        pd.point((cx, 72), fill=PAL["ember_4"])
        pd.point((cx, 73), fill=PAL["ember_2"])
        pde.rectangle((cx - 1, 71, cx + 1, 73), fill=PAL["ember_4"])
    save_aseprite_asset("Sanctuary", "pedestal", ped, normal=norm_from_alpha(ped, 2.6), emission=ped_e)

    # 3. Weapon Rack (102x94) — heavy timber & iron rack displaying Straight Sword, Greatsword & Magic Staff
    rk = Image.new("RGBA", (102, 94))
    rd = ImageDraw.Draw(rk)
    rk_e = Image.new("RGBA", (102, 94))
    rde = ImageDraw.Draw(rk_e)
    # Heavy A-frame timber posts & base
    rd.polygon([(7, 91), (12, 8), (21, 8), (23, 91)], fill=PAL["wood_1"], outline=PAL["ink"])
    rd.polygon([(79, 91), (81, 8), (90, 8), (95, 91)], fill=PAL["wood_1"], outline=PAL["ink"])
    rd.line((14, 10, 14, 88), fill=PAL["wood_3"])
    rd.line((83, 10, 83, 88), fill=PAL["wood_3"])
    rd.rectangle((11, 11, 91, 21), fill=PAL["wood_2"], outline=PAL["ink"])
    rd.rectangle((11, 66, 91, 76), fill=PAL["wood_2"], outline=PAL["ink"])
    rd.rectangle((6, 86, 96, 93), fill=PAL["iron_1"], outline=PAL["ink"])
    rd.line((8, 87, 94, 87), fill=PAL["iron_3"])
    for bx in (17, 85):
        for by in (16, 71):
            rd.rectangle((bx - 2, by - 2, bx + 2, by + 2), fill=PAL["brass_2"], outline=PAL["ink"])
            rd.point((bx - 1, by - 1), fill=PAL["brass_hi"])
    # Displayed Straight Sword (top shelf)
    rd.polygon([(24, 39), (79, 28), (85, 31), (78, 35), (25, 43)], fill=PAL["iron_4"], outline=PAL["ink"])
    rd.line((27, 39, 80, 29), fill=PAL["iron_hi"])
    rd.line((23, 33, 27, 46), fill=PAL["brass_2"], width=3)
    rd.line((13, 42, 24, 40), fill=PAL["wood_3"], width=3)
    # Displayed Magic Staff (bottom shelf) with glowing cyan crystal!
    rd.line((21, 56, 74, 54), fill=PAL["wood_2"], width=3)
    rd.polygon([(73, 50), (80, 54), (73, 58), (69, 54)], fill=PAL["cyan_2"], outline=PAL["ink"])
    rd.point((74, 53), fill=PAL["cyan_core"])
    rde.polygon([(73, 51), (79, 54), (73, 57), (70, 54)], fill=PAL["cyan_3"])
    save_aseprite_asset("Sanctuary", "rack", rk, normal=norm_from_alpha(rk, 2.5), emission=rk_e)

    # 4. Sanctuary Dungeon Gate (124x142) — monumental arch with brass diamond & HDR glow
    gt = Image.new("RGBA", (124, 142))
    gd = ImageDraw.Draw(gt)
    gt_e = Image.new("RGBA", (124, 142))
    gde = ImageDraw.Draw(gt_e)
    draw_stone_arch_frame(gd, 62, 124, 142, 58, 43, rng)
    for bx in range(25, 101, 10):
        gd.rectangle((bx, 42, bx + 3, 136), fill=PAL["iron_1"], outline=PAL["ink"])
        gd.line((bx + 1, 43, bx + 1, 135), fill=PAL["iron_3"])
    for ry in (62, 98, 124):
        gd.rectangle((20, ry, 103, ry + 3), fill=PAL["iron_0"])
        for rx in range(26, 98, 20):
            gd.point((rx + 1, ry + 1), fill=PAL["brass_2"])
    # Tarnished brass keystone diamond with glowing core
    gd.polygon([(62, 23), (71, 32), (62, 41), (53, 32)], fill=PAL["brass_2"], outline=PAL["ink"])
    gd.polygon([(62, 27), (67, 32), (62, 37), (57, 32)], fill=PAL["ember_4"])
    gde.polygon([(62, 27), (67, 32), (62, 37), (57, 32)], fill=PAL["ember_3"])
    gd.rectangle((2, 136, 121, 141), fill=PAL["stone_2"], outline=PAL["ink"])
    gd.line((4, 136, 119, 136), fill=PAL["lip_2"])
    save_aseprite_asset("Sanctuary", "entry", gt, normal=norm_from_alpha(gt, 2.6), emission=gt_e)


def build_dungeon_props() -> None:
    rng = Random(8801)
    # Gates (60x78), Hatches (58x75), Descent Seal (83x93)
    for name, gw, gh, gem_col, glow_col in [
        ("gate", 60, 78, "brass_3", "ember_3"),
        ("hatch", 58, 75, "teal_2", "teal_3"),
        ("seal", 83, 93, "brass_3", "gold_hi"),
    ]:
        im = Image.new("RGBA", (gw, gh))
        d = ImageDraw.Draw(im)
        em = Image.new("RGBA", (gw, gh))
        ed = ImageDraw.Draw(em)
        cx = gw // 2
        draw_stone_arch_frame(d, cx, gw, gh, cx - 3, cx - 10, rng)
        for bx in range(cx - (cx - 14), cx + (cx - 12), 7):
            d.rectangle((bx, 24, bx + 2, gh - 7), fill=PAL["iron_1"], outline=PAL["ink"])
            d.line((bx + 1, 25, bx + 1, gh - 8), fill=PAL["iron_3"])
        for ry in (30, gh - 18):
            d.rectangle((cx - (cx - 10), ry, cx + (cx - 10), ry + 3), fill=PAL["iron_0"])
        d.polygon([(cx, 12), (cx + 6, 19), (cx, 26), (cx - 6, 19)], fill=PAL[gem_col], outline=PAL["ink"])
        d.polygon([(cx, 15), (cx + 3, 19), (cx, 23), (cx - 3, 19)], fill=PAL[glow_col])
        ed.polygon([(cx, 15), (cx + 3, 19), (cx, 23), (cx - 3, 19)], fill=PAL[glow_col])
        d.rectangle((2, gh - 5, gw - 3, gh - 1), fill=PAL["stone_2"], outline=PAL["ink"])
        d.line((4, gh - 5, gw - 5, gh - 5), fill=PAL["lip_2"])
        save_aseprite_asset("Dungeon", name, im, normal=norm_from_alpha(im, 2.5), emission=em)

    # Supply Chest & Opened Supply Chest (44x31)
    for opened in (False, True):
        ch = Image.new("RGBA", (44, 31))
        d = ImageDraw.Draw(ch)
        em = Image.new("RGBA", (44, 31))
        ed = ImageDraw.Draw(em)
        if not opened:
            d.polygon([(2, 12), (6, 5), (37, 5), (41, 12), (41, 29), (2, 29)], fill=PAL["wood_2"], outline=PAL["ink"])
            d.rectangle((3, 13, 40, 16), fill=PAL["wood_0"])
            d.line((6, 7, 37, 7), fill=PAL["wood_hi"], width=2)
            for x in (6, 35):
                d.rectangle((x, 6, x + 3, 28), fill=PAL["brass_2"], outline=PAL["ink"])
                d.point((x + 1, 8), fill=PAL["brass_hi"])
            d.rectangle((18, 12, 25, 20), fill=PAL["brass_3"], outline=PAL["ink"])
            d.point((21, 15), fill=PAL["gold_hi"])
            ed.point((21, 15), fill=PAL["brass_3"])
        else:
            d.polygon([(4, 17), (8, 4), (35, 4), (39, 17)], fill=PAL["wood_1"], outline=PAL["ink"])
            d.line((9, 6, 34, 6), fill=PAL["brass_2"])
            d.polygon([(7, 17), (10, 9), (33, 9), (36, 17)], fill=PAL["abyss_0"], outline=PAL["brass_2"])
            d.rectangle((2, 17, 41, 29), fill=PAL["wood_2"], outline=PAL["ink"])
            d.line((4, 18, 39, 18), fill=PAL["gold_hi"])
            for x in (6, 35):
                d.rectangle((x, 18, x + 3, 28), fill=PAL["brass_2"], outline=PAL["ink"])
            d.rectangle((19, 19, 24, 24), fill=PAL["brass_3"], outline=PAL["ink"])
            ed.line((10, 17, 33, 17), fill=PAL["gold_hi"])
        save_aseprite_asset(
            "Dungeon",
            "chest_open" if opened else "chest",
            ch,
            normal=norm_from_alpha(ch, 2.5),
            emission=em,
        )


def build_special_rooms_and_icons() -> None:
    # 1. Wandering Trader (202x144) — warm merchant stall, hanging lanterns, glowing potions, hooded trader
    tr = Image.new("RGBA", (202, 144))
    d = ImageDraw.Draw(tr)
    tr_e = Image.new("RGBA", (202, 144))
    te = ImageDraw.Draw(tr_e)
    # Timber stall frame
    d.polygon([(12, 138), (14, 46), (54, 14), (170, 20), (192, 48), (192, 138)], fill=PAL["wood_0"], outline=PAL["ink"])
    for x in (18, 184):
        d.rectangle((x - 4, 48, x + 4, 137), fill=PAL["wood_2"], outline=PAL["ink"])
        d.line((x - 2, 50, x - 2, 135), fill=PAL["wood_hi"])
    # Rust-crimson canopy with scalloped trim & gold braid
    d.polygon([(5, 48), (44, 6), (159, 6), (197, 48), (183, 60), (17, 60)], fill=PAL["cloak_1"], outline=PAL["ink"])
    for sx in range(30, 175, 28):
        d.line((sx, 8, sx - 8, 47), fill=PAL["cloak_2"], width=3)
    for x in range(18, 175, 27):
        d.polygon([(x, 48), (x + 23, 48), (x + 23, 62), (x + 11, 68), (x, 62)], fill=PAL["rust_2"], outline=PAL["ink"])
        d.line((x + 2, 50, x + 21, 50), fill=PAL["brass_3"])
    d.line((16, 47, 184, 47), fill=PAL["brass_3"], width=2)
    # Potion shelves & glowing vials
    for sx, sy in ((27, 83), (132, 83), (31, 103), (132, 103)):
        d.rectangle((sx, sy, sx + 40, sy + 4), fill=PAL["wood_3"], outline=PAL["ink"])
        for j, (col, glow) in ((7, ("teal_2", "teal_3")), (19, ("ember_3", "ember_4")), (31, ("violet_2", "violet_3"))):
            d.polygon([(sx + j - 3, sy), (sx + j - 3, sy - 7), (sx + j + 3, sy - 9), (sx + j + 4, sy - 2), (sx + j + 2, sy)],
                      fill=PAL[col], outline=PAL["ink"])
            d.point((sx + j, sy - 5), fill=PAL[glow])
            te.rectangle((sx + j - 1, sy - 6, sx + j + 1, sy - 3), fill=PAL[glow])
    # Interior timber backdrop & hanging brass chain/drapery (animated Merchant NPC stands in front of this)
    d.rectangle((70, 56, 132, 114), fill=PAL["abyss_1"])
    for px in range(74, 132, 10):
        d.line((px, 58, px, 113), fill=PAL["wood_0"])
    d.polygon([(70, 58), (85, 58), (74, 88), (70, 92)], fill=PAL["cloak_0"])
    d.polygon([(132, 58), (117, 58), (128, 88), (132, 92)], fill=PAL["cloak_0"])
    d.line((96, 58, 96, 70), fill=PAL["iron_2"])
    d.ellipse((93, 70, 99, 76), outline=PAL["brass_2"], width=1)
    # Counter & coin stacks + hanging lanterns
    d.polygon([(8, 114), (193, 114), (191, 136), (10, 136)], fill=PAL["wood_2"], outline=PAL["ink"])
    d.rectangle((7, 113, 194, 118), fill=PAL["brass_2"], outline=PAL["ink"])
    d.line((9, 114, 192, 114), fill=PAL["brass_hi"])
    for cx in range(36, 62, 7):
        d.ellipse((cx, 108, cx + 6, 113), fill=PAL["brass_3"], outline=PAL["ink"])
    for lx in (24, 178):
        d.line((lx, 60, lx, 68), fill=PAL["iron_2"])
        d.rectangle((lx - 4, 68, lx + 4, 78), fill=PAL["ember_3"], outline=PAL["ink"])
        te.rectangle((lx - 2, 70, lx + 2, 76), fill=PAL["ember_core"])
    save_aseprite_asset("Progression", "trader", tr, normal=norm_from_alpha(tr, 2.4), emission=tr_e)

    build_merchant_animation()
    build_other_special_rooms()


def build_merchant_animation() -> None:
    # Shared 72 x 56 canvas. The cloak hem is hidden behind the counter.
    def draw_merchant_npc(bob: int = 0, head_dx: int = 0, pose: str = "idle", bright_eyes: bool = False, blink: bool = False):
        npc = Image.new("RGBA", (72, 56))
        nd = ImageDraw.Draw(npc)
        npc_e = Image.new("RGBA", (72, 56))
        ned = ImageDraw.Draw(npc_e)
        by = bob
        hx = head_dx
        # Layered traveling cloak & furred collar
        nd.polygon([(11, 55), (15, 31 + by), (26, 20 + by), (44, 19 + by), (55, 29 + by), (62, 55)],
                   fill=PAL["iron_1"], outline=PAL["ink"])
        nd.polygon([(18, 54), (22, 33 + by), (34, 24 + by), (46, 30 + by), (50, 54)], fill=PAL["iron_2"])
        # Warm crimson scarf / satchel strap
        nd.polygon([(23, 21 + by), (47, 21 + by), (50, 29 + by), (36, 33 + by), (20, 28 + by)],
                   fill=PAL["cloak_1"], outline=PAL["ink"])
        nd.line((25, 23 + by, 45, 23 + by), fill=PAL["cloak_3"])
        nd.line((26, 30 + by, 42, 47 + by), fill=PAL["brass_2"], width=2)
        # Hood & glowing amber-gold eyes
        nd.polygon([(24 + hx, 22 + by), (27 + hx, 9 + by), (36 + hx, 4 + by),
                    (46 + hx, 8 + by), (49 + hx, 20 + by), (41 + hx, 26 + by), (30 + hx, 25 + by)],
                   fill=PAL["iron_2"], outline=PAL["ink"])
        nd.polygon([(29 + hx, 20 + by), (33 + hx, 11 + by), (43 + hx, 12 + by),
                    (45 + hx, 20 + by), (37 + hx, 24 + by)],
                   fill=PAL["abyss_0"], outline=PAL["ink"])
        nd.line((29 + hx, 9 + by, 44 + hx, 8 + by), fill=PAL["iron_4"])
        eye_col = (255, 246, 175, 255) if bright_eyes else PAL["gold_hi"]
        if blink:
            nd.line((33 + hx, 18 + by, 35 + hx, 18 + by), fill=PAL["brass_1"])
            nd.line((41 + hx, 18 + by, 43 + hx, 18 + by), fill=PAL["brass_1"])
        else:
            nd.line((33 + hx, 17 + by, 36 + hx, 18 + by), fill=eye_col, width=2)
            nd.line((40 + hx, 18 + by, 43 + hx, 17 + by), fill=eye_col, width=2)
            ned.point((34 + hx, 17 + by), fill=eye_col)
            ned.point((41 + hx, 17 + by), fill=eye_col)

        # Expressive hands / props above counter line (y~46..54)
        if pose == "idle":
            nd.rectangle((26, 48 + by, 32, 54), fill=PAL["wood_2"], outline=PAL["ink"])
            nd.rectangle((42, 49 + by, 48, 54), fill=PAL["wood_2"], outline=PAL["ink"])
        elif pose == "idle_tap":
            nd.rectangle((26, 46 + by, 32, 52), fill=PAL["wood_2"], outline=PAL["ink"])
            nd.rectangle((42, 49 + by, 48, 54), fill=PAL["wood_2"], outline=PAL["ink"])
        elif pose == "inspect_vial":
            nd.line((42, 34 + by, 51, 29 + by), fill=PAL["iron_2"], width=4)
            nd.polygon([(50, 22), (55, 22), (57, 31), (48, 31)], fill=PAL["teal_3"], outline=PAL["ink"])
            nd.point((52, 26), fill=PAL["teal_core"])
            ned.rectangle((51, 24, 54, 29), fill=PAL["teal_3"])
        elif pose == "inspect_coin":
            nd.line((25, 36 + by, 18, 30 + by), fill=PAL["iron_2"], width=4)
            nd.ellipse((14, 21 + by, 21, 28 + by), fill=PAL["gold_hi"], outline=PAL["brass_1"])
            ned.ellipse((15, 22 + by, 19, 26 + by), fill=PAL["gold_hi"])
        elif pose == "greet":
            nd.line((44, 34 + by, 56, 26 + by), fill=PAL["iron_3"], width=4)
            nd.ellipse((54, 22 + by, 60, 28 + by), fill=PAL["brass_3"], outline=PAL["ink"])
        elif pose == "celebrate":
            nd.line((45, 35 + by, 52, 30 + by), fill=PAL["iron_3"], width=5)
            nd.ellipse((49, 26 + by, 55, 32 + by), fill=PAL["brass_3"], outline=PAL["ink"])
            nd.point((52, 27 + by), fill=PAL["gold_hi"])

        npc = outline_rgba(npc, PAL["ink_deep"])
        return npc, norm_from_alpha(npc, 2.3), npc_e

    npc_tags = {
        "idle": [
            (*draw_merchant_npc(bob=0, head_dx=0, pose="idle"), 260),
            (*draw_merchant_npc(bob=1, head_dx=0, pose="idle_tap", blink=True), 100),
            (*draw_merchant_npc(bob=1, head_dx=1, pose="idle"), 260),
            (*draw_merchant_npc(bob=0, head_dx=0, pose="idle"), 240),
        ],
        "inspect": [
            (*draw_merchant_npc(bob=0, head_dx=1, pose="inspect_vial"), 210),
            (*draw_merchant_npc(bob=-1, head_dx=1, pose="inspect_vial", bright_eyes=True), 220),
            (*draw_merchant_npc(bob=0, head_dx=-1, pose="inspect_coin"), 210),
            (*draw_merchant_npc(bob=1, head_dx=-1, pose="inspect_coin", bright_eyes=True), 220),
        ],
        "greet": [
            (*draw_merchant_npc(bob=-1, head_dx=1, pose="greet", bright_eyes=True), 150),
            (*draw_merchant_npc(bob=0, head_dx=1, pose="greet", bright_eyes=True), 180),
            (*draw_merchant_npc(bob=0, head_dx=0, pose="idle", bright_eyes=True), 160),
        ],
        "celebrate": [
            (*draw_merchant_npc(bob=-2, head_dx=0, pose="celebrate", bright_eyes=True), 140),
            (*draw_merchant_npc(bob=0, head_dx=1, pose="celebrate", bright_eyes=True), 150),
            (*draw_merchant_npc(bob=0, head_dx=0, pose="idle"), 150),
        ],
    }
    npc_export = {
        tag: [f"merchant_npc_{tag}_{i}" for i in range(len(frames))]
        for tag, frames in npc_tags.items()
    }
    save_aseprite_animation("Progression", "merchant_npc", npc_tags, export_individual_frames=npc_export)

def build_other_special_rooms() -> None:
    # 2. Relic Forge (134x116) — horned anvil under glowing violet rune arch
    for exhausted in (False, True):
        fg = Image.new("RGBA", (134, 116))
        fd = ImageDraw.Draw(fg)
        fg_e = Image.new("RGBA", (134, 116))
        fe = ImageDraw.Draw(fg_e)
        rune_col = PAL["stone_2"] if exhausted else PAL["violet_3"]
        core_col = PAL["stone_3"] if exhausted else PAL["violet_core"]
        fd.polygon([(12, 113), (17, 58), (34, 26), (66, 4), (100, 27), (116, 58), (122, 113)],
                   fill=PAL["stone_1"], outline=PAL["ink"])
        fd.line((18, 106, 22, 60, 39, 32, 66, 10, 95, 33, 109, 60, 114, 106), fill=PAL["stone_4"], width=2)
        fd.polygon([(31, 96), (32, 69), (51, 46), (66, 38), (83, 46), (101, 68), (102, 97)],
                   fill=PAL["abyss_0"], outline=PAL["iron_2"])
        for rx, ry in [(31, 52), (44, 34), (66, 22), (92, 38), (106, 63)]:
            fd.polygon([(rx, ry - 5), (rx + 4, ry), (rx, ry + 5), (rx - 4, ry)], fill=rune_col, outline=PAL["ink"])
            if not exhausted:
                fe.polygon([(rx, ry - 3), (rx + 2, ry), (rx, ry + 3), (rx - 2, ry)], fill=core_col)
        # Heavy forged anvil
        fd.polygon([(29, 83), (41, 73), (102, 73), (95, 85), (78, 90), (78, 101),
                    (94, 106), (92, 113), (43, 113), (43, 105), (56, 101), (57, 91), (42, 87)],
                   fill=PAL["iron_2"], outline=PAL["ink"])
        fd.line((42, 74, 98, 74), fill=rune_col, width=2)
        if not exhausted:
            fe.line((43, 74, 96, 74), fill=PAL["violet_3"], width=2)
            for fx, fy in [(52, 61), (65, 51), (75, 63), (86, 55)]:
                fd.polygon([(fx - 3, fy + 3), (fx, fy - 5), (fx + 4, fy), (fx + 1, fy + 4)], fill=PAL["violet_hi"])
                fe.polygon([(fx - 2, fy + 2), (fx, fy - 4), (fx + 3, fy), (fx + 1, fy + 3)], fill=PAL["violet_core"])
        save_aseprite_asset(
            "Progression",
            "forge_cold" if exhausted else "forge",
            fg,
            normal=norm_from_alpha(fg, 2.5),
            emission=fg_e,
        )

    # 3. Rest Shrine (139x116) — Gothic stone fountain with glowing mint cross, water cascade & candles
    for exhausted in (False, True):
        sh = Image.new("RGBA", (139, 116))
        sd = ImageDraw.Draw(sh)
        sh_e = Image.new("RGBA", (139, 116))
        se = ImageDraw.Draw(sh_e)
        wat = PAL["stone_2"] if exhausted else PAL["teal_3"]
        wat_hi = PAL["stone_3"] if exhausted else PAL["teal_core"]
        sd.polygon([(9, 112), (13, 88), (26, 79), (48, 73), (58, 56), (58, 21), (70, 8),
                    (82, 21), (82, 57), (94, 73), (118, 80), (129, 89), (129, 112)],
                   fill=PAL["stone_1"], outline=PAL["ink"])
        sd.line((15, 89, 32, 83, 70, 76, 110, 83, 124, 89), fill=PAL["stone_4"], width=2)
        sd.ellipse((21, 83, 117, 102), fill=PAL["abyss_1"], outline=PAL["ink"], width=2)
        sd.arc((27, 86, 111, 100), 5, 185, fill=wat, width=3)
        if not exhausted:
            se.arc((30, 88, 108, 99), 10, 175, fill=wat, width=2)
            for fx in (63, 68, 73, 78):
                sd.line((70, 53, fx, 68, fx - 1, 91), fill=wat, width=2)
                se.line((70, 54, fx, 68, fx - 1, 89), fill=wat_hi, width=1)
        sd.line((70, 27, 70, 48), fill=wat, width=4)
        sd.line((62, 37, 78, 37), fill=wat, width=4)
        if not exhausted:
            se.line((70, 28, 70, 47), fill=wat_hi, width=2)
            se.line((63, 37, 77, 37), fill=wat_hi, width=2)
        for cx in (21, 34, 106, 120):
            sd.rectangle((cx, 70, cx + 3, 80), fill=PAL["bone_2"], outline=PAL["ink"])
            sd.point((cx + 1, 68), fill=PAL["ember_4"] if not exhausted else PAL["stone_2"])
            if not exhausted:
                se.rectangle((cx + 1, 67, cx + 2, 69), fill=PAL["ember_4"])
        save_aseprite_asset(
            "Progression",
            "shrine_dry" if exhausted else "shrine",
            sh,
            normal=norm_from_alpha(sh, 2.5),
            emission=sh_e,
        )

    # 4. Lockbox Vault Chest (124x80)
    for opened in (False, True):
        trb = Image.new("RGBA", (124, 80))
        td = ImageDraw.Draw(trb)
        tre = Image.new("RGBA", (124, 80))
        ted = ImageDraw.Draw(tre)
        # Stepped stone plinth
        td.polygon([(10, 77), (13, 67), (31, 61), (93, 61), (111, 67), (114, 77)], fill=PAL["stone_1"], outline=PAL["ink"])
        td.line((15, 67, 109, 67), fill=PAL["lip_2"])
        td.polygon([(20, 44), (102, 44), (97, 65), (26, 65)], fill=PAL["wood_2"], outline=PAL["ink"])
        lid = [(19, 45), (26, 32), (44, 27), (86, 27), (98, 33), (103, 45)]
        if opened:
            td.rectangle((23, 32, 100, 45), fill=PAL["abyss_0"])
            lid = [(25, 32), (31, 15), (90, 15), (98, 32)]
            for cx, cy in [(30, 38), (41, 36), (60, 40), (74, 37), (87, 37)]:
                td.ellipse((cx, cy, cx + 8, cy + 4), fill=PAL["brass_hi"], outline=PAL["brass_1"])
                ted.ellipse((cx + 1, cy + 1, cx + 6, cy + 3), fill=PAL["gold_hi"])
        td.polygon(lid, fill=PAL["wood_3"], outline=PAL["ink"])
        td.line(lid[1:-1], fill=PAL["gold_hi"], width=2)
        for bx in (34, 84):
            td.rectangle((bx, 40, bx + 6, 63), fill=PAL["brass_2"], outline=PAL["ink"])
            td.line((bx + 2, 43, bx + 2, 61), fill=PAL["brass_hi"])
        td.polygon([(61, 38), (70, 46), (62, 57), (53, 47)], fill=PAL["brass_3"], outline=PAL["ink"])
        td.point((61, 46), fill=PAL["gold_hi"])
        ted.rectangle((60, 45, 63, 48), fill=PAL["gold_hi"])
        save_aseprite_asset(
            "Progression",
            "treasure_open" if opened else "treasure",
            trb,
            normal=norm_from_alpha(trb, 2.5),
            emission=tre,
        )

    # 5. Iron Descent Stairway (146x130)
    ds = Image.new("RGBA", (146, 130))
    dd = ImageDraw.Draw(ds)
    dse = Image.new("RGBA", (146, 130))
    dse_d = ImageDraw.Draw(dse)
    draw_stone_arch_frame(dd, 73, 146, 130, 62, 46, Random(77))
    for y in range(70, 123, 8):
        dx = (y - 66) // 3
        dd.line((54 - dx, y, 92 + dx, y), fill=PAL["stone_3"], width=2)
        dd.line((55 - dx, y + 2, 91 + dx, y + 2), fill=PAL["abyss_1"], width=2)
    dd.line((64, 49, 73, 58, 82, 49), fill=PAL["teal_3"], width=3)
    dd.line((66, 58, 73, 66, 80, 58), fill=PAL["teal_hi"], width=2)
    dse_d.line((64, 49, 73, 58, 82, 49), fill=PAL["teal_hi"], width=2)
    dse_d.line((66, 58, 73, 66, 80, 58), fill=PAL["teal_core"], width=2)
    for sx in (22, 124):
        dd.rectangle((sx - 2, 64, sx + 2, 74), fill=PAL["brass_3"], outline=PAL["ink"])
        dse_d.point((sx, 67), fill=PAL["ember_4"])
    save_aseprite_asset("Progression", "descent", ds, normal=norm_from_alpha(ds, 2.5), emission=dse)


if __name__ == "__main__":
    build_sanctuary_art()
    build_dungeon_props()
    build_special_rooms_and_icons()
    print("Generated Sanctuary, Dungeon, and Special Room art via Aseprite pipeline.")
