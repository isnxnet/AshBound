"""Generate detailed dark-fantasy pixel art, normal maps, and emission maps for The Exile (Player), Weapons, and Prison Guard."""

from __future__ import annotations

import math
from typing import Optional, Tuple

import numpy as np
from PIL import Image, ImageDraw

from ashbound_art import PAL, height_to_normal, outline_rgba, save_aseprite_animation, save_aseprite_asset


def make_surface_maps(img: Image.Image, strength: float = 2.5) -> Image.Image:
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = arr[..., 3]
    lum = (0.299 * arr[..., 0] + 0.587 * arr[..., 1] + 0.114 * arr[..., 2]) / 255.0
    h = np.where(alpha > 0, 0.35 + lum * 0.65, 0.0).astype(np.float32)
    return height_to_normal(h, alpha, strength=strength, bevel_edge=True)


def draw_exile_frame(
    legs: Tuple[Tuple[int, int], Tuple[int, int]],
    lift: int = 0,
    lean: int = 0,
    cloak_flare: int = 0,
    cloak_lift: int = 0,
    arm_pose: str = "idle",
    sword_pose: Optional[str] = None,
    dash: bool = False,
    hurt: bool = False,
    collapse: int = 0,
    crouch: int = 0,
) -> Tuple[Image.Image, Image.Image, Image.Image]:
    """Build a 48x56 Exile frame with diffuse, normal, and HDR visor emission."""
    spr = Image.new("RGBA", (48, 56))
    d = ImageDraw.Draw(spr)
    emis = Image.new("RGBA", (48, 56))
    ed = ImageDraw.Draw(emis)

    oy = lift + collapse + crouch
    ox = lean

    def poly(pts, fill, out=None):
        d.polygon([(x + ox, y + oy) for x, y in pts], fill=fill, outline=out)

    # 1. Flowing tattered crimson cloak behind body
    if dash:
        poly([(24, 19), (8, 18), (1, 23), (8, 28), (1, 35), (17, 40), (28, 34)], PAL["cloak_1"])
        poly([(7, 23), (22, 21), (20, 26), (5, 31)], PAL["cloak_3"])
        d.line([(5 + ox, 22 + oy), (21 + ox, 20 + oy)], fill=PAL["cloak_hi"])
    else:
        cf, cl = cloak_flare, cloak_lift - crouch
        poly(
            [
                (20, 18), (12 - cf, 24 + cl), (7 - cf, 36 + cl),
                (6 - cf, 46 + cl // 2), (10 - cf // 2, 43 + cl // 2),
                (14 - cf // 2, 48 + cl // 2), (22, 41), (25, 27),
            ],
            PAL["cloak_1"],
        )
        poly(
            [(14 - cf // 2, 26 + cl // 2), (12 - cf, 35 + cl), (9 - cf, 44 + cl // 2),
             (15 - cf // 2, 43 + cl // 2), (19, 32)],
            PAL["cloak_2"],
        )
        d.line([(17 + ox, 20 + oy), (11 - cf + ox, 28 + cl + oy), (8 - cf + ox, 40 + cl // 2 + oy)],
               fill=PAL["cloak_3"])

    # 2. Legs & articulated steel greaves (feet grounded at y=54 when lift==0)
    if collapse < 9:
        hip_y = min(51, 35 + oy - crouch // 4)
        foot_y = 54 if lift >= 0 and not dash else 52 + oy
        knee_bend = crouch // 3 if crouch else 2 if (lift >= 2 or dash) else (1 if any(abs(fx - hx) >= 5 for hx, fx in legs) else 0)
        for idx, (hip_x, foot_x) in enumerate(legs):
            shade = PAL["iron_1"] if idx == 0 else PAL["iron_2"]
            hi = PAL["iron_2"] if idx == 0 else PAL["iron_3"]
            f_y = foot_y - (2 if (idx == 1 and lift < 0) else 0)
            knee_x = (hip_x + ox + foot_x) // 2 + knee_bend
            knee_y = (hip_y + f_y) // 2
            d.polygon(
                [
                    (hip_x - 3 + ox, hip_y),
                    (hip_x + 3 + ox, hip_y),
                    (knee_x + 3, knee_y),
                    (foot_x + 3, f_y - 3),
                    (foot_x + 5, f_y - 1),
                    (foot_x + 5, f_y),
                    (foot_x - 3, f_y),
                    (foot_x - 3, f_y - 4),
                    (knee_x - 2, knee_y),
                ],
                fill=shade,
            )
            d.line((hip_x - 1 + ox, hip_y + 1, knee_x - 1, knee_y, foot_x - 1, f_y - 3), fill=hi)
            # Knee guard rivet & boot cuff
            d.point((knee_x + 1, knee_y), fill=PAL["iron_4"])
            d.line((foot_x - 2, f_y - 1, foot_x + 3, f_y - 1), fill=PAL["iron_0"])
    else:
        poly([(10, 44), (30, 44), (35, 51), (15, 52)], PAL["cloak_0"])
        poly([(16, 48), (34, 48), (38, 53), (18, 54)], PAL["iron_1"])

    # 3. Torso brigandine & crimson scarf/mantle
    poly([(18, 22), (30, 21), (32, 34), (27, 38), (18, 37)], PAL["iron_2"])
    poly([(21, 23), (29, 23), (29, 32), (22, 33)], PAL["iron_3"])
    d.line((21 + ox, 24 + oy, 28 + ox, 24 + oy), fill=PAL["iron_4"])
    # Belt & tarnished brass buckle
    d.rectangle((18 + ox, 33 + oy, 30 + ox, 36 + oy), fill=PAL["wood_1"])
    d.rectangle((23 + ox, 33 + oy, 26 + ox, 36 + oy), fill=PAL["brass_3"])
    # Crimson scarf wrap & shoulder mantle
    poly([(16, 17), (31, 17), (33, 22), (24, 24), (15, 22)], PAL["cloak_2"])
    d.line((17 + ox, 18 + oy, 29 + ox, 18 + oy), fill=PAL["cloak_hi"])

    # 4. Arm & steel pauldron
    if arm_pose == "hurt":
        d.line([(20 + ox, 23 + oy), (14 + ox, 27 + oy), (15 + ox, 33 + oy)], fill=PAL["iron_3"], width=3)
    elif arm_pose == "forward":
        d.line([(24 + ox, 23 + oy), (32 + ox, 24 + oy), (37 + ox, 24 + oy)], fill=PAL["iron_3"], width=3)
    elif arm_pose == "up":
        d.line([(24 + ox, 23 + oy), (27 + ox, 14 + oy), (26 + ox, 6 + oy)], fill=PAL["iron_3"], width=3)
    elif arm_pose == "down":
        d.line([(24 + ox, 24 + oy), (28 + ox, 34 + oy), (26 + ox, 44 + oy)], fill=PAL["iron_3"], width=3)
    elif arm_pose == "heavy_prep":
        d.line([(21 + ox, 23 + oy), (14 + ox, 18 + oy), (10 + ox, 12 + oy)], fill=PAL["iron_3"], width=3)
    elif arm_pose == "cast":
        d.line([(24 + ox, 23 + oy), (33 + ox, 19 + oy), (39 + ox, 17 + oy)], fill=PAL["iron_3"], width=3)
    elif arm_pose == "back":
        d.line([(22 + ox, 23 + oy), (17 + ox, 29 + oy), (12 + ox, 31 + oy)], fill=PAL["iron_2"], width=3)
    else:
        d.line([(23 + ox, 23 + oy), (26 + ox, 30 + oy), (29 + ox, 32 + oy)], fill=PAL["iron_3"], width=3)
    # Shoulder pauldron highlight
    poly([(19, 19), (25, 19), (26, 24), (19, 25)], PAL["iron_3"])
    d.line((20 + ox, 20 + oy, 24 + ox, 20 + oy), fill=PAL["iron_hi"])

    # 5. Hooded iron helm & glowing amber visor
    if collapse < 12:
        poly([(17, 17), (17, 9), (21, 5), (27, 5), (31, 8), (32, 16), (28, 19), (20, 19)], PAL["iron_2"])
        poly([(18, 9), (22, 6), (27, 6), (29, 9), (24, 11), (19, 11)], PAL["iron_hi"])
        # Dark visor recess + glowing amber eye slit
        d.rectangle((23 + ox, 11 + oy, 32 + ox, 15 + oy), fill=PAL["ink_deep"])
        d.line((25 + ox, 13 + oy, 31 + ox, 13 + oy), fill=PAL["ember_3"])
        d.point((29 + ox, 13 + oy), fill=PAL["ember_core"])
        ed.line((25 + ox, 13 + oy, 31 + ox, 13 + oy), fill=PAL["ember_3"])
        ed.point((29 + ox, 13 + oy), fill=PAL["ember_core"])
    else:
        # Fallen helmet on ground
        poly([(27, 45), (35, 44), (38, 49), (35, 53), (27, 53)], PAL["iron_2"])
        d.line((30, 48, 35, 48), fill=PAL["ember_1"])

    # 6. Held sword pose & dynamic motion arcs during combat/dash frames (or scabbard at waist)
    if sword_pose == "horiz_0":
        d.line([(36 + ox, 23 + oy), (47, 17 + oy)], fill=PAL["iron_hi"], width=2)
        d.line([(35 + ox, 20 + oy), (35 + ox, 26 + oy)], fill=PAL["brass_3"])
        d.arc((22 + ox, 14 + oy, 46 + ox, 34 + oy), 290, 20, fill=PAL["ember_4"], width=1)
    elif sword_pose == "horiz_0_follow":
        d.line([(35 + ox, 27 + oy), (47, 34 + oy)], fill=PAL["iron_3"], width=2)
        d.line([(34 + ox, 24 + oy), (34 + ox, 30 + oy)], fill=PAL["brass_2"])
        d.arc((24 + ox, 18 + oy, 47 + ox, 39 + oy), 335, 55, fill=PAL["ember_3"], width=1)
    elif sword_pose == "horiz_1":
        d.line([(36 + ox, 26 + oy), (47, 14 + oy)], fill=PAL["iron_hi"], width=2)
        d.line([(35 + ox, 23 + oy), (35 + ox, 29 + oy)], fill=PAL["brass_3"])
        d.arc((24 + ox, 10 + oy, 47 + ox, 34 + oy), 270, 355, fill=PAL["ember_core"], width=1)
    elif sword_pose == "horiz_1_follow":
        d.line([(28 + ox, 16 + oy), (41 + ox, 7 + oy)], fill=PAL["iron_3"], width=2)
        d.line([(27 + ox, 13 + oy), (30 + ox, 19 + oy)], fill=PAL["brass_2"])
    elif sword_pose == "up":
        d.line([(26 + ox, 8 + oy), (26 + ox, 0)], fill=PAL["iron_hi"], width=2)
        d.line([(23 + ox, 8 + oy), (29 + ox, 8 + oy)], fill=PAL["brass_3"])
        d.arc((16 + ox, 1 + oy, 36 + ox, 19 + oy), 205, 335, fill=PAL["ember_4"], width=1)
    elif sword_pose == "up_follow":
        d.line([(21 + ox, 12 + oy), (13 + ox, 4 + oy)], fill=PAL["iron_3"], width=2)
        d.line([(18 + ox, 12 + oy), (24 + ox, 10 + oy)], fill=PAL["brass_2"])
    elif sword_pose == "down":
        d.line([(26 + ox, 43 + oy), (26 + ox, 54)], fill=PAL["iron_hi"], width=2)
        d.line([(23 + ox, 43 + oy), (29 + ox, 43 + oy)], fill=PAL["brass_3"])
        d.arc((16 + ox, 35 + oy, 36 + ox, 53 + oy), 25, 155, fill=PAL["ember_4"], width=1)
    elif sword_pose == "down_follow":
        d.line([(23 + ox, 41 + oy), (16 + ox, 50 + oy)], fill=PAL["iron_3"], width=2)
        d.line([(20 + ox, 41 + oy), (26 + ox, 41 + oy)], fill=PAL["brass_2"])
    elif sword_pose == "heavy_0":
        d.line([(11 + ox, 12 + oy), (2 + ox, 24 + oy)], fill=PAL["iron_3"], width=3)
        d.line([(9 + ox, 10 + oy), (13 + ox, 15 + oy)], fill=PAL["brass_3"], width=2)
    elif sword_pose == "heavy_1":
        d.line([(36 + ox, 25 + oy), (47, 29 + oy)], fill=PAL["iron_hi"], width=3)
        d.line([(34 + ox, 21 + oy), (36 + ox, 29 + oy)], fill=PAL["gold_hi"], width=2)
    elif sword_pose == "recover":
        d.line([(30 + ox, 32 + oy), (43 + ox, 44 + oy)], fill=PAL["iron_2"], width=2)
        d.line([(28 + ox, 30 + oy), (32 + ox, 34 + oy)], fill=PAL["brass_2"])
    elif sword_pose is None and collapse < 9 and not hurt:
        # Diagonal scabbard behind hip
        d.line([(14 + ox, 37 + oy), (25 + ox, 32 + oy)], fill=PAL["wood_2"], width=2)
        d.point((24 + ox, 32 + oy), fill=PAL["brass_3"])

    if dash:
        # Crisp wind-shear speed highlight behind visor & pauldron
        d.line((6 + ox, 14 + oy, 18 + ox, 14 + oy), fill=PAL["ember_3"])
        ed.line((18 + ox, 13 + oy, 26 + ox, 13 + oy), fill=PAL["ember_2"])

    if hurt:
        d.line((18, 18, 12, 13), fill=PAL["bone_hi"])
        d.line((32, 22, 38, 18), fill=PAL["bone_hi"])

    spr = outline_rgba(spr, PAL["ink_deep"], PAL["ink"])
    norm = make_surface_maps(spr, 2.5)
    return spr, norm, emis


def build_player_assets() -> None:
    idle_frames = [
        draw_exile_frame(((20, 19), (26, 27)), lift=0, cloak_flare=0, cloak_lift=0, arm_pose="idle"),
        draw_exile_frame(((20, 19), (26, 27)), lift=0, cloak_flare=1, cloak_lift=-1, arm_pose="idle"),
        draw_exile_frame(((20, 19), (26, 27)), lift=1, cloak_flare=2, cloak_lift=-1, arm_pose="idle"),
        draw_exile_frame(((20, 19), (26, 27)), lift=1, cloak_flare=2, cloak_lift=0, arm_pose="idle"),
        draw_exile_frame(((20, 19), (26, 27)), lift=1, cloak_flare=1, cloak_lift=-1, arm_pose="idle"),
        draw_exile_frame(((20, 19), (26, 27)), lift=0, cloak_flare=0, cloak_lift=0, arm_pose="idle"),
    ]
    run_specs = [
        (((21, 13), (25, 32)), 0, 3, 4, -1, "back"),
        (((21, 18), (25, 29)), -1, 3, 5, 0, "idle"),
        (((22, 25), (25, 22)), 0, 2, 4, 1, "forward"),
        (((22, 33), (24, 14)), 1, 3, 4, 0, "back"),
        (((21, 31), (25, 15)), 0, 3, 5, -1, "forward"),
        (((21, 26), (25, 20)), -1, 3, 4, 0, "idle"),
        (((21, 19), (25, 29)), 0, 2, 4, 1, "back"),
        (((21, 13), (25, 33)), 1, 3, 5, 0, "forward"),
    ]
    run_frames = [draw_exile_frame(legs, lift=lf, lean=ln, cloak_flare=cf, cloak_lift=cl, arm_pose=arm)
                  for legs, lf, ln, cf, cl, arm in run_specs]

    # Expressive multi-frame combat & locomotion poses (zero wind-up delay on frame 0!)
    singles = {
        "rise": draw_exile_frame(((20, 16), (26, 28)), lift=-3, lean=1, cloak_flare=1, cloak_lift=4, arm_pose="up"),
        "rise_1": draw_exile_frame(((20, 18), (26, 27)), lift=-3, lean=2, cloak_flare=2, cloak_lift=3, arm_pose="forward"),
        "fall": draw_exile_frame(((20, 18), (26, 28)), lift=-2, lean=0, cloak_flare=3, cloak_lift=-6, arm_pose="back"),
        "fall_1": draw_exile_frame(((20, 19), (26, 27)), lift=-2, lean=0, cloak_flare=4, cloak_lift=-5, arm_pose="back"),
        "land": draw_exile_frame(((20, 15), (26, 31)), lift=3, lean=2, cloak_flare=3, cloak_lift=2, arm_pose="back"),
        "land_1": draw_exile_frame(((20, 18), (26, 28)), lift=1, lean=1, cloak_flare=1, cloak_lift=0, arm_pose="idle"),
        "dash": draw_exile_frame(((19, 9), (26, 33)), lift=2, lean=5, cloak_flare=6, arm_pose="back", dash=True),
        "dash_1": draw_exile_frame(((19, 12), (26, 31)), lift=2, lean=4, cloak_flare=5, arm_pose="back", dash=True),
        "dash_2": draw_exile_frame(((20, 15), (26, 30)), lift=1, lean=2, cloak_flare=3, arm_pose="idle"),
        "attack_horiz_0": draw_exile_frame(((20, 15), (26, 32)), lift=1, lean=4, cloak_flare=4, arm_pose="forward", sword_pose="horiz_0"),
        "attack_horiz_0_1": draw_exile_frame(((20, 16), (26, 31)), lift=1, lean=3, cloak_flare=3, arm_pose="forward", sword_pose="horiz_0_follow"),
        "attack_horiz_0_2": draw_exile_frame(((20, 18), (26, 29)), lift=0, lean=1, cloak_flare=1, arm_pose="idle", sword_pose="recover"),
        "attack_horiz_1": draw_exile_frame(((20, 17), (26, 31)), lift=0, lean=3, cloak_flare=3, arm_pose="forward", sword_pose="horiz_1"),
        "attack_horiz_1_1": draw_exile_frame(((20, 18), (26, 30)), lift=0, lean=2, cloak_flare=2, arm_pose="up", sword_pose="horiz_1_follow"),
        "attack_horiz_1_2": draw_exile_frame(((20, 19), (26, 28)), lift=0, lean=1, cloak_flare=1, arm_pose="idle"),
        "attack_up": draw_exile_frame(((20, 18), (26, 29)), lift=-1, lean=0, cloak_flare=1, arm_pose="up", sword_pose="up"),
        "attack_up_1": draw_exile_frame(((20, 18), (26, 28)), lift=-1, lean=-1, cloak_flare=2, arm_pose="up", sword_pose="up_follow"),
        "attack_up_2": draw_exile_frame(((20, 19), (26, 28)), lift=0, lean=0, cloak_flare=1, arm_pose="idle"),
        "attack_down": draw_exile_frame(((20, 19), (26, 27)), lift=-1, lean=1, cloak_flare=2, cloak_lift=-5, arm_pose="down", sword_pose="down"),
        "attack_down_1": draw_exile_frame(((20, 18), (26, 28)), lift=-1, lean=0, cloak_flare=3, cloak_lift=-4, arm_pose="down", sword_pose="down_follow"),
        "attack_down_2": draw_exile_frame(((20, 19), (26, 28)), lift=0, lean=0, cloak_flare=2, cloak_lift=-2, arm_pose="back"),
        "heavy_prep": draw_exile_frame(((20, 15), (26, 31)), lift=2, lean=-2, cloak_flare=2, arm_pose="heavy_prep", sword_pose="heavy_0"),
        "heavy_prep_1": draw_exile_frame(((20, 14), (26, 32)), lift=2, lean=-3, cloak_flare=3, arm_pose="heavy_prep", sword_pose="heavy_0"),
        "heavy_strike": draw_exile_frame(((20, 14), (26, 34)), lift=2, lean=5, cloak_flare=5, arm_pose="forward", sword_pose="heavy_1"),
        "heavy_strike_1": draw_exile_frame(((20, 16), (26, 32)), lift=2, lean=3, cloak_flare=4, arm_pose="forward", sword_pose="recover"),
        "heavy_recover": draw_exile_frame(((20, 18), (26, 29)), lift=1, lean=1, cloak_flare=2, arm_pose="idle", sword_pose="recover"),
        "cast_prep": draw_exile_frame(((20, 18), (26, 28)), lift=1, lean=-1, cloak_flare=1, arm_pose="heavy_prep"),
        "cast_prep_1": draw_exile_frame(((20, 17), (26, 29)), lift=0, lean=0, cloak_flare=2, arm_pose="up"),
        "cast_release": draw_exile_frame(((20, 17), (26, 31)), lift=0, lean=3, cloak_flare=4, arm_pose="cast"),
        "cast_recover": draw_exile_frame(((20, 18), (26, 29)), lift=0, lean=1, cloak_flare=2, arm_pose="idle"),
        "hurt": draw_exile_frame(((20, 18), (26, 29)), lift=-1, lean=-3, cloak_flare=2, cloak_lift=-2, arm_pose="hurt", hurt=True),
        "death_0": draw_exile_frame(((20, 19), (26, 28)), lift=0, lean=-1, cloak_flare=1, collapse=7, arm_pose="hurt"),
        "death_1": draw_exile_frame(((20, 19), (26, 28)), lift=0, lean=-2, cloak_flare=0, collapse=13, arm_pose="hurt"),
    }

    # Export multi-tag .aseprite animation sheet & individual PNGs preserving exact filenames!
    tags = {
        "idle": [(d, n, e, 165) for d, n, e in idle_frames],
        "run": [(d, n, e, 66) for d, n, e in run_frames],
    }
    export_map = {
        "idle": ["idle", "idle_1", "idle_2", "idle_3", "idle_4", "idle_5"],
        "run": [f"run_{i}" for i in range(8)],
    }
    for k, (d, n, e) in singles.items():
        tags[k] = [(d, n, e, 90)]
        export_map[k] = [k]

    save_aseprite_animation("Movement", "exile", tags, export_individual_frames=export_map)


def build_crouch_assets() -> None:
    tags = {
        "lower": [(*draw_exile_frame(((18, 14), (26, 29)), lean=2, crouch=height), 50)
                  for height in (8, 16)],
        "idle": [(*draw_exile_frame(((18, 13), (26, 29)), lean=3, crouch=height), 200)
                 for height in (18, 19)],
        "sneak": [(*draw_exile_frame(((18, back), (26, front)), lean=3, crouch=height), 100)
                  for back, front, height in ((9, 30, 18), (14, 26, 19), (19, 30, 18), (14, 34, 19))],
    }
    names = {tag: [f"crouch_{tag}_{i}" for i in range(len(frames))] for tag, frames in tags.items()}
    save_aseprite_animation("Movement", "exile_crouch", tags, export_individual_frames=names)


def build_weapons_and_dummy() -> None:
    # 1. Straight Sword (Combat/sword.png, 44x12)
    sw = Image.new("RGBA", (44, 12))
    d = ImageDraw.Draw(sw)
    d.polygon([(8, 4), (35, 3), (42, 5), (35, 8), (8, 8)], fill=PAL["iron_4"])
    d.line((10, 4, 36, 4), fill=PAL["iron_hi"])
    d.line((11, 6, 34, 6), fill=PAL["iron_2"])
    d.rectangle((2, 5, 8, 7), fill=PAL["wood_2"])
    d.point((1, 6), fill=PAL["brass_3"])
    d.line((8, 2, 8, 10), fill=PAL["brass_3"], width=2)
    sw = outline_rgba(sw, PAL["ink_deep"])
    save_aseprite_asset("Combat", "sword", sw, normal=make_surface_maps(sw, 2.6))

    # 2. Greatsword (Weapons/greatsword.png, 78x22)
    gs = Image.new("RGBA", (78, 22))
    d = ImageDraw.Draw(gs)
    d.polygon([(12, 7), (27, 4), (66, 3), (76, 9), (68, 17), (25, 19), (12, 15)], fill=PAL["iron_3"])
    d.polygon([(22, 9), (65, 5), (73, 9), (64, 12), (22, 15)], fill=PAL["iron_hi"])
    d.line((24, 16, 67, 14), fill=PAL["iron_1"], width=2)
    d.line((20, 11, 56, 9), fill=PAL["iron_2"])  # fuller groove
    d.rectangle((2, 10, 13, 14), fill=PAL["wood_2"])
    d.rectangle((0, 9, 3, 15), fill=PAL["brass_2"])
    d.line((13, 3, 15, 20), fill=PAL["brass_3"], width=3)
    d.point((14, 10), fill=PAL["gold_hi"])
    gs = outline_rgba(gs, PAL["ink_deep"])
    save_aseprite_asset("Weapons", "greatsword", gs, normal=make_surface_maps(gs, 2.8))

    # 3. Magic Staff (Weapons/staff.png, 60x23) with glowing cyan crystal
    st = Image.new("RGBA", (60, 23))
    d = ImageDraw.Draw(st)
    st_e = Image.new("RGBA", (60, 23))
    ed = ImageDraw.Draw(st_e)
    d.line((3, 13, 47, 9), fill=PAL["wood_2"], width=4)
    d.line((5, 11, 45, 7), fill=PAL["wood_hi"], width=1)
    for bx in (10, 29, 41):
        d.line((bx, 8, bx + 1, 15), fill=PAL["brass_2"], width=2)
    d.polygon([(43, 8), (49, 3), (54, 2), (55, 6), (54, 17), (47, 19), (44, 13)], fill=PAL["iron_2"])
    d.polygon([(52, 4), (58, 10), (52, 16), (47, 10)], fill=PAL["cyan_2"])
    d.polygon([(52, 6), (56, 10), (52, 14), (49, 10)], fill=PAL["cyan_hi"])
    d.point((51, 8), fill=PAL["cyan_core"])
    ed.polygon([(52, 5), (57, 10), (52, 15), (48, 10)], fill=PAL["cyan_3"])
    ed.point((51, 9), fill=PAL["cyan_core"])
    st = outline_rgba(st, PAL["ink_deep"])
    save_aseprite_asset("Weapons", "staff", st, normal=make_surface_maps(st, 2.5), emission=st_e)

    # 4. Staff Bolt (Weapons/bolt.png, 33x17)
    bt = Image.new("RGBA", (33, 17))
    bd = ImageDraw.Draw(bt)
    bt_e = Image.new("RGBA", (33, 17))
    bed = ImageDraw.Draw(bt_e)
    bd.polygon([(2, 8), (12, 3), (25, 3), (32, 8), (25, 13), (12, 13)], fill=PAL["cyan_1"])
    bd.polygon([(8, 8), (19, 4), (29, 8), (19, 12)], fill=PAL["cyan_3"])
    bd.line((13, 8, 28, 8), fill=PAL["cyan_core"], width=2)
    bd.point((4, 5), fill=PAL["cyan_hi"])
    bd.point((6, 12), fill=PAL["cyan_hi"])
    bed.polygon([(8, 8), (19, 4), (29, 8), (19, 12)], fill=PAL["cyan_3"])
    bed.line((13, 8, 28, 8), fill=PAL["cyan_core"], width=2)
    save_aseprite_asset("Weapons", "bolt", bt, emission=bt_e)

    # 5. Sanctuary Training Dummy (Weapons/training_target.png, 60x78, pivot bottom-center)
    tg = Image.new("RGBA", (60, 78))
    td = ImageDraw.Draw(tg)
    # Timber post & cross-foot
    td.polygon([(12, 77), (14, 69), (24, 67), (24, 36), (34, 36), (34, 67), (46, 69), (48, 77)], fill=PAL["wood_1"])
    td.line((27, 38, 27, 68), fill=PAL["wood_3"], width=2)
    # Straw-bound circular target face with crimson rings & brass boss
    td.ellipse((5, 4, 54, 53), fill=PAL["iron_2"])
    td.ellipse((9, 8, 50, 49), fill=PAL["bone_2"])
    td.ellipse((15, 14, 44, 43), outline=PAL["cloak_2"], width=4)
    td.ellipse((23, 22, 36, 35), fill=PAL["brass_3"])
    td.point((28, 27), fill=PAL["gold_hi"])
    for rx, ry in ((9, 28), (29, 8), (50, 28), (29, 49)):
        td.point((rx, ry), fill=PAL["brass_hi"])
    tg = outline_rgba(tg, PAL["ink_deep"])
    save_aseprite_asset("Weapons", "training_target", tg, normal=make_surface_maps(tg, 2.5))


def draw_guard_frame(
    leg_l: int = 12,
    leg_r: int = 33,
    bob: int = 0,
    lean: int = 0,
    shield_dx: int = 0,
    shield_dy: int = 0,
    visor_key: str = "ember_3",
    pose: str = "idle",
    collapse: int = 0,
) -> Tuple[Image.Image, Image.Image, Image.Image]:
    im = Image.new("RGBA", (54, 64))
    d = ImageDraw.Draw(im)
    em = Image.new("RGBA", (54, 64))
    ed = ImageDraw.Draw(em)
    ox, oy = lean, bob + collapse

    def poly(pts, fill):
        d.polygon([(x + ox, y + oy) for x, y in pts], fill=fill)

    # Back weathered slate cape
    poly([(11, 24), (29, 23), (34, 49), (20, 54), (6, 52)], PAL["stone_0"])

    # Legs grounded at y=63 unless collapsing
    if collapse < 10:
        for anchor, foot, col in [(17, leg_l, PAL["iron_1"]), (29, leg_r, PAL["iron_2"])]:
            d.polygon(
                [
                    (anchor - 4 + ox, 44 + oy),
                    (anchor + 4 + ox, 45 + oy),
                    (foot + 2, 58),
                    (foot + 5, 61),
                    (foot + 5, 63),
                    (foot - 4, 63),
                ],
                fill=col,
            )
            d.line((anchor - 1 + ox, 46 + oy, foot, 60), fill=PAL["iron_3"])
    else:
        poly([(8, 52), (41, 51), (45, 59), (10, 60)], PAL["iron_1"])

    # Ribbed chestplate
    poly([(13, 25), (32, 21), (39, 28), (34, 47), (23, 52), (13, 43)], PAL["iron_2"])
    for ry in (29, 34, 39):
        d.line((17 + ox, ry + oy, 32 + ox, ry - 2 + oy), fill=PAL["iron_4"], width=2)

    # Weapon blade pose for ultra-clear melee telegraphs (drawn in front for raised telegraph)
    if pose == "attack":
        d.line([(32 + ox, 28 + oy), (52, 30 + oy)], fill=PAL["iron_4"], width=3)
        d.line([(35 + ox, 27 + oy), (52, 29 + oy)], fill=PAL["bone_hi"], width=1)
        d.line([(33 + ox, 24 + oy), (33 + ox, 34 + oy)], fill=PAL["brass_3"], width=2)
    elif pose == "recover":
        d.line([(31 + ox, 34 + oy), (48, 48 + oy)], fill=PAL["iron_3"], width=3)
    elif collapse < 10 and pose != "telegraph":
        d.line([(32 + ox, 30 + oy), (45 + ox, 19 + oy)], fill=PAL["iron_3"], width=2)

    # Enclosed iron executioner hood & visor
    if collapse < 12:
        poly([(16, 22), (15, 13), (19, 7), (24, 5), (30, 3), (35, 8), (37, 21), (30, 27), (20, 26)], PAL["iron_2"])
        poly([(17, 13), (22, 7), (28, 6), (24, 12), (19, 17)], PAL["iron_hi"])
        poly([(23, 15), (36, 13), (35, 20), (24, 21)], PAL["ink_deep"])
        d.line((27 + ox, 17 + oy, 34 + ox, 16 + oy), fill=PAL[visor_key], width=2)
        ed.line((27 + ox, 17 + oy, 34 + ox, 16 + oy), fill=PAL[visor_key], width=2)
    else:
        poly([(34, 46), (46, 45), (49, 53), (36, 55)], PAL["iron_2"])

    if pose == "telegraph":
        # Drawn over shoulder/hood so the raised anticipation blade is unmistakably readable
        d.line([(24 + ox, 24 + oy), (10 + ox, 4 + oy)], fill=PAL["iron_hi"], width=3)
        d.line([(21 + ox, 19 + oy), (11 + ox, 5 + oy)], fill=PAL["gold_hi"], width=1)
        d.ellipse((6 + ox, 1 + oy, 14 + ox, 9 + oy), outline=PAL["ember_4"])
        ed.ellipse((7 + ox, 2 + oy, 13 + ox, 8 + oy), outline=PAL["ember_core"])

    # Brass-rimmed prison kite shield
    sx, sy = shield_dx, shield_dy
    d.polygon(
        [(p[0] + ox + sx, p[1] + oy + sy) for p in [(7, 27), (16, 24), (25, 29), (22, 45), (15, 51), (7, 46), (5, 34)]],
        fill=PAL["brass_2"],
    )
    d.polygon(
        [(p[0] + ox + sx, p[1] + oy + sy) for p in [(9, 30), (16, 27), (22, 30), (19, 43), (15, 47), (10, 43)]],
        fill=PAL["abyss_3"],
    )
    d.line((15 + ox + sx, 30 + oy + sy, 13 + ox + sx, 43 + oy + sy), fill=PAL["brass_hi"], width=1)

    # Jailer key ring at waist
    if collapse < 10:
        d.ellipse((27 + ox, 43 + oy, 32 + ox, 48 + oy), outline=PAL["brass_3"])
        for kx in (28, 32):
            d.line((kx + ox, 47 + oy, kx + ox, 54 + oy), fill=PAL["brass_2"])

    im = outline_rgba(im, PAL["ink_deep"])
    return im, make_surface_maps(im, 2.5), em


def build_guard_assets() -> None:
    frames = {
        "guard": draw_guard_frame(),
        "guard_walk_0": draw_guard_frame(leg_l=9, leg_r=36, bob=1, lean=1, shield_dx=1),
        "guard_walk_1": draw_guard_frame(leg_l=17, leg_r=29, bob=0, lean=1, shield_dy=-1),
        "guard_walk_2": draw_guard_frame(leg_l=34, leg_r=14, bob=1, lean=2, shield_dx=-1),
        "guard_walk_3": draw_guard_frame(leg_l=25, leg_r=22, bob=0, lean=1, shield_dy=0),
        "guard_telegraph": draw_guard_frame(leg_l=10, leg_r=35, bob=2, lean=-4, shield_dx=-3, shield_dy=-2, visor_key="ember_4", pose="telegraph"),
        "guard_attack": draw_guard_frame(leg_l=12, leg_r=40, bob=2, lean=6, shield_dx=-4, shield_dy=2, visor_key="crimson_3", pose="attack"),
        "guard_recover": draw_guard_frame(leg_l=14, leg_r=35, bob=2, lean=3, shield_dx=-2, shield_dy=2, visor_key="stone_3", pose="recover"),
        "guard_hurt": draw_guard_frame(leg_l=12, leg_r=31, bob=1, lean=-4, shield_dx=-3, visor_key="crimson_hi", pose="idle"),
        "guard_death_0": draw_guard_frame(leg_l=12, leg_r=30, lean=-3, collapse=7, visor_key="rust_2"),
        "guard_death_1": draw_guard_frame(leg_l=11, leg_r=28, lean=-5, collapse=12, visor_key="rust_1"),
    }
    tags = {k: [(d, n, e, 110)] for k, (d, n, e) in frames.items()}
    export_map = {k: [k] for k in frames}
    save_aseprite_animation("Combat", "prison_guard", tags, export_individual_frames=export_map)


if __name__ == "__main__":
    build_player_assets()
    build_crouch_assets()
    build_weapons_and_dummy()
    build_guard_assets()
    print("Generated Exile, Weapons, Dummy, and Prison Guard via Aseprite pipeline.")
