"""Generate original Ashbound Special Room scenery and pixel icons."""
from pathlib import Path
import random
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[1] / "Assets" / "_Game" / "Art" / "Progression"
OUT.mkdir(parents=True, exist_ok=True)
INK = "#191623"
IRON = "#494052"
EDGE = "#8b7880"
BRONZE = "#9d6c46"
GOLD = "#e4b578"
WOOD = "#583c3d"
CLOTH = "#734958"
MINT = "#85dcc1"
VIOLET = "#ba9bea"


def canvas(width, height):
    image = Image.new("RGBA", (width, height))
    return image, ImageDraw.Draw(image)


def fill(draw, points, color):
    draw.polygon(points, fill=color, outline=INK, width=2)


def save(image, name):
    image.save(OUT / (name + ".png"))


def trader():
    image, d = canvas(202, 144)
    fill(d, [(12, 138), (14, 46), (54, 13), (171, 22), (193, 48), (193, 138)], WOOD)
    for x in (20, 187):
        d.rectangle((x - 4, 49, x + 4, 136), fill=BRONZE, outline=INK, width=2)
    fill(d, [(4, 47), (44, 6), (159, 6), (199, 48), (184, 61), (17, 62)], CLOTH)
    for x in (19, 46, 75, 103, 132, 160):
        fill(d, [(x, 48), (x + 22, 48), (x + 22, 64), (x + 12, 69), (x, 63)], "#8c584f")
        d.line((x + 1, 49, x + 21, 49), fill=GOLD)
    d.line((19, 47, 183, 47), fill=GOLD, width=2)
    for x, y in ((27, 83), (131, 83), (32, 103), (131, 103)):
        d.rectangle((x, y, x + 39, y + 5), fill=BRONZE, outline=INK)
        for j, color in ((7, MINT), (18, GOLD), (30, VIOLET)):
            fill(d, [(x + j - 4, y), (x + j - 3, y - 8), (x + j + 3, y - 10),
                     (x + j + 5, y - 2), (x + j + 2, y)], color)
    fill(d, [(70, 125), (73, 98), (84, 81), (90, 70), (105, 68), (116, 76),
             (121, 88), (137, 116), (133, 129)], "#49435c")
    fill(d, [(86, 85), (98, 74), (109, 76), (115, 85), (107, 100), (92, 96)], "#282332")
    d.line((97, 88, 102, 89, 106, 87), fill=GOLD, width=2)
    d.line((77, 117, 86, 105, 96, 110), fill=EDGE, width=3)
    fill(d, [(8, 115), (192, 115), (191, 135), (11, 135)], WOOD)
    d.rectangle((8, 114, 193, 118), fill=BRONZE, outline=INK)
    for x in (18, 55, 125, 163):
        d.line((x, 120, x, 133), fill=INK)
    for x in range(37, 65, 8):
        d.ellipse((x, 110, x + 6, 114), fill=GOLD, outline=BRONZE)
    d.line((137, 111, 174, 105), fill=EDGE, width=3)
    d.line((147, 102, 150, 113), fill=GOLD, width=2)
    save(image, "trader")


def forge(exhausted):
    image, d = canvas(134, 116)
    aura = "#66546c" if exhausted else VIOLET
    fill(d, [(13, 113), (18, 60), (35, 27), (65, 4), (101, 29), (116, 58), (122, 113)], IRON)
    d.line((18, 105, 23, 61, 40, 33, 65, 11, 95, 34, 109, 61, 114, 106), fill=EDGE, width=3)
    fill(d, [(31, 96), (32, 70), (51, 47), (66, 39), (84, 47), (101, 68), (102, 97)], "#262338")
    for x, y in [(31, 53), (44, 34), (66, 24), (93, 39), (107, 65)]:
        d.line((x - 4, y, x, y - 5, x + 4, y, x, y + 6, x - 4, y), fill=aura, width=2)
    fill(d, [(29, 83), (41, 73), (102, 73), (95, 85), (77, 90), (77, 101),
             (94, 106), (92, 112), (44, 112), (44, 105), (56, 101), (57, 92), (43, 88)], "#625568")
    d.line((42, 74, 98, 74), fill=aura, width=3)
    if not exhausted:
        for x, y in [(52, 62), (65, 53), (74, 64), (87, 56)]:
            fill(d, [(x - 3, y + 3), (x, y - 5), (x + 5, y), (x + 1, y + 5)], aura)
    save(image, "forge_cold" if exhausted else "forge")


