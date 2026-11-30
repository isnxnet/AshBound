"""Rebuild the original movement-course pixel art with Pillow."""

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

    for index in range(2250):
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


def player_frame(name, legs, lift=0, dash=False):
    sprite = Image.new("RGBA", (48, 56))
    d = ImageDraw.Draw(sprite)
    ink = "#241d31"
    cloak = "#833d4d"
    edge = "#b85959"

    def poly(points, color, outline=None):
        d.polygon([(x, y + lift) for x, y in points], fill=color, outline=outline)

    if dash:
        poly([(25, 20), (11, 20), (2, 25), (10, 27), (0, 33), (18, 39), (29, 35)], cloak, ink)
        poly([(8, 25), (23, 22), (22, 27), (5, 31)], edge)
    else:
        poly([(22, 18), (14, 24), (11, 36), (9, 46), (17, 48), (23, 42), (27, 27)], cloak, ink)
        poly([(16, 27), (15, 37), (11, 44), (15, 43), (20, 33), (21, 28)], edge)

    for anchor, foot, color in ((24, legs[0], "#4d4558"), (27, legs[1], "#807488")):
        x, y = foot
        d.line([(anchor, 37 + lift), ((anchor + x) // 2, (38 + y) // 2 + lift), (x, y + lift)],
               fill=ink, width=8)
        d.line([(anchor, 37 + lift), (x, y + lift)], fill=color, width=5)
        d.rectangle((x - 2, y - 2 + lift, x + 4, y + lift), fill="#383247", outline=ink)

    poly([(20, 18), (28, 16), (34, 24), (32, 35), (28, 42), (19, 40), (17, 29)], "#68627a", ink)
    poly([(19, 22), (28, 19), (33, 25), (29, 29), (20, 27)], "#a29aab", ink)
    poly([(20, 30), (31, 29), (29, 36), (21, 36)], "#524a61", ink)
    poly([(21, 35), (30, 34), (29, 38), (21, 39)], "#9f755b", ink)
    poly([(30, 24), (36, 27), (35, 35), (31, 39), (28, 36)], "#8d7d90", ink)

    x = 4 if dash else 0
    poly([(19 + x, 17), (18 + x, 10), (21 + x, 5), (27 + x, 3), (32 + x, 5),
          (36 + x, 12), (34 + x, 20), (25 + x, 22)], "#746c88", ink)
    poly([(20 + x, 11), (22 + x, 6), (28 + x, 5), (32 + x, 8),
          (25 + x, 9), (23 + x, 13)], "#ada0b3")
    poly([(24 + x, 12), (35 + x, 11), (34 + x, 16), (24 + x, 17)], ink)
    d.line((28 + x, 14 + lift, 33 + x, 13 + lift), fill="#f5bb77")
    poly([(23 + x, 18), (33 + x, 17), (32 + x, 20), (25 + x, 21)], "#b75958")
    sprite.save(OUTPUT / (name + ".png"))


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    prison_background()
    masonry()
    marker("checkpoint", "#64beb2")
    marker("exit", "#e5ac69")
    player_frame("idle", [(20, 53), (30, 54)])
    for index, legs in enumerate((
        [(17, 53), (33, 53)], [(20, 50), (29, 54)], [(26, 48), (23, 54)],
        [(33, 53), (17, 53)], [(29, 54), (20, 50)], [(23, 54), (26, 48)],
    )):
        player_frame(f"run_{index}", legs, lift=-1 if index % 3 else 0)
    player_frame("rise", [(18, 46), (33, 48)], lift=-2)
    player_frame("fall", [(15, 52), (32, 50)])
    player_frame("dash", [(12, 44), (20, 44)], lift=4, dash=True)


if __name__ == "__main__":
    main()
