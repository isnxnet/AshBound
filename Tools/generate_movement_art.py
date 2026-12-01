"""Rebuild the original movement-course and combat-pose pixel art with Pillow."""

from pathlib import Path
from random import Random

from PIL import Image, ImageDraw


OUTPUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Art/Movement"


def prison_background():
    width, height = 1888, 640
    rng = Random(194)
    image = Image.new("RGBA", (width, height))
    draw = ImageDraw.Draw(image)
    for y in range(height):
        light = max(0, 1 - abs(y - 265) / 315)
        draw.line((0, y, width, y), (13 + int(11 * light), 16 + int(12 * light), 25 + int(18 * light)))

    stone = [(33, 38, 53), (34, 40, 56), (36, 42, 58), (39, 43, 60), (31, 36, 50)]
    for center in range(74, width + 100, 196):
        draw.rectangle((center - 85, 205, center + 85, 580), fill=(27, 31, 45))
        draw.pieslice((center - 86, 105, center + 86, 303), 180, 360, fill=(43, 48, 65))
        draw.pieslice((center - 69, 123, center + 69, 291), 180, 360, fill=(16, 20, 32))
        draw.rectangle((center - 69, 207, center + 69, 550), fill=(16, 20, 32))
        for x in range(center - 55, center + 60, 14):
            arch_top = 128 + int((abs(x - center) / 12) ** 2) * 3
            draw.rectangle((x, arch_top, x + 3, 514), fill=(25, 29, 43))
            draw.line((x + 1, arch_top, x + 1, 450), fill=(29, 33, 47))
        for y in (228, 302, 387):
            draw.rectangle((center - 68, y, center + 68, y + 3), fill=(28, 32, 46))
        for x in (center - 88, center + 72):
            for y in range(196, 574, 18):
                color = rng.choice(stone)
                draw.rectangle((x, y, x + 16, y + 16), fill=color)
                draw.line((x + 1, y + 1, x + 14, y + 1), fill=(44, 48, 64))

    for x in range(19, width, 87):
        end = rng.randint(115, 255)
        for y in range(0, end, 8):
            shift = 1 if (y // 8) % 2 else 0
            draw.rectangle((x + shift, y, x + 4 - shift, y + 6), outline=(34, 39, 53))
        draw.rectangle((x - 4, end - 2, x + 8, end + 8), outline=(37, 41, 55), width=2)

    for _ in range(2250):
        x, y = rng.randrange(width), rng.randrange(90, 555)
        pixel = image.getpixel((x, y))
        step = rng.choice((-3, -2, 2, 3, 4))
        draw.line((x, y, x + rng.randrange(1, 6), y), tuple(max(0, c + step) for c in pixel[:3]))

    for x in (325, 623, 838, 1092, 1450, 1665):
        y = rng.randint(215, 294)
        glow = Image.new("RGBA", image.size)
        glow_draw = ImageDraw.Draw(glow)
        for radius in range(45, 0, -1):
            glow_draw.ellipse((x - radius, y - radius, x + radius, y + radius),
                              fill=(181, 86, 40, int((46 - radius) ** 1.55 / 7)))
        image.alpha_composite(glow)
        draw.polygon([(x - 4, y + 6), (x + 3, y + 6), (x + 2, y + 18), (x - 1, y + 20)], fill="#393041")
        draw.polygon([(x - 6, y + 6), (x - 5, y - 3), (x - 1, y - 10), (x, y - 2),
                      (x + 4, y - 7), (x + 6, y + 3), (x + 3, y + 8)], fill="#a85c44")
        draw.polygon([(x - 3, y + 4), (x + 1, y - 3), (x + 3, y + 4), (x, y + 6)], fill="#e2aa68")
    image.save(OUTPUT / "prison.png")


def masonry():
    rng = Random(73)
    face = Image.new("RGBA", (64, 32), "#292638")
    draw = ImageDraw.Draw(face)
    colors = ["#544c61", "#484455", "#4f485b", "#5c5265", "#4b4658"]
    for y in (0, 16):
        for x in range(-12 if y else 0, 64, 23):
            width = min(22, 64 - x)
            draw.rectangle((x, y + 1, x + width - 1, y + 14), fill=rng.choice(colors))
            draw.line((x + 2, y + 2, x + width - 2, y + 2), fill="#62586b")
            draw.line((x + 1, y + 13, x + width - 1, y + 13), fill="#3e374a")
            for _ in range(11):
                chip_x = x + rng.randrange(width)
                chip_y = y + rng.randint(3, 12)
                draw.line((chip_x, chip_y, chip_x + 1, chip_y), fill=rng.choice(colors))
    face.save(OUTPUT / "stone.png")

    cap = Image.new("RGBA", (32, 8), "#353047")
    draw = ImageDraw.Draw(cap)
    draw.line((0, 0, 31, 0), fill="#b69d82")
    draw.rectangle((1, 1, 29, 4), fill="#807084")
    draw.line((2, 2, 22, 2), fill="#958396")
    for x in (2, 11, 18, 26):
        draw.point((x, rng.randrange(3, 7)), fill="#c0a68a")
    draw.line((4, 6, 29, 6), fill="#5b4c63")
    cap.save(OUTPUT / "ledge.png")


def marker(name, color):
    image = Image.new("RGBA", (48, 80))
    draw = ImageDraw.Draw(image)
    draw.rectangle((18, 73, 31, 79), fill="#383042")
    draw.rectangle((23, 20, 26, 75), fill="#7f6a77")
    draw.line((24, 20, 24, 75), fill="#b39487")
    draw.polygon([(12, 23), (12, 11), (24, 1), (36, 11), (36, 23), (24, 33)],
                 fill="#322e40", outline=color)
    draw.polygon([(24, 8), (30, 16), (24, 25), (18, 16)], fill=color)
    draw.line((24, 11, 24, 19), fill="#f6dfbf", width=2)
    image.save(OUTPUT / (name + ".png"))


def player_frame(
    name,
    legs,
    lift=0,
    lean=0,
    cloak_flare=0,
    cloak_lift=0,
    arm_pose="idle",
    sword_pose=None,
    dash=False,
    hurt=False,
    collapse=0,
):
    """Draw a 48x56 Ashbound player sprite with consistent ground contact at y=54."""
    sprite = Image.new("RGBA", (48, 56))
    d = ImageDraw.Draw(sprite)
    ink = "#241d31"
    cloak = "#833d4d"
    edge = "#b85959"
    armor_mid = "#68627a"
    armor_hi = "#a29aab"
    armor_dk = "#524a61"
    blade_hi = "#fff0c8"
    blade_mid = "#d3c6ba"
    hilt_gold = "#d3a06e"

    # Base vertical shift keeps feet planted at y=54 unless airborne/collapsed.
    oy = lift + collapse
    ox = lean

    def poly(points, color, outline=None):
        d.polygon([(x + ox, y + oy) for x, y in points], fill=color, outline=outline)

    # 1. Flowing red cloak behind torso
    if dash:
        poly([(23, 20), (8, 19), (1, 24), (8, 28), (0, 35), (17, 40), (27, 35)], cloak, ink)
        poly([(7, 25), (21, 22), (20, 27), (4, 32)], edge)
    else:
        cf = cloak_flare
        cl = cloak_lift
        poly([
            (20, 18),
            (12 - cf, 24 + cl),
            (8 - cf, 36 + cl),
            (6 - cf, 46 + cl // 2),
            (15 - cf // 2, 48 + cl // 2),
            (22, 41),
            (25, 27),
        ], cloak, ink)
        poly([
            (14 - cf // 2, 26 + cl // 2),
            (12 - cf, 36 + cl),
            (9 - cf, 44 + cl // 2),
            (14 - cf // 2, 43 + cl // 2),
            (19, 32),
            (20, 27),
        ], edge)

    # 2. Legs (back leg darker, front leg lighter)
    if collapse < 12:
        for idx, (anchor, foot, color) in enumerate(((23, legs[0], "#4d4558"), (26, legs[1], "#807488"))):
            fx, fy = foot
            knee_x = (anchor + ox + fx) // 2 + (2 if idx == 1 else -1)
            knee_y = (37 + oy + fy) // 2 - 1
            d.line([(anchor + ox, 37 + oy), (knee_x, knee_y), (fx, fy)], fill=ink, width=8)
            d.line([(anchor + ox, 37 + oy), (knee_x, knee_y), (fx, fy)], fill=color, width=5)
            d.rectangle((fx - 2, fy - 3, fx + 4, fy), fill="#383247", outline=ink)

    # 3. Torso armor & belt
    poly([(19, 18), (28, 16), (34, 24), (32, 35), (27, 41), (19, 39), (17, 28)], armor_mid, ink)
    poly([(19, 21), (28, 19), (33, 25), (29, 29), (20, 27)], armor_hi, ink)
    poly([(20, 30), (31, 29), (29, 35), (21, 35)], armor_dk, ink)
    poly([(21, 35), (30, 34), (29, 38), (21, 39)], "#9f755b", ink)

    # 4. Sword + Arm poses (drawn before or over front shoulder cleanly)
    if sword_pose == "horiz_1":
        # Extended forward horizontal strike
        d.line([(29 + ox, 27 + oy), (47, 25 + oy)], fill=ink, width=5)
        d.line([(29 + ox, 27 + oy), (46, 25 + oy)], fill=blade_mid, width=3)
        d.line([(31 + ox, 26 + oy), (46, 24 + oy)], fill=blade_hi, width=1)
        d.line([(29 + ox, 24 + oy), (29 + ox, 30 + oy)], fill=hilt_gold, width=2)
    elif sword_pose == "horiz_2":
        # Follow-through return cut tilted slightly upward
        d.line([(28 + ox, 28 + oy), (46, 18 + oy)], fill=ink, width=5)
        d.line([(28 + ox, 28 + oy), (45, 19 + oy)], fill=blade_mid, width=3)
        d.line([(30 + ox, 27 + oy), (45, 18 + oy)], fill=blade_hi, width=1)
        d.line([(27 + ox, 25 + oy), (30 + ox, 30 + oy)], fill=hilt_gold, width=2)
    elif sword_pose == "up":
        # Upward thrust / overhead arc clearly visible above & in front of helm
        d.line([(33 + ox, 19 + oy), (37 + ox, 0)], fill=ink, width=5)
        d.line([(33 + ox, 19 + oy), (37 + ox, 1)], fill=blade_mid, width=3)
        d.line([(34 + ox, 18 + oy), (37 + ox, 1)], fill=blade_hi, width=1)
        d.line([(30 + ox, 19 + oy), (36 + ox, 19 + oy)], fill=hilt_gold, width=2)
    elif sword_pose == "down":
        # Downward pogo plunge
        d.line([(29 + ox, 30 + oy), (31 + ox, 54)], fill=ink, width=5)
        d.line([(29 + ox, 30 + oy), (31 + ox, 53)], fill=blade_mid, width=3)
        d.line([(30 + ox, 31 + oy), (31 + ox, 53)], fill=blade_hi, width=1)
        d.line([(26 + ox, 30 + oy), (32 + ox, 30 + oy)], fill=hilt_gold, width=2)

    # Arm
    if arm_pose == "forward":
        poly([(27, 23), (36, 24), (36, 29), (28, 30)], "#8d7d90", ink)
    elif arm_pose == "back":
        poly([(20, 24), (15, 29), (18, 34), (25, 29)], "#8d7d90", ink)
    elif arm_pose == "up":
        poly([(26, 23), (32, 14), (36, 17), (30, 26)], "#8d7d90", ink)
    elif arm_pose == "down":
        poly([(26, 24), (33, 33), (29, 37), (24, 30)], "#8d7d90", ink)
    else:
        poly([(29, 24), (35, 27), (34, 34), (30, 38), (27, 35)], "#8d7d90", ink)

    # 5. Helmet & amber visor
    hx = (4 if dash else (-2 if hurt else 0))
    hy = (-1 if arm_pose == "up" else 0)
    poly([
        (19 + hx, 17 + hy), (18 + hx, 10 + hy), (21 + hx, 5 + hy), (27 + hx, 3 + hy),
        (32 + hx, 5 + hy), (36 + hx, 12 + hy), (34 + hx, 20 + hy), (25 + hx, 22 + hy),
    ], "#746c88", ink)
    poly([
        (20 + hx, 11 + hy), (22 + hx, 6 + hy), (28 + hx, 5 + hy), (32 + hx, 8 + hy),
        (25 + hx, 9 + hy), (23 + hx, 13 + hy),
    ], "#ada0b3")
    poly([(24 + hx, 12 + hy), (35 + hx, 11 + hy), (34 + hx, 16 + hy), (24 + hx, 17 + hy)], ink)
    d.line((28 + ox + hx, 14 + oy + hy, 33 + ox + hx, 13 + oy + hy), fill="#f5bb77")
    poly([(23 + hx, 18 + hy), (33 + hx, 17 + hy), (32 + hx, 20 + hy), (25 + hx, 21 + hy)], "#b75958")

    sprite.save(OUTPUT / (name + ".png"))


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    prison_background()
    masonry()
    marker("checkpoint", "#64beb2")
    marker("exit", "#e5ac69")

    # Idle & subtle breathing frame
    player_frame("idle", [(20, 54), (30, 54)], lift=0, cloak_flare=0)
    player_frame("idle_1", [(20, 54), (30, 54)], lift=1, cloak_flare=1)

    # Smooth 8-frame athletic run cycle (feet cleanly anchored at y=54 on stance frames;
    # preserving run_0..run_5 names for backwards asset compatibility + run_6..run_7)
    run_cycle = [
        # (legs, lift, lean, cloak_flare, arm_pose)
        ([(15, 54), (34, 53)], 1, 2, 4, "forward"),   # run_0: right contact / push
        ([(19, 51), (29, 54)], 0, 2, 5, "idle"),      # run_1: right down / left passing
        ([(25, 48), (24, 54)], -1, 2, 6, "back"),     # run_2: passing high
        ([(32, 51), (18, 54)], 0, 2, 5, "forward"),   # run_3: left push / right reach
        ([(34, 53), (15, 54)], 1, 2, 4, "back"),      # run_4: left contact / push
        ([(29, 54), (19, 51)], 0, 2, 5, "idle"),      # run_5: left down / right passing
        ([(24, 54), (25, 48)], -1, 2, 6, "forward"),  # run_6: passing high
        ([(18, 54), (32, 51)], 0, 2, 5, "back"),      # run_7: right push / left reach
    ]
    for index, (legs, lift, lean, flare, arm) in enumerate(run_cycle):
        player_frame(f"run_{index}", legs, lift=lift, lean=lean, cloak_flare=flare, arm_pose=arm)

    # Aerial & landing poses
    player_frame("rise", [(18, 46), (32, 49)], lift=-2, lean=1, cloak_flare=3, cloak_lift=4, arm_pose="up")
    player_frame("fall", [(15, 52), (32, 49)], lift=0, lean=-1, cloak_flare=5, cloak_lift=-8, arm_pose="back")
    player_frame("land", [(18, 54), (32, 54)], lift=3, lean=1, cloak_flare=3, cloak_lift=1, arm_pose="back")
    player_frame("dash", [(12, 45), (20, 45)], lift=4, lean=3, dash=True, arm_pose="back")

    # Directional combat poses
    player_frame("attack_horiz_0", [(18, 54), (33, 54)], lift=1, lean=3, cloak_flare=5, arm_pose="forward", sword_pose="horiz_1")
    player_frame("attack_horiz_1", [(19, 54), (32, 54)], lift=0, lean=2, cloak_flare=4, arm_pose="forward", sword_pose="horiz_2")
    player_frame("attack_up", [(19, 54), (31, 54)], lift=-1, lean=0, cloak_flare=2, arm_pose="up", sword_pose="up")
    player_frame("attack_down", [(17, 48), (31, 47)], lift=-1, lean=1, cloak_flare=4, cloak_lift=-5, arm_pose="down", sword_pose="down")

    # Hurt & death poses
    player_frame("hurt", [(19, 53), (29, 54)], lift=1, lean=-3, cloak_flare=4, cloak_lift=-3, arm_pose="back", hurt=True)
    player_frame("death_0", [(17, 54), (29, 54)], lift=3, lean=-2, cloak_flare=3, arm_pose="back", hurt=True, collapse=4)
    player_frame("death_1", [(15, 54), (28, 54)], lift=5, lean=-3, cloak_flare=2, arm_pose="back", hurt=True, collapse=12)


if __name__ == "__main__":
    main()