def shrine(exhausted):
    image, d = canvas(139, 116)
    water = "#536169" if exhausted else MINT
    fill(d, [(9, 111), (13, 88), (26, 79), (48, 73), (58, 56), (58, 21), (70, 9),
             (82, 21), (82, 57), (94, 73), (118, 80), (129, 89), (129, 111)], IRON)
    d.line((14, 90, 32, 84, 70, 76, 111, 84, 125, 90), fill=EDGE, width=3)
    d.ellipse((21, 83, 116, 102), fill="#27323b", outline=INK, width=2)
    d.arc((26, 86, 112, 100), 5, 188, fill=water, width=3)
    if not exhausted:
        for x in (63, 68, 73, 79):
            d.line((69, 53, x, 68, x - 2, 92), fill=water, width=2)
    d.line((70, 28, 70, 48), fill=water, width=4)
    d.line((62, 37, 78, 37), fill=water, width=4)
    for x in (21, 34, 106, 120):
        d.rectangle((x, 70, x + 3, 80), fill=BRONZE, outline=INK)
        d.point((x + 1, 68), fill=GOLD)
    save(image, "shrine_dry" if exhausted else "shrine")


def treasure(opened):
    image, d = canvas(124, 80)
    fill(d, [(11, 77), (12, 69), (31, 62), (93, 62), (112, 69), (113, 77)], WOOD)
    fill(d, [(20, 44), (102, 44), (97, 66), (26, 66)], "#6e4a3e")
    lid = [(19, 45), (26, 32), (44, 27), (86, 27), (98, 33), (103, 45)]
    if opened:
        d.rectangle((23, 33, 100, 46), fill=INK)
        lid = [(25, 32), (31, 16), (90, 16), (98, 32)]
        for x, y in [(29, 38), (39, 36), (61, 41), (72, 38), (87, 37)]:
            d.ellipse((x, y, x + 7, y + 3), fill=GOLD)
    fill(d, lid, "#795743")
    d.line(lid[1:-1], fill=GOLD, width=3)
    for x in (34, 84):
        d.rectangle((x, 40, x + 6, 64), fill=BRONZE, outline=INK, width=1)
        d.line((x + 2, 44, x + 2, 61), fill=GOLD)
    fill(d, [(61, 39), (70, 46), (62, 57), (53, 47)], BRONZE)
    d.point((61, 46), fill=GOLD)
    save(image, "treasure_open" if opened else "treasure")


def descent():
    image, d = canvas(146, 130)
    arch = [(11, 123), (13, 60), (31, 30), (72, 5), (113, 30), (133, 60), (136, 123)]
    fill(d, arch, IRON)
    d.line(arch, fill=EDGE, width=6)
    fill(d, [(26, 117), (29, 63), (44, 41), (73, 23), (101, 41), (118, 63), (120, 118)], "#232438")
    for y in range(71, 122, 8):
        dx = (y - 67) // 3
        d.line((54 - dx, y, 93 + dx, y), fill="#615269", width=2)
    d.line((65, 53, 73, 61, 82, 53), fill=MINT, width=3)
    d.line((66, 61, 73, 69, 81, 61), fill=MINT, width=2)
    for x in (24, 122):
        d.ellipse((x - 2, 64, x + 2, 74), fill=GOLD)
    save(image, "descent")


PATTERNS = {
    "coin": ["..####..", ".######.", "###..###", "###.####", "###.####", "###..###", ".######.", "..####.."],
    "merchant": ["..####..", ".##..##.", "##....##", "########", "########", "##.##.##", "##.##.##", "########"],
    "vault": ["........", ".######.", "########", "########", "###..###", "###..###", "########", ".######."],
    "forge": ["........", "#######.", ".######.", "..####..", "...##...", "...##...", "..####..", ".######."],
    "shrine": ["...##...", "...##...", "########", "########", "...##...", "...##...", ".##..##.", "########"],
    "exit": ["##......", "####....", "..####..", "....####", "......##", "...#....", "....#.#.", ".....##."],
    "start": ["..####..", ".##..##.", "##....##", "##.##.##", "##..####", "##.##.##", "##....##", "########"],
    "combat": ["#......#", "##....##", ".##..##.", "..####..", "...##...", "..####..", ".##..##.", "##....##"],
    "boss": ["..####..", ".######.", "##..#.##", "##..#.##", "###.####", ".######.", "..####..", "..#..#.."],
}


def icons():
    colors = {"coin": GOLD, "merchant": GOLD, "vault": GOLD, "forge": VIOLET, "shrine": MINT, "exit": MINT,
              "start": "#d4becf", "combat": "#dbb2ac", "boss": "#f4a18e"}
    for name, pattern in PATTERNS.items():
        image, d = canvas(20, 20)
        for y, row in enumerate(pattern):
            for x, pixel in enumerate(row):
                if pixel == "#":
                    d.rectangle((2 + x * 2, 2 + y * 2, 3 + x * 2, 3 + y * 2), fill=colors[name])
        save(image, "icon_" + name)


trader()
forge(False)
forge(True)
shrine(False)
shrine(True)
treasure(False)
treasure(True)
descent()
icons()
