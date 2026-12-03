"""Generate detailed pixel art, normal maps, and emission maps for all Forgotten Prison Enemies and The Warden."""

from __future__ import annotations

import math
from typing import Tuple

import numpy as np
from PIL import Image, ImageDraw

from ashbound_art import PAL, height_to_normal, outline_rgba, save_aseprite_animation, save_aseprite_asset


def make_norm(img: Image.Image, strength: float = 2.5) -> Image.Image:
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = arr[..., 3]
    lum = (0.299 * arr[..., 0] + 0.587 * arr[..., 1] + 0.114 * arr[..., 2]) / 255.0
    h = np.where(alpha > 0, 0.35 + lum * 0.65, 0.0).astype(np.float32)
    return height_to_normal(h, alpha, strength=strength, bevel_edge=True)


def draw_enemy_frame(kind: str, pose: str) -> Tuple[Image.Image, Image.Image, Image.Image]:
    """76x80 enemy frame anchored at y=75."""
    im = Image.new("RGBA", (76, 80))
    d = ImageDraw.Draw(im)
    em = Image.new("RGBA", (76, 80))
    ed = ImageDraw.Draw(em)

    attack = pose.endswith("strike")
    windup = pose.endswith("prepare")
    dead = pose == "death"
    lean = -3 if windup or pose == "hurt" else 4 if attack else 0
    top = 5 if kind == "sentinel" else 13
    if pose == "defend":
        top += 3

    if dead:
        # Authentic collapsed fallen pose at y=75 instead of rotated standing sprite
        if kind == "bat":
            d.polygon([(18, 66), (34, 59), (54, 62), (61, 70), (42, 74), (22, 73)], fill=PAL["violet_1"])
            d.line((25, 65, 48, 66), fill=PAL["magenta_2"], width=2)
            d.ellipse((35, 63, 44, 71), fill=PAL["violet_2"])
        else:
            body_col = {
                "archer": PAL["rust_1"],
                "sentinel": PAL["iron_2"],
                "bomber": PAL["wood_2"],
                "acolyte": PAL["violet_1"],
            }[kind]
            trim_col = {
                "archer": PAL["bone_2"],
                "sentinel": PAL["brass_2"],
                "bomber": PAL["brass_3"],
                "acolyte": PAL["magenta_3"],
            }[kind]
            d.polygon([(12, 66), (29, 60), (52, 61), (63, 68), (58, 75), (16, 75)], fill=body_col)
            d.line((18, 64, 52, 65), fill=trim_col, width=2)
            # Fallen head/helm
            head_col = PAL["bone_3"] if kind == "archer" else PAL["iron_3"] if kind == "sentinel" else body_col
            d.ellipse((49, 60, 62, 73), fill=head_col)
        im = outline_rgba(im, PAL["ink_deep"])
        return im, make_norm(im, 2.3), em

    if kind == "bat":
        spread = 29 if pose == "idle" else 20 if attack else 26
        tip = 42 if pose == "stride" else 49 if attack else 34 if windup else 44
        wing_l = [(34, 57), (26, 49 if not attack else 56), (38 - spread, tip),
                  (12, 58), (20, 55), (23, 66), (28, 60), (32, 67)]
        wing_r = [(76 - x, y - (2 if attack else 0)) for x, y in wing_l]
        d.polygon(wing_l, fill=PAL["violet_0"])
        d.polygon(wing_r, fill=PAL["violet_1"])
        d.line([(38 - spread, tip), (27, 54), (30, 62)], fill=PAL["magenta_3"], width=1)
        d.line([(38 + spread, tip), (48, 53), (45, 62)], fill=PAL["magenta_3"], width=1)
        d.polygon([(31, 64), (30, 48), (36, 53), (40, 53), (45, 48), (48, 60), (46, 67), (39, 73), (34, 71)],
                  fill=PAL["violet_2"])
        # Glowing bat eyes & fangs
        d.point((35, 57), fill=PAL["crimson_hi"])
        d.point((42, 57), fill=PAL["crimson_hi"])
        ed.point((35, 57), fill=PAL["crimson_hi"])
        ed.point((42, 57), fill=PAL["crimson_hi"])
        d.line([(39, 68), (42, 66), (45, 69)], fill=PAL["bone_hi"], width=1)
        im = outline_rgba(im, PAL["ink_deep"])
        return im, make_norm(im, 2.4), em

    # Humanoid / armored silhouettes
    pal = {
        "archer": ("rust_0", "rust_2", "bone_2"),
        "sentinel": ("iron_0", "iron_2", "brass_2"),
        "bomber": ("wood_1", "wood_3", "ember_3"),
        "acolyte": ("violet_0", "violet_2", "magenta_3"),
    }[kind]
    dk, md, tr = PAL[pal[0]], PAL[pal[1]], PAL[pal[2]]
    wide = 13 if kind == "sentinel" else 9

    for sign in (-1, 1):
        lx = 38 + sign * (wide - 6)
        step = sign * 4 if pose == "stride" else sign
        d.polygon(
            [(lx - 4, 54), (lx + 5, 54), (lx + 5 + step, 68), (lx + 8 + step, 72),
             (lx + 7 + step, 75), (lx - 5 + step, 75), (lx - 7 + step, 70)],
            fill=dk,
        )
        d.line([(lx - 2, 60), (lx - 2 + step, 69), (lx + 4 + step, 69)], fill=md, width=2)

    x = 36 + lean
    d.polygon([(x - wide, 28), (x + wide, 27), (x + wide + 5, 36), (x + wide + 3, 49),
               (x + wide + 5, 62), (x - wide - 5, 65), (x - wide - 2, 50), (x - wide - 4, 37)], fill=dk)
    d.polygon([(x - wide, 34), (x + wide, 32), (x + wide, 43), (x + 6, 48), (x - 6, 48), (x - wide, 42)], fill=md)
    d.line([(x - wide, 37), (x - 3, 34), (x + wide, 35)], fill=tr, width=1)
    d.rectangle((x - wide, 48, x + wide + 2, 51), fill=PAL["iron_0"])
    d.rectangle((x + 3, 48, x + 7, 52), fill=tr)

    if kind == "archer":
        # Skeletal skull + glowing eye sockets + ribcage + curved bow
        d.polygon([(x - 9, top + 2), (x - 3, top), (x + 7, top + 2), (x + 12, top + 8),
                   (x + 8, top + 15), (x + 4, top + 18), (x - 3, top + 15), (x - 9, top + 11)], fill=PAL["bone_3"])
        d.line([(x - 2, top + 7), (x + 7, top + 7), (x + 10, top + 9)], fill=PAL["ink_deep"], width=3)
        d.point((x + 4, top + 7), fill=PAL["ember_3"])
        d.point((x + 8, top + 7), fill=PAL["ember_3"])
        ed.point((x + 4, top + 7), fill=PAL["ember_3"])
        ed.point((x + 8, top + 7), fill=PAL["ember_3"])
        for y in (38, 42, 46):
            d.line([(x - 4, y), (x + 7, y - 2)], fill=PAL["bone_hi"], width=1)
        bow = 53 if windup else 58 if attack else 48
        d.line([(bow - 6, 25), (bow + 2, 29), (bow + 6, 38), (bow + 5, 49), (bow - 3, 58)], fill=PAL["brass_3"], width=2)
        d.line([(bow - 6, 25), (bow - 15 if windup else bow - 5, 42), (bow - 3, 58)], fill=PAL["bone_hi"], width=1)
        d.line([(x - 8, 38), (x + 3, 44), (bow - 4, 43)], fill=md, width=3)
        if windup:
            d.line([(bow - 14, 42), (bow + 10, 41)], fill=PAL["ember_4"], width=1)
            d.polygon([(bow + 10, 39), (bow + 14, 41), (bow + 10, 43)], fill=PAL["bone_hi"])
            ed.point((bow + 12, 41), fill=PAL["ember_core"])

    elif kind == "sentinel":
        # Massive iron bascinet, brass shoulder pauldrons & heavy warhammer
        d.polygon([(x - 12, top + 12), (x - 9, top + 4), (x + 1, top), (x + 10, top + 3),
                   (x + 15, top + 9), (x + 12, top + 19), (x + 4, top + 24), (x - 10, top + 22)], fill=PAL["iron_3"])
        d.line([(x - 7, top + 8), (x + 8, top + 5)], fill=PAL["iron_hi"], width=2)
        d.line([(x - 8, top + 14), (x + 11, top + 13)], fill=PAL["ink_deep"], width=4)
        d.line([(x + 2, top + 14), (x + 9, top + 13)], fill=PAL["crimson_3"], width=2)
        ed.line([(x + 2, top + 14), (x + 9, top + 13)], fill=PAL["crimson_3"], width=2)
        for sh in (-12, 12):
            d.polygon([(x + sh - 7, 29), (x + sh, 24), (x + sh + 8, 27), (x + sh + 9, 36), (x + sh - 6, 38)], fill=PAL["iron_3"])
            d.line([(x + sh - 4, 29), (x + sh + 4, 28)], fill=PAL["brass_3"], width=2)
        grip = (x + 10, 47)
        if pose == "slam_prepare":
            head = (x - 6, 9)
        elif pose == "slam_strike":
            head = (56, 67)
        else:
            head = (x - 12, 25) if windup else (64, 44) if attack else (57, 23)
        d.line([grip, head], fill=PAL["wood_3"], width=3)
        hx, hy = head
        d.polygon([(hx - 10, hy - 5), (hx + 8, hy - 7), (hx + 11, hy + 1), (hx + 8, hy + 6), (hx - 10, hy + 5)], fill=PAL["iron_4"])
        d.line([(hx - 7, hy - 4), (hx + 7, hy - 5)], fill=PAL["iron_hi"], width=2)

    elif kind == "bomber":
        # Alchemist hood, glowing amber goggles, flask bandolier & sputtering bomb
        d.polygon([(x - 10, top + 11), (x - 7, top + 3), (x + 2, top), (x + 8, top + 4),
                   (x + 11, top + 13), (x + 6, top + 19), (x - 8, top + 17)], fill=PAL["wood_3"])
        d.ellipse((x + 1, top + 8, x + 10, top + 15), fill=PAL["ember_3"])
        d.point((x + 5, top + 10), fill=PAL["ember_core"])
        ed.ellipse((x + 2, top + 9, x + 9, top + 14), fill=PAL["ember_3"])
        for i in range(3):
            d.ellipse((x - 8 + i * 7, 52, x - 2 + i * 7, 59), fill=PAL["ember_2"])
        bx, by = (x + 9, 25) if windup else (63, 34) if attack else (x + 17, 48)
        d.line([(x + 3, 39), (x + 13, 40), (bx, by)], fill=md, width=3)
        d.ellipse((bx - 6, by - 6, bx + 6, by + 6), fill=PAL["iron_1"])
        d.line([(bx + 2, by - 5), (bx + 4, by - 9), (bx + 7, by - 9)], fill=PAL["ember_4"], width=2)
        ed.point((bx + 6, by - 9), fill=PAL["ember_core"])

    else:
        # Cursed Acolyte: tattered occult hood, glowing magenta eye slit & crystal staff
        d.polygon([(x - 10, top + 22), (x - 8, top + 8), (x + 1, top), (x + 7, top + 7),
                   (x + 12, top + 16), (x + 7, top + 23), (x - 4, top + 20)], fill=PAL["violet_2"])
        d.polygon([(x - 4, top + 13), (x + 4, top + 10), (x + 9, top + 16), (x + 5, top + 21), (x - 4, top + 20)], fill=PAL["ink_deep"])
        d.line([(x + 1, top + 15), (x + 6, top + 15)], fill=PAL["magenta_hi"], width=2)
        ed.line([(x + 1, top + 15), (x + 6, top + 15)], fill=PAL["magenta_hi"], width=2)
        d.line([(x - 8, 38), (x - 4, 50), (x - 7, 64)], fill=PAL["magenta_3"], width=1)
        sx = 55 if windup else 63 if attack else 52
        end = (sx, 19 if windup else 38 if attack else 20)
        if pose == "rune_prepare":
            end = (x - 10, 8)
        elif pose == "rune_strike":
            end = (x + 14, 59)
        d.line([(x + 8, 65), end], fill=PAL["wood_2"], width=3)
        ex, ey = end
        d.polygon([(ex, ey - 9), (ex + 6, ey - 3), (ex + 4, ey + 4), (ex - 4, ey + 2), (ex - 6, ey - 3)], fill=PAL["magenta_2"])
        d.line([(ex - 2, ey - 3), (ex + 1, ey - 5), (ex + 4, ey - 2)], fill=PAL["magenta_hi"], width=2)
        ed.polygon([(ex, ey - 7), (ex + 4, ey - 3), (ex + 2, ey + 2), (ex - 2, ey + 1), (ex - 4, ey - 3)], fill=PAL["magenta_3"])

    if pose == "hurt":
        d.line([(29, 34), (23, 30), (20, 27)], fill=PAL["bone_hi"], width=1)
        d.line([(48, 38), (53, 36)], fill=PAL["bone_hi"], width=1)

    im = outline_rgba(im, PAL["ink_deep"])
    return im, make_norm(im, 2.5), em


