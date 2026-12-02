"""Generate the original pixel art and procedural audio for Ashbound's Warden."""
from array import array
from pathlib import Path
import math
import random
import wave

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets" / "_Game"
ART = ROOT / "Art" / "Warden"
AUDIO = ROOT / "Audio" / "Warden"
ART.mkdir(parents=True, exist_ok=True)
AUDIO.mkdir(parents=True, exist_ok=True)

INK = "#14131e"
IRON = "#363442"
SLATE = "#565261"
EDGE = "#89818a"
BRASS = "#9c704e"
GOLD = "#d3a46a"
EMBER = "#ff8f4d"


def warden(name, rear, front, lean=0, crouch=0, stride=0, broken=False):
    image = Image.new("RGBA", (268, 168))
    draw = ImageDraw.Draw(image)

    def point(pair):
        return 134 + pair[0], 162 - pair[1]

    def poly(points, fill, outline=INK):
        draw.polygon([point(p) for p in points], fill=fill, outline=outline, width=2 if outline else 1)

    def line(points, color, width=1):
        draw.line([point(p) for p in points], fill=color, width=width)

    def frame(points, color, width):
        line(points, INK, width + 4)
        line(points, color, width)

    hips = 44 - crouch
    chest = 79 - crouch
    head = 113 - crouch
    if broken:
        hips, chest, head = 25, 40, 60

    # Torn cloth and broad, articulated greaves.
    poly([(lean - 29, chest + 6), (lean + 8, chest - 10), (-17, 7), (-29, 15),
          (-43, 2), (-39, 22), (-57, 10), (-46, 44)], "#392b39")
    line([(-41, 19), (-31, 51), (lean - 29, chest + 3)], "#695052", 2)
    for offset, step, metal in [(-18, -stride, IRON), (17, stride, SLATE)]:
        knee = offset + step // 2
        foot = offset + step
        poly([(offset - 11, hips), (offset + 11, hips + 3), (knee + 10, 21), (foot + 8, 9),
              (foot + 17, 7), (foot + 17, 2), (foot - 11, 2), (foot - 13, 7), (knee - 11, 26)], metal)
        poly([(knee - 10, 33), (knee + 10, 36), (knee + 12, 27), (knee + 2, 18), (knee - 9, 23)], IRON)
        line([(knee - 8, 34), (knee + 9, 36), (knee + 11, 31)], EDGE, 2)
        line([(foot - 9, 7), (foot + 14, 7)], "#736775", 2)

    # Torso, rivets, gorget and enclosed barred helmet.
    poly([(lean - 31, chest + 13), (lean + 23, chest + 14), (lean + 29, chest - 8),
          (18, hips - 2), (-22, hips + 1), (lean - 26, chest - 4)], IRON)
    poly([(lean - 24, chest + 9), (lean + 18, chest + 9), (lean + 22, chest - 4),
          (lean + 12, chest - 14), (lean - 13, chest - 13)], SLATE)
    line([(lean - 22, chest + 9), (lean - 10, chest + 11), (lean + 17, chest + 11)], EDGE, 2)
    for row in range(3):
        y = chest - 13 - row * 7
        line([(lean - 17, y + 1), (lean, y - 4), (lean + 16, y)], INK, 3)
        line([(lean - 12, y), (lean, y - 3), (lean + 13, y)], BRASS, 1)
    poly([(lean - 17, head - 23), (lean - 20, head - 5), (lean - 11, head + 7),
          (lean + 5, head + 12), (lean + 18, head + 4), (lean + 22, head - 5),
          (lean + 17, head - 12), (lean + 15, head - 24)], SLATE)
    line([(lean - 18, head - 3), (lean - 10, head + 7), (lean + 5, head + 10),
          (lean + 15, head + 4)], EDGE, 2)
    poly([(lean + 1, head - 5), (lean + 19, head - 4), (lean + 14, head - 12), (lean + 2, head - 11)], INK)
    if not broken:
        line([(lean + 5, head - 7), (lean + 18, head - 6)], EMBER, 2)
        line([(lean + 10, head - 7), (lean + 16, head - 7)], "#ffcc7d")
    for x in [5, 9, 13]:
        line([(lean + x, head - 14), (lean + x - 1, head - 22)], INK, 2)
    line([(lean - 17, head - 13), (lean - 11, head - 14), (lean - 10, head - 22)], BRASS, 2)

    # The outline of each pose indicates where the weapon will go.
    shoulder = (lean + 22, chest + 1)
    other = (lean - 23, chest + 5)
    elbow = ((shoulder[0] + front[0]) // 2 + 5, (shoulder[1] + front[1]) // 2 - 10)
    frame([other, (other[0] - 4, chest - 15), rear], "#464452", 13)
    frame([shoulder, elbow, front], SLATE, 15)
    line([shoulder, elbow, front], EDGE, 2)
    for x, y in (shoulder, other):
        poly([(x - 14, y + 4), (x - 5, y + 14), (x + 8, y + 11), (x + 16, y + 2),
              (x + 5, y - 7), (x - 12, y - 4)], SLATE)
        line([(x - 13, y + 4), (x - 5, y + 13), (x + 8, y + 10), (x + 13, y + 3)], BRASS, 2)
        line([(x - 8, y + 4), (x - 1, y + 5)], GOLD, 2)

    sx, sy = front
    if name.startswith("chain"):
        chain = [(sx, sy), (sx + 12, sy + 1), (sx + 24, sy - 5), (sx + 35, sy - 7),
                 (sx + 46, sy - 5)] if name.endswith("strike") else [(sx, sy), (sx + 8, sy - 13),
                 (sx + 2, sy - 23), (sx - 7, sy - 20), (sx - 8, sy - 8)]
        frame(chain, "#aa8b6e", 4)
        for x, y in chain:
            poly([(x - 3, y), (x, y + 3), (x + 4, y), (x, y - 3)], BRASS)
    else:
        hx, hy = rear
        frame([(hx, hy), (sx, sy)], BRASS, 6)
        horizontal = abs(hx - sx) < abs(hy - sy)
        head_shape = [(-23, -10), (-17, -16), (16, -16), (23, -10), (23, 10),
                      (15, 15), (-16, 15), (-23, 9)]
        orient = lambda p: (sx + (p[0] if horizontal else p[1]), sy + (p[1] if horizontal else p[0]))
        poly([orient(p) for p in head_shape], IRON)
        poly([orient(p) for p in [(-18, -9), (-13, -12), (16, -12), (19, -7), (19, 9),
                                  (-15, 11), (-19, 6)]], SLATE)
        line([orient(p) for p in [(-18, 9), (-13, 12), (16, 12), (19, 8)]], EDGE, 2)
        for x in (-13, 13):
            line([orient((x, -11)), orient((x, 10))], BRASS, 3)
        line([orient((-6, 0)), orient((0, 5)), orient((6, 0)), orient((0, -5)), orient((-6, 0))],
             GOLD, 2)

    for j in range(6):
        x, y = lean - 20 + j * 7, chest - 20 - j * 3 + j * j // 3
        draw.ellipse([point((x - 4, y + 3)), point((x + 4, y - 3))], outline=BRASS, width=2)
        if j % 2 == 0:
            line([(x - 2, y + 2), (x + 2, y + 2)], GOLD)
    image.save(ART / (name + ".png"))


warden("idle", (-4, 23), (40, 43))
warden("stride", (3, 24), (48, 41), lean=4, stride=11)
warden("brace", (-9, 24), (36, 47), crouch=8)
warden("awakening", (-11, 23), (37, 74), crouch=2)
warden("hammer_prepare", (19, 72), (-35, 119), lean=-7)
warden("hammer_strike", (21, 51), (96, 44), lean=12, crouch=11, stride=9)
warden("rupture_prepare", (27, 50), (24, 140), crouch=5)
warden("rupture_strike", (12, 55), (57, 16), lean=13, crouch=13)
warden("charge_prepare", (1, 31), (33, 44), lean=9, crouch=15, stride=10)
warden("charge_strike", (1, 23), (46, 50), lean=19, crouch=15, stride=12)
warden("leap_prepare", (26, 23), (25, 82), lean=-2, crouch=21)
warden("leap_strike", (17, 47), (60, 79), lean=6, crouch=6, stride=12)
warden("leap_landing", (9, 39), (59, 13), lean=14, crouch=21, stride=12)
warden("chain_prepare", (14, 67), (38, 76), lean=-7)
warden("chain_strike", (20, 52), (75, 46), lean=9, crouch=9)
warden("collapse_prepare", (9, 66), (11, 138), lean=-4)
warden("collapse_strike", (9, 54), (48, 17), lean=5, crouch=20)
warden("defeated", (12, 21), (67, 12), lean=-15, broken=True)


def chamber():
    rng = random.Random(703)
    w, h = 1408, 448
    image = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(image)
    for y in range(h):
        t = y / h
        glow = math.exp(-((y - 340) / 120) ** 2)
        d.line((0, y, w, y), fill=(int(18 + 13*t + 5*glow), int(16 + 7*t + 3*glow), int(26 + 14*t)))
    for y in range(9, 421, 17):
        d.line((0, y, w, y), fill="#211d2c")
        for x in range(-(y % 34), w, 53):
            d.line((x, y, x, y + 15), fill="#211d2c")
    for x in range(-42, w, 155):
        arch = [(x - 61, 391), (x - 61, 183), (x - 50, 151), (x - 33, 129),
                (x, 100), (x + 33, 129), (x + 50, 151), (x + 61, 183), (x + 61, 391)]
        d.polygon(arch, fill="#191722")
        d.line(arch, fill="#3e333e", width=13)
        d.line([(i + 2, j + 2) for i, j in arch], fill="#51404a", width=2)
        d.line([(i - 4, j + 5) for i, j in arch], fill="#2c2533", width=3)
        for dx in range(-45, 47, 15):
            start = 148 + abs(dx)
            d.line((x + dx, start, x + dx, 385), fill="#302634", width=4)
            d.line((x + dx + 2, start, x + dx + 2, 384), fill="#382d38", width=1)
        for j in (232, 283, 331):
            d.line((x - 57, j, x + 57, j), fill="#342934", width=5)
    for cx in (227, 426, 696, 713, 981, 1202):
        length = rng.randint(100, 232)
        d.line((cx + 4, 0, cx + 4, length + 4), fill="#191620", width=5)
        for y in range(-5, length, 9):
            half = 4 if y % 2 else 2
            d.ellipse((cx - half, y, cx + half, y + 12), outline="#53424b", width=2)
            d.point((cx - half, y + 3), fill="#795558")
        d.arc((cx - 7, length - 3, cx + 7, length + 15), 345, 235, fill="#654a50", width=3)
    for x in range(0, w, 130):
        y = rng.randint(378, 398)
        points = [(x, y + 13), (x + 21, y - 2), (x + 38, y + 6), (x + 51, y - 1), (x + 63, y + 13)]
        d.polygon(points, fill="#2e2634")
        d.line(points, fill="#423540", width=2)
    for _ in range(2350):
        x, y = rng.randrange(w), rng.randrange(h)
        base = image.getpixel((x, y))
        delta = rng.randint(-7, 7)
        d.point((x, y), fill=tuple(c + delta for c in base))
    image.save(ART / "chamber.png")


def gate():
    image = Image.new("RGBA", (65, 92))
    d = ImageDraw.Draw(image)
    arch = [(3, 88), (3, 32), (11, 16), (31, 4), (52, 16), (61, 32), (61, 88)]
    d.polygon(arch, fill=INK)
    d.line(arch, fill=IRON, width=7)
    d.line([(x + 1, y + 3) for x, y in arch], fill=BRASS, width=2)
    for x in range(12, 54, 8):
        d.rectangle((x, 30 + abs(x - 31) // 2, x + 2, 88), fill=SLATE)
    for y in (39, 68, 87):
        d.rectangle((9, y, 56, y + 3), fill=IRON)
        for x in (13, 49):
            d.point((x, y + 1), fill=GOLD)
    d.polygon([(32, 43), (43, 55), (32, 67), (21, 55)], fill=BRASS)
    d.line([(32, 47), (39, 55), (32, 63), (25, 55), (32, 47)], fill=INK, width=2)
    image.save(ART / "warden_gate.png")


def cache(name, opened):
    image = Image.new("RGBA", (84, 38))
    d = ImageDraw.Draw(image)
    lid = [(4, 20), (8, 9), (20, 5), (67, 5), (78, 12), (80, 20)]
    if opened:
        lid = [(7, 17), (12, 3), (70, 3), (76, 17)]
        d.rectangle((7, 15, 77, 23), fill=INK)
        for x in (21, 31, 48, 63):
            d.line((x, 15, x + 5, 12), fill=GOLD, width=1)
    d.polygon(lid, fill=SLATE, outline=INK, width=2)
    d.line(lid[1:-1], fill=EDGE, width=2)
    d.polygon([(4, 20), (80, 20), (77, 34), (8, 34)], fill=IRON, outline=INK, width=2)
    for x in (14, 66):
        d.rectangle((x, 15, x + 5, 32), fill=BRASS, outline=INK)
        d.line((x + 2, 19, x + 2, 29), fill=GOLD)
    d.polygon([(41, 15), (50, 22), (41, 31), (32, 22)], fill=BRASS, outline=INK)
    d.line((41, 17, 46, 22, 41, 28, 36, 22, 41, 17), fill=GOLD)
    image.save(ART / (name + ".png"))


def field(name, kind):
    image = Image.new("RGBA", (96, 56))
    d = ImageDraw.Draw(image)
    d.rectangle((0, 0, 95, 55), outline=(255, 235, 207, 230), width=1)
    if kind == "warning":
        for x in (3, 84):
            d.rectangle((x, 3, x + 8, 5), fill="white")
            d.rectangle((x + (0 if x == 3 else 8), 3, x + (2 if x == 3 else 10), 15), fill="white")
        for x in range(1, 95, 9):
            d.line((x, 54, x + 6, 49), fill=(255, 233, 212, 210), width=2)
        d.rectangle((1, 1, 94, 54), fill=(255, 245, 227, 46))
    else:
        d.rectangle((1, 1, 94, 54), fill=(255, 227, 193, 92))
        points = [(0, 52), (11, 36), (23, 42), (31, 19), (38, 36), (46, 7),
                  (54, 38), (61, 26), (72, 43), (86, 20), (95, 54)]
        if kind == "wave":
            points = [(0, 53), (19, 44), (44, 34), (57, 22), (70, 2),
                      (82, 20), (88, 43), (95, 53)]
        if kind == "chain":
            points = [(0, 29), (14, 22), (30, 27), (46, 19), (62, 23), (80, 15), (95, 21)]
        if kind == "sweep":
            points = [(0, 41), (20, 47), (40, 49), (61, 42), (78, 29), (91, 8), (95, 1)]
        d.line(points, fill=(255, 240, 222, 235), width=4)
        d.line([(x, min(y + 5, 55)) for x, y in points], fill=(255, 222, 184, 160), width=2)
    image.save(ART / (name + ".png"))


def debris():
    image = Image.new("RGBA", (80, 36))
    d = ImageDraw.Draw(image)
    for x, y, r in [(17, 17, 12), (39, 23, 17), (64, 15, 10)]:
        points = [(x-r, y-2), (x-4, y-r//2), (x+5, y-r), (x+r, y-4),
                  (x+r//2, y+7), (x-r//2, y+9)]
        d.polygon(points, fill=IRON, outline=INK, width=2)
        d.line(points[:4], fill=EDGE, width=2)
    image.save(ART / "debris.png")


RATE = 22050


def write(name, seconds, sound):
    samples = array("h", (int(29000 * max(-1, min(1, sound(i / RATE)))) for i in range(round(seconds * RATE))))
    with wave.open(str(AUDIO / (name + ".wav")), "wb") as out:
        out.setparams((1, 2, RATE, len(samples), "NONE", "not compressed"))
        out.writeframes(samples.tobytes())


def cue(name, duration, start, decay, grit):
    rng = random.Random(int(start * 100) + len(name))
    def sound(t):
        ring = sum(math.sin(math.tau * start * over * t - 34*t*t) / (over + 0.5)
                   for over in (1, 1.62, 2.17, 3.38))
        hit = (rng.random() * 2 - 1) * math.exp(-17*t) * grit
        return min(1, t * 170) * max(0, 1 - t / duration) * (0.55 * ring * math.exp(-decay*t) + hit)
    write(name, duration, sound)


def score(t):
    phrase = int(t / 2) % 8
    beat = t % 2
    root = (55, 55, 49, 46.25, 55, 61.74, 49, 46.25)[phrase]
    held = math.sin(math.pi * beat / 2) ** 0.7
    drone = held * (0.17 * math.sin(math.tau * root * beat) +
                    0.06 * math.sin(math.tau * root * 1.5 * beat + 0.35 * math.sin(beat * 6)))
    tick = beat % 0.5
    kick = min(1, tick * 170) * math.exp(-tick * 24) * math.sin(math.tau * (64 * tick - 24 * tick ** 2))
    note = (root * 3, root * 4, root * 3.56, root * 3)[int(beat / 0.5)]
    bell = min(1, tick * 120) * math.exp(-tick * 7) * math.sin(math.tau * note * tick)
    return drone + held * (0.19 * kick + 0.055 * bell)


chamber()
gate()
cache("cache_closed", False)
cache("cache_open", True)
debris()
for effect in ("warning", "strike", "chain", "sweep", "wave"):
    field("field_" + effect, effect)
for args in [
    ("arrival", 1.40, 75, 3.4, 0.18), ("phase", 0.88, 49, 3.8, 0.33), ("defeat", 1.25, 43, 3.2, 0.21),
    ("iron_draw", 0.42, 242, 7.4, 0.10), ("iron_swing", 0.34, 135, 5.0, 0.37),
    ("crack", 0.58, 57, 4.6, 0.37), ("chain", 0.32, 430, 8.2, 0.18),
    ("leap", 0.45, 98, 5.4, 0.26), ("stones", 0.62, 68, 4.2, 0.40),
]:
    cue(*args)
write("warden_score", 16, score)