def build_enemies() -> None:
    for enemy in ("archer", "sentinel", "bomber", "bat", "acolyte"):
        tags = {}
        export_map = {}
        stances = ["idle", "stride", "prepare", "strike", "defend", "hurt", "death"]
        if enemy == "sentinel":
            stances += ["slam_prepare", "slam_strike"]
        elif enemy == "acolyte":
            stances += ["rune_prepare", "rune_strike"]
        for stance in stances:
            d_img, n_img, e_img = draw_enemy_frame(enemy, stance)
            tags[stance] = [(d_img, n_img, e_img, 120)]
            export_map[stance] = [f"{enemy}_{stance}"]
        save_aseprite_animation("Enemies", f"enemy_{enemy}", tags, export_individual_frames=export_map)


def draw_warden_frame(
    name: str,
    rear: Tuple[int, int],
    front: Tuple[int, int],
    lean: int = 0,
    crouch: int = 0,
    stride: int = 0,
    broken: bool = False,
) -> Tuple[Image.Image, Image.Image, Image.Image]:
    """268x168 towering Warden boss frame anchored at y=162."""
    im = Image.new("RGBA", (268, 168))
    d = ImageDraw.Draw(im)
    em = Image.new("RGBA", (268, 168))
    ed = ImageDraw.Draw(em)

    def pt(pair):
        return 134 + pair[0], 162 - pair[1]

    def poly(pts, fill):
        d.polygon([pt(p) for p in pts], fill=fill)

    def line(pts, col, w=1):
        d.line([pt(p) for p in pts], fill=col, width=w)

    hips = 44 - crouch
    chest = 79 - crouch
    head = 113 - crouch
    if broken:
        hips, chest, head = 24, 39, 59

    # Tattered crimson-plum executioner cloak
    poly([(lean - 30, chest + 7), (lean + 8, chest - 10), (-18, 7), (-30, 15),
          (-45, 2), (-40, 22), (-59, 10), (-47, 45)], PAL["cloak_0"])
    line([(-41, 19), (-31, 51), (lean - 29, chest + 3)], PAL["cloak_2"], 2)

    # Articulated greaves
    for offset, step, metal in [(-18, -stride, PAL["iron_1"]), (17, stride, PAL["iron_2"])]:
        knee = offset + step // 2
        foot = offset + step
        poly([(offset - 11, hips), (offset + 11, hips + 3), (knee + 10, 21), (foot + 8, 9),
              (foot + 17, 7), (foot + 17, 2), (foot - 11, 2), (foot - 13, 7), (knee - 11, 26)], metal)
        poly([(knee - 10, 33), (knee + 10, 36), (knee + 12, 27), (knee + 2, 18), (knee - 9, 23)], PAL["iron_1"])
        line([(knee - 8, 34), (knee + 9, 36), (knee + 11, 31)], PAL["iron_4"], 2)
        line([(foot - 9, 7), (foot + 14, 7)], PAL["brass_2"], 2)

    # Massive chestplate & brass ribs
    poly([(lean - 31, chest + 13), (lean + 23, chest + 14), (lean + 29, chest - 8),
          (18, hips - 2), (-22, hips + 1), (lean - 26, chest - 4)], PAL["iron_1"])
    poly([(lean - 24, chest + 9), (lean + 18, chest + 9), (lean + 22, chest - 4),
          (lean + 12, chest - 14), (lean - 13, chest - 13)], PAL["iron_3"])
    line([(lean - 22, chest + 9), (lean - 10, chest + 11), (lean + 17, chest + 11)], PAL["iron_hi"], 2)
    for row in range(3):
        ry = chest - 13 - row * 7
        line([(lean - 17, ry + 1), (lean, ry - 4), (lean + 16, ry)], PAL["ink_deep"], 3)
        line([(lean - 12, ry), (lean, ry - 3), (lean + 13, ry)], PAL["brass_3"], 1)

    # Barred executioner's helm & blazing ember visor
    poly([(lean - 17, head - 23), (lean - 20, head - 5), (lean - 11, head + 7),
          (lean + 5, head + 12), (lean + 18, head + 4), (lean + 22, head - 5),
          (lean + 17, head - 12), (lean + 15, head - 24)], PAL["iron_3"])
    line([(lean - 18, head - 3), (lean - 10, head + 7), (lean + 5, head + 10), (lean + 15, head + 4)], PAL["iron_hi"], 2)
    poly([(lean + 1, head - 5), (lean + 19, head - 4), (lean + 14, head - 12), (lean + 2, head - 11)], PAL["ink_deep"])
    if not broken:
        line([(lean + 5, head - 7), (lean + 18, head - 6)], PAL["ember_3"], 2)
        line([(lean + 10, head - 7), (lean + 16, head - 7)], PAL["ember_core"])
        ed.line([pt((lean + 5, head - 7)), pt((lean + 18, head - 6))], fill=PAL["ember_3"], width=2)
        ed.line([pt((lean + 10, head - 7)), pt((lean + 16, head - 7))], fill=PAL["ember_core"], width=1)
    for vx in (5, 9, 13):
        line([(lean + vx, head - 14), (lean + vx - 1, head - 22)], PAL["ink_deep"], 2)
    line([(lean - 17, head - 13), (lean - 11, head - 14), (lean - 10, head - 22)], PAL["brass_3"], 2)

    # Pauldrons & arms
    shoulder = (lean + 22, chest + 1)
    other = (lean - 23, chest + 5)
    elbow = ((shoulder[0] + front[0]) // 2 + 5, (shoulder[1] + front[1]) // 2 - 10)
    line([other, (other[0] - 4, chest - 15), rear], PAL["iron_1"], 13)
    line([shoulder, elbow, front], PAL["iron_3"], 15)
    line([shoulder, elbow, front], PAL["iron_hi"], 2)
    for px, py in (shoulder, other):
        poly([(px - 14, py + 4), (px - 5, py + 14), (px + 8, py + 11), (px + 16, py + 2),
              (px + 5, py - 7), (px - 12, py - 4)], PAL["iron_3"])
        line([(px - 13, py + 4), (px - 5, py + 13), (px + 8, py + 10), (px + 13, py + 3)], PAL["brass_3"], 2)
        line([(px - 8, py + 4), (px - 1, py + 5)], PAL["gold_hi"], 2)

    # Prison Hammer / Spiked Execution Chain with glowing ember rune
    sx, sy = front
    if name.startswith("chain"):
        chain = [(sx, sy), (sx + 12, sy + 1), (sx + 24, sy - 5), (sx + 35, sy - 7), (sx + 46, sy - 5)] \
            if name.endswith("strike") else \
            [(sx, sy), (sx + 8, sy - 13), (sx + 2, sy - 23), (sx - 7, sy - 20), (sx - 8, sy - 8)]
        line(chain, PAL["brass_2"], 4)
        for cx, cy in chain:
            poly([(cx - 3, cy), (cx, cy + 3), (cx + 4, cy), (cx, cy - 3)], PAL["brass_hi"])
    else:
        hx, hy = rear
        line([(hx, hy), (sx, sy)], PAL["brass_2"], 6)
        horizontal = abs(hx - sx) < abs(hy - sy)
        orient = lambda p: (sx + (p[0] if horizontal else p[1]), sy + (p[1] if horizontal else p[0]))
        poly([orient(p) for p in [(-23, -10), (-17, -16), (16, -16), (23, -10), (23, 10), (15, 15), (-16, 15), (-23, 9)]], PAL["iron_1"])
        poly([orient(p) for p in [(-18, -9), (-13, -12), (16, -12), (19, -7), (19, 9), (-15, 11), (-19, 6)]], PAL["iron_3"])
        line([orient(p) for p in [(-18, 9), (-13, 12), (16, 12), (19, 8)]], PAL["iron_hi"], 2)
        for bx in (-13, 13):
            line([orient((bx, -11)), orient((bx, 10))], PAL["brass_3"], 3)
        rune_pts = [orient((-6, 0)), orient((0, 5)), orient((6, 0)), orient((0, -5)), orient((-6, 0))]
        line(rune_pts, PAL["ember_3"], 2)
        if not broken:
            ed.line([pt(p) for p in rune_pts], fill=PAL["ember_4"], width=2)

    # Heavy waist chain links
    for j in range(6):
        cx, cy = lean - 20 + j * 7, chest - 20 - j * 3 + j * j // 3
        d.ellipse([pt((cx - 4, cy + 3)), pt((cx + 4, cy - 3))], outline=PAL["brass_3"], width=2)
        if j % 2 == 0:
            line([(cx - 2, cy + 2), (cx + 2, cy + 2)], PAL["gold_hi"])

    im = outline_rgba(im, PAL["ink_deep"])
    return im, make_norm(im, 2.5), em


def build_warden() -> None:
    specs = [
        ("idle", (-4, 23), (40, 43), 0, 0, 0, False),
        ("stride", (3, 24), (48, 41), 4, 0, 11, False),
        ("brace", (-9, 24), (36, 47), 0, 8, 0, False),
        ("awakening", (-11, 23), (37, 74), 0, 2, 0, False),
        ("hammer_prepare", (19, 72), (-35, 119), -7, 0, 0, False),
        ("hammer_strike", (21, 51), (96, 44), 12, 11, 9, False),
        ("rupture_prepare", (27, 50), (24, 140), 0, 5, 0, False),
        ("rupture_strike", (12, 55), (57, 16), 13, 13, 0, False),
        ("charge_prepare", (1, 31), (33, 44), 9, 15, 10, False),
        ("charge_strike", (1, 23), (46, 50), 19, 15, 12, False),
        ("leap_prepare", (26, 23), (25, 82), -2, 21, 0, False),
        ("leap_strike", (17, 47), (60, 79), 6, 6, 12, False),
        ("leap_landing", (9, 39), (59, 13), 14, 21, 12, False),
        ("chain_prepare", (14, 67), (38, 76), -7, 0, 0, False),
        ("chain_strike", (20, 52), (75, 46), 9, 9, 0, False),
        ("collapse_prepare", (9, 66), (11, 138), -4, 0, 0, False),
        ("collapse_strike", (9, 54), (48, 17), 5, 20, 0, False),
        ("defeated", (12, 21), (67, 12), -15, 0, 0, True),
    ]
    tags = {}
    export_map = {}
    for name, rear, front, lean, crouch, stride, broken in specs:
        d_img, n_img, e_img = draw_warden_frame(name, rear, front, lean, crouch, stride, broken)
        tags[name] = [(d_img, n_img, e_img, 140)]
        export_map[name] = [name]
    save_aseprite_animation("Warden", "warden_boss", tags, export_individual_frames=export_map)


if __name__ == "__main__":
    build_enemies()
    build_warden()
    print("Generated Enemies and The Warden via Aseprite pipeline.")
